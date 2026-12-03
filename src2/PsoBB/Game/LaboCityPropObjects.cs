using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the labo city props (<see cref="LaboCityPropObjects"/>): the entity services, the archive and the matrix stack.</summary>
public interface ILaboCityPropHost : INativeObjectHost
{
	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity list (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: installs <paramref name="count"/> collider entries read from the template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object with the field entity list (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments in parameter order; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, flags 1, ret 4).</summary>
	void DeleteArchive(uint archive);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x0065F960: builds the partition pose from a 60-byte record (cdecl, record address); returns its handle.</summary>
	uint CreatePose(ReadOnlySpan<byte> record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830DF8: applies the rotation vector at <paramref name="rotation"/> (<c>ecx</c>) with the node's 0x20 flag in <c>edx</c>.</summary>
	void RotateNode(uint rotation, uint flag);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void ScaleNode(uint vector);

	/// <summary>0x008321D8: draws a model node (cdecl, one argument).</summary>
	void DrawModelNode(uint model);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();
}

/// <summary>
/// The labo city props (vtable <c>0x00B330D0</c>): six furniture kinds (army and normal computers, desk, army and normal partitions, table) that share one object layout, one
/// model archive per kind and a draw that walks the archive's model tree; the partitions also build a pose.
/// </summary>
public static class LaboCityPropObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B330D0;

	/// <summary>The vtable slot 5 the factories pass the set data record to.</summary>
	public const uint SpawnSlotAddress = 0x00B330E4;

	/// <summary>The vtable slot 9 (the draw range check).</summary>
	public const uint DrawCheckSlotOffset = 0x24;

	/// <summary>The task list the factories construct the objects under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global the factories store at +4.</summary>
	public const uint DescriptorGlobal = 0x009C82F8;

	/// <summary>The six archive slots, one per kind.</summary>
	public const uint ArchiveSlots = 0x00A8F984;

	/// <summary>The collider template tables, 0x2C bytes per kind.</summary>
	public const uint ColliderTables = 0x009C8160;

	/// <summary>The table of draw functions per kind.</summary>
	public const uint DrawTable = 0x009C8140;

	/// <summary>The (kind, loader record) pairs the archive loader walks, ended by a kind of -1.</summary>
	public const uint LoaderTable = 0x009C82FC;

	/// <summary>The object size the factories allocate.</summary>
	public const int ObjectSize = 0xC0;

	/// <summary>The kind of the army computer.</summary>
	public const uint ComputerArmyKind = 0;

	/// <summary>The kind of the normal computer.</summary>
	public const uint ComputerNormalKind = 1;

	/// <summary>The kind of the desk.</summary>
	public const uint DeskKind = 2;

	/// <summary>The kind of the army partition.</summary>
	public const uint PartitionArmyKind = 3;

	/// <summary>The kind of the normal partition.</summary>
	public const uint PartitionNormalKind = 4;

	/// <summary>The kind of the table.</summary>
	public const uint TableKind = 5;

	/// <summary>The 0x0065C9D8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C9D8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILaboCityPropHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0065C9FC destructor: stores the vtable, marks the pose (+0xBC) for release by setting bit 0 of its word +8 and clearing the field, then unregisters the object, releases its colliders and runs the entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065C9FC)]
	public static void Destroy(uint instance, INativeMemory memory, ILaboCityPropHost host)
	{
		uint pose = memory.ReadUInt32(instance + 0xBC);
		memory.WriteUInt32(instance, Vtable);
		if (pose != 0)
		{
			memory.WriteUInt16(pose + 8, (ushort)(memory.ReadUInt16(pose + 8) | 1));
			memory.WriteUInt32(instance + 0xBC, 0);
		}

		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x0065CA88 release: deletes the six kind archives from the last slot to the first and clears each slot that held one.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065CA88)]
	public static void ReleaseArchives(INativeMemory memory, ILaboCityPropHost host)
	{
		for (int slot = 5; slot >= 0; slot--)
		{
			uint address = ArchiveSlots + (uint)slot * 4;
			uint archive = memory.ReadUInt32(address);
			if (archive != 0)
			{
				host.DeleteArchive(archive);
				memory.WriteUInt32(address, 0);
			}
		}
	}

