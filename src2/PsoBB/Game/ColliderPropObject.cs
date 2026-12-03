using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the collider prop object (vtable <c>0x00B32970</c>).</summary>
public interface IColliderPropHost : INativeObjectHost
{
	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4): the task list.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list argument.</param>
	void ConstructEntityBase(uint instance, uint taskList);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B9A88: initializes the object's colliders from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The native address of the collider table.</param>
	/// <param name="count">The second argument.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity registry (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);
}

/// <summary>
/// The collider prop object (vtable <c>0x00B32970</c>, 0xB8 bytes): a field entity that applies its set data through vtable slot 5, takes a single
/// collider from a template table in the image and registers itself.
/// </summary>
public static class ColliderPropObject
{
	/// <summary>The vtable the constructor stores.</summary>
	public const uint Vtable = 0x00B32970;

	/// <summary>The vtable slot 5 entry the constructor calls (applies the set data).</summary>
	public const uint ApplySetDataSlot = 0x00B32984;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0xB8;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The collider template the constructor initializes from.</summary>
	public const uint ColliderTemplate = 0x009C7E5C;

	/// <summary>The first dword of the template area, which the two setters store.</summary>
	public const uint TemplateHeadGlobal = 0x009C7E58;

	/// <summary>The offset of the raw value from the set data.</summary>
	public const uint RawValueOffset = 0x84;

	/// <summary>The offset of the 16-bit kind the constructor sets to 3.</summary>
	public const uint KindOffset = 0xAC;

	/// <summary>The offset of the copy of the raw value.</summary>
	public const uint CopiedValueOffset = 0xB0;

	/// <summary>The offset of the cleared word.</summary>
	public const uint ClearedOffset = 0xB4;

	/// <summary>
	/// The <c>0x0065A3B4</c> factory (cdecl, one argument): allocates <see cref="ObjectSize"/> bytes and, when that succeeds, runs <see cref="Construct"/> under
	/// the task list at <see cref="TaskListGlobal"/>.
	/// </summary>
	/// <param name="argument">The constructor's second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065A3B4)]
	public static uint Create(uint argument, INativeMemory memory, IColliderPropHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		Construct(instance, memory.ReadUInt32(TaskListGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065A430</c> constructor (ret 8): runs the field entity base constructor, stores the vtable, applies the set data (vtable slot 5), sets kind 3,
	/// copies the raw value from +0x84 to +0xB0, clears +0xB4, initializes one collider from <see cref="ColliderTemplate"/> and registers the entity.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	/// <param name="argument">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065A430)]
	public static uint Construct(uint instance, uint taskList, uint argument, INativeMemory memory, IColliderPropHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, taskList);
		memory.WriteUInt32(instance, Vtable);
		host.CallVirtual(instance, memory.ReadUInt32(ApplySetDataSlot), [argument]);
		uint raw = memory.ReadUInt32(instance + RawValueOffset);
		memory.WriteUInt32(instance + ClearedOffset, 0);
		memory.WriteUInt16(instance + KindOffset, 3);
		memory.WriteUInt32(instance + CopiedValueOffset, raw);
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The <c>0x0065A4D0</c> setter (cdecl, one argument): stores the value in the first dword of the collider template area.</summary>
	/// <param name="value">The value.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A4D0)]
	public static void SetTemplateHead(uint value, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TemplateHeadGlobal, value);
	}

	/// <summary>The <c>0x0065A4DC</c> reset: stores -1 in the first dword of the collider template area.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A4DC)]
	public static void ResetTemplateHead(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TemplateHeadGlobal, 0xFFFFFFFF);
	}
}
