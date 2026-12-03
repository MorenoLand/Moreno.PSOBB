using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The <c>bm_fs_obj_sensor</c> panel on vtable <c>0x00B2C800</c>: a field entity that lowers its sensor plate in three lit stages and draws
/// it with <c>fs_obj_sensor_r</c> textures.
/// </summary>
public static class SensorRObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C800;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C64C4;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C64B4;

	/// <summary>The global holding the texture table (the lit and dark texture lists).</summary>
	public const uint TextureTableGlobal = 0x00A8F104;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F108;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xF4;

	private const uint SpawnSlot = 0x14;

	/// <summary>The 0x00636BE8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636BE8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISensorObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00636C0C destructor: stores <see cref="Vtable"/> and runs the base destructor (0x006361C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636C0C)]
	public static void Destroy(uint instance, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroySensorBase(instance);
	}

	/// <summary>
	/// The 0x00636C5C lowering step (vtable slot 14): adds 0x28F to the integer at +0xE8 and counts down the timer at +0xF0; the stage at +0xEC
	/// becomes 1, 2 and 3 as the timer passes 30, 60 and 90 (each also adds 0x147 to the angle at +0x60). Once the timer would go negative the
	/// float at +0x3C gains 1.0, the timer and stage clear and the angle gains 0xCCC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00636C5C)]
	public static void LowerStep(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + 0xE8, unchecked(memory.ReadUInt32(instance + 0xE8) + 0x28F));
		int timer = unchecked((int)memory.ReadUInt32(instance + 0xF0)) - 1;
		if (timer < 0)
		{
			double raised = 1.0 + SensorMemory.ReadSingle(memory, instance + 0x3C);
			uint angle = memory.ReadUInt32(instance + 0x60);
			SensorMemory.WriteSingle(memory, instance + 0x3C, (float)raised);
			memory.WriteUInt32(instance + 0xF0, 0);
			memory.WriteUInt32(instance + 0xEC, 0);
			memory.WriteUInt32(instance + 0x60, unchecked(angle + 0xCCC));
			return;
		}

		memory.WriteUInt32(instance + 0xF0, unchecked((uint)timer));
		uint stage = timer < 0x1E ? 1u : timer < 0x3C ? 2u : timer < 0x5A ? 3u : 0u;
		if (stage == 0)
			return;
		memory.WriteUInt32(instance + 0xEC, stage);
		memory.WriteUInt32(instance + 0x60, unchecked(memory.ReadUInt32(instance + 0x60) + 0x147));
	}

	/// <summary>The 0x00636CF8 raising step (vtable slot 15): adds 0x147 to the angle at +0x60 and 0x28F to the integer at +0xE8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00636CF8)]
	public static void RaiseStep(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + 0x60, unchecked(memory.ReadUInt32(instance + 0x60) + 0x147));
		memory.WriteUInt32(instance + 0xE8, unchecked(memory.ReadUInt32(instance + 0xE8) + 0x28F));
	}

	/// <summary>
	/// The 0x00636D18 draw (vtable slot 2): when the draw check (slot 9) passes, draws the plate and three parts whose textures are the lit or
	/// dark list by the stage at +0xEC, then a spinning part (angle at +0xE8) with the dark list's second entry.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636D18)]
	public static void Draw(uint instance, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!SensorMemory.PassesDrawCheck(instance, memory, host))
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint node = memory.ReadUInt32(instance + 0x34);
		SensorMemory.TranslateNode(node, memory, host);
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(TextureTableGlobal)));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.BeginOverlay();
		node = memory.ReadUInt32(node + 0x2C);
		DrawStagePart(instance, node, 1, memory, host);
		node = memory.ReadUInt32(node + 0x30);
		DrawStagePart(instance, node, 2, memory, host);
		node = memory.ReadUInt32(node + 0x30);
		DrawStagePart(instance, node, 3, memory, host);
		host.EndOverlay();
		node = memory.ReadUInt32(node + 0x30);
		host.PushMatrix();
		SensorMemory.TranslateNode(node, memory, host);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0xE8));
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(TextureTableGlobal) + 4));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>Translates to one part, binds the dark list while the stage at +0xEC is below <paramref name="stage"/> (the lit list otherwise) and draws it.</summary>
	private static void DrawStagePart(uint instance, uint node, int stage, INativeMemory memory, ISensorObjectsHost host)
	{
		SensorMemory.TranslateNode(node, memory, host);
		uint index = unchecked((int)memory.ReadUInt32(instance + 0xEC)) < stage ? 1u : 0u;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(TextureTableGlobal) + index * 4));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
	}

	/// <summary>The 0x00636E7C release: frees the texture list and the table in <see cref="TextureTableGlobal"/> (when set), then deletes the archive in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636E7C)]
	public static void Release(INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint table = memory.ReadUInt32(TextureTableGlobal);
		if (table != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(table));
			table = memory.ReadUInt32(TextureTableGlobal);
			if (table != 0)
			{
				host.FreeMemory(table);
				memory.WriteUInt32(TextureTableGlobal, 0);
			}
		}

		SensorMemory.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The 0x00636EC8 factory (cdecl, one argument): allocates the object, constructs it with the parent global and the spawn record and
	/// returns it, or zero when the allocation failed.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00636EC8)]
	public static uint Create(uint spawn, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(OSensor01Object.ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00636F44 constructor (thiscall, two arguments): runs the base constructor with <paramref name="parent"/>, stores the vtable and
	/// type name, calls vtable slot 5 with <paramref name="spawn"/>, applies the spawn flags, takes the first texture list and the model and
	/// derives the draw range, then sets the stage to 3 and the timer to 90. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the base constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00636F44)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructSensorBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		host.ApplySpawnFlags(instance);
		uint table = memory.ReadUInt32(TextureTableGlobal);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(table));
		uint model = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8);
		memory.WriteUInt32(instance + 0x34, model);
		SensorMemory.SetRange(instance, model, memory);
		memory.WriteUInt32(instance + 0xE8, 0);
		memory.WriteUInt32(instance + 0xEC, 3);
		memory.WriteUInt32(instance + 0xF0, 0x5A);
		return instance;
	}

	/// <summary>
	/// The 0x00637058 loader: allocates and constructs the archive from <see cref="LoaderRecord"/>, stores it in <see cref="ArchiveGlobal"/>,
	/// allocates the eight-byte texture table (word +4 from the archive, word +0 from the <c>fs_obj_sensor_r.gvm</c> archive).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637058)]
	public static void Load(INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(ArchiveGlobal, SensorMemory.LoadArchive(LoaderRecord, host));
		uint table = host.NewMemory(8);
		memory.WriteUInt32(table + 4, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + 0x42C) + 0xC));
		memory.WriteUInt32(TextureTableGlobal, table);
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal), host.LoadTextureArchive(0x00933820));
	}
}
