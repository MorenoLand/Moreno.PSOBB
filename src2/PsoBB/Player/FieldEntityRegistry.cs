namespace PsoBB.Player;

/// <summary>
/// Represents an active non-player entity indexed in the sorted field entity table.
/// </summary>
public sealed class FieldEntityEntry
{
	/// <summary>
	/// Initializes a field entity table entry.
	/// </summary>
	/// <param name="entityId">The unique 16-bit entity identifier (<c>+0x1C</c>).</param>
	/// <param name="target">Optional backing object for caller-side association.</param>
	/// <param name="flags">Optional entity descriptor flags (<c>+0x30</c>).</param>
	public FieldEntityEntry(ushort entityId, object? target = null, uint flags = 0)
	{
		EntityId = entityId;
		Target = target;
		Flags = flags;
	}

	/// <summary>Gets or sets the 16-bit entity identifier.</summary>
	public ushort EntityId { get; set; }

	/// <summary>Gets or sets the associated entity instance.</summary>
	public object? Target { get; set; }

	/// <summary>Gets or sets the entity descriptor flags (<c>+0x30</c>).</summary>
	public uint Flags { get; set; }

	/// <summary>Gets or sets the entity subtype/group tag (<c>+0x28</c>).</summary>
	public ushort GroupId { get; set; }

	/// <summary>Gets or sets the entity team/party affiliation identifier (<c>+0x2E</c>).</summary>
	public ushort TeamId { get; set; }

	/// <summary>Gets or sets the entity world position (<c>+0x38..+0x40</c>).</summary>
	public PsoBB.Mathematics.Vector3 Position { get; set; }

	/// <summary>Gets or sets the entity previous world position (<c>+0x44..+0x4C</c>).</summary>
	public PsoBB.Mathematics.Vector3 PreviousPosition { get; set; }

	/// <summary>Gets or sets the entity Y-axis facing angle in 16-bit turn units (<c>+0x60</c>).</summary>
	public int RotationY { get; set; }

	/// <summary>Gets or sets the cached ground collision sectors (<c>+0x90</c>), or <see langword="null"/> to query all sectors.</summary>
	public List<PsoBB.Game.CollisionSector>? CachedCollisionSectors { get; set; }

	/// <summary>Gets or sets the target subtype byte (<c>+0x98</c>) copied into attack cone slot sub-action IDs during lock commit (<c>0x007A2548</c>).</summary>
	public byte TargetSubType { get; set; }

	/// <summary>Gets or sets the entity target aim-point vector (<c>+0x300..+0x308</c>).</summary>
	public PsoBB.Mathematics.Vector3 AimPoint { get; set; }

	/// <summary>Gets or sets the collider volume state attached to this entity (<c>+0xA4/+0xA8</c>).</summary>
	public PsoBB.Game.EntityColliderState? ColliderState { get; set; }

	/// <summary>Gets or sets the active life-state word checked by <c>0x006EA71C</c> (<c>+0x96</c>; <c>1</c> = live).</summary>
	public ushort LiveStateFlag { get; set; }
}

/// <summary>
/// Maintains the sorted non-player field entity lookup table and resolves player or field entities by 16-bit ID.
/// </summary>
public static class FieldEntityRegistry
{
	/// <summary>Maximum number of non-player field entity slots in <c>0x00AAD720</c>.</summary>
	public const int MaximumEntities = 659;

	/// <summary>Number of slots in the transient entity hit buffer at <c>0x00AAD6E0</c>.</summary>
	public const int HitBufferCapacity = 16;

	/// <summary>Number of slots in the transient collider-pair hit buffer at <c>0x00AAD660</c>.</summary>
	public const int HitPairCapacity = 16;

	private const ushort InvalidEntityId = 0xFFFF;
	private const ushort FirstEnemyEntityId = 0x1000;
	private const ushort FirstObjectEntityId = 0x4000;
	private const ushort KindMask = 0x5000;

