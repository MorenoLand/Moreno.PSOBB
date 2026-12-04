using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the <c>bm_o_vs2</c> objects (<see cref="BmOVs2SignObjects"/> and <see cref="BmOVs2CounterObject"/>).</summary>
public interface IBmOVs2Host : INativeObjectHost
{
	/// <summary>Calls the function <paramref name="function"/> (a vtable slot target) with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void RemoveFromEntityTable(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x006131F4: the destructor of the sign's parent class (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>0x006132E4: the constructor of the sign's parent class (thiscall, one argument, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x007B9A88: initializes <paramref name="count"/> colliders from <paramref name="table"/> (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x0063FCBC: the constructor of variant five, which lies outside the range of the factory (thiscall, one argument, ret 4).</summary>
	void ConstructVariant5(uint instance, uint spawn);

	/// <summary>0x0065F960: creates a spawn handle from the spawn record (cdecl, one argument); returns the handle.</summary>
	uint CreateSpawnHandle(uint spawn);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x00770660: the destructor of the counter object's parent class (thiscall).</summary>
	void DestroyParent(uint instance);

	/// <summary>0x005770EC: the destructor of the member object at +0x348 (thiscall on the member).</summary>
	void DestroyMember(uint member);

	/// <summary>0x0050B510: spawns the effect <paramref name="kind"/> at a position (cdecl, two arguments).</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x008003E0: broadcasts a sixteen-byte record (record in <c>ecx</c>).</summary>
	void SendRecord(ReadOnlySpan<byte> record);
}

/// <summary>
/// The sign objects built on the <c>bm_o_vs2</c> archive: a base class on vtable <c>0x00B2E660</c> and variants one to six on vtables
/// <c>0x00B2E690</c>, <c>0x00B2E6C0</c>, <c>0x00B2E6F0</c>, <c>0x00B2E720</c>, <c>0x00B2E750</c> and <c>0x00B2E780</c>. The variants share the model
/// and differ in the type name, the draw height constant and the collider table.
/// </summary>
public static class BmOVs2SignObjects
{
	/// <summary>The vtable of the base class.</summary>
	public const uint BaseVtable = 0x00B2E660;

	/// <summary>The vtable of variant one.</summary>
	public const uint Variant1Vtable = 0x00B2E690;

	/// <summary>The vtable of variant two.</summary>
	public const uint Variant2Vtable = 0x00B2E6C0;

	/// <summary>The vtable of variant three.</summary>
	public const uint Variant3Vtable = 0x00B2E6F0;

	/// <summary>The vtable of variant four.</summary>
	public const uint Variant4Vtable = 0x00B2E720;

	/// <summary>The vtable of variant five.</summary>
	public const uint Variant5Vtable = 0x00B2E750;

	/// <summary>The vtable of variant six.</summary>
	public const uint Variant6Vtable = 0x00B2E780;

	/// <summary>The global holding the shared model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F268;

	/// <summary>The global holding the parent handed to the parent constructor.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the type name the base class stores at +4.</summary>
	public const uint BaseTypeNameGlobal = 0x009C6CE4;

	/// <summary>The type name global of variant one.</summary>
	public const uint Variant1TypeNameGlobal = 0x009C6CE8;

	/// <summary>The type name global of variant two.</summary>
	public const uint Variant2TypeNameGlobal = 0x009C6CEC;

	/// <summary>The type name global of variant three.</summary>
	public const uint Variant3TypeNameGlobal = 0x009C6CF0;

	/// <summary>The type name global of variant four.</summary>
	public const uint Variant4TypeNameGlobal = 0x009C6CF4;

	/// <summary>The draw height constant added to the model's height by variant one.</summary>
	public const uint Variant1HeightConstant = 0x0093479C;

	/// <summary>The draw height constant of variant two.</summary>
	public const uint Variant2HeightConstant = 0x00934798;

	/// <summary>The draw height constant of variant three.</summary>
	public const uint Variant3HeightConstant = 0x00934794;

	/// <summary>The draw height constant of variant four.</summary>
	public const uint Variant4HeightConstant = 0x00934790;

