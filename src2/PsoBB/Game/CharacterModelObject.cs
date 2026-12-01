using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// The character model object whose vtable is <c>0x00B1D800</c> (derived from the <c>0x00606C28</c> object). It keeps a
/// 128-entry appearance cache at <see cref="CacheOffset"/> (each entry holds three texture sets keyed by five part ids and a
/// kind byte), blends part and node transforms between three source sets, and owns a handful of released buffers.
/// The object, its cache and its part records are addressed through <see cref="INativeMemory"/>.
/// </summary>
public static partial class CharacterModelObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1D800;

	/// <summary>Offset of the type word the constructor copies from <see cref="TypeName"/>.</summary>
	public const uint TypeNameOffset = 0x4;

	/// <summary>Offset of the dword the destructor clears together with the three runtime fields.</summary>
	public const uint StatusOffset = 0x34;

	/// <summary>Offset of the 12-byte position the constructor fans out after setup.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>Offset of the first position copy (from <see cref="InitialPositionOffset"/>).</summary>
	public const uint PositionCopyOffset = 0x44;

	/// <summary>Offset of the buffer pointer released first by the destructor.</summary>
	public const uint WorkBufferOffset = 0xE0;

	/// <summary>Offset of the second position copy (from <see cref="SpawnPositionOffset"/>).</summary>
	public const uint InitialPositionOffset = 0x298;

	/// <summary>Offset of the 12-byte copy of <see cref="PositionOffset"/>.</summary>
	public const uint SpawnPositionOffset = 0x2A4;

	/// <summary>Offset of the variant number (bits 8..15 of the spawn word, signed, remainder by 64).</summary>
	public const uint VariantOffset = 0x3C0;

	/// <summary>Offset of the variant flag (bit 4 of the spawn word).</summary>
	public const uint VariantFlagOffset = 0x3C4;

	/// <summary>Offset of the 32-bit state; 0 and 1 skip the resource release in the destructor, 2 also refreshes the scene.</summary>
	public const uint StateOffset = 0x3C8;

	/// <summary>Offset of the pointer to the 0x70-byte appearance record.</summary>
	public const uint AppearanceRecordOffset = 0x3CC;

	/// <summary>Offset of the owned child object deleted by the destructor.</summary>
	public const uint ChildObjectOffset = 0x3D0;

	/// <summary>Offset of the first of the three runtime dwords (+0x3D4, +0x3D8, +0x3DC) the destructor clears.</summary>
	public const uint RuntimeFieldsOffset = 0x3D4;

	/// <summary>Offset of the pointer to the appearance cache.</summary>
	public const uint CacheOffset = 0x3E0;

	/// <summary>Offset of the pointer to the cache entry in use (skipped by the eviction).</summary>
	public const uint CurrentEntryOffset = 0x3E4;

	/// <summary>Offset of the motion object released by <see cref="ReleaseMotion"/>.</summary>
	public const uint MotionOffset = 0x3E8;

	/// <summary>Offset of the value passed to the blend index query.</summary>
	public const uint BlendSourceOffset = 0x3F8;

	/// <summary>Offset of the three single-precision blend weights.</summary>
	public const uint BlendWeightsOffset = 0x3FC;

	/// <summary>Offset of the four blend cursors (target, source A, source B, source C).</summary>
	public const uint BlendCursorsOffset = 0x408;

	/// <summary>Offset of the three part buffers released by <see cref="ReleaseBuffers"/>.</summary>
	public const uint PartBuffersOffset = 0x418;

	/// <summary>Offset of the pointer to the five part target records.</summary>
	public const uint PartTargetsOffset = 0x42C;

	/// <summary>Offset of the pointer to the part source sets (five 8-byte records each).</summary>
	public const uint PartSourcesOffset = 0x430;

	/// <summary>Offset of the pointer to the 64 node target records.</summary>
	public const uint NodeTargetsOffset = 0x434;

	/// <summary>Offset of the pointer to the node source sets (65 8-byte records each).</summary>
	public const uint NodeSourcesOffset = 0x438;

	/// <summary>Offset of the slot handle (-1 when none).</summary>
	public const uint SlotOffset = 0x43C;

	/// <summary>Offset, in the spawn record, of the 16-bit spawn word.</summary>
	public const uint RecordSpawnWordOffset = 0x3C;

	/// <summary>Number of entries in the appearance cache.</summary>
	public const int CacheEntryCount = 128;

	/// <summary>Size of one appearance cache entry.</summary>
	public const uint CacheEntrySize = 0x46C;

	/// <summary>Size of the appearance cache.</summary>
	public const uint CacheSize = 0x23600;

	/// <summary>Offset, in a cache entry, of the five 16-bit part ids.</summary>
	public const uint EntryIdsOffset = 0x4;

	/// <summary>Offset, in a cache entry, of the kind byte.</summary>
	public const uint EntryKindOffset = 0xE;

	/// <summary>Size of the appearance record copy.</summary>
	public const int AppearanceRecordSize = 0x70;

	/// <summary>Offset, in the appearance record, of the five 16-bit part ids.</summary>
	public const int RecordIdsOffset = 0x38;

	/// <summary>Offset, in the appearance record, of the kind byte.</summary>
	public const int RecordKindOffset = 0x30;

	/// <summary>Number of entries in <see cref="OwnerTable"/>.</summary>
	public const int OwnerTableLength = 64;

	/// <summary>Gets or sets the type-table word at <c>0x009C3E50</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C3E50)]
	public static uint TypeName { get; set; } = 0x00A8E47C;

	/// <summary>Gets the 64 owner slots at <c>0x00A8E340</c>; the destructor clears every slot that names the object.</summary>
	[OriginalGlobal(0x00A8E340)]
	public static uint[] OwnerTable { get; } = new uint[OwnerTableLength];

	/// <summary>Gets or sets the shared buffer at <c>0x00A8E470</c> freed by <see cref="ReleaseSharedResources"/>.</summary>
	[OriginalGlobal(0x00A8E470)]
	public static uint SharedBuffer { get; set; }

	/// <summary>Gets or sets the shared object at <c>0x00A8E474</c> deleted by <see cref="ReleaseSharedResources"/>.</summary>
	[OriginalGlobal(0x00A8E474)]
	public static uint SharedObject { get; set; }

	/// <summary>
	/// The <c>0x00602AE0</c> constructor: runs the base constructor (0x606C28) with <paramref name="argument"/>, stores
	/// <see cref="Vtable"/>, derives the variant number (signed bits 8..15 of the spawn word, remainder by 64) and the variant
	/// flag (bit 4), applies the spawn record through vtable slot 0x14C while the spawn word is temporarily reduced to its bit 0,
	/// restores the word, runs the finishing step (0x606BC8), copies the position into +0x2A4, then +0x298, then +0x44, sets
	/// the state to 1 and raises <see cref="SystemSave.LoadActive"/>.
	/// </summary>
	/// <param name="memory">Memory holding the object and the spawn record.</param>
	/// <param name="self">The object address.</param>
	/// <param name="argument">The first stack argument, passed to the base constructor.</param>
	/// <param name="record">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object address.</returns>
	[Original(0x00602AE0)]
	public static uint Construct(INativeMemory memory, uint self, uint argument, uint record, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(self, argument);
		memory.WriteUInt32(self, Vtable);
		ushort word = memory.ReadUInt16(record + RecordSpawnWordOffset);
		int variant = (sbyte)(word >> 8) % 64;
		memory.WriteUInt32(self + VariantOffset, (uint)variant);
		memory.WriteUInt32(self + VariantFlagOffset, (uint)(((short)word >> 4) & 1));
		short original = (short)memory.ReadUInt16(record + RecordSpawnWordOffset);
		memory.WriteUInt16(record + RecordSpawnWordOffset, (ushort)(original & 1));
		memory.WriteUInt32(self + TypeNameOffset, TypeName);
		host.ApplySpawnRecord(self, record);
		memory.WriteUInt16(record + RecordSpawnWordOffset, (ushort)original);
		host.FinishSetup(self);
		Copy12(memory, self + PositionOffset, self + SpawnPositionOffset);
		Copy12(memory, self + SpawnPositionOffset, self + InitialPositionOffset);
		Copy12(memory, self + InitialPositionOffset, self + PositionCopyOffset);
		memory.WriteUInt32(self + StateOffset, 1);
		SystemSave.LoadActive = 1;
		return self;
	}

	/// <summary>
	/// The <c>0x00602698</c> deleting destructor: stores <see cref="Vtable"/>; unless the state is 0 or 1 it clears every
	/// <see cref="OwnerTable"/> slot that names the object, releases the slot handle (0x5D79CC) when it is not -1, the motion
	/// (<see cref="ReleaseMotion"/>), frees the buffers at +0xE0, +0x438, +0x434, +0x430 and +0x42C, releases the texture sets
	/// of every used cache entry (0x829DE0), clears the current entry, frees the cache, deletes the child object (0x4066A8 with
	/// flag 1), releases the part buffers (<see cref="ReleaseBuffers"/>), clears +0x34 and the runtime fields and, in state 2,
	/// refreshes the scene (0x5B90BC). It then clears <see cref="SystemSave.LoadActive"/> and the appearance record pointer,
	/// runs the base destructor (0x606190) and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="memory">Memory holding the object and its cache.</param>
	/// <param name="self">The object address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602698)]
	public static void Destroy(INativeMemory memory, uint self, uint flags, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(self, Vtable);
		uint state = memory.ReadUInt32(self + StateOffset);
		if (state != 1 && state != 0)
		{
			for (int index = 0; index < OwnerTableLength; index++)
			{
				if (OwnerTable[index] == self)
					OwnerTable[index] = 0;
			}

			uint slot = memory.ReadUInt32(self + SlotOffset);
			if (slot != 0xFFFFFFFF)
				host.ReleaseSlot(slot);
			ReleaseMotion(memory, self, host);
			FreeField(memory, self + WorkBufferOffset, host);
			FreeField(memory, self + NodeSourcesOffset, host);
			FreeField(memory, self + NodeTargetsOffset, host);
			FreeField(memory, self + PartSourcesOffset, host);
			FreeField(memory, self + PartTargetsOffset, host);
			uint cache = memory.ReadUInt32(self + CacheOffset);
			uint end = cache + CacheSize;
			if (cache < end)
			{
				for (uint entry = cache; entry < end; entry += CacheEntrySize)
				{
					if (memory.ReadUInt32(entry) != 0)
						ReleaseTextureSets(memory, entry, host);
				}

				cache = memory.ReadUInt32(self + CacheOffset);
			}

			memory.WriteUInt32(self + CurrentEntryOffset, 0);
			if (cache != 0)
			{
				host.Free(cache);
				memory.WriteUInt32(self + CacheOffset, 0);
			}

			uint child = memory.ReadUInt32(self + ChildObjectOffset);
			if (child != 0)
			{
				host.DestroyObject(child, 1);
				memory.WriteUInt32(self + ChildObjectOffset, 0);
			}

			ReleaseBuffers(memory, self, host);
			uint current = memory.ReadUInt32(self + StateOffset);
			memory.WriteUInt32(self + StatusOffset, 0);
			memory.WriteUInt32(self + RuntimeFieldsOffset + 8, 0);
			memory.WriteUInt32(self + RuntimeFieldsOffset + 4, 0);
			memory.WriteUInt32(self + RuntimeFieldsOffset, 0);
			if (current == 2)
				host.RefreshScene();
		}

		SystemSave.LoadActive = 0;
		memory.WriteUInt32(self + AppearanceRecordOffset, 0);
		host.DestroyBase(self);
		if ((flags & 1) != 0)
			host.FreeObject(self);
	}

	/// <summary>Releases the motion object at +0x3E8 (0x82E960) and clears the field when it is set (<c>0x00602950</c>).</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="self">The object address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602950)]
	public static void ReleaseMotion(INativeMemory memory, uint self, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint motion = memory.ReadUInt32(self + MotionOffset);
		if (motion == 0)
			return;
		host.ReleaseMotion(motion);
		memory.WriteUInt32(self + MotionOffset, 0);
	}

	/// <summary>Frees each of the three part buffers at +0x418, +0x41C and +0x420 that is set and clears it (<c>0x00602970</c>).</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="self">The object address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602970)]
	public static void ReleaseBuffers(INativeMemory memory, uint self, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint index = 0; index < 3; index++)
			FreeField(memory, self + PartBuffersOffset + 4 * index, host);
	}

	/// <summary>Plays sound 5 at the object's position (+0x38) with no offset and no flags (<c>0x006029C8</c>, 0x814298).</summary>
	/// <param name="self">The object address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The playback result.</returns>
	[Original(0x006029C8)]
	public static int PlayCue(uint self, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.PlaySound(5, self + PositionOffset, 0, 0);
	}

	/// <summary>
	/// Deletes <see cref="SharedObject"/> (0x4066A8 with flag 1) and frees <see cref="SharedBuffer"/> (0x857E98), clearing each
	/// one that was set (<c>0x006029DC</c>).
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x006029DC)]
	public static void ReleaseSharedResources(ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint shared = SharedObject;
		if (shared != 0)
		{
			host.DestroyObject(shared, 1);
			SharedObject = 0;
		}

		uint buffer = SharedBuffer;
		if (buffer != 0)
		{
			host.Free(buffer);
			SharedBuffer = 0;
		}
	}

	/// <summary>
	/// Loads the current appearance into the cache (<c>0x0060373C</c>, thiscall; its stack argument is not used). Each used
	/// entry with a requested but unready texture set (and each without a third request) costs one of two pending credits; when
	/// none is left nothing happens. Otherwise the 0x70-byte appearance record is copied, a free entry is taken (or, after the
	/// flush 0x4E71E0, an entry is evicted: passes 4 to 1 scan from the last entry down, skipping the current, free and pending
	/// entries, and evict the first whose part ids and kind differ from the record in at least as many places as the pass number;
	/// with no victim nothing more happens), the parts are prepared (0x4E6914) and loaded (0x4E6F24), each requested texture set
	/// is created (0x4EDB08), and the entry is marked used and keyed with the record's part ids and kind.
	/// </summary>
	/// <param name="memory">Memory holding the object, its appearance record and its cache.</param>
	/// <param name="self">The object address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060373C)]
	public static void LoadAppearance(INativeMemory memory, uint self, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint cache = memory.ReadUInt32(self + CacheOffset);
		uint end = cache + CacheSize;
		int credits = 2;
		for (uint entry = cache; entry < end; entry += CacheEntrySize)
		{
			if (memory.ReadUInt32(entry) == 0)
				continue;
			if (memory.ReadUInt32(entry + 0x14) != 0 && memory.ReadUInt32(entry + 0x10) == 0)
				credits--;
			if (memory.ReadUInt32(entry + 0x188) != 0 && memory.ReadUInt32(entry + 0x184) == 0)
				credits--;
			if (memory.ReadUInt32(entry + 0x2F8) == 0)
				credits--;
		}

		if (credits <= 0)
			return;
		uint recordAddress = memory.ReadUInt32(self + AppearanceRecordOffset);
		byte[] record = new byte[AppearanceRecordSize];
		for (int offset = 0; offset < AppearanceRecordSize; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(offset), memory.ReadUInt32(recordAddress + (uint)offset));
		uint slot = FindFreeEntry(memory, self);
		if (slot == 0)
		{
			host.FlushCache();
			if (!EvictEntry(memory, self, host))
				return;
			slot = FindFreeEntry(memory, self);
		}

		host.PrepareParts(slot + 0x14, slot + 0x188, slot + 0x2FC, record);
		uint handle = host.LoadParts(record);
		if (memory.ReadUInt32(slot + 0x14) != 0)
			memory.WriteUInt32(slot + 0x180, host.CreateTexture(self, slot + 0x178, slot + 0x10, handle));
		if (memory.ReadUInt32(slot + 0x188) != 0)
			memory.WriteUInt32(slot + 0x2F4, host.CreateTexture(self, slot + 0x2EC, slot + 0x184, handle));
		memory.WriteUInt32(slot + 0x468, host.CreateTexture(self, slot + 0x460, slot + 0x2F8, handle));
		memory.WriteUInt32(slot, 1);
		for (uint index = 0; index < 5; index++)
			memory.WriteUInt16(slot + EntryIdsOffset + 2 * index, BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(RecordIdsOffset + 2 * (int)index)));
		memory.WriteByte(slot + EntryKindOffset, record[RecordKindOffset]);
	}

	/// <summary>
	/// Applies the motion table at +0x4FC with the signed length (+0x500), position (+0x502) and mode byte (+0x504)
	/// through 0x5C5834 when the slot handle is not -1 and the table is set (<c>0x00603BE8</c>).
	/// </summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="self">The object address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00603BE8)]
	public static void ApplyMotion(INativeMemory memory, uint self, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(self + SlotOffset) == 0xFFFFFFFF)
			return;
		uint table = memory.ReadUInt32(self + (uint)KindMotionSetup.MotionTableOffset);
		if (table == 0)
			return;
		host.ApplyMotion(table, (short)memory.ReadUInt16(self + (uint)KindMotionSetup.MotionLengthOffset),
			(short)memory.ReadUInt16(self + (uint)KindMotionSetup.MotionPositionOffset),
			(sbyte)memory.ReadByte(self + (uint)KindMotionSetup.MotionModeOffset));
	}

	/// <summary>
	/// Runs the list rebuild (0x5BAACC) and the scene refresh (0x5B90BC) with the counts at +0x18 of the burst list owner
	/// (<see cref="EffectSpawn.BurstListOwner"/>) and the default list owner (<see cref="EffectSpawn.DefaultListOwner"/>)
	/// cleared, then restores both counts (<c>0x00603CA4</c>).
	/// </summary>
	/// <param name="memory">Memory holding the two list owners.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00603CA4)]
	public static void RefreshWithListsCleared(INativeMemory memory, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint burst = EffectSpawn.BurstListOwner;
		uint list = EffectSpawn.DefaultListOwner;
		uint burstCount = memory.ReadUInt32(burst + 0x18);
		uint listCount = memory.ReadUInt32(list + 0x18);
		memory.WriteUInt32(burst + 0x18, 0);
		memory.WriteUInt32(list + 0x18, 0);
		host.RebuildLists();
		host.RefreshScene();
		memory.WriteUInt32(EffectSpawn.DefaultListOwner + 0x18, listCount);
		memory.WriteUInt32(EffectSpawn.BurstListOwner + 0x18, burstCount);
	}

	/// <summary>
	/// Blends the part and node transforms between three source sets (<c>0x00603CE0</c>, thiscall with one argument). After
	/// 0x4E686C and 0x604550 with <paramref name="argument"/>, the three set indices come from 0x4E93B4. For the five part
	/// records and then the 64 node records each target vector is set to <c>w0*A + w1*B + w2*C</c> (x87, stored as single) with
	/// the weights at +0x3FC; the source records' flag words decide which further vectors are blended (bit 0: +8, bit 2:
	/// +0x20, nodes only) and clear the matching target flag bits, and bit 4 calls 0x6041DC. The cursors live in the object at
	/// +0x408..+0x414 and are re-read after every blend and call.
	/// </summary>
	/// <param name="memory">Memory holding the object and every record it points to.</param>
	/// <param name="self">The object address.</param>
	/// <param name="argument">The stack argument.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00603CE0)]
	public static void BlendParts(INativeMemory memory, uint self, uint argument, ICharacterModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BeginBlend(argument);
		host.UpdateBlend(self, argument);
		Span<int> indices = stackalloc int[3];
		host.ReadBlendIndices(memory.ReadUInt32(self + BlendSourceOffset), indices);
		uint cursor = memory.ReadUInt32(self + PartTargetsOffset);
		SetCursor(memory, self, 0, cursor);
		uint a = (uint)indices[0] * 40 + memory.ReadUInt32(self + PartSourcesOffset);
		SetCursor(memory, self, 1, a);
		uint b = (uint)indices[1] * 40 + memory.ReadUInt32(self + PartSourcesOffset);
		SetCursor(memory, self, 2, b);
		uint c = (uint)indices[2] * 40 + memory.ReadUInt32(self + PartSourcesOffset);
		SetCursor(memory, self, 3, c);
		int remaining = 5;
		while (true)
		{
			uint part = memory.ReadUInt32(cursor);
			if (part != 0)
			{
				uint data = memory.ReadUInt32(part + 4);
				if (data != 0)
				{
					Blend(memory, self, data + 8, DataOf(memory, a) + 8, DataOf(memory, b) + 8, DataOf(memory, c) + 8);
					a = Cursor(memory, self, 1);
					b = Cursor(memory, self, 2);
					c = Cursor(memory, self, 3);
				}

				uint flagsA = memory.ReadUInt32(a + 4);
				uint flags = memory.ReadUInt32(b + 4) | flagsA | memory.ReadUInt32(c + 4);
				if ((flags & 1) != 0)
				{
					BlendObject(memory, self, 1, 8);
					a = Cursor(memory, self, 1);
					flagsA = memory.ReadUInt32(a + 4);
				}

				if ((flagsA & 0x10) != 0)
				{
					host.ApplyNode(self);
					a = Cursor(memory, self, 1);
				}

				cursor = Cursor(memory, self, 0);
				b = Cursor(memory, self, 2);
				c = Cursor(memory, self, 3);
			}

			remaining--;
			cursor += 8;
			a += 8;
			b += 8;
			c += 8;
			if (remaining <= 0)
				break;
			SetCursor(memory, self, 3, c);
			SetCursor(memory, self, 2, b);
			SetCursor(memory, self, 1, a);
			SetCursor(memory, self, 0, cursor);
		}

		cursor = memory.ReadUInt32(self + NodeTargetsOffset);
		SetCursor(memory, self, 0, cursor);
		a = (uint)indices[0] * 0x208 + memory.ReadUInt32(self + NodeSourcesOffset);
		SetCursor(memory, self, 1, a);
		b = (uint)indices[1] * 0x208 + memory.ReadUInt32(self + NodeSourcesOffset);
		SetCursor(memory, self, 2, b);
		c = (uint)indices[2] * 0x208 + memory.ReadUInt32(self + NodeSourcesOffset);
		SetCursor(memory, self, 3, c);
		for (int count = 0x40; count > 0; count--)
		{
			uint data = memory.ReadUInt32(memory.ReadUInt32(cursor) + 4);
			if (data != 0)
			{
				Blend(memory, self, data + 8, DataOf(memory, a) + 8, DataOf(memory, b) + 8, DataOf(memory, c) + 8);
				a = Cursor(memory, self, 1);
				b = Cursor(memory, self, 2);
				c = Cursor(memory, self, 3);
			}

			uint flags = memory.ReadUInt32(a + 4) | memory.ReadUInt32(b + 4) | memory.ReadUInt32(c + 4);
			if ((flags & 1) != 0)
				BlendObject(memory, self, 1, 8);
			if ((flags & 4) != 0)
				BlendObject(memory, self, 4, 0x20);
			if ((flags & 0x10) != 0)
				host.ApplyNode(self);
			cursor = Cursor(memory, self, 0) + 8;
			SetCursor(memory, self, 0, cursor);
			a = Cursor(memory, self, 1) + 8;
			SetCursor(memory, self, 1, a);
			b = Cursor(memory, self, 2) + 8;
			SetCursor(memory, self, 2, b);
			c = Cursor(memory, self, 3) + 8;
			SetCursor(memory, self, 3, c);
		}
	}

	private static void FreeField(INativeMemory memory, uint field, ICharacterModelHost host)
	{
		uint value = memory.ReadUInt32(field);
		if (value == 0)
			return;
		host.Free(value);
		memory.WriteUInt32(field, 0);
	}

	private static void ReleaseTextureSets(INativeMemory memory, uint entry, ICharacterModelHost host)
	{
		if (memory.ReadUInt32(entry + 0x10) != 0 && memory.ReadUInt32(entry + 0x14) != 0)
			host.ReleaseTextureSet(entry + 0x178);
		if (memory.ReadUInt32(entry + 0x184) != 0 && memory.ReadUInt32(entry + 0x188) != 0)
			host.ReleaseTextureSet(entry + 0x2EC);
		if (memory.ReadUInt32(entry + 0x2F8) != 0)
			host.ReleaseTextureSet(entry + 0x460);
	}

	private static uint FindFreeEntry(INativeMemory memory, uint self)
	{
		uint cache = memory.ReadUInt32(self + CacheOffset);
		uint end = cache + CacheSize;
		for (uint entry = cache; entry < end; entry += CacheEntrySize)
		{
			if (memory.ReadUInt32(entry) == 0)
				return entry;
		}

		return 0;
	}

	private static bool EvictEntry(INativeMemory memory, uint self, ICharacterModelHost host)
	{
		uint cache = memory.ReadUInt32(self + CacheOffset);
		uint last = cache + CacheSize - CacheEntrySize;
		for (int pass = 4; pass > 0; pass--)
		{
			if (last < cache)
				continue;
			uint current = memory.ReadUInt32(self + CurrentEntryOffset);
			uint entry = last;
			do
			{
				if (IsEvictable(memory, self, entry, current, pass))
				{
					uint request = memory.ReadUInt32(entry + 0x14);
					memory.WriteUInt32(entry, 0);
					if (memory.ReadUInt32(entry + 0x10) != 0 && request != 0)
						host.ReleaseTextureSet(entry + 0x178);
					if (memory.ReadUInt32(entry + 0x184) != 0 && memory.ReadUInt32(entry + 0x188) != 0)
						host.ReleaseTextureSet(entry + 0x2EC);
					if (memory.ReadUInt32(entry + 0x2F8) != 0)
						host.ReleaseTextureSet(entry + 0x460);
					return true;
				}

				entry -= CacheEntrySize;
			}
			while (entry >= cache);
		}

		return false;
	}

	private static bool IsEvictable(INativeMemory memory, uint self, uint entry, uint current, int pass)
	{
		if (entry == current || memory.ReadUInt32(entry) == 0)
			return false;
		if (memory.ReadUInt32(entry + 0x14) != 0 && memory.ReadUInt32(entry + 0x10) == 0)
			return false;
		if (memory.ReadUInt32(entry + 0x188) != 0 && memory.ReadUInt32(entry + 0x184) == 0)
			return false;
		if (memory.ReadUInt32(entry + 0x2F8) == 0)
			return false;
		uint record = memory.ReadUInt32(self + AppearanceRecordOffset);
		int differences = 0;
		for (uint index = 0; index < 5; index++)
		{
			if (memory.ReadUInt16(entry + EntryIdsOffset + 2 * index) != memory.ReadUInt16(record + (uint)RecordIdsOffset + 2 * index))
				differences++;
		}

		if (memory.ReadByte(entry + EntryKindOffset) != memory.ReadByte(record + (uint)RecordKindOffset))
			differences++;
		return differences >= pass;
	}

	private static uint Cursor(INativeMemory memory, uint self, uint index) => memory.ReadUInt32(self + BlendCursorsOffset + 4 * index);

	private static void SetCursor(INativeMemory memory, uint self, uint index, uint value) =>
		memory.WriteUInt32(self + BlendCursorsOffset + 4 * index, value);

	private static uint DataOf(INativeMemory memory, uint record) => memory.ReadUInt32(memory.ReadUInt32(record) + 4);

	private static void BlendObject(INativeMemory memory, uint self, uint bit, uint offset)
	{
		uint targetObject = memory.ReadUInt32(Cursor(memory, self, 0));
		memory.WriteUInt32(targetObject, memory.ReadUInt32(targetObject) & ~bit);
		uint destination = memory.ReadUInt32(Cursor(memory, self, 0));
		uint sourceA = memory.ReadUInt32(Cursor(memory, self, 1));
		uint sourceB = memory.ReadUInt32(Cursor(memory, self, 2));
		uint sourceC = memory.ReadUInt32(Cursor(memory, self, 3));
		Blend(memory, self, destination + offset, sourceA + offset, sourceB + offset, sourceC + offset);
	}

	private static void Blend(INativeMemory memory, uint self, uint destination, uint a, uint b, uint c)
	{
		for (uint component = 0; component < 12; component += 4)
		{
			double sum = (double)ReadSingle(memory, self + BlendWeightsOffset) * ReadSingle(memory, a + component)
				+ (double)ReadSingle(memory, self + BlendWeightsOffset + 4) * ReadSingle(memory, b + component);
			sum += (double)ReadSingle(memory, self + BlendWeightsOffset + 8) * ReadSingle(memory, c + component);
			memory.WriteUInt32(destination + component, BitConverter.SingleToUInt32Bits((float)sum));
		}
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void Copy12(INativeMemory memory, uint source, uint destination)
	{
		uint x = memory.ReadUInt32(source);
		uint y = memory.ReadUInt32(source + 4);
		uint z = memory.ReadUInt32(source + 8);
		memory.WriteUInt32(destination, x);
		memory.WriteUInt32(destination + 4, y);
		memory.WriteUInt32(destination + 8, z);
	}
}

