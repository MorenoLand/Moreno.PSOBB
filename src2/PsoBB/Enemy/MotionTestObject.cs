using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Rendering;

namespace PsoBB.Enemy;

/// <summary>
/// The native callees of the debug "MOTION TEST" object (<see cref="MotionTestObject"/>) beyond those it shares with
/// <see cref="NpcBodyB22960"/>: its update and motion steps and the draw routine's extra rendering calls.
/// </summary>
public interface IMotionTestHost : INpcBodyB22960Host
{
	/// <summary>Runs the shared object update (<c>0x00607070</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void UpdateBase(byte[] instance);

	/// <summary>Advances the object's motion (<c>0x007AA094</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void AdvanceMotion(byte[] instance);

	/// <summary>Prepares the object's draw state (<c>0x00794548</c>, cdecl with the object as its argument).</summary>
	/// <param name="instance">The object.</param>
	void BeginDraw(byte[] instance);

	/// <summary>Restores the draw state (<c>0x00794750</c>).</summary>
	void EndDraw();

	/// <summary>Translates a matrix by three float components (<c>0x00830B74</c>, matrix in <c>ecx</c>, three stack arguments).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="x">The raw bits of the X component.</param>
	/// <param name="y">The raw bits of the Y component.</param>
	/// <param name="z">The raw bits of the Z component.</param>
	void TranslateMatrixComponents(uint matrix, uint x, uint y, uint z);

	/// <summary>Sets bit 0 of the model draw flags at <c>0x00AE6DC8</c> (<c>0x0082FA9C</c>).</summary>
	void SetModelDrawFlag();

	/// <summary>Clears bit 0 of the model draw flags at <c>0x00AE6DC8</c> (<c>0x0082FAAC</c>).</summary>
	void ClearModelDrawFlag();

	/// <summary>Applies the model render states (<c>0x007A9044</c>: two calls of <c>0x0082ACFC</c>).</summary>
	void ApplyModelRenderState();

	/// <summary>Draws a plain model (<c>0x0082E1E8</c>, cdecl with the model as its argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModelData(uint model);

	/// <summary>Draws a chunk model (<c>0x00831758</c>, model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawChunkModel(uint model);

	/// <summary>Draws the object's animated model with the second motion draw routine (<c>0x007AA714</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DrawMotionModelVariant(byte[] instance);
}

