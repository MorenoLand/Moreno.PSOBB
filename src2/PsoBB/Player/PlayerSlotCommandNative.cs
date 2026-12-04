using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// The player slot command logic over native player objects: the palette slot dispatch, the use checks, the player float and stat blocks, the shortcut bank bytes and the slot id lookups
/// (<c>0x0068AA8C</c>, <c>0x0068C038</c>..<c>0x0068C8E8</c>, <c>0x0068CBD8</c>, <c>0x0068CD34</c>..<c>0x0068CEC0</c>).
/// </summary>
public static class PlayerSlotCommandNative
{
	/// <summary>The float 0.1 threshold compared with the charge value.</summary>
	public const uint ChargeThresholdGlobal = 0x0093C754;

	/// <summary>The float returned for a player whose mode word is 2.</summary>
	public const uint ModeTwoFloatGlobal = 0x0093C744;

	/// <summary>The divisor float of the charge scale (0x0093C750).</summary>
	public const uint ChargeDivisorGlobal = 0x0093C750;

	/// <summary>The numerator float of the charge scale (0x0093C74C).</summary>
	public const uint ChargeBaseGlobal = 0x0093C74C;

	/// <summary>The multiplier float of the charge scale (0x0093C748).</summary>
	public const uint ChargeMultiplierGlobal = 0x0093C748;

