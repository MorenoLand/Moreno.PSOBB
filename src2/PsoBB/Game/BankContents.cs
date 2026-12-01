using System.Buffers.Binary;
using PsoBB.Player;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// The bank contents at <c>0x00A95EE0</c>: an item count at +0, the meseta at +4 and 200 entries of 0x18 bytes from +8,
/// each a 20-byte item, an amount word at +0x14 and an in-use word at +0x16.
/// </summary>
public static class BankContents
{
	/// <summary>The offset of the first entry.</summary>
	public const int EntriesOffset = 8;

	/// <summary>The size of one entry.</summary>
	public const int EntrySize = 0x18;

	/// <summary>The number of entries.</summary>
	public const int Capacity = 200;

	/// <summary>The length of the contents block.</summary>
	public const int Length = EntriesOffset + EntrySize * Capacity;

	/// <summary>The offset of an entry's in-use word.</summary>
	public const int InUseOffset = 0x16;

	/// <summary>Gets or sets the contents at <c>0x00A95EE0</c>; <see langword="null"/> stands for the null pointer.</summary>
	[OriginalGlobal(0x00A95EE0)]
	public static byte[]? Contents { get; set; }

	/// <summary>Gets or sets the checksum of the last contents received, at <c>0x00A95EE4</c>.</summary>
	[OriginalGlobal(0x00A95EE4)]
	public static uint Checksum { get; set; }

	/// <summary>Gets or sets the word at <c>0x00A95EE8</c> that a received contents packet clears.</summary>
	[OriginalGlobal(0x00A95EE8)]
	public static int Awaiting { get; set; }

	/// <summary>0x006C8960: resets one entry (<see cref="CharacterSaveFixup.ClearItemBlockEntry"/>) and returns it.</summary>
	[Original(0x006C8960)]
	public static Span<byte> InitializeEntry(Span<byte> entry)
	{
		CharacterSaveFixup.ClearItemBlockEntry(entry);
		return entry;
	}