/// <summary>
/// The debug "MOTION TEST" object (vtable <c>0x00B1E680</c>, derived from the <c>0x00606C28</c> object) that shows one
/// entry of <see cref="MotionTestEntries"/> at a time: its constructor, destructors, draw routine (vtable slot 2), update
/// (vtable slot <c>0x17C</c>) and the routines that select and draw the current entry.
/// </summary>
public static class MotionTestObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1E680;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E760</c>).</summary>
	public const uint TypeWordGlobal = 0x009C40B8;

	/// <summary>The body shape record passed to <c>0x00771160</c>.</summary>
	public const uint BodyShapeRecord = 0x009C3E8C;

	/// <summary>The value the constructor stores at <see cref="NpcBodyB22960.ParameterRecordOffset"/>.</summary>
	public const uint ParameterRecord = 0x009C3EB0;

	/// <summary>The collider table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C40BC;

	/// <summary>The offset of the signed word holding the index of the requested entry.</summary>
	public const int RequestedIndexOffset = 0x5C;

	/// <summary>The offset of the current frame number clamped into the motion selector.</summary>
	public const int FrameOffset = 0x64;

	/// <summary>The offset of the pointer to the record whose dword at <see cref="RecordValueOffset"/> receives the entry's value.</summary>
	public const int RecordPointerOffset = 0xA4;

	/// <summary>The offset, in that record, of the dword the entry's value is written to.</summary>
	public const int RecordValueOffset = 0xC;

	/// <summary>
	/// The <c>0x00607EA4</c> constructor: runs the base constructor <c>0x00606C28</c>, stores <see cref="Vtable"/> and the
	/// type word, applies the spawn record, copies the position to the home, previous and current positions, runs vtable
	/// slot <c>0x164</c> with <c>(0, 1)</c>, stores <see cref="ParameterRecord"/> at +0x358, applies the body shape,
	/// initializes the colliders (<see cref="ColliderTable"/>, 1), registers the field entity, updates the body center and
	/// copies it to +0x74, then selects the entry whose index is the word at +0x5C (<see cref="SetCurrentEntry"/>).
	/// The original returns the object.
	/// </summary>
	/// <param name="instance">The object bytes (at least 0x3C4 bytes).</param>
	/// <param name="baseArg">The first argument (passed to the base constructor).</param>
	/// <param name="spawn">The second argument, the spawn record.</param>
	/// <param name="memory">Native memory holding the type word global and the +0xA4 record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607EA4)]
	public static void Construct(byte[] instance, uint baseArg, uint spawn, INativeMemory memory, IMotionTestHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArg);
		Write(instance, 0, Vtable);
		Write(instance, 4, memory.ReadUInt32(TypeWordGlobal));
		host.ApplySpawn(instance, spawn);
		instance.AsSpan(NpcBodyB22960.PositionOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.HomePositionOffset));
		instance.AsSpan(NpcBodyB22960.HomePositionOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.PreviousPositionOffset));
		instance.AsSpan(NpcBodyB22960.PreviousPositionOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.CurrentPositionOffset));
		host.UpdateLevel(instance, 0, 1);
		Write(instance, NpcBodyB22960.ParameterRecordOffset, ParameterRecord);
		host.ApplyBodyShape(instance, BodyShapeRecord);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterFieldEntity(instance);
		host.UpdateBodyCenter(instance);
		instance.AsSpan(NpcBodyB22960.CenterOffset, 12).CopyTo(instance.AsSpan(NpcBodyB22960.CenterCopyOffset));
		int index = MotionTestEntries.FindEntry(BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(RequestedIndexOffset)));
		SetCurrentEntry(instance, index, memory, host);
	}

	/// <summary>The <c>0x00607D58</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00606190</c>.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607D58)]
	public static void Destroy(byte[] instance, IMotionTestHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, Vtable);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00607D34</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00607D34)]
	public static void DeletingDestroy(byte[] instance, int flags, IMotionTestHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// Selects the current entry (<c>0x00608BFC</c>): stores the entry's address (or 0) at +0x3C0. For an entry, copies its
	/// model (+8) to +0x34, its textures (+0xC) to +0x24 and its motion selector word (+0x1C) to +0xB8, sets up the motion
	/// (<c>0x007AA624</c> with the entry's motion table at +0x18, motion bank at +0x14 and the sign-extended selector) when
	/// its kind is 1 or 3, and writes its value (+0x10) to the dword at +0xC of the record +0xA4 points to. Without an
	/// entry those four fields are cleared instead.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="index">The entry index, or <c>-1</c> for none (the original takes the entry's address).</param>
	/// <param name="memory">Native memory holding the +0xA4 record.</param>
	/// <param name="host">The motion callee.</param>
	[Original(0x00608BFC)]
	public static void SetCurrentEntry(byte[] instance, int index, INativeMemory memory, IMotionTestHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, MotionTestEntries.EntryPointerOffset, unchecked((uint)MotionTestEntries.EntryAddress(index)));
		if (index < 0)
		{
			uint emptyRecord = Read(instance, RecordPointerOffset);
			Write(instance, NpcBodyB22960.ModelOffset, 0);
			Write(instance, NpcBodyB22960.TexturesOffset, 0);
			BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(NpcBodyB22960.MotionFlagOffset), 0);
			memory.WriteUInt32(unchecked(emptyRecord + RecordValueOffset), 0);
			return;
		}
		ReadOnlySpan<byte> entry = MotionTestEntries.Entries.AsSpan(index * MotionTestEntries.EntrySize, MotionTestEntries.EntrySize);
		Write(instance, NpcBodyB22960.ModelOffset, BinaryPrimitives.ReadUInt32LittleEndian(entry[MotionTestEntries.EntryModelOffset..]));
		Write(instance, NpcBodyB22960.TexturesOffset, BinaryPrimitives.ReadUInt32LittleEndian(entry[MotionTestEntries.EntryTexturesOffset..]));
		short selector = BinaryPrimitives.ReadInt16LittleEndian(entry[MotionTestEntries.EntryMotionOffset..]);
		BinaryPrimitives.WriteInt16LittleEndian(instance.AsSpan(NpcBodyB22960.MotionFlagOffset), selector);
		ushort kind = BinaryPrimitives.ReadUInt16LittleEndian(entry[MotionTestEntries.EntryKindOffset..]);
		if (kind == 1 || kind == 3)
		{
			host.SetMotion(instance, BinaryPrimitives.ReadUInt32LittleEndian(entry[MotionTestEntries.EntryMotionTableOffset..]),
				BinaryPrimitives.ReadUInt32LittleEndian(entry[MotionTestEntries.EntryMotionBankOffset..]), selector);
		}
		ReadOnlySpan<byte> current = EntryAt(Read(instance, MotionTestEntries.EntryPointerOffset));
		uint record = Read(instance, RecordPointerOffset);
		memory.WriteUInt32(unchecked(record + RecordValueOffset), BinaryPrimitives.ReadUInt32LittleEndian(current[MotionTestEntries.EntryRecordValueOffset..]));
	}

	/// <summary>
	/// The <c>0x00608024</c> draw routine (vtable slot 2): with a current entry, when vtable slot <c>0x24</c>
	/// (<c>0x007BA468</c>), given the dwords at +0x3A0 and +0x3A4, returns non-zero and the draw mode at +0x398 is 1:
	/// prepares the draw (<c>0x00794548</c>), sets bit 0 of <see cref="NinjaMaterialState.LightingModeFlags"/> unless the
	/// entry is the terminator, binds the textures, pushes the matrix stack, translates by the position at +0x38 and then
	/// by <c>(0, entry height, 0)</c>, rotates by the angle at +0x60, draws the entry's model
	/// (<see cref="DrawEntryModel"/>), pops the matrix stack, clears the lighting bit again (same condition), restores the
	/// draw state (<c>0x00794750</c>) and runs the post-draw step with <c>(0, 0)</c>.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00608024)]
	public static void Draw(byte[] instance, IMotionTestHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (Read(instance, MotionTestEntries.EntryPointerOffset) == 0
			|| host.CheckDraw(instance, Read(instance, NpcBodyB22960.DrawCheckFirstOffset), Read(instance, NpcBodyB22960.DrawCheckSecondOffset)) == 0
			|| Read(instance, NpcBodyB22960.DrawModeOffset) != 1)
		{
			return;
		}
		host.BeginDraw(instance);
		if (MotionTestEntries.IsNotTerminator(CurrentEntry(instance)) != 0)
		{
			NinjaMaterialState.LightingModeFlags |= 1;
		}
		host.BindTextures(Read(instance, NpcBodyB22960.TexturesOffset));
		host.PushMatrix(0);
		host.TranslateMatrix(0, instance, NpcBodyB22960.PositionOffset);
		host.TranslateMatrixComponents(0, 0, BinaryPrimitives.ReadUInt32LittleEndian(CurrentEntry(instance)[MotionTestEntries.EntryHeightOffset..]), 0);
		host.RotateMatrixY(0, Read(instance, NpcBodyB22960.RotationYOffset));
		DrawEntryModel(instance, host);
		host.PopMatrix();
		if (MotionTestEntries.IsNotTerminator(CurrentEntry(instance)) != 0)
		{
			NinjaMaterialState.LightingModeFlags &= ~1u;
		}
		host.EndDraw();
		host.PostDraw(instance, 0, 0);
	}

	/// <summary>
	/// Draws the current entry's model by its kind (<c>0x006080E4</c>): kind 0 draws the plain model at +0x34
	/// (<c>0x0082E1E8</c>) and kind 2 the chunk model (<c>0x00831758</c>), each between the model draw flag set/clear and
	/// followed by the render states (<c>0x007A9044</c>); kind 1 runs the motion model draw <c>0x007AA668</c> and kind 3
	/// <c>0x007AA714</c>; any other kind draws nothing.
	/// </summary>
	/// <param name="instance">The object bytes (its +0x3C0 entry must be set).</param>
	/// <param name="host">The callees.</param>
	[Original(0x006080E4)]
	public static void DrawEntryModel(byte[] instance, IMotionTestHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		switch (BinaryPrimitives.ReadUInt16LittleEndian(CurrentEntry(instance)[MotionTestEntries.EntryKindOffset..]))
		{
			case 0:
				host.SetModelDrawFlag();
				host.DrawModelData(Read(instance, NpcBodyB22960.ModelOffset));
				host.ApplyModelRenderState();
				host.ClearModelDrawFlag();
				break;
			case 1:
				host.DrawModel(instance);
				break;
			case 2:
				host.SetModelDrawFlag();
				host.DrawChunkModel(Read(instance, NpcBodyB22960.ModelOffset));
				host.ApplyModelRenderState();
				host.ClearModelDrawFlag();
				break;
			case 3:
				host.DrawMotionModelVariant(instance);
				break;
			default:
				break;
		}
	}

	/// <summary>
	/// The <c>0x00608164</c> update (vtable slot <c>0x17C</c>): runs the shared update <c>0x00607070</c>, re-selects the
	/// entry (<see cref="SetCurrentEntry"/>) when the one indexed by the word at +0x5C differs from the current one, then,
	/// for a current entry of kind 1 or 3, writes the frame number at +0x64 to the motion selector at +0xB8 when it is
	/// non-negative and below the entry's frame limit (signed word at +0x20), otherwise <c>0</c>, and advances the motion
	/// (<c>0x007AA094</c>). The two debug prints (<c>0x0061CDB0</c>) are empty and are left out.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="memory">Native memory holding the +0xA4 record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00608164)]
	public static void Update(byte[] instance, INativeMemory memory, IMotionTestHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.UpdateBase(instance);
		int index = MotionTestEntries.FindEntry(BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(RequestedIndexOffset)));
		if (unchecked((uint)MotionTestEntries.EntryAddress(index)) != Read(instance, MotionTestEntries.EntryPointerOffset))
		{
			SetCurrentEntry(instance, index, memory, host);
		}
		if (Read(instance, MotionTestEntries.EntryPointerOffset) == 0)
		{
			return;
		}
		ReadOnlySpan<byte> entry = CurrentEntry(instance);
		ushort kind = BinaryPrimitives.ReadUInt16LittleEndian(entry[MotionTestEntries.EntryKindOffset..]);
		if (kind != 1 && kind != 3)
		{
			return;
		}
		int frame = BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(FrameOffset));
		int limit = BinaryPrimitives.ReadInt16LittleEndian(entry[MotionTestEntries.EntryFrameLimitOffset..]);
		ushort selector = limit > frame && frame >= 0 ? unchecked((ushort)frame) : (ushort)0;
		BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(NpcBodyB22960.MotionFlagOffset), selector);
		host.AdvanceMotion(instance);
	}

	private static ReadOnlySpan<byte> CurrentEntry(byte[] instance) => EntryAt(Read(instance, MotionTestEntries.EntryPointerOffset));

	private static ReadOnlySpan<byte> EntryAt(uint address)
	{
		long offset = (long)address - MotionTestEntries.EntryTableAddress;
		if (offset < 0 || offset % MotionTestEntries.EntrySize != 0 || offset >= MotionTestEntries.EntryCount * MotionTestEntries.EntrySize)
		{
			throw new ArgumentOutOfRangeException(nameof(address), $"0x{address:X8} is not an entry of the motion-test table.");
		}
		return MotionTestEntries.Entries.AsSpan((int)offset, MotionTestEntries.EntrySize);
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}
