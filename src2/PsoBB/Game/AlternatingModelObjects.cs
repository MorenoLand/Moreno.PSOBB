using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the alternating model object (vtable <c>0x00B337B0</c>) and of the archive and texture globals it draws from.</summary>
public interface IAlternatingModelHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x0065FDA0: the destructor of the model object base (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyModelBase(uint instance);

	/// <summary>0x0065FE18: the model object base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	void ConstructModelBase(uint instance, uint parent, uint setData);

	/// <summary>0x0065FEEC: the model object base refresh the selection starts with (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RefreshModelBase(uint instance);

	/// <summary>0x0082E900: the absolute value of a float (cdecl-style one argument, ret 4; the result is the float in <c>st0</c>).</summary>
	/// <param name="valueBits">The raw float.</param>
	/// <returns>The absolute value.</returns>
	float AbsoluteValue(uint valueBits);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The entry count.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x0078EA50: the planar squared distance between two position records (cdecl, two arguments; the result is the float in <c>st0</c>).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007BA468: the base range probe (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument the caller received.</param>
	/// <param name="second">The second argument the caller received.</param>
	/// <returns>The probe result.</returns>
	uint ProbeRange(uint instance, uint first, uint second);

	/// <summary>Calls the vtable function <paramref name="function"/> with the object in <c>ecx</c> and two stack arguments (ret 8); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function the slot holds.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <returns>The result.</returns>
	uint CallRangeGate(uint instance, uint function, uint first, uint second);

	/// <summary>0x00829CC8: binds a texture list (thiscall).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes a copy of the head matrix onto the transformation stack (no arguments).</summary>
	void PushMatrixCopy();

	/// <summary>0x0082D838: translates the head of the transformation stack by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The position record.</param>
	void TranslateByVector(uint vector);

	/// <summary>0x0083A314: turns the head of the transformation stack by three angles (<c>ecx</c> = 0, first angle in <c>edx</c>, two stack arguments, ret 8).</summary>
	/// <param name="x">The first angle.</param>
	/// <param name="y">The second angle.</param>
	/// <param name="z">The third angle.</param>
	void RotateEuler(uint x, uint y, uint z);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DA80: pops the transformation stack (no arguments).</summary>
	void PopMatrix();

	/// <summary>0x0061CDB0: the debug print, a one-byte <c>ret</c> in this build (cdecl, two arguments).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void DebugPrint(uint first, uint second);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint OperatorNew(int size);

	/// <summary>0x005B7A84: constructs a model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive block.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The loader record.</param>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x006086E8: registers a model under a slot with its textures (cdecl, five arguments).</summary>
	/// <param name="slot">The slot.</param>
	/// <param name="model">The model.</param>
	/// <param name="textures">The texture list.</param>
	/// <param name="sizeBits">The raw float size.</param>
	/// <param name="flags">The flags.</param>
	void RegisterModelSlot(uint slot, uint model, uint textures, uint sizeBits, uint flags);

	/// <summary>0x00829DE0: releases the contents of a texture list (thiscall).</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);
}

/// <summary>
/// The alternating model object: a field model whose archive entry flips between two models with the parity of the truncated absolute value at +0x68
/// (entry index at +0xBC), drawn at its position and angles when the range gate accepts, plus the three tuning globals and the archive and texture
/// globals the model comes from.
/// </summary>
public static class AlternatingModelObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B337B0;

	/// <summary>The class id the constructor stores at +4.</summary>
	public const uint ClassGlobal = 0x009C8804;

	/// <summary>The collider template table the constructor registers (one entry).</summary>
	public const uint ColliderTable = 0x009C8808;

	/// <summary>The two entry indices the parity selects between (the table is indexed by the parity).</summary>
	public const uint EntryTable = 0x00938E98;

	/// <summary>The camera object whose position record at +0x178 the range test measures from.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The texture list global.</summary>
	public const uint TexturesGlobal = 0x00A8FA38;

	/// <summary>The archive global.</summary>
	public const uint ArchiveGlobal = 0x00A8FA3C;

	/// <summary>The first of the three tuning globals the initializer writes (1.0, 8.0 and 1.5).</summary>
	public const uint TuningGlobals = 0x00A8FA28;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint ArchiveRecord = 0x009C87F4;

	/// <summary>The name of the texture archive.</summary>
	public const uint TextureArchiveName = 0x00938EE4;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xC0;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the selected archive entry.</summary>
	public const uint EntryOffset = 0xBC;

	/// <summary>The vtable offset of the range gate the draw consults.</summary>
	public const uint RangeGateSlot = 0x24;

	/// <summary>The first two arguments of the debug print the refresh makes.</summary>
	public const uint RefreshDebugFirst = 0x0013001C;

	/// <summary>The second argument of that print.</summary>
	public const uint RefreshDebugSecond = 0x009314C8;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void SelectEntry(uint instance, INativeMemory memory, IAlternatingModelHost host)
	{
		float magnitude = host.AbsoluteValue(memory.ReadUInt32(instance + 0x68));
		int parity = FloatingPointMath.TruncateToInt32(magnitude) & 1;
		memory.WriteUInt32(instance + EntryOffset, memory.ReadUInt32(EntryTable + (uint)parity * 4));
	}

	/// <summary>The 0x006602E0 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006602E0)]
	public static void DeletingDestroy(uint instance, int flags, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => Destroy(address, memory, host), host);
	}

	/// <summary>The 0x00660304 destructor: stores the vtable, removes the object from the field entity table, releases its colliders and runs the model base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660304)]
	public static void Destroy(uint instance, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyModelBase(instance);
	}

	/// <summary>
	/// The 0x0066036C range check (vtable slot 9, ret 8): 1 when the squared radius (the second argument as a float) is greater than the planar squared
	/// distance from the camera to the object, otherwise the base range probe's result (a NaN distance counts as not greater).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument, which only the base probe receives.</param>
	/// <param name="second">The radius as a raw float.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result.</returns>
	[Original(0x0066036C)]
	public static uint CheckRange(uint instance, uint first, uint second, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float radius = BitConverter.UInt32BitsToSingle(second);
		double distance = host.PlanarDistanceSquared(memory.ReadUInt32(CameraGlobal) + 0x178, instance + 0x38);
		double radiusSquared = (double)radius * radius;
		if (radiusSquared > distance)
			return 1;
		return host.ProbeRange(instance, first, second);
	}

	/// <summary>
	/// The 0x006603BC draw (vtable slot 2): when the range gate (vtable slot +0x24, called with 400.0 and 50.0) accepts and the texture list exists, pushes a matrix
	/// copy, translates to +0x38, turns by the three angles at +0x5C, binds the textures, draws the archive entry at +0xBC and pops.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006603BC)]
	public static void Draw(uint instance, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint accepted = host.CallRangeGate(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeGateSlot), 0x43C80000, 0x42480000);
		if (accepted == 0)
			return;
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures == 0)
			return;
		host.BindTextures(textures);
		host.PushMatrixCopy();
		host.TranslateByVector(instance + 0x38);
		host.RotateEuler(memory.ReadUInt32(instance + 0x5C), memory.ReadUInt32(instance + 0x60), memory.ReadUInt32(instance + 0x64));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + EntryOffset));
		host.DrawModel(model);
		host.PopMatrix();
	}

	/// <summary>The 0x00660420 refresh (vtable slot 14): runs the model base refresh, selects the archive entry by the parity of the truncated absolute value at +0x68 and prints the debug message.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660420)]
	public static void Refresh(uint instance, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RefreshModelBase(instance);
		SelectEntry(instance, memory, host);
		host.DebugPrint(RefreshDebugFirst, RefreshDebugSecond);
	}

	/// <summary>The 0x00660478 resource release: releases and frees the texture list and clears its global, then deletes the archive (<c>0x004066A8</c> with 1) and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660478)]
	public static void ReleaseResources(INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextureList(textures);
			host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x006604BC factory (cdecl, one argument; not in functions.tsv): allocates <see cref="Size"/> bytes and constructs the object under <see cref="ParentGlobal"/>; zero when the allocation failed.</summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x006604BC)]
	public static uint Create(uint setData, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
	}

	/// <summary>
	/// The 0x00660538 constructor (ret 8): model base, vtable, class id, the archive entry selected by the parity of the truncated absolute value at +0x68,
	/// the collider table (one entry), bit 0x40000000 of the flags at +0x30 and the entity registration.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00660538)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructModelBase(instance, parent, setData);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassGlobal));
		SelectEntry(instance, memory, host);
		host.InitializeColliders(instance, ColliderTable, 1);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The 0x006605F0 tuning globals initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006605F0)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, BitConverter.SingleToUInt32Bits(1.0f));
		memory.WriteUInt32(TuningGlobals + 4, BitConverter.SingleToUInt32Bits(8.0f));
		memory.WriteUInt32(TuningGlobals + 8, BitConverter.SingleToUInt32Bits(1.5f));
	}

	/// <summary>
	/// The 0x00660610 resource loader: allocates and constructs the archive of <see cref="ArchiveRecord"/> (mode 5) and stores it (zero when the allocation failed),
	/// loads the texture archive and registers archive entries 0 and 1 as models 0x3C and 0x3D with those textures.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660610)]
	public static void LoadResources(INativeMemory memory, IAlternatingModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.OperatorNew(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, ArchiveRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint textures = host.LoadTextureArchive(TextureArchiveName);
		memory.WriteUInt32(TexturesGlobal, textures);
		for (uint index = 0; index < 2; index++)
		{
			uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index);
			host.RegisterModelSlot(0x3C + index, model, memory.ReadUInt32(TexturesGlobal), 0x41800000, 0);
		}
	}
}
