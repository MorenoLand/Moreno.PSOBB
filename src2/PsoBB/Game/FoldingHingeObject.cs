using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The 0x248-byte map object whose vtable is <c>0xB1C6E0</c> (constructed by 0x00600728 on top of the shared object
/// base 0x005E959C). It folds in two stages: +0x240 is the first X-axis angle and +0x244 the second (16-bit turn
/// units, 0 closed to 0x4000 open). Opening swings the first stage before the second, closing the second before
/// the first; its render hook rotates by the first angle on pass 1 and by the second on pass 2.
/// </summary>
public static class FoldingHingeObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1C6E0;

	/// <summary>The object size the factory 0x00600694 allocates.</summary>
	public const int ObjectSize = 0x248;

	/// <summary>The offset of the first stage angle.</summary>
	public const int FirstAngleOffset = 0x240;

	/// <summary>The offset of the second stage angle.</summary>
	public const int SecondAngleOffset = 0x244;

	/// <summary>The fully open angle, a quarter turn.</summary>
	public const int OpenAngle = 0x4000;

	/// <summary>The angle step per frame while opening.</summary>
	public const int OpenStep = 0x71C;

	/// <summary>The angle step per frame while closing (subtracted).</summary>
	public const int CloseStep = 0xAAA;

	/// <summary>The state flags the constructor sets in the word at <see cref="MapObject.StateFlagsOffset"/>.</summary>
	public const uint ConstructFlags = 0x600;

	/// <summary>
	/// The 0x0060056C deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object
	/// (0x005C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x0060056C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMapObjectHost host) =>
		MapObject.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>The 0x00600590 destructor: stores <see cref="Vtable"/> and runs the object base destructor 0x005E61C8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00600590)]
	public static void Destroy(uint instance, INativeMemory memory, IMapObjectHost host) => MapObject.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The 0x006005E0 handler (vtable slot 52): steps the second angle down by 0xAAA toward 0 (0x005DD6F8) and, once
	/// it is exactly 0, steps the first angle down the same way.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006005E0)]
	public static void StepClose(uint instance, INativeMemory memory)
	{
		MapObject.StepToward(memory, instance + SecondAngleOffset, -CloseStep, 0);
		if (memory.ReadUInt32(instance + SecondAngleOffset) == 0)
			MapObject.StepToward(memory, instance + FirstAngleOffset, -CloseStep, 0);
	}

	/// <summary>
	/// The 0x0060061C handler (vtable slot 53): steps the first angle up by 0x71C toward 0x4000 (0x005DD6F8) and,
	/// once it is exactly 0x4000, steps the second angle up the same way.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0060061C)]
	public static void StepOpen(uint instance, INativeMemory memory)
	{
		MapObject.StepToward(memory, instance + FirstAngleOffset, OpenStep, OpenAngle);
		if (memory.ReadUInt32(instance + FirstAngleOffset) == OpenAngle)
			MapObject.StepToward(memory, instance + SecondAngleOffset, OpenStep, OpenAngle);
	}

	/// <summary>
	/// The 0x00600664 render hook (vtable slot 61): on render pass 1 rotates the transform stack head around X by
	/// the first angle, on pass 2 by the second angle; any other pass does nothing.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00600664)]
	public static void Render(uint instance, INativeMemory memory, IMapObjectHost host)
	{
		switch (MapObject.RenderPass)
		{
			case 1:
				host.RotateX(unchecked((int)memory.ReadUInt32(instance + FirstAngleOffset)));
				break;
			case 2:
				host.RotateX(unchecked((int)memory.ReadUInt32(instance + SecondAngleOffset)));
				break;
		}
	}

	/// <summary>
	/// The 0x00600694 factory (cdecl): returns zero for a zero argument or a failed 0x248-byte allocation, otherwise
	/// constructs the object with <see cref="Construct"/> under the task list at 0x00ACA36C and returns it.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The new object's address, or zero.</returns>
	[Original(0x00600694)]
	public static uint Create(uint argument, INativeMemory memory, IMapObjectHost host) =>
		MapObject.Create(ObjectSize, argument, (instance, parent, value) => Construct(instance, parent, value, memory, host), host);

	/// <summary>
	/// The 0x00600728 constructor (thiscall, two arguments): runs the object base constructor 0x005E959C, stores
	/// <see cref="Vtable"/>, sets bits 0x600 in the state flags at +0x1DC and closes both stages (angles 0).
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list handed to the base constructor.</param>
	/// <param name="argument">The spawn argument handed to the base constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00600728)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IMapObjectHost host)
	{
		host.ConstructBase(instance, parent, argument);
		uint flags = memory.ReadUInt32(instance + MapObject.StateFlagsOffset);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + MapObject.StateFlagsOffset, flags | ConstructFlags);
		memory.WriteUInt32(instance + FirstAngleOffset, 0);
		memory.WriteUInt32(instance + SecondAngleOffset, 0);
		return instance;
	}
}
