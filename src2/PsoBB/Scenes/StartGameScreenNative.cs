using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the scene-2 start-game screen at 0x00402A98..0x00403194 calls.</summary>
public interface IStartGameScreenHost : INativeObjectHost
{
	/// <summary>0x70C22C: the network object's destructor (thiscall).</summary>
	void DestroyNetworkObject(uint instance);

	/// <summary>0x857E98: frees memory (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>Runs a held object's deleting destructor, slot 0 of its vtable (thiscall, one argument).</summary>
	void DeleteVirtual(uint function, uint instance, int flags);

	/// <summary>0x7127B0: releases a handle (thiscall on the handle).</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x70D510: loads the shared patch texture list into <c>0xA983A0</c> when it is not loaded.</summary>
	void LoadPatchTextures();

	/// <summary>0x70CC5C: releases the shared patch texture list at <c>0xA983A0</c>.</summary>
	void ReleasePatchTextures();

	/// <summary>0x4057F4: selects the screen's first mode (thiscall).</summary>
	void SelectInitialMode(uint instance);

	/// <summary>0x857F98: <c>mbstowcs</c> into a local wide buffer (cdecl destination, source, count).</summary>
	void ConvertText(byte[] destination, uint source, int count);

	/// <summary>0x70D230: copies a wide text from a local buffer into the status widget (thiscall, one argument).</summary>
	void SetStatusTextFromBuffer(uint widget, byte[] text);

	/// <summary>0x70D230: copies a wide text into the status widget (thiscall, one argument).</summary>
	void SetStatusText(uint widget, uint text);

	/// <summary>0x70D248: stores a dword at the status widget's +0x224 (thiscall, one argument).</summary>
	void SetStatusField224(uint widget, uint value);

	/// <summary>0x70D258: stores a dword at the status widget's +0x228 (thiscall, one argument).</summary>
	void SetStatusField228(uint widget, uint value);

	/// <summary>0x70D268: stores a float at the status widget's +0x22C (thiscall, one argument).</summary>
	void SetStatusField22C(uint widget, float value);

	/// <summary>0x70D278: stores a dword at the status widget's +0x230 (thiscall, one argument).</summary>
	void SetStatusField230(uint widget, uint value);

	/// <summary>0x70D288: stores a dword at the status widget's +0x234 (thiscall, one argument).</summary>
	void SetStatusField234(uint widget, uint value);

	/// <summary>0x70D298: stores a dword at the status widget's +0x238 (thiscall, one argument).</summary>
	void SetStatusField238(uint widget, uint value);

	/// <summary>0x70D2A8: stores a dword at the status widget's +0x23C (thiscall, one argument).</summary>
	void SetStatusField23C(uint widget, uint value);

	/// <summary>0x70D2B8: stores a float at the status widget's +0x240 (thiscall, one argument).</summary>
	void SetStatusField240(uint widget, float value);

	/// <summary>0x73A888: creates a text window from a position and a size record (cdecl); zero on failure.</summary>
	uint CreateTextWindow(uint position, uint size);

	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x857FED: <c>wcscpy</c> (cdecl destination, source).</summary>
	void CopyText(uint destination, uint source);

	/// <summary>0x857E29: <c>swprintf</c> of one argument into a local wide buffer at a byte offset (cdecl).</summary>
	void FormatText(byte[] buffer, int offset, uint format, uint argument);

	/// <summary>0x858009: <c>wcslen</c> of a local wide buffer at a byte offset (cdecl).</summary>
	int TextLength(byte[] buffer, int offset);

	/// <summary>0x73AE38: sets a text window's text from a local wide buffer (thiscall on the window, two arguments).</summary>
	void SetWindowText(uint window, byte[] text, int mode);

	/// <summary>0x73B0F0: refreshes a text window's lines (thiscall on the window).</summary>
	void RefreshWindowLines(uint window);

	/// <summary>0x404A34: releases the screen's window children (thiscall).</summary>
	void ReleaseWindowChildren(uint instance);

	/// <summary>0x402F0C: opens the screen's message box with a text, a selection and two option texts (thiscall, four arguments).</summary>
	void OpenMessageBox(uint instance, uint text, int selection, uint optionA, uint optionB);

	/// <summary>0x7A93D8: switches the view to the screen-space defaults.</summary>
	void UseScreenView();

	/// <summary>0x7A9318: restores the saved view.</summary>
	void RestoreView();

	/// <summary>0x7AB554: draws a text at a position with a colour, a depth and two flags (cdecl).</summary>
	void DrawText(float x, float y, uint text, int color, float depth, int fifth, int sixth);
}

/// <summary>
/// The scene-2 start-game screen (vtable <c>0xAF2230</c>, 0x1290 bytes) in native memory: its network object at
/// +0x1284, status widget at +0x1288 and result window at +0x74.
/// </summary>
public static class StartGameScreenNative
{
	/// <summary>The screen's vtable.</summary>
	public const uint Vtable = 0x00AF2230;

	/// <summary>The dword the screen copies to +4 on construction.</summary>
	public const uint Tag = 0x009A2E88;

