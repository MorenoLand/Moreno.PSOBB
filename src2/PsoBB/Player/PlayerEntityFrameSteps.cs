using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the per-frame steps of the player entity at vtable <c>0x00B39460</c> (<see cref="PlayerEntityFrameSteps"/>).</summary>
public interface IPlayerEntityFrameStepsHost
{
	/// <summary>0x006A37BC: releases the action queue at <paramref name="queue"/> for the owner entity (thiscall, one argument, ret 4).</summary>
	void ReleaseActionQueue(uint queue, uint owner);

	/// <summary>0x00698678: resets a timed effect record (thiscall).</summary>
	void ResetEffectRecord(uint record);

	/// <summary>0x00692014: resets the effect record of a slot entity (cdecl, one argument).</summary>
	void ResetSlotEntityEffect(uint entity);

	/// <summary>0x007A3C98: releases the linked object (thiscall).</summary>
	void ReleaseLinkedObject(uint linked);

	/// <summary>0x00688D3C: clears the entity's dispatch flags and pending target word (thiscall; ported with the slot requests).</summary>
	void ClearDispatchFlags(uint instance);

	/// <summary>0x00807D60: whether the client mode global is absent from the table at 0x0097F1C8 (cdecl, no arguments).</summary>
	bool IsClientModeOutsideTable();

	/// <summary>0x0069792C: the equipment table entry at <paramref name="index"/> (thiscall on the table, one argument, ret 4); zero for none.</summary>
	uint GetEquipmentEntry(uint table, uint index);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00687D30: applies an equipment state byte to the entity (thiscall, one argument, ret 4).</summary>
	void ApplyEquipmentState(uint instance, uint state);

	/// <summary>0x0068BE84: whether item-bar usage is locked by the current operation mode (cdecl, no arguments).</summary>
	bool IsHotbarLockedByMode();

	/// <summary>0x006A7D6C: clears an action record's state bits and notifies the server (thiscall).</summary>
	void ClearActionRecordAndNotify(uint record);

	/// <summary>0x006A7E6C: flags an action record whose timer reached its limit (thiscall).</summary>
	void FlagActionRecordIfTimerElapsed(uint record);

	/// <summary>0x006A2834: refreshes the global action monitor when one exists (cdecl, no arguments).</summary>
	void RefreshActionMonitor();

	/// <summary>0x00697770: sends the effect state packet for the record (thiscall).</summary>
	void SendEffectStatePacket(uint record);

	/// <summary>0x006AA0CC: clears the eight words at 0x00A94800 (cdecl, no arguments).</summary>
	void ClearTargetTable();

	/// <summary>0x00789C1C: creates the tracked handle of an entity id for a mode (cdecl, two arguments).</summary>
	uint CreateTrackedHandle(uint id, uint mode);

	/// <summary>0x008003E0: sends the client packet built in the buffer (thiscall, <c>ecx</c> points at the bytes).</summary>
	void SendPacket(ReadOnlySpan<byte> packet);

	/// <summary>0x0068D5AC: the player entity of a slot id (register argument in <c>eax</c>); zero for ids outside the 12 slots.</summary>
	uint GetPlayerEntity(uint id);

	/// <summary>0x006A3720: applies the action slot word to the queue (thiscall, one argument, ret 4).</summary>
	void ApplyActionSlot(uint queue, uint slot);

	/// <summary>0x006877B0: whether the entity's owner word equals the one at 0x00AAFCA0 (thiscall).</summary>
	bool IsOwnedByCurrentClient(uint instance);

	/// <summary>0x00689B44: whether bit 0x2000000 of the entity's flags at +0x30 is set (thiscall; ported with the player character).</summary>
	bool HasForceLockoutEffect(uint instance);

	/// <summary>0x00814298: raises a game event at a position (cdecl, four arguments).</summary>
	void RaiseGameEvent(uint code, uint position, uint first, uint second);

	/// <summary>0x00698A08: requests an action for the entity (thiscall, two arguments, ret 8).</summary>
	void RequestAction(uint instance, uint action, uint mode);

	/// <summary>0x007A61A4: the current field mode id (cdecl, no arguments).</summary>
	uint GetFieldModeId();

	/// <summary>0x007B4D18: the object record of an id (cdecl, one argument); zero for none.</summary>
	uint FindObjectById(uint id);

	/// <summary>0x00687C70: whether the object record matches the entity (thiscall, one argument, ret 4).</summary>
	bool MatchesObjectRecord(uint instance, uint record);

	/// <summary>0x006A7C24: whether the value list at <paramref name="list"/> holds the value (thiscall, one argument, ret 4).</summary>
	bool ListContainsValue(uint list, uint value);

	/// <summary>0x00689410: whether bit 0x100 of the entity's +0x33C word is set (thiscall; ported with the player character).</summary>
	bool IsTargetLockSuppressed(uint instance);

