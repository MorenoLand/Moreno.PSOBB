using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player network synchronisation handlers and of the player sync record packer.</summary>
public interface IPlayerNetSyncHost
{
	/// <summary>0x0069792C: the equipment object at <paramref name="index"/> of the table at <paramref name="table"/>, or zero (thiscall, one argument, ret 4).</summary>
	/// <param name="table">The equipment table (<c>this</c>).</param>
	/// <param name="index">The table index.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetEquipmentObject(uint table, uint index);

	/// <summary>Calls the virtual function at <paramref name="function"/> on <paramref name="instance"/> with one argument (thiscall, ret 4).</summary>
	/// <param name="instance">The object (<c>this</c>).</param>
	/// <param name="function">The function address read from the object's vtable.</param>
	/// <param name="argument">The argument.</param>
	void CallVirtual(uint instance, uint function, uint argument);

	/// <summary>Calls the virtual function at <paramref name="function"/> on <paramref name="instance"/> without arguments (thiscall).</summary>
	/// <param name="instance">The object (<c>this</c>).</param>
	/// <param name="function">The function address read from the object's vtable.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function);

	/// <summary>0x006A5340: fills the record at <paramref name="buffer"/> from the player's effect table (thiscall, one argument, ret 4).</summary>
	/// <param name="table">The table (<c>this</c>).</param>
	/// <param name="buffer">The destination record.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint FillEffectRecord(uint table, uint buffer);

	/// <summary>0x006AD238: packs one equipment slot byte (cdecl, three arguments).</summary>
	/// <param name="value">The slot byte (zero-extended).</param>
	/// <param name="first">The first destination.</param>
	/// <param name="second">The second destination.</param>
	void PackSlotByte(byte value, uint first, uint second);

	/// <summary>0x00770B58: applies a slot value to the player (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The player (<c>this</c>).</param>
	/// <param name="value">The value.</param>
	void ApplySlotValue(uint instance, uint value);

	/// <summary>0x0061CDB0: the one-byte nullsub; the log carries the register <c>ecx</c> and the first stack word whatever the caller left there.</summary>
	/// <param name="ecx">The register <c>ecx</c> at the call.</param>
	/// <param name="argument">The first stack word at the call.</param>
	void Nullsub(uint ecx, uint argument);

	/// <summary>0x006A98C0: validates the 8-byte subcommand 0x21 record on the caller's stack (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ValidateSubcommand21(ReadOnlySpan<byte> record);

	/// <summary>0x006A9850: validates the 8-byte subcommand 0x1F record on the caller's stack (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ValidateSubcommand1F(ReadOnlySpan<byte> record);

	/// <summary>0x006A9888: validates the 24-byte subcommand 0x20 record on the caller's stack (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ValidateSubcommand20(ReadOnlySpan<byte> record);

	/// <summary>0x006A98E8: validates the 16-byte subcommand 0xAE record on the caller's stack (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ValidateSubcommandAE(ReadOnlySpan<byte> record);

	/// <summary>0x006A99FC: validates the 20-byte subcommand 0x2C record on the caller's stack (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ValidateSubcommand2C(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: validates the 8-byte subcommand 0x27 record on the caller's stack (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ValidateSubcommand27(ReadOnlySpan<byte> record);

	/// <summary>0x0080C2DC: converts a value through a table lookup, giving 0xFFFFFFFF when it has no entry (cdecl, one argument).</summary>
	/// <param name="value">The value.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint ConvertValue(uint value);

	/// <summary>0x008004FC: hands the 24-byte record on the caller's stack to the local message queue (thiscall).</summary>
	/// <param name="record">The record bytes.</param>
	void QueueLocalRecord(ReadOnlySpan<byte> record);

