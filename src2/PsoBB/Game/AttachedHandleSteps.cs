using PsoBB.Core;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// The native calls the attached-handle object's steps make (the object <see cref="ResourceHolders.ConstructAttachedHandleObject"/>
/// builds: step at +0x24, save handle at +0x28, button at +0x34, second handle at +0x38, callback at +0x1C).
/// </summary>
public interface IAttachedHandleStepHost
{
	/// <summary>0x0073B170: returns whether the button was activated.</summary>
	bool IsButtonActivated(uint button);

	/// <summary>0x00694C6C: returns the active controller index.</summary>
	int ActivePad();

	/// <summary>0x007C1160: returns whether the controller state at <paramref name="pad"/> holds <paramref name="mask"/>.</summary>
	bool IsPressed(uint pad, uint mask);

	/// <summary>Calls the cdecl callback at <paramref name="callback"/> with the object.</summary>
	void InvokeCallback(uint callback, uint instance);

	/// <summary>0x00792FE8: looks up a message by group and id.</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x0073AE38: sets the button's text.</summary>
	void SetButtonText(uint button, uint text, int flags);

	/// <summary>0x007127B0: releases a handle.</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x0073EC50: looks up a text by id.</summary>
	uint GetText(int id);

	/// <summary>0x0073C7E8: creates a notice with its text at a point.</summary>
	uint CreateNotice(uint text, float x, float y, int flags);

	/// <summary>0x00735874: creates a panel from a text.</summary>
	uint CreatePanel(uint text);

	/// <summary>0x006C0B88: step 0 (<see cref="AttachedHandleSteps.Open"/>).</summary>
	void RunStep0(uint instance);

	/// <summary>0x006BFF28: step 1.</summary>
	void RunStep1(uint instance);

	/// <summary>0x006C0B30: step 3 (<see cref="AttachedHandleSteps.Cancel"/>).</summary>
	void RunStep3(uint instance);
}

/// <summary>The attached-handle object's step machine.</summary>
public static class AttachedHandleSteps
{
	/// <summary>The controller states, 0x50 bytes per pad (<c>0xAAE75C</c>).</summary>
	public const uint PadStates = 0x00AAE75C;

	/// <summary>The confirm button mask (<c>0xA0F674</c>).</summary>
	public const uint ConfirmMaskGlobal = 0x00A0F674;

	/// <summary>0x006BFE24: runs the step at +0x24 (0 to 4); other values do nothing.</summary>
	[Original(0x006BFE24)]
	public static void Run(uint instance, INativeMemory memory, IAttachedHandleStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		switch (memory.ReadUInt32(instance + 0x24))
		{
			case 0:
				host.RunStep0(instance);
				break;
			case 1:
				host.RunStep1(instance);
				break;
			case 2:
				CheckSave(instance, memory, host);
				break;
			case 3:
				host.RunStep3(instance);
				break;
			case 4:
				Confirm(instance, memory, host);
				break;
		}
	}

	/// <summary>
	/// 0x006BFE60: with a button at +0x34, waits until it is activated and the active pad holds the confirm mask;
	/// then (or at once with no button) calls the callback at +0x1C, if any, and sets bit 0 of the word at +8.
	/// </summary>
	[Original(0x006BFE60)]
	public static void Confirm(uint instance, INativeMemory memory, IAttachedHandleStepHost host) => Respond(instance, 0x1C, memory, host);

	/// <summary>
	/// 0x006C0B88: step 0. Opens the notice (text 0x31 at (444, 84)) into +0x34 when there is none, labelling it with
	/// message (+0x2C, +0x30) when it was created; opens the panel (text 0x2D) into +0x38 when there is none; then
	/// moves to step 1.
	/// </summary>
	[Original(0x006C0B88)]
	public static void Open(uint instance, INativeMemory memory, IAttachedHandleStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x34) == 0)
		{
			uint notice = host.CreateNotice(host.GetText(0x31), 444f, 84f, 1);
			memory.WriteUInt32(instance + 0x34, notice);
			uint text = host.GetMessage((int)memory.ReadUInt32(instance + 0x2C), (int)memory.ReadUInt32(instance + 0x30));
			if (notice != 0)
			{
				host.SetButtonText(notice, text, 0x81);
			}
		}
		if (memory.ReadUInt32(instance + 0x38) == 0)
		{
			memory.WriteUInt32(instance + 0x38, host.CreatePanel(host.GetText(0x2D)));
		}
		memory.WriteUInt32(instance + 0x24, 1);
	}

	/// <summary>0x006C0B30: step 3, <see cref="Confirm"/> with the cancel callback at +0x20.</summary>
	[Original(0x006C0B30)]
	public static void Cancel(uint instance, INativeMemory memory, IAttachedHandleStepHost host) => Respond(instance, 0x20, memory, host);

	private static void Respond(uint instance, uint callbackOffset, INativeMemory memory, IAttachedHandleStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint button = memory.ReadUInt32(instance + 0x34);
		if (button != 0)
		{
			if (!host.IsButtonActivated(button))
			{
				return;
			}
			uint pad = PadStates + (uint)host.ActivePad() * 0x50;
			if (!host.IsPressed(pad, memory.ReadUInt32(ConfirmMaskGlobal)))
			{
				return;
			}
		}
		uint callback = memory.ReadUInt32(instance + callbackOffset);
		if (callback != 0)
		{
			host.InvokeCallback(callback, instance);
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		}
	}

	/// <summary>
	/// 0x006BFEB8: when the save handle at +0x28 is not supported (<see cref="SaveFileCheck.IsHandleSupported"/>) shows
	/// message (0xC, 0x6C) and moves to step 3; otherwise, in the shipped build mode, shows (0xC, 0x6B) and moves to
	/// step 4. The message goes on the button at +0x34 when there is one.
	/// </summary>
	[Original(0x006BFEB8)]
	public static void CheckSave(uint instance, INativeMemory memory, IAttachedHandleStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int id;
		uint step;
		if (!SaveFileCheck.IsHandleSupported(memory.ReadUInt32(instance + 0x28)))
		{
			(id, step) = (0x6C, 3);
		}
		else if (SystemSave.BuildMode() == 0)
		{
			(id, step) = (0x6B, 4);
		}
		else
		{
			return;
		}
		uint text = host.GetMessage(0xC, id);
		uint button = memory.ReadUInt32(instance + 0x34);
		if (button != 0)
		{
			host.SetButtonText(button, text, 0x81);
		}
		memory.WriteUInt32(instance + 0x24, step);
	}

	/// <summary>
	/// 0x006BFFC3, a tail of the step-1 code: releases the handle at +0x38 (even a zero one) and clears it. Its
	/// following branch tests a constant null label and never runs.
	/// </summary>
	[Original(0x006BFFC3)]
	public static void ReleaseSecondHandle(uint instance, INativeMemory memory, IAttachedHandleStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ReleaseHandle(memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x38, 0);
	}
}
