using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callee of the paired buffer holder (vtable <c>0x00B339D0</c>).</summary>
public interface IPairedBufferHolderHost
{
	/// <summary>0x00857E98: frees a block (cdecl, one argument).</summary>
	/// <param name="block">The block.</param>
	void FreeBlock(uint block);
}

/// <summary>The paired buffer holder: a plain object that owns two heap blocks (+4 and +8) and frees them with its destructor.</summary>
public static class PairedBufferHolderObjects
{
	/// <summary>The vtable of the holder.</summary>
	public const uint Vtable = 0x00B339D0;

	/// <summary>The offset of the first block.</summary>
	public const uint FirstBlockOffset = 4;

	/// <summary>The offset of the second block.</summary>
	public const uint SecondBlockOffset = 8;

	/// <summary>The 0x00660878 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660878)]
	public static void DeletingDestroy(uint instance, int flags, INativeMemory memory, IPairedBufferHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.FreeBlock(instance);
	}

	/// <summary>The 0x0066089C destructor: stores the vtable, then frees and clears the block at +8 and the block at +4 when they are set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066089C)]
	public static void Destroy(uint instance, INativeMemory memory, IPairedBufferHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint second = memory.ReadUInt32(instance + SecondBlockOffset);
		memory.WriteUInt32(instance, Vtable);
		if (second != 0)
		{
			host.FreeBlock(second);
			memory.WriteUInt32(instance + SecondBlockOffset, 0);
		}

		uint first = memory.ReadUInt32(instance + FirstBlockOffset);
		if (first != 0)
		{
			host.FreeBlock(first);
			memory.WriteUInt32(instance + FirstBlockOffset, 0);
		}
	}
}