	/// <summary>
	/// The 0x0065CAB8 draw (vtable slot 2): asks the draw check (vtable slot 9) with the two floats at +0xB4 and +0xB8 and, when it answers exactly 1, calls the draw function of
	/// the object's kind (+0xB0) from <see cref="DrawTable"/> without a range check on the kind.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065CAB8)]
	public static void Draw(uint instance, INativeMemory memory, ILaboCityPropHost host)
	{
		uint check = memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlotOffset);
		if (host.CallVirtual(instance, check, [memory.ReadUInt32(instance + 0xB4), memory.ReadUInt32(instance + 0xB8)]) != 1)
			return;
		host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance + 0xB0) * 4 + DrawTable)), []);
	}

	/// <summary>The 0x0065CAE8 factory of the army computer (cdecl, set data record).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065CAE8)]
	public static uint CreateComputerArmy(uint record, INativeMemory memory, ILaboCityPropHost host) => Create(ComputerArmyKind, record, memory, host);

	/// <summary>The 0x0065CC94 factory of the normal computer (cdecl, set data record).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065CC94)]
	public static uint CreateComputerNormal(uint record, INativeMemory memory, ILaboCityPropHost host) => Create(ComputerNormalKind, record, memory, host);

	/// <summary>The 0x0065CE40 factory of the desk (cdecl, set data record).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065CE40)]
	public static uint CreateDesk(uint record, INativeMemory memory, ILaboCityPropHost host) => Create(DeskKind, record, memory, host);

	/// <summary>The 0x0065CFEC factory of the army partition (cdecl, set data record).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065CFEC)]
	public static uint CreatePartitionArmy(uint record, INativeMemory memory, ILaboCityPropHost host) => Create(PartitionArmyKind, record, memory, host);

	/// <summary>The 0x0065D198 factory of the normal partition (cdecl, set data record).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065D198)]
	public static uint CreatePartitionNormal(uint record, INativeMemory memory, ILaboCityPropHost host) => Create(PartitionNormalKind, record, memory, host);

	/// <summary>The 0x0065D344 factory of the table (cdecl, set data record).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065D344)]
	public static uint CreateTable(uint record, INativeMemory memory, ILaboCityPropHost host) => Create(TableKind, record, memory, host);

	/// <summary>
	/// The body the six factories share: allocates 0xC0 bytes, runs the entity base constructor with the task list, stores the vtable and descriptor, passes the record to the vtable
	/// slot 5, stores the kind (+0xB0) and its archive (+0xAC), installs one collider from the kind's template, registers the object and sets the draw floats (400.0, 50.0) and the
	/// pose (+0xBC, zero). The two partition kinds then build the pose from a 60-byte copy of the record.
	/// </summary>
	private static uint Create(uint kind, uint record, INativeMemory memory, ILaboCityPropHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		host.ConstructEntityBase(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [record]);
		memory.WriteUInt32(instance + 0xB0, kind);
		memory.WriteUInt32(instance + 0xAC, memory.ReadUInt32(ArchiveSlots + kind * 4));
		host.InitializeColliders(instance, ColliderTables + kind * 0x2C, 1);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0xB4, 0x43C80000);
		memory.WriteUInt32(instance + 0xB8, 0x42480000);
		memory.WriteUInt32(instance + 0xBC, 0);
		uint stored = memory.ReadUInt32(instance + 0xB0);
		if (stored == PartitionArmyKind || stored == PartitionNormalKind)
		{
			Span<byte> pose = stackalloc byte[0x3C];
			BitConverter.TryWriteBytes(pose, memory.ReadUInt16(record));
			BitConverter.TryWriteBytes(pose[2..], memory.ReadUInt16(record + 2));
			BitConverter.TryWriteBytes(pose[4..], memory.ReadUInt16(record + 4));
			BitConverter.TryWriteBytes(pose[6..], memory.ReadUInt16(record + 6));
			BitConverter.TryWriteBytes(pose[8..], memory.ReadUInt16(record + 8));
			BitConverter.TryWriteBytes(pose[10..], memory.ReadUInt16(record + 0xA));
			for (uint offset = 0xC; offset <= 0x20; offset += 4)
				BitConverter.TryWriteBytes(pose[(int)offset..], memory.ReadUInt32(record + offset));
			BitConverter.TryWriteBytes(pose[0x24..], 0x42200000u);
			BitConverter.TryWriteBytes(pose[0x28..], 0x41A00000u);
			BitConverter.TryWriteBytes(pose[0x2C..], 0x41200000u);
			BitConverter.TryWriteBytes(pose[0x30..], memory.ReadUInt32(record + 0x30));
			BitConverter.TryWriteBytes(pose[0x34..], memory.ReadUInt32(record + 0x34));
			BitConverter.TryWriteBytes(pose[0x38..], memory.ReadUInt32(record + 0x38));
			memory.WriteUInt32(instance + 0xBC, host.CreatePose(pose));
		}

		return instance;
	}

	/// <summary>
	/// The 0x0065D4F0 draw of a kind's model tree (thiscall, the draw function every kind uses): binds the texture list of the archive's entry 0, translates by the position (+0x38),
	/// turns by the yaw (+0x60) and draws the model of entry 0 and its siblings, each with its translation, rotation and scale unless the node's flags turn them off.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D4F0)]
	public static void DrawModelTree(uint instance, INativeMemory memory, ILaboCityPropHost host)
	{
		host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(instance + 0xAC), 0));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint node = host.GetArchiveModel(memory.ReadUInt32(instance + 0xAC), 0);
		do
		{
			uint flags = memory.ReadUInt32(node);
			DrawNode(instance, node, flags, memory, host);
			node = memory.ReadUInt32(node + 0x30);
		}
		while (node != 0);
		host.PopMatrix();
		host.RestoreRenderState();
	}

	/// <summary>The 0x0065D5C8 draw of the children of a model node (thiscall with the object in <c>ecx</c> and the first child, ret 4): the same walk over the sibling chain starting at the child.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="node">The first child node.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D5C8)]
	public static void DrawModelSubtree(uint instance, uint node, INativeMemory memory, ILaboCityPropHost host)
	{
		do
		{
			uint flags = memory.ReadUInt32(node);
			DrawNode(instance, node, flags, memory, host);
			node = memory.ReadUInt32(node + 0x30);
		}
		while (node != 0);
	}

	/// <summary>One node of the walk: the render state from bit 0x100000, a pushed matrix, the translation, rotation and scale unless bits 1, 2 and 4 are set, the model unless bit 8 is set and the children unless bit 0x10 is set.</summary>
	private static void DrawNode(uint instance, uint node, uint flags, INativeMemory memory, ILaboCityPropHost host)
	{
		if ((flags & 0x100000) != 0)
			host.DisableRenderState();
		else
			host.RestoreRenderState();
		host.PushMatrix();
		if ((flags & 1) == 0)
			host.TranslateByVector(node + 8);
		if ((flags & 2) == 0)
			host.RotateNode(node + 0x14, flags & 0x20);
		if ((flags & 4) == 0)
			host.ScaleNode(node + 0x20);
		if ((flags & 8) == 0)
			host.DrawModelNode(memory.ReadUInt32(node + 4));
		if ((flags & 0x10) == 0)
		{
			uint child = memory.ReadUInt32(node + 0x2C);
			if (child != 0)
				DrawModelSubtree(instance, child, memory, host);
		}

		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0065D664 archive loader: clears the six archive slots, then for each (kind, record) pair of <see cref="LoaderTable"/> up to the -1 terminator allocates 0x440 bytes and,
	/// when that works, constructs the archive from the record (mode 5); the slot of the kind receives the archive (zero on failure).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D664)]
	public static void LoadArchives(INativeMemory memory, ILaboCityPropHost host)
	{
		for (uint slot = 0; slot < 6; slot++)
			memory.WriteUInt32(ArchiveSlots + slot * 4, 0);
		uint entry = LoaderTable;
		while (memory.ReadUInt32(entry) != 0xFFFFFFFF)
		{
			uint block = host.New(0x440);
			if (block != 0)
				host.LoadBml(block, 5, memory.ReadUInt32(entry + 4));
			memory.WriteUInt32(unchecked(memory.ReadUInt32(entry) * 4 + ArchiveSlots), block);
			entry += 8;
		}
	}
}
