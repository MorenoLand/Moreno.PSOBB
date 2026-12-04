using System;
using System.Runtime.InteropServices;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the rock cave field objects (models <c>bm_o_rock_cave0N.bml</c> and <c>bm_fe_obj_rbN_liwa.bml</c>).</summary>
public interface IRockCaveHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x006338E8: the field object base constructor (thiscall).</summary>
	void ConstructFieldBase(uint instance);

	/// <summary>0x00633B80: the field object base constructor that stores the vtable 0x00B2BC18 on top of <see cref="ConstructFieldBase"/> (thiscall).</summary>
	void ConstructFieldBaseVariant(uint instance);

	/// <summary>0x0063323C: the destructor of the cave link base (thiscall).</summary>
	void DestroyLinkBase(uint instance);

	/// <summary>0x00632B0C: the destructor of the field object base (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>Calls the spawn function stored in the vtable (thiscall, one argument: the spawn record, ret 4).</summary>
	void ApplySpawnRecord(uint instance, uint function, uint record);

	/// <summary>0x005B8610: the model root number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x005770EC: destroys the effect holder member at <paramref name="member"/> (thiscall).</summary>
	void DestroyEffectHolder(uint member);

	/// <summary>0x00635484: the constructor of the child holder rock (0xE0 bytes; thiscall, one argument, ret 4).</summary>
	uint ConstructChildHolder(uint instance, uint argument);

	/// <summary>0x0065F960: creates an effect object from a 0x3C byte record (cdecl, one pointer argument) and returns it.</summary>
	uint CreateEffect(ReadOnlySpan<byte> record);

	/// <summary>0x0082EAB8: transforms the vector in place by the current matrix stack head when <paramref name="matrix"/> is zero (thiscall, vector in <c>edx</c> and pushed).</summary>
	void TransformVector(uint matrix, Span<float> vector);

	/// <summary>0x0082EBAC: adds <paramref name="other"/> to <paramref name="vector"/> (<c>ecx</c> and <c>edx</c>).</summary>
	void AddVector(Span<float> vector, ReadOnlySpan<float> other);

	/// <summary>0x0082D990: pushes a copy of the matrix at <paramref name="matrix"/> (<c>ecx</c>).</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x006441F4: constructs the 0x234 byte effect object at <paramref name="instance"/> from a 0x4C byte record (thiscall, two arguments: the parent task and the record pointer, ret 8).</summary>
	void ConstructEffectObject(uint instance, uint parent, ReadOnlySpan<byte> record);

	/// <summary>0x00829DE0: releases the contents of a texture list (thiscall).</summary>
	void ReleaseTextures(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl).</summary>
	void FreeTextures(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);
}

/// <summary>
/// The rock cave field objects: four plain rocks and three rocks with an entry link on the cave archive in 0x00A8F048, the
/// effect rock on the shared archive in 0x00A8F0B0 and the child holder rock destroyed by 0x00634E98, with their factories,
/// deleting destructors and the archive loader and releaser.
/// </summary>
public static class RockCaveObjects
{
	/// <summary>The vtable the plain rock constructors store first; the link base keeps its own below.</summary>
	public const uint LinkBaseVtable = 0x00B2BC60;

	/// <summary>The global holding the type name pointer the link base stores at +4.</summary>
	public const uint LinkBaseTypeGlobal = 0x009C635C;

	/// <summary>The collider template table the plain and link rocks use.</summary>
	public const uint RockColliderTable = 0x009C6238;

	/// <summary>The collider template table of the effect rock.</summary>
	public const uint EffectColliderTable = 0x009C63A0;

	/// <summary>The cave model archive global.</summary>
	public const uint CaveArchiveGlobal = 0x00A8F048;

	/// <summary>The lava model archive global.</summary>
	public const uint LavaArchiveGlobal = 0x00A8F044;

	/// <summary>The shared effect rock texture list global.</summary>
	public const uint SharedTexturesGlobal = 0x00A8F0AC;

	/// <summary>The shared effect rock model archive global.</summary>
	public const uint SharedArchiveGlobal = 0x00A8F0B0;

	/// <summary>The vtable of the effect rock (destructor 0x00634DE8).</summary>
	public const uint EffectRockVtable = 0x00B2C2A0;

	/// <summary>The vtable of the child holder rock (destructor 0x00634E98).</summary>
	public const uint ChildHolderVtable = 0x00B2C300;

	/// <summary>The vtable of the last rock class (destructor 0x00634F5C).</summary>
	public const uint LastRockVtable = 0x00B2C360;

