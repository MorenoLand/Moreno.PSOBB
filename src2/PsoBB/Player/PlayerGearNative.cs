using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// Native-pointer ports of the player object's gear, frame, status tick and received-command members at <c>0x0068F7F0..0x00690673</c>.
/// The player is the native object address; its fields are read and written through <see cref="INativeMemory"/>.
/// </summary>
public static class PlayerGearNative
{
	/// <summary>The player's inventory object pointer.</summary>
	public const uint InventoryOffset = 0xDF4;

	/// <summary>The player's 13-entry equipment table.</summary>
	public const uint EquipmentTableOffset = 0xDF8;

	/// <summary>The player's id word.</summary>
	public const uint PlayerIdOffset = 0x1C;

	/// <summary>The player's state flags dword (bits 0x0E00 are cleared by the frame resets).</summary>
	public const uint StateFlagsOffset = 0x30;

	/// <summary>The player's control word (1: local inventory owner, 2: no packets, 3: the alternate mode).</summary>
	public const uint ControlWordOffset = 0x32C;

	/// <summary>The player's gear flags dword (0x20000 while an item equips).</summary>
	public const uint GearFlagsOffset = 0x33C;

	/// <summary>The global compared with the class word of the inventory list nodes.</summary>
	public const uint ItemNodeClassGlobal = 0x009CBA2C;

	/// <summary>The global that forces the full frame in <see cref="ApplyScaledFrame"/> when it is 1.</summary>
	public const uint FullFrameGlobal = 0x00A95624;

	/// <summary>The four-entry player table walked by <see cref="RestoreStoredFrameForAlternatePlayers"/>.</summary>
	public const uint PlayerTableGlobal = 0x00A94254;

	/// <summary>The float scale applied by <see cref="SetMotionScale"/>.</summary>
	public const uint MotionScaleConstant = 0x0093C710;

	private const int EntrySize = 0x1C;
	private const int EntryCount = 30;

	private static uint Slot(INativeMemory memory, uint instance, uint offset) => memory.ReadUInt32(memory.ReadUInt32(instance) + offset);

	/// <summary>Equips the item object of a received item record when the player can equip it, the record's flag bit 3 is set and its slot is free.</summary>
	[Original(0x0068F7F0)]
	public static void EquipItemRecord(uint player, uint record, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint item = host.FindItemObject(record + 8);
		if (item == 0 || !host.CanEquipItem(player, item) || (memory.ReadUInt32(record + 4) & 8) == 0)
			return;
		if (host.GetEquipmentSlot(player + EquipmentTableOffset, (sbyte)host.CallVirtual(item, Slot(memory, item, 0x7C))) != 0)
			return;
		EquipItem(player, item, memory, host);
	}

	/// <summary>Stores the item at its sign-extended slot (unchecked, as the original) and runs its equip slot with gear flag 0x20000 set.</summary>
	private static void EquipItem(uint player, uint item, INativeMemory memory, IPlayerGearNativeHost host)
	{
		int slot = (sbyte)host.CallVirtual(item, Slot(memory, item, 0x7C));
		memory.WriteUInt32(unchecked(player + EquipmentTableOffset + (uint)(slot * 4)), item);
		memory.WriteUInt32(player + GearFlagsOffset, memory.ReadUInt32(player + GearFlagsOffset) | 0x20000u);
		host.CallVirtual(item, Slot(memory, item, 0x48));
		memory.WriteUInt32(player + GearFlagsOffset, memory.ReadUInt32(player + GearFlagsOffset) & 0xFFFDFFFFu);
	}

