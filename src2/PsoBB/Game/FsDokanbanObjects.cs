using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the pipe signboard field objects (<see cref="FsDokanbanObjects"/>).</summary>
public interface IFsDokanbanHost : INativeObjectHost
{
	/// <summary>0x006131F4: the destructor of the signboard's parent class (thiscall).</summary>
	void DestroyParent(uint instance);

	/// <summary>0x006132E4: the constructor of the signboard's parent class (thiscall, one argument).</summary>
	void ConstructParent(uint instance, uint argument);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x00830B74: translates a matrix by three floats given as raw dwords (matrix in <c>ecx</c>, three stack arguments).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);
}

/// <summary>
/// The pipe signboards (bm_fs_obj_dokanban01, 02 and 03.bml): static signs drawn from a node tree of their archive.
/// Dokanban01 and 02 share the draw at 0x006372D4.
/// </summary>
public static class FsDokanbanObjects
{
	/// <summary>The vtable of dokanban02.</summary>
	public const uint Dokanban02Vtable = 0x00B2C9F0;

	/// <summary>The vtable of dokanban03.</summary>
	public const uint Dokanban03Vtable = 0x00B2CAC0;

	/// <summary>The global holding the dokanban01 model archive.</summary>
	public const uint Dokanban01ArchiveGlobal = 0x00A8F114;

	/// <summary>The global holding the dokanban02 model archive.</summary>
	public const uint Dokanban02ArchiveGlobal = 0x00A8F120;

	/// <summary>The global holding the dokanban03 model archive.</summary>
	public const uint Dokanban03ArchiveGlobal = 0x00A8F12C;

	/// <summary>The loader record of dokanban01.</summary>
	public const uint Dokanban01LoaderRecord = 0x009C64D0;

	/// <summary>The loader record of dokanban02.</summary>
	public const uint Dokanban02LoaderRecord = 0x009C64EC;

	/// <summary>The loader record of dokanban03.</summary>
	public const uint Dokanban03LoaderRecord = 0x009C6508;

	/// <summary>The global holding the type name dokanban02 stores at +4.</summary>
	public const uint Dokanban02TypeName = 0x009C64FC;

	/// <summary>The global holding the type name dokanban03 stores at +4.</summary>
	public const uint Dokanban03TypeName = 0x009C6518;

	/// <summary>The global the factories read the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The vtable slot the constructors hand the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	private const uint DrawRangeOffset = 0xC0;
	private const uint DrawHeightOffset = 0xC4;
	private const uint DrawRange = 0x43FA0000;
	private const uint DrawHeight = 0x43960000;
	private const int ArchiveSize = 0x440;
	private const int ObjectSize = 0xC8;
	private const uint ModelTableOffset = 0x42C;

