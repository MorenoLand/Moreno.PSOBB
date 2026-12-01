using System.Buffers.Binary;

namespace PsoBB.Enemy;

/// <summary>
/// The debug "MOTION TEST" enemy object (vtable <c>0x00B1E680</c>) and its table of sixteen 0x24-byte entries at
/// <c>0x00A8E520</c>, plus the per-type resource hooks of the same code unit (<c>0x00609090..0x006090C4</c>).
/// </summary>
public static class MotionTestEntries
{
	/// <summary>Original address of the entry table.</summary>
	public const int EntryTableAddress = 0x00A8E520;

	/// <summary>Number of entries in the table.</summary>
	public const int EntryCount = 16;

	/// <summary>Size in bytes of one entry.</summary>
	public const int EntrySize = 0x24;

	/// <summary>Entry identifier value that marks the terminating entry (tested by <see cref="IsNotTerminator"/>).</summary>
	public const short TerminatorId = 0x3F;

	/// <summary>Byte offset, in the motion-test object, of the pointer to its current entry.</summary>
	public const int EntryPointerOffset = 0x3C0;

	/// <summary>Byte offset, in an entry, of the motion selector used outside mode <c>2</c>.</summary>
	public const int EntryMotionOffset = 0x1C;

	/// <summary>Byte offset, in an entry, of the motion selector used in mode <c>2</c>.</summary>
	public const int EntryModeTwoMotionOffset = 0x1E;

	/// <summary>Gets the sixteen-entry table (16 x 0x24 bytes) at <c>0x00A8E520</c>.</summary>
	[OriginalGlobal(0x00A8E520)]
	public static byte[] Entries { get; } = new byte[EntryCount * EntrySize];

	/// <summary>Gets or sets the first tuning float at <c>0x00A8E78C</c> (set to <c>1.0f</c> by <see cref="InitializeTuning"/>).</summary>
	[OriginalGlobal(0x00A8E78C)]
	public static float TuningA { get; set; }

	/// <summary>Gets or sets the second tuning float at <c>0x00A8E790</c> (set to <c>8.0f</c> by <see cref="InitializeTuning"/>).</summary>
	[OriginalGlobal(0x00A8E790)]
	public static float TuningB { get; set; }

	/// <summary>Gets or sets the third tuning float at <c>0x00A8E794</c> (set to <c>1.5f</c> by <see cref="InitializeTuning"/>).</summary>
	[OriginalGlobal(0x00A8E794)]
	public static float TuningC { get; set; }

	/// <summary>Gets or sets this unit's copy of the shared enemy resource handle at <c>0x00A8E798</c>.</summary>
	[OriginalGlobal(0x00A8E798)]
	public static int BoundSharedResource { get; set; }

	/// <summary>Gets or sets the shared enemy resource handle at <c>0x00A9428C</c> that several enemy units copy on load.</summary>
	[OriginalGlobal(0x00A9428C)]
	public static int SharedEnemyResource { get; set; }

	/// <summary>
	/// Slot <c>0x168</c> override of the motion-test object (<c>0x00607DA8</c>): writes the entry's word at <c>+0x1E</c>
	/// (mode <c>2</c>) or <c>+0x1C</c> (any other mode) into the motion selector at <c>+0xB8</c>. The stack argument is ignored.
	/// </summary>
	/// <param name="motionTest">The motion-test object bytes.</param>
	/// <param name="entry">The entry pointed to by <c>+0x3C0</c>.</param>
	/// <returns>The zero-extended word written (the original's <c>eax</c>).</returns>
	[Original(0x00607DA8)]
	public static int SelectMotionFromEntry(Span<byte> motionTest, ReadOnlySpan<byte> entry)
	{
		int offset = BinaryPrimitives.ReadInt16LittleEndian(motionTest[EnemyModeSlots.ModeOffset..]) == 2 ? EntryModeTwoMotionOffset : EntryMotionOffset;
		ushort value = BinaryPrimitives.ReadUInt16LittleEndian(entry[offset..]);
		BinaryPrimitives.WriteUInt16LittleEndian(motionTest[EnemyModeSlots.MotionSelectorOffset..], value);
		return value;
	}

