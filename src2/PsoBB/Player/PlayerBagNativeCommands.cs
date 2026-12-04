using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The callees of <see cref="PlayerBagNativeCommands"/>, one method per original function.</summary>
public interface IPlayerBagNativeHost
{
	/// <summary>0x0068D5AC: the player object of a 16-bit player id from the slot table at 0x00A94254, zero when out of range (id in eax).</summary>
	uint FindPlayer(uint playerId);

	/// <summary>0x0068FB8C: the dword at +0x3EC of the player, read through 0x008076D4 (thiscall).</summary>
	uint ReadOperationMode(uint player);

	/// <summary>0x008003E0: broadcasts a subcommand record whose second byte is its dword count (thiscall, record in ecx).</summary>
	void BroadcastRecord(ReadOnlySpan<byte> record);

	/// <summary>0x00800518: applies a subcommand record locally (thiscall, record in ecx).</summary>
	void ApplyLocalRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0068DD44: sends the equipment notice of the player (thiscall).</summary>
	void SendEquipmentNotice(uint player);

	/// <summary>0x006A996C: checks the target and an equipment slot dword at +8 below 13 (thiscall, local record in ecx).</summary>
	uint ValidateEquipSlotRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A9994: checks the target and an item count dword at +4 in 0..30 (thiscall, local record in ecx).</summary>
	uint ValidateItemCountRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A99BC: checks the target, the two words at +4 and +6 and the vector at +12 (thiscall, local record in ecx).</summary>
	uint ValidateDropRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: checks the target of a record copied to the stack (thiscall, local record in ecx).</summary>
	uint ValidateTargetRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: checks the target of a record in place (thiscall, record pointer in ecx).</summary>
	uint ValidateTargetRecordAt(uint record);

	/// <summary>0x006A6A60: finds the bag node holding an item id (thiscall on the bag, one argument, ret 4).</summary>
	uint FindBagNodeById(uint bag, uint itemId);

	/// <summary>0x006A60DC: the live item of a bag node, zero when gone (thiscall).</summary>
	uint ResolveBagNode(uint node);

	/// <summary>A virtual call through the function read from the object's vtable (thiscall; arguments popped by the callee).</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0069792C: the item in one slot of the 13-entry equipment table (thiscall on the table, one argument, ret 4).</summary>
	uint GetEquipmentSlot(uint table, int slot);

	/// <summary>0x008173B4: whether a task object and its parents are alive (thiscall).</summary>
	uint IsTaskAlive(uint task);

	/// <summary>0x005C42F4: detaches an equipped item from its owner (thiscall).</summary>
	void DetachEquippedItem(uint item);

	/// <summary>0x00691468: the current equipment mask of the player (thiscall).</summary>
	uint GetEquipmentMask(uint player);

	/// <summary>0x007AA4C8: applies an equipment mask to the player model (thiscall, one argument, ret 4).</summary>
	void ApplyEquipmentMask(uint player, uint mask);

	/// <summary>0x00770B58: refreshes the player's appearance from a saved word (thiscall, one argument, ret 4).</summary>
	void RefreshAppearance(uint player, int value);

	/// <summary>0x00775270: recomputes derived stats (thiscall).</summary>
	void RefreshDerivedStats(uint player);

	/// <summary>0x007776F8: recomputes combat stats (thiscall).</summary>
	void RefreshCombatStats(uint player);

	/// <summary>0x005D24B0: whether an item descriptor names a known item (thiscall on the descriptor).</summary>
	uint IsDescriptorValid(uint descriptor);

	/// <summary>0x006A4E50: finds the bag node matching an item descriptor (thiscall on the bag, one argument, ret 4).</summary>
	uint FindBagNodeByDescriptor(uint bag, uint descriptor);

	/// <summary>0x005D6430: the stack limit of a descriptor's item kind (thiscall on the descriptor).</summary>
	uint GetDescriptorStackLimit(uint descriptor);

	/// <summary>0x005C5064: the stack limit of an item (thiscall on the item).</summary>
	uint GetItemStackLimit(uint item);

	/// <summary>0x005D29B0: the quantity a descriptor carries (thiscall on the descriptor).</summary>
	uint GetDescriptorQuantity(uint descriptor);