	/// <summary>Gets the fixed 16-slot collider-pair hit buffer filled by <c>0x007B8D90</c> (<c>0x00AAD660</c>).</summary>
	[OriginalGlobal(0x00AAD660)]
	public static (FieldEntityEntry? Entity, int ColliderIndex)[] HitPairs { get; } = new (FieldEntityEntry?, int)[HitPairCapacity];

	/// <summary>Gets or sets the active entry count in <see cref="HitPairs"/> (<c>0x00AAE15C</c>).</summary>
	[OriginalGlobal(0x00AAE15C)]
	public static int HitPairCount { get; set; }

	/// <summary>Gets the fixed 16-slot entity hit buffer cleared between sweeps (<c>0x00AAD6E0</c>).</summary>
	[OriginalGlobal(0x00AAD6E0)]
	public static FieldEntityEntry?[] HitEntities { get; } = new FieldEntityEntry?[HitBufferCapacity];

	/// <summary>Gets or sets the wrap-around base identifier for enemy entities (<c>0x00AAE18C</c>).</summary>
	[OriginalGlobal(0x00AAE18C)]
	public static ushort EnemyIdBase { get; set; } = FirstEnemyEntityId;

	/// <summary>Gets or sets the wrap-around base identifier for world object entities (<c>0x00AAE190</c>).</summary>
	[OriginalGlobal(0x00AAE190)]
	public static ushort ObjectIdBase { get; set; } = FirstObjectEntityId;

	/// <summary>Gets or sets the next auto-assigned world object entity identifier (<c>0x00AAE194</c>).</summary>
	[OriginalGlobal(0x00AAE194)]
	public static ushort NextObjectId { get; set; } = FirstObjectEntityId;

	/// <summary>Gets or sets the next auto-assigned enemy entity identifier (<c>0x00AAE198</c>).</summary>
	[OriginalGlobal(0x00AAE198)]
	public static ushort NextEnemyId { get; set; } = FirstEnemyEntityId;

	/// <summary>Gets or sets the next auto-assigned NPC entity identifier (<c>0x00AAE19C</c>).</summary>
	[OriginalGlobal(0x00AAE19C)]
	public static ushort NextNpcId { get; set; }

	/// <summary>Gets the sorted table of non-player field entities searched by <c>0x007B4D18</c>.</summary>
	[OriginalGlobal(0x00AAD720)]
	public static FieldEntityEntry?[] Entities { get; } = new FieldEntityEntry?[MaximumEntities];

	/// <summary>Gets or sets the count of active object entities (<c>&gt;= 0x4000</c>) at <c>0x00AAE160</c>.</summary>
	[OriginalGlobal(0x00AAE160)]
	public static int ObjectCount { get; set; }

	/// <summary>Gets or sets the count of active enemy entities (<c>0x1000..0x3FFF</c>) at <c>0x00AAE164</c>.</summary>
	[OriginalGlobal(0x00AAE164)]
	public static int EnemyCount { get; set; }

	/// <summary>Gets or sets the count of active NPC/player entities (<c>&lt; 0x1000</c>) at <c>0x00AAE168</c>.</summary>
	[OriginalGlobal(0x00AAE168)]
	public static int NpcCount { get; set; }

	/// <summary>Gets or sets the active entry count in <see cref="Entities"/>.</summary>
	[OriginalGlobal(0x00AAE16C)]
	public static int EntityCount { get; set; }

	/// <summary>
	/// Clears all registered field entities and resets <see cref="EntityCount"/> and category counts to zero.
	/// </summary>
	[Original(0x007BA13C)]
	public static void Reset()
	{
		Array.Clear(Entities);
		EntityCount = 0;
		NpcCount = 0;
		EnemyCount = 0;
		ObjectCount = 0;
	}

