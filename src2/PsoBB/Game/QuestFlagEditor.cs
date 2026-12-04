using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The quest flag debug editor whose vtable is <c>0xB3B068</c>: a grid of the 0x400 quest flags in rows of
/// <see cref="RowLength"/>, with the row at +0x3C (its first flag at +0x38), the last row at +0x40, the column at +0x44 and
/// the last row's length at +0x48, driven by the pad whose index is at +0x30.
/// </summary>
public static class QuestFlagEditor
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B3B068;

	/// <summary>The global that holds the default word at +4.</summary>
	public const uint DefaultWordGlobal = 0x009CEAC4;

	/// <summary>Flags in one row of the grid.</summary>
	public const int RowLength = 75;

	/// <summary>The offset of the pad index.</summary>
	public const int PadOffset = 0x30;

	/// <summary>The offset of the first flag of the current row.</summary>
	public const int RowStartOffset = 0x38;

	/// <summary>The offset of the current row.</summary>
	public const int RowOffset = 0x3C;

	/// <summary>The offset of the last row.</summary>
	public const int LastRowOffset = 0x40;

	/// <summary>The offset of the current column.</summary>
	public const int ColumnOffset = 0x44;

	/// <summary>The offset of the last row's length.</summary>
	public const int LastRowLengthOffset = 0x48;

	/// <summary>The offset of the hold counter of the column keys.</summary>
	public const int HoldOffset = 0x4C;

	/// <summary>Frames a column key is held before it repeats.</summary>
	public const int HoldDelay = 15;

	/// <summary>Columns one page key moves.</summary>
	public const int PageStep = 25;

	/// <summary>The mask global of the row-up key.</summary>
	public const uint RowUpMaskGlobal = 0x00A0F684;

	/// <summary>The mask global of the row-down key.</summary>
	public const uint RowDownMaskGlobal = 0x00A0F688;

	/// <summary>The mask global of the column-left key.</summary>
	public const uint LeftMaskGlobal = 0x00A0F664;

	/// <summary>The mask global of the column-right key.</summary>
	public const uint RightMaskGlobal = 0x00A0F668;

	/// <summary>The mask global of the page-left key.</summary>
	public const uint PageLeftMaskGlobal = 0x00A0F66C;

	/// <summary>The mask global of the page-right key.</summary>
	public const uint PageRightMaskGlobal = 0x00A0F670;

	/// <summary>
	/// The 0x006C1004 constructor: runs the base constructor 0x4F7330 with <paramref name="baseArg"/>, sets
	/// <see cref="Vtable"/> and +4 from <see cref="DefaultWordGlobal"/>, the last row 0xD and its length 0x31, and clears
	/// +0x38, +0x3C, +0x44 and +0x4C.
	/// </summary>
	[Original(0x006C1004)]
	public static void Construct(byte[] instance, uint baseArg, uint defaultWord, Action<byte[], uint> constructBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(constructBase);
		constructBase(instance, baseArg);
		Write(instance, 0, Vtable);
		Write(instance, 4, defaultWord);
		Write(instance, LastRowOffset, 0xD);
		Write(instance, RowStartOffset, 0);
		Write(instance, RowOffset, 0);
		Write(instance, ColumnOffset, 0);
		Write(instance, LastRowLengthOffset, 0x31);
		Write(instance, HoldOffset, 0);
	}

	/// <summary>The 0x006C0FB4 destructor: restores <see cref="Vtable"/> and runs the base destructor 0x4F7078.</summary>
	[Original(0x006C0FB4)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		Write(instance, 0, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The 0x006C0F90 deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	[Original(0x006C0F90)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free)
	{
		ArgumentNullException.ThrowIfNull(free);
		Destroy(instance, destroyBase);
		if ((flags & 1) != 0)
		{
			free(instance);
		}
	}

	/// <summary>
	/// 0x006C12A8: on the confirm mask (<see cref="AttachedHandleSteps.ConfirmMaskGlobal"/>) of the editor's pad, flips
	/// the flag at row * <see cref="RowLength"/> + column: cleared (0x6BB1A8) when it is set, set (0x6BB100) otherwise.
	/// </summary>
	[Original(0x006C12A8)]
	public static void Toggle(byte[] instance, INativeMemory memory, IQuestFlagEditorHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!host.IsPressed(Pad(instance), memory.ReadUInt32(AttachedHandleSteps.ConfirmMaskGlobal)))
		{
			return;
		}
		int flag = unchecked(ReadInt(instance, RowOffset) * RowLength + ReadInt(instance, ColumnOffset));
		if (host.GetFlag(flag) != 0)
		{
			host.ClearFlag(flag);
		}
		else
		{
			host.SetFlag(flag);
		}
	}

	/// <summary>
	/// The 0x006C1044 update (vtable slot 1): the pad pass 0x7C0424, the pad poll 0x7BECD4, <see cref="Navigate"/>,
	/// <see cref="Toggle"/> and <see cref="Draw"/>, then the pad pass 0x7C0368.
	/// </summary>
	[Original(0x006C1044)]
	public static void Update(byte[] instance, INativeMemory memory, IQuestFlagEditorHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.PreparePads();
		host.PollPads();
		Navigate(instance, memory, host);
		Toggle(instance, memory, host);
		Draw(instance, host);
		host.FinishPads();
	}

	/// <summary>
	/// 0x006C1070: moves the cursor on the editor's pad. The masks at <c>0xA0F684</c>/<c>0xA0F688</c> step the row
	/// (wrapping between 0 and the last row) and set the row's first flag; <c>0xA0F664</c>/<c>0xA0F668</c> step the column
	/// on a press and, while held past 15 frames (counter at +0x4C, cleared when either is released), every frame;
	/// <c>0xA0F66C</c>/<c>0xA0F670</c> move the column by 25. The column then wraps within the row: the last row's length
	/// when +0x48 is set and the cursor is on the last row, otherwise <see cref="RowLength"/>.
	/// </summary>
	[Original(0x006C1070)]
	public static void Navigate(byte[] instance, INativeMemory memory, IQuestFlagEditorHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint pad = Pad(instance);
		if (host.IsPressed(pad, memory.ReadUInt32(RowUpMaskGlobal)))
		{
			int row = ReadInt(instance, RowOffset) - 1;
			if (row < 0)
			{
				row = ReadInt(instance, LastRowOffset);
			}
			SetRow(instance, row);
		}
		if (host.IsPressed(pad, memory.ReadUInt32(RowDownMaskGlobal)))
		{
			int row = ReadInt(instance, RowOffset) + 1;
			if (row > ReadInt(instance, LastRowOffset))
			{
				row = 0;
			}
			SetRow(instance, row);
		}
		if (host.IsPressed(pad, memory.ReadUInt32(LeftMaskGlobal)))
		{
			AddColumn(instance, -1);
		}
		if (host.IsPressed(pad, memory.ReadUInt32(RightMaskGlobal)))
		{
			AddColumn(instance, 1);
		}
		if (host.IsHeld(pad, memory.ReadUInt32(LeftMaskGlobal)) && CountHold(instance) > HoldDelay)
		{
			AddColumn(instance, -1);
		}
		if (host.IsHeld(pad, memory.ReadUInt32(RightMaskGlobal)) && CountHold(instance) > HoldDelay)
		{
			AddColumn(instance, 1);
		}
		if (host.IsReleased(pad, memory.ReadUInt32(LeftMaskGlobal)) || host.IsReleased(pad, memory.ReadUInt32(RightMaskGlobal)))
		{
			WriteInt(instance, HoldOffset, 0);
		}
		if (host.IsPressed(pad, memory.ReadUInt32(PageLeftMaskGlobal)))
		{
			AddColumn(instance, -PageStep);
		}
		if (host.IsPressed(pad, memory.ReadUInt32(PageRightMaskGlobal)))
		{
			AddColumn(instance, PageStep);
		}
		int column = ReadInt(instance, ColumnOffset);
		int lastLength = ReadInt(instance, LastRowLengthOffset);
		int length = lastLength != 0 && ReadInt(instance, RowOffset) == ReadInt(instance, LastRowOffset) ? lastLength : RowLength;
		if (column < 0)
		{
			column = unchecked(column + length);
			WriteInt(instance, ColumnOffset, column);
		}
		if (column > length - 1)
		{
			WriteInt(instance, ColumnOffset, unchecked(column - length));
		}
	}

	/// <summary>
	/// 0x006C1304: reads every flag of the current row (<see cref="IQuestFlagEditorHost.GetFlag"/>, from the row's first
	/// flag at +0x38): <see cref="RowLength"/> of them, or on the last row with +0x48 set only that many, at most
	/// <see cref="RowLength"/>. The debug prints it passes them to, and the row and column, go to the no-op 0x61CDB0.
	/// </summary>
	[Original(0x006C1304)]
	public static void Draw(byte[] instance, IQuestFlagEditorHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		int lastLength = ReadInt(instance, LastRowLengthOffset);
		int count = lastLength != 0 && ReadInt(instance, RowOffset) == ReadInt(instance, LastRowOffset) ? Math.Clamp(lastLength, 0, RowLength) : RowLength;
		int flag = ReadInt(instance, RowStartOffset);
		for (int i = 0; i < count; i++)
		{
			_ = host.GetFlag(unchecked(flag + i));
		}
	}

	private static void SetRow(byte[] instance, int row)
	{
		WriteInt(instance, RowOffset, row);
		WriteInt(instance, RowStartOffset, unchecked(row * RowLength));
	}

	private static void AddColumn(byte[] instance, int delta) => WriteInt(instance, ColumnOffset, unchecked(ReadInt(instance, ColumnOffset) + delta));

	private static int CountHold(byte[] instance)
	{
		int count = unchecked(ReadInt(instance, HoldOffset) + 1);
		WriteInt(instance, HoldOffset, count);
		return count;
	}

	private static void WriteInt(byte[] instance, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(offset), value);

	private static uint Pad(byte[] instance) => unchecked(AttachedHandleSteps.PadStates + (uint)ReadInt(instance, PadOffset) * 0x50);

	private static int ReadInt(byte[] instance, int offset) => BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>The callees of the quest flag editor's steps.</summary>
public interface IQuestFlagEditorHost
{
	/// <summary>0x007C1160: whether the pad's mask went down this frame.</summary>
	bool IsPressed(uint pad, uint mask);

	/// <summary>0x007C1100: whether the pad's word at +0x48 holds the mask.</summary>
	bool IsHeld(uint pad, uint mask);

	/// <summary>0x007C11A0: whether the pad's word at +0xC holds the mask.</summary>
	bool IsReleased(uint pad, uint mask);

	/// <summary>0x007C0424: the pad pass before the poll.</summary>
	void PreparePads();

	/// <summary>0x007BECD4: polls the pads.</summary>
	void PollPads();

	/// <summary>0x007C0368: the pad pass after the update.</summary>
	void FinishPads();

	/// <summary>0x006BB254: the quest flag (<see cref="Quests.QuestFlags.Get"/>).</summary>
	int GetFlag(int index);

	/// <summary>0x006BB100: sets the quest flag (<see cref="Quests.QuestFlags.Set"/>).</summary>
	void SetFlag(int index);

	/// <summary>0x006BB1A8: clears the quest flag (<see cref="Quests.QuestFlags.Clear"/>).</summary>
	void ClearFlag(int index);
}
