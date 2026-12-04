using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Player;

/// <summary>The native callees of the player equipment-slot synchronisation routines (<c>0x0068DD44..0x0068EA40</c>).</summary>
public interface IEquipSlotSyncHost
{
	/// <summary>0x0069792C: returns entry <paramref name="index"/> of the 13-entry slot table, or zero out of range (thiscall, one argument, ret 4).</summary>
	/// <param name="slotTable">The slot table (player +0xDF8).</param>
	/// <param name="index">The slot index.</param>
	/// <returns>The slot object or zero.</returns>
	uint GetSlotObject(uint slotTable, int index);

	/// <summary>0x005C4214: queries a slot object against its owner and a flag (thiscall, two arguments, ret 8).</summary>
	/// <param name="slotObject">The slot object.</param>
	/// <param name="player">The owning player.</param>
	/// <param name="flag">The flag (zero at every call site here).</param>
	/// <returns>The original's <c>eax</c>; nonzero stops the release notice.</returns>
	uint QuerySlotObjectState(uint slotObject, uint player, int flag);

	/// <summary>0x008003E0: broadcasts and locally dispatches a subcommand record (fastcall, record in ecx).</summary>
	/// <param name="record">The 12-byte record.</param>
	/// <returns>The original's <c>eax</c>, which the broadcasters pass on as their own.</returns>
	uint DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: returns whether a 12-byte subcommand record may be applied (fastcall, record in ecx).</summary>
	/// <param name="record">The record.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CanApplyRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A996C: validates a 12-byte equip record (fastcall, record in ecx).</summary>
	/// <param name="record">The record.</param>
	/// <returns>The original's <c>eax</c>; zero rejects the record.</returns>
	uint ValidateEquipRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5AC: returns the player of a client id, or zero (register argument in eax).</summary>
	/// <param name="clientId">The zero-extended client id word.</param>
	/// <returns>The player or zero.</returns>
	uint GetPlayerByClientId(uint clientId);

	/// <summary>0x006A6A60: finds the inventory node holding an item id (thiscall, one argument, ret 4).</summary>
	/// <param name="inventory">The inventory (player +0xDF4).</param>
	/// <param name="itemId">The item id.</param>
	/// <returns>The node or zero.</returns>
	uint FindInventoryNode(uint inventory, uint itemId);

	/// <summary>0x006A60DC: returns the item data of a live inventory node, or zero (thiscall).</summary>
	/// <param name="node">The node.</param>
	/// <returns>The item data or zero.</returns>
	uint GetInventoryItemData(uint node);

	/// <summary>0x005C507C: applies the second item to the first (thiscall, one argument, ret 4).</summary>
	/// <param name="first">The first item data.</param>
	/// <param name="second">The second item data.</param>
	void CombineItems(uint first, uint second);

	/// <summary>0x00687C48: returns whether the battle settings are active (no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsBattleSettingsActive();

	/// <summary>0x006A8ECC: reads the rule mode byte of the battle settings (thiscall).</summary>
	/// <param name="settings">The battle settings (<c>0x00A94290</c>).</param>
	/// <returns>The original's <c>eax</c>; only <c>al</c> is used.</returns>
	uint GetBattleRuleMode(uint settings);

	/// <summary>0x006A8EDC: reads the rule submode byte of the battle settings (thiscall).</summary>
	/// <param name="settings">The battle settings (<c>0x00A94290</c>).</param>
	/// <returns>The original's <c>eax</c>; only <c>al</c> is used.</returns>
	uint GetBattleRuleSubmode(uint settings);

	/// <summary>0x00691210: applies an equipped item to a player (registers: eax player, ecx equip value, edx item data).</summary>
	/// <param name="player">The player.</param>
	/// <param name="equipValue">The record's third dword.</param>
	/// <param name="itemData">The item data.</param>
	void ApplySlotEquip(uint player, uint equipValue, uint itemData);

	/// <summary>0x005D330C: fills the item, unit and stat blocks of a record (thiscall on the record, five arguments, ret 0x14).</summary>
	/// <param name="record">The record.</param>
	/// <param name="player">The player.</param>
	/// <param name="itemBlock">The 0x30-byte item block.</param>
	/// <param name="unitBlock">The 0x20-byte unit block.</param>
	/// <param name="statBlock">The 0x24-byte stat block.</param>
	/// <param name="flag">The flag (zero here).</param>
	void BuildRecordStatBlocks(uint record, uint player, Span<byte> itemBlock, Span<byte> unitBlock, Span<byte> statBlock, int flag);

