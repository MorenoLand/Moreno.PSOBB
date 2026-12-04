using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the revival handler and its helpers (<see cref="PlayerRosterRevival"/>).</summary>
public interface IPlayerRosterRevivalHost : IPlayerRosterTableHost, INativeObjectHost
{
	/// <summary>0x005D6A3C: clears a 0x14-byte item query (thiscall, <c>ecx</c> points at the caller's stack record).</summary>
	void ClearItemQuery(Span<byte> query);

	/// <summary>0x006A4E50: finds the inventory node matching an item query (thiscall on the inventory, one argument pointing at the caller's stack record, ret 4); zero when none.</summary>
	uint FindInventoryItem(uint inventory, ReadOnlySpan<byte> query);

	/// <summary>0x006A60DC: the item data of an inventory node (thiscall); zero when none.</summary>
	uint ResolveInventoryItem(uint node);

	/// <summary>0x0068FD74: prepares the revival item use (thiscall).</summary>
	void PrepareRevivalItemUse(uint player);

	/// <summary>0x0068FB8C: nonzero when the revival item use needs no subcommand (thiscall).</summary>
	uint IsRevivalItemUseHandled(uint player);

	/// <summary>0x0068DD44: completes the revival item use after its subcommand (thiscall).</summary>
	void CompleteRevivalItemUse(uint player);

	/// <summary>0x00687C48: nonzero when the room state at 0x00A94290 is active (no arguments).</summary>
	uint IsRoomStateActive();

	/// <summary>0x006A8EFC: the room state mode; only its low byte is used (thiscall on 0x00A94290).</summary>
	uint GetRoomStateMode(uint state);

	/// <summary>0x006A9248: takes the flag held by the member at +0x82C (thiscall); zero when it was clear.</summary>
	uint TakeMember82CFlag(uint member);

	/// <summary>0x0069ACD4: finishes the revival handling of a player (thiscall).</summary>
	void FinishRevival(uint player);

	/// <summary>0x00695444: applies the room state to the reviving player (thiscall).</summary>
	void ApplyRoomRevival(uint player);

	/// <summary>0x006A8F7C: the room state value at +0x16; only its low word is used, signed (thiscall on 0x00A94290).</summary>
	uint GetRoomStateWord16(uint state);

	/// <summary>0x007778D8: the word at +0x2D8 of the player (thiscall).</summary>
	uint GetPlayerWord2D8(uint player);

	/// <summary>0x007BA9EC: the entity kind of an id word (cdecl, one argument); only its low word is used.</summary>
	uint ClassifyEntityKind(uint word);

	/// <summary>0x006859A0: sends the room value for the player (thiscall, one argument, ret 4).</summary>
	void SendRoomValue(uint player, uint value);

	/// <summary>0x006A8F8C: the room state value at +0x18; only its low byte is used (thiscall on 0x00A94290).</summary>
	uint GetRoomStateWord18(uint state);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the player's vtable) with the player in <c>ecx</c> and no arguments.</summary>
	void CallVirtual(uint player, uint function);

	/// <summary>0x00688B8C: nonzero when lobby mode is active alongside session kind 1 (no arguments).</summary>
	uint IsOfflineBattleLobbyBlocked();

	/// <summary>0x007A61A4: the current game mode (no arguments); mode 10 selects the online gate.</summary>
	uint GetGameMode();

	/// <summary>0x0080C2A4: an entry of the 18-entry slot table, zero past its end (cdecl, one argument).</summary>
	uint GetSlotTableEntry(uint index);

	/// <summary>0x00815590: stores a value in a slot of the table object (thiscall, two arguments, ret 8).</summary>
	void SetSlotTableEntry(uint table, uint slot, uint value);

	/// <summary>0x007A6114: refreshes the game mode state (no arguments).</summary>
	void RefreshGameMode();

	/// <summary>0x007B41F4: releases the held value (cdecl, one argument).</summary>
	void ReleaseHeldValue(uint held);

	/// <summary>0x006AC804: the first respawn value of the player (cdecl, one argument).</summary>
	uint GetRespawnValueA(uint player);

