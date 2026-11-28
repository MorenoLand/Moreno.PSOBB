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
	private const ushort KindMask = 0x5000;

	/// <summary>Gets the sorted table of non-player field entities searched by <c>0x007B4D18</c>.</summary>
	[OriginalGlobal(0x00AAD720)]
	public static FieldEntityEntry?[] Entities { get; } = new FieldEntityEntry?[MaximumEntities];

	/// <summary>Gets or sets the active entry count in <see cref="Entities"/>.</summary>
	[OriginalGlobal(0x00AAE16C)]
	public static int EntityCount { get; set; }

	/// <summary>
	/// Clears all registered field entities and resets <see cref="EntityCount"/> to zero.
	/// </summary>
	public static void Reset()
	{
		Array.Clear(Entities);
		EntityCount = 0;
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
	/// Extracts the entity category bits from a 16-bit entity identifier, preserving <c>0xFFFF</c> as invalid.
	/// </summary>
	/// <param name="entityId">The 16-bit entity identifier.</param>
	/// <returns><c>0xFFFF</c> when invalid, or <c>entityId &amp; 0x5000</c>.</returns>
	[Original(0x007BA9EC)]
	public static ushort ClassifyEntityKind(ushort entityId) =>
		entityId == InvalidEntityId ? InvalidEntityId : (ushort)(entityId & KindMask);
}
