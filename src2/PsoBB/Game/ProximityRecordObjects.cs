using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the holder select field object (<see cref="HolderSelectFieldObject"/>), the proximity record arm and toggle objects and the switch color marker at <c>0x00662F6C..0x006636D7</c>.</summary>
public interface IProximityRecordHost : INativeObjectHost
{
	/// <summary>0x00661EEC: the constructor of the object base the holder select field object derives from (thiscall, parent and set data record, ret 8).</summary>
	void ConstructHolderBase(uint instance, uint parent, uint spawn);

	/// <summary>0x007BA1F0: the field entity destructor the proximity record arm object runs (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the field entity constructor (thiscall, parent, ret 4).</summary>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>Calls the function read from vtable slot 5 (0x007BA33C) with the object in <c>ecx</c> and the set data record as its argument (ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x0068D5A8: the player character in slot <paramref name="slot"/> (cdecl); zero when the slot is empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00689B44: the player's force lockout bit, <c>[player + 0x30] &amp; 0x2000000</c> (thiscall); the result is only tested against zero.</summary>
	uint GetPlayerLockoutBit(uint player);

	/// <summary>0x0078EA50: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0078EA2C: the squared 3D distance of two positions (cdecl, two addresses), returned in st0.</summary>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x00805400: looks up the record with the id <paramref name="id"/> and sets bit 1 of its flags (cdecl, one argument).</summary>
	void ArmRecord(int id);

	/// <summary>0x0080539C: releases the record with the id <paramref name="id"/> when its flag bit 0 is set (cdecl, one argument).</summary>
	void ReleaseRecord(int id);

	/// <summary>0x008055E4: turns the marker on (no arguments).</summary>
	void EnableMarker();

	/// <summary>0x008055C0: turns the marker off (no arguments).</summary>
	void DisableMarker();

	/// <summary>0x00816EEC: reads the state byte of the switch with the id <paramref name="id"/> (cdecl, one argument), returned in <c>al</c>.</summary>
	byte ReadSwitchState(uint id);

	/// <summary>0x00805804: draws a marker at a position (cdecl, six arguments: position, color, heading word, value, then two zeros).</summary>
	void DrawMarker(uint position, uint color, uint heading, uint value);
}

/// <summary>The holder select field object (vtable <c>0x00B34000</c>): its mode word (+0x88, clamped to 0 or 1) selects which of the two script holders it keeps in +0xBC.</summary>
public static class HolderSelectFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34000;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C8868;

	/// <summary>The script holders the mode 0 and mode 1 select.</summary>
	public const uint FirstHolderGlobal = 0x00A95AA8, SecondHolderGlobal = 0x00A95AA4;

	/// <summary>The tuning floats the initializer stores (1.0, 8.0 and 1.5).</summary>
	public const uint TuningGlobal = 0x00A8FA70;

	/// <summary>
	/// The 0x00662F6C constructor (thiscall, parent and set data record, ret 8): runs the base constructor, stores the vtable and descriptor, clamps the mode word (+0x88) to 0..1 into +0xC0 and
	/// stores the matching holder (zero for any other mode, which the clamp rules out) in +0xBC. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00662F6C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityRecordHost host)
	{
		host.ConstructHolderBase(instance, parent, spawn);
		int mode = unchecked((int)memory.ReadUInt32(instance + 0x88));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		if (!(mode > 0))
			mode = 0;
		if (!(mode < 1))
			mode = 1;
		memory.WriteUInt32(instance + 0xC0, unchecked((uint)mode));
		uint holder = mode == 0 ? memory.ReadUInt32(FirstHolderGlobal) : mode == 1 ? memory.ReadUInt32(SecondHolderGlobal) : 0;
		memory.WriteUInt32(instance + 0xBC, holder);
		return instance;
	}

	/// <summary>The 0x00662FE0 tuning initializer: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8FA70.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00662FE0)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}
}

