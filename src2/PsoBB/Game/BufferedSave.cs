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
