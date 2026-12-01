using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Save;

/// <summary>
/// The save task's step handlers: the state word at <see cref="StateOffset"/> selects a handler through the table at
/// <c>0x009CEBE0</c> (dispatched by <c>0x006C8180</c>), and each handler drives the message box at
/// <see cref="MessageBoxOffset"/>, the choice panel at <see cref="PanelOffset"/> and the save calls.
/// </summary>
public static class SaveTask
{
	/// <summary>The offset of the buffer pointer a character write sends.</summary>
	public const int BufferOffset = 0x20;

	/// <summary>The offset of the device handle (also the base of the failure text id).</summary>
	public const int HandleOffset = 0x24;

	/// <summary>The offset of the buffer length, in 0x4000-byte pages, a character write sends.</summary>
	public const int PagesOffset = 0x28;

	/// <summary>The offset of the state word.</summary>
	public const int StateOffset = 0x2C;

	/// <summary>The offset of the message box handle.</summary>
	public const int MessageBoxOffset = 0x30;

	/// <summary>The offset of the choice panel handle.</summary>
	public const int PanelOffset = 0x34;

	/// <summary>The offset of the watched object a wait polls.</summary>
	public const int WatchedOffset = 0x38;

	/// <summary>The offset of the countdown the dispatcher decrements.</summary>
	public const int TimerOffset = 0x3C;

	/// <summary>The panel layout <c>0x0096B8E0</c> the choice panels use.</summary>
	public const uint PanelLayout = 0x0096B8E0;

	/// <summary>The message box position <c>0x0096B8EC</c>.</summary>
	public const uint MessageBoxPosition = 0x0096B8EC;

	/// <summary>The message box size <c>0x0096B8F4</c>.</summary>
	public const uint MessageBoxSize = 0x0096B8F4;

	/// <summary>The x position every choice panel is moved to.</summary>
	public const float PanelX = 289.0f;

	/// <summary>The status a query or write returns when no device is present.</summary>
	public const int NoDeviceStatus = -255;

	/// <summary>The status a query returns for a missing file.</summary>
	public const int MissingStatus = -251;

	/// <summary>The status a query returns while the device is busy.</summary>
	public const int BusyStatus = -1;

	/// <summary>Gets or sets the save task flags at <c>0x00A95E88</c>; bit 0 is set while a message box is up.</summary>
	[OriginalGlobal(0x00A95E88)]
	public static uint Flags { get; set; }

	/// <summary>0x006C7C88: releases the choice panel when it is set and still alive (0x8173B4), then clears it.</summary>
	[Original(0x006C7C88)]
	public static void ReleasePanel(byte[] task, ISaveTaskHost host) => ReleaseHandle(task, PanelOffset, host);

	/// <summary>0x006C7CAC: releases the message box when it is set and still alive (0x8173B4), then clears it.</summary>
	[Original(0x006C7CAC)]
	public static void ReleaseMessageBox(byte[] task, ISaveTaskHost host) => ReleaseHandle(task, MessageBoxOffset, host);

	/// <summary>
	/// 0x006C7C34: replaces the choice panel with a two-row one (texts 0xD and 0xE in column 6) at <see cref="PanelX"/>.
	/// The address is attributed to the scene-level <c>SaveGameScene.CreateMenu</c>; this is its machine-level body.
	/// </summary>
	public static void ShowChoices(byte[] task, ISaveTaskHost host)
	{
		ReleasePanel(task, host);
		uint panel = host.CreatePanel(PanelLayout, 2);
		Write(task, PanelOffset, panel);
		host.SetPanelText(Read(task, PanelOffset), host.GetText(0xD), 6, 0);
		host.SetPanelText(Read(task, PanelOffset), host.GetText(0xE), 6, 1);
		host.SetPanelX(Read(task, PanelOffset), PanelX);
	}

	/// <summary>0x006C7E58: replaces the choice panel with one whose second row alone (text 0xE) is set.</summary>
	[Original(0x006C7E58)]
	public static void ShowSecondChoice(byte[] task, ISaveTaskHost host)
	{
		ReleasePanel(task, host);
		uint panel = host.CreatePanel(PanelLayout, 2);
		Write(task, PanelOffset, panel);
		host.SetPanelText(Read(task, PanelOffset), host.GetText(0xE), 6, 1);
		host.SetPanelX(Read(task, PanelOffset), PanelX);
	}

