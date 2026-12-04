using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the field actor roster operations at <c>0x0069375C..0x00695254</c> (<see cref="FieldActorEntity"/>).</summary>
public interface IActorRosterOpsHost
{
	/// <summary>0x008003E0: broadcasts a subcommand record and dispatches it locally (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	uint DispatchRosterSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x007B62A0: probes the ground under <paramref name="point"/> for the actor and fills the 0x2C-byte <paramref name="result"/> record (stdcall, three arguments, ret 0xC, the actor also in <c>ecx</c>).</summary>
	uint ProbeRosterGround(uint instance, ReadOnlySpan<byte> point, Span<byte> result);

	/// <summary>0x0082F9E0: the dot product of the vector in <c>ecx</c> (here a record on the caller's stack) and the vector at <paramref name="other"/> (<c>edx</c>), returned in st0.</summary>
	float DotRosterVector(ReadOnlySpan<byte> vector, uint other);

	/// <summary>0x0069D1BC: the motion object's current word (thiscall); only the low word of eax is used.</summary>
	uint GetRosterMotionWord(uint instance);

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (source in <c>ecx</c>, zero for the current one).</summary>
	void PushRosterMatrix(uint matrix);

	/// <summary>0x0083B410: overwrites the matrix at <paramref name="destination"/> (<c>ecx</c>, zero for the stack head) with the 64 bytes at <paramref name="source"/> (<c>edx</c>).</summary>
	void LoadRosterMatrix(uint destination, uint source);

	/// <summary>0x004D455C: the address of the global inverse view matrix (cdecl).</summary>
	uint GetRosterInverseViewMatrix();

	/// <summary>0x0083A668: multiplies the matrix stack head by a matrix (cdecl, two arguments).</summary>
	void MultiplyRosterMatrix(uint first, uint matrix);

	/// <summary>0x00830AA0: transforms the point in <c>edx</c> (a record on the caller's stack) by the stack head into <paramref name="destination"/> (<c>ecx</c> zero, one argument, ret 4).</summary>
	void TransformRosterPoint(uint matrix, ReadOnlySpan<byte> point, uint destination);

	/// <summary>0x0082DA80: pops the matrix stack; returns what it leaves in eax.</summary>
	uint PopRosterMatrix();

	/// <summary>0x00685544: starts the locked motion of an actor (cdecl, one argument).</summary>
	uint StartRosterLockedMotion(uint actor);

	/// <summary>0x006855A4: ends the locked motion of an actor (cdecl, one argument).</summary>
	uint EndRosterLockedMotion(uint actor);

	/// <summary>0x0069B69C: the step that follows ending every locked motion (cdecl).</summary>
	uint FinishRosterLockedMotions();

	/// <summary>0x0068D5AC: the actor registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetRosterActorById(uint id);

	/// <summary>0x006877B0: a state test on an actor (thiscall).</summary>
	uint TestRosterActorState(uint actor);

	/// <summary>0x007A2B5C: handles one inventory record of an actor (thiscall with the record in <c>ecx</c>, three arguments, ret 0xC).</summary>
	void HandleRosterInventoryRecord(uint record, uint target, uint actor, uint inventoryTail);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	uint GetRosterAreaId();

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallRosterVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x006AC5CC: a level table lookup (cdecl, two arguments).</summary>
	uint LookupRosterLevelValue(uint kind, uint level);

	/// <summary>0x006AC5E4: the actor's level cap value (cdecl, one argument).</summary>
	uint GetRosterLevelCap(uint actor);

	/// <summary>0x006AA17C: refreshes a spawn record (thiscall).</summary>
	void RefreshRosterSpawnRecord(uint record);

	/// <summary>0x006AA0F8: saves an actor into its spawn record (thiscall, one argument, ret 4).</summary>
	void SaveRosterSpawnRecord(uint record, uint actor);

	/// <summary>0x005CABA4: allocates <paramref name="size"/> bytes; zero on failure (cdecl).</summary>
	uint AllocateRosterActor(int size);

	/// <summary>0x006862E8: the player entity constructor (thiscall, four arguments, ret 0x10).</summary>
	uint ConstructRosterActor(uint instance, uint parent, uint index, uint setup, uint baseData);

	/// <summary>0x006A92E8: resets the status block at 0x00A94290 (thiscall).</summary>
	void ResetRosterStatusBlock(uint block);

	/// <summary>0x00858736: the C runtime vector constructor (stdcall, five arguments, ret 0x14).</summary>
	void ConstructRosterVector(uint array, uint size, uint count, uint constructor, uint destructor);

	/// <summary>0x008586D6: the C runtime vector destructor (stdcall, four arguments, ret 0x10).</summary>
	uint DestroyRosterVector(uint array, uint size, uint count, uint destructor);

	/// <summary>0x0085909D: the C runtime <c>atexit</c> (cdecl, one argument).</summary>
	uint RegisterRosterExit(uint function);

	/// <summary>0x00689410: whether the actor has flag 0x100 set in its dword at +0x33C (thiscall).</summary>
	uint IsRosterActorFlagged(uint actor);

	/// <summary>0x007917B8: the current keyboard layout locale byte (cdecl); only al is used.</summary>
	uint GetRosterKeyboardLocale();

