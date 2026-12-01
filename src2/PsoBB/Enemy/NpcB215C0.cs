using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC object whose vtable is <c>0x00B215C0</c> (derived directly from the <c>0x00606C28</c> object, not from the
/// <see cref="NpcBase"/> class): it takes its model, textures and motion bank from entry 0 of the shared character
/// archive at <c>0x00A72F48</c> and sets up colliders from <c>0x009C4344</c>.
/// </summary>
public static class NpcB215C0
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B215C0;

	/// <summary>The native motion table the constructor passes to <c>0x007AA624</c>.</summary>
	public const uint MotionTable = 0x009C42A0;

	/// <summary>The parameter record the constructor passes to <c>0x00771160</c>.</summary>
	public const uint ParameterRecord = 0x009C3E8C;

	/// <summary>The record address the constructor stores at <see cref="ShapeRecordOffset"/>.</summary>
	public const uint ShapeRecord = 0x009C3EB0;

	/// <summary>The collider template table the constructor passes to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C4344;

	/// <summary>The number of collider templates passed with <see cref="ColliderTable"/>.</summary>
	public const int ColliderCount = 1;

	/// <summary>The offset, in the archive, of the pointer to its entry array.</summary>
	public const int ArchiveEntriesOffset = 0x42C;

	/// <summary>The offset, in the archive, of its motion bank.</summary>
	public const int ArchiveMotionBankOffset = 0x430;

	/// <summary>The offset, in an archive entry, of its model.</summary>
	public const int EntryModelOffset = 0x8;

	/// <summary>The offset, in an archive entry, of its texture list.</summary>
	public const int EntryTexturesOffset = 0xC;

	/// <summary>The offset of the motion selector word passed as the flag of <c>0x007AA624</c>.</summary>
	public const int MotionSelectorOffset = 0xB8;

	/// <summary>The offset of the field that receives <see cref="ShapeRecord"/>.</summary>
	public const int ShapeRecordOffset = 0x358;

	/// <summary>The offset of the position snapshot the constructor copies into <see cref="PositionCopyOffset"/>.</summary>
	public const int PositionSnapshotOffset = 0x300;

	/// <summary>The offset of the 12-byte copy of the position snapshot.</summary>
	public const int PositionCopyOffset = 0x74;

	/// <summary>Gets or sets the shared character archive at <c>0x00A72F48</c>.</summary>
	[OriginalGlobal(0x00A72F48)]
	public static uint CharacterArchive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4340</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4340)]
	public static uint TypeName { get; set; } = 0x00A8E88C;

	/// <summary>
	/// The <c>0x0060C5E4</c> constructor: runs the base constructor (0x606C28), stores <see cref="Vtable"/> and
	/// <see cref="TypeName"/>, applies the spawn record (0x786848, through slot 0x14C), copies the position into the home,
	/// previous and current positions, calls slot 0x164 with (0, 1), sets the model (+0x34) and textures (+0x24) from entry 0
	/// of <see cref="CharacterArchive"/>, calls 0x7AA624 with <see cref="MotionTable"/>, the archive's motion bank and the
	/// sign-extended motion selector word, stores <see cref="ShapeRecord"/> at +0x358, then runs 0x771160
	/// (<see cref="ParameterRecord"/>), 0x7B9A88 (<see cref="ColliderTable"/>, 1), 0x7B4F54 and 0x78730C, and finally copies
	/// the 12 bytes at +0x300 to +0x74. The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory holding the archive and its entry array.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C5E4)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, INpcB215C0Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArgument);
		StandardNpc.Write(instance, 0, Vtable);
		StandardNpc.Write(instance, 4, TypeName);
		host.ApplySpawnRecord(instance, spawnRecord);
		instance.AsSpan(StandardNpc.PositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.HomePositionOffset));
		instance.AsSpan(StandardNpc.HomePositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.PreviousPositionOffset));
		instance.AsSpan(StandardNpc.PreviousPositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.CurrentPositionOffset));
		host.UpdateLevel(instance, 0, 1);
		uint archive = CharacterArchive;
		uint entries = memory.ReadUInt32(unchecked(archive + ArchiveEntriesOffset));
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(unchecked(entries + EntryModelOffset)));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, memory.ReadUInt32(unchecked(entries + EntryTexturesOffset)));
		short selector = BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(MotionSelectorOffset));
		host.SetMotion(instance, MotionTable, memory.ReadUInt32(unchecked(archive + ArchiveMotionBankOffset)), selector);
		StandardNpc.Write(instance, ShapeRecordOffset, ShapeRecord);
		host.ApplyParameterRecord(instance, ParameterRecord);
		host.InitializeColliders(instance, ColliderTable, ColliderCount);
		host.RegisterEntity(instance);
		host.StorePosition(instance);
		instance.AsSpan(PositionSnapshotOffset, 12).CopyTo(instance.AsSpan(PositionCopyOffset));
	}

	/// <summary>The <c>0x0060C4C8</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00606190</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C4C8)]
	public static void Destroy(byte[] instance, INpcB215C0Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		StandardNpc.Write(instance, 0, Vtable);
		host.DestroyBase(instance);
	}

	/// <summary>The <c>0x0060C4A4</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C4A4)]
	public static void DeletingDestroy(byte[] instance, uint flags, INpcB215C0Host host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}

/// <summary>The callees of <see cref="NpcB215C0"/>.</summary>
public interface INpcB215C0Host
{
	/// <summary>0x00606C28: the base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>0x00786848 (vtable slot 0x14C): applies the spawn record to the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	void ApplySpawnRecord(byte[] instance, uint spawnRecord);

	/// <summary>Vtable slot 0x164 (0x00606A34 for this class): clamps the level to the bounds and refreshes the rectangle values.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="low">The lower bound.</param>
	/// <param name="high">The upper bound.</param>
	void UpdateLevel(byte[] instance, int low, int high);

	/// <summary>0x007AA624: sets up the object's motion (thiscall, table, value, flag).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The motion table.</param>
	/// <param name="value">The motion bank.</param>
	/// <param name="flag">The sign-extended motion selector.</param>
	void SetMotion(byte[] instance, uint table, uint value, int flag);

	/// <summary>0x00771160: applies a parameter record (stored at +0x2B4) to the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record address.</param>
	void ApplyParameterRecord(byte[] instance, uint record);

	/// <summary>0x007B9A88: allocates and places the object's colliders from a template table.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table address.</param>
	/// <param name="count">The template count.</param>
	void InitializeColliders(byte[] instance, uint table, int count);

	/// <summary>0x007B4F54: registers the object as a field entity.</summary>
	/// <param name="instance">The object.</param>
	void RegisterEntity(byte[] instance);

	/// <summary>0x0078730C: stores the position snapshot at +0x300.</summary>
	/// <param name="instance">The object.</param>
	void StorePosition(byte[] instance);

	/// <summary>0x00606190: the base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees the object's memory.</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);
}
