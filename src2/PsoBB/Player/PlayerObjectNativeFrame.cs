using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player object's rebuild, per-frame update and lock/flag helpers (<see cref="PlayerObjectNativeFrame"/>).</summary>
public interface IPlayerObjectNativeFrameHost : INativeObjectHost
{
	/// <summary>The deleting destructor stored in vtable slot 0 of a slot's old player object (thiscall, one argument, the flag 1).</summary>
	/// <param name="instance">The old object.</param>
	/// <param name="function">The function address read from the vtable.</param>
	void DeleteObjectVirtual(uint instance, uint function);

	/// <summary>The function stored in vtable slot 6 (+0x18) of a rebuilt player object (thiscall, no arguments), the per-frame update <see cref="PlayerObjectNativeFrame.UpdatePlayer"/>.</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="function">The function address read from the vtable.</param>
	void UpdateObjectVirtual(uint instance, uint function);

	/// <summary>0x006862E8: constructs a player object from a slot record (thiscall, four arguments, ret 0x10).</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="parent">The dword at 0x00ACA374.</param>
	/// <param name="index">The slot index.</param>
	/// <param name="recordHead">The first dword of the slot record.</param>
	/// <param name="recordTail">The address of the record's data at +0xC.</param>
	void ConstructPlayerObject(uint instance, uint parent, uint index, uint recordHead, uint recordTail);

	/// <summary>0x00718108: notifies the interface object of a slot (cdecl, one argument).</summary>
	/// <param name="slot">The slot index.</param>
	void NotifyPlayerSlotChanged(uint slot);

	/// <summary>0x007BA40C: clears the entity base state words (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ResetEntityBaseState(uint instance);

	/// <summary>0x007B4C1C: zeroes the 16-word record the object points to at +0x90 when it has one (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ClearAttachedRecord(uint instance);

	/// <summary>0x007A9FC4: resets the entity transform words (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ResetEntityTransformState(uint instance);

	/// <summary>0x00770A68: resets the entity motion words (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ResetEntityMotionState(uint instance);

	/// <summary>0x00687684: updates the mode-dependent state of the player (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void UpdatePlayerModeState(uint instance);

	/// <summary>0x00688B34: whether the operation mode belongs to category 13 (cdecl).</summary>
	/// <returns>Non-zero when it does.</returns>
	uint IsOperationModeCategory13Active();

	/// <summary>0x00688B44: evaluates the lock-ban state (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void EvaluateLockBanState(uint instance);

	/// <summary>0x00688CC4: refreshes the player's sub-objects (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void RefreshPlayerSubObjects(uint instance);

	/// <summary>0x00688D18: updates the object linked at +0x45C when there is one (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void UpdateLinkedObject(uint instance);

	/// <summary>0x00688D28: clears the two counters at +0x538 and +0x5AC and then the tail state (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ClearPlayerCounters(uint instance);

	/// <summary>0x00688D60: updates the gameplay state of the player (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void UpdatePlayerGameplayState(uint instance);

	/// <summary>0x00688F70: sends the player message type 0x31 (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void SendPlayerMessage31(uint instance);

	/// <summary>0x00688FA0: sends the player message type 0x32 (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void SendPlayerMessage32(uint instance);

	/// <summary>0x00688FD0: resets the player's targeting state (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ResetPlayerTargeting(uint instance);

	/// <summary>0x00695388: whether bit 0x10 of the player's status word at +0x964 is set outside the battle mode (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	/// <returns>Non-zero when it is.</returns>
	uint HasPlayerStatusBit(uint instance);

	/// <summary>0x00695420: refreshes the class tables of the player through its vtable (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void RefreshPlayerClassTables(uint instance);

	/// <summary>0x0069D554: publishes the player's position and +0x60 word (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void PublishPlayerPosition(uint instance);

	/// <summary>0x006AC7A4: the position record of the player for the current mode (cdecl, one argument).</summary>
	/// <param name="instance">The player object.</param>
	/// <returns>The record's address (three floats).</returns>
	uint GetModePositionRecord(uint instance);

	/// <summary>0x006AC7C4: the per-mode value table entry (cdecl; the call site pushes the player, which the callee ignores).</summary>
	/// <param name="instance">The pushed player object.</param>
	/// <returns>The value.</returns>
	uint GetModeMessageValue(uint instance);

