using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the destructors of the field objects that carry a fade member at +0x348.</summary>
public interface IFadeFieldObjectHost : INativeObjectHost
{
	/// <summary>0x007B4E84 (cdecl): removes the object from the field entity registry.</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C (thiscall): releases the object's colliders.</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x006111BC (thiscall): the destructor of the fade member (the ambient fade object shape).</summary>
	/// <param name="fade">The fade member's address (+0x348 of the object).</param>
	void DestroyFade(uint fade);

	/// <summary>0x00770660 (thiscall): the field entity base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldBase(uint instance);

	/// <summary>0x006185E8 (thiscall): the destructor of the <c>0x00B25EE0</c> object, which runs the <c>0x0061758C</c> destructor.</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyB25EE0(uint instance);
}

/// <summary>
/// The field objects built on the <c>0x00770660</c> field entity base with an ambient fade member at +0x348: the base
/// (vtable <c>0x00B25C20</c>), the class that registers colliders (<c>0x00B25D80</c>) and its subclasses
/// (<c>0x00B26300</c>, <c>0x00B26040</c>, <c>0x00B265C0</c>, <c>0x00B26460</c>). Each class has a destructor and a deleting
/// destructor; those that only chain to another class's destructor store their own vtable first.
/// </summary>
public static class FadeFieldObjects
{
	/// <summary>The vtable of the base class.</summary>
	public const uint BaseVtable = 0x00B25C20;

	/// <summary>The vtable of the class that unregisters and releases colliders (destructor <c>0x0061758C</c>).</summary>
	public const uint ColliderVtable = 0x00B25D80;

	/// <summary>The vtable of the subclass whose destructor (<c>0x0061753C</c>) runs the <c>0x0061758C</c> destructor.</summary>
	public const uint ChainedVtable = 0x00B26300;

	/// <summary>The vtable of the class with its own collider destructor (<c>0x00617784</c>).</summary>
	public const uint SecondColliderVtable = 0x00B26040;

	/// <summary>The vtable of the subclass whose destructor (<c>0x00617734</c>) runs the <c>0x00617784</c> destructor.</summary>
	public const uint SecondChainedVtable = 0x00B265C0;

	/// <summary>The vtable of the subclass whose destructor (<c>0x0061769C</c>) runs the <c>0x006185E8</c> destructor.</summary>
	public const uint ThirdChainedVtable = 0x00B26460;

	/// <summary>The offset of the fade member.</summary>
	public const uint FadeOffset = 0x348;

	/// <summary>
	/// The <c>0x00617478</c> deleting destructor of the base class (vtable slot 0): stores <see cref="BaseVtable"/>,
	/// destroys the fade member (<c>0x006111BC</c>), runs the field entity base destructor (<c>0x00770660</c>) and frees the
	/// object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617478)]
	public static void DeletingDestroyBase(uint instance, uint flags, INativeMemory memory, IFadeFieldObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroyFadeAndBase(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>
	/// The <c>0x0061758C</c> destructor of the collider class: stores <see cref="ColliderVtable"/>, unregisters the entity
	/// (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>), then stores <see cref="BaseVtable"/> and destroys the
	/// fade member and the field entity base.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061758C)]
	public static void DestroyCollider(uint instance, INativeMemory memory, IFadeFieldObjectHost host) =>
		DestroyWithColliders(instance, ColliderVtable, memory, host);

	/// <summary>The <c>0x006174F4</c> deleting destructor: runs <see cref="DestroyCollider"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006174F4)]
	public static void DeletingDestroyCollider(uint instance, uint flags, INativeMemory memory, IFadeFieldObjectHost host)
	{
		DestroyCollider(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>The <c>0x0061753C</c> destructor: stores <see cref="ChainedVtable"/> and runs <see cref="DestroyCollider"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061753C)]
	public static void DestroyChained(uint instance, INativeMemory memory, IFadeFieldObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, ChainedVtable);
		DestroyCollider(instance, memory, host);
	}

	/// <summary>The <c>0x00617518</c> deleting destructor: runs <see cref="DestroyChained"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617518)]
	public static void DeletingDestroyChained(uint instance, uint flags, INativeMemory memory, IFadeFieldObjectHost host)
	{
		DestroyChained(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>
	/// The <c>0x00617784</c> destructor of the second collider class: stores <see cref="SecondColliderVtable"/>, unregisters
	/// the entity, releases the colliders, then stores <see cref="BaseVtable"/> and destroys the fade member and the field
	/// entity base.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617784)]
	public static void DestroySecondCollider(uint instance, INativeMemory memory, IFadeFieldObjectHost host) =>
		DestroyWithColliders(instance, SecondColliderVtable, memory, host);

	/// <summary>The <c>0x006176EC</c> deleting destructor: runs <see cref="DestroySecondCollider"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006176EC)]
	public static void DeletingDestroySecondCollider(uint instance, uint flags, INativeMemory memory, IFadeFieldObjectHost host)
	{
		DestroySecondCollider(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>The <c>0x00617734</c> destructor: stores <see cref="SecondChainedVtable"/> and runs <see cref="DestroySecondCollider"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617734)]
	public static void DestroySecondChained(uint instance, INativeMemory memory, IFadeFieldObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, SecondChainedVtable);
		DestroySecondCollider(instance, memory, host);
	}

	/// <summary>The <c>0x00617710</c> deleting destructor: runs <see cref="DestroySecondChained"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617710)]
	public static void DeletingDestroySecondChained(uint instance, uint flags, INativeMemory memory, IFadeFieldObjectHost host)
	{
		DestroySecondChained(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	/// <summary>The <c>0x0061769C</c> destructor: stores <see cref="ThirdChainedVtable"/> and runs the <c>0x00B25EE0</c> object's destructor (<c>0x006185E8</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061769C)]
	public static void DestroyThirdChained(uint instance, INativeMemory memory, IFadeFieldObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, ThirdChainedVtable);
		host.DestroyB25EE0(instance);
	}

	/// <summary>The <c>0x00617678</c> deleting destructor: runs <see cref="DestroyThirdChained"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00617678)]
	public static void DeletingDestroyThirdChained(uint instance, uint flags, INativeMemory memory, IFadeFieldObjectHost host)
	{
		DestroyThirdChained(instance, memory, host);
		FreeIfRequested(instance, flags, host);
	}

	private static void DestroyWithColliders(uint instance, uint vtable, INativeMemory memory, IFadeFieldObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		DestroyFadeAndBase(instance, memory, host);
	}

	private static void DestroyFadeAndBase(uint instance, INativeMemory memory, IFadeFieldObjectHost host)
	{
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyFade(unchecked(instance + FadeOffset));
		host.DestroyFieldBase(instance);
	}

	private static void FreeIfRequested(uint instance, uint flags, IFadeFieldObjectHost host)
	{
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}
