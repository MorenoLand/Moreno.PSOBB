using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the monument, rainbow (niji) and rotating floor (yukakaiten) field objects and of the field object destructor chains.</summary>
public interface IFsFieldHost : INativeObjectHost
{
	/// <summary>0x006131F4: the field object base destructor (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>0x006132E4: the field object base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004F7C84: the pause query whose result the original ignores or tests against 1 (cdecl).</summary>
	int QueryPause();

	/// <summary>0x0061345C: runs the object's per-frame base step (thiscall).</summary>
	void StepFrame(uint instance);

	/// <summary>0x007B4D18: the player entity record of a slot index, or zero (cdecl, one argument).</summary>
	uint FindPlayer(uint index);

	/// <summary>0x007A9180: the squared planar distance of two positions, returned in st0 (cdecl, two pointers).</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082E9E4: rotates a matrix around the first axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void ScaleByVector(uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x00831758: draws the model in <c>ecx</c> as a flat light sprite.</summary>
	void DrawLightSprite(uint model);

	/// <summary>0x0082D710: sets the draw color from a record built on the caller's stack (cdecl, one pointer to four floats).</summary>
	void SetColor(ReadOnlySpan<float> color);

	/// <summary>0x0082D710: sets the draw color from the four floats at <paramref name="color"/> (cdecl, one pointer).</summary>
	void SetColorAt(uint color);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x00807AC0: the current area mode (cdecl).</summary>
	int GetAreaMode();

	/// <summary>0x006BB100: sets a quest flag (cdecl, one argument).</summary>
	void SetQuestFlag(uint index);

	/// <summary>0x006BB254: reads a quest flag (cdecl, one argument).</summary>
	int GetQuestFlag(uint index);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyFieldEntityBase(uint instance);

	/// <summary>0x0063323C: the destructor of the class with vtable 0x00B2BC60 (thiscall).</summary>
	void DestroyVtableB2BC60Class(uint instance);
}

/// <summary>Shared pieces of the monument, rainbow and rotating floor objects.</summary>
internal static class FsFieldShared
{
	internal const uint VirtualCheckSlot = 0x24;
	internal const uint SpawnSlot = 0x14;

	internal static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	internal static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	internal static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The common loader: allocates the archive, constructs it from the record when allocated and stores it (zero on failure) in the global.</summary>
	internal static void Load(uint global, uint mode, uint record, INativeMemory memory, IFsFieldHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, mode, record);
		memory.WriteUInt32(global, archive);
	}

	/// <summary>The common release: deletes the archive in the global (when set) and clears the global.</summary>
	internal static void Release(uint global, INativeMemory memory, IFsFieldHost host)
	{
		uint archive = memory.ReadUInt32(global);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(global, 0);
	}

	/// <summary>The common constructor head: base constructor, vtable, type name and the spawn slot call.</summary>
	internal static void ConstructHead(uint instance, uint parent, uint spawn, uint vtable, uint typeName, INativeMemory memory, IFsFieldHost host)
	{
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeName));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + SpawnSlot), [spawn]);
	}

	/// <summary>The draw check of vtable slot 9 with the range pair at +0xC0 and +0xC4.</summary>
	internal static bool DrawCheck(uint instance, INativeMemory memory, IFsFieldHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + VirtualCheckSlot), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) != 0;
}

/// <summary>The monument (fs_obj_o_monument01..03) loader and shared support.</summary>
public static class FsMonumentSupport
{
	/// <summary>The loader record of the area mode 4 monument.</summary>
	public const uint RecordMode4 = 0x009C6134;

	/// <summary>The loader record of the area mode 7 monument.</summary>
	public const uint RecordMode7 = 0x009C614C;

	/// <summary>The loader record of every other area mode.</summary>
	public const uint RecordDefault = 0x009C611C;

	/// <summary>The global holding the monument archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F010;

	/// <summary>The first default parameter global (1.0).</summary>
	public const uint DefaultsBase = 0x00A8F004;

