using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The burst collider model object (vtable <c>0x00B36980</c>, 0xBC bytes): a link base object that shows model 0 of the archive at <c>0x00A8FEEC</c> and, through vtable slot 14, spawns six burst effects
/// around itself.
/// </summary>
public static class BurstColliderModelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36980;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xBC;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B36994;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9A64;

	/// <summary>The collider template the constructor passes (one entry).</summary>
	public const uint ColliderTemplate = 0x009C9A68;

	/// <summary>The loader record of the archive.</summary>
	public const uint LoaderRecord = 0x009C9A54;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FEEC;

	/// <summary>The global the factory passes to the constructor as the parent, and <see cref="SpawnBursts"/> passes to the effect constructor.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The float word 400.0 stored at +0xAC.</summary>
	public const uint ViewRange = 0x43C80000;

	/// <summary>The float factor the constructor multiplies the larger collider extent by.</summary>
	public const uint ExtentFactorGlobal = 0x0093AA8C;

	/// <summary>The effect record template <see cref="SpawnBursts"/> copies (19 dwords).</summary>
	public const uint EffectTemplate = 0x0093AA40;

	/// <summary>The size of the effect record in dwords.</summary>
	public const int EffectRecordDwords = 19;

	/// <summary>The six burst directions (three floats each).</summary>
	public const uint BurstDirections = 0x009C9A00;

	/// <summary>The number of bursts.</summary>
	public const int BurstCount = 6;

	/// <summary>The matrix <see cref="SpawnBursts"/> turns the burst directions with.</summary>
	public const uint BurstMatrix = 0x00A21740;

	/// <summary>The size of an effect object.</summary>
	public const int EffectSize = 0x234;

	/// <summary>The 0x00675948 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675948)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISlotGateModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0067596C destructor: stores the vtable, removes the object from the field entity table, releases its colliders and runs the link base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067596C)]
	public static void Destroy(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyLinkBase(instance);
	}

	/// <summary>The 0x00675BD8 function: deletes the archive (0x004066A8, flags 1) and clears its global, unless it is zero.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675BD8)]
	public static void ReleaseResources(INativeMemory memory, ISlotGateModelHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00675BF8 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00675BF8)]
	public static uint Create(uint spawn, INativeMemory memory, ISlotGateModelHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00675C74 constructor (thiscall, parent and spawn record, ret 8; the parent is not used): runs the link base constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5,
	/// registers the collider template (one entry) and the entity and takes model 0 of the archive. It then sets +0xAC to 400.0, +0xB0 to the larger collider extent times 0x0093AA8C, and +0xB8 to the entry
	/// number in +0x84 when that is within 0..0x100 and to -1 otherwise. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00675C74)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotGateModelHost host)
	{
		host.ConstructLinkBase(instance);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		host.ApplyColliderTemplate(instance, ColliderTemplate, 1);
		host.RegisterEntity(instance);
		ApplyArchiveModel(instance, memory, host);
		uint extents = memory.ReadUInt32(instance + 0xA4);
		memory.WriteUInt32(instance + 0xAC, ViewRange);
		float larger = SlotGateMemory.Larger(SlotGateMemory.ReadSingle(memory, extents + 0xC), SlotGateMemory.ReadSingle(memory, extents + 0x10));
		int entry = unchecked((int)memory.ReadUInt32(instance + 0x84));
		memory.WriteUInt32(instance + 0xB0, SlotGateMemory.Bits((float)((double)larger * SlotGateMemory.ReadSingle(memory, ExtentFactorGlobal))));
		memory.WriteUInt32(instance + 0xB8, entry < 0 || entry > 0x100 ? 0xFFFFFFFF : (uint)entry);
		return instance;
	}

	/// <summary>The 0x00675D50 function: stores the model (+0x34) and the texture list (+0x24) of the first archive entry.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675D50)]
	public static void ApplyArchiveModel(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
	}

	/// <summary>The 0x00675D78 loader: constructs the archive from <see cref="LoaderRecord"/> (mode 1, when the allocation worked) and stores it, or zero, in the archive global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675D78)]
	public static void LoadResources(INativeMemory memory, ISlotGateModelHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}

	/// <summary>
	/// The 0x00675B8C function (vtable slot 2): when the in-view test (vtable slot 9, with +0xAC and +0xB0) passes, it draws the model (+0x34) with the textures (+0x24) at the position (+0x38) turned by
	/// the angle (+0x60).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675B8C)]
	public static void Draw(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		if (host.IsInView(memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), instance, memory.ReadUInt32(instance + 0xAC), memory.ReadUInt32(instance + 0xB0)) == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x006759D4 function (vtable slot 14): builds an effect record from the template at 0x0093AA40 with the object's +0x3C, the model and textures of archive entry 1, then for each of the six burst
	/// directions turns the direction by the object's angle (+0x60), puts the object's position plus the turned direction into the record and constructs a burst effect from it, unless the allocation fails.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006759D4)]
	public static void SpawnBursts(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		Span<uint> record = stackalloc uint[EffectRecordDwords];
		for (int index = 0; index < EffectRecordDwords; index++)
			record[index] = memory.ReadUInt32(EffectTemplate + (uint)index * 4);
		record[14] = memory.ReadUInt32(instance + 0x3C);
		record[16] = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		record[17] = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 1);
		Span<uint> direction = stackalloc uint[3];
		for (uint burst = 0; burst < BurstCount; burst++)
		{
			uint source = BurstDirections + burst * 12;
			direction[0] = memory.ReadUInt32(source);
			direction[1] = memory.ReadUInt32(source + 4);
			direction[2] = memory.ReadUInt32(source + 8);
			host.PushMatrixFrom(BurstMatrix);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformDirection(direction);
			host.PopMatrices(1);
			record[3] = memory.ReadUInt32(instance + 0x38);
			record[4] = memory.ReadUInt32(instance + 0x3C);
			record[5] = memory.ReadUInt32(instance + 0x40);
			host.AddVector(record.Slice(3, 3), direction);
			uint effect = host.Allocate(EffectSize);
			if (effect != 0)
				host.ConstructBurstEffect(effect, memory.ReadUInt32(ParentGlobal), record);
		}
	}
}
