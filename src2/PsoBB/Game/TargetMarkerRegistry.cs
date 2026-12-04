namespace PsoBB.Game;

/// <summary>
/// Describes one 44-byte target lock-on / radar rule entry stored in <see cref="TargetMarkerRegistry.Rules"/> (<c>0x009CB4E0</c>).
/// </summary>
public readonly record struct TargetMarkerRule(
	float Range,
	float Param04,
	float Param08,
	float Param0C,
	uint Packed10,
	uint Packed14,
	uint AngleLimit18,
	uint AngleLimit1C,
	uint Flags20,
	uint Reserved24,
	uint Reserved28);

/// <summary>
/// Represents one 12-byte active entity marker slot in <see cref="TargetMarkerRegistry"/>.
/// </summary>
public struct TargetMarkerSlot
{
	/// <summary>Target entity identifier (<c>+0x00</c>; <c>0xFFFF</c> when cleared).</summary>
	public uint EntityId;

	/// <summary>Range copied from <see cref="TargetMarkerRule.Range"/> (<c>+0x04</c>).</summary>
	public float Range;

	/// <summary>Rule table index (<c>+0x08</c>; <c>-1</c> when cleared).</summary>
	public int TargetType;
}

/// <summary>
/// Manages primary and secondary 32-slot entity targeting marker lists and static rule lookups
/// (<c>0x0067CE7C</c>, <c>0x0067D134</c>, <c>0x0067D3EC</c>, <c>0x0067D488</c>, <c>0x0067D524</c>, <c>0x0067E000</c>).
/// </summary>
public static class TargetMarkerRegistry
{
	/// <summary>Maximum slots stored in each marker list.</summary>
	public const int Capacity = 32;

	/// <summary>Sentinel entity identifier assigned to cleared marker slots.</summary>
	public const uint EmptyEntityId = 0xFFFFu;

	/// <summary>Static 44-byte targeting rule presets (<c>0x009CB4E0</c>).</summary>
	[OriginalGlobal(0x009CB4E0)]
	public static IReadOnlyList<TargetMarkerRule> Rules { get; } =
	[
		new(500.0f, 15.0f, 150.0f, 10.0f, 0x000A0000u, 0x00040014u, 10922u, 5461u, 0x000A000Au, 0u, 0u),
		new(350.0f, 15.0f, 150.0f, 10.0f, 0x000A0000u, 0x00040014u, 10922u, 5461u, 0x000A000Au, 0u, 0u),
		new(1200.0f, 15.0f, 150.0f, 10.0f, 0x000A0000u, 0x00040014u, 10922u, 5461u, 0x000A000Au, 0u, 0u),
		new(500.0f, 15.0f, 150.0f, 10.0f, 0x000A0000u, 0x00040014u, 10922u, 5461u, 0x000A000Au, 0u, 0u),
		new(150.0f, 15.0f, 150.0f, 10.0f, 0x000A0000u, 0x00040014u, 5461u, 5461u, 0x000A000Au, 0u, 0u),
		new(0.0f, 15.0f, 150.0f, 10.0f, 0x000A0000u, 0x00040014u, 5461u, 5461u, 0x000A000Au, 0u, 0u),
	];

	/// <summary>Gets the 32 primary target marker slots (<c>0x00A900A0</c>).</summary>
	[OriginalGlobal(0x00A900A0)]
	public static TargetMarkerSlot[] PrimaryMarkers { get; } = CreateClearedSlots();

	/// <summary>Gets or sets the most recently added primary marker entity ID (<c>0x00A903AC</c>).</summary>
	[OriginalGlobal(0x00A903AC)]
	public static uint LastPrimaryEntityId { get; set; }

	/// <summary>Gets or sets the active primary marker count (<c>0x00A903B0</c>).</summary>
	[OriginalGlobal(0x00A903B0)]
	public static int PrimaryCount { get; set; }

	/// <summary>Gets the 32 secondary target marker slots (<c>0x00A90220</c>).</summary>
	[OriginalGlobal(0x00A90220)]
	public static TargetMarkerSlot[] SecondaryMarkers { get; } = CreateClearedSlots();

	/// <summary>Gets or sets the most recently added secondary marker entity ID (<c>0x00A903B4</c>).</summary>
	[OriginalGlobal(0x00A903B4)]
	public static uint LastSecondaryEntityId { get; set; }

	/// <summary>Gets or sets the active secondary marker count (<c>0x00A903B8</c>).</summary>
	[OriginalGlobal(0x00A903B8)]
	public static int SecondaryCount { get; set; }