	/// <summary>0x00688EF1: sends the position notice of a player unless that player is a remote one (register convention: eax, edx and ecx).</summary>
	/// <param name="id">The player id (eax).</param>
	/// <param name="position">The record of three floats (edx).</param>
	/// <param name="value">The value (ecx).</param>
	void SendPositionNotice(uint id, uint position, uint value);

	/// <summary>0x006427E8: selects a field music zone (cdecl, one argument).</summary>
	/// <param name="zone">The zone.</param>
	void SelectFieldMusicZone(uint zone);

	/// <summary>0x006CECB4: constructs a player effect object (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="parent">The dword at 0x00ACA350.</param>
	/// <param name="player">The player.</param>
	void ConstructPlayerEffectObject(uint instance, uint parent, uint player);

	/// <summary>0x00698588: constructs a player marker object (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="parent">The dword at 0x00ACA378.</param>
	/// <param name="id">The player id.</param>
	void ConstructPlayerMarkerObject(uint instance, uint parent, uint id);

	/// <summary>0x006A2EBC: resets a 0x58-byte scroll record (thiscall).</summary>
	/// <param name="record">The record.</param>
	void ResetScrollRecord(uint record);

	/// <summary>0x006982EC: sets four scale words to 1.0 (thiscall).</summary>
	/// <param name="record">The record.</param>
	void ResetScaleRecord(uint record);

	/// <summary>0x00697F48: refreshes a position trail record (thiscall).</summary>
	/// <param name="record">The record at +0x784.</param>
	void RefreshPositionTrail(uint record);

	/// <summary>0x007A61A4: the scene mode (cdecl).</summary>
	/// <returns>The mode.</returns>
	uint GetSceneMode();

	/// <summary>0x006E9630: the start position of the player with the given id (cdecl, two arguments).</summary>
	/// <param name="id">The player id (low word, zero-extended).</param>
	/// <param name="position">The address of the player's +0x60 word.</param>
	/// <returns>The record of three floats, or zero.</returns>
	uint FindPlayerStartPosition(uint id, uint position);

	/// <summary>0x0077A1F4: updates the entity anchor (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void UpdateEntityAnchor(uint instance);

	/// <summary>0x006981D0: computes the head position of a player into a record (thiscall, one argument, ret 4).</summary>
	/// <param name="output">The record at +0x920.</param>
	/// <param name="instance">The player object.</param>
	void ComputeHeadPosition(uint output, uint instance);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	/// <returns>The mode.</returns>
	uint GetBuildMode();

	/// <summary>0x004D2FB4: points the camera at a player (cdecl, two arguments).</summary>
	/// <param name="target">The player.</param>
	/// <param name="flag">The flag (zero).</param>
	void SetCameraFollowTarget(uint target, uint flag);

	/// <summary>0x007BA9D8: whether the object's id is the local player slot at 0x00A9C4F4 (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	/// <returns>One when it is.</returns>
	uint IsLocalPlayerEntity(uint instance);

	/// <summary>0x0068D5AC: the player in a slot (register convention: the slot in eax; the pushed edi is ignored).</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player, or zero.</returns>
	uint GetPlayerBySlot(uint slot);

	/// <summary>0x00815648: the state of the session record at 0x00AC9D4C (thiscall).</summary>
	/// <param name="record">The record address.</param>
	/// <returns>The state.</returns>
	uint GetSessionState(uint record);

	/// <summary>0x006AC820: the start position record of the current mode (cdecl; the call site pushes the player, which the callee ignores).</summary>
	/// <param name="instance">The pushed player object.</param>
	/// <returns>The record of three floats.</returns>
	uint GetModeStartPosition(uint instance);

	/// <summary>0x006AC838: the start heading word of the current mode (cdecl; the call site pushes the player, which the callee ignores).</summary>
	/// <param name="instance">The pushed player object.</param>
	/// <returns>The word.</returns>
	uint GetModeStartHeading(uint instance);

	/// <summary>0x008003E0: sends a message record (thiscall, the record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	void SendMessage(ReadOnlySpan<byte> record);

