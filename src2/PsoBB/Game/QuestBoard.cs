using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// The quest board steps that move the board object's state (+0x49C) after a download, a menu close or a reset.
/// </summary>
public static class QuestBoard
{
	/// <summary>The offset of the board's state word.</summary>
	public const int StateOffset = 0x49C;

	/// <summary>The global the close steps clear (<c>0xAAB3AC</c>).</summary>
	public const uint ActiveBoardGlobal = 0x00AAB3AC;

	/// <summary>
	/// 0x006BFDD4: state 2; releases and clears the handle at +0x490, releases the pending sub-object
	/// (<see cref="ResourceHolders.ReleasePendingSubobject"/>) and clears +0x42C.
	/// </summary>
	[Original(0x006BFDD4)]
	public static void Restart(byte[] instance, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, StateOffset, 2);
		uint handle = Read(instance, 0x490);
		if (handle != 0)
		{
			host.ReleaseHandle(handle);
			Write(instance, 0x490, 0);
		}
		ResourceHolders.ReleasePendingSubobject(instance, host);
		Write(instance, 0x42C, 0);
	}

	/// <summary>
	/// 0x006BF22C: in the shipped build mode (<see cref="SystemSave.BuildMode"/> zero) frees and clears the buffer at
	/// +0x460, moves to state 0xB and clears <see cref="ActiveBoardGlobal"/>.
	/// </summary>
	[Original(0x006BF22C)]
	public static void CloseToList(byte[] instance, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		FreeBuffer(instance, host);
		Write(instance, StateOffset, 0xB);
		host.StoreGlobal(ActiveBoardGlobal, 0);
	}

	/// <summary>
	/// 0x006BEF48: like <see cref="CloseToList"/> but also clears bit 1 of the word at +0x84 of the label at +0x48C and,
	/// when the label has a child at +0x60, runs 0x760ACC(child, 1); then state 0xE.
	/// </summary>
	[Original(0x006BEF48)]
	public static void CloseLabel(byte[] instance, INativeMemory memory, IResourceHolderHost host, Action<uint, int> refreshChild)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(refreshChild);
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		FreeBuffer(instance, host);
		ReleaseLabel(instance, memory, refreshChild);
		Write(instance, StateOffset, 0xE);
		host.StoreGlobal(ActiveBoardGlobal, 0);
	}

	/// <summary>The save name 0x006BEC38 writes under (<c>0x96BFA0</c>, "PSO______099").</summary>
	public const uint SystemSaveName = 0x0096BFA0;

	/// <summary>The global 0x006BF270 sets after a save (<c>0xA95D6C</c>).</summary>
	public const uint RefreshGlobal = 0x00A95D6C;

	/// <summary>0x006BEC38: saves the +0x46C bytes under <see cref="SystemSaveName"/>; on success state 0x10.</summary>
	[Original(0x006BEC38)]
	public static void SaveSystem(byte[] instance, uint address, IQuestBoardStepHost host) =>
		Save(instance, address, SystemSaveName, 0x46C, 0x10, false, host);

	/// <summary>0x006BEFB8: saves the +0x468 bytes under the name at +0x47D; on success state 0xD.</summary>
	[Original(0x006BEFB8)]
	public static void SaveNamed(byte[] instance, uint address, IQuestBoardStepHost host) =>
		Save(instance, address, address + 0x47D, 0x468, 0xD, false, host);

	/// <summary>0x006BF270: saves the +0x464 bytes under the name at +0x470; on success state 0xA and the refresh flag.</summary>
	[Original(0x006BF270)]
	public static void SaveSlot(byte[] instance, uint address, IQuestBoardStepHost host) =>
		Save(instance, address, address + 0x470, 0x464, 0xA, true, host);

	/// <summary>
	/// 0x006BE90C: when the active pad holds either the confirm (<c>[0xA0F674]</c>) or cancel (<c>[0xA0F678]</c>) mask,
	/// runs 0x79AC9C and moves to state 0x15.
	/// </summary>
	[Original(0x006BE90C)]
	public static void AwaitDismiss(byte[] instance, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal))
			&& !host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal + 4)))
		{
			return;
		}
		host.Dismiss();
		Write(instance, StateOffset, 0x15);
	}

	/// <summary>
	/// 0x006BEB64: in the shipped build mode frees the buffer at +0x460, releases the label at +0x48C as
	/// <see cref="CloseLabel"/> does, shows message 0x41 on the notice, moves to state 0x13 and clears
	/// <see cref="ActiveBoardGlobal"/>.
	/// </summary>
	[Original(0x006BEB64)]
	public static void FinishDelete(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		uint buffer = Read(instance, 0x460);
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
			Write(instance, 0x460, 0);
		}
		ReleaseLabel(instance, memory, host.RefreshChild);
		ShowNotice(instance, address, host.GetMessageText(0x41), host);
		Write(instance, StateOffset, 0x13);
		host.StoreGlobal(ActiveBoardGlobal, 0);
	}

	/// <summary>
	/// 0x006BEA90: waits while the notice at +0x494 exists and is still busy (0x6DB7B8 zero); then, when the active
	/// pad holds the confirm or cancel mask, shows message (0x2A, 1) on the notice and moves to state 4.
	/// </summary>
	[Original(0x006BEA90)]
	public static void AcknowledgeNotice(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Read(instance, 0x494) != 0 && !host.IsNoticeIdle(address + 0x1C))
		{
			return;
		}
		if (!host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal))
			&& !host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal + 4)))
		{
			return;
		}
		ShowNotice(instance, address, host.GetMessage(0x2A, 1), host);
		Write(instance, StateOffset, 4);
	}

	/// <summary>
	/// 0x006BE968: clears <see cref="RefreshGlobal"/>; a held confirm mask shows message (0x2A, 1) and moves to
	/// state 4, then a held cancel mask shows message 0x42 and moves to state 0x14 (both can run in one call).
	/// </summary>
	[Original(0x006BE968)]
	public static void PromptConfirmOrCancel(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.StoreGlobal(RefreshGlobal, 0);
		if (host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal)))
		{
			ShowNotice(instance, address, host.GetMessage(0x2A, 1), host);
			Write(instance, StateOffset, 4);
		}
		if (host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal + 4)))
		{
			ShowNotice(instance, address, host.GetMessageText(0x42), host);
			Write(instance, StateOffset, 0x14);
		}
	}

	/// <summary>
	/// 0x006BF4EC: reads the dialog at +0x490. When bit 1 of its word +0x84 is set, selection 0 (0x7365F4) releases
	/// the dialog and moves to state 7, selection 1 accepts, and any other selection falls through to the bit 2 test;
	/// bit 2 also accepts. Accepting releases the dialog and the label (+0x48C), shows message (0x2A, 1) and moves to
	/// state 4.
	/// </summary>
	[Original(0x006BF4EC)]
	public static void AnswerPrompt(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint dialog = Read(instance, 0x490);
		if (dialog == 0)
		{
			return;
		}
		if ((memory.ReadUInt16(dialog + 0x84) & 2) != 0)
		{
			int selection = host.GetSelection(dialog);
			if (selection == 0)
			{
				ReleaseDialog(instance, host);
				Write(instance, StateOffset, 7);
				return;
			}
			if (selection == 1)
			{
				Accept(instance, address, memory, host);
				return;
			}
		}
		if ((memory.ReadUInt16(dialog + 0x84) & 4) != 0)
		{
			Accept(instance, address, memory, host);
		}
	}

	/// <summary>The name prefix both load steps copy into the load record (<c>0x9CEAB4</c>, 0x12 bytes).</summary>
	public const uint LoadPrefixName = 0x009CEAB4;

	/// <summary>The 16-byte key both load steps copy into the load record (<c>0xA95E4C</c>).</summary>
	public const uint LoadKeyGlobal = 0x00A95E4C;

	/// <summary>The record 0x006BF068 loads from: a 0x22-byte name, then the words at +0x24 and +0x28 (<c>0xA95D00</c>).</summary>
	public const uint NamedLoadRecord = 0x00A95D00;

	/// <summary>The record 0x006BF328 loads from (<c>0xA95CA0</c>), laid out like <see cref="NamedLoadRecord"/>.</summary>
	public const uint SlotLoadRecord = 0x00A95CA0;

	/// <summary>The result 0x0082C34C returns when the load failed.</summary>
	public const int LoadFailed = unchecked((int)0xFFFFFF00);

	/// <summary>0x006BF068: loads the named save (size +0x468, record <see cref="NamedLoadRecord"/>); on success state 0xC.</summary>
	[Original(0x006BF068)]
	public static void LoadNamed(byte[] instance, INativeMemory memory, IQuestBoardLoadHost host) =>
		Load(instance, memory, NamedLoadRecord, 0x468, 0xC, host);

	/// <summary>0x006BF328: loads the slot save (size +0x464, record <see cref="SlotLoadRecord"/>); on success state 9.</summary>
	[Original(0x006BF328)]
	public static void LoadSlot(byte[] instance, INativeMemory memory, IQuestBoardLoadHost host) =>
		Load(instance, memory, SlotLoadRecord, 0x464, 9, host);

	/// <summary>
	/// The shared load step: nothing for a negative handle (+0x45C) or outside the shipped build mode. A size of zero
	/// or less moves to state 0x11. Otherwise it frees the buffer at +0x460, allocates size &lt;&lt; 14 bytes into it
	/// (state 0x11 on failure), builds the 0x60-byte load record and loads through 0x82C34C. A failed load moves to
	/// state 0x11; otherwise a result that differs from the size replaces it, and the state becomes
	/// <paramref name="state"/>.
	/// </summary>
	private static void Load(byte[] instance, INativeMemory memory, uint record, int sizeOffset, uint state, IQuestBoardLoadHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((int)Read(instance, 0x45C) < 0)
		{
			return;
		}
		LoadBody(instance, memory, record, sizeOffset, state, host);
	}

	/// <summary>The record 0x006BECE4 loads from (<c>0xA95C40</c>), laid out like <see cref="NamedLoadRecord"/>.</summary>
	public const uint SystemLoadRecord = 0x00A95C40;

	/// <summary>
	/// 0x006BECE4: outside download mode 1 (<see cref="QuestRenderState.ModeGlobal"/>) shows message 0x41 on the
	/// notice and moves to state 0x13. In mode 1 a negative handle (+0x45C) or a word at +0x24 of
	/// <see cref="SystemLoadRecord"/> of zero or less moves to state 0x11; otherwise it loads the system save as the
	/// other load steps do (size +0x46C), with state 0xF on success.
	/// </summary>
	[Original(0x006BECE4)]
	public static void LoadSystem(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost notices, IQuestBoardLoadHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(notices);
		ArgumentNullException.ThrowIfNull(host);
		if ((sbyte)memory.ReadByte(QuestRenderState.ModeGlobal) != 1)
		{
			ShowNotice(instance, address, notices.GetMessageText(0x41), notices);
			Write(instance, StateOffset, 0x13);
			return;
		}
		if ((int)Read(instance, 0x45C) < 0 || (int)memory.ReadUInt32(SystemLoadRecord + 0x24) <= 0)
		{
			Write(instance, StateOffset, 0x11);
			return;
		}
		LoadBody(instance, memory, SystemLoadRecord, 0x46C, 0xF, host);
	}

	private static void LoadBody(byte[] instance, INativeMemory memory, uint record, int sizeOffset, uint state, IQuestBoardLoadHost host)
	{
		if (SystemSave.BuildMode() != 0)
		{
			return;
		}
		int size = (int)Read(instance, sizeOffset);
		if (size <= 0)
		{
			Write(instance, StateOffset, 0x11);
			return;
		}
		uint old = Read(instance, 0x460);
		if (old != 0)
		{
			host.FreeBuffer(old);
			Write(instance, 0x460, 0);
		}
		uint buffer = host.Allocate((uint)(size << 14));
		Write(instance, 0x460, buffer);
		if (buffer == 0)
		{
			Write(instance, StateOffset, 0x11);
			return;
		}
		Span<byte> request = stackalloc byte[0x60];
		CopyString(memory, LoadPrefixName, request[..0x12]);
		CopyString(memory, record, request.Slice(0x12, 0x22));
		for (int i = 0; i < 16; i += 4)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(request[(0x34 + i)..], memory.ReadUInt32(LoadKeyGlobal + (uint)i));
		}
		BinaryPrimitives.WriteUInt16LittleEndian(request[0x4C..], 1);
		BinaryPrimitives.WriteUInt16LittleEndian(request[0x4E..], 1);
		BinaryPrimitives.WriteUInt16LittleEndian(request[0x54..], 1);
		BinaryPrimitives.WriteUInt32LittleEndian(request[0x58..], memory.ReadUInt32(record + 0x28));
		BinaryPrimitives.WriteUInt32LittleEndian(request[0x5C..], memory.ReadUInt32(record + 0x24));
		int result = host.LoadSave(buffer, request);
		if (result == LoadFailed)
		{
			Write(instance, StateOffset, 0x11);
			return;
		}
		if (result != size)
		{
			Write(instance, sizeOffset, (uint)result);
		}
		Write(instance, StateOffset, state);
	}

	/// <summary>strncpy (0x858900) into a zeroed field: copies up to the field's length, stopping at a zero byte.</summary>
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

	/// <summary>
	/// 0x006BFB4C: when there is no notice at +0x494, opens one with the opening text for the board kind at +0x4A0:
	/// message (0x2A, 0) for 0, message text 0x45 for 1, 0x60 for 2, and message (0x2A, 2/3/4) for 3/4/5; any other
	/// kind shows nothing.
	/// </summary>
	[Original(0x006BFB4C)]
	public static void ShowOpeningNotice(byte[] instance, uint address, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (Read(instance, 0x494) != 0)
		{
			return;
		}
		uint text;
		switch (Read(instance, 0x4A0))
		{
			case 0:
				text = host.GetMessage(0x2A, 0);
				break;
			case 1:
				text = host.GetMessageText(0x45);
				break;
			case 2:
				text = host.GetMessageText(0x60);
				break;
			case 3:
				text = host.GetMessage(0x2A, 2);
				break;
			case 4:
				text = host.GetMessage(0x2A, 3);
				break;
			case 5:
				text = host.GetMessage(0x2A, 4);
				break;
			default:
				return;
		}
		ShowNotice(instance, address, text, host);
	}

	/// <summary>The kind word the attached handle object takes (<c>0x9CEAAC</c>).</summary>
	public const uint AttachedKindGlobal = 0x009CEAAC;

	/// <summary>The callback 0x006BF6B8 stores at +0x1C and +0x20 of the object it attaches (<c>0x6BFE10</c>).</summary>
	public const uint AttachedCallback = 0x006BFE10;

	/// <summary>The free-block result that asks for the attached check object.</summary>
	public const int FreeBlocksAttach = unchecked((int)0xFFFFFF03);

	/// <summary>
	/// 0x006BF6B8: the save-space check. With handle 0 unsupported (0x82C204) it waits for the cancel mask and then
	/// shows message (0x2A, 1) and moves to state 4. Otherwise it reads the free blocks (0x82C22C(0, 0)):
	/// <see cref="FreeBlocksAttach"/> allocates and constructs the attached check object (callbacks
	/// <see cref="AttachedCallback"/>) and moves to state 0x16; -255 or -1 does nothing; fewer than +0x430 shows message
	/// text 0x45 and moves to state 0x12. Otherwise, with <see cref="SystemSave.BuildMode"/> below 0x1000 and the free
	/// slots (0x8002F0) at least +0x498, it replaces the dialog at +0x490 with a panel (0x735874, text 0x2D), shows
	/// message text 0x40 and moves to state 6; failing that it shows message text 0x60 and moves to state 0x12.
	/// </summary>
	/// <remarks>The original writes the callbacks through a null object when the allocation fails, so that faults.</remarks>
	[Original(0x006BF6B8)]
	public static void CheckSpace(byte[] instance, uint address, INativeMemory memory, IQuestBoardCheckHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!host.IsHandleSupported(0))
		{
			if (host.IsPressed(Pad(host), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal + 4)))
			{
				ShowNotice(instance, address, host.GetMessage(0x2A, 1), host);
				Write(instance, StateOffset, 4);
			}
			return;
		}
		int free = host.FreeBlocks(0, 0);
		if (free == FreeBlocksAttach)
		{
			uint created = host.AllocateObject(0x3C);
			if (created == 0)
			{
				throw new InvalidOperationException("The original writes the callbacks through a null object.");
			}
			byte[] attached = host.Resolve(created);
			ResourceHolders.ConstructAttachedHandleObject(attached, address, 0, (int)memory.ReadUInt32(AttachedKindGlobal), host);
			BinaryPrimitives.WriteUInt32LittleEndian(attached.AsSpan(0x1C), AttachedCallback);
			BinaryPrimitives.WriteUInt32LittleEndian(attached.AsSpan(0x20), AttachedCallback);
			Write(instance, StateOffset, 0x16);
			return;
		}
		if (free == SaveFileCheck.InvalidHandleStatus || free == -1)
		{
			return;
		}
		if (free < (int)Read(instance, 0x430))
		{
			ShowNotice(instance, address, host.GetMessageText(0x45), host);
			Write(instance, StateOffset, 0x12);
			return;
		}
		int mode = SystemSave.BuildMode();
		int slots = host.FreeSlots(0);
		if (mode < 0x1000 && slots >= (int)Read(instance, 0x498))
		{
			ReleaseDialog(instance, host);
			Write(instance, 0x490, host.CreatePanel(host.GetText(0x2D)));
			ShowNotice(instance, address, host.GetMessageText(0x40), host);
			Write(instance, StateOffset, 6);
			return;
		}
		ShowNotice(instance, address, host.GetMessageText(0x60), host);
		Write(instance, StateOffset, 0x12);
	}

	/// <summary>
	/// 0x006BFA90: reads the active pad once; the confirm mask moves to state 5, otherwise the cancel mask shows message
	/// text 0x42 on the notice and moves to state 0x14.
	/// </summary>
	[Original(0x006BFA90)]
	public static void ConfirmOrBack(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint pad = Pad(host);
		if (host.IsPressed(pad, memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal)))
		{
			Write(instance, StateOffset, 5);
			return;
		}
		if (!host.IsPressed(pad, memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal + 4)))
		{
			return;
		}
		ShowNotice(instance, address, host.GetMessageText(0x42), host);
		Write(instance, StateOffset, 0x14);
	}

	/// <summary>
	/// 0x006C0C08: frees the buffer at +0x460, releases the label (+0x48C) as <see cref="CloseLabel"/> does, shows
	/// message (0x2A, 1) on the notice, moves to state 4 and clears <see cref="RefreshGlobal"/>.
	/// </summary>
	[Original(0x006C0C08)]
	public static void ReturnToMenu(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint buffer = Read(instance, 0x460);
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
			Write(instance, 0x460, 0);
		}
		ReleaseLabel(instance, memory, host.RefreshChild);
		ShowNotice(instance, address, host.GetMessage(0x2A, 1), host);
		Write(instance, StateOffset, 4);
		host.StoreGlobal(RefreshGlobal, 0);
	}

	/// <summary>
	/// 0x006C0CC8: clears <see cref="QuestRenderState.FinishedFlag"/>, sets bit 4 of word +8 of the linked object
	/// (<see cref="QuestRenderState.LinkedObjectGlobal"/>) when there is one, moves to state 4 and shows message
	/// (0x2A, 1) on the notice.
	/// </summary>
	[Original(0x006C0CC8)]
	public static void Resume(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint linked = memory.ReadUInt32(QuestRenderState.LinkedObjectGlobal);
		memory.WriteByte(QuestRenderState.FinishedFlag, 0);
		if (linked != 0)
		{
			memory.WriteUInt16(linked + 8, (ushort)(memory.ReadUInt16(linked + 8) | 0x10));
		}
		Write(instance, StateOffset, 4);
		ShowNotice(instance, address, host.GetMessage(0x2A, 1), host);
	}

	/// <summary>The result 0x0082C378 returns for a save it cannot measure.</summary>
	public const int MeasureFailed = unchecked((int)0xFFFFFF00);

	/// <summary>
	/// 0x006C0D58: clears the total (+0x430), the three sizes (+0x464, +0x468, +0x46C) and the count (+0x498), then
	/// measures each record with a positive word at +0x24 through <paramref name="measure"/> (0x82C378(1, 0, word)):
	/// <see cref="NamedLoadRecord"/> into +0x468, <see cref="SlotLoadRecord"/> into +0x464 and
	/// <see cref="SystemLoadRecord"/> into +0x46C, adding each to the total and counting it. A failed measure moves to
	/// state 0x15 and stops; otherwise a positive total moves to state 1 and anything else to state 0x15.
	/// </summary>
	[Original(0x006C0D58)]
	public static void MeasureSaves(byte[] instance, INativeMemory memory, Func<int, int, int, int> measure)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(measure);
		foreach (int offset in (ReadOnlySpan<int>)[0x430, 0x464, 0x468, 0x46C, 0x498])
		{
			Write(instance, offset, 0);
		}
		foreach ((uint record, int sizeOffset) in (ReadOnlySpan<(uint, int)>)[(NamedLoadRecord, 0x468), (SlotLoadRecord, 0x464), (SystemLoadRecord, 0x46C)])
		{
			int count = (int)memory.ReadUInt32(record + 0x24);
			if (count <= 0)
			{
				continue;
			}
			int size = measure(1, 0, count);
			if (size == MeasureFailed)
			{
				Write(instance, StateOffset, 0x15);
				return;
			}
			Write(instance, 0x498, Read(instance, 0x498) + 1);
			Write(instance, 0x430, Read(instance, 0x430) + (uint)size);
			Write(instance, sizeOffset, (uint)size);
		}
		Write(instance, StateOffset, (int)Read(instance, 0x430) > 0 ? 1u : 0x15u);
	}

	/// <summary>The global that holds the board's steps while it is set (<c>0xAAB1F4</c>).</summary>
	public const uint HoldGlobal = 0x00AAB1F4;

	/// <summary>The status <see cref="SaveFileCheck.Check"/> returns for a missing save (<c>-251</c>).</summary>
	public const int MissingSave = SaveFileCheck.MissingStatus;

	/// <summary>The first number 0x006BE3B8 tries for a free save pair (<c>[0x96BFB0]</c>).</summary>
	public const int FirstSaveNumber = 4;

	/// <summary>The bound on the save numbers 0x006BE3B8 tries (<c>[0x96BFB4]</c>).</summary>
	public const int SaveNumberEnd = 95;

	/// <summary>The save-name prefix (<c>0x96BF94</c>), formatted with "%s%02d" (<c>0x96B754</c>).</summary>
	public const string SaveNamePrefix = "PSO______0";

	/// <summary>
	/// 0x006BE3B8: the board's per-frame step. Outside states 0, 0x15 and 0x16, and while <see cref="HoldGlobal"/> is
	/// clear, it gathers the supported save handles 0..7 (0x82C204) into a mask at +0x434; a mask that differs from
	/// +0x438 is stored there and, when <see cref="RefreshGlobal"/> is set, clears it, shows message text 0xB on the
	/// notice and moves to state 0x12, otherwise moves to state 1. It then runs the step for the state (0..0x16) through
	/// <see cref="IQuestBoardDispatchHost.RunStep"/>, except that state 4 first sets bit 2 of word +8 of the dialog at
	/// +0x490 and stops while <see cref="HoldGlobal"/> is set, or clears it before the step otherwise, and state 7 finds
	/// a free pair of save names: for each even number from <see cref="FirstSaveNumber"/> below
	/// <see cref="SaveNumberEnd"/>, when the name and the next one are both missing (0x82C198 on handle +0x45C) it
	/// writes them to +0x470 and +0x47D and moves to state 8; with none free it moves to state 0x11.
	/// </summary>
	[Original(0x006BE3B8)]
	public static void Update(byte[] instance, uint address, INativeMemory memory, IQuestBoardDispatchHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = Read(instance, StateOffset);
		if (state != 0 && state != 0x15 && state != 0x16 && memory.ReadUInt32(HoldGlobal) == 0)
		{
			Write(instance, 0x434, 0);
			for (int handle = 0; handle < 8; handle++)
			{
				if (host.IsHandleSupported((uint)handle))
				{
					Write(instance, 0x434, Read(instance, 0x434) | (1u << handle));
				}
			}
			uint mask = Read(instance, 0x434);
			if (mask != Read(instance, 0x438))
			{
				Write(instance, 0x438, mask);
				if (memory.ReadUInt32(RefreshGlobal) != 0)
				{
					memory.WriteUInt32(RefreshGlobal, 0);
					ShowNotice(instance, address, host.GetMessageText(0xB), host);
					state = 0x12;
				}
				else
				{
					state = 1;
				}
				Write(instance, StateOffset, state);
			}
		}
		if (state > 0x16)
		{
			return;
		}
		if (state == 4)
		{
			uint dialog = Read(instance, 0x490);
			if (memory.ReadUInt32(HoldGlobal) != 0)
			{
				if (dialog != 0)
				{
					memory.WriteUInt16(dialog + 8, (ushort)(memory.ReadUInt16(dialog + 8) | 4));
				}
				return;
			}
			if (dialog != 0)
			{
				memory.WriteUInt16(dialog + 8, (ushort)(memory.ReadUInt16(dialog + 8) & 0xFFFB));
			}
		}
		else if (state == 7)
		{
			FindFreeNames(instance, host);
			return;
		}
		host.RunStep(state);
	}

	private static void FindFreeNames(byte[] instance, IQuestBoardDispatchHost host)
	{
		instance.AsSpan(0x470, 13).Clear();
		instance.AsSpan(0x47D, 13).Clear();
		uint handle = Read(instance, 0x45C);
		for (int number = FirstSaveNumber; number < SaveNumberEnd; number += 2)
		{
			if (host.CheckFile(handle, SaveName(number)) == MissingSave && host.CheckFile(handle, SaveName(number + 1)) == MissingSave)
			{
				WriteName(instance.AsSpan(0x470), SaveName(number));
				WriteName(instance.AsSpan(0x47D), SaveName(number + 1));
				Write(instance, StateOffset, 8);
				return;
			}
		}
		Write(instance, StateOffset, 0x11);
	}

	private static string SaveName(int number) => SaveNamePrefix + number.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);

	private static void WriteName(Span<byte> target, string name)
	{
		for (int i = 0; i < name.Length; i++)
		{
			target[i] = (byte)name[i];
		}
		target[name.Length] = 0;
	}

	private static void Accept(byte[] instance, uint address, INativeMemory memory, IQuestBoardStepHost host)
	{
		ReleaseDialog(instance, host);
		ReleaseLabel(instance, memory, host.RefreshChild);
		ShowNotice(instance, address, host.GetMessage(0x2A, 1), host);
		Write(instance, StateOffset, 4);
	}

	private static void ReleaseDialog(byte[] instance, IQuestBoardStepHost host)
	{
		uint dialog = Read(instance, 0x490);
		if (dialog != 0)
		{
			host.ReleaseHandle(dialog);
			Write(instance, 0x490, 0);
		}
	}

	/// <summary>
	/// Shows <paramref name="text"/> (flags 0x81) on the notice of the sub-object at +0x1C, opening the notice (text
	/// 0x31 at (444, 84)) into +0x494 first when there is none.
	/// </summary>
	private static void ShowNotice(byte[] instance, uint address, uint text, IQuestBoardStepHost host)
	{
		uint subobject = address + 0x1C;
		if (Read(instance, 0x494) == 0)
		{
			Write(instance, 0x494, host.OpenNotice(subobject, host.GetText(0x31), 444f, 84f));
		}
		host.SetNoticeText(subobject, text, 0x81);
	}

	private static void ReleaseLabel(byte[] instance, INativeMemory memory, Action<uint, int> refreshChild)
	{
		uint label = Read(instance, 0x48C);
		if (label != 0)
		{
			memory.WriteUInt16(label + 0x84, (ushort)(memory.ReadUInt16(label + 0x84) & 0xFFFD));
			uint child = memory.ReadUInt32(label + 0x60);
			if (child != 0)
			{
				refreshChild(child, 1);
			}
		}
	}

	private static uint Pad(IQuestBoardStepHost host) => AttachedHandleSteps.PadStates + (uint)host.ActivePad() * 0x50;

	/// <summary>
	/// The shared save step: marks the board active, writes the save (handle +0x45C, buffer +0x460, size at
	/// <paramref name="sizeOffset"/>); a non-zero result clears the active mark. On success it sets
	/// <paramref name="state"/> and shows message 0xC on the sub-object's notice, opening the notice (text 0x31 at
	/// (444, 84)) into +0x494 first when there is none.
	/// </summary>
	private static void Save(byte[] instance, uint address, uint name, int sizeOffset, uint state, bool refresh, IQuestBoardStepHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.StoreGlobal(ActiveBoardGlobal, 1);
		if (host.WriteSave(Read(instance, 0x45C), name, Read(instance, 0x460), Read(instance, sizeOffset)) != 0)
		{
			host.StoreGlobal(ActiveBoardGlobal, 0);
			return;
		}
		Write(instance, StateOffset, state);
		ShowNotice(instance, address, host.GetMessageText(0xC), host);
		if (refresh)
		{
			host.StoreGlobal(RefreshGlobal, 1);
		}
	}

	private static void FreeBuffer(byte[] instance, IResourceHolderHost host)
	{
		uint buffer = Read(instance, 0x460);
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
			Write(instance, 0x460, 0);
		}
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>The calls the quest board's save and dismiss steps make.</summary>
public interface IQuestBoardStepHost
{
	/// <summary>0x00828928: writes a save; zero on success.</summary>
	int WriteSave(uint handle, uint name, uint buffer, uint size);

