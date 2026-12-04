using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the 0x3F set-position and 0x43 attack-start subcommand receivers (<see cref="PlayerSubcommandReceivers"/>).</summary>
public interface IPlayerSubcommandReceiversHost
{
	/// <summary>0x006A9B68: whether the 0x18-byte set-position record (a local copy, in <c>ecx</c>) may be applied (thiscall).</summary>
	bool IsSetPositionRecordAllowed(ReadOnlySpan<byte> record);

	/// <summary>0x006A9BD8: whether the 8-byte attack-start record (a local copy, in <c>ecx</c>) may be applied (thiscall).</summary>
	bool IsAttackStartRecordAllowed(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5A8: the player entity in slot <paramref name="id"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayerEntity(uint id);

	/// <summary>0x0080C2DC: maps a floor number to its table entry (cdecl, one argument).</summary>
	uint GetFloorEntry(int floor);

	/// <summary>0x007BA924: sets the player's room word from a signed word (thiscall, one argument, ret 4).</summary>
	void SetPlayerRoom(uint player, int room);

	/// <summary>0x00693468: whether the player entity is active (cdecl, one argument).</summary>
	bool IsPlayerActive(uint player);

	/// <summary>0x0068A3FC: whether the player's action mode permits acting (thiscall); the value is the original's <c>eax</c>.</summary>
	uint GetActionModePermission(uint player);

	/// <summary>0x006A1AC0: enters player state 1 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterStandState(uint player, int argument);

	/// <summary>0x006A0EB8: enters player state 5 with the argument (thiscall, one argument, ret 4).</summary>
	uint EnterAttackState(uint player, int argument);
}

/// <summary>The receivers of the 0x3F set-position and 0x43 attack-start game subcommands, which copy the record and apply it to the sender's player entity.</summary>
public static class PlayerSubcommandReceivers
{
	/// <summary>The 0x00698CD0 receiver (cdecl): applies the position, floor, room, angle and near-enemy flag, then enters state 1.</summary>
	/// <param name="record">The 0x18-byte subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The state entry's result, or zero when the record is refused or the player is absent (the original's <c>eax</c>).</returns>
	[Original(0x00698CD0)]
	public static uint ApplySetPosition(uint record, INativeMemory memory, IPlayerSubcommandReceiversHost host)
	{
		Span<byte> copy = stackalloc byte[0x18];
		for (int offset = 0; offset < 0x18; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(copy[offset..], memory.ReadUInt32(record + (uint)offset));
		if (!host.IsSetPositionRecordAllowed(copy))
			return 0;
		uint player = host.GetPlayerEntity(BinaryPrimitives.ReadUInt16LittleEndian(copy[2..]));
		if (player == 0)
			return 0;
		memory.WriteUInt32(player + 0x38, BinaryPrimitives.ReadUInt32LittleEndian(copy[0xC..]));
		memory.WriteUInt32(player + 0x3C, BinaryPrimitives.ReadUInt32LittleEndian(copy[0x10..]));
		memory.WriteUInt32(player + 0x40, BinaryPrimitives.ReadUInt32LittleEndian(copy[0x14..]));
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 0x400000);
		int floor = BinaryPrimitives.ReadInt16LittleEndian(copy[8..]);
		if (floor >= 0)
		{
			memory.WriteUInt32(player + 0x3F0, unchecked((uint)floor));
			memory.WriteUInt32(player + 0x3EC, host.GetFloorEntry(floor));
		}
		int room = BinaryPrimitives.ReadInt16LittleEndian(copy[0xA..]);
		if (room >= 0)
			host.SetPlayerRoom(player, room);
		memory.WriteUInt32(player + 0x60, unchecked((uint)(int)BinaryPrimitives.ReadInt16LittleEndian(copy[6..])));
		uint flags = memory.ReadUInt32(player + 0x30);
		memory.WriteUInt32(player + 0x30, BinaryPrimitives.ReadInt16LittleEndian(copy[4..]) == 1 ? flags | 0x100000 : flags & 0xFFEFFFFF);
		return host.EnterStandState(player, 0);
	}

	/// <summary>The 0x00698F10 receiver (cdecl): for an active, permitted player not blocked by flags 0x8200 at +0x328, stores the target word and angle, then enters state 5.</summary>
	/// <param name="record">The 8-byte subcommand record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: zero on a failed check, the permission value when blocked, otherwise the state entry's result.</returns>
	[Original(0x00698F10)]
	public static uint ApplyAttackStart(uint record, INativeMemory memory, IPlayerSubcommandReceiversHost host)
	{
		Span<byte> copy = stackalloc byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(copy, memory.ReadUInt32(record));
		BinaryPrimitives.WriteUInt32LittleEndian(copy[4..], memory.ReadUInt32(record + 4));
		if (!host.IsAttackStartRecordAllowed(copy))
			return 0;
		uint player = host.GetPlayerEntity(BinaryPrimitives.ReadUInt16LittleEndian(copy[2..]));
		if (player == 0 || !host.IsPlayerActive(player))
			return 0;
		uint permission = host.GetActionModePermission(player);
		if (permission == 0 || (memory.ReadUInt32(player + 0x328) & 0x8200) != 0)
			return permission;
		memory.WriteUInt16(player + 0x8A4, BinaryPrimitives.ReadUInt16LittleEndian(copy[6..]));
		memory.WriteUInt32(player + 0x3FC, unchecked((uint)(int)BinaryPrimitives.ReadInt16LittleEndian(copy[4..])));
		return host.EnterAttackState(player, 0);
	}
}