	/// <summary>0x008003E0: sends the record on the caller's stack to the network layer (thiscall); 20 bytes for the position record, 12 for the 0x28 record.</summary>
	/// <param name="record">The record bytes.</param>
	void SendRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0068BE84: the hotbar lock state (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetHotbarLock();

	/// <summary>0x00800464: sends the 16-byte record on the caller's stack for a slot (thiscall, one argument, ret 4).</summary>
	/// <param name="record">The record bytes.</param>
	/// <param name="slot">The slot argument.</param>
	void SendRecordForSlot(ReadOnlySpan<byte> record, uint slot);

	/// <summary>0x00698A08: runs an action on the player (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The player (<c>this</c>).</param>
	/// <param name="action">The first stack argument.</param>
	/// <param name="parameter">The second stack argument.</param>
	void RunAction(uint instance, uint action, uint parameter);

	/// <summary>0x0077D578: shifts down the pending timer table (cdecl, no arguments).</summary>
	void ShiftTimerTable();

	/// <summary>0x006877B0: tests whether the player's id at +0x3F0 equals the global at 0x00AAFCA0 (thiscall).</summary>
	/// <param name="instance">The player (<c>this</c>).</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsSyncedPlayer(uint instance);

	/// <summary>0x00578EB0: applies a position pair to the player (cdecl, three arguments).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="first">The sign-extended word at +6 of the record.</param>
	/// <param name="second">The sign-extended word at +4 of the record.</param>
	void ApplyPositionPair(uint instance, int first, int second);

	/// <summary>0x006A47EC: the network mode value (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetNetworkMode();

	/// <summary>0x00415CEC: the byte at 0x00A3B1F0 (cdecl, no arguments); the callers sign-extend its low byte.</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	int GetBuildByte();

	/// <summary>0x006DC358: the build mode query (cdecl, one argument).</summary>
	/// <param name="value">The argument.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetBuildMode(int value);

	/// <summary>0x0082C204: returns its argument (cdecl, one argument).</summary>
	/// <param name="value">The argument.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint EchoValue(int value);

	/// <summary>0x00814298: reports a failed assertion (cdecl, four arguments, the last three zero).</summary>
	/// <param name="code">The message code.</param>
	void ReportAssertion(uint code);

	/// <summary>0x006A6A60: finds the effect entry for an id in the table (thiscall, one argument, ret 4).</summary>
	/// <param name="table">The table (<c>this</c>).</param>
	/// <param name="id">The id.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint FindEffectEntry(uint table, uint id);

	/// <summary>0x006A60DC: the object of an effect entry, or zero (thiscall).</summary>
	/// <param name="entry">The entry (<c>this</c>).</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetEntryObject(uint entry);

	/// <summary>0x006A43B8: queues an effect record for a player (thiscall on the table plus 0x20, four arguments, ret 0x10).</summary>
	/// <param name="table">The queue (<c>this</c>).</param>
	/// <param name="first">The player's address plus 0x920.</param>
	/// <param name="player">The player.</param>
	/// <param name="buffer">The 20-byte effect record.</param>
	/// <param name="last">The last argument.</param>
	void QueueEffect(uint table, uint first, uint player, ReadOnlySpan<byte> buffer, uint last);

	/// <summary>0x005C425C: fills the 20-byte record from an object (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object (<c>this</c>).</param>
	/// <param name="buffer">The record.</param>
	void ReadObjectState(uint instance, Span<byte> buffer);

	/// <summary>0x005D2484: updates the 20-byte record with a byte value (thiscall, one argument, ret 4).</summary>
	/// <param name="buffer">The record (<c>this</c>).</param>
	/// <param name="value">The zero-extended byte.</param>
	void UpdateRecordByte(Span<byte> buffer, uint value);

	/// <summary>0x005D2998: initialises the record at <paramref name="offset"/> of <paramref name="buffer"/> from a value (thiscall, one argument, ret 4).</summary>
	/// <param name="buffer">The caller's stack buffer.</param>
	/// <param name="offset">The byte offset of the record (<c>this</c>) in the buffer.</param>
	/// <param name="value">The value.</param>
	void InitializeRecord(Span<byte> buffer, int offset, uint value);

	/// <summary>0x00687C48: the local-game flag (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetLocalGameFlag();

	/// <summary>0x006A57D8: collects the player's effect records into the nine-element array (thiscall, two arguments, ret 8).</summary>
	/// <param name="table">The table (<c>this</c>).</param>
	/// <param name="player">The player.</param>
	/// <param name="array">The caller's 9 x 0x1C-byte array.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	int CollectEffects(uint table, uint player, Span<byte> array);

	/// <summary>0x006A3F9C: queues the collected effect records (thiscall on the table plus 0x20, four arguments, ret 0x10).</summary>
	/// <param name="table">The queue (<c>this</c>).</param>
	/// <param name="positionRecord">The global position record at 0x00AAB4C0.</param>
	/// <param name="player">The player.</param>
	/// <param name="array">The caller's array.</param>
	/// <param name="count">The number of collected records.</param>
	void QueueEffects(uint table, uint positionRecord, uint player, ReadOnlySpan<byte> array, int count);

	/// <summary>0x006A6540: applies an effect id to the player's table (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="table">The table (<c>this</c>).</param>
	/// <param name="player">The first argument.</param>
	/// <param name="id">The second argument.</param>
	/// <param name="flag">The third argument.</param>
	void ApplyEffect(uint table, uint player, uint id, uint flag);

	/// <summary>0x0068DD44: refreshes the player's effect object (thiscall, no arguments).</summary>
	/// <param name="instance">The player (<c>this</c>).</param>
	void RefreshEffectObject(uint instance);
}

/// <summary>
/// The player network synchronisation handlers: subcommand receivers that copy a validated record into a player, the senders of the matching records, and the packer of the 0x4B8-byte player sync record.
/// </summary>
public static class PlayerNetSyncHandlers
{
	/// <summary>The player pointer table (twelve slots).</summary>
	public const uint PlayerTable = 0x00A94254;

