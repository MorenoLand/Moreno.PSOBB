namespace PsoBB.Core;

/// <summary>The task-object services that the original constructors and destructors call.</summary>
public interface INativeObjectHost
{
	/// <summary>0x8171E8: the shared task-object base destructor (thiscall).</summary>
	void DestroyBase(uint instance);

	/// <summary>0x5C2F74: frees an object (cdecl).</summary>
	void Free(uint instance);

	/// <summary>0x5CABA4: allocates an object of <paramref name="size"/> bytes; zero on failure.</summary>
	uint Allocate(int size);

	/// <summary>0x8193CC: the shared task-object base constructor, given the parent (thiscall).</summary>
	void ConstructBase(uint instance, uint parent);
}

/// <summary>The destructor shapes the original compiler emits for task objects held as native pointers.</summary>
public static class NativeObjects
{
	/// <summary>
	/// A plain destructor: stores the class vtable at +0, then runs the base destructor. The SEH frame it opens is
	/// closed again before it returns, so it leaves no trace.
	/// </summary>
	public static void Destroy(uint instance, uint vtable, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.DestroyBase(instance);
	}

	/// <summary>A deleting destructor: runs <paramref name="destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	public static void Delete(uint instance, int flags, Action<uint> destroy, INativeObjectHost host)
	{
		destroy(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>Marks a held child task for release (word +8 |= 1) and clears the holding field.</summary>
	public static void ReleaseChild(uint instance, int offset, INativeMemory memory)
	{
		uint child = memory.ReadUInt32(instance + (uint)offset);
		if (child == 0)
			return;
		memory.WriteUInt16(child + 8, (ushort)(memory.ReadUInt16(child + 8) | 1));
		memory.WriteUInt32(instance + (uint)offset, 0);
	}
}