	/// <summary>
	/// Resets both marker lists and last-entity tracking globals to cleared defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		ResetPrimaryMarkers();
		ResetSecondaryMarkers();
		LastPrimaryEntityId = 0;
		LastSecondaryEntityId = 0;
	}

	/// <summary>
	/// Returns the targeting rule entry at <paramref name="targetType"/> (<c>0x0067E000</c>).
	/// </summary>
	/// <param name="targetType">Zero-based rule table index.</param>
	/// <returns>The matching <see cref="TargetMarkerRule"/>.</returns>
	[Original(0x0067E000)]
	public static TargetMarkerRule GetRule(int targetType) => Rules[targetType];

	/// <summary>
	/// Clears <see cref="PrimaryMarkers"/> and resets <see cref="PrimaryCount"/> to zero (<c>0x0067D134</c>).
	/// </summary>
	/// <returns>Sentinel empty ID (<c>0xFFFF</c>).</returns>
	[Original(0x0067D134)]
	public static uint ResetPrimaryMarkers()
	{
		PrimaryCount = 0;
		return ResetSlots(PrimaryMarkers);
	}

	/// <summary>
	/// Clears <see cref="SecondaryMarkers"/> and resets <see cref="SecondaryCount"/> to zero (<c>0x0067CE7C</c>).
	/// </summary>
	/// <returns>Sentinel empty ID (<c>0xFFFF</c>).</returns>
	[Original(0x0067CE7C)]
	public static uint ResetSecondaryMarkers()
	{
		SecondaryCount = 0;
		return ResetSlots(SecondaryMarkers);
	}

	/// <summary>
	/// Registers a marker entry into <see cref="SecondaryMarkers"/> (<c>0x0067D3EC</c>).
	/// </summary>
	/// <param name="entityId">Entity identifier.</param>
	/// <param name="targetType">Rule index into <see cref="Rules"/>.</param>
	/// <param name="allowDuplicate">Whether duplicate <paramref name="entityId"/> entries are permitted.</param>
	/// <returns><see langword="true"/> if added; otherwise <see langword="false"/>.</returns>
	[Original(0x0067D3EC)]
	public static bool AddSecondaryMarker(uint entityId, int targetType, bool allowDuplicate)
	{
		int count = SecondaryCount;
		bool added = TryAddMarker(SecondaryMarkers, ref count, entityId, targetType, allowDuplicate, out uint lastId);
		if (added)
		{
			SecondaryCount = count;
			LastSecondaryEntityId = lastId;
		}
		return added;
	}

	/// <summary>
	/// Registers a marker entry into <see cref="SecondaryMarkers"/> with an auxiliary unused parameter (<c>0x0067D488</c>).
	/// </summary>
	/// <param name="entityId">Entity identifier.</param>
	/// <param name="targetType">Rule index into <see cref="Rules"/>.</param>
	/// <param name="unusedParam">Unused caller tag preserved from the original signature.</param>
	/// <param name="allowDuplicate">Whether duplicate <paramref name="entityId"/> entries are permitted.</param>
	/// <returns><see langword="true"/> if added; otherwise <see langword="false"/>.</returns>
	[Original(0x0067D488)]
	public static bool AddSecondaryMarker(uint entityId, int targetType, int unusedParam, bool allowDuplicate)
	{
		_ = unusedParam;
		return AddSecondaryMarker(entityId, targetType, allowDuplicate);
	}

	/// <summary>
	/// Registers a marker entry into <see cref="PrimaryMarkers"/> (<c>0x0067D524</c>).
	/// </summary>
	/// <param name="entityId">Entity identifier.</param>
	/// <param name="targetType">Rule index into <see cref="Rules"/>.</param>
	/// <param name="allowDuplicate">Whether duplicate <paramref name="entityId"/> entries are permitted.</param>
	/// <returns><see langword="true"/> if added; otherwise <see langword="false"/>.</returns>
	[Original(0x0067D524)]
	public static bool AddPrimaryMarker(uint entityId, int targetType, bool allowDuplicate)
	{
		int count = PrimaryCount;
		bool added = TryAddMarker(PrimaryMarkers, ref count, entityId, targetType, allowDuplicate, out uint lastId);
		if (added)
		{
			PrimaryCount = count;
			LastPrimaryEntityId = lastId;
		}
		return added;
	}

	private static TargetMarkerSlot[] CreateClearedSlots()
	{
		TargetMarkerSlot[] slots = new TargetMarkerSlot[Capacity];
		ResetSlots(slots);
		return slots;
	}

	private static uint ResetSlots(TargetMarkerSlot[] slots)
	{
		for (int i = 0; i < slots.Length; i++)
		{
			slots[i] = new TargetMarkerSlot
			{
				EntityId = EmptyEntityId,
				Range = 0.0f,
				TargetType = -1,
			};
		}
		return EmptyEntityId;
	}

	private static bool TryAddMarker(
		TargetMarkerSlot[] slots,
		ref int count,
		uint entityId,
		int targetType,
		bool allowDuplicate,
		out uint lastAddedId)
	{
		lastAddedId = 0;
		if (count >= Capacity)
			return false;

		TargetMarkerRule rule = GetRule(targetType);
		if (!allowDuplicate)
		{
			for (int i = 0; i < count; i++)
			{
				if (slots[i].EntityId == entityId)
					return false;
			}
		}

		slots[count] = new TargetMarkerSlot
		{
			EntityId = entityId,
			Range = rule.Range,
			TargetType = targetType,
		};
		count++;
		lastAddedId = entityId;
		return true;
	}
}