	/// <summary>0x006AC458: returns the class stat record of a player (cdecl, one argument).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The class stat record.</returns>
	uint GetClassStatRecord(uint player);

	/// <summary>0x007A8F0C: clamps a value into [min, max] (cdecl, three arguments).</summary>
	/// <param name="value">The value.</param>
	/// <param name="min">The lower bound.</param>
	/// <param name="max">The upper bound.</param>
	/// <returns>The clamped value.</returns>
	int Clamp(int value, int min, int max);

	/// <summary>0x0069807C: writes the 22-byte effective stats at <paramref name="output"/> from the three blocks (cdecl, five arguments).</summary>
	/// <param name="output">The output buffer.</param>
	/// <param name="player">The player (unused by the callee).</param>
	/// <param name="statBlock">The 0x24-byte stat block.</param>
	/// <param name="itemBlock">The 0x30-byte item block.</param>
	/// <param name="unitBlock">The 0x20-byte unit block.</param>
	void CombineEffectiveStats(uint output, uint player, ReadOnlySpan<byte> statBlock, ReadOnlySpan<byte> itemBlock, ReadOnlySpan<byte> unitBlock);

	/// <summary>Calls slot-object virtual +0x5C with the three blocks (thiscall, three arguments, callee pops them).</summary>
	/// <param name="slotObject">The slot object.</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="itemBlock">The 0x30-byte item block.</param>
	/// <param name="unitBlock">The 0x20-byte unit block.</param>
	/// <param name="statBlock">The 0x24-byte stat block.</param>
	void ApplySlotStats(uint slotObject, uint function, Span<byte> itemBlock, Span<byte> unitBlock, Span<byte> statBlock);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00691468: returns the player's state code derived from word +0x32E (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetPlayerStateCode(uint player);

	/// <summary>0x007AA4C8: stores a state value on the entity (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player.</param>
	/// <param name="value">The value.</param>
	void SetEntityStateValue(uint player, uint value);

	/// <summary>0x008173B4: returns nonzero when no task in the parent chain is marked for release (fastcall).</summary>
	/// <param name="slotObject">The slot object.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsTaskChainLive(uint slotObject);

	/// <summary>0x005C42F4: refreshes a slot object from its owner (thiscall).</summary>
	/// <param name="slotObject">The slot object.</param>
	void RefreshSlotObject(uint slotObject);

	/// <summary>0x00770B58: sets word +0x334 and propagates it (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player.</param>
	/// <param name="value">The sign-extended word.</param>
	void SetPrimaryStatWord(uint player, int value);

	/// <summary>0x00775270: clamps word +0x334 to [0, word +0x2BC] (thiscall).</summary>
	/// <param name="player">The player.</param>
	void ClampPrimaryStatWord(uint player);

	/// <summary>0x007776F8: clamps word +0x336 to [0, word +0x2BE] (thiscall).</summary>
	/// <param name="player">The player.</param>
	void ClampSecondaryStatWord(uint player);
}

/// <summary>
/// The player character's equipment-slot synchronisation routines: equip/unequip subcommand broadcasts (0x25/0x26), the battle-rule
/// equip gate, received equip and item-pair records, the effective stat builders and the slot-object release sweep.
/// </summary>
public static class EquipSlotSync
{
	/// <summary>The battle settings object read by 0x6A8ECC/0x6A8EDC.</summary>
	public const uint BattleSettings = 0x00A94290;

	/// <summary>Player id word.</summary>
	public const uint ClientIdField = 0x1C;

	/// <summary>Player stat-block pointer (0x24 bytes).</summary>
	public const uint StatSourceField = 0x2B4;

	/// <summary>Player item-block pointer (0x30 bytes).</summary>
	public const uint ItemSourceField = 0x31C;

	/// <summary>Player unit-block pointer (0x20 bytes).</summary>
	public const uint UnitSourceField = 0x320;

	/// <summary>Player first stat scalar.</summary>
	public const uint FirstScaleField = 0x278;

	/// <summary>Player second stat scalar.</summary>
	public const uint SecondScaleField = 0x284;

	/// <summary>Player state flags; bit 1 requests the entity state refresh.</summary>
	public const uint StateFlagsField = 0x328;

	/// <summary>Player status word; 2 suppresses broadcasts.</summary>
	public const uint StatusField = 0x32C;

	/// <summary>Player primary stat word.</summary>
	public const uint PrimaryStatField = 0x334;

