using System.Buffers.Binary;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// Manages the 18-room, 3,456-slot floor item drop buffer (<c>0x005C7598</c>, <c>0x005C9130</c>).
/// </summary>
public static class FieldItemPool
{
	/// <summary>Number of room buckets managed by the stage floor item pool.</summary>
	public const int RoomCount = 18;

	/// <summary>Number of floor item slots reserved per room (<c>6912 / 36</c>).</summary>
	public const int SlotsPerRoom = 192;

	/// <summary>Byte size of one floor item pool entry.</summary>
	public const int SlotStride = 36;

	/// <summary>Byte span reserved per room (<c>192 * 36 = 6912</c>).</summary>
	public const int RoomByteStride = SlotsPerRoom * SlotStride;

	/// <summary>Total number of floor item slots across all 18 rooms (<c>3456</c>).</summary>
	public const int TotalSlots = RoomCount * SlotsPerRoom;

	/// <summary>Total byte size of the contiguous floor item buffer (<c>124416 = 0x1E600</c>).</summary>
	public const int TotalBufferBytes = TotalSlots * SlotStride;

	/// <summary>Gets or sets the auxiliary pool initialization flag (<c>0x00A8D88C</c>).</summary>
	[OriginalGlobal(0x00A8D88C)]
	public static int PoolFlag { get; set; }

	/// <summary>Gets or sets the 18 per-room active floor item counts (<c>0x00A8D890</c>).</summary>
	[OriginalGlobal(0x00A8D890)]
	public static short[]? RoomItemCounts { get; set; }

	/// <summary>Gets or sets the global floor item pool active state word (<c>0x00A8D894</c>).</summary>
	[OriginalGlobal(0x00A8D894)]
	public static int ActiveState { get; set; }

	/// <summary>Gets or sets the 64-byte pending floor-item bitmask buffer (<c>0x00A8D898</c>).</summary>
	[OriginalGlobal(0x00A8D898)]
	public static byte[]? PendingMaskBuffer { get; set; }

	/// <summary>Gets or sets the 18 per-room write cursors (<c>0x00A8D89C</c>).</summary>
	[OriginalGlobal(0x00A8D89C)]
	public static int[]? RoomWriteCursors { get; set; }

	/// <summary>Gets or sets the 18 per-room slice views into <see cref="PoolBuffer"/> (<c>0x00A8D8A0</c>).</summary>
	[OriginalGlobal(0x00A8D8A0)]
	public static ArraySegment<byte>[]? RoomSlices { get; set; }

	/// <summary>Gets or sets the contiguous 124,416-byte floor item pool backing store (<c>0x00A8D8A4</c>).</summary>
	[OriginalGlobal(0x00A8D8A4)]
	public static byte[]? PoolBuffer { get; set; }

	/// <summary>
	/// Clears all attached floor-item pool references.
	/// </summary>
	public static void ResetGlobals()
	{
		PoolFlag = 0;
		RoomItemCounts = null;
		ActiveState = 0;
		PendingMaskBuffer = null;
		RoomWriteCursors = null;
		RoomSlices = null;
		PoolBuffer = null;
	}

	/// <summary>
	/// Clears every floor item entry, zeros room counters, and rebinds room slices within existing buffers (<c>0x005C7598</c>).
	/// </summary>
	/// <returns>The room write cursor array when all room tables are bound.</returns>
	[Original(0x005C7598)]
	public static int[]? Reset() => ResetSlotsAndRooms();

	/// <summary>
	/// Allocates the 124,416-byte pool and 18 room tables, initializes every entry, and resets all counters (<c>0x005C9130</c>).
	/// </summary>
	/// <returns>The initialized room write cursor array.</returns>
	[Original(0x005C9130)]
	public static int[]? Initialize()
	{
		PoolBuffer = new byte[TotalBufferBytes];
		RoomSlices = new ArraySegment<byte>[RoomCount];
		RoomWriteCursors = new int[RoomCount];
		PendingMaskBuffer = new byte[64];
		ActiveState = 0;
		PoolFlag = 0;
		RoomItemCounts = new short[RoomCount];
		return ResetSlotsAndRooms();
	}

	private static int[]? ResetSlotsAndRooms()
	{
		byte[]? pool = PoolBuffer;
		if (pool is not null)
		{
			for (int offset = 0; offset < TotalBufferBytes; offset += SlotStride)
			{
				Span<byte> slot = pool.AsSpan(offset, SlotStride);
				slot[0] = 0xFF;
				slot[1] = 0;
				BinaryPrimitives.WriteInt16LittleEndian(slot[2..], -1);
				BinaryPrimitives.WriteInt32LittleEndian(slot[4..], 0);
				BinaryPrimitives.WriteInt32LittleEndian(slot[8..], 0);
				BinaryPrimitives.WriteInt16LittleEndian(slot[12..], -1);
				BinaryPrimitives.WriteInt16LittleEndian(slot[14..], 0);
				CharacterSaveFixup.ClearItem(slot.Slice(16, 20));
			}
		}

		short[]? counts = RoomItemCounts;
		if (counts is not null)
		{
			for (int room = 0; room < RoomCount; room++)
				counts[room] = 0;
		}

		ArraySegment<byte>[]? slices = RoomSlices;
		int[]? cursors = RoomWriteCursors;
		if (slices is not null && pool is not null && cursors is not null)
		{
			for (int room = 0; room < RoomCount; room++)
			{
				slices[room] = new ArraySegment<byte>(pool, room * RoomByteStride, RoomByteStride);
				cursors[room] = 0;
			}
		}

		ActiveState = 0;
		return cursors;
	}
}
