using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the spawn defaults object (<see cref="SpawnDefaultsObject"/>).</summary>
public interface ISpawnDefaultsObjectHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);
}

/// <summary>The entity at vtable <c>0x00B2F928</c>: an entity whose constructor applies its spawn record and then stores four default words at +0x90.</summary>
public static class SpawnDefaultsObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2F928;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The 0x00647148 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00647148)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISpawnDefaultsObjectHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0064716C destructor: stores <see cref="Vtable"/> and runs the entity base destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064716C)]
	public static void Destroy(uint instance, INativeMemory memory, ISpawnDefaultsObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00647238 constructor (thiscall, parent and spawn record, ret 8): runs the entity base constructor, stores the vtable, applies the
	/// spawn record through slot 5 and stores 1, 2, 0 and 0 at +0x90, +0x94, +0x98 and +0x9C.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00647238)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISpawnDefaultsObjectHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		memory.WriteUInt32(instance + 0x90, 1);
		memory.WriteUInt32(instance + 0x94, 2);
		memory.WriteUInt32(instance + 0x98, 0);
		memory.WriteUInt32(instance + 0x9C, 0);
		return instance;
	}
}
