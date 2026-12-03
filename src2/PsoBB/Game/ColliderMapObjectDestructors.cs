using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the destructors of the collider map objects (vtables <c>0x00B32D00</c> on <c>0x00B32CD0</c>).</summary>
public interface IColliderMapObjectDestructorHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyAnimatedMapObject(uint instance);

	/// <summary>0x0065B784: the destructor of the class the deleting destructor at 0x0065B760 belongs to (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFollowingObject(uint instance);
}

/// <summary>
/// The destructors of a collider map object (vtable <see cref="Vtable"/>) and of its animated map object base (vtable <see cref="BaseVtable"/>), with the
/// three deleting wrappers that free the object when bit 0 of the flags is set.
/// </summary>
public static class ColliderMapObjectDestructors
{
	/// <summary>The vtable of the derived object.</summary>
	public const uint Vtable = 0x00B32D00;

	/// <summary>The vtable of the base object.</summary>
	public const uint BaseVtable = 0x00B32CD0;

	/// <summary>The <c>0x0065B660</c> deleting destructor of the base object (ret 4): runs <see cref="DestroyBase"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B660)]
	public static void DeletingDestroyBase(uint instance, uint flags, INativeMemory memory, IColliderMapObjectDestructorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyBase(value, memory, host), host);
	}

	/// <summary>The <c>0x0065B684</c> deleting destructor of the derived object (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B684)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IColliderMapObjectDestructorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>
	/// The <c>0x0065B6A8</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>)
	/// and runs <see cref="DestroyBase"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B6A8)]
	public static void Destroy(uint instance, INativeMemory memory, IColliderMapObjectDestructorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		DestroyBase(instance, memory, host);
	}

	/// <summary>The <c>0x0065B710</c> destructor of the base object: stores <see cref="BaseVtable"/> and runs the animated map object destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B710)]
	public static void DestroyBase(uint instance, INativeMemory memory, IColliderMapObjectDestructorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyAnimatedMapObject(instance);
	}

	/// <summary>The <c>0x0065B760</c> deleting destructor of the following class (ret 4): runs its destructor (<c>0x0065B784</c>), then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B760)]
	public static void DeletingDestroyFollowing(uint instance, uint flags, IColliderMapObjectDestructorHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), host.DestroyFollowingObject, host);
	}
}
