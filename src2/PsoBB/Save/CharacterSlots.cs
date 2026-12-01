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
}
