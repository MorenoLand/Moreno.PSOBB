using PsoBB.Game.Tasks;

namespace PsoBB.Player;

/// <summary>
/// Represents an item payload node managed inside a player's inventory task tree (<c>0x005C425C</c>, <c>0x006A60DC</c>).
/// </summary>
public sealed class InventoryItemData : GameTask
{
	/// <summary>Creates a detached item payload node.</summary>
	public InventoryItemData(string? name = null) : base(name) { }

	/// <summary>Gets or sets the unique server/client item identifier (<c>+0xD8</c>).</summary>
	public uint ItemId { get; set; }

	/// <summary>Gets or sets item state flags (<c>+0xDC</c>, bits <c>0x100</c> and <c>0x400</c>).</summary>
	public uint ItemFlags { get; set; }

	/// <summary>Gets or sets the optional packed word written when bit <c>0x100</c> is set (<c>+0xE8</c>).</summary>
	public ushort WordE8 { get; set; }

	/// <summary>Gets or sets the optional bonus nibble stored when bit <c>0x400</c> is set (<c>+0xF0</c>).</summary>
	public sbyte BonusNibble { get; set; }

	/// <summary>Gets or sets the primary item category byte (<c>+0xF2</c>).</summary>
	public byte Category { get; set; }

	/// <summary>Gets or sets the item sub-type byte (<c>+0xF3</c>).</summary>
	public byte SubType { get; set; }

	/// <summary>Gets or sets the item sub-argument / stack-variant byte (<c>+0xF4</c>).</summary>
	public byte SubArg { get; set; }

	/// <summary>Gets or sets an optional extension callback matching virtual slot <c>+0x40</c> in <c>0x005C425C</c>.</summary>
	public Action<InventoryItemData, byte[]>? ExtendDescriptor { get; set; }

	/// <summary>Gets or sets the weapon/equipment attribute flags (<c>+0x1DC</c>, tested against <c>0x400020</c> by <c>0x005CE89C</c>).</summary>
	public uint EquipmentFlags { get; set; }

	/// <summary>Gets or sets the weapon sound category index (<c>+0x1F6</c>) returned by <c>0x005E952C</c>.</summary>
	public byte WeaponSoundCategory { get; set; }

	/// <summary>Gets or sets an optional callback returning virtual flag <c>+0x84</c> (<c>+132</c>) inspected by <c>0x005E4BA8</c>.</summary>
	public Func<InventoryItemData, int>? GetSpecialRangeFlag { get; set; }

	/// <summary>Gets or sets an optional callback returning fallback pattern byte <c>+0xA4</c> (<c>+164</c>) when <see cref="SubType"/> &gt;= <c>0xED</c>.</summary>
	public Func<int, byte>? GetFallbackTargetingPattern { get; set; }

	/// <summary>
	/// Returns whether weapon/equipment suppression bits (<c>0x400020</c>) or a non-zero sound category are set (<c>0x005E9534</c>).
	/// </summary>
	[Original(0x005E9534)]
	public bool HasAttackSuppressionFlags() => (EquipmentFlags & 0x400020u) != 0 || WeaponSoundCategory != 0;
}

/// <summary>
/// Represents an inventory tree wrapper task holding an <see cref="InventoryItemData"/> (<c>off_9CBA2C</c>, <c>+0x1C</c>).
/// </summary>
public sealed class InventoryItemNode : GameTask
{
	/// <summary>Original secondary type tag (<c>*off_9CBA2C = 0x00A943BC</c>).</summary>
	public const uint ItemNodeTypeTag = 0x00A943BCu;

	/// <summary>Creates an inventory wrapper node.</summary>
	public InventoryItemNode(string? name = null) : base(name) { }

	/// <summary>Gets or sets the secondary type tag stored at <c>+0x04</c>.</summary>
	public uint TypeTag { get; set; } = ItemNodeTypeTag;

	/// <summary>Gets or sets the payload task stored at <c>+0x1C</c>.</summary>
	public InventoryItemData? Payload { get; set; }
}

/// <summary>
/// Holds the root task tree searched by <see cref="InventoryLookup"/> (<c>+0x1C4</c> on the inventory controller).
/// </summary>
public sealed class InventoryContainer
{
	/// <summary>Gets or sets the root task node whose <see cref="GameTask.FirstChild"/> chain holds inventory entries.</summary>
	public GameTask TaskRoot { get; set; } = new("InventoryRoot");
}

