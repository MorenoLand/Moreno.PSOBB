using System.Buffers.Binary;

namespace PsoBB.Save;

/// <summary>
/// Small accessors of the character save slots in the load buffer (<see cref="CharacterSaveLoad.LoadBuffer"/>, one
/// <see cref="CharacterSave.SlotLength"/>-byte record per slot) and of the working system record.
/// </summary>
public static class CharacterSlots
{
	/// <summary>The offset of a slot's in-use word.</summary>
	public const int SlotUsedOffset = 0x4E4;

	/// <summary>Bytes per inventory entry.</summary>
	public const int InventoryEntryLength = 0x1C;

	/// <summary>Entries an inventory holds.</summary>
	public const int InventoryCapacity = 30;

	/// <summary>Bytes of an item's fields.</summary>
	public const int ItemLength = 20;

	/// <summary>The offset of the save counter in the load buffer.</summary>
	public const int SaveCountOffset = 0xBA9C;

	/// <summary>The offset of the word a seal clears.</summary>
	public const int SealClearOffset = 0xBAA0;

	/// <summary>The equipped bit of an inventory entry's flags.</summary>
	public const uint EquippedFlag = 8;

	/// <summary>
	/// 0x006C1A08: clears the equipped bit of every unit (item bytes 1, 3) among the inventory's entries, whose count is
	/// the first byte; each 0x1C-byte entry from +4 has its flags at +4 and item bytes at +8.
	/// </summary>
	[Original(0x006C1A08)]
	public static void ClearUnitEquipFlags(Span<byte> inventory)
	{
		int count = inventory[0];
		for (int index = 0; index < count; index++)
		{
			int entry = 4 + index * InventoryEntryLength;
			if (inventory[entry + 8] == 1 && inventory[entry + 9] == 3)
			{
				Span<byte> flags = inventory.Slice(entry + 4, 4);
				BinaryPrimitives.WriteUInt32LittleEndian(flags, BinaryPrimitives.ReadUInt32LittleEndian(flags) & ~EquippedFlag);
			}
		}
	}

	/// <summary>
	/// 0x006C1A5C: the address of the current slot's (<see cref="CharacterSaveLoad.Slot"/>) system chunk in the buffer at
	/// <paramref name="buffer"/>.
	/// </summary>
	[Original(0x006C1A5C)]
	public static uint SystemChunkAddress(uint buffer) =>
		unchecked(buffer + (uint)(CharacterSaveLoad.Slot * CharacterSave.SlotLength) + (uint)CharacterSaveLoad.SystemChunkOffset);