	/// <summary>Releases the player's inventory, gives its items new ids and re-equips every flagged item whose slot is free.</summary>
	[Original(0x0068F880)]
	public static void DetachInventoryAndReequip(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (memory.ReadUInt32(player + InventoryOffset) == 0)
			return;
		Span<byte> entries = new byte[EntrySize * EntryCount];
		for (int offset = 0; offset < entries.Length; offset += EntrySize)
		{
			entries[offset + 1] = 0xFF;
			entries[offset] = 0;
			BinaryPrimitives.WriteUInt32LittleEndian(entries[(offset + 4)..], 0);
			entries[offset + 3] = 0;
			entries[offset + 2] = 0;
			host.ClearItemRecord(entries.Slice(offset + 8, 20));
		}

		int count = (int)CollectInventoryItems(player, entries, memory, host);
		host.ReleaseInventory(memory.ReadUInt32(player + InventoryOffset), player);
		uint inventory = memory.ReadUInt32(player + InventoryOffset);
		memory.WriteUInt16(inventory + 8, (ushort)(memory.ReadUInt16(inventory + 8) | 1));
		memory.WriteUInt32(player + InventoryOffset, 0);
		host.RebuildGearAfterRelease(player);
		uint playerId = memory.ReadUInt16(player + PlayerIdOffset);
		for (int index = 0; index < count; index++)
			BinaryPrimitives.WriteUInt32LittleEndian(entries[(index * EntrySize + 0x14)..], host.NextItemId(playerId));
		host.ApplyGearState(player, 0);
		for (int index = 0; index < count; index++)
		{
			int offset = index * EntrySize;
			uint item = host.FindStackItemObject(entries.Slice(offset + 8, 20), offset + 8);
			if (item == 0 || !host.CanEquipItem(player, item) || (BinaryPrimitives.ReadUInt32LittleEndian(entries[(offset + 4)..]) & 8) == 0)
				continue;
			if (host.GetEquipmentSlot(player + EquipmentTableOffset, (sbyte)host.CallVirtual(item, Slot(memory, item, 0x7C))) == 0)
				EquipItem(player, item, memory, host);
		}

		if (!host.IsUnlistedSession())
			host.ApplyGearState(player, 0);
	}

	/// <summary>Copies the inventory's item entries into the buffer at <paramref name="entries"/> and returns their count, or 0 without an inventory.</summary>
	[Original(0x0068FA2C)]
	public static uint CollectInventoryItems(uint player, uint entries, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint inventory = memory.ReadUInt32(player + InventoryOffset);
		return inventory != 0 ? host.ReadInventoryItems(inventory, entries) : 0;
	}

	private static uint CollectInventoryItems(uint player, Span<byte> entries, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint inventory = memory.ReadUInt32(player + InventoryOffset);
		return inventory != 0 ? host.ReadInventoryItems(inventory, entries) : 0;
	}

	private static void BuildItemKey(Span<byte> key, uint first, uint second, uint third, IPlayerGearNativeHost host)
	{
		host.ClearItemRecord(key);
		key[0] = (byte)first;
		key[1] = (byte)second;
		key[2] = (byte)third;
	}

	/// <summary>Returns the id at +0xD8 of the item object matching the three key bytes, or -1; the inventory pointer is not checked.</summary>
	[Original(0x0068FA48)]
	public static uint FindItemIdByKey(uint player, uint first, uint second, uint third, INativeMemory memory, IPlayerGearNativeHost host)
	{
		Span<byte> key = stackalloc byte[20];
		BuildItemKey(key, first, second, third, host);
		uint entry = host.FindInventoryEntry(memory.ReadUInt32(player + InventoryOffset), key);
		if (entry != 0)
		{
			uint item = host.GetEntryItemObject(entry);
			if (item != 0)
				return memory.ReadUInt32(item + 0xD8);
		}

		return 0xFFFFFFFF;
	}

	/// <summary>Passes the pair to the inventory when the control word is 1, neither value is -1 and the inventory exists.</summary>
	[Original(0x0068FB3C)]
	public static void SetInventoryPair(uint player, uint first, uint second, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if ((short)memory.ReadUInt16(player + ControlWordOffset) != 1 || first == 0xFFFFFFFF || second == 0xFFFFFFFF)
			return;
		uint inventory = memory.ReadUInt32(player + InventoryOffset);
		if (inventory != 0)
			host.SetInventoryPair(inventory, first, second);
	}

	/// <summary>Refreshes the inventory when the control word is 1 and the inventory exists.</summary>
	[Original(0x0068FB70)]
	public static void RefreshInventory(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if ((short)memory.ReadUInt16(player + ControlWordOffset) != 1)
			return;
		uint inventory = memory.ReadUInt32(player + InventoryOffset);
		if (inventory != 0)
			host.RefreshInventory(inventory);
	}

	/// <summary>Resolves the player's dword at +0x3EC.</summary>
	[Original(0x0068FB8C)]
	public static uint ResolveLinkedValue(uint player, INativeMemory memory, IPlayerGearNativeHost host) =>
		host.ResolveValue(memory.ReadUInt32(player + 0x3EC));

	/// <summary>Looks up the inventory entry for the three key bytes and the fourth argument, or returns 0 without an inventory.</summary>
	[Original(0x0068FB9C)]
	public static uint FindInventoryEntryByKey(uint player, uint first, uint second, uint third, uint argument, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (memory.ReadUInt32(player + InventoryOffset) == 0)
			return 0;
		Span<byte> key = stackalloc byte[20];
		BuildItemKey(key, first, second, third, host);
		return host.FindInventoryEntryWithArgument(memory.ReadUInt32(player + InventoryOffset), key, argument);
	}

