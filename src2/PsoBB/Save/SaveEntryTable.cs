using System.Buffers.Binary;

namespace PsoBB.Save;

/// <summary>
/// The 21-entry table of 0x14-byte records at <c>0x00A95E9C</c>, its entry count at <c>0x00A95EA0</c> and the two
/// words beside it that only its own functions write.
/// </summary>
public static class SaveEntryTable
{
	/// <summary>The size of one entry.</summary>
	public const int EntrySize = 0x14;

	/// <summary>The number of entries the table holds.</summary>
	public const int Capacity = 21;

	/// <summary>The table's length in bytes, the size 0x006C87E8 allocates.</summary>
	public const int TableLength = EntrySize * Capacity;

	/// <summary>The offset of the word <see cref="ClearEntryId"/> sets to -1.</summary>
	public const int IdOffset = 0x10;

	/// <summary>Gets or sets the table at <c>0x00A95E9C</c>; <see langword="null"/> stands for the null pointer.</summary>
	[OriginalGlobal(0x00A95E9C)]
	public static byte[]? Entries { get; set; }

	/// <summary>Gets or sets the entry count at <c>0x00A95EA0</c>.</summary>
	[OriginalGlobal(0x00A95EA0)]
	public static int Count { get; set; }

	/// <summary>Gets or sets the word at <c>0x00A95E98</c>, which only <see cref="Allocate"/> writes.</summary>
	[OriginalGlobal(0x00A95E98)]
	public static int WordA95E98 { get; set; }

	/// <summary>Gets or sets the word at <c>0x00A95EA4</c>, which only <see cref="ClearWordA95EA4"/> writes.</summary>
	[OriginalGlobal(0x00A95EA4)]
	public static int WordA95EA4 { get; set; }

	/// <summary>
	/// 0x006C87E8: allocates the table (0x8581C5) and clears <see cref="WordA95E98"/> and <see cref="Count"/>.
	/// </summary>
	[Original(0x006C87E8)]
	public static void Allocate()
	{
		Entries = new byte[TableLength];
		WordA95E98 = 0;
		Count = 0;
	}

	/// <summary>0x006C8674: when the table is set, frees it (0x857E98) and clears the pointer.</summary>
	[Original(0x006C8674)]
	public static void Release()
	{
		if (Entries is null)
		{
			return;
		}
		Entries = null;
	}

	/// <summary>0x006C8690: copies entry <paramref name="index"/> into <paramref name="destination"/>.</summary>
	/// <exception cref="InvalidOperationException">The table is not allocated.</exception>
	[Original(0x006C8690)]
	public static void CopyEntry(Span<byte> destination, int index)
	{
		byte[] entries = Require();
		entries.AsSpan(index * EntrySize, EntrySize).CopyTo(destination);
	}

	/// <summary>
	/// 0x006C86C4: for an <paramref name="index"/> from 0 to 20, sets the entry's word at <see cref="IdOffset"/> to -1
	/// when it is not -1 already.
	/// </summary>
	/// <exception cref="InvalidOperationException">The table is not allocated and the index is in range.</exception>
	[Original(0x006C86C4)]
	public static void ClearEntryId(int index)
	{
		if (index < 0 || index > Capacity - 1)
		{
			return;
		}
		Span<byte> id = Require().AsSpan(index * EntrySize + IdOffset, 4);
		if (BinaryPrimitives.ReadInt32LittleEndian(id) != -1)
		{
			BinaryPrimitives.WriteInt32LittleEndian(id, -1);
		}
	}

	/// <summary>0x006C86EC: clears <see cref="WordA95EA4"/>.</summary>
	[Original(0x006C86EC)]
	public static void ClearWordA95EA4() => WordA95EA4 = 0;

	/// <summary>
	/// 0x006C86F8: for a <paramref name="count"/> up to 21, copies that many entries from <paramref name="source"/> into the
	/// table and stores the count; a larger count changes nothing.
	/// </summary>
	/// <exception cref="InvalidOperationException">The table is not allocated and entries are copied.</exception>
	[Original(0x006C86F8)]
	public static void Load(ReadOnlySpan<byte> source, int count)
	{
		if (count > Capacity)
		{
			return;
		}
		if (count > 0)
		{
			source[..(count * EntrySize)].CopyTo(Require());
		}
		Count = count;
	}

	private static byte[] Require() =>
		Entries ?? throw new InvalidOperationException("The entry table at 0x00A95E9C is not allocated.");
}
