using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the character-select rows at 0x00405BD4..0x00406684 call.</summary>
public interface ICharacterSelectRowsHost
{
	/// <summary>0x7127B0: releases a handle (thiscall on the handle).</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x40F6E8: resets a menu's selection state (thiscall on the menu).</summary>
	void ResetMenu(uint menu);

	/// <summary>0x414B68: clears the four row flags of a row list (thiscall on the list).</summary>
	void ResetRowList(uint list);

	/// <summary>0x40FBFC: non-zero when the menu's progress value <paramref name="index"/> has reached its threshold (thiscall, one argument).</summary>
	int MenuProgressReached(uint menu, int index);

	/// <summary>0x6C44D0: the info record of character slot <paramref name="slot"/>, or zero when the slot is unused (cdecl).</summary>
	uint GetSlotInfo(int slot);

	/// <summary>0x7087DC: widens a narrow string into a shared buffer and returns the buffer (cdecl).</summary>
	uint WidenText(uint text);

	/// <summary>0x857FED: wcscpy (cdecl destination, source).</summary>
	void CopyWideString(uint destination, uint source);

	/// <summary>0x792FE8: the text pointer of entry <paramref name="index"/> in text list <paramref name="list"/> (cdecl).</summary>
	uint GetText(int list, int index);

	/// <summary>0x414A24: adds a row from a record of index, text, count and position (thiscall on the list, one argument).</summary>
	void AddRow(uint list, uint record);

	/// <summary>0x735708: creates a label at a position record of two floats with room for <paramref name="lines"/> lines (cdecl).</summary>
	uint CreateLabel(ReadOnlySpan<float> position, int lines);

	/// <summary>0x735C90: sets a label's text (thiscall on the label; text, flags, extra).</summary>
	void SetLabelText(uint label, uint text, int flags, int extra);

	/// <summary>0x736390: lays the label out at a width (thiscall on the label, one float).</summary>
	void SetLabelWidth(uint label, float width);
}

/// <summary>
/// The character-select rows: a screen of kind +0x20 (0 four slots, 1 four slots and three extras, 2 three extras)
/// with menus +0x30/+0x34, row lists +0x38/+0x3C, the highlight list +0x40 and the caption label +0x50.
/// </summary>
public static class CharacterSelectRows
{
	/// <summary>The row text buffer (wide).</summary>
	public const uint RowText = 0x00A3AB60;

	/// <summary>The row record passed to the row lists: index, text, count, x, y.</summary>
	public const uint RowRecord = 0x00A3AB80;

	/// <summary>The scale globals reset by <see cref="ResetScales"/>.</summary>
	public const uint Scales = 0x00A3AB94;

	/// <summary>The four slot row positions of kind 0.</summary>
	public const uint SlotPositions = 0x008F8908;

	/// <summary>The three extra row positions of kind 1.</summary>
	public const uint ExtraPositions = 0x008F8928;

	/// <summary>The slot row positions of kind 1 and the extra row positions of kind 2.</summary>
	public const uint WidePositions = 0x008F8940;

	/// <summary>The highlight height added to the row y.</summary>
	public const uint HighlightHeight = 0x008F8984;

	/// <summary>The highlight width added to the row x.</summary>
	public const uint HighlightWidth = 0x008F8988;

	/// <summary>The text list of the caption and the empty-slot label.</summary>
	public const int TextList = 0x17;

	/// <summary>The empty-slot label in <see cref="TextList"/>.</summary>
	public const int EmptySlotText = 0x1C;