	/// <summary>The local player's slot number.</summary>
	public const uint LocalSlot = 0x00A9C4F4;

	/// <summary>The float added to the player's height when queueing effects.</summary>
	public const uint EffectHeightOffset = 0x0093C728;

	/// <summary>The global position record handed to the effect queue (X at +0, height at +4, Z at +8).</summary>
	public const uint EffectPosition = 0x00AAB4C0;

	private const uint EquipmentTable = 0xDF8;
	private const uint EffectTable = 0xDF4;

	/// <summary>Packs the player into the sync record at <paramref name="destination"/> (thiscall, ret 4).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="destination">The 0x4B8-byte destination record.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068CEE8)]
	public static void PackSyncRecord(uint instance, uint destination, INativeMemory memory, IPlayerNetSyncHost host)
	{
		uint d = destination;
		memory.WriteUInt16(d, memory.ReadUInt16(instance + 0x1C));
		memory.WriteUInt16(d + 2, memory.ReadUInt16(instance + 0x2E));
		memory.WriteUInt32(d + 4, memory.ReadUInt32(instance + 0x30) & 0xFDFFFFFFu);
		memory.WriteUInt32(d + 8, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(d + 0xC, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(d + 0x10, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(d + 0x14, memory.ReadUInt32(instance + 0x5C));
		memory.WriteUInt32(d + 0x18, memory.ReadUInt32(instance + 0x60));
		memory.WriteUInt32(d + 0x1C, memory.ReadUInt32(instance + 0x64));
		memory.WriteUInt16(d + 0x20, memory.ReadUInt16(instance + 0x32E));
		memory.WriteUInt16(d + 0x22, memory.ReadUInt16(instance + 0x334));
		for (uint offset = 0; offset < 15 * 4; offset += 4)
			memory.WriteUInt32(d + 0x28 + offset, memory.ReadUInt32(instance + 0x25C + offset));
		memory.WriteUInt32(d + 0x68, memory.ReadUInt32(instance + 0xEB0));
		memory.WriteUInt32(d + 0x6C, memory.ReadUInt32(instance + 0xEB4));
		memory.WriteUInt32(d + 0x70, memory.ReadUInt32(instance + 0x8FC));
		memory.WriteUInt32(d + 0x74, memory.ReadUInt32(instance + 0x900));
		memory.WriteUInt16(d + 0x78, memory.ReadUInt16(instance + 0x904));
		memory.WriteUInt16(d + 0x7A, memory.ReadUInt16(instance + 0x906));
		memory.WriteUInt32(d + 0x7C, memory.ReadUInt32(instance + 0x908));
		memory.WriteUInt32(d + 0x80, memory.ReadUInt32(instance + 0x90C));
		memory.WriteUInt32(d + 0x84, memory.ReadUInt32(instance + 0x910));
		memory.WriteUInt32(d + 0x88, memory.ReadUInt32(instance + 0x914));
		memory.WriteUInt32(d + 0x8C, memory.ReadUInt32(instance + 0x918));
		memory.WriteUInt32(d + 0x90, memory.ReadUInt32(instance + 0x91C));
		memory.WriteUInt32(d + 0x94, memory.ReadUInt32(instance + 0x92C));
		memory.WriteUInt16(d + 0x98, memory.ReadUInt16(instance + 0x808));
		memory.WriteUInt16(d + 0x9A, memory.ReadUInt16(instance + 0x80A));
		memory.WriteUInt32(d + 0x9C, memory.ReadUInt32(instance + 0x80C));
		memory.WriteUInt32(d + 0xA0, memory.ReadUInt32(instance + 0x810));
		memory.WriteUInt32(d + 0xA4, memory.ReadUInt32(instance + 0x814));
		memory.WriteUInt32(d + 0xA8, memory.ReadUInt32(instance + 0x818));
		memory.WriteUInt32(d + 0xAC, memory.ReadUInt32(instance + 0x3EC));
		memory.WriteUInt32(d + 0x4A8, memory.ReadUInt32(instance + 0x3F0));
		memory.WriteUInt32(d + 0xB0, memory.ReadUInt32(instance + 0x33C));
		memory.WriteUInt32(d + 0x64, ReadValueBelowEightOrOne(instance, memory));
		for (uint offset = 0; offset < 28 * 4; offset += 4)
			memory.WriteUInt32(d + 0xC8 + offset, memory.ReadUInt32(instance + 0x930 + offset));
		memory.WriteUInt32(d + 0x15C, host.FillEffectRecord(memory.ReadUInt32(instance + EffectTable), d + 0x160));

		uint signedWord = (uint)(int)(short)memory.ReadUInt16(instance + 0x334);
		uint unsignedWord = memory.ReadUInt16(instance + 0x336);
		uint equipment = instance + EquipmentTable;
		CallEquipmentVirtuals(equipment, 0x54, memory, host);

		uint source = memory.ReadUInt32(instance + 0x2B4);
		memory.WriteUInt16(d + 0x138, memory.ReadUInt16(source));
		memory.WriteUInt16(d + 0x13A, memory.ReadUInt16(source + 2));
		memory.WriteUInt16(d + 0x13C, memory.ReadUInt16(source + 4));
		memory.WriteUInt16(d + 0x13E, memory.ReadUInt16(source + 6));
		memory.WriteUInt16(d + 0x140, memory.ReadUInt16(source + 8));
		memory.WriteUInt16(d + 0x142, memory.ReadUInt16(source + 0xA));
		memory.WriteUInt16(d + 0x144, memory.ReadUInt16(source + 0xC));
		memory.WriteUInt16(d + 0x146, memory.ReadUInt16(source + 0xE));
		memory.WriteUInt32(d + 0x148, memory.ReadUInt32(source + 0x10));
		memory.WriteUInt32(d + 0x14C, memory.ReadUInt32(source + 0x14));
		memory.WriteUInt32(d + 0x150, memory.ReadUInt32(source + 0x18));
		memory.WriteUInt32(d + 0x154, memory.ReadUInt32(source + 0x1C));
		memory.WriteUInt32(d + 0x158, memory.ReadUInt32(source + 0x20));
		memory.WriteUInt16(d + 0x24, memory.ReadUInt16(instance + 0x2C0));
		memory.WriteUInt16(d + 0x26, memory.ReadUInt16(instance + 0x2C2));
		memory.WriteByte(d + 0x243, memory.ReadByte(instance + 0x384));
		memory.WriteByte(d + 0x25F, memory.ReadByte(instance + 0x385));
		memory.WriteByte(d + 0x27B, memory.ReadByte(instance + 0x386));
		memory.WriteByte(d + 0x297, memory.ReadByte(instance + 0x387));
		memory.WriteByte(d + 0x2B3, memory.ReadByte(instance + 0x388));
		for (uint slot = 0; slot < 19; slot++)
			host.PackSlotByte(memory.ReadByte(instance + 0x4A8 + slot), d + 0xB4 + slot, d + 0x162 + 0x1C * slot);

		CallEquipmentVirtuals(equipment, 0x50, memory, host);
		host.ApplySlotValue(instance, signedWord);
		memory.WriteUInt16(instance + 0x336, (ushort)unsignedWord);
		host.Nullsub(instance, d);
		uint packed = memory.ReadUInt32(instance + 0x454);
		memory.WriteByte(d + 0x163, (byte)packed);
		memory.WriteByte(d + 0x17F, (byte)(packed >> 8));
		memory.WriteByte(d + 0x19B, (byte)(packed >> 16));
		memory.WriteByte(d + 0x1B7, (byte)(packed >> 24));
		memory.WriteByte(d + 0x2CF, memory.ReadByte(instance + 0x344));
		memory.WriteByte(d + 0x2EB, memory.ReadByte(instance + 0x345));
		memory.WriteByte(d + 0x307, memory.ReadByte(instance + 0x346));
		memory.WriteUInt32(d + 0x4AC, memory.ReadUInt32(instance + 0x41C));
		memory.WriteUInt32(d + 0x4B0, memory.ReadUInt32(instance + 0x420));
		memory.WriteUInt32(d + 0x4B4, memory.ReadUInt32(instance + 0x424));
		uint record = d + 0x168;
		do
		{
			host.Nullsub(record, instance);
			record += 0x1C;
		}
		while ((int)(d + 0x4B0) > (int)record);
	}

	private static void CallEquipmentVirtuals(uint equipment, uint vtableOffset, INativeMemory memory, IPlayerNetSyncHost host)
	{
		for (uint index = 0; index < 13; index++)
		{
			uint item = host.GetEquipmentObject(equipment, index);
			if (item != 0)
				host.CallVirtual(item, memory.ReadUInt32(memory.ReadUInt32(item) + vtableOffset), 1);
		}
	}

	/// <summary>Returns the dword at +0x3C8 when it lies in 0..7, otherwise 1 (thiscall).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The address space.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0068D3E0)]
	public static uint ReadValueBelowEightOrOne(uint instance, INativeMemory memory)
	{
		int value = (int)memory.ReadUInt32(instance + 0x3C8);
		return value >= 0 && value < 8 ? (uint)value : 1u;
	}

	/// <summary>Looks up a player by slot the way the register entry <c>0x0068D5AC</c> of the slot lookup does: zero for 0xFFFF, a negative or an out-of-range slot.</summary>
	private static uint LookupPlayer(INativeMemory memory, uint slot) =>
		slot == 0xFFFF || (int)slot < 0 || (int)slot >= 12 ? 0 : memory.ReadUInt32(PlayerTable + slot * 4);

	private static uint Dword(ReadOnlySpan<byte> bytes, int offset) => BitConverter.ToUInt32(bytes.Slice(offset, 4));

	private static void SetDword(Span<byte> bytes, int offset, uint value) => BitConverter.TryWriteBytes(bytes.Slice(offset, 4), value);

	private static ushort Word(ReadOnlySpan<byte> bytes, int offset) => BitConverter.ToUInt16(bytes.Slice(offset, 2));

	private static void SetWord(Span<byte> bytes, int offset, ushort value) => BitConverter.TryWriteBytes(bytes.Slice(offset, 2), value);

	private static void ReadPacket(Span<byte> record, uint packet, INativeMemory memory)
	{
		for (int offset = 0; offset < record.Length; offset += 4)
			SetDword(record, offset, memory.ReadUInt32(packet + (uint)offset));
	}

	/// <summary>Subcommand 0x21: stores the converted value at +0x3EC/+0x3F0 of the addressed player, flagging a changed value of a state-2 player with 0x40000 (cdecl).</summary>
	/// <param name="packet">The address of the 8-byte packet.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068D3F8)]
	public static void HandleSubcommand21(uint packet, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[8];
		ReadPacket(record, packet, memory);
		if (host.ValidateSubcommand21(record) == 0)
			return;
		uint player = LookupPlayer(memory, Word(record, 2));
		if (player == 0)
			return;
		uint value = Dword(record, 4);
		if ((short)memory.ReadUInt16(player + 0x32C) == 2 && value != memory.ReadUInt32(player + 0x3F0))
			memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 0x40000u);
		memory.WriteUInt32(player + 0x3EC, host.ConvertValue(value));
		memory.WriteUInt32(player + 0x3F0, value);
	}

	/// <summary>Subcommand 0x1F: stores the converted value for the addressed player, then sends the local player's position and state records unless it is in state 2 (cdecl).</summary>
	/// <param name="packet">The address of the 8-byte packet.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068D488)]
	public static void HandleSubcommand1F(uint packet, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[8];
		ReadPacket(record, packet, memory);
		if (host.ValidateSubcommand1F(record) == 0)
			return;
		uint player = LookupPlayer(memory, Word(record, 2));
		if (player != 0)
		{
			uint value = Dword(record, 4);
			memory.WriteUInt32(player + 0x3EC, host.ConvertValue(value));
			memory.WriteUInt32(player + 0x3F0, value);
		}
		player = LookupPlayer(memory, memory.ReadUInt32(LocalSlot));
		if (player == 0 || (short)memory.ReadUInt16(player + 0x32C) == 2)
			return;
		Span<byte> position = stackalloc byte[24];
		position[0] = 0x20;
		position[1] = 6;
		SetWord(position, 2, memory.ReadUInt16(player + 0x1C));
		SetDword(position, 4, memory.ReadUInt32(player + 0x3F0));
		SetDword(position, 8, memory.ReadUInt32(player + 0x38));
		SetDword(position, 0xC, memory.ReadUInt32(player + 0x3C));
		SetDword(position, 0x10, memory.ReadUInt32(player + 0x40));
		SetDword(position, 0x14, memory.ReadUInt32(player + 0x60));
		host.QueueLocalRecord(position);
		if (host.GetHotbarLock() == 0)
			return;
		Span<byte> state = stackalloc byte[16];
		state[0] = 0xAE;
		state[1] = 4;
		SetWord(state, 2, memory.ReadUInt16(player + 0x1C));
		SetWord(state, 4, memory.ReadUInt16(player + 0xB8));
		SetWord(state, 6, 0);
		SetDword(state, 8, memory.ReadUInt32(player + 0x33C));
		SetDword(state, 0xC, memory.ReadUInt32(player + 0xC0));
		host.SendRecordForSlot(state, Word(record, 2));
	}

	/// <summary>Subcommand 0x20: copies a position, the converted id and the value at +0x14 into the addressed player and flags it with 0x400000 (cdecl).</summary>
	/// <param name="packet">The address of the 24-byte packet.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068D5C8)]
	public static void HandleSubcommand20(uint packet, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[24];
		ReadPacket(record, packet, memory);
		if (host.ValidateSubcommand20(record) == 0)
			return;
		uint player = LookupPlayer(memory, Word(record, 2));
		if (player == 0)
			return;
		memory.WriteUInt32(player + 0x38, Dword(record, 8));
		memory.WriteUInt32(player + 0x3C, Dword(record, 0xC));
		memory.WriteUInt32(player + 0x40, Dword(record, 0x10));
		memory.WriteUInt32(player + 0x3EC, host.ConvertValue(Dword(record, 4)));
		memory.WriteUInt32(player + 0x3F0, Dword(record, 4));
		uint flags = memory.ReadUInt32(player + 0x33C);
		memory.WriteUInt32(player + 0x60, Dword(record, 0x14));
		memory.WriteUInt32(player + 0x33C, flags | 0x400000u);
	}

	/// <summary>Subcommand 0xAE: when the hotbar lock is set and the addressed player lacks flag 0x1000000 at +0x328, merges the record's 0x1C000000 flags into +0x33C and runs action 0x18 (cdecl).</summary>
	/// <param name="packet">The address of the 16-byte packet.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068D690)]
	public static void HandleSubcommandAE(uint packet, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[16];
		ReadPacket(record, packet, memory);
		if (host.ValidateSubcommandAE(record) == 0)
			return;
		uint player = LookupPlayer(memory, Word(record, 2));
		if (player == 0 || host.GetHotbarLock() == 0)
			return;
		if ((memory.ReadUInt32(player + 0x328) & 0x1000000u) != 0)
			return;
		uint flags = Dword(record, 8);
		if ((flags & 0x4000000u) == 0)
			return;
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | (flags & 0x1C000000u));
		host.RunAction(player, 0x18, 0);
	}

	/// <summary>Subcommand 0x2C: copies the record into +0x808..+0x818 of the addressed player, sets flag 1 at +0x33C, shifts the timer table and, for a synced player without flag 4, applies the position pair (cdecl).</summary>
	/// <param name="packet">The address of the 20-byte packet.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068D734)]
	public static void HandleSubcommand2C(uint packet, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[20];
		ReadPacket(record, packet, memory);
		if (host.ValidateSubcommand2C(record) == 0)
			return;
		uint player = LookupPlayer(memory, Word(record, 2));
		if (player == 0)
			return;
		memory.WriteUInt16(player + 0x80A, Word(record, 6));
		memory.WriteUInt16(player + 0x808, Word(record, 4));
		memory.WriteUInt32(player + 0x814, Dword(record, 8));
		memory.WriteUInt32(player + 0x818, Dword(record, 0xC));
		memory.WriteUInt32(player + 0x810, Dword(record, 0x10));
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 1u);
		host.ShiftTimerTable();
		if ((memory.ReadUInt32(player + 0x33C) & 4u) != 0)
			return;
		if (host.IsSyncedPlayer(player) == 0)
			return;
		host.ApplyPositionPair(player, (short)Word(record, 6), (short)Word(record, 4));
	}