	/// <summary>0x00689714: pushes the entity's position into its position history (thiscall; ported with the player status controller).</summary>
	void RecordPositionHistory(uint instance);

	/// <summary>0x007AA094: steps the entity's animation state (thiscall).</summary>
	void StepAnimationState(uint instance);

	/// <summary>0x0077A1F4: steps the entity base (thiscall).</summary>
	void StepEntityBase(uint instance);

	/// <summary>0x006981D0: steps the effect group at <paramref name="group"/> for the owner (thiscall, one argument, ret 4).</summary>
	void StepEffectGroup(uint group, uint owner);

	/// <summary>0x007B999C: refreshes the entity's colliders (cdecl, one argument).</summary>
	void RefreshColliders(uint instance);

	/// <summary>0x007B6894: runs the full collider pass (thiscall).</summary>
	void RunColliderPass(uint instance);

	/// <summary>0x007B798C: runs the first follow-up collider pass (thiscall).</summary>
	void RunColliderFollowUp(uint instance);

	/// <summary>0x007B7E9C: runs the second follow-up collider pass (thiscall).</summary>
	void RunColliderTail(uint instance);

	/// <summary>0x006952D4: refreshes the entity's trail effect (thiscall).</summary>
	void RefreshTrailEffect(uint instance);

	/// <summary>0x00685514: activates the entity record (thiscall).</summary>
	void ActivateRecord(uint record);

	/// <summary>0x0069821C: steps the effect timer at <paramref name="timer"/> for the owner (thiscall, one argument, ret 4).</summary>
	void StepEffectTimer(uint timer, uint owner);

	/// <summary>0x00697714: flushes the effect counter (thiscall).</summary>
	void FlushEffectCounter(uint counter);

	/// <summary>0x0069B6A8: the slot id of the local player (cdecl, no arguments); 0xFFFF for none.</summary>
	uint GetLocalPlayerSlotId();

	/// <summary>0x006A80B4: assigns a target to the action record (thiscall, two arguments, ret 8).</summary>
	void AssignActionTarget(uint record, uint instance, uint target);

	/// <summary>0x006A820C: clears the action record's target (thiscall).</summary>
	void ClearActionTarget(uint record);

	/// <summary>0x006A8220: whether the action record is ready to fire (thiscall).</summary>
	bool IsActionRecordReady(uint record);

	/// <summary>0x00791B48: the UI manager object (cdecl, no arguments); zero for none.</summary>
	uint GetUiManager();

	/// <summary>0x0078FD68: whether the UI manager has the panel open (thiscall, one argument, ret 4).</summary>
	bool IsPanelOpen(uint manager, uint panel);

	/// <summary>0x00698374: updates the effect state at <paramref name="state"/> (thiscall).</summary>
	void UpdateEffectState(uint state);

	/// <summary>0x00807AC0: the shared client state read (cdecl, no arguments); the result is not used.</summary>
	void ReadClientState();

	/// <summary>0x00807BD4: the lookup of an entity id (cdecl, one argument); only the low word is used.</summary>
	uint LookupEntityWord(uint id);

	/// <summary>0x006981F8: sets the effect level (thiscall, one argument, ret 4).</summary>
	void SetEffectLevel(uint effect, uint level);

	/// <summary>0x00687C48: whether Battle Mode stat scaling is active (thiscall; ported with the technique stat calculator).</summary>
	bool IsBattleModeActive();

	/// <summary>0x006AFCC8: the table of four 8-byte action queue entries (cdecl, no arguments).</summary>
	uint GetActionQueueTable();

	/// <summary>0x006AFC7C: whether the action queue is enabled (cdecl, no arguments).</summary>
	bool IsActionQueueEnabled();

	/// <summary>0x006A350C: queues an action slot word with a code (thiscall, two arguments, ret 8).</summary>
	void QueueActionSlot(uint queue, uint slot, uint code);

	/// <summary>0x006A36BC: appends the pending entry to the queue (thiscall, one argument, ret 4).</summary>
	void AppendPendingEntry(uint queue, uint entry);

	/// <summary>0x00782868: the length of the three-float vector (cdecl, one argument), returned in st0.</summary>
	float GetVectorLength(ReadOnlySpan<uint> vector);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle (angle in <c>ecx</c>), returned in st0.</summary>
	float GetSine(uint angle);

	/// <summary>0x0082DDD8: the cosine of a fixed-point angle (angle in <c>ecx</c>), returned in st0.</summary>
	float GetCosine(uint angle);

	/// <summary>0x0082F9E0: the dot product of the record in <c>ecx</c> and the vector in <c>edx</c>, returned in st0.</summary>
	float GetDotProduct(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second);
}

