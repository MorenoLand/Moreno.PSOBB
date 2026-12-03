using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the destructors of the held child field object (<see cref="HeldChildFieldObject"/>) and the collider release field object (<see cref="ColliderReleaseFieldObject"/>) at <c>0x00663CD0..0x00663E0A</c>.</summary>
public interface IColliderFieldDestructorHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity list (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x006131F4: the destructor of the map object base the held child field object derives from (thiscall).</summary>
	void DestroyMapObjectBase(uint instance);

	/// <summary>0x0063323C: the destructor of the rock base the collider release field object derives from (thiscall).</summary>
	void DestroyRockBase(uint instance);
}

/// <summary>The held child field object (vtable <c>0x00B34500</c>): its destructor also marks the child task held at +0xD8 for release.</summary>
public static class HeldChildFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34500;

	/// <summary>The offset of the held child task.</summary>
	public const int ChildOffset = 0xD8;

	/// <summary>The 0x00663CD0 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663CD0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IColliderFieldDestructorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00663CF4 destructor: stores the vtable, marks the held child for release and clears it, unregisters the object, releases its colliders and runs the map object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663CF4)]
	public static void Destroy(uint instance, INativeMemory memory, IColliderFieldDestructorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, ChildOffset, memory);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyMapObjectBase(instance);
	}
}

/// <summary>The collider release field object (vtable <c>0x00B344A0</c>): its destructor unregisters the object and releases its colliders before the rock base destructor runs.</summary>
public static class ColliderReleaseFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B344A0;

	/// <summary>The 0x00663D80 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663D80)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IColliderFieldDestructorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00663DA4 destructor: stores the vtable, unregisters the object, releases its colliders and runs the rock base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663DA4)]
	public static void Destroy(uint instance, INativeMemory memory, IColliderFieldDestructorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyRockBase(instance);
	}
}
