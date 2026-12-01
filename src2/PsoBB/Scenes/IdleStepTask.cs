using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>
/// The 0x28-byte task with vtable <c>0xAF2120</c>, single instance at <c>0xA3A900</c>; its step table <c>0x9A2D90</c>
/// only moves step 0 to step 1 and idles afterwards.
/// </summary>
public static class IdleStepTask
{
	/// <summary>The task's vtable.</summary>
	public const uint Vtable = 0x00AF2120;

	/// <summary>The global holding the single instance.</summary>
	public const uint Instance = 0x00A3A900;

	/// <summary>The destructor: stores the vtable, clears <c>0xA3A900</c> and runs the base destructor.</summary>
	[Original(0x00402824)]
	public static void Destroy(uint instance, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Instance, 0);
		host.DestroyBase(instance);
	}

	/// <summary>The deleting destructor.</summary>
	[Original(0x00402800)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);
}