	/// <summary>0x007930DC: looks up a message text by id.</summary>
	uint GetMessageText(int id);

	/// <summary>0x0073EC50: looks up a text by id.</summary>
	uint GetText(int id);

	/// <summary>0x006DBCF0: opens the sub-object's notice with its text at a point.</summary>
	uint OpenNotice(uint subobject, uint text, float x, float y);

	/// <summary>0x006DB5D4: sets the sub-object's notice text.</summary>
	void SetNoticeText(uint subobject, uint text, int flags);

	/// <summary>0x00694C6C: returns the active controller index.</summary>
	int ActivePad();

	/// <summary>0x007C1160: returns whether the controller state at <paramref name="pad"/> holds <paramref name="mask"/>.</summary>
	bool IsPressed(uint pad, uint mask);

	/// <summary>0x0082E960: frees a buffer.</summary>
	void FreeBuffer(uint buffer);

	/// <summary>0x00760ACC: refreshes a label's child.</summary>
	void RefreshChild(uint child, int value);

	/// <summary>0x006DB7B8: returns whether the sub-object's notice is idle.</summary>
	bool IsNoticeIdle(uint subobject);

	/// <summary>0x00792FE8: looks up a message by group and id.</summary>
	uint GetMessage(int group, int id);

	/// <summary>0x007365F4: returns the dialog's selection.</summary>
	int GetSelection(uint dialog);

