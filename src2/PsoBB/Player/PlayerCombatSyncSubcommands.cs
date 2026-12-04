using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// The native callees of the player combat subcommand handlers (0x46, 0x44, 0x45, 0x47, 0x8D, 0x33) and of the revive request sender. Records built on
/// the original's stack are passed as spans.
/// </summary>
public interface IPlayerCombatSyncSubcommandHost
{
	/// <summary>0x006A2E30 (thiscall on the local hit list record past its header): resets the record's slot list.</summary>
	void ResetHitListRecord(Span<byte> record);

	/// <summary>0x006A9C00 (thiscall on the record): validates the 0x46 hit list (count 0..10 at +4, non-negative hitbox words).</summary>
	bool ValidateHitListSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9BD8 (thiscall on the record): validates the target and the mode word at +6 (0..2).</summary>
	bool ValidateAttackStepSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9C48 (thiscall on the record): validates the 0x47 technique header and its target list.</summary>
	bool ValidateTechniqueCastSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9CC0 (thiscall on the record): validates the target and the sub-slot byte at +4 (0..15).</summary>
	bool ValidateTechniqueLevelSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9ADC (thiscall on the record): validates the target and that the entity id at +4 is a player.</summary>
	bool ValidateReviveSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5A8 (cdecl, one argument): returns the player in a slot, or zero.</summary>
	uint FindPlayer(uint slot);

	/// <summary>0x00693468 (cdecl, one argument): tests whether the player is active on the current map.</summary>
	bool IsPlayerOnActiveMap(uint player);

	/// <summary>0x0068A3FC (thiscall): tests whether the player's action mode allows actions; zero when it does not.</summary>
	uint CanUseActionMode(uint player);

	/// <summary>0x0069792C (thiscall on the equipment table at +0xDF8, one argument, ret 4): returns the item in an equipment slot, or zero.</summary>
	uint GetEquipmentSlot(uint table, int slot);

	/// <summary>The weapon's virtual at vtable +0x70 (thiscall, no arguments): handles the hit list itself; <paramref name="function"/> is the slot's target.</summary>
	uint CallWeaponHitListVirtual(uint function, uint item);

	/// <summary>The player's virtual at vtable +0x114 (thiscall, one float argument, ret 4): applies the hit list; <paramref name="function"/> is the slot's target.</summary>
	uint CallPlayerHitListVirtual(uint function, uint player, float scale);

	/// <summary>0x006904CC (thiscall, one argument, ret 4): starts a player reaction.</summary>
	uint StartPlayerReaction(uint player, uint reaction);

	/// <summary>0x006A0994 (thiscall, one argument, ret 4): starts the 0x44 attack step.</summary>
	uint StartHeavyAttackStep(uint player, uint mode);

	/// <summary>0x006A0624 (thiscall, one argument, ret 4): starts the 0x45 attack step.</summary>
	uint StartSpecialAttackStep(uint player, uint mode);

	/// <summary>0x006AD1E0 (thiscall on the technique levels at +0x460): returns the sub-slot byte at +1, or zero when above 15.</summary>
	uint GetTechniqueSubSlot(uint levels);

	/// <summary>0x006AD144 (cdecl, one argument): tests whether a sub-slot byte is at most 15.</summary>
	bool IsValidTechniqueSubSlot(uint value);

	/// <summary>0x006ACEC8 (thiscall on the technique levels, two arguments, ret 8): tests whether the technique may be cast at the level.</summary>
	bool CanCastTechniqueLevel(uint levels, int technique, uint level);

	/// <summary>0x00699FD8 (thiscall, two arguments, ret 8): stores the effective technique level.</summary>
	void SetTechniqueLevel(uint player, uint level, int technique);

	/// <summary>0x006AD1EC (thiscall on the technique levels, one argument, ret 4): stores the target count clamped to 0..10.</summary>
	void SetTechniqueTargetCount(uint levels, int count);

	/// <summary>0x0069FE2C (thiscall, one argument, ret 4): starts the technique cast.</summary>
	uint StartTechniqueCast(uint player, uint mode);

	/// <summary>0x008003E0 (record in ecx): queues a subcommand record for sending.</summary>
	uint SendSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006EF8A4 (cdecl, four arguments): spawns the revive effect of a player at a position with a parameter block.</summary>
	uint SpawnReviveEffect(uint player, uint position, ReadOnlySpan<byte> parameters, uint kind);
}