/// <summary>
/// Represents one 292-byte entry inside <see cref="EquipmentSlotTable"/> (<c>0x007A401C</c>).
/// </summary>
public sealed class EquipmentSlotEntry
{
	/// <summary>Gets or sets the primary item category byte (<c>+0x00</c>).</summary>
	public byte Category { get; set; }

	/// <summary>Gets or sets the item sub-type byte (<c>+0x01</c>).</summary>
	public byte SubType { get; set; }

	/// <summary>Gets or sets the slot status flags word (<c>+0x02</c>, bit <c>0x01</c> hides the entry).</summary>
	public ushort SlotFlags { get; set; }

	/// <summary>Gets or sets the associated item identifier word at <c>+0xA0</c>.</summary>
	public ushort ItemReferenceWord { get; set; } = ushort.MaxValue;
}

/// <summary>
/// Holds the 14 equipment slots searched by <see cref="InventoryLookup.FindEquipmentSlotEntry"/> (<c>0x007A401C</c>).
/// </summary>
public sealed class EquipmentSlotTable
{
	/// <summary>Maximum number of equipment slots checked per scan.</summary>
	public const int SlotCount = 14;

	/// <summary>Gets the 14 fixed equipment slot entries.</summary>
	public EquipmentSlotEntry[] Entries { get; } = CreateDefaultSlots();

	private static EquipmentSlotEntry[] CreateDefaultSlots()
	{
		EquipmentSlotEntry[] slots = new EquipmentSlotEntry[SlotCount];
		for (int i = 0; i < SlotCount; i++)
			slots[i] = new EquipmentSlotEntry();
		return slots;
	}
}

/// <summary>
/// Holds a player's remaining deployable map-trap count checked by <see cref="InventoryLookup.IsTrapAllowanceExhausted"/> (<c>0x0071B5B0</c>).
/// </summary>
public sealed class MapTrapSlotState
{
	/// <summary>Gets or sets the active trap count at <c>+0x20</c>; values <c>&lt;= 0</c> permit placement.</summary>
	public short ActiveTrapCount { get; set; }
}

/// <summary>
/// Global map-trap tracker array backing <see cref="InventoryLookup.CanPlayerUseMapTrap"/> (<c>0x00A98478</c>).
/// </summary>
public sealed class MapTrapRegistry
{
	/// <summary>Number of player slots in the tracker array.</summary>
	public const int PlayerCount = 12;

	/// <summary>Gets the per-player trap state slots (<c>+0x54 + 4*playerId</c>).</summary>
	public MapTrapSlotState?[] Players { get; } = new MapTrapSlotState?[PlayerCount];
}

/// <summary>
/// Searches inventory trees, builds and compares 20-byte item descriptors, and validates equipment/trap slots.
/// </summary>
public static class InventoryLookup
{
	/// <summary>Size of a serialized item descriptor buffer in bytes.</summary>
	public const int DescriptorSize = 20;

	/// <summary>Gets or sets the active filter descriptor cached by <c>0x006A4E50</c> at <c>0x00A94378</c>.</summary>
	[OriginalGlobal(0x00A94378)]
	public static byte[]? ActiveFilterDescriptor { get; set; }

	/// <summary>Gets or sets the target item ID cached by <c>0x006A6A60</c> at <c>0x00A94370</c>.</summary>
	[OriginalGlobal(0x00A94370)]
	public static uint ActiveSearchItemId { get; set; }

	/// <summary>Gets or sets the counter of mismatched item nodes visited by <c>0x006A6A60</c> at <c>0x00A94374</c>.</summary>
	[OriginalGlobal(0x00A94374)]
	public static int VisitedItemNodeCount { get; set; }

	/// <summary>Gets or sets the active map-trap registry at <c>0x00A98478</c>.</summary>
	[OriginalGlobal(0x00A98478)]
	public static MapTrapRegistry? ActiveMapTrapRegistry { get; set; }

	/// <summary>
	/// Resets lookup globals to their default state.
	/// </summary>
	public static void ResetGlobals()
	{
		ActiveFilterDescriptor = null;
		ActiveSearchItemId = 0;
		VisitedItemNodeCount = 0;
		ActiveMapTrapRegistry = null;
	}

	/// <summary>
	/// Returns whether an item category/sub-type pair supports special descriptor flags (<c>0x005C502C</c>).
	/// </summary>
	/// <param name="category">Primary item category.</param>
	/// <param name="subType">Secondary item sub-type.</param>
	/// <returns><see langword="true"/> when supported.</returns>
	[Original(0x005C502C)]
	public static bool IsSupportedSpecialCategory(int category, int subType)
	{
		if (category == 4)
			return true;
		if (category != 3)
			return false;
		return subType >= 9 ? subType == 16 : subType != 2;
	}

