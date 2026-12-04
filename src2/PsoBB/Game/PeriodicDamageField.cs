using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the periodic damage field (<see cref="PeriodicDamageField"/>, vtable <c>0x00B269A0</c>).</summary>
public interface IPeriodicDamageFieldHost : INativeObjectHost
{
	/// <summary>0x00770748: the field actor base constructor (thiscall, one argument).</summary>
	void ConstructActorBase(uint instance, uint argument);

	/// <summary>0x007BA33C, reached through the pointer at 0x00B269B4: copies the spawn record into the actor (thiscall, one argument).</summary>
	void ConstructFromSpawnRecord(uint instance, uint record);

	/// <summary>0x0077A1F4: sets the probe point from the position, lifted by the height at +0x2B4 when it is set (thiscall).</summary>
	void ResetProbePoint(uint instance);

	/// <summary>0x008581C5: operator new (cdecl); returns the block.</summary>
	uint AllocateBlock(int size);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x00857E98: frees a block (cdecl).</summary>
	void FreeBlock(uint block);

	/// <summary>0x00770660: the field actor base destructor (thiscall).</summary>
	void DestroyActorBase(uint instance);

	/// <summary>0x007B97D0: builds the eight corners (96 bytes) of the field's box at a position, facing and hit record (cdecl, six arguments).</summary>
	void BuildHitBox(uint x, uint y, uint z, int angle, uint record, Span<byte> corners);

	/// <summary>0x007B97A0: builds a 16-byte hit sphere from a hit record (cdecl, five arguments).</summary>
	void BuildHitSphere(uint x, uint y, uint z, uint record, Span<byte> sphere);

	/// <summary>0x0083D2FC: tests the box corners against a sphere (cdecl, two pointer arguments).</summary>
	bool BoxIntersectsSphere(ReadOnlySpan<byte> corners, ReadOnlySpan<byte> sphere);

	/// <summary>0x0083DBD4: tests two 16-byte spheres (cdecl, two pointer arguments).</summary>
	bool SpheresIntersect(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second);

	/// <summary>0x00777414: subtracts hit points from an actor (thiscall, one argument).</summary>
	void SubtractHealth(uint actor, int amount);

	/// <summary>0x00775270: clamps an actor's hit points; the low word of the result is the remaining hit points (thiscall).</summary>
	int ClampHealth(uint actor);

	/// <summary>0x00770B58: sets an actor's hit points (thiscall, one argument).</summary>
	void SetHealth(uint actor, int health);
}

