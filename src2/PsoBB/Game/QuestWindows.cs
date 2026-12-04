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

	/// <summary>0x736458: refreshes a label or panel.</summary>
	void RefreshLabel(uint label);

	/// <summary>0x735874: creates a panel from a text; zero on failure.</summary>
	uint CreatePanel(uint text);

	/// <summary>0x736138: sets a panel's width (thiscall on the panel).</summary>
	void SetPanelWidth(uint panel, float width);

	/// <summary>0x6BD4D4: the text of the selected quest record, or zero.</summary>
	uint GetSelectedQuestText();

	/// <summary>0x857E29: <c>swprintf</c> into <paramref name="destination"/>; <paramref name="second"/> is 0 for a one-string format.</summary>
	void FormatText(uint destination, uint format, uint first, uint second);

	/// <summary>0x73A888: creates a button from a text at the given position; zero on failure.</summary>
	uint CreateButton(uint text, float x, float y);

	/// <summary>0x73AE38: sets a button's text (thiscall on the button).</summary>
	void SetButtonText(uint button, uint text, int flags);

	/// <summary>0x793050: the name text of a quest record id.</summary>
	uint GetRecordName(uint id);

	/// <summary>0x736530: lays a list label out (thiscall on the label).</summary>
	void LayoutLabel(uint label);

	/// <summary>0x712624: sets a list label's limit (thiscall on the label).</summary>
	void SetLabelLimit(uint label, float limit);
}

/// <summary>The native services 0x006BC68C calls to take a name from an input box.</summary>
public interface IQuestNameEntryHost
{
	/// <summary>0x78ED14: nonzero when the box holds entered text.</summary>
	int HasInput(uint box);

	/// <summary>0x78ED4C: takes a copy of the box's text (freed by <see cref="FreeText"/>).</summary>
	uint TakeText(uint box);

	/// <summary>0x858C4D: compares two strings; zero when equal.</summary>
	int CompareText(uint text, uint other);

	/// <summary>0x857E98: frees a taken text.</summary>
	void FreeText(uint text);

	/// <summary>0x78ED2C: clears the box's input.</summary>
	void ClearInput(uint box);

	/// <summary>0x813F0C: nonzero when the text is not acceptable as a name.</summary>
	int IsRejected(uint text);

	/// <summary>0x6BC710: stores the text as the quest short name.</summary>
	void StoreShortName(uint text);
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

	/// <summary>The size of the 0xB3AF28 quest name window.</summary>
	public const int TripleHolderSize = 0xA8;

	/// <summary>The <c>"%s %s"</c> format (<c>0x92C4F8</c>) of the quest name with the selected record's text.</summary>
	public const uint NameAndTextFormat = 0x0092C4F8;

	/// <summary>The <c>"%s"</c> format (<c>0x92C4CC</c>) of the quest name alone.</summary>
	public const uint NameOnlyFormat = 0x0092C4CC;

	/// <summary>The quest short name the window shows (<c>0xA95A8C</c>).</summary>
	public const uint QuestShortName = 0x00A95A8C;

