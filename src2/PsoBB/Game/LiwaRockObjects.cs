using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the liwa rock field objects (the <c>bm_o_rock_cave</c> / <c>fe_obj_liwa</c> family): field entities on the base
/// constructor <c>0x007B4B48</c> that draw one model and break apart into effects.
/// </summary>
public interface ILiwaRockHost : INativeObjectHost
{
	/// <summary>0x00632B0C: the destructor of the rock base class that the plain destructors chain to (thiscall).</summary>
	void DestroyRockBase(uint instance);

	/// <summary>0x00632C74: the destructor of the rock base variant that one destructor chains to (thiscall).</summary>
	void DestroyRockBaseVariant(uint instance);

	/// <summary>0x007B4B48: the field object constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructFieldObject(uint instance, uint parent);

	/// <summary>0x00634208: the constructor of the rock class the factory at 0x00634190 builds (thiscall, one argument, ret 4).</summary>
	void ConstructNextRock(uint instance, uint spawn);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004F7C84: the pause check (cdecl); the object does not step when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082EAB8: transforms a vector by a matrix (matrix in <c>ecx</c>, source in <c>edx</c>, destination on the stack).</summary>
	void TransformVector(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination);

	/// <summary>0x0082EBAC: adds the vector at <c>edx</c> to the vector at <c>ecx</c>, in place.</summary>
	void AddVector(Span<uint> vector, ReadOnlySpan<uint> other);

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x006441F4: constructs an effect object with its 19 parameter dwords (thiscall, two arguments, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters);

	/// <summary>0x0050B510: spawns the effect <paramref name="effect"/> at a position vector (cdecl).</summary>
	void SpawnEffect(uint position, int effect);

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x008113BC: raises the update flag on the object's entity record (cdecl).</summary>
	void FlagEntityRecord(uint instance);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);
}

/// <summary>
/// The liwa rock field objects: eight model classes (one archive entry each, vtables <c>0x00B2BCC0</c>, <c>0x00B2BD68</c>, <c>0x00B2BE10</c>,
/// <c>0x00B2BEB8</c>, <c>0x00B2BCF8</c>, <c>0x00B2BDA0</c>, <c>0x00B2BE48</c> and <c>0x00B2BEF0</c>) on two base constructors, with their
/// destructors, factories and the draw, step and break slots the vtables share.
/// </summary>
public static class LiwaRockObject
{
	/// <summary>The vtable the base constructor at <c>0x006338E8</c> leaves while it runs.</summary>
	public const uint VtableB2BBE0 = 0x00B2BBE0;

	/// <summary>The vtable the base constructor at <c>0x00633B80</c> leaves while it runs.</summary>
	public const uint VtableB2BC18 = 0x00B2BC18;

	/// <summary>The vtable the destructor at <c>0x0063323C</c> stores; the break and step slots belong to it.</summary>
	public const uint VtableB2BC60 = 0x00B2BC60;

	/// <summary>The global holding the parent task passed to the field object constructor.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The global holding the model archive of the rock models.</summary>
	public const uint ArchiveGlobal = 0x00A8F048;

	/// <summary>The global holding the model archive of the break effect models.</summary>
	public const uint EffectArchiveGlobal = 0x00A8F044;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xB4;

	/// <summary>The size of a break effect object.</summary>
	public const int EffectSize = 0x234;

	/// <summary>The matrix the break effect offsets are turned in.</summary>
	public const uint EffectMatrix = 0x00A21740;

	private const uint OwnerSlotBase = 0x009C6354;
	private const uint OwnerSlotVariant = 0x009C6358;
	private const uint FullColliderTable = 0x009C61E0;
	private const uint SmallColliderTable = 0x009C620C;
	private const uint EffectOffsets = 0x009330E0;
	private const uint EffectTemplate = 0x00933080;
	private const int EffectOffsetCount = 6;
	private const int EffectParameterCount = 19;

	private enum Parent
	{
		Base,
		Variant,
		Intermediate,
	}

	// ------------------------------------------------------------------------------------------------ base constructors

