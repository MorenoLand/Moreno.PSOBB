using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the fade model field objects (vtables <c>0x00B34C48</c> and <c>0x00B34C78</c>): field entities with a fade controller at +0xAC that draw one archive model.</summary>
public interface IFadeModelFieldHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0057713C: constructs the fade controller (thiscall).</summary>
	void ConstructFade(uint fade);

	/// <summary>0x0057739C: starts the fade controller (thiscall).</summary>
	void StartFade(uint fade);

	/// <summary>0x005771A4: steps the fade controller (thiscall).</summary>
	void StepFade(uint fade);

	/// <summary>0x005770EC: the fade controller destructor (thiscall).</summary>
	void DestroyFade(uint fade);

	/// <summary>0x00577234: sets the fade direction to decreasing (thiscall).</summary>
	void SetFadeDecreasing(uint fade);

	/// <summary>0x0057723C: sets the fade direction to increasing (thiscall).</summary>
	void SetFadeIncreasing(uint fade);

	/// <summary>0x00577244: whether the fade is below its threshold (thiscall).</summary>
	uint IsFadeBelowThreshold(uint fade);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x00830AA0 (ecx 0, point in <c>edx</c>, destination pushed, ret 4): transforms a point by the matrix-stack head into <paramref name="destination"/>.</summary>
	void TransformPoint(uint point, Span<float> destination);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x00829CC8: makes a texture list current (thiscall).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0065F960: creates a spawn handle from a 0x3C byte record (cdecl, record address); returns the handle.</summary>
	uint CreateSpawnHandle(ReadOnlySpan<uint> record);
}

/// <summary>The functions the two fade model field objects share, parameterized by the class constants.</summary>
internal static class FadeModelFieldCommon
{
	public const int FadeOffset = 0xAC;
	public const int HandleOffset = 0xC8;

	public static void Destroy(uint instance, uint vtable, INativeMemory memory, IFadeModelFieldHost host)
	{
		memory.WriteUInt32(instance, vtable);
		NativeObjects.ReleaseChild(instance, HandleOffset, memory);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFade(instance + FadeOffset);
		host.DestroyEntityBase(instance);
	}

	public static void Draw(uint instance, uint archiveGlobal, uint thresholdGlobal, INativeMemory memory, IFadeModelFieldHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43C80000, 0x41A00000]) == 0)
			return;
		uint point = instance + 0x38;
		Span<float> view = stackalloc float[3];
		host.TransformPoint(point, view);
		uint fade = instance + FadeOffset;
		if ((double)view[2] > BitConverter.UInt32BitsToSingle(memory.ReadUInt32(thresholdGlobal)))
			host.SetFadeDecreasing(fade);
		else
			host.SetFadeIncreasing(fade);
		uint below = 0;
		if (host.GetBuildMode() != 1)
		{
			below = host.IsFadeBelowThreshold(fade);
			if (below != 0)
				host.CallVirtual(fade, memory.ReadUInt32(memory.ReadUInt32(fade) + 0x18), []);
		}
		host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(archiveGlobal), 0));
		host.PushMatrix();
		host.TranslateMatrix(point);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(archiveGlobal), 0));
		host.PopMatrix();
		if (below != 0)
			host.CallVirtual(fade, memory.ReadUInt32(memory.ReadUInt32(fade) + 0x1C), []);
	}

	public static uint Construct(uint instance, uint parent, uint spawn, uint vtable, uint typeGlobal, uint colliderTable, uint heightBits,
		INativeMemory memory, IFadeModelFieldHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, vtable);
		host.ConstructFade(instance + FadeOffset);
		uint table = memory.ReadUInt32(instance);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(table + 0x14), [spawn]);
		host.InitializeColliders(instance, colliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterEntity(instance);
		Span<uint> record = stackalloc uint[15];
		for (uint index = 0; index < 15; index++)
			record[(int)index] = memory.ReadUInt32(spawn + 4 * index);
		record[9] = 0x42000000;
		record[10] = heightBits;
		record[11] = 0x41400000;
		memory.WriteUInt32(instance + HandleOffset, host.CreateSpawnHandle(record));
		host.StartFade(instance + FadeOffset);
		return instance;
	}
}

