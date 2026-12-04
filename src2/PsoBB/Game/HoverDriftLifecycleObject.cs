using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the hover drift lifecycle object (vtable <c>0x00B35BB0</c>) at <c>0x0066FAC0..0x0066FB30</c>.</summary>
public interface IHoverDriftLifecycleHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntity(uint instance);
}

/// <summary>The destructors of the hover drift object (vtable <c>0x00B35BB0</c>); its update function (slot 1, 0x0066FB34) is ported with the hover drift class.</summary>
public static class HoverDriftLifecycleObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35BB0;

	/// <summary>The 0x0066FAC0 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066FAC0)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IHoverDriftLifecycleHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0066FAE4 destructor: stores the vtable and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066FAE4)]
	public static void Destroy(uint instance, INativeMemory memory, IHoverDriftLifecycleHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntity(instance);
	}
}
