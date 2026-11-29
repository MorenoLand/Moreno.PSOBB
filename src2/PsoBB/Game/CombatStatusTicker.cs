using PsoBB.Audio;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// Implements per-frame combat status condition and Shifta/Deband/Jellen/Zalure buff/debuff timers
/// (<c>0x00777D10..0x007787DC</c>).
/// </summary>
public static class CombatStatusTicker
{
	private static readonly Vector3 ShiftaJellenTint = new(1.0f, 0.9f, 0.5f);
	private static readonly Vector3 DebandZalureTint = new(1.0f, 0.4f, 0.8f);
	private static readonly Vector3 BuffDriftVector = new(0.0f, 1.0f, 0.0f);

	/// <summary>Fixed per-difficulty additive poison damage table at <c>0x00978180</c>.</summary>
	[OriginalGlobal(0x00978180)]
	public static IReadOnlyList<short> DifficultyPoisonBonus { get; } = [0, 2, 5, 10];

	/// <summary>
	/// Gets or sets the optional callback invoked when periodic buff/debuff particles spawn (<c>0x006EB52C</c>).
	/// Arguments: <c>(tintColor, driftVector, lifetimeFrames, ownerActor)</c>.
	/// </summary>
	public static Action<Vector3, Vector3, int, CombatDamageActor>? BuffParticleHandler { get; set; }

	/// <summary>
	/// Resets test hooks on <see cref="CombatStatusTicker"/>.
	/// </summary>
	public static void ResetHooks() => BuffParticleHandler = null;

	/// <summary>
	/// Advances active Poison status (<c>StateFlags &amp; 0x01</c>), emitting periodic damage ticks every 45 frames
	/// and clamping non-lethal poison drain to <c>1</c> HP (<c>0x00777BC8</c>).
	/// </summary>
	/// <param name="actor">The poisoned combat actor.</param>
	/// <returns><c>1</c> if poison remains active and target has HP; otherwise <c>0</c>.</returns>
	[Original(0x00777BC8)]
	public static int TickPoisonStatus(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		uint flags = actor.StateFlags;
		if ((flags & 1u) == 0)
			return 0;

		int next = actor.SecondaryStatusTimer + 1;
		if (next % 45 != 0)
		{
			actor.SecondaryStatusTimer = next;
			return 1;
		}

		if ((flags & 0x2000000u) == 0)
		{
			actor.SecondaryStatusTimer = next;
			EmitTaggedStatusEffect(actor, 37, 12);
		}

		short basePoison = unchecked((short)(int)(actor.CurrentHp * 0.006666666828095913));
		actor.SecondaryStatusTimer = 0;
		if (basePoison <= 1)
			basePoison = 1;

		int diff = MagicDamageCalculator.DifficultyLevel;
		short bonus = (uint)diff < (uint)DifficultyPoisonBonus.Count ? DifficultyPoisonBonus[diff] : (short)0;
		MagicDamageCalculator.SubtractCurrentHp(actor, unchecked((short)(basePoison + bonus)));
		if (MagicDamageCalculator.ClampCurrentHp(actor) > 0)
			return 1;

		if ((actor.StateFlags & 0x800u) == 0)
		{
			short floored = 1;
			actor.CurrentHp = 1;
			MagicDamageCalculator.ClampStatValue(actor, ref floored);
			actor.CurrentHp = floored;
		}
		return 0;
	}

