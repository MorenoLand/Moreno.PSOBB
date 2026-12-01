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