	/// <summary>Player secondary stat word.</summary>
	public const uint SecondaryStatField = 0x336;

	/// <summary>Player inventory pointer.</summary>
	public const uint InventoryField = 0xDF4;

	/// <summary>Player 13-entry slot-object table.</summary>
	public const uint SlotTableField = 0xDF8;

	/// <summary>Item data / slot object flags dword.</summary>
	public const uint ItemFlagsField = 0xDC;

	/// <summary>Slot object id dword.</summary>
	public const uint SlotItemIdField = 0xD8;

	/// <summary>Slot object kind byte.</summary>
	public const uint SlotKindField = 0xF2;

	/// <summary>Slot object linked-slots byte.</summary>
	public const uint SlotLinkField = 0xF3;

	/// <summary>
	/// Sends an unequip subcommand (0x26) for the slot-6 object unless 0x5C4214 reports it busy or the player's status is 2 (<c>0x0068DD44</c>).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: zero without a slot, the 0x5C4214 result when it stops, zero on status 2, else the dispatch result.</returns>
	[Original(0x0068DD44)]
	public static uint NotifySlot6Released(uint instance, INativeMemory memory, IEquipSlotSyncHost host)
	{
		uint slot = host.GetSlotObject(instance + SlotTableField, 6);
		if (slot == 0)
			return 0;
		uint state = host.QuerySlotObjectState(slot, instance, 0);
		if (state != 0)
			return state;
		if (instance != 0 && (short)memory.ReadUInt16(instance + StatusField) == 2)
			return 0;
		Span<byte> record = stackalloc byte[12];
		BuildRecord(record, 0x26, memory.ReadUInt16(instance + ClientIdField), memory.ReadUInt32(slot + SlotItemIdField), 0);
		return host.DispatchSubcommand(record);
	}

	/// <summary>
	/// Applies a received item-pair record: resolves the target player and both item ids and combines the second item into the first (<c>0x0068DDB4</c>, cdecl).
	/// </summary>
	/// <param name="record">The 12-byte record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068DDB4)]
	public static void ApplyItemPairRecord(uint record, INativeMemory memory, IEquipSlotSyncHost host)
	{
		Span<byte> local = stackalloc byte[12];
		CopyRecord(record, local, memory);
		if (host.CanApplyRecord(local) == 0)
			return;
		uint target = host.GetPlayerByClientId(BinaryPrimitives.ReadUInt16LittleEndian(local[2..]));
		if (target == 0)
			return;
		uint node = host.FindInventoryNode(memory.ReadUInt32(target + InventoryField), BinaryPrimitives.ReadUInt32LittleEndian(local[4..]));
		if (node == 0)
			return;
		uint first = host.GetInventoryItemData(node);
		if (first == 0)
			return;
		node = host.FindInventoryNode(memory.ReadUInt32(target + InventoryField), BinaryPrimitives.ReadUInt32LittleEndian(local[8..]));
		if (node == 0)
			return;
		uint second = host.GetInventoryItemData(node);
		if (second == 0)
			return;
		host.CombineItems(first, second);
	}

	/// <summary>
	/// Broadcasts an equip subcommand (0x25) when the battle-rule gate allows the item and the status is not 2, then runs the slot-6 notice (<c>0x0068DE54</c>).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="itemId">The item id.</param>
	/// <param name="equipValue">The record's third dword.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: zero when the gate refuses, 2 on status 2, else the result of <see cref="NotifySlot6Released"/>.</returns>
	[Original(0x0068DE54)]
	public static uint BroadcastItemEquip(uint instance, uint itemId, uint equipValue, INativeMemory memory, IEquipSlotSyncHost host)
	{
		if (!CanEquipUnderBattleRules(instance, itemId, memory, host))
			return 0;
		if (instance != 0 && (short)memory.ReadUInt16(instance + StatusField) == 2)
			return 2;
		Span<byte> record = stackalloc byte[12];
		BuildRecord(record, 0x25, memory.ReadUInt16(instance + ClientIdField), itemId, equipValue);
		host.DispatchSubcommand(record);
		return NotifySlot6Released(instance, memory, host);
	}