	/// <summary>The type name global of the effect rock.</summary>
	public const uint EffectRockTypeGlobal = 0x009C644C;

	/// <summary>The spawn function slot of the effect rock vtable.</summary>
	public const uint EffectRockSpawnSlot = 0x00B2C2B4;

	/// <summary>The float 0x93356C the effect rock adds the model height to.</summary>
	public const uint EffectRockBaseHeight = 0x0093356C;

	/// <summary>The template of the effect object the effect rock's spawner builds from (0x4C bytes).</summary>
	public const uint EffectTemplate = 0x009334A0;

	/// <summary>The size of the effect object the spawner allocates.</summary>
	public const int EffectObjectSize = 0x234;

	/// <summary>The effect parent task global.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The scratch matrix the spawner loads before turning by the heading.</summary>
	public const uint SpawnMatrix = 0x00A21740;

	/// <summary>The size of the model archive object the loader allocates.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the entry index the link rocks clamp.</summary>
	public const uint EntryIndexOffset = 0x84;

	/// <summary>The offset of the clamped entry index.</summary>
	public const uint ClampedEntryOffset = 0xB8;

	/// <summary>The offset of the base's unused link field the link base clears.</summary>
	public const uint LinkFieldOffset = 0xB4;

	/// <summary>The offset of the effect object the effect rock owns.</summary>
	public const uint EffectOffset = 0xBC;

	/// <summary>The raw bits of 40.0f every rock stores at +0xB0.</summary>
	public const uint RockRadiusBits = 0x42200000;

	// ------------------------------------------------------------------------------------------------------------------
	// The shared pieces.

