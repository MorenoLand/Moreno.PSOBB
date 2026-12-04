using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the field actor entity (<see cref="FieldActorEntity"/>).</summary>
public interface IFieldActorEntityHost : INativeObjectHost
{
	/// <summary>0x008003E0: broadcasts a subcommand record and dispatches it locally (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	void DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x00800518: sends a subcommand record, or dispatches it locally in the lobby (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	void SendSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x0069D1BC: asks the motion object at +0x38C for its current word through one of two vtable slots (thiscall); only the low word of eax is used.</summary>
	uint GetMotionWord(uint instance);

	/// <summary>0x0068D5AC: the actor registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetActorById(uint id);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4D98: inserts the entity into the sorted entity list and counts it by id range (cdecl, one argument); returns its id word in eax.</summary>
	uint RegisterEntityId(uint instance);

	/// <summary>0x00687D30: applies an actor state (thiscall, one argument, ret 4).</summary>
	void ApplyActorState(uint instance, uint state);

	/// <summary>0x006A4994: constructs the 0x1CC-byte subsystem block for an actor (thiscall, one argument, ret 4).</summary>
	void ConstructSubsystem(uint block, uint actor);

	/// <summary>0x006A3D24: constructs the 0x20-byte subsystem member for a subsystem (thiscall, one argument, ret 4).</summary>
	void ConstructSubsystemMember(uint member, uint subsystem);

	/// <summary>0x00770748: the entity base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x00858736: the C runtime vector constructor (stdcall, five arguments, ret 0x14).</summary>
	void ConstructVector(uint array, uint size, uint count, uint constructor, uint destructor);

	/// <summary>0x006A8CAC: constructs the member at +0x358 (thiscall).</summary>
	void ConstructMemberAt358(uint member);

	/// <summary>0x006A6E50: constructs the member at +0x380 (thiscall).</summary>
	void ConstructMemberAt380(uint member);

	/// <summary>0x006A3754: constructs the member at +0x390 (thiscall).</summary>
	void ConstructMemberAt390(uint member);

	/// <summary>0x006ACC9C: constructs the member at +0x460 (thiscall).</summary>
	void ConstructMemberAt460(uint member);

	/// <summary>0x006A7D34: constructs the member at +0x4E4 (thiscall).</summary>
	void ConstructMemberAt4E4(uint member);

	/// <summary>0x006A7BBC: constructs the member at +0x628 (thiscall).</summary>
	void ConstructMemberAt628(uint member);

	/// <summary>0x006989E0: constructs the member at +0x6B8 (thiscall).</summary>
	void ConstructMemberAt6B8(uint member);

	/// <summary>0x006982EC: constructs the member at +0x6E0 (thiscall).</summary>
	void ConstructMemberAt6E0(uint member);

	/// <summary>0x007C11C0: constructs the member at +0x724 (thiscall).</summary>
	void ConstructMemberAt724(uint member);

	/// <summary>0x00697F48: constructs the member at +0x784 (thiscall).</summary>
	void ConstructMemberAt784(uint member);

	/// <summary>0x006A90E4: constructs the member at +0x82C (thiscall).</summary>
	void ConstructMemberAt82C(uint member);

	/// <summary>0x006989D0: constructs the member at +0x89C (thiscall).</summary>
	void ConstructMemberAt89C(uint member);

	/// <summary>0x006A2E30: constructs the member at +0x8D0 (thiscall).</summary>
	void ConstructMemberAt8D0(uint member);

	/// <summary>0x006A2EBC: constructs the member at +0x8A4 (thiscall).</summary>
	void ConstructMemberAt8A4(uint member);

	/// <summary>0x00696454: initializes the actor's runtime state once the vtable and flags are set (thiscall).</summary>
	void InitializeActorState(uint instance);

	/// <summary>0x00695F28: fills the actor's hit record at +0x758 from its kind and registers it (thiscall).</summary>
	void InitializeHitRecord(uint instance);