	/// <summary>
	/// The 0x005C9B04 entry: loads <paramref name="item"/> and runs <see cref="WriteBaseItem"/> into
	/// <paramref name="destination"/>.
	/// </summary>
	[Original(0x005C9B04)]
	public static void BaseItem(Span<byte> destination, ReadOnlySpan<byte> item) => WriteBaseItem(destination, item);

	/// <summary>
	/// 0x005C9B08: writes the base form of <paramref name="item"/> into <paramref name="destination"/>: a cleared item
	/// (<c>0x005D6A3C</c>) with the category and the word at +0xC copied, and the sub-type 1 for category 0, the item's own
	/// for category 1, 2 for category 3 and zero otherwise.
	/// </summary>
	[Original(0x005C9B08)]
	public static void WriteBaseItem(Span<byte> destination, ReadOnlySpan<byte> item)
	{
		Span<byte> result = stackalloc byte[DescriptorSize];
		PsoBB.Save.CharacterSaveFixup.ClearItem(result);
		item.Slice(0xC, 4).CopyTo(result[0xC..]);
		result[0] = item[0];
		result[1] = item[0] switch
		{
			0 => 1,
			1 => item[1],
			3 => 2,
			_ => result[1],
		};
		result.CopyTo(destination);
	}

	/// <summary>
	/// Checks whether the 20-byte descriptor's leading category/sub-type pair permits special flags (<c>0x005D24B0</c>).
	/// </summary>
	/// <param name="descriptor">The 20-byte descriptor buffer.</param>
	/// <returns><see langword="true"/> when supported.</returns>
	[Original(0x005D24B0)]
	public static bool CanApplyDescriptorFlags(ReadOnlySpan<byte> descriptor) =>
		IsSupportedSpecialCategory(descriptor[0], descriptor[1]);

	/// <summary>
	/// Stores an optional encoded word and high-bit marker at offsets <c>10..11</c> (<c>0x005D689C</c>).
	/// </summary>
	/// <param name="descriptor">The 20-byte descriptor buffer.</param>
	/// <param name="value">The 16-bit value to pack.</param>
	[Original(0x005D689C)]
	public static void WriteEncodedWord(Span<byte> descriptor, ushort value)
	{
		descriptor[11] = (byte)value;
		descriptor[10] = (byte)((value >> 8) | 0x80);
	}

	/// <summary>
	/// Sets the <c>0x40</c> special-marker bit in the appropriate descriptor byte when allowed (<c>0x005D2A5C</c>).
	/// </summary>
	/// <param name="descriptor">The 20-byte descriptor buffer.</param>
	[Original(0x005D2A5C)]
	public static void ApplySpecialDescriptorFlags(Span<byte> descriptor)
	{
		switch (descriptor[0])
		{
			case 0:
			case 1:
				descriptor[4] |= 0x40;
				break;
			case 2:
				descriptor[18] |= 0x40;
				break;
			case 3:
				if (!CanApplyDescriptorFlags(descriptor))
					descriptor[3] |= 0x40;
				break;
		}
	}

	/// <summary>
	/// Merges the low 4 bits of <paramref name="nibble"/> into the category-specific descriptor slot (<c>0x005D68E0</c>).
	/// </summary>
	/// <param name="descriptor">The 20-byte descriptor buffer.</param>
	/// <param name="nibble">Signed byte whose low nibble is merged.</param>
	[Original(0x005D68E0)]
	public static void ApplyBonusDescriptorNibble(Span<byte> descriptor, sbyte nibble)
	{
		byte low = (byte)(nibble & 0x0F);
		switch (descriptor[0])
		{
			case 0:
				descriptor[5] |= low;
				break;
			case 1:
				descriptor[4] |= low;
				break;
			case 3:
				descriptor[3] |= low;
				break;
		}
	}