	/// <summary>The pointer to the word table the progress is mirrored into.</summary>
	public const uint ProgressTableGlobal = 0x00AB02BC;

	/// <summary>
	/// The 0x00632060 progress update (vtable slot 4, ret 8; the second argument is unused): stores the sign-extended state word of
	/// <paramref name="record"/> at +0xAC, switches to state 2 when it already is 2 (setting the quest flag at +0xD0) or when that flag
	/// reads set, marks the object changed (+0xC8) on either, sets flag 0x2F when flags 0x2C..0x2E are all set, and mirrors the two words
	/// of the record into the progress table at the index held by the record at +0x80.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record whose first two words carry the state.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632060)]
	public static void ApplyProgress(uint instance, uint record, INativeMemory memory, IFsFieldHost host)
	{
		int state = unchecked((short)memory.ReadUInt16(record));
		memory.WriteUInt32(instance + 0xAC, unchecked((uint)state));
		if (state == 2)
		{
			host.SetQuestFlag(memory.ReadUInt32(instance + 0xD0));
			memory.WriteUInt32(instance + 0xC8, 1);
		}
		else if (host.GetQuestFlag(memory.ReadUInt32(instance + 0xD0)) != 0)
		{
			memory.WriteUInt32(instance + 0xAC, 2);
			memory.WriteUInt32(instance + 0xC8, 1);
		}

		if (host.GetQuestFlag(0x2C) != 0 && host.GetQuestFlag(0x2D) != 0 && host.GetQuestFlag(0x2E) != 0)
			host.SetQuestFlag(0x2F);

		uint slot = memory.ReadUInt32(instance + 0x80);
		if (slot == 0)
			return;
		int index = unchecked((short)memory.ReadUInt16(slot + 4));
		if (index < 0 || index > 0xB9F)
			return;
		uint table = memory.ReadUInt32(ProgressTableGlobal) + (uint)index * 4;
		memory.WriteUInt16(table, memory.ReadUInt16(record));
		memory.WriteUInt16(table + 2, memory.ReadUInt16(record + 2));
	}

	/// <summary>The 0x00632114 default parameters: stores 1.0, 8.0 and 1.5 in the three globals from <see cref="DefaultsBase"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00632114)]
	public static void SetDefaults(INativeMemory memory)
	{
		memory.WriteUInt32(DefaultsBase, 0x3F800000);
		memory.WriteUInt32(DefaultsBase + 4, 0x41000000);
		memory.WriteUInt32(DefaultsBase + 8, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00632134 loader: picks the loader record by the area mode (4 and 7 have their own, every other mode the default), allocates the
	/// archive (0x440 bytes), constructs it with mode 5 when allocated and stores it (zero on failure) in <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632134)]
	public static void Load(INativeMemory memory, IFsFieldHost host)
	{
		int mode = host.GetAreaMode();
		uint record = mode == 4 ? RecordMode4 : mode == 7 ? RecordMode7 : RecordDefault;
		FsFieldShared.Load(ArchiveGlobal, 5, record, memory, host);
	}
}

/// <summary>The rainbow (abeniji_fe_obj001_niji) field object, vtable <c>0x00B2B2D0</c>: a fading arch drawn as a light sprite.</summary>
public static class FsNijiObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2B2D0;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C61A4;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6194;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F024;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the id of the player slot the object fades against.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The global holding the four-float color restored after the draw.</summary>
	public const uint RestoreColor = 0x009FF9B0;

	/// <summary>The global the draw saves the render flags in.</summary>
	public const uint SavedFlagsGlobal = 0x00AAB518;

	/// <summary>The global holding the render flags.</summary>
	public const uint FlagsGlobal = 0x00AF034C;

	/// <summary>The object size the factory allocates.</summary>
	public const int InstanceSize = 0xE0;

	/// <summary>The 0x00632274 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632274)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00632298 destructor: stores <see cref="Vtable"/> and runs the field object base destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632298)]
	public static void Destroy(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x006322E8 release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006322E8)]
	public static void ReleaseArchive(INativeMemory memory, IFsFieldHost host) => FsFieldShared.Release(ArchiveGlobal, memory, host);

