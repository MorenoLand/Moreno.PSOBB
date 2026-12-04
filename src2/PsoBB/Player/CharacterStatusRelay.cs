using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the character status relay (<see cref="CharacterStatusRelay"/>).</summary>
public interface ICharacterStatusRelayHost
{
	/// <summary>0x0068D5AC: the actor registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetActorById(uint id);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	uint SetColliderFlags(uint actor, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	uint ClearColliderFlags(uint actor, uint collider, uint bits);

	/// <summary>0x008003E0: broadcasts a subcommand record and dispatches it locally (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	uint DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: validates a 4-byte subcommand record with no payload constraints (thiscall, record in <c>ecx</c>).</summary>
	uint ValidateTargetRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A9A34: validates the 12-byte hit point record (thiscall, record in <c>ecx</c>).</summary>
	uint ValidateHitPointRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E44: validates the 20-byte position record (thiscall, record in <c>ecx</c>).</summary>
	uint ValidatePositionRecord(ReadOnlySpan<byte> record);

	/// <summary>0x00770B58: sets an actor's hit points (thiscall, one argument, ret 4).</summary>
	uint SetHitPoints(uint actor, uint amount);

	/// <summary>0x007773D4: adds hit points to a player without exceeding the maximum (thiscall, one argument, ret 4).</summary>
	uint AddHitPoints(uint actor, uint amount);

	/// <summary>0x0077A1F4: copies the position of the object into its collider center (thiscall).</summary>
	void CopyPositionToCollider(uint actor);

	/// <summary>0x00697E3C: queues a per-actor record of an id with a kind and a handler (cdecl, three arguments).</summary>
	uint QueueActorRecord(uint actorId, uint kind, uint handler);

	/// <summary>0x004D2FB4: refreshes the local player's view after a position set (cdecl, actor and zero).</summary>
	uint RefreshLocalView(uint actor, uint mode);

	/// <summary>0x0069792C: the item in an equipment slot of the list, or zero (thiscall, one argument, ret 4).</summary>
	uint GetEquipSlotItem(uint list, uint slot);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0080C2A4: the event record of an id (cdecl, one argument).</summary>
	uint GetEventRecord(uint id);

	/// <summary>0x00815590: stores an event record in the event table (thiscall, id and record, ret 8).</summary>
	void StoreEventRecord(uint table, uint id, uint record);

	/// <summary>0x007A6114: sets the scene refresh flag (no arguments).</summary>
	void SetSceneRefresh();

	/// <summary>0x006AC804: the spawn angle of the current area (cdecl, the actor is pushed but not read).</summary>
	uint AreaSpawnAngle(uint actor);

	/// <summary>0x006AC7D4: the spawn position record of the actor in the current area (cdecl, one argument).</summary>
	uint AreaSpawnPosition(uint actor);

	/// <summary>0x006986EC: stores the spawn record (flag, angle, three position dwords) of an actor id (cdecl, three arguments).</summary>
	void StoreSpawnRecord(uint actorId, uint angle, uint position);

	/// <summary>0x00692398: sends an event id to a player (thiscall on the player, one argument, ret 4).</summary>
	void SendPlayerEvent(uint actor, uint eventId);

	/// <summary>0x007B48C8: the record of the current area (no arguments).</summary>
	uint CurrentAreaRecord();

	/// <summary>0x007B48E0: the value of the current area (no arguments).</summary>
	uint CurrentAreaValue();

	/// <summary>0x007B4234: starts an area event with the area record and value (cdecl, three arguments).</summary>
	uint StartAreaEvent(uint eventId, uint record, uint value);

	/// <summary>0x006AC458: the growth-cap record of a player (cdecl, one argument).</summary>
	uint GrowthCapRecord(uint actor);

	/// <summary>0x006ACC5C: the player's class record in the 0x30-byte table at 0x00968A60 (cdecl, one argument).</summary>
	uint ClassRecord(uint actor);

	/// <summary>0x006ACC80: the player's class record in the 0x20-byte table at 0x009688E0 (cdecl, one argument).</summary>
	uint ClassExtraRecord(uint actor);

	/// <summary>0x0069807C: applies the three class records of an actor to a target (cdecl, five arguments).</summary>
	void ApplyClassRecords(uint target, uint actor, uint growthCaps, uint classRecord, uint extraRecord);

