using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the per-player roster helpers (<see cref="PlayerRosterMember"/>).</summary>
public interface IPlayerRosterMemberHost
{
	/// <summary>0x008003E0: broadcasts a subcommand record and dispatches it locally (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	void DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006C1BD4: returns the current character record (cdecl; the caller pushes the player id word, which the callee ignores).</summary>
	uint GetCharacterRecord(uint id);

	/// <summary>0x0077D578: the player step that follows the reset of +0x634 (thiscall).</summary>
	void RunAfterField634Reset(uint player);

	/// <summary>0x006A7BE8: stores the id word and a value word in the member at +0x628 (thiscall, two arguments, ret 8).</summary>
	void StoreIdPair(uint member, uint id, uint value);

	/// <summary>0x0068BE84: the link state the attached object depends on (no arguments); zero means none.</summary>
	uint QueryLinkState();

	/// <summary>0x0069748C: creates the object attached at +0x3C4 for a player id and a byte value (cdecl, two arguments); returns it.</summary>
	uint CreateIdObject(uint id, uint value);

	/// <summary>0x00698678: refreshes the member at +0x70C (thiscall).</summary>
	void RefreshMember70C(uint member);

	/// <summary>0x006FF4AC: posts an event with two codes and the signed player id (cdecl, three arguments).</summary>
	void PostIdEvent(uint code, uint group, uint id);

	/// <summary>0x0082E1E8: a library routine taking one handle (cdecl, one argument); its eax is passed back.</summary>
	uint ForwardHandle(uint handle);

	/// <summary>0x007B52EC: queues an update of the object with two values (thiscall, two arguments, ret 8).</summary>
	uint QueueObjectUpdate(uint instance, uint first, uint second);
}

/// <summary>The per-player roster helpers at <c>0x00691DFC..0x006928BC</c> (id word at +0x1C, control kind word at +0x32C: 1 local, 2 remote).</summary>
public static class PlayerRosterMember
{
	/// <summary>The offset of the player id word.</summary>
	public const uint IdOffset = 0x1C;

	/// <summary>The offset of the signed control kind word.</summary>
	public const uint KindOffset = 0x32C;

	/// <summary>The control kind of a locally controlled player.</summary>
	public const int LocalKind = 1;

	/// <summary>The control kind of a remotely controlled player.</summary>
	public const int RemoteKind = 2;

	/// <summary>The global ANDed with the id mask by <see cref="MatchesMaskedId"/>.</summary>
	public const uint IdMaskGlobal = 0x00A9C4EC;

	/// <summary>Returns the dword at +0x218 of the current character record (thiscall).</summary>
	[Original(0x00691DFC)]
	public static uint GetCharacterRecordField218(uint player, INativeMemory memory, IPlayerRosterMemberHost host) =>
		memory.ReadUInt32(host.GetCharacterRecord(memory.ReadUInt16(player + IdOffset)) + 0x218);

	/// <summary>For a local player, clears +0x634 and runs the step that follows (thiscall).</summary>
	[Original(0x00691E10)]
	public static void ResetField634IfLocal(uint player, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		if (Kind(player, memory) != LocalKind)
			return;
		memory.WriteUInt32(player + 0x634, 0);
		host.RunAfterField634Reset(player);
	}

	/// <summary>For a local player, stores the id word and the signed word at +0x3DC in the member at +0x628 (thiscall).</summary>
	[Original(0x00691E2C)]
	public static void StoreIdPairIfLocal(uint player, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		if (Kind(player, memory) != LocalKind)
			return;
		host.StoreIdPair(player + 0x628, memory.ReadUInt16(player + IdOffset), unchecked((uint)(short)memory.ReadUInt16(player + 0x3DC)));
	}

	/// <summary>Returns 1 for the signed class byte at +0x961 being 2, 5 or 9, 2 for class 4 and 0 otherwise (thiscall).</summary>
	[Original(0x00691E54)]
	public static uint GetClassGroup(uint player, INativeMemory memory)
	{
		int cls = (sbyte)memory.ReadByte(player + 0x961);
		if (cls == 2 || cls == 5 || cls == 9)
			return 1;
		return cls == 4 ? 2u : 0u;
	}