	/// <summary>The 0x00632308 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x00632308)]
	public static uint Create(uint spawn, INativeMemory memory, IFsFieldHost host)
	{
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00632384 constructor (thiscall, two arguments, ret 8): runs the base constructor, stores the vtable and type name, hands the
	/// spawn record to vtable slot 5, takes the model (+0x34) and textures (+0x24) from the archive tables, sets the draw check pair to
	/// 400.0 and 40000.0, the fade to 0 and derives the scale record. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00632384)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFsFieldHost host)
	{
		FsFieldShared.ConstructHead(instance, parent, spawn, Vtable, TypeName, memory, host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		memory.WriteUInt32(instance + 0xC0, 0x43C80000);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC));
		memory.WriteUInt32(instance + 0xC4, 0x471C4000);
		memory.WriteUInt32(instance + 0xCC, 0);
		UpdateScale(instance, memory);
		return instance;
	}

	/// <summary>
	/// The 0x00632440 scale update: stores the reciprocal of the spawn parameter at +0x84 over 1024 plus 29.999998 at +0xC8, the spawn
	/// parameter at +0x8C plus 40000 at +0xD0 and copies the position scale words at +0x68..+0x70 to +0xD4..+0xDC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00632440)]
	public static void UpdateScale(uint instance, INativeMemory memory)
	{
		double first = (double)unchecked((int)memory.ReadUInt32(instance + 0x84)) / FsFieldShared.F(0x44800000);
		double second = (double)unchecked((int)memory.ReadUInt32(instance + 0x8C)) + FsFieldShared.F(0x471C4000);
		double reciprocal = FsFieldShared.F(0x3F800000) / (first + FsFieldShared.F(0x41EFFFFF));
		FsFieldShared.WriteSingle(memory, instance + 0xC8, (float)reciprocal);
		FsFieldShared.WriteSingle(memory, instance + 0xD0, (float)second);
		memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(instance + 0x68));
		memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(instance + 0x6C));
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(instance + 0x70));
	}

	/// <summary>
	/// The 0x00632490 update (vtable slot 1): fades the object by the step at +0xC8 (up to 0.0 while <see cref="IsPlayerNear"/> is false,
	/// down to -1.0 while it is true), then runs the base frame step.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632490)]
	public static void Update(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		int mode = IsPlayerNear(instance, memory.ReadUInt32(instance + 0xD0), memory, host) == 1 ? 2 : 1;
		if (mode == 1)
		{
			double fade = (double)FsFieldShared.ReadSingle(memory, instance + 0xCC) + FsFieldShared.ReadSingle(memory, instance + 0xC8);
			FsFieldShared.WriteSingle(memory, instance + 0xCC, !(fade >= 0.0) ? (float)fade : 0.0f);
		}
		else
		{
			double fade = (double)FsFieldShared.ReadSingle(memory, instance + 0xCC) - FsFieldShared.ReadSingle(memory, instance + 0xC8);
			FsFieldShared.WriteSingle(memory, instance + 0xCC, fade > -1.0 ? (float)fade : -1.0f);
		}

		host.StepFrame(instance);
	}

	/// <summary>
	/// The 0x00632510 draw (vtable slot 2): when the draw check passes and the fade at +0xCC is above -1.0, draws the sprite model with the
	/// render state off and the fade as the draw color (zero while paused), scaled by the record at +0xD4, then restores the color and flags.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632510)]
	public static void Draw(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		if (!FsFieldShared.DrawCheck(instance, memory, host))
			return;
		float fade = FsFieldShared.ReadSingle(memory, instance + 0xCC);
		if (-1.0f >= fade)
			return;
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		uint flags = memory.ReadUInt32(FlagsGlobal);
		memory.WriteUInt32(SavedFlagsGlobal, flags);
		memory.WriteUInt32(FlagsGlobal, flags | 0x20);
		float alpha = host.QueryPause() == 1 ? 0.0f : fade;
		host.SetColor([alpha, 0.0f, 0.0f, 0.0f]);
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.ScaleByVector(instance + 0xD4);
		host.DrawLightSprite(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
		host.SetColorAt(RestoreColor);
		memory.WriteUInt32(FlagsGlobal, memory.ReadUInt32(SavedFlagsGlobal));
		host.RestoreRenderState();
	}

	/// <summary>The 0x006325F4 loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> with mode 1 and stores it in <see cref="ArchiveGlobal"/> (zero on failure).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006325F4)]
	public static void Load(INativeMemory memory, IFsFieldHost host) => FsFieldShared.Load(ArchiveGlobal, 1, LoaderRecord, memory, host);

	/// <summary>
	/// The 0x00632678 proximity check (thiscall, one float argument, ret 4): 1 when the player in the slot named by the word at
	/// <see cref="PlayerSlotGlobal"/> exists and its squared planar distance from the object is below <paramref name="range"/> (or not
	/// comparable), otherwise 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="range">The squared range as raw float bits.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the player is near, otherwise 0.</returns>
	[Original(0x00632678)]
	public static int IsPlayerNear(uint instance, uint range, INativeMemory memory, IFsFieldHost host)
	{
		uint player = host.FindPlayer(memory.ReadUInt16(PlayerSlotGlobal));
		if (player == 0)
			return 0;
		float distance = host.PlanarDistanceSquared(instance + 0x38, player + 0x38);
		return distance >= FsFieldShared.F(range) ? 0 : 1;
	}
}

