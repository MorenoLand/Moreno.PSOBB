using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player table walks and the lock subcommands (<see cref="PlayerRosterTable"/>).</summary>
public interface IPlayerRosterTableHost : IPlayerRosterMemberHost
{
	/// <summary>0x0068D5AC: the player registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetPlayerById(uint id);

	/// <summary>0x006A9E70: returns 1 when the sender id of a received subcommand record is acceptable (thiscall, <c>ecx</c> points at a copy on the caller's stack).</summary>
	uint IsRecordSenderValid(ReadOnlySpan<byte> record);

	/// <summary>Calls the cdecl callback a table walk was given with one player pointer.</summary>
	void InvokeRosterCallback(uint callback, uint player);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the player's vtable) with the player in <c>ecx</c> and one stack argument (ret 4).</summary>
	void CallVirtualWithArgument(uint player, uint function, uint argument);
}

/// <summary>The 12-slot player table at <c>0x00A94254</c>: its walks and the 0x22 / 0x23 lock subcommands (<c>0x00691F70..0x006928E4</c>).</summary>
public static class PlayerRosterTable
{
	/// <summary>The player table: 12 player pointers indexed by player id.</summary>
	public const uint Table = 0x00A94254;

	/// <summary>The number of slots in <see cref="Table"/>.</summary>
	public const int SlotCount = 12;

	/// <summary>The global holding the local player's id.</summary>
	public const uint LocalIdGlobal = 0x00A9C4F4;

	/// <summary>The lock bit of the flags at +0x33C.</summary>
	public const uint LockFlag = 0x40000;

	/// <summary>Returns how many of the 12 slots hold a player.</summary>
	[Original(0x00691F70)]
	public static uint CountOccupiedSlots(INativeMemory memory)
	{
		uint count = 0;
		for (uint slot = 0; slot < SlotCount; slot++)
			if (memory.ReadUInt32(Table + slot * 4) != 0)
				count++;
		return count;
	}

	/// <summary>Calls <paramref name="callback"/> (cdecl) with every player in the table, in slot order.</summary>
	[Original(0x006926F4)]
	public static void ForEachPlayer(uint callback, INativeMemory memory, IPlayerRosterTableHost host)
	{
		for (uint slot = 0; slot < SlotCount; slot++)
		{
			uint player = memory.ReadUInt32(Table + slot * 4);
			if (player != 0)
				host.InvokeRosterCallback(callback, player);
		}
	}

	/// <summary>Calls <paramref name="callback"/> (cdecl) with every locally controlled player in the table, in slot order.</summary>
	[Original(0x0069271C)]
	public static void ForEachLocalPlayer(uint callback, INativeMemory memory, IPlayerRosterTableHost host)
	{
		for (uint slot = 0; slot < SlotCount; slot++)
		{
			uint player = memory.ReadUInt32(Table + slot * 4);
			if (player != 0 && PlayerRosterMember.Kind(player, memory) == PlayerRosterMember.LocalKind)
				host.InvokeRosterCallback(callback, player);
		}
	}

	/// <summary>Dispatches the lock subcommand 0x22 for the local player unless it is remotely controlled.</summary>
	[Original(0x00692748)]
	public static void SendLockSubcommand(INativeMemory memory, IPlayerRosterTableHost host) => SendLocalSubcommand(0x22, memory, host);

	/// <summary>Applies a received lock subcommand: when the sender is valid and the player is not flagged 0x4, sets the lock bit, flags the player for an update and clears bit 0x200000 (cdecl).</summary>
	[Original(0x0069278C)]
	public static void ApplyLockRecord(uint record, INativeMemory memory, IPlayerRosterTableHost host)
	{
		Span<byte> copy = stackalloc byte[4];
		BinaryPrimitives.WriteUInt32LittleEndian(copy, memory.ReadUInt32(record));
		if (host.IsRecordSenderValid(copy) == 0)
			return;
		uint player = host.GetPlayerById(BinaryPrimitives.ReadUInt16LittleEndian(copy[2..]));
		if (player == 0)
			return;
		uint flags = memory.ReadUInt32(player + 0x33C);
		if ((flags & 4) != 0)
			return;
		memory.WriteUInt32(player + 0x33C, flags | LockFlag);
		PlayerRosterMember.FlagForUpdate(player, memory, host);
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) & 0xFFDFFFFF);
	}

	/// <summary>Dispatches the unlock subcommand 0x23 for the local player unless it is remotely controlled.</summary>
	[Original(0x0069281C)]
	public static void SendUnlockSubcommand(INativeMemory memory, IPlayerRosterTableHost host) => SendLocalSubcommand(0x23, memory, host);

	/// <summary>Applies a received unlock subcommand: when the sender is valid, clears the lock bit of the player it names (cdecl).</summary>
	[Original(0x00692860)]
	public static void ApplyUnlockRecord(uint record, INativeMemory memory, IPlayerRosterTableHost host)
	{
		Span<byte> copy = stackalloc byte[4];
		BinaryPrimitives.WriteUInt32LittleEndian(copy, memory.ReadUInt32(record));
		if (host.IsRecordSenderValid(copy) == 0)
			return;
		uint player = host.GetPlayerById(BinaryPrimitives.ReadUInt16LittleEndian(copy[2..]));
		if (player != 0)
			memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) & ~LockFlag);
	}

	/// <summary>Passes the dword at +4 of a received record to the vtable slot +0x30 of the player whose id is the word at +2 (cdecl).</summary>
	[Original(0x006928C0)]
	public static void ApplyVirtualRecord(uint record, INativeMemory memory, IPlayerRosterTableHost host)
	{
		uint value = memory.ReadUInt32(record + 4);
		uint player = host.GetPlayerById(memory.ReadUInt16(record + 2));
		if (player != 0)
			host.CallVirtualWithArgument(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0x30), value);
	}

	private static void SendLocalSubcommand(byte command, INativeMemory memory, IPlayerRosterTableHost host)
	{
		Span<byte> record = stackalloc byte[4];
		record[0] = command;
		record[1] = 1;
		uint player = host.GetPlayerById(memory.ReadUInt32(LocalIdGlobal));
		if (player == 0 || PlayerRosterMember.Kind(player, memory) == PlayerRosterMember.RemoteKind)
			return;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(player + PlayerRosterMember.IdOffset));
		host.DispatchSubcommand(record);
	}
}
