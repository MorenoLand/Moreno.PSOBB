using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the slot window filler at 0x00401664 calls.</summary>
public interface ISlotWindowHost
{
	/// <summary>0x6C44D0: the slot info record of a character slot, or zero (cdecl; <c>CharacterSlots.LoadSlotInfo</c>).</summary>
	uint LoadSlotInfo(int slot);

	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x857E29: <c>swprintf</c> of one number into <paramref name="destination"/> (cdecl); returns its result.</summary>
	int FormatText(Span<byte> destination, uint format, int value);

	/// <summary>0x40D3AC: hands a frame window its 0x2C-byte placement record (thiscall on the window, one argument).</summary>
	void SetFrameRecord(uint window, ReadOnlySpan<byte> record);

	/// <summary>0x40E3F8: copies a 0x224-byte slot record into a summary window (thiscall on the window, one argument).</summary>
	void SetSummaryRecord(uint window, ReadOnlySpan<byte> record);

	/// <summary>
	/// 0x40E424: hands a summary window the four text fields at +0x20/+0xA0/+0x120/+0x1A0 of a 0x224-byte slot record
	/// (thiscall on the window, four pointers).
	/// </summary>
	void SetTextRecord(uint window, ReadOnlySpan<byte> record);

	/// <summary>0x40E148: hands entry <paramref name="index"/> of the slot list a 0x20-byte record (thiscall on the list).</summary>
	void SetListEntry(uint list, int index, ReadOnlySpan<byte> record);

	/// <summary>0x40E19C: stores a value at +0x44 of entry <paramref name="index"/> of the slot list (thiscall on the list).</summary>
	void SetListValue(uint list, int index, uint value);
}

/// <summary>
/// The character slot windows the back-text controller builds: one row per slot (4, 6, 3 or 3 rows by layout 0..3),
/// placed from the position tables at <c>0x8F86B8</c>.
/// </summary>
public static class SlotWindows
{
	/// <summary>The frame window kind 0 fills.</summary>
	public const uint FrameWindow = 0x00A3AE0C;

	/// <summary>The slot list kinds 3 and 4 fill.</summary>
	public const uint SlotList = 0x00A3AE24;

	/// <summary>The summary windows kinds 1 and 2 fill, one per row.</summary>
	public const uint SummaryWindows = 0x00A3AE40;

	/// <summary>The object whose current page (+0xEC) selects the slot offset at +0xAC + 16 * page.</summary>
	public const uint SlotPage = 0x00A3B050;

	/// <summary>The layout 0 target positions (x, y float pairs).</summary>
	public const uint WidePositions = 0x008F86B8;

	/// <summary>The layout 1 target positions of rows 3 and up, indexed by row.</summary>
	public const uint RightPositions = 0x008F86C0;

	/// <summary>The layout 1 (rows 0..2), 2 and 3 target positions.</summary>
	public const uint LeftPositions = 0x008F86F8;

	/// <summary>The message group of the slot texts.</summary>
	public const int MessageGroup = 0x39;

	/// <summary>The wide characters copied into a text field.</summary>
	public const int TextLength = 0x3F;

	/// <summary>The slot record size of kinds 1 and 2.</summary>
	public const int SlotRecordSize = 0x224;

	private const uint WideX = 0x43030000;
	private const uint WideY = 0x43360000;
	private const uint LeftX = 0x41C80000;
	private const uint RightX = 0x43690000;
	private const uint RowY = 0x43650000;
	private const uint SizeWidth = 0x43340000;
	private const uint SizeHeight = 0x42180000;
	private const uint FrameColor = 0x0036BC88;

	private static ReadOnlySpan<int> RowCounts => [4, 6, 3, 3];

	private static ReadOnlySpan<int> PagedRows => [4, 3, 3, 0];

	/// <summary>
	/// Fills the windows of one kind for a layout (0..3): 0 frames, 1 summaries, 2 summary texts, 3 list records,
	/// 4 list values; other kinds do nothing. The thiscall object is not used.
	/// </summary>
	[Original(0x00401664)]
	public static void Fill(int kind, int layout, INativeMemory memory, ISlotWindowHost host)
	{
		switch (kind)
		{
			case 0: FillFrames(layout, memory, host); break;
			case 1: FillSummaries(layout, false, memory, host); break;
			case 2: FillSummaries(layout, true, memory, host); break;
			case 3: FillListRecords(layout, memory, host); break;
			case 4: FillListValues(layout, memory, host); break;
		}
	}

	/// <summary>Formats <paramref name="value"/> with message (0x39, 1) into <paramref name="destination"/>; returns the format result.</summary>
	[Original(0x00402604)]
	public static int FormatNumber(Span<byte> destination, int value, ISlotWindowHost host) =>
		host.FormatText(destination, host.GetMessage(MessageGroup, 1), value);

	private static void FillFrames(int layout, INativeMemory memory, ISlotWindowHost host)
	{
		Span<byte> record = stackalloc byte[0x2C];
		for (int row = 0; row < RowCounts[layout]; row++)
		{
			record.Clear();
			if (TryPlace(layout, row, memory, out uint x, out uint y, out uint targetX, out uint targetY))
			{
				Store(record, 0x00, x, y);
				Store(record, 0x08, targetX, targetY);
				Store(record, 0x10, x, y);
				Store(record, 0x18, SizeWidth, SizeHeight);
				Store(record, 0x20, FrameColor, 0);
				Store(record, 0x28, 0);
			}
			host.SetFrameRecord(memory.ReadUInt32(FrameWindow), record);
		}
	}