	/// <summary>The rodata pair (0, 2^32) that turns a converted int into its unsigned value.</summary>
	public const uint UnsignedBias = 0x008F8780;

	/// <summary>The empty wide text the status widget is cleared with.</summary>
	public const uint EmptyText = 0x008F8818;

	/// <summary>The wide format "%s\n" the result lines are joined with.</summary>
	public const uint LineFormat = 0x008F881C;

	/// <summary>The result window's position record.</summary>
	public const uint ResultWindowPosition = 0x008F87DC;

	/// <summary>The result window's size record.</summary>
	public const uint ResultWindowSize = 0x008F87E4;

	/// <summary>The flag set once the result window has been shown.</summary>
	public const uint ResultShown = 0x00A3A938;

	/// <summary>The flag that picks the result texts 0x29:0x14/0x15 over 0x29:0x0F.</summary>
	public const uint ResultChoice = 0x00A3A940;

	/// <summary>The depth bits <c>0x3F7FFF58</c> the mode-0x18 text is drawn at.</summary>
	public static readonly float NoticeDepth = BitConverter.UInt32BitsToSingle(0x3F7FFF58);

	/// <summary>The network object's deleting destructor: runs its destructor, then frees it (0x857E98) when bit 0 is set.</summary>
	[Original(0x00402A98)]
	public static void DeleteNetworkObject(uint instance, int flags, IStartGameScreenHost host)
	{
		host.DestroyNetworkObject(instance);
		if ((flags & 1) != 0)
			host.FreeMemory(instance);
	}