	/// <summary>
	/// Advances secondary paralysis/shock (<c>0x0002</c>) or <c>0x4000</c> auxiliary status timer on <paramref name="actor"/> (<c>0x00777D10</c>).
	/// </summary>
	/// <param name="actor">The combat actor whose secondary status timer ticks.</param>
	/// <returns><c>1</c> while active; <c>0</c> when inactive or expired.</returns>
	[Original(0x00777D10)]
	public static int TickSecondaryParalysisOrShock(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		uint flags = actor.StateFlags;

		if ((flags & 0x4000u) != 0 && actor.EntityId >= 0x1000)
		{
			int next = actor.AuxStatusTimer - 1;
			actor.AuxStatusTimer = next;
			if (next <= 0)
			{
				actor.AuxStatus1 = 0;
				actor.AuxStatus0 = 0;
				actor.AuxStatusTimer = 0;
				actor.StateFlags = flags & ~0x4000u;
			}
			return 1;
		}

		if ((flags & 2u) == 0)
			return 0;

		int timer = actor.SecondaryStatusTimer - 1;
		if (actor.EntityId < 0x1000)
		{
			if (timer <= 0)
			{
				if ((flags & 0x2000000u) == 0)
				{
					actor.SecondaryStatusTimer = timer;
					EmitTaggedStatusEffect(actor, 38, 13);
				}
				actor.SecondaryStatusTimer = 45;
			}
			else
			{
				actor.SecondaryStatusTimer = timer;
			}
			return 1;
		}

		actor.SecondaryStatusTimer = timer;
		if (timer <= 0)
		{
			float scalar = actor.SecondaryStatusScalar;
			actor.SecondaryStatusScalar = 0.0f;
			uint cleared = flags & 0xFFFFFFFCu;
			actor.StateFlags = cleared;
			actor.StatusFlagsMirror = cleared & 0x3Fu;
			actor.Evp = unchecked((short)(actor.Evp + (int)(actor.BaseEvp * -scalar)));
			actor.SecondaryStatusKind = 0;
			actor.SecondaryStatusTimer = 0;
			return 0;
		}

		uint activeFlags = (flags & 0xFFFFFFFCu) | 2u;
		actor.StateFlags = activeFlags;
		if (timer % 45 == 0 && (activeFlags & 0x2000000u) == 0)
			EmitTaggedStatusEffect(actor, 38, 13);

		return 1;
	}

	/// <summary>
	/// Advances the Freeze condition timer (<c>StateFlags &amp; 0x08</c>) for player actors (<c>0x00777F00</c>).
	/// </summary>
	/// <param name="actor">The combat actor whose freeze status ticks.</param>
	/// <returns><c>1</c> while frozen; <c>0</c> otherwise.</returns>
	[Original(0x00777F00)]
	public static int TickFreezeStatus(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		uint flags = actor.StateFlags;
		if ((flags & 8u) == 0 || actor.EntityId >= 0x1000)
			return 0;

		int next = actor.PrimaryStatusTimer - 1;
		actor.PrimaryStatusTimer = next;
		if (next <= 0)
		{
			actor.PrimaryStatusScalar = 0.0f;
			uint cleared = flags & 0xFFFFFFC3u;
			actor.StateFlags = cleared;
			actor.StatusFlagsMirror = cleared & 0x3Fu;
			actor.PrimaryStatusKind = 0;
			actor.PrimaryStatusTimer = 0;
			return 0;
		}

		if (next % 45 == 0 && (flags & 0x2000000u) == 0)
			EmitTaggedStatusEffect(actor, 39, 14);

		return 1;
	}

	/// <summary>
	/// Advances the Confusion condition timer (<c>StateFlags &amp; 0x10</c>) (<c>0x00777FD4</c>).
	/// </summary>
	/// <param name="actor">The combat actor whose confuse status ticks.</param>
	/// <returns><c>1</c> while confused; <c>0</c> otherwise.</returns>
	[Original(0x00777FD4)]
	public static int TickConfuseStatus(CombatDamageActor actor) =>
		TickPrimaryConditionSlot(actor, bitMask: 0x10u, spriteId: 36, soundId: 15, checkVisibility: true, restoreEnemyEvp: false);

	/// <summary>
	/// Advances the Slow condition timer (<c>StateFlags &amp; 0x20</c>) (<c>0x007780A8</c>).
	/// </summary>
	/// <param name="actor">The combat actor whose slow status ticks.</param>
	/// <returns><c>1</c> while slowed; <c>0</c> otherwise.</returns>
	[Original(0x007780A8)]
	public static int TickSlowStatus(CombatDamageActor actor) =>
		TickPrimaryConditionSlot(actor, bitMask: 0x20u, spriteId: null, soundId: 16, checkVisibility: false, restoreEnemyEvp: true, restoreEvpEvenForPlayers: true);