	/// <summary>
	/// Inserts <paramref name="entry"/> into <see cref="Entities"/> in sorted <see cref="FieldEntityEntry.EntityId"/> order,
	/// incrementing the matching category count unless <c>0xFFFF</c> or already present.
	/// </summary>
	/// <param name="entry">The field entity entry to register.</param>
	/// <returns>The entity identifier of <paramref name="entry"/>.</returns>
	[Original(0x007B4D98)]
	public static ushort Register(FieldEntityEntry entry)
	{
		ushort id = entry.EntityId;
		if (id == InvalidEntityId)
			return id;

		int count = EntityCount;
		int insertIndex;
		if (count <= 0 || id >= (Entities[count - 1]?.EntityId ?? 0))
		{
			insertIndex = count;
		}
		else
		{
			insertIndex = LowerBoundIndex(id, count - 1);
			if ((Entities[insertIndex]?.EntityId ?? 0) == id)
				return id;
			Array.Copy(Entities, insertIndex, Entities, insertIndex + 1, count - insertIndex);
		}

		Entities[insertIndex] = entry;
		EntityCount = count + 1;
		AdjustCategoryCount(id, 1);
		return id;
	}

	/// <summary>
	/// Removes <paramref name="entry"/> from <see cref="Entities"/> by binary searching its identifier and verifying reference identity.
	/// </summary>
	/// <param name="entry">The registered entity entry to remove.</param>
	/// <returns>The removed entity identifier, or <c>0xFFFF</c> when <paramref name="entry"/> was not registered at that slot.</returns>
	[Original(0x007B4E84)]
	public static ushort Unregister(FieldEntityEntry entry)
	{
		ushort id = entry.EntityId;
		int count = EntityCount;
		int index = count > 0 ? LowerBoundIndex(id, count - 1) : 0;
		if (index >= count || !ReferenceEquals(Entities[index], entry))
			return InvalidEntityId;

		Array.Copy(Entities, index + 1, Entities, index, count - index - 1);
		Entities[count - 1] = null;
		EntityCount = count - 1;
		AdjustCategoryCount(id, -1);
		return id;
	}

	/// <summary>
	/// Returns whether <paramref name="entity"/> is non-null and marked live (<see cref="FieldEntityEntry.LiveStateFlag"/> == <c>1</c>) (<c>0x006EA71C</c>).
	/// </summary>
	/// <param name="entity">Candidate field entity record.</param>
	/// <returns><see langword="true"/> when live; otherwise <see langword="false"/>.</returns>
	[Original(0x006EA71C)]
	public static bool IsEntityLive(FieldEntityEntry? entity) =>
		entity is not null && entity.LiveStateFlag == 1;

	/// <summary>
	/// Resolves a player slot or field entity via <see cref="FindById"/> and verifies it passes <see cref="IsEntityLive"/> (<c>0x00578C74</c>).
	/// </summary>
	/// <param name="entityId">16-bit entity identifier.</param>
	/// <returns>The resolved live record (<see cref="PlayerCharacter"/> or <see cref="FieldEntityEntry"/>), or <see langword="null"/>.</returns>
	[Original(0x00578C74)]
	public static object? FindLiveById(ushort entityId)
	{
		object? resolved = FindById(entityId);
		return resolved switch
		{
			FieldEntityEntry entry => IsEntityLive(entry) ? entry : null,
			PlayerCharacter player => player.LiveStateFlag == 1 ? player : null,
			_ => null,
		};
	}

	/// <summary>
	/// Looks up either a player character slot or a non-player field entity by 16-bit identifier.
	/// </summary>
	/// <param name="entityId">The 16-bit entity identifier.</param>
	/// <returns>
	/// A <see cref="PlayerCharacter"/> when <paramref name="entityId"/> is below <see cref="PlayerCharacter.MaximumSlots"/>,
	/// a <see cref="FieldEntityEntry"/> from <see cref="Entities"/> when found by binary search, or <see langword="null"/>.
	/// </returns>
	[Original(0x007B4D18)]
	public static object? FindById(ushort entityId)
	{
		if (entityId == InvalidEntityId)
			return null;
		if (entityId < PlayerCharacter.MaximumSlots)
			return PlayerCharacter.GetSlot(entityId);

