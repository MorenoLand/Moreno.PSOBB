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
		Write(instance, 0x4C, 0);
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

	private static uint Pad(byte[] instance) => unchecked(AttachedHandleSteps.PadStates + (uint)ReadInt(instance, PadOffset) * 0x50);

	private static int ReadInt(byte[] instance, int offset) => BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>The callees of the quest flag editor's steps.</summary>
public interface IQuestFlagEditorHost
{
	/// <summary>0x007C1160: whether the pad holds the mask.</summary>
	bool IsPressed(uint pad, uint mask);

	/// <summary>0x006BB254: the quest flag (<see cref="Quests.QuestFlags.Get"/>).</summary>
	int GetFlag(int index);

	/// <summary>0x006BB100: sets the quest flag (<see cref="Quests.QuestFlags.Set"/>).</summary>
	void SetFlag(int index);

	/// <summary>0x006BB1A8: clears the quest flag (<see cref="Quests.QuestFlags.Clear"/>).</summary>
	void ClearFlag(int index);
}