	/// <summary>
	/// The battle-rule equip gate: true outside battle settings; under rule mode 2 an item whose kind byte is 0 is refused, and under submode 1 an item of kind 2 (or an unresolved one) is refused (<c>0x0068DEB8</c>).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="itemId">The item id.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the item may be equipped.</returns>
	[Original(0x0068DEB8)]
	public static bool CanEquipUnderBattleRules(uint instance, uint itemId, INativeMemory memory, IEquipSlotSyncHost host)
	{
		if (host.IsBattleSettingsActive() == 0)
			return true;
		if ((byte)host.GetBattleRuleMode(BattleSettings) == 2)
		{
			uint node = host.FindInventoryNode(memory.ReadUInt32(instance + InventoryField), itemId);
			if (node == 0)
				return false;
			uint data = host.GetInventoryItemData(node);
			if (data == 0 || memory.ReadByte(data + SlotKindField) == 0)
				return false;
		}
		if ((byte)host.GetBattleRuleSubmode(BattleSettings) != 1)
			return true;
		uint item = host.FindInventoryNode(memory.ReadUInt32(instance + InventoryField), itemId);
		if (item == 0)
			return false;
		uint itemData = host.GetInventoryItemData(item);
		return itemData != 0 && memory.ReadByte(itemData + SlotKindField) != 2;
	}

	/// <summary>
	/// Applies a received equip record: resolves the target player and the item id and hands the item data and the third dword to 0x691210 (<c>0x0068DF54</c>, cdecl).
	/// </summary>
	/// <param name="record">The 12-byte record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068DF54)]
	public static void ApplyEquipRecord(uint record, INativeMemory memory, IEquipSlotSyncHost host)
	{
		Span<byte> local = stackalloc byte[12];
		CopyRecord(record, local, memory);
		if (host.ValidateEquipRecord(local) == 0)
			return;
		uint target = host.GetPlayerByClientId(BinaryPrimitives.ReadUInt16LittleEndian(local[2..]));
		if (target == 0)
			return;
		uint node = host.FindInventoryNode(memory.ReadUInt32(target + InventoryField), BinaryPrimitives.ReadUInt32LittleEndian(local[4..]));
		if (node == 0)
			return;
		uint data = host.GetInventoryItemData(node);
		if (data == 0)
			return;
		host.ApplySlotEquip(target, BinaryPrimitives.ReadUInt32LittleEndian(local[8..]), data);
	}

	/// <summary>
	/// Broadcasts an unequip subcommand (0x26) unless the status is 2, then runs the slot-6 notice (<c>0x0068DFD8</c>).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="itemId">The item id.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: 2 on status 2, else the result of <see cref="NotifySlot6Released"/>.</returns>
	[Original(0x0068DFD8)]
	public static uint BroadcastItemUnequip(uint instance, uint itemId, INativeMemory memory, IEquipSlotSyncHost host)
	{
		if (instance != 0 && (short)memory.ReadUInt16(instance + StatusField) == 2)
			return 2;
		Span<byte> record = stackalloc byte[12];
		BuildRecord(record, 0x26, memory.ReadUInt16(instance + ClientIdField), itemId, 0);
		host.DispatchSubcommand(record);
		return NotifySlot6Released(instance, memory, host);
	}

	/// <summary>
	/// Builds the effective stats of a record into <paramref name="output"/>: copies the three stat blocks, lets the record's slot objects adjust them,
	/// clamps six stats to the class record, combines them and rescales the first two words (<c>0x0068E030</c>).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="output">The 22-byte output.</param>
	/// <param name="record">The record (kind byte, subkind byte).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>False when either pointer is zero.</returns>
	[Original(0x0068E030)]
	public static bool BuildRecordEffectiveStats(uint instance, uint output, uint record, INativeMemory memory, IEquipSlotSyncHost host)
	{
		if (record == 0 || output == 0)
			return false;
		Span<byte> frame = stackalloc byte[0x74];
		Span<byte> statBlock = frame[..0x24];
		Span<byte> itemBlock = frame.Slice(0x24, 0x30);
		Span<byte> unitBlock = frame.Slice(0x54, 0x20);
		CopyBlock(memory.ReadUInt32(instance + StatSourceField), statBlock, memory);
		CopyBlock(memory.ReadUInt32(instance + ItemSourceField), itemBlock, memory);
		CopyBlock(memory.ReadUInt32(instance + UnitSourceField), unitBlock, memory);

		uint table = instance + SlotTableField;
		int slotIndex = -1;
		byte kind = memory.ReadByte(record);
		if (kind == 0)
			slotIndex = 6;
		else if (kind == 1)
		{
			byte sub = memory.ReadByte(record + 1);
			slotIndex = sub == 1 ? 2 : sub == 2 ? 3 : -1;
		}
		else if (kind == 2)
			slotIndex = 1;
		if (slotIndex >= 0)
		{
			uint slot = host.GetSlotObject(table, slotIndex);
			if (slot != 0)
				ApplySlotStatsWithLinks(slot, table, itemBlock, unitBlock, statBlock, memory, host);
		}

		host.BuildRecordStatBlocks(record, instance, itemBlock, unitBlock, statBlock, 0);
		ClampToClassRecord(instance, statBlock, memory, host);
		host.CombineEffectiveStats(output, instance, statBlock, itemBlock, unitBlock);
		StoreScaledStats(instance, output, statBlock, itemBlock, memory);
		return true;
	}