	/// <summary>0x007BE19C: a per-actor option test (cdecl, two arguments).</summary>
	uint TestRosterActorOption(uint id, uint option);

	/// <summary>0x006A7C58: whether the input block holds a key (thiscall, one argument, ret 4).</summary>
	uint TestRosterInputKey(uint block, uint key);

	/// <summary>0x00791B48: the active text window, zero when none (cdecl).</summary>
	uint GetRosterTextWindow();

	/// <summary>0x0078FCD4: a text window state test (thiscall, one argument, ret 4).</summary>
	uint TestRosterTextWindow(uint window, uint state);

	/// <summary>0x0068AA24: the actor's active action palette bank (thiscall).</summary>
	uint GetRosterPaletteBank(uint actor);

	/// <summary>0x006AB3F0: applies a palette bank to an actor (thiscall, one argument, ret 4).</summary>
	uint ApplyRosterPaletteBank(uint bank, uint actor);

	/// <summary>0x008581C5: the C runtime operator new (cdecl, one argument); zero on failure.</summary>
	uint AllocateRosterBuffer(uint size);

	/// <summary>0x007C1160: whether a button of the mask is pressed on a controller record (thiscall, one argument, ret 4).</summary>
	uint TestRosterControllerButton(uint controller, uint mask);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetRosterBuildMode();

	/// <summary>0x0078B1C4: the multiplayer session kind (cdecl).</summary>
	uint GetRosterSessionKind();

	/// <summary>0x007A61A4: the current scene mode (cdecl).</summary>
	uint GetRosterSceneMode();
}

/// <summary>The roster operations of the field actor entity (vtable <c>0x00B39460</c>) at <c>0x0069375C..0x00695254</c>.</summary>
public static partial class FieldActorEntity
{
	/// <summary>The array of twelve 0x4F8-byte spawn records the roster rebuilds actors from.</summary>
	public const uint RosterSpawnRecords = 0x00A905A0;

	/// <summary>The size of one spawn record.</summary>
	public const uint RosterSpawnRecordSize = 0x4F8;

	/// <summary>The global id of the local actor.</summary>
	public const uint RosterLocalActorId = 0x00A9C4F4;

	/// <summary>The global fallback value and the pressed controller index.</summary>
	public const uint RosterFallbackValue = 0x00A94244;

	/// <summary>The four 0x50-byte controller records the button scan tests.</summary>
	public const uint RosterControllers = 0x00AAE75C;

	/// <summary>The input key used when the option test passes.</summary>
	public const uint RosterPrimaryKey = 0x00A0F684;

	/// <summary>The input key used when the option test fails.</summary>
	public const uint RosterSecondaryKey = 0x00A0F688;

	/// <summary>The twelve 20-byte records the initializer clears.</summary>
	public const uint RosterClearedRecords = 0x00A94140;

	/// <summary>The four tuning floats the initializer sets (62500, 1, 8, 1.5).</summary>
	public const uint RosterTuning = 0x00A94230;

	/// <summary>The lazily allocated 0xC000-byte buffer (the 0x6000-byte one is <see cref="SlotBase"/>) and the lazily built entry array.</summary>
	public const uint RosterBufferA = 0x00A94250, RosterEntryArray = 0x00A942B4;

	/// <summary>The spawn record element constructor and destructor.</summary>
	public const uint RosterRecordConstructor = 0x006855DC, RosterRecordDestructor = 0x00685724;

	/// <summary>The element constructor and destructor of the lazily built entry array.</summary>
	public const uint RosterEntryConstructor = 0x0067DF3C, RosterEntryDestructor = 0x0067DFA8;

	/// <summary>The exit routine the initializer registers.</summary>
	public const uint RosterExitRoutine = 0x00694EF4;

	private const float RosterStopEpsilon = 9.999999747378752e-06f;
	private const double RosterDamping = 0.5;
	private const float RosterSlideLimit = 0.0f;
	private const double RosterFastCooldownScale = 0.8;
	private const double RosterSlowCooldownScale = 0.55;

	private static uint RosterActorAt(int index, INativeMemory memory) =>
		index == 0xFFFF || index < 0 || index >= 12 ? 0 : memory.ReadUInt32(ActorTable + (uint)index * 4);

	private static uint RosterSubcommand(uint instance, ushort first, ushort second, uint third, uint fourth, uint fifth, IActorRosterOpsHost host, INativeMemory memory)
	{
		Span<byte> record = stackalloc byte[0x14];
		record[0] = 0x2C;
		record[1] = 5;
		BitConverter.TryWriteBytes(record[2..], memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record[4..], first);
		BitConverter.TryWriteBytes(record[6..], second);
		BitConverter.TryWriteBytes(record[8..], third);
		BitConverter.TryWriteBytes(record[12..], fourth);
		BitConverter.TryWriteBytes(record[16..], fifth);
		return host.DispatchRosterSubcommand(record);
	}