/// <summary>
/// The per-frame steps of the player entity at vtable <c>0x00B39460</c>: teardown, the frame update, the action requests, the
/// target tracking and the flag-transition commands.
/// </summary>
/// <remarks>The records are native pointers; the entity kind word at +0x32C is 1 for the local player, 2 for a remote player and 3 or 6 for the others.</remarks>
public static class PlayerEntityFrameSteps
{
	/// <summary>The table of the 12 player entity pointers (<c>0x00A94254</c>).</summary>
	public const uint SlotTable = 0x00A94254;

	/// <summary>The tracked handle type tag global (<c>0x009FD1A4</c>).</summary>
	public const uint TrackedHandleTypeGlobal = 0x009FD1A4;

	/// <summary>The field mode flag global (<c>0x00AAB1F4</c>).</summary>
	public const uint FieldModeFlagGlobal = 0x00AAB1F4;

	/// <summary>The two panel value globals the action target checks read (<c>0x00A0F674</c> and <c>0x00A0F680</c>).</summary>
	public const uint LockedTargetValueGlobal = 0x00A0F674;

	/// <summary>The panel value global of the target availability check (<c>0x00A0F680</c>).</summary>
	public const uint AvailableTargetValueGlobal = 0x00A0F680;

	/// <summary>The float limits of the linked-object range checks (<c>0x0093C798</c> and <c>0x0093C79C</c>) and the cone scale (<c>0x0093C790</c>).</summary>
	public const uint ConeScaleConstant = 0x0093C790;

	/// <summary>The range limit that starts tracking (<c>0x0093C798</c>).</summary>
	public const uint TrackingStartLimitConstant = 0x0093C798;

	/// <summary>The range limit that keeps tracking (<c>0x0093C79C</c>).</summary>
	public const uint TrackingKeepLimitConstant = 0x0093C79C;

	private static short Kind(INativeMemory memory, uint instance) => unchecked((short)memory.ReadUInt16(instance + 0x32C));

	private static uint ActionWord(INativeMemory memory, uint instance) => unchecked((uint)(int)(short)memory.ReadUInt16(instance + 0x32E));