	/// <summary>
	/// Releases the ten handles +0x54..+0x78 and resets the menus and lists of the kind; then while the status object
	/// (+0x2C) counts up, drops the caption and sets +0x24 to 2, otherwise after step 10 (+0x1C) creates the caption once.
	/// </summary>
	[Original(0x00405BD4)]
	public static void ResetRows(uint instance, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		for (uint offset = 0x54; offset <= 0x78; offset += 4)
			ReleaseHeldHandle(instance + offset, memory, host);
		uint kind = memory.ReadUInt32(instance + 0x20);
		if (kind == 0)
		{
			host.ResetMenu(memory.ReadUInt32(instance + 0x30));
			host.ResetRowList(memory.ReadUInt32(instance + 0x38));
			ClearHighlights(memory.ReadUInt32(instance + 0x40), memory);
		}
		else if (kind == 1)
		{
			host.ResetMenu(memory.ReadUInt32(instance + 0x30));
			host.ResetMenu(memory.ReadUInt32(instance + 0x34));
			host.ResetRowList(memory.ReadUInt32(instance + 0x38));
			host.ResetRowList(memory.ReadUInt32(instance + 0x3C));
			ClearHighlights(memory.ReadUInt32(instance + 0x40), memory);
			NativeObjects.ReleaseChild(instance, 0x48, memory);
			NativeObjects.ReleaseChild(instance, 0x4C, memory);
		}
		else if (kind == 2)
		{
			host.ResetMenu(memory.ReadUInt32(instance + 0x34));
			host.ResetRowList(memory.ReadUInt32(instance + 0x3C));
		}
		uint status = memory.ReadUInt32(instance + 0x2C);
		if ((int)memory.ReadUInt32(status + 0x1C) > 0)
		{
			ReleaseHeldHandle(instance + 0x50, memory, host);
			memory.WriteUInt32(instance + 0x24, 2);
			return;
		}
		if ((int)memory.ReadUInt32(instance + 0x1C) <= 10 || memory.ReadUInt32(instance + 0x50) != 0)
			return;
		memory.WriteUInt32(instance + 0x50, CreateCaption(instance, 0, 0, memory, host));
	}

