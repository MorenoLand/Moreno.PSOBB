using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the slot screen's build step and texture handlers at 0x0040AF00..0x0040B114 call.</summary>
public interface ISlotScreenHost
{
	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x414D60: creates the panels held at <c>0xA3B1A0..</c> under the parent (cdecl).</summary>
	void CreatePanels(uint parent);

	/// <summary>0x40E2F0: creates the summary windows held at <c>0xA3AE40..</c> under the parent (cdecl).</summary>
	void CreateSummaryWindows(uint parent);

	/// <summary>0x40D520: creates the frame windows held at <c>0xA3AE0C</c> under the parent (cdecl).</summary>
	void CreateFrameWindows(uint parent);

	/// <summary>0x414C94: moves a panel to the (x, y) float pair at <paramref name="position"/> (thiscall on the panel).</summary>
	void MovePanel(uint panel, uint position);

	/// <summary>0x40D3AC: hands a frame window its 0x2C-byte placement record (thiscall on the window, one argument).</summary>
	void SetFrameRecord(uint window, ReadOnlySpan<byte> record);

	/// <summary>0x6C4480: the character record lookup for a slot (cdecl); zero when there is none.</summary>
	uint FindCharacterRecord(int slot);

	/// <summary>0x7087DC: widens a narrow string into a shared buffer and returns the buffer (cdecl).</summary>
	uint WidenText(uint text);

	/// <summary>0x857E29: <c>swprintf</c> of a format with no arguments into <paramref name="destination"/> (cdecl).</summary>
	void FormatMessage(Span<byte> destination, uint format);

	/// <summary>0x40E3F8: copies a 0x224-byte slot record into a summary window (thiscall on the window, one argument).</summary>
	void SetSummaryRecord(uint window, ReadOnlySpan<byte> record);

	/// <summary>0x4088B8: creates a 0x2C-byte child task of the given type under the parent (cdecl parent, type, flags).</summary>
	uint CreateChild(uint parent, int type, int flags);

	/// <summary>0x829DE0: releases a texture list (thiscall on the list).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x81A934: registers a texture list under its archive name (cdecl name, list).</summary>
	void RegisterTextureList(uint name, uint list);
}

/// <summary>
/// The slot screen's state-0 step (first entry of the step table <c>0x9A30B4</c>), which builds the slot windows, and
/// the screen's "f512_multiplay" texture list.
/// </summary>
public static class SlotScreen
{
	/// <summary>The panel held at <c>0xA3B1A4</c>, created and moved by the build step.</summary>
	public const uint MainPanel = 0x00A3B1A4;

	/// <summary>The position the main panel moves to.</summary>
	public const uint MainPanelPosition = 0x008F9CA8;

	/// <summary>The frame window the build step fills.</summary>
	public const uint FrameWindow = 0x00A3AE0C;

	/// <summary>The summary windows the build step fills, one per row.</summary>
	public const uint SummaryWindows = 0x00A3AE40;

	/// <summary>The target positions of the rows (x, y float pairs).</summary>
	public const uint RowPositions = 0x008F9C88;

	/// <summary>The message group of the empty-slot text.</summary>
	public const int EmptySlotGroup = 0x30;

	/// <summary>The global holding the registered texture list.</summary>
	public const uint TexturesHeld = 0x00A3AD78;

	/// <summary>The "f512_multiplay" texture list.</summary>
	public const uint Textures = 0x009A30D4;

	/// <summary>The archive name "f512_multiplay".</summary>
	public const uint ArchiveName = 0x008F9D00;

	/// <summary>The rows the build step fills.</summary>
	public const int Rows = 4;

	/// <summary>The wide characters copied into a text field.</summary>
	public const int TextLength = 0x3F;

	private const uint StartX = 0x43300000;
	private const uint StartY = 0x43360000;
	private const uint SizeWidth = 0x43620000;
	private const uint SizeHeight = 0x42180000;
	private const uint FrameColor = 0x0036BC88;

	/// <summary>
	/// Creates the panels and windows not held yet, moves the main panel, fills the frame and summary windows of the
	/// four rows (a slot's character name or message 0x30:1), creates children 0x18/0x19 at +0x28/+0x2C, then state 1.
	/// </summary>
	[Original(0x0040AF00)]
	public static void StepBuild(uint instance, INativeMemory memory, ISlotScreenHost host)
	{
		if (memory.ReadUInt32(MainPanel) == 0)
			host.CreatePanels(instance);
		if (memory.ReadUInt32(SummaryWindows) == 0)
			host.CreateSummaryWindows(instance);
		if (memory.ReadUInt32(FrameWindow) == 0)
			host.CreateFrameWindows(instance);
		host.MovePanel(memory.ReadUInt32(MainPanel), MainPanelPosition);
		Span<byte> frame = stackalloc byte[0x2C];
		Span<byte> summary = stackalloc byte[0x224];
		for (int row = 0; row < Rows; row++)
		{
			uint targetX = memory.ReadUInt32(RowPositions + 8 * (uint)row);
			uint targetY = memory.ReadUInt32(RowPositions + 8 * (uint)row + 4);
			frame.Clear();
			Store(frame, 0x00, StartX, StartY);
			Store(frame, 0x08, targetX, targetY);
			Store(frame, 0x10, StartX, StartY);
			Store(frame, 0x18, SizeWidth, SizeHeight);
			Store(frame, 0x20, FrameColor, 0);
			host.SetFrameRecord(memory.ReadUInt32(FrameWindow), frame);

			// 0x86B688 (memset, absorbed by the runtime) clears the summary record.
			summary.Clear();
			Store(summary, 0x00, StartX, StartY);
			Store(summary, 0x08, StartX, StartY);
			Store(summary, 0x10, targetX, targetY);
			Store(summary, 0x18, SizeWidth, SizeHeight);
			if (host.FindCharacterRecord(row) != 0)
				CopyText(summary[0x20..], memory, host.WidenText(host.FindCharacterRecord(row) + 0xC));
			else
				host.FormatMessage(summary[0x20..], host.GetMessage(EmptySlotGroup, 1));
			host.SetSummaryRecord(memory.ReadUInt32(SummaryWindows + 4 * (uint)row), summary);
		}
		memory.WriteUInt32(instance + 0x28, host.CreateChild(instance, 0x18, 0));
		memory.WriteUInt32(instance + 0x2C, host.CreateChild(instance, 0x19, 0));
		memory.WriteUInt32(instance + 0x1C, 1);
	}

	/// <summary>Releases the texture list held at <c>0xA3AD78</c>, if any, and clears the global.</summary>
	[Original(0x0040B0F8)]
	public static void ReleaseTextures(INativeMemory memory, ISlotScreenHost host)
	{
		uint list = memory.ReadUInt32(TexturesHeld);
		if (list == 0)
			return;
		host.ReleaseTextureList(list);
		memory.WriteUInt32(TexturesHeld, 0);
	}

	/// <summary>Holds the "f512_multiplay" texture list at <c>0xA3AD78</c> and registers it under its archive name.</summary>
	[Original(0x0040B114)]
	public static void RegisterTextures(INativeMemory memory, ISlotScreenHost host)
	{
		memory.WriteUInt32(TexturesHeld, Textures);
		host.RegisterTextureList(ArchiveName, Textures);
	}

	private static void Store(Span<byte> record, int offset, uint first, uint second)
	{
		BinaryPrimitives.WriteUInt32LittleEndian(record[offset..], first);
		BinaryPrimitives.WriteUInt32LittleEndian(record[(offset + 4)..], second);
	}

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
}
