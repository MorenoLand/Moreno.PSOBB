using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the bitmask choice window (<see cref="BitmaskChoiceWindow"/>).</summary>
public interface IBitmaskChoiceWindowHost
{
	/// <summary>0x0064A428: computes the choice bitmask at <c>0xA8F4FC</c> from a value passed in <c>eax</c> (the body of the cdecl function at 0x0064A424).</summary>
	void ComputeMask(uint value);

	/// <summary>0x0073EC50: the address of record <paramref name="id"/> of the table at <c>0x00971F40</c> (cdecl).</summary>
	uint LookupRecord(uint id);

	/// <summary>0x007354FC: creates a window with <paramref name="count"/> items from a record and a value (cdecl, three arguments); zero on failure.</summary>
	uint CreateWindow(uint record, int count, uint value);

	/// <summary>0x0078B1C4: the multiplayer session kind (cdecl); 1 is a local session.</summary>
	uint GetSessionKind();

	/// <summary>0x00792FE8: looks up a text by group and id (cdecl, two arguments).</summary>
	uint GetText(uint group, uint id);

	/// <summary>0x00735C90: adds an item to a window from a text, a style word and an index (thiscall, three arguments, ret 0xC).</summary>
	void AddItem(uint window, uint text, uint style, int index);

	/// <summary>0x00736138: lays the window's items out for a width given as float bits (thiscall, one argument, ret 4).</summary>
	void LayoutItems(uint window, uint width);

	/// <summary>0x007361D0: places the window from two floats given as bits (thiscall, two arguments, ret 8).</summary>
	void PlaceWindow(uint window, uint first, uint second);

	/// <summary>0x00736458: refreshes the window (thiscall).</summary>
	void RefreshWindow(uint window);

	/// <summary>0x00791748: flushes the UI with the given value (cdecl, one argument).</summary>
	void FlushUi(uint value);

	/// <summary>0x00717D68: sets bit 3 of the word at +0x1E of the record at +0x38 of the object at <c>0xA98478</c>, when both exist (cdecl).</summary>
	void MarkActiveWindow();
}

/// <summary>
/// The choice window builder of the owners that keep the window at +0xB0: it lists the set bits of the choice bitmask
/// (<c>0xA8F4FC</c>) in one of three layouts selected by <c>0xAAFDB8</c> and creates a window with one item per bit.
/// </summary>
public static class BitmaskChoiceWindow
{
	/// <summary>The choice bitmask.</summary>
	public const uint MaskGlobal = 0x00A8F4FC;

	/// <summary>The saved choice bitmask copied to <see cref="MaskGlobal"/> when <see cref="UseSavedMaskGlobal"/> is set.</summary>
	public const uint SavedMaskGlobal = 0x00A8F500;

	/// <summary>The flag that selects the saved bitmask.</summary>
	public const uint UseSavedMaskGlobal = 0x00A95624;

	/// <summary>The layout (0, 1 or 2).</summary>
	public const uint ModeGlobal = 0x00AAFDB8;

	/// <summary>The float a window's width at +0x3C is compared with.</summary>
	public const uint WidthLimitGlobal = 0x0093642C;

	/// <summary>The text ids of the items of layout 0 (17 dwords).</summary>
	public const uint FirstTextTable = 0x00936300;

	/// <summary>The text ids of the items of layout 1 (17 dwords).</summary>
	public const uint SecondTextTable = 0x00936340;

	/// <summary>The text ids of the items of layout 2 (10 dwords).</summary>
	public const uint ThirdTextTable = 0x00936430;

	/// <summary>The text shown for every item in a local session.</summary>
	public const uint LocalSessionText = 0x00A48BA0;

	private const uint WindowOffset = 0xB0;
	private const uint MaskSourceOffset = 0x154;
	private const uint ArgumentOffset = 0xB8;
	private const uint RecordId = 0x34;
	private const uint TextGroup = 0xA;
	private const uint ItemStyle = 0xE;
	private const uint WindowWidth = 0x43900000;
	private const uint WindowHeight = 0x43200000;

