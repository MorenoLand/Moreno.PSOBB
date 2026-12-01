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

	/// <summary>The words at <c>0x00A95ECC</c>, <c>0x00A95ED0</c>, <c>0x00A95ED4</c>, <c>0x00A95ED8</c> and <c>0x00A95EDC</c> that <see cref="ResetWindowWords"/> clears.</summary>
	[OriginalGlobal(0x00A95ECC)]
	public static int WordA95ECC { get; set; }

	/// <inheritdoc cref="WordA95ECC"/>
	[OriginalGlobal(0x00A95ED0)]
	public static int WordA95ED0 { get; set; }

	/// <inheritdoc cref="WordA95ECC"/>
	[OriginalGlobal(0x00A95ED4)]
	public static int WordA95ED4 { get; set; }

	/// <inheritdoc cref="WordA95ECC"/>
	[OriginalGlobal(0x00A95ED8)]
	public static int WordA95ED8 { get; set; }

	/// <inheritdoc cref="WordA95ECC"/>
	[OriginalGlobal(0x00A95EDC)]
	public static int WordA95EDC { get; set; }

	/// <summary>0x006C932C: clears the five words from <c>0x00A95ECC</c> to <c>0x00A95EDC</c>.</summary>
	[Original(0x006C932C)]
	public static void ResetWindowWords() => (WordA95ECC, WordA95ED0, WordA95ED4, WordA95ED8, WordA95EDC) = (0, 0, 0, 0, 0);

	/// <summary>
	/// 0x006C8E50: for an <paramref name="index"/> up to 199 whose entry is in use, copies its item into
	/// <paramref name="item"/> (<see cref="CopyItem"/>), replaced by its base item when <see cref="ItemKindTable"/> lists
	/// its kind.
	/// </summary>
	/// <returns><see langword="true"/> when the entry was in use.</returns>
	[Original(0x006C8E50)]
	public static bool PeekItem(int index, Span<byte> item)
	{
		if (index > Capacity - 1)
		{
			return false;
		}
		Span<byte> entry = Entry(RequireContents(), index);
		if (!InUse(entry))
		{
			return false;
		}
		CopyItem(entry, item);
		ToBaseWhenListed(item);
		return true;
	}

	/// <summary>
	/// 0x006C8F1C: <see cref="PeekItem"/> that also stores the entry's signed amount word in <paramref name="amount"/>, or 1
	/// when the item is replaced by its base item.
	/// </summary>
	/// <returns><see langword="true"/> when the entry was in use.</returns>
	[Original(0x006C8F1C)]
	public static bool PeekItem(int index, Span<byte> item, ref int amount)
	{
		if (index > Capacity - 1)
		{
			return false;
		}
		Span<byte> entry = Entry(RequireContents(), index);
		if (!InUse(entry))
		{
			return false;
		}
		CopyItem(entry, item);
		amount = BinaryPrimitives.ReadInt16LittleEndian(entry[0x14..]);
		if (ToBaseWhenListed(item))
		{
			amount = 1;
		}
		return true;
	}

	/// <summary>
	/// 0x006C9100: moves every in-use entry down into the earliest unused entry before it, resetting the entry it came from
	/// (<see cref="CharacterSaveFixup.ClearItem"/> and zero amount and in-use words). The count is not changed.
	/// </summary>
	[Original(0x006C9100)]
	public static void Compact()
	{
		byte[] contents = RequireContents();
		for (int target = 0; target < Capacity - 1; target++)
		{
			Span<byte> slot = Entry(contents, target);
			if (InUse(slot))
			{
				continue;
			}
			for (int source = target + 1; source < Capacity; source++)
			{
				Span<byte> moved = Entry(contents, source);
				if (InUse(moved))
				{
					moved.CopyTo(slot);
					CharacterSaveFixup.ClearItem(moved);
					BinaryPrimitives.WriteUInt32LittleEndian(moved[0x14..], 0);
					break;
				}
			}
		}
	}

	/// <summary>
	/// 0x006C91A8: how much more of the stacking tool <paramref name="item"/> the bank takes: the
	/// <see cref="StackLimit"/> of the first in-use entry matching its bytes 0, 1, 2 and 4 less that entry's signed amount,
	/// otherwise the item's own limit when the count is below 200. Zero for anything else.
	/// </summary>
	[Original(0x006C91A8)]
	public static int Room(ReadOnlySpan<byte> item)
	{
		byte[] contents = RequireContents();
		if (item[0] != 3 || !CanStack(item))
		{
			return 0;
		}
		for (int index = 0; index < Capacity; index++)
		{
			Span<byte> entry = Entry(contents, index);
			if (InUse(entry) && entry[0] == item[0] && entry[1] == item[1] && entry[2] == item[2] && entry[4] == item[4])
			{
				return StackLimit(entry) - BinaryPrimitives.ReadInt16LittleEndian(entry[0x14..]);
			}
		}
		return BinaryPrimitives.ReadInt32LittleEndian(contents) > Capacity - 1 ? 0 : StackLimit(item);
	}

	/// <summary>0x006C927C: whether the count is below 200.</summary>
	[Original(0x006C927C)]
	public static bool HasRoom() => BinaryPrimitives.ReadInt32LittleEndian(RequireContents()) <= Capacity - 1;

	/// <summary>
	/// 0x006C9294: resets the first in-use entry whose first six bytes match <paramref name="item"/>
	/// (<see cref="CharacterSaveFixup.ClearItemBlockEntry"/>) and saves the contents (<see cref="SaveToRecord"/>). The count
	/// is not changed.
	/// </summary>
	/// <returns><see langword="true"/> when an entry was reset.</returns>
	[Original(0x006C9294)]
	public static bool Remove(ReadOnlySpan<byte> item)
	{
		byte[] contents = RequireContents();
		for (int index = 0; index < Capacity; index++)
		{
			Span<byte> entry = Entry(contents, index);
			if (InUse(entry) && entry[..6].SequenceEqual(item[..6]))
			{
				CharacterSaveFixup.ClearItemBlockEntry(entry);
				SaveToRecord();
				return true;
			}
		}
		return false;
	}

	private static bool ToBaseWhenListed(Span<byte> item)
	{
		if (ItemKindTable.Classify(ItemKindTable.GetInstance(), item) == 0)
		{
			return false;
		}
		Span<byte> baseItem = stackalloc byte[InventoryLookup.DescriptorSize];
		InventoryLookup.BaseItem(baseItem, item);
		baseItem.CopyTo(item);
		return true;
	}

	private static byte[] RequireContents() =>
		Contents ?? throw new InvalidOperationException("The bank contents at 0x00A95EE0 are not allocated.");

	/// <summary>The first float <see cref="ResetFloats"/> sets, at <c>0x00A95EC0</c>.</summary>
	[OriginalGlobal(0x00A95EC0)]
	public static float FloatA95EC0 { get; set; }

	/// <summary>The second float <see cref="ResetFloats"/> sets, at <c>0x00A95EC4</c>.</summary>
	[OriginalGlobal(0x00A95EC4)]
	public static float FloatA95EC4 { get; set; }

	/// <summary>The third float <see cref="ResetFloats"/> sets, at <c>0x00A95EC8</c>.</summary>
	[OriginalGlobal(0x00A95EC8)]
	public static float FloatA95EC8 { get; set; }

	/// <summary>0x006CA068: sets the three floats at <c>0x00A95EC0</c> to 1.0, 8.0 and 1.5.</summary>
	[Original(0x006CA068)]
	public static void ResetFloats()
	{
		FloatA95EC0 = 1.0f;
		FloatA95EC4 = 8.0f;
		FloatA95EC8 = 1.5f;
	}

	/// <summary>
	/// 0x006CA088: stores the contents' <see cref="ComputeChecksum"/> in <see cref="Checksum"/>, sends the eight-byte
	/// request <c>BB 02 FF FF</c> with that checksum (0x800518) and sets <see cref="Awaiting"/>. The original also formats a
	/// "Req(%08X) %d items %d meseta" line (0x858BF5) that nothing reads.
	/// </summary>
	[Original(0x006CA088)]
	public static void RequestContents(Action<byte[]> send)
	{
		ArgumentNullException.ThrowIfNull(send);
		Checksum = ComputeChecksum(RequireContents());
		byte[] packet = [0xBB, 0x02, 0xFF, 0xFF, 0, 0, 0, 0];
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), Checksum);
		send(packet);
		Awaiting = 1;
	}

	/// <summary>
	/// 0x006C9C2C: sends the meseta deposit <c>BD 04 FF FF</c>, -1, <paramref name="amount"/>, 0, 0, <c>FF FF</c>
	/// (0x800518) and adds <paramref name="amount"/> to the meseta word. The amount arrives in <c>eax</c>.
	/// </summary>
	/// <returns><see langword="true"/>.</returns>
	[Original(0x006C9C2C)]
	public static bool DepositMeseta(int amount, Action<byte[]> send)
	{
		ArgumentNullException.ThrowIfNull(send);
		send(MesetaPacket(amount, 0));
		byte[] contents = RequireContents();
		BinaryPrimitives.WriteInt32LittleEndian(contents.AsSpan(4), unchecked(BinaryPrimitives.ReadInt32LittleEndian(contents.AsSpan(4)) + amount));
		return true;
	}

	/// <summary>
	/// 0x006C9EAC: when the meseta word is at least <paramref name="amount"/>, takes it off and sends the meseta withdrawal
	/// <c>BD 04 FF FF</c>, -1, <paramref name="amount"/>, 1, 0, <c>FF FF</c> (0x800518). The amount arrives in <c>eax</c>.
	/// </summary>
	/// <returns><see langword="true"/> when the bank held enough meseta.</returns>
	[Original(0x006C9EAC)]
	public static bool WithdrawMeseta(int amount, Action<byte[]> send)
	{
		ArgumentNullException.ThrowIfNull(send);
		byte[] contents = RequireContents();
		int meseta = BinaryPrimitives.ReadInt32LittleEndian(contents.AsSpan(4));
		if (meseta < amount)
		{
			return false;
		}
		BinaryPrimitives.WriteInt32LittleEndian(contents.AsSpan(4), meseta - amount);
		send(MesetaPacket(amount, 1));
		return true;
	}

	/// <summary>
	/// 0x006CA2A0: allocates the contents (0x8581C5) with every entry reset when there are none, then clears them
	/// (<see cref="CharacterSaveFixup.ClearItemBlock"/>), stores their <see cref="ComputeChecksum"/> in
	/// <see cref="Checksum"/> and clears <see cref="Awaiting"/>.
	/// </summary>
	[Original(0x006CA2A0)]
	public static void Allocate()
	{
		if (Contents is null)
		{
			byte[] contents = new byte[Length];
			for (int index = 0; index < Capacity; index++)
			{
				CharacterSaveFixup.ClearItemBlockEntry(Entry(contents, index));
			}
			Contents = contents;
		}
		CharacterSaveFixup.ClearItemBlock(Contents);
		Checksum = ComputeChecksum(Contents);
		Awaiting = 0;
	}

	/// <summary>
	/// 0x006DBEDC: exchange-sorts the first <paramref name="count"/> 0x18-byte entries in place, swapping a later entry ahead
	/// whenever the earlier one's key is greater. Mode 0 keys on byte 0, mode 1 on bytes 0 and 1, mode 2 on bytes 0, 1
	/// and 2 (each unsigned); any other mode leaves the entries as they are.
	/// </summary>
	/// <param name="entries">The entries.</param>
	/// <param name="count">The number of entries to sort.</param>
	/// <param name="mode">How many key bytes to compare, less one.</param>
	[Original(0x006DBEDC)]
	public static void SortEntries(Span<byte> entries, int count, int mode)
	{
		Span<byte> held = stackalloc byte[EntrySize];
		for (int earlier = 0; earlier < count - 1; earlier++)
		{
			for (int later = earlier + 1; later < count; later++)
			{
				Span<byte> first = entries.Slice(earlier * EntrySize, EntrySize);
				Span<byte> second = entries.Slice(later * EntrySize, EntrySize);
				if (!SortsAfter(first, second, mode))
				{
					continue;
				}
				first.CopyTo(held);
				second.CopyTo(first);
				held.CopyTo(second);
			}
		}
	}

	/// <summary>
	/// 0x006C9008: <see cref="Compact"/>s the bank, sorts its counted entries on their first three bytes, then sends the
	/// <c>BD 04</c> packet with amount zero and direction 2.
	/// </summary>
	/// <param name="send">Sends the packet (<c>0x00800518</c>).</param>
	/// <exception cref="ArgumentNullException"><paramref name="send"/> is null.</exception>
	[Original(0x006C9008)]
	public static void SortAndSend(Action<byte[]> send)
	{
		ArgumentNullException.ThrowIfNull(send);
		Compact();
		byte[] contents = RequireContents();
		SortEntries(contents.AsSpan(EntriesOffset, Capacity * EntrySize), BinaryPrimitives.ReadInt32LittleEndian(contents), 2);
		send(MesetaPacket(0, 2));
	}

	private static bool SortsAfter(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second, int mode)
	{
		if (mode is < 0 or > 2)
		{
			return false;
		}
		for (int key = 0; key <= mode; key++)
		{
			if (first[key] != second[key])
			{
				return first[key] > second[key];
			}
		}
		return false;
	}

	private static byte[] MesetaPacket(int amount, byte direction)
	{
		byte[] packet = [0xBD, 0x04, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 0, direction, 0, 0xFF, 0xFF];
		BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(8), amount);
		return packet;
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