	/// <summary>0x008004FC: dispatches a message record (thiscall, the record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	void DispatchMessage(ReadOnlySpan<byte> record);

	/// <summary>0x006BB450: whether a pad button is held (cdecl, two arguments).</summary>
	/// <param name="pad">The pad index.</param>
	/// <param name="button">The button code.</param>
	/// <returns>Non-zero when it is.</returns>
	uint IsPadButtonHeld(uint pad, uint button);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x00687C48: whether the battle mode is active (cdecl).</summary>
	/// <returns>Non-zero when it is.</returns>
	uint IsBattleModeActive();

	/// <summary>0x00688B8C: whether the lobby mode is on alongside local co-op session kind 1 (cdecl).</summary>
	/// <returns>Non-zero when it is.</returns>
	uint IsOfflineBattleLobbyBlocked();

	/// <summary>0x00807DB8: whether the current operation mode is category 11 (cdecl).</summary>
	/// <returns>Non-zero when it is.</returns>
	uint IsCurrentOperationModeCategory11();

	/// <summary>0x00807D60: whether the current operation mode is an active gameplay mode (cdecl).</summary>
	/// <returns>Non-zero when it is.</returns>
	uint IsActiveGameplayOperationMode();

	/// <summary>0x00688BAC: clears bit 0x1000 of the player's flags at +0x33C (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void ClearLockBanFlag(uint instance);

	/// <summary>0x00688BC0: sets bit 0x1000 of the player's flags at +0x33C (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	void SetLockBanFlag(uint instance);
}

/// <summary>
/// The player object (vtable <c>0x00B39460</c>) as native memory: the slot rebuild, the per-frame update and its position, reset and flag steps.
/// Where the original dereferences a null object (a failed allocation, a null instance) the port reads and writes through memory the same way.
/// </summary>
public static class PlayerObjectNativeFrame
{
	/// <summary>The player object's vtable.</summary>
	public const uint Vtable = 0x00B39460;

	/// <summary>The mode index global (the table selector of the per-mode records).</summary>
	public const uint ModeIndexGlobal = 0x00AAFDB8;

	/// <summary>The global tested against 1 before the lock message is sent.</summary>
	public const uint LockMessageSuppressGlobal = 0x00A95624;

	/// <summary>The local player slot global.</summary>
	public const uint LocalPlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The global holding the parent of the player effect object.</summary>
	public const uint EffectParentGlobal = 0x00ACA350;

	/// <summary>The global holding the parent of the player marker object.</summary>
	public const uint MarkerParentGlobal = 0x00ACA378;

	/// <summary>The global holding the parent of the rebuilt player objects.</summary>
	public const uint PlayerParentGlobal = 0x00ACA374;

	/// <summary>The global holding the list object searched for a spawn point.</summary>
	public const uint SpawnListGlobal = 0x00ACA348;

	/// <summary>The global compared with the spawn nodes' +4 word.</summary>
	public const uint SpawnMatchGlobal = 0x009C8840;

	/// <summary>The float constant stored when no start position exists.</summary>
	public const uint DefaultPositionConstant = 0x0093C7AC;

	/// <summary>The session record whose state selects the spawn key.</summary>
	public const uint SessionRecord = 0x00AC9D4C;

	/// <summary>The saved start-position table, five dwords per player (flag, +0x60 word, x, y, z).</summary>
	public const uint SavedPositionTable = 0x00A94140;

	/// <summary>The global holding the area word copied by <see cref="CopyAreaToPlayer"/>.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The rebuild-in-progress flag word (bit 0).</summary>
	public const uint RebuildFlagGlobal = 0x00A94248;

	/// <summary>The player slot table (twelve pointers).</summary>
	public const uint SlotTable = 0x00A94254;

	/// <summary>The global holding the table of slot records (0x4F8 bytes each).</summary>
	public const uint SlotRecordTableGlobal = 0x00A94AF0;

	private const uint StateWord = 0x32C;
	private const uint FlagsWord = 0x33C;
	private const uint IdWord = 0x1C;

	private static short StateOf(uint instance, INativeMemory memory) => unchecked((short)memory.ReadUInt16(instance + StateWord));