	/// <summary>
	/// The 0x006372D4 draw of dokanban01 and 02 (vtable slot 2): when the draw check (slot 9, with the arguments at +0xC0 and
	/// +0xC4) passes, draws the node tree of the three sign branches at the position turned by the angle.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006372D4)]
	public static void DrawSmallSign(uint instance, INativeMemory memory, IFsDokanbanHost host)
	{
		if (!BeginDraw(instance, memory, host))
			return;
		uint root = memory.ReadUInt32(instance + 0x34);
		DrawNode(root, memory, host);
		host.PushMatrix();
		uint second = Child(root, memory);
		DrawNode(second, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		uint third = Child(second, memory);
		DrawNode(third, memory, host);
		host.PushMatrix();
		DrawNode(Child(third, memory), memory, host);
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();

		host.PushMatrix();
		uint branch1 = Sibling(Child(memory.ReadUInt32(instance + 0x34), memory), memory);
		DrawNode(branch1, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		DrawNode(Child(branch1, memory), memory, host);
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();

		host.PushMatrix();
		uint branch2 = Sibling(Sibling(Child(memory.ReadUInt32(instance + 0x34), memory), memory), memory);
		DrawNode(branch2, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		uint branch2Child = Child(branch2, memory);
		DrawNode(branch2Child, memory, host);
		host.PushMatrix();
		DrawNode(Child(branch2Child, memory), memory, host);
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00637494 loader of dokanban01: allocates the archive (0x440 bytes), constructs it from
	/// <see cref="Dokanban01LoaderRecord"/> and stores it in <see cref="Dokanban01ArchiveGlobal"/> (zero when the allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637494)]
	public static void LoadDokanban01(INativeMemory memory, IFsDokanbanHost host) =>
		LoadArchive(Dokanban01ArchiveGlobal, Dokanban01LoaderRecord, memory, host);

	/// <summary>The 0x00637518 deleting destructor of dokanban02: runs <see cref="DestroyDokanban02"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637518)]
	public static void DeletingDestroyDokanban02(uint instance, uint flags, INativeMemory memory, IFsDokanbanHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyDokanban02(value, memory, host), host);

	/// <summary>The 0x0063753C destructor of dokanban02: stores <see cref="Dokanban02Vtable"/> and runs the parent destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063753C)]
	public static void DestroyDokanban02(uint instance, INativeMemory memory, IFsDokanbanHost host)
	{
		memory.WriteUInt32(instance, Dokanban02Vtable);
		host.DestroyParent(instance);
	}

	/// <summary>The 0x0063758C release of dokanban02: deletes the archive in 0x00A8F120 (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063758C)]
	public static void ReleaseDokanban02(INativeMemory memory, IFsDokanbanHost host) =>
		ReleaseArchive(Dokanban02ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x006375AC factory of dokanban02 (cdecl, one argument): allocates the object (0xC8 bytes) and constructs it under the
	/// task list at 0x00ACA350.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006375AC)]
	public static uint CreateDokanban02(uint spawn, INativeMemory memory, IFsDokanbanHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructDokanban02(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00637628 constructor of dokanban02 (thiscall, two arguments): runs the parent constructor with
	/// <paramref name="argument"/>, stores the vtable and type name, calls vtable slot 5 with <paramref name="spawn"/>, takes the
	/// model and textures from the archive's table and sets the draw range and height. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument of the parent constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00637628)]
	public static uint ConstructDokanban02(uint instance, uint argument, uint spawn, INativeMemory memory, IFsDokanbanHost host) =>
		Construct(instance, argument, spawn, Dokanban02Vtable, Dokanban02TypeName, Dokanban02ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x006376D4 loader of dokanban02: allocates the archive (0x440 bytes), constructs it from
	/// <see cref="Dokanban02LoaderRecord"/> and stores it in <see cref="Dokanban02ArchiveGlobal"/> (zero when the allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006376D4)]
	public static void LoadDokanban02(INativeMemory memory, IFsDokanbanHost host) =>
		LoadArchive(Dokanban02ArchiveGlobal, Dokanban02LoaderRecord, memory, host);

	/// <summary>The 0x00637758 deleting destructor of dokanban03: runs <see cref="DestroyDokanban03"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637758)]
	public static void DeletingDestroyDokanban03(uint instance, uint flags, INativeMemory memory, IFsDokanbanHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyDokanban03(value, memory, host), host);

	/// <summary>The 0x0063777C destructor of dokanban03: stores <see cref="Dokanban03Vtable"/> and runs the parent destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063777C)]
	public static void DestroyDokanban03(uint instance, INativeMemory memory, IFsDokanbanHost host)
	{
		memory.WriteUInt32(instance, Dokanban03Vtable);
		host.DestroyParent(instance);
	}

	/// <summary>The 0x006377CC release of dokanban03: deletes the archive in 0x00A8F12C (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006377CC)]
	public static void ReleaseDokanban03(INativeMemory memory, IFsDokanbanHost host) =>
		ReleaseArchive(Dokanban03ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x006377EC factory of dokanban03 (cdecl, one argument): allocates the object (0xC8 bytes) and constructs it under the
	/// task list at 0x00ACA350.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006377EC)]
	public static uint CreateDokanban03(uint spawn, INativeMemory memory, IFsDokanbanHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructDokanban03(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00637868 constructor of dokanban03 (thiscall, two arguments): the same construction as dokanban02 with the
	/// dokanban03 vtable, type name and archive. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument of the parent constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00637868)]
	public static uint ConstructDokanban03(uint instance, uint argument, uint spawn, INativeMemory memory, IFsDokanbanHost host) =>
		Construct(instance, argument, spawn, Dokanban03Vtable, Dokanban03TypeName, Dokanban03ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x00637914 draw of dokanban03 (vtable slot 2): when the draw check passes, draws the node tree of its four sign
	/// branches at the position turned by the angle.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637914)]
	public static void DrawLargeSign(uint instance, INativeMemory memory, IFsDokanbanHost host)
	{
		if (!BeginDraw(instance, memory, host))
			return;
		uint root = memory.ReadUInt32(instance + 0x34);
		DrawNode(root, memory, host);
		host.PushMatrix();
		uint second = Child(root, memory);
		DrawNode(second, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		uint third = Child(second, memory);
		DrawNode(third, memory, host);
		host.PushMatrix();
		DrawNode(Child(third, memory), memory, host);
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();

		host.PushMatrix();
		uint branch1 = Sibling(Child(memory.ReadUInt32(instance + 0x34), memory), memory);
		DrawNode(branch1, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		uint branch1Child = Child(branch1, memory);
		DrawNode(branch1Child, memory, host);
		host.PushMatrix();
		DrawNode(Child(branch1Child, memory), memory, host);
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();

		host.PushMatrix();
		uint branch2 = Sibling(Sibling(Child(memory.ReadUInt32(instance + 0x34), memory), memory), memory);
		DrawNode(branch2, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		DrawNode(Child(branch2, memory), memory, host);
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();

		host.PushMatrix();
		uint branch3 = Sibling(Sibling(Sibling(Child(memory.ReadUInt32(instance + 0x34), memory), memory), memory), memory);
		DrawNode(branch3, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		uint branch3Child = Child(branch3, memory);
		DrawNode(branch3Child, memory, host);
		host.PushMatrix();
		DrawNode(Child(branch3Child, memory), memory, host);
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00637B5C loader of dokanban03: allocates the archive (0x440 bytes), constructs it from
	/// <see cref="Dokanban03LoaderRecord"/> and stores it in <see cref="Dokanban03ArchiveGlobal"/> (zero when the allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637B5C)]
	public static void LoadDokanban03(INativeMemory memory, IFsDokanbanHost host) =>
		LoadArchive(Dokanban03ArchiveGlobal, Dokanban03LoaderRecord, memory, host);

	private static uint Construct(uint instance, uint argument, uint spawn, uint vtable, uint typeName, uint archiveGlobal, INativeMemory memory, IFsDokanbanHost host)
	{
		host.ConstructParent(instance, argument);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeName));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + SpawnSlot), [spawn]);
		uint archive = memory.ReadUInt32(archiveGlobal);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + ModelTableOffset) + 8));
		uint textures = memory.ReadUInt32(memory.ReadUInt32(archive + ModelTableOffset) + 0xC);
		memory.WriteUInt32(instance + DrawRangeOffset, DrawRange);
		memory.WriteUInt32(instance + 0x24, textures);
		memory.WriteUInt32(instance + DrawHeightOffset, DrawHeight);
		return instance;
	}

	private static void LoadArchive(uint archiveGlobal, uint record, INativeMemory memory, IFsDokanbanHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, record);
		memory.WriteUInt32(archiveGlobal, archive);
	}

	private static void ReleaseArchive(uint archiveGlobal, INativeMemory memory, IFsDokanbanHost host)
	{
		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(archiveGlobal, 0);
	}

	private static bool BeginDraw(uint instance, INativeMemory memory, IFsDokanbanHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [range, height]) == 0)
			return false;
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		return true;
	}

	private static void DrawNode(uint node, INativeMemory memory, IFsDokanbanHost host)
	{
		host.TranslateMatrix(0, memory.ReadUInt32(node + 8), memory.ReadUInt32(node + 0xC), memory.ReadUInt32(node + 0x10));
		host.DrawModel(memory.ReadUInt32(node + 4));
	}

	private static uint Child(uint node, INativeMemory memory) => memory.ReadUInt32(node + 0x2C);

	private static uint Sibling(uint node, INativeMemory memory) => memory.ReadUInt32(node + 0x30);
}