/// <summary>The player combat subcommand handlers (dispatched from the table at <c>0x00A0FBC4</c>) and the revive request sender.</summary>
public static class PlayerCombatSyncSubcommands
{
	/// <summary>The dword global (<c>0x00ACA374</c>) holding the local player's id.</summary>
	public const uint LocalPlayerIdGlobal = 0x00ACA374;

	/// <summary>The player's vtable slot of the hit list virtual (<c>0x006996F4</c> in the player vtables).</summary>
	public const uint HitListVirtualSlot = 0x114;

	/// <summary>
	/// The <c>0x00699574</c> handler of subcommand 0x46 (cdecl): validates a copy of the 0x30-byte record, copies its count and ten hit entries to the
	/// player's hit list (+0x8D0) and runs the weapon's hit list virtual, or the player's (with 1.0) and, when that applies nothing, reaction 0x2F.
	/// </summary>
	/// <param name="record">The subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when rejected, otherwise the last callee's result.</returns>
	[Original(0x00699574)]
	public static uint ReceiveHitListSubcommand(uint record, INativeMemory memory, IPlayerCombatSyncSubcommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> local = stackalloc byte[0x30];
		for (int k = 0; k < 10; k++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(local[(8 + (4 * k))..], 0xFFFF);
			BinaryPrimitives.WriteUInt16LittleEndian(local[(10 + (4 * k))..], 0);
		}
		host.ResetHitListRecord(local[4..]);
		local[0] = 0x46;
		local[1] = 0x0C;
		for (int k = 0; k < 0x30; k += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(local[k..], memory.ReadUInt32(record + (uint)k));
		if (!host.ValidateHitListSubcommand(local))
			return 0;
		uint player = host.FindPlayer(BinaryPrimitives.ReadUInt16LittleEndian(local[2..]));
		if (player == 0 || !host.IsPlayerOnActiveMap(player) || host.CanUseActionMode(player) == 0)
			return 0;
		for (int k = 4; k < 0x30; k += 4)
			memory.WriteUInt32(player + 0x8CC + (uint)k, BinaryPrimitives.ReadUInt32LittleEndian(local[k..]));
		uint item = host.GetEquipmentSlot(player + 0xDF8, 6);
		if (item != 0)
			return host.CallWeaponHitListVirtual(memory.ReadUInt32(memory.ReadUInt32(item) + 0x70), item);
		uint applied = host.CallPlayerHitListVirtual(memory.ReadUInt32(memory.ReadUInt32(player) + HitListVirtualSlot), player, 1.0f);
		if (applied != 0)
			return applied;
		return host.StartPlayerReaction(player, 0x2F);
	}

	/// <summary>
	/// The <c>0x00699CAC</c> handler of subcommand 0x44 (cdecl): for a valid, active player whose +0x328 flags lack 0x8200, stores the step word at +0x8A4
	/// and +0x8A6 and the heading at +0x3FC and starts the attack step (0x006A0994).
	/// </summary>
	/// <param name="record">The subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when rejected, the action mode result when blocked, otherwise the starter's result.</returns>
	[Original(0x00699CAC)]
	public static uint ReceiveHeavyAttackStepSubcommand(uint record, INativeMemory memory, IPlayerCombatSyncSubcommandHost host) =>
		ReceiveAttackStep(record, 0x44, memory, host, heavy: true);

	/// <summary>
	/// The <c>0x00699D50</c> handler of subcommand 0x45 (cdecl): for a valid, active player whose +0x328 flags lack 0x8200, stores the step word at +0x8A4
	/// and +0x8A6 and the heading at +0x3FC and starts the attack step (0x006A0624).
	/// </summary>
	/// <param name="record">The subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when rejected, the action mode result when blocked, otherwise the starter's result.</returns>
	[Original(0x00699D50)]
	public static uint ReceiveSpecialAttackStepSubcommand(uint record, INativeMemory memory, IPlayerCombatSyncSubcommandHost host) =>
		ReceiveAttackStep(record, 0x45, memory, host, heavy: false);

	/// <summary>
	/// The <c>0x00699DF4</c> handler of subcommand 0x47 (cdecl): stores the technique (+0x464) and its effective level (+0x460), the target count and the
	/// target entries (+0x480) and starts the cast. Counts above 11 read past the original's 0x34-byte frame into the caller's stack; the port reads zeroes there.
	/// </summary>
	/// <param name="record">The subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when rejected, the action mode result when blocked, otherwise the cast starter's result.</returns>
	[Original(0x00699DF4)]
	public static uint ReceiveTechniqueCastSubcommand(uint record, INativeMemory memory, IPlayerCombatSyncSubcommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> frame = stackalloc byte[8 + (4 * 127)];
		for (int k = 0; k < 10; k++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(frame[(8 + (4 * k))..], 0xFFFF);
			BinaryPrimitives.WriteUInt16LittleEndian(frame[(10 + (4 * k))..], 0);
		}
		frame[0] = 0x47;
		frame[1] = 0x0C;
		for (int k = 0; k < 0x30; k += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(frame[k..], memory.ReadUInt32(record + (uint)k));
		if (!host.ValidateTechniqueCastSubcommand(frame[..0x30]))
			return 0;
		uint player = host.FindPlayer(BinaryPrimitives.ReadUInt16LittleEndian(frame[2..]));
		if (player == 0)
			return 0;
		uint mode = host.CanUseActionMode(player);
		if (mode == 0)
			return 0;
		if ((memory.ReadUInt32(player + 0x328) & 0x8200) != 0)
			return mode;
		int technique = unchecked((sbyte)frame[4]);
		uint levels = player + 0x460;
		BinaryPrimitives.WriteUInt32LittleEndian(frame[0x30..], levels);
		memory.WriteUInt16(player + 0x464, unchecked((ushort)technique));
		int level = unchecked((sbyte)frame[6]);
		int subSlot = unchecked((sbyte)(byte)host.GetTechniqueSubSlot(levels));
		if (!host.IsValidTechniqueSubSlot(unchecked((uint)subSlot) & 0xFF))
			subSlot = 0;
		if (level == 0x0E)
			level = unchecked((sbyte)(level + subSlot));
		uint effective = unchecked((byte)level);
		if (!host.CanCastTechniqueLevel(levels, technique, effective))
			effective = 0;
		memory.WriteByte(levels, (byte)effective);
		host.SetTechniqueLevel(player, effective, technique);
		int count = unchecked((sbyte)frame[7]);
		host.SetTechniqueTargetCount(BinaryPrimitives.ReadUInt32LittleEndian(frame[0x30..]), count);
		for (int k = 0; k < count; k++)
		{
			uint target = player + 0x480 + (uint)(4 * k);
			memory.WriteUInt16(target, BinaryPrimitives.ReadUInt16LittleEndian(frame[(8 + (4 * k))..]));
			memory.WriteUInt16(target + 2, BinaryPrimitives.ReadUInt16LittleEndian(frame[(10 + (4 * k))..]));
		}
		return host.StartTechniqueCast(player, 0);
	}

	/// <summary>The <c>0x0069A030</c> handler of subcommand 0x8D (cdecl): stores the record's sub-slot byte at +0x461 of the player it names.</summary>
	/// <param name="record">The subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when rejected, otherwise the player (or zero).</returns>
	[Original(0x0069A030)]
	public static uint ReceiveTechniqueSubSlotSubcommand(uint record, INativeMemory memory, IPlayerCombatSyncSubcommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> local = stackalloc byte[8];
		local[0] = 0x8D;
		local[1] = 2;
		BinaryPrimitives.WriteUInt32LittleEndian(local, memory.ReadUInt32(record));
		BinaryPrimitives.WriteUInt32LittleEndian(local[4..], memory.ReadUInt32(record + 4));
		if (!host.ValidateTechniqueLevelSubcommand(local))
			return 0;
		uint player = host.FindPlayer(BinaryPrimitives.ReadUInt16LittleEndian(local[2..]));
		if (player != 0)
			memory.WriteByte(player + 0x461, local[4]);
		return player;
	}

	/// <summary>
	/// The <c>0x0069A18C</c> revive request sender (cdecl): unless the player in the slot has state 2 at +0x32C, queues subcommand 0x33 with the slot and
	/// the target word.
	/// </summary>
	/// <param name="slot">The reviving player's slot (low word used).</param>
	/// <param name="target">The revived entity id (low word used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>2 when skipped, otherwise the sender's result.</returns>
	[Original(0x0069A18C)]
	public static uint SendReviveRequest(uint slot, uint target, INativeMemory memory, IPlayerCombatSyncSubcommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ushort slotWord = unchecked((ushort)slot);
		uint player = host.FindPlayer(slotWord);
		if (player != 0)
		{
			int state = unchecked((short)memory.ReadUInt16(player + 0x32C));
			if (state == 2)
				return 2;
		}
		Span<byte> local = stackalloc byte[8];
		local[0] = 0x33;
		local[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(local[2..], slotWord);
		BinaryPrimitives.WriteUInt16LittleEndian(local[4..], unchecked((ushort)target));
		return host.SendSubcommand(local);
	}

	/// <summary>
	/// The <c>0x0069A1E0</c> handler of subcommand 0x33 (cdecl): when the revived player is active and is the local player, spawns revive effect 0x1D of
	/// the reviver at its position with a one-entry parameter block (the revived id and 10.0).
	/// </summary>
	/// <param name="record">The subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when rejected, the revived player when skipped, otherwise the spawner's result.</returns>
	[Original(0x0069A1E0)]
	public static uint ReceiveReviveSubcommand(uint record, INativeMemory memory, IPlayerCombatSyncSubcommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> local = stackalloc byte[8];
		local[0] = 0x33;
		BinaryPrimitives.WriteUInt16LittleEndian(local[4..], 0xFFFF);
		local[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(local[6..], 0);
		BinaryPrimitives.WriteUInt32LittleEndian(local, memory.ReadUInt32(record));
		BinaryPrimitives.WriteUInt32LittleEndian(local[4..], memory.ReadUInt32(record + 4));
		if (!host.ValidateReviveSubcommand(local))
			return 0;
		uint reviver = host.FindPlayer(BinaryPrimitives.ReadUInt16LittleEndian(local[2..]));
		if (reviver == 0)
			return 0;
		uint revived = host.FindPlayer(BinaryPrimitives.ReadUInt16LittleEndian(local[4..]));
		if (revived == 0)
			return 0;
		if ((memory.ReadUInt32(revived + 0x33C) & 4) != 0 || memory.ReadUInt32(revived + 0x14) != memory.ReadUInt32(LocalPlayerIdGlobal))
			return revived;
		Span<byte> parameters = stackalloc byte[0x5C];
		BinaryPrimitives.WriteUInt32LittleEndian(parameters, 1);
		for (int k = 0; k < 11; k++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(parameters[(4 + (8 * k))..], 0xFFFF);
			BinaryPrimitives.WriteUInt16LittleEndian(parameters[(6 + (8 * k))..], 0);
			BinaryPrimitives.WriteUInt32LittleEndian(parameters[(8 + (8 * k))..], 0);
		}
		BinaryPrimitives.WriteUInt16LittleEndian(parameters[4..], BinaryPrimitives.ReadUInt16LittleEndian(local[4..]));
		BinaryPrimitives.WriteUInt16LittleEndian(parameters[6..], 0);
		BinaryPrimitives.WriteUInt32LittleEndian(parameters[8..], 0x41200000);
		return host.SpawnReviveEffect(reviver, reviver + 0x38, parameters, 0x1D);
	}

	private static uint ReceiveAttackStep(uint record, byte kind, INativeMemory memory, IPlayerCombatSyncSubcommandHost host, bool heavy)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> local = stackalloc byte[8];
		local[0] = kind;
		local[1] = 2;
		BinaryPrimitives.WriteUInt32LittleEndian(local, memory.ReadUInt32(record));
		BinaryPrimitives.WriteUInt32LittleEndian(local[4..], memory.ReadUInt32(record + 4));
		if (!host.ValidateAttackStepSubcommand(local))
			return 0;
		uint player = host.FindPlayer(BinaryPrimitives.ReadUInt16LittleEndian(local[2..]));
		if (player == 0 || !host.IsPlayerOnActiveMap(player))
			return 0;
		uint mode = host.CanUseActionMode(player);
		if (mode == 0)
			return 0;
		if ((memory.ReadUInt32(player + 0x328) & 0x8200) != 0)
			return mode;
		ushort step = BinaryPrimitives.ReadUInt16LittleEndian(local[6..]);
		memory.WriteUInt16(player + 0x8A4, step);
		memory.WriteUInt16(player + 0x8A6, step);
		memory.WriteUInt32(player + 0x3FC, unchecked((uint)(int)BinaryPrimitives.ReadInt16LittleEndian(local[4..])));
		return heavy ? host.StartHeavyAttackStep(player, 0) : host.StartSpecialAttackStep(player, 0);
	}
}
