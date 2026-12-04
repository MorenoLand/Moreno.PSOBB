using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// The steps of the buffered save object (<see cref="ResourceHolders.RenderObjectGlobal"/>, built by
/// <see cref="ResourceHolders.ConstructBufferedRenderObject"/>): its state at +0x42C, the state it moves to after a
/// notice at +0x430, the file name at +0x434, the save handle at +0x454, the slots and blocks it needs at +0x460 and
/// +0x464, and its notice at +0x47C.
/// </summary>
public static class BufferedSave
{
	/// <summary>The offset of the state word.</summary>
	public const int StateOffset = 0x42C;

	/// <summary>The offset of the state a dismissed notice moves to.</summary>
	public const int NextStateOffset = 0x430;

	/// <summary>The offset of the file name.</summary>
	public const int NameOffset = 0x434;

	/// <summary>The offset of the save handle.</summary>
	public const int HandleOffset = 0x454;

	/// <summary>The offset of the slots the save needs.</summary>
	public const int NeededSlotsOffset = 0x460;

	/// <summary>The offset of the blocks the save needs.</summary>
	public const int NeededBlocksOffset = 0x464;

	/// <summary>The offset of the open notice.</summary>
	public const int NoticeOffset = 0x47C;

	/// <summary>The save size in bytes that 0x006C0114 stores (<c>0xA95D38</c>).</summary>
	public const uint SaveSizeGlobal = 0x00A95D38;

	/// <summary>The flags 0x006C0114 passes to <see cref="SaveFileCheck.FileBlocksWithHeader"/>.</summary>
	public const int SaveSizeFlags = 0x5345000C;

	/// <summary>The state 0x006C0A68 moves to.</summary>
	public const uint CloseState = 0xA;

	/// <summary>The block size of the save device.</summary>
	public const int BlockShift = 14;

	/// <summary>The overwrite prompt panel.</summary>
	public const int PromptOffset = 0x478;

	/// <summary>The text id of the overwrite prompt.</summary>
	public const int PromptText = 0x2D;

	/// <summary>The offset of the countdown the write steps reset.</summary>
	public const int CountdownOffset = 0x474;

	/// <summary>The offset of the save buffer.</summary>
	public const int BufferOffset = 0x468;

	/// <summary>The offset of the second buffer 0x006C0668 frees.</summary>
	public const int HeaderBufferOffset = 0x46C;

	/// <summary>The offset of the slot save's size in blocks.</summary>
	public const int SlotSizeOffset = 0x458;

	/// <summary>The offset of the system save's size in blocks.</summary>
	public const int SystemSizeOffset = 0x45C;

	/// <summary>The value the write steps reset the countdown to.</summary>
	public const uint Countdown = 0x78;

	/// <summary>The name of the system save that 0x006C058C writes (<c>0x96BFA0</c>).</summary>
	public const uint SystemSaveName = 0x0096BFA0;

	/// <summary>The pad mask that also dismisses a notice (<c>0xA0F698</c>).</summary>
	public const uint DismissMaskGlobal = 0x00A0F698;

	/// <summary>The source of the save name 0x006C0830 copies to +0x434 (<c>0xA95C90</c>).</summary>
	public const uint SaveNameGlobal = 0x00A95C90;

	/// <summary>The offset of the encoded size of the save buffer.</summary>
	public const int EncodedSizeOffset = 0x470;

	/// <summary>The bytes 0x006C0830 reserves ahead of the two parts in the save buffer.</summary>
	public const uint BufferHeaderSize = 0x18;