/// <summary>The callees of <see cref="CharacterModelObject"/>.</summary>
public interface ICharacterModelHost
{
	/// <summary>0x00606C28: the base constructor (thiscall, one argument).</summary>
	/// <param name="self">The object address.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructBase(uint self, uint argument);

	/// <summary>0x00786848 (vtable slot 0x14C): applies the spawn record to the object.</summary>
	/// <param name="self">The object address.</param>
	/// <param name="record">The spawn record address.</param>
	void ApplySpawnRecord(uint self, uint record);

	/// <summary>0x00606BC8: the shared finishing step of the constructors.</summary>
	/// <param name="self">The object address.</param>
	void FinishSetup(uint self);

	/// <summary>0x00606190: the base destructor.</summary>
	/// <param name="self">The object address.</param>
	void DestroyBase(uint self);

	/// <summary>0x005C2F74: frees the object's memory.</summary>
	/// <param name="self">The object address.</param>
	void FreeObject(uint self);

	/// <summary>0x005D79CC: releases a slot handle.</summary>
	/// <param name="slot">The slot handle.</param>
	void ReleaseSlot(uint slot);

	/// <summary>0x0082E960: releases a motion object.</summary>
	/// <param name="motion">The motion object address.</param>
	void ReleaseMotion(uint motion);