	/// <summary>
	/// Advances the Shock/Paralyze primary condition timer (<c>StateFlags &amp; 0x04</c>) (<c>0x0077818C</c>).
	/// </summary>
	/// <param name="actor">The combat actor whose bind/shock status ticks.</param>
	/// <returns><c>1</c> while active; <c>0</c> otherwise.</returns>
	[Original(0x0077818C)]
	public static int TickBindOrShockStatus(CombatDamageActor actor) =>
		TickPrimaryConditionSlot(actor, bitMask: 0x04u, spriteId: 33, soundId: 17, checkVisibility: true, restoreEnemyEvp: true);

	/// <summary>
	/// Advances active Shifta (<c>9</c>) / Jellen (<c>11</c>) ATP modifier timers (<c>0x007782B4</c>).
	/// </summary>
	/// <param name="actor">The combat actor carrying the ATP buff/debuff timer.</param>
	/// <returns><c>1</c> while active; <c>0</c> when inactive or expired.</returns>
	[Original(0x007782B4)]
	public static int TickAtpBuffDebuff(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		int timer = actor.AtpBuffTimer;
		if (timer <= 0)
		{
			if (actor.ActionState == 2)
			{
				float scalar = actor.AtpBuffScalar;
				actor.AtpBuffKind = 0;
				actor.AtpMin = unchecked((short)(actor.AtpMin + (int)(actor.BaseAtpMin * -scalar)));
				actor.AtpBuffTimer = 0;
				actor.AtpRange = unchecked((short)(actor.AtpRange + (int)(-scalar * actor.BaseAtpRange)));
				actor.AtpBuffScalar = 0.0f;
			}
			return 0;
		}

		int next = timer - 1;
		actor.AtpBuffTimer = next;
		if (next <= 0)
		{
			float scalar = actor.AtpBuffScalar;
			actor.AtpBuffKind = 0;
			actor.AtpMin = unchecked((short)(actor.AtpMin + (int)(actor.BaseAtpMin * -scalar)));
			actor.AtpBuffTimer = 0;
			actor.AtpRange = unchecked((short)(actor.AtpRange + (int)(-scalar * actor.BaseAtpRange)));
			actor.AtpBuffScalar = 0.0f;
			return 0;
		}

		if (next % 45 == 0 && (actor.StateFlags & 0x2000000u) == 0)
		{
			if (actor.AtpBuffKind == 9)
				EmitBuffTick(actor, 9, 177, ShiftaJellenTint);
			else if (actor.AtpBuffKind == 11)
				EmitBuffTick(actor, 11, 178, ShiftaJellenTint);
			else
				BuffParticleHandler?.Invoke(ShiftaJellenTint, BuffDriftVector, 45, actor);
		}
		return 1;
	}

	/// <summary>
	/// Advances active Deband (<c>10</c>) / Zalure (<c>12</c>) DFP modifier timers (<c>0x00778580</c>).
	/// </summary>
	/// <param name="actor">The combat actor carrying the DFP buff/debuff timer.</param>
	/// <returns><c>1</c> while active; <c>0</c> when inactive or expired.</returns>
	[Original(0x00778580)]
	public static int TickDfpBuffDebuff(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		int timer = actor.DfpBuffTimer;
		if (timer <= 0)
		{
			if (actor.ActionState == 2)
			{
				float scalar = actor.DfpBuffScalar;
				actor.DfpBuffScalar = 0.0f;
				actor.Dfp = unchecked((short)(actor.Dfp + (int)(actor.BaseDfp * -scalar)));
				actor.DfpBuffKind = 0;
				actor.DfpBuffTimer = 0;
			}
			return 0;
		}

		int next = timer - 1;
		actor.DfpBuffTimer = next;
		if (next <= 0)
		{
			float scalar = actor.DfpBuffScalar;
			actor.DfpBuffScalar = 0.0f;
			actor.Dfp = unchecked((short)(actor.Dfp + (int)(actor.BaseDfp * -scalar)));
			actor.DfpBuffKind = 0;
			actor.DfpBuffTimer = 0;
			return 0;
		}

		if (next % 45 == 0 && (actor.StateFlags & 0x2000000u) == 0)
		{
			if (actor.DfpBuffKind == 10)
				EmitBuffTick(actor, 10, 179, DebandZalureTint);
			else if (actor.DfpBuffKind == 12)
				EmitBuffTick(actor, 12, 180, DebandZalureTint);
			else
				BuffParticleHandler?.Invoke(DebandZalureTint, BuffDriftVector, 45, actor);
		}
		return 1;
	}

