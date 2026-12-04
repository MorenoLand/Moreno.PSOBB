using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the save prompt steps at 0x0040AB5C..0x0040AE0C call.</summary>
public interface IEndingSavePromptHost
{
	/// <summary>0x7365F4: the menu's selected item, or -1 past its count (thiscall on the menu).</summary>
	int MenuSelection(uint menu);

	/// <summary>0x73600C: suspends the menu (sets bit 0x20 of its word +0x84) (thiscall on the menu).</summary>
	void SuspendMenu(uint menu);

	/// <summary>0x73605C: resumes a suspended menu (clears bit 0x20 of its word +0x84) (thiscall on the menu).</summary>
	void ResumeMenu(uint menu);

	/// <summary>0x73CD8C: creates a 0x28-byte caption from an owner and an argument (cdecl); zero on failure.</summary>
	uint CreateCaption(uint owner, uint argument);

	/// <summary>0x792FE8: looks up a message by group and id (cdecl).</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x73CE70: sets a caption's text, a position record and its width (thiscall on the caption, three arguments).</summary>
	void SetCaptionText(uint caption, uint text, uint position, float width);

	/// <summary>0x73D148: applies a mode to the caption's menu (thiscall on the caption, one argument).</summary>
	void SetCaptionMode(uint caption, int mode);

	/// <summary>0x73D114: whether the caption's menu was cancelled (bit 4 of its word +0x84) (thiscall on the caption).</summary>
	int IsCaptionCancelled(uint caption);

	/// <summary>0x73CE50: whether the caption's menu was decided (bit 2 of its word +0x84) (thiscall on the caption).</summary>
	int IsCaptionDecided(uint caption);

	/// <summary>0x73D134: the caption menu's selected item, -1 without a menu (thiscall on the caption).</summary>
	int CaptionSelection(uint caption);

	/// <summary>0x73D160: marks the caption for release (word +8 |= 1) (thiscall on the caption).</summary>
	void ReleaseCaption(uint caption);

	/// <summary>0x760ACC: stores a byte at the label's +0x18 (thiscall on the label, one argument).</summary>
	void SetLabelFlag(uint label, int value);

	/// <summary>0x6DC358: returns the shipped build mode (cdecl).</summary>
	int BuildMode();

	/// <summary>0x407554: creates the save-data check task (cdecl parent, kind, slot); zero when refused or out of memory.</summary>
	uint CreateSaveTask(uint parent, int kind, int slot);

	/// <summary>0x4076B0: the task's result at +0x20: 1 while running, 0 on success, -1 on failure (thiscall on the task).</summary>
	int TaskResult(uint task);

	/// <summary>0x61CDB0: an empty function, called with one argument (cdecl).</summary>
	void Nothing(int value);

	/// <summary>0x6C2944: starts the system load.</summary>
	void StartSystemLoad();

	/// <summary>0x7127B0: releases a handle (thiscall on the handle).</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x6C4480: runs the probe 0x7083FC on a copy of the record at <c>0x96B7E8</c>; the argument is unused (cdecl).</summary>
	int ProbeSave(int mode);
}

/// <summary>
/// The save prompt's steps (handler table <c>0x9A3094</c>, state at +0x20): a menu at +0x34, a confirmation caption at
/// +0x38, the save task at +0x1C, the choice at +0x30 and flags at +0x2C.
/// </summary>
public static class EndingSavePrompt
{
	/// <summary>The pending operation word the load steps start and wait on.</summary>
	public const uint PendingOperation = 0x00A95DE0;

	/// <summary>The value the load step stores in <see cref="PendingOperation"/>.</summary>
	public const uint LoadPending = 0xF;

	/// <summary>The position record the confirmation caption is given.</summary>
	public const uint ConfirmPosition = 0x008F9C74;

	/// <summary>The message group of the prompt's texts.</summary>
	public const int MessageGroup = 0x31;

	/// <summary>The id of the confirmation message.</summary>
	public const int ConfirmMessage = 3;

	/// <summary>The width bits <c>0x43410000</c> (193) of the confirmation caption.</summary>
	public const float ConfirmWidth = 193f;

	/// <summary>The menu word bit set once the menu was decided.</summary>
	public const ushort Decided = 0x2;

	/// <summary>The menu word bit set once the menu was cancelled.</summary>
	public const ushort Cancelled = 0x4;

	private const uint Task = 0x1C;
	private const uint State = 0x20;
	private const uint Flags = 0x2C;
	private const uint Choice = 0x30;
	private const uint Menu = 0x34;
	private const uint Caption = 0x38;
	private const uint MenuWord = 0x84;
	private const uint MenuLabel = 0x60;

	/// <summary>
	/// State 1: a cancelled menu stores choice 1 and finishes (state 7); a decided one stores its selection, finishes for 0
	/// or 1, and for 2 suspends the menu and opens the confirmation caption (state 2).
	/// </summary>
	[Original(0x0040AB5C)]
	public static void PollChoice(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		uint menu = memory.ReadUInt32(instance + Menu);
		ushort word = memory.ReadUInt16(menu + MenuWord);
		if ((word & Cancelled) != 0)
		{
			memory.WriteUInt32(instance + Choice, 1);
			memory.WriteUInt32(instance + State, 7);
			return;
		}

		if ((word & Decided) == 0)
			return;
		memory.WriteUInt32(instance + Choice, (uint)host.MenuSelection(menu));
		int selection = host.MenuSelection(memory.ReadUInt32(instance + Menu));
		if (selection < 0)
			return;
		if (selection <= 1)
		{
			memory.WriteUInt32(instance + State, 7);
			return;
		}

		if (selection != 2)
			return;
		host.SuspendMenu(memory.ReadUInt32(instance + Menu));
		uint caption = host.CreateCaption(instance, 4);
		uint text = host.GetMessage(MessageGroup, ConfirmMessage);
		host.SetCaptionText(caption, text, ConfirmPosition, ConfirmWidth);
		host.SetCaptionMode(caption, 1);
		memory.WriteUInt32(instance + State, 2);
		memory.WriteUInt32(instance + Caption, caption);
	}