	/// <summary>
	/// 0x006C009C: runs the step for the state at +0x42C through the member table at <c>0x9CEA40</c>
	/// (all with no <c>this</c> adjustment): 0 0x6C0A74, 1 0x6C0168, 2 0x6C02E8, 3 0x6C0364, 4 0x6C040C, 5 0x6C058C,
	/// 6 0x6C05F0, 7 0x6C0668, 8 0x61CDB0 (nothing), 9 <see cref="MoveToClose"/>, 10 0x6C06CC.
	/// </summary>
	[Original(0x006C009C)]
	public static void Step(byte[] instance, Action<uint> runStep)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(runStep);
		runStep(Read(instance, StateOffset));
	}

	/// <summary>0x006C00B4: the blocks the live object (<c>[0xA95D3C]</c>) needs, or 0 when there is none.</summary>
	[Original(0x006C00B4)]
	public static int NeededBlocks(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint live = memory.ReadUInt32(ResourceHolders.RenderObjectGlobal);
		return live == 0 ? 0 : (int)memory.ReadUInt32(live + NeededBlocksOffset);
	}

	/// <summary>0x006C00C8: the slots the live object (<c>[0xA95D3C]</c>) needs, or 0 when there is none.</summary>
	[Original(0x006C00C8)]
	public static int NeededSlots(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint live = memory.ReadUInt32(ResourceHolders.RenderObjectGlobal);
		return live == 0 ? 0 : (int)memory.ReadUInt32(live + NeededSlotsOffset);
	}

	/// <summary>
	/// 0x006C00DC: the blocks the live object (<c>[0xA95D3C]</c>) still lacks: its needed blocks less the free blocks
	/// of its handle, never below zero, or 0 when there is no live object.
	/// </summary>
	[Original(0x006C00DC)]
	public static int MissingBlocks(INativeMemory memory, IBufferedSaveHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint live = memory.ReadUInt32(ResourceHolders.RenderObjectGlobal);
		if (live == 0)
		{
			return 0;
		}
		int free = host.FreeBlocks(memory.ReadUInt32(live + HandleOffset), 0);
		live = memory.ReadUInt32(ResourceHolders.RenderObjectGlobal);
		int missing = unchecked((int)memory.ReadUInt32(live + NeededBlocksOffset) - free);
		return missing < 0 ? 0 : missing;
	}

	/// <summary>
	/// 0x006C0114: stores at <see cref="SaveSizeGlobal"/> the bytes a save of two parts needs: each part rounded up to 4
	/// bytes plus a 0x18-byte header, as blocks of card 1, then as bytes for <paramref name="card"/> with
	/// <see cref="SaveSizeFlags"/>. The original also writes <see cref="SaveSizeFlags"/> into its caller's fourth argument
	/// slot, which no caller reads.
	/// </summary>
	/// <returns>The stored size, which the original leaves in <c>eax</c>.</returns>
	[Original(0x006C0114)]
	public static int MeasureSave(INativeMemory memory, int first, int second, int card)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int total = unchecked(((second + 3) & ~3) + ((first + 3) & ~3) + 0x18);
		int blocks = SaveFileCheck.FileBlocks(1, 0, total);
		memory.WriteUInt32(SaveSizeGlobal, (uint)blocks);
		int bytes = SaveFileCheck.FileBlocksWithHeader(card, SaveSizeFlags, unchecked((int)((uint)blocks << BlockShift)), 0);
		memory.WriteUInt32(SaveSizeGlobal, (uint)bytes);
		return bytes;
	}

	/// <summary>
	/// 0x006C0978: whether the save fits. 3 when the name probe at +0x434 returns zero; 2 when the live object
	/// (<c>[0xA95D3C]</c>, 0 when none) needs more blocks than the handle has free; 0 when the build mode is below 0x1000
	/// and the free slots cover +0x460; otherwise 1.
	/// </summary>
	[Original(0x006C0978)]
	public static int CheckSpace(byte[] instance, uint address, INativeMemory memory, IBufferedSaveHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.Probe(address + NameOffset) == 0)
		{
			return 3;
		}
		uint handle = Read(instance, HandleOffset);
		int free = host.FreeBlocks(handle, 0);
		uint live = memory.ReadUInt32(ResourceHolders.RenderObjectGlobal);
		int needed = live == 0 ? 0 : (int)memory.ReadUInt32(live + NeededBlocksOffset);
		if (needed > free)
		{
			return 2;
		}
		int build = host.BuildMode(handle);
		int slots = host.FreeSlots(handle);
		return build < 0x1000 && slots >= (int)Read(instance, NeededSlotsOffset) ? 0 : 1;
	}

	/// <summary>
	/// 0x006C0A00: shows <paramref name="text"/> (flags 0x81) on the notice of the sub-object at +0x1C, first opening
	/// the notice into +0x47C at (400, 220) when there is none. The original passes a stack buffer for the opening text
	/// whose first byte is zero, so the notice opens empty; here that is text 0.
	/// </summary>
	[Original(0x006C0A00)]
	public static void ShowNotice(byte[] instance, uint address, uint text, IBufferedSaveHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint subobject = address + 0x1C;
		if (Read(instance, NoticeOffset) == 0)
		{
			Write(instance, NoticeOffset, host.OpenNotice(subobject, 0, 400f, 220f));
		}
		host.SetNoticeText(subobject, text, 0x81);
	}

	/// <summary>0x006C0A68: moves to <see cref="CloseState"/>.</summary>
	[Original(0x006C0A68)]
	public static void MoveToClose(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		Write(instance, StateOffset, CloseState);
	}

	/// <summary>
	/// 0x006C02E8: writes the slot save: marks the board active (<see cref="QuestBoard.ActiveBoardGlobal"/> = 1), then
	/// writes the buffer at +0x468 (size +0x458) as the name at +0x434 with record <see cref="QuestBoard.SlotLoadRecord"/>
	/// to device 0. A non-zero result clears the active mark; zero shows message (0x2A, 9), resets the countdown, moves
	/// to state 3 and sets <see cref="QuestBoard.RefreshGlobal"/>.
	/// </summary>
	[Original(0x006C02E8)]
	public static void WriteSlot(byte[] instance, uint address, INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(QuestBoard.ActiveBoardGlobal, 1);
		ulong device = host.DeviceHandle(0);
		if (host.WriteFile(device, QuestBoard.SlotLoadRecord, address + NameOffset, Read(instance, BufferOffset), Read(instance, SlotSizeOffset)) != 0)
		{
			memory.WriteUInt32(QuestBoard.ActiveBoardGlobal, 0);
			return;
		}
		ShowNotice(instance, address, host.GetMessage(0x2A, 9), host);
		Write(instance, CountdownOffset, Countdown);
		Write(instance, StateOffset, 3);
		memory.WriteUInt32(QuestBoard.RefreshGlobal, 1);
	}

	/// <summary>
	/// 0x006C058C: writes the system save: marks the board active, then writes the buffer at +0x468 (size +0x45C) as
	/// <see cref="SystemSaveName"/> with record <see cref="QuestBoard.SystemLoadRecord"/> to device 0. A non-zero result
	/// clears the active mark; zero resets the countdown, moves to state 6 and sets <see cref="QuestBoard.RefreshGlobal"/>.
	/// </summary>
	[Original(0x006C058C)]
	public static void WriteSystem(byte[] instance, INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(QuestBoard.ActiveBoardGlobal, 1);
		ulong device = host.DeviceHandle(0);
		if (host.WriteFile(device, QuestBoard.SystemLoadRecord, SystemSaveName, Read(instance, BufferOffset), Read(instance, SystemSizeOffset)) != 0)
		{
			memory.WriteUInt32(QuestBoard.ActiveBoardGlobal, 0);
			return;
		}
		Write(instance, CountdownOffset, Countdown);
		Write(instance, StateOffset, 6);
		memory.WriteUInt32(QuestBoard.RefreshGlobal, 1);
	}

	/// <summary>
	/// 0x006C0668: clears bit 4 of word +8 of <see cref="QuestRenderState.LinkedObjectGlobal"/>'s object, frees and clears
	/// the buffers at +0x468 and +0x46C, resets the resources (<see cref="QuestRenderState.ResetResources"/>) and sets
	/// bit 0 of the object's word +8.
	/// </summary>
	[Original(0x006C0668)]
	public static void Finish(byte[] instance, INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint linked = memory.ReadUInt32(QuestRenderState.LinkedObjectGlobal);
		if (linked != 0)
		{
			memory.WriteUInt16(linked + 8, (ushort)(memory.ReadUInt16(linked + 8) & 0xFFEF));
		}
		foreach (int offset in (ReadOnlySpan<int>)[BufferOffset, HeaderBufferOffset])
		{
			uint buffer = Read(instance, offset);
			if (buffer != 0)
			{
				host.FreeBuffer(buffer);
				Write(instance, offset, 0);
			}
		}
		host.ResetResources();
		BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(8), (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(8)) | 1));
	}

	/// <summary>0x006C06CC: the dismiss call, then state 7.</summary>
	[Original(0x006C06CC)]
	public static void Dismiss(byte[] instance, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.Dismiss();
		Write(instance, StateOffset, 7);
	}

	/// <summary>
	/// 0x006C06E0: waits for the notice at +0x47C (when there is one) to go idle, then on
	/// <see cref="IsAdvancePressed"/> moves to the state at +0x430.
	/// </summary>
	[Original(0x006C06E0)]
	public static void AwaitNotice(byte[] instance, INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint notice = Read(instance, NoticeOffset);
		if (notice != 0 && !host.IsNoticeIdle(notice))
		{
			return;
		}
		if (IsAdvancePressed(memory, host))
		{
			Write(instance, StateOffset, Read(instance, NextStateOffset));
		}
	}

	/// <summary>
	/// 0x006C0714: whether the active pad holds the confirm mask (<see cref="AttachedHandleSteps.ConfirmMaskGlobal"/>)
	/// or, reading the active pad again, the <see cref="DismissMaskGlobal"/> mask.
	/// </summary>
	[Original(0x006C0714)]
	public static bool IsAdvancePressed(INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal)))
		{
			return true;
		}
		return host.IsPressed(Pad(host), memory.ReadUInt32(DismissMaskGlobal));
	}

	/// <summary>
	/// 0x006C076C: the overwrite prompt. With no panel at +0x478 it creates one (<see cref="IBufferedSavePromptHost.CreatePanel"/>
	/// on text 0x2D) and stores it. A panel whose word at +0x84 has bit 1 set has been answered: selection 0 moves to
	/// state 1, selection 1 to <see cref="CloseState"/>, any other leaves the state; bit 2 set instead is a cancel and moves to
	/// <see cref="CloseState"/>. Either way the panel is released and +0x478 cleared.
	/// </summary>
	[Original(0x006C076C)]
	public static void AwaitPrompt(byte[] instance, INativeMemory memory, IBufferedSavePromptHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint panel = Read(instance, PromptOffset);
		if (panel == 0)
		{
			panel = host.CreatePanel(host.GetText(PromptText));
			Write(instance, PromptOffset, panel);
		}
		if (panel == 0)
		{
			return;
		}
		ushort flags = memory.ReadUInt16(panel + 0x84);
		if ((flags & 2) != 0)
		{
			int selection = host.GetSelection(panel);
			if (selection == 0)
			{
				Write(instance, StateOffset, 1);
			}
			else if (selection == 1)
			{
				Write(instance, StateOffset, CloseState);
			}
		}
		else if ((flags & 4) != 0)
		{
			Write(instance, StateOffset, CloseState);
		}
		else
		{
			return;
		}
		host.ReleaseHandle(Read(instance, PromptOffset));
		Write(instance, PromptOffset, 0);
	}

	/// <summary>
	/// 0x006C0830: builds the save buffer at +0x46C from the named record's data (<see cref="QuestBoard.NamedLoadRecord"/>
	/// +0x24 size, +0x28 pointer) and the slot record's (<see cref="QuestBoard.SlotLoadRecord"/> +0x24, +0x28): each part
	/// rounded up to 4 bytes behind a 0x18-byte header whose +8/+0xC hold the rounded sizes and +0x10/+0x14 the sizes.
	/// It sets both cipher keys to the build mode, encodes the buffer (<see cref="QuestBlockCipher.Encode"/>), stores the
	/// size at +0x470, the blocks at +0x458 and 1 slot at +0x460, copies the name from <see cref="SaveNameGlobal"/> (0x20
	/// bytes, last byte cleared) to +0x434, and with system parts (<see cref="QuestBoard.SystemLoadRecord"/> +0x24) above
	/// zero adds a slot and their blocks at +0x45C. +0x464 gets both block counts as bytes. The allocation is not
	/// checked; a failed one faults in the original.
	/// </summary>
	[Original(0x006C0830)]
	public static void BuildBuffer(byte[] instance, INativeMemory memory, IBufferedSaveBuildHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint total = Align(memory.ReadUInt32(QuestBoard.SlotLoadRecord + 0x24)) + Align(memory.ReadUInt32(QuestBoard.NamedLoadRecord + 0x24)) + BufferHeaderSize;
		uint buffer = host.Allocate(total);
		Write(instance, HeaderBufferOffset, buffer);
		Copy(memory, buffer + BufferHeaderSize, memory.ReadUInt32(QuestBoard.NamedLoadRecord + 0x28), memory.ReadUInt32(QuestBoard.NamedLoadRecord + 0x24));
		uint first = Align(memory.ReadUInt32(QuestBoard.NamedLoadRecord + 0x24));
		memory.WriteUInt32(buffer + 8, first);
		memory.WriteUInt32(buffer + 0x10, memory.ReadUInt32(QuestBoard.NamedLoadRecord + 0x24));
		Copy(memory, first + buffer + BufferHeaderSize, memory.ReadUInt32(QuestBoard.SlotLoadRecord + 0x28), memory.ReadUInt32(QuestBoard.SlotLoadRecord + 0x24));
		memory.WriteUInt32(buffer + 0xC, Align(memory.ReadUInt32(QuestBoard.SlotLoadRecord + 0x24)));
		memory.WriteUInt32(buffer + 0x14, memory.ReadUInt32(QuestBoard.SlotLoadRecord + 0x24));
		int mode = SystemSave.BuildMode();
		if (mode == 0)
		{
			mode = SystemSave.BuildMode();
		}
		memory.WriteUInt32(QuestBlockCipher.BlockKeyGlobal, (uint)mode);
		memory.WriteUInt32(QuestBlockCipher.MixKeyGlobal, (uint)mode);
		host.Encode(Read(instance, HeaderBufferOffset), total);
		Write(instance, EncodedSizeOffset, total);
		Write(instance, SlotSizeOffset, (uint)SaveFileCheck.FileBlocks(1, 0, (int)total));
		Write(instance, NeededSlotsOffset, 1);
		for (int i = 0; i < 0x20; i++)
		{
			byte value = memory.ReadByte(SaveNameGlobal + (uint)i);
			instance[NameOffset + i] = value;
			if (value == 0)
			{
				instance.AsSpan(NameOffset + i, 0x20 - i).Clear();
				break;
			}
		}
		instance[NameOffset + 0x1F] = 0;
		Write(instance, SystemSizeOffset, 0);
		int parts = (int)memory.ReadUInt32(QuestBoard.SystemLoadRecord + 0x24);
		if (parts > 0)
		{
			int blocks = SaveFileCheck.FileBlocks(1, 0, parts);
			Write(instance, NeededSlotsOffset, Read(instance, NeededSlotsOffset) + 1);
			Write(instance, SystemSizeOffset, (uint)blocks);
		}
		ulong device = host.DeviceHandle(0);
		Write(instance, NeededBlocksOffset, (uint)SaveFileCheck.FileBlocksWithHeader(unchecked((int)device), unchecked((int)(device >> 32)),
			unchecked((int)(Read(instance, SlotSizeOffset) << BlockShift)), unchecked((int)(Read(instance, SystemSizeOffset) << BlockShift))));
	}

	/// <summary>
	/// 0x006C0A74: the first step: sets bit 4 of word +8 of <see cref="QuestRenderState.LinkedObjectGlobal"/>'s object,
	/// builds the save buffer (<see cref="BuildBuffer"/>) and checks the space (<see cref="CheckSpace"/>): 0 moves to state
	/// 1; 1 and 2 show message (0x2A, 6) and (0x2A, 7) and move to state 0xB, then 0xA after the notice; 3 shows message
	/// (0x2A, 8) and moves to state 0xC.
	/// </summary>
	[Original(0x006C0A74)]
	public static void Start(byte[] instance, uint address, INativeMemory memory, IBufferedSaveBuildHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint linked = memory.ReadUInt32(QuestRenderState.LinkedObjectGlobal);
		if (linked != 0)
		{
			memory.WriteUInt16(linked + 8, (ushort)(memory.ReadUInt16(linked + 8) | 0x10));
		}
		BuildBuffer(instance, memory, host);
		switch (CheckSpace(instance, address, memory, host))
		{
			case 0:
				Write(instance, StateOffset, 1);
				break;
			case 1:
				ShowNotice(instance, address, host.GetMessage(0x2A, 6), host);
				Write(instance, StateOffset, 0xB);
				Write(instance, NextStateOffset, CloseState);
				break;
			case 2:
				ShowNotice(instance, address, host.GetMessage(0x2A, 7), host);
				Write(instance, StateOffset, 0xB);
				Write(instance, NextStateOffset, CloseState);
				break;
			case 3:
				ShowNotice(instance, address, host.GetMessage(0x2A, 8), host);
				Write(instance, StateOffset, 0xC);
				break;
		}
	}

	/// <summary>
	/// 0x006C0168: hands the encoded buffer (+0x46C, size +0x470) to the save call under the slot record's name
	/// (<see cref="QuestBoard.SlotLoadRecord"/>) with a new work buffer of +0x458 blocks at +0x468; see <see cref="Submit"/>.
	/// The result <see cref="QuestBoard.LoadFailed"/> moves to state 9, any other to state 2.
	/// </summary>
	[Original(0x006C0168)]
	public static void SubmitSlot(byte[] instance, INativeMemory memory, IQuestBoardLoadHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Submit(instance, memory, SlotSizeOffset, QuestBoard.SlotLoadRecord, Read(instance, HeaderBufferOffset), Read(instance, EncodedSizeOffset), 2, host);
	}

	/// <summary>
	/// 0x006C040C: <see cref="SubmitSlot"/> for the system record (<see cref="QuestBoard.SystemLoadRecord"/>): its data
	/// (+0x28) and size (+0x24) with a work buffer of +0x45C blocks; success moves to state 5.
	/// </summary>
	[Original(0x006C040C)]
	public static void SubmitSystem(byte[] instance, INativeMemory memory, IQuestBoardLoadHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Submit(instance, memory, SystemSizeOffset, QuestBoard.SystemLoadRecord, memory.ReadUInt32(QuestBoard.SystemLoadRecord + 0x28),
			memory.ReadUInt32(QuestBoard.SystemLoadRecord + 0x24), 5, host);
	}

	/// <summary>
	/// 0x006C0364: counts the countdown at +0x474 down; at zero (and outside a build mode) frees the buffers at +0x468
	/// and +0x46C, then with system blocks at +0x45C moves to state 4, otherwise shows message (0x2A, 5) and moves to
	/// state 0xB, then 0xA after the notice. Either way it clears <see cref="QuestBoard.ActiveBoardGlobal"/>.
	/// </summary>
	[Original(0x006C0364)]
	public static void FinishSlot(byte[] instance, uint address, INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (CountDown(instance) || SystemSave.BuildMode() != 0)
		{
			return;
		}
		Free(instance, BufferOffset, host);
		Free(instance, HeaderBufferOffset, host);
		if ((int)Read(instance, SystemSizeOffset) > 0)
		{
			Write(instance, StateOffset, 4);
		}
		else
		{
			ShowNotice(instance, address, host.GetMessage(0x2A, 5), host);
			Write(instance, StateOffset, 0xB);
			Write(instance, NextStateOffset, CloseState);
		}
		memory.WriteUInt32(QuestBoard.ActiveBoardGlobal, 0);
	}

	/// <summary>
	/// 0x006C05F0: counts the countdown at +0x474 down; at zero (and outside a build mode) frees the buffer at +0x468,
	/// shows message (0x2A, 5), moves to state 0xB (then 0xA after the notice) and clears
	/// <see cref="QuestBoard.ActiveBoardGlobal"/>.
	/// </summary>
	[Original(0x006C05F0)]
	public static void FinishSystem(byte[] instance, uint address, INativeMemory memory, IBufferedSaveStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (CountDown(instance) || SystemSave.BuildMode() != 0)
		{
			return;
		}
		Free(instance, BufferOffset, host);
		ShowNotice(instance, address, host.GetMessage(0x2A, 5), host);
		Write(instance, StateOffset, 0xB);
		Write(instance, NextStateOffset, CloseState);
		memory.WriteUInt32(QuestBoard.ActiveBoardGlobal, 0);
	}

	/// <summary>
	/// The shared submit step: outside a build mode, frees +0x468 and allocates the blocks at
	/// <paramref name="blocksOffset"/> there (stopping when that fails), then builds the 0x60-byte request: 0x12 bytes of
	/// <see cref="QuestBoard.LoadPrefixName"/>, 0x22 bytes of the record's name at +0x12, the key
	/// (<see cref="QuestBoard.LoadKeyGlobal"/>) at +0x34, word 1 at +0x4C, +0x4E and +0x54, and the data and size at +0x58
	/// and +0x5C.
	/// </summary>
	private static void Submit(byte[] instance, INativeMemory memory, int blocksOffset, uint record, uint data, uint size, uint state, IQuestBoardLoadHost host)
	{
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		uint old = Read(instance, BufferOffset);
		if (old != 0)
		{
			host.FreeBuffer(old);
			Write(instance, BufferOffset, 0);
		}
		uint buffer = host.Allocate(Read(instance, blocksOffset) << BlockShift);
		Write(instance, BufferOffset, buffer);
		if (buffer == 0)
		{
			return;
		}
		Span<byte> request = stackalloc byte[0x60];
		request.Clear();
		CopyString(memory, QuestBoard.LoadPrefixName, request[..0x12]);
		CopyString(memory, record, request.Slice(0x12, 0x22));
		for (int i = 0; i < 16; i += 4)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(request[(0x34 + i)..], memory.ReadUInt32(QuestBoard.LoadKeyGlobal + (uint)i));
		}
		BinaryPrimitives.WriteUInt16LittleEndian(request[0x4C..], 1);
		BinaryPrimitives.WriteUInt16LittleEndian(request[0x4E..], 1);
		BinaryPrimitives.WriteUInt16LittleEndian(request[0x54..], 1);
		BinaryPrimitives.WriteUInt32LittleEndian(request[0x58..], data);
		BinaryPrimitives.WriteUInt32LittleEndian(request[0x5C..], size);
		int result = host.LoadSave(Read(instance, BufferOffset), request);
		Write(instance, StateOffset, result == QuestBoard.LoadFailed ? 9 : state);
	}

	private static bool CountDown(byte[] instance)
	{
		int countdown = (int)Read(instance, CountdownOffset);
		if (countdown <= 0)
		{
			return false;
		}
		Write(instance, CountdownOffset, (uint)(countdown - 1));
		return true;
	}

	private static void Free(byte[] instance, int offset, IBufferedSaveStepHost host)
	{
		uint buffer = Read(instance, offset);
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
			Write(instance, offset, 0);
		}
	}

	private static void CopyString(INativeMemory memory, uint source, Span<byte> field)
	{
		for (int i = 0; i < field.Length; i++)
		{
			byte value = memory.ReadByte(source + (uint)i);
			if (value == 0)
			{
				break;
			}
			field[i] = value;
		}
	}

	private static uint Align(uint size) => (size + 3) & ~3u;

	private static void Copy(INativeMemory memory, uint target, uint source, uint length)
	{
		for (uint i = 0; i < length; i++)
		{
			memory.WriteByte(target + i, memory.ReadByte(source + i));
		}
	}

	private static uint Pad(IBufferedSaveStepHost host) => AttachedHandleSteps.PadStates + (uint)host.ActivePad() * 0x50;

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>The calls the buffered save object's steps make.</summary>
public interface IBufferedSaveHost
{
	/// <summary>0x0082C15C: the existence check by name (<see cref="SaveFileCheck.Probe"/>).</summary>
	int Probe(uint name);

