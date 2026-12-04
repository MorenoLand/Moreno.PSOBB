using System.Buffers.Binary;
using PsoBB.Audio;
using PsoBB.Mathematics;
using PsoBB.Player;

namespace PsoBB.Game;

/// <summary>
/// Implements physical weapon special-attack damage, status procs (Freeze/Shock/Bind/Chaos/Hell),
/// HP/TP/EXP/Meseta drain/sacrifice mechanics, and weapon hit SFX dispatch (<c>0x007753B4</c> family).
/// </summary>
public static class PhysicalDamageCalculator
{
	private const int SpecialFlashConstBits = 0x3F19999A; // 0.6f
	private const int SpecialDarkFlashBits = 0x40400000;  // 3.0f

	/// <summary>
	/// Gets or sets the optional callback invoked when labelled floating combat text (<c>"Miss"</c>, <c>"HP"</c>, <c>"TP"</c>, <c>"EXP"</c>, <c>"Meseta"</c>) spawns
	/// via <c>0x0078A468</c>, <c>0x0078A944</c>, or <c>0x0078AABC</c>.
	/// </summary>
	public static Action<Vector3, uint, int, string, int, ushort>? SpecialPopupHandler { get; set; }

	/// <summary>
	/// Gets or sets the optional weapon hit sound effect callback dispatched by <c>0x005CE89C</c> / <c>0x005CE95C</c> (<c>funcs_5CE945</c> or <c>0x0068CB90</c>).
	/// Arguments: <c>(target, attacker, position, soundCategory, isFlagged)</c>.
	/// </summary>
	public static Action<CombatDamageActor?, CombatDamageActor?, Vector3, int, bool>? WeaponSoundHandler { get; set; }

	/// <summary>
	/// Gets or sets the callback used to resolve an actor by 16-bit entity id (<c>0x0068D5AC</c>) in <see cref="SendDeathHpSyncIfAlive"/>.
	/// </summary>
	public static Func<ushort, CombatDamageActor?>? EntityLookup { get; set; }

	/// <summary>
	/// Gets or sets the callback invoked when local Meseta consumption triggers <c>0x007772BC</c>.
	/// </summary>
	public static Action<CombatDamageActor, int>? MesetaSpentHandler { get; set; }

	/// <summary>
	/// Gets or sets the optional positional sound effect handler invoked for critical hits and status ticks (<c>0x00814298</c>).
	/// </summary>
	public static Action<int, Vector3>? PositionalSoundHandler { get; set; }

	/// <summary>
	/// Resets PhysicalDamageCalculator hooks for test isolation.
	/// </summary>
	public static void ResetHooks()
	{
		SpecialPopupHandler = null;
		WeaponSoundHandler = null;
		EntityLookup = null;
		MesetaSpentHandler = null;
		PositionalSoundHandler = null;
	}

	internal static void PlayPositionalSound(int soundId, in Vector3 position)
	{
		if (PlayerItemHotbar.SoundPlayHandler is Func<int, float, int> sink)
		{
			Span<float> pos = [position.X, position.Y, position.Z];
			SoundSelection.Play(soundId, pos, 0, 0, sink);
		}
		PositionalSoundHandler?.Invoke(soundId, position);
	}

	/// <summary>
	/// Returns the physical shield dodge probability supplied by <paramref name="target"/>'s equipped shield (<c>0x00773A44</c>).
	/// </summary>
	/// <param name="target">The defending actor.</param>
	/// <returns>Physical dodge probability clamped to <c>[0.0, 1.0]</c>.</returns>
	[Original(0x00773A44)]
	public static double GetShieldPhysicalBlockChance(CombatDamageActor target)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (target.ShieldPhysicalDodgeStat <= 0)
			return 0.0;