	/// <summary>
	/// The 0x006BD31C constructor of the quest name window <see cref="ResourceHolders.DestroyTripleHolder"/> tears down:
	/// base constructor under <paramref name="parent"/>, vtable <c>0xB3AF28</c>, the kind (<c>[0x9CEA38]</c>) at +4; a
	/// panel at +0xA0 from text 0x59 (width 104, refreshed, then 0x791748(0)) when created; a label at +0x9C from text
	/// 0x58 whose text is the quest name (with the selected record's text when there is one) formatted at +0x1C and cut
	/// to 63 characters, placed at (442, 64), refreshed and given bit 0x80 of its word +0x84; and a button at +0xA4 from
	/// text 0x57 at (332, 80) with message 0x48. The original faults when the label is not created.
	/// </summary>
	[Original(0x006BD31C)]
	public static void ConstructTripleHolder(byte[] instance, uint address, uint parent, int kind, IQuestWindowHost host, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(memory);
		host.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AF28);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		uint panel = host.CreatePanel(host.GetText(0x59));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0xA0), panel);
		if (panel != 0)
		{
			host.SetPanelWidth(panel, 104.0f);
			host.RefreshLabel(panel);
			host.Flush(0);
		}
		uint label = host.CreateLabel(host.GetText(0x58), 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x9C), label);
		if (label != 0)
		{
			uint text = host.GetSelectedQuestText();
			if (text != 0)
			{
				host.FormatText(address + 0x1C, NameAndTextFormat, QuestShortName, text);
			}
			else
			{
				host.FormatText(address + 0x1C, NameOnlyFormat, QuestShortName, 0);
			}
			BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(0x9A), 0);
			host.SetLabelText(label, address + 0x1C, 0x81, 0);
		}
		host.SetLabelPosition(label, 442.0f, 64.0f);
		host.RefreshLabel(label);
		memory.WriteUInt16(label + 0x84, (ushort)(memory.ReadUInt16(label + 0x84) | 0x80));
		uint button = host.CreateButton(host.GetText(0x57), 332.0f, 80.0f);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0xA4), button);
		if (button != 0)
		{
			host.SetButtonText(button, host.GetMessageText(0x48), 0x81);
		}
	}

	/// <summary>The 0x006BD2A4 factory: allocates and builds the quest name window, or returns 0 when allocation fails.</summary>
	[Original(0x006BD2A4)]
	public static uint CreateTripleHolder(uint parent, int kind, IQuestWindowHost host, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint address = host.AllocateObject(TripleHolderSize);
		if (address != 0)
		{
			ConstructTripleHolder(host.Resolve(address), address, parent, kind, host, memory);
		}
		return address;
	}

	/// <summary>The size of the 0xB3AF18 quest list window.</summary>
	public const int PairHolderSize = 0x24;

	/// <summary>The quest list records used when <c>[0xAAFDB8]</c> is zero.</summary>
	public const uint QuestListRecords = 0x009CE920;

	/// <summary>The quest list records used when <c>[0xAAFDB8]</c> is set.</summary>
	public const uint AlternateQuestListRecords = 0x009CE9A0;

	/// <summary>
	/// 0x006BD0F8: allocates and builds (constructor inlined) the quest list window
	/// <see cref="ResourceHolders.DestroyPairHolder"/> tears down, or returns 0 when allocation fails: base constructor
	/// under <paramref name="parent"/>, vtable <c>0xB3AF18</c>, the kind (<c>[0x9CEA34]</c>) at +4; selects the record
	/// list (<paramref name="recordList"/>, <c>[0xA95A88]</c>) by <paramref name="alternate"/> (<c>[0xAAFDB8]</c>); a
	/// list label at +0x1C from text 0x5A with one line per 8-byte record up to an id of -1, placed at (216, 144), laid
	/// out with a limit of 39000, then 0x791748(0); and a button at +0x20 from text 0x57 at (332, 80) with message 0x46.
	/// </summary>
	[Original(0x006BD0F8)]
	public static uint CreatePairHolder(uint parent, int kind, bool alternate, IQuestWindowHost host, INativeMemory memory, ref uint recordList)
	{
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(memory);
		uint address = host.AllocateObject(PairHolderSize);
		if (address == 0)
		{
			return 0;
		}
		byte[] instance = host.Resolve(address);
		host.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AF18);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		recordList = alternate ? AlternateQuestListRecords : QuestListRecords;
		uint list = host.CreateLabel(host.GetText(0x5A), 0x19);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C), list);
		for (int index = 0; ; index++)
		{
			uint id = memory.ReadUInt32((uint)(recordList + index * 8));
			if (id == uint.MaxValue)
			{
				break;
			}
			host.SetLabelText(list, host.GetRecordName(id), 6, index);
		}
		host.SetLabelPosition(list, 216.0f, 144.0f);
		host.LayoutLabel(list);
		host.SetLabelLimit(list, 39000.0f);
		host.Flush(0);
		uint button = host.CreateButton(host.GetText(0x57), 332.0f, 80.0f);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x20), button);
		if (button != 0)
		{
			host.SetButtonText(button, host.GetMessageText(0x46), 0x81);
		}
		return address;
	}

	/// <summary>The empty text a name may not be (<c>0x8F8818</c>).</summary>
	public const uint EmptyNameText = 0x008F8818;

	/// <summary>
	/// 0x006BC68C (thiscall on the window holder): takes the text entered in the input box at +0x1C. Returns 0 when there
	/// is no box or no input; when the text is <see cref="EmptyNameText"/> (freed, then the input cleared) or rejected by
	/// 0x813F0C (input cleared, then freed). Otherwise stores it as the quest short name, frees it and returns 1.
	/// </summary>
	[Original(0x006BC68C)]
	public static int AcceptNameEntry(uint holder, INativeMemory memory, IQuestNameEntryHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint box = memory.ReadUInt32(holder + 0x1C);
		if (box == 0 || host.HasInput(box) == 0)
		{
			return 0;
		}
		uint text = host.TakeText(box);
		if (host.CompareText(text, EmptyNameText) == 0)
		{
			host.FreeText(text);
			host.ClearInput(memory.ReadUInt32(holder + 0x1C));
			return 0;
		}
		if (host.IsRejected(text) != 0)
		{
			host.ClearInput(memory.ReadUInt32(holder + 0x1C));
			host.FreeText(text);
			return 0;
		}
		host.StoreShortName(text);
		host.FreeText(text);
		return 1;
	}
}
