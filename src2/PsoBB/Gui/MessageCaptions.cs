namespace PsoBB.Gui;

/// <summary>The native services the message caption builders at 0x0040287C..0x00402954 call.</summary>
public interface IMessageCaptionHost
{
	/// <summary>0x73CD8C: creates a 0x28-byte caption from an owner and an argument (cdecl); zero on failure.</summary>
	uint CreateCaption(uint owner, uint argument);

	/// <summary>0x73CE70: sets a caption's text, a value and its width (thiscall on the caption, three arguments).</summary>
	void SetCaptionText(uint caption, uint text, uint value, float width);

	/// <summary>0x73D148: applies a mode to the caption's second label (thiscall on the caption, one argument).</summary>
	void SetCaptionMode(uint caption, int mode);

	/// <summary>0x73D230: refreshes the caption's two labels (thiscall on the caption).</summary>
	void RefreshCaption(uint caption);

	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x86B688: fills <paramref name="size"/> bytes with <paramref name="value"/> (cdecl memset).</summary>
	void FillMemory(uint destination, int value, int size);

	/// <summary>0x857E29: <c>swprintf</c> of a format with no arguments into <paramref name="destination"/> (cdecl).</summary>
	void FormatText(uint destination, uint format);

	/// <summary>0x814298: plays a sound (cdecl id, position, offset, flags).</summary>
	void PlaySound(int soundId, uint position, int offset, int flags);
}

/// <summary>The four builders of captions that show messages 0x3A:0..3 (thiscall, two arguments, return the caption).</summary>
public static class MessageCaptions
{
	/// <summary>The message group the captions show.</summary>
	public const int MessageGroup = 0x3A;

	/// <summary>The global wide-text buffer (0x200 bytes) the message 1 caption formats into.</summary>
	public const uint FormattedText = 0x00A3A700;

	/// <summary>The sound the message 3 caption plays first.</summary>
	public const int Message3Sound = 0x575;

	/// <summary>Creates a caption of message 0x3A:0, width 196, mode 1, then refreshes it.</summary>
	[Original(0x0040287C)]
	public static uint CreateMessage0Caption(uint instance, uint value, uint argument, IMessageCaptionHost host)
	{
		uint caption = host.CreateCaption(instance, argument);
		host.SetCaptionText(caption, host.GetMessage(MessageGroup, 0), value, 196f);
		host.SetCaptionMode(caption, 1);
		host.RefreshCaption(caption);
		return caption;
	}

	/// <summary>Creates a caption of message 0x3A:1 formatted into <c>0xA3A700</c> (cleared first), width 193, mode 1.</summary>
	[Original(0x004028BC)]
	public static uint CreateMessage1Caption(uint instance, uint value, uint argument, IMessageCaptionHost host)
	{
		uint caption = host.CreateCaption(instance, argument);
		host.FillMemory(FormattedText, 0, 0x200);
		host.FormatText(FormattedText, host.GetMessage(MessageGroup, 1));
		host.SetCaptionText(caption, FormattedText, value, 193f);
		host.SetCaptionMode(caption, 1);
		return caption;
	}

	/// <summary>Creates a caption of message 0x3A:2, width 193, mode 1.</summary>
	[Original(0x00402918)]
	public static uint CreateMessage2Caption(uint instance, uint value, uint argument, IMessageCaptionHost host)
	{
		uint caption = host.CreateCaption(instance, argument);
		host.SetCaptionText(caption, host.GetMessage(MessageGroup, 2), value, 193f);
		host.SetCaptionMode(caption, 1);
		return caption;
	}

	/// <summary>Plays sound 0x575, then creates a caption of message 0x3A:3, width 458, mode 1, and refreshes it.</summary>
	[Original(0x00402954)]
	public static uint CreateMessage3Caption(uint instance, uint value, uint argument, IMessageCaptionHost host)
	{
		host.PlaySound(Message3Sound, 0, 0, 0);
		uint caption = host.CreateCaption(instance, argument);
		host.SetCaptionText(caption, host.GetMessage(MessageGroup, 3), value, 458f);
		host.SetCaptionMode(caption, 1);
		host.RefreshCaption(caption);
		return caption;
	}
}