	/// <summary>The screen's deleting destructor.</summary>
	[Original(0x00402ABC)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IStartGameScreenHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>
	/// The screen's destructor: deletes the network object (+0x1284, the field is kept), the result window (+0x74),
	/// releases the children +0x6C/+0x78 and the handle +0x70, the patch textures and the base.
	/// </summary>
	[Original(0x00402AE0)]
	public static void Destroy(uint instance, INativeMemory memory, IStartGameScreenHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		uint network = memory.ReadUInt32(instance + 0x1284);
		if (network != 0)
			DeleteNetworkObject(network, 1, host);
		uint window = memory.ReadUInt32(instance + 0x74);
		if (window != 0)
		{
			host.DeleteVirtual(memory.ReadUInt32(memory.ReadUInt32(window)), window, 1);
			memory.WriteUInt32(instance + 0x74, 0);
		}
		NativeObjects.ReleaseChild(instance, 0x6C, memory);
		uint handle = memory.ReadUInt32(instance + 0x70);
		if (handle != 0)
		{
			host.ReleaseHandle(handle);
			memory.WriteUInt32(instance + 0x70, 0);
		}
		NativeObjects.ReleaseChild(instance, 0x78, memory);
		host.ReleasePatchTextures();
		host.DestroyBase(instance);
	}

	/// <summary>Converts the network object's name (+0x1A954, 0x104 characters) into the status text and stores +0x1A994 at +0x224.</summary>
	[Original(0x00402BD4)]
	public static void ShowServerName(uint instance, uint network, INativeMemory memory, IStartGameScreenHost host)
	{
		byte[] text = new byte[0x208];
		host.ConvertText(text, network + 0x1A954, 0x104);
		host.SetStatusTextFromBuffer(memory.ReadUInt32(instance + 0x1288), text);
		host.SetStatusField224(memory.ReadUInt32(instance + 0x1288), memory.ReadUInt32(network + 0x1A994));
	}

	/// <summary>
	/// Copies the network object's counters into the status widget: +0x1A99C and +0x1A948 as unsigned floats to
	/// +0x22C/+0x240, and +0x1A998, +0x1A944, +0x1A950 to +0x228, +0x238, +0x230.
	/// </summary>
	[Original(0x00402C3C)]
	public static void ShowProgress(uint instance, uint network, INativeMemory memory, IStartGameScreenHost host)
	{
		host.SetStatusField22C(memory.ReadUInt32(instance + 0x1288), UnsignedToFloat(memory.ReadUInt32(network + 0x1A99C), memory));
		host.SetStatusField228(memory.ReadUInt32(instance + 0x1288), memory.ReadUInt32(network + 0x1A998));
		host.SetStatusField240(memory.ReadUInt32(instance + 0x1288), UnsignedToFloat(memory.ReadUInt32(network + 0x1A948), memory));
		host.SetStatusField238(memory.ReadUInt32(instance + 0x1288), memory.ReadUInt32(network + 0x1A944));
		host.SetStatusField230(memory.ReadUInt32(instance + 0x1288), memory.ReadUInt32(network + 0x1A950));
	}

	/// <summary>Clears the status widget's text with the empty text at <c>0x8F8818</c>; the network object is unused.</summary>
	[Original(0x00402CDC)]
	public static void ClearStatusText(uint instance, INativeMemory memory, IStartGameScreenHost host) =>
		host.SetStatusText(memory.ReadUInt32(instance + 0x1288), EmptyText);

	/// <summary>Copies the network object's result (+0x1A94C) to +0x234 and +0x1A940 to +0x23C of the status widget.</summary>
	[Original(0x00402D04)]
	public static void ShowResultFields(uint instance, uint network, INativeMemory memory, IStartGameScreenHost host)
	{
		host.SetStatusField234(memory.ReadUInt32(instance + 0x1288), memory.ReadUInt32(network + 0x1A94C));
		host.SetStatusField23C(memory.ReadUInt32(instance + 0x1288), memory.ReadUInt32(network + 0x1A940));
	}

	/// <summary>
	/// Opens the result window (+0x74) once, fills the first lines from the network object's result and
	/// <c>0xA3A940</c>, clears the last three, joins the five 0x200-byte lines with "%s\n" into the window and sets
	/// <c>0xA3A938</c>.
	/// </summary>
	[Original(0x00402D48)]
	public static void ShowResult(uint instance, uint network, INativeMemory memory, IStartGameScreenHost host)
	{
		if (memory.ReadUInt32(instance + 0x74) == 0)
		{
			uint created = host.CreateTextWindow(ResultWindowPosition, ResultWindowSize);
			memory.WriteUInt32(instance + 0x74, created);
			if (created == 0)
				return;
		}
		if (memory.ReadUInt32(network + 0x1A94C) == 0)
		{
			if (memory.ReadUInt32(ResultChoice) != 0)
			{
				host.CopyText(instance + 0x884, host.GetMessage(0x29, 0x14));
				host.CopyText(instance + 0xA84, host.GetMessage(0x29, 0x15));
			}
			else
			{
				host.CopyText(instance + 0x884, host.GetMessage(0x29, 0x0F));
				memory.WriteUInt16(instance + 0xA84, 0);
			}
		}
		else
		{
			host.CopyText(instance + 0x884, host.GetMessage(0x29, 0x10));
			host.CopyText(instance + 0xA84, host.GetMessage(0x29, 0x11));
			memory.WriteUInt32(instance + 0x128C, 1);
		}
		memory.WriteUInt16(instance + 0xC84, 0);
		memory.WriteUInt16(instance + 0xE84, 0);
		memory.WriteUInt16(instance + 0x1084, 0);
		if (memory.ReadUInt32(instance + 0x74) != 0)
		{
			byte[] text = new byte[0xA00];
			int end = 0;
			uint line = instance + 0x884;
			do
			{
				host.FormatText(text, end, LineFormat, line);
				end = unchecked(host.TextLength(text, 0) * 2);
				line += 0x200;
			}
			while (unchecked((int)(instance + 0x1284) > (int)line));
			host.SetWindowText(memory.ReadUInt32(instance + 0x74), text, 3);
			host.RefreshWindowLines(memory.ReadUInt32(instance + 0x74));
		}
		memory.WriteUInt32(ResultShown, 1);
	}

	/// <summary>Copies <paramref name="text"/> to +0x84, releases the window children and opens the message box on it with no options.</summary>
	[Original(0x00402ED8)]
	public static void OpenNotice(uint instance, uint text, IStartGameScreenHost host)
	{
		host.CopyText(instance + 0x84, text);
		host.ReleaseWindowChildren(instance);
		host.OpenMessageBox(instance, instance + 0x84, -1, 0, 0);
	}

	/// <summary>The screen's constructor: base under <paramref name="parent"/>, tag at +4, patch textures, first mode.</summary>
	[Original(0x00403018)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IStartGameScreenHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		host.LoadPatchTextures();
		host.SelectInitialMode(instance);
		return instance;
	}

	/// <summary>The screen's draw: in mode 0x18 (+0x1C) draws message 0x0D:0x18 at (23, 350) in screen view.</summary>
	[Original(0x004030F0)]
	public static void Draw(uint instance, INativeMemory memory, IStartGameScreenHost host)
	{
		if (memory.ReadUInt32(instance + 0x1C) != 0x18)
			return;
		host.UseScreenView();
		host.DrawText(23f, 350f, host.GetMessage(0x0D, 0x18), -1, NoticeDepth, 1, 0);
		host.RestoreView();
	}

	/// <summary>
	/// Opens the message box on message 0x1D:<paramref name="messageId"/> with <paramref name="selection"/>; the option
	/// text is message 0x1D of the last non-negative id of <paramref name="optionA"/> and <paramref name="optionB"/>, or 0.
	/// </summary>
	[Original(0x00403194)]
	public static void OpenQuestion(uint instance, int messageId, int selection, int optionA, int optionB, IStartGameScreenHost host)
	{
		uint text = host.GetMessage(0x1D, messageId);
		uint option = 0;
		if (optionA >= 0)
			option = host.GetMessage(0x1D, optionA);
		if (optionB >= 0)
			option = host.GetMessage(0x1D, optionB);
		host.OpenMessageBox(instance, text, selection, option, 0);
	}

	private static float UnsignedToFloat(uint value, INativeMemory memory) =>
		(float)((double)unchecked((int)value) + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(UnsignedBias + 4 * (value >> 31))));
}
