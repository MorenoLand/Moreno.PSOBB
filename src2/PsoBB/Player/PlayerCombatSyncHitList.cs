using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player's hit list virtual (<c>0x006996F4</c>); virtual calls name their vtable slot's target as <c>function</c>.</summary>
public interface IPlayerCombatSyncHitListHost
{
	/// <summary>0x007B9DF0 (cdecl, two arguments): returns the hit target with an entity id and hitbox index, or zero.</summary>
	uint FindHitTarget(uint id, int hitbox);

	/// <summary>0x007B5290 (thiscall on the target, two arguments, ret 8): tests a hitbox against a flag mask.</summary>
	bool TestTargetHitbox(uint target, int hitbox, uint mask);

	/// <summary>0x006A2E8C (thiscall on the combo window at +0x8A4): returns the combo state in ax (zero unless 0..2).</summary>
	uint GetComboState(uint window);

	/// <summary>0x006A3250 (thiscall on the combo window at +0x8A4): returns the combo step in ax (zero unless 0..2).</summary>
	uint GetComboStep(uint window);

	/// <summary>0x0069792C (thiscall on the equipment table at +0xDF8, one argument, ret 4): returns the item in an equipment slot, or zero.</summary>
	uint GetEquipmentSlot(uint table, int slot);

	/// <summary>The weapon's virtual at vtable +0x84 (thiscall, no arguments): nonzero when the weapon keeps the normal accuracy in combo state 2.</summary>
	uint CallWeaponComboAccuracyVirtual(uint function, uint item);

	/// <summary>The target's virtual at vtable +0x70 (thiscall, three arguments, ret 0xC): rolls the hit of the attacker on a hitbox with an accuracy factor.</summary>
	uint CallTargetHitRollVirtual(uint function, uint target, uint attacker, int hitbox, float accuracy);

	/// <summary>The target's virtual at vtable +0x5C (thiscall, two arguments, ret 8): takes the attacker's damage with a power factor and returns it in st0.</summary>
	float CallTargetDamageVirtual(uint function, uint target, uint attacker, float power);

	/// <summary>The target's virtual at vtable +0x64 (thiscall, two arguments, ret 8): takes the special hit on a hitbox entry; its st0 result is dropped.</summary>
	float CallTargetSpecialHitVirtual(uint function, uint target, uint attacker, uint hitboxEntry);

	/// <summary>The target's virtual at vtable +0x68 (thiscall, two arguments, ret 8): takes the hit's knockback strength.</summary>
	void CallTargetKnockbackVirtual(uint function, uint target, uint attacker, float strength);

	/// <summary>The player's virtual at vtable +0x134 (thiscall, one argument, ret 4): takes the damage ratio of a hit.</summary>
	void CallPlayerDamageRatioVirtual(uint function, uint player, float ratio);

	/// <summary>0x006931F8 (no arguments): returns the highest character level (199).</summary>
	uint GetMaximumLevel();

	/// <summary>0x006918B4 (thiscall, two arguments, ret 8): records the damage dealt to a target.</summary>
	void RecordDamageDealt(uint player, uint target, int damage);

	/// <summary>0x005E4AAC (thiscall on the record): zeroes the 0x14-byte hit report.</summary>
	void InitializeHitReport(Span<byte> report);

	/// <summary>0x005E5098 (cdecl, one argument): submits the hit report.</summary>
	void SubmitHitReport(ReadOnlySpan<byte> report);

	/// <summary>0x007775C4 (thiscall on the target, one argument, ret 4): shows the miss popup at a hitbox.</summary>
	void ShowMissPopup(uint target, int hitbox);
}

/// <summary>The player's hit list virtual (vtable slot 0x114 of the player vtables <c>0x00B39460</c> and <c>0x00B3A3A0</c>).</summary>
public static class PlayerCombatSyncHitList
{
	/// <summary>The float tables at <c>0x009CB9D0</c> (power by action), <c>0x009CB9DC</c> (accuracy by action) and <c>0x009CB9E8</c> (by combo step).</summary>
	public const uint PowerTableGlobal = 0x009CB9D0;