	/// <summary>
	/// The 0x0068AA8C check: the target lock is not suppressed, the player has an unlocked target-lock bank and the operation mode is allowed.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when all three hold.</returns>
	[Original(0x0068AA8C)]
	public static bool CanUseLockedAction(uint player, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsTargetLockSuppressed(player) != 0)
			return false;
		if (host.HasUnlockedTargetLockBank(player) == 0)
			return false;
		return host.IsOperationModeAllowed() != 0;
	}

	/// <summary>
	/// The 0x0068C038 charge scale: when <see cref="IsActionModeFlagged"/> holds, the argument is replaced by <c>trunc(((rand / 32768.0) * 360.0 * 65536.0) / 360.0)</c> in 53-bit x87 precision.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="argument">The value returned unchanged when the mode flag is clear.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The scaled value, or the argument.</returns>
	[Original(0x0068C038)]
	public static int ScaleChargeAngle(uint player, int argument, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (IsActionModeFlagged(player, memory, host) == 0)
			return argument;
		int random = host.NextRandom();
		double baseValue = ReadFloat(memory, ChargeBaseGlobal);
		double scaled = (double)random / ReadFloat(memory, ChargeDivisorGlobal);
		scaled *= baseValue;
		scaled *= ReadFloat(memory, ChargeMultiplierGlobal);
		return TruncateToInt32(scaled / baseValue);
	}

	/// <summary>The 0x0068C098 test: zero when the action mode does not permit palette execution, otherwise the <c>0x10</c> bit of the flags at +0x30.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero or <c>0x10</c>.</returns>
	[Original(0x0068C098)]
	public static uint IsActionModeFlagged(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CanUseActionMode(player) == 0)
			return 0;
		return memory.ReadUInt32(player + 0x30) & 0x10;
	}

	/// <summary>
	/// The 0x0068C0B4 check: the player has a palette bank (+0x45C), its id word at +0x94 is 0xFFFF, the lock is not suppressed, the bank's flag bit 0 and the player's flag <c>0x40000000</c> at +0x33C are clear and
	/// the mode bits <c>0x1E</c> at +0x328 are not all clear.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when all of them hold.</returns>
	[Original(0x0068C0B4)]
	public static bool CanUsePaletteBank(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint bank = memory.ReadUInt32(player + 0x45C);
		if (bank == 0)
			return false;
		if (memory.ReadUInt16(player + 0x94) != 0xFFFF)
			return false;
		if (host.IsTargetLockSuppressed(player) != 0)
			return false;
		if ((memory.ReadUInt32(bank + 0x1C) & 1) != 0)
			return false;
		if ((memory.ReadUInt32(player + 0x33C) & 0x40000000) != 0)
			return false;
		return (memory.ReadUInt32(player + 0x328) & 0x1E) != 0;
	}

	/// <summary>
	/// The 0x0068C10D check (the slot id comes in <c>eax</c>): the id is a valid slot, its slot object is ready, the lock of that object is not suppressed and its action mode permits palette execution.
	/// </summary>
	/// <param name="slotId">The value of <c>eax</c>; the object lookup uses the zero-extended low word, the validity tests the whole value.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when all of them hold.</returns>
	[Original(0x0068C10D)]
	public static bool CanActivateSlot(uint slotId, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsSlotIdValid(slotId) == 0)
			return false;
		uint slotObject = host.GetSlotObject(slotId & 0xFFFF);
		if (host.IsSlotIdReady(slotId) == 0)
			return false;
		if (host.IsTargetLockSuppressed(slotObject) != 0)
			return false;
		return host.CanUseActionMode(slotObject) != 0;
	}

	/// <summary>The 0x0068C160 test: the player has a palette bank (+0x45C) and the active bank's byte at +1 of its first or second entry (chosen by its first dword) is non-zero.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when the byte is non-zero.</returns>
	[Original(0x0068C160)]
	public static bool HasActivePaletteEntryEnabledByte(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(player + 0x45C) == 0)
			return false;
		uint bank = host.GetActivePaletteBank(player);
		return memory.ReadByte(BankHalf(bank, memory) + 1) != 0;
	}

	/// <summary>
	/// The 0x0068C190 palette slot dispatch: stores the category and sub action of the slot at +0x354/+0x355, then runs the category: 1 calls the listener's virtual slot 0x2C, 2 selects the technique and scales the
	/// charge, 3 and 5 select the weapon or item action, 4 uses the hotbar item and 6 activates the slot (and returns zero).
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="slot">The palette slot index.</param>
	/// <param name="listener">The object whose virtual slot 0x2C receives the player id in category 1; may be zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when the slot command ran.</returns>
	[Original(0x0068C190)]
	public static bool ExecutePaletteSlot(uint player, uint slot, uint listener, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short category = unchecked((short)host.GetPaletteSlotCategory(player, slot));
		short subActionWord = unchecked((short)host.GetPaletteSlotSubAction(player, slot));
		uint subAction = unchecked((uint)(int)subActionWord);
		memory.WriteByte(player + 0x354, unchecked((byte)category));
		memory.WriteByte(player + 0x355, unchecked((byte)subActionWord));
		switch (category)
		{
			case 1:
				if (listener == 0 || !CanUsePaletteBank(player, memory, host))
					return false;
				uint function = memory.ReadUInt32(memory.ReadUInt32(listener) + 0x2C);
				host.CallVirtual(function, listener, [memory.ReadUInt16(player + 0x1C)]);
				return true;
			case 2:
				memory.WriteUInt16(player + 0x8A4, unchecked((ushort)subActionWord));
				if (host.TrySelectTechnique(player, subAction) == 0)
					return false;
				uint chargeObject = player + 0x628;
				float charge = host.GetChargeValue(chargeObject);
				if (charge >= BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ChargeThresholdGlobal)))
					memory.WriteUInt32(player + 0x60, unchecked((uint)ScaleChargeAngle(player, unchecked((int)host.GetChargeStep(chargeObject)), memory, host)));
				host.StartAction(player, 5, 5);
				return true;
			case 3:
				if (host.TrySelectWeaponAction(player, subAction) == 0)
					return false;
				memory.WriteUInt16(player + 0x464, unchecked((ushort)subActionWord));
				host.StartAction(player, 8, 5);
				return true;
			case 4:
				if (!CanUseLockedAction(player, host))
					return false;
				return host.UseHotbarItem(player, subAction) != 0;
			case 5:
				if (host.TrySelectItemAction(player, subAction) == 0)
					return false;
				memory.WriteUInt16(player + 0x4E6, unchecked((ushort)subActionWord));
				host.StartAction(player, 9, 5);
				return true;
			case 6:
				if (CanActivateSlot(memory.ReadUInt16(player + 0x1C), host))
					host.ActivateSlot(memory.ReadUInt16(player + 0x1C));
				return false;
			default:
				return false;
		}
	}

	/// <summary>The 0x0068C330 float: the constant at <see cref="ModeTwoFloatGlobal"/> when the mode word at +0x32C is 2, otherwise the float the 0x007732B8 call gives for the two arguments.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="first">The first stack argument.</param>
	/// <param name="second">The second stack argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The value left in st0.</returns>
	[Original(0x0068C330)]
	public static float GetModeFloat(uint player, uint first, uint second, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((short)memory.ReadUInt16(player + 0x32C)) == 2)
			return ReadFloat(memory, ModeTwoFloatGlobal);
		return host.GetArgumentFloat(first, second);
	}

	/// <summary>The 0x0068C358 call: the virtual slot 0x10C of the player with the dword at +0x10 of the player record and the argument.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="argument">The stack argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C358)]
	public static void CallPlayerSlot10C(uint player, uint argument, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint record = host.GetPlayerRecord(player);
		uint function = memory.ReadUInt32(memory.ReadUInt32(player) + 0x10C);
		host.CallVirtual(function, player, [memory.ReadUInt32(record + 0x10), argument]);
	}

	/// <summary>
	/// The 0x0068C378 shortcut byte store: copies the eight-byte record to the stack, and when its lookup succeeds and the slot object of its word at +2 exists, stores the byte at +4 of the record in that object's
	/// +0x460 part.
	/// </summary>
	/// <param name="record">The address of the eight-byte record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C378)]
	public static void StoreShortcutByte(uint record, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> local = stackalloc byte[8];
		BitConverter.TryWriteBytes(local, memory.ReadUInt32(record));
		BitConverter.TryWriteBytes(local[4..], memory.ReadUInt32(record + 4));
		if (host.LookUpRecord(local) == 0)
			return;
		uint slotObject = host.GetSlotObject(BitConverter.ToUInt16(local[2..]));
		if (slotObject == 0)
			return;
		host.StoreSlotByte(slotObject + 0x460, local[4]);
	}

	/// <summary>The 0x0068C414 check: zero for a mode word (+0x32E) of 9, when the field blocks it or when bit 0 of the flags at +0x33C is set; otherwise the result of the 0x0077A23C check.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero, or the result of the player check.</returns>
	[Original(0x0068C414)]
	public static uint RunPlayerCheckUnlessBlocked(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((short)memory.ReadUInt16(player + 0x32E)) == 9)
			return 0;
		if (host.IsPlayerCheckBlocked() != 0)
			return 0;
		if ((memory.ReadUInt32(player + 0x33C) & 1) != 0)
			return 0;
		return host.RunPlayerCheck(player);
	}

	/// <summary>The 0x0068C478 refresh: hands the player's two floats and three zero words to 0x00770DA4, then runs the two refresh calls.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C478)]
	public static void RefreshPlayerFloats(uint player, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		float first = host.GetFirstFloat(player);
		float second = host.GetSecondFloat(player);
		host.ApplyFloatPair(player, 0, 0, 0, first, second);
		host.RefreshPlayerPrimary(player);
		host.RefreshPlayerSecondary(player);
	}

	/// <summary>
	/// The 0x0068C4C4 stat block merge: for each of the seven signed words, applies the delta at the same offset of the block at <paramref name="deltas"/> to the word of the block at +0x2B4 capped by the player's limit row
	/// (0x0068C574, run for real: it is a pure register-argument leaf that updates both words).
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="deltas">The address of the seven delta words, updated to the applied part.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C4C4)]
	public static void ApplyStatDeltas(uint player, uint deltas, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint limits = host.GetStatLimits(player);
		for (uint offset = 0; offset < 14; offset += 2)
		{
			uint currentAddress = memory.ReadUInt32(player + 0x2B4) + offset;
			short current = unchecked((short)memory.ReadUInt16(currentAddress));
			short delta = unchecked((short)memory.ReadUInt16(deltas + offset));
			short maximum = unchecked((short)memory.ReadUInt16(limits + offset));
			PlayerStatusController.ApplyCappedStatDelta(ref current, ref delta, maximum);
			memory.WriteUInt16(currentAddress, unchecked((ushort)current));
			memory.WriteUInt16(deltas + offset, unchecked((ushort)delta));
		}
	}

	/// <summary>
	/// The 0x0068C8E8 call: runs the virtual slot 0x70 of the table entry of kind 3 at +0xDF8 when it exists; otherwise fills a twelve-byte record through the player's virtual slot 0x10C (id 0x24) and consumes it.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C8E8)]
	public static void RunTableEntryOrFillRecord(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint entry = host.GetTableEntry(player + 0xDF8, 3);
		if (entry != 0)
		{
			host.CallVirtual(memory.ReadUInt32(memory.ReadUInt32(entry) + 0x70), entry, []);
			return;
		}

		Span<uint> record = stackalloc uint[3];
		host.FillRecord(memory.ReadUInt32(memory.ReadUInt32(player) + 0x10C), player, 0x24, record);
		host.ConsumeRecord(record);
	}

	/// <summary>The 0x0068CBD8 thunk: calls the virtual slot 0x3C of the object with the address of its +0x38 member.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068CBD8)]
	public static void CallSlot3CWithMember(uint instance, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(memory.ReadUInt32(memory.ReadUInt32(instance) + 0x3C), instance, [instance + 0x38]);
	}

	/// <summary>
	/// The 0x0068CD34 search: the first of the fourteen 0x124-byte entries from +0x84 of the palette bank at +0x45C that 0x007A31BC accepts for the bytes at +0x354 and +0x355; zero when there is no bank or no entry.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The entry address, or zero.</returns>
	[Original(0x0068CD34)]
	public static uint FindMatchingBankEntry(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint bank = memory.ReadUInt32(player + 0x45C);
		if (bank == 0)
			return 0;
		uint entry = bank + 0x84;
		for (int index = 0; index < 14; index++)
		{
			if (host.MatchBankEntry(entry, memory.ReadByte(player + 0x354), memory.ReadByte(player + 0x355)) != 0)
				return entry;
			entry += 0x124;
		}

		return 0;
	}

	/// <summary>The 0x0068CDA4 flag: sets bit 0 of the flags at +0x1C of the palette bank at +0x45C when the player has one.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0068CDA4)]
	public static void SetPaletteBankFlag(uint player, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint bank = memory.ReadUInt32(player + 0x45C);
		if (bank != 0)
			memory.WriteUInt32(bank + 0x1C, memory.ReadUInt32(bank + 0x1C) | 1);
	}

	/// <summary>The 0x0068CDB8 read: the byte at +1 of the entry of a palette bank (kind chosen by the first argument; the second picks the first or second half; the third indexes the four-byte entries).</summary>
	/// <param name="player">The player object (the thiscall register of the bank lookup).</param>
	/// <param name="kind">The bank kind.</param>
	/// <param name="half">Zero for the half at +4, otherwise the half at +0x3C.</param>
	/// <param name="index">The entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The byte.</returns>
	[Original(0x0068CDB8)]
	public static byte GetPaletteEntryByte(uint player, uint kind, uint half, uint index, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint bank = host.GetPaletteBankByKind(player, kind);
		return memory.ReadByte(unchecked(bank + (half == 0 ? 4u : 0x3Cu) + index * 4 + 1));
	}

	/// <summary>The 0x0068CDE0 write: stores the low bytes of two words in the category and sub action bytes of the entry of a palette bank (arguments as in <see cref="GetPaletteEntryByte"/>).</summary>
	/// <param name="player">The player object (the thiscall register of the bank lookup).</param>
	/// <param name="kind">The bank kind.</param>
	/// <param name="half">Zero for the half at +4, otherwise the half at +0x3C.</param>
	/// <param name="index">The entry index.</param>
	/// <param name="category">The word whose low byte goes to the first byte of the entry.</param>
	/// <param name="subAction">The word whose low byte goes to the second byte of the entry.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068CDE0)]
	public static void SetPaletteEntryBytes(uint player, uint kind, uint half, uint index, uint category, uint subAction, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint bank = host.GetPaletteBankByKind(player, kind);
		uint entry = unchecked(bank + (half == 0 ? 4u : 0x3Cu) + index * 4);
		memory.WriteByte(entry, unchecked((byte)(ushort)category));
		memory.WriteByte(entry + 1, unchecked((byte)(ushort)subAction));
	}

	/// <summary>The 0x0068CE14 test: whether the first dword of the active palette bank is zero.</summary>
	/// <param name="player">The player object (in <c>ecx</c> for the bank lookup).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when the dword is zero.</returns>
	[Original(0x0068CE14)]
	public static bool IsActiveBankFirstHalf(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return memory.ReadUInt32(host.GetActivePaletteBank(player)) == 0;
	}

	/// <summary>The 0x0068CE58 test: whether the palette slot may be used; slot 1 is also usable when the override holds or the byte test of 0x0068C160 passes, otherwise bit 0 of the entry's flag word at +2 must be clear.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="slot">The palette slot index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when the slot is usable.</returns>
	[Original(0x0068CE58)]
	public static bool IsPaletteSlotUsable(uint player, uint slot, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (slot == 1)
		{
			if (host.IsPaletteOverrideOn(player) != 0)
				return true;
			if (HasActivePaletteEntryEnabledByte(player, memory, host))
				return true;
		}

		uint bank = host.GetActivePaletteBank(player);
		uint flags = memory.ReadUInt16(unchecked(BankHalf(bank, memory) + slot * 4 + 2));
		return (flags & 1) == 0;
	}

	/// <summary>
	/// The 0x0068CEC0 probe: looks up the active bank of a player that has one and reads its entry byte, but returns zero on every path (the final branch of the original jumps to the next instruction).
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Always <see langword="false"/>.</returns>
	[Original(0x0068CEC0)]
	public static bool ProbeActiveBankEntryByte(uint player, INativeMemory memory, IPlayerSlotCommandHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(player + 0x45C) == 0)
			return false;
		uint bank = host.GetActivePaletteBank(player);
		_ = memory.ReadByte(BankHalf(bank, memory) + 1);
		return false;
	}

	private static uint BankHalf(uint bank, INativeMemory memory) => bank + (memory.ReadUInt32(bank) == 0 ? 4u : 0x3Cu);

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static int TruncateToInt32(double value) =>
		double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;
}