	/// <summary>0x0082C22C: the free blocks on the save device (<see cref="SaveFileCheck.FreeBlocks"/>).</summary>
	int FreeBlocks(uint handle, int skip);

	/// <summary>0x006DC358: the build mode (<see cref="SystemSave.BuildMode"/>).</summary>
	int BuildMode(uint handle);

	/// <summary>0x008002F0: the free save slots (<see cref="SystemSave.FreeSlots"/>).</summary>
	int FreeSlots(uint handle);

	/// <summary>0x006DBCF0: opens the sub-object's notice with its text at a point.</summary>
	uint OpenNotice(uint subobject, uint text, float x, float y);

	/// <summary>0x006DB5D4: sets the notice text with flags.</summary>
	void SetNoticeText(uint subobject, uint text, int flags);
}

/// <summary>The further calls the buffered save object's write, finish and notice steps make.</summary>
public interface IBufferedSaveStepHost : IBufferedSaveHost
{
	/// <summary>0x007827EC: the device handle pair at <c>0xA9C110</c> for <paramref name="index"/> (zero unless it is 0).</summary>
	ulong DeviceHandle(int index);

	/// <summary>0x0078280C: writes a file to the device; zero when it fails.</summary>
	int WriteFile(ulong device, uint record, uint name, uint buffer, uint size);

