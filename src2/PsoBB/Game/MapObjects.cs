using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The engine services that the map objects built on the shared object base 0x005E959C call from their
/// constructors, destructors, update steps and render hooks. Addresses are passed as raw 32-bit pointers.
/// </summary>
public partial interface IMapObjectHost
{
	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The number of bytes to allocate.</param>
	/// <returns>The new object's address, or zero.</returns>
	uint Allocate(int size);

	/// <summary>0x005C2F74: frees an object (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void Free(uint instance);

	/// <summary>0x005E959C: the shared map-object base constructor (thiscall, given the task list and the spawn argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list the object joins (the global at 0x00ACA36C for the factories).</param>
	/// <param name="argument">The spawn argument handed to the factory.</param>
	void ConstructBase(uint instance, uint parent, uint argument);

	/// <summary>0x005E61C8: the shared map-object base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyBase(uint instance);

	/// <summary>0x005E90B0: reports whether the object's linked switch is active (nonzero) (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>Nonzero when active.</returns>
	int IsActivated(uint instance);

	/// <summary>0x005E90E8: the base step run while the linked switch is not active (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void IdleStep(uint instance);

	/// <summary>0x005E7480: restarts the object's timer from +0x1E0 with a random share of +0x1E8 (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RestartTimer(uint instance);

	/// <summary>0x005E83C8: writes the object's position for <paramref name="index"/> to <paramref name="destination"/> (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="index">The position index.</param>
	/// <param name="destination">The address of the 12-byte vector to fill.</param>
	void ReadPosition(uint instance, int index, uint destination);

	/// <summary>0x006E54A8: allocates and starts the 0x18C-byte linked effect (cdecl, four arguments).</summary>
	/// <param name="source">The spawning object's set data pointer (+0xF8).</param>
	/// <param name="position">The address of the effect position vector.</param>
	/// <param name="countAddress">The address of the linked target count.</param>
	/// <param name="argument">The spawning object's +0x1E4 value.</param>
	void SpawnEffect(uint source, uint position, uint countAddress, uint argument);

	/// <summary>0x005E6A88: moves <paramref name="vector"/> toward the linked point by <paramref name="factor"/> (thiscall, three arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="factor">The step factor.</param>
	/// <param name="vector">The address of the vector to move.</param>
	/// <param name="flag">The mode flag.</param>
	void MoveToLinkedPoint(uint instance, float factor, uint vector, int flag);

	/// <summary>The virtual call through vtable offset 0xC8 (slot 50, 0x005E6578 by default): places <paramref name="vector"/> at the linked point.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="vector">The address of the vector to place.</param>
	/// <param name="first">The first mode argument.</param>
	/// <param name="second">The second mode argument.</param>
	/// <param name="third">The third mode argument.</param>
	/// <returns>Nonzero on success.</returns>
	int PlaceAtLinkedPoint(uint instance, uint vector, int first, int second, int third);

	/// <summary>0x0082E9E4 with a null matrix: rotates the transform stack head around X by <paramref name="angle"/> (16-bit turn units).</summary>
	/// <param name="angle">The rotation angle.</param>
	void RotateX(int angle);

	/// <summary>0x00831290: scales the transform stack head by the three floats at <paramref name="vector"/>.</summary>
	/// <param name="vector">The address of the scale vector.</param>
	void Scale(uint vector);
}

/// <summary>
/// Shapes and globals shared by the map objects built on the object base 0x005E959C: the factory, the destructor
/// pair, the render pass and task list globals, and the clamped step 0x005DD6F8.
/// </summary>
public static partial class MapObject
{
	/// <summary>The offset of the object's state flags word.</summary>
	public const int StateFlagsOffset = 0x1DC;

	/// <summary>The offset of the pointer to the object's set data.</summary>
	public const int SetDataOffset = 0xF8;

	/// <summary>The task list new map objects join (pushed as the base constructor's parent by the factories).</summary>
	public static uint TaskList
	{
		get => MapObjectGlobals.ObjectManager;
		set => MapObjectGlobals.ObjectManager = value;
	}

	/// <summary>The render pass the map-object render hooks dispatch on (1, 2, 3 run the per-pass transform steps).</summary>
	public static int RenderPass
	{
		get => MapObjectGlobals.RenderPass;
		set => MapObjectGlobals.RenderPass = value;
	}

	/// <summary>
	/// The factory shape: zero when <paramref name="argument"/> is zero or the allocation of <paramref name="size"/>
	/// bytes fails; otherwise runs <paramref name="construct"/> with the new object, <see cref="TaskList"/> and the
	/// argument and returns the object. The SEH frame the original opens is closed again before it returns.
	/// </summary>
	/// <param name="size">The object size.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="construct">The class constructor (instance, parent, argument).</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The new object's address, or zero.</returns>
	public static uint Create(int size, uint argument, Func<uint, uint, uint, uint> construct, IMapObjectHost host)
	{
		if (argument == 0)
			return 0;
		uint instance = host.Allocate(size);
		if (instance == 0)
			return 0;
		construct(instance, TaskList, argument);
		return instance;
	}

	/// <summary>The destructor shape: stores the class vtable at +0, then runs the base destructor 0x005E61C8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	public static void Destroy(uint instance, uint vtable, INativeMemory memory, IMapObjectHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.DestroyBase(instance);
	}

	/// <summary>The deleting destructor shape: runs <paramref name="destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="destroy">The class destructor.</param>
	/// <param name="host">The engine services.</param>
	public static void DeletingDestroy(uint instance, uint flags, Action<uint> destroy, IMapObjectHost host)
	{
		destroy(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The clamped step of 0x005DD6F8 (cdecl helper): adds <paramref name="delta"/> to the int at
	/// <paramref name="address"/>, clamping to <paramref name="limit"/> from below when the delta is positive (signed
	/// result above the limit) and from above otherwise (signed result below the limit).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address of the int to step.</param>
	/// <param name="delta">The signed step.</param>
	/// <param name="limit">The value the step stops at.</param>
	public static void StepToward(INativeMemory memory, uint address, int delta, int limit)
	{
		int next = unchecked((int)memory.ReadUInt32(address) + delta);
		if (delta > 0)
			next = next > limit ? limit : next;
		else
			next = next < limit ? limit : next;
		memory.WriteUInt32(address, unchecked((uint)next));
	}
}