/// <summary>
/// The periodic damage field (vtable <c>0x00B269A0</c>): a box or round volume that wears down the hit points of every
/// overlapping entity once its tick counter runs out.
/// </summary>
public static class PeriodicDamageField
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B269A0;

	/// <summary>The global the constructor copies into +0x04.</summary>
	public const uint ObjectIdGlobal = 0x009C4BCC;

	/// <summary>The base of the three constants written by <see cref="InitializeConstants"/>.</summary>
	public const uint ConstantsBase = 0x00A8EB94;

	/// <summary>The first entity slot index.</summary>
	public const uint EntityStartGlobal = 0x00AAE168;

	/// <summary>The entity slot count.</summary>
	public const uint EntityCountGlobal = 0x00AAE164;

	/// <summary>The entity table.</summary>
	public const uint EntityTable = 0x00AAD720;

	/// <summary>The tag that entities must carry at +0x3F0 to be hit.</summary>
	public const uint EntityTagGlobal = 0x00AAFCA0;

	/// <summary>The size of the hit block the constructor allocates.</summary>
	public const int HitBlockSize = 0x2C;

	private const uint Position = 0x38;
	private const uint Facing = 0x60;
	private const uint Round = 0x8C;
	private const uint HitBlock = 0x33C;
	private const uint TickCounter = 0x340;
	private const uint TickLimit = 0x344;

	/// <summary>The fraction of the target's +0x334 hit points taken per hit (the float at 0x00930864).</summary>
	private static readonly double HitFraction = BitConverter.UInt32BitsToSingle(0x3BDA740E);

	private static void CopyVector(INativeMemory memory, uint source, uint destination)
	{
		memory.WriteUInt32(destination, memory.ReadUInt32(source));
		memory.WriteUInt32(destination + 4, memory.ReadUInt32(source + 4));
		memory.WriteUInt32(destination + 8, memory.ReadUInt32(source + 8));
	}

	/// <summary>Builds the field around the spawn record, registers it and fills its hit block; returns the object.</summary>
	[Original(0x00619680)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IPeriodicDamageFieldHost host)
	{
		host.ConstructActorBase(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ObjectIdGlobal));
		host.ConstructFromSpawnRecord(instance, spawn);
		CopyVector(memory, instance + Position, instance + 0x2A4);
		CopyVector(memory, instance + 0x2A4, instance + 0x298);
		CopyVector(memory, instance + 0x298, instance + 0x44);
		host.ResetProbePoint(instance);
		uint block = host.AllocateBlock(HitBlockSize);
		memory.WriteUInt32(instance + HitBlock, block);
		host.InitializeColliders(instance, block, 1);
		host.UpdateColliders(instance);
		host.RegisterFieldEntity(instance);
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock), 0);
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 4, 0);
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 8, 0);
		if (memory.ReadUInt32(instance + Round) == 0)
			FillBoxHitBlock(instance, memory);
		else
			FillRoundHitBlock(instance, memory);
		return instance;
	}

	/// <summary>Runs the destructor, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x00619568)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IPeriodicDamageFieldHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>Unregisters the object and frees its colliders and hit block.</summary>
	[Original(0x0061958C)]
	public static void Destroy(uint instance, INativeMemory memory, IPeriodicDamageFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.FreeBlock(memory.ReadUInt32(instance + HitBlock));
		host.DestroyActorBase(instance);
	}

	/// <summary>Fills the hit block for a round field: one radius from +0x6C, with the facing at +0x60 cleared.</summary>
	[Original(0x00619A18)]
	public static void FillRoundHitBlock(uint instance, INativeMemory memory)
	{
		uint block = memory.ReadUInt32(instance + HitBlock);
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + Facing, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(block + 0x1C, memory.ReadUInt32(instance + Position));
		memory.WriteUInt32(block + 0x20, memory.ReadUInt32(instance + Position + 4));
		memory.WriteUInt32(block + 0x24, memory.ReadUInt32(instance + Position + 8));
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0x10, memory.ReadUInt32(instance + 0x6C));
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0xC, memory.ReadUInt32(instance + 0x6C));
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0x14, 1);
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0x18, 0x18002);
		memory.WriteUInt32(instance + TickCounter, 0);
		memory.WriteUInt32(instance + TickLimit, memory.ReadUInt32(instance + 0x88));
	}

	/// <summary>Fills the hit block for a box field: half extents from +0x68 and +0x70.</summary>
	[Original(0x00619A84)]
	public static void FillBoxHitBlock(uint instance, INativeMemory memory)
	{
		uint block = memory.ReadUInt32(instance + HitBlock);
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(block + 0x1C, memory.ReadUInt32(instance + Position));
		memory.WriteUInt32(block + 0x20, memory.ReadUInt32(instance + Position + 4));
		memory.WriteUInt32(block + 0x24, memory.ReadUInt32(instance + Position + 8));
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0x10, memory.ReadUInt32(instance + 0x68));
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0xC, memory.ReadUInt32(instance + 0x70));
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0x14, 1);
		memory.WriteUInt32(memory.ReadUInt32(instance + HitBlock) + 0x18, 0x18002);
		memory.WriteUInt32(instance + TickCounter, 0);
		memory.WriteUInt32(instance + TickLimit, memory.ReadUInt32(instance + 0x88));
	}

	/// <summary>Sweeps the entity table and hits every entity that overlaps the field.</summary>
	[Original(0x006197D4)]
	public static void Step(uint instance, INativeMemory memory, IPeriodicDamageFieldHost host)
	{
		Span<byte> corners = stackalloc byte[96];
		Span<byte> spheres = stackalloc byte[32];
		Span<byte> field = spheres[..16];
		Span<byte> other = spheres[16..];
		int index = 0;
		int end = (int)(memory.ReadUInt32(EntityStartGlobal) + memory.ReadUInt32(EntityCountGlobal));
		for (; index < end; index++)
		{
			uint entity = memory.ReadUInt32(EntityTable + (uint)(index * 4));
			if (entity == 0 || entity == instance || (memory.ReadUInt32(entity + 0x30) & 0x800) != 0)
				continue;
			ushort id = memory.ReadUInt16(entity + 0x1C);
			if (id == 0xFFFF || id >= 0x1000 || memory.ReadUInt32(entity + 0x3F0) != memory.ReadUInt32(EntityTagGlobal))
				continue;
			bool hit;
			if (memory.ReadUInt32(instance + Round) == 0)
			{
				host.BuildHitBox(memory.ReadUInt32(instance + Position), memory.ReadUInt32(instance + Position + 4),
					memory.ReadUInt32(instance + Position + 8), (int)memory.ReadUInt32(instance + Facing),
					memory.ReadUInt32(instance + HitBlock), corners);
				host.BuildHitSphere(memory.ReadUInt32(entity + Position), memory.ReadUInt32(entity + Position + 4),
					memory.ReadUInt32(entity + Position + 8), entity + 0x758, other);
				hit = host.BoxIntersectsSphere(corners, other);
			}
			else
			{
				host.BuildHitSphere(memory.ReadUInt32(instance + Position), memory.ReadUInt32(instance + Position + 4),
					memory.ReadUInt32(instance + Position + 8), memory.ReadUInt32(instance + HitBlock), field);
				host.BuildHitSphere(memory.ReadUInt32(entity + Position), memory.ReadUInt32(entity + Position + 4),
					memory.ReadUInt32(entity + Position + 8), entity + 0x758, other);
				hit = host.SpheresIntersect(field, other);
			}

			if (hit)
				ApplyPeriodicDamage(instance, entity, memory, host);
			end = (int)(memory.ReadUInt32(EntityStartGlobal) + memory.ReadUInt32(EntityCountGlobal));
		}
	}

	/// <summary>Counts the field's ticks; once the limit is reached it takes a fraction of the target's hit points, leaving it at 1 when that would kill it.</summary>
	[Original(0x00619948)]
	public static void ApplyPeriodicDamage(uint instance, uint target, INativeMemory memory, IPeriodicDamageFieldHost host)
	{
		int counter = (int)memory.ReadUInt32(instance + TickCounter);
		if (counter < (int)memory.ReadUInt32(instance + TickLimit))
		{
			memory.WriteUInt32(instance + TickCounter, (uint)(counter + 1));
			return;
		}

		memory.WriteUInt32(instance + TickCounter, 0);
		int hitPoints = (short)memory.ReadUInt16(target + 0x334);
		int amount = (short)FloatingPointMath.TruncateToInt32(hitPoints * HitFraction);
		if (amount <= 1)
			amount = 1;
		host.SubtractHealth(target, amount);
		if ((short)host.ClampHealth(target) > 0)
			return;
		if ((memory.ReadUInt32(target + 0x30) & 0x800) != 0)
			return;
		host.SetHealth(target, 1);
	}

	/// <summary>Stores the field's constants.</summary>
	[Original(0x006199F8)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(ConstantsBase, BitConverter.SingleToUInt32Bits(1.0f));
		memory.WriteUInt32(ConstantsBase + 4, BitConverter.SingleToUInt32Bits(8.0f));
		memory.WriteUInt32(ConstantsBase + 8, BitConverter.SingleToUInt32Bits(1.5f));
	}
}