	/// <summary>Sends packet 0xC4 with the ids of the live item nodes of the inventory list (up to 30, the rest -1).
	/// The original has no bound and would overrun its frame past 30 ids; the inventory pointer is not checked.</summary>
	[Original(0x0068FBF4)]
	public static void SendInventoryItemIds(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		Span<byte> packet = stackalloc byte[0x7C];
		packet.Fill(0xFF);
		packet[0] = 0xC4;
		packet[1] = 0x1F;
		int write = 4;
		uint node = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(player + InventoryOffset) + 0x1C4) + 0x18);
		for (; node != 0; node = memory.ReadUInt32(node + 0x10))
		{
			if (memory.ReadUInt32(node + 4) != memory.ReadUInt32(ItemNodeClassGlobal) || !host.AllParentsLive(node))
				continue;
			uint item = host.GetEntryItemObject(node);
			if (item == 0)
				continue;
			uint id = memory.ReadUInt32(item + 0xD8);
			if (id == 0xFFFFFFFF)
				continue;
			if (write < packet.Length)
				BinaryPrimitives.WriteUInt32LittleEndian(packet[write..], id);
			write += 4;
		}

		host.SendPacket(packet);
	}

	/// <summary>Sets status entries 5, 0x2C and 0x3B for the slot word at +0x390, then plays sound 0xA8 at the position for the local player.</summary>
	[Original(0x0068FD14)]
	public static void ApplyStatusEntries(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint slot = memory.ReadUInt16(player + 0x390);
		host.SetStatusEntry(player + 0x394, slot, 5);
		host.SetStatusEntry(player + 0x394, slot, 0x2C);
		host.SetStatusEntry(player + 0x394, slot, 0x3B);
		if (host.IsLocalPlayer(player))
			host.PlaySound(0xA8, player + 0x38);
	}

	/// <summary>Runs <see cref="RestoreStoredFrameAndClearState"/> on the player given as the cdecl argument.</summary>
	[Original(0x0068FD68)]
	public static void RestoreStoredFrameAndClearStateOf(uint player, INativeMemory memory, IPlayerGearNativeHost host) =>
		RestoreStoredFrameAndClearState(player, memory, host);

	private static void ClearActionState(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		host.CallVirtual(player, Slot(memory, player, 0xE4));
		uint state = memory.ReadUInt32(player + StateFlagsOffset);
		uint gear = memory.ReadUInt32(player + GearFlagsOffset);
		memory.WriteUInt32(player + StateFlagsOffset, state & 0xFFFFF1FFu);
		memory.WriteUInt32(player + GearFlagsOffset, gear & 0xFFFFFFFEu);
	}

	/// <summary>Applies the stored frame, runs vtable slot 0xE4 and clears state bits 0x0E00 and gear flag 1.</summary>
	[Original(0x0068FD74)]
	public static void RestoreStoredFrameAndClearState(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		ApplyStoredFrame(player, memory, host);
		ClearActionState(player, memory, host);
	}

	/// <summary>Sets the frame from the word at +0x2BC and copies the word at +0x2BE to +0x336.</summary>
	[Original(0x0068FDA4)]
	public static void ApplyStoredFrame(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		host.SetFrame(player, (short)memory.ReadUInt16(player + 0x2BC));
		memory.WriteUInt16(player + 0x336, memory.ReadUInt16(player + 0x2BE));
	}

	/// <summary>Clears state bit 0x800, then runs <see cref="ApplyScaledFrame"/>.</summary>
	[Original(0x0068FDC8)]
	public static void ClearStateBitAndApplyScaledFrame(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		memory.WriteUInt32(player + StateFlagsOffset, memory.ReadUInt32(player + StateFlagsOffset) & 0xFFFFF7FFu);
		ApplyScaledFrame(player, memory, host);
	}

	/// <summary>Applies the stored frame, except that an actionable player outside battle mode whose control word is not 3 gets half the frame (rounded toward zero)
	/// and no +0x336 copy, unless the global at 0x00A95624 is 1.</summary>
	[Original(0x0068FDDC)]
	public static void ApplyScaledFrame(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (memory.ReadUInt32(FullFrameGlobal) != 1 && host.CanUseActionMode(player) && !host.IsBattleModeActive()
			&& (short)memory.ReadUInt16(player + ControlWordOffset) != 3)
		{
			int frame = (short)memory.ReadUInt16(player + 0x2BC);
			host.SetFrame(player, (short)((frame + (int)((uint)frame >> 31)) >> 1));
			return;
		}

		host.SetFrame(player, (short)memory.ReadUInt16(player + 0x2BC));
		memory.WriteUInt16(player + 0x336, memory.ReadUInt16(player + 0x2BE));
	}

	private static uint TickWhenFree(uint player, IPlayerGearNativeHost host, Func<uint, uint> tick) =>
		!host.CanUseActionMode(player) || host.HasForceLockout(player) ? 0 : tick(player);

	/// <summary>Runs the poison tick when the player can act and has no force lockout; otherwise returns 0.</summary>
	[Original(0x0068FE48)]
	public static uint TickPoisonWhenFree(uint player, IPlayerGearNativeHost host) => TickWhenFree(player, host, host.TickPoison);

	/// <summary>Runs the paralysis or shock tick when the player can act and has no force lockout; otherwise returns 0.</summary>
	[Original(0x0068FE70)]
	public static uint TickParalysisWhenFree(uint player, IPlayerGearNativeHost host) => TickWhenFree(player, host, host.TickParalysisOrShock);

	/// <summary>Runs the freeze tick when the player can act and has no force lockout; otherwise returns 0.</summary>
	[Original(0x0068FE98)]
	public static uint TickFreezeWhenFree(uint player, IPlayerGearNativeHost host) => TickWhenFree(player, host, host.TickFreeze);

	/// <summary>Runs the confuse tick when the player can act and has no force lockout; otherwise returns 0.</summary>
	[Original(0x0068FEC0)]
	public static uint TickConfuseWhenFree(uint player, IPlayerGearNativeHost host) => TickWhenFree(player, host, host.TickConfuse);

	/// <summary>Runs the slow tick when the player can act and has no force lockout; otherwise returns 0.</summary>
	[Original(0x0068FEE8)]
	public static uint TickSlowWhenFree(uint player, IPlayerGearNativeHost host) => TickWhenFree(player, host, host.TickSlow);

	/// <summary>Runs the bind or shock tick when the player can act and has no force lockout; otherwise returns 0.</summary>
	[Original(0x0068FF10)]
	public static uint TickBindWhenFree(uint player, IPlayerGearNativeHost host) => TickWhenFree(player, host, host.TickBindOrShock);

	/// <summary>Runs the attack power buff tick when the player can act; otherwise returns 0.</summary>
	[Original(0x0068FF38)]
	public static uint TickAtpBuffWhenActionable(uint player, IPlayerGearNativeHost host) =>
		host.CanUseActionMode(player) ? host.TickAtpBuff(player) : 0;

	/// <summary>Runs the defense power buff tick when the player can act; otherwise returns 0.</summary>
	[Original(0x0068FF54)]
	public static uint TickDfpBuffWhenActionable(uint player, IPlayerGearNativeHost host) =>
		host.CanUseActionMode(player) ? host.TickDfpBuff(player) : 0;

	private static bool SuppressesPackets(uint player, INativeMemory memory) =>
		player != 0 && (short)memory.ReadUInt16(player + ControlWordOffset) == 2;

	/// <summary>Sends packet 0x0C (size 3) with the player id and the two arguments unless the control word is 2; a null player reads its id at address 0x1C.</summary>
	[Original(0x0068FF70)]
	public static void SendPairPacket(uint player, uint first, uint second, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (SuppressesPackets(player, memory))
			return;
		Span<byte> packet = stackalloc byte[12];
		packet[0] = 0x0C;
		packet[1] = 3;
		BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], memory.ReadUInt16(player + PlayerIdOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(packet[4..], first);
		BinaryPrimitives.WriteUInt32LittleEndian(packet[8..], second);
		host.SendPacket(packet);
	}

	private static void SendIdPacket(uint player, byte command, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (SuppressesPackets(player, memory))
			return;
		Span<byte> packet = stackalloc byte[4];
		packet[0] = command;
		packet[1] = 1;
		BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], memory.ReadUInt16(player + PlayerIdOffset));
		host.SendPacket(packet);
	}

	/// <summary>Validates a received record built from the first dword of <paramref name="message"/> and returns the player its id word names, or 0.</summary>
	private static uint ReceivedPlayer(uint message, byte command, INativeMemory memory, IPlayerGearNativeHost host)
	{
		Span<byte> record = stackalloc byte[4];
		record[0] = command;
		record[1] = 1;
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(message));
		return host.ValidateSubcommand(record) ? host.GetPlayerBySlot(BinaryPrimitives.ReadUInt16LittleEndian(record[2..])) : 0;
	}

	/// <summary>Applies a received pair command (0x0C, size 3) to the player its id names.</summary>
	[Original(0x00690018)]
	public static void ReceivePairCommand(uint message, INativeMemory memory, IPlayerGearNativeHost host)
	{
		Span<byte> record = stackalloc byte[12];
		record[0] = 0x0C;
		record[1] = 3;
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(message));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(message + 4));
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], memory.ReadUInt32(message + 8));
		if (!host.ValidateSubcommand(record))
			return;
		uint player = host.GetPlayerBySlot(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
		if (player != 0)
			host.ApplyReceivedPair(player, BinaryPrimitives.ReadUInt32LittleEndian(record[4..]), BinaryPrimitives.ReadUInt32LittleEndian(record[8..]));
	}

	/// <summary>Runs vtable slot 0xD0 of the player a received command 0x0E names.</summary>
	[Original(0x006902C0)]
	public static void ReceiveVirtualCommand(uint message, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint player = ReceivedPlayer(message, 0x0E, memory, host);
		if (player != 0)
			host.CallVirtual(player, Slot(memory, player, 0xD0));
	}

	/// <summary>Stores the float at +0xD0 (scaled by the constant at 0x0093C710 while <see cref="IsStateBit8Active"/>) and sets bit 0x100 at +0xB0.</summary>
	[Original(0x00690300)]
	public static void SetMotionScale(uint player, float value, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (IsStateBit8Active(player, memory, host) != 0)
			value = (float)((double)value * BitConverter.UInt32BitsToSingle(memory.ReadUInt32(MotionScaleConstant)));
		memory.WriteUInt32(player + 0xD0, BitConverter.SingleToUInt32Bits(value));
		memory.WriteUInt32(player + 0xB0, memory.ReadUInt32(player + 0xB0) | 0x100u);
	}

	/// <summary>Returns state bit 8 when the player can act, else 0.</summary>
	[Original(0x00690344)]
	public static uint IsStateBit8Active(uint player, INativeMemory memory, IPlayerGearNativeHost host) =>
		host.CanUseActionMode(player) ? memory.ReadUInt32(player + StateFlagsOffset) & 8 : 0;

	/// <summary>Runs <see cref="RestoreStoredFrameAndClearState"/> on the player a received command 0x31 names.</summary>
	[Original(0x00690360)]
	public static void ReceiveRestoreFrameCommand(uint message, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint player = ReceivedPlayer(message, 0x31, memory, host);
		if (player != 0)
			RestoreStoredFrameAndClearState(player, memory, host);
	}

	/// <summary>Restores the stored frame and clears the action state of each of the first four players whose control word is 3.</summary>
	[Original(0x006903A0)]
	public static void RestoreStoredFrameForAlternatePlayers(INativeMemory memory, IPlayerGearNativeHost host)
	{
		for (uint index = 0; index < 4; index++)
		{
			uint player = memory.ReadUInt32(PlayerTableGlobal + index * 4);
			if (player == 0 || (short)memory.ReadUInt16(player + ControlWordOffset) != 3)
				continue;
			ApplyStoredFrame(player, memory, host);
			ClearActionState(player, memory, host);
		}
	}

	/// <summary>Sends packet 0xA1 with the player id unless the control word is 2.</summary>
	[Original(0x006903FC)]
	public static void SendScaledFramePacket(uint player, INativeMemory memory, IPlayerGearNativeHost host) => SendIdPacket(player, 0xA1, memory, host);

	/// <summary>Runs <see cref="RestoreScaledFrameAndClearState"/> on the player a received command 0xA1 names.</summary>
	[Original(0x0069042C)]
	public static void ReceiveScaledFrameCommand(uint message, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint player = ReceivedPlayer(message, 0xA1, memory, host);
		if (player != 0)
			RestoreScaledFrameAndClearState(player, memory, host);
	}

	/// <summary>Applies the scaled frame, runs vtable slot 0xE4 and clears state bits 0x0E00 and gear flag 1.</summary>
	[Original(0x0069046C)]
	public static void RestoreScaledFrameAndClearState(uint player, INativeMemory memory, IPlayerGearNativeHost host)
	{
		ApplyScaledFrame(player, memory, host);
		ClearActionState(player, memory, host);
	}

	/// <summary>When the command pair checks out, plays the player's command sound through <see cref="PlayLocalSound"/>.</summary>
	[Original(0x0069049C)]
	public static void PlayCommandSound(uint player, uint first, uint second, INativeMemory memory, IPlayerGearNativeHost host)
	{
		if (host.CheckCommandPair(player, first, second))
			PlayLocalSound(player, host.GetCommandSound(player), host);
	}

	/// <summary>Plays the sound at the player's position (+0x38) when it is the local player.</summary>
	[Original(0x006904CC)]
	public static void PlayLocalSound(uint player, uint sound, IPlayerGearNativeHost host)
	{
		if (host.IsLocalPlayer(player))
			host.PlaySound(sound, player + 0x38);
	}

	/// <summary>Sets bit 1 of the flag block at +0x714.</summary>
	[Original(0x006904F4)]
	public static void SetFlagBlockBit1(uint player, INativeMemory memory) =>
		memory.WriteUInt32(player + 0x714, memory.ReadUInt32(player + 0x714) | 2u);

	/// <summary>Clears bit 1 of the flag block at +0x714.</summary>
	[Original(0x00690504)]
	public static void ClearFlagBlockBit1(uint player, INativeMemory memory) =>
		memory.WriteUInt32(player + 0x714, memory.ReadUInt32(player + 0x714) & 0xFFFFFFFDu);

	/// <summary>Raises the flag block at +0x714.</summary>
	[Original(0x00690514)]
	public static void RaiseFlagBlock(uint player, IPlayerGearNativeHost host) => host.RaiseFlagBlock(player + 0x714);

	/// <summary>Lowers the flag block at +0x714.</summary>
	[Original(0x00690520)]
	public static void LowerFlagBlock(uint player, IPlayerGearNativeHost host) => host.LowerFlagBlock(player + 0x714);

	/// <summary>Returns the dword at +0x8FC (set by <see cref="EnterHeldMode"/>, cleared by <see cref="LeaveHeldMode"/>).</summary>
	[Original(0x0069052C)]
	public static uint IsHeldMode(uint player, INativeMemory memory) => memory.ReadUInt32(player + 0x8FC);

	/// <summary>Sends packet 0x1B with the player id unless the control word is 2.</summary>
	[Original(0x00690534)]
	public static void SendEnterHeldModePacket(uint player, INativeMemory memory, IPlayerGearNativeHost host) => SendIdPacket(player, 0x1B, memory, host);

	/// <summary>Runs <see cref="EnterHeldMode"/> on the player a received command 0x1B names.</summary>
	[Original(0x00690564)]
	public static void ReceiveEnterHeldModeCommand(uint message, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint player = ReceivedPlayer(message, 0x1B, memory, host);
		if (player != 0)
			EnterHeldMode(player, memory);
	}

	/// <summary>Sets the action word at +0x770 to 0x6043 (control word 3) or 0x2003 and the held flag at +0x8FC to 1.</summary>
	[Original(0x006905A4)]
	public static void EnterHeldMode(uint player, INativeMemory memory)
	{
		memory.WriteUInt32(player + 0x770, (short)memory.ReadUInt16(player + ControlWordOffset) == 3 ? 0x6043u : 0x2003u);
		memory.WriteUInt32(player + 0x8FC, 1);
	}

	/// <summary>Sends packet 0x1C with the player id unless the control word is 2.</summary>
	[Original(0x006905D4)]
	public static void SendLeaveHeldModePacket(uint player, INativeMemory memory, IPlayerGearNativeHost host) => SendIdPacket(player, 0x1C, memory, host);

	/// <summary>Runs <see cref="LeaveHeldMode"/> on the player a received command 0x1C names.</summary>
	[Original(0x00690604)]
	public static void ReceiveLeaveHeldModeCommand(uint message, INativeMemory memory, IPlayerGearNativeHost host)
	{
		uint player = ReceivedPlayer(message, 0x1C, memory, host);
		if (player != 0)
			LeaveHeldMode(player, memory);
	}

	/// <summary>Sets the action word at +0x770 to 0x604B (control word 3) or 0x200B and clears the held flag at +0x8FC.</summary>
	[Original(0x00690644)]
	public static void LeaveHeldMode(uint player, INativeMemory memory)
	{
		memory.WriteUInt32(player + 0x770, (short)memory.ReadUInt16(player + ControlWordOffset) == 3 ? 0x604Bu : 0x200Bu);
		memory.WriteUInt32(player + 0x8FC, 0);
	}
}