	/// <summary>0x006A6540: updates the bag from two values (thiscall on the bag, three arguments, ret 0xC).</summary>
	uint UpdateBagPair(uint bag, uint player, uint first, uint second);

	/// <summary>0x006A6624: updates the bag from three values (thiscall on the bag, four arguments, ret 0x10).</summary>
	uint UpdateBagTriple(uint bag, uint player, uint first, uint second, uint third);

	/// <summary>0x006A67F4: removes the listed item ids from the bag (thiscall on the bag, three arguments, ret 0xC).</summary>
	uint RemoveBagItems(uint bag, uint player, ReadOnlySpan<byte> itemIds, uint count);

	/// <summary>0x006A6930: drops an amount of an item at a position (thiscall on the bag, five arguments, ret 0x14).</summary>
	void DropBagItem(uint bag, uint player, uint itemId, ReadOnlySpan<byte> position, int amount, int extra);

	/// <summary>0x0068BE84: whether the current operation mode locks the item bar (cdecl).</summary>
	uint IsItemBarLocked();

	/// <summary>0x00687C98: whether the player's bag can take a described item (thiscall, one argument, ret 4).</summary>
	uint CanStoreDescriptor(uint player, uint descriptor);

	/// <summary>0x007772BC: spends meseta when the balance covers it (thiscall, one argument, ret 4).</summary>
	uint TrySpendMeseta(uint player, int amount);

	/// <summary>0x006D7FE4: announces a bought item (cdecl, four arguments).</summary>
	void AnnounceBoughtItem(uint descriptor, uint playerId, uint first, uint second);

	/// <summary>0x00770D30: adds meseta to the player (thiscall, one argument, ret 4).</summary>
	void AddMeseta(uint player, uint amount);

	/// <summary>0x005E3AAC: takes the next serial of a counter table entry (cdecl, one argument).</summary>
	uint NextSerial(uint key);

	/// <summary>0x0061CDB0: a one-byte nullsub given the position part of a record (ecx).</summary>
	void ShowRecordPosition(ReadOnlySpan<byte> position);

	/// <summary>0x00779DF0: a nullsub given the position part of a record and a mode (thiscall, one argument, ret 4).</summary>
	void ShowRecordPositionMode(ReadOnlySpan<byte> position, uint mode);

	/// <summary>0x005C3A80: the field item matching the position part of a record (cdecl, one argument).</summary>
	uint FindFieldItem(ReadOnlySpan<byte> position);

	/// <summary>0x00687904: moves a field item into the player's bag (thiscall, one argument, ret 4).</summary>
	uint TakeFieldItem(uint player, uint item);
}

/// <summary>
/// The player bag subcommand senders and handlers at 0x0068EA40..0x0068F7F0: equipment removal, pickup room, bag updates,
/// item drops, shop buys, meseta and field item pickups, on the native player object.
/// </summary>
public static class PlayerBagNativeCommands
{
	/// <summary>The player id word.</summary>
	public const uint IdOffset = 0x1C;

	/// <summary>The pointer to the player's stats block (its +0x20 dword is the meseta).</summary>
	public const uint StatsOffset = 0x2B4;

	/// <summary>The appearance flag dword (bit 1 reapplies the equipment mask).</summary>
	public const uint AppearanceFlagsOffset = 0x328;

	/// <summary>The state word; 2 suppresses outgoing records.</summary>
	public const uint StateOffset = 0x32C;

	/// <summary>The saved appearance word passed to 0x00770B58.</summary>
	public const uint AppearanceWordOffset = 0x334;

	/// <summary>The word kept across the equipment refresh.</summary>
	public const uint KeptWordOffset = 0x336;

	/// <summary>The status dword whose bit 0x20000 is set around an equip call.</summary>
	public const uint StatusOffset = 0x33C;

	/// <summary>The bag object pointer.</summary>
	public const uint BagOffset = 0xDF4;

	/// <summary>The 13-entry equipment table.</summary>
	public const uint EquipmentOffset = 0xDF8;

	/// <summary>The counter key word passed to 0x005E3AAC.</summary>
	public const uint SerialKeyAddress = 0x00A9C4F4;

