using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the tri-model field objects: a swinging prop (vtable <c>0x00B2F928</c>) and three model classes
/// (vtables <c>0x00B2FE58</c>, <c>0x00B2FE88</c>, <c>0x00B2FEB8</c>) on a shared base (<c>0x00B2FE28</c>) that take their model from a
/// three-entry model table, with their field entity, matrix and model drawing services.
/// </summary>
public interface ITriModelHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor of the shared base (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA1F0: the field entity destructor the swing prop and the sibling classes run (thiscall).</summary>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a record of 11 dwords the caller built (thiscall, two arguments, ret 8).</summary>
	void InitializeColliderRecord(uint instance, ReadOnlySpan<uint> record, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00509590: spawns the child task of kind <paramref name="kind"/> at a position vector and returns it (cdecl, two arguments).</summary>
	uint SpawnChildTask(ReadOnlySpan<uint> position, int kind);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830B74: translates a matrix by three raw float words (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	void TranslateMatrixBy(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00645AE8: the part model of the global model set at index <paramref name="index"/> (cdecl).</summary>
	uint GetPartModel(int index);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082E1E8: draws a model record plainly (cdecl, one argument).</summary>
	void DrawModelRecord(uint record);

	/// <summary>0x0082E760: draws a model record through the second draw path (cdecl, one argument).</summary>
	void DrawModelRecordSecondPath(uint record);

	/// <summary>0x00830A28: draws a model record with a motion record at a frame (cdecl, three arguments).</summary>
	void DrawMotionRecord(uint record, uint motion, uint frame);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x007A954C: selects draw pass 3 through 0x00830B24 (cdecl).</summary>
	void SelectDrawPassThree();

	/// <summary>0x007A9558: selects draw pass 2 through 0x00830B24 (cdecl).</summary>
	void SelectDrawPassTwo();

	/// <summary>0x007A9564: selects draw pass 0 through 0x00830B24 (cdecl).</summary>
	void SelectDrawPassZero();

	/// <summary>0x0064835C: the constructor of the sibling class the factory at 0x006482E0 builds (thiscall, two arguments, ret 8).</summary>
	void ConstructSiblingObject(uint instance, uint parent, uint spawn);
}

/// <summary>
/// The swinging prop (vtable <c>0x00B2F928</c>): +0x90 is its phase (0 waiting, 1 swinging up, 2 swinging down), +0x94 the last end
/// reached, +0x98 the wait counter and +0x9C the swing offset.
/// </summary>
public static class TriModelSwing
{
	/// <summary>The offset the swing steps by each frame (2.0).</summary>
	public const uint StepGlobal = 0x00935B14;

	/// <summary>The upper swing limit (200.0).</summary>
	public const uint UpperLimitGlobal = 0x00935B10;

	/// <summary>The lower swing limit (-200.0).</summary>
	public const uint LowerLimitGlobal = 0x00935B18;

	/// <summary>The global holding the texture list the prop draws with.</summary>
	public const uint TextureListGlobal = 0x00A8F430;

	/// <summary>The global holding the part model set the prop draws part 8 of.</summary>
	private const int PartIndex = 8;

	/// <summary>The wait counter after a swing ends.</summary>
	private const uint WaitFrames = 0x12C;

	/// <summary>
	/// The 0x006472C8 step (vtable slot 0): while swinging up (+0x90 = 1) the offset at +0x9C grows by 2.0 and the swing ends when it
	/// reaches 200.0 (+0x94 = 1, +0x90 = 0); while swinging down (2) it shrinks by 2.0 and ends at or below -200.0 (+0x94 = 2). While
	/// waiting (0) the counter at +0x98 counts down; at 0 it is reset to 300 and the swing starts in the direction opposite to the last end.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006472C8)]
	public static void Step(uint instance, INativeMemory memory)
	{
		uint phase = memory.ReadUInt32(instance + 0x90);
		if (phase == 0)
		{
			int counter = unchecked((int)memory.ReadUInt32(instance + 0x98) - 1);
			if (counter > 0)
			{
				memory.WriteUInt32(instance + 0x98, unchecked((uint)counter));
				return;
			}
			uint last = memory.ReadUInt32(instance + 0x94);
			memory.WriteUInt32(instance + 0x98, WaitFrames);
			if (last != 2)
			{
				memory.WriteUInt32(instance + 0x90, 2);
				memory.WriteUInt32(instance + 0x9C, 0x43480000);
			}
			else
			{
				memory.WriteUInt32(instance + 0x90, 1);
				memory.WriteUInt32(instance + 0x9C, 0xC3480000);
			}
			return;
		}
		if (phase == 1)
		{
			double sum = (double)TriModelMemory.ReadSingle(memory, StepGlobal) + TriModelMemory.ReadSingle(memory, instance + 0x9C);
			double limit = TriModelMemory.ReadSingle(memory, UpperLimitGlobal);
			TriModelMemory.WriteSingle(memory, instance + 0x9C, (float)sum);
			if (!(sum >= limit))
				return;
			memory.WriteUInt32(instance + 0x94, 1);
			memory.WriteUInt32(instance + 0x90, 0);
			return;
		}
		if (phase != 2)
			return;
		double difference = (double)TriModelMemory.ReadSingle(memory, instance + 0x9C) - TriModelMemory.ReadSingle(memory, StepGlobal);
		double floor = TriModelMemory.ReadSingle(memory, LowerLimitGlobal);
		TriModelMemory.WriteSingle(memory, instance + 0x9C, (float)difference);
		if (difference > floor)
			return;
		memory.WriteUInt32(instance + 0x94, 2);
		memory.WriteUInt32(instance + 0x90, 0);
	}

	/// <summary>
	/// The 0x00647394 draw (vtable slot 1): when the prop is not waiting (+0x90 non-zero) and the draw gate (vtable slot 9) lets it
	/// through, draws part model 8 at the object position and heading, lifted by the swing offset at +0x9C.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647394)]
	public static void Draw(uint instance, INativeMemory memory, ITriModelHost host)
	{
		if (memory.ReadUInt32(instance + 0x90) == 0)
			return;
		if (TriModelMemory.CallDrawGate(instance, 0x44160000, 0x42480000, memory, host) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(TextureListGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.TranslateMatrixBy(0, 0, memory.ReadUInt32(instance + 0x9C), 0);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(host.GetPartModel(PartIndex));
		host.PopMatrix();
	}

	/// <summary>The 0x00647404 reset (vtable slot 10): zeroes the swing offset and starts a swing up (+0x90 = 1).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00647404)]
	public static void Reset(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0x9C, 0);
		memory.WriteUInt32(instance + 0x90, 1);
	}
}

/// <summary>Reads and writes the float fields and gates the tri-model objects share.</summary>
internal static class TriModelMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Calls vtable slot 9 (the draw gate) with two stack arguments, the first being <paramref name="first"/>.</summary>
	public static uint CallDrawGate(uint instance, uint first, uint second, INativeMemory memory, ITriModelHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [first, second]);
}

/// <summary>
/// The three model classes on the shared base (vtable <c>0x00B2FE28</c>): each takes its model from a slot of the three-entry model
/// table at <see cref="ModelTable"/> (index at +0xAC), registers one collider set and holds one or two child tasks it releases on destruction.
/// </summary>
public static class TriModelObjects
{
	/// <summary>The vtable of the shared base.</summary>
	public const uint BaseVtable = 0x00B2FE28;

	/// <summary>The vtable of the class that spawns two child tasks (+0xB8, +0xBC): model 0.</summary>
	public const uint VtableB2FE58 = 0x00B2FE58;

	/// <summary>The vtable of the class that spawns one child task (+0xB4): model 1.</summary>
	public const uint VtableB2FE88 = 0x00B2FE88;

	/// <summary>The vtable of the class that spawns one child task (+0xB4): model 2.</summary>
	public const uint VtableB2FEB8 = 0x00B2FEB8;

	/// <summary>The vtable slot the constructors hand the spawn record to (read from the base vtable, slot 5).</summary>
	public const uint SpawnSlotAddress = 0x00B2FE3C;

	/// <summary>The table of the three models the classes take, indexed by the value at +0xAC.</summary>
	public const uint ModelTable = 0x00A8F4B4;

	/// <summary>The parent task the factory of model 0 passes to the constructor.</summary>
	public const uint FirstParentGlobal = 0x00ACA330;

	/// <summary>The parent task the other factories pass to the constructors.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The size of the model 0 object.</summary>
	public const int InstanceSizeB2FE58 = 0xC0;

	/// <summary>The size of the model 1 and model 2 objects.</summary>
	public const int InstanceSizeB2FE88 = 0xB8;

	/// <summary>The size of the sibling class object the factory at 0x006482E0 builds.</summary>
	public const int SiblingInstanceSize = 0x90;

	private const uint TypeGlobalB2FE58 = 0x009C7134;
	private const uint TypeGlobalB2FE88 = 0x009C7138;
	private const uint TypeGlobalB2FEB8 = 0x009C713C;
	private const uint ColliderOffsetsGlobal = 0x00935C40;
	private const uint LiftGlobal = 0x00935C1C;
	private const uint UpperLiftGlobal = 0x00935C24;
	private const uint TexturesB2FE58 = 0x00A8F49C;
	private const uint TexturesB2FE88 = 0x00A8F4A0;
	private const uint TexturesB2FEB8 = 0x00A8F4A4;
	private const uint SmoothingGlobalB2FE88 = 0x00935C08;
	private const uint SmoothingGlobalB2FEB8 = 0x00935BF4;
	private const uint WrapTableB2FE88 = 0x00935B48;
	private const uint WrapTableB2FEB8 = 0x00935B40;

	// ------------------------------------------------------------------------------------------------ destructors

	private static void ReleaseTask(uint instance, uint offset, INativeMemory memory)
	{
		uint task = memory.ReadUInt32(instance + offset);
		if (task == 0)
			return;
		memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));
		memory.WriteUInt32(instance + offset, 0);
	}

	/// <summary>The 0x0064741C deleting destructor of the shared base: runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064741C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006474FC destructor of the shared base: stores <see cref="BaseVtable"/>, unregisters the entity when its collider buffer (+0xA4) exists, releases the colliders and runs the entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006474FC)]
	public static void Destroy(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint colliders = memory.ReadUInt32(instance + 0xA4);
		memory.WriteUInt32(instance, BaseVtable);
		if (colliders != 0)
		{
			host.UnregisterEntity(instance);
			host.ReleaseColliders(instance);
		}
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x00647440 deleting destructor of the class on vtable 0x00B2FE58.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647440)]
	public static void DeletingDestroyB2FE58(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FE58(value, memory, host), host);

	/// <summary>The 0x00647464 destructor of the class on vtable 0x00B2FE58: stores the vtable, releases the child tasks at +0xB8 and +0xBC, then runs <see cref="Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647464)]
	public static void DestroyB2FE58(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint first = memory.ReadUInt32(instance + 0xB8);
		memory.WriteUInt32(instance, VtableB2FE58);
		if (first != 0)
		{
			memory.WriteUInt16(first + 8, (ushort)(memory.ReadUInt16(first + 8) | 1));
			memory.WriteUInt32(instance + 0xB8, 0);
		}
		ReleaseTask(instance, 0xBC, memory);
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x0064756C deleting destructor of the class on vtable 0x00B2FE88.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064756C)]
	public static void DeletingDestroyB2FE88(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FE88(value, memory, host), host);

	/// <summary>The 0x00647590 destructor of the class on vtable 0x00B2FE88: stores the vtable, releases the child task at +0xB4, then runs <see cref="Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647590)]
	public static void DestroyB2FE88(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint task = memory.ReadUInt32(instance + 0xB4);
		memory.WriteUInt32(instance, VtableB2FE88);
		if (task != 0)
		{
			memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));
			memory.WriteUInt32(instance + 0xB4, 0);
		}
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x00647604 deleting destructor of the class on vtable 0x00B2FEB8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647604)]
	public static void DeletingDestroyB2FEB8(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FEB8(value, memory, host), host);

	/// <summary>The 0x00647628 destructor of the class on vtable 0x00B2FEB8: stores the vtable, releases the child task at +0xB4, then runs <see cref="Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647628)]
	public static void DestroyB2FEB8(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint task = memory.ReadUInt32(instance + 0xB4);
		memory.WriteUInt32(instance, VtableB2FEB8);
		if (task != 0)
		{
			memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));
			memory.WriteUInt32(instance + 0xB4, 0);
		}
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x0064769C deleting destructor of the sibling class on vtable 0x00B2FEE8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064769C)]
	public static void DeletingDestroyB2FEE8(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FEE8(value, memory, host), host);

	/// <summary>The 0x006476C0 destructor of the sibling class on vtable 0x00B2FEE8: stores the vtable, then runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006476C0)]
	public static void DestroyB2FEE8(uint instance, INativeMemory memory, ITriModelHost host) =>
		DestroyFieldEntityVariant(instance, 0x00B2FEE8, memory, host);

	/// <summary>The 0x00647710 deleting destructor of the sibling class on vtable 0x00B2FF14.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647710)]
	public static void DeletingDestroyB2FF14(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FF14(value, memory, host), host);

	/// <summary>The 0x00647734 destructor of the sibling class on vtable 0x00B2FF14: stores the vtable, then runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647734)]
	public static void DestroyB2FF14(uint instance, INativeMemory memory, ITriModelHost host) =>
		DestroyFieldEntityVariant(instance, 0x00B2FF14, memory, host);

	/// <summary>The 0x00647784 deleting destructor of the class on vtable 0x00B2FF40.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647784)]
	public static void DeletingDestroyB2FF40(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FF40(value, memory, host), host);

	/// <summary>The 0x006477A8 destructor of the class on vtable 0x00B2FF40: stores the vtable, releases the child task at +0xB8, then runs <see cref="Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006477A8)]
	public static void DestroyB2FF40(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint task = memory.ReadUInt32(instance + 0xB8);
		memory.WriteUInt32(instance, 0x00B2FF40);
		if (task != 0)
		{
			memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));
			memory.WriteUInt32(instance + 0xB8, 0);
		}
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x0064781C deleting destructor of the class on vtable 0x00B2FF70.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064781C)]
	public static void DeletingDestroyB2FF70(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FF70(value, memory, host), host);

	/// <summary>The 0x00647840 destructor of the class on vtable 0x00B2FF70: stores the vtable, then runs <see cref="Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647840)]
	public static void DestroyB2FF70(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, 0x00B2FF70);
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x00647890 deleting destructor of the sibling class on vtable 0x00B2FFA4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647890)]
	public static void DeletingDestroyB2FFA4(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FFA4(value, memory, host), host);

	/// <summary>The 0x006478B4 destructor of the sibling class on vtable 0x00B2FFA4: stores the vtable, then runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006478B4)]
	public static void DestroyB2FFA4(uint instance, INativeMemory memory, ITriModelHost host) =>
		DestroyFieldEntityVariant(instance, 0x00B2FFA4, memory, host);

	/// <summary>The 0x00647904 deleting destructor of the sibling class on vtable 0x00B2FFD0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647904)]
	public static void DeletingDestroyB2FFD0(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB2FFD0(value, memory, host), host);

	/// <summary>The 0x00647928 destructor of the sibling class on vtable 0x00B2FFD0: stores the vtable, then runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647928)]
	public static void DestroyB2FFD0(uint instance, INativeMemory memory, ITriModelHost host) =>
		DestroyFieldEntityVariant(instance, 0x00B2FFD0, memory, host);

	/// <summary>The 0x00647978 deleting destructor of the class on vtable 0x00B30000.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647978)]
	public static void DeletingDestroyB30000(uint instance, uint flags, INativeMemory memory, ITriModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB30000(value, memory, host), host);

	/// <summary>The 0x0064799C destructor of the class on vtable 0x00B30000: stores the vtable, releases the child task at +0x2C, then runs the task-object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064799C)]
	public static void DestroyB30000(uint instance, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint task = memory.ReadUInt32(instance + 0x2C);
		memory.WriteUInt32(instance, 0x00B30000);
		if (task != 0)
		{
			memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));
			memory.WriteUInt32(instance + 0x2C, 0);
		}
		host.DestroyBase(instance);
	}

	private static void DestroyFieldEntityVariant(uint instance, uint vtable, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.DestroyFieldEntity(instance);
	}

	// ------------------------------------------------------------------------------------------------ constructors

	/// <summary>
	/// The start the three constructors share: runs the entity base constructor under <paramref name="parent"/>, stores <see cref="BaseVtable"/>,
	/// hands the spawn record to vtable slot 5, sets the model index at +0xAC and, when the model exists, registers a collider set of the given
	/// radius and zeroes +0xB0; otherwise clears the collider buffer at +0xA4.
	/// </summary>
	private static void ConstructStart(uint instance, uint parent, uint spawn, uint index, uint radius, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [spawn]);
		memory.WriteUInt32(instance + 0xAC, index);
		if (memory.ReadUInt32(ModelTable + index * 4) != 0)
		{
			uint[] record =
			[
				0, 0, 0, radius, 0, memory.ReadUInt32(ColliderOffsetsGlobal), memory.ReadUInt32(ColliderOffsetsGlobal + 4), 0, 0, 0, 0,
			];
			host.InitializeColliderRecord(instance, record, 1);
			host.RegisterEntity(instance);
		}
		else
		{
			memory.WriteUInt32(instance + 0xA4, 0);
		}
		memory.WriteUInt32(instance + 0xB0, 0);
	}

	/// <summary>Builds the position record of a child task: the object position, its height raised by <paramref name="lift"/> (a float added in double precision).</summary>
	private static uint[] LiftedPosition(uint instance, float lift, INativeMemory memory) =>
	[
		memory.ReadUInt32(instance + 0x38),
		BitConverter.SingleToUInt32Bits((float)((double)TriModelMemory.ReadSingle(memory, instance + 0x3C) + lift)),
		memory.ReadUInt32(instance + 0x40),
	];

	/// <summary>
	/// The 0x00647A84 constructor (thiscall, two arguments, ret 8) of the class on vtable 0x00B2FE58: model 0 with collider radius 13.0, then two child
	/// tasks (kinds 0x90 and 0x91) lifted 4.0 and 25.0 above the object when the model exists.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00647A84)]
	public static uint ConstructB2FE58(uint instance, uint parent, uint spawn, INativeMemory memory, ITriModelHost host)
	{
		ConstructStart(instance, parent, spawn, 0, 0x41500000, memory, host);
		uint index = memory.ReadUInt32(instance + 0xAC);
		memory.WriteUInt32(instance, VtableB2FE58);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobalB2FE58));
		if (memory.ReadUInt32(unchecked(ModelTable + index * 4)) != 0)
		{
			uint first = host.SpawnChildTask(LiftedPosition(instance, TriModelMemory.ReadSingle(memory, LiftGlobal), memory), 0x90);
			memory.WriteUInt32(instance + 0xB8, first);
			uint[] second =
			[
				memory.ReadUInt32(instance + 0x38),
				BitConverter.SingleToUInt32Bits((float)((double)TriModelMemory.ReadSingle(memory, UpperLiftGlobal) + TriModelMemory.ReadSingle(memory, instance + 0x3C))),
				memory.ReadUInt32(instance + 0x40),
			];
			memory.WriteUInt32(instance + 0xBC, host.SpawnChildTask(second, 0x91));
		}
		else
		{
			memory.WriteUInt32(instance + 0xB8, 0);
			memory.WriteUInt32(instance + 0xBC, 0);
		}
		return instance;
	}

	private static uint ConstructSingleTask(uint instance, uint vtable, uint typeGlobal, INativeMemory memory, ITriModelHost host)
	{
		uint index = memory.ReadUInt32(instance + 0xAC);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeGlobal));
		if (memory.ReadUInt32(unchecked(ModelTable + index * 4)) != 0)
			memory.WriteUInt32(instance + 0xB4, host.SpawnChildTask(LiftedPosition(instance, TriModelMemory.ReadSingle(memory, LiftGlobal), memory), 0x90));
		else
			memory.WriteUInt32(instance + 0xB4, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00647D5C constructor (thiscall, two arguments, ret 8) of the class on vtable 0x00B2FE88: model 1 with collider radius 13.0, then one
	/// child task (kind 0x90) lifted 4.0 above the object when the model exists.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00647D5C)]
	public static uint ConstructB2FE88(uint instance, uint parent, uint spawn, INativeMemory memory, ITriModelHost host)
	{
		ConstructStart(instance, parent, spawn, 1, 0x41500000, memory, host);
		return ConstructSingleTask(instance, VtableB2FE88, TypeGlobalB2FE88, memory, host);
	}

	/// <summary>
	/// The 0x00648050 constructor (thiscall, two arguments, ret 8) of the class on vtable 0x00B2FEB8: model 2 with collider radius 22.5, then one
	/// child task (kind 0x90) lifted 4.0 above the object when the model exists.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00648050)]
	public static uint ConstructB2FEB8(uint instance, uint parent, uint spawn, INativeMemory memory, ITriModelHost host)
	{
		ConstructStart(instance, parent, spawn, 2, 0x41B40000, memory, host);
		return ConstructSingleTask(instance, VtableB2FEB8, TypeGlobalB2FEB8, memory, host);
	}

	// ------------------------------------------------------------------------------------------------ factories

	private static uint Create(int size, uint parentGlobal, uint spawn, Action<uint, uint> construct, INativeMemory memory, ITriModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(size);
		if (instance == 0)
			return 0;
		construct(instance, memory.ReadUInt32(parentGlobal));
		return instance;
	}

	/// <summary>The 0x00647A08 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2FE58"/> under the parent at 0x00ACA330 and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation fails.</returns>
	[Original(0x00647A08)]
	public static uint CreateB2FE58(uint spawn, INativeMemory memory, ITriModelHost host) =>
		Create(InstanceSizeB2FE58, FirstParentGlobal, spawn, (i, parent) => ConstructB2FE58(i, parent, spawn, memory, host), memory, host);

	/// <summary>The 0x00647CE0 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2FE88"/> and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation fails.</returns>
	[Original(0x00647CE0)]
	public static uint CreateB2FE88(uint spawn, INativeMemory memory, ITriModelHost host) =>
		Create(InstanceSizeB2FE88, ParentGlobal, spawn, (i, parent) => ConstructB2FE88(i, parent, spawn, memory, host), memory, host);

	/// <summary>The 0x00647FD4 factory (cdecl, one argument): allocates the object, runs <see cref="ConstructB2FEB8"/> and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation fails.</returns>
	[Original(0x00647FD4)]
	public static uint CreateB2FEB8(uint spawn, INativeMemory memory, ITriModelHost host) =>
		Create(InstanceSizeB2FE88, ParentGlobal, spawn, (i, parent) => ConstructB2FEB8(i, parent, spawn, memory, host), memory, host);

	/// <summary>The 0x006482E0 factory (cdecl, one argument): allocates the sibling object and runs the constructor at 0x0064835C on it, or returns zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation fails.</returns>
	[Original(0x006482E0)]
	public static uint CreateSibling(uint spawn, INativeMemory memory, ITriModelHost host) =>
		Create(SiblingInstanceSize, ParentGlobal, spawn, (i, parent) => host.ConstructSiblingObject(i, parent, spawn), memory, host);

	// ------------------------------------------------------------------------------------------------ steps

	/// <summary>
	/// The 0x00647C30 step (vtable slot 1 of the class on 0x00B2FE58): when the model at the table entry of +0xAC exists, advances the counter at
	/// +0xB4 by 2, or by -253 once the advanced value reaches 255.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00647C30)]
	public static void StepB2FE58(uint instance, INativeMemory memory)
	{
		if (memory.ReadUInt32(unchecked(ModelTable + memory.ReadUInt32(instance + 0xAC) * 4)) == 0)
			return;
		int counter = unchecked((int)memory.ReadUInt32(instance + 0xB4));
		int next = unchecked(counter + 2);
		memory.WriteUInt32(instance + 0xB4, next < 0xFF ? unchecked((uint)next) : unchecked((uint)(counter - 253)));
	}

	/// <summary>
	/// The shared scroll step of the classes on 0x00B2FE88 and 0x00B2FEB8: the offset at +0xB0 grows by the scroll constant and, unless it is
	/// still below the (unsigned) frame count of the model's motion minus one, falls back by that count.
	/// </summary>
	private static void StepScroll(uint instance, uint smoothingGlobal, uint wrapTable, INativeMemory memory)
	{
		uint model = memory.ReadUInt32(unchecked(ModelTable + memory.ReadUInt32(instance + 0xAC) * 4));
		if (model == 0)
			return;
		double sum = (double)TriModelMemory.ReadSingle(memory, smoothingGlobal) + TriModelMemory.ReadSingle(memory, instance + 0xB0);
		uint motion = memory.ReadUInt32(model + 0x430);
		uint frames = unchecked(memory.ReadUInt32(memory.ReadUInt32(motion + 0xC) + 4) - 1);
		double count = (double)unchecked((int)frames) + TriModelMemory.ReadSingle(memory, unchecked(wrapTable + (frames >> 31) * 4));
		if (count > sum)
			TriModelMemory.WriteSingle(memory, instance + 0xB0, (float)sum);
		else
			TriModelMemory.WriteSingle(memory, instance + 0xB0, (float)(sum - count));
	}

	/// <summary>
	/// The 0x00647ED0 step (vtable slot 1 of the class on 0x00B2FE88): scrolls the offset at +0xB0 by 0.2, wrapping it by the frame count of
	/// the model's motion (see <see cref="StepScroll"/>); does nothing without the model.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00647ED0)]
	public static void StepB2FE88(uint instance, INativeMemory memory) =>
		StepScroll(instance, SmoothingGlobalB2FE88, WrapTableB2FE88, memory);

	/// <summary>
	/// The 0x006481C4 step (vtable slot 1 of the class on 0x00B2FEB8): the same scroll as <see cref="StepB2FE88"/> with its own constant and
	/// unsigned-correction table.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006481C4)]
	public static void StepB2FEB8(uint instance, INativeMemory memory) =>
		StepScroll(instance, SmoothingGlobalB2FEB8, WrapTableB2FEB8, memory);

	// ------------------------------------------------------------------------------------------------ draws

	private static void BeginDraw(uint instance, uint textureGlobal, INativeMemory memory, ITriModelHost host)
	{
		host.BindTextures(memory.ReadUInt32(textureGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
	}

	/// <summary>
	/// The 0x00647C68 draw (vtable slot 2 of the class on 0x00B2FE58): when the model exists and the draw gate (vtable slot 9) lets it through,
	/// draws the model's records at +0x18 and +0x8 of its part table at the object position and heading.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647C68)]
	public static void DrawB2FE58(uint instance, INativeMemory memory, ITriModelHost host)
	{
		uint model = memory.ReadUInt32(unchecked(ModelTable + memory.ReadUInt32(instance + 0xAC) * 4));
		if (model == 0)
			return;
		if (TriModelMemory.CallDrawGate(instance, 0x44480000, 0x42480000, memory, host) == 0)
			return;
		BeginDraw(instance, TexturesB2FE58, memory, host);
		host.DrawModelRecord(memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x18));
		host.DrawModelRecord(memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x8));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00647F30 draw (vtable slot 2 of the class on 0x00B2FE88): when the model exists and the draw gate lets it through, draws the model's
	/// part at +0x28 posed by its motion at the scroll offset +0xB0 in draw pass 3, then again in pass 2, and restores pass 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647F30)]
	public static void DrawB2FE88(uint instance, INativeMemory memory, ITriModelHost host)
	{
		uint model = memory.ReadUInt32(unchecked(ModelTable + memory.ReadUInt32(instance + 0xAC) * 4));
		if (model == 0)
			return;
		if (TriModelMemory.CallDrawGate(instance, 0x44480000, 0x42480000, memory, host) == 0)
			return;
		BeginDraw(instance, TexturesB2FE88, memory, host);
		host.SelectDrawPassThree();
		host.DrawPosedModel(memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x28), memory.ReadUInt32(memory.ReadUInt32(model + 0x430) + 0x14), memory.ReadUInt32(instance + 0xB0));
		host.SelectDrawPassTwo();
		host.DrawPosedModel(memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x28), memory.ReadUInt32(memory.ReadUInt32(model + 0x430) + 0x14), memory.ReadUInt32(instance + 0xB0));
		host.SelectDrawPassZero();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00648224 draw (vtable slot 2 of the class on 0x00B2FEB8): when the model exists and the draw gate lets it through, draws the records at
	/// +0x98 and +0x88 of its part table through the second path, then the records at +0x78 and +0x68 with the motion records at +0xC and +0x4
	/// and the scroll offset +0xB0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00648224)]
	public static void DrawB2FEB8(uint instance, INativeMemory memory, ITriModelHost host)
	{
		uint model = memory.ReadUInt32(unchecked(ModelTable + memory.ReadUInt32(instance + 0xAC) * 4));
		if (model == 0)
			return;
		if (TriModelMemory.CallDrawGate(instance, 0x44480000, 0x42480000, memory, host) == 0)
			return;
		BeginDraw(instance, TexturesB2FEB8, memory, host);
		host.DrawModelRecordSecondPath(memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x98));
		host.DrawModelRecordSecondPath(memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x88));
		host.DrawMotionRecord(
			memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x78),
			memory.ReadUInt32(memory.ReadUInt32(model + 0x430) + 0xC),
			memory.ReadUInt32(instance + 0xB0));
		host.DrawMotionRecord(
			memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 0x68),
			memory.ReadUInt32(memory.ReadUInt32(model + 0x430) + 0x4),
			memory.ReadUInt32(instance + 0xB0));
		host.PopMatrix();
	}
}