		int low = 0;
		int high = EntityCount - 1;
		while (low < high)
		{
			int mid = (low + high) / 2;
			FieldEntityEntry? midEntry = Entities[mid];
			ushort midId = midEntry?.EntityId ?? 0;
			if (midId < entityId)
				low = mid + 1;
			else
				high = mid;
		}

		FieldEntityEntry? candidate = (uint)low < (uint)Entities.Length ? Entities[low] : null;
		return candidate is not null && candidate.EntityId == entityId ? candidate : null;
	}

	/// <summary>
	/// Looks up a non-player enemy entry in <see cref="Entities"/> within the enemy slice (<c>[0x1000..0x3FFF]</c>).
	/// </summary>
	/// <param name="entityId">The 16-bit entity identifier.</param>
	/// <returns>The matching <see cref="FieldEntityEntry"/>, or <see langword="null"/>.</returns>
	[Original(0x00786B3C)]
	public static FieldEntityEntry? FindEnemyById(ushort entityId)
	{
		if (entityId < FirstEnemyEntityId || entityId >= FirstObjectEntityId)
			return null;

		int low = NpcCount;
		int high = NpcCount + EnemyCount - 1;
		while (low < high)
		{
			int mid = (low + high) / 2;
			if ((Entities[mid]?.EntityId ?? 0) >= entityId)
				high = mid;
			else
				low = mid + 1;
		}

		FieldEntityEntry? candidate = (uint)low < (uint)Entities.Length ? Entities[low] : null;
		return candidate is not null && candidate.EntityId == entityId ? candidate : null;
	}

	/// <summary>
	/// Extracts the entity category bits from a 16-bit entity identifier, preserving <c>0xFFFF</c> as invalid.
	/// </summary>
	/// <param name="entityId">The 16-bit entity identifier.</param>
	/// <returns><c>0xFFFF</c> when invalid, or <c>entityId &amp; 0x5000</c>.</returns>
	[Original(0x007BA9EC)]
	public static ushort ClassifyEntityKind(ushort entityId) =>
		entityId == InvalidEntityId ? InvalidEntityId : (ushort)(entityId & KindMask);

	/// <summary>
	/// Returns the team/affiliation tag used to separate allied vs hostile targets (<c>0x007BA980</c>).
	/// </summary>
	[Original(0x007BA980)]
	public static int GetTeamAffiliation(FieldEntityEntry entity)
	{
		ArgumentNullException.ThrowIfNull(entity);
		if (PlayerItemHotbar.IsCurrentOperationModeCategory13())
			return 0;
		if (entity.EntityId >= FirstEnemyEntityId)
			return unchecked((short)entity.GroupId);

		int opMode = Audio.SoundSelection.OperationMode;
		if (opMode is 1 or 2 or 12 or 32 || PlayerItemHotbar.IsCurrentOperationModeCategory6())
			return unchecked((short)entity.TeamId);

		return unchecked((short)entity.GroupId);
	}

	/// <summary>
	/// Clears the 16-slot transient entity hit buffer at <c>0x00AAD6E0</c> and returns zero.
	/// </summary>
	/// <returns>Zero.</returns>
	[Original(0x007B51C4)]
	public static int ClearHitBuffer()
	{
		Array.Clear(HitEntities);
		return 0;
	}

	/// <summary>
	/// Allocates a sequential object entity identifier from <see cref="NextObjectId"/>, wrapping back to <see cref="ObjectIdBase"/> before <c>0xFFFF</c>.
	/// </summary>
	/// <param name="reservationCount">Additional consecutive identifiers reserved beyond one.</param>
	/// <returns>The allocated starting identifier.</returns>
	[Original(0x007BA89D)]
	public static ushort AllocateObjectId(ushort reservationCount = 0)
	{
		ushort current = NextObjectId;
		int next = reservationCount + current + 1;
		if (next >= InvalidEntityId)
		{
			current = ObjectIdBase;
			next = reservationCount + current + 1;
		}
		NextObjectId = unchecked((ushort)next);
		return current;
	}

