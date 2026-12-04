using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the scale clamp task object (vtable <c>0x00B33A50</c>).</summary>
public interface IScaleClampTaskHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity base constructor, given the task list (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructEntityBase(uint instance, uint taskList);

	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);
}

/// <summary>
/// The scale clamp task object (vtable <see cref="Vtable"/>, 0x90 bytes): a field entity that applies its set data through vtable slot 5, then raises its scale at
/// +0x68 to a minimum, clamps its count at +0x84 to zero and marks itself with bit 4 of the flag word.
/// </summary>
public static class ScaleClampTaskObject
{
	/// <summary>The vtable the constructor stores.</summary>
	public const uint Vtable = 0x00B33A50;

	/// <summary>The vtable slot 5 entry the constructor calls (applies the set data).</summary>
	public const uint ApplySetDataSlot = 0x00B33A64;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0x90;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA348;

	/// <summary>The dword stored at +4 of the object.</summary>
	public const uint ClassTagGlobal = 0x009C8840;

	/// <summary>The minimum scale (a float) the constructor enforces.</summary>
	public const uint MinimumScaleConstant = 0x00938FE4;

	/// <summary>The offset of the scale (a float).</summary>
	public const uint ScaleOffset = 0x68;

	/// <summary>The offset of the count the constructor clamps to zero from below.</summary>
	public const uint CountOffset = 0x84;

	/// <summary>The offset of the flag word the constructor sets bit 4 of.</summary>
	public const uint FlagWordOffset = 8;

	/// <summary>
	/// The <c>0x00661728</c> factory (cdecl, one argument; not listed in the function table): allocates <see cref="ObjectSize"/> bytes and, when that succeeds,
	/// runs <see cref="Construct"/> under the task list at <see cref="TaskListGlobal"/>.
	/// </summary>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00661728)]
	public static uint Create(uint setData, INativeMemory memory, IScaleClampTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(TaskListGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x006617A4</c> constructor (ret 8): runs the field entity base constructor, stores the vtable and class tag, applies the set data (vtable slot 5), takes
	/// the larger of the scale and the minimum (the minimum for NaN), clamps the count to zero from below and sets bit 4 of the flag word.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006617A4)]
	public static uint Construct(uint instance, uint taskList, uint setData, INativeMemory memory, IScaleClampTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, taskList);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassTagGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(ApplySetDataSlot), [setData]);
		float minimum = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(MinimumScaleConstant));
		float scale = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + ScaleOffset));
		int count = unchecked((int)memory.ReadUInt32(instance + CountOffset));
		ushort flags = memory.ReadUInt16(instance + FlagWordOffset);
		memory.WriteUInt32(instance + ScaleOffset, BitConverter.SingleToUInt32Bits(scale > minimum ? scale : minimum));
		memory.WriteUInt32(instance + CountOffset, count > 0 ? unchecked((uint)count) : 0);
		memory.WriteUInt16(instance + FlagWordOffset, (ushort)(flags | 0x10));
		return instance;
	}

	/// <summary>The <c>0x006616B4</c> deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006616B4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IScaleClampTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The <c>0x006616D8</c> destructor: stores <see cref="Vtable"/> and runs the field entity base destructor (<c>0x007BA1F0</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006616D8)]
	public static void Destroy(uint instance, INativeMemory memory, IScaleClampTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}
}