	/// <summary>
	/// Builds the effective stats with an inventory item applied: returns 0 when the item does not resolve, 1 when it is not a both-flagged item and
	/// its slot is empty, otherwise lets the item and its linked slots adjust the copied blocks, combines them, rescales and returns 2 (<c>0x0068E4E8</c>).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="output">The 22-byte output.</param>
	/// <param name="itemId">The item id.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0, 1 or 2.</returns>
	[Original(0x0068E4E8)]
	public static int BuildItemEffectiveStats(uint instance, uint output, uint itemId, INativeMemory memory, IEquipSlotSyncHost host)
	{
		uint node = host.FindInventoryNode(memory.ReadUInt32(instance + InventoryField), itemId);
		if (node == 0)
			return 0;
		uint data = host.GetInventoryItemData(node);
		if (data == 0)
			return 0;
		uint table = instance + SlotTableField;
		if (!IsDoubleFlagged(memory.ReadUInt32(data + ItemFlagsField)))
		{
			sbyte slotIndex = (sbyte)host.CallVirtual(data, VirtualAt(data, 0x7C, memory), []);
			if (host.GetSlotObject(table, slotIndex) == 0)
				return 1;
		}

		Span<byte> frame = stackalloc byte[0x74];
		Span<byte> itemBlock = frame[..0x30];
		Span<byte> unitBlock = frame.Slice(0x30, 0x20);
		Span<byte> statBlock = frame.Slice(0x50, 0x24);
		CopyBlock(memory.ReadUInt32(instance + ItemSourceField), itemBlock, memory);
		CopyBlock(memory.ReadUInt32(instance + UnitSourceField), unitBlock, memory);
		CopyBlock(memory.ReadUInt32(instance + StatSourceField), statBlock, memory);
		ApplySlotStatsWithLinks(data, table, itemBlock, unitBlock, statBlock, memory, host);

		host.CombineEffectiveStats(output, instance, statBlock, itemBlock, unitBlock);
		StoreScaledStats(instance, output, statBlock, itemBlock, memory);
		return 2;
	}

	/// <summary>
	/// Releases a slot object from the player (<c>0x0068E8A8</c>, cdecl): clears its table entry, re-seats slots 9..12, refreshes the entity state when
	/// flag bit 1 is set, refreshes every live double-flagged slot object and restores and clamps the two stat words.
	/// </summary>
	/// <remarks>A negative slot index from virtual +0x7C writes below the table, as the original does.</remarks>
	/// <param name="instance">The player.</param>
	/// <param name="slotObject">The slot object being released.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068E8A8)]
	public static void ReleaseSlotObject(uint instance, uint slotObject, INativeMemory memory, IEquipSlotSyncHost host)
	{
		int primary = (short)memory.ReadUInt16(instance + PrimaryStatField);
		ushort secondary = memory.ReadUInt16(instance + SecondaryStatField);
		sbyte released = (sbyte)host.CallVirtual(slotObject, VirtualAt(slotObject, 0x7C, memory), []);
		memory.WriteUInt32(unchecked(instance + (uint)(released * 4) + SlotTableField), 0);
		uint table = instance + SlotTableField;
		host.CallVirtual(slotObject, VirtualAt(slotObject, 0x4C, memory), []);
		if (memory.ReadByte(slotObject + SlotKindField) == 1 && memory.ReadByte(slotObject + SlotLinkField) == 1)
		{
			for (int index = 9; index <= 12; index++)
			{
				uint linked = host.GetSlotObject(table, index);
				if (linked == 0)
					continue;
				memory.WriteUInt32(table + (uint)index * 4, 0);
				host.CallVirtual(linked, VirtualAt(linked, 0x4C, memory), []);
			}
		}

		for (int index = 9; index <= 12; index++)
		{
			uint linked = host.GetSlotObject(table, index);
			if (linked == 0)
				continue;
			memory.WriteUInt32(table + (uint)index * 4, 0);
			host.CallVirtual(linked, VirtualAt(linked, 0x4C, memory), []);
			host.CallVirtual(linked, VirtualAt(linked, 0x44, memory), [(uint)index]);
			memory.WriteUInt32(table + (uint)index * 4, linked);
			host.CallVirtual(linked, VirtualAt(linked, 0x48, memory), []);
		}

		if ((memory.ReadByte(instance + StateFlagsField) & 2) != 0)
			host.SetEntityStateValue(instance, host.GetPlayerStateCode(instance));

		for (int index = 0; index < 13; index++)
		{
			uint slot = host.GetSlotObject(table, index);
			if (slot != 0 && host.IsTaskChainLive(slot) != 0 && IsDoubleFlagged(memory.ReadUInt32(slot + ItemFlagsField)))
				host.RefreshSlotObject(slot);
		}

		host.SetPrimaryStatWord(instance, primary);
		memory.WriteUInt16(instance + SecondaryStatField, secondary);
		host.ClampPrimaryStatWord(instance);
		host.ClampSecondaryStatWord(instance);
	}