	/// <summary>x87 load and store of a float: a signalling NaN comes back quiet.</summary>
	private static uint StoreAsX87Float(uint bits) =>
		(bits & 0x7F800000) == 0x7F800000 && (bits & 0x007FFFFF) != 0 ? bits | 0x00400000 : bits;

	/// <summary>The truncating <c>fistp</c> of a float: NaN and out-of-range values give the integer indefinite.</summary>
	private static int TruncateToInt32(float value)
	{
		double truncated = Math.Truncate((double)value);
		return double.IsNaN(truncated) || truncated >= 2147483648.0 || truncated < -2147483648.0 ? int.MinValue : (int)truncated;
	}

	private static void SendNotice(uint instance, ushort tag, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		Span<byte> record = stackalloc byte[0x14];
		record.Clear();
		record[0] = 0x2C;
		record[1] = 5;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + IdWord));
		BinaryPrimitives.WriteUInt16LittleEndian(record[4..], tag);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], memory.ReadUInt32(instance + 0x38));
		BinaryPrimitives.WriteUInt32LittleEndian(record[0xC..], memory.ReadUInt32(instance + 0x40));
		host.SendMessage(record);
	}

	/// <summary>
	/// 0x00687EF8: deletes every existing player object through its destructor and builds a fresh one for each of them from the slot record table, then updates it once.
	/// A failed allocation continues into the null object exactly as the original does.
	/// </summary>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687EF8)]
	public static void RebuildPlayerObjects(INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		memory.WriteUInt32(RebuildFlagGlobal, memory.ReadUInt32(RebuildFlagGlobal) | 1);
		Span<uint> previous = stackalloc uint[12];
		previous.Clear();
		for (uint slot = 0; slot < 12; slot++)
		{
			uint player = memory.ReadUInt32(SlotTable + 4 * slot);
			if (player == 0)
				continue;
			previous[(int)slot] = player;
			host.DeleteObjectVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player)));
		}

		for (uint slot = 0; slot < 12; slot++)
		{
			if (previous[(int)slot] == 0)
				continue;
			uint table = memory.ReadUInt32(SlotRecordTableGlobal);
			uint record = table + 0x4F8 * slot;
			uint created = host.Allocate(0xEC0);
			if (created != 0)
				host.ConstructPlayerObject(created, memory.ReadUInt32(PlayerParentGlobal), slot, memory.ReadUInt32(record), record + 0xC);
			uint vtable = memory.ReadUInt32(created);
			memory.WriteUInt32(created + 0xEB0, memory.ReadUInt32(record + 4));
			memory.WriteUInt32(created + 0xEB4, memory.ReadUInt32(record + 8));
			host.UpdateObjectVirtual(created, memory.ReadUInt32(vtable + 0x18));
			memory.WriteUInt32(created + 0x41C, memory.ReadUInt32(record + 0x4EC));
			memory.WriteUInt32(created + 0x420, memory.ReadUInt32(record + 0x4F0));
			memory.WriteUInt32(created + 0x424, memory.ReadUInt32(record + 0x4F4));
			host.NotifyPlayerSlotChanged(slot);
		}

		memory.WriteUInt32(RebuildFlagGlobal, memory.ReadUInt32(RebuildFlagGlobal) & ~1u);
	}

	/// <summary>0x006880CC: the per-frame update of a player object (vtable slot 6), running the reset, position, flag and lock steps and the lock-message and respawn handling.</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006880CC)]
	public static void UpdatePlayer(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		host.ResetEntityBaseState(instance);
		host.ClearAttachedRecord(instance);
		host.ResetEntityTransformState(instance);
		host.ResetEntityMotionState(instance);
		ResetPlayerState(instance, memory, host);
		UpdatePlayerPosition(instance, memory, host);
		host.UpdatePlayerModeState(instance);
		host.EvaluateLockBanState(instance);
		UpdateGameplayInputFlag(instance, memory, host);
		CopyAreaToPlayer(instance, memory, host);
		host.RefreshPlayerSubObjects(instance);
		host.UpdateLinkedObject(instance);
		host.ClearPlayerCounters(instance);
		host.UpdatePlayerGameplayState(instance);

		int state = StateOf(instance, memory);
		if (state == 1)
		{
			if (host.IsOperationModeCategory13Active() == 0)
			{
				state = StateOf(instance, memory);
			}
			else if ((memory.ReadUInt32(instance + FlagsWord) & 0x800) != 0)
			{
				state = StateOf(instance, memory);
			}
			else
			{
				uint flags30 = memory.ReadUInt32(instance + 0x30);
				if ((flags30 & 0x800) != 0 || unchecked((short)memory.ReadUInt16(instance + 0x334)) <= 0)
				{
					memory.WriteUInt32(instance + 0x30, flags30 & 0xFFFFF7FFu);
					if (memory.ReadUInt32(LockMessageSuppressGlobal) == 1)
					{
						host.SendPlayerMessage31(instance);
						state = StateOf(instance, memory);
					}
					else
					{
						uint id = memory.ReadUInt16(instance + IdWord);
						uint position = host.GetModePositionRecord(instance);
						uint value = host.GetModeMessageValue(instance);
						host.SendPositionNotice(id, position, value);
						memory.WriteUInt32(instance + 0x3C0, 0);
						memory.WriteUInt32(instance + FlagsWord, memory.ReadUInt32(instance + FlagsWord) | 0x800);
						state = StateOf(instance, memory);
					}
				}
				else
				{
					state = StateOf(instance, memory);
				}
			}
		}

		if (state != 1)
			return;
		uint flags = memory.ReadUInt32(instance + FlagsWord);
		if ((flags & 0x800) == 0)
			return;
		memory.WriteUInt32(instance + FlagsWord, flags & 0xFFFFF7FFu);
		host.NotifyPlayerSlotChanged(memory.ReadUInt16(instance + IdWord));
		if (instance == 0 || StateOf(instance, memory) != 2)
			SendNotice(instance, 0xF, memory, host);
		host.PublishPlayerPosition(instance);
		host.SendPlayerMessage31(instance);
		host.SendPlayerMessage32(instance);
		if (host.HasPlayerStatusBit(instance) != 0)
			host.RefreshPlayerClassTables(instance);
		uint pending = memory.ReadUInt32(instance + 0x3C0);
		if (pending == 0)
		{
			host.SelectFieldMusicZone(2);
			host.ResetPlayerTargeting(instance);
			uint effect = host.Allocate(0x434);
			if (effect != 0)
				host.ConstructPlayerEffectObject(effect, memory.ReadUInt32(EffectParentGlobal), instance);
		}
		else if (pending == 1)
		{
			host.SelectFieldMusicZone(1);
		}

		memory.WriteUInt32(instance + 0x3C0, 0);
	}

	/// <summary>0x0068839C: resets the player's scroll, scale, counter and flag words (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068839C)]
	public static void ResetPlayerState(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		memory.WriteUInt32(instance + 0x92C, memory.ReadUInt32(instance + 0x92C) & 0xFFFFFFFDu);
		memory.WriteUInt32(instance + 0x718, 0);
		memory.WriteUInt32(instance + 0x714, 0);
		memory.WriteUInt32(instance + 0x720, 0);
		host.ResetScrollRecord(instance + 0x8A4);
		memory.WriteUInt32(instance + 0x810, 0);
		memory.WriteUInt16(instance + 0x808, 0);
		memory.WriteUInt16(instance + 0x80A, 0);
		memory.WriteUInt32(instance + 0x818, 0);
		memory.WriteUInt32(instance + 0x814, 0);
		host.ResetScaleRecord(instance + 0x6E0);
		uint flags = memory.ReadUInt32(instance + FlagsWord);
		memory.WriteUInt32(instance + 0x40C, 0);
		memory.WriteUInt32(instance + 0x620, 0);
		memory.WriteUInt32(instance + 0x408, 0);
		memory.WriteUInt32(instance + 0x350, 0);
		memory.WriteByte(instance + 0x354, 0);
		memory.WriteByte(instance + 0x355, 0);
		memory.WriteUInt32(instance + 0x404, 0);
		memory.WriteUInt16(instance + 0x356, 0);
		memory.WriteUInt32(instance + 0x3E0, 0);
		memory.WriteUInt32(instance + 0x314, 0);
		memory.WriteUInt32(instance + FlagsWord, flags & 0xFFFFFD7Cu);
		memory.WriteUInt32(instance + 0x400, 0);
		memory.WriteUInt32(instance + 0x3FC, 0);
		memory.WriteUInt32(instance + 0x310, 0);
		memory.WriteUInt32(instance + 0x3F8, 0);
		memory.WriteUInt32(instance + 0x30C, 0);
		memory.WriteUInt32(instance + 0x6D4, 0);
		memory.WriteUInt32(instance + 0x6D8, 0);
		memory.WriteUInt32(instance + 0x6DC, 0);
	}

	/// <summary>
	/// 0x006884AC: resolves the player's position (a start position, a saved one, the spawn list or the mode's start record), mirrors it into +0x44 and the trail records, and picks the camera target.
	/// The position floats go through the x87 stack, so a signalling NaN is stored quiet.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006884AC)]
	public static void UpdatePlayerPosition(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		int mode = unchecked((int)memory.ReadUInt32(ModeIndexGlobal));
		uint trail = instance + 0x784;
		if (mode < 0 || mode > 1)
		{
			memory.WriteUInt32(instance + 0x788, memory.ReadUInt32(instance + 0x38));
			memory.WriteUInt32(instance + 0x78C, memory.ReadUInt32(instance + 0x40));
			host.RefreshPositionTrail(trail);
		}

		memory.WriteUInt32(instance + 0x788, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x78C, memory.ReadUInt32(instance + 0x40));
		host.RefreshPositionTrail(trail);

		int state = 0;
		bool placed = false;
		uint x = 0, y = 0, z = 0;
		if (host.GetSceneMode() == 0xA)
		{
			if (host.GetBuildMode() == 1)
			{
				state = StateOf(instance, memory);
			}
			else
			{
				state = StateOf(instance, memory);
				if (state == 1)
				{
					if (IsPadLockBlocked(memory, host) != 0)
					{
						state = StateOf(instance, memory);
					}
					else if ((memory.ReadUInt32(instance + FlagsWord) & 0x100000) != 0)
					{
						state = StateOf(instance, memory);
					}
					else if (host.IsOperationModeCategory13Active() == 0)
					{
						state = StateOf(instance, memory);
					}
					else
					{
						memory.WriteUInt32(instance + FlagsWord, memory.ReadUInt32(instance + FlagsWord) | 0x100000);
						uint start = host.GetModeStartPosition(instance);
						memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(start));
						memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(start + 4));
						memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(start + 8));
						memory.WriteUInt32(instance + 0x60, host.GetModeStartHeading(instance));
						if (instance == 0 || StateOf(instance, memory) != 2)
							SendNotice(instance, 0x1E, memory, host);
						host.SelectFieldMusicZone(3);
						uint marker = host.Allocate(0x24);
						if (marker != 0)
							host.ConstructPlayerMarkerObject(marker, memory.ReadUInt32(MarkerParentGlobal), memory.ReadUInt16(instance + IdWord));
						x = memory.ReadUInt32(instance + 0x38);
						z = memory.ReadUInt32(instance + 0x40);
						y = memory.ReadUInt32(instance + 0x3C);
						placed = true;
					}
				}
			}
		}
		else
		{
			state = StateOf(instance, memory);
		}

		if (!placed)
		{
			if (state == 2)
			{
				x = memory.ReadUInt32(instance + 0x38);
				z = memory.ReadUInt32(instance + 0x40);
				y = memory.ReadUInt32(instance + 0x3C);
			}
			else
			{
				uint id = memory.ReadUInt16(instance + IdWord);
				uint found = host.FindPlayerStartPosition(id, instance + 0x60);
				if (found != 0)
				{
					x = memory.ReadUInt32(found);
					memory.WriteUInt32(instance + 0x38, x);
					y = memory.ReadUInt32(found + 4);
					memory.WriteUInt32(instance + 0x3C, y);
					int currentMode = unchecked((int)memory.ReadUInt32(ModeIndexGlobal));
					z = memory.ReadUInt32(found + 8);
					memory.WriteUInt32(instance + 0x40, z);
					if (currentMode < 0 || currentMode > 1)
					{
						for (uint offset = 0x788; offset <= 0x800; offset += 8)
						{
							memory.WriteUInt32(instance + offset, x);
							memory.WriteUInt32(instance + offset + 4, z);
						}
					}
				}
				else
				{
					uint saved = SavedPositionTable + 20 * id;
					if (StateOf(instance, memory) != 2 && memory.ReadUInt32(saved) == 1)
					{
						uint heading = memory.ReadUInt32(saved + 4);
						memory.WriteUInt32(saved, 0);
						memory.WriteUInt32(instance + 0x60, heading);
						x = memory.ReadUInt32(saved + 8);
						memory.WriteUInt32(instance + 0x38, x);
						y = memory.ReadUInt32(saved + 0xC);
						memory.WriteUInt32(instance + 0x3C, y);
						z = memory.ReadUInt32(saved + 0x10);
						memory.WriteUInt32(instance + 0x40, z);
					}
					else
					{
						FindSpawnPosition(instance, memory, host, out x, out y, out z);
					}
				}
			}
		}

		memory.WriteUInt32(instance + 0x44, StoreAsX87Float(x));
		memory.WriteUInt32(instance + 0x48, StoreAsX87Float(y));
		memory.WriteUInt32(instance + 0x4C, StoreAsX87Float(z));
		host.UpdateEntityAnchor(instance);
		host.ComputeHeadPosition(instance + 0x920, instance);
		int finalMode = unchecked((int)memory.ReadUInt32(ModeIndexGlobal));
		if (finalMode >= 0 && finalMode <= 1)
		{
			memory.WriteUInt32(instance + 0x788, memory.ReadUInt32(instance + 0x38));
			memory.WriteUInt32(instance + 0x78C, memory.ReadUInt32(instance + 0x40));
			host.RefreshPositionTrail(trail);
		}

		if (host.GetBuildMode() == 1)
		{
			host.SetCameraFollowTarget(instance, 0);
		}
		else if (host.IsLocalPlayerEntity(instance) != 0)
		{
			if (StateOf(instance, memory) == 1)
			{
				host.SetCameraFollowTarget(instance, 0);
			}
			else
			{
				uint local = host.GetPlayerBySlot(memory.ReadUInt32(LocalPlayerSlotGlobal));
				host.SetCameraFollowTarget(local == 0 ? instance : local, 0);
			}
		}
	}

	/// <summary>Searches the spawn list for the node matching the player and takes its position, or uses the default constant (the tail of 0x006884AC).</summary>
	private static void FindSpawnPosition(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host, out uint x, out uint y, out uint z)
	{
		uint key = memory.ReadUInt32(instance + 0x3D4);
		if (key == 0xFFFFFFFF)
		{
			uint session = host.GetSessionState(SessionRecord);
			int signed = unchecked((int)session);
			key = signed == 0 ? 1u : signed > 0 && signed <= 2 ? 0u : 1u;
		}
		else
		{
			memory.WriteUInt32(instance + 0x3D4, 0xFFFFFFFF);
		}

		uint node = memory.ReadUInt32(memory.ReadUInt32(SpawnListGlobal) + 0x18);
		if (node != 0)
		{
			uint match = memory.ReadUInt32(SpawnMatchGlobal);
			uint id = memory.ReadUInt16(instance + IdWord);
			do
			{
				if (match == memory.ReadUInt32(node + 4)
					&& unchecked((int)id) == TruncateToInt32(BitConverter.UInt32BitsToSingle(memory.ReadUInt32(node + 0x68)))
					&& key == memory.ReadUInt32(node + 0x84))
					break;
				node = memory.ReadUInt32(node + 0x10);
			}
			while (node != 0);
		}

		if (node != 0)
		{
			x = memory.ReadUInt32(node + 0x38);
			memory.WriteUInt32(instance + 0x38, x);
			y = memory.ReadUInt32(node + 0x3C);
			memory.WriteUInt32(instance + 0x3C, y);
			z = memory.ReadUInt32(node + 0x40);
			memory.WriteUInt32(instance + 0x40, z);
			memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(node + 0x60));
		}
		else
		{
			uint constant = memory.ReadUInt32(DefaultPositionConstant);
			x = y = z = constant;
			memory.WriteUInt32(instance + 0x38, 0);
			memory.WriteUInt32(instance + 0x3C, 0);
			memory.WriteUInt32(instance + 0x40, 0);
		}
	}

	/// <summary>
	/// 0x00688A10: whether the lock buttons block the player: 1 when the suppress global is 1, the mode index is outside 0..2, or any of the four pads holds the mode's button (0x5B in mode 1, 0x0B otherwise).
	/// </summary>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>1 when blocked, otherwise 0.</returns>
	[Original(0x00688A10)]
	public static uint IsPadLockBlocked(INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		uint mode = memory.ReadUInt32(ModeIndexGlobal);
		uint button;
		if (mode == 0 || mode == 2)
			button = 0xB;
		else if (mode == 1)
			button = 0x5B;
		else
			return 1;
		if (memory.ReadUInt32(LockMessageSuppressGlobal) == 1)
			return 1;
		for (uint pad = 0; pad < 4; pad++)
		{
			if (host.IsPadButtonHeld(pad, button) != 0)
				return 1;
		}

		return 0;
	}

	/// <summary>0x00688B4C: sets the lock-ban flag unless the battle, lobby, category-11 and gameplay-mode checks all allow locking, then clears it.</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>True when locking is allowed.</returns>
	[Original(0x00688B4C)]
	public static bool EvaluateLockBan(uint instance, IPlayerObjectNativeFrameHost host)
	{
		if (host.IsBattleModeActive() != 0
			|| host.IsOfflineBattleLobbyBlocked() != 0
			|| host.IsCurrentOperationModeCategory11() != 0
			|| host.IsActiveGameplayOperationMode() == 0)
		{
			host.SetLockBanFlag(instance);
			return false;
		}

		host.ClearLockBanFlag(instance);
		return true;
	}

	/// <summary>0x00688BD4: clears bit 0x20000 of the player's flags in an active gameplay mode, otherwise sets it.</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00688BD4)]
	public static void UpdateGameplayInputFlag(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		bool active = host.IsActiveGameplayOperationMode() != 0;
		uint flags = memory.ReadUInt32(instance + FlagsWord);
		memory.WriteUInt32(instance + FlagsWord, active ? flags & 0xFFFDFFFFu : flags | 0x20000u);
	}

	/// <summary>0x00688C08: caches the area and area word on a non-remote player, clears bit 0x400000 on a remote one, and announces the player in scene mode 11.</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00688C08)]
	public static void CopyAreaToPlayer(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		if (StateOf(instance, memory) == 2)
		{
			memory.WriteUInt32(instance + FlagsWord, memory.ReadUInt32(instance + FlagsWord) & 0xFFBFFFFFu);
		}
		else
		{
			CacheAreaId(instance, memory, host);
			CacheAreaWord(instance, memory);
		}

		if (host.GetSceneMode() != 0xB)
			return;
		if (host.IsLocalPlayerEntity(instance) == 0)
			return;
		AnnounceInScene(instance, memory, host);
	}

	/// <summary>0x00688C58: stores the current area id at +0x3EC (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00688C58)]
	public static void CacheAreaId(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host) =>
		memory.WriteUInt32(instance + 0x3EC, host.GetAreaId());

	/// <summary>0x00688C68: stores the area word global at +0x3F0 (thiscall).</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	[Original(0x00688C68)]
	public static void CacheAreaWord(uint instance, INativeMemory memory) =>
		memory.WriteUInt32(instance + 0x3F0, memory.ReadUInt32(AreaGlobal));

	/// <summary>0x00688C74: sets bit 0x400000 of the player's flags and sends the 0x1F scene message unless the player is a remote one.</summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The address space.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00688C74)]
	public static void AnnounceInScene(uint instance, INativeMemory memory, IPlayerObjectNativeFrameHost host)
	{
		memory.WriteUInt32(instance + FlagsWord, memory.ReadUInt32(instance + FlagsWord) | 0x400000);
		if (instance != 0 && StateOf(instance, memory) == 2)
			return;
		Span<byte> record = stackalloc byte[8];
		record[0] = 0x1F;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + IdWord));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(instance + 0x3F0));
		host.DispatchMessage(record);
	}
}