	/// <summary>
	/// Lists the bit numbers of the set bits of the mask into the dword list at <paramref name="listBase"/> (bit 0 stores a zero and counts, the
	/// others store their number) after zeroing <paramref name="clearCount"/> dwords at <paramref name="clearStart"/>; returns the entry count.
	/// </summary>
	private static int FillList(uint instance, uint listBase, uint clearStart, int clearCount, int bitCount, INativeMemory memory)
	{
		for (int index = 0; index < clearCount; index++)
			memory.WriteUInt32(instance + clearStart + 4u * (uint)index, 0);
		uint mask = memory.ReadUInt32(MaskGlobal);
		int count = 0;
		memory.WriteUInt32(instance + listBase, 0);
		if ((mask & 1) != 0)
			count = 1;
		for (int bit = 1; bit < bitCount; bit++)
		{
			if ((mask & (1u << bit)) != 0)
			{
				memory.WriteUInt32(instance + listBase + 4u * (uint)count, (uint)bit);
				count++;
			}
		}
		return count;
	}

	/// <summary>
	/// 0x00649CEC (thiscall, one argument, ret 4): unless the window at +0xB0 exists, picks the bitmask, lists its bits, creates the window with an
	/// item per bit (the local session text, or the text of the bit's table entry), sets its flags and layout, then marks the active window
	/// and stores the argument's low word at +0xB8.
	/// </summary>
	/// <param name="instance">The owner.</param>
	/// <param name="argument">The value passed to the window and stored at +0xB8.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649CEC)]
	public static void Build(uint instance, uint argument, INativeMemory memory, IBitmaskChoiceWindowHost host)
	{
		if (memory.ReadUInt32(instance + WindowOffset) != 0)
			return;
		if (memory.ReadUInt32(UseSavedMaskGlobal) != 0)
			memory.WriteUInt32(MaskGlobal, memory.ReadUInt32(SavedMaskGlobal));
		else
			host.ComputeMask(memory.ReadUInt32(instance + MaskSourceOffset));

		uint mode = memory.ReadUInt32(ModeGlobal);
		int count = mode switch
		{
			0 => FillList(instance, 0xCC, 0xD0, 16, 17, memory),
			1 => FillList(instance, 0x110, 0x114, 16, 17, memory),
			2 => FillList(instance, 0x110, 0x114, 9, 10, memory),
			_ => 0,
		};
		if (count > 0)
		{
			uint record = host.LookupRecord(RecordId);
			uint window = host.CreateWindow(record, count, argument);
			memory.WriteUInt32(instance + WindowOffset, window);
			if (window != 0)
				FillWindow(instance, memory, host);
			host.FlushUi(0);
		}
		host.MarkActiveWindow();
		memory.WriteUInt16(instance + ArgumentOffset, (ushort)argument);
	}

	private static void FillWindow(uint instance, INativeMemory memory, IBitmaskChoiceWindowHost host)
	{
		uint mode = memory.ReadUInt32(ModeGlobal);
		(uint table, int entries) = mode switch
		{
			0 => (FirstTextTable, 17),
			1 => (SecondTextTable, 17),
			2 => (ThirdTextTable, 10),
			_ => (0u, 0),
		};
		int item = 0;
		for (int bit = 0; bit < entries; bit++)
		{
			if ((memory.ReadUInt32(MaskGlobal) & (1u << bit)) == 0)
				continue;
			uint text = host.GetSessionKind() == 1 ? LocalSessionText : host.GetText(TextGroup, memory.ReadUInt32(table + 4u * (uint)bit));
			host.AddItem(memory.ReadUInt32(instance + WindowOffset), text, ItemStyle, item);
			item++;
		}
		uint window = memory.ReadUInt32(instance + WindowOffset);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x10));
		window = memory.ReadUInt32(instance + WindowOffset);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x200));
		window = memory.ReadUInt32(instance + WindowOffset);
		host.LayoutItems(window, WindowWidth);
		window = memory.ReadUInt32(instance + WindowOffset);
		float current = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(window + 0x3C));
		float limit = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(WidthLimitGlobal));
		if (current > limit)
		{
			host.PlaceWindow(window, WindowWidth, WindowHeight);
			window = memory.ReadUInt32(instance + WindowOffset);
		}
		host.RefreshWindow(window);
	}
}