	/// <summary>0x00696370: applies the spawn record's header to the actor (thiscall, one argument, ret 4).</summary>
	void ApplySpawnHeader(uint instance, uint spawn);

	/// <summary>0x006960E4: applies the spawn record's appearance block (spawn+0xA8) to the actor (thiscall, one argument, ret 4).</summary>
	void ApplySpawnAppearance(uint instance, uint appearance);

	/// <summary>0x006A92E8: resets the status block at 0x00A94290 (thiscall).</summary>
	void ResetStatusBlock(uint block);

	/// <summary>0x007A3C6C: deletes the shared archive object and clears its counters (cdecl).</summary>
	void ReleaseSharedArchive();

	/// <summary>0x006A7B20: frees the shared name buffer (cdecl).</summary>
	void ReleaseNameBuffer();

	/// <summary>0x006970A0: releases the shared texture holder (cdecl).</summary>
	void ReleaseTextureHolder();

	/// <summary>0x006850E8: the deleting destructor of the object (thiscall, one argument, ret 4).</summary>
	void DeleteObject(uint instance, uint flags);

	/// <summary>0x00857E98: the C runtime <c>free</c> (cdecl, one argument).</summary>
	void FreeMemory(uint block);

	/// <summary>0x0061CDB0: the one-byte <c>ret</c> nullsub the factory calls with its last argument (cdecl).</summary>
	void Nullsub(uint argument);

	/// <summary>0x006862E8: the derived actor constructor (thiscall, four arguments, ret 0x10).</summary>
	void ConstructDerivedActor(uint instance, uint parent, uint first, uint second, uint third);
}

/// <summary>
/// The field actor entity, vtable <c>0x00B39460</c> (0xEC0 bytes): its constructor, its slot in the actor table, its
/// subsystem blocks, the locked-motion flag and the subcommands it sends.
/// </summary>
public static partial class FieldActorEntity
{
	/// <summary>The vtable the base constructor stores.</summary>
	public const uint Vtable = 0x00B39460;

	/// <summary>The vtable stored at +0x34C.</summary>
	public const uint MemberVtable = 0x00B39440;

	/// <summary>The vtable stored at +0x71C.</summary>
	public const uint SecondMemberVtable = 0x00B39454;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xEC0;

	/// <summary>The table of the registered actors, indexed by id.</summary>
	public const uint ActorTable = 0x00A94254;

	/// <summary>The global holding the base address the per-id slot is added to.</summary>
	public const uint SlotBase = 0x00A9424C;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009CB9A8;

	/// <summary>The global that blocks leaving the locked motion when it is not zero.</summary>
	public const uint LockedMotionBlock = 0x00AAB1F4;

	/// <summary>The global holding the parent the factory hands the constructor.</summary>
	public const uint FactoryParentGlobal = 0x00ACA374;

	/// <summary>The status block <see cref="ResetGlobals"/> resets.</summary>
	public const uint StatusBlock = 0x00A94290;

	private const uint MemberConstructor = 0x004DA288;
	private const uint MemberDestructor = 0x0061CDB0;

	/// <summary>
	/// 0x00685514: unless the record's kind word (+0x32C) is 2, broadcasts subcommand 0x2D carrying the record's id word (+0x1C).
	/// A null record is not checked before the id is read, so the read goes through memory like in the original.
	/// </summary>
	/// <param name="instance">The entity record (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685514)]
	public static void SendActivation(uint instance, INativeMemory memory, IFieldActorEntityHost host)
	{
		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return;
		ushort id = memory.ReadUInt16(instance + 0x1C);
		host.DispatchSubcommand([0x2D, 0x01, (byte)id, (byte)(id >> 8)]);
	}

	/// <summary>0x00685544: the cdecl wrapper of <see cref="StartLockedMotion"/> taking the entity on the stack.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the motion started, otherwise 0.</returns>
	[Original(0x00685544)]
	public static uint StartLockedMotionCdecl(uint instance, INativeMemory memory, IFieldActorEntityHost host) =>
		StartLockedMotion(instance, memory, host);

