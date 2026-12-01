using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The 0x258-byte map object whose vtable is <c>0xB1C840</c> (constructed by 0x00600930 on top of the shared object
/// base 0x005E959C). It keeps two 12-byte point vectors at +0x240 and +0x24C that its update step moves to (while
/// the linked switch is active) or places at (otherwise) the linked points, and installs one of two callbacks at
/// +0x238 (with 0x005CF288 at +0x234) depending on that state.
/// </summary>
public static class PointPairObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1C840;

	/// <summary>The object size the factory 0x0060089C allocates.</summary>
	public const int ObjectSize = 0x258;

	/// <summary>The offset of the first point vector.</summary>
	public const int FirstPointOffset = 0x240;

	/// <summary>The offset of the second point vector.</summary>
	public const int SecondPointOffset = 0x24C;

	/// <summary>The offset of the callback pointer that is always set to <see cref="SharedCallback"/>.</summary>
	public const int SharedCallbackOffset = 0x234;

	/// <summary>The offset of the state-dependent callback pointer.</summary>
	public const int StateCallbackOffset = 0x238;

	/// <summary>The callback stored at +0x234 by the update step.</summary>
	public const uint SharedCallback = 0x005CF288;

	/// <summary>The callback stored at +0x238 while the linked switch is active.</summary>
	public const uint ActiveCallback = 0x005E4990;

	/// <summary>The callback stored at +0x238 while the linked switch is not active.</summary>
	public const uint IdleCallback = 0x005E4678;

	/// <summary>The set data counter the active update step adds 2 to.</summary>
	public const int SetDataCounterOffset = 0x8B8;

	/// <summary>The step factor handed to 0x005E6A88 (3.0f).</summary>
	public const float MoveFactor = 3.0f;

	/// <summary>The state flags the constructor sets in the word at <see cref="MapObject.StateFlagsOffset"/>.</summary>
	public const uint ConstructFlags = 0x223;

	/// <summary>The offset of the byte the constructor sets to 3.</summary>
	public const int ModeOffset = 0x1F4;

	/// <summary>
	/// The 0x00600768 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object
	/// (0x005C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00600768)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMapObjectHost host) =>
		MapObject.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>The 0x0060078C destructor: stores <see cref="Vtable"/> and runs the object base destructor 0x005E61C8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x0060078C)]
	public static void Destroy(uint instance, INativeMemory memory, IMapObjectHost host) => MapObject.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The 0x006007DC update step (vtable slot 51). While the linked switch is active it adds 2 to the set data's
	/// +0x8B8 counter, installs <see cref="ActiveCallback"/>/<see cref="SharedCallback"/> and moves both points toward
	/// the linked points by 3.0 (0x005E6A88, flag 1 then 0). Otherwise it installs
	/// <see cref="IdleCallback"/>/<see cref="SharedCallback"/>, places the first point (virtual slot 50 with 0, 0, 1)
	/// and then the second one with a last argument of 0 when the first placement succeeded and 1 when it did not.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006007DC)]
	public static void Update(uint instance, INativeMemory memory, IMapObjectHost host)
	{
		if (host.IsActivated(instance) != 0)
		{
			uint source = memory.ReadUInt32(instance + MapObject.SetDataOffset);
			memory.WriteUInt32(source + SetDataCounterOffset, unchecked(memory.ReadUInt32(source + SetDataCounterOffset) + 2));
			memory.WriteUInt32(instance + StateCallbackOffset, ActiveCallback);
			memory.WriteUInt32(instance + SharedCallbackOffset, SharedCallback);
			host.MoveToLinkedPoint(instance, MoveFactor, instance + FirstPointOffset, 1);
			host.MoveToLinkedPoint(instance, MoveFactor, instance + SecondPointOffset, 0);
			return;
		}
		memory.WriteUInt32(instance + StateCallbackOffset, IdleCallback);
		memory.WriteUInt32(instance + SharedCallbackOffset, SharedCallback);
		int placed = host.PlaceAtLinkedPoint(instance, instance + FirstPointOffset, 0, 0, 1);
		host.PlaceAtLinkedPoint(instance, instance + SecondPointOffset, 0, 0, placed != 0 ? 0 : 1);
	}

	/// <summary>
	/// The 0x0060089C factory (cdecl): returns zero for a zero argument or a failed 0x258-byte allocation, otherwise
	/// constructs the object with <see cref="Construct"/> under the task list at 0x00ACA36C and returns it.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The new object's address, or zero.</returns>
	[Original(0x0060089C)]
	public static uint Create(uint argument, INativeMemory memory, IMapObjectHost host) =>
		MapObject.Create(ObjectSize, argument, (instance, parent, value) => Construct(instance, parent, value, memory, host), host);

	/// <summary>
	/// The 0x00600930 constructor (thiscall, two arguments): runs the object base constructor 0x005E959C, stores
	/// <see cref="Vtable"/>, sets bits 0x223 in the state flags at +0x1DC and the byte at +0x1F4 to 3. Returns the
	/// object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list handed to the base constructor.</param>
	/// <param name="argument">The spawn argument handed to the base constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00600930)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IMapObjectHost host)
	{
		host.ConstructBase(instance, parent, argument);
		uint flags = memory.ReadUInt32(instance + MapObject.StateFlagsOffset);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + MapObject.StateFlagsOffset, flags | ConstructFlags);
		memory.WriteByte(instance + ModeOffset, 3);
		return instance;
	}
}