	/// <summary>
	/// Serializes <paramref name="item"/> into a 20-byte <paramref name="descriptor"/> key (<c>0x005C425C</c>).
	/// </summary>
	/// <param name="item">The item payload to serialize.</param>
	/// <param name="descriptor">Destination 20-byte descriptor buffer.</param>
	/// <returns><see langword="true"/> when serialization completed; <see langword="false"/> if <paramref name="descriptor"/> is invalid.</returns>
	[Original(0x005C425C)]
	public static bool BuildItemDescriptor(InventoryItemData item, byte[]? descriptor)
	{
		ArgumentNullException.ThrowIfNull(item);
		if (descriptor is null || descriptor.Length < DescriptorSize)
			return false;

		Array.Clear(descriptor, 0, DescriptorSize);
		descriptor[0] = item.Category;
		descriptor[1] = item.SubType;
		descriptor[2] = item.SubArg;
		System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(descriptor.AsSpan(12), item.ItemId);

		item.ExtendDescriptor?.Invoke(item, descriptor);

		if ((item.ItemFlags & 0x100u) != 0)
			WriteEncodedWord(descriptor, item.WordE8);
		if ((item.ItemFlags & 0x400u) != 0)
		{
			ApplySpecialDescriptorFlags(descriptor);
			ApplyBonusDescriptorNibble(descriptor, item.BonusNibble);
		}

		return true;
	}

	/// <summary>
	/// Compares two 20-byte item descriptors according to each item category's identity fields (<c>0x005CA70C</c>).
	/// </summary>
	/// <param name="candidate">The first item descriptor.</param>
	/// <param name="filter">The target filter descriptor.</param>
	/// <returns><see langword="true"/> if both descriptors identify the same item kind.</returns>
	[Original(0x005CA70C)]
	public static bool MatchItemDescriptor(ReadOnlySpan<byte> candidate, ReadOnlySpan<byte> filter)
	{
		if (candidate.Length < DescriptorSize || filter.Length < DescriptorSize)
			return false;

		byte catA = candidate[0];
		byte catB = filter[0];
		if (catA != catB)
			return false;

		byte subA = candidate[1];
		byte subB = filter[1];
		if (subA != subB)
			return false;

		return catA switch
		{
			0 => candidate[4] == filter[4] && candidate[2] == filter[2],
			1 => candidate[2] == filter[2],
			2 => true,
			3 => subA == 2
				? candidate[4] == filter[4] && candidate[2] == filter[2]
				: candidate[2] == filter[2],
			4 => true,
			_ => false,
		};
	}

	/// <summary>
	/// Returns the payload <see cref="InventoryItemData"/> attached to <paramref name="node"/> if still unqueued for destruction (<c>0x006A60DC</c>).
	/// </summary>
	/// <param name="node">The inventory tree node.</param>
	/// <returns>The active payload, or <see langword="null"/> when missing or queued for destruction.</returns>
	[Original(0x006A60DC)]
	public static InventoryItemData? ResolveInventoryItemData(InventoryItemNode? node)
	{
		if (node?.Payload is null)
			return null;
		return node.Payload.AllParentsUnqueuedForDestruction() ? node.Payload : null;
	}

	/// <summary>
	/// Searches <paramref name="container"/> recursively for an item node matching <paramref name="filter"/> (<c>0x006A4E50</c>).
	/// </summary>
	/// <param name="container">The player inventory container.</param>
	/// <param name="filter">The 20-byte filter descriptor.</param>
	/// <returns>The first matching node, or <see langword="null"/>.</returns>
	[Original(0x006A4E50)]
	public static InventoryItemNode? FindInventoryNodeByFilter(InventoryContainer? container, byte[]? filter)
	{
		ActiveFilterDescriptor = filter;
		if (container?.TaskRoot is null)
			return null;

		return FindInventoryNodeByFilterChildren(container.TaskRoot);
	}

	/// <summary>
	/// Recursively searches a parent task's children for an item node matching <see cref="ActiveFilterDescriptor"/> (<c>0x006A4EF8</c>).
	/// </summary>
	/// <param name="parent">The parent node whose child chain is traversed.</param>
	/// <returns>The first matching node, or <see langword="null"/>.</returns>
	[Original(0x006A4EF8)]
	public static InventoryItemNode? FindInventoryNodeByFilterChildren(GameTask parent)
	{
		ArgumentNullException.ThrowIfNull(parent);
		byte[] scratch = new byte[DescriptorSize];
		return SearchSubtree(parent.FirstChild, itemNode =>
		{
			if (!BuildItemDescriptor(itemNode.Payload!, scratch))
				return false;
			return ActiveFilterDescriptor is not null && MatchItemDescriptor(scratch, ActiveFilterDescriptor);
		});
	}