	/// <summary>0x00688D54: tells the player that its talk was cleared (thiscall).</summary>
	void NotifyTalkCleared(uint actor);
}

/// <summary>
/// The character status relay at <c>0x00693240..0x0069375B</c>: subcommands 0x7A/0x7B (status bit 0x800000), 0x2F (hit points) and 0x24 (position),
/// the area-start warp and the flag helpers of the actor's state dwords +0x30, +0x33C, +0x350 and +0x630.
/// </summary>
public static class CharacterStatusRelay
{
	/// <summary>The event table <see cref="WarpToAreaStart"/> stores into.</summary>
	public const uint EventTable = 0x00AC9D4C;

	/// <summary>The current area event id global.</summary>
	public const uint AreaEventGlobal = 0x00AC9D58;

	/// <summary>The three input mask globals (0x00A0F674, 0x00A0F678, 0x00A0F67C).</summary>
	public const uint InputMaskGlobals = 0x00A0F674;

	/// <summary>The handler 0x00693498 queues with the actor record.</summary>
	public const uint PositionRecordHandler = 0x00685490;

	/// <summary>0x00693240: clears bit 0x02000000 of +0x30 and sets bit 1 of collider 0.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The collider call's eax.</returns>
	[Original(0x00693240)]
	public static uint ClearStateBit25AndSetCollider(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xFDFFFFFF);
		return host.SetColliderFlags(instance, 0, 1);
	}

	/// <summary>0x00693258: sends subcommand 0x7A for the actor id unless the actor is kind 2.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>); a null actor reads its id from +0x1C of page zero, as the original does.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>2 for a kind-2 actor, else the dispatch call's eax.</returns>
	[Original(0x00693258)]
	public static uint SendSubcommand7A(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return 2;
		ushort id = memory.ReadUInt16(instance + 0x1C);
		return host.DispatchSubcommand([0x7A, 0x01, (byte)id, (byte)(id >> 8)]);
	}

	/// <summary>0x00693288: subcommand 0x7A validates the record and sets status bit 0x800000 on the actor it names.</summary>
	/// <param name="packet">The received record (cdecl argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0 on a failed check, else the eax of <see cref="SetStatusBit23"/>.</returns>
	[Original(0x00693288)]
	public static uint HandleSubcommand7A(uint packet, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		uint actor = FindValidatedActor(packet, memory, host);
		return actor == 0 ? 0 : SetStatusBit23(actor, memory, host);
	}

	/// <summary>0x006932C8: sets bit 0x800000 of +0x33C and bit 0x08000000 of collider 0.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The collider call's eax.</returns>
	[Original(0x006932C8)]
	public static uint SetStatusBit23(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 0x800000);
		return host.SetColliderFlags(instance, 0, 0x8000000);
	}

	/// <summary>0x006932E8: subcommand 0x7B validates the record and clears status bit 0x800000 on the actor it names.</summary>
	/// <param name="packet">The received record (cdecl argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0 on a failed check, else the eax of <see cref="ClearStatusBit23"/>.</returns>
	[Original(0x006932E8)]
	public static uint HandleSubcommand7B(uint packet, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		uint actor = FindValidatedActor(packet, memory, host);
		return actor == 0 ? 0 : ClearStatusBit23(actor, memory, host);
	}

	/// <summary>0x00693328: clears bit 0x800000 of +0x33C and bit 0x08000000 of collider 0.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The collider call's eax.</returns>
	[Original(0x00693328)]
	public static uint ClearStatusBit23(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) & 0xFF7FFFFF);
		return host.ClearColliderFlags(instance, 0, 0x8000000);
	}

	/// <summary>
	/// 0x006933C0: subcommand 0x2F copies and validates the 12-byte record; unless the actor it names (+0x0A) has bit 0x800 of +0x30 set, mode (+4) 0 sets the hit points
	/// to the signed word at +8, mode 1 adds that word and mode 2 adds the actor's maximum (+0x2BC).
	/// </summary>
	/// <param name="packet">The received record (cdecl argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0 on a failed check, the actor when nothing changes, else the hit point call's eax.</returns>
	[Original(0x006933C0)]
	public static uint HandleHitPointSubcommand(uint packet, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		byte[] record = CopyRecord(packet, 12, memory);
		if (host.ValidateHitPointRecord(record) == 0)
			return 0;
		uint actor = host.GetActorById(BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(0x0A)));
		if (actor == 0 || (memory.ReadUInt32(actor + 0x30) & 0x800) != 0)
			return actor;
		uint mode = BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(4));
		uint amount = unchecked((uint)BinaryPrimitives.ReadInt16LittleEndian(record.AsSpan(8)));
		return mode switch
		{
			0 => host.SetHitPoints(actor, amount),
			1 => host.AddHitPoints(actor, amount),
			2 => host.AddHitPoints(actor, unchecked((uint)(short)memory.ReadUInt16(actor + 0x2BC))),
			_ => actor,
		};
	}

	/// <summary>
	/// 0x00693498: subcommand 0x24 copies and validates the 20-byte record, sets the named actor's position (+0x38..+0x40) and angle (+0x3FC, +0x60), updates its collider,
	/// sets bit 0x4000 of +0x33C, runs the slot-1 item hook, queues the actor record and refreshes the view of a local actor.
	/// </summary>
	/// <param name="packet">The received record (cdecl argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0 on a failed check, the view refresh's eax for a local actor, else the queue call's eax.</returns>
	[Original(0x00693498)]
	public static uint HandlePositionSubcommand(uint packet, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		byte[] record = CopyRecord(packet, 20, memory);
		if (host.ValidatePositionRecord(record) == 0)
			return 0;
		uint actor = host.GetActorById(BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(2)));
		if (actor == 0)
			return 0;
		uint angle = BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(4));
		memory.WriteUInt32(actor + 0x38, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(8)));
		memory.WriteUInt32(actor + 0x3C, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(12)));
		memory.WriteUInt32(actor + 0x40, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(16)));
		memory.WriteUInt32(actor + 0x3FC, angle);
		memory.WriteUInt32(actor + 0x60, angle);
		host.CopyPositionToCollider(actor);
		memory.WriteUInt32(actor + 0x33C, memory.ReadUInt32(actor + 0x33C) | 0x4000);
		CallSlotOneItemHook(actor, memory, host);
		uint result = host.QueueActorRecord(memory.ReadUInt16(actor + 0x1C), 2, PositionRecordHandler);
		if (unchecked((short)memory.ReadUInt16(actor + 0x32C)) != 1)
			return result;
		return host.RefreshLocalView(actor, 0);
	}

	/// <summary>0x0069357C: calls virtual 0xA0 of the item in equipment slot 1 when there is one.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0 without an item, else the virtual call's eax.</returns>
	[Original(0x0069357C)]
	public static uint CallSlotOneItemHook(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		uint item = host.GetEquipSlotItem(instance + 0xDF8, 1);
		if (item == 0)
			return 0;
		return host.CallVirtual(item, memory.ReadUInt32(memory.ReadUInt32(item) + 0xA0), []);
	}

	/// <summary>
	/// 0x00693598: stores event record 0, stores the actor's area spawn record, sets bit 0x800 of +0x33C and +0x3C0 to 1, sends the area event to the actor and
	/// starts the area event (the global re-read after the send).
	/// </summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>; the stack argument of the ret 4 is never read).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The area event call's eax.</returns>
	[Original(0x00693598)]
	public static uint WarpToAreaStart(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		host.StoreEventRecord(EventTable, 0, host.GetEventRecord(0));
		host.SetSceneRefresh();
		ushort id = memory.ReadUInt16(instance + 0x1C);
		uint angle = host.AreaSpawnAngle(instance);
		uint position = host.AreaSpawnPosition(instance);
		host.StoreSpawnRecord(id, angle, position);
		uint eventId = memory.ReadUInt32(AreaEventGlobal);
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 0x800);
		memory.WriteUInt32(instance + 0x3C0, 1);
		host.SendPlayerEvent(instance, eventId);
		uint current = memory.ReadUInt32(AreaEventGlobal);
		uint record = host.CurrentAreaRecord();
		uint value = host.CurrentAreaValue();
		return host.StartAreaEvent(current, record, value);
	}

	/// <summary>0x00693620: applies the actor's growth-cap and two class records to the target.</summary>
	/// <param name="actor">The actor (first cdecl argument).</param>
	/// <param name="target">The target (second cdecl argument).</param>
	/// <param name="host">The callees.</param>
	/// <returns>0 for a null actor, else 1.</returns>
	[Original(0x00693620)]
	public static uint ApplyClassRecordsTo(uint actor, uint target, ICharacterStatusRelayHost host)
	{
		if (actor == 0)
			return 0;
		uint growth = host.GrowthCapRecord(actor);
		uint classRecord = host.ClassRecord(actor);
		uint extra = host.ClassExtraRecord(actor);
		host.ApplyClassRecords(target, actor, growth, classRecord, extra);
		return 1;
	}

	/// <summary>0x00693660: sets bit 0x400 of +0x33C and bits 0x0E of +0x350.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new +0x33C value.</returns>
	[Original(0x00693660)]
	public static uint SetRefreshFlagsWide(uint instance, INativeMemory memory) => SetRefreshFlags(instance, 0xE, memory);

	/// <summary>0x00693684: sets bit 0x400 of +0x33C and bit 0x02 of +0x350.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new +0x33C value.</returns>
	[Original(0x00693684)]
	public static uint SetRefreshFlagsNarrow(uint instance, INativeMemory memory) => SetRefreshFlags(instance, 2, memory);

	/// <summary>0x006936A8: the address of the actor's block at +0x428.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <returns><paramref name="instance"/> + 0x428.</returns>
	[Original(0x006936A8)]
	public static uint BlockAt428(uint instance) => instance + 0x428;

	/// <summary>0x006936B4: turns every newline of the zero-terminated UTF-16 name at +0x980 into a space.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The name address (+0x980).</returns>
	[Original(0x006936B4)]
	public static uint FlattenNameNewlines(uint instance, INativeMemory memory)
	{
		uint name = instance + 0x980;
		for (uint at = name; memory.ReadUInt16(at) != 0; at += 2)
		{
			if (memory.ReadUInt16(at) == 0x0A)
				memory.WriteUInt16(at, 0x20);
		}
		return name;
	}

	/// <summary>0x006936EC: clears the three input mask globals' bits in +0x630, sets bits 0x0F of +0x350 and bit 0x100 of +0x33C.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new +0x33C value.</returns>
	[Original(0x006936EC)]
	public static uint SuspendInputMasks(uint instance, INativeMemory memory)
	{
		uint masks = InputMasks(memory);
		memory.WriteUInt32(instance + 0x630, memory.ReadUInt32(instance + 0x630) & ~masks);
		memory.WriteUInt32(instance + 0x350, memory.ReadUInt32(instance + 0x350) | 0xF);
		uint flags = memory.ReadUInt32(instance + 0x33C) | 0x100;
		memory.WriteUInt32(instance + 0x33C, flags);
		return flags;
	}

	/// <summary>0x00693728: sets the three input mask globals' bits in +0x630, tells the player its talk was cleared and clears bit 0x100 of +0x33C.</summary>
	/// <param name="instance">The actor (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new +0x33C value.</returns>
	[Original(0x00693728)]
	public static uint ResumeInputMasks(uint instance, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		memory.WriteUInt32(instance + 0x630, memory.ReadUInt32(instance + 0x630) | InputMasks(memory));
		host.NotifyTalkCleared(instance);
		uint flags = memory.ReadUInt32(instance + 0x33C) & 0xFFFFFEFF;
		memory.WriteUInt32(instance + 0x33C, flags);
		return flags;
	}

	private static uint InputMasks(INativeMemory memory) =>
		memory.ReadUInt32(InputMaskGlobals) | memory.ReadUInt32(InputMaskGlobals + 8) | memory.ReadUInt32(InputMaskGlobals + 4);

	private static uint SetRefreshFlags(uint instance, uint dirty, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(instance + 0x33C) | 0x400;
		memory.WriteUInt32(instance + 0x33C, flags);
		memory.WriteUInt32(instance + 0x350, memory.ReadUInt32(instance + 0x350) | dirty);
		return flags;
	}

	private static byte[] CopyRecord(uint packet, int length, INativeMemory memory)
	{
		byte[] record = new byte[length];
		for (int offset = 0; offset < length; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(offset), memory.ReadUInt32(packet + (uint)offset));
		return record;
	}

	private static uint FindValidatedActor(uint packet, INativeMemory memory, ICharacterStatusRelayHost host)
	{
		byte[] record = CopyRecord(packet, 4, memory);
		if (host.ValidateTargetRecord(record) == 0)
			return 0;
		return host.GetActorById(BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(2)));
	}
}
