using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the ending save prompt's state-0 handler at 0x0040AE34 calls.</summary>
public interface IEndingSaveMenuHost
{
	/// <summary>0x40AE0C: non-zero when the selected character slot (0..4) holds a character (thiscall on the prompt).</summary>
	int CanSave(uint instance);

	/// <summary>0x7354FC: creates a choice list at a position record with <paramref name="count"/> entries (cdecl); zero on failure.</summary>
	uint CreateChoiceList(uint position, int count, int flags);

	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x735C90: sets the text of a list entry (thiscall on the list; text, flags, entry).</summary>
	void SetChoiceText(uint list, uint text, int flags, int index);

	/// <summary>0x736138: sets a list's width (thiscall on the list).</summary>
	void SetListWidth(uint list, float width);

	/// <summary>0x736458: refreshes a list (thiscall on the list).</summary>
	void RefreshList(uint list);
}

/// <summary>The ending save prompt's state-0 handler (first entry of the handler table <c>0x9A3090</c>), which opens its menu.</summary>
public static class EndingSaveMenu
{
	/// <summary>The position record of the choice list.</summary>
	public const uint ChoicePosition = 0x008F9C68;

	/// <summary>The message group of the choice texts.</summary>
	public const int ChoiceGroup = 0x31;

	/// <summary>The choice list width (160.0f).</summary>
	public const uint ChoiceWidth = 0x43200000;

	/// <summary>
	/// Opens the choice list with messages 0x31:0..2 (0x31:0..1 when saving is not possible), sets its width and
	/// refreshes it, then stores state 1 at +0x20 and the list at +0x34.
	/// </summary>
	[Original(0x0040AE34)]
	public static void OpenChoices(uint instance, INativeMemory memory, IEndingSaveMenuHost host)
	{
		int count = host.CanSave(instance) != 0 ? 3 : 2;
		uint list = host.CreateChoiceList(ChoicePosition, count, 4);
		for (int index = 0; index < count; index++)
			host.SetChoiceText(list, host.GetMessage(ChoiceGroup, index), 6, index);
		host.SetListWidth(list, BitConverter.UInt32BitsToSingle(ChoiceWidth));
		host.RefreshList(list);
		memory.WriteUInt32(instance + 0x20, 1);
		memory.WriteUInt32(instance + 0x34, list);
	}
}
