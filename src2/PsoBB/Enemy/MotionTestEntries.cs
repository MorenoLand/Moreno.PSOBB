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
}