	/// <summary>
	/// 0x006C7BE0: enters state 0xE, clears bit 0 of <see cref="Flags"/>, shows text 10 and, unless the handle is -0x10,
	/// text handle + 0xF in the message box, then shows the choices (<see cref="ShowChoices"/>).
	/// </summary>
	[Original(0x006C7BE0)]
	public static void ReportFailure(byte[] task, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		int text = unchecked((int)Read(task, HandleOffset) + 0xF);
		Write(task, StateOffset, 0xE);
		Flags &= ~1u;
		host.ShowMessage(Read(task, MessageBoxOffset), host.GetText(10), 1);
		if (text != -1)
		{
			host.ShowMessage(Read(task, MessageBoxOffset), host.GetText(text), 8);
		}
		ShowChoices(task, host);
	}

	/// <summary>
	/// 0x006C7AF8 (state 1): with no watched object, returns to state 0. Otherwise, once the watched object reports 1
	/// (0x77EBE8), sets bit 0 of its halfword at +8, drops it, enters state 2, opens the message box (0x73A888) and sets
	/// bit 0 of <see cref="Flags"/>.
	/// </summary>
	[Original(0x006C7AF8)]
	public static void WaitWatched(byte[] task, ISaveTaskHost host, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(memory);
		uint watched = Read(task, WatchedOffset);
		if (watched == 0)
		{
			Write(task, StateOffset, 0);
			return;
		}
		if (host.PollWatched(watched) != 1)
		{
			return;
		}
		uint field = Read(task, WatchedOffset) + 8;
		memory.WriteUInt16(field, (ushort)(memory.ReadUInt16(field) | 1));
		Write(task, WatchedOffset, 0);
		Write(task, StateOffset, 2);
		Write(task, MessageBoxOffset, host.CreateMessageBox(MessageBoxPosition, MessageBoxSize));
		Flags |= 1;
	}

	/// <summary>
	/// 0x006C7B5C (state 2): queries the character file (0x82C2D8). On zero with a buffer set, writes it (0x82C260) and
	/// enters state 3 on success or closes; on <see cref="NoDeviceStatus"/> or <see cref="MissingStatus"/> reports the
	/// failure; on <see cref="BusyStatus"/> waits; on any other status returns to state 0 and closes the message box.
	/// </summary>
	[Original(0x006C7B5C)]
	public static void WriteCharacter(byte[] task, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		int status = host.QueryFile(unchecked((int)Read(task, HandleOffset)), SaveFileCheck.GetCharacterName(), 0);
		if (status == 0)
		{
			if (Read(task, BufferOffset) == 0)
			{
				return;
			}
			int written = host.WriteFile(unchecked((int)Read(task, HandleOffset)), SaveFileCheck.GetCharacterName(), Read(task, BufferOffset),
				unchecked((int)Read(task, PagesOffset)));
			if (written == 0)
			{
				Write(task, StateOffset, 3);
				return;
			}
			Close(task, host);
			return;
		}
		if (status is NoDeviceStatus or MissingStatus)
		{
			ReportFailure(task, host);
			return;
		}
		if (status == BusyStatus)
		{
			return;
		}
		Close(task, host);
	}

