using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the wreck and hahen field objects (the <c>bm_o_wreck_ancient.bml</c> and
/// <c>bm_fe_obj_o_hahen.bml</c> archives) and of the lobby music objects that share their range.
/// </summary>
public interface IWreckHahenHost : INativeObjectHost
{
	/// <summary>0x00641C18: the debris object base constructor (thiscall, one argument, ret 4): the object kind.</summary>
	void ConstructDebrisBase(uint instance, uint kind);

	/// <summary>0x00641218: the debris object base destructor (thiscall).</summary>
	void DestroyDebrisBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object as a field entity (thiscall).</summary>
	void Register(uint instance);

	/// <summary>Calls the function a vtable slot holds (thiscall, the given stack arguments), returning its <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>
	/// Calls the function a vtable slot holds (thiscall, one argument, ret 4) with the address of a spawn record the original builds
	/// on its stack.
	/// </summary>
	void CallVirtualWithRecord(uint instance, uint function, ReadOnlySpan<uint> record);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, the last three zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x00661E0C: whether the first player is within the squared range (thiscall, one float argument, ret 4).</summary>
	uint IsPlayerWithin(uint instance, float squaredRange);

	/// <summary>0x006DC358: the build mode check (cdecl); 1 selects the debug build behavior.</summary>
	int GetBuildMode();

	/// <summary>0x0068D5A8: the player of a slot, 0 when none (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x0080A640: whether the current area is a lobby (cdecl).</summary>
	uint IsLobbyArea();

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x00814AFC: starts the background music file whose name is at <paramref name="name"/> (cdecl, one argument).</summary>
	void PlayMusic(uint name);

	/// <summary>0x00817574: releases the finished children of a task container (thiscall).</summary>
	void ReleaseFinishedChildren(uint container);

	/// <summary>0x0080CA60: resets a spawn record the caller owns (cdecl, one argument); the record is 15 dwords.</summary>
	void ResetSpawnRecord(Span<uint> record);
}

/// <summary>
/// The wreck and hahen debris field objects: the 0xB4-byte objects on the base <c>0x00641C18</c> (vtables <c>0x00B2EEB8</c>,
/// <c>0x00B2EF60</c> and <c>0x00B2F008</c>), their factories and destructors, the vtable <c>0x00B2F1B8</c> destructor and the two
/// archive loads.
/// </summary>
public static class WreckHahenObjects
{
	/// <summary>The vtable <see cref="ConstructB2EEB8"/> stores first.</summary>
	public const uint VtableB2EE88 = 0x00B2EE88;

	/// <summary>The vtable of the first debris class.</summary>
	public const uint VtableB2EEB8 = 0x00B2EEB8;

	/// <summary>The vtable of the second debris class.</summary>
	public const uint VtableB2EF60 = 0x00B2EF60;

	/// <summary>The vtable of the third debris class.</summary>
	public const uint VtableB2F008 = 0x00B2F008;

	/// <summary>The vtable of the field entity class destroyed by <see cref="DestroyB2F1B8"/>.</summary>
	public const uint VtableB2F1B8 = 0x00B2F1B8;

	/// <summary>The vtable slot the constructors hand the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The collider template table of <see cref="VtableB2EEB8"/>.</summary>
	public const uint ColliderTableB2EEB8 = 0x009C6E44;

	/// <summary>The collider template table of <see cref="VtableB2EF60"/>.</summary>
	public const uint ColliderTableB2EF60 = 0x009C6DC0;

	/// <summary>The collider template table of <see cref="VtableB2F008"/>.</summary>
	public const uint ColliderTableB2F008 = 0x009C6E18;

	/// <summary>The type word <see cref="ConstructB2EEB8"/> stores at +4 before the final vtable.</summary>
	public const uint TypeFirst = 0x009C6F74;

	/// <summary>The type word <see cref="ConstructB2EEB8"/> stores at +4 with the final vtable.</summary>
	public const uint TypeSecond = 0x009C6F78;

	/// <summary>The type word of <see cref="VtableB2EF60"/>.</summary>
	public const uint TypeB2EF60 = 0x009C6F80;

	/// <summary>The type word of <see cref="VtableB2F008"/>.</summary>
	public const uint TypeB2F008 = 0x009C6F84;

	/// <summary>The global holding the wreck archive.</summary>
	public const uint WreckArchiveGlobal = 0x00A8F2D8;

	/// <summary>The global holding the hahen archive.</summary>
	public const uint HahenArchiveGlobal = 0x00A8F2D4;

	/// <summary>The loader record of <c>bm_o_wreck_ancient.bml</c>.</summary>
	public const uint WreckLoaderRecord = 0x009C6F14;

	/// <summary>The loader record of <c>bm_fe_obj_o_hahen.bml</c>.</summary>
	public const uint HahenLoaderRecord = 0x009C6F4C;

	private const int ObjectSize = 0xB4;
	private const int ArchiveSize = 0x440;

	/// <summary>
	/// The 0x006420A0 constructor (thiscall, one argument, ret 4): runs the base constructor with kind 3, stores
	/// <see cref="VtableB2EE88"/>, the first type word and the cleared slot index (+0xB4 = 0, +0xB8 = -1), stores
	/// <see cref="VtableB2EEB8"/> and the second type word, hands <paramref name="spawn"/> to the spawn slot, initializes one
	/// collider from <see cref="ColliderTableB2EEB8"/>, registers the entity, then sets +0xB8 to the spawn value at +0x84 when it is
	/// in [0, 0x100) and to -1 otherwise. The object must be at least 0xBC bytes; no factory for this class is in the range.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006420A0)]
	public static uint ConstructB2EEB8(uint instance, uint spawn, INativeMemory memory, IWreckHahenHost host)
	{
		host.ConstructDebrisBase(instance, 3);
		memory.WriteUInt32(instance, VtableB2EE88);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeFirst));
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xB8, 0xFFFFFFFF);
		memory.WriteUInt32(instance, VtableB2EEB8);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeSecond));
		host.CallVirtual(instance, memory.ReadUInt32(VtableB2EEB8 + SpawnSlot), [spawn]);
		host.InitializeColliders(instance, ColliderTableB2EEB8, 1);
		host.Register(instance);
		int slot = unchecked((int)memory.ReadUInt32(instance + 0x84));
		memory.WriteUInt32(instance + 0xB8, slot >= 0 && slot < 0x100 ? unchecked((uint)slot) : 0xFFFFFFFF);
		return instance;
	}

	/// <summary>
	/// The 0x00642338 constructor (thiscall, one argument, ret 4): base kind 0, stores <see cref="VtableB2EF60"/> and its type word,
	/// hands <paramref name="spawn"/> to the spawn slot, initializes one collider from <see cref="ColliderTableB2EF60"/> and
	/// registers the entity.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00642338)]
	public static uint ConstructB2EF60(uint instance, uint spawn, INativeMemory memory, IWreckHahenHost host) =>
		ConstructPlain(instance, spawn, 0, VtableB2EF60, TypeB2EF60, ColliderTableB2EF60, memory, host);

	/// <summary>
	/// The 0x006424A8 constructor (thiscall, one argument, ret 4): base kind 2, stores <see cref="VtableB2F008"/> and its type word,
	/// hands <paramref name="spawn"/> to the spawn slot, initializes one collider from <see cref="ColliderTableB2F008"/> and
	/// registers the entity.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006424A8)]
	public static uint ConstructB2F008(uint instance, uint spawn, INativeMemory memory, IWreckHahenHost host) =>
		ConstructPlain(instance, spawn, 2, VtableB2F008, TypeB2F008, ColliderTableB2F008, memory, host);

	/// <summary>The 0x006422C0 factory (cdecl, one argument; not in the function table): allocates 0xB4 bytes and runs <see cref="ConstructB2EF60"/>.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006422C0)]
	public static uint CreateB2EF60(uint spawn, INativeMemory memory, IWreckHahenHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		return instance == 0 ? 0 : ConstructB2EF60(instance, spawn, memory, host);
	}

	/// <summary>The 0x00642430 factory (cdecl, one argument; not in the function table): allocates 0xB4 bytes and runs <see cref="ConstructB2F008"/>.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00642430)]
	public static uint CreateB2F008(uint spawn, INativeMemory memory, IWreckHahenHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		return instance == 0 ? 0 : ConstructB2F008(instance, spawn, memory, host);
	}

	/// <summary>The 0x0064224C deleting destructor: runs <see cref="DestroyB2EF60"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064224C)]
	public static void DeletingDestroyB2EF60(uint instance, uint flags, INativeMemory memory, IWreckHahenHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2EF60(value, memory, host), host);

	/// <summary>The 0x00642270 destructor: stores <see cref="VtableB2EF60"/> and runs the debris base destructor (0x00641218).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642270)]
	public static void DestroyB2EF60(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		memory.WriteUInt32(instance, VtableB2EF60);
		host.DestroyDebrisBase(instance);
	}

	/// <summary>The 0x006423BC deleting destructor: runs <see cref="DestroyB2F008"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006423BC)]
	public static void DeletingDestroyB2F008(uint instance, uint flags, INativeMemory memory, IWreckHahenHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2F008(value, memory, host), host);

	/// <summary>The 0x006423E0 destructor: stores <see cref="VtableB2F008"/> and runs the debris base destructor (0x00641218).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006423E0)]
	public static void DestroyB2F008(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		memory.WriteUInt32(instance, VtableB2F008);
		host.DestroyDebrisBase(instance);
	}

	/// <summary>The 0x00642D3C deleting destructor: runs <see cref="DestroyB2F1B8"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642D3C)]
	public static void DeletingDestroyB2F1B8(uint instance, uint flags, INativeMemory memory, IWreckHahenHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2F1B8(value, memory, host), host);

	/// <summary>The 0x00642D60 destructor: stores <see cref="VtableB2F1B8"/> and runs the field entity destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642D60)]
	public static void DestroyB2F1B8(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		memory.WriteUInt32(instance, VtableB2F1B8);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x0064252C forwarder (thiscall): calls the function in vtable slot 0xC (offset 0x30) with no arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The slot function's <c>eax</c>.</returns>
	[Original(0x0064252C)]
	public static uint CallSlot0C(uint instance, INativeMemory memory, IWreckHahenHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x30), []);

	/// <summary>
	/// The 0x00642534 activation (thiscall): asks the check in vtable slot 9 (offset 0x24) with the words at +0xAC and +0xB0 and, when
	/// it answers non-zero, calls the function in slot 0xD (offset 0x34).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Zero when the check failed, otherwise the activation's <c>eax</c>.</returns>
	[Original(0x00642534)]
	public static uint ActivateIfReady(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		uint first = memory.ReadUInt32(instance + 0xAC);
		uint second = memory.ReadUInt32(instance + 0xB0);
		uint check = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [first, second]);
		if (check == 0)
			return check;
		return host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x34), []);
	}

	/// <summary>
	/// The 0x00642170 loader: allocates two 0x440-byte archives, constructs them from the loader records of
	/// <c>bm_o_wreck_ancient.bml</c> and <c>bm_fe_obj_o_hahen.bml</c> and stores them in <see cref="WreckArchiveGlobal"/> and
	/// <see cref="HahenArchiveGlobal"/> (zero when an allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642170)]
	public static void LoadArchives(INativeMemory memory, IWreckHahenHost host)
	{
		uint wreck = host.New(ArchiveSize);
		if (wreck != 0)
			host.LoadBml(wreck, 1, WreckLoaderRecord);
		memory.WriteUInt32(WreckArchiveGlobal, wreck);
		uint hahen = host.New(ArchiveSize);
		if (hahen != 0)
			host.LoadBml(hahen, 1, HahenLoaderRecord);
		memory.WriteUInt32(HahenArchiveGlobal, hahen);
	}

	private static uint ConstructPlain(uint instance, uint spawn, uint kind, uint vtable, uint typeWord, uint colliders, INativeMemory memory, IWreckHahenHost host)
	{
		host.ConstructDebrisBase(instance, kind);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeWord));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + SpawnSlot), [spawn]);
		host.InitializeColliders(instance, colliders, 1);
		host.Register(instance);
		return instance;
	}
}
