using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the switch latch object (<see cref="SwitchLatchObject"/>).</summary>
public interface ISwitchLatchHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x00639440: the object constructor, given the parent and the spawn record (thiscall, two arguments, ret 8).</summary>
	void ConstructLatch(uint instance, uint parent, uint spawn);

	/// <summary>0x00816E78: stores <paramref name="value"/> in switch flag <paramref name="flag"/> (cdecl, two arguments).</summary>
	void SetSwitchFlagValue(uint flag, int value);
}

/// <summary>
/// The switch latch field object, vtable <c>0x00B2D038</c> (object size <c>0xB8</c>): when it goes away while its hold word (+0x98) is zero
/// it writes its stored value (+0xB4) to its switch flag (+0xA8).
/// </summary>
public static class SwitchLatchObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2D038;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xB8;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The 0x00639324 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639324)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISwitchLatchHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x00639348 destructor: stores <see cref="Vtable"/>, writes the stored value (+0xB4, sign-extended word) to the switch flag (+0xA8) when
	/// the hold word (+0x98) is zero, then runs the field entity destructor (0x007BA1F0).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639348)]
	public static void Destroy(uint instance, INativeMemory memory, ISwitchLatchHost host)
	{
		uint hold = memory.ReadUInt32(instance + 0x98);
		memory.WriteUInt32(instance, Vtable);
		if (hold == 0)
			host.SetSwitchFlagValue(memory.ReadUInt16(instance + 0xA8), (short)memory.ReadUInt16(instance + 0xB4));
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x006393C4 factory (cdecl, one argument): allocates the object, constructs it under the parent global (0x00639440) and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x006393C4)]
	public static uint Create(uint spawn, INativeMemory memory, ISwitchLatchHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		host.ConstructLatch(instance, memory.ReadUInt32(ParentGlobal), spawn);
		return instance;
	}
}