	/// <summary>0x0069375C: unless the actor's kind word (+0x32C) is 2, broadcasts subcommand 0x2C with the two argument words and the actor's x and z (thiscall, ret 8).</summary>
	/// <remarks>Returns 2 on the skip, otherwise the dispatch's eax; a null actor is not checked before its id is read, as in the original.</remarks>
	[Original(0x0069375C)]
	public static uint SendRosterPositionSubcommand(uint instance, uint first, uint second, INativeMemory memory, IActorRosterOpsHost host)
	{
		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return 2;
		return RosterSubcommand(instance, (ushort)first, (ushort)second, memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x40), 0, host, memory);
	}

	/// <summary>0x006937C8: unless the actor's kind word is 2, broadcasts subcommand 0x2C with two words, the x and z of the point and the squared radius (thiscall, ret 0x10).</summary>
	/// <remarks>Returns 2 on the skip, otherwise the dispatch's eax; a null actor is not checked before its id is read.</remarks>
	[Original(0x006937C8)]
	public static uint SendRosterRadiusSubcommand(uint instance, uint point, float radius, uint first, uint second, INativeMemory memory, IActorRosterOpsHost host)
	{
		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return 2;
		float squared = (float)((double)radius * radius);
		return RosterSubcommand(instance, (ushort)first, (ushort)second, memory.ReadUInt32(point), memory.ReadUInt32(point + 8), BitConverter.SingleToUInt32Bits(squared), host, memory);
	}

	/// <summary>0x00694198: probes the ground ahead of the actor's planar step and returns 1 when the step moves into the hit (the dot product with the velocity is below zero, or unordered).</summary>
	/// <remarks>Returns 0 when the probe misses or the hit carries flag 0x100.</remarks>
	[Original(0x00694198)]
	public static uint ProbeRosterSlideBlocked(uint instance, INativeMemory memory, IActorRosterOpsHost host)
	{
		float x = (float)((double)ReadRosterFloat(memory, instance + 0x38) + ReadRosterFloat(memory, instance + 0x30C));
		float z = (float)((double)ReadRosterFloat(memory, instance + 0x40) + ReadRosterFloat(memory, instance + 0x314));
		Span<byte> point = stackalloc byte[12];
		BitConverter.TryWriteBytes(point, x);
		BitConverter.TryWriteBytes(point[4..], 0u);
		BitConverter.TryWriteBytes(point[8..], z);
		Span<byte> result = stackalloc byte[0x2C];
		if (host.ProbeRosterGround(instance, point, result) == 0 || (BitConverter.ToUInt32(result[0x18..]) & 0x100) != 0)
			return 0;
		Span<byte> offset = stackalloc byte[12];
		BitConverter.TryWriteBytes(offset, (float)((double)x - BitConverter.ToSingle(result[0x1C..])));
		BitConverter.TryWriteBytes(offset[4..], 0u);
		BitConverter.TryWriteBytes(offset[8..], (float)((double)z - BitConverter.ToSingle(result[0x24..])));
		float dot = host.DotRosterVector(offset, instance + 0x30C);
		return dot >= RosterSlideLimit ? 0u : 1u;
	}

	/// <summary>0x00694230: halves the velocity x (+0x30C) and z (+0x314), or zeroes each one that lies strictly inside the stop epsilon.</summary>
	[Original(0x00694230)]
	public static void DampRosterVelocity(uint instance, INativeMemory memory)
	{
		DampRosterComponent(instance + 0x30C, memory);
		DampRosterComponent(instance + 0x314, memory);
	}

	private static void DampRosterComponent(uint address, INativeMemory memory)
	{
		float value = ReadRosterFloat(memory, address);
		if (value < RosterStopEpsilon && value > -RosterStopEpsilon)
			memory.WriteUInt32(address, 0);
		else
			memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits((float)(value * RosterDamping)));
	}

	/// <summary>0x006942A4: 1 when flag 4 of +0xB0 is set and the argument's low word equals the word at +0xBC, otherwise 0 (thiscall, ret 4).</summary>
	[Original(0x006942A4)]
	public static uint MatchesRosterTargetWord(uint instance, uint word, INativeMemory memory) =>
		(memory.ReadUInt32(instance + 0xB0) & 4) != 0 && (ushort)word == memory.ReadUInt16(instance + 0xBC) ? 1u : 0u;

	/// <summary>0x006942CC: enters the locked motion unconditionally: sets 0x10000 in +0x30, stores 0x10 at +0x6CA, the motion word at +0x6D0, zero at +0x6C8 and +0x60 at +0x6CC; returns 0.</summary>
	[Original(0x006942CC)]
	public static uint ForceRosterLockedMotion(uint instance, INativeMemory memory, IActorRosterOpsHost host)
	{
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x10000);
		memory.WriteUInt16(instance + 0x6CA, 0x10);
		uint motion = host.GetRosterMotionWord(instance);
		memory.WriteUInt16(instance + 0x6D0, (ushort)motion);
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt32(instance + 0x6CC, memory.ReadUInt32(instance + 0x60));
		return 0;
	}

	/// <summary>0x00694308: unless the locked-motion block global is set (then it returns it), clears flag 0x10000 of +0x30 and returns the new flags.</summary>
	[Original(0x00694308)]
	public static uint LeaveRosterLockedMotion(uint instance, INativeMemory memory)
	{
		uint block = memory.ReadUInt32(LockedMotionBlock);
		if (block != 0)
			return block;
		uint flags = memory.ReadUInt32(instance + 0x30) & 0xFFFEFFFF;
		memory.WriteUInt32(instance + 0x30, flags);
		return flags;
	}

	/// <summary>0x00694320 (vtable slot 67): transforms the origin by the actor's bone matrix <paramref name="index"/> (64-byte matrices at +0xE0) and the inverse view into <paramref name="destination"/> (thiscall, ret 8).</summary>
	/// <remarks>Returns what the matrix pop leaves in eax.</remarks>
	[Original(0x00694320)]
	public static uint TransformRosterBoneOrigin(uint instance, uint index, uint destination, INativeMemory memory, IActorRosterOpsHost host)
	{
		Span<byte> origin = stackalloc byte[12];
		origin.Clear();
		host.PushRosterMatrix(0);
		host.LoadRosterMatrix(0, unchecked(index * 64 + memory.ReadUInt32(instance + 0xE0)));
		host.MultiplyRosterMatrix(0, host.GetRosterInverseViewMatrix());
		host.TransformRosterPoint(0, origin, destination);
		return host.PopRosterMatrix();
	}

	/// <summary>0x00694390: moves the state word +0x32E to +0x332, stores the new state, the optional motion word (+0xB8, skipped for -1), sets flag 0x10 of +0x33C and the state bit in +0x328; returns the actor (thiscall, ret 8).</summary>
	[Original(0x00694390)]
	public static uint SetRosterActorState(uint instance, uint state, uint motion, INativeMemory memory)
	{
		ushort previous = memory.ReadUInt16(instance + 0x32E);
		memory.WriteUInt16(instance + 0x332, previous);
		memory.WriteUInt16(instance + 0x32E, (ushort)state);
		if ((ushort)motion != 0xFFFF)
			memory.WriteUInt16(instance + 0xB8, (ushort)motion);
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 0x10);
		memory.WriteUInt32(instance + 0x328, 1u << (int)(state & 31));
		return instance;
	}

	/// <summary>0x006943E0: unless +0x328 holds any of 0x1E000, enters the locked motion with the argument word at +0x6D0 and returns 1; otherwise 0 (thiscall, ret 4).</summary>
	[Original(0x006943E0)]
	public static uint StartRosterLockedMotionWith(uint instance, uint word, INativeMemory memory)
	{
		if ((memory.ReadUInt32(instance + 0x328) & 0x1E000) != 0)
			return 0;
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x10000);
		memory.WriteUInt16(instance + 0x6CA, 0x10);
		memory.WriteUInt16(instance + 0x6D0, (ushort)word);
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt32(instance + 0x6CC, memory.ReadUInt32(instance + 0x60));
		return 1;
	}

	/// <summary>0x00694430: unless +0x328 holds any of 0x1E000 or the argument word equals the state word +0x32E, enters the locked motion with the argument at +0x6CA and +0xB8 at +0x6D0 and returns 1 (thiscall, ret 8; the second argument is not read).</summary>
	[Original(0x00694430)]
	public static uint StartRosterLockedMotionFor(uint instance, uint state, INativeMemory memory)
	{
		if ((memory.ReadUInt32(instance + 0x328) & 0x1E000) != 0 || (ushort)state == memory.ReadUInt16(instance + 0x32E))
			return 0;
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x10000);
		memory.WriteUInt16(instance + 0x6CA, (ushort)state);
		memory.WriteUInt16(instance + 0x6D0, memory.ReadUInt16(instance + 0xB8));
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt32(instance + 0x6CC, memory.ReadUInt32(instance + 0x60));
		return 1;
	}

	/// <summary>0x0069448C: starts the locked motion of every registered actor of kind 1; returns the last start's eax, or 0 (cdecl).</summary>
	[Original(0x0069448C)]
	public static uint StartRosterLockedMotions(INativeMemory memory, IActorRosterOpsHost host)
	{
		uint result = 0;
		for (uint slot = 0; slot < 12; slot++)
		{
			uint actor = memory.ReadUInt32(ActorTable + slot * 4);
			if (actor != 0 && unchecked((short)memory.ReadUInt16(actor + 0x32C)) == 1)
				result = host.StartRosterLockedMotion(actor);
		}

		return result;
	}

	/// <summary>0x006944B8: ends the locked motion of every registered actor of kind 1, then runs 0x0069B69C and returns its eax (cdecl).</summary>
	[Original(0x006944B8)]
	public static uint EndRosterLockedMotions(INativeMemory memory, IActorRosterOpsHost host)
	{
		for (uint slot = 0; slot < 12; slot++)
		{
			uint actor = memory.ReadUInt32(ActorTable + slot * 4);
			if (actor != 0 && unchecked((short)memory.ReadUInt16(actor + 0x32C)) == 1)
				host.EndRosterLockedMotion(actor);
		}

		return host.FinishRosterLockedMotions();
	}

	/// <summary>0x006944EC: the actor registered under the id word when it passes the 0x006877B0 state test, otherwise 0 (cdecl).</summary>
	[Original(0x006944EC)]
	public static uint FindRosterReadyActor(uint id, IActorRosterOpsHost host)
	{
		uint actor = host.GetRosterActorById(id & 0xFFFF);
		return actor != 0 && host.TestRosterActorState(actor) != 0 ? actor : 0;
	}

	/// <summary>0x00694514: enters the locked motion of the actors in slots 0..3 (as 0x006942CC does); returns the last motion word's eax, or 0 (cdecl).</summary>
	[Original(0x00694514)]
	public static uint ForceRosterLockedMotions(INativeMemory memory, IActorRosterOpsHost host)
	{
		uint result = 0;
		for (int slot = 0; slot < 4; slot++)
		{
			uint actor = RosterActorAt(slot, memory);
			if (actor == 0)
				continue;
			memory.WriteUInt32(actor + 0x30, memory.ReadUInt32(actor + 0x30) | 0x10000);
			memory.WriteUInt16(actor + 0x6CA, 0x10);
			result = host.GetRosterMotionWord(actor);
			memory.WriteUInt16(actor + 0x6D0, (ushort)result);
			memory.WriteUInt16(actor + 0x6C8, 0);
			memory.WriteUInt32(actor + 0x6CC, memory.ReadUInt32(actor + 0x60));
		}

		return result;
	}

	/// <summary>0x00694580: clears flag 0x10000 of +0x30 on the actors in slots 0..3 while the locked-motion block global is zero (cdecl; the callers ignore eax).</summary>
	[Original(0x00694580)]
	public static void LeaveRosterLockedMotions(INativeMemory memory)
	{
		for (uint slot = 0; slot < 4; slot++)
		{
			uint actor = memory.ReadUInt32(ActorTable + slot * 4);
			if (actor != 0 && memory.ReadUInt32(LockedMotionBlock) == 0)
				memory.WriteUInt32(actor + 0x30, memory.ReadUInt32(actor + 0x30) & 0xFFFEFFFF);
		}
	}

	/// <summary>0x006945FC: for the actor under the id word (below 0x1000), hands each of the 14 0x124-byte inventory records (from +0x84 of its block at +0x45C) whose bit 0 of +2 is clear to 0x007A2B5C (cdecl; the callers ignore eax).</summary>
	[Original(0x006945FC)]
	public static void HandleRosterInventory(uint target, uint id, INativeMemory memory, IActorRosterOpsHost host)
	{
		uint word = id & 0xFFFF;
		if (target == 0 || word == 0xFFFF || word >= 0x1000)
			return;
		uint actor = host.GetRosterActorById(word);
		if (actor == 0)
			return;
		uint block = memory.ReadUInt32(actor + 0x45C);
		if (block == 0)
			return;
		for (uint index = 0; index < 14; index++)
		{
			if (index != 0)
				block = memory.ReadUInt32(actor + 0x45C);
			uint record = unchecked(block + index * 0x124 + 0x84);
			if ((memory.ReadUInt16(record + 2) & 1) == 0)
				host.HandleRosterInventoryRecord(record, target, actor, unchecked(block + 0x10A0));
		}
	}

	/// <summary>0x00694754: the word at +0x108C of the inventory block (+0x45C) of the actor under the id word, or 0xFFFF (cdecl).</summary>
	[Original(0x00694754)]
	public static uint GetRosterInventoryWord(uint id, INativeMemory memory, IActorRosterOpsHost host)
	{
		uint actor = host.GetRosterActorById(id & 0xFFFF);
		if (actor == 0)
			return 0xFFFF;
		uint block = memory.ReadUInt32(actor + 0x45C);
		return block == 0 ? 0xFFFFu : memory.ReadUInt16(block + 0x108C);
	}

	/// <summary>0x00694780: the dword at +0x3DC (thiscall).</summary>
	[Original(0x00694780)]
	public static uint GetRosterValue3DC(uint instance, INativeMemory memory) => memory.ReadUInt32(instance + 0x3DC);

	/// <summary>0x00694788: the dword at +0x3E4 when it is 0..2, otherwise 0 (thiscall).</summary>
	[Original(0x00694788)]
	public static uint GetRosterStance(uint instance, INativeMemory memory)
	{
		int stance = unchecked((int)memory.ReadUInt32(instance + 0x3E4));
		return stance < 0 || stance >= 3 ? 0 : (uint)stance;
	}

	/// <summary>0x0069479C: forwards to 0x00807AC0 and returns its eax.</summary>
	[Original(0x0069479C)]
	public static uint GetRosterAreaIdThunk(IActorRosterOpsHost host) => host.GetRosterAreaId();

	/// <summary>0x006947A4: 0 when the level (vtable +0x38) is 199 or more, otherwise 0x006AC5CC of the class byte (+0x961) and the level plus one (thiscall).</summary>
	[Original(0x006947A4)]
	public static uint LookupRosterNextLevelValue(uint instance, INativeMemory memory, IActorRosterOpsHost host)
	{
		if (unchecked((int)CallRosterLevel(instance, memory, host)) >= 0xC7)
			return 0;
		uint kind = unchecked((uint)(sbyte)memory.ReadByte(instance + 0x961));
		uint level = CallRosterLevel(instance, memory, host);
		return host.LookupRosterLevelValue(kind, unchecked(level + 1));
	}

	private static uint CallRosterLevel(uint instance, INativeMemory memory, IActorRosterOpsHost host) =>
		host.CallRosterVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x38), []);

	/// <summary>0x006947DC (vtable slot 12): adds the argument to +0x1C of the record at +0x2B4, clamped to 0..level cap; returns 1 (thiscall, ret 4).</summary>
	[Original(0x006947DC)]
	public static uint AddRosterRecordValue(uint instance, uint amount, INativeMemory memory, IActorRosterOpsHost host)
	{
		uint current = memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x1C);
		int cap = unchecked((int)host.GetRosterLevelCap(instance));
		int sum = unchecked((int)(current + amount));
		uint record = memory.ReadUInt32(instance + 0x2B4);
		int value = cap < sum ? cap : sum;
		if (value < 0)
			value = 0;
		memory.WriteUInt32(record + 0x1C, unchecked((uint)value));
		return 1;
	}

	/// <summary>0x00694818: advances the counter at +0x37C and wraps it to 0 when it reaches the cooldown; returns 1 on the wrap, otherwise 0 (thiscall).</summary>
	[Original(0x00694818)]
	public static uint AdvanceRosterCooldown(uint instance, INativeMemory memory, IActorRosterOpsHost host)
	{
		int next = unchecked((int)memory.ReadUInt32(instance + 0x37C) + 1);
		uint wrapped = 0;
		if (next >= unchecked((int)GetRosterCooldown(instance, memory, host)))
		{
			next = 0;
			wrapped = 1;
		}

		memory.WriteUInt32(instance + 0x37C, unchecked((uint)next));
		return wrapped;
	}

	/// <summary>0x00694848: the cooldown from the level (vtable +0x38, at most 99): 90 minus the level times 0.8 with flag 8 of +0x964, otherwise 60 minus the level times 0.55 (truncated; thiscall).</summary>
	[Original(0x00694848)]
	public static uint GetRosterCooldown(uint instance, INativeMemory memory, IActorRosterOpsHost host)
	{
		int level = unchecked((int)CallRosterLevel(instance, memory, host));
		if (level > 0x63)
			level = 0x63;
		if ((memory.ReadUInt32(instance + 0x964) & 8) != 0)
			return unchecked((uint)(0x5A - (int)(level * RosterFastCooldownScale)));
		return unchecked((uint)(0x3C - (int)(level * RosterSlowCooldownScale)));
	}

	/// <summary>0x00694C24: sets bit <paramref name="bit"/> (mod 32) in +0x350 and returns the bit mask (thiscall, ret 4).</summary>
	[Original(0x00694C24)]
	public static uint SetRosterMaskBit(uint instance, uint bit, INativeMemory memory)
	{
		uint mask = 1u << (int)(bit & 31);
		memory.WriteUInt32(instance + 0x350, memory.ReadUInt32(instance + 0x350) | mask);
		return mask;
	}

	/// <summary>0x00694C3C: 1 when bit <paramref name="bit"/> (mod 32) of +0x350 is clear, otherwise 0 (thiscall, ret 4).</summary>
	[Original(0x00694C3C)]
	public static uint IsRosterMaskBitClear(uint instance, uint bit, INativeMemory memory) =>
		(memory.ReadUInt32(instance + 0x350) & (1u << (int)(bit & 31))) == 0 ? 1u : 0u;

	/// <summary>0x00694C60: the address of the record at +0x41C (thiscall).</summary>
	[Original(0x00694C60)]
	public static uint GetRosterRecord41C(uint instance) => instance + 0x41C;

	/// <summary>0x00694C6C: the dword at +0x3DC of the local actor (id global 0x00A9C4F4), or the fallback global 0x00A94244 when there is none (cdecl).</summary>
	[Original(0x00694C6C)]
	public static uint GetRosterLocalValue3DC(INativeMemory memory, IActorRosterOpsHost host)
	{
		uint actor = host.GetRosterActorById(memory.ReadUInt32(RosterLocalActorId));
		return actor != 0 ? memory.ReadUInt32(actor + 0x3DC) : memory.ReadUInt32(RosterFallbackValue);
	}

	/// <summary>0x00694C8C: 1 when the build mode is 1, otherwise 0 (cdecl).</summary>
	[Original(0x00694C8C)]
	public static uint IsRosterBuildModeOne(IActorRosterOpsHost host) => host.GetRosterBuildMode() == 1 ? 1u : 0u;

	/// <summary>0x00694CA0: 1 when the session kind is 1, otherwise 0 (cdecl).</summary>
	[Original(0x00694CA0)]
	public static uint IsRosterSessionKindOne(IActorRosterOpsHost host) => host.GetRosterSessionKind() == 1 ? 1u : 0u;

	/// <summary>0x00694CB4: 1 when the session kind is 2, otherwise 0 (cdecl).</summary>
	[Original(0x00694CB4)]
	public static uint IsRosterSessionKindTwo(IActorRosterOpsHost host) => host.GetRosterSessionKind() == 2 ? 1u : 0u;

	/// <summary>0x00694CC8: 1 when the scene mode is 11, otherwise 0 (cdecl).</summary>
	[Original(0x00694CC8)]
	public static uint IsRosterSceneModeEleven(IActorRosterOpsHost host) => host.GetRosterSceneMode() == 0xB ? 1u : 0u;

	/// <summary>0x00694CDC: refreshes each spawn record, saves each registered actor of kind 1 into its record and deletes every registered actor (vtable slot 0, flags 1; cdecl, the caller ignores eax).</summary>
	[Original(0x00694CDC)]
	public static void SaveAndDeleteRosterActors(INativeMemory memory, IActorRosterOpsHost host)
	{
		uint record = RosterSpawnRecords;
		for (int slot = 0; slot < 12; slot++)
		{
			host.RefreshRosterSpawnRecord(record);
			uint actor = RosterActorAt(slot, memory);
			if (actor != 0)
			{
				if (unchecked((short)memory.ReadUInt16(actor + 0x32C)) == 1)
					host.SaveRosterSpawnRecord(record, actor);
				host.CallRosterVirtual(actor, memory.ReadUInt32(memory.ReadUInt32(actor)), [1]);
			}

			record += RosterSpawnRecordSize;
		}
	}

	/// <summary>0x00694D44: rebuilds an actor for each spawn record with bit 0 of +0x4E8 set: allocates 0xEC0 bytes, constructs it and copies the record's +4, +8 and +0x4EC..+0x4F4 into +0xEB0, +0xEB4 and +0x41C..+0x424 (cdecl, the caller ignores eax).</summary>
	/// <remarks>A failed allocation still copies the fields to the null actor (addresses 0xEB0.., 0x41C..), as in the original.</remarks>
	[Original(0x00694D44)]
	public static void RebuildRosterActors(INativeMemory memory, IActorRosterOpsHost host)
	{
		uint record = RosterSpawnRecords;
		for (uint slot = 0; slot < 12; slot++)
		{
			if ((memory.ReadUInt32(record + 0x4E8) & 1) != 0)
			{
				uint actor = host.AllocateRosterActor(0xEC0);
				if (actor != 0)
					host.ConstructRosterActor(actor, memory.ReadUInt32(FactoryParentGlobal), slot & 0xFFFF, memory.ReadUInt32(record), record + 0xC);
				memory.WriteUInt32(actor + 0xEB0, memory.ReadUInt32(record + 4));
				memory.WriteUInt32(actor + 0xEB4, memory.ReadUInt32(record + 8));
				memory.WriteUInt32(actor + 0x41C, memory.ReadUInt32(record + 0x4EC));
				memory.WriteUInt32(actor + 0x420, memory.ReadUInt32(record + 0x4F0));
				memory.WriteUInt32(actor + 0x424, memory.ReadUInt32(record + 0x4F4));
			}

			record += RosterSpawnRecordSize;
		}
	}

	/// <summary>0x00694E6C: the static initializer of the roster globals: sets the tuning floats, clears the twelve 20-byte records, resets the status block, constructs the spawn records and registers their destructor routine; returns the <c>atexit</c> eax.</summary>
	[Original(0x00694E6C)]
	public static uint InitializeRosterGlobals(INativeMemory memory, IActorRosterOpsHost host)
	{
		memory.WriteUInt32(RosterTuning, 0x47742400);
		memory.WriteUInt32(RosterTuning + 4, 0x3F800000);
		memory.WriteUInt32(RosterTuning + 8, 0x41000000);
		memory.WriteUInt32(RosterTuning + 12, 0x3FC00000);
		for (uint offset = 0; offset < 12 * 0x14; offset += 4)
			memory.WriteUInt32(RosterClearedRecords + offset, 0);
		host.ResetRosterStatusBlock(StatusBlock);
		host.ConstructRosterVector(RosterSpawnRecords, RosterSpawnRecordSize, 12, RosterRecordConstructor, RosterRecordDestructor);
		return host.RegisterRosterExit(RosterExitRoutine);
	}

	/// <summary>0x00694EF4: the exit routine that destroys the twelve spawn records; returns the vector destructor's eax.</summary>
	[Original(0x00694EF4)]
	public static uint DestroyRosterSpawnRecords(IActorRosterOpsHost host) =>
		host.DestroyRosterVector(RosterSpawnRecords, RosterSpawnRecordSize, 12, RosterRecordDestructor);

	/// <summary>0x00694F0C: updates the input-held flag +0x538 (mirrored into +0x5AC when bit 1 of +0x524 is set) from the actor flag test, the key test and the text window, then applies the palette bank (thiscall).</summary>
	/// <remarks>Returns the mirror bit test on the flagged path, the sign-extended kind word when it is not 1, 0 when the locale byte is zero, otherwise the palette eax.</remarks>
	[Original(0x00694F0C)]
	public static uint UpdateRosterInputHeld(uint instance, INativeMemory memory, IActorRosterOpsHost host)
	{
		if (host.IsRosterActorFlagged(instance) != 0)
		{
			memory.WriteUInt32(instance + 0x538, 0);
			if ((memory.ReadUInt32(instance + 0x524) & 2) == 0)
				return 0;
			memory.WriteUInt32(instance + 0x5AC, 0);
			return 1;
		}

		int kind = unchecked((short)memory.ReadUInt16(instance + 0x32C));
		if (kind != 1)
			return unchecked((uint)kind);
		if ((byte)host.GetRosterKeyboardLocale() == 0)
			return 0;
		uint key = host.TestRosterActorOption(memory.ReadUInt16(instance + 0x1C), 2) != 0
			? memory.ReadUInt32(RosterPrimaryKey)
			: memory.ReadUInt32(RosterSecondaryKey);
		uint held = 0;
		if (host.TestRosterInputKey(instance + 0x628, key) != 0)
			held = 1;
		else if (host.GetRosterTextWindow() != 0 && host.TestRosterTextWindow(host.GetRosterTextWindow(), 0x12) != 0)
			held = 1;
		memory.WriteUInt32(instance + 0x538, held);
		if ((memory.ReadUInt32(instance + 0x524) & 2) != 0)
			memory.WriteUInt32(instance + 0x5AC, held);
		return ApplyRosterPaletteBank(instance, host);
	}

	/// <summary>0x00695044: applies the actor's active palette bank to the actor and returns its eax (thiscall).</summary>
	[Original(0x00695044)]
	public static uint ApplyRosterPaletteBank(uint instance, IActorRosterOpsHost host) =>
		host.ApplyRosterPaletteBank(host.GetRosterPaletteBank(instance), instance);

	/// <summary>0x00695058: sets the stance +0x3E4 from the flags +0x964: 0 with 0x20, else 1 with 0x40, else 2 (thiscall; the caller ignores eax).</summary>
	[Original(0x00695058)]
	public static void SetRosterStanceFromFlags(uint instance, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(instance + 0x964);
		memory.WriteUInt32(instance + 0x3E4, (flags & 0x20) != 0 ? 0u : (flags & 0x40) != 0 ? 1u : 2u);
	}

	/// <summary>0x00695088: sets the grade +0x3E8 from the flags +0x964: 2 with 0x10, else 1 with 8, else 0 (thiscall; the caller ignores eax).</summary>
	[Original(0x00695088)]
	public static void SetRosterGradeFromFlags(uint instance, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(instance + 0x964);
		memory.WriteUInt32(instance + 0x3E8, (flags & 0x10) != 0 ? 2u : (flags & 8) != 0 ? 1u : 0u);
	}

	/// <summary>0x006950B8: allocates the 0xC000- and 0x6000-byte roster buffers and the four-entry array (0x18-byte entries) when their globals are zero (cdecl; the callers ignore eax).</summary>
	[Original(0x006950B8)]
	public static void AllocateRosterBuffers(INativeMemory memory, IActorRosterOpsHost host)
	{
		if (memory.ReadUInt32(RosterBufferA) == 0)
			memory.WriteUInt32(RosterBufferA, host.AllocateRosterBuffer(0xC000));
		if (memory.ReadUInt32(SlotBase) == 0)
			memory.WriteUInt32(SlotBase, host.AllocateRosterBuffer(0x6000));
		if (memory.ReadUInt32(RosterEntryArray) != 0)
			return;
		uint array = host.AllocateRosterBuffer(0x60);
		if (array != 0)
			host.ConstructRosterVector(array, 0x18, 4, RosterEntryConstructor, RosterEntryDestructor);
		memory.WriteUInt32(RosterEntryArray, array);
	}

	/// <summary>0x00695188: hands the argument word to slot 0xC of the motion object at +0x38C when there is one (thiscall, ret 4; the caller ignores eax).</summary>
	[Original(0x00695188)]
	public static void SetRosterMotionWord(uint instance, uint word, INativeMemory memory, IActorRosterOpsHost host)
	{
		uint motion = memory.ReadUInt32(instance + 0x38C);
		if (motion != 0)
			host.CallRosterVirtual(motion, memory.ReadUInt32(memory.ReadUInt32(motion) + 0xC), [word & 0xFFFF]);
	}

	/// <summary>0x006951A0: stores the draw mode +0x2E8 from the flags +0x964 (4 with 0x10, else 1, plus 0x20 with 0x40) and returns it (thiscall).</summary>
	[Original(0x006951A0)]
	public static uint SetRosterDrawMode(uint instance, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(instance + 0x964);
		uint mode = (flags & 0x10) != 0 ? 4u : 1u;
		if ((flags & 0x40) != 0)
			mode |= 0x20;
		memory.WriteUInt32(instance + 0x2E8, mode);
		return mode;
	}

	/// <summary>0x00695214: stores and returns the index of the first of the four controllers with a button of the mask pressed, or 0 (cdecl).</summary>
	[Original(0x00695214)]
	public static uint FindRosterPressedController(uint mask, INativeMemory memory, IActorRosterOpsHost host)
	{
		for (uint index = 0; index < 4; index++)
		{
			if (host.TestRosterControllerButton(RosterControllers + index * 0x50, mask) != 0)
			{
				memory.WriteUInt32(RosterFallbackValue, index);
				return index;
			}
		}

		memory.WriteUInt32(RosterFallbackValue, 0);
		return 0;
	}

	private static float ReadRosterFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
