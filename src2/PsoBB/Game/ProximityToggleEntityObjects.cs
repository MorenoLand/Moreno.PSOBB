using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the proximity toggle entity family (vtables <c>0x00B33E98</c> to <c>0x00B34088</c>).</summary>
public interface IProximityToggleEntityHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor, given the task list (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructEntityBase(uint instance, uint taskList);

	/// <summary>0x007BA898: allocates a fresh entity id (cdecl, one argument).</summary>
	/// <param name="argument">The argument, zero.</param>
	/// <returns>The original's <c>eax</c>; its low word is stored.</returns>
	uint AllocateEntityId(uint argument);

	/// <summary>0x008173B4: nonzero while neither the task nor any parent is marked for release (thiscall).</summary>
	/// <param name="task">The task.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsTaskLive(uint task);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0061CDB0: a one-byte nullsub that takes cdecl debug arguments.</summary>
	/// <param name="arguments">The pushed arguments, first argument first.</param>
	void DebugPrint(ReadOnlySpan<uint> arguments);

	/// <summary>0x0068D5A8: the player object of a slot (cdecl, one argument); zero when there is none.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player object.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA2C: the squared distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	/// <param name="first">The address of the first position.</param>
	/// <param name="second">The address of the second position.</param>
	/// <returns>The squared distance.</returns>
	float DistanceSquared(uint first, uint second);
}

/// <summary>
/// The proximity toggle entity family: field entities (base vtable <see cref="BaseVtable"/>, 0xBC bytes in the variant the factory at 0x00661E48 builds) that
/// count themselves in <see cref="LiveCountGlobal"/>, take an id from <see cref="IdCounterGlobal"/>, follow a radius at +0xAC and report entering or leaving the
/// local player's range through a toggle at +0xB4.
/// </summary>
public static class ProximityToggleEntityObjects
{
	/// <summary>The base vtable.</summary>
	public const uint BaseVtable = 0x00B33E98;

	/// <summary>The vtable of the variant the factory at 0x00661E48 builds.</summary>
	public const uint BuiltVtable = 0x00B33ED4;

	/// <summary>The vtable of the second variant.</summary>
	public const uint SecondVtable = 0x00B33F10;

	/// <summary>The vtable of the third variant.</summary>
	public const uint ThirdVtable = 0x00B33F4C;

	/// <summary>The vtable of the fourth variant.</summary>
	public const uint FourthVtable = 0x00B33F88;

	/// <summary>The vtable of the fifth variant.</summary>
	public const uint FifthVtable = 0x00B33FC4;

	/// <summary>The vtable of the sixth variant.</summary>
	public const uint SixthVtable = 0x00B34000;

	/// <summary>The vtable of the collider-owning variant at 0x006619DC.</summary>
	public const uint ColliderVtable = 0x00B3403C;

	/// <summary>The vtable of the owner of the singleton at <see cref="SingletonGlobal"/>.</summary>
	public const uint SingletonOwnerVtable = 0x00B34078;

	/// <summary>The vtable of the collider-owning variant at 0x00661C30.</summary>
	public const uint SecondColliderVtable = 0x00B34088;

	/// <summary>The count of live entities of the family.</summary>
	public const uint LiveCountGlobal = 0x00A8FA7C;

	/// <summary>The singleton the owner destroys, also the parent the factory constructs under.</summary>
	public const uint SingletonGlobal = 0x00A8FA80;

	/// <summary>The 16-bit counter the constructor takes the object's number from.</summary>
	public const uint IdCounterGlobal = 0x00A8FA94;

	/// <summary>The address of the first tuning global the initializer at 0x00661858 sets.</summary>
	public const uint TuningGlobal = 0x00A8FA60;

	/// <summary>The dword stored at +4 by the base constructor.</summary>
	public const uint BaseTagGlobal = 0x009C8844;

	/// <summary>The dword stored at +4 by the variant constructor.</summary>
	public const uint VariantTagGlobal = 0x009C8848;

	/// <summary>The slot 5 entry of the base vtable the constructor calls (applies the set data).</summary>
	public const uint ApplySetDataSlot = 0x00B33EAC;