	/// <summary>
	/// 0x006C8970: returns whether any of the 200 entries with a non-zero in-use word holds the same kind of item as
	/// <paramref name="item"/> (<see cref="InventoryLookup.MatchItemDescriptor"/>).
	/// </summary>
	[Original(0x006C8970)]
	public static bool Contains(ReadOnlySpan<byte> contents, ReadOnlySpan<byte> item)
	{
		for (int index = 0; index < Capacity; index++)
		{
			ReadOnlySpan<byte> entry = contents.Slice(EntriesOffset + index * EntrySize, EntrySize);
			if (BinaryPrimitives.ReadInt16LittleEndian(entry[InUseOffset..]) != 0 && InventoryLookup.MatchItemDescriptor(item, entry))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>0x006C8AB4: the CRC-32 (0x7A61B4) of the count, the meseta and the first count entries.</summary>
	[Original(0x006C8AB4)]
	public static uint ComputeChecksum(ReadOnlySpan<byte> contents)
	{
		int count = BinaryPrimitives.ReadInt32LittleEndian(contents);
		return SaveChecksum.Crc32Length(contents, unchecked(count * EntrySize + EntriesOffset));
	}

	/// <summary>The offset in the system record (<see cref="CharacterSaveLoad.SystemRecord"/>) the contents are saved at.</summary>
	public const int RecordOffset = 0x21C;

	/// <summary>0x006C8CA8: copies the 20-byte <paramref name="item"/> into <paramref name="entry"/> and sets its amount and in-use words to 1.</summary>
	[Original(0x006C8CA8)]
	public static void StoreItem(Span<byte> entry, ReadOnlySpan<byte> item)
	{
		item[..InventoryLookup.DescriptorSize].CopyTo(entry);
		BinaryPrimitives.WriteUInt16LittleEndian(entry[0x14..], 1);
		BinaryPrimitives.WriteUInt16LittleEndian(entry[InUseOffset..], 1);
	}

	/// <summary>0x006C8DFC: copies the 20-byte item of <paramref name="entry"/> into <paramref name="destination"/>.</summary>
	[Original(0x006C8DFC)]
	public static void CopyItem(ReadOnlySpan<byte> entry, Span<byte> destination) =>
		entry[..InventoryLookup.DescriptorSize].CopyTo(destination);

	/// <summary>
	/// 0x006C8DB4: when the contents are allocated, copies them into the system record at <see cref="RecordOffset"/> and
	/// stores their <see cref="ComputeChecksum"/> in <see cref="Checksum"/>.
	/// </summary>
	/// <exception cref="InvalidOperationException">The contents are allocated and the system record is not.</exception>
	[Original(0x006C8DB4)]
	public static void SaveToRecord()
	{
		if (Contents is not { } contents)
		{
			return;
		}
		byte[] record = CharacterSaveLoad.GetSystemRecord() ?? throw new InvalidOperationException("The system record buffer is not attached.");
		contents.AsSpan(0, Length).CopyTo(record.AsSpan(RecordOffset));
		Checksum = ComputeChecksum(contents);
	}

	/// <summary>0x006DC1E4: whether the item stacks (<see cref="InventoryLookup.CanApplyDescriptorFlags"/>); an empty span stands for the null pointer and gives <see langword="false"/>.</summary>
	[Original(0x006DC1E4)]
	public static bool CanStack(ReadOnlySpan<byte> item) => !item.IsEmpty && InventoryLookup.CanApplyDescriptorFlags(item);

	/// <summary>0x005D6430: the most of one item a bank entry holds: 1 for an item that does not stack, 99 for tool 3/0x10 and 10 otherwise.</summary>
	[Original(0x005D6430)]
	public static int StackLimit(ReadOnlySpan<byte> item)
	{
		if (!InventoryLookup.CanApplyDescriptorFlags(item))
		{
			return 1;
		}
		return item[0] == 3 && item[1] == 0x10 ? 0x63 : 10;
	}

	/// <summary>
	/// 0x006C8ACC: deposits <paramref name="amount"/> of <paramref name="item"/>, stored as its base item
	/// (<see cref="InventoryLookup.BaseItem"/>) when <see cref="ItemKindTable"/> lists its kind. A stacking tool adds to
	/// the first in-use entry with the same first three bytes, or fills the first unused entry with that amount and counts
	/// it, without saving. Anything else, and a stacking tool with no unused entry, takes the first unused entry with an
	/// amount of 1 when the count is below 200, counts it and saves the contents (<see cref="SaveToRecord"/>).
	/// </summary>
	/// <returns><see langword="true"/> when the item was stored.</returns>
	/// <exception cref="InvalidOperationException">The contents are not allocated.</exception>
	[Original(0x006C8ACC)]
	public static bool Deposit(ReadOnlySpan<byte> item, int amount)
	{
		byte[] contents = Contents ?? throw new InvalidOperationException("The bank contents at 0x00A95EE0 are not allocated.");
		Span<byte> stored = stackalloc byte[InventoryLookup.DescriptorSize];
		if (ItemKindTable.Classify(ItemKindTable.GetInstance(), item) != 0)
		{
			InventoryLookup.BaseItem(stored, item);
		}
		else
		{
			item[..InventoryLookup.DescriptorSize].CopyTo(stored);
		}
		if (stored[0] == 3 && CanStack(stored))
		{
			for (int index = 0; index < Capacity; index++)
			{
				Span<byte> entry = Entry(contents, index);
				if (InUse(entry) && entry[..3].SequenceEqual(stored[..3]))
				{
					BinaryPrimitives.WriteUInt16LittleEndian(entry[0x14..], (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(entry[0x14..]) + amount));
					_ = StackLimit(entry);
					return true;
				}
			}
			for (int index = 0; index < Capacity; index++)
			{
				Span<byte> entry = Entry(contents, index);
				if (!InUse(entry))
				{
					StoreItem(entry, stored);
					BinaryPrimitives.WriteUInt16LittleEndian(entry[0x14..], (ushort)amount);
					BinaryPrimitives.WriteInt32LittleEndian(contents, BinaryPrimitives.ReadInt32LittleEndian(contents) + 1);
					return true;
				}
			}
		}
		if (BinaryPrimitives.ReadInt32LittleEndian(contents) > Capacity - 1)
		{
			return false;
		}
		for (int index = 0; index < Capacity; index++)
		{
			Span<byte> entry = Entry(contents, index);
			if (!InUse(entry))
			{
				StoreItem(entry, stored);
				BinaryPrimitives.WriteInt32LittleEndian(contents, BinaryPrimitives.ReadInt32LittleEndian(contents) + 1);
				SaveToRecord();
				return true;
			}
		}
		return false;
	}

	private static Span<byte> Entry(byte[] contents, int index) => contents.AsSpan(EntriesOffset + index * EntrySize, EntrySize);

	private static bool InUse(ReadOnlySpan<byte> entry) => BinaryPrimitives.ReadInt16LittleEndian(entry[InUseOffset..]) != 0;

	/// <summary>0x006C89B8: clears <see cref="Checksum"/> and <see cref="Awaiting"/> and frees the contents (0x857E98).</summary>
	[Original(0x006C89B8)]
	public static void Release()
	{
		Checksum = 0;
		Awaiting = 0;
		Contents = null;
	}

	/// <summary>
	/// 0x006C89E0: the bank contents packet. When the packet's checksum at +8 differs from <see cref="Checksum"/>, resets
	/// the contents (<see cref="CharacterSaveFixup.ClearItemBlock"/>), copies the count at +0xC, the meseta at +0x10 and that
	/// many entries from +0x14 and stores their <see cref="ComputeChecksum"/>. Either way it clears <see cref="Awaiting"/>.
	/// The original also formats a "Rcv(%08X) %d items %d meseta" line (0x858BF5) that nothing reads.
	/// </summary>
	/// <returns>The checksum the contents now carry.</returns>
	/// <exception cref="InvalidOperationException">The contents are not allocated and the packet differs.</exception>
	[Original(0x006C89E0)]
	public static uint Receive(ReadOnlySpan<byte> packet)
	{
		uint checksum = BinaryPrimitives.ReadUInt32LittleEndian(packet[8..]);
		if (checksum != Checksum)
		{
			byte[] contents = Contents ?? throw new InvalidOperationException("The bank contents at 0x00A95EE0 are not allocated.");
			CharacterSaveFixup.ClearItemBlock(contents);
			int count = BinaryPrimitives.ReadInt32LittleEndian(packet[0xC..]);
			BinaryPrimitives.WriteInt32LittleEndian(contents, count);
			BinaryPrimitives.WriteUInt32LittleEndian(contents.AsSpan(4), BinaryPrimitives.ReadUInt32LittleEndian(packet[0x10..]));
			if (count > 0)
			{
				packet.Slice(0x14, count * EntrySize).CopyTo(contents.AsSpan(EntriesOffset));
			}
			Checksum = ComputeChecksum(contents);
		}
		Awaiting = 0;
		return Checksum;
	}
}