	/// <summary>The collider table of variant one.</summary>
	public const uint Variant1ColliderTable = 0x009C6BA0;

	/// <summary>The collider table of variant two.</summary>
	public const uint Variant2ColliderTable = 0x009C6BCC;

	/// <summary>The collider table of variant three.</summary>
	public const uint Variant3ColliderTable = 0x009C6BF8;

	/// <summary>The collider table of variant four.</summary>
	public const uint Variant4ColliderTable = 0x009C6C24;

	/// <summary>The size of a sign object.</summary>
	public const int Size = 0xD0;

	private const uint SpawnSlot = 0x14;
	private const uint DrawCheckSlot = 0x24;

	/// <summary>The 0x0063F01C deleting destructor of the base class (ret 4): runs <see cref="DestroyBase"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F01C)]
	public static void DeletingDestroyBase(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyBase(value, memory, host), host);

	/// <summary>The 0x0063F0B4 destructor of the base class: stores the base vtable, releases the spawn handle at +0xC8 (setting bit 0 of its word at +8), removes the object from the entity table, releases its colliders and runs the parent destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F0B4)]
	public static void DestroyBase(uint instance, INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint handle = memory.ReadUInt32(instance + 0xC8);
		memory.WriteUInt32(instance, BaseVtable);
		if (handle != 0)
		{
			memory.WriteUInt16(handle + 8, (ushort)(memory.ReadUInt16(handle + 8) | 1));
			memory.WriteUInt32(instance + 0xC8, 0);
		}

		host.RemoveFromEntityTable(instance);
		host.ReleaseColliders(instance);
		host.DestroyMapObject(instance);
	}

	private static void DestroyVariant(uint instance, uint vtable, INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		DestroyBase(instance, memory, host);
	}

	/// <summary>The 0x0063F040 deleting destructor of variant one (ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F040)]
	public static void DeletingDestroyVariant1(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyVariant1(value, memory, host), host);

	/// <summary>The 0x0063F064 destructor of variant one: stores its vtable, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F064)]
	public static void DestroyVariant1(uint instance, INativeMemory memory, IBmOVs2Host host) =>
		DestroyVariant(instance, Variant1Vtable, memory, host);

	/// <summary>The 0x0063F140 deleting destructor of variant two (ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F140)]
	public static void DeletingDestroyVariant2(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyVariant2(value, memory, host), host);

	/// <summary>The 0x0063F164 destructor of variant two: stores its vtable, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F164)]
	public static void DestroyVariant2(uint instance, INativeMemory memory, IBmOVs2Host host) =>
		DestroyVariant(instance, Variant2Vtable, memory, host);

	/// <summary>The 0x0063F1B4 deleting destructor of variant three (ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F1B4)]
	public static void DeletingDestroyVariant3(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyVariant3(value, memory, host), host);

	/// <summary>The 0x0063F1D8 destructor of variant three: stores its vtable, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F1D8)]
	public static void DestroyVariant3(uint instance, INativeMemory memory, IBmOVs2Host host) =>
		DestroyVariant(instance, Variant3Vtable, memory, host);

	/// <summary>The 0x0063F228 deleting destructor of variant four (ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F228)]
	public static void DeletingDestroyVariant4(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyVariant4(value, memory, host), host);

	/// <summary>The 0x0063F24C destructor of variant four: stores its vtable, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F24C)]
	public static void DestroyVariant4(uint instance, INativeMemory memory, IBmOVs2Host host) =>
		DestroyVariant(instance, Variant4Vtable, memory, host);

	/// <summary>The 0x0063F29C deleting destructor of variant five (ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F29C)]
	public static void DeletingDestroyVariant5(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyVariant5(value, memory, host), host);

	/// <summary>The 0x0063F2C0 destructor of variant five: stores its vtable, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F2C0)]
	public static void DestroyVariant5(uint instance, INativeMemory memory, IBmOVs2Host host) =>
		DestroyVariant(instance, Variant5Vtable, memory, host);

