using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The <c>bm_fs_obj_dokanban01</c> sign on vtable <c>0x00B2C920</c>: a map object that only takes its model and textures from its archive.
/// </summary>
public static class DokanbanObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C920;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C64E0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F114;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xC8;

	private const uint SpawnSlot = 0x14;

	/// <summary>The 0x00637118 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637118)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISensorObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0063713C destructor: stores <see cref="Vtable"/> and runs the parent destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063713C)]
	public static void Destroy(uint instance, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x0063718C release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063718C)]
	public static void Release(INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		SensorMemory.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The 0x006371AC factory (cdecl, one argument): allocates the object, constructs it with the parent global and the spawn record and
	/// returns it, or zero when the allocation failed.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x006371AC)]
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
	/// The 0x00637228 constructor (thiscall, two arguments): runs the parent constructor with <paramref name="parent"/>, stores the vtable and
	/// type name, calls vtable slot 5 with <paramref name="spawn"/>, takes the model and textures from the archive and sets the draw range
	/// and height. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the parent constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00637228)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		uint textures = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC);
		memory.WriteUInt32(instance + 0xC0, 0x43FA0000);
		memory.WriteUInt32(instance + 0x24, textures);
		memory.WriteUInt32(instance + 0xC4, 0x42C80000);
		return instance;
	}
}