	/// <summary>The 0x006338E8 base constructor (thiscall): runs the field object constructor under the parent task, stores <see cref="VtableB2BBE0"/> and the owner slot, and sets +0xAC to 500.0 and +0xB0 to 0.</summary>
	[Original(0x006338E8)]
	public static uint ConstructBase(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldObject(instance, memory.ReadUInt32(ParentTaskGlobal));
		memory.WriteUInt32(instance, VtableB2BBE0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotBase));
		memory.WriteUInt32(instance + 0xAC, 0x43FA0000);
		memory.WriteUInt32(instance + 0xB0, 0);
		return instance;
	}

	/// <summary>The 0x00633B80 base constructor variant (thiscall): runs <see cref="ConstructBase"/>, then stores <see cref="VtableB2BC18"/> and its owner slot.</summary>
	[Original(0x00633B80)]
	public static uint ConstructBaseVariant(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ConstructBase(instance, memory, host);
		memory.WriteUInt32(instance, VtableB2BC18);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotVariant));
		return instance;
	}

	/// <summary>
	/// The shared body of the model constructors: runs the base constructor, stores the class vtable and owner slot, applies the spawn record
	/// through the vtable slot at +0x14, takes the model and textures of archive entry <paramref name="index"/>, sets +0xB0 to 40.0 and
	/// registers one collider set from <paramref name="table"/>.
	/// </summary>
	private static uint ConstructModel(uint instance, uint spawn, uint vtable, uint ownerGlobal, int index, uint table, bool variantBase, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (variantBase)
			ConstructBaseVariant(instance, memory, host);
		else
			ConstructBase(instance, memory, host);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ownerGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x14), [spawn]);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index));
		uint textures = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), index);
		memory.WriteUInt32(instance + 0xB0, 0x42200000);
		memory.WriteUInt32(instance + 0x24, textures);
		host.InitializeColliders(instance, table, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The shared body of the factories: allocates the object and runs <paramref name="construct"/> on it, or returns zero.</summary>
	private static uint CreateModel(Func<uint, uint> construct, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		construct(instance);
		return instance;
	}

	// ------------------------------------------------------------------------------------------------ model constructors

	/// <summary>The 0x00633830 constructor (thiscall, ret 4) of the class on vtable 0x00B2BCC0: archive entry 2, full collider table.</summary>
	[Original(0x00633830)]
	public static uint ConstructB2BCC0(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BCC0, 0x009C6360, 2, FullColliderTable, false, memory, host);

	/// <summary>The 0x00633998 constructor (thiscall, ret 4) of the class on vtable 0x00B2BD68: archive entry 2, full collider table.</summary>
	[Original(0x00633998)]
	public static uint ConstructB2BD68(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BD68, 0x009C6364, 2, FullColliderTable, false, memory, host);

	/// <summary>The 0x00633AC8 constructor (thiscall, ret 4) of the class on vtable 0x00B2BE10: archive entry 5, full collider table, variant base.</summary>
	[Original(0x00633AC8)]
	public static uint ConstructB2BE10(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BE10, 0x009C6368, 5, FullColliderTable, true, memory, host);

	/// <summary>The 0x00633C18 constructor (thiscall, ret 4) of the class on vtable 0x00B2BEB8: archive entry 2, full collider table.</summary>
	[Original(0x00633C18)]
	public static uint ConstructB2BEB8(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BEB8, 0x009C636C, 2, FullColliderTable, false, memory, host);

	/// <summary>The 0x00633D48 constructor (thiscall, ret 4) of the class on vtable 0x00B2BCF8: archive entry 1, small collider table.</summary>
	[Original(0x00633D48)]
	public static uint ConstructB2BCF8(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BCF8, 0x009C6370, 1, SmallColliderTable, false, memory, host);

	/// <summary>The 0x00633E78 constructor (thiscall, ret 4) of the class on vtable 0x00B2BDA0: archive entry 1, small collider table.</summary>
	[Original(0x00633E78)]
	public static uint ConstructB2BDA0(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BDA0, 0x009C6374, 1, SmallColliderTable, false, memory, host);

	/// <summary>The 0x00633FA8 constructor (thiscall, ret 4) of the class on vtable 0x00B2BE48: archive entry 4, small collider table, variant base.</summary>
	[Original(0x00633FA8)]
	public static uint ConstructB2BE48(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BE48, 0x009C6378, 4, SmallColliderTable, true, memory, host);

	/// <summary>The 0x006340D8 constructor (thiscall, ret 4) of the class on vtable 0x00B2BEF0: archive entry 1, small collider table.</summary>
	[Original(0x006340D8)]
	public static uint ConstructB2BEF0(uint instance, uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		ConstructModel(instance, spawn, 0x00B2BEF0, 0x009C637C, 1, SmallColliderTable, false, memory, host);

	// ------------------------------------------------------------------------------------------------ factories

	/// <summary>The 0x006337B8 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BCC0"/> on it and returns it, or zero.</summary>
	[Original(0x006337B8)]
	public static uint CreateB2BCC0(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BCC0(i, spawn, memory, host), host);

	/// <summary>The 0x00633920 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BD68"/> on it and returns it, or zero.</summary>
	[Original(0x00633920)]
	public static uint CreateB2BD68(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BD68(i, spawn, memory, host), host);

	/// <summary>The 0x00633A50 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BE10"/> on it and returns it, or zero.</summary>
	[Original(0x00633A50)]
	public static uint CreateB2BE10(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BE10(i, spawn, memory, host), host);

	/// <summary>The 0x00633BA0 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BEB8"/> on it and returns it, or zero.</summary>
	[Original(0x00633BA0)]
	public static uint CreateB2BEB8(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BEB8(i, spawn, memory, host), host);

	/// <summary>The 0x00633CD0 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BCF8"/> on it and returns it, or zero.</summary>
	[Original(0x00633CD0)]
	public static uint CreateB2BCF8(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BCF8(i, spawn, memory, host), host);

	/// <summary>The 0x00633E00 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BDA0"/> on it and returns it, or zero.</summary>
	[Original(0x00633E00)]
	public static uint CreateB2BDA0(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BDA0(i, spawn, memory, host), host);

	/// <summary>The 0x00633F30 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BE48"/> on it and returns it, or zero.</summary>
	[Original(0x00633F30)]
	public static uint CreateB2BE48(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BE48(i, spawn, memory, host), host);

	/// <summary>The 0x00634060 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2BEF0"/> on it and returns it, or zero.</summary>
	[Original(0x00634060)]
	public static uint CreateB2BEF0(uint spawn, INativeMemory memory, ILiwaRockHost host) =>
		CreateModel(i => ConstructB2BEF0(i, spawn, memory, host), host);

	/// <summary>The 0x00634190 factory (cdecl, one argument): allocates the object and runs the constructor at 0x00634208 on it, or returns zero.</summary>
	[Original(0x00634190)]
	public static uint CreateNextRock(uint spawn, ILiwaRockHost host) =>
		CreateModel(i => { host.ConstructNextRock(i, spawn); return i; }, host);

	// ------------------------------------------------------------------------------------------------ destructors

	private static void Destroy(uint instance, uint vtable, Parent parent, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		switch (parent)
		{
			case Parent.Base:
				host.DestroyRockBase(instance);
				break;
			case Parent.Variant:
				host.DestroyRockBaseVariant(instance);
				break;
			default:
				DestroyIntermediate(instance, memory, host);
				break;
		}
	}

	/// <summary>The 0x0063323C destructor: stores <see cref="VtableB2BC60"/>, then runs the rock base destructor.</summary>
	[Original(0x0063323C)]
	public static void DestroyIntermediate(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, VtableB2BC60);
		host.DestroyRockBase(instance);
	}

	/// <summary>The 0x00632F80 deleting destructor: runs <see cref="DestroyB2BD30"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00632F80)]
	public static void DeletingDestroyB2BD30(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2BD30(i, memory, host), host);

	/// <summary>The 0x00632FA4 destructor: stores vtable 0x00B2BD30, leaves the entity table, releases the colliders and runs the rock base destructor.</summary>
	[Original(0x00632FA4)]
	public static void DestroyB2BD30(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2BD30, Parent.Base, memory, host);

	/// <summary>The 0x0063300C deleting destructor: runs <see cref="DestroyB2BDD8"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0063300C)]
	public static void DeletingDestroyB2BDD8(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2BDD8(i, memory, host), host);

	/// <summary>The 0x00633030 destructor: stores vtable 0x00B2BDD8, leaves the entity table, releases the colliders and runs the rock base destructor.</summary>
	[Original(0x00633030)]
	public static void DestroyB2BDD8(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2BDD8, Parent.Base, memory, host);

	/// <summary>The 0x00633098 deleting destructor: runs <see cref="DestroyB2BE80"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00633098)]
	public static void DeletingDestroyB2BE80(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2BE80(i, memory, host), host);

	/// <summary>The 0x006330BC destructor: stores vtable 0x00B2BE80, leaves the entity table, releases the colliders and runs the rock base variant destructor.</summary>
	[Original(0x006330BC)]
	public static void DestroyB2BE80(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2BE80, Parent.Variant, memory, host);

	/// <summary>The 0x00633124 deleting destructor: runs <see cref="DestroyB2BF28"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00633124)]
	public static void DeletingDestroyB2BF28(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2BF28(i, memory, host), host);

	/// <summary>The 0x00633148 destructor: stores vtable 0x00B2BF28, leaves the entity table, releases the colliders and runs the rock base destructor.</summary>
	[Original(0x00633148)]
	public static void DestroyB2BF28(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2BF28, Parent.Base, memory, host);

	/// <summary>The 0x006331B0 deleting destructor: runs <see cref="DestroyB2BF60"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x006331B0)]
	public static void DeletingDestroyB2BF60(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2BF60(i, memory, host), host);

	/// <summary>The 0x006331D4 destructor: stores vtable 0x00B2BF60, leaves the entity table, releases the colliders and runs <see cref="DestroyIntermediate"/>.</summary>
	[Original(0x006331D4)]
	public static void DestroyB2BF60(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2BF60, Parent.Intermediate, memory, host);

	/// <summary>The 0x0063328C deleting destructor: runs <see cref="DestroyB2BFC0"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0063328C)]
	public static void DeletingDestroyB2BFC0(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2BFC0(i, memory, host), host);

	/// <summary>The 0x006332B0 destructor: stores vtable 0x00B2BFC0, leaves the entity table, releases the colliders and runs <see cref="DestroyIntermediate"/>.</summary>
	[Original(0x006332B0)]
	public static void DestroyB2BFC0(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2BFC0, Parent.Intermediate, memory, host);

	/// <summary>The 0x00633318 deleting destructor: runs <see cref="DestroyB2C020"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00633318)]
	public static void DeletingDestroyB2C020(uint instance, uint flags, INativeMemory memory, ILiwaRockHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), i => DestroyB2C020(i, memory, host), host);

	/// <summary>The 0x0063333C destructor: stores vtable 0x00B2C020, leaves the entity table, releases the colliders and runs <see cref="DestroyIntermediate"/>.</summary>
	[Original(0x0063333C)]
	public static void DestroyB2C020(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		Destroy(instance, 0x00B2C020, Parent.Intermediate, memory, host);

	// ------------------------------------------------------------------------------------------------ draw and release

	/// <summary>The shared draw check (vtable slot 9, called with +0xAC and +0xB0).</summary>
	private static bool PassesDrawCheck(uint instance, INativeMemory memory, ILiwaRockHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [memory.ReadUInt32(instance + 0xAC), memory.ReadUInt32(instance + 0xB0)]) != 0;

	/// <summary>The shared model pass of the draws: places the model at +0x38 turned by +0x60 and draws it with the textures at +0x24.</summary>
	private static void DrawPlacedModel(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
	}

	/// <summary>The 0x006333A4 draw (vtable slot 2): when the draw check passes, calls slot 12, draws the placed model, then calls slot 13.</summary>
	[Original(0x006333A4)]
	public static void DrawWithHooks(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!PassesDrawCheck(instance, memory, host))
			return;
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x30), []);
		DrawPlacedModel(instance, memory, host);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x34), []);
	}

	/// <summary>The 0x00633438 draw (vtable slot 2): when the draw check passes, draws the placed model.</summary>
	[Original(0x00633438)]
	public static void Draw(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (PassesDrawCheck(instance, memory, host))
			DrawPlacedModel(instance, memory, host);
	}

	/// <summary>The 0x006333FC release: deletes the effect model archive and the rock model archive, clearing their globals.</summary>
	[Original(0x006333FC)]
	public static void ReleaseArchives(INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(EffectArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(EffectArchiveGlobal, 0);
		}
		archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	// ------------------------------------------------------------------------------------------------ break

	/// <summary>
	/// The 0x00633480 break effect spawn (vtable slot 14): builds six effects from the offset table, each at the rock's position (+0x38) plus the
	/// offset turned by the heading at +0x60, with the effect model and textures of archive entry 0 to 5.
	/// </summary>
	[Original(0x00633480)]
	public static void SpawnBreakEffects(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> offsets = stackalloc uint[EffectOffsetCount * 3];
		for (int k = 0; k < offsets.Length; k++)
			offsets[k] = memory.ReadUInt32(EffectOffsets + (uint)(k * 4));
		Span<uint> parameters = stackalloc uint[EffectParameterCount];
		for (int k = 0; k < parameters.Length; k++)
			parameters[k] = memory.ReadUInt32(EffectTemplate + (uint)(k * 4));
		parameters[3] = memory.ReadUInt32(instance + 0x38);
		parameters[4] = memory.ReadUInt32(instance + 0x3C);
		parameters[5] = memory.ReadUInt32(instance + 0x40);
		parameters[14] = parameters[4];
		Span<uint> vector = stackalloc uint[3];
		for (int index = 0; index < EffectOffsetCount; index++)
		{
			offsets.Slice(index * 3, 3).CopyTo(vector);
			host.LoadMatrix(EffectMatrix);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformVector(0, vector, vector);
			host.PopMatrix();
			parameters[3] = memory.ReadUInt32(instance + 0x38);
			parameters[4] = memory.ReadUInt32(instance + 0x3C);
			parameters[5] = memory.ReadUInt32(instance + 0x40);
			host.AddVector(parameters.Slice(3, 3), vector);
			parameters[16] = host.GetArchiveModel(memory.ReadUInt32(EffectArchiveGlobal), index);
			parameters[17] = host.GetArchiveTextures(memory.ReadUInt32(EffectArchiveGlobal), index);
			uint effect = host.Allocate(EffectSize);
			if (effect != 0)
				host.ConstructEffect(effect, memory.ReadUInt32(ParentTaskGlobal), parameters);
		}
	}

	/// <summary>The 0x006336F8 break (vtable slot 15): calls slot 16, then spawns effects 0x45 and 0x46 at the rock's position (+0x38).</summary>
	[Original(0x006336F8)]
	public static void BreakEffects(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x40), []);
		host.SpawnEffect(instance + 0x38, 0x45);
		host.SpawnEffect(instance + 0x38, 0x46);
	}

	/// <summary>The 0x0063371C break sound (vtable slot 16): plays sound 0x44C at the rock's position (+0x38).</summary>
	[Original(0x0063371C)]
	public static void PlayBreakSound(uint instance, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.PlaySound(0x44C, instance + 0x38, 0, 0);
	}

	/// <summary>
	/// The 0x00633734 step (vtable slot 1): while the game is paused only slot 17 runs. Otherwise a broken rock (+0xB4 = 1) raises its entity
	/// record flag and sets bit 0 of the word at +8; a rock whose switch flag (+0xB8, below 0x100) is set breaks: +0xB4 becomes 1 and slots
	/// 15 and 14 run.
	/// </summary>
	[Original(0x00633734)]
	public static void Step(uint instance, INativeMemory memory, ILiwaRockHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPaused() == 1)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x44), []);
			return;
		}
		uint broken = memory.ReadUInt32(instance + 0xB4);
		if (broken != 0)
		{
			if (broken == 1)
			{
				host.FlagEntityRecord(instance);
				memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
				return;
			}
			memory.WriteUInt32(instance + 0xB4, 0);
		}
		int flag = unchecked((int)memory.ReadUInt32(instance + 0xB8));
		if (flag < 0 || flag >= 0x100)
			return;
		if ((byte)host.GetSwitchFlag((ushort)flag) != 1)
			return;
		uint vtable = memory.ReadUInt32(instance);
		memory.WriteUInt32(instance + 0xB4, 1);
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x3C), []);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x38), []);
	}
}