	/// <summary>0x006AC7D4: the second respawn value of the player (cdecl, one argument).</summary>
	uint GetRespawnValueB(uint player);

	/// <summary>0x006AC7C4: the first restore value of the player (cdecl, one argument).</summary>
	uint GetRestoreValueA(uint player);

	/// <summary>0x006AC7A4: the second restore value of the player (cdecl, one argument).</summary>
	uint GetRestoreValueB(uint player);

	/// <summary>0x006986EC: places the player with the given id at two values (cdecl, three arguments).</summary>
	void ApplyPlayerPlacement(uint id, uint first, uint second);

	/// <summary>0x007B48C8: the first value of the respawn pair (no arguments).</summary>
	uint GetRespawnPairFirst();

	/// <summary>0x007B48E0: the second value of the respawn pair (no arguments).</summary>
	uint GetRespawnPairSecond();

	/// <summary>0x007B48A0: the first value of the restore pair (no arguments).</summary>
	uint GetRestorePairFirst();

	/// <summary>0x007B48B8: the second value of the restore pair (no arguments).</summary>
	uint GetRestorePairSecond();

	/// <summary>0x007B4234: applies a value pair to the held value (cdecl, three arguments).</summary>
	void ApplyHeldPair(uint held, uint first, uint second);

	/// <summary>0x0073F0EC: constructs the 0x28-byte task held at +0x378 from a parent and the player id (thiscall, two arguments, ret 8).</summary>
	void ConstructTask378(uint task, uint parent, uint id);
}

/// <summary>The revival handler at <c>0x006920AC</c> and its helpers at <c>0x00692398..0x006926BC</c> (revival item use, respawn and the 0x21 / 0x29 / 0x9B subcommands).</summary>
public static class PlayerRosterRevival
{
	/// <summary>The room state object the handler queries.</summary>
	public const uint RoomState = 0x00A94290;

	/// <summary>The slot table object the respawn paths store in.</summary>
	public const uint SlotTable = 0x00AC9D4C;

	/// <summary>The held value global.</summary>
	public const uint HeldGlobal = 0x00AC9D58;

	/// <summary>The gate dword read outside game mode 10.</summary>
	public const uint LobbyGate = 0x00AAB1CC;

	/// <summary>The gate dword read in game mode 10.</summary>
	public const uint OnlineGate = 0x00A95624;

	/// <summary>The parent passed to the task constructed at +0x378.</summary>
	public const uint TaskParentGlobal = 0x00ACA344;