	/// <summary>
	/// Looks up a table entry by index (<c>0x00607FFD</c>, index passed in <c>ax</c> and sign-extended): returns the
	/// index when it is <c>0..15</c> and the entry's first signed word is non-zero, otherwise <c>-1</c> (the original
	/// returns <c>0x00A8E520 + index * 0x24</c> or a null pointer).
	/// </summary>
	/// <param name="value">The register value; only its low 16 bits are used.</param>
	/// <returns>The entry index, or <c>-1</c> for none.</returns>
	[Original(0x00607FFD)]
	public static int FindEntry(int value)
	{
		int index = (short)value;
		if (index < 0 || index >= EntryCount)
			return -1;
		return BinaryPrimitives.ReadInt16LittleEndian(Entries.AsSpan(index * EntrySize)) != 0 ? index : -1;
	}

	/// <summary>Returns the original address the lookup in <see cref="FindEntry"/> produces for an index (0 for <c>-1</c>).</summary>
	/// <param name="index">An index returned by <see cref="FindEntry"/>.</param>
	/// <returns>The address, or <c>0</c>.</returns>
	public static int EntryAddress(int index) => index < 0 ? 0 : EntryTableAddress + index * EntrySize;

	/// <summary>
	/// Returns <c>1</c> when the current entry's first signed word is not <see cref="TerminatorId"/>, otherwise <c>0</c>
	/// (<c>0x0060814C</c>).
	/// </summary>
	/// <param name="entry">The entry pointed to by <c>+0x3C0</c> of the motion-test object.</param>
	/// <returns><c>1</c> or <c>0</c>.</returns>
	[Original(0x0060814C)]
	public static int IsNotTerminator(ReadOnlySpan<byte> entry) =>
		BinaryPrimitives.ReadInt16LittleEndian(entry) != TerminatorId ? 1 : 0;

	/// <summary>
	/// Resets one 0x24-byte entry (<c>0x00608C80</c>): zeroes bytes <c>+0x00..+0x21</c> except the word at <c>+0x02</c>,
	/// which becomes <c>4</c>; bytes <c>+0x22..+0x23</c> are left untouched.
	/// </summary>
	/// <param name="entry">The entry bytes.</param>
	/// <returns><c>4</c> (the original's <c>eax</c>).</returns>
	[Original(0x00608C80)]
	public static int ResetEntry(Span<byte> entry)
	{
		entry[..0x22].Clear();
		BinaryPrimitives.WriteUInt16LittleEndian(entry[2..], 4);
		return 4;
	}

	/// <summary>Releases this unit's resource handle (<c>0x00609090</c>): clears <c>0x00A8E798</c> when it is non-zero.</summary>
	/// <returns>The previous value (the original's <c>eax</c>).</returns>
	[Original(0x00609090)]
	public static int ReleaseSharedResource()
	{
		int previous = BoundSharedResource;
		if (previous != 0)
			BoundSharedResource = 0;
		return previous;
	}

	/// <summary>Stores the tuning constants <c>1.0f</c>, <c>8.0f</c> and <c>1.5f</c> at <c>0x00A8E78C..0x00A8E794</c> (<c>0x006090A4</c>).</summary>
	[Original(0x006090A4)]
	public static void InitializeTuning()
	{
		TuningA = BitConverter.Int32BitsToSingle(0x3F800000);
		TuningB = BitConverter.Int32BitsToSingle(0x41000000);
		TuningC = BitConverter.Int32BitsToSingle(0x3FC00000);
	}

	/// <summary>Binds this unit's resource handle (<c>0x006090C4</c>): copies <c>0x00A9428C</c> into <c>0x00A8E798</c>.</summary>
	/// <returns>The copied value (the original's <c>eax</c>).</returns>
	[Original(0x006090C4)]
	public static int BindSharedResource()
	{
		int value = SharedEnemyResource;
		BoundSharedResource = value;
		return value;
	}

	/// <summary>Byte offset, in an entry, of its kind word (0..3; see <see cref="MotionTestObject.DrawEntryModel"/>).</summary>
	public const int EntryKindOffset = 0x02;

	/// <summary>Byte offset, in an entry, of the raw float the draw routine translates by along Y.</summary>
	public const int EntryHeightOffset = 0x04;

	/// <summary>Byte offset, in an entry, of its model (copied to the motion-test object's +0x34).</summary>
	public const int EntryModelOffset = 0x08;