	private static bool IsDoubleFlagged(uint flags) => (flags & 4) != 0 && (flags & 8) != 0;

	private static uint VirtualAt(uint instance, uint offset, INativeMemory memory) => memory.ReadUInt32(memory.ReadUInt32(instance) + offset);

	private static void BuildRecord(Span<byte> record, byte opcode, ushort clientId, uint first, uint second)
	{
		record[0] = opcode;
		record[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], clientId);
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], first);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], second);
	}

	private static void CopyRecord(uint record, Span<byte> local, INativeMemory memory)
	{
		for (int offset = 0; offset < 12; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(local[offset..], memory.ReadUInt32(record + (uint)offset));
	}

	private static void CopyBlock(uint source, Span<byte> destination, INativeMemory memory)
	{
		for (int offset = 0; offset < destination.Length; offset++)
			destination[offset] = memory.ReadByte(source + (uint)offset);
	}

	private static void ApplySlotStatsWithLinks(uint slot, uint table, Span<byte> itemBlock, Span<byte> unitBlock, Span<byte> statBlock, INativeMemory memory, IEquipSlotSyncHost host)
	{
		host.ApplySlotStats(slot, VirtualAt(slot, 0x5C, memory), itemBlock, unitBlock, statBlock);
		if (memory.ReadByte(slot + SlotKindField) != 1 || memory.ReadByte(slot + SlotLinkField) != 1)
			return;
		for (int index = 9; index <= 12; index++)
		{
			uint linked = host.GetSlotObject(table, index);
			if (linked != 0)
				host.ApplySlotStats(linked, VirtualAt(linked, 0x5C, memory), itemBlock, unitBlock, statBlock);
		}
	}

	private static void ClampToClassRecord(uint instance, Span<byte> statBlock, INativeMemory memory, IEquipSlotSyncHost host)
	{
		ReadOnlySpan<int> offsets = [0, 2, 4, 8, 10, 12];
		foreach (int offset in offsets)
		{
			uint classRecord = host.GetClassStatRecord(instance);
			int value = BinaryPrimitives.ReadInt16LittleEndian(statBlock[offset..]);
			int limit = (short)memory.ReadUInt16(classRecord + (uint)offset);
			BinaryPrimitives.WriteUInt16LittleEndian(statBlock[offset..], unchecked((ushort)host.Clamp(value, 0, limit)));
		}
	}

	private static void StoreScaledStats(uint instance, uint output, ReadOnlySpan<byte> statBlock, ReadOnlySpan<byte> itemBlock, INativeMemory memory)
	{
		double scale = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + FirstScaleField));
		int stat = BinaryPrimitives.ReadInt16LittleEndian(statBlock);
		int itemLow = BinaryPrimitives.ReadInt16LittleEndian(itemBlock);
		int itemHigh = BinaryPrimitives.ReadUInt16LittleEndian(itemBlock[2..]);
		int second = (short)memory.ReadUInt16(output + 2);
		int first = FloatingPointMath.TruncateToInt32((double)(itemLow + stat) + stat * scale);
		int range = unchecked((short)(itemHigh - itemLow));
		first = unchecked(first + FloatingPointMath.TruncateToInt32(range * scale + range));
		memory.WriteUInt16(output, unchecked((ushort)first));
		double secondScale = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + SecondScaleField));
		memory.WriteUInt16(output + 2, unchecked((ushort)FloatingPointMath.TruncateToInt32(second * secondScale + second)));
	}
}