	private static void FillSummaries(int layout, bool texts, INativeMemory memory, ISlotWindowHost host)
	{
		Span<byte> record = stackalloc byte[SlotRecordSize];
		Span<byte> number = stackalloc byte[0x80];
		for (int row = 0; row < RowCounts[layout]; row++)
		{
			record.Clear();
			if (TryPlace(layout, row, memory, out uint x, out uint y, out uint targetX, out uint targetY))
			{
				Store(record, 0x00, x, y);
				Store(record, 0x08, x, y);
				Store(record, 0x10, targetX, targetY);
				Store(record, 0x18, SizeWidth, SizeHeight);
				Store(record, 0x220, 0);
			}
			uint slot = texts ? PagedSlot(layout, row, memory) : (uint)row;
			uint info = host.LoadSlotInfo((int)slot);
			if (info != 0)
			{
				CopyText(record[0x20..], memory, memory.ReadUInt32(info + 4));
				number.Clear();
				FormatNumber(number, (int)(memory.ReadUInt32(info + 8) + 1), host);
				CopyText(record[0xA0..], number);
			}
			else
			{
				CopyText(record[0x20..], memory, host.GetMessage(MessageGroup, 0));
			}
			uint window = memory.ReadUInt32(SummaryWindows + 4 * (uint)row);
			if (texts)
				host.SetTextRecord(window, record);
			else
				host.SetSummaryRecord(window, record);
		}
	}

	private static void FillListRecords(int layout, INativeMemory memory, ISlotWindowHost host)
	{
		Span<byte> record = stackalloc byte[0x20];
		for (int row = 0; row < RowCounts[layout]; row++)
		{
			record.Clear();
			if (TryPlace(layout, row, memory, out uint x, out uint y, out uint targetX, out uint targetY))
			{
				Store(record, 0x00, x, y);
				Store(record, 0x08, x, y);
				Store(record, 0x10, targetX, targetY);
			}
			uint info = host.LoadSlotInfo(row);
			Store(record, 0x1C, info != 0 ? memory.ReadUInt32(info + 0xC) : 0);
			host.SetListEntry(memory.ReadUInt32(SlotList), row, record);
		}
	}

	private static void FillListValues(int layout, INativeMemory memory, ISlotWindowHost host)
	{
		for (int row = 0; row < RowCounts[layout]; row++)
		{
			uint info = host.LoadSlotInfo((int)PagedSlot(layout, row, memory));
			uint value = info != 0 ? memory.ReadUInt32(info + 0xC) : 0;
			host.SetListValue(memory.ReadUInt32(SlotList), row, value);
		}
	}

	private static uint PagedSlot(int layout, int row, INativeMemory memory)
	{
		uint offset = 0;
		if (row < PagedRows[layout])
		{
			uint page = memory.ReadUInt32(SlotPage);
			offset = memory.ReadUInt32(page + memory.ReadUInt32(page + 0xEC) * 16 + 0xAC);
		}
		return offset + (uint)row;
	}

	private static bool TryPlace(int layout, int row, INativeMemory memory, out uint x, out uint y, out uint targetX, out uint targetY)
	{
		uint table;
		switch (layout)
		{
			case 0: (x, y, table) = (WideX, WideY, WidePositions); break;
			case 1 when row >= 3: (x, y, table) = (RightX, RowY, RightPositions); break;
			case 1 or 2 or 3: (x, y, table) = (LeftX, RowY, LeftPositions); break;
			default:
				x = y = targetX = targetY = 0;
				return false;
		}
		targetX = memory.ReadUInt32(table + 8 * (uint)row);
		targetY = memory.ReadUInt32(table + 8 * (uint)row + 4);
		return true;
	}

	private static void Store(Span<byte> record, int offset, uint first, uint second)
	{
		Store(record, offset, first);
		Store(record, offset + 4, second);
	}

	private static void Store(Span<byte> record, int offset, uint value) =>
		BinaryPrimitives.WriteUInt32LittleEndian(record[offset..], value);

	// 0x857DEC (wcsncpy, absorbed by the runtime): copies up to TextLength characters, padding with zeros after the end.
	private static void CopyText(Span<byte> destination, INativeMemory memory, uint source)
	{
		int index = 0;
		while (index < TextLength)
		{
			ushort character = memory.ReadUInt16(source + 2 * (uint)index);
			BinaryPrimitives.WriteUInt16LittleEndian(destination[(2 * index)..], character);
			index++;
			if (character == 0)
				break;
		}
		destination[(2 * index)..(2 * TextLength)].Clear();
	}

	private static void CopyText(Span<byte> destination, ReadOnlySpan<byte> source)
	{
		int index = 0;
		while (index < TextLength)
		{
			ushort character = BinaryPrimitives.ReadUInt16LittleEndian(source[(2 * index)..]);
			BinaryPrimitives.WriteUInt16LittleEndian(destination[(2 * index)..], character);
			index++;
			if (character == 0)
				break;
		}
		destination[(2 * index)..(2 * TextLength)].Clear();
	}
}