	/// <summary>Byte offset, in an entry, of its texture list (copied to the motion-test object's +0x24).</summary>
	public const int EntryTexturesOffset = 0x0C;

	/// <summary>Byte offset, in an entry, of the dword written to the motion-test object's +0xA4 record.</summary>
	public const int EntryRecordValueOffset = 0x10;

	/// <summary>Byte offset, in an entry of kind 1 or 3, of its motion bank.</summary>
	public const int EntryMotionBankOffset = 0x14;

	/// <summary>Byte offset, in an entry of kind 1 or 3, of its motion table.</summary>
	public const int EntryMotionTableOffset = 0x18;

	/// <summary>Byte offset, in an entry of kind 1 or 3, of the signed frame limit word.</summary>
	public const int EntryFrameLimitOffset = 0x20;

	/// <summary>Number of bytes of the motion record that the kind 1 and 3 inserts copy into <c>+0x14..+0x21</c>.</summary>
	public const int MotionRecordSize = 0x0E;

	/// <summary>
	/// Inserts a kind-0 entry (<c>0x00608218</c>, cdecl); see <see cref="AddEntry"/>. The motion fields <c>+0x14..+0x21</c>
	/// are zeroed.
	/// </summary>
	/// <param name="id">The entry identifier; only its low 16 bits are used (signed).</param>
	/// <param name="model">The model stored at <c>+0x08</c>.</param>
	/// <param name="textures">The texture list stored at <c>+0x0C</c>.</param>
	/// <param name="recordValue">The value stored at <c>+0x10</c>.</param>
	/// <param name="height">The raw float stored at <c>+0x04</c>.</param>
	[Original(0x00608218)]
	public static void AddKind0Entry(int id, uint model, uint textures, uint recordValue, uint height) =>
		AddEntry(id, 0, model, textures, recordValue, height, default);

	/// <summary>
	/// Inserts a kind-1 (motion model) entry (<c>0x00608470</c>, cdecl); see <see cref="AddEntry"/>. The first
	/// <see cref="MotionRecordSize"/> bytes of <paramref name="motion"/> (bank, table, selector, mode-2 selector, frame
	/// limit) go to <c>+0x14..+0x21</c>.
	/// </summary>
	/// <param name="id">The entry identifier; only its low 16 bits are used (signed).</param>
	/// <param name="model">The model stored at <c>+0x08</c>.</param>
	/// <param name="textures">The texture list stored at <c>+0x0C</c>.</param>
	/// <param name="recordValue">The value stored at <c>+0x10</c>.</param>
	/// <param name="height">The raw float stored at <c>+0x04</c>.</param>
	/// <param name="motion">The motion record (the original's pointer argument).</param>
	[Original(0x00608470)]
	public static void AddKind1Entry(int id, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion) =>
		AddEntry(id, 1, model, textures, recordValue, height, motion);

	/// <summary>
	/// Inserts a kind-2 (chunk model) entry (<c>0x006086E8</c>, cdecl); see <see cref="AddEntry"/>. The motion fields
	/// <c>+0x14..+0x21</c> are zeroed.
	/// </summary>
	/// <param name="id">The entry identifier; only its low 16 bits are used (signed).</param>
	/// <param name="model">The model stored at <c>+0x08</c>.</param>
	/// <param name="textures">The texture list stored at <c>+0x0C</c>.</param>
	/// <param name="recordValue">The value stored at <c>+0x10</c>.</param>
	/// <param name="height">The raw float stored at <c>+0x04</c>.</param>
	[Original(0x006086E8)]
	public static void AddKind2Entry(int id, uint model, uint textures, uint recordValue, uint height) =>
		AddEntry(id, 2, model, textures, recordValue, height, default);

	/// <summary>
	/// Inserts a kind-3 (second motion model) entry (<c>0x0060895C</c>, cdecl); see <see cref="AddKind1Entry"/> for the
	/// motion record.
	/// </summary>
	/// <param name="id">The entry identifier; only its low 16 bits are used (signed).</param>
	/// <param name="model">The model stored at <c>+0x08</c>.</param>
	/// <param name="textures">The texture list stored at <c>+0x0C</c>.</param>
	/// <param name="recordValue">The value stored at <c>+0x10</c>.</param>
	/// <param name="height">The raw float stored at <c>+0x04</c>.</param>
	/// <param name="motion">The motion record (the original's pointer argument).</param>
	[Original(0x0060895C)]
	public static void AddKind3Entry(int id, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion) =>
		AddEntry(id, 3, model, textures, recordValue, height, motion);