	/// <summary>
	/// When the link state is set, stores the low byte of <paramref name="value"/> at +0x1C of the object held at +0x3C4, or creates that object (thiscall, ret 4).
	/// Returns the held object, or zero without a link state.
	/// </summary>
	[Original(0x00691E80)]
	public static uint SetAttachedObjectByte(uint player, uint value, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		if (host.QueryLinkState() == 0)
			return 0;
		uint held = memory.ReadUInt32(player + 0x3C4);
		if (held != 0)
		{
			memory.WriteByte(held + 0x1C, (byte)value);
			return memory.ReadUInt32(player + 0x3C4);
		}
		uint created = host.CreateIdObject(memory.ReadUInt16(player + IdOffset), value & 0xFF);
		memory.WriteUInt32(player + 0x3C4, created);
		return created;
	}

	/// <summary>Refreshes the member at +0x70C, then clears bit 0x400000 of +0x33C for a remote player (cdecl).</summary>
	[Original(0x00692014)]
	public static void RefreshMember70CAndClearRemoteFlag(uint player, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		host.RefreshMember70C(player + 0x70C);
		if (Kind(player, memory) == RemoteKind)
			memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) & 0xFFBFFFFF);
	}

	/// <summary>Returns 1 when <paramref name="mask"/> ANDed with <see cref="IdMaskGlobal"/> equals the player id word (thiscall, ret 4).</summary>
	[Original(0x0069204C)]
	public static uint MatchesMaskedId(uint player, uint mask, INativeMemory memory) =>
		(memory.ReadUInt32(IdMaskGlobal) & mask) == memory.ReadUInt16(player + IdOffset) ? 1u : 0u;

	/// <summary>For a local player, posts event 0xC0 / 0xF with the signed player id (thiscall).</summary>
	[Original(0x00692068)]
	public static void PostIdEventIfLocal(uint player, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		if (Kind(player, memory) == LocalKind)
			host.PostIdEvent(0xC0, 0xF, unchecked((uint)(short)memory.ReadUInt16(player + IdOffset)));
	}

	/// <summary>Dispatches the four-byte subcommand 0xC5 carrying the player id (thiscall).</summary>
	[Original(0x0069208C)]
	public static void SendSubcommandC5(uint player, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		Span<byte> record = stackalloc byte[4];
		record[0] = 0xC5;
		record[1] = 1;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(player + IdOffset));
		host.DispatchSubcommand(record);
	}

	/// <summary>Returns 1 when bit 0x2 of +0x92C is set (thiscall).</summary>
	[Original(0x006926BC)]
	public static uint HasFlag92CBit1(uint player, INativeMemory memory) => (memory.ReadUInt32(player + 0x92C) & 2) != 0 ? 1u : 0u;

	/// <summary>Clears the revive state dword at +0x3C0 (thiscall).</summary>
	[Original(0x006926D0)]
	public static void ClearReviveState(uint player, INativeMemory memory) => memory.WriteUInt32(player + 0x3C0, 0);

	/// <summary>Sets the revive state dword at +0x3C0 to 1 (thiscall).</summary>
	[Original(0x006926DC)]
	public static void SetReviveState(uint player, INativeMemory memory) => memory.WriteUInt32(player + 0x3C0, 1);

	/// <summary>Passes a handle to the library routine at <c>0x0082E1E8</c> and returns its result (cdecl).</summary>
	[Original(0x006926E8)]
	public static uint ForwardHandle(uint handle, IPlayerRosterMemberHost host) => host.ForwardHandle(handle);

	/// <summary>Sets bit 0x2000000 of +0x30 and queues an object update with 0 and 1, returning its result (thiscall).</summary>
	[Original(0x00692804)]
	public static uint FlagForUpdate(uint player, INativeMemory memory, IPlayerRosterMemberHost host)
	{
		memory.WriteUInt32(player + 0x30, memory.ReadUInt32(player + 0x30) | 0x2000000);
		return host.QueueObjectUpdate(player, 0, 1);
	}

	/// <summary>Returns 1 when the lock bit 0x40000 of +0x33C is set (thiscall).</summary>
	[Original(0x006928A8)]
	public static uint IsLocked(uint player, INativeMemory memory) => (memory.ReadUInt32(player + 0x33C) & 0x40000) != 0 ? 1u : 0u;

	internal static int Kind(uint player, INativeMemory memory) => (short)memory.ReadUInt16(player + KindOffset);
}