	/// <summary>0x006C1A70: the time word at <see cref="SystemSave.TimeOffset"/> of the save block (<see cref="SystemSave.SaveBlock"/>).</summary>
	/// <exception cref="InvalidOperationException">The save block is not attached.</exception>
	[Original(0x006C1A70)]
	public static int SaveTime()
	{
		byte[] block = SystemSave.SaveBlock ?? throw new InvalidOperationException("The save block is not attached.");
		return BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(SystemSave.TimeOffset));
	}

	/// <summary>0x006C1BA4: whether the load buffer is attached and <paramref name="slot"/>'s in-use word is set.</summary>
	[Original(0x006C1BA4)]
	public static bool IsSlotUsed(int slot)
	{
		byte[]? buffer = CharacterSaveLoad.LoadBuffer;
		return buffer is not null && BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(slot * CharacterSave.SlotLength + SlotUsedOffset)) != 0;
	}

	/// <summary>0x006C1EDC: the system record's word at +4, or zero when none is attached.</summary>
	[Original(0x006C1EDC)]
	public static int SystemWord4()
	{
		byte[]? record = CharacterSaveLoad.SystemRecord;
		return record is null ? 0 : BinaryPrimitives.ReadInt32LittleEndian(record.AsSpan(4));
	}

	/// <summary>0x006C1EEC: increments and returns the system record's counter at +0x14, or zero when none is attached.</summary>
	[Original(0x006C1EEC)]
	public static int NextSystemSerial()
	{
		byte[]? record = CharacterSaveLoad.SystemRecord;
		if (record is null)
		{
			return 0;
		}
		int serial = unchecked(BinaryPrimitives.ReadInt32LittleEndian(record.AsSpan(0x14)) + 1);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(0x14), serial);
		return serial;
	}

	/// <summary>0x006C26E4: increments the load buffer's save counter at <see cref="SaveCountOffset"/>, when it is attached.</summary>
	[Original(0x006C26E4)]
	public static void IncrementSaveCount()
	{
		byte[]? buffer = CharacterSaveLoad.LoadBuffer;
		if (buffer is null)
		{
			return;
		}
		Span<byte> count = buffer.AsSpan(SaveCountOffset, 4);
		BinaryPrimitives.WriteInt32LittleEndian(count, unchecked(BinaryPrimitives.ReadInt32LittleEndian(count) + 1));
	}

	/// <summary>
	/// 0x006C26FC: seals a character image: clears the checksum at +0 and the word at <see cref="SealClearOffset"/>,
	/// then stores the <see cref="SaveChecksum.Crc32"/> of all <see cref="CharacterSaveLoad.SaveLength"/> bytes at +0.
	/// </summary>
	[Original(0x006C26FC)]
	public static void Seal(Span<byte> image)
	{
		BinaryPrimitives.WriteInt32LittleEndian(image, 0);
		BinaryPrimitives.WriteInt32LittleEndian(image[SealClearOffset..], 0);
		BinaryPrimitives.WriteUInt32LittleEndian(image, SaveChecksum.Crc32(image[..CharacterSaveLoad.SaveLength]));
	}

	/// <summary>0x006C4344: the system record's halfword at +0x27C0, or zero when none is attached.</summary>
	[Original(0x006C4344)]
	public static int SystemHalf27C0() => SystemHalf(0x27C0);

	/// <summary>0x006C4358: the system record's halfword at +0x27C2, or zero when none is attached.</summary>
	[Original(0x006C4358)]
	public static int SystemHalf27C2() => SystemHalf(0x27C2);

	/// <summary>0x006C436C: the system record's halfword at +0x27C4, or zero when none is attached.</summary>
	[Original(0x006C436C)]
	public static int SystemHalf27C4() => SystemHalf(0x27C4);

	/// <summary>0x006C4380: the system record's halfword at +0x27C6, or zero when none is attached.</summary>
	[Original(0x006C4380)]
	public static int SystemHalf27C6() => SystemHalf(0x27C6);

	/// <summary>0x006C4394: the system record's halfword at +0x27C8, or zero when none is attached.</summary>
	[Original(0x006C4394)]
	public static int SystemHalf27C8() => SystemHalf(0x27C8);

	/// <summary>0x006C43A8: the system record's halfword at +0x29AC, or zero when none is attached.</summary>
	[Original(0x006C43A8)]
	public static int SystemHalf29AC() => SystemHalf(0x29AC);

	/// <summary>0x006C43BC: the system record's halfword at +0x29AE, or zero when none is attached.</summary>
	[Original(0x006C43BC)]
	public static int SystemHalf29AE() => SystemHalf(0x29AE);

	/// <summary>0x006C43D0: the system record's halfword at +0x29B0, or zero when none is attached.</summary>
	[Original(0x006C43D0)]
	public static int SystemHalf29B0() => SystemHalf(0x29B0);

	/// <summary>0x006C43E4: the system record's halfword at +0x29B2, or zero when none is attached.</summary>
	[Original(0x006C43E4)]
	public static int SystemHalf29B2() => SystemHalf(0x29B2);

	/// <summary>
	/// 0x006C43F8: adds <paramref name="item"/> to the player record's inventory (<see cref="AddInventoryItem"/>) when the
	/// record is attached.
	/// </summary>
	/// <returns>1 when the record is attached, otherwise zero.</returns>
	[Original(0x006C43F8)]
	public static int AddItem(ReadOnlySpan<byte> item)
	{
		byte[]? record = CharacterSaveLoad.PlayerRecord;
		if (record is null)
		{
			return 0;
		}
		AddInventoryItem(record, item);
		return 1;
	}

	/// <summary>
	/// 0x006C4414: appends an entry to an inventory of fewer than <see cref="InventoryCapacity"/> entries: its +0 byte
	/// cleared, +1 set to 0xFF, flags at +4 cleared, the 20-byte item at +8 reset (<see cref="CharacterSaveFixup.ClearItem"/>)
	/// and then copied from <paramref name="item"/>, and the count incremented.
	/// </summary>
	/// <returns>1 when added, zero when the inventory is full.</returns>
	[Original(0x006C4414)]
	public static int AddInventoryItem(Span<byte> inventory, ReadOnlySpan<byte> item)
	{
		int count = inventory[0];
		if (count >= InventoryCapacity)
		{
			return 0;
		}
		Span<byte> entry = inventory.Slice(4 + count * InventoryEntryLength, InventoryEntryLength);
		entry[1] = 0xFF;
		entry[0] = 0;
		BinaryPrimitives.WriteInt32LittleEndian(entry[4..], 0);
		CharacterSaveFixup.ClearItem(entry[8..]);
		item[..ItemLength].CopyTo(entry[8..]);
		inventory[0] = unchecked((byte)(count + 1));
		return 1;
	}

	/// <summary>The first float <see cref="ResetFloats"/> sets, at <c>0x00A95D9C</c>.</summary>
	[OriginalGlobal(0x00A95D9C)]
	public static float FloatA95D9C { get; set; }

	/// <summary>The second float <see cref="ResetFloats"/> sets, at <c>0x00A95DA0</c>.</summary>
	[OriginalGlobal(0x00A95DA0)]
	public static float FloatA95DA0 { get; set; }

	/// <summary>The third float <see cref="ResetFloats"/> sets, at <c>0x00A95DA4</c>.</summary>
	[OriginalGlobal(0x00A95DA4)]
	public static float FloatA95DA4 { get; set; }

	/// <summary>The slot info's stats pointer at <c>0x00A95E30</c>, as an offset into <see cref="CharacterSaveLoad.LoadBuffer"/>.</summary>
	[OriginalGlobal(0x00A95E30)]
	public static int InfoStats { get; set; }

	/// <summary>The slot info's name pointer at <c>0x00A95E34</c>, as an offset into <see cref="CharacterSaveLoad.LoadBuffer"/>.</summary>
	[OriginalGlobal(0x00A95E34)]
	public static int InfoName { get; set; }

	/// <summary>The slot info's level word at <c>0x00A95E38</c>.</summary>
	[OriginalGlobal(0x00A95E38)]
	public static uint InfoLevel { get; set; }

	/// <summary>The slot info's word at <c>0x00A95E3C</c>, cleared by <see cref="LoadSlotInfo"/>.</summary>
	[OriginalGlobal(0x00A95E3C)]
	public static uint InfoWord { get; set; }

	/// <summary>0x006C452C: sets the three floats at <c>0x00A95D9C</c> to 1.0, 8.0 and 1.5.</summary>
	[Original(0x006C452C)]
	public static void ResetFloats()
	{
		FloatA95D9C = 1.0f;
		FloatA95DA0 = 8.0f;
		FloatA95DA4 = 1.5f;
	}

	/// <summary>The first float <see cref="ResetFloatsA95E7C"/> sets, at <c>0x00A95E7C</c>.</summary>
	[OriginalGlobal(0x00A95E7C)]
	public static float FloatA95E7C { get; set; }

	/// <summary>The second float <see cref="ResetFloatsA95E7C"/> sets, at <c>0x00A95E80</c>.</summary>
	[OriginalGlobal(0x00A95E80)]
	public static float FloatA95E80 { get; set; }

	/// <summary>The third float <see cref="ResetFloatsA95E7C"/> sets, at <c>0x00A95E84</c>.</summary>
	[OriginalGlobal(0x00A95E84)]
	public static float FloatA95E84 { get; set; }

	/// <summary>The first float <see cref="ResetFloatsA95E8C"/> sets, at <c>0x00A95E8C</c>.</summary>
	[OriginalGlobal(0x00A95E8C)]
	public static float FloatA95E8C { get; set; }

	/// <summary>The second float <see cref="ResetFloatsA95E8C"/> sets, at <c>0x00A95E90</c>.</summary>
	[OriginalGlobal(0x00A95E90)]
	public static float FloatA95E90 { get; set; }

	/// <summary>The third float <see cref="ResetFloatsA95E8C"/> sets, at <c>0x00A95E94</c>.</summary>
	[OriginalGlobal(0x00A95E94)]
	public static float FloatA95E94 { get; set; }

	/// <summary>0x006C829C: sets the three floats at <c>0x00A95E7C</c> to 1.0, 8.0 and 1.5.</summary>
	[Original(0x006C829C)]
	public static void ResetFloatsA95E7C()
	{
		FloatA95E7C = 1.0f;
		FloatA95E80 = 8.0f;
		FloatA95E84 = 1.5f;
	}

	/// <summary>0x006C87C8: sets the three floats at <c>0x00A95E8C</c> to 1.0, 8.0 and 1.5.</summary>
	[Original(0x006C87C8)]
	public static void ResetFloatsA95E8C()
	{
		FloatA95E8C = 1.0f;
		FloatA95E90 = 8.0f;
		FloatA95E94 = 1.5f;
	}

	/// <summary>
	/// 0x006C44D0: when <paramref name="slot"/>'s in-use word (<see cref="SlotUsedOffset"/>) is set, fills the slot info
	/// at <c>0x00A95E30</c>: the word at +0x3C cleared, the stats at record +0x370 and the name at record +0x3C0 (the
	/// record starting 4 bytes into the slot) and the level word at slot +0x368.
	/// </summary>
	/// <returns><see langword="true"/> where the original returns the info's address, <see langword="false"/> for zero.</returns>
	/// <exception cref="InvalidOperationException">The load buffer is not attached.</exception>
	[Original(0x006C44D0)]
	public static bool LoadSlotInfo(int slot)
	{
		byte[] buffer = CharacterSaveLoad.LoadBuffer ?? throw new InvalidOperationException("The character load buffer is not attached.");
		int offset = unchecked(slot * CharacterSave.SlotLength);
		if (BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(offset + SlotUsedOffset)) == 0)
		{
			return false;
		}
		InfoWord = 0;
		int record = offset + 4;
		InfoStats = record + 0x370;
		InfoLevel = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(offset + 0x368));
		InfoName = record + 0x3C0;
		return true;
	}

	/// <summary>0x006C42D8: drops the asynchronous read buffer (<see cref="CharacterSaveLoad.ReadBuffer"/>).</summary>
	/// <returns>1 when one was attached, otherwise zero.</returns>
	[Original(0x006C42D8)]
	public static int ReleaseReadBuffer()
	{
		if (CharacterSaveLoad.ReadBuffer is null)
		{
			return 0;
		}
		CharacterSaveLoad.ReadBuffer = null;
		return 1;
	}

	/// <summary>0x006C42FC: drops the guild load buffer (<see cref="GuildSave.LoadBuffer"/>).</summary>
	/// <returns>1 when one was attached, otherwise zero.</returns>
	[Original(0x006C42FC)]
	public static int ReleaseGuildBuffer()
	{
		if (GuildSave.LoadBuffer is null)
		{
			return 0;
		}
		GuildSave.LoadBuffer = null;
		return 1;
	}

	/// <summary>0x006C4320: drops the system load buffer (<see cref="SystemSave.LoadBuffer"/>).</summary>
	/// <returns>1 when one was attached, otherwise zero.</returns>
	[Original(0x006C4320)]
	public static int ReleaseSystemBuffer()
	{
		if (SystemSave.LoadBuffer is null)
		{
			return 0;
		}
		SystemSave.LoadBuffer = null;
		return 1;
	}

	/// <summary>
	/// 0x006C29A0: runs <paramref name="pump"/> (0x006FFA24), then seals and writes the system block
	/// (<see cref="SealSystemBlock"/>) when both the save block and the system load buffer are attached.
	/// </summary>
	/// <returns>1 when sealed, otherwise zero.</returns>
	/// <exception cref="ArgumentNullException">A callback is null.</exception>
	[Original(0x006C29A0)]
	public static int SaveSystemBlock(Action pump, Action write)
	{
		ArgumentNullException.ThrowIfNull(pump);
		ArgumentNullException.ThrowIfNull(write);
		pump();
		if (SystemSave.SaveBlock is null || SystemSave.LoadBuffer is null)
		{
			return 0;
		}
		SealSystemBlock(write);
		return 1;
	}

	/// <summary>
	/// 0x006C29C8: clears the save block's checksum at +0, stores the CRC-32 (<see cref="SaveChecksum.Crc32"/>) of its first
	/// <see cref="SystemSave.SaveLength"/> bytes there and runs <paramref name="write"/> (0x006C2A7C).
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="write"/> is null.</exception>
	/// <exception cref="InvalidOperationException">The save block is not attached.</exception>
	[Original(0x006C29C8)]
	public static void SealSystemBlock(Action write)
	{
		ArgumentNullException.ThrowIfNull(write);
		byte[] block = SystemSave.SaveBlock ?? throw new InvalidOperationException("The system save block is not attached.");
		BinaryPrimitives.WriteUInt32LittleEndian(block, 0);
		BinaryPrimitives.WriteUInt32LittleEndian(block, SaveChecksum.Crc32(block.AsSpan(0, SystemSave.SaveLength)));
		write();
	}

	/// <summary>
	/// 0x006C7950: when no system load buffer (<see cref="SystemSave.LoadBuffer"/>) is attached, allocates one of
	/// <see cref="SystemSave.LoadPages"/> 0x4000-byte pages, zeroed.
	/// </summary>
	/// <returns>1 when allocated, zero when one was already attached.</returns>
	[Original(0x006C7950)]
	public static int AllocateSystemBuffer()
	{
		if (SystemSave.LoadBuffer is not null)
		{
			return 0;
		}
		SystemSave.LoadBuffer = new byte[unchecked(SystemSave.LoadPages << SystemSave.PageShift)];
		return 1;
	}

	/// <summary>
	/// 0x006C7988: when no guild load buffer (<see cref="GuildSave.LoadBuffer"/>) is attached, allocates one of
	/// <see cref="GuildSave.LoadPages"/> 0x4000-byte pages, zeroed.
	/// </summary>
	/// <returns>1 when allocated, zero when one was already attached.</returns>
	[Original(0x006C7988)]
	public static int AllocateGuildBuffer()
	{
		if (GuildSave.LoadBuffer is not null)
		{
			return 0;
		}
		GuildSave.LoadBuffer = new byte[unchecked(GuildSave.LoadPages << SystemSave.PageShift)];
		return 1;
	}

	/// <summary>
	/// 0x006C79C0: when no asynchronous read buffer (<see cref="CharacterSaveLoad.ReadBuffer"/>) is attached, allocates one of
	/// <see cref="CharacterSaveLoad.LoadPages"/> 0x4000-byte pages, zeroed.
	/// </summary>
	/// <returns>1 when allocated, zero when one was already attached.</returns>
	[Original(0x006C79C0)]
	public static int AllocateReadBuffer()
	{
		if (CharacterSaveLoad.ReadBuffer is not null)
		{
			return 0;
		}
		CharacterSaveLoad.ReadBuffer = new byte[unchecked(CharacterSaveLoad.LoadPages << SystemSave.PageShift)];
		return 1;
	}

	/// <summary>The bytes of the guild save block <see cref="ClearGuildBlock"/> clears.</summary>
	public const int GuildBlockLength = 0xD590;

	/// <summary>0x006C78A0: zeroes the first <see cref="GuildBlockLength"/> bytes of the guild save block (<see cref="GuildSave.SaveBlock"/>).</summary>
	/// <exception cref="InvalidOperationException">The guild save block is not attached.</exception>
	[Original(0x006C78A0)]
	public static void ClearGuildBlock()
	{
		byte[] block = GuildSave.SaveBlock ?? throw new InvalidOperationException("The guild save block is not attached.");
		block.AsSpan(0, GuildBlockLength).Clear();
	}

	/// <summary>
	/// 0x006C79F8: when the character load buffer is attached, zeroes its first 0xBAA4 bytes, the player record's first
	/// 0x4DC and the system record's first 0x29C8.
	/// </summary>
	/// <exception cref="InvalidOperationException">The load buffer is attached but a record is not.</exception>
	[Original(0x006C79F8)]
	public static void ClearCharacterBuffers()
	{
		byte[]? buffer = CharacterSaveLoad.LoadBuffer;
		if (buffer is null)
		{
			return;
		}
		buffer.AsSpan(0, CharacterSaveLoad.SaveLength).Clear();
		(CharacterSaveLoad.PlayerRecord ?? throw new InvalidOperationException("The player record is not attached."))
			.AsSpan(0, CharacterSaveSlot.PlayerRecordLength).Clear();
		(CharacterSaveLoad.SystemRecord ?? throw new InvalidOperationException("The system record is not attached."))
			.AsSpan(0, CharacterSaveSlot.SystemRecordLength).Clear();
	}

	/// <summary>0x006C7A38: resets a nine-word index table: the word at +0x20 cleared and the eight words from +0 set to -1.</summary>
	[Original(0x006C7A38)]
	public static void ResetIndexTable(Span<byte> table)
	{
		BinaryPrimitives.WriteInt32LittleEndian(table[0x20..], 0);
		for (int offset = 0; offset < 0x20; offset += 4)
		{
			BinaryPrimitives.WriteInt32LittleEndian(table[offset..], -1);
		}
	}

	private static int SystemHalf(int offset)
	{
		byte[]? record = CharacterSaveLoad.SystemRecord;
		return record is null ? 0 : BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(offset));
	}
}
