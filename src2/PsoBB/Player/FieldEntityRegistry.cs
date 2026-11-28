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
	public FieldEntityEntry(ushort entityId, object? target = null)
	{
		EntityId = entityId;
		Target = target;
	}

	/// <summary>Gets or sets the 16-bit entity identifier.</summary>
	public ushort EntityId { get; set; }

	/// <summary>Gets or sets the associated entity instance.</summary>
	public object? Target { get; set; }
}

/// <summary>
/// Maintains the sorted non-player field entity lookup table and resolves player or field entities by 16-bit ID.
/// </summary>
public static class FieldEntityRegistry
{
	/// <summary>Maximum number of non-player field entity slots in <c>0x00AAD720</c>.</summary>
	public const int MaximumEntities = 659;

	private const ushort InvalidEntityId = 0xFFFF;
	private const ushort FirstEnemyEntityId = 0x1000;
	private const ushort FirstObjectEntityId = 0x4000;
	private const ushort KindMask = 0x5000;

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
