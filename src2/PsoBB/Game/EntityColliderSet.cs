using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Player;

namespace PsoBB.Game;

/// <summary>
/// A single 44-byte collision primitive entry attached to an entity collider array.
/// </summary>
public sealed class EntityColliderEntry
{
	/// <summary>
	/// Gets or sets the local-space center vector (<c>+0x00..+0x08</c>).
	/// </summary>
	public Vector3 LocalCenter { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x0C</c>.
	/// </summary>
	public uint Field0C { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x10</c>.
	/// </summary>
	public uint Field10 { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x14</c>.
	/// </summary>
	public uint Field14 { get; set; }

	/// <summary>
	/// Gets or sets the metadata word at offset <c>+0x18</c>.
	/// </summary>
	public uint Field18 { get; set; }

	/// <summary>
	/// Gets or sets the world-space center updated by <see cref="EntityColliderSet"/> (<c>+0x1C..+0x24</c>).
	/// </summary>
	public Vector3 WorldCenter { get; set; }

	/// <summary>
	/// Gets or sets the trailing metadata word at offset <c>+0x28</c>.
	/// </summary>
	public uint Field28 { get; set; }

	/// <summary>
	/// Creates an exact copy of this collider entry.
	/// </summary>
	/// <returns>A cloned <see cref="EntityColliderEntry"/> instance.</returns>
	public EntityColliderEntry Clone() => new()
	{
		LocalCenter = LocalCenter,
		Field0C = Field0C,
		Field10 = Field10,
		Field14 = Field14,
		Field18 = Field18,
		WorldCenter = WorldCenter,
		Field28 = Field28,
	};
}

/// <summary>
/// Entity fields accessed when allocating and updating entity collider volumes.
/// </summary>
public sealed class EntityColliderState
{
	/// <summary>
	/// Gets or sets the entity world position (<c>+0x38</c>).
	/// </summary>
	public Vector3 Position { get; set; }

	/// <summary>
	/// Gets or sets the entity Y-axis facing angle in 16-bit turn units (<c>+0x60</c>).
	/// </summary>
	public int RotationY { get; set; }

	/// <summary>
	/// Gets or sets the per-collider runtime handle array (<c>+0x9C</c>).
	/// </summary>
	public uint[]? RuntimeHandles { get; set; }

	/// <summary>
	/// Gets or sets the collider primitive array (<c>+0xA4</c>).
	/// </summary>
	public EntityColliderEntry[]? Entries { get; set; }

	/// <summary>
	/// Gets or sets the active collider entry count (<c>+0xA8</c>).
	/// </summary>
	public int EntryCount { get; set; }

	/// <summary>
	/// Gets or sets the optional task node whose ancestor destruction flags gate collider updates.
	/// </summary>
	public GameTask? OwnerTask { get; set; }
}

/// <summary>
/// Allocates and transforms entity collider volumes into world space (<c>0x007B999C</c>, <c>0x007B9A88</c>).
/// </summary>
public static class EntityColliderSet
{
	private static readonly (uint Primary, uint Blocked)[] ExclusionMaskPairs =
	[
		(0x08u, 0x2000u),
		(0x10u, 0x4000u),
		(0x20u, 0x8000u),
		(0x40u, 0x10000u),
		(0x80u, 0x40000u),
	];

	private const float EnemyScanMaxPlanarDistanceSquared = 10000.0f;
	private const float BoxColliderHalfHeight = 50.0f;
	private const uint ColliderHitSourceBit = 0x100000u;
	private const uint ColliderHitTargetBit = 0x4000000u;
	private const ushort FirstEnemyId = 0x1000;
	private const ushort FirstObjectId = 0x4000;

	/// <summary>
	/// Updates the world-space center of every collider entry attached to <paramref name="state"/>
	/// when the entity is active and unqueued for destruction.
	/// </summary>
	/// <param name="state">The entity collider state to transform.</param>
	[Original(0x007B999C)]
	public static void UpdateWorldCenters(EntityColliderState? state)
	{
		if (state is null || state.Entries is null || !(state.OwnerTask?.AllParentsUnqueuedForDestruction() ?? true))
			return;

		TransformEntriesCore(state);
	}

	/// <summary>
	/// Lazily allocates and copies template collider entries onto <paramref name="state"/>, updates
	/// their world-space centers, and ensures the runtime handle table is initialized.
	/// </summary>
	/// <param name="state">The target entity collider state.</param>
	/// <param name="templateEntries">The static template collider definitions to copy on first initialization.</param>
	/// <returns>The initialized collider entry array on <paramref name="state"/>.</returns>
	[Original(0x007B9A88)]
	public static EntityColliderEntry[] InitializeAndUpdate(
		EntityColliderState state,
		ReadOnlySpan<EntityColliderEntry> templateEntries)
	{
		if (state.Entries is null)
		{
			state.EntryCount = templateEntries.Length;
			EntityColliderEntry[] entries = new EntityColliderEntry[templateEntries.Length];
			for (int i = 0; i < templateEntries.Length; i++)
				entries[i] = templateEntries[i].Clone();
			state.Entries = entries;

			if (state.OwnerTask?.AllParentsUnqueuedForDestruction() ?? true)
				TransformEntriesCore(state);
		}

		if (state.RuntimeHandles is null)
			state.RuntimeHandles = new uint[state.EntryCount];

		return state.Entries;
	}

	/// <summary>
	/// Tests every collider pair between <paramref name="source"/> and <paramref name="target"/>
	/// after updating their world centers and filtering by layer/exclusion masks, returning the first
	/// intersecting target collider entry (<c>0x007B5318</c>).
	/// </summary>
	/// <param name="source">Source entity collider state.</param>
	/// <param name="target">Target entity collider state.</param>
	/// <returns>The intersecting <see cref="EntityColliderEntry"/> from <paramref name="target"/>, or <see langword="null"/>.</returns>
	[Original(0x007B5318)]
	public static EntityColliderEntry? FindIntersectingEntry(EntityColliderState source, EntityColliderState target)
	{
		EntityColliderEntry[]? sourceEntries = source.Entries;
		EntityColliderEntry[]? targetEntries = target.Entries;
		if (sourceEntries is null || targetEntries is null)
			return null;

		Matrix4x4 sourceRotation = Matrix4x4.Identity.RotateY(source.RotationY);
		Matrix4x4 targetRotation = Matrix4x4.Identity.RotateY(target.RotationY);
		Span<Vector3> boxA = stackalloc Vector3[8];
		Span<Vector3> boxB = stackalloc Vector3[8];

		for (int i = 0; i < source.EntryCount; i++)
		{
			EntityColliderEntry entryA = sourceEntries[i];
			entryA.WorldCenter = Vector3.Add(sourceRotation.TransformDirection(entryA.LocalCenter), source.Position);

			for (int j = 0; j < target.EntryCount; j++)
			{
				EntityColliderEntry entryB = targetEntries[j];
				if (!MasksAllowIntersection(entryA.Field18, entryB.Field18))
					continue;

				entryB.WorldCenter = Vector3.Add(targetRotation.TransformDirection(entryB.LocalCenter), target.Position);

				if (entryA.Field14 != 1u)
				{
					Vector3 centerA = new(entryA.WorldCenter.X, 0.0f, entryA.WorldCenter.Z);
					float radiusA = BitConverter.UInt32BitsToSingle(entryA.Field0C);
					if (entryB.Field14 == 1u)
					{
						BuildWorldBoxCorners(entryB, targetRotation, boxB);
						if (BoundingVolume.HexahedronIntersectsSphere(boxB, centerA, radiusA))
							return entryB;
					}
					else
					{
						Vector3 centerB = new(entryB.WorldCenter.X, 0.0f, entryB.WorldCenter.Z);
						float radiusB = BitConverter.UInt32BitsToSingle(entryB.Field0C);
						if (BoundingVolume.SpheresIntersect(centerA, radiusA, centerB, radiusB))
							return entryB;
					}
				}
				else if (entryB.Field14 == 1u)
				{
					BuildWorldBoxCorners(entryA, sourceRotation, boxA);
					BuildWorldBoxCorners(entryB, targetRotation, boxB);
					if (BoundingVolume.HexahedraIntersect(boxA, boxB))
						return entryB;
				}
				else
				{
					BuildWorldBoxCorners(entryA, sourceRotation, boxA);
					Vector3 centerB = new(entryB.WorldCenter.X, 0.0f, entryB.WorldCenter.Z);
					float radiusB = BitConverter.UInt32BitsToSingle(entryB.Field0C);
					if (BoundingVolume.HexahedronIntersectsSphere(boxA, centerB, radiusB))
						return entryB;
				}
			}
		}

		return null;
	}

	/// <summary>
	/// Scans active enemy entries (<c>0x1000..0x3FFF</c>) in <see cref="FieldEntityRegistry"/> for collider
	/// intersections against <paramref name="source"/>, recording hit entries in <see cref="FieldEntityRegistry.HitEntities"/>
	/// and updating hit flags (<c>0x007B8980</c>).
	/// </summary>
	/// <param name="source">Source collider state to test against field enemies.</param>
	/// <param name="sourceFlags">Entity descriptor flags for <paramref name="source"/> (<c>+0x30</c>).</param>
	/// <param name="selfEntry">Optional registry entry corresponding to <paramref name="source"/> to skip self-hits.</param>
	/// <returns>The first entry in <paramref name="source"/> with updated flags when any hit occurred, or <see langword="null"/>.</returns>
	[Original(0x007B8980)]
	public static EntityColliderEntry? ScanEnemyCollisions(
		EntityColliderState source,
		uint sourceFlags = 0,
		FieldEntityEntry? selfEntry = null)
	{
		EntityColliderEntry[]? sourceEntries = source.Entries;
		if (sourceEntries is null || source.EntryCount <= 0)
			return null;

		sourceEntries[0].Field18 &= ~ColliderHitSourceBit;
		if ((sourceFlags & 0x800u) != 0)
			return null;

		int entityCount = FieldEntityRegistry.EntityCount;
		bool anyHit = false;
		for (int i = 0; i < entityCount; i++)
		{
			FieldEntityEntry? candidate = FieldEntityRegistry.Entities[i];
			if (candidate is null)
				break;

			if (candidate.EntityId < FirstEnemyId || candidate.EntityId >= FirstObjectId)
				continue;

			if (ReferenceEquals(candidate, selfEntry) || (candidate.Flags & 0x80000800u) != 0)
				continue;

			if (source.Position.PlanarDistanceSquared(candidate.Position) > EnemyScanMaxPlanarDistanceSquared)
				continue;

			if (candidate.ColliderState is null)
				continue;

			candidate.ColliderState.Position = candidate.Position;
			candidate.ColliderState.RotationY = candidate.RotationY;
			EntityColliderEntry? hitEntry = FindIntersectingEntry(source, candidate.ColliderState);
			if (hitEntry is null)
				continue;

			RecordHitEntity(candidate);
			hitEntry.Field18 |= ColliderHitTargetBit;
			sourceEntries[0].Field18 |= ColliderHitSourceBit;
			anyHit = true;
		}

		return anyHit ? sourceEntries[0] : null;
	}

	private static void RecordHitEntity(FieldEntityEntry candidate)
	{
		for (int slot = 0; slot < FieldEntityRegistry.HitBufferCapacity; slot++)
		{
			FieldEntityEntry? existing = FieldEntityRegistry.HitEntities[slot];
			if (existing is null || ReferenceEquals(existing, candidate))
			{
				FieldEntityRegistry.HitEntities[slot] = candidate;
				return;
			}
		}
	}

	private static bool MasksAllowIntersection(uint a, uint b)
	{
		if ((a & b & 1u) == 0 || (a & b & 6u) == 0)
			return false;

		for (int i = 0; i < ExclusionMaskPairs.Length; i++)
		{
			(uint primary, uint blocked) = ExclusionMaskPairs[i];
			if (((a & primary) != 0 && (b & blocked) != 0) || ((b & primary) != 0 && (a & blocked) != 0))
				return false;
		}

		return true;
	}

	private static void BuildWorldBoxCorners(EntityColliderEntry entry, Matrix4x4 rotation, Span<Vector3> destination)
	{
		float hx = BitConverter.UInt32BitsToSingle(entry.Field10);
		float hz = BitConverter.UInt32BitsToSingle(entry.Field0C);
		Vector3 worldXz = new(entry.WorldCenter.X, 0.0f, entry.WorldCenter.Z);

		destination[0] = Vector3.Add(rotation.TransformDirection(new Vector3(-hx, BoxColliderHalfHeight, hz)), worldXz);
		destination[1] = Vector3.Add(rotation.TransformDirection(new Vector3(-hx, BoxColliderHalfHeight, -hz)), worldXz);
		destination[2] = Vector3.Add(rotation.TransformDirection(new Vector3(hx, BoxColliderHalfHeight, -hz)), worldXz);
		destination[3] = Vector3.Add(rotation.TransformDirection(new Vector3(hx, BoxColliderHalfHeight, hz)), worldXz);
		destination[4] = Vector3.Add(rotation.TransformDirection(new Vector3(-hx, -BoxColliderHalfHeight, hz)), worldXz);
		destination[5] = Vector3.Add(rotation.TransformDirection(new Vector3(-hx, -BoxColliderHalfHeight, -hz)), worldXz);
		destination[6] = Vector3.Add(rotation.TransformDirection(new Vector3(hx, -BoxColliderHalfHeight, -hz)), worldXz);
		destination[7] = Vector3.Add(rotation.TransformDirection(new Vector3(hx, -BoxColliderHalfHeight, hz)), worldXz);
	}

	private static void TransformEntriesCore(EntityColliderState state)
	{
		Matrix4x4 rotation = Matrix4x4.Identity.RotateY(state.RotationY);
		int count = state.EntryCount;
		EntityColliderEntry[] entries = state.Entries!;
		for (int i = 0; i < count; i++)
		{
			EntityColliderEntry entry = entries[i];
			Vector3 rotated = rotation.TransformDirection(entry.LocalCenter);
			entry.WorldCenter = Vector3.Add(rotated, state.Position);
		}
	}
}