/// <summary>
/// The proximity record arm object (vtable <c>0x00B341E0</c>): it arms a record on its first update, then releases the record and ends itself once a player comes within its radius (+0x90)
/// while no player is locked out and its cooldown (+0x9C) has run out.
/// </summary>
public static class ProximityRecordArmObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B341E0;

	/// <summary>The vtable slot the constructor calls with the set data record.</summary>
	public const uint SpawnSlotAddress = 0x00B341F4;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C886C;

	/// <summary>The global that holds the slot of the local player.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The 0x00663000 deleting destructor (thiscall, flags, ret 4): stores the vtable, runs the field entity destructor and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663000)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IProximityRecordHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value =>
		{
			memory.WriteUInt32(value, Vtable);
			host.DestroyEntityBase(value);
		}, host);

	/// <summary>
	/// The 0x006632C8 constructor (thiscall, parent and set data record, ret 8): runs the field entity constructor, stores the vtable and descriptor, passes the record to the vtable slot 5, copies the radius (+0x68 to +0x90)
	/// and the record id (+0x84 to +0x94), clears the state (+0x98), sets the cooldown (+0x9C) to 3 and sets bit 4 of the flags word. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006632C8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityRecordHost host)
	{
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		uint radius = memory.ReadUInt32(instance + 0x68);
		uint record = memory.ReadUInt32(instance + 0x84);
		ushort flags = memory.ReadUInt16(instance + 8);
		memory.WriteUInt32(instance + 0x98, 0);
		memory.WriteUInt32(instance + 0x90, radius);
		memory.WriteUInt32(instance + 0x94, record);
		memory.WriteUInt32(instance + 0x9C, 3);
		memory.WriteUInt16(instance + 8, (ushort)(flags | 0x10));
		return instance;
	}

	/// <summary>
	/// The 0x0066314C update (vtable slot 1): in state 0 it arms the record (word +0x94) and enters state 1. In state 1 outside the build mode 1 it runs <see cref="UpdateLocalPlayer"/>; in the build mode 1 it
	/// does nothing while any of the four player slots is locked out, counts the cooldown down, and otherwise releases the record, sets bit 0 of the flags word and stops at the first player inside the radius.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066314C)]
	public static void Update(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		uint state = memory.ReadUInt32(instance + 0x98);
		if (state == 0)
		{
			host.ArmRecord((short)memory.ReadUInt16(instance + 0x94));
			memory.WriteUInt32(instance + 0x98, 1);
			return;
		}

		if (state != 1)
			return;
		if (host.GetBuildMode() != 1)
		{
			UpdateLocalPlayer(instance, memory, host);
			return;
		}

		bool lockedOut = false;
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player != 0 && host.GetPlayerLockoutBit(player) != 0)
				lockedOut = true;
		}

		if (lockedOut)
			return;
		int cooldown = unchecked((int)memory.ReadUInt32(instance + 0x9C));
		if (cooldown > 0)
		{
			memory.WriteUInt32(instance + 0x9C, unchecked((uint)(cooldown - 1)));
			return;
		}

		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			double distance = host.PlanarDistanceSquared(player + 0x38, instance + 0x38);
			double radius = F(memory.ReadUInt32(instance + 0x90));
			if (radius * radius > distance)
			{
				Release(instance, memory, host);
				return;
			}
		}
	}

	/// <summary>
	/// The 0x00663250 update of the local player (the player of the slot in <c>0x00A9C4F4</c>): nothing when there is no player or the player is locked out, counts the cooldown down, and otherwise releases
	/// the record and sets bit 0 of the flags word when the player is inside the radius.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663250)]
	public static void UpdateLocalPlayer(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player == 0 || host.GetPlayerLockoutBit(player) != 0)
			return;
		int cooldown = unchecked((int)memory.ReadUInt32(instance + 0x9C));
		if (cooldown > 0)
		{
			memory.WriteUInt32(instance + 0x9C, unchecked((uint)(cooldown - 1)));
			return;
		}

		double distance = host.PlanarDistanceSquared(player + 0x38, instance + 0x38);
		double radius = F(memory.ReadUInt32(instance + 0x90));
		if (radius * radius > distance)
			Release(instance, memory, host);
	}

	private static void Release(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		host.ReleaseRecord((short)memory.ReadUInt16(instance + 0x94));
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}
}

/// <summary>The proximity record toggle object (vtable <c>0x00B3420C</c>): it turns the marker on when the local player comes inside its radius (+0x90) and off again when the player leaves, tracking that in bit 0 of +0x94.</summary>
public static class ProximityRecordToggleObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B3420C;

	/// <summary>The vtable slot the constructor calls with the set data record.</summary>
	public const uint SpawnSlotAddress = 0x00B34220;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C8870;

	/// <summary>The global that holds the slot of the local player.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The 0x00663064 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663064)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IProximityRecordHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00663088 destructor: stores the vtable and runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663088)]
	public static void Destroy(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00663370 constructor (thiscall, parent and set data record, ret 8): runs the field entity constructor, stores the vtable and descriptor, passes the record to the vtable slot 5, copies the radius
	/// (+0x68 to +0x90), clears the toggle (+0x94) and sets bit 4 of the flags word. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00663370)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityRecordHost host)
	{
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		uint radius = memory.ReadUInt32(instance + 0x68);
		ushort flags = memory.ReadUInt16(instance + 8);
		memory.WriteUInt32(instance + 0x94, 0);
		memory.WriteUInt32(instance + 0x90, radius);
		memory.WriteUInt16(instance + 8, (ushort)(flags | 0x10));
		return instance;
	}

	/// <summary>
	/// The 0x00663400 update (vtable slot 1): with a local player, a squared radius above the squared distance turns the marker on once (bit 0 of +0x94 was clear) and anything else turns it off once
	/// (the bit was set).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663400)]
	public static void Update(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player == 0)
			return;
		double distance = host.DistanceSquared(instance + 0x38, player + 0x38);
		double radius = F(memory.ReadUInt32(instance + 0x90));
		if (radius * radius > distance)
		{
			if ((memory.ReadUInt32(instance + 0x94) & 1) != 0)
				return;
			host.EnableMarker();
			memory.WriteUInt32(instance + 0x94, 1);
			return;
		}

		if ((memory.ReadUInt32(instance + 0x94) & 1) == 0)
			return;
		host.DisableMarker();
		memory.WriteUInt32(instance + 0x94, 0);
	}
}