	/// <summary>
	/// Once the kind's menu is ready, adds the rows of the kind from the slot infos (with a highlight for each slot
	/// info flagged 1) and sets +0x24 to 14.
	/// </summary>
	[Original(0x00405F64)]
	public static void FillRows(uint instance, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0x20);
		if (IsMenuReady(instance, (int)kind, memory, host) == 0)
			return;
		switch (kind)
		{
			case 0:
				AddSlotRows(instance, SlotPositions, memory, host);
				break;
			case 1:
				AddSlotRows(instance, WidePositions, memory, host);
				AddExtraRows(instance, ExtraPositions, memory, host);
				break;
			case 2:
				AddExtraRows(instance, WidePositions, memory, host);
				break;
		}
		memory.WriteUInt32(instance + 0x24, 14);
	}

	/// <summary>The progress check of menu +0x30 (kinds 0 and 1) or +0x34 (kind 2); zero for any other kind.</summary>
	[Original(0x004062F8)]
	public static int IsMenuReady(uint instance, int kind, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		if (kind < 0)
			return 0;
		if (kind <= 1)
			return host.MenuProgressReached(memory.ReadUInt32(instance + 0x30), 2);
		if (kind == 2)
			return host.MenuProgressReached(memory.ReadUInt32(instance + 0x34), 2);
		return 0;
	}

	/// <summary>Stores the scales 1, 8 and 1.5 at <c>0xA3AB94..9C</c>.</summary>
	[Original(0x00406354)]
	public static void ResetScales(INativeMemory memory)
	{
		memory.WriteUInt32(Scales, 0x3F800000);
		memory.WriteUInt32(Scales + 4, 0x41000000);
		memory.WriteUInt32(Scales + 8, 0x3FC00000);
	}

	/// <summary>
	/// Creates the caption label with text <paramref name="textIndex"/> of list 0x17 at (24 or 128, 182) for argument 0
	/// (24 when the kind is 2) or (431, 182) for argument 2.
	/// </summary>
	/// <exception cref="NotSupportedException">Any other argument, for which the original passes an unset stack position.</exception>
	[Original(0x00406374)]
	public static uint CreateCaption(uint instance, int argument, int textIndex, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		uint x;
		if (argument == 0)
			x = memory.ReadUInt32(instance + 0x20) == 2 ? 0x41C00000u : 0x43000000u;
		else if (argument == 2)
			x = 0x43D78000;
		else
			throw new NotSupportedException($"The caption position for argument {argument} is left unset by the original.");
		ReadOnlySpan<float> position = [BitConverter.UInt32BitsToSingle(x), BitConverter.UInt32BitsToSingle(0x43360000)];
		uint label = host.CreateLabel(position, 1);
		host.SetLabelText(label, host.GetText(TextList, textIndex), 0x21, 0);
		memory.WriteUInt16(label + 0x84, (ushort)(memory.ReadUInt16(label + 0x84) | 0xC0));
		host.SetLabelWidth(label, BitConverter.UInt32BitsToSingle(0x433E0000));
		return label;
	}

	/// <summary>
	/// Appends a highlight to the list: the position pair, the pair plus (<c>[0x8F8988]</c>, <c>[0x8F8984]</c>) and a
	/// cleared flag, then counts it (+0x20).
	/// </summary>
	[Original(0x00406624)]
	public static void AddHighlight(uint list, uint position, INativeMemory memory)
	{
		uint count = memory.ReadUInt32(list + 0x20);
		uint record = list + 0x28 + count * 32;
		uint x = memory.ReadUInt32(position), y = memory.ReadUInt32(position + 4);
		memory.WriteUInt32(record, x);
		memory.WriteUInt32(record + 4, y);
		float width = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(HighlightWidth));
		float height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(HighlightHeight));
		memory.WriteUInt32(record + 8, BitConverter.SingleToUInt32Bits((float)((double)width + BitConverter.UInt32BitsToSingle(x))));
		memory.WriteUInt32(record + 12, BitConverter.SingleToUInt32Bits((float)((double)height + BitConverter.UInt32BitsToSingle(y))));
		memory.WriteUInt32(list + 0x1A8 + count * 4, 0);
		memory.WriteUInt32(list + 0x20, count + 1);
	}

	/// <summary>Clears the flag (+0x1A8) of every highlight and the count (+0x20).</summary>
	[Original(0x00406684)]
	public static void ClearHighlights(uint list, INativeMemory memory)
	{
		for (uint index = 0; index < memory.ReadUInt32(list + 0x20); index++)
			memory.WriteUInt32(list + 0x1A8 + index * 4, 0);
		memory.WriteUInt32(list + 0x20, 0);
	}

	private static void AddSlotRows(uint instance, uint positions, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		for (int slot = 0; slot < 4; slot++)
		{
			uint position = positions + 8 * (uint)slot;
			AddRow(memory.ReadUInt32(instance + 0x38), slot, (uint)slot, position, memory, host);
			uint info = host.GetSlotInfo(slot);
			if (info != 0 && memory.ReadUInt32(info + 0xC) == 1)
				AddHighlight(memory.ReadUInt32(instance + 0x40), position, memory);
		}
	}

	private static void AddExtraRows(uint instance, uint positions, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		for (int row = 0; row < 3; row++)
			AddRow(memory.ReadUInt32(instance + 0x3C), 4 + row, (uint)row, positions + 8 * (uint)row, memory, host);
	}

	private static void AddRow(uint list, int slot, uint row, uint position, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		// The original reads the info's name before its null check, so a null info reads address 0.
		uint info = host.GetSlotInfo(slot);
		host.CopyWideString(RowText, host.WidenText(memory.ReadUInt32(info)));
		memory.WriteUInt32(RowRecord, row);
		memory.WriteUInt32(RowRecord + 4, info != 0 ? RowText : host.GetText(TextList, EmptySlotText));
		memory.WriteUInt32(RowRecord + 8, info != 0 ? memory.ReadUInt32(info + 8) + 1 : 0);
		memory.WriteUInt32(RowRecord + 12, memory.ReadUInt32(position));
		memory.WriteUInt32(RowRecord + 16, memory.ReadUInt32(position + 4));
		host.AddRow(list, RowRecord);
	}

	private static void ReleaseHeldHandle(uint holder, INativeMemory memory, ICharacterSelectRowsHost host)
	{
		uint handle = memory.ReadUInt32(holder);
		if (handle == 0)
			return;
		host.ReleaseHandle(handle);
		memory.WriteUInt32(holder, 0);
	}
}