	/// <summary>
	/// State 2: a cancelled caption or selection 1 returns to the menu (state 1); selection 0 replaces the save task and,
	/// when it was created, drops the caption (state 3), otherwise returns to the menu.
	/// </summary>
	[Original(0x0040ABF4)]
	public static void PollConfirmation(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		if (host.IsCaptionCancelled(memory.ReadUInt32(instance + Caption)) != 0)
		{
			ReturnToMenu(instance, memory, host);
			return;
		}

		if (host.IsCaptionDecided(memory.ReadUInt32(instance + Caption)) == 0)
			return;
		int selection = host.CaptionSelection(memory.ReadUInt32(instance + Caption));
		if (selection == 0)
		{
			NativeObjects.ReleaseChild(instance, (int)Task, memory);
			int mode = host.BuildMode();
			uint task = host.CreateSaveTask(instance, 0, mode);
			memory.WriteUInt32(instance + Task, task);
			if (task == 0)
			{
				ReturnToMenu(instance, memory, host);
				return;
			}

			DropCaption(instance, memory, host);
			memory.WriteUInt32(instance + State, 3);
		}
		else if (selection == 1)
		{
			ReturnToMenu(instance, memory, host);
		}
	}

	/// <summary>
	/// State 3: without a save task returns to the menu; once the task's state leaves 1 releases it, then goes to state 4
	/// when it ended in 0 or back to the menu otherwise.
	/// </summary>
	[Original(0x0040AD4C)]
	public static void WaitSaveTask(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		uint task = memory.ReadUInt32(instance + Task);
		if (task == 0)
		{
			memory.WriteUInt32(instance + State, 1);
			return;
		}

		int result = host.TaskResult(task);
		if (result == 1)
			return;
		NativeObjects.ReleaseChild(instance, (int)Task, memory);
		if (result != 0)
		{
			memory.WriteUInt32(instance + State, 1);
			return;
		}

		host.Nothing(host.BuildMode());
		memory.WriteUInt32(instance + State, 4);
	}

	/// <summary>State 4: when no operation is pending, starts the system load, marks it pending (0xF) and goes to state 5.</summary>
	[Original(0x0040ADA8)]
	public static void StartLoad(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		if (memory.ReadUInt32(PendingOperation) != 0)
			return;
		host.StartSystemLoad();
		memory.WriteUInt32(PendingOperation, LoadPending);
		memory.WriteUInt32(instance + State, 5);
	}

	/// <summary>State 5: goes to state 6 once no operation is pending.</summary>
	[Original(0x0040ADCC)]
	public static void WaitLoad(uint instance, INativeMemory memory)
	{
		if (memory.ReadUInt32(PendingOperation) == 0)
			memory.WriteUInt32(instance + State, 6);
	}

	/// <summary>State 6: goes to state 7.</summary>
	[Original(0x0040ADE0)]
	public static void Advance(uint instance, INativeMemory memory) => memory.WriteUInt32(instance + State, 7);

	/// <summary>State 7: releases the menu handle and sets bit 0 of the flags at +0x2C.</summary>
	[Original(0x0040ADE8)]
	public static void Finish(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		uint menu = memory.ReadUInt32(instance + Menu);
		if (menu != 0)
		{
			host.ReleaseHandle(menu);
			memory.WriteUInt32(instance + Menu, 0);
		}

		memory.WriteUInt32(instance + Flags, memory.ReadUInt32(instance + Flags) | 1);
	}

	/// <summary>Whether saving is offered: the build mode is 0..4 and the probe (given the mode) answers nonzero.</summary>
	[Original(0x0040AE0C)]
	public static bool CanSave(IEndingSavePromptHost host)
	{
		bool offered = true;
		int mode = host.BuildMode();
		if (mode > 4 || mode < 0)
			offered = false;
		if (host.ProbeSave(mode) == 0)
			offered = false;
		return offered;
	}

	private static void ReturnToMenu(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		host.ResumeMenu(memory.ReadUInt32(instance + Menu));
		uint menu = memory.ReadUInt32(instance + Menu);
		ushort word = (ushort)(memory.ReadUInt16(menu + MenuWord) & 0xFFFD);
		uint label = memory.ReadUInt32(menu + MenuLabel);
		memory.WriteUInt16(menu + MenuWord, word);
		if (label != 0)
			host.SetLabelFlag(label, 1);
		DropCaption(instance, memory, host);
		memory.WriteUInt32(instance + State, 1);
	}

	private static void DropCaption(uint instance, INativeMemory memory, IEndingSavePromptHost host)
	{
		uint caption = memory.ReadUInt32(instance + Caption);
		if (caption == 0)
			return;
		host.ReleaseCaption(caption);
		memory.WriteUInt32(instance + Caption, 0);
	}
}