	/// <summary>
	/// 0x00685550: unless the state flags (+0x328) hold any of 0x1E000, sets the locked flag 0x10000 in +0x30, records the motion
	/// word and the entry values in +0x6C8..+0x6D0 and returns 1.
	/// </summary>
	/// <param name="instance">The entity (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the motion started, otherwise 0.</returns>
	[Original(0x00685550)]
	public static uint StartLockedMotion(uint instance, INativeMemory memory, IFieldActorEntityHost host)
	{
		if ((memory.ReadUInt32(instance + 0x328) & 0x1E000) != 0)
			return 0;
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x10000);
		memory.WriteUInt16(instance + 0x6CA, 0x10);
		uint motion = host.GetMotionWord(instance);
		memory.WriteUInt16(instance + 0x6D0, unchecked((ushort)motion));
		uint entry = memory.ReadUInt32(instance + 0x60);
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt32(instance + 0x6CC, entry);
		return 1;
	}

	/// <summary>0x006855A4: the cdecl wrapper of <see cref="EndLockedMotion"/> taking the entity on the stack.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the motion ended, otherwise 0.</returns>
	[Original(0x006855A4)]
	public static uint EndLockedMotionCdecl(uint instance, INativeMemory memory) => EndLockedMotion(instance, memory);

	/// <summary>0x006855B0: when <see cref="LockedMotionBlock"/> is zero and the state flags hold 0x10000, clears the locked flag in +0x30 and returns 1.</summary>
	/// <param name="instance">The entity (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the motion ended, otherwise 0.</returns>
	[Original(0x006855B0)]
	public static uint EndLockedMotion(uint instance, INativeMemory memory)
	{
		if (memory.ReadUInt32(LockedMotionBlock) != 0)
			return 0;
		if ((memory.ReadUInt32(instance + 0x328) & 0x10000) == 0)
			return 0;
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xFFFEFFFF);
		return 1;
	}

	/// <summary>0x006859A0 (ret 4): sends subcommand 0xD0 carrying the entity's id word and a dword argument.</summary>
	/// <param name="instance">The entity (thiscall <c>ecx</c>).</param>
	/// <param name="argument">The dword argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006859A0)]
	public static void SendActorCommand(uint instance, uint argument, INativeMemory memory, IFieldActorEntityHost host)
	{
		ushort id = memory.ReadUInt16(instance + 0x1C);
		host.SendSubcommand([0xD0, 0x02, (byte)id, (byte)(id >> 8), (byte)argument, (byte)(argument >> 8), (byte)(argument >> 16), (byte)(argument >> 24)]);
	}

	/// <summary>
	/// 0x006859CC (ret 8): the base constructor. It runs the entity base constructor with <paramref name="parent"/>, stores the vtables, resets every
	/// member and field, takes the type from <see cref="TypeGlobal"/>, sets kind 7 and the flag 0x10000000, registers the actor, applies the spawn
	/// record and finishes through <see cref="FinishConstruction"/>.
	/// </summary>
	/// <param name="instance">The object (thiscall <c>ecx</c>).</param>
	/// <param name="parent">The argument of the entity base constructor.</param>
	/// <param name="spawn">The spawn record; its +0xA8 block is applied as the appearance.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006859CC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldActorEntityHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteByte(instance + 0x354, 0);
		memory.WriteUInt32(instance + 0x34C, MemberVtable);
		memory.WriteByte(instance + 0x355, 0);
		memory.WriteUInt16(instance + 0x356, 0);
		memory.WriteUInt32(instance + 0x350, 0);
		host.ConstructMemberAt358(instance + 0x358);
		memory.WriteUInt32(instance + 0x36C, 0);
		memory.WriteUInt32(instance + 0x370, 0xFFFFFFFF);
		host.ConstructMemberAt380(instance + 0x380);
		host.ConstructMemberAt390(instance + 0x390);
		memory.WriteUInt32(instance + 0x454, 0);
		memory.WriteUInt32(instance + 0x470, 0);
		for (uint slot = instance + 0x480; slot != instance + 0x4A8; slot += 4)
		{
			memory.WriteUInt16(slot, 0xFFFF);
			memory.WriteUInt16(slot + 2, 0);
		}

		host.ConstructMemberAt460(instance + 0x460);
		host.ConstructMemberAt4E4(instance + 0x4E4);
		host.ConstructVector(instance + 0x53C, 4, 0xE, MemberConstructor, MemberDestructor);
		host.ConstructVector(instance + 0x574, 4, 0xE, MemberConstructor, MemberDestructor);
		memory.WriteUInt32(instance + 0x538, 0);
		host.ConstructVector(instance + 0x5B0, 4, 0xE, MemberConstructor, MemberDestructor);
		host.ConstructVector(instance + 0x5E8, 4, 0xE, MemberConstructor, MemberDestructor);
		memory.WriteUInt32(instance + 0x5AC, 0);
		host.ConstructMemberAt628(instance + 0x628);
		memory.WriteUInt32(instance + 0x6A8, 0);
		memory.WriteUInt32(instance + 0x68C, 0);
		memory.WriteUInt32(instance + 0x6A4, 0);
		memory.WriteUInt16(instance + 0x688, 0xFFFF);
		memory.WriteUInt32(instance + 0x6A0, 0);
		memory.WriteUInt32(instance + 0x6B4, 0);
		memory.WriteUInt32(instance + 0x6B0, 0);
		memory.WriteUInt32(instance + 0x6AC, 0);
		memory.WriteUInt32(instance + 0x690, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x69C, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x698, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x694, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x6C4, 0);
		host.ConstructMemberAt6B8(instance + 0x6B8);
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt16(instance + 0x6CA, 0);
		memory.WriteUInt32(instance + 0x6CC, 0);
		memory.WriteUInt16(instance + 0x6D0, 0);
		memory.WriteUInt32(instance + 0x6D4, 0);
		memory.WriteUInt32(instance + 0x6D8, 0);
		memory.WriteUInt32(instance + 0x6DC, 0);
		host.ConstructMemberAt6E0(instance + 0x6E0);
		memory.WriteUInt32(instance + 0x710, 0);
		memory.WriteUInt16(instance + 0x70C, 0xFFFF);
		memory.WriteUInt16(instance + 0x70E, 0);
		memory.WriteUInt32(instance + 0x718, 0);
		memory.WriteUInt32(instance + 0x714, 0);
		memory.WriteUInt32(instance + 0x71C, SecondMemberVtable);
		memory.WriteUInt32(instance + 0x720, 0);
		host.ConstructMemberAt724(instance + 0x724);
		memory.WriteUInt32(instance + 0x740, 0);
		memory.WriteUInt32(instance + 0x734, 0);
		memory.WriteUInt32(instance + 0x73C, 0);
		memory.WriteUInt32(instance + 0x730, 0);
		memory.WriteUInt32(instance + 0x738, 0);
		memory.WriteUInt32(instance + 0x744, 0x3F800000);
		memory.WriteUInt32(instance + 0x748, 0x3F800000);
		memory.WriteUInt32(instance + 0x74C, 0x3F800000);
		memory.WriteUInt16(instance + 0x750, 0xFFFF);
		memory.WriteUInt32(instance + 0x754, 0);
		host.ConstructMemberAt784(instance + 0x784);
		memory.WriteUInt32(instance + 0x810, 0);
		memory.WriteUInt16(instance + 0x808, 0);
		memory.WriteUInt32(instance + 0x818, 0);
		memory.WriteUInt16(instance + 0x80A, 0);
		memory.WriteUInt32(instance + 0x814, 0);
		memory.WriteUInt16(instance + 0x81C, 0xFFFF);
		memory.WriteUInt16(instance + 0x81E, 0);
		memory.WriteUInt32(instance + 0x828, 0);
		memory.WriteUInt32(instance + 0x824, 0);
		memory.WriteUInt32(instance + 0x820, 0);
		host.ConstructMemberAt82C(instance + 0x82C);
		host.ConstructMemberAt89C(instance + 0x89C);
		memory.WriteUInt32(instance + 0x8A0, 0);
		memory.WriteUInt32(instance + 0x8AC, 0);
		for (uint slot = instance + 0x8D4; slot != instance + 0x8FC; slot += 4)
		{
			memory.WriteUInt16(slot, 0xFFFF);
			memory.WriteUInt16(slot + 2, 0);
		}

		host.ConstructMemberAt8D0(instance + 0x8D0);
		host.ConstructMemberAt8A4(instance + 0x8A4);
		memory.WriteUInt32(instance + 0x8FC, 0);
		memory.WriteUInt32(instance + 0x900, 0);
		memory.WriteUInt32(instance + 0x90C, 0);
		memory.WriteUInt16(instance + 0x904, 0xFFFF);
		memory.WriteUInt32(instance + 0x910, 0);
		memory.WriteUInt32(instance + 0x908, 0);
		memory.WriteUInt32(instance + 0x918, 0);
		memory.WriteUInt16(instance + 0x906, 0);
		memory.WriteUInt32(instance + 0x914, 0);
		memory.WriteUInt32(instance + 0x91C, 0xFFFF);
		memory.WriteUInt32(instance + 0x928, 0);
		memory.WriteUInt32(instance + 0x924, 0);
		memory.WriteUInt32(instance + 0x920, 0);
		memory.WriteUInt32(instance + 0x92C, 0);
		for (uint offset = 0xDF8; offset <= 0xE28; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		memory.WriteByte(instance + 0xEB0, 0);
		memory.WriteByte(instance + 0xEB1, 0);
		memory.WriteUInt16(instance + 0xEB2, 0);
		memory.WriteUInt32(instance + 0xEB4, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobal));
		host.InitializeActorState(instance);
		uint flags = memory.ReadUInt32(instance + 0x30) | 0x10000000;
		memory.WriteUInt16(instance + 0x1C, 0);
		memory.WriteUInt32(instance + 0x3F4, 7);
		memory.WriteUInt16(instance + 0x32C, 7);
		memory.WriteUInt32(instance + 0x30, flags);
		host.InitializeHitRecord(instance);
		RegisterInActorTable(instance, memory, host);
		host.ApplySpawnHeader(instance, spawn);
		host.ApplySpawnAppearance(instance, spawn + 0xA8);
		FinishConstruction(instance, memory, host);
		memory.WriteUInt32(instance + 0xEB8, 0);
		return instance;
	}

	/// <summary>
	/// 0x00685F9C: deletes the actor already registered under the entity's id (deleting destructor, vtable slot 0), stores the entity in the
	/// actor table at that id and registers its id. The table index is not range checked, so an id of 12 or more writes past the table through memory.
	/// </summary>
	/// <param name="instance">The entity (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the registered id is 0xFFFF, otherwise 0.</returns>
	[Original(0x00685F9C)]
	public static uint RegisterInActorTable(uint instance, INativeMemory memory, IFieldActorEntityHost host)
	{
		uint id = memory.ReadUInt16(instance + 0x1C);
		uint existing = host.GetActorById(id);
		if (existing != 0)
		{
			uint vtable = memory.ReadUInt32(existing);
			host.CallVirtual(existing, memory.ReadUInt32(vtable), [1]);
			id = memory.ReadUInt16(instance + 0x1C);
		}

		memory.WriteUInt32(unchecked(ActorTable + id * 4), instance);
		uint registered = host.RegisterEntityId(instance) & 0xFFFF;
		return registered == 0xFFFF ? 1u : 0u;
	}

	/// <summary>0x00685FE4: creates the subsystem blocks, applies state 0 and stores the entity's slot address (id shifted left 11 plus <see cref="SlotBase"/>) at +0xEBC.</summary>
	/// <param name="instance">The entity (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685FE4)]
	public static void FinishConstruction(uint instance, INativeMemory memory, IFieldActorEntityHost host)
	{
		CreateSubsystem(instance, memory, host);
		host.ApplyActorState(instance, 0);
		uint slot = unchecked((uint)(memory.ReadUInt16(instance + 0x1C) << 11) + memory.ReadUInt32(SlotBase));
		memory.WriteUInt32(instance + 0xEBC, slot);
	}

	/// <summary>
	/// 0x0068600C: allocates the 0x1CC byte subsystem block when +0xDF4 is empty (storing the result even when the allocation fails), then
	/// allocates its 0x20 byte member and 0x1C byte entity base and links them at +0x1C4 and +0x1C8 of the block, and clears +0xDF8..+0xE28.
	/// The links are written through the block pointer without a check, so a failed first allocation writes through memory near null.
	/// </summary>
	/// <param name="instance">The entity (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068600C)]
	public static void CreateSubsystem(uint instance, INativeMemory memory, IFieldActorEntityHost host)
	{
		if (memory.ReadUInt32(instance + 0xDF4) == 0)
		{
			uint block = host.Allocate(0x1CC);
			if (block != 0)
				host.ConstructSubsystem(block, instance);
			memory.WriteUInt32(instance + 0xDF4, block);
		}

		uint member = host.Allocate(0x20);
		if (member != 0)
			host.ConstructSubsystemMember(member, memory.ReadUInt32(instance + 0xDF4));
		memory.WriteUInt32(memory.ReadUInt32(instance + 0xDF4) + 0x1C4, member);
		uint entityBase = host.Allocate(0x1C);
		if (entityBase != 0)
			host.ConstructBase(entityBase, instance);
		memory.WriteUInt32(memory.ReadUInt32(instance + 0xDF4) + 0x1C8, entityBase);
		for (uint offset = 0xDF8; offset <= 0xE28; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
	}

	/// <summary>0x006861C4: clears the actor globals, resets the status block and releases the shared resources and buffers.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006861C4)]
	public static void ResetGlobals(INativeMemory memory, IFieldActorEntityHost host)
	{
		memory.WriteUInt32(0x00A942C0, 0);
		memory.WriteUInt32(0x00A942BC, 0);
		memory.WriteUInt32(0x00A942B8, 0);
		memory.WriteUInt32(0x00A94284, 0);
		host.ResetStatusBlock(StatusBlock);
		memory.WriteUInt32(0x00A94248, 0);
		host.ReleaseSharedArchive();
		host.ReleaseNameBuffer();
		host.ReleaseTextureHolder();
		ReleaseBuffers(memory, host);
	}

	/// <summary>0x00686204: deletes the object at 0x00A942B4 and frees the buffers at 0x00A9424C and 0x00A94250, clearing each global that was set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00686204)]
	public static void ReleaseBuffers(INativeMemory memory, IFieldActorEntityHost host)
	{
		uint owned = memory.ReadUInt32(0x00A942B4);
		if (owned != 0)
		{
			host.DeleteObject(owned, 1);
			memory.WriteUInt32(0x00A942B4, 0);
		}

		uint first = memory.ReadUInt32(SlotBase);
		if (first != 0)
		{
			host.FreeMemory(first);
			memory.WriteUInt32(SlotBase, 0);
		}

		uint second = memory.ReadUInt32(0x00A94250);
		if (second != 0)
		{
			host.FreeMemory(second);
			memory.WriteUInt32(0x00A94250, 0);
		}
	}

	/// <summary>0x00686258 (cdecl, three arguments): the factory. It calls the nullsub with the last argument, allocates 0xEC0 bytes and runs the derived constructor on them.</summary>
	/// <param name="first">The first argument of the derived constructor after the parent.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument, also handed to the nullsub.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation fails.</returns>
	[Original(0x00686258)]
	public static uint Create(uint first, uint second, uint third, INativeMemory memory, IFieldActorEntityHost host)
	{
		host.Nullsub(third);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		host.ConstructDerivedActor(instance, memory.ReadUInt32(FactoryParentGlobal), first, second, third);
		return instance;
	}
}
