using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the collision zone field object (<see cref="FeCollisionZoneObject"/>).</summary>
public interface IFeCollisionZoneHost : INativeObjectHost
{
	/// <summary>0x00770660: the destructor of the zone's collision base class (thiscall).</summary>
	void DestroyCollisionBase(uint instance);

	/// <summary>0x00770748: the constructor of the zone's collision base class (thiscall, one argument).</summary>
	void ConstructCollisionBase(uint instance, uint argument);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x00857E98: frees the memory at <paramref name="memory"/> (cdecl operator delete).</summary>
	void Delete(uint memory);

	/// <summary>0x0077A1F4: resets the collision base state of the object (thiscall).</summary>
	void ResetCollisionState(uint instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x007B9A88: attaches the collider set at <paramref name="colliders"/> to the object (thiscall, two arguments: the set and the flag 1).</summary>
	void AttachColliders(uint instance, uint colliders, uint flag);

	/// <summary>0x007B999C: updates the world centers of the object's colliders (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x00638530: sets the collider of the object up as a box (thiscall).</summary>
	void ConfigureBoxCollider(uint instance);

	/// <summary>0x006384D8: sets the collider of the object up as a sphere (thiscall).</summary>
	void ConfigureSphereCollider(uint instance);

	/// <summary>0x007B97D0: builds the eight corners (24 floats) of the box swept by a collider at a position turned by an angle (cdecl, six arguments).</summary>
	void BuildHexahedron(uint x, uint y, uint z, uint angle, uint collider, Span<uint> corners);

	/// <summary>0x007B97A0: builds the four-word sphere record of a collider at a position (cdecl, five arguments).</summary>
	void BuildSphere(uint x, uint y, uint z, uint collider, Span<uint> sphere);

	/// <summary>0x0083D2FC: tests a corner record against a sphere record (cdecl, two pointers); zero when they miss.</summary>
	int HexahedronIntersectsSphere(ReadOnlySpan<uint> corners, ReadOnlySpan<uint> sphere);

	/// <summary>0x0083DBD4: tests two sphere records against each other (cdecl, two pointers); zero when they miss.</summary>
	int SpheresIntersect(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second);
}

/// <summary>
/// The collision zone field object (vtable <c>0x00B2CC20</c>, built on the collision base class 0x00770748): a box or sphere
/// collider that, every frame, sets and clears flag bits of the field entities that touch it.
/// </summary>
public static class FeCollisionZoneObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2CC20;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C673C;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The field entity table the update walks.</summary>
	public const uint EntityTable = 0x00AAD720;

	/// <summary>The first of the two globals whose sum is the number of entity table slots.</summary>
	public const uint EntityCountA = 0x00AAE164;

	/// <summary>The second of the two globals whose sum is the number of entity table slots.</summary>
	public const uint EntityCountB = 0x00AAE168;

	/// <summary>The global holding the entity group the zone acts on.</summary>
	public const uint EntityGroup = 0x00AAFCA0;

	private const int ObjectSize = 0x340;
	private const int ColliderSetSize = 0x2C;
	private const uint ColliderSetOffset = 0x33C;
	private const uint ColliderRecordOffset = 0x758;

	/// <summary>The 0x00638070 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638070)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFeCollisionZoneHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x00638094 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its
	/// colliders, frees the collider set at +0x33C and runs the collision base destructor (0x00770660).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638094)]
	public static void Destroy(uint instance, INativeMemory memory, IFeCollisionZoneHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.Delete(memory.ReadUInt32(instance + ColliderSetOffset));
		host.DestroyCollisionBase(instance);
	}

