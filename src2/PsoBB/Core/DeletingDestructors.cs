namespace PsoBB.Core;

/// <summary>The destructors and frees the deleting destructors at 0x004066A8..0x004066F0 call.</summary>
public interface IDeletingDestructorHost : INativeObjectHost
{
	/// <summary>0x5B8424: the destructor of the objects 0x4066A8 deletes (thiscall).</summary>
	void DestroyResource(uint instance);

	/// <summary>0x4EBBAC: the destructor of the objects 0x4066CC deletes (thiscall).</summary>
	void DestroyWindowChild(uint instance);

	/// <summary>0x406714: the destructor of the window with vtable <c>0xAF2308</c> (thiscall).</summary>
	void DestroyWindow(uint instance);

	/// <summary>0x857E98: frees heap memory (cdecl).</summary>
	void FreeHeap(uint pointer);
}

/// <summary>Deleting destructors: run the destructor, then free the object when bit 0 of the flags is set.</summary>
public static class DeletingDestructors
{
	/// <summary>Deletes an object destroyed by 0x5B8424 and freed through 0x857E98.</summary>
	[Original(0x004066A8)]
	public static void DeleteResource(uint instance, int flags, IDeletingDestructorHost host)
	{
		host.DestroyResource(instance);
		if ((flags & 1) != 0)
			host.FreeHeap(instance);
	}

	/// <summary>Deletes the window child (held at +0x190 of the 0xAF2308 window) destroyed by 0x4EBBAC and freed through 0x857E98.</summary>
	[Original(0x004066CC)]
	public static void DeleteWindowChild(uint instance, int flags, IDeletingDestructorHost host)
	{
		host.DestroyWindowChild(instance);
		if ((flags & 1) != 0)
			host.FreeHeap(instance);
	}

	/// <summary>Deletes the window with vtable <c>0xAF2308</c> (destructor 0x406714, free 0x5C2F74).</summary>
	[Original(0x004066F0)]
	public static void DeleteWindow(uint instance, int flags, IDeletingDestructorHost host) =>
		NativeObjects.Delete(instance, flags, host.DestroyWindow, host);
}
