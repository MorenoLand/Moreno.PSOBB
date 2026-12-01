using PsoBB.Core;

namespace PsoBB.Save;

/// <summary>The native services the save-check prompt's message helpers at 0x004080AC..0x0040835C call.</summary>
public interface ISaveCheckPromptMessagesHost
{
	/// <summary>0x792FE8: looks up a message by group and id and returns its text (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x7AB534: draws a text line at (x, y) (cdecl x, y, text).</summary>
	void DrawText(float x, float y, uint text);

	/// <summary>0x41560C: registers the language's texture list held at <c>0xA3B1CC</c>.</summary>
	void RegisterTexturesA3B1CC();

	/// <summary>0x415A28: registers the language's texture list at <c>0xA3B1D4</c> unless one is held.</summary>
	void RegisterTexturesA3B1D4();

	/// <summary>0x7BC4E8: advances the spinner frame at <c>0xAAE6C0</c> (wrapping at 30).</summary>
	void AdvanceSpinner();

	/// <summary>0x7BC508: draws the spinner.</summary>
	void DrawSpinner();
}

/// <summary>
/// The save-check prompt's message helpers: the message drawn for its kind (+0x24), opening the held prompt with a kind,
/// its choice and the globals at <c>0xA3ACF8..0xA3AD08</c>.
/// </summary>
public static class SaveCheckPromptMessages
{
	/// <summary>The scale globals reset by <see cref="ResetScales"/>.</summary>
	public const uint Scales = 0x00A3ACF8;

	/// <summary>The message group of the prompt texts.</summary>
	public const int MessageGroup = 0x36;

	/// <summary>The text x position.</summary>
	public const float TextX = 23f;

	/// <summary>The text y position.</summary>
	public const float TextY = 331f;

	/// <summary>The message id per kind 0..12 from the jump table at <c>0x8F8EC4</c>; kind 0 draws nothing.</summary>
	private static readonly int[] MessageIds = [0, 1, 2, 3, 4, 5, 6, 9, 0xC, 0xE, 0xC, 3, 0x14];

	/// <summary>Draws the message of the prompt's kind at +0x24 (thiscall); kinds above 12 (unsigned) use message 13.</summary>
	[Original(0x004080AC)]
	public static void DrawMessage(uint instance, INativeMemory memory, ISaveCheckPromptMessagesHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0x24);
		if (kind == 0)
			return;
		int id = kind < (uint)MessageIds.Length ? MessageIds[kind] : 0xD;
		host.DrawText(TextX, TextY, host.GetMessage(MessageGroup, id));
	}

	/// <summary>Puts the held prompt in state 2 (+0x1C) with <paramref name="kind"/> at +0x24 (cdecl); nothing without a prompt.</summary>
	[Original(0x00408200)]
	public static void Open(uint kind, INativeMemory memory)
	{
		uint prompt = memory.ReadUInt32(SaveCheckPrompt.Instance);
		if (prompt == 0)
			return;
		memory.WriteUInt32(prompt + 0x1C, 2);
		memory.WriteUInt32(prompt + 0x24, kind);
	}

	/// <summary>Returns the prompt's choice at <c>0xA3AD04</c>.</summary>
	[Original(0x0040821C)]
	public static uint ReadChoice(INativeMemory memory) => memory.ReadUInt32(SaveCheckPrompt.Choice);

	/// <summary>Stores the scales 1, 8 and 1.5 at <c>0xA3ACF8..0xA3AD00</c>.</summary>
	[Original(0x00408224)]
	public static void ResetScales(INativeMemory memory)
	{
		memory.WriteUInt32(Scales, 0x3F800000);
		memory.WriteUInt32(Scales + 4, 0x41000000);
		memory.WriteUInt32(Scales + 8, 0x3FC00000);
	}

	/// <summary>Clears the prompt and choice globals, then registers the two texture lists.</summary>
	[Original(0x00408244)]
	public static void Reset(INativeMemory memory, ISaveCheckPromptMessagesHost host)
	{
		memory.WriteUInt32(SaveCheckPrompt.Instance, 0);
		memory.WriteUInt32(SaveCheckPrompt.Choice, 0);
		host.RegisterTexturesA3B1CC();
		host.RegisterTexturesA3B1D4();
	}

	/// <summary>Advances and draws the spinner.</summary>
	[Original(0x0040835C)]
	public static void StepSpinner(ISaveCheckPromptMessagesHost host)
	{
		host.AdvanceSpinner();
		host.DrawSpinner();
	}
}