	/// <summary>
	/// The 0x0063810C factory (cdecl, one argument): allocates the object (0x340 bytes) and constructs it under the task list at
	/// 0x00ACA350.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0063810C)]
	public static uint Create(uint spawn, INativeMemory memory, IFeCollisionZoneHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00638188 constructor (thiscall, two arguments): runs the collision base constructor with
	/// <paramref name="argument"/>, stores the vtable and type name, calls vtable slot 5 with <paramref name="spawn"/>, copies the
	/// position to the three saved position slots (+0x2A4, +0x298, +0x44), allocates and attaches the collider set (+0x33C), clears
	/// its first three words and configures it as a box when the shape word at +0x8C is zero, else as a sphere. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument of the collision base constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00638188)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IFeCollisionZoneHost host)
	{
		host.ConstructCollisionBase(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x2A4, x);
		memory.WriteUInt32(instance + 0x2A8, y);
		memory.WriteUInt32(instance + 0x2AC, z);
		x = memory.ReadUInt32(instance + 0x2A4);
		y = memory.ReadUInt32(instance + 0x2A8);
		z = memory.ReadUInt32(instance + 0x2AC);
		memory.WriteUInt32(instance + 0x298, x);
		memory.WriteUInt32(instance + 0x29C, y);
		memory.WriteUInt32(instance + 0x2A0, z);
		memory.WriteUInt32(instance + 0x44, memory.ReadUInt32(instance + 0x298));
		memory.WriteUInt32(instance + 0x48, memory.ReadUInt32(instance + 0x29C));
		memory.WriteUInt32(instance + 0x4C, memory.ReadUInt32(instance + 0x2A0));
		host.ResetCollisionState(instance);
		uint colliders = host.New(ColliderSetSize);
		memory.WriteUInt32(instance + ColliderSetOffset, colliders);
		host.AttachColliders(instance, colliders, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterFieldEntity(instance);
		memory.WriteUInt32(memory.ReadUInt32(instance + ColliderSetOffset), 0);
		memory.WriteUInt32(memory.ReadUInt32(instance + ColliderSetOffset) + 4, 0);
		memory.WriteUInt32(memory.ReadUInt32(instance + ColliderSetOffset) + 8, 0);
		if (memory.ReadUInt32(instance + 0x8C) == 0)
			host.ConfigureBoxCollider(instance);
		else
			host.ConfigureSphereCollider(instance);
		return instance;
	}

	/// <summary>
	/// The 0x006382DC update (vtable slot 1): for every other field entity in the entity table that is not flagged 0x800, has an
	/// id below 0x1000 and belongs to the zone's entity group, tests its sphere against the zone's box (shape word at +0x8C
	/// zero) or sphere; on a hit sets the entity's flag bits selected by the word at +0x84 and clears those selected by +0x88, bit
	/// by bit over the low eight bits.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006382DC)]
	public static void Update(uint instance, INativeMemory memory, IFeCollisionZoneHost host)
	{
		int count = Count(memory);
		Span<uint> corners = stackalloc uint[24];
		Span<uint> zoneSphere = stackalloc uint[4];
		Span<uint> entitySphere = stackalloc uint[4];
		for (int index = 0; index < count; index++)
		{
			uint entity = memory.ReadUInt32(EntityTable + (uint)index * 4);
			if (entity == 0 || entity == instance)
				continue;
			if ((memory.ReadUInt32(entity + 0x30) & 0x800) != 0)
				continue;
			ushort id = memory.ReadUInt16(entity + 0x1C);
			if (id == 0xFFFF || id >= 0x1000)
				continue;
			if (memory.ReadUInt32(entity + 0x3F0) != memory.ReadUInt32(EntityGroup))
				continue;
			bool hit;
			if (memory.ReadUInt32(instance + 0x8C) == 0)
			{
				host.BuildHexahedron(memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40),
					memory.ReadUInt32(instance + 0x60), memory.ReadUInt32(instance + ColliderSetOffset), corners);
				host.BuildSphere(memory.ReadUInt32(entity + 0x38), memory.ReadUInt32(entity + 0x3C), memory.ReadUInt32(entity + 0x40),
					entity + ColliderRecordOffset, entitySphere);
				hit = host.HexahedronIntersectsSphere(corners, entitySphere) != 0;
			}
			else
			{
				host.BuildSphere(memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40),
					memory.ReadUInt32(instance + ColliderSetOffset), zoneSphere);
				host.BuildSphere(memory.ReadUInt32(entity + 0x38), memory.ReadUInt32(entity + 0x3C), memory.ReadUInt32(entity + 0x40),
					entity + ColliderRecordOffset, entitySphere);
				hit = host.SpheresIntersect(zoneSphere, entitySphere) != 0;
			}
			if (hit)
				ApplyFlags(instance, entity, memory);
			count = Count(memory);
		}
	}

	private static void ApplyFlags(uint instance, uint entity, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(entity + 0x30);
		for (uint bit = 1; bit < 0x100; bit += bit)
		{
			uint set = bit & memory.ReadUInt32(instance + 0x84);
			if ((set & flags) == 0)
			{
				flags |= set;
				memory.WriteUInt32(entity + 0x30, flags);
			}
			uint clear = bit & memory.ReadUInt32(instance + 0x88);
			if ((clear & flags) != 0)
			{
				flags &= ~clear;
				memory.WriteUInt32(entity + 0x30, flags);
			}
		}
	}

	private static int Count(INativeMemory memory) =>
		unchecked((int)memory.ReadUInt32(EntityCountB) + (int)memory.ReadUInt32(EntityCountA));
}