/// <summary>The rotating floor (fs_obj_yukakaiten01) field object, vtable <c>0x00B2B3A0</c>.</summary>
public static class FsYukaKaitenObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2B3A0;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C61C8;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C61B8;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F030;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The object size the factory allocates.</summary>
	public const int InstanceSize = 0xD0;

	/// <summary>The 0x006326B8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006326B8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006326DC destructor: stores <see cref="Vtable"/> and runs the field object base destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006326DC)]
	public static void Destroy(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0063272C release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063272C)]
	public static void ReleaseArchive(INativeMemory memory, IFsFieldHost host) => FsFieldShared.Release(ArchiveGlobal, memory, host);

	/// <summary>The 0x0063274C factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x0063274C)]
	public static uint Create(uint spawn, INativeMemory memory, IFsFieldHost host)
	{
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006327C8 constructor (thiscall, two arguments, ret 8): runs the base constructor, stores the vtable and type name, hands the
	/// spawn record to vtable slot 5, takes the model and textures from the archive tables, derives the turn step at +0xCC from the speed
	/// at +0x68 (times 65536 over 360, truncated), stores 0.8 at +0xB8, the motion and its frame count minus one (as an unsigned float)
	/// at +0xBC and +0xB4, 500.0 at +0xC0 and the draw height at +0xC4, and clears the turn angle at +0xC8. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006327C8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFsFieldHost host)
	{
		FsFieldShared.ConstructHead(instance, parent, spawn, Vtable, TypeName, memory, host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		double turn = (double)FsFieldShared.ReadSingle(memory, instance + 0x68) * FsFieldShared.F(0x47800000) / FsFieldShared.F(0x43B40000);
		uint model = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8);
		memory.WriteUInt32(instance + 0x34, model);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + 0xB8, 0x3F4CCCCD);
		memory.WriteUInt32(instance + 0xBC, motion);
		int frames = unchecked((int)memory.ReadUInt32(motion + 4));
		memory.WriteUInt32(instance + 0xC0, 0x43FA0000);
		double correction = frames < 0 ? FsFieldShared.F(0x4F800000) : 0.0;
		FsFieldShared.WriteSingle(memory, instance + 0xB4, (float)((double)frames + correction + FsFieldShared.F(0xBF800000)));
		memory.WriteUInt32(instance + 0xC4, memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14));
		memory.WriteUInt32(instance + 0xCC, unchecked((uint)FloatingPointMath.TruncateToInt32(turn)));
		memory.WriteUInt32(instance + 0xC8, 0);
		return instance;
	}

	/// <summary>The 0x006328E0 update (vtable slot 1): queries the pause state (the result is unused) and advances the turn angle at +0xC8 by the step at +0xCC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006328E0)]
	public static void Update(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		host.QueryPause();
		memory.WriteUInt32(instance + 0xC8, unchecked(memory.ReadUInt32(instance + 0xC8) + memory.ReadUInt32(instance + 0xCC)));
	}

	/// <summary>
	/// The 0x006328F8 draw (vtable slot 2): when the draw check passes, draws the base model under the object's rotations, then the
	/// first child turned by the angle at +0xC8, then with the render state off the grandchild.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006328F8)]
	public static void Draw(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		if (!FsFieldShared.DrawCheck(instance, memory, host))
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + 0x64));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + 0x5C));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		uint model = memory.ReadUInt32(instance + 0x34);
		host.DrawModel(memory.ReadUInt32(model + 4));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0xC8));
		uint child = memory.ReadUInt32(model + 0x2C);
		host.DrawModel(memory.ReadUInt32(child + 4));
		host.DisableRenderState();
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(child + 0x2C) + 4));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>The 0x00632990 loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> with mode 1 and stores it in <see cref="ArchiveGlobal"/> (zero on failure).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632990)]
	public static void Load(INativeMemory memory, IFsFieldHost host) => FsFieldShared.Load(ArchiveGlobal, 1, LoaderRecord, memory, host);
}