	/// <summary>
	/// The insert shared by <c>0x00608218..0x0060895C</c>: walks the table, which is kept sorted by the signed identifier
	/// word, and uses the first empty slot (identifier 0) it reaches; at the first entry whose identifier is not below
	/// <paramref name="id"/> it gives up on an equal identifier, otherwise, unless the last slot is in use, moves the entries
	/// from there one slot up (<c>memmove</c>), resets the freed slot (<see cref="ResetEntry"/>) and uses it. Nothing is
	/// written when all sixteen identifiers are below <paramref name="id"/>. The used slot receives the identifier, the kind,
	/// <paramref name="height"/> (+4), <paramref name="model"/> (+8), <paramref name="textures"/> (+0xC),
	/// <paramref name="recordValue"/> (+0x10) and the motion record or zeroes (+0x14..+0x21).
	/// </summary>
	/// <param name="id">The entry identifier; only its low 16 bits are used (signed).</param>
	/// <param name="kind">The entry kind.</param>
	/// <param name="model">The model.</param>
	/// <param name="textures">The texture list.</param>
	/// <param name="recordValue">The record value.</param>
	/// <param name="height">The raw height float.</param>
	/// <param name="motion">The motion record for kinds 1 and 3; empty for kinds 0 and 2.</param>
	private static void AddEntry(int id, ushort kind, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion)
	{
		short key = unchecked((short)id);
		Span<byte> table = Entries;
		int slot = -1;
		for (int index = 0; index < EntryCount; index++)
		{
			short existing = BinaryPrimitives.ReadInt16LittleEndian(table[(index * EntrySize)..]);
			if (existing == 0)
			{
				slot = index;
				break;
			}
			if (existing < key)
				continue;
			if (existing == key || BinaryPrimitives.ReadInt16LittleEndian(table[((EntryCount - 1) * EntrySize)..]) != 0)
				return;
			if (index < EntryCount - 1)
				table.Slice(index * EntrySize, (EntryCount - 1 - index) * EntrySize).CopyTo(table[((index + 1) * EntrySize)..]);
			ResetEntry(table.Slice(index * EntrySize, EntrySize));
			slot = index;
			break;
		}
		if (slot < 0)
			return;
		Span<byte> entry = table.Slice(slot * EntrySize, EntrySize);
		BinaryPrimitives.WriteInt16LittleEndian(entry, key);
		BinaryPrimitives.WriteUInt16LittleEndian(entry[EntryKindOffset..], kind);
		BinaryPrimitives.WriteUInt32LittleEndian(entry[EntryHeightOffset..], height);
		BinaryPrimitives.WriteUInt32LittleEndian(entry[EntryModelOffset..], model);
		BinaryPrimitives.WriteUInt32LittleEndian(entry[EntryTexturesOffset..], textures);
		BinaryPrimitives.WriteUInt32LittleEndian(entry[EntryRecordValueOffset..], recordValue);
		Span<byte> motionFields = entry.Slice(EntryMotionBankOffset, MotionRecordSize);
		if (kind == 1 || kind == 3)
			motion[..MotionRecordSize].CopyTo(motionFields);
		else
			motionFields.Clear();
	}

	/// <summary>Resets all sixteen entries with <see cref="ResetEntry"/> (<c>0x00608BDC</c>).</summary>
	/// <returns><c>4</c> (the original's <c>eax</c>, left by the last reset).</returns>
	[Original(0x00608BDC)]
	public static int ResetAllEntries()
	{
		int result = 0;
		for (int index = 0; index < EntryCount; index++)
			result = ResetEntry(Entries.AsSpan(index * EntrySize, EntrySize));
		return result;
	}

	/// <summary>Thunk that runs <see cref="ResetAllEntries"/> (<c>0x00608BD4</c>).</summary>
	/// <returns>The result of <see cref="ResetAllEntries"/>.</returns>
	[Original(0x00608BD4)]
	public static int ResetAllEntriesThunk() => ResetAllEntries();
}
