using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The destructors of four bm_o_vs2.bml variant objects: the first two (vtables <c>0x00B301E0</c> and <c>0x00B30240</c>) sit on the
/// start/goal base, the last two (<c>0x00B302A0</c> and <c>0x00B30300</c>) on the gate base.
/// </summary>
public static class OVs2VariantObjects
{
	/// <summary>The vtable of the first start/goal variant.</summary>
	public const uint FirstStartGoalVtable = 0x00B301E0;

	/// <summary>The vtable of the second start/goal variant.</summary>
	public const uint SecondStartGoalVtable = 0x00B30240;

	/// <summary>The vtable of the first gate variant.</summary>
	public const uint FirstGateVtable = 0x00B302A0;

	/// <summary>The vtable of the second gate variant.</summary>
	public const uint SecondGateVtable = 0x00B30300;

	/// <summary>The 0x00649B1C deleting destructor (ret 4): runs <see cref="DestroyFirstStartGoal"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649B1C)]
	public static void DeletingDestroyFirstStartGoal(uint instance, uint flags, INativeMemory memory, IOVs2ObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyFirstStartGoal(value, memory, host), host);

	/// <summary>The 0x00649B40 destructor: stores <see cref="FirstStartGoalVtable"/> and runs the start/goal base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649B40)]
	public static void DestroyFirstStartGoal(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		memory.WriteUInt32(instance, FirstStartGoalVtable);
		host.DestroyStartGoalBase(instance);
	}

	/// <summary>The 0x00649B90 deleting destructor (ret 4): runs <see cref="DestroySecondStartGoal"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649B90)]
	public static void DeletingDestroySecondStartGoal(uint instance, uint flags, INativeMemory memory, IOVs2ObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySecondStartGoal(value, memory, host), host);

	/// <summary>The 0x00649BB4 destructor: stores <see cref="SecondStartGoalVtable"/> and runs the start/goal base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649BB4)]
	public static void DestroySecondStartGoal(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		memory.WriteUInt32(instance, SecondStartGoalVtable);
		host.DestroyStartGoalBase(instance);
	}

	/// <summary>The 0x00649C04 deleting destructor (ret 4): runs <see cref="DestroyFirstGate"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649C04)]
	public static void DeletingDestroyFirstGate(uint instance, uint flags, INativeMemory memory, IOVs2ObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyFirstGate(value, memory, host), host);

	/// <summary>The 0x00649C28 destructor: stores <see cref="FirstGateVtable"/> and runs the gate base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649C28)]
	public static void DestroyFirstGate(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		memory.WriteUInt32(instance, FirstGateVtable);
		host.DestroyGateBase(instance);
	}

	/// <summary>The 0x00649C78 deleting destructor (ret 4): runs <see cref="DestroySecondGate"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649C78)]
	public static void DeletingDestroySecondGate(uint instance, uint flags, INativeMemory memory, IOVs2ObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySecondGate(value, memory, host), host);

	/// <summary>The 0x00649C9C destructor: stores <see cref="SecondGateVtable"/> and runs the gate base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649C9C)]
	public static void DestroySecondGate(uint instance, INativeMemory memory, IOVs2ObjectsHost host)
	{
		memory.WriteUInt32(instance, SecondGateVtable);
		host.DestroyGateBase(instance);
	}
}