	/// <summary>0x007127B0: releases a handle.</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x0079AC9C: the dismiss call.</summary>
	void Dismiss();

	/// <summary>Writes a global dword.</summary>
	void StoreGlobal(uint address, uint value);
}

/// <summary>The calls the quest board's load steps make.</summary>
public interface IQuestBoardLoadHost
{
	/// <summary>0x0082E960: frees a buffer.</summary>
	void FreeBuffer(uint buffer);

	/// <summary>0x0082E940: allocates a buffer; zero on failure.</summary>
	uint Allocate(uint size);

	/// <summary>0x0082C34C: loads a save into <paramref name="buffer"/> as the 0x60-byte <paramref name="record"/> describes; the size read, or <see cref="QuestBoard.LoadFailed"/>.</summary>
	int LoadSave(uint buffer, ReadOnlySpan<byte> record);
}

/// <summary>The calls the quest board's save-space check makes beyond the step calls.</summary>
public interface IQuestBoardCheckHost : IQuestBoardStepHost, IRenderObjectHost
{
	/// <summary>0x0082C204: whether the save handle is supported (<see cref="SaveFileCheck.IsHandleSupported"/>).</summary>
	bool IsHandleSupported(uint handle);

	/// <summary>0x0082C22C: the free blocks on the save device (<see cref="SaveFileCheck.FreeBlocks"/>).</summary>
	int FreeBlocks(uint handle, int skip);

