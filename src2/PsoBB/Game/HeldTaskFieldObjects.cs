using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the held task field objects (vtables <c>0x00B34FC0</c> through <c>0x00B352E0</c>) that hold a task at +0xB0 and a player id at +0xB8.</summary>
public interface IHeldTaskFieldHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007127B0: releases a task (thiscall).</summary>
	void ReleaseTask(uint task);

	/// <summary>0x0068D5A8: the player in slot <paramref name="index"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint index);

	/// <summary>0x00716BA0: the query on a player id (cdecl, one argument).</summary>
	uint QueryPlayerId(uint id);

	/// <summary>0x00791748: sets the state value (cdecl, one argument).</summary>
	void SetState(int value);

	/// <summary>0x00641014: releases the window the holder keeps at +0x24 (thiscall).</summary>
	void ReleaseWindowHolderContents(uint holder);

	/// <summary>0x00857E98: frees heap memory (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);
}

/// <summary>The window holder that the held task window objects keep at +0xC4: its deleting destructor releases the window contents and frees the holder with the heap.</summary>
public static class HeldTaskWindowHolder
{
	/// <summary>The 0x00668490 deleting destructor (thiscall, flags, ret 4): releases the window contents, then frees the holder with the heap when bit 0 of the flags is set.</summary>
	/// <param name="instance">The holder.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668490)]
	public static void DeletingDestroy(uint instance, uint flags, IHeldTaskFieldHost host)
	{
		host.ReleaseWindowHolderContents(instance);
		if ((flags & 1) != 0)
			host.FreeMemory(instance);
	}
}

/// <summary>The held task base object (vtable <c>0x00B34FC0</c>): its destructor hands the task at +0xB0 back and sets the held player's flags.</summary>
public static class HeldTaskObjectB34FC0
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34FC0;

	/// <summary>The offset of the held task.</summary>
	public const int TaskOffset = 0xB0;

	/// <summary>The offset of the held player id word.</summary>
	public const int PlayerIdOffset = 0xB8;

	/// <summary>The offset of the flag word of a player that the release sets bits in.</summary>
	public const uint PlayerFlagsOffset = 0x630;

	/// <summary>The global whose bits the release sets in the player's flags.</summary>
	public const uint FlagMaskGlobal = 0x00A0F674;

	/// <summary>The global holding the local player id the release queries.</summary>
	public const uint LocalPlayerIdGlobal = 0x00A9C4F4;

	/// <summary>The 0x006684B4 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006684B4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006685DC destructor: stores the vtable, releases the held task and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006685DC)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		ReleaseHeldTask(instance, memory, host);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00668638 release (vtable slot 12 of the derived classes): with a held task, releases it, clears the field, sets the mask bits in the held player's flags, resets the player id to 0xFFFF
	/// and sets the state to 0 when the query on the local player id is non-zero, else to 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668638)]
	public static void ReleaseHeldTask(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		uint task = memory.ReadUInt32(instance + TaskOffset);
		if (task == 0)
			return;
		host.ReleaseTask(task);
		uint id = memory.ReadUInt16(instance + PlayerIdOffset);
		memory.WriteUInt32(instance + TaskOffset, 0);
		uint player = host.GetPlayer(id);
		if (player != 0)
			memory.WriteUInt32(player + PlayerFlagsOffset, memory.ReadUInt32(player + PlayerFlagsOffset) | memory.ReadUInt32(FlagMaskGlobal));
		memory.WriteUInt16(instance + PlayerIdOffset, 0xFFFF);
		host.SetState(host.QueryPlayerId(memory.ReadUInt32(LocalPlayerIdGlobal)) != 0 ? 0 : 1);
	}
}