	/// <summary>The scale applied to the radius in the debug trace of 0x00661CFC (a float).</summary>
	public const uint TraceScaleConstant = 0x00939058;

	/// <summary>The color record the debug trace of 0x00661CFC takes.</summary>
	public const uint TraceColorRecord = 0x009FF9E0;

	/// <summary>The size of the object the factory allocates.</summary>
	public const int ObjectSize = 0xBC;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the radius (a float).</summary>
	public const uint RadiusOffset = 0xAC;

	/// <summary>The offset of the copy of the dword at +0x84.</summary>
	public const uint CopiedCountOffset = 0xB0;

	/// <summary>The offset of the range toggle.</summary>
	public const uint ToggleOffset = 0xB4;

	/// <summary>The offset of the linked task.</summary>
	public const uint LinkedTaskOffset = 0xB8;

	/// <summary>The vtable slot 9 offset (the in-view test).</summary>
	public const uint InViewSlotOffset = 0x24;

	/// <summary>The vtable slot 13 offset (whether a linked task should exist).</summary>
	public const uint WantsLinkedTaskSlotOffset = 0x34;

	/// <summary>The vtable slot 14 offset (creates the linked task).</summary>
	public const uint CreateLinkedTaskSlotOffset = 0x38;

	/// <summary>The slot of the local player the range test uses.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The <c>0x00661858</c> tuning initializer: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8FA60.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00661858)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>The <c>0x00661878</c> deleting destructor (ret 4): runs <see cref="DestroyBase"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661878)]
	public static void DeletingDestroyBase(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyBase(value, memory, host), host);
	}

	/// <summary>The <c>0x0066189C</c> deleting destructor (ret 4) of the variant with vtable <see cref="BuiltVtable"/>: stores the vtable, runs <see cref="DestroyBase"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066189C)]
	public static void DeletingDestroyBuilt(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		DeleteVariant(instance, flags, BuiltVtable, memory, host);

	/// <summary>The <c>0x00661954</c> deleting destructor (ret 4) of the variant with vtable <see cref="SecondVtable"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661954)]
	public static void DeletingDestroySecond(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		DeleteVariant(instance, flags, SecondVtable, memory, host);

	/// <summary>The <c>0x00661A44</c> deleting destructor (ret 4) of the variant with vtable <see cref="ThirdVtable"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661A44)]
	public static void DeletingDestroyThird(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		DeleteVariant(instance, flags, ThirdVtable, memory, host);

	/// <summary>The <c>0x00661AA8</c> deleting destructor (ret 4) of the variant with vtable <see cref="FourthVtable"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661AA8)]
	public static void DeletingDestroyFourth(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		DeleteVariant(instance, flags, FourthVtable, memory, host);

	/// <summary>The <c>0x00661B0C</c> deleting destructor (ret 4) of the variant with vtable <see cref="FifthVtable"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661B0C)]
	public static void DeletingDestroyFifth(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		DeleteVariant(instance, flags, FifthVtable, memory, host);

	/// <summary>The <c>0x00661C98</c> deleting destructor (ret 4) of the variant with vtable <see cref="SixthVtable"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661C98)]
	public static void DeletingDestroySixth(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		DeleteVariant(instance, flags, SixthVtable, memory, host);

	/// <summary>The <c>0x00661900</c> destructor of the base: stores <see cref="BaseVtable"/>, decrements <see cref="LiveCountGlobal"/> and runs the field entity base destructor (<c>0x007B4AEC</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661900)]
	public static void DestroyBase(uint instance, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(LiveCountGlobal, unchecked(memory.ReadUInt32(LiveCountGlobal) - 1));
		host.DestroyEntityBase(instance);
	}

	/// <summary>The <c>0x006619B8</c> deleting destructor (ret 4) of the collider-owning variant: runs <see cref="DestroyColliderOwner"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006619B8)]
	public static void DeletingDestroyColliderOwner(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyColliderOwner(value, memory, host), host);

	/// <summary>The <c>0x006619DC</c> destructor of the collider-owning variant: stores <see cref="ColliderVtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006619DC)]
	public static void DestroyColliderOwner(uint instance, INativeMemory memory, IProximityToggleEntityHost host) =>
		DestroyWithColliders(instance, ColliderVtable, memory, host);

	/// <summary>The <c>0x00661C0C</c> deleting destructor (ret 4) of the second collider-owning variant: runs <see cref="DestroySecondColliderOwner"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661C0C)]
	public static void DeletingDestroySecondColliderOwner(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySecondColliderOwner(value, memory, host), host);

	/// <summary>The <c>0x00661C30</c> destructor of the second collider-owning variant: like <see cref="DestroyColliderOwner"/> with <see cref="SecondColliderVtable"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661C30)]
	public static void DestroySecondColliderOwner(uint instance, INativeMemory memory, IProximityToggleEntityHost host) =>
		DestroyWithColliders(instance, SecondColliderVtable, memory, host);

	/// <summary>The <c>0x00661B70</c> deleting destructor (ret 4) of the singleton owner: runs <see cref="DestroySingletonOwner"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661B70)]
	public static void DeletingDestroySingletonOwner(uint instance, uint flags, INativeMemory memory, IProximityToggleEntityHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySingletonOwner(value, memory, host), host);

	/// <summary>
	/// The <c>0x00661B94</c> destructor of the singleton owner: stores <see cref="SingletonOwnerVtable"/>, deletes the singleton at <see cref="SingletonGlobal"/> through
	/// its deleting destructor (vtable slot 0 with flags 1) and clears it, then runs the task object base destructor (<c>0x008171E8</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661B94)]
	public static void DestroySingletonOwner(uint instance, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, SingletonOwnerVtable);
		uint singleton = memory.ReadUInt32(SingletonGlobal);
		if (singleton != 0)
		{
			host.CallVirtual(singleton, memory.ReadUInt32(memory.ReadUInt32(singleton)), [1]);
			memory.WriteUInt32(SingletonGlobal, 0);
		}

		host.DestroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00661CFC</c> trace (vtable slot 12): when the in-view test (vtable slot 9 with 200.0 and 10.0) passes it prints the position, the radius at +0xAC times
	/// the constant at <see cref="TraceScaleConstant"/> and the color record.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661CFC)]
	public static void TraceWhenInView(uint instance, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + InViewSlotOffset);
		if (host.CallVirtual(instance, function, [0x43480000, 0x41200000]) == 0)
			return;
		float radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + RadiusOffset));
		float scale = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(TraceScaleConstant));
		host.DebugPrint([instance + PositionOffset, BitConverter.SingleToUInt32Bits((float)((double)radius * scale)), TraceColorRecord]);
	}

	/// <summary>
	/// The <c>0x00661D40</c> linked task refresh (vtable slot 1): a linked task at +0xB8 that is no longer live is cleared; without one, vtable slot 13 decides whether
	/// to create it through slot 14.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661D40)]
	public static void RefreshLinkedTask(uint instance, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint task = memory.ReadUInt32(instance + LinkedTaskOffset);
		if (task != 0)
		{
			if (host.IsTaskLive(task) == 0)
			{
				memory.WriteUInt32(instance + LinkedTaskOffset, 0);
				task = 0;
			}
			else
			{
				task = memory.ReadUInt32(instance + LinkedTaskOffset);
			}
		}

		if (task != 0)
			return;
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + WantsLinkedTaskSlotOffset), []) == 0)
			return;
		uint created = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + CreateLinkedTaskSlotOffset), []);
		memory.WriteUInt32(instance + LinkedTaskOffset, created);
	}

	/// <summary>The <c>0x00661D8C</c> entered test (vtable slot 13 of two variants): whether <see cref="UpdateRangeState"/> with the radius at +0xAC returns 1.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the local player has just entered the range.</returns>
	[Original(0x00661D8C)]
	public static bool HasEnteredRange(uint instance, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return UpdateRangeState(instance, BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + RadiusOffset)), memory, host) == 1;
	}

	/// <summary>
	/// The <c>0x00661DA8</c> range state (ret 4): tests the local player against the squared radius and updates the toggle at +0xB4; returns 1 when entering (toggle cleared),
	/// 0 while inside, 2 while outside and 3 when leaving (toggle set).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="radius">The radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The state, 0 to 3.</returns>
	[Original(0x00661DA8)]
	public static uint UpdateRangeState(uint instance, float radius, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (IsPlayerWithin(instance, (float)((double)radius * radius), memory, host))
		{
			if (memory.ReadUInt32(instance + ToggleOffset) != 0)
			{
				memory.WriteUInt32(instance + ToggleOffset, 0);
				return 1;
			}

			return 0;
		}

		if (memory.ReadUInt32(instance + ToggleOffset) != 0)
			return 2;
		memory.WriteUInt32(instance + ToggleOffset, 1);
		return 3;
	}

	/// <summary>
	/// The <c>0x00661E0C</c> player test (ret 4): whether the local player (the slot at <see cref="PlayerSlotGlobal"/>) exists and its squared distance to the object is
	/// not at or above <paramref name="radiusSquared"/> (so a NaN distance counts as within).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="radiusSquared">The squared radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the player is within the radius.</returns>
	[Original(0x00661E0C)]
	public static bool IsPlayerWithin(uint instance, float radiusSquared, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player == 0)
			return false;
		float distance = host.DistanceSquared(player + PositionOffset, instance + PositionOffset);
		return !(distance >= radiusSquared);
	}

	/// <summary>
	/// The <c>0x00661E48</c> factory (cdecl, one argument; not listed in the function table): allocates <see cref="ObjectSize"/> bytes and, when that succeeds, runs
	/// <see cref="ConstructBuilt"/> under the parent at <see cref="SingletonGlobal"/>.
	/// </summary>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00661E48)]
	public static uint CreateBuilt(uint setData, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		ConstructBuilt(instance, memory.ReadUInt32(SingletonGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>The <c>0x00661EC4</c> constructor (ret 8) of the variant with vtable <see cref="BuiltVtable"/>: runs <see cref="ConstructBase"/>, then stores the vtable and the variant tag.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00661EC4)]
	public static uint ConstructBuilt(uint instance, uint parent, uint setData, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ConstructBase(instance, parent, setData, memory, host);
		memory.WriteUInt32(instance, BuiltVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(VariantTagGlobal));
		return instance;
	}

	/// <summary>
	/// The <c>0x00661EEC</c> base constructor (ret 8): runs the field entity base constructor, stores the vtable and tag, applies the set data (vtable slot 5), takes an
	/// entity id when the word at +0x1C is 0xFFFF, numbers the object from the 16-bit counter, copies +0x68 to the radius and +0x84 to +0xB0, sets the toggle and
	/// counts the object as live.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00661EEC)]
	public static uint ConstructBase(uint instance, uint parent, uint setData, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseTagGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(ApplySetDataSlot), [setData]);
		if (memory.ReadUInt16(instance + 0x1C) == 0xFFFF)
			memory.WriteUInt16(instance + 0x1C, unchecked((ushort)host.AllocateEntityId(0)));
		ushort number = memory.ReadUInt16(IdCounterGlobal);
		uint radius = memory.ReadUInt32(instance + 0x68);
		uint count = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt16(instance + 0xA, number);
		memory.WriteUInt32(instance + ToggleOffset, 1);
		memory.WriteUInt16(IdCounterGlobal, unchecked((ushort)(number + 1)));
		memory.WriteUInt32(instance + RadiusOffset, radius);
		memory.WriteUInt32(instance + LinkedTaskOffset, 0);
		memory.WriteUInt32(instance + CopiedCountOffset, count);
		memory.WriteUInt32(LiveCountGlobal, unchecked(memory.ReadUInt32(LiveCountGlobal) + 1));
		return instance;
	}

	private static void DeleteVariant(uint instance, uint flags, uint vtable, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(
			instance,
			unchecked((int)flags),
			value =>
			{
				memory.WriteUInt32(value, vtable);
				DestroyBase(value, memory, host);
			},
			host);
	}

	private static void DestroyWithColliders(uint instance, uint vtable, INativeMemory memory, IProximityToggleEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		DestroyBase(instance, memory, host);
	}
}