/// <summary>The destructor chains of the field entities with vtables from <c>0x00B2BBE0</c> to <c>0x00B2BF28</c> (every function ends in the field entity base destructor).</summary>
public static class FsFieldDestructorChains
{
	/// <summary>The vtable of the base class.</summary>
	public const uint BaseVtable = 0x00B2BBE0;

	/// <summary>The vtable of the class between the base and its subclasses.</summary>
	public const uint MiddleVtable = 0x00B2BC18;

	/// <summary>The 0x00632B0C base destructor: stores <see cref="BaseVtable"/> and runs the field entity base destructor (0x007B4AEC).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632B0C)]
	public static void DestroyBase(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyFieldEntityBase(instance);
	}

	/// <summary>The 0x00632C74 middle destructor: stores <see cref="MiddleVtable"/> and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632C74)]
	public static void DestroyMiddle(uint instance, INativeMemory memory, IFsFieldHost host)
	{
		memory.WriteUInt32(instance, MiddleVtable);
		DestroyBase(instance, memory, host);
	}

	private static void DestroyDerived(uint instance, uint vtable, bool viaMiddle, INativeMemory memory, IFsFieldHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		if (viaMiddle)
			DestroyMiddle(instance, memory, host);
		else
			DestroyBase(instance, memory, host);
	}