/// <summary>The held task slot object (vtable <c>0x00B35020</c>): its destructor calls vtable slot 18 once for each of the four slots before the base destructor.</summary>
public static class HeldTaskObjectB35020
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35020;

	/// <summary>The vtable offset of the per-slot function.</summary>
	public const uint SlotFunctionOffset = 0x48;

	/// <summary>The 0x006684D8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006684D8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00668560 destructor: stores the vtable, calls the slot function with 0..3 (the first call through this class's vtable, the later ones through the object's), then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668560)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		for (uint index = 0; index < 4; index++)
		{
			uint table = index == 0 ? Vtable : memory.ReadUInt32(instance);
			host.CallVirtual(instance, memory.ReadUInt32(table + SlotFunctionOffset), [index]);
		}
		HeldTaskObjectB34FC0.Destroy(instance, memory, host);
	}
}

/// <summary>The held task slot child object (vtable <c>0x00B35080</c>): a deleting destructor that runs the slot object destructor.</summary>
public static class HeldTaskObjectB35080
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35080;

	/// <summary>The 0x006684FC deleting destructor (thiscall, flags, ret 4): stores the vtable, runs <see cref="HeldTaskObjectB35020.Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006684FC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value =>
		{
			memory.WriteUInt32(value, Vtable);
			HeldTaskObjectB35020.Destroy(value, memory, host);
		}, host);
}

/// <summary>The held task window object (vtable <c>0x00B350E0</c>): its destructor deletes the window holder at +0xC4 and releases the held task through its own vtable slot 12 (<c>0x00668638</c>).</summary>
public static class HeldTaskObjectB350E0
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B350E0;

	/// <summary>The offset of the window holder.</summary>
	public const int HolderOffset = 0xC4;

	/// <summary>The 0x006686A4 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006686A4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0066873C destructor: stores the vtable, deletes the window holder (flags 1) and clears the field when it is set, releases the held task and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066873C)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		uint holder = memory.ReadUInt32(instance + HolderOffset);
		memory.WriteUInt32(instance, Vtable);
		if (holder != 0)
		{
			HeldTaskWindowHolder.DeletingDestroy(holder, 1, host);
			memory.WriteUInt32(instance + HolderOffset, 0);
		}
		HeldTaskObjectB34FC0.ReleaseHeldTask(instance, memory, host);
		HeldTaskObjectB34FC0.Destroy(instance, memory, host);
	}
}

/// <summary>A held task window object (vtable <c>0x00B35140</c>) whose destructor only stores its vtable before the window destructor.</summary>
public static class HeldTaskObjectB35140
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35140;

	/// <summary>The 0x006686C8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006686C8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006686EC destructor: stores the vtable and runs <see cref="HeldTaskObjectB350E0.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006686EC)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		HeldTaskObjectB350E0.Destroy(instance, memory, host);
	}
}

/// <summary>A held task window object (vtable <c>0x00B351A0</c>) whose destructor only stores its vtable before the window destructor.</summary>
public static class HeldTaskObjectB351A0
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B351A0;

	/// <summary>The 0x006687BC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006687BC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006687E0 destructor: stores the vtable and runs <see cref="HeldTaskObjectB350E0.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006687E0)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		HeldTaskObjectB350E0.Destroy(instance, memory, host);
	}
}

/// <summary>A held task window object (vtable <c>0x00B35200</c>) whose destructor only stores its vtable before the window destructor.</summary>
public static class HeldTaskObjectB35200
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35200;

	/// <summary>The 0x00668830 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668830)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006688C8 destructor: stores the vtable and runs <see cref="HeldTaskObjectB350E0.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006688C8)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		HeldTaskObjectB350E0.Destroy(instance, memory, host);
	}
}

/// <summary>A held task window object (vtable <c>0x00B352E0</c>) that derives from the <c>0x00B35200</c> object.</summary>
public static class HeldTaskObjectB352E0
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B352E0;

	/// <summary>The 0x00668854 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668854)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IHeldTaskFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00668878 destructor: stores the vtable and runs <see cref="HeldTaskObjectB35200.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668878)]
	public static void Destroy(uint instance, INativeMemory memory, IHeldTaskFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		HeldTaskObjectB35200.Destroy(instance, memory, host);
	}
}