	/// <summary>
	/// Invokes cure notification when bit <c>0x40</c> is set, or clears downed actor EVP modifiers (<c>0x007787DC</c>).
	/// </summary>
	/// <param name="actor">The actor whose residual status state is cleaned up.</param>
	/// <returns><c>1</c> if cure callback fired; otherwise <c>0</c>.</returns>
	[Original(0x007787DC)]
	public static int TickStatusCleanup(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		uint flags = actor.StateFlags;
		if ((flags & 0x40u) != 0)
		{
			actor.OnAntiCureStatus?.Invoke();
			return 1;
		}

		if (actor.ActionState == 2)
		{
			if ((flags & 3u) == 0)
			{
				if (actor.SecondaryStatusKind == 16)
					actor.Evp = unchecked((short)(actor.Evp + (int)(actor.BaseEvp * -actor.SecondaryStatusScalar)));
				actor.SecondaryStatusScalar = 0.0f;
				actor.SecondaryStatusKind = 0;
				actor.SecondaryStatusTimer = 0;
			}
			if ((flags & 0x3Cu) == 0)
			{
				if (actor.PrimaryStatusKind is >= 2 and <= 3)
					actor.Evp = unchecked((short)(actor.Evp + (int)(actor.BaseEvp * -actor.PrimaryStatusScalar)));
				actor.PrimaryStatusScalar = 0.0f;
				actor.PrimaryStatusKind = 0;
				actor.PrimaryStatusTimer = 0;
			}
		}

		return 0;
	}

	private static int TickPrimaryConditionSlot(
		CombatDamageActor actor,
		uint bitMask,
		int? spriteId,
		int soundId,
		bool checkVisibility,
		bool restoreEnemyEvp,
		bool restoreEvpEvenForPlayers = false)
	{
		ArgumentNullException.ThrowIfNull(actor);
		uint flags = actor.StateFlags;
		if ((flags & bitMask) == 0)
			return 0;

		int next = actor.PrimaryStatusTimer - 1;
		actor.PrimaryStatusTimer = next;
		if (next <= 0)
		{
			float scalar = actor.PrimaryStatusScalar;
			uint cleared = flags & 0xFFFFFFC3u;
			actor.StateFlags = cleared;
			actor.StatusFlagsMirror = cleared & 0x3Fu;
			if (restoreEnemyEvp && (restoreEvpEvenForPlayers || actor.EntityId >= 0x1000))
				actor.Evp = unchecked((short)(actor.Evp + (int)(actor.BaseEvp * -scalar)));
			actor.PrimaryStatusScalar = 0.0f;
			actor.PrimaryStatusKind = 0;
			actor.PrimaryStatusTimer = 0;
			return 0;
		}

		uint updatedFlags = (flags & 0xFFFFFFC3u) | bitMask;
		actor.StateFlags = updatedFlags;
		if (next % 45 == 0 && (!checkVisibility || (updatedFlags & 0x2000000u) == 0))
			EmitTaggedStatusEffect(actor, spriteId, soundId);

		return 1;
	}

	private static void EmitTaggedStatusEffect(CombatDamageActor actor, int? spriteId, int soundId)
	{
		if (spriteId is int sprite
			&& EffectSpawn.Create(PackVector3(actor.DefaultHitOrigin), sprite, 80) is EffectSpawnRecord record)
		{
			EffectSpawn.SetEntityTag(record, unchecked((short)actor.EntityId));
		}
		PhysicalDamageCalculator.PlayPositionalSound(soundId, actor.Position);
	}

	private static void EmitBuffTick(CombatDamageActor actor, int buffKind, int soundId, in Vector3 tint)
	{
		actor.OnBuffTickVisual?.Invoke(buffKind);
		if ((actor.StateFlags & 0x10000000u) == 0 || actor.ActionState == 1)
			PhysicalDamageCalculator.PlayPositionalSound(soundId, actor.Position);
		BuffParticleHandler?.Invoke(tint, BuffDriftVector, 45, actor);
	}

	private static uint[] PackVector3(in Vector3 value) =>
	[
		BitConverter.SingleToUInt32Bits(value.X),
		BitConverter.SingleToUInt32Bits(value.Y),
		BitConverter.SingleToUInt32Bits(value.Z),
	];
}