	private static void DeletingDestroy(uint instance, uint flags, Action<uint> destroy, IFsFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), destroy, host);

	/// <summary>The 0x00632A14 deleting destructor of the base class.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632A14)]
	public static void DeletingDestroyBase(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyBase(value, memory, host), host);

	/// <summary>The 0x00632A38 deleting destructor of the middle class.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632A38)]
	public static void DeletingDestroyMiddle(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyMiddle(value, memory, host), host);

	/// <summary>The 0x00632A5C deleting destructor of the class with vtable 0x00B2BC60 (its destructor is outside this range).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632A5C)]
	public static void DeletingDestroyVtableB2BC60(uint instance, uint flags, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, host.DestroyVtableB2BC60Class, host);

	/// <summary>The 0x00632A80 deleting destructor of the class with vtable 0x00B2BCC0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632A80)]
	public static void DeletingDestroyVtableB2BCC0(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BCC0(value, memory, host), host);

	/// <summary>The 0x00632AA4 destructor of the class with vtable 0x00B2BCC0: unregisters the entity, releases its colliders and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632AA4)]
	public static void DestroyVtableB2BCC0(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BCC0, false, memory, host);

	/// <summary>The 0x00632B5C deleting destructor of the class with vtable 0x00B2BD68.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632B5C)]
	public static void DeletingDestroyVtableB2BD68(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BD68(value, memory, host), host);

	/// <summary>The 0x00632B80 destructor of the class with vtable 0x00B2BD68: unregisters the entity, releases its colliders and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632B80)]
	public static void DestroyVtableB2BD68(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BD68, false, memory, host);

	/// <summary>The 0x00632BE8 deleting destructor of the class with vtable 0x00B2BE10.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632BE8)]
	public static void DeletingDestroyVtableB2BE10(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BE10(value, memory, host), host);

	/// <summary>The 0x00632C0C destructor of the class with vtable 0x00B2BE10: unregisters the entity, releases its colliders and runs <see cref="DestroyMiddle"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632C0C)]
	public static void DestroyVtableB2BE10(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BE10, true, memory, host);

	/// <summary>The 0x00632CC4 deleting destructor of the class with vtable 0x00B2BEB8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632CC4)]
	public static void DeletingDestroyVtableB2BEB8(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BEB8(value, memory, host), host);

	/// <summary>The 0x00632CE8 destructor of the class with vtable 0x00B2BEB8: unregisters the entity, releases its colliders and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632CE8)]
	public static void DestroyVtableB2BEB8(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BEB8, false, memory, host);

	/// <summary>The 0x00632D50 deleting destructor of the class with vtable 0x00B2BCF8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632D50)]
	public static void DeletingDestroyVtableB2BCF8(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BCF8(value, memory, host), host);

	/// <summary>The 0x00632D74 destructor of the class with vtable 0x00B2BCF8: unregisters the entity, releases its colliders and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632D74)]
	public static void DestroyVtableB2BCF8(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BCF8, false, memory, host);

	/// <summary>The 0x00632DDC deleting destructor of the class with vtable 0x00B2BDA0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632DDC)]
	public static void DeletingDestroyVtableB2BDA0(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BDA0(value, memory, host), host);

	/// <summary>The 0x00632E00 destructor of the class with vtable 0x00B2BDA0: unregisters the entity, releases its colliders and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632E00)]
	public static void DestroyVtableB2BDA0(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BDA0, false, memory, host);

	/// <summary>The 0x00632E68 deleting destructor of the class with vtable 0x00B2BE48.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632E68)]
	public static void DeletingDestroyVtableB2BE48(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BE48(value, memory, host), host);

	/// <summary>The 0x00632E8C destructor of the class with vtable 0x00B2BE48: unregisters the entity, releases its colliders and runs <see cref="DestroyMiddle"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632E8C)]
	public static void DestroyVtableB2BE48(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BE48, true, memory, host);

	/// <summary>The 0x00632EF4 deleting destructor of the class with vtable 0x00B2BEF0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags (bit 0 frees the object).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632EF4)]
	public static void DeletingDestroyVtableB2BEF0(uint instance, uint flags, INativeMemory memory, IFsFieldHost host) =>
		DeletingDestroy(instance, flags, value => DestroyVtableB2BEF0(value, memory, host), host);

	/// <summary>The 0x00632F18 destructor of the class with vtable 0x00B2BEF0: unregisters the entity, releases its colliders and runs <see cref="DestroyBase"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00632F18)]
	public static void DestroyVtableB2BEF0(uint instance, INativeMemory memory, IFsFieldHost host) => DestroyDerived(instance, 0x00B2BEF0, false, memory, host);
}