	private static void StoreRockAppearance(uint instance, uint modelIndex, INativeMemory memory, IRockCaveHost host)
	{
		uint archive = memory.ReadUInt32(CaveArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, modelIndex));
		archive = memory.ReadUInt32(CaveArchiveGlobal);
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(archive, modelIndex));
		memory.WriteUInt32(instance + 0xB0, RockRadiusBits);
	}

	private static void RegisterColliders(uint instance, uint table, IRockCaveHost host)
	{
		host.InitializeColliders(instance, table, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
	}

	private static void ClampEntryIndex(uint instance, INativeMemory memory)
	{
		int entry = unchecked((int)memory.ReadUInt32(instance + EntryIndexOffset));
		memory.WriteUInt32(instance + ClampedEntryOffset, entry >= 0 && entry < 0x100 ? unchecked((uint)entry) : 0xFFFFFFFF);
	}

	private static void ConstructPlain(uint instance, uint record, uint vtable, uint typeGlobal, uint spawnSlot, uint modelIndex, INativeMemory memory, IRockCaveHost host)
	{
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeGlobal));
		host.ApplySpawnRecord(instance, memory.ReadUInt32(spawnSlot), record);
		StoreRockAppearance(instance, modelIndex, memory, host);
		RegisterColliders(instance, RockColliderTable, host);
	}

	private static uint ConstructPlainRock(uint instance, uint record, bool variantBase, uint vtable, uint typeGlobal, uint spawnSlot, uint modelIndex, INativeMemory memory, IRockCaveHost host)
	{
		if (variantBase)
			host.ConstructFieldBaseVariant(instance);
		else
			host.ConstructFieldBase(instance);
		ConstructPlain(instance, record, vtable, typeGlobal, spawnSlot, modelIndex, memory, host);
		return instance;
	}

	private static uint ConstructLinkRock(uint instance, uint record, uint vtable, uint typeGlobal, uint spawnSlot, INativeMemory memory, IRockCaveHost host)
	{
		ConstructLinkBase(instance, memory, host);
		ConstructPlain(instance, record, vtable, typeGlobal, spawnSlot, 0, memory, host);
		ClampEntryIndex(instance, memory);
		return instance;
	}

	private static uint Create(int size, uint record, Func<uint, uint, uint> construct, IRockCaveHost host)
	{
		uint instance = host.Allocate(size);
		if (instance == 0)
			return 0;
		construct(instance, record);
		return instance;
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The plain rocks (field object base, model 0 or 3 of the cave archive).

	/// <summary>The 0x00634208 constructor of the first plain rock (vtable 0x00B2BD30, model 0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00634208)]
	public static uint ConstructPlainRock0(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructPlainRock(instance, record, false, 0x00B2BD30, 0x009C6380, 0x00B2BD44, 0, memory, host);

	/// <summary>The 0x00634338 constructor of the second plain rock (vtable 0x00B2BDD8, model 0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00634338)]
	public static uint ConstructPlainRock1(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructPlainRock(instance, record, false, 0x00B2BDD8, 0x009C6384, 0x00B2BDEC, 0, memory, host);

	/// <summary>The 0x00634468 constructor of the third plain rock (variant base, vtable 0x00B2BE80, model 3).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00634468)]
	public static uint ConstructPlainRock2(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructPlainRock(instance, record, true, 0x00B2BE80, 0x009C6388, 0x00B2BE94, 3, memory, host);

	/// <summary>The 0x00634598 constructor of the fourth plain rock (vtable 0x00B2BF28, model 0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00634598)]
	public static uint ConstructPlainRock3(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructPlainRock(instance, record, false, 0x00B2BF28, 0x009C638C, 0x00B2BF3C, 0, memory, host);

	/// <summary>The 0x006342C0 factory (cdecl, one argument) of the second plain rock: allocates 0xB4 bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006342C0)]
	public static uint CreatePlainRock1(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xB4, record, (instance, argument) => ConstructPlainRock1(instance, argument, memory, host), host);

	/// <summary>The 0x006343F0 factory (cdecl, one argument) of the third plain rock: allocates 0xB4 bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006343F0)]
	public static uint CreatePlainRock2(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xB4, record, (instance, argument) => ConstructPlainRock2(instance, argument, memory, host), host);

	/// <summary>The 0x00634520 factory (cdecl, one argument) of the fourth plain rock: allocates 0xB4 bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00634520)]
	public static uint CreatePlainRock3(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xB4, record, (instance, argument) => ConstructPlainRock3(instance, argument, memory, host), host);

	// ------------------------------------------------------------------------------------------------------------------
	// The link rocks (link base 0x006347A4).

	/// <summary>The 0x006347A4 link base constructor: runs the field object base constructor, stores the link vtable and type name and clears the link field and entry (-1).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006347A4)]
	public static uint ConstructLinkBase(uint instance, INativeMemory memory, IRockCaveHost host)
	{
		host.ConstructFieldBase(instance);
		memory.WriteUInt32(instance, LinkBaseVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(LinkBaseTypeGlobal));
		memory.WriteUInt32(instance + LinkFieldOffset, 0);
		memory.WriteUInt32(instance + ClampedEntryOffset, 0xFFFFFFFF);
		return instance;
	}

	/// <summary>The 0x006346C8 constructor of the first link rock (vtable 0x00B2BF60): a plain rock whose entry index +0x84 is clamped into +0xB8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006346C8)]
	public static uint ConstructLinkRock0(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructLinkRock(instance, record, 0x00B2BF60, 0x009C6390, 0x00B2BF74, memory, host);

	/// <summary>The 0x00634850 constructor of the second link rock (vtable 0x00B2BFC0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00634850)]
	public static uint ConstructLinkRock1(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructLinkRock(instance, record, 0x00B2BFC0, 0x009C6394, 0x00B2BFD4, memory, host);

	/// <summary>The 0x006349A4 constructor of the third link rock (vtable 0x00B2C020).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006349A4)]
	public static uint ConstructLinkRock2(uint instance, uint record, INativeMemory memory, IRockCaveHost host) =>
		ConstructLinkRock(instance, record, 0x00B2C020, 0x009C6398, 0x00B2C034, memory, host);

	/// <summary>The 0x00634650 factory (cdecl, one argument) of the first link rock: allocates 0xBC bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00634650)]
	public static uint CreateLinkRock0(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xBC, record, (instance, argument) => ConstructLinkRock0(instance, argument, memory, host), host);

	/// <summary>The 0x006347D8 factory (cdecl, one argument) of the second link rock: allocates 0xBC bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006347D8)]
	public static uint CreateLinkRock1(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xBC, record, (instance, argument) => ConstructLinkRock1(instance, argument, memory, host), host);

	/// <summary>The 0x0063492C factory (cdecl, one argument) of the third link rock: allocates 0xBC bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0063492C)]
	public static uint CreateLinkRock2(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xBC, record, (instance, argument) => ConstructLinkRock2(instance, argument, memory, host), host);

	// ------------------------------------------------------------------------------------------------------------------
	// The effect rock (vtable 0x00B2C2A0) and the child holder rock factory.

	/// <summary>
	/// The 0x006350B8 effect rock constructor: a link rock on the shared archive whose radius is the first model node's height
	/// offset, which clamps its entry and creates an effect object from a copy of the spawn record held at +0xBC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The spawn record (0x3C bytes).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006350B8)]
	public static uint ConstructEffectRock(uint instance, uint record, INativeMemory memory, IRockCaveHost host)
	{
		ConstructLinkBase(instance, memory, host);
		memory.WriteUInt32(instance, EffectRockVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(EffectRockTypeGlobal));
		host.ApplySpawnRecord(instance, memory.ReadUInt32(EffectRockSpawnSlot), record);
		uint archive = memory.ReadUInt32(SharedArchiveGlobal);
		uint model = archive == 0 ? 0 : host.GetArchiveModel(archive, 0);
		memory.WriteUInt32(instance + 0x34, model);
		uint textures = memory.ReadUInt32(SharedTexturesGlobal);
		memory.WriteUInt32(instance + 0x24, textures);
		float baseHeight = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(EffectRockBaseHeight));
		float nodeHeight = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14));
		memory.WriteUInt32(instance + 0xB0, BitConverter.SingleToUInt32Bits((float)((double)baseHeight + nodeHeight)));
		RegisterColliders(instance, EffectColliderTable, host);
		ClampEntryIndex(instance, memory);
		memory.WriteUInt32(instance + EffectOffset, host.CreateEffect(BuildEffectRecord(record, memory)));
		return instance;
	}

	private static byte[] BuildEffectRecord(uint record, INativeMemory memory)
	{
		byte[] bytes = new byte[0x3C];
		for (uint offset = 0; offset < 0x0C; offset += 2)
			BitConverter.TryWriteBytes(bytes.AsSpan((int)offset, 2), memory.ReadUInt16(record + offset));
		for (uint offset = 0x0C; offset < 0x3C; offset += 4)
			BitConverter.TryWriteBytes(bytes.AsSpan((int)offset, 4), memory.ReadUInt32(record + offset));
		for (uint offset = 0; offset < 12; offset += 4)
			BitConverter.TryWriteBytes(bytes.AsSpan((int)(0x24 + offset), 4), memory.ReadUInt32(0x009C6458 + offset));
		return bytes;
	}

	/// <summary>The 0x00635040 factory (cdecl, one argument) of the effect rock: allocates 0xC0 bytes, constructs and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00635040)]
	public static uint CreateEffectRock(uint record, INativeMemory memory, IRockCaveHost host) =>
		Create(0xC0, record, (instance, argument) => ConstructEffectRock(instance, argument, memory, host), host);

	/// <summary>The 0x0063540C factory (cdecl, one argument) of the child holder rock: allocates 0xE0 bytes, constructs it through 0x00635484 and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0063540C)]
	public static uint CreateChildHolderRock(uint record, IRockCaveHost host) =>
		Create(0xE0, record, host.ConstructChildHolder, host);

	/// <summary>
	/// The 0x00635260 spawner (thiscall): builds the 0x4C byte effect record from the template, puts the object's position plus
	/// the origin turned by its heading in it, adds the cave model and textures and constructs a 0x234 byte effect object from it.
	/// </summary>
	/// <param name="instance">The rock.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00635260)]
	public static void SpawnEffect(uint instance, INativeMemory memory, IRockCaveHost host)
	{
		Span<uint> record = stackalloc uint[19];
		for (int index = 0; index < record.Length; index++)
			record[index] = memory.ReadUInt32(EffectTemplate + (uint)index * 4);
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		record[3] = x;
		record[4] = y;
		record[5] = z;
		record[14] = y;
		Span<float> turned = stackalloc float[3];
		turned.Clear();
		host.LoadMatrix(SpawnMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.TransformVector(0, turned);
		host.PopMatrix();
		record[3] = memory.ReadUInt32(instance + 0x38);
		record[4] = memory.ReadUInt32(instance + 0x3C);
		record[5] = memory.ReadUInt32(instance + 0x40);
		host.AddVector(MemoryMarshal.Cast<uint, float>(record.Slice(3, 3)), turned);
		uint archive = memory.ReadUInt32(SharedArchiveGlobal);
		record[16] = archive == 0 ? 0 : host.GetArchiveModel(archive, 1);
		record[17] = memory.ReadUInt32(SharedTexturesGlobal);
		uint effect = host.Allocate(EffectObjectSize);
		if (effect == 0)
			return;
		host.ConstructEffectObject(effect, memory.ReadUInt32(ParentTaskGlobal), MemoryMarshal.AsBytes(record));
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The destructors.

	private static void ReleaseCommon(uint instance, uint vtable, uint childOffset, INativeMemory memory, IRockCaveHost host)
	{
		memory.WriteUInt32(instance, vtable);
		NativeObjects.ReleaseChild(instance, (int)childOffset, memory);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
	}

	/// <summary>The 0x00634DC4 deleting destructor of the effect rock: runs <see cref="DestroyEffectRock"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634DC4)]
	public static void DeletingDestroyEffectRock(uint instance, uint flags, INativeMemory memory, IRockCaveHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyEffectRock(value, memory, host), host);

	/// <summary>The 0x00634DE8 destructor of the effect rock: marks the effect at +0xBC for release, leaves the field tables and runs the link base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634DE8)]
	public static void DestroyEffectRock(uint instance, INativeMemory memory, IRockCaveHost host)
	{
		ReleaseCommon(instance, EffectRockVtable, EffectOffset, memory, host);
		host.DestroyLinkBase(instance);
	}

	/// <summary>The 0x00634E74 deleting destructor of the child holder rock: runs <see cref="DestroyChildHolderRock"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634E74)]
	public static void DeletingDestroyChildHolderRock(uint instance, uint flags, INativeMemory memory, IRockCaveHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyChildHolderRock(value, memory, host), host);

	/// <summary>The 0x00634E98 destructor of the child holder rock: releases the child at +0xDC, leaves the field tables, destroys the holder at +0xBC and runs the link base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634E98)]
	public static void DestroyChildHolderRock(uint instance, INativeMemory memory, IRockCaveHost host)
	{
		ReleaseCommon(instance, ChildHolderVtable, 0xDC, memory, host);
		host.DestroyEffectHolder(instance + EffectOffset);
		host.DestroyLinkBase(instance);
	}

	/// <summary>The 0x00634F38 deleting destructor of the last rock: runs <see cref="DestroyLastRock"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634F38)]
	public static void DeletingDestroyLastRock(uint instance, uint flags, INativeMemory memory, IRockCaveHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyLastRock(value, memory, host), host);

	/// <summary>The 0x00634F5C destructor of the last rock: releases the child at +0xD4, leaves the field tables, destroys the holder at +0xB4 and runs the field object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634F5C)]
	public static void DestroyLastRock(uint instance, INativeMemory memory, IRockCaveHost host)
	{
		ReleaseCommon(instance, LastRockVtable, 0xD4, memory, host);
		host.DestroyEffectHolder(instance + LinkFieldOffset);
		host.DestroyFieldBase(instance);
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The globals and the archives.

	/// <summary>The 0x00634A80 reset: stores 1.0, 8.0 and 1.5 into the three cave floats at 0x00A8F038.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00634A80)]
	public static void ResetCaveFloats(INativeMemory memory)
	{
		memory.WriteUInt32(0x00A8F038, 0x3F800000);
		memory.WriteUInt32(0x00A8F03C, 0x41000000);
		memory.WriteUInt32(0x00A8F040, 0x3FC00000);
	}

	/// <summary>The 0x00634AA0 loader: loads the area's cave archive into 0x00A8F048 and its lava archive into 0x00A8F044 (areas 3 and the default share a pair).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634AA0)]
	public static void LoadArchives(INativeMemory memory, IRockCaveHost host)
	{
		(uint cave, uint lava) = host.GetAreaId() switch
		{
			3 => (0x009C6274u, 0x009C62ECu),
			4 => (0x009C62A0u, 0x009C6318u),
			5 => (0x009C62C0u, 0x009C6344u),
			_ => (0x009C6274u, 0x009C62ECu),
		};
		LoadArchive(CaveArchiveGlobal, cave, memory, host);
		LoadArchive(LavaArchiveGlobal, lava, memory, host);
	}

	private static void LoadArchive(uint global, uint record, INativeMemory memory, IRockCaveHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, record);
		memory.WriteUInt32(global, archive);
	}

	/// <summary>The 0x00634FFC release: frees the shared texture list and deletes the shared archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00634FFC)]
	public static void ReleaseSharedArchive(INativeMemory memory, IRockCaveHost host)
	{
		uint textures = memory.ReadUInt32(SharedTexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextures(textures);
			host.FreeTextures(memory.ReadUInt32(SharedTexturesGlobal));
			memory.WriteUInt32(SharedTexturesGlobal, 0);
		}
		uint archive = memory.ReadUInt32(SharedArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(SharedArchiveGlobal, 0);
	}
}