	private static uint Slot(INativeMemory memory, uint instance, uint offset) => memory.ReadUInt32(memory.ReadUInt32(instance) + offset);

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The 0x00688CC4 teardown: releases the action queue and effect record and, for a local player, resets the effect of every slot entity.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688CC4)]
	public static void ReleaseEntityLinks(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		host.ReleaseActionQueue(instance + 0x390, instance);
		host.ResetEffectRecord(instance + 0x70C);
		if (Kind(memory, instance) != 1)
			return;
		for (uint slot = 0; slot < 12; slot++)
		{
			uint entity = memory.ReadUInt32(SlotTable + 4 * slot);
			if (entity != 0)
				host.ResetSlotEntityEffect(entity);
		}
	}

	/// <summary>The 0x00688D18 release: tells the linked object at +0x45C to release when there is one.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688D18)]
	public static void ReleaseLinkedObject(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint linked = memory.ReadUInt32(instance + 0x45C);
		if (linked != 0)
			host.ReleaseLinkedObject(linked);
	}

	/// <summary>The 0x00688D28 palette reset: zeroes the two palette bank selectors at +0x538 and +0x5AC, then clears the dispatch flags.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688D28)]
	public static void ResetPaletteSelectors(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		memory.WriteUInt32(instance + 0x538, 0);
		memory.WriteUInt32(instance + 0x5AC, 0);
		host.ClearDispatchFlags(instance);
	}

	/// <summary>The 0x00688D54 clear: zeroes the pending target word at +0x350.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00688D54)]
	public static void ClearPendingTargetWord(uint instance, INativeMemory memory) => memory.WriteUInt32(instance + 0x350, 0);

	/// <summary>
	/// The 0x00688D60 frame update: syncs the equipment state, runs the local player's action record steps, refreshes the tracked handle,
	/// clears flag bit 0x20000 and, for a local player, sends the flag packet and flushes the effect state.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688D60)]
	public static void UpdateFrame(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (host.IsClientModeOutsideTable())
		{
			uint item = host.GetEquipmentEntry(instance + 0xDF8, 6);
			if (item != 0)
				host.ApplyEquipmentState(instance, (byte)host.CallVirtual(item, Slot(memory, item, 0xA4), []));
		}

		if (Kind(memory, instance) == 1 && !host.IsHotbarLockedByMode())
		{
			uint record = instance + 0x4E4;
			if (!host.IsClientModeOutsideTable())
				memory.WriteUInt32(instance + 0x520, 0);
			host.ClearActionRecordAndNotify(record);
			host.FlagActionRecordIfTimerElapsed(record);
			host.RefreshActionMonitor();
		}

		RefreshTrackedHandle(instance, memory, host);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xFFFDFFFF);
		if (Kind(memory, instance) == 1)
		{
			if (IsStatusBit23Set(instance, memory))
				SendEntityCommand7B(instance, memory, host);
			if ((memory.ReadUInt32(instance + 0x68C) & 1) != 0)
				host.SendEffectStatePacket(instance + 0x688);
		}

		memory.WriteUInt32(instance + 0x470, memory.ReadUInt32(instance + 0x470) & 0xFFFFFFFD);
		host.ClearTargetTable();
	}

	/// <summary>
	/// The 0x00688E40 handle refresh: marks the tracked handle at +0x624 closed when it carries the type tag, then creates a new one for
	/// the entity id with a mode that is 1 unless the hotbar is locked.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688E40)]
	public static void RefreshTrackedHandle(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint handle = memory.ReadUInt32(instance + 0x624);
		if (handle != 0 && memory.ReadUInt32(handle + 4) == memory.ReadUInt32(TrackedHandleTypeGlobal))
		{
			memory.WriteUInt16(handle + 8, (ushort)(memory.ReadUInt16(handle + 8) | 1));
			memory.WriteUInt32(instance + 0x624, 0);
		}

		ushort id = memory.ReadUInt16(instance + 0x1C);
		memory.WriteUInt32(instance + 0x624, host.CreateTrackedHandle(id, host.IsHotbarLockedByMode() ? 0u : 1u));
	}

	/// <summary>The 0x00688E9C test: whether bit 0x800000 of the +0x33C word is set.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns><see langword="true"/> when the bit is set.</returns>
	[Original(0x00688E9C)]
	public static bool IsStatusBit23Set(uint instance, INativeMemory memory) => (memory.ReadUInt32(instance + 0x33C) & 0x800000) != 0;

	private static void SendEntityCommand(uint instance, byte command, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (instance != 0 && Kind(memory, instance) == 2)
			return;
		ushort id = memory.ReadUInt16(instance + 0x1C);
		host.SendPacket([command, 1, (byte)id, (byte)(id >> 8)]);
	}

	/// <summary>The 0x00688EB4 command: sends packet 0x7B for the entity unless it is a remote player.</summary>
	/// <param name="instance">The entity; zero is read as an entity at address zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688EB4)]
	public static void SendEntityCommand7B(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host) =>
		SendEntityCommand(instance, 0x7B, memory, host);

	/// <summary>The 0x00688F70 command: sends packet 0x31 for the entity unless it is a remote player.</summary>
	/// <param name="instance">The entity; zero is read as an entity at address zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688F70)]
	public static void SendEntityCommand31(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host) =>
		SendEntityCommand(instance, 0x31, memory, host);

	/// <summary>The 0x00688FA0 command: sends packet 0x32 for the entity unless it is a remote player.</summary>
	/// <param name="instance">The entity; zero is read as an entity at address zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688FA0)]
	public static void SendEntityCommand32(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host) =>
		SendEntityCommand(instance, 0x32, memory, host);

	/// <summary>The 0x00688EE4 stack entry of <see cref="SendTargetedCommand24"/> (cdecl, the id word, the vector pointer and the value).</summary>
	/// <param name="id">The slot id (low word).</param>
	/// <param name="vector">The pointer to three dwords.</param>
	/// <param name="value">The packet value.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688EE4)]
	public static void SendTargetedCommand24FromStack(uint id, uint vector, uint value, INativeMemory memory, IPlayerEntityFrameStepsHost host) =>
		SendTargetedCommand24((ushort)id, vector, value, memory, host);

	/// <summary>The 0x00688EF1 command (id in <c>eax</c>, vector in <c>edx</c>, value in <c>ecx</c>): sends packet 0x24 for a slot entity that is not a remote player.</summary>
	/// <param name="id">The slot id.</param>
	/// <param name="vector">The pointer to three dwords.</param>
	/// <param name="value">The packet value.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688EF1)]
	public static void SendTargetedCommand24(ushort id, uint vector, uint value, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint entity = host.GetPlayerEntity(id);
		if (entity == 0 || Kind(memory, entity) == 2)
			return;
		byte[] packet = new byte[20];
		packet[0] = 0x24;
		packet[1] = 5;
		BitConverter.TryWriteBytes(packet.AsSpan(2), id);
		BitConverter.TryWriteBytes(packet.AsSpan(4), value);
		BitConverter.TryWriteBytes(packet.AsSpan(8), memory.ReadUInt32(vector));
		BitConverter.TryWriteBytes(packet.AsSpan(12), memory.ReadUInt32(vector + 4));
		BitConverter.TryWriteBytes(packet.AsSpan(16), memory.ReadUInt32(vector + 8));
		host.SendPacket(packet);
	}

	/// <summary>
	/// The 0x00688FD0 queue refresh: applies the action slot word to the queue unless the lockout effect or the status bit is set, and raises
	/// event 0x41F at the entity position when its owner is current.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00688FD0)]
	public static void RefreshActionQueue(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (!host.HasForceLockoutEffect(instance) && !IsStatusBit23Set(instance, memory))
			host.ApplyActionSlot(instance + 0x394, memory.ReadUInt16(instance + 0x390));
		if (host.IsOwnedByCurrentClient(instance))
			host.RaiseGameEvent(0x41F, instance + 0x38, 0, 0);
	}

	/// <summary>
	/// The 0x00689020 entity step (vtable slot 1): runs the action requests, the local player step, the position history and the state
	/// update, steps the base, copies the position at +0x300 into +0x74, then runs the collider passes the entity kind and flags select.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689020)]
	public static void StepEntity(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		RequestKindActions(instance, memory, host);
		StepLocalPlayer(instance, memory, host);
		host.RecordPositionHistory(instance);
		UpdateEntityState(instance, memory, host);
		host.RequestAction(instance, ActionWord(memory, instance), 1);
		host.StepAnimationState(instance);
		host.StepEntityBase(instance);
		uint x = memory.ReadUInt32(instance + 0x300);
		uint y = memory.ReadUInt32(instance + 0x304);
		memory.WriteUInt32(instance + 0x74, x);
		uint z = memory.ReadUInt32(instance + 0x308);
		memory.WriteUInt32(instance + 0x78, y);
		memory.WriteUInt32(instance + 0x7C, z);
		host.StepEffectGroup(instance + 0x920, instance);
		if ((memory.ReadUInt32(instance + 0x30) & 0x800) != 0)
			host.RefreshColliders(instance);
		else if (memory.ReadUInt32(instance + 0x8FC) == 0)
		{
			switch (Kind(memory, instance))
			{
				case 1:
				case 3:
					host.RefreshColliders(instance);
					host.RunColliderFollowUp(instance);
					host.RunColliderTail(instance);
					break;
				case 2:
				case 6:
					host.RefreshColliders(instance);
					break;
			}
		}
		else
		{
			switch (Kind(memory, instance))
			{
				case 1:
				case 3:
					host.RunColliderPass(instance);
					host.RunColliderFollowUp(instance);
					host.RunColliderTail(instance);
					break;
				case 2:
					if ((memory.ReadUInt32(instance + 0x33C) & 4) != 0)
						host.RefreshColliders(instance);
					else
						host.RunColliderPass(instance);
					break;
				case 6:
					host.RefreshColliders(instance);
					break;
			}
		}

		UpdateActionQueueFlags(instance, memory, host);
		host.RefreshTrailEffect(instance);
	}

	/// <summary>
	/// The 0x00689174 action requests: clears flag bit 0x10 and requests the actions the entity kind selects (modes 7, 3, 8, 2 or the
	/// idle action 0x16), stopping early when the 0x30 flags are set.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689174)]
	public static void RequestKindActions(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint flags = memory.ReadUInt32(instance + 0x33C) & 0xFFFFFFEF;
		memory.WriteUInt32(instance + 0x33C, flags);
		switch (Kind(memory, instance))
		{
			case 1:
				if (host.GetFieldModeId() == 0xA || memory.ReadUInt32(FieldModeFlagGlobal) == 0)
				{
					UpdateLinkedObjectTargeting(instance, memory, host);
					host.RequestAction(instance, ActionWord(memory, instance), 7);
					if ((memory.ReadUInt32(instance + 0x33C) & 0x30) != 0)
						return;
					host.RequestAction(instance, ActionWord(memory, instance), 2);
					if ((memory.ReadUInt32(instance + 0x33C) & 0x30) != 0)
						return;
				}

				host.RequestAction(instance, ActionWord(memory, instance), 3);
				return;
			case 2:
				if (!host.IsOwnedByCurrentClient(instance) && (flags & 4) == 0)
				{
					host.RequestAction(instance, 0x16, 0);
					return;
				}

				if (memory.ReadUInt32(instance + 0x710) == 2 && host.HasForceLockoutEffect(instance) && (memory.ReadUInt32(instance + 0x328) & 4) != 0)
				{
					flags |= 0x400000;
					memory.WriteUInt32(instance + 0x33C, flags);
					host.ResetEffectRecord(instance + 0x70C);
				}

				host.RequestAction(instance, ActionWord(memory, instance), 8);
				return;
			case 3:
			case 6:
				host.RequestAction(instance, ActionWord(memory, instance), 7);
				if ((memory.ReadUInt32(instance + 0x33C) & 0x30) != 0)
					return;
				host.RequestAction(instance, ActionWord(memory, instance), 3);
				return;
		}
	}

	/// <summary>
	/// The 0x006892E8 target tracking: classifies the linked object's target record into a state word (0, 2 or the record's 4 when it
	/// matches) and stores it in two bytes of the palette bank at +0x538.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006892E8)]
	public static void UpdateLinkedObjectTargeting(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint linked = memory.ReadUInt32(instance + 0x45C);
		if (linked == 0)
			return;
		uint state = 0;
		ushort id = memory.ReadUInt16(linked + 0x108C);
		bool checkLockedBit = true;
		if (id != 0xFFFF)
		{
			uint record = host.FindObjectById(id);
			if (record != 0)
			{
				state = memory.ReadUInt32(record + 0x98);
				if (state != 0)
				{
					checkLockedBit = false;
					if (state == 4)
					{
						if ((memory.ReadUInt32(instance + 0x328) & 0xE0) != 0)
						{
							state = 0;
							checkLockedBit = true;
						}
						else if (host.MatchesObjectRecord(instance, host.FindObjectById(memory.ReadUInt16(linked + 0x108C))))
						{
							if (IsStatusBit10Set(instance, memory))
								memory.WriteUInt32(instance + 0x350, memory.ReadUInt32(instance + 0x350) & 0xFFFFFFFD);
						}
						else
						{
							state = 0;
							if (!host.IsTargetLockSuppressed(instance))
							{
								if (host.ListContainsValue(instance + 0x628, memory.ReadUInt32(LockedTargetValueGlobal)))
									host.RaiseGameEvent(0x17, record + 0x38, 0, 1);
							}

							checkLockedBit = true;
						}
					}
				}
			}
		}

		if (checkLockedBit && IsStatusBit10Set(instance, memory))
			state = 2;
		memory.WriteByte(GetPaletteBankAddress(instance, 0) + 5, (byte)state);
		memory.WriteByte(GetPaletteBankAddress(instance, 0) + 0x3D, (byte)state);
	}

	/// <summary>The 0x006893F0 palette bank selection: the address of the bank at +0x5AC when <paramref name="which"/> is 1 and the one at +0x538 otherwise.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="which">The bank index.</param>
	/// <returns>The bank address.</returns>
	[Original(0x006893F0)]
	public static uint GetPaletteBankAddress(uint instance, uint which) => instance + (which == 1 ? 0x5ACu : 0x538u);

	/// <summary>The 0x00689428 test: whether bit 0x400 of the +0x33C word is set.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns><see langword="true"/> when the bit is set.</returns>
	[Original(0x00689428)]
	public static bool IsStatusBit10Set(uint instance, INativeMemory memory) => (memory.ReadUInt32(instance + 0x33C) & 0x400) != 0;

	/// <summary>
	/// The 0x00689440 local player step: for a local player runs the flag transitions, the depleted-link check and the lock target sync,
	/// counts the word at +0x808 down while flag 1 is set and steps the effect timer and counter.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689440)]
	public static void StepLocalPlayer(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (Kind(memory, instance) != 1)
			return;
		SyncFlagTransitions(instance, memory, host);
		ActivateRecordWhenLinkedDepleted(instance, memory, host);
		SyncLockTargetChange(instance, memory, host);
		if ((memory.ReadUInt32(instance + 0x33C) & 1) != 0)
		{
			int counter = (short)memory.ReadUInt16(instance + 0x808);
			if (counter >= 0)
			{
				ushort next = unchecked((ushort)(counter - 1));
				memory.WriteUInt16(instance + 0x808, next);
				if (unchecked((short)next) < 0)
					host.ActivateRecord(instance);
			}
		}

		host.StepEffectTimer(instance + 0x714, instance);
		if ((memory.ReadUInt32(instance + 0x68C) & 1) != 0)
			host.FlushEffectCounter(instance + 0x688);
	}

	/// <summary>
	/// The 0x006894D4 flag transitions: when the low six bits of +0x30 differ from the copy at +0x3D8, runs the matching entity action
	/// through vtable slot 0x140 or the 0x0D command, then stores the flags in the copy.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006894D4)]
	public static void SyncFlagTransitions(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint flags = memory.ReadUInt32(instance + 0x30);
		uint changed = (memory.ReadUInt32(instance + 0x3D8) ^ flags) & 0x3F;
		if (changed == 0)
			return;
		if ((changed & 3) != 0)
		{
			if ((flags & 3) != 0)
			{
				uint action = 0;
				if ((flags & 1) != 0)
					action = 0xF;
				if ((flags & 2) != 0)
					action = 0x10;
				host.CallVirtual(instance, Slot(memory, instance, 0x140), [action, 0]);
			}
			else
				SendEntityCommand0D(instance, 0, 0, memory, host);
		}

		if ((changed & 0x3C) != 0)
		{
			uint now = memory.ReadUInt32(instance + 0x30);
			if ((now & 0x3C) != 0)
			{
				uint action = 0;
				if ((now & 8) != 0)
					action = 0x11;
				if ((now & 0x10) != 0)
					action = 0x12;
				if ((now & 0x20) != 0)
					action = 2;
				if ((now & 4) != 0)
					action = 3;
				host.CallVirtual(instance, Slot(memory, instance, 0x140), [action, 0]);
			}
			else
				SendEntityCommand0D(instance, 1, 0, memory, host);
		}

		if ((changed & 0x40) != 0)
			host.CallVirtual(instance, Slot(memory, instance, 0x140), [7, 0]);
		memory.WriteUInt32(instance + 0x3D8, memory.ReadUInt32(instance + 0x30));
	}

	/// <summary>The 0x006895D4 command (thiscall, two arguments, ret 8): sends packet 0x0D with the two values unless the entity is a remote player.</summary>
	/// <param name="instance">The entity; zero is read as an entity at address zero.</param>
	/// <param name="first">The first packet value.</param>
	/// <param name="second">The second packet value.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006895D4)]
	public static void SendEntityCommand0D(uint instance, uint first, uint second, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (instance != 0 && Kind(memory, instance) == 2)
			return;
		byte[] packet = new byte[12];
		packet[0] = 0x0D;
		packet[1] = 3;
		BitConverter.TryWriteBytes(packet.AsSpan(2), memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(packet.AsSpan(4), first);
		BitConverter.TryWriteBytes(packet.AsSpan(8), second);
		host.SendPacket(packet);
	}

	/// <summary>The 0x00689620 depleted-link check: clears flag 2 of +0x33C and activates the record when the count at +0x24 of the object at +0xDF4 is not positive.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689620)]
	public static void ActivateRecordWhenLinkedDepleted(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint linked = memory.ReadUInt32(instance + 0xDF4);
		if ((int)memory.ReadUInt32(linked + 0x24) > 0)
			return;
		uint flags = memory.ReadUInt32(instance + 0x33C);
		if ((flags & 2) == 0)
			return;
		memory.WriteUInt32(instance + 0x33C, flags & 0xFFFFFFFD);
		host.ActivateRecord(instance);
	}

	/// <summary>
	/// The 0x00689648 lock target sync: when the local player's slot id differs from the entity id, decrements the counter at +0x530 and
	/// assigns the target to the action record when it is available, otherwise clears the record's target.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689648)]
	public static void SyncLockTargetChange(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint slot = host.GetLocalPlayerSlotId();
		ushort id = (ushort)slot;
		if (id == 0xFFFF || id == memory.ReadUInt16(instance + 0x1C))
		{
			host.ClearActionTarget(instance + 0x4E4);
			return;
		}

		memory.WriteUInt32(instance + 0x530, unchecked(memory.ReadUInt32(instance + 0x530) + 0xFFFFFFFF));
		if (IsActionTargetAvailable(instance, memory, host))
			host.AssignActionTarget(instance + 0x4E4, instance, slot);
	}

	/// <summary>The 0x006896A0 availability check: whether the panel value is listed or open, the lock bit and flag 0x200 are clear and the action record is ready.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when the target is available.</returns>
	[Original(0x006896A0)]
	public static bool IsActionTargetAvailable(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (!host.ListContainsValue(instance + 0x628, memory.ReadUInt32(AvailableTargetValueGlobal)))
		{
			if (host.GetUiManager() == 0 || !host.IsPanelOpen(host.GetUiManager(), 0xE))
				return false;
		}

		if (host.IsTargetLockSuppressed(instance))
			return false;
		if ((memory.ReadUInt32(instance + 0x328) & 0x200) != 0)
			return false;
		return host.IsActionRecordReady(instance + 0x4E4);
	}

	/// <summary>
	/// The 0x00689790 state update: updates the effect state, runs the linked object range check, refreshes the word at +0x28 from the
	/// entity id when the virtual test passes, clears flag bit 0x2000000, runs the nine vtable refresh slots and settles the flags,
	/// effect level and the counter at +0x370.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689790)]
	public static void UpdateEntityState(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		host.UpdateEffectState(instance + 0x70C);
		UpdateLinkedObjectRange(instance, memory, host);
		uint passed = host.CallVirtual(instance, Slot(memory, instance, 0x44), [3]);
		uint flags = memory.ReadUInt32(instance + 0x33C);
		if (passed != 0 && (flags & 0x2000000) == 0)
		{
			host.ReadClientState();
			uint word = host.LookupEntityWord(memory.ReadUInt16(instance + 0x1C));
			flags = memory.ReadUInt32(instance + 0x33C);
			memory.WriteUInt16(instance + 0x28, (ushort)word);
		}

		memory.WriteUInt32(instance + 0x33C, flags & 0xFDFFFFFF);
		foreach (uint slot in (ReadOnlySpan<uint>)[0xB4, 0x94, 0x98, 0x9C, 0xA0, 0xA4, 0xA8, 0xAC, 0xB0])
			host.CallVirtual(instance, Slot(memory, instance, slot), []);
		uint settled;
		if ((int)memory.ReadUInt32(instance + 0x720) > 0)
		{
			host.SetEffectLevel(instance + 0x71C, 1);
			settled = memory.ReadUInt32(instance + 0x30) | 0x4000000;
		}
		else
			settled = memory.ReadUInt32(instance + 0x30) & 0xFBFFFEFF;
		if ((short)memory.ReadUInt16(instance + 0x334) <= 0)
			settled |= 0xA00;
		memory.WriteUInt32(instance + 0x30, settled);
		int counter = (int)memory.ReadUInt32(instance + 0x370);
		if (counter == -1)
			return;
		counter = unchecked(counter - 1);
		memory.WriteUInt32(instance + 0x370, counter >= 0 ? (uint)counter : 0xFFFFFFFF);
	}

	/// <summary>
	/// The 0x006898CC linked object range check: starts tracking (flag 0x100000) when the linked object's range is below the start limit
	/// and the target is inside the view cone, and stops it when it leaves the keep limit or the cone.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when tracking started.</returns>
	[Original(0x006898CC)]
	public static bool UpdateLinkedObjectRange(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint linked = memory.ReadUInt32(instance + 0x45C);
		if (linked == 0)
			return false;
		ushort id = memory.ReadUInt16(linked + 0x10A4);
		float range = ReadFloat(memory, linked + 0x10A8);
		uint flags = memory.ReadUInt32(instance + 0x30);
		if ((flags & 0x100000) == 0)
		{
			if (id == 0xFFFF)
				return false;
			uint record = host.FindObjectById(id);
			if (record == 0 || range >= ReadFloat(memory, TrackingStartLimitConstant))
				return false;
			if (!IsTargetWithinViewCone(instance, record + 0x38, memory, host))
				return false;
			memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x100000);
			return true;
		}

		if (id == 0xFFFF)
		{
			memory.WriteUInt32(instance + 0x30, flags & 0xFFEFFFFF);
			return false;
		}

		uint target = host.FindObjectById(id);
		if (target == 0)
			return false;
		if (!(range > ReadFloat(memory, TrackingKeepLimitConstant)) && IsTargetWithinViewCone(instance, target + 0x38, memory, host))
			return false;
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xFFEFFFFF);
		return false;
	}

	/// <summary>
	/// The 0x00689998 view cone test (ret 4): builds the offset from the point at the entity's heading (angle at +0x60) to the target
	/// position, and tests its dot product with the heading vector against the cosine of angle 0x1555.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="position">The pointer to the target position (three floats).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when the dot product reaches the cosine limit.</returns>
	[Original(0x00689998)]
	public static bool IsTargetWithinViewCone(uint instance, uint position, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		uint angle = memory.ReadUInt32(instance + 0x60);
		float scale = ReadFloat(memory, ConeScaleConstant);
		float headingX = host.GetSine(angle);
		float headingZ = host.GetCosine(angle);
		uint rightAngle = unchecked(angle + 0x8000);
		float pointX = (float)((double)host.GetSine(rightAngle) * scale + ReadFloat(memory, instance + 0x38));
		double pointZ = (double)host.GetCosine(rightAngle) * scale + ReadFloat(memory, instance + 0x40);
		float offsetX = (float)(ReadFloat(memory, position) - (double)pointX);
		float offsetZ = (float)(ReadFloat(memory, position + 8) - pointZ);
		uint[] offset = [BitConverter.SingleToUInt32Bits(offsetX), 0, BitConverter.SingleToUInt32Bits(offsetZ)];
		host.GetVectorLength(offset);
		uint[] heading = [BitConverter.SingleToUInt32Bits(headingX), 0, BitConverter.SingleToUInt32Bits(headingZ)];
		float dot = host.GetDotProduct(heading, offset);
		return dot >= host.GetCosine(0x1555);
	}

	/// <summary>
	/// The 0x00689A74 queue flags: for Battle Mode with the entity id listed in the four-entry action table, queues the slot word with code
	/// 0x114 when the listed entry allows it, then appends the pending entry when the entity is unlocked and flagged.
	/// </summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00689A74)]
	public static void UpdateActionQueueFlags(uint instance, INativeMemory memory, IPlayerEntityFrameStepsHost host)
	{
		if (host.IsBattleModeActive())
		{
			ushort id = memory.ReadUInt16(instance + 0x1C);
			uint entry = host.GetActionQueueTable();
			for (int index = 0; index < 4; index++, entry += 8)
			{
				if (id != memory.ReadUInt16(entry))
					continue;
				if ((short)memory.ReadUInt16(entry + 2) == 0
					&& host.IsActionQueueEnabled()
					&& (memory.ReadUInt32(instance + 0x328) & 0x408000) == 0
					&& !host.HasForceLockoutEffect(instance)
					&& !IsStatusBit23Set(instance, memory))
					host.QueueActionSlot(instance + 0x394, memory.ReadUInt16(instance + 0x390), 0x114);
				break;
			}
		}

		if (!host.HasForceLockoutEffect(instance)
			&& (memory.ReadUInt32(instance + 0x328) & 2) != 0
			&& (memory.ReadUInt32(instance + 0x36C) & 4) != 0)
			host.AppendPendingEntry(instance + 0x394, instance + 0x3B4);
	}
}
