using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the scroll archive routines (the scroll offset advance, the archive loader and the area sound play).</summary>
public interface IScrollArchiveHost
{
	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The motion record, whose frame count sits at +4.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00807AC0: the current area id (cdecl, no arguments).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments; the last two are zero here); the callee reads the position record.</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position record.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	void PlaySound(uint sound, uint position, uint first, uint second);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint OperatorNew(int size);

	/// <summary>0x005B7A84: constructs a model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive block.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The loader record.</param>
	void ConstructArchive(uint archive, uint mode, uint record);
}

/// <summary>
/// The scroll archive routines: the two texture scroll offsets of an object (+0xE8 and +0xEC) that advance by a tuning step and stay inside the frame count of two
/// motions of the archive at <see cref="ArchiveGlobal"/>, the loader of that archive, the tuning globals initializer and the area sound play.
/// </summary>
public static class ScrollArchiveObjects
{
	/// <summary>The archive the scroll offsets are measured against.</summary>
	public const uint ArchiveGlobal = 0x00A8F80C;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint ArchiveRecord = 0x009C7DF8;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The float added to the first offset (+0xE8) on every advance.</summary>
	public const uint FirstStepConstant = 0x00937CFC;

	/// <summary>The float added to the second offset (+0xEC) on every advance.</summary>
	public const uint SecondStepConstant = 0x00937CF8;

	/// <summary>The two floats added to the last frame (index 0) or, for a negative frame count minus one, 2^32 (index 1) so that the frame reads as unsigned.</summary>
	public const uint FrameCorrectionTable = 0x00937CF0;

	/// <summary>The offset of the first scroll offset.</summary>
	public const uint FirstOffset = 0xE8;

	/// <summary>The offset of the second scroll offset.</summary>
	public const uint SecondOffset = 0xEC;

	/// <summary>The first of the three tuning globals the initializer at <c>0x00659320</c> writes (1.0, 8.0 and 1.5).</summary>
	public const uint TuningGlobals = 0x00A8F814;

	/// <summary>The sound the area sound play uses outside the areas 0x22 and 0x23.</summary>
	public const uint DefaultAreaSound = 0x4CE;

	/// <summary>The sound the area sound play uses in area 0x22.</summary>
	public const uint FirstAreaSound = 0x53B;

	/// <summary>The sound the area sound play uses in area 0x23.</summary>
	public const uint SecondAreaSound = 0x517;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The frame count of a motion minus one as a float, plus the correction the table holds for a negative value.</summary>
	private static double LastFrame(INativeMemory memory, uint motion)
	{
		int last = unchecked((int)memory.ReadUInt32(motion + 4) - 1);
		return (double)last + Single(memory, unchecked(FrameCorrectionTable + ((uint)last >> 31) * 4));
	}

	/// <summary>
	/// The 0x006591C8 advance: adds the step constants to the two scroll offsets. The first is replaced by the last frame of the archive's entry 1 when that is
	/// not at least the sum, and the second is cleared when the last frame of entry 0 is not at least its sum (a NaN counts as not at least).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006591C8)]
	public static void AdvanceScrollOffsets(uint instance, INativeMemory memory, IScrollArchiveHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1);
		double sum = (double)Single(memory, FirstStepConstant) + Single(memory, instance + FirstOffset);
		double limit = LastFrame(memory, motion);
		WriteSingle(memory, instance + FirstOffset, limit >= sum ? (float)sum : (float)limit);
		motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		sum = (double)Single(memory, SecondStepConstant) + Single(memory, instance + SecondOffset);
		WriteSingle(memory, instance + SecondOffset, (float)sum);
		if (!(LastFrame(memory, motion) >= sum))
			memory.WriteUInt32(instance + SecondOffset, 0);
	}

	/// <summary>
	/// The 0x00659264 area sound play: plays sound 0x53B in area 0x22, 0x517 in area 0x23 and 0x4CE elsewhere at the position of the object (+0x38).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659264)]
	public static void PlayAreaSound(uint instance, IScrollArchiveHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint sound = DefaultAreaSound;
		uint area = host.GetAreaId();
		if (area == 0x22)
			sound = FirstAreaSound;
		else if (area == 0x23)
			sound = SecondAreaSound;
		host.PlaySound(sound, instance + 0x38, 0, 0);
	}

	/// <summary>
	/// The 0x0065929C archive loader: allocates and constructs the archive of <see cref="ArchiveRecord"/> (mode 5) and stores it, or zero when the allocation
	/// failed, in <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or zero.</returns>
	[Original(0x0065929C)]
	public static uint LoadArchive(INativeMemory memory, IScrollArchiveHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.OperatorNew(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, ArchiveRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>The 0x00659320 tuning globals initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00659320)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
	}
}
