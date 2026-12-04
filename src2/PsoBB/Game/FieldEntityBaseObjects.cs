using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the field entity base object (vtable <c>0x00B35888</c>) and of the window-holding entity derived from it (vtable <c>0x00B35940</c>).</summary>
public interface IFieldEntityBaseHost : INativeObjectHost
{
	/// <summary>0x007B4AEC (thiscall): the field entity base destructor of the 0x00B35888 object.</summary>
	/// <param name="instance">The object.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48 (thiscall, one argument, ret 4): the field entity base constructor, given the parent task.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007127B0 (thiscall): releases a window.</summary>
	/// <param name="window">The window.</param>
	void ReleaseWindow(uint window);

	/// <summary>0x007BA1F0 (thiscall): the field entity base destructor the window-holding entity runs.</summary>
	/// <param name="instance">The object.</param>
	void DestroyHeldEntityBase(uint instance);
}

/// <summary>The field entity base object (vtable <see cref="Vtable"/>): the entity base with a 400.0 range at +0xAC and a 10.0 step at +0xB0.</summary>
public static class FieldEntityBaseObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35888;

	/// <summary>The <c>0x0066E274</c> deleting destructor (thiscall, one argument, ret 4): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E274)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldEntityBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x0066E298</c> destructor: stores the vtable, then runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E298)]
	public static void Destroy(uint instance, INativeMemory memory, IFieldEntityBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The <c>0x0066E2E8</c> constructor (thiscall, one argument, ret 4): runs the field entity base constructor under the parent task, stores the vtable, 400.0 at +0xAC and 10.0 at +0xB0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066E2E8)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IFieldEntityBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0xAC, 0x43C80000);
		memory.WriteUInt32(instance + 0xB0, 0x41200000);
		return instance;
	}
}

/// <summary>The window-holding field entity (vtable <see cref="Vtable"/>) that keeps four windows at +0x90.</summary>
public static class WindowHoldingEntityObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35940;

	/// <summary>The offset of the four held windows.</summary>
	public const uint WindowsOffset = 0x90;

	/// <summary>The number of held windows.</summary>
	public const int WindowCount = 4;

	/// <summary>
	/// The <c>0x0066E318</c> deleting destructor (thiscall, one argument, ret 4): stores the vtable, releases and clears each held window, runs the field entity base destructor
	/// and frees the object when bit 0 of the flags is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E318)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldEntityBaseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		for (uint index = 0; index < WindowCount; index++)
		{
			uint slot = instance + WindowsOffset + index * 4;
			uint window = memory.ReadUInt32(slot);
			if (window != 0)
			{
				host.ReleaseWindow(window);
				memory.WriteUInt32(slot, 0);
			}
		}
		host.DestroyHeldEntityBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}