		double chance = target.ShieldPhysicalDodgeStat * 0.009999999776482582;
		return chance > 1.0 ? 1.0 : chance;
	}

	/// <summary>
	/// Returns the dark/hell probability additive bonus supplied by <paramref name="attacker"/>'s equipped shield (<c>0x007770A0</c>).
	/// </summary>
	/// <param name="attacker">The attacking actor.</param>
	/// <returns>Shield dark bonus scaled by <c>0.01f</c>.</returns>
	[Original(0x007770A0)]
	public static double GetShieldDarkChance(CombatDamageActor attacker)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		if (attacker.ShieldDarkBoost <= 0)
			return 0.0;

		return attacker.ShieldDarkBoost * 0.009999999776482582;
	}

	/// <summary>
	/// Returns the weapon special proc multiplier supplied by <paramref name="attacker"/>'s equipped shield (<c>0x00777174</c>).
	/// </summary>
	/// <param name="attacker">The attacking actor.</param>
	/// <returns>Shield multiplier scaled by <c>0.01f</c>, or <c>1.0</c> if unboosted.</returns>
	[Original(0x00777174)]
	public static double GetShieldSpecialMultiplier(CombatDamageActor attacker)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		if (attacker.ShieldSpecialBoost <= 0)
			return 1.0;

		return attacker.ShieldSpecialBoost * 0.009999999776482582;
	}

	/// <summary>
	/// Evaluates weapon Shock proc probability against <paramref name="target"/> (<c>0x007770D0</c>).
	/// </summary>
	/// <param name="target">The defending actor (<c>this</c>).</param>
	/// <param name="attacker">The attacking actor (<c>a2</c>).</param>
	/// <param name="selfTarget">Secondary actor parameter (<c>a3</c>).</param>
	/// <param name="ignoredDamage">Unused stack parameter (<c>a4</c>).</param>
	/// <param name="shieldMultiplier">Shield boost multiplier (<c>a5</c>).</param>
	/// <returns><see langword="true"/> if Shock procs; otherwise <see langword="false"/>.</returns>
	[Original(0x007770D0)]
	public static bool TryProcWeaponShock(
		CombatDamageActor target,
		CombatDamageActor attacker,
		CombatDamageActor selfTarget,
		float ignoredDamage,
		float shieldMultiplier)
	{
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(selfTarget);

		float threshold;
		if (attacker.EntityId >= 0x1000 && selfTarget.EntityId < 0x1000)
		{
			double raw = target.ResistThunder / -100.0 + 0.75;
			threshold = raw < 0.0 ? 0.0f : (float)raw;
		}
		else
		{
			float baseRate = MagicDamageCalculator.DifficultyLevel == 3 ? 0.025f : 0.06666667f;
			threshold = baseRate * shieldMultiplier;
		}

		return MagicDamageCalculator.NextCombatRandomUnit(target) < threshold;
	}

	/// <summary>
	/// Evaluates weapon Freeze proc probability against <paramref name="target"/> (<c>0x007771A0</c>).
	/// </summary>
	/// <param name="target">The defending actor (<c>this</c>).</param>
	/// <param name="attacker">The attacking actor (<c>a2</c>).</param>
	/// <param name="selfTarget">Secondary actor parameter (<c>a3</c>).</param>
	/// <param name="baseChance">Weapon special chance (<c>a4</c>).</param>
	/// <param name="shieldMultiplier">Shield boost multiplier (<c>a5</c>).</param>
	/// <returns><see langword="true"/> if Freeze procs; otherwise <see langword="false"/>.</returns>
	[Original(0x007771A0)]
	public static bool TryProcWeaponFreeze(
		CombatDamageActor target,
		CombatDamageActor attacker,
		CombatDamageActor selfTarget,
		float baseChance,
		float shieldMultiplier)
	{
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(attacker);
		ArgumentNullException.ThrowIfNull(selfTarget);

		float threshold;
		if (attacker.EntityId is >= 0x1000 and < 0x4000 && selfTarget.EntityId < 0x1000)
		{
			double raw = target.ResistIce / -100.0 + 0.75;
			threshold = raw < 0.0 ? 0.0f : (float)raw;
		}
		else
		{
			float capped = MagicDamageCalculator.DifficultyLevel == 3 && baseChance > 0.2f
				? 0.2f
				: (baseChance > 0.4f ? 0.4f : baseChance);
			threshold = capped * shieldMultiplier;
		}

		return MagicDamageCalculator.NextCombatRandomUnit(target) < threshold;
	}

	/// <summary>
	/// Subtracts HP from <paramref name="actor"/> unless <see cref="CombatDamageActor.ActionState"/> is downed (<c>2</c>) (<c>0x00777270</c>).
	/// </summary>
	/// <param name="actor">The player actor taking self-damage.</param>
	/// <param name="amount">HP amount to subtract.</param>
	/// <returns><c>0</c> if already downed; otherwise the result of <see cref="MagicDamageCalculator.SubtractCurrentHp"/>.</returns>
	[Original(0x00777270)]
	public static int SubtractPlayerHpWhenAlive(CombatDamageActor actor, short amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (actor.ActionState == 2)
			return 0;

		return MagicDamageCalculator.SubtractCurrentHp(actor, amount) ? 1 : 0;
	}

	/// <summary>
	/// Broadcasts a Meseta consumption subcommand (<c>0xC7</c>, size 2 dwords) for <paramref name="actor"/> (<c>0x00777290</c>).
	/// </summary>
	/// <param name="actor">The player actor spending Meseta.</param>
	/// <param name="amount">Meseta amount spent.</param>
	[Original(0x00777290)]
	public static void SendMesetaSpendSubcommand(CombatDamageActor actor, int amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		byte[] packet = new byte[8];
		packet[0] = 0xC7;
		packet[1] = 0x02;
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), actor.EntityId);
		BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4, 4), amount);
		PlayerItemHotbar.DispatchSubcommand(packet);
	}

	/// <summary>
	/// Deducts <paramref name="amount"/> Meseta from <paramref name="actor"/> when sufficient balance exists (<c>0x007772BC</c>).
	/// </summary>
	/// <param name="actor">The paying actor.</param>
	/// <param name="amount">Meseta cost.</param>
	/// <returns><see langword="true"/> if paid; otherwise <see langword="false"/>.</returns>
	[Original(0x007772BC)]
	public static bool TrySpendMeseta(CombatDamageActor actor, int amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (actor.Meseta < amount)
			return false;

		actor.Meseta -= amount;
		MesetaSpentHandler?.Invoke(actor, amount);
		return true;
	}

	/// <summary>
	/// Broadcasts an EXP steal notification subcommand (<c>0xC6</c>) for <paramref name="attacker"/> hitting <paramref name="targetEntityId"/> (<c>0x007772E4</c>).
	/// </summary>
	/// <param name="attacker">The attacking player actor.</param>
	/// <param name="targetEntityId">Defending enemy entity id.</param>
	/// <param name="targetGroupId">Defending enemy subtype/group id.</param>
	[Original(0x007772E4)]
	public static void SendMasterExpSubcommand(CombatDamageActor attacker, ushort targetEntityId, ushort targetGroupId)
	{
		ArgumentNullException.ThrowIfNull(attacker);
		byte[] packet = new byte[8];
		packet[0] = 0xC6;
		packet[1] = 0x02;
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), attacker.EntityId);
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), targetEntityId);
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), targetGroupId);
		PlayerItemHotbar.DispatchSubcommand(packet);
	}

	/// <summary>
	/// Adds <paramref name="amount"/> to <paramref name="actor"/>'s TP without exceeding <see cref="CombatDamageActor.MaxTp"/> (<c>0x00777368</c>).
	/// </summary>
	/// <param name="actor">The actor gaining TP.</param>
	/// <param name="amount">TP delta.</param>
	/// <returns><see langword="true"/> if TP stayed within cap; otherwise <see langword="false"/>.</returns>
	[Original(0x00777368)]
	public static bool AddCurrentTp(CombatDamageActor actor, short amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		short next = unchecked((short)(actor.CurrentTp + amount));
		if (next <= actor.MaxTp)
		{
			actor.CurrentTp = next;
			return true;
		}

		actor.CurrentTp = actor.MaxTp;
		return false;
	}

	/// <summary>
	/// Subtracts <paramref name="amount"/> from <paramref name="actor"/>'s TP, clamping at <c>0</c> (<c>0x007773A0</c>).
	/// </summary>
	/// <param name="actor">The actor losing TP.</param>
	/// <param name="amount">TP delta.</param>
	/// <returns><see langword="true"/> if TP stayed non-negative; otherwise <see langword="false"/>.</returns>
	[Original(0x007773A0)]
	public static bool SubtractCurrentTp(CombatDamageActor actor, short amount)
	{
		ArgumentNullException.ThrowIfNull(actor);
		short remaining = unchecked((short)(actor.CurrentTp - amount));
		if (remaining < 0)
		{
			actor.CurrentTp = 0;
			return false;
		}

		actor.CurrentTp = remaining;
		return true;
	}

	/// <summary>
	/// Spawns a floating <c>"EXP"</c> popup when the actor is visible and non-local-player (<c>0x0077731C</c>).
	/// </summary>
	[Original(0x0077731C)]
	public static void SpawnExpNumberPopup(CombatDamageActor target, in Vector3 position, int size, short expAmount) =>
		EmitEntityTextPopup(target, position, 0xFFFF00FFu, size, "EXP", expAmount, requireNonLocal: true);

	/// <summary>
	/// Spawns a floating <c>"HP"</c> popup when visible (<c>0x00779F3C</c>).
	/// </summary>
	[Original(0x00779F3C)]
	public static void SpawnHpNumberPopup(CombatDamageActor target, in Vector3 position, int size, short hpAmount) =>
		EmitEntityTextPopup(target, position, 0xFF00FF00u, size, "HP", hpAmount, requireNonLocal: false);

	/// <summary>
	/// Spawns a floating <c>"TP"</c> popup when visible (<c>0x00779F80</c>).
	/// </summary>
	[Original(0x00779F80)]
	public static void SpawnTpNumberPopup(CombatDamageActor target, in Vector3 position, int size, short tpAmount) =>
		EmitEntityTextPopup(target, position, 0xFF00AAFFu, size, "TP", tpAmount, requireNonLocal: false);

	/// <summary>
	/// Spawns a red <c>"Miss"</c> floating popup when visible and permitted in Battle Mode (<c>0x00777450</c>).
	/// </summary>
	[Original(0x00777450)]
	public static void SpawnMissPopup(CombatDamageActor target, in Vector3 position)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((target.StateFlags & 0x2000000u) != 0 || target.ActionState == 1)
			return;

		if (TechniqueStatCalculator.BattleModeFlag != 0 && target.EntityId < 0x1000)
			return;

		SpecialPopupHandler?.Invoke(position, 0xFFFF0000u, 20, "Miss", 0, target.EntityId);
	}

	/// <summary>
	/// Broadcasts a zero-HP death-sync subcommand (<c>0x2F</c>) when the victim is alive and attacker is an active player (<c>0x00693348</c>).
	/// </summary>
	[Original(0x00693348)]
	public static void SendDeathHpSyncIfAlive(ushort targetId, ushort attackerId, short currentHp)
	{
		CombatDamageActor? target = EntityLookup?.Invoke(targetId);
		if (target is not null && target.ActionState == 2)
			return;

		CombatDamageActor? attacker = EntityLookup?.Invoke(attackerId);
		if (attacker is not null && attacker.ActionState != 1)
			return;

		byte[] packet = new byte[12];
		packet[0] = 0x2F;
		packet[1] = 0x03;
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), targetId);
		BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4, 4), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8, 2), attackerId);
		BinaryPrimitives.WriteInt16LittleEndian(packet.AsSpan(10, 2), currentHp);
		PlayerItemHotbar.DispatchSubcommand(packet);
	}

	/// <summary>
	/// Dispatches equipped weapon hit sound effects when hit occurs in an active gameplay operation mode (<c>0x005CE89C</c>).
	/// </summary>
	[Original(0x005CE89C)]
	public static void PlayWeaponHitSound(CombatDamageActor? attacker, CombatDamageActor? target, in Vector3 position, int mode)
	{
		if (attacker is null && target is null)
			return;

		if (attacker is null || attacker.EntityId >= 12 || !PlayerItemHotbar.IsActiveGameplayOperationMode())
			return;

		InventoryItemData? weapon = PlayerStatusController.GetEquipmentSlot(attacker.EquippedItems, 6);
		if (weapon is null || weapon.Category != 0)
			return;

		if ((weapon.EquipmentFlags & 0x400020u) != 0)
		{
			PlayFlaggedWeaponHitSound(attacker, target, position, mode, 0);
			return;
		}

		byte soundCategory = GetWeaponSoundCategory(weapon);
		if (soundCategory < 0x29)
			WeaponSoundHandler?.Invoke(target, attacker, position, soundCategory, false);
	}

	/// <summary>
	/// Invokes the flagged special-weapon sound table (<c>0x0068CB90</c>) when <paramref name="suppress"/> is zero (<c>0x005CE95C</c>).
	/// </summary>
	[Original(0x005CE95C)]
	public static void PlayFlaggedWeaponHitSound(CombatDamageActor? attacker, CombatDamageActor? target, in Vector3 position, int mode, int suppress)
	{
		if (suppress == 0)
			WeaponSoundHandler?.Invoke(target, attacker, position, -1, true);
	}

	/// <summary>
	/// Returns the equipped weapon's sound category byte (<c>0x005E952C</c>).
	/// </summary>
	[Original(0x005E952C)]
	public static byte GetWeaponSoundCategory(InventoryItemData weapon)
	{
		ArgumentNullException.ThrowIfNull(weapon);
		return weapon.WeaponSoundCategory;
	}

	/// <summary>
	/// Evaluates standard/heavy melee or ranged physical damage across struck hitboxes on <paramref name="target"/> (<c>0x007732B8</c>).
	/// </summary>
	/// <param name="target">Defending combat actor containing <see cref="CombatDamageActor.Hitboxes"/>.</param>
	/// <param name="attacker">Attacking combat actor.</param>
	/// <param name="comboMultiplier">Attack type multiplier (e.g. <c>1.0f</c> normal, <c>1.89f</c> heavy).</param>
	/// <returns>Total physical HP damage dealt across struck hitboxes.</returns>
	[Original(0x007732B8)]
	public static double ApplyPhysicalAttackDamage(CombatDamageActor target, CombatDamageActor? attacker, float comboMultiplier = 1.0f)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is null || attacker.EntityId == ushort.MaxValue || (target.StateFlags & 0x800u) != 0)
			return 0.0;

		if ((target.StateFlags & 0x4000000u) != 0 && (target.StateFlags & 0x2000000u) == 0)
		{
			EmitZeroMissPopup(target, target.DefaultHitOrigin);
			return 0.0;
		}

		if (target.EntityId < 0x1000)
		{
			double dodgeChance = GetShieldPhysicalBlockChance(target);
			if (dodgeChance > 0.0 && MagicDamageCalculator.NextCombatRandomUnit(target) < dodgeChance)
			{
				if (target.ActionState != 2)
					MagicDamageCalculator.SpawnResistNumberPopup(target, target.DefaultHitOrigin);
				target.StateFlags |= 0x100u;
				return 0.0;
			}
		}

		MagicDamageCalculator.RecordAttackerIfPresent(target, attacker);
		bool observedOnly = target.ActionState == 2 || (attacker.ActionState == 2 && (target.ActionState != 1 || attacker.PvpStatusOverride == 0));

		double basePower = ComputePhysicalAttackPower(target, attacker);
		double totalDamage = 0.0;

		foreach (CombatHitboxEntry hb in target.Hitboxes)
		{
			if ((hb.HitFlags & 0x4000000u) == 0)
				continue;

			hb.HitFlags &= ~0x4000000u;
			double rawDmg = target.Dfp * (-0.20000000298023224) + basePower - hb.PartDefenseOffset;
			if (rawDmg < 0.0)
			{
				EmitZeroMissPopup(target, hb.Origin);
				continue;
			}

			float hitDmg = (float)rawDmg * comboMultiplier;
			if ((target.StateFlags & 0x2000000u) == 0)
			{
				double critRoll = MagicDamageCalculator.NextCombatRandomUnit(target) * (attacker.EntityId >= 0x1000 ? 200.0 : 500.0);
				double luckCap = attacker.Luck > 100.0 ? 100.0 : attacker.Luck;
				if (luckCap < critRoll)
				{
					EffectSpawn.CreateHitBeamRecord(hb.Origin);
				}
				else
				{
					EffectSpawn.CreateCriticalHitRecord(hb.Origin);
					PlayPositionalSound(66, hb.Origin);
					hitDmg *= 1.5f;
				}

				if ((target.StateFlags & 0x2000000u) == 0)
					MagicDamageCalculator.SpawnHitImpactEffects(target, hb.Origin);

				MagicDamageCalculator.SpawnDamageNumberPopup(target, hb.Origin, unchecked((short)(int)hitDmg));
			}

			totalDamage += hitDmg;
		}

		if (totalDamage < 1.0)
		{
			target.StateFlags |= 0x100u;
			return 0.0;
		}

		target.StateFlags |= 0x200u;
		MagicDamageCalculator.CheckKnockdownThreshold(target, (float)totalDamage);
		int finalIntDamage = (int)totalDamage;

		if (!observedOnly)
		{
			MagicDamageCalculator.SubtractCurrentHp(target, unchecked((short)finalIntDamage));
			if (target.CurrentHp <= 0)
				target.StateFlags |= 0x800u;
			target.OnPostHit?.Invoke(0);
		}

		if (target.ActionState == 1)
		{
			double recoil = MagicDamageCalculator.ComputeRecoilCooldown(target, (int)(totalDamage * 20.0));
			target.OnPlayerRecoil?.Invoke((float)recoil);
		}

		MagicDamageCalculator.TryApplyBattleDamageScore(target, attacker, finalIntDamage);
		return totalDamage;
	}

	private static double ComputePhysicalAttackPower(CombatDamageActor target, CombatDamageActor attacker)
	{
		const double Hundredth = 0.009999999776482582;
		const double Fifth = 0.20000000298023224;

		double atpRand = MagicDamageCalculator.NextCombatRandomUnit(target);
		double bodyAtp = (atpRand * attacker.AtpRange + attacker.AtpMin) * Fifth;
		double weaponAtp = Fifth * attacker.WeaponBaseAtp;

		int targetAttrKind = target.HitImpactKind switch
		{
			1 => 1,
			2 => 2,
			4 => 3,
			8 => 4,
			_ => 0,
		};
		for (int i = 0; i < 3; i++)
		{
			var (kind, pct) = attacker.WeaponAttributes[i];
			if (targetAttrKind != 0 && kind == targetAttrKind)
				weaponAtp *= pct * Hundredth + 1.0;
		}

		double elemBonus =
			attacker.WeaponElementFire * ((100 - target.ResistFire) * Hundredth)
			+ attacker.WeaponElementThunder * ((100 - target.ResistThunder) * Hundredth)
			+ attacker.WeaponElementIce * ((100 - target.ResistIce) * Hundredth)
			+ attacker.WeaponElementDark * ((100 - target.ResistDark) * Hundredth)
			+ attacker.WeaponElementLight * ((100 - target.ResistLight) * Hundredth);

		return bodyAtp + weaponAtp + elemBonus;
	}

	private static void EmitZeroMissPopup(CombatDamageActor target, in Vector3 position)
	{
		if ((target.StateFlags & 0x2000000u) == 0 && target.ActionState != 1
			&& (TechniqueStatCalculator.BattleModeFlag == 0 || target.EntityId >= 0x1000))
		{
			MagicDamageCalculator.DamagePopupHandler?.Invoke(position, 0xFFFFFFFFu, 20, 0, false);
		}
	}

	/// <summary>
	/// Finds the index of the first visible hitbox on <paramref name="target"/> inside <paramref name="attacker"/>'s melee reach and cone (<c>0x00772C08</c>).
	/// </summary>
	/// <param name="target">Defending combat actor.</param>
	/// <param name="unusedParam">Unused <c>EDX</c> fastcall register slot.</param>
	/// <param name="attacker">Attacking actor supplying world position, yaw, weapon range, and cone half-angle.</param>
	/// <returns>Zero-based hitbox index, or <c>-1</c> if none intersect.</returns>
	[Original(0x00772C08)]
	public static int FindHitboxInMeleeCone(CombatDamageActor target, int unusedParam, CombatDamageActor? attacker) =>
		FindHitboxIndexInCone(target, attacker);

	/// <summary>
	/// Evaluates whether <paramref name="attacker"/>'s melee swing intersects any hitbox on <paramref name="target"/> and dispatches confirmation (<c>0x00772E60</c>).
	/// </summary>
	/// <param name="target">Defending combat actor.</param>
	/// <param name="unusedParam">Unused <c>EDX</c> fastcall register slot.</param>
	/// <param name="attacker">Attacking combat actor.</param>
	/// <param name="extraParam">Extra hit parameter forwarded to confirmation handler (<c>vtable + 108</c>).</param>
	/// <returns><see langword="true"/> when a hitbox matched and confirmed; otherwise <see langword="false"/>.</returns>
	[Original(0x00772E60)]
	public static bool TryTriggerMeleeHitboxHit(CombatDamageActor target, int unusedParam, CombatDamageActor? attacker, int extraParam = 0)
	{
		int hitIdx = FindHitboxIndexInCone(target, attacker);
		return hitIdx >= 0 && (target.OnConfirmMeleeHit?.Invoke(attacker!, hitIdx, extraParam) ?? false);
	}

	/// <summary>
	/// Evaluates full physical hit/evade accuracy between <paramref name="attacker"/> and <paramref name="target"/> hitbox <paramref name="hitbox"/> (<c>0x007730EC</c>).
	/// </summary>
	/// <param name="target">Defending actor.</param>
	/// <param name="attacker">Attacking actor.</param>
	/// <param name="hitbox">Target hitbox entry to flag (<c>0x4000000</c>) on hit and emit miss text on miss.</param>
	/// <param name="overrideOrigin">Optional attacker origin used for ranged XZ distance penalty calculation.</param>
	/// <param name="ataScale">Attack ATA scaling factor (e.g. normal/heavy/special multiplier).</param>
	/// <returns><see langword="true"/> on hit; otherwise <see langword="false"/>.</returns>
	[Original(0x007730EC)]
	public static bool EvaluatePhysicalAccuracyCheck(
		CombatDamageActor target,
		CombatDamageActor? attacker,
		CombatHitboxEntry? hitbox,
		in Vector3? overrideOrigin = null,
		float ataScale = 1.0f)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is null || hitbox is null || (target.StateFlags & 0x4000000u) != 0)
			return false;

		float chance = (float)((attacker.Ata * ataScale + target.Evp * -0.20000000298023224) * 0.009999999776482582);
		if (attacker.ShieldIgnoreRangePenalty == 0 && (attacker.HitImpactKind & 0x20u) == 0)
		{
			Vector3 refPos = overrideOrigin ?? attacker.Position;
			double dx = hitbox.Origin.X - refPos.X;
			double dz = hitbox.Origin.Z - refPos.Z;
			double dist = FloatingPointMath.SquareRoot((float)(dx * dx + dz * dz));
			chance -= (float)(dist * 0.009999999776482582 * 0.3333333432674408);
		}

		if (chance > 0.0f && MagicDamageCalculator.NextCombatRandomUnit(target) <= chance)
		{
			hitbox.HitFlags |= 0x4000000u;
			MagicDamageCalculator.RecordAttackerIfPresent(target, attacker);
			target.HitReactionFlags |= 2u;
			return true;
		}

		target.StateFlags |= 0x100u;
		SpawnMissPopup(target, hitbox.Origin);
		return false;
	}

	/// <summary>
	/// Evaluates a simple accuracy check against <paramref name="target"/> using <paramref name="ataScale"/> (<c>0x00777664</c>).
	/// </summary>
	[Original(0x00777664)]
	public static bool EvaluateSimpleAccuracyCheck(CombatDamageActor target, CombatDamageActor? attacker, float ataScale = 1.0f)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is null)
			return false;

		double raw = (target.Evp * -0.20000000298023224 + attacker.Ata * ataScale) * 0.009999999776482582;
		if (raw <= 0.0)
			return false;

		return MagicDamageCalculator.NextCombatRandomUnit(target) <= (float)raw;
	}

	/// <summary>
	/// Evaluates hitbox confirmation via virtual slot <c>+112</c> and spawns a Miss popup on failure (<c>0x0077758C</c>).
	/// </summary>
	[Original(0x0077758C)]
	public static bool TryEvaluateHitboxHit(CombatDamageActor target, CombatDamageActor? attacker, int hitboxIndex, int extraParam = 0)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (target.OnEvaluateHitbox?.Invoke(attacker, hitboxIndex, extraParam) ?? false)
			return true;

		SpawnHitboxMissPopup(target, hitboxIndex);
		return false;
	}

	/// <summary>
	/// Emits a Miss popup at <paramref name="target"/> hitbox <paramref name="hitboxIndex"/> (<c>0x007775C4</c>).
	/// </summary>
	[Original(0x007775C4)]
	public static void SpawnHitboxMissPopup(CombatDamageActor target, int hitboxIndex)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((uint)hitboxIndex < (uint)target.Hitboxes.Count)
			SpawnMissPopup(target, target.Hitboxes[hitboxIndex].Origin);
	}

	/// <summary>
	/// Marks <paramref name="hitboxIndex"/> as struck when <see cref="CombatDamageActor.OnEvaluateAttackHit"/> succeeds (<c>0x007775EC</c>).
	/// </summary>
	[Original(0x007775EC)]
	public static bool MarkHitboxStruck(CombatDamageActor target, CombatDamageActor? attacker, int hitboxIndex, int extraParam = 0)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is null || (target.StateFlags & 0x4000800u) != 0)
			return false;

		if (target.OnEvaluateAttackHit?.Invoke(attacker, extraParam) ?? false)
		{
			if ((uint)hitboxIndex < (uint)target.Hitboxes.Count)
				target.Hitboxes[hitboxIndex].HitFlags |= 0x4000000u;
			target.HitReactionFlags |= 1u;
			return true;
		}

		target.StateFlags |= 0x100u;
		return false;
	}

	private static int FindHitboxIndexInCone(CombatDamageActor target, CombatDamageActor? attacker)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is null || target.Hitboxes.Count == 0)
			return -1;

		Matrix4x4 transform = Matrix4x4.Identity
			.Translate(new Vector3(-attacker.Position.X, -attacker.Position.Y, -attacker.Position.Z))
			.Translate(target.Position)
			.RotateY(target.Yaw);

		for (int i = 0; i < target.Hitboxes.Count; i++)
		{
			CombatHitboxEntry hb = target.Hitboxes[i];
			if ((hb.HitFlags & 0x2000000u) != 0)
				continue;

			Vector3 rel = transform.TransformPosition(hb.LocalCenter);
			double radSum = hb.Radius + attacker.WeaponHitRange;
			float distSq = rel.X * rel.X + rel.Z * rel.Z;
			float maxSq = (float)(radSum * radSum);
			int angleTurn = (int)(Math.Atan2(rel.X, rel.Z) * 65536.0 / 6.283184051513672);
			int angleDelta = Angle.Difference(unchecked((ushort)attacker.Yaw), unchecked((ushort)angleTurn));

			if (distSq < maxSq && angleDelta < attacker.WeaponHitConeAngle)
				return i;
		}

		return -1;
	}

	/// <summary>
	/// Resolves weapon special-attack effects (<c>SpecialKind 1..13</c>) on <paramref name="target"/> hit by <paramref name="attacker"/> (<c>0x007753B4</c>).
	/// </summary>
	/// <param name="target">Defending combat actor.</param>
	/// <param name="attacker">Attacking combat actor carrying <see cref="CombatDamageActor.SpecialKind"/> and <see cref="CombatDamageActor.SpecialPower"/>.</param>
	/// <param name="hitSource">Optional collision descriptor whose <c>0x4000000</c> flag is cleared on miss/immunity.</param>
	/// <returns>Floating-point HP/TP damage value dealt (or <c>0.0</c> for pure status/resource specials).</returns>
	[Original(0x007753B4)]
	public static double ApplyWeaponSpecialDamage(CombatDamageActor target, CombatDamageActor? attacker, CombatHitSource? hitSource = null)
	{
		ArgumentNullException.ThrowIfNull(target);
		if (attacker is null || attacker.EntityId == ushort.MaxValue)
			return 0.0;

		Vector3 hitPos = hitSource is not null ? hitSource.Origin : target.DefaultHitOrigin;
		int specialKind = attacker.SpecialKind;
		int power = attacker.SpecialPower;

		if (IsGuaranteedMiss(target, hitSource))
		{
			HandleMissBySpecialKind(target, specialKind, hitSource, hitPos);
			return 0.0;
		}

		MagicDamageCalculator.RecordAttackerIfPresent(target, attacker);
		bool observedOnly = target.ActionState == 2 || (attacker.ActionState == 2 && (target.ActionState != 1 || attacker.PvpStatusOverride == 0));

		if (MagicDamageCalculator.DifficultyLevel == 3 && target.RecordedAttackerId < 0x1000 && (attacker.HitImpactKind & 4) != 0 && specialKind is not (9 or 10 or 11))
			power = unchecked((short)(power + 30));

		double randUnit = MagicDamageCalculator.NextCombatRandomUnit(target);
		double weaponScale = GetWeaponSpecialScale(target, attacker);
		double resultDamage = 0.0;
		int finalIntDamage = 0;

		switch (specialKind)
		{
			case 1: // Draw / Drain / Soul / Gush (HP drain)
				resultDamage = ApplyDrainSpecial(target, attacker, hitPos, power, weaponScale, isTpDrain: false, out finalIntDamage);
				break;

			case 2: // Heart / Mind / Soul / Geist (TP drain)
				if ((attacker.HitImpactKind & 4) != 0)
				{
					ClearHitSourceMissFlag(hitSource);
					resultDamage = 0.0;
					finalIntDamage = 0;
					EmitFinalSpecialCommon(target, attacker, hitPos, finalIntDamage, setDeadFlag: false);
				}
				else
				{
					resultDamage = ApplyDrainSpecial(target, attacker, hitPos, power, weaponScale, isTpDrain: true, out finalIntDamage);
				}
				break;

			case 3: // Masters / Lord's / King's (EXP steal)
				ApplyMasterExpSpecial(target, attacker, hitSource, hitPos, power, weaponScale, observedOnly, out resultDamage, out finalIntDamage);
				break;

			case 4: // Charge (200 Meseta sacrifice)
				ApplyChargeSpecial(target, attacker, hitSource, hitPos, observedOnly);
				break;

			case 5: // Spirit (20% TP sacrifice)
				ApplySpiritSpecial(target, attacker, hitSource, hitPos);
				break;

			case 6: // Berserk (25% HP sacrifice)
				ApplyBerserkSpecial(target, attacker, hitSource, hitPos);
				break;

			case 7: // Ice / Frost / Freeze / Blizzard
				ApplyFreezeSpecial(target, attacker, hitSource, hitPos, power, weaponScale, observedOnly);
				break;

			case 8: // Bind / Hold / Seize / Arrest
				ApplyBindSpecial(target, attacker, hitSource, hitPos, power, weaponScale, randUnit, observedOnly);
				break;

			case 9: // Heat / Fire / Flame / Burning
			case 10: // Shock / Thunder / Storm / Tempest
				ApplyElementalDamageSpecial(target, attacker, hitSource, hitPos, power, observedOnly, isShock: specialKind == 10, out resultDamage, out finalIntDamage);
				break;

			case 11: // Dim / Shadow / Dark / Hell
				ApplyDarkKillSpecial(target, attacker, hitSource, hitPos, power, weaponScale, randUnit, observedOnly);
				break;

			case 12: // Panic / Riot / Havoc / Chaos
				ApplyChaosSpecial(target, attacker, hitSource, hitPos, power, weaponScale, randUnit);
				break;

			case 13: // Devil's / Demon's (HP percentage reduction)
				ApplyDevilsSpecial(target, attacker, hitSource, hitPos, power, weaponScale, randUnit, observedOnly, out resultDamage, out finalIntDamage);
				break;

			default:
				break;
		}

		if (!observedOnly)
			target.OnPostHit?.Invoke(0);

		if (target.ActionState == 1)
		{
			double recoil = MagicDamageCalculator.ComputeRecoilCooldown(target, (int)(resultDamage * 20.0));
			target.OnPlayerRecoil?.Invoke((float)recoil);
		}

		MagicDamageCalculator.TryApplyBattleDamageScore(target, attacker, finalIntDamage);
		return resultDamage;
	}

	private static bool IsGuaranteedMiss(CombatDamageActor target, CombatHitSource? hitSource) =>
		(hitSource is not null && (hitSource.HitFlags & 0x2000000u) != 0) || (target.StateFlags & 0x4000000u) != 0;

	private static void ClearHitSourceMissFlag(CombatHitSource? hitSource)
	{
		if (hitSource is not null)
			hitSource.HitFlags &= ~0x4000000u;
	}

	private static void HandleMissBySpecialKind(CombatDamageActor target, int specialKind, CombatHitSource? hitSource, in Vector3 hitPos)
	{
		switch (specialKind)
		{
			case 1:
			case 2:
			case 5:
			case 6:
			case 7:
			case 9:
			case 10:
				if ((target.StateFlags & 0x2000000u) == 0 && target.ActionState != 1
					&& (TechniqueStatCalculator.BattleModeFlag == 0 || target.EntityId >= 0x1000))
				{
					MagicDamageCalculator.DamagePopupHandler?.Invoke(hitPos, 0xFFFFFFFFu, 20, 0, false);
				}
				break;

			case 3:
			case 4:
			case 8:
			case 11:
			case 12:
			case 13:
				SpawnMissPopup(target, hitPos);
				break;
		}
		ClearHitSourceMissFlag(hitSource);
	}

	private static double GetWeaponSpecialScale(CombatDamageActor target, CombatDamageActor attacker)
	{
		if (target.RecordedAttackerId >= 0x1000)
			return 1.0;

		InventoryItemData? weapon = PlayerStatusController.GetEquipmentSlot(attacker.EquippedItems, 6);
		if (weapon is null)
			return 1.0;

		return weapon.SubType switch
		{
			>= 2 and <= 4 => 0.5,
			5 or 8 or 9 => 0.33000001311302185,
			_ => 1.0,
		};
	}

	private static double ApplyDrainSpecial(
		CombatDamageActor target,
		CombatDamageActor attacker,
		in Vector3 hitPos,
		int power,
		double weaponScale,
		bool isTpDrain,
		out int finalIntDamage)
	{
		double rawAmount = (isTpDrain ? attacker.MaxTp : target.CurrentHp) * power * 0.009999999776482582;
		double cap = (MagicDamageCalculator.DifficultyLevel + 1) * (isTpDrain ? 25.0 : 30.0);
		double amount = (rawAmount > cap ? cap : rawAmount) * weaponScale;
		if (amount < 1.0)
			amount = 1.0;

		int intAmount = (int)amount;
		short shortAmount = unchecked((short)intAmount);
		finalIntDamage = intAmount;

		byte drainMode = isTpDrain ? (byte)4 : (byte)3;
		byte healMode = isTpDrain ? (byte)1 : (byte)0;

		bool battle = TechniqueStatCalculator.BattleModeFlag != 0;
		if (battle && target.ActionState == 1 && attacker.ActionState == 2)
		{
			SendDrainSubcommand(attacker.EntityId, target.RecordedAttackerId, drainMode, intAmount);
			SendDrainSubcommand(target.EntityId, target.RecordedAttackerId, healMode, intAmount);
			target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialFlashConstBits));
			return FinishDrainTarget(target, hitPos, amount, intAmount, checkDead: !isTpDrain);
		}

		if (battle && target.ActionState == 2 && attacker.EntityId < 0x1000)
			return FinishDrainTarget(target, hitPos, amount, intAmount, checkDead: !isTpDrain);

		if (attacker.ActionState == 1)
		{
			SendDrainSubcommand(attacker.EntityId, target.RecordedAttackerId, drainMode, intAmount);
			if (isTpDrain)
			{
				SpawnTpNumberPopup(target, hitPos, 10, shortAmount);
				SubtractCurrentTp(target, shortAmount);
			}
			else
			{
				SpawnHpNumberPopup(target, hitPos, 10, shortAmount);
				MagicDamageCalculator.SubtractCurrentHp(target, shortAmount);
			}
		}
		else if (attacker.ActionState != 2)
		{
			if (isTpDrain)
			{
				AddCurrentTp(attacker, shortAmount);
				PlayWeaponHitSound(attacker, target, hitPos, 1);
				SubtractCurrentTp(target, shortAmount);
			}
			else
			{
				MagicDamageCalculator.AddCurrentHp(attacker, shortAmount);
				PlayWeaponHitSound(attacker, target, hitPos, 1);
				MagicDamageCalculator.SubtractCurrentHp(target, shortAmount);
			}
		}

		target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialFlashConstBits));
		return FinishDrainTarget(target, hitPos, amount, intAmount, checkDead: !isTpDrain);
	}

	private static double FinishDrainTarget(CombatDamageActor target, in Vector3 hitPos, double amount, int intAmount, bool checkDead)
	{
		bool dead = checkDead && MagicDamageCalculator.ClampCurrentHp(target) <= 0;
		EmitFinalSpecialCommon(target, target, hitPos, intAmount, dead);
		return amount;
	}

	private static void EmitFinalSpecialCommon(CombatDamageActor target, CombatDamageActor attacker, in Vector3 hitPos, int intAmount, bool setDeadFlag)
	{
		target.StateFlags |= setDeadFlag ? 0xA00u : 0x200u;
		if ((target.StateFlags & 0x2000000u) == 0)
			EffectSpawn.CreateHitBeamRecord(hitPos);
	}

	private static void ApplyMasterExpSpecial(
		CombatDamageActor target,
		CombatDamageActor attacker,
		CombatHitSource? hitSource,
		in Vector3 hitPos,
		int power,
		double weaponScale,
		bool observedOnly,
		out double resultDamage,
		out int finalIntDamage)
	{
		double flashCheck = target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialFlashConstBits)) ?? 1.0;
		if (PlayerItemHotbar.IsCurrentOperationModeCategory11() || target.EntityId < 0x1000)
		{
			resultDamage = 0.0;
			finalIntDamage = 0;
			if (PlayerItemHotbar.IsCurrentOperationModeCategory11())
				ClearHitSourceMissFlag(hitSource);
			return;
		}

		int rewardBase = ChallengeModeManager.EpisodeModeFlag == 1 ? 13 * target.ExpReward : 10 * target.ExpReward;
		double rawExp = (rewardBase / 10) * (double)power * 0.009999999776482582;
		double cap = (MagicDamageCalculator.DifficultyLevel + 1) * 20.0;
		double scaled = (rawExp > cap ? cap : rawExp) * weaponScale;
		if (scaled < 1.0)
			scaled = 1.0;

		if (flashCheck < 1.0)
		{
			resultDamage = 0.0;
			finalIntDamage = 0;
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
			target.StateFlags |= 0x200u;
			return;
		}

		resultDamage = scaled;
		finalIntDamage = (int)scaled;
		if (!observedOnly)
		{
			if (target.ActionState == 1)
				target.OnGainExp?.Invoke(finalIntDamage);
			if (attacker.ActionState == 1)
				SendMasterExpSubcommand(attacker, target.EntityId, target.EnemySubId);
		}

		target.StateFlags |= 0x200u;
		if (!observedOnly)
		{
			PlayWeaponHitSound(attacker, target, hitPos, 1);
			if ((target.StateFlags & 0x2000000u) == 0)
			{
				EffectSpawn.CreateHitBeamRecord(hitPos);
				SpawnExpNumberPopup(target, hitPos, 10, unchecked((short)finalIntDamage));
			}
		}
		target.StateFlags |= 0x200u;
	}

	private static void ApplyChargeSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos, bool observedOnly)
	{
		if ((target.StateFlags & 0x2000000u) == 0)
			PlayWeaponHitSound(attacker, target, hitPos, 1);

		if (attacker.Meseta < 200.0)
		{
			target.StateFlags |= 0x100u;
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
			return;
		}

		if (TechniqueStatCalculator.BattleModeFlag != 0)
		{
			if (target.ActionState == 1 && attacker.ActionState == 2)
			{
				SendDrainSubcommand(attacker.EntityId, target.RecordedAttackerId, 2, 200);
				target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
				return;
			}
			if (target.ActionState == 2 && attacker.EntityId < 0x1000)
				return;
		}
		else if (observedOnly)
		{
			target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
			return;
		}

		if (attacker.ActionState == 1)
			SendMesetaSpendSubcommand(attacker, 200);
		TrySpendMeseta(attacker, 200);
		if ((attacker.StateFlags & 0x2000000u) == 0)
		{
			int size = attacker.ActionState == 1 ? 40 : 20;
			SpecialPopupHandler?.Invoke(hitPos, 0xFFFFFF00u, size, "Meseta", -200, attacker.EntityId);
		}
		target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
	}

	private static void ApplySpiritSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos)
	{
		if ((target.StateFlags & 0x2000000u) == 0)
			PlayWeaponHitSound(attacker, target, hitPos, 1);

		double tp = attacker.CurrentTp;
		double cost = 0.20000000298023224 * tp;
		if (tp < 10.0)
		{
			target.StateFlags |= 0x100u;
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
			return;
		}

		if (TechniqueStatCalculator.BattleModeFlag != 0)
		{
			if (target.ActionState == 1 && attacker.ActionState == 2)
			{
				SendDrainSubcommand(attacker.EntityId, target.RecordedAttackerId, 1, (int)cost);
				target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
				return;
			}
			if (target.ActionState == 2 && attacker.EntityId < 0x1000)
				return;
		}

		SubtractCurrentTp(attacker, unchecked((short)(int)cost));
		target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
	}

	private static void ApplyBerserkSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos)
	{
		if ((target.StateFlags & 0x2000000u) == 0)
			PlayWeaponHitSound(attacker, target, hitPos, 1);

		double hp = attacker.CurrentHp;
		double cost = 0.25 * hp;
		if (hp <= 1.0)
		{
			target.StateFlags |= 0x100u;
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
			return;
		}

		if (TechniqueStatCalculator.BattleModeFlag != 0)
		{
			if (target.ActionState == 1 && attacker.ActionState == 2)
			{
				SendDrainSubcommand(attacker.EntityId, target.RecordedAttackerId, 0, (int)cost);
				target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
				return;
			}
			if (target.ActionState == 2 && attacker.EntityId < 0x1000)
				return;

			MagicDamageCalculator.SubtractCurrentHp(attacker, unchecked((short)(int)cost));
		}
		else
		{
			SubtractPlayerHpWhenAlive(attacker, unchecked((short)(int)cost));
			if (attacker.ActionState == 1)
				SendDeathHpSyncIfAlive(attacker.EntityId, attacker.EntityId, attacker.CurrentHp);
		}

		target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialDarkFlashBits));
	}

	private static void ApplyFreezeSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos, int power, double weaponScale, bool observedOnly)
	{
		float chance = ComputeStatusProcChance(target, power, weaponScale);
		float shieldMult = (float)GetShieldSpecialMultiplier(attacker);
		if (TryProcWeaponFreeze(target, attacker, target, chance, shieldMult))
		{
			if ((target.StateFlags & 0x2000000u) == 0)
			{
				EffectSpawn.CreateHitBeamRecord(hitPos);
				PlayWeaponHitSound(attacker, target, hitPos, 1);
			}
			if (!observedOnly)
			{
				target.OnApplyFreeze?.Invoke(null);
				target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialFlashConstBits));
			}
		}
		else
		{
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
		}
	}

	private static void ApplyBindSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos, int power, double weaponScale, double randUnit, bool observedOnly)
	{
		float chance = ComputeStatusProcChance(target, power, weaponScale);
		if (randUnit < GetShieldSpecialMultiplier(attacker) * chance)
		{
			if ((target.StateFlags & 0x2000000u) == 0)
			{
				EffectSpawn.CreateHitBeamRecord(hitPos);
				PlayWeaponHitSound(attacker, target, hitPos, 1);
			}
			if (!observedOnly)
			{
				if (target.EntityId >= 0x1000)
					target.OnApplyConfusion?.Invoke();
				target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialFlashConstBits));
			}
		}
		else
		{
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
		}
	}

	private static void ApplyElementalDamageSpecial(
		CombatDamageActor target,
		CombatDamageActor attacker,
		CombatHitSource? hitSource,
		in Vector3 hitPos,
		int power,
		bool observedOnly,
		bool isShock,
		out double resultDamage,
		out int finalIntDamage)
	{
		int level = attacker.GetLevelProvider?.Invoke() ?? attacker.CharacterLevel;
		short resist = isShock ? target.ResistThunder : target.ResistFire;
		double dmg = 5.0 * ((1.0 + power) * 20.0 + level / (5.0 - power)) * ((100 - resist) * 0.0020000000949949026);
		resultDamage = dmg;
		finalIntDamage = (int)dmg;

		if (!observedOnly)
		{
			MagicDamageCalculator.SubtractCurrentHp(target, unchecked((short)finalIntDamage));
			if (MagicDamageCalculator.ClampCurrentHp(target) <= 0)
				target.StateFlags |= 0x800u;
		}

		target.StateFlags |= 0x200u;
		MagicDamageCalculator.CheckKnockdownThreshold(target, (float)dmg);
		target.HitImpactKind |= 4u;

		if (isShock)
		{
			if (target.ActionState == 1 || MagicDamageCalculator.IsLivingPlayer(attacker))
			{
				float shieldMult = (float)GetShieldSpecialMultiplier(attacker);
				if (TryProcWeaponShock(target, attacker, target, (float)dmg, shieldMult))
					target.OnApplyShock?.Invoke();
			}
			if ((target.StateFlags & 0x2000000u) == 0)
			{
				PlayWeaponHitSound(attacker, target, hitPos, 1);
				MagicDamageCalculator.SpawnShockHitEffects(target, hitPos);
				MagicDamageCalculator.SpawnDamageNumberPopup(target, hitPos, unchecked((short)finalIntDamage));
			}
		}
		else if ((target.StateFlags & 0x2000000u) == 0)
		{
			EffectSpawn.CreateHitBeamRecord(hitPos);
			MagicDamageCalculator.SpawnHitImpactEffects(target, hitPos);
			MagicDamageCalculator.SpawnDamageNumberPopup(target, hitPos, unchecked((short)finalIntDamage));
			PlayWeaponHitSound(attacker, target, hitPos, 1);
		}
	}

	private static void ApplyDarkKillSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos, int power, double weaponScale, double randUnit, bool observedOnly)
	{
		double chance = (power - target.ResistDark) * 0.009999999776482582 * weaponScale;
		if (target.EntityId < 0x1000)
			chance -= 0.5;

		double combinedBoost = GetShieldDarkChance(attacker) + GetShieldSpecialMultiplier(attacker);
		if (randUnit >= combinedBoost * chance || PlayerItemHotbar.IsCurrentOperationModeCategory11())
		{
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
			return;
		}

		if ((target.StateFlags & 0x2000000u) == 0)
			PlayWeaponHitSound(attacker, target, hitPos, 1);

		if (!observedOnly)
		{
			short zeroHp = 0;
			target.CurrentHp = 0;
			MagicDamageCalculator.ClampStatValue(target, ref zeroHp);
			target.CurrentHp = zeroHp;
			target.StateFlags |= 0xA00u;
		}
	}

	private static void ApplyChaosSpecial(CombatDamageActor target, CombatDamageActor attacker, CombatHitSource? hitSource, in Vector3 hitPos, int power, double weaponScale, double randUnit)
	{
		float chance = ComputeStatusProcChance(target, power, weaponScale);
		if (randUnit < GetShieldSpecialMultiplier(attacker) * chance)
		{
			MagicDamageCalculator.ApplyTechniqueDamage(target, attacker, 18, 0.0f, hitSource, -1, -1);
			if ((target.StateFlags & 0x2000000u) == 0)
				PlayWeaponHitSound(attacker, target, hitPos, 1);
		}
		target.OnSpecialFlash?.Invoke(attacker, BitConverter.Int32BitsToSingle(SpecialFlashConstBits));
	}

	private static void ApplyDevilsSpecial(
		CombatDamageActor target,
		CombatDamageActor attacker,
		CombatHitSource? hitSource,
		in Vector3 hitPos,
		int power,
		double weaponScale,
		double randUnit,
		bool observedOnly,
		out double resultDamage,
		out int finalIntDamage)
	{
		if (PlayerItemHotbar.IsCurrentOperationModeCategory11() || target.EntityId < 0x1000 || randUnit >= 0.5)
		{
			SpawnMissPopup(target, hitPos);
			ClearHitSourceMissFlag(hitSource);
			resultDamage = 0.0;
			finalIntDamage = 0;
			return;
		}

		double dmg = target.CurrentHp * (power * -0.009999999776482582 + 1.0) * weaponScale;
		if (dmg < 1.0)
			dmg = 1.0;

		resultDamage = dmg;
		finalIntDamage = (int)dmg;
		if (!observedOnly)
		{
			MagicDamageCalculator.SubtractCurrentHp(target, unchecked((short)finalIntDamage));
			if (MagicDamageCalculator.ClampCurrentHp(target) <= 0)
				target.StateFlags |= 0x800u;
		}

		target.StateFlags |= 0x200u;
		if ((target.StateFlags & 0x2000000u) == 0)
			PlayWeaponHitSound(attacker, target, hitPos, 1);
	}

	private static float ComputeStatusProcChance(CombatDamageActor target, int power, double weaponScale)
	{
		if (target.TemplateStatusResist is not short statusResist)
			return 0.0f;

		float raw = (float)((power - statusResist) * 0.009999999776482582 * weaponScale);
		return raw < 0.0f ? 0.0f : raw;
	}

	private static void SendDrainSubcommand(ushort targetEntityId, ushort sourceEntityId, byte mode, int amount)
	{
		byte[] packet = new byte[8];
		packet[0] = 0x9A;
		packet[1] = 0x02;
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2, 2), targetEntityId);
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), sourceEntityId);
		packet[6] = mode;
		packet[7] = unchecked((byte)amount);
		PlayerItemHotbar.DispatchSubcommand(packet);
	}

	private static void EmitEntityTextPopup(CombatDamageActor target, in Vector3 position, uint color, int size, string label, short value, bool requireNonLocal)
	{
		ArgumentNullException.ThrowIfNull(target);
		if ((target.StateFlags & 0x2000000u) != 0)
			return;

		if (requireNonLocal && target.ActionState == 1)
			return;

		SpecialPopupHandler?.Invoke(position, color, size, label, value, target.EntityId);
	}
}
