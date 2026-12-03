using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the spawn record task object (vtable <c>0x00B2F2C8</c>), built on the shared task object base.</summary>
public interface ISpawnRecordTaskHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and no stack arguments; returns its <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function);

	/// <summary>0x00644CD0: the initializer of the plain constructor (thiscall); a zero result deactivates the object.</summary>
	uint InitializeFromSpawn(uint instance);

	/// <summary>0x00644B3C: the initializer of the constructor with an extra record (thiscall, one argument, ret 4); a zero result deactivates the object.</summary>
	uint InitializeFromExtra(uint instance, uint extra);
}

/// <summary>The spawn record task object (vtable <c>0x00B2F2C8</c>, 0x234+ bytes): a task base that keeps a 0x4C byte spawn record at +0x24 and an active flag at +0x230.</summary>
public static class SpawnRecordTaskObjects
{
	/// <summary>The vtable of the task object.</summary>
	public const uint Vtable = 0x00B2F2C8;

	/// <summary>The global holding the type name pointer stored at +4.</summary>
	public const uint TypeGlobal = 0x009C7020;

	private const uint RecordOffset = 0x24;
	private const uint ActiveOffset = 0x230;

	/// <summary>The 0x006440FC deleting destructor (ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006440FC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISpawnRecordTaskHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x00644120 destructor: stores the vtable and runs the task base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00644120)]
	public static void Destroy(uint instance, INativeMemory memory, ISpawnRecordTaskHost host) => NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x00644170 record copy (thiscall, ret 4): copies the 0x4C bytes of <paramref name="source"/> to the object and clears the three dwords +0x4C..+0x54.</summary>
	/// <param name="instance">The destination.</param>
	/// <param name="source">The source record.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The destination.</returns>
	[Original(0x00644170)]
	public static uint CopyRecord(uint instance, uint source, INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x4C; offset += 4)
			memory.WriteUInt32(instance + offset, memory.ReadUInt32(source + offset));
		memory.WriteUInt32(instance + 0x54, 0);
		memory.WriteUInt32(instance + 0x50, 0);
		memory.WriteUInt32(instance + 0x4C, 0);
		return instance;
	}

	private static void ConstructCommon(uint instance, uint parent, uint record, INativeMemory memory, ISpawnRecordTaskHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobal));
		for (uint offset = 0; offset < 0x4C; offset += 4)
			memory.WriteUInt32(instance + RecordOffset + offset, memory.ReadUInt32(record + offset));
		memory.WriteUInt32(instance + 0x1C, 0x43480000);
		memory.WriteUInt32(instance + 0x20, 0x42200000);
		memory.WriteUInt32(instance + ActiveOffset, 1);
	}

	/// <summary>The 0x006441F4 constructor (ret 8): runs the task base constructor, copies the spawn record to +0x24, sets the ranges 200.0 and 40.0 and activates the object unless the initializer returns zero.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the base constructor.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006441F4)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, ISpawnRecordTaskHost host)
	{
		ConstructCommon(instance, parent, record, memory, host);
		if (host.InitializeFromSpawn(instance) == 0)
			memory.WriteUInt32(instance + ActiveOffset, 0);
		return instance;
	}

	/// <summary>The 0x006442C0 constructor (ret 8): like <see cref="Construct"/> but initializes from the extra record at <paramref name="record"/> + 0x4C.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the base constructor.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006442C0)]
	public static uint ConstructWithExtra(uint instance, uint parent, uint record, INativeMemory memory, ISpawnRecordTaskHost host)
	{
		ConstructCommon(instance, parent, record, memory, host);
		if (host.InitializeFromExtra(instance, record + 0x4C) == 0)
			memory.WriteUInt32(instance + ActiveOffset, 0);
		return instance;
	}

	/// <summary>The 0x00644390 virtual (slot 1): runs virtual slot 7 and, when virtual slot 6 then returns 1, marks the task for release (word +8 |= 1).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00644390)]
	public static void Step(uint instance, INativeMemory memory, ISpawnRecordTaskHost host)
	{
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x1C));
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x18)) == 1)
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>The 0x006443BC virtual (slot 6): <c>1</c> when the active flag +0x230 is zero, else <c>0</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The inactive flag.</returns>
	[Original(0x006443BC)]
	public static uint IsInactive(uint instance, INativeMemory memory) => memory.ReadUInt32(instance + ActiveOffset) == 0 ? 1u : 0u;
}