	/// <summary>The dword whose low word goes into the 0x2A record.</summary>
	public const uint FloorWordAddress = 0x00AAFCA0;

	/// <summary>The flag set while a pickup record is applied.</summary>
	public const uint PickupApplyingAddress = 0x00AAECF0;

	private const uint SlotOfItem = 0x7C;
	private const uint DetachSlot = 0x4C;
	private const uint AssignSlot = 0x44;
	private const uint EquipSlot = 0x48;
	private const uint StackCountSlot = 0x88;

	private static uint CallVirtual(INativeMemory memory, IPlayerBagNativeHost host, uint instance, uint slot, ReadOnlySpan<uint> arguments = default) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + slot), arguments);

	private static void CopyRecord(INativeMemory memory, uint source, Span<byte> target)
	{
		for (int offset = 0; offset < target.Length; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(target[offset..], memory.ReadUInt32(source + (uint)offset));
	}

	private static uint EquipmentCell(uint player, int slot) => unchecked(player + EquipmentOffset + (uint)(slot * 4));

	private static bool IsSuppressed(uint player, INativeMemory memory) => player != 0 && (short)memory.ReadUInt16(player + StateOffset) == 2;

	private static ushort Word(ReadOnlySpan<byte> record, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(record[offset..]);

	private static uint Dword(ReadOnlySpan<byte> record, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(record[offset..]);

	private static void Header(Span<byte> record, byte command, ushort id)
	{
		record[0] = command;
		record[1] = (byte)(record.Length / 4);
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], id);
	}

	/// <summary>
	/// Handles the 0x26 unequip record: clears the item's equipment slot, re-seats slots 9..12, detaches flagged items and refreshes the player.
	/// A slot byte from the item's virtual 0x7C is used unchecked, so a negative one clears a dword below the table.
	/// </summary>
	[Original(0x0068EA40)]
	public static void HandleUnequipMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		Span<byte> local = stackalloc byte[12];
		CopyRecord(memory, record, local);
		if (host.ValidateEquipSlotRecord(local) == 0)
			return;
		uint player = host.FindPlayer(Word(local, 2));
		if (player == 0)
			return;
		uint node = host.FindBagNodeById(memory.ReadUInt32(player + BagOffset), Dword(local, 4));
		if (node == 0)
			return;
		uint item = host.ResolveBagNode(node);
		if (item == 0)
			return;
		int appearance = (short)memory.ReadUInt16(player + AppearanceWordOffset);
		ushort kept = memory.ReadUInt16(player + KeptWordOffset);
		uint table = player + EquipmentOffset;
		int slot = (sbyte)(byte)CallVirtual(memory, host, item, SlotOfItem);
		memory.WriteUInt32(EquipmentCell(player, slot), 0);
		CallVirtual(memory, host, item, DetachSlot);
		if (memory.ReadByte(item + 0xF2) == 1 && memory.ReadByte(item + 0xF3) == 1)
		{
			for (int unit = 9; unit <= 12; unit++)
			{
				uint equipped = host.GetEquipmentSlot(table, unit);
				if (equipped == 0)
					continue;
				memory.WriteUInt32(EquipmentCell(player, unit), 0);
				CallVirtual(memory, host, equipped, DetachSlot);
			}
		}

		for (int unit = 9; unit <= 12; unit++)
		{
			uint equipped = host.GetEquipmentSlot(table, unit);
			if (equipped == 0)
				continue;
			memory.WriteUInt32(EquipmentCell(player, unit), 0);
			CallVirtual(memory, host, equipped, DetachSlot);
			CallVirtual(memory, host, equipped, AssignSlot, [(uint)unit]);
			memory.WriteUInt32(EquipmentCell(player, unit), equipped);
			CallVirtual(memory, host, equipped, EquipSlot);
		}

		if ((memory.ReadUInt32(player + AppearanceFlagsOffset) & 2) != 0)
			host.ApplyEquipmentMask(player, host.GetEquipmentMask(player));
		for (int index = 0; index < 13; index++)
		{
			uint equipped = host.GetEquipmentSlot(table, index);
			if (equipped == 0 || host.IsTaskAlive(equipped) == 0)
				continue;
			uint flags = memory.ReadUInt32(equipped + 0xDC);
			if ((flags & 4) != 0 && (flags & 8) != 0)
				host.DetachEquippedItem(equipped);
		}

		host.RefreshAppearance(player, appearance);
		memory.WriteUInt16(player + KeptWordOffset, kept);
		host.RefreshDerivedStats(player);
		host.RefreshCombatStats(player);
	}

	/// <summary>
	/// Returns how many of a described item the player's bag can still take: the room left on a matching stack (zero when below the
	/// descriptor's quantity), the kind's stack limit for a new entry, or 0/1 by the 30-entry bag limit; kind 4 always fits.
	/// </summary>
	[Original(0x0068EC44)]
	public static uint GetPickupRoom(uint player, uint descriptor, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.IsDescriptorValid(descriptor) == 0)
			return (short)memory.ReadUInt16(memory.ReadUInt32(player + BagOffset) + 0x1C) >= 0x1E ? 0u : 1u;
		if (memory.ReadByte(descriptor) == 4)
			return 1;
		uint node = host.FindBagNodeByDescriptor(memory.ReadUInt32(player + BagOffset), descriptor);
		if (node == 0)
		{
			if ((short)memory.ReadUInt16(memory.ReadUInt32(player + BagOffset) + 0x1C) >= 0x1E)
				return 0;
			return host.GetDescriptorStackLimit(descriptor);
		}

		uint item = host.ResolveBagNode(node);
		if (item == 0)
			return 0;
		int room = unchecked((int)host.GetItemStackLimit(item));
		room = unchecked(room - (int)CallVirtual(memory, host, item, StackCountSlot));
		return room < unchecked((int)host.GetDescriptorQuantity(descriptor)) ? 0u : unchecked((uint)room);
	}

	/// <summary>Broadcasts the four-dword 0xCB record of three values and sends the equipment notice, unless held back.</summary>
	[Original(0x0068ECF8)]
	public static void BroadcastCommandCB(uint player, uint first, uint second, uint third, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0 || IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[16];
		Header(record, 0xCB, memory.ReadUInt16(player + IdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], first);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], second);
		BinaryPrimitives.WriteUInt32LittleEndian(record[12..], third);
		host.BroadcastRecord(record);
		host.SendEquipmentNotice(player);
	}

	/// <summary>Handles a record naming a player and two values by updating that player's bag, unless the player is missing or remote-moded.</summary>
	[Original(0x0068ED60)]
	public static void HandleBagPairMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		uint player = host.FindPlayer(memory.ReadUInt16(record + 2));
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		ApplyBagPairUpdate(player, memory.ReadUInt32(record + 4), memory.ReadUInt32(record + 8), memory, host);
	}

	/// <summary>Passes two values and the player to the bag's pair update and returns its result.</summary>
	[Original(0x0068ED94)]
	public static uint ApplyBagPairUpdate(uint player, uint first, uint second, INativeMemory memory, IPlayerBagNativeHost host) =>
		host.UpdateBagPair(memory.ReadUInt32(player + BagOffset), player, first, second);

	/// <summary>Broadcasts the three-dword 0xCC record of two values and sends the equipment notice, unless held back.</summary>
	[Original(0x0068EDAC)]
	public static void BroadcastCommandCC(uint player, uint first, uint second, INativeMemory memory, IPlayerBagNativeHost host) =>
		BroadcastPairRecord(0xCC, player, first, second, memory, host);

	/// <summary>Handles a target-checked record naming a player and two values by updating that player's bag.</summary>
	[Original(0x0068EE0C)]
	public static void HandleCheckedBagPairMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ValidateTargetRecordAt(record) == 0)
			return;
		uint player = host.FindPlayer(memory.ReadUInt16(record + 2));
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		ApplyBagPairUpdate(player, memory.ReadUInt32(record + 4), memory.ReadUInt32(record + 8), memory, host);
	}

	/// <summary>Broadcasts the three-dword 0x29 record of two values and sends the equipment notice, unless held back.</summary>
	[Original(0x0068EE54)]
	public static void BroadcastCommand29(uint player, uint first, uint second, INativeMemory memory, IPlayerBagNativeHost host) =>
		BroadcastPairRecord(0x29, player, first, second, memory, host);

	private static void BroadcastPairRecord(byte command, uint player, uint first, uint second, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0 || IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[12];
		Header(record, command, memory.ReadUInt16(player + IdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], first);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], second);
		host.BroadcastRecord(record);
		host.SendEquipmentNotice(player);
	}

	/// <summary>The second copy of <see cref="HandleBagPairMessage"/>: it reads both values before the player lookup.</summary>
	[Original(0x0068EEB4)]
	public static void HandleBagPairMessageEarlyRead(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		ushort id = memory.ReadUInt16(record + 2);
		uint first = memory.ReadUInt32(record + 4), second = memory.ReadUInt32(record + 8);
		uint player = host.FindPlayer(id);
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		ApplyBagPairUpdate(player, first, second, memory, host);
	}

	/// <summary>Handles a record naming a player and three values by updating that player's bag with (+8, +12, +4).</summary>
	[Original(0x0068EEEC)]
	public static void HandleBagTripleMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		ushort id = memory.ReadUInt16(record + 2);
		uint fourth = memory.ReadUInt32(record + 4), eighth = memory.ReadUInt32(record + 8), twelfth = memory.ReadUInt32(record + 12);
		uint player = host.FindPlayer(id);
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		ApplyBagTripleUpdate(player, eighth, twelfth, fourth, memory, host);
	}

	/// <summary>Passes three values and the player to the bag's triple update and returns its result.</summary>
	[Original(0x0068EF28)]
	public static uint ApplyBagTripleUpdate(uint player, uint first, uint second, uint third, INativeMemory memory, IPlayerBagNativeHost host) =>
		host.UpdateBagTriple(memory.ReadUInt32(player + BagOffset), player, first, second, third);

	/// <summary>Handles the 128-byte item list record: removes the listed ids (count at +4, ids from +8) from the player's bag unless the item bar is locked.</summary>
	[Original(0x0068EF44)]
	public static void HandleBagItemListMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		Span<byte> local = stackalloc byte[0x80];
		CopyRecord(memory, record, local);
		if (host.ValidateItemCountRecord(local) == 0)
			return;
		uint player = host.FindPlayer(Word(local, 2));
		if (player == 0 || host.IsItemBarLocked() != 0)
			return;
		RemoveBagItemList(player, local[8..], Dword(local, 4), memory, host);
	}

	/// <summary>Passes the caller's local id array and count to the bag's removal and returns its result.</summary>
	[Original(0x0068F078)]
	public static uint RemoveBagItemList(uint player, ReadOnlySpan<byte> itemIds, uint count, INativeMemory memory, IPlayerBagNativeHost host) =>
		host.RemoveBagItems(memory.ReadUInt32(player + BagOffset), player, itemIds, count);

	/// <summary>Broadcasts the six-dword 0x2A record: a word, the floor word at 0x00AAFCA0, a value and a vector, then sends the equipment notice.</summary>
	[Original(0x0068F090)]
	public static void BroadcastCommand2A(uint player, uint value, uint vector, uint word, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0 || IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[24];
		Header(record, 0x2A, memory.ReadUInt16(player + IdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], value);
		BinaryPrimitives.WriteUInt16LittleEndian(record[4..], (ushort)word);
		BinaryPrimitives.WriteUInt16LittleEndian(record[6..], memory.ReadUInt16(FloorWordAddress));
		CopyRecord(memory, vector, record[12..]);
		host.BroadcastRecord(record);
		host.SendEquipmentNotice(player);
	}

	/// <summary>Handles the 0x2A drop record: drops the item id at +8 by the amount word at +4 at the vector at +12 from the named player's bag.</summary>
	[Original(0x0068F118)]
	public static void HandleBagDropMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		Span<byte> local = stackalloc byte[24];
		CopyRecord(memory, record, local);
		if (host.ValidateDropRecord(local) == 0)
			return;
		uint player = host.FindPlayer(Word(local, 2));
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		host.DropBagItem(memory.ReadUInt32(player + BagOffset), player, Dword(local, 8), local[12..], (short)Word(local, 4), (short)Word(local, 6));
	}

	/// <summary>Buys a described item: 1 when the bag cannot take it, 2 when the meseta (quantity times the price at +0x10) cannot be spent, else announces it and returns 0.</summary>
	[Original(0x0068F1D0)]
	public static uint TryBuyItem(uint player, uint descriptor, uint first, uint second, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.CanStoreDescriptor(player, descriptor) == 0)
			return 1;
		int quantity = unchecked((int)host.GetDescriptorQuantity(descriptor));
		int price = unchecked((int)memory.ReadUInt32(descriptor + 0x10) * quantity);
		if (host.TrySpendMeseta(player, price) == 0)
			return 2;
		host.AnnounceBoughtItem(descriptor, memory.ReadUInt16(player + IdOffset), first, second);
		return 0;
	}

	/// <summary>Adds meseta unless the total would pass 999999 (returns 0), then broadcasts the 0xC0 record of the first and third values and returns 1.</summary>
	[Original(0x0068F230)]
	public static uint TryAddMeseta(uint player, uint first, uint amount, uint third, INativeMemory memory, IPlayerBagNativeHost host)
	{
		uint total = unchecked(memory.ReadUInt32(memory.ReadUInt32(player + StatsOffset) + 0x20) + amount);
		if ((int)total > 0xF423F)
			return 0;
		host.AddMeseta(player, amount);
		BroadcastCommandC0(player, first, third, memory, host);
		return 1;
	}

	/// <summary>Broadcasts the three-dword 0xC0 record of two values, unless held back.</summary>
	[Original(0x0068F270)]
	public static void BroadcastCommandC0(uint player, uint first, uint second, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0 || IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[12];
		Header(record, 0xC0, memory.ReadUInt16(player + IdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], first);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], second);
		host.BroadcastRecord(record);
	}

	/// <summary>Handles a target-checked 0xC0 record (copied to the stack) by updating the named player's bag with its two values.</summary>
	[Original(0x0068F2CC)]
	public static void HandleBagPairMessageC0(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		Span<byte> local = stackalloc byte[12];
		CopyRecord(memory, record, local);
		if (host.ValidateTargetRecord(local) == 0)
			return;
		uint player = host.FindPlayer(Word(local, 2));
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		ApplyBagPairUpdate(player, Dword(local, 4), Dword(local, 8), memory, host);
	}

	/// <summary>Applies the 0xBD record (value and low byte of the second value) locally, updates the bag with both values and sends the equipment notice.</summary>
	[Original(0x0068F344)]
	public static void ApplyCommandBD(uint player, uint value, uint second, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0 || IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[16];
		Header(record, 0xBD, 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], value);
		record[13] = (byte)second;
		BinaryPrimitives.WriteUInt16LittleEndian(record[14..], 0xFFFF);
		host.ApplyLocalRecord(record);
		ApplyBagPairUpdate(player, value, second, memory, host);
		host.SendEquipmentNotice(player);
	}

	private static void BuildPickupRecord(uint player, uint source, Span<byte> record, INativeMemory memory)
	{
		Header(record, 0x2B, memory.ReadUInt16(player + IdOffset));
		CopyRecord(memory, source, record[4..24]);
		BinaryPrimitives.WriteUInt32LittleEndian(record[24..], 2);
	}

	/// <summary>Broadcasts the seven-dword 0x2B pickup record of a five-dword source, first giving an unset (-1) serial at +12 the next serial.</summary>
	[Original(0x0068F3CC)]
	public static void BroadcastPickupRecord(uint player, uint source, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0)
			return;
		if (memory.ReadUInt32(source + 12) == 0xFFFFFFFF)
			memory.WriteUInt32(source + 12, host.NextSerial(memory.ReadUInt16(SerialKeyAddress)));
		if (IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[28];
		BuildPickupRecord(player, source, record, memory);
		host.ShowRecordPosition(record[4..]);
		host.ShowRecordPosition(record[4..]);
		host.BroadcastRecord(record);
	}

	/// <summary>Applies the 0xBA serial record and then the 0x2B pickup record locally (with 0x00AAECF0 set), first giving an unset serial the next one.</summary>
	[Original(0x0068F48C)]
	public static void ApplyPickupRecordLocally(uint player, uint source, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0)
			return;
		uint serial = memory.ReadUInt32(source + 12);
		if (serial == 0xFFFFFFFF)
		{
			serial = host.NextSerial(memory.ReadUInt16(SerialKeyAddress));
			memory.WriteUInt32(source + 12, serial);
		}

		if (IsSuppressed(player, memory))
			return;
		Span<byte> serialRecord = stackalloc byte[8];
		Header(serialRecord, 0xBA, 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(serialRecord[4..], serial);
		host.ApplyLocalRecord(serialRecord);
		Span<byte> record = stackalloc byte[28];
		BuildPickupRecord(player, source, record, memory);
		host.ShowRecordPosition(record[4..]);
		memory.WriteUInt32(PickupApplyingAddress, 1);
		ApplyPickupRecord(record, memory, host);
		memory.WriteUInt32(PickupApplyingAddress, 0);
	}

	/// <summary>
	/// Applies a 0x2B pickup record (address in eax; given here as its 28 bytes): takes the field item into the named player's bag and,
	/// for a seven-dword record whose byte +0x19 is set, equips it in its free slot with status bit 0x20000 held around the equip call.
	/// </summary>
	[Original(0x0068F578)]
	public static void ApplyPickupRecord(ReadOnlySpan<byte> record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		Span<byte> local = stackalloc byte[28];
		record[..28].CopyTo(local);
		host.ShowRecordPosition(local[4..]);
		if (host.ValidateTargetRecord(local) == 0)
			return;
		uint player = host.FindPlayer(Word(local, 2));
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		uint mode = local[1] * 4 == 0x18 ? 0u : 2u;
		host.ShowRecordPositionMode(local[4..], mode);
		host.ShowRecordPosition(local[4..]);
		uint item = host.FindFieldItem(local[4..]);
		if (item == 0 || host.TakeFieldItem(player, item) == 0 || mode != 2 || (sbyte)local[0x19] == 0)
			return;
		int slot = (sbyte)(byte)CallVirtual(memory, host, item, SlotOfItem);
		if (host.GetEquipmentSlot(player + EquipmentOffset, slot) != 0)
			return;
		slot = (sbyte)(byte)CallVirtual(memory, host, item, SlotOfItem);
		memory.WriteUInt32(EquipmentCell(player, slot), item);
		memory.WriteUInt32(player + StatusOffset, memory.ReadUInt32(player + StatusOffset) | 0x20000);
		CallVirtual(memory, host, item, EquipSlot);
		memory.WriteUInt32(player + StatusOffset, memory.ReadUInt32(player + StatusOffset) & 0xFFFDFFFF);
	}

	/// <summary>Applies the 0xBD record of the serial at +12 of a source, a flag byte 1, the low byte of the third value and the low word of the second.</summary>
	[Original(0x0068F6C4)]
	public static void ApplyCommandBDSerial(uint player, uint source, uint word, uint flagByte, INativeMemory memory, IPlayerBagNativeHost host)
	{
		if (host.ReadOperationMode(player) != 0 || IsSuppressed(player, memory))
			return;
		Span<byte> record = stackalloc byte[16];
		Header(record, 0xBD, 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(source + 12));
		record[12] = 1;
		record[13] = (byte)flagByte;
		BinaryPrimitives.WriteUInt16LittleEndian(record[14..], (ushort)word);
		host.ApplyLocalRecord(record);
	}

	/// <summary>Handles the seven-dword field item record: takes the field item at its position into the named player's bag.</summary>
	[Original(0x0068F74C)]
	public static void HandleFieldItemMessage(uint record, INativeMemory memory, IPlayerBagNativeHost host)
	{
		Span<byte> local = stackalloc byte[28];
		CopyRecord(memory, record, local);
		host.ShowRecordPosition(local[4..]);
		uint player = host.FindPlayer(Word(local, 2));
		if (player == 0 || host.ReadOperationMode(player) != 0)
			return;
		uint item = host.FindFieldItem(local[4..]);
		if (item != 0)
			host.TakeFieldItem(player, item);
	}
}