	/// <summary>Sends the position record of the player (unless it is in state 2), flags it with 2 and queues the effect object found for <paramref name="id"/> with the byte <paramref name="mode"/> (thiscall, ret 8).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="id">The effect id.</param>
	/// <param name="mode">The mode; its low byte goes into the effect record, the whole value is compared with the object's virtual result.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068D878)]
	public static void QueueEffectForId(uint instance, uint id, uint mode, INativeMemory memory, IPlayerNetSyncHost host)
	{
		if (host.GetNetworkMode() != 0)
		{
			if (host.GetBuildMode((sbyte)host.GetBuildByte()) != 0 || host.EchoValue((sbyte)host.GetBuildByte()) != 1)
			{
				host.ReportAssertion(0x575);
				return;
			}
		}
		uint entry = host.FindEffectEntry(memory.ReadUInt32(instance + EffectTable), id);
		if (entry == 0)
			return;
		uint effectObject = host.GetEntryObject(entry);
		if (effectObject == 0)
			return;
		if (instance == 0 || (short)memory.ReadUInt16(instance + 0x32C) != 2)
			SendPositionRecord(instance, memory, host);
		Span<byte> buffer = stackalloc byte[20];
		buffer.Clear();
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 2u);
		host.ReadObjectState(effectObject, buffer);
		host.UpdateRecordByte(buffer, (byte)mode);
		uint last = Dword(buffer, 0xC);
		uint result = host.CallVirtual(effectObject, memory.ReadUInt32(memory.ReadUInt32(effectObject) + 0x88));
		if ((int)(result - mode) > 0)
			SetDword(buffer, 0xC, 0xFFFFFFFF);
		host.QueueEffect(memory.ReadUInt32(instance + EffectTable) + 0x20, instance + 0x920, instance, buffer, last);
	}

