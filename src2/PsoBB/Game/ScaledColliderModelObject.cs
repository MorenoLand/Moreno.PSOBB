using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The scaled collider model object (vtable <c>0x00B36880</c>, 0xC8 bytes): a map object that shows model +0x84 of the archive at <c>0x00A8FEE0</c> scaled by the factors at +0x68, +0x6C and +0x70 and
/// stretches the extents of its first collider by the same factors.
/// </summary>
public static class ScaledColliderModelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36880;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xC8;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B36894;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C99E4;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The table of collider templates, 44 bytes for each model of the archive.</summary>
	public const uint ColliderTemplates = 0x009C9940;

	/// <summary>The size of a collider template entry.</summary>
	public const uint ColliderTemplateSize = 44;

	/// <summary>The loader record of the archive.</summary>
	public const uint LoaderRecord = 0x009C99D4;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FEE0;

	/// <summary>The float factor <see cref="Draw"/> multiplies the larger collider extent by.</summary>
	public const uint ExtentFactorGlobal = 0x0093A9F4;

	/// <summary>The float <see cref="Draw"/> divides by the factor at +0x6C.</summary>
	public const uint ScaleHintGlobal = 0x0093A9EC;

	/// <summary>The float word 400.0 that <see cref="Draw"/> passes first to the in-view test.</summary>
	public const uint ViewRange = 0x43C80000;

	/// <summary>The 0x00675600 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675600)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISlotGateModelHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00675624 destructor: stores the vtable, removes the object from the field entity table, releases its colliders and runs the map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675624)]
	public static void Destroy(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x00675728 function: deletes the archive (0x004066A8, flags 1) and clears its global, unless it is zero.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675728)]
	public static void ReleaseResources(INativeMemory memory, ISlotGateModelHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00675748 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00675748)]
	public static uint Create(uint spawn, INativeMemory memory, ISlotGateModelHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006757C4 constructor (thiscall, parent and spawn record, ret 8): runs the map object constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5, registers the
	/// collider template of the model number in +0x84 (one entry) and the entity, stretches the collider and takes the model and textures from the archive. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006757C4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotGateModelHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		uint model = memory.ReadUInt32(instance + 0x84);
		host.ApplyColliderTemplate(instance, unchecked(ColliderTemplates + model * ColliderTemplateSize), 1);
		host.RegisterEntity(instance);
		ScaleColliderExtents(instance, memory);
		ApplyArchiveModel(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x00675874 function: multiplies the float at +0xC of the collider data (+0xA4) by the factor at +0x70 and the float at +0x10 by the factor at +0x68.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00675874)]
	public static void ScaleColliderExtents(uint instance, INativeMemory memory)
	{
		uint extents = memory.ReadUInt32(instance + 0xA4);
		double depth = (double)SlotGateMemory.ReadSingle(memory, extents + 0xC) * SlotGateMemory.ReadSingle(memory, instance + 0x70);
		memory.WriteUInt32(extents + 0xC, SlotGateMemory.Bits((float)depth));
		extents = memory.ReadUInt32(instance + 0xA4);
		double width = (double)SlotGateMemory.ReadSingle(memory, extents + 0x10) * SlotGateMemory.ReadSingle(memory, instance + 0x68);
		memory.WriteUInt32(extents + 0x10, SlotGateMemory.Bits((float)width));
	}

	/// <summary>The 0x00675894 function: stores the model (+0x34) and the texture list (+0x24) of the archive entry numbered by +0x84.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675894)]
	public static void ApplyArchiveModel(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
	}

	/// <summary>The 0x006758C4 loader: constructs the archive from <see cref="LoaderRecord"/> (mode 1, when the allocation worked) and stores it, or zero, in the archive global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006758C4)]
	public static void LoadResources(INativeMemory memory, ISlotGateModelHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}

	/// <summary>
	/// The 0x0067568C function (vtable slot 2): the larger of the two collider floats (+0xC and +0x10) times the factor at 0x0093A9F4 is the in-view size; with a model (+0x34) and a positive in-view test
	/// (range 400.0) it draws the model at the position (+0x38) turned by the angle (+0x60) and scaled by the factors at +0x68, +0x6C and +0x70.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067568C)]
	public static void Draw(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		uint extents = memory.ReadUInt32(instance + 0xA4);
		float larger = SlotGateMemory.Larger(SlotGateMemory.ReadSingle(memory, extents + 0xC), SlotGateMemory.ReadSingle(memory, extents + 0x10));
		uint model = memory.ReadUInt32(instance + 0x34);
		double size = (double)larger * SlotGateMemory.ReadSingle(memory, ExtentFactorGlobal);
		if (model == 0)
			return;
		if (host.IsInView(memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), instance, ViewRange, SlotGateMemory.Bits((float)size)) == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.ScaleMatrix(0, memory.ReadUInt32(instance + 0x68), memory.ReadUInt32(instance + 0x6C), memory.ReadUInt32(instance + 0x70));
		double hint = (double)SlotGateMemory.ReadSingle(memory, ScaleHintGlobal) / SlotGateMemory.ReadSingle(memory, instance + 0x6C);
		host.ReportDrawScale(SlotGateMemory.Bits((float)hint));
		host.DrawModelTree(memory.ReadUInt32(instance + 0x34));
		host.ResetDrawState();
		host.PopMatrix();
	}
}