	/// <summary>0x00857E98: frees a heap block.</summary>
	/// <param name="block">The block address.</param>
	void Free(uint block);

	/// <summary>0x004066A8: the deleting destructor of an owned object (thiscall, flags).</summary>
	/// <param name="instance">The object address.</param>
	/// <param name="flags">The deletion flags.</param>
	void DestroyObject(uint instance, int flags);

	/// <summary>0x005B90BC: refreshes the scene.</summary>
	void RefreshScene();

	/// <summary>0x005BAACC: rebuilds the render lists.</summary>
	void RebuildLists();

	/// <summary>0x00814298: plays a positional sound.</summary>
	/// <param name="soundId">The sound id.</param>
	/// <param name="position">The address of the source position.</param>
	/// <param name="offset">The volume offset.</param>
	/// <param name="flags">The caller flags.</param>
	/// <returns>The playback result.</returns>
	int PlaySound(int soundId, uint position, int offset, int flags);

	/// <summary>0x005C5834: applies a motion table.</summary>
	/// <param name="table">The motion table address.</param>
	/// <param name="length">The signed motion length.</param>
	/// <param name="position">The signed motion position.</param>
	/// <param name="mode">The signed mode byte.</param>
	void ApplyMotion(uint table, int length, int position, int mode);

	/// <summary>0x00829DE0: releases a texture set (thiscall on the set).</summary>
	/// <param name="set">The texture set address.</param>
	void ReleaseTextureSet(uint set);