	/// <summary>The accuracy-by-action float table.</summary>
	public const uint AccuracyTableGlobal = 0x009CB9DC;

	/// <summary>The fixed accuracy (<c>0x009CB9E4</c>) of the combo state 2 follow-up roll.</summary>
	public const uint FollowUpAccuracyGlobal = 0x009CB9E4;

	/// <summary>The combo-step float table.</summary>
	public const uint ComboStepTableGlobal = 0x009CB9E8;

	/// <summary>The level divisor scale (<c>0x0093DAD8</c>, 15.0).</summary>
	public const uint LevelScaleGlobal = 0x0093DAD8;

	/// <summary>The level divisor offset (<c>0x0093DADC</c>, 1.0).</summary>
	public const uint LevelOffsetGlobal = 0x0093DADC;

	/// <summary>The knockback and fallback accuracy factor (<c>0x0093DAE0</c>, 0.1).</summary>
	public const uint KnockbackScaleGlobal = 0x0093DAE0;

	/// <summary>The damage ratio floor (<c>0x0093DAE4</c>, 0.0).</summary>
	public const uint RatioFloorGlobal = 0x0093DAE4;

	/// <summary>
	/// The <c>0x006996F4</c> hit list (thiscall, ret 4): for up to ten entries at +0x8D4 (count at +0x8D0) rolls the hit on the target, deals and reports the
	/// damage or shows the miss popup; an entry whose target is missing, gated or on another hitbox layer is retried without advancing. Returns 1 when any roll ran its outcome.
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="scale">The power factor (the float argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when any hit was dealt or reported, otherwise 0.</returns>
	/// <remarks>The action word at +0x8A4 and the combo step index the tables unchecked, as in the original.</remarks>
	[Original(0x006996F4)]
	public static uint ApplyHitList(uint instance, float scale, INativeMemory memory, IPlayerCombatSyncHitListHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)memory.ReadUInt32(instance + 0x8D0));
		if (count < 0 || count > 10)
			count = 0;
		uint result = 0;
		uint window = instance + 0x8A4;
		uint entry = instance + 0x8D4;
		Span<byte> report = stackalloc byte[0x14];
		for (int index = 0; index < count; index++)
		{
			ushort id = memory.ReadUInt16(entry);
			int hitbox = unchecked((short)memory.ReadUInt16(entry + 2));
			uint target = host.FindHitTarget(id, hitbox);
			if (target == 0)
				continue;
			if (memory.ReadUInt32(instance + 0x8FC) != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2
				&& !host.TestTargetHitbox(target, hitbox, 0x2000))
				continue;
			uint hitboxOffset = unchecked((uint)(hitbox * 44));
			uint own = memory.ReadUInt32(memory.ReadUInt32(instance + 0xA4) + 0x18);
			if (((own ^ memory.ReadUInt32(memory.ReadUInt32(target + 0xA4) + hitboxOffset + 0x18)) & 6) != 0)
				continue;

			float accuracy = 0.0f;
			bool overridden = false;
			if (unchecked((short)host.GetComboState(window)) == 2)
			{
				uint table = instance + 0xDF8;
				if (host.GetEquipmentSlot(table, 6) != 0)
				{
					uint item = host.GetEquipmentSlot(table, 6);
					if (host.CallWeaponComboAccuracyVirtual(memory.ReadUInt32(memory.ReadUInt32(item) + 0x84), item) == 0)
					{
						float floor = Single(memory, RatioFloorGlobal);
						double word = unchecked((short)memory.ReadUInt16(instance + 0x2D4));
						accuracy = !(word >= floor) ? floor : Single(memory, KnockbackScaleGlobal);
						overridden = true;
					}
				}
			}
			if (!overridden)
			{
				ushort step = unchecked((ushort)host.GetComboStep(window));
				accuracy = (float)((double)Single(memory, AccuracyTableGlobal + (4u * memory.ReadUInt16(instance + 0x8A4)))
					* Single(memory, ComboStepTableGlobal + (4u * step)));
			}

			if (host.CallTargetHitRollVirtual(Virtual(memory, target, 0x70), target, instance, hitbox, accuracy) != 0)
			{
				int state = unchecked((short)host.GetComboState(window));
				if (state == 0 || state == 1)
				{
					float dealt = DealDamage(instance, target, scale, memory, host);
					if (state == 1)
						host.CallTargetKnockbackVirtual(Virtual(memory, target, 0x68), target, instance,
							(float)((double)dealt * Single(memory, KnockbackScaleGlobal)));
				}
				else if (state == 2)
				{
					host.CallTargetSpecialHitVirtual(Virtual(memory, target, 0x64), target, instance, memory.ReadUInt32(target + 0xA4) + hitboxOffset);
				}
				result = 1;
				host.InitializeHitReport(report);
				uint item = host.GetEquipmentSlot(instance + 0xDF8, 6);
				if (item != 0)
				{
					report[0] = memory.ReadByte(item + 0xF3);
					report[1] = memory.ReadByte(item + 0xF4);
				}
				SubmitReport(report, instance, target, hitbox, host);
			}
			else
			{
				int mode = unchecked((short)memory.ReadUInt16(instance + 0x116));
				if ((mode >= 4 && mode <= 6) || mode == 9 || mode == 10 || mode == 13 || unchecked((short)host.GetComboState(window)) != 2)
				{
					host.ShowMissPopup(target, hitbox);
				}
				else
				{
					ushort step = unchecked((ushort)host.GetComboStep(window));
					float followUp = (float)((double)Single(memory, FollowUpAccuracyGlobal) * Single(memory, ComboStepTableGlobal + (4u * step)));
					if (host.CallTargetHitRollVirtual(Virtual(memory, target, 0x70), target, instance, hitbox, followUp) == 0)
					{
						host.ShowMissPopup(target, hitbox);
					}
					else
					{
						DealDamage(instance, target, scale, memory, host);
						result = 1;
						host.InitializeHitReport(report);
						uint item = host.GetEquipmentSlot(instance + 0xDF8, 6);
						if (item != 0)
							report[0] = memory.ReadByte(item + 0xF3);
						SubmitReport(report, instance, target, hitbox, host);
					}
				}
			}
			entry += 4;
		}
		return result;
	}

	/// <summary>Takes the target's damage at the action's power, reports the level-scaled ratio and records the truncated damage; returns the damage float.</summary>
	private static float DealDamage(uint instance, uint target, float scale, INativeMemory memory, IPlayerCombatSyncHitListHost host)
	{
		float power = (float)((double)Single(memory, PowerTableGlobal + (4u * memory.ReadUInt16(instance + 0x8A4))) * scale);
		float dealt = host.CallTargetDamageVirtual(Virtual(memory, target, 0x5C), target, instance, power);
		int damage = Truncate(dealt);
		int level = unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x18));
		if (level < 0)
			level = 0;
		else if (level > unchecked((int)host.GetMaximumLevel()))
			level = unchecked((int)host.GetMaximumLevel());
		double ratio = damage / ((level + (double)Single(memory, LevelOffsetGlobal)) * Single(memory, LevelScaleGlobal));
		float floor = Single(memory, RatioFloorGlobal);
		if (!(ratio >= floor))
			ratio = floor;
		host.CallPlayerDamageRatioVirtual(Virtual(memory, instance, 0x134), instance, (float)ratio);
		host.RecordDamageDealt(instance, target, damage);
		return dealt;
	}

	private static void SubmitReport(Span<byte> report, uint instance, uint target, int hitbox, IPlayerCombatSyncHitListHost host)
	{
		BinaryPrimitives.WriteUInt32LittleEndian(report[4..], instance);
		BinaryPrimitives.WriteUInt32LittleEndian(report[0x0C..], target);
		BinaryPrimitives.WriteInt32LittleEndian(report[0x10..], hitbox);
		host.SubmitHitReport(report);
	}

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint Virtual(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	private static int Truncate(double value) => double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;
}