	/// <summary>
	/// Allocates a sequential enemy entity identifier from <see cref="NextEnemyId"/>, wrapping back to <see cref="EnemyIdBase"/> at <c>0x4000</c>.
	/// </summary>
	/// <param name="reservationCount">Additional consecutive identifiers reserved beyond one.</param>
	/// <returns>The allocated starting identifier.</returns>
	[Original(0x007BA8D5)]
	public static ushort AllocateEnemyId(ushort reservationCount = 0)
	{
		ushort current = NextEnemyId;
		int next = reservationCount + current + 1;
		if (next >= FirstObjectEntityId)
		{
			current = EnemyIdBase;
			next = reservationCount + current + 1;
		}
		NextEnemyId = unchecked((ushort)next);
		return current;
	}

	/// <summary>
	/// Allocates a sequential NPC entity identifier from <see cref="NextNpcId"/>.
	/// </summary>
	/// <param name="reservationCount">Additional consecutive identifiers reserved beyond one.</param>
	/// <returns>The allocated starting identifier.</returns>
	[Original(0x007BA90D)]
	public static ushort AllocateNpcId(ushort reservationCount = 0)
	{
		ushort current = NextNpcId;
		NextNpcId = unchecked((ushort)(current + reservationCount + 1));
		return current;
	}

	/// <summary>
	/// Assigns an auto-generated entity identifier on <paramref name="entry"/> when its
	/// <see cref="FieldEntityEntry.EntityId"/> is <c>0xFFFF</c>, using <see cref="FieldEntityEntry.Flags"/>
	/// category bits (<c>0x70000000</c>) to pick NPC, enemy, or object ranges.
	/// </summary>
	/// <param name="entry">The target entity entry.</param>
	/// <param name="reservationCount">Additional consecutive identifiers reserved beyond one.</param>
	/// <returns>The resulting entity identifier.</returns>
	[Original(0x007BA834)]
	public static ushort AssignEntityId(FieldEntityEntry entry, ushort reservationCount = 0)
	{
		if (entry.EntityId != InvalidEntityId)
			return entry.EntityId;

		ushort allocated = (entry.Flags & 0x70000000u) switch
		{
			0x10000000u => AllocateNpcId(reservationCount),
			0x20000000u => AllocateEnemyId(reservationCount),
			_ => AllocateObjectId(reservationCount),
		};
		entry.EntityId = allocated;
		return allocated;
	}

	/// <summary>
	/// Assigns a default category entity identifier when unset (<c>0xFFFF</c>) and inserts
	/// <paramref name="entry"/> into <see cref="Entities"/> in sorted identifier order.
	/// </summary>
	/// <param name="entry">The field entity entry to auto-assign and register.</param>
	/// <returns>The entity identifier of <paramref name="entry"/>.</returns>
	[Original(0x007B4F54)]
	public static ushort RegisterWithAutoId(FieldEntityEntry entry)
	{
		AssignEntityId(entry, 0);
		return Register(entry);
	}

	private static int LowerBoundIndex(ushort entityId, int high)
	{
		int low = 0;
		while (low < high)
		{
			int mid = (low + high) / 2;
			if ((Entities[mid]?.EntityId ?? 0) >= entityId)
				high = mid;
			else
				low = mid + 1;
		}
		return low;
	}

	private static void AdjustCategoryCount(ushort entityId, int delta)
	{
		if (entityId < FirstEnemyEntityId)
			NpcCount += delta;
		else if (entityId < FirstObjectEntityId)
			EnemyCount += delta;
		else
			ObjectCount += delta;
	}
}