/// <summary>The narrow fade model field object (vtable <c>0x00B34C48</c>, 0xCC bytes): draws model 0 of the narrow archive at its position while its fade controller runs.</summary>
public static class FadeModelFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34C48;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xCC;

	/// <summary>The global holding the parent task the factory passes.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C9428;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C9430;

	/// <summary>The global holding the depth above which the fade decreases.</summary>
	public const uint DepthThresholdGlobal = 0x00939914;

	/// <summary>The 0x00667C5C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667C5C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFadeModelFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00667C80 destructor: stores the vtable, marks the spawn handle at +0xC8 for release and clears it, unregisters the object, releases its colliders, destroys the fade controller and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667C80)]
	public static void Destroy(uint instance, INativeMemory memory, IFadeModelFieldHost host) =>
		FadeModelFieldCommon.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x00667DE4 step (vtable slot 1 of both fade model classes): steps the fade controller at +0xAC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667DE4)]
	public static void Step(uint instance, IFadeModelFieldHost host) => host.StepFade(instance + FadeModelFieldCommon.FadeOffset);

	/// <summary>
	/// The 0x00667DF0 draw (vtable slot 2): after the virtual check at slot 9 passes, sets the fade direction by the transformed depth of the position (+0x38),
	/// steps the fade outside the build mode, and draws model 0 of the narrow archive turned by +0x60, firing the fade virtuals at +0x18 before and +0x1C after when it was below its threshold.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667DF0)]
	public static void Draw(uint instance, INativeMemory memory, IFadeModelFieldHost host) =>
		FadeModelFieldCommon.Draw(instance, FieldEffectArchiveResources.NarrowArchiveGlobal, DepthThresholdGlobal, memory, host);

	/// <summary>The 0x00667EC8 factory (cdecl, one argument): allocates the object and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00667EC8)]
	public static uint Create(uint spawn, INativeMemory memory, IFadeModelFieldHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
	}

	/// <summary>
	/// The 0x00667F44 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable, constructs the fade controller, stores the type word, applies the spawn record through slot 5,
	/// initializes and updates the colliders and registers the entity. It then creates the spawn handle (+0xC8) from a copy of the spawn record whose +0x24..+0x2C is 32.0, 20.0 and 12.0, and starts the fade.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00667F44)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFadeModelFieldHost host) =>
		FadeModelFieldCommon.Construct(instance, parent, spawn, Vtable, TypeGlobal, ColliderTable, 0x41A00000, memory, host);
}

/// <summary>The wide fade model field object (vtable <c>0x00B34C78</c>, 0xCC bytes): the narrow object's sibling that draws the wide archive and spawns a larger handle.</summary>
public static class WideFadeModelFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34C78;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xCC;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C942C;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C945C;

	/// <summary>The global holding the depth above which the fade decreases.</summary>
	public const uint DepthThresholdGlobal = 0x009398FC;

	/// <summary>The 0x00667D20 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667D20)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFadeModelFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00667D44 destructor: the narrow object's destructor with this class's vtable.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667D44)]
	public static void Destroy(uint instance, INativeMemory memory, IFadeModelFieldHost host) =>
		FadeModelFieldCommon.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x006680BC draw (vtable slot 2): the narrow object's draw with the wide archive and its own depth threshold.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006680BC)]
	public static void Draw(uint instance, INativeMemory memory, IFadeModelFieldHost host) =>
		FadeModelFieldCommon.Draw(instance, FieldEffectArchiveResources.WideArchiveGlobal, DepthThresholdGlobal, memory, host);

	/// <summary>The 0x00668194 factory (cdecl, one argument): allocates the object and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00668194)]
	public static uint Create(uint spawn, INativeMemory memory, IFadeModelFieldHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, memory.ReadUInt32(FadeModelFieldObject.ParentGlobal), spawn, memory, host);
	}

	/// <summary>The 0x00668210 constructor (thiscall, parent and spawn record, ret 8): the narrow object's constructor with this class's vtable, globals and a spawn record whose +0x28 is 40.0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00668210)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFadeModelFieldHost host) =>
		FadeModelFieldCommon.Construct(instance, parent, spawn, Vtable, TypeGlobal, ColliderTable, 0x42200000, memory, host);
}