	/// <summary>0x008002F0: the free save slots (<see cref="SystemSave.FreeSlots"/>).</summary>
	int FreeSlots(int card);

	/// <summary>0x00735874: creates a panel from a text.</summary>
	uint CreatePanel(uint text);
}

/// <summary>The calls the quest board's per-frame step makes.</summary>
public interface IQuestBoardDispatchHost : IQuestBoardStepHost
{
	/// <summary>0x0082C204: whether the save handle is supported (<see cref="SaveFileCheck.IsHandleSupported"/>).</summary>
	bool IsHandleSupported(uint handle);

	/// <summary>0x0082C198: checks that the named save exists (<see cref="SaveFileCheck.Check"/>).</summary>
	int CheckFile(uint handle, string name);

	/// <summary>
	/// Runs the step for <paramref name="state"/>: 0 <see cref="QuestBoard.MeasureSaves"/>, 1 <see cref="QuestBoard.Restart"/>,
	/// 2 <see cref="QuestBoard.Resume"/>, 3 <see cref="QuestBoard.ShowOpeningNotice"/>, 4 <see cref="QuestBoard.ConfirmOrBack"/>,
	/// 5 <see cref="QuestBoard.CheckSpace"/>, 6 <see cref="QuestBoard.AnswerPrompt"/>, 8 <see cref="QuestBoard.LoadSlot"/>,
	/// 9 <see cref="QuestBoard.SaveSlot"/>, 0xA <see cref="QuestBoard.CloseToList"/>, 0xB <see cref="QuestBoard.LoadNamed"/>,
	/// 0xC <see cref="QuestBoard.SaveNamed"/>, 0xD <see cref="QuestBoard.CloseLabel"/>, 0xE <see cref="QuestBoard.LoadSystem"/>,
	/// 0xF <see cref="QuestBoard.SaveSystem"/>, 0x10 <see cref="QuestBoard.FinishDelete"/>, 0x11 <see cref="QuestBoard.ReturnToMenu"/>,
	/// 0x12 <see cref="QuestBoard.AcknowledgeNotice"/>, 0x13 <see cref="QuestBoard.PromptConfirmOrCancel"/>,
	/// 0x14 <see cref="QuestBoard.AwaitDismiss"/>, 0x15 <see cref="QuestRenderState.Finish"/> and
	/// 0x16 <see cref="ResourceHolders.ReleasePendingSubobject"/> (the jump table at <c>0x96B600</c>).
	/// </summary>
	void RunStep(uint state);
}