	/// <summary>
	/// Searches <paramref name="container"/> recursively for an item node owning <paramref name="itemId"/> (<c>0x006A6A60</c>).
	/// </summary>
	/// <param name="container">The player inventory container.</param>
	/// <param name="itemId">The item identifier to match.</param>
	/// <returns>The matching node, or <see langword="null"/>.</returns>
	[Original(0x006A6A60)]
	public static InventoryItemNode? FindInventoryNodeById(InventoryContainer? container, uint itemId)
	{
		ActiveSearchItemId = itemId;
		VisitedItemNodeCount = 0;
		if (container?.TaskRoot is null)
			return null;

		return FindInventoryNodeByIdChildren(container.TaskRoot);
	}

	/// <summary>
	/// Recursively searches a parent task's children for an item node matching <see cref="ActiveSearchItemId"/> (<c>0x006A3D5C</c>).
	/// </summary>
	/// <param name="parent">The parent node whose child chain is traversed.</param>
	/// <returns>The matching node, or <see langword="null"/>.</returns>
	[Original(0x006A3D5C)]
	public static InventoryItemNode? FindInventoryNodeByIdChildren(GameTask parent)
	{
		ArgumentNullException.ThrowIfNull(parent);
		return SearchSubtree(parent.FirstChild, itemNode =>
		{
			if (itemNode.Payload!.ItemId == ActiveSearchItemId)
				return true;
			VisitedItemNodeCount++;
			return false;
		});
	}

	/// <summary>
	/// Finds the first visible equipment slot matching <paramref name="category"/> and <paramref name="subType"/> (<c>0x007A401C</c>).
	/// </summary>
	/// <param name="table">The equipment slot table.</param>
	/// <param name="category">Item category byte.</param>
	/// <param name="subType">Item sub-type byte.</param>
	/// <returns>The matching entry, or <see langword="null"/>.</returns>
	[Original(0x007A401C)]
	public static EquipmentSlotEntry? FindEquipmentSlotEntry(EquipmentSlotTable? table, short category, short subType)
	{
		if (table is null)
			return null;

		byte catByte = unchecked((byte)category);
		byte subByte = unchecked((byte)subType);
		for (int i = 0; i < EquipmentSlotTable.SlotCount; i++)
		{
			EquipmentSlotEntry entry = table.Entries[i];
			if (entry.Category == catByte && entry.SubType == subByte && (entry.SlotFlags & 1) == 0)
				return entry;
		}

		return null;
	}

	/// <summary>
	/// Returns whether a player's active trap slot permits placing another trap (<c>0x0071B5B0</c>).
	/// </summary>
	/// <param name="slotState">The player's trap tracker slot.</param>
	/// <returns><see langword="true"/> when <see cref="MapTrapSlotState.ActiveTrapCount"/> is <c>&lt;= 0</c>.</returns>
	[Original(0x0071B5B0)]
	public static bool IsTrapAllowanceExhausted(MapTrapSlotState slotState)
	{
		ArgumentNullException.ThrowIfNull(slotState);
		return slotState.ActiveTrapCount <= 0;
	}

	/// <summary>
	/// Checks whether player <paramref name="playerId"/> has a valid tracker slot permitting map-trap use (<c>0x00719200</c>).
	/// </summary>
	/// <param name="playerId">Player index (<c>0..11</c>).</param>
	/// <returns><see langword="true"/> when the player's slot exists and has zero active count.</returns>
	[Original(0x00719200)]
	public static bool CanPlayerUseMapTrap(int playerId)
	{
		MapTrapSlotState? slot = ActiveMapTrapRegistry is not null && (uint)playerId < MapTrapRegistry.PlayerCount
			? ActiveMapTrapRegistry.Players[playerId]
			: null;
		return slot is not null && IsTrapAllowanceExhausted(slot);
	}

	private static InventoryItemNode? SearchSubtree(GameTask? firstChild, Func<InventoryItemNode, bool> predicate)
	{
		for (GameTask? current = firstChild; current is not null; current = current.NextSibling)
		{
			if (current is InventoryItemNode itemNode
				&& itemNode.TypeTag == InventoryItemNode.ItemNodeTypeTag
				&& itemNode.AllParentsUnqueuedForDestruction()
				&& itemNode.Payload is not null
				&& itemNode.Payload.AllParentsUnqueuedForDestruction()
				&& predicate(itemNode))
			{
				return itemNode;
			}

			InventoryItemNode? childMatch = SearchSubtree(current.FirstChild, predicate);
			if (childMatch is not null)
				return childMatch;
		}

		return null;
	}
}