	/// <summary>The 0x0063F310 deleting destructor of variant six (ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F310)]
	public static void DeletingDestroyVariant6(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyVariant6(value, memory, host), host);

	/// <summary>The 0x0063F334 destructor of variant six: stores its vtable, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F334)]
	public static void DestroyVariant6(uint instance, INativeMemory memory, IBmOVs2Host host) =>
		DestroyVariant(instance, Variant6Vtable, memory, host);

	/// <summary>
	/// The 0x0063F660 draw (vtable slot 2): runs the draw check (slot 9, with the arguments at +0xC0 and +0xC4) into +0xCC and, when it
	/// answers 1, draws the model at the object's position turned by the angle at +0x60 with the object's textures.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F660)]
	public static void Draw(uint instance, INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint result = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot),
			[memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]);
		memory.WriteUInt32(instance + 0xCC, result);
		if (result != 1)
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
	}

	/// <summary>The 0x0063F6B4 release: deletes the shared archive in <see cref="ArchiveGlobal"/> when set and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F6B4)]
	public static void Release(INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The constructor shared by the variants: runs the parent constructor with the parent global, stores the base vtable and type name, hands
	/// the spawn record to vtable slot 5, takes the model and textures of the variant's archive entry (variant one uses entry 0, variant four entry 3), sets the draw height to the height constant plus
	/// the float at +0x14 of the model's second node, builds the colliders, registers the entity, creates the spawn handle, then stores the
	/// variant's vtable and type name. Returns the object.
	/// </summary>
	private static uint Construct(uint instance, uint spawn, uint vtable, uint typeNameGlobal, uint heightConstant, uint colliderTable,
		uint entry, INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMapObject(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseTypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(BaseVtable + SpawnSlot), [spawn]);
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entry);
		memory.WriteUInt32(instance + 0x34, model);
		double height = (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(heightConstant))
			+ BitConverter.UInt32BitsToSingle(memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14));
		memory.WriteUInt32(instance + 0xC4, BitConverter.SingleToUInt32Bits((float)height));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), entry));
		host.InitializeColliders(instance, colliderTable, 1);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0xC8, host.CreateSpawnHandle(spawn));
		memory.WriteUInt32(instance + 0xCC, 1);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeNameGlobal));
		return instance;
	}

	private static uint Create(uint spawn, uint vtable, uint typeNameGlobal, uint heightConstant, uint colliderTable, uint entry,
		INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, spawn, vtable, typeNameGlobal, heightConstant, colliderTable, entry, memory, host);
		return instance;
	}

	/// <summary>The 0x0063F6D4 factory of variant one (cdecl, one argument): allocates and constructs the object; zero when the allocation failed.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x0063F6D4)]
	public static uint CreateVariant1(uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Create(spawn, Variant1Vtable, Variant1TypeNameGlobal, Variant1HeightConstant, Variant1ColliderTable, 0, memory, host);

	/// <summary>The 0x0063F74C constructor of variant one (thiscall, one argument, ret 4); returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063F74C)]
	public static uint ConstructVariant1(uint instance, uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Construct(instance, spawn, Variant1Vtable, Variant1TypeNameGlobal, Variant1HeightConstant, Variant1ColliderTable, 0, memory, host);

	/// <summary>The 0x0063F830 factory of variant two (cdecl, one argument): allocates and constructs the object; zero when the allocation failed.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x0063F830)]
	public static uint CreateVariant2(uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Create(spawn, Variant2Vtable, Variant2TypeNameGlobal, Variant2HeightConstant, Variant2ColliderTable, 1, memory, host);

	/// <summary>The 0x0063F8A8 constructor of variant two (thiscall, one argument, ret 4); returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063F8A8)]
	public static uint ConstructVariant2(uint instance, uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Construct(instance, spawn, Variant2Vtable, Variant2TypeNameGlobal, Variant2HeightConstant, Variant2ColliderTable, 1, memory, host);

	/// <summary>The 0x0063F98C factory of variant three (cdecl, one argument): allocates and constructs the object; zero when the allocation failed.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x0063F98C)]
	public static uint CreateVariant3(uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Create(spawn, Variant3Vtable, Variant3TypeNameGlobal, Variant3HeightConstant, Variant3ColliderTable, 2, memory, host);

	/// <summary>The 0x0063FA04 constructor of variant three (thiscall, one argument, ret 4); returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063FA04)]
	public static uint ConstructVariant3(uint instance, uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Construct(instance, spawn, Variant3Vtable, Variant3TypeNameGlobal, Variant3HeightConstant, Variant3ColliderTable, 2, memory, host);

	/// <summary>The 0x0063FAE8 factory of variant four (cdecl, one argument): allocates and constructs the object; zero when the allocation failed.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x0063FAE8)]
	public static uint CreateVariant4(uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Create(spawn, Variant4Vtable, Variant4TypeNameGlobal, Variant4HeightConstant, Variant4ColliderTable, 3, memory, host);

	/// <summary>The 0x0063FB60 constructor of variant four (thiscall, one argument, ret 4); returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063FB60)]
	public static uint ConstructVariant4(uint instance, uint spawn, INativeMemory memory, IBmOVs2Host host) =>
		Construct(instance, spawn, Variant4Vtable, Variant4TypeNameGlobal, Variant4HeightConstant, Variant4ColliderTable, 3, memory, host);

	/// <summary>The 0x0063FC44 factory of variant five (cdecl, one argument): allocates the object and runs the constructor 0x0063FCBC; zero when the allocation failed.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x0063FC44)]
	public static uint CreateVariant5(uint spawn, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		host.ConstructVariant5(instance, spawn);
		return instance;
	}
}

/// <summary>
/// The hit counter object built on the <c>bm_o_vs2</c> archive, on vtable <c>0x00B2E500</c>: each hit by an object of the first four groups
/// counts the remaining hits at +0x344 down, records the object's state in the entity state table and sends the change.
/// </summary>
public static class BmOVs2CounterObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2E500;

	/// <summary>The global holding the pointer to the entity state table (four bytes per entry, 0xBA0 entries).</summary>
	public const uint StateTableGlobal = 0x00AB02BC;

	/// <summary>The float returned when the hit is rejected or handled by <see cref="ApplyHit"/>.</summary>
	public const uint HitResultConstant = 0x009347AC;

	/// <summary>The float returned by <see cref="ApplyHitResultA"/>.</summary>
	public const uint ResultConstantA = 0x009347B0;

	/// <summary>The float returned by <see cref="ApplyHitResultB"/>.</summary>
	public const uint ResultConstantB = 0x009347A8;

	/// <summary>The float returned by <see cref="ApplyHitResultC"/>.</summary>
	public const uint ResultConstantC = 0x009347A4;

	private const int MaxStateIndex = 0xB9F;

	/// <summary>The 0x0063F384 deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F384)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IBmOVs2Host host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0063F3A8 destructor: stores <see cref="Vtable"/>, removes the object from the entity table, releases its colliders, destroys the member at +0x348 and runs the parent destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063F3A8)]
	public static void Destroy(uint instance, INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.RemoveFromEntityTable(instance);
		host.ReleaseColliders(instance);
		host.DestroyMember(instance + 0x348);
		host.DestroyParent(instance);
	}

	/// <summary>The 0x0063F424 vtable slot 20 (ret 8): always answers 1.</summary>
	/// <returns>One.</returns>
	[Original(0x0063F424)]
	public static uint AlwaysAccepts() => 1;

	/// <summary>The 0x0063F42C vtable slot 23 (ret 8): applies the hit of the object passed first, then returns the float at <see cref="ResultConstantA"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="attacker">The hitting object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float result.</returns>
	[Original(0x0063F42C)]
	public static float ApplyHitResultA(uint instance, uint attacker, INativeMemory memory, IBmOVs2Host host)
	{
		ApplyHit(instance, attacker, memory, host);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ResultConstantA));
	}

	/// <summary>The 0x0063F638 hit entry (ret 0x18): applies the hit of the object passed first, then returns the float at <see cref="ResultConstantB"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="attacker">The hitting object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float result.</returns>
	[Original(0x0063F638)]
	public static float ApplyHitResultB(uint instance, uint attacker, INativeMemory memory, IBmOVs2Host host)
	{
		ApplyHit(instance, attacker, memory, host);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ResultConstantB));
	}

	/// <summary>The 0x0063F64C hit entry (ret 8): applies the hit of the object passed first, then returns the float at <see cref="ResultConstantC"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="attacker">The hitting object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float result.</returns>
	[Original(0x0063F64C)]
	public static float ApplyHitResultC(uint instance, uint attacker, INativeMemory memory, IBmOVs2Host host)
	{
		ApplyHit(instance, attacker, memory, host);
		return BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ResultConstantC));
	}

	/// <summary>
	/// The 0x0063F440 hit (thiscall, one argument, ret 4): for a hit by an object of group 0 to 3 whose state word at +0x32C is 1, counts the
	/// remaining hits at +0x344 down; while hits remain it stores the object's state word (+0x32E) in the linked state table entry and
	/// sends the record, and when they run out it marks the entry as 1 and sends that. Either way it spawns the two effects at the position.
	/// Returns the float at <see cref="HitResultConstant"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="attacker">The hitting object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float result.</returns>
	[Original(0x0063F440)]
	public static float ApplyHit(uint instance, uint attacker, INativeMemory memory, IBmOVs2Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float result = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(HitResultConstant));
		uint group = memory.ReadUInt16(attacker + 0x1C);
		if (group >= 4 || unchecked((short)memory.ReadUInt16(attacker + 0x32C)) != 1)
			return result;
		int remaining = unchecked((int)memory.ReadUInt32(instance + 0x344)) - 1;
		int state = unchecked((short)memory.ReadUInt16(instance + 0x32E));
		uint link = memory.ReadUInt32(instance + 0x80);
		if (remaining > 0)
		{
			memory.WriteUInt32(instance + 0x344, unchecked((uint)remaining));
			if (link != 0)
			{
				int index = unchecked((short)memory.ReadUInt16(link + 4));
				if (index >= 0 && index <= MaxStateIndex)
				{
					uint entry = memory.ReadUInt32(StateTableGlobal) + unchecked((uint)index) * 4;
					ushort extra = memory.ReadUInt16(entry + 2);
					memory.WriteUInt16(entry, unchecked((ushort)state));
					memory.WriteUInt16(entry + 2, extra);
					host.SendRecord(BuildRecord(memory.ReadUInt16(instance + 0x1C), state, index, 0, unchecked((ushort)memory.ReadUInt32(instance + 0x344))));
				}
			}
		}
		else
		{
			memory.WriteUInt32(instance + 0x344, 0);
			if (link != 0)
			{
				int index = unchecked((short)memory.ReadUInt16(link + 4));
				if (index >= 0 && index <= MaxStateIndex)
				{
					uint entry = memory.ReadUInt32(StateTableGlobal) + unchecked((uint)index) * 4;
					ushort extra = memory.ReadUInt16(entry + 2);
					memory.WriteUInt16(entry + 2, extra);
					memory.WriteUInt16(entry, 1);
					host.SendRecord(BuildRecord(memory.ReadUInt16(instance + 0x1C), 1, index, 1, unchecked((ushort)memory.ReadUInt32(instance + 0x344))));
				}
			}
		}

		host.SpawnEffect(instance + 0x38, 0x1D0);
		host.SpawnEffect(instance + 0x38, 1);
		return result;
	}

	private static byte[] BuildRecord(ushort group, int first, int index, ushort flag, ushort remaining)
	{
		byte[] record = new byte[16];
		record[0] = 0x86;
		record[1] = 4;
		BitConverter.TryWriteBytes(record.AsSpan(2), group);
		BitConverter.TryWriteBytes(record.AsSpan(4), first);
		BitConverter.TryWriteBytes(record.AsSpan(8), index);
		BitConverter.TryWriteBytes(record.AsSpan(12), flag);
		BitConverter.TryWriteBytes(record.AsSpan(14), remaining);
		return record;
	}
}