	/// <summary>0x00792FE8: looks up a message by group and id.</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x0082E960: frees a buffer.</summary>
	void FreeBuffer(uint buffer);

	/// <summary>0x006BE758: resets the shared resources (<see cref="QuestRenderState.ResetResources"/>).</summary>
	void ResetResources();

	/// <summary>0x0079AC9C: the dismiss call.</summary>
	void Dismiss();

	/// <summary>0x0073B170: whether the notice is idle.</summary>
	bool IsNoticeIdle(uint notice);

	/// <summary>0x00694C6C: returns the active controller index.</summary>
	int ActivePad();

	/// <summary>0x007C1160: returns whether the controller state at <paramref name="pad"/> holds <paramref name="mask"/>.</summary>
	bool IsPressed(uint pad, uint mask);
}

/// <summary>The further calls 0x006C0830 and 0x006C0A74 make.</summary>
public interface IBufferedSaveBuildHost : IBufferedSaveStepHost
{
	/// <summary>0x0082E940: allocates a buffer.</summary>
	uint Allocate(uint size);

	/// <summary>
	/// 0x006BDE84: <see cref="QuestBlockCipher.Encode"/> entered past its stack loads, with the buffer in <c>eax</c> and
	/// its size in <c>edx</c>.
	/// </summary>
	void Encode(uint buffer, uint size);
}

/// <summary>The callees of <see cref="BufferedSave.AwaitPrompt"/>.</summary>
public interface IBufferedSavePromptHost
{
	/// <summary>0x0073EC50: looks up a text by id.</summary>
	uint GetText(int id);

	/// <summary>0x00735874: creates a panel from a text.</summary>
	uint CreatePanel(uint text);

	/// <summary>0x007365F4: returns the panel's selection.</summary>
	int GetSelection(uint dialog);

	/// <summary>0x007127B0: releases a handle.</summary>
	void ReleaseHandle(uint handle);
}
