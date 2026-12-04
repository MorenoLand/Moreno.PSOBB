using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Net;
using PsoBB.Player;

namespace PsoBB.Game;

/// <summary>
/// Query volume descriptor passed to <see cref="EntityColliderSet.SweepQueryColliders"/> (<c>0x007B8D90</c>).
/// </summary>
public sealed class EntityQueryVolume
{
	/// <summary>Gets or sets the query collider primitive array (<c>+0x00</c>).</summary>
	public EntityColliderEntry[]? Entries { get; set; }

	/// <summary>Gets or sets the active entry count (<c>+0x04</c>).</summary>
	public int EntryCount { get; set; }

	/// <summary>Gets or sets the query world origin (<c>+0x08..+0x10</c>).</summary>
	public Vector3 Position { get; set; }

	/// <summary>Gets or sets the query Y-axis facing angle in 16-bit turn units (<c>+0x14</c>).</summary>
	public int RotationY { get; set; }
}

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
	private const float QuerySweepMaxPlanarDistanceSquared = 40000.0f;
	private const float BoxColliderHalfHeight = 50.0f;
	private const float PushOutFloorProbeOffsetY = 10.0f;
	private const float BoxPushPrimaryStep = 0.1f;
	private const float BoxPushSecondaryStep = 0.010000001f;
	private const float SpherePushScale = 0.25f;
	private const float MinPushOutOffsetSquared = 1e-5f;
	private const float MinPushOutDisplacementSquared = 1e-10f;
	private const double TwoPiApprox = 6.283184051513672;
	private const ushort PushOutFallbackMaxAngleDelta = 12288;
	private const uint EntityIgnoreSourceFlag = 0x800u;
	private const uint EntityIgnoreTargetMask = 0x80000800u;
	private const uint NpcPushHitBit = 0x80000u;
	private const uint NpcPushResolvedBit = 0x400000u;
	private const uint ColliderHitSourceBit = 0x100000u;
	private const uint EnemyPushResolvedBit = 0x800000u;
	private const uint ObjectPushResolvedMask = 0x1200000u;
	private const uint BoxSlideOnlyBit = 0x20000000u;
	private const uint ColliderHitTargetBit = 0x4000000u;
	private const ushort FirstEnemyId = 0x1000;
	private const ushort FirstObjectId = 0x4000;

	private static readonly (uint SelfBit, uint TargetBit)[] PushExclusionPairs =
	[
		(0x2000u, 0x100u),
		(0x4000u, 0x200u),
		(0x8000u, 0x400u),
		(0x10000u, 0x800u),
		(0x40000u, 0x1000u),
	];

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
	/// Returns whether <paramref name="state"/> has an allocated <see cref="EntityColliderState.RuntimeHandles"/>
	/// slot at <paramref name="partIndex"/> and <paramref name="playerSlot"/> (&lt; 12) (<c>0x007B9F04</c>).
	/// </summary>
	[Original(0x007B9F04)]
	public static bool HasValidRuntimeHandleSlot(EntityColliderState? state, int partIndex, ushort playerSlot) =>
		state?.RuntimeHandles is not null
		&& playerSlot < 12
		&& (uint)partIndex < (uint)state.EntryCount
		&& (uint)partIndex < (uint)state.RuntimeHandles.Length;

	/// <summary>
	/// Clears bit <paramref name="playerSlot"/> in <see cref="EntityColliderState.RuntimeHandles"/>[<paramref name="partIndex"/>]
	/// when valid (<c>0x007B9F34</c>).
	/// </summary>
	[Original(0x007B9F34)]
	public static void ClearRuntimeHandleMaskBit(EntityColliderState? state, int partIndex, ushort playerSlot)
	{
		if (HasValidRuntimeHandleSlot(state, partIndex, playerSlot))
			state!.RuntimeHandles![partIndex] &= ~(1u << playerSlot);
	}

	/// <summary>
	/// Sets bit <paramref name="playerSlot"/> in <see cref="EntityColliderState.RuntimeHandles"/>[<paramref name="partIndex"/>]
	/// when valid (<c>0x007B9EC8</c>).
	/// </summary>
	[Original(0x007B9EC8)]
	public static void SetRuntimeHandleMaskBit(EntityColliderState? state, int partIndex, ushort playerSlot)
	{
		if (HasValidRuntimeHandleSlot(state, partIndex, playerSlot))
			state!.RuntimeHandles![partIndex] |= 1u << playerSlot;
	}

	/// <summary>
	/// Returns whether bit <paramref name="playerSlot"/> is set in
	/// <see cref="EntityColliderState.RuntimeHandles"/>[<paramref name="partIndex"/>] (<c>0x007B9F70</c>).
	/// </summary>
	[Original(0x007B9F70)]
	public static bool HasRuntimeHandleMaskBit(EntityColliderState? state, int partIndex, ushort playerSlot) =>
		HasValidRuntimeHandleSlot(state, partIndex, playerSlot)
		&& (state!.RuntimeHandles![partIndex] & (1u << playerSlot)) != 0;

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
				if (EntriesGeometricOverlap(entryA, sourceRotation, boxA, entryB, targetRotation, boxB))
					return entryB;
			}
		}

		return null;
	}

	/// <summary>
	/// Tests whether <paramref name="self"/> intersects <paramref name="target"/> within
	/// <paramref name="maxDistanceSquared"/> planar distance, recording hits without setting target hit flags (<c>0x007B65B4</c>).
	/// </summary>
	/// <param name="self">Source field entity.</param>
	/// <param name="target">Candidate target entity.</param>
	/// <param name="maxDistanceSquared">Maximum planar squared distance threshold.</param>
	/// <returns>The first intersecting target collider entry, or <see langword="null"/>.</returns>
	[Original(0x007B65B4)]
	public static EntityColliderEntry? CheckEntityCollisionWithinDistanceSquared(
		FieldEntityEntry self,
		FieldEntityEntry? target,
		float maxDistanceSquared) =>
		CheckSingleEntityCollisionCore(self, target, maxDistanceSquared, markHitTarget: false);

	/// <summary>
	/// Tests whether <paramref name="self"/> intersects <paramref name="target"/> within
	/// <paramref name="maxRadius"/> planar distance, recording hits and setting <c>0x04000000</c> on hit (<c>0x007B8338</c>).
	/// </summary>
	/// <param name="self">Source field entity.</param>
	/// <param name="target">Candidate target entity.</param>
	/// <param name="maxRadius">Maximum planar radius threshold.</param>
	/// <returns>The first intersecting target collider entry, or <see langword="null"/>.</returns>
	[Original(0x007B8338)]
	public static EntityColliderEntry? CheckEntityCollisionWithinRadius(
		FieldEntityEntry self,
		FieldEntityEntry? target,
		float maxRadius) =>
		CheckSingleEntityCollisionCore(self, target, maxRadius * maxRadius, markHitTarget: true);

	/// <summary>
	/// Scans active NPC/player entries (<c>0..NpcCount-1</c>) within <paramref name="maxRadius"/>, recording
	/// hits and updating both source (<c>0x80000</c>) and target (<c>0x04000000</c>) collider flags (<c>0x007B8618</c>).
	/// </summary>
	/// <param name="self">Source field entity.</param>
	/// <param name="maxRadius">Maximum planar radius threshold.</param>
	[Original(0x007B8618)]
	public static void ScanNpcCollisionsWithinRadius(FieldEntityEntry self, float maxRadius)
	{
		EntityColliderState? state = self.ColliderState;
		EntityColliderEntry[]? entries = state?.Entries;
		if (entries is null || state!.EntryCount <= 0)
			return;

		entries[0].Field18 &= ~NpcPushHitBit;
		float maxDistanceSquared = maxRadius * maxRadius;
		int limit = FieldEntityRegistry.NpcCount;
		for (int i = 0; i < limit; i++)
		{
			FieldEntityEntry? candidate = FieldEntityRegistry.Entities[i];
			if (candidate is null)
				continue;

			EntityColliderEntry? hitEntry = CheckSingleEntityCollisionCore(self, candidate, maxDistanceSquared, markHitTarget: true);
			if (hitEntry is not null)
				entries[0].Field18 |= NpcPushHitBit;
		}
	}

	/// <summary>
	/// Sweeps NPC/player entries (<c>0..NpcCount-1</c>) against <paramref name="self"/>, resolves push-out
	/// separation, and transforms world centers when no push hit occurred (<c>0x007B6894</c>).
	/// </summary>
	/// <param name="self">Source field entity.</param>
	[Original(0x007B6894)]
	public static void ScanNpcCollisionsAndPushOut(FieldEntityEntry self)
	{
		EntityColliderState? state = self.ColliderState;
		EntityColliderEntry[]? entries = state?.Entries;
		if (entries is null || state!.EntryCount <= 0)
			return;

		entries[0].Field18 &= ~(NpcPushHitBit | NpcPushResolvedBit);
		int count = FieldEntityRegistry.NpcCount;
		for (int i = 0; i < count; i++)
		{
			FieldEntityEntry? candidate = FieldEntityRegistry.Entities[i];
			if (candidate is null || candidate.EntityId >= FirstEnemyId)
				continue;

			EntityColliderEntry? hitEntry = CheckSingleEntityCollisionCore(self, candidate, EnemyScanMaxPlanarDistanceSquared, markHitTarget: false);
			if (hitEntry is null)
				continue;

			entries[0].Field18 |= NpcPushHitBit;
			if (!ShouldSkipPushOut(entries[0].Field18, hitEntry.Field18))
			{
				bool pushed = hitEntry.Field14 != 0
					? ResolveBoxPushOut(self, candidate, hitEntry)
					: ResolveSpherePushOut(self, hitEntry);
				if (pushed)
					entries[0].Field18 |= NpcPushResolvedBit;
			}
		}

		if ((entries[0].Field18 & (NpcPushHitBit | NpcPushResolvedBit)) == 0
			&& (state.OwnerTask?.AllParentsUnqueuedForDestruction() ?? true))
		{
			state.Position = self.Position;
			state.RotationY = self.RotationY;
			TransformEntriesCore(state);
		}
	}

	/// <summary>
	/// Sweeps enemy entries (<c>NpcCount..NpcCount+EnemyCount-1</c>) against <paramref name="self"/> and
	/// resolves push-out separation for friendly/matching-group actors (<c>0x007B798C</c>).
	/// </summary>
	/// <param name="self">Source field entity.</param>
	[Original(0x007B798C)]
	public static void ScanEnemyCollisionsAndPushOut(FieldEntityEntry self) =>
		SweepCategoryAndPushOut(
			self,
			FieldEntityRegistry.NpcCount,
			FieldEntityRegistry.NpcCount + FieldEntityRegistry.EnemyCount,
			ColliderHitSourceBit | EnemyPushResolvedBit,
			ColliderHitSourceBit,
			EnemyPushResolvedBit,
			requireSameGroupUnlessNpc: true);

	/// <summary>
	/// Sweeps world object entries (<c>NpcCount+EnemyCount..EntityCount-1</c>) against <paramref name="self"/>
	/// and resolves push-out separation (<c>0x007B7E9C</c>).
	/// </summary>
	/// <param name="self">Source field entity.</param>
	[Original(0x007B7E9C)]
	public static void ScanObjectCollisionsAndPushOut(FieldEntityEntry self) =>
		SweepCategoryAndPushOut(
			self,
			FieldEntityRegistry.NpcCount + FieldEntityRegistry.EnemyCount,
			FieldEntityRegistry.EntityCount,
			ObjectPushResolvedMask,
			0u,
			ObjectPushResolvedMask,
			requireSameGroupUnlessNpc: false);

	/// <summary>
	/// Resolves actor-vs-box collider push-out by probing stepped ground offsets along the blocker's local axes
	/// or snapping back to <see cref="FieldEntityEntry.PreviousPosition"/> when facing away (<c>0x007B6E14</c>).
	/// </summary>
	/// <param name="actor">The actor being pushed.</param>
	/// <param name="blocker">The blocking entity.</param>
	/// <param name="colliderEntry">The intersecting box collider entry on <paramref name="blocker"/>.</param>
	/// <returns><see langword="true"/> if actor position was adjusted or handled; otherwise <see langword="false"/>.</returns>
	[Original(0x007B6E14)]
	public static bool ResolveBoxPushOut(FieldEntityEntry actor, FieldEntityEntry? blocker, EntityColliderEntry? colliderEntry)
	{
		if (blocker is null || colliderEntry is null)
			return false;

		Vector3 delta = Vector3.Subtract(actor.PreviousPosition, colliderEntry.WorldCenter);
		if (GamePacketHandlers.LobbyMenuUseDeclaredCount != 0 && actor.EntityId < FirstEnemyId)
		{
			EntityColliderEntry[]? actorEntries = actor.ColliderState?.Entries;
			float selfRadius = actorEntries is not null && actorEntries.Length > 0
				? BitConverter.UInt32BitsToSingle(actorEntries[0].Field0C)
				: 0.0f;
			float halfZ = BitConverter.UInt32BitsToSingle(colliderEntry.Field0C);
			float halfX = BitConverter.UInt32BitsToSingle(colliderEntry.Field10);
			float boundX = selfRadius + halfX * halfX;
			float boundZ = selfRadius + halfZ * halfZ;

			Vector3 localDelta = Matrix4x4.Identity.RotateY(-blocker.RotationY).TransformDirection(delta);
			float remX = boundX - localDelta.X * localDelta.X;
			float remZ = boundZ - localDelta.Z * localDelta.Z;
			float horizSq = localDelta.X * localDelta.X + localDelta.Z * localDelta.Z;
			bool adjusted = false;

			if (horizSq < MinPushOutOffsetSquared)
			{
				if (TryPushOutStep(actor, new Vector3(0.0f, 0.0f, BoxPushPrimaryStep), actor.RotationY))
					return true;
			}
			else if ((colliderEntry.Field18 & BoxSlideOnlyBit) != 0)
			{
				Vector3 step = halfZ >= halfX
					? new Vector3(localDelta.X > 0.0f ? BoxPushPrimaryStep : -BoxPushPrimaryStep, 0.0f, 0.0f)
					: new Vector3(0.0f, 0.0f, localDelta.Z > 0.0f ? BoxPushPrimaryStep : -BoxPushPrimaryStep);
				if (TryPushOutStep(actor, step, blocker.RotationY))
					return true;
			}
			else
			{
				if (remX >= remZ)
				{
					if (TryPushOutStep(actor, new Vector3(0.0f, 0.0f, localDelta.Z >= 0.0f ? BoxPushPrimaryStep : -BoxPushPrimaryStep), blocker.RotationY))
						adjusted = true;
					Vector3 minor = new(localDelta.X >= 0.0f ? BoxPushSecondaryStep : -BoxPushSecondaryStep, 0.0f, 0.0f);
					if (TryPushOutStep(actor, minor, blocker.RotationY))
						return true;
				}
				else
				{
					if (TryPushOutStep(actor, new Vector3(localDelta.X >= 0.0f ? BoxPushPrimaryStep : -BoxPushPrimaryStep, 0.0f, 0.0f), blocker.RotationY))
						adjusted = true;
					Vector3 minor = new(0.0f, 0.0f, localDelta.Z >= 0.0f ? BoxPushSecondaryStep : -BoxPushSecondaryStep);
					if (TryPushOutStep(actor, minor, blocker.RotationY))
						return true;
				}

				if (adjusted)
					return true;
			}
		}

		return TryFallbackFloorSnap(actor, delta);
	}

	/// <summary>
	/// Resolves actor-vs-sphere collider push-out by sliding tangentially or snapping back to
	/// <see cref="FieldEntityEntry.PreviousPosition"/> when facing away (<c>0x007B7704</c>).
	/// </summary>
	/// <param name="actor">The actor being pushed.</param>
	/// <param name="colliderEntry">The intersecting sphere collider entry.</param>
	/// <returns><see langword="true"/> if actor position was adjusted or handled; otherwise <see langword="false"/>.</returns>
	[Original(0x007B7704)]
	public static bool ResolveSpherePushOut(FieldEntityEntry actor, EntityColliderEntry colliderEntry)
	{
		if (actor.Position.PlanarDistanceSquared(actor.PreviousPosition) < MinPushOutDisplacementSquared)
			return false;

		Vector3 toCollider = Vector3.Subtract(colliderEntry.WorldCenter, actor.PreviousPosition);
		int headingToCollider = FloatingPointMath.TruncateToInt32(Math.Atan2(toCollider.X, toCollider.Z) * 65536.0 / TwoPiApprox);
		ushort deltaAngle = unchecked((ushort)Angle.SignedDifference((short)headingToCollider, (short)actor.RotationY));
		int tangentAngle;
		if (deltaAngle < 0x4000)
			tangentAngle = 0x4000;
		else if (deltaAngle < 0xC000)
			return false;
		else
			tangentAngle = 0xC000;

		if (actor.EntityId >= FirstEnemyId)
		{
			Vector3 rotated = Matrix4x4.Identity.RotateY(tangentAngle).TransformDirection(toCollider);
			if (rotated.X * rotated.X + rotated.Z * rotated.Z > MinPushOutOffsetSquared)
			{
				Vector3 planarDir = new(rotated.X, 0.0f, rotated.Z);
				Vector3.Normalize(ref planarDir);
				Vector3 probeTarget = Vector3.Add(
					new Vector3(planarDir.X * SpherePushScale, 0.0f, planarDir.Z * SpherePushScale),
					actor.PreviousPosition);
				if (TryProbeFloorAt(actor, new Vector3(probeTarget.X, probeTarget.Y + PushOutFloorProbeOffsetY, probeTarget.Z), out Vector3 hitPos))
				{
					actor.Position = hitPos;
					return true;
				}
			}
		}

		Vector3 fallbackProbe = new(
			actor.PreviousPosition.X,
			actor.PreviousPosition.Y + PushOutFloorProbeOffsetY,
			actor.PreviousPosition.Z);
		if (TryProbeFloorAt(actor, fallbackProbe, out Vector3 snappedPos))
		{
			actor.PreviousPosition = snappedPos;
			actor.Position = snappedPos;
		}

		return true;
	}

	/// <summary>
	/// Transforms <paramref name="query"/> world centers and records matching <see cref="FieldEntityRegistry.HitPairs"/>
	/// across the entity slice <c>[startIndex, startIndex + count)</c> (<c>0x007B8D90</c>).
	/// </summary>
	/// <param name="query">The query volume descriptor.</param>
	/// <param name="startIndex">First index in <see cref="FieldEntityRegistry.Entities"/> to scan.</param>
	/// <param name="count">Number of consecutive entity slots to test.</param>
	[Original(0x007B8D90)]
	public static void SweepQueryColliders(EntityQueryVolume? query, int startIndex, int count)
	{
		EntityColliderEntry[]? queryEntries = query?.Entries;
		if (query is null || queryEntries is null || query.EntryCount <= 0)
			return;

		float sinY = (float)FixedPointTrigonometry.Sine(query.RotationY);
		float cosY = (float)FixedPointTrigonometry.Cosine(query.RotationY);
		Matrix4x4 queryRotation = Matrix4x4.Identity.RotateY(query.RotationY);
		Span<Vector3> boxA = stackalloc Vector3[8];
		Span<Vector3> boxB = stackalloc Vector3[8];

		for (int i = 0; i < query.EntryCount; i++)
		{
			EntityColliderEntry entryA = queryEntries[i];
			entryA.WorldCenter = new Vector3(
				entryA.LocalCenter.X * sinY + query.Position.X,
				query.Position.Y + entryA.LocalCenter.Y,
				entryA.LocalCenter.Z * cosY + query.Position.Z);

			if (entryA.Field14 == 1u)
				BuildWorldBoxCorners(entryA, queryRotation, boxA);

			for (int offset = 0; offset < count; offset++)
			{
				FieldEntityEntry? candidate = FieldEntityRegistry.Entities[startIndex + offset];
				if (candidate is null || (candidate.Flags & EntityIgnoreTargetMask) != 0)
					continue;

				EntityColliderState? candidateState = candidate.ColliderState;
				EntityColliderEntry[]? candidateEntries = candidateState?.Entries;
				if (candidateEntries is null || candidateState!.EntryCount <= 0)
					continue;

				if (query.Position.PlanarDistanceSquared(candidate.Position) >= QuerySweepMaxPlanarDistanceSquared)
					continue;

				Matrix4x4 candidateRotation = Matrix4x4.Identity.RotateY(candidate.RotationY);
				for (int j = 0; j < candidateState.EntryCount; j++)
				{
					EntityColliderEntry entryB = candidateEntries[j];
					if (!MasksAllowIntersection(entryA.Field18, entryB.Field18))
						continue;

					entryB.WorldCenter = Vector3.Add(candidateRotation.TransformDirection(entryB.LocalCenter), candidate.Position);
					if (EntriesGeometricOverlap(entryA, queryRotation, boxA, entryB, candidateRotation, boxB))
						RecordHitPair(candidate, j);
				}
			}
		}
	}

	/// <summary>Sweeps world object entities using <see cref="SweepQueryColliders"/> (<c>0x007B8D60</c>).</summary>
	/// <param name="query">The query volume descriptor.</param>
	[Original(0x007B8D60)]
	public static void SweepQueryObjectColliders(EntityQueryVolume? query) =>
		SweepQueryColliders(query, FieldEntityRegistry.NpcCount + FieldEntityRegistry.EnemyCount, FieldEntityRegistry.ObjectCount);

	/// <summary>Sweeps enemy entities using <see cref="SweepQueryColliders"/> (<c>0x007B976C</c>).</summary>
	/// <param name="query">The query volume descriptor.</param>
	[Original(0x007B976C)]
	public static void SweepQueryEnemyColliders(EntityQueryVolume? query) =>
		SweepQueryColliders(query, FieldEntityRegistry.NpcCount, FieldEntityRegistry.EnemyCount);

	/// <summary>Sweeps NPC/player entities using <see cref="SweepQueryColliders"/> (<c>0x007B9788</c>).</summary>
	/// <param name="query">The query volume descriptor.</param>
	[Original(0x007B9788)]
	public static void SweepQueryNpcColliders(EntityQueryVolume? query) =>
		SweepQueryColliders(query, 0, FieldEntityRegistry.NpcCount);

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

	private static EntityColliderEntry? CheckSingleEntityCollisionCore(
		FieldEntityEntry self,
		FieldEntityEntry? target,
		float maxDistanceSquared,
		bool markHitTarget)
	{
		if (target is null || ReferenceEquals(target, self)
			|| (self.Flags & EntityIgnoreSourceFlag) != 0
			|| (target.Flags & EntityIgnoreTargetMask) != 0)
		{
			return null;
		}

		if (self.Position.PlanarDistanceSquared(target.Position) > maxDistanceSquared)
			return null;

		EntityColliderState? sourceState = self.ColliderState;
		EntityColliderState? targetState = target.ColliderState;
		if (sourceState is null || targetState is null)
			return null;

		sourceState.Position = self.Position;
		sourceState.RotationY = self.RotationY;
		targetState.Position = target.Position;
		targetState.RotationY = target.RotationY;

		EntityColliderEntry? hitEntry = FindIntersectingEntry(sourceState, targetState);
		if (hitEntry is null)
			return null;

		RecordHitEntity(target);
		if (markHitTarget)
			hitEntry.Field18 |= ColliderHitTargetBit;
		return hitEntry;
	}

	private static void SweepCategoryAndPushOut(
		FieldEntityEntry self,
		int startIndex,
		int endIndexExclusive,
		uint clearMask,
		uint hitBit,
		uint resolvedBit,
		bool requireSameGroupUnlessNpc)
	{
		EntityColliderState? state = self.ColliderState;
		EntityColliderEntry[]? entries = state?.Entries;
		if (entries is null || state!.EntryCount <= 0)
			return;

		entries[0].Field18 &= ~clearMask;
		for (int i = startIndex; i < endIndexExclusive; i++)
		{
			FieldEntityEntry? candidate = FieldEntityRegistry.Entities[i];
			if (candidate is null)
				continue;
			if (requireSameGroupUnlessNpc && self.EntityId >= FirstEnemyId && self.GroupId != candidate.GroupId)
				continue;

			EntityColliderEntry? hitEntry = CheckSingleEntityCollisionCore(self, candidate, EnemyScanMaxPlanarDistanceSquared, markHitTarget: false);
			if (hitEntry is null)
				continue;

			if (hitBit != 0)
				entries[0].Field18 |= hitBit;

			if (!ShouldSkipPushOut(entries[0].Field18, hitEntry.Field18))
			{
				bool pushed = hitEntry.Field14 != 0
					? ResolveBoxPushOut(self, candidate, hitEntry)
					: ResolveSpherePushOut(self, hitEntry);
				if (pushed)
					entries[0].Field18 |= resolvedBit;
			}
		}
	}

	private static bool EntriesGeometricOverlap(
		EntityColliderEntry entryA,
		Matrix4x4 rotationA,
		Span<Vector3> boxA,
		EntityColliderEntry entryB,
		Matrix4x4 rotationB,
		Span<Vector3> boxB)
	{
		if (entryA.Field14 != 1u)
		{
			Vector3 centerA = new(entryA.WorldCenter.X, 0.0f, entryA.WorldCenter.Z);
			float radiusA = BitConverter.UInt32BitsToSingle(entryA.Field0C);
			if (entryB.Field14 == 1u)
			{
				BuildWorldBoxCorners(entryB, rotationB, boxB);
				return BoundingVolume.HexahedronIntersectsSphere(boxB, centerA, radiusA);
			}

			Vector3 centerB = new(entryB.WorldCenter.X, 0.0f, entryB.WorldCenter.Z);
			float radiusB = BitConverter.UInt32BitsToSingle(entryB.Field0C);
			return BoundingVolume.SpheresIntersect(centerA, radiusA, centerB, radiusB);
		}

		BuildWorldBoxCorners(entryA, rotationA, boxA);
		if (entryB.Field14 == 1u)
		{
			BuildWorldBoxCorners(entryB, rotationB, boxB);
			return BoundingVolume.HexahedraIntersect(boxA, boxB);
		}

		Vector3 sphereCenterB = new(entryB.WorldCenter.X, 0.0f, entryB.WorldCenter.Z);
		float sphereRadiusB = BitConverter.UInt32BitsToSingle(entryB.Field0C);
		return BoundingVolume.HexahedronIntersectsSphere(boxA, sphereCenterB, sphereRadiusB);
	}

	private static bool ShouldSkipPushOut(uint selfFlags, uint hitFlags)
	{
		for (int i = 0; i < PushExclusionPairs.Length; i++)
		{
			(uint a, uint b) = PushExclusionPairs[i];
			if (((selfFlags & a) != 0 && (hitFlags & b) != 0) || ((selfFlags & b) != 0 && (hitFlags & a) != 0))
				return true;
		}

		return false;
	}

	private static bool TryPushOutStep(FieldEntityEntry actor, Vector3 localOffset, int rotationY)
	{
		Vector3 rotated = Matrix4x4.Identity.RotateY(rotationY).TransformDirection(localOffset);
		Vector3 probeOrigin = new(
			rotated.X + actor.Position.X,
			rotated.Y + actor.Position.Y + PushOutFloorProbeOffsetY,
			rotated.Z + actor.Position.Z);
		if (!TryProbeFloorAt(actor, probeOrigin, out Vector3 hitPos))
			return false;

		actor.Position = hitPos;
		return true;
	}

	private static bool TryFallbackFloorSnap(FieldEntityEntry actor, Vector3 deltaFromCollider)
	{
		int heading = FloatingPointMath.TruncateToInt32(Math.Atan2(deltaFromCollider.X, deltaFromCollider.Z) * 65536.0 / TwoPiApprox);
		if (Angle.Difference((ushort)heading, (ushort)actor.RotationY) < PushOutFallbackMaxAngleDelta)
			return false;

		Vector3 fallbackProbe = new(
			actor.PreviousPosition.X,
			actor.PreviousPosition.Y + PushOutFloorProbeOffsetY,
			actor.PreviousPosition.Z);
		if (TryProbeFloorAt(actor, fallbackProbe, out Vector3 snappedPos))
		{
			actor.PreviousPosition = snappedPos;
			actor.Position = snappedPos;
		}

		return true;
	}

	private static bool TryProbeFloorAt(FieldEntityEntry actor, Vector3 probeOrigin, out Vector3 hitPosition)
	{
		uint mask = FieldEntityRegistry.ClassifyEntityKind(actor.EntityId) != 0 ? 21u : 85u;
		GroundHitSlot[]? hits = actor.CachedCollisionSectors is not null
			? GroundCollisionTracer.QueryCachedOrAllSectors(probeOrigin, actor.CachedCollisionSectors, mask)
			: GroundCollisionTracer.QueryAllSectors(probeOrigin, mask);
		if (hits is not null)
		{
			hitPosition = hits[0].Position;
			return true;
		}

		hitPosition = default;
		return false;
	}

	private static void RecordHitPair(FieldEntityEntry candidate, int colliderIndex)
	{
		int count = FieldEntityRegistry.HitPairCount;
		if ((uint)count >= FieldEntityRegistry.HitPairCapacity)
			return;

		for (int i = 0; i < count; i++)
		{
			(FieldEntityEntry? existingEntity, int existingIndex) = FieldEntityRegistry.HitPairs[i];
			if (ReferenceEquals(existingEntity, candidate) && existingIndex == colliderIndex)
				return;
		}

		FieldEntityRegistry.HitPairs[count] = (candidate, colliderIndex);
		FieldEntityRegistry.HitPairCount = count + 1;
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