	/// <summary>Sends the 20-byte position record (subcommand 0x2C, id 0x384, the player's X and Z) the two effect queuers share.</summary>
	private static void SendPositionRecord(uint player, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[20];
		record[0] = 0x2C;
		record[1] = 5;
		SetWord(record, 2, memory.ReadUInt16(player + 0x1C));
		SetWord(record, 4, 0x384);
		SetWord(record, 6, 0);
		SetDword(record, 8, memory.ReadUInt32(player + 0x38));
		SetDword(record, 0xC, memory.ReadUInt32(player + 0x40));
		SetDword(record, 0x10, 0);
		host.SendRecord(record);
	}

	/// <summary>Collects the player's effect records, stamps each initialised one with the player's effect value and queues them at the player's position (thiscall); a player of state 3 or 6, or without an effect table, queues nothing.</summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	/// <remarks>The original's local array holds nine 0x1C-byte elements and indexes it unchecked, so a collect count above 8 would write past it.</remarks>
	[Original(0x0068D9C4)]
	public static void QueueActiveEffects(uint instance, INativeMemory memory, IPlayerNetSyncHost host)
	{
		uint table = memory.ReadUInt32(instance + EffectTable);
		if (table == 0)
			return;
		short state = (short)memory.ReadUInt16(instance + 0x32C);
		if (state == 3 || state == 6)
			return;
		Span<byte> array = stackalloc byte[9 * 0x1C];
		array.Clear();
		int count = 0;
		if (host.GetLocalGameFlag() != 0)
		{
			if (HasStatusFlag1000000(instance, memory) == 0)
				count = host.CollectEffects(table, instance, array);
			uint effect = memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x20);
			if (effect != 0)
			{
				int element = count * 0x1C;
				SetDword(array, element + 4, 0xFFFFFFFF);
				host.InitializeRecord(array, element + 8, effect);
				SetDword(array, element + 0x14, 0xFFFFFFFF);
				count++;
			}
		}
		else
		{
			if (HasStatusFlag1000000(instance, memory) != 0)
				return;
			count = host.CollectEffects(table, instance, array);
		}
		if (count <= 0)
			return;
		float height = (float)((double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(EffectHeightOffset))
			+ BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x3C)));
		memory.WriteUInt32(EffectPosition + 4, BitConverter.SingleToUInt32Bits(height));
		memory.WriteUInt32(EffectPosition, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(EffectPosition + 8, memory.ReadUInt32(instance + 0x40));
		host.QueueEffects(table + 0x20, EffectPosition, instance, array, count);
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 2u);
	}

	/// <summary>Returns 1 when flag 0x1000000 of the dword at +0x33C is set, otherwise 0 (thiscall).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The address space.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0068DAE8)]
	public static uint HasStatusFlag1000000(uint instance, INativeMemory memory) =>
		(memory.ReadUInt32(instance + 0x33C) & 0x1000000u) != 0 ? 1u : 0u;

	/// <summary>Sends the position record of the player (unless it is in state 2), flags it with 2 and queues an effect record initialised from <paramref name="count"/>, if that is positive (thiscall, ret 4).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="count">The value for the effect record; nothing happens when it is not positive.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068DB00)]
	public static void QueueCountEffect(uint instance, int count, INativeMemory memory, IPlayerNetSyncHost host)
	{
		if (count <= 0)
			return;
		if (instance == 0 || (short)memory.ReadUInt16(instance + 0x32C) != 2)
			SendPositionRecord(instance, memory, host);
		Span<byte> buffer = stackalloc byte[20];
		buffer.Clear();
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 2u);
		host.InitializeRecord(buffer, 0, (uint)count);
		SetDword(buffer, 0xC, 0xFFFFFFFF);
		host.QueueEffect(memory.ReadUInt32(instance + EffectTable) + 0x20, instance + 0x920, instance, buffer, 0xFFFFFFFF);
	}

	/// <summary>Subcommand 0x27: calls the virtual function at +0x74 of the effect object found for the id in the packet (cdecl).</summary>
	/// <param name="packet">The address of the 8-byte packet.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068DC5C)]
	public static void HandleSubcommand27(uint packet, INativeMemory memory, IPlayerNetSyncHost host)
	{
		Span<byte> record = stackalloc byte[8];
		ReadPacket(record, packet, memory);
		if (host.ValidateSubcommand27(record) == 0)
			return;
		uint player = LookupPlayer(memory, Word(record, 2));
		if (player == 0)
			return;
		uint entry = host.FindEffectEntry(memory.ReadUInt32(player + EffectTable), Dword(record, 4));
		if (entry == 0)
			return;
		uint effectObject = host.GetEntryObject(entry);
		if (effectObject == 0)
			return;
		host.CallVirtual(effectObject, memory.ReadUInt32(memory.ReadUInt32(effectObject) + 0x74));
	}

	/// <summary>Sends subcommand 0x28 for the player, applies the effect id to its effect table with flag 1 and refreshes its effect object (thiscall, ret 8).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="first">The first argument of the 0x28 record.</param>
	/// <param name="second">The second argument of the 0x28 record, also the effect id.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068DCC8)]
	public static void SendSubcommand28AndApplyEffect(uint instance, uint first, uint second, INativeMemory memory, IPlayerNetSyncHost host)
	{
		SendSubcommand28(instance, first, second, memory, host);
		host.ApplyEffect(memory.ReadUInt32(instance + EffectTable), instance, second, 1);
		host.RefreshEffectObject(instance);
	}

	/// <summary>Sends the 12-byte subcommand 0x28 record with the two arguments unless the player is in state 2 (thiscall, ret 8).</summary>
	/// <param name="instance">The player.</param>
	/// <param name="first">The dword at +4 of the record.</param>
	/// <param name="second">The dword at +8 of the record.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	/// <remarks>A null <paramref name="instance"/> falls through to the send and reads the word at address 0x1C, as the original does.</remarks>
	[Original(0x0068DCF8)]
	public static void SendSubcommand28(uint instance, uint first, uint second, INativeMemory memory, IPlayerNetSyncHost host)
	{
		if (instance != 0 && (short)memory.ReadUInt16(instance + 0x32C) == 2)
			return;
		Span<byte> record = stackalloc byte[12];
		record[0] = 0x28;
		record[1] = 3;
		SetWord(record, 2, memory.ReadUInt16(instance + 0x1C));
		SetDword(record, 4, first);
		SetDword(record, 8, second);
		host.SendRecord(record);
	}
}
