using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native UI services the quest window constructors call.</summary>
public interface IQuestWindowHost
{
	/// <summary>0x8193CC: the base constructor, given the parent.</summary>
	void ConstructBase(byte[] instance, uint parent);

	/// <summary>0x5CABA4: allocates an object; zero on failure.</summary>
	uint AllocateObject(int size);

	/// <summary>Resolves an allocated object to its bytes.</summary>
	byte[] Resolve(uint address);

	/// <summary>0x78EBA4: builds a message box (thiscall on the box) owned by <paramref name="owner"/>.</summary>
	void ConstructBox(uint box, uint owner, int width, int mode, int visible, uint style);

	/// <summary>0x73EC50: the text with the given id.</summary>
	uint GetText(int id);

	/// <summary>0x78ED84: sets a box's title text.</summary>
	void SetBoxTitle(uint box, uint text);

	/// <summary>0x779DF0: sets a box's body text.</summary>
	void SetBoxBody(uint box, uint text);

	/// <summary>0x73EC80: the default box colour.</summary>
	uint GetDefaultColor();

	/// <summary>0x78EDB8: sets a box's colour.</summary>
	void SetBoxColor(uint box, uint color);

	/// <summary>0x78EE74: lays a box out.</summary>
	void LayoutBox(uint box);

	/// <summary>0x791748: flushes the UI with the given value.</summary>
	void Flush(int value);

	/// <summary>0x735708: creates a label from a text; zero on failure.</summary>
	uint CreateLabel(uint text, int flags);

	/// <summary>0x7930DC: the message text with the given id.</summary>
	uint GetMessageText(int id);

	/// <summary>0x735C90: sets a label's text (thiscall on the label).</summary>
	void SetLabelText(uint label, uint text, int flags, int extra);

	/// <summary>0x7361D0: places a label.</summary>
	void SetLabelPosition(uint label, float x, float y);

	/// <summary>0x736458: refreshes a label.</summary>
	void RefreshLabel(uint label);
}

/// <summary>The quest window holders that <see cref="ResourceHolders"/> tears down.</summary>
public static class QuestWindows
{
	/// <summary>The size of the 0xB3AF08 window holder and of its message box.</summary>
	public const int MarkedHolderSize = 0x24;

	/// <summary>
	/// The 0x006BCF6C constructor of the window holder <see cref="ResourceHolders.DestroyMarkedHolder"/> tears down:
	/// base constructor under <paramref name="parent"/>, vtable <c>0xB3AF08</c>, the kind (<c>[0x9CEA30]</c>) at +4; a
	/// message box at +0x1C (texts 0xD3/0xD4, default colour, laid out, then 0x791748(0)) when it allocates; a label at
	/// +0x20 from text 0x58 with message 0x47, placed at (442, 84), refreshed and given bit 0x80 of its word +0x84. The
	/// original faults when the label is not created.
	/// </summary>
	[Original(0x006BCF6C)]
	public static void ConstructMarkedHolder(byte[] instance, uint address, uint parent, int kind, uint style, IQuestWindowHost host, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(memory);
		host.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AF08);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		uint box = host.AllocateObject(MarkedHolderSize);
		if (box != 0)
		{
			host.ConstructBox(box, address, 8, 0, 1, style);
		}
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C), box);
		if (box != 0)
		{
			host.SetBoxTitle(box, host.GetText(0xD3));
			host.SetBoxBody(box, host.GetText(0xD4));
			host.SetBoxColor(box, host.GetDefaultColor());
			host.LayoutBox(box);
			host.Flush(0);
		}
		uint label = host.CreateLabel(host.GetText(0x58), 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x20), label);
		if (label != 0)
		{
			host.SetLabelText(label, host.GetMessageText(0x47), 0x81, 0);
		}
		host.SetLabelPosition(label, 442.0f, 84.0f);
		host.RefreshLabel(label);
		memory.WriteUInt16(label + 0x84, (ushort)(memory.ReadUInt16(label + 0x84) | 0x80));
	}

	/// <summary>The 0x006BCEF8 factory: allocates and builds the window holder, or returns 0 when allocation fails.</summary>
	[Original(0x006BCEF8)]
	public static uint CreateMarkedHolder(uint parent, int kind, uint style, IQuestWindowHost host, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint address = host.AllocateObject(MarkedHolderSize);
		if (address != 0)
		{
			ConstructMarkedHolder(host.Resolve(address), address, parent, kind, style, host, memory);
		}
		return address;
	}
}