	/// <summary>
	/// 0x006C7E98 (state 4): starts the character load (0x6C3DE4); on zero enters state 5 with a 90-frame timer, sets
	/// <see cref="SystemSave.Pending"/> to 6 and shows text 0xC, otherwise returns to state 0 and closes the message box.
	/// </summary>
	[Original(0x006C7E98)]
	public static void LoadCharacter(byte[] task, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.LoadCharacter() != 0)
		{
			Close(task, host);
			return;
		}
		Write(task, StateOffset, 5);
		Write(task, TimerOffset, 0x5A);
		SystemSave.Pending = 6;
		host.ShowMessage(Read(task, MessageBoxOffset), host.GetText(0xC), 1);
	}

	/// <summary>
	/// 0x006C7FF0 (state 7): starts the guild load (0x6C2914) on the handle; on zero enters state 8 and sets
	/// <see cref="SystemSave.Pending"/> to 0xC, otherwise returns to state 0 and closes the message box.
	/// </summary>
	[Original(0x006C7FF0)]
	public static void LoadGuild(byte[] task, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.LoadGuild(unchecked((int)Read(task, HandleOffset))) != 0)
		{
			Close(task, host);
			return;
		}
		Write(task, StateOffset, 8);
		SystemSave.Pending = 0xC;
	}

	/// <summary>
	/// 0x006C80A0 (state 9): queries the system file (0x82C2D8); on zero enters state 0xA, otherwise enters state 0x11 and
	/// releases the choice panel.
	/// </summary>
	[Original(0x006C80A0)]
	public static void QuerySystem(byte[] task, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.QueryFile(unchecked((int)Read(task, HandleOffset)), SaveFileCheck.GetSystemName(), 0) == 0)
		{
			Write(task, StateOffset, 0xA);
			return;
		}
		Write(task, StateOffset, 0x11);
		ReleasePanel(task, host);
	}

	/// <summary>
	/// 0x006C80D4 (state 10): starts the system load (0x6C2944); on zero enters state 0xB, otherwise closes the message box
	/// and returns to state 0.
	/// </summary>
	[Original(0x006C80D4)]
	public static void LoadSystem(byte[] task, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.LoadSystem() == 0)
		{
			Write(task, StateOffset, 0xB);
			return;
		}
		ReleaseMessageBox(task, host);
		Write(task, StateOffset, 0);
	}

	private static void Close(byte[] task, ISaveTaskHost host)
	{
		Write(task, StateOffset, 0);
		ReleaseMessageBox(task, host);
	}

	private static void ReleaseHandle(byte[] task, int offset, ISaveTaskHost host)
	{
		ArgumentNullException.ThrowIfNull(task);
		ArgumentNullException.ThrowIfNull(host);
		uint handle = Read(task, offset);
		if (handle == 0 || !host.IsAlive(handle))
		{
			return;
		}
		host.Release(Read(task, offset));
		Write(task, offset, 0);
	}

	private static uint Read(byte[] task, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(task.AsSpan(offset));

	private static void Write(byte[] task, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(task.AsSpan(offset), value);
}

/// <summary>The engine and save calls the save task's handlers make.</summary>
public interface ISaveTaskHost
{
	/// <summary>0x008173B4: whether the object is not queued for destruction (thiscall on the object).</summary>
	bool IsAlive(uint handle);

	/// <summary>0x007127B0: releases a handle (thiscall on the handle).</summary>
	void Release(uint handle);

	/// <summary>0x00735708: creates a choice panel of <paramref name="rows"/> rows from a layout.</summary>
	uint CreatePanel(uint layout, int rows);

	/// <summary>0x007930DC: the message text with the given id.</summary>
	uint GetText(int id);

	/// <summary>0x00735C90: sets a panel row's text (thiscall on the panel).</summary>
	void SetPanelText(uint panel, uint text, int column, int row);

	/// <summary>0x00736138: moves a panel to an x position (thiscall on the panel).</summary>
	void SetPanelX(uint panel, float x);

	/// <summary>0x0073AE38: shows a text in the message box (thiscall on the box).</summary>
	void ShowMessage(uint box, uint text, int mode);

	/// <summary>0x0077EBE8: polls the watched object (thiscall on it).</summary>
	int PollWatched(uint watched);

	/// <summary>0x0073A888: opens a message box at a position and size.</summary>
	uint CreateMessageBox(uint position, uint size);

	/// <summary>0x0082C2D8: queries a save file's information into <paramref name="info"/>.</summary>
	int QueryFile(int handle, string name, uint info);

	/// <summary>0x0082C260: writes <paramref name="pages"/> 0x4000-byte pages of a buffer to a save file.</summary>
	int WriteFile(int handle, string name, uint buffer, int pages);

	/// <summary>0x006C2914: starts the guild load on a handle.</summary>
	int LoadGuild(int handle);

	/// <summary>0x006C2944: starts the system load.</summary>
	int LoadSystem();

	/// <summary>0x006C3DE4: starts the character load.</summary>
	int LoadCharacter();
}
