using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC body base class whose vtable is <c>0x00B1EAA0</c> (derived from the <c>0x00606C28</c> object, with the motion
/// table <c>0x0092F470</c>): its constructor <c>0x00609010</c> and destructor <c>0x00608FC0</c>, which the bodies built
/// on it (such as <see cref="EowNpcBody"/>, <see cref="EtwNpcBody"/> and <see cref="TrunkNpcBody"/>) run as their base.
/// </summary>
public static class NpcBodyB1EAA0
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1EAA0;

	/// <summary>The native motion table the constructor passes to <c>0x007AA624</c>.</summary>
	public const uint MotionTable = 0x0092F470;

	/// <summary>
	/// The <c>0x00609010</c> constructor: runs the base constructor <c>0x00606C28</c> with <paramref name="baseArg"/>, stores
	/// <see cref="Vtable"/>, calls <c>0x007AA624</c> on the object with <see cref="MotionTable"/>, the dword that
	/// <see cref="NpcBodyB1FC40.MotionArgumentHolderGlobal"/> (<c>0x00A8E4C4</c>) points to and <c>0</c>, then sets bit 7
	/// of the word at +0xA of the record that +0xF8 points to. The original returns the object.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The constructor's argument.</param>
	/// <param name="memory">Native memory holding the holder global, its target and the +0xF8 record.</param>
	/// <param name="constructBase">The base constructor <c>0x00606C28</c>.</param>
	/// <param name="setMotion">The routine <c>0x007AA624</c> (object, table, value, flag).</param>
	[Original(0x00609010)]
	public static void Construct(byte[] instance, uint baseArg, INativeMemory memory, Action<byte[], uint> constructBase,
		Action<byte[], uint, uint, int> setMotion)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(setMotion);
		constructBase(instance, baseArg);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		setMotion(instance, MotionTable, memory.ReadUInt32(memory.ReadUInt32(NpcBodyB1FC40.MotionArgumentHolderGlobal)), 0);
		uint record = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(NpcBodyB1FC40.RecordPointerOffset))
			+ NpcBodyB1FC40.RecordFlagsOffset);
		memory.WriteUInt16(record, (ushort)(memory.ReadUInt16(record) | 0x80));
	}

	/// <summary>
	/// The <c>0x00608FC0</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00606190</c>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00606190</c>.</param>
	[Original(0x00608FC0)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00608F9C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00606190</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x00608F9C)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, o => Destroy(o, destroyBase), free);
}
