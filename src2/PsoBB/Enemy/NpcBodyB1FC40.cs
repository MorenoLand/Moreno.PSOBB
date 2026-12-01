using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC body base class whose vtable is <c>0x00B1FC40</c> (derived from the <c>0x00606C28</c> object; a sibling of the
/// <c>0x00B1EAA0</c> base, with the motion table <c>0x0092F5A4</c>; its destructor <c>0x0060A530</c> is also run by
/// derived destructors), plus its unit's tuning constants and shared resource hooks (<c>0x0060A600..0x0060A634</c>).
/// </summary>
public static class NpcBodyB1FC40
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1FC40;

	/// <summary>The native motion table the constructor passes to <c>0x007AA624</c>.</summary>
	public const uint MotionTable = 0x0092F5A4;

	/// <summary>The global holding a pointer to the dword the constructor passes as the second argument of <c>0x007AA624</c>.</summary>
	public const uint MotionArgumentHolderGlobal = 0x00A8E4C4;

	/// <summary>The offset of the pointer to the record whose word at <see cref="RecordFlagsOffset"/> gets bit 7.</summary>
	public const int RecordPointerOffset = 0xF8;

	/// <summary>The offset, in that record, of the flags word.</summary>
	public const int RecordFlagsOffset = 0xA;

	/// <summary>Gets or sets the first tuning float at <c>0x00A8E7F4</c> (set to <c>1.0f</c> by <see cref="InitializeTuning"/>).</summary>
	[OriginalGlobal(0x00A8E7F4)]
	public static float TuningA { get; set; }

	/// <summary>Gets or sets the second tuning float at <c>0x00A8E7F8</c> (set to <c>8.0f</c> by <see cref="InitializeTuning"/>).</summary>
	[OriginalGlobal(0x00A8E7F8)]
	public static float TuningB { get; set; }

	/// <summary>Gets or sets the third tuning float at <c>0x00A8E7FC</c> (set to <c>1.5f</c> by <see cref="InitializeTuning"/>).</summary>
	[OriginalGlobal(0x00A8E7FC)]
	public static float TuningC { get; set; }

	/// <summary>Gets or sets this unit's copy of the shared enemy resource handle at <c>0x00A8E800</c>.</summary>
	[OriginalGlobal(0x00A8E800)]
	public static int BoundSharedResource { get; set; }

	/// <summary>
	/// The <c>0x0060A580</c> constructor: runs the base constructor <c>0x00606C28</c> with <paramref name="baseArg"/>, stores
	/// <see cref="Vtable"/>, calls <c>0x007AA624</c> on the object with <see cref="MotionTable"/>, the dword that
	/// <see cref="MotionArgumentHolderGlobal"/> points to and <c>0</c>, then sets bit 7 of the word at +0xA of the record
	/// that +0xF8 points to.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The constructor's argument.</param>
	/// <param name="memory">Native memory holding the holder global, its target and the +0xF8 record.</param>
	/// <param name="constructBase">The base constructor <c>0x00606C28</c>.</param>
	/// <param name="setMotion">The routine <c>0x007AA624</c> (object, table, value, flag).</param>
	[Original(0x0060A580)]
	public static void Construct(byte[] instance, uint baseArg, INativeMemory memory, Action<byte[], uint> constructBase,
		Action<byte[], uint, uint, int> setMotion)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(setMotion);
		constructBase(instance, baseArg);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		setMotion(instance, MotionTable, memory.ReadUInt32(memory.ReadUInt32(MotionArgumentHolderGlobal)), 0);
		uint record = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(RecordPointerOffset)) + RecordFlagsOffset);
		memory.WriteUInt16(record, (ushort)(memory.ReadUInt16(record) | 0x80));
	}

	/// <summary>
	/// The <c>0x0060A530</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00606190</c>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00606190</c>.</param>
	[Original(0x0060A530)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x0060A50C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00606190</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x0060A50C)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, o => Destroy(o, destroyBase), free);

	/// <summary>Releases this unit's resource handle (<c>0x0060A600</c>): clears <c>0x00A8E800</c> when it is non-zero.</summary>
	/// <returns>The previous value (the original's <c>eax</c>).</returns>
	[Original(0x0060A600)]
	public static int ReleaseSharedResource()
	{
		int previous = BoundSharedResource;
		if (previous != 0)
			BoundSharedResource = 0;
		return previous;
	}

	/// <summary>Stores the tuning constants <c>1.0f</c>, <c>8.0f</c> and <c>1.5f</c> at <c>0x00A8E7F4..0x00A8E7FC</c> (<c>0x0060A614</c>).</summary>
	[Original(0x0060A614)]
	public static void InitializeTuning()
	{
		TuningA = BitConverter.Int32BitsToSingle(0x3F800000);
		TuningB = BitConverter.Int32BitsToSingle(0x41000000);
		TuningC = BitConverter.Int32BitsToSingle(0x3FC00000);
	}

	/// <summary>
	/// Binds this unit's resource handle (<c>0x0060A634</c>): copies <see cref="MotionTestEntries.SharedEnemyResource"/>
	/// (<c>0x00A9428C</c>) into <c>0x00A8E800</c>.
	/// </summary>
	/// <returns>The copied value (the original's <c>eax</c>).</returns>
	[Original(0x0060A634)]
	public static int BindSharedResource()
	{
		int value = MotionTestEntries.SharedEnemyResource;
		BoundSharedResource = value;
		return value;
	}
}