/// <summary>
/// The switch color marker (vtable <c>0x00B34238</c>): its set data record holds a first switch id (+0x88 low word), a count (+0x88 high word, at most 12) and an unlocked color (+0x8C); each update draws a marker
/// that is green while every switch of the run is set and red otherwise.
/// </summary>
public static class SwitchColorMarkerObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34238;

	/// <summary>The vtable slot the constructor calls with the set data record.</summary>
	public const uint SpawnSlotAddress = 0x00B3424C;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C8874;

	/// <summary>The float the marker size (+0x9C) is raised to when it is below it.</summary>
	public const uint MinimumSizeGlobal = 0x00939070;

	/// <summary>The tuning floats the initializer stores (1.0, 8.0 and 1.5).</summary>
	public const uint TuningGlobal = 0x00A8FAC0;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The 0x006630D8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006630D8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IProximityRecordHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006630FC destructor: stores the vtable and runs the field entity destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006630FC)]
	public static void Destroy(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00663468 update (vtable slot 1): in state 0 (+0x90) it reads the switches (+0x98 plus 0 up to the count at +0x94, as 16-bit ids) and draws the marker at +0x38 in 0xFF00FF00 when the count is not positive or
	/// all of them are set and in 0xFFFF0000 otherwise; in state 1 it draws it in the color at +0xA0. The heading word (+0x60) and the size (+0x9C) go along.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663468)]
	public static void Update(uint instance, INativeMemory memory, IProximityRecordHost host)
	{
		uint state = memory.ReadUInt32(instance + 0x90);
		uint color;
		if (state == 0)
		{
			color = 0xFF00FF00;
			if (unchecked((int)memory.ReadUInt32(instance + 0x94)) > 0)
			{
				bool allSet = true;
				int index = 0;
				do
				{
					uint id = (ushort)(unchecked((uint)index) + memory.ReadUInt32(instance + 0x98));
					if (host.ReadSwitchState(id) == 0)
						allSet = false;
					index++;
				}
				while (index < unchecked((int)memory.ReadUInt32(instance + 0x94)));
				if (!allSet)
					color = 0xFFFF0000;
			}
		}
		else if (state == 1)
		{
			color = memory.ReadUInt32(instance + 0xA0);
		}
		else
		{
			return;
		}

		host.DrawMarker(instance + 0x38, color, memory.ReadUInt16(instance + 0x60), memory.ReadUInt32(instance + 0x9C));
	}

	/// <summary>
	/// The 0x00663540 set data reader: stores the switch mode (+0x84 clamped to 0..1) in +0x90 and the unlocked color (+0x8C) in +0xA0, raises the float at +0x68 to the minimum size into +0x9C (the
	/// float itself when it is larger or not comparable), clamps the high word of +0x88 to 0..12 into +0x94 and stores the smaller of 255 minus that and the low word of +0x88 into +0x98.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00663540)]
	public static void ReadSpawnRecord(uint instance, INativeMemory memory)
	{
		int mode = unchecked((int)memory.ReadUInt32(instance + 0x84));
		float size = F(memory.ReadUInt32(instance + 0x68));
		float minimum = F(memory.ReadUInt32(MinimumSizeGlobal));
		if (!(mode > 0))
			mode = 0;
		if (!(mode < 1))
			mode = 1;
		memory.WriteUInt32(instance + 0x90, unchecked((uint)mode));
		uint packed = memory.ReadUInt32(instance + 0x88);
		memory.WriteUInt32(instance + 0xA0, memory.ReadUInt32(instance + 0x8C));
		float result = minimum >= size ? minimum : size;
		memory.WriteUInt32(instance + 0x9C, BitConverter.SingleToUInt32Bits(result));
		int count = (ushort)(unchecked((int)packed) >> 16);
		int first = (ushort)packed;
		if (!(count > 0))
			count = 0;
		if (!(count < 12))
			count = 12;
		memory.WriteUInt32(instance + 0x94, unchecked((uint)count));
		int room = 0xFF - count;
		if (!(room < first))
			room = first;
		memory.WriteUInt32(instance + 0x98, unchecked((uint)room));
	}

	/// <summary>
	/// The 0x00663654 constructor (thiscall, parent and set data record, ret 8): runs the field entity constructor, stores the vtable and descriptor, passes the record to the vtable slot 5, reads the record
	/// with <see cref="ReadSpawnRecord"/> and sets bit 4 of the flags word. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00663654)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IProximityRecordHost host)
	{
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		ReadSpawnRecord(instance, memory);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 0x10));
		return instance;
	}

	/// <summary>The 0x006636D8 tuning initializer: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8FAC0.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006636D8)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}
}