	/// <summary>Handles a revival record for the player whose id is the dword at +0x24: a revival item, the room state or the respawn paths revive it (cdecl).</summary>
	[Original(0x006920AC)]
	public static void HandleReviveRecord(uint record, INativeMemory memory, IPlayerRosterRevivalHost host)
	{
		uint player = host.GetPlayerById(memory.ReadUInt32(record + 0x24));
		if (player == 0)
			return;
		memory.WriteUInt32(player + 0x92C, memory.ReadUInt32(player + 0x92C) & 0xFFFFFFFD);
		if (UseRevivalItem(player, memory, host) != 0)
			return;
		if (host.IsRoomStateActive() != 0)
		{
			if ((host.GetRoomStateMode(RoomState) & 0xFF) == 1)
			{
				host.FinishRevival(player);
				return;
			}
			if ((host.GetRoomStateMode(RoomState) & 0xFF) == 2 && host.TakeMember82CFlag(player + 0x82C) == 0)
			{
				host.FinishRevival(player);
				return;
			}
			host.ApplyRoomRevival(player);
			uint roomValue = unchecked((uint)(short)host.GetRoomStateWord16(RoomState));
			uint kind = host.ClassifyEntityKind(host.GetPlayerWord2D8(player)) & 0xFFFF;
			if (roomValue != 0 && (kind == 0 || kind == 0x1000))
				host.SendRoomValue(player, roomValue);
			uint roomFlag = host.GetRoomStateWord18(RoomState) & 0xFF;
			if (roomFlag != 0 && (kind == 0 || kind == 0x1000))
				SendSubcommand9B(player, roomFlag, memory, host);
			host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0x108));
			return;
		}
		if (host.IsOfflineBattleLobbyBlocked() != 0)
		{
			host.FinishRevival(player);
			return;
		}
		uint gate = host.GetGameMode() == 10 ? OnlineGate : LobbyGate;
		if (memory.ReadUInt32(gate) != 1)
		{
			CreateTask378(player, memory, host);
			host.FinishRevival(player);
			return;
		}
		if (memory.ReadUInt32(player + 0x3C0) == 1)
		{
			RespawnFromHeldPair(player, memory, host);
			return;
		}
		RestoreRevivalState(player, memory, host);
		host.SetSlotTableEntry(SlotTable, 0, host.GetSlotTableEntry(0));
		host.RefreshGameMode();
		host.ReleaseHeldValue(memory.ReadUInt32(HeldGlobal));
	}

	/// <summary>
	/// Dispatches the eight-byte subcommand 0x21 carrying the player id and <paramref name="value"/>, unless the player is remotely controlled (thiscall, ret 4).
	/// A null player is not checked for its kind and its id is read from address 0x1C, as in the original.
	/// </summary>
	[Original(0x00692398)]
	public static void SendSubcommand21(uint player, uint value, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		if (player != 0 && PlayerRosterMember.Kind(player, memory) == PlayerRosterMember.RemoteKind)
			return;
		Span<byte> record = stackalloc byte[8];
		record[0] = 0x21;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(player + PlayerRosterMember.IdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], value);
		host.DispatchSubcommand(record);
	}

	/// <summary>
	/// Uses a revival item (scape doll 03 09 first) for a player that is not remotely controlled: consumes the item with subcommand 0x29 unless the use needs none, and returns 1 (thiscall).
	/// Returns 0 when no revival item is found.
	/// </summary>
	[Original(0x006923DC)]
	public static uint UseRevivalItem(uint player, INativeMemory memory, IPlayerRosterRevivalHost host)
	{
		if (PlayerRosterMember.Kind(player, memory) == PlayerRosterMember.RemoteKind)
			return 0;
		uint node = FindRevivalItem(player, memory, host);
		if (node == 0)
			return 0;
		uint item = host.ResolveInventoryItem(node);
		if (item == 0)
			return 0;
		host.PrepareRevivalItemUse(player);
		memory.WriteUInt32(player + 0x92C, memory.ReadUInt32(player + 0x92C) | 4);
		uint itemId = memory.ReadUInt32(item + 0xD8);
		if (host.IsRevivalItemUseHandled(player) != 0)
			return 1;
		if (player != 0 && PlayerRosterMember.Kind(player, memory) == PlayerRosterMember.RemoteKind)
			return 1;
		Span<byte> record = stackalloc byte[12];
		record[0] = 0x29;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(player + PlayerRosterMember.IdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], itemId);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], 1);
		host.DispatchSubcommand(record);
		host.CompleteRevivalItemUse(player);
		return 1;
	}

	/// <summary>Finds the first inventory node (inventory at +0xDF4) matching item 03 09, then 00 0D 03, then 01 02 52 (thiscall); zero when none matches.</summary>
	[Original(0x0069248C)]
	public static uint FindRevivalItem(uint player, INativeMemory memory, IPlayerRosterRevivalHost host)
	{
		Span<byte> query = stackalloc byte[0x14];
		host.ClearItemQuery(query);
		query[0] = 3;
		query[1] = 9;
		uint found = host.FindInventoryItem(memory.ReadUInt32(player + 0xDF4), query);
		if (found != 0)
			return found;
		host.ClearItemQuery(query);
		query[0] = 0;
		query[1] = 0xD;
		query[2] = 3;
		found = host.FindInventoryItem(memory.ReadUInt32(player + 0xDF4), query);
		if (found != 0)
			return found;
		host.ClearItemQuery(query);
		query[0] = 1;
		query[1] = 2;
		query[2] = 0x52;
		return host.FindInventoryItem(memory.ReadUInt32(player + 0xDF4), query);
	}

	/// <summary>For a local player with no task at +0x378 and a nonzero +0x620, allocates and constructs the 0x28-byte task held at +0x378 and returns 1 (thiscall); otherwise returns 0.</summary>
	[Original(0x00692510)]
	public static uint CreateTask378(uint player, INativeMemory memory, IPlayerRosterRevivalHost host)
	{
		if (PlayerRosterMember.Kind(player, memory) != PlayerRosterMember.LocalKind || memory.ReadUInt32(player + 0x378) != 0
			|| memory.ReadUInt32(player + 0x620) == 0)
			return 0;
		uint task = host.Allocate(0x28);
		if (task != 0)
			host.ConstructTask378(task, memory.ReadUInt32(TaskParentGlobal), memory.ReadUInt16(player + PlayerRosterMember.IdOffset));
		memory.WriteUInt32(player + 0x378, task);
		return 1;
	}

	/// <summary>
	/// Sends subcommand 0x21 with 0 (unless remotely controlled), places the player at its restore values, clears +0x3C0, sets bit 0x800 of +0x33C and applies the restore pair (thiscall).
	/// A null player is not checked for its kind and its fields are read from address 0, as in the original.
	/// </summary>
	[Original(0x006925D8)]
	public static void RestoreRevivalState(uint player, INativeMemory memory, IPlayerRosterRevivalHost host)
	{
		if (player == 0 || PlayerRosterMember.Kind(player, memory) != PlayerRosterMember.RemoteKind)
		{
			Span<byte> record = stackalloc byte[8];
			record[0] = 0x21;
			record[1] = 2;
			BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(player + PlayerRosterMember.IdOffset));
			host.DispatchSubcommand(record);
		}
		uint id = memory.ReadUInt16(player + PlayerRosterMember.IdOffset);
		uint first = host.GetRestoreValueA(player);
		uint second = host.GetRestoreValueB(player);
		host.ApplyPlayerPlacement(id, first, second);
		uint held = memory.ReadUInt32(HeldGlobal);
		uint flags = memory.ReadUInt32(player + 0x33C);
		memory.WriteUInt32(player + 0x3C0, 0);
		memory.WriteUInt32(player + 0x33C, flags | 0x800);
		uint pairFirst = host.GetRestorePairFirst();
		host.ApplyHeldPair(held, pairFirst, host.GetRestorePairSecond());
	}

	/// <summary>
	/// Dispatches the eight-byte subcommand 0x9B carrying the player id and the low byte of <paramref name="value"/>, unless the player is remotely controlled (thiscall, ret 4).
	/// A null player is not checked for its kind and its id is read from address 0x1C, as in the original.
	/// </summary>
	[Original(0x0069266C)]
	public static void SendSubcommand9B(uint player, uint value, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		if (player != 0 && PlayerRosterMember.Kind(player, memory) == PlayerRosterMember.RemoteKind)
			return;
		Span<byte> record = stackalloc byte[8];
		record[0] = 0x9B;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(player + PlayerRosterMember.IdOffset));
		record[4] = (byte)value;
		host.DispatchSubcommand(record);
	}

	private static void RespawnFromHeldPair(uint player, INativeMemory memory, IPlayerRosterRevivalHost host)
	{
		host.SetSlotTableEntry(SlotTable, 0, host.GetSlotTableEntry(0));
		host.RefreshGameMode();
		uint id = memory.ReadUInt16(player + PlayerRosterMember.IdOffset);
		uint first = host.GetRespawnValueA(player);
		uint second = host.GetRespawnValueB(player);
		host.ApplyPlayerPlacement(id, first, second);
		uint held = memory.ReadUInt32(HeldGlobal);
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 0x800);
		memory.WriteUInt32(player + 0x3C0, 1);
		SendSubcommand21(player, held, memory, host);
		uint current = memory.ReadUInt32(HeldGlobal);
		uint pairFirst = host.GetRespawnPairFirst();
		host.ApplyHeldPair(current, pairFirst, host.GetRespawnPairSecond());
	}
}