	/// <summary>0x004E71E0: flushes the shared part cache before an eviction.</summary>
	void FlushCache();

	/// <summary>0x004E6914: prepares the three part requests of a cache entry from the appearance record copy.</summary>
	/// <param name="first">The first request (entry +0x14).</param>
	/// <param name="second">The second request (entry +0x188).</param>
	/// <param name="third">The third request block (entry +0x2FC).</param>
	/// <param name="record">The 0x70-byte appearance record copy (the original passes its stack address).</param>
	void PrepareParts(uint first, uint second, uint third, Span<byte> record);

	/// <summary>0x004E6F24: loads the parts named by the appearance record copy.</summary>
	/// <param name="record">The 0x70-byte appearance record copy (the original passes its stack address).</param>
	/// <returns>The parts handle passed to <see cref="CreateTexture"/>.</returns>
	uint LoadParts(Span<byte> record);

	/// <summary>0x004EDB08: creates a texture set.</summary>
	/// <param name="self">The object address.</param>
	/// <param name="set">The texture set address.</param>
	/// <param name="source">The request address.</param>
	/// <param name="handle">The parts handle.</param>
	/// <returns>The value stored eight bytes past the set.</returns>
	uint CreateTexture(uint self, uint set, uint source, uint handle);

	/// <summary>0x004E686C: prepares a blend for the argument.</summary>
	/// <param name="argument">The blend argument.</param>
	void BeginBlend(uint argument);

	/// <summary>0x00604550: updates the object for the blend (thiscall, one argument).</summary>
	/// <param name="self">The object address.</param>
	/// <param name="argument">The blend argument.</param>
	void UpdateBlend(uint self, uint argument);

	/// <summary>0x004E93B4: reads the three source set indices.</summary>
	/// <param name="source">The value at +0x3F8.</param>
	/// <param name="indices">Receives the three indices (the original passes a stack address).</param>
	void ReadBlendIndices(uint source, Span<int> indices);

	/// <summary>0x006041DC: applies a node update (thiscall).</summary>
	/// <param name="self">The object address.</param>
	void ApplyNode(uint self);
}
