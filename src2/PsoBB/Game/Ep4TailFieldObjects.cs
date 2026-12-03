using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the episode 4 bee, crystal, door and desert rock field objects at <c>0x00677034..0x00677FBB</c> (<see cref="Ep4BeeMotionObjects"/>,
/// <see cref="Ep4CrystalFieldObject"/>, <see cref="Ep4DoorFieldObject"/>, <see cref="Ep4DesertRockFieldObject"/>). Matrix operations act on the matrix stack head.
/// </summary>
public interface IEp4TailObjectsHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x006111BC: the destructor of the ambient fade member at +0x348 (thiscall).</summary>
	/// <param name="fade">The fade member's address.</param>
	void DestroyFadeMember(uint fade);

	/// <summary>0x00770660: the field entity base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldBase(uint instance);

	/// <summary>0x00619B10: the field door base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyDoorBase(uint instance);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyMapObject(uint instance);

	/// <summary>0x0064DF84: the part model field object constructor (thiscall, parent and argument, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="argument">The spawn record.</param>
	void ConstructPartModelBase(uint instance, uint parent, uint argument);

	/// <summary>0x00619DF0: the field door constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	void ConstructDoorBase(uint instance, uint parent);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>Calls the function read from vtable slot 5 (thiscall, the spawn record, ret 4).</summary>
	/// <param name="function">The slot's function address.</param>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x007B9A88: applies a collider template (thiscall, template and count, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="template">The collider template.</param>
	/// <param name="count">The entry count.</param>
	void ApplyColliderTemplate(uint instance, uint template, uint count);

	/// <summary>0x007B4F54: registers the object as a field entity (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The new block, or 0.</returns>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the archive loader in place (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="mode">The first argument (1).</param>
	/// <param name="record">The loader record or name.</param>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x004066A8: deletes an archive object (thiscall, flags, ret 4).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion record <paramref name="index"/> of the archive (thiscall on the archive, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The motion index.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>Calls a virtual function with the object in <c>ecx</c> and the given stack arguments (the callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00613244: tells whether the object is in view with a radius margin (thiscall, raw float margin, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="margin">The raw float margin.</param>
	/// <returns>Non-zero when in view.</returns>
	uint IsInView(uint instance, uint margin);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x00830B74: translates the matrix stack head by three raw float values (<c>ecx</c> zero, three stack arguments, ret 12).</summary>
	/// <param name="x">The first value.</param>
	/// <param name="y">The second value.</param>
	/// <param name="z">The third value.</param>
	void TranslateMatrixBy(uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates the matrix stack head around the vertical axis (<c>ecx</c> zero, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082E760: draws a model (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x00830A28: draws a model posed by a motion at a frame (cdecl, three arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082E8E4: installs a draw callback and returns the previous one (cdecl, one argument).</summary>
	/// <param name="callback">The callback address.</param>
	/// <returns>The previous callback.</returns>
	uint SwapDrawCallback(uint callback);

	/// <summary>0x0082DBAC: disables the draw-state option the callback toggles (no arguments).</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the draw-state option the callback toggles (no arguments).</summary>
	void RestoreRenderState();

	/// <summary>0x0050B510: spawns a sprite effect at a position (cdecl, position pointer and sprite number).</summary>
	/// <param name="position">The address of the three-float position.</param>
	/// <param name="sprite">The sprite number.</param>
	void SpawnSpriteEffect(uint position, uint sprite);

	/// <summary>0x00814298: plays a sound at a position (cdecl, four arguments; the last two are zero).</summary>
	/// <param name="sound">The sound number.</param>
	/// <param name="position">The address of the three-float position.</param>
	void PlaySound(uint sound, uint position);

	/// <summary>0x006441F4: constructs a spawn-record effect (thiscall, parent and record, ret 8).</summary>
	/// <param name="effect">The effect object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="record">The 19 words of the spawn record.</param>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x005C9874: applies a position to the object (cdecl, object, position pointer and flag).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The address of the three-float position.</param>
	/// <param name="flag">The flag.</param>
	void ApplyPosition(uint instance, uint position, uint flag);

	/// <summary>0x008003E0: sends a 16-byte message record (thiscall, record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	void SendRecord(ReadOnlySpan<byte> record);

	/// <summary>0x007B52EC: updates the entity's collider state (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void UpdateColliderState(uint instance, uint first, uint second);

	/// <summary>0x008113BC: frees the entity's resources (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void FreeEntityResources(uint instance);
}

/// <summary>Shared float and release helpers of the episode 4 field objects.</summary>
internal static class Ep4TailFields
{
	/// <summary>The bee motion's table of the two floats added to a signed frame count read as unsigned: 0.0 and 4294967296.0.</summary>
	public const uint BeeUnsignedFixTable = 0x0093AC48;

	/// <summary>The door's copy of the same two-float table.</summary>
	public const uint DoorUnsignedFixTable = 0x0093B038;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Releases an archive held by a global: deletes it with flags 1 and clears the global, leaving a zero global alone.</summary>
	public static void ReleaseArchive(uint global, INativeMemory memory, IEp4TailObjectsHost host)
	{
		uint archive = memory.ReadUInt32(global);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(global, 0);
	}

	/// <summary>Constructs an archive loader in a new block (0x440 bytes) and returns it, or 0 when the allocation failed.</summary>
	public static uint ConstructArchive(uint record, IEp4TailObjectsHost host)
	{
		uint archive = host.New(0x440);
		if (archive == 0)
			return 0;
		host.LoadArchive(archive, 1, record);
		return archive;
	}

	/// <summary>The frame count of a motion record (the dword at +4 read as signed, corrected by the table at <paramref name="table"/>) as a double.</summary>
	public static double FrameCount(uint motion, uint table, INativeMemory memory)
	{
		uint count = memory.ReadUInt32(motion + 4);
		return (double)unchecked((int)count) + ReadSingle(memory, table + (count >> 31) * 4);
	}
}

/// <summary>
/// The episode 4 bee objects' shared tail (vtable <c>0x00B36EC0</c>): the motion step and draw, the two bee archives at <c>0x00A8FF38</c> (<c>bm_obj_ep4_bee_a.bml</c>, <c>bm_obj_ep4_bee_b.bml</c>), the nest archive
/// at <c>0x00A8FF40</c> and the tuning floats at <c>0x00A8FF2C..0x00A8FF34</c>.
/// </summary>
public static class Ep4BeeMotionObjects
{
	/// <summary>The first bee archive global (two consecutive archive globals).</summary>
	public const uint BeeArchivesGlobal = 0x00A8FF38;

	/// <summary>The nest archive global.</summary>
	public const uint NestArchiveGlobal = 0x00A8FF40;

	/// <summary>The loader record names of the two bee archives (a table of two string addresses).</summary>
	public const uint BeeArchiveNames = 0x009C9CA4;

	/// <summary>The loader record of the nest archive.</summary>
	public const uint NestArchiveRecord = 0x009C9C3C;

	/// <summary>The offset of the motion frame float.</summary>
	public const uint FrameOffset = 0xC0;

	/// <summary>The offset of the motion end frame float.</summary>
	public const uint EndFrameOffset = 0xC4;

	/// <summary>The offset of the motion speed float.</summary>
	public const uint SpeedOffset = 0xC8;

	/// <summary>The offset of the motion record.</summary>
	public const uint MotionOffset = 0xF8;

	/// <summary>The offset of the word set to 1 when the motion restarts.</summary>
	public const uint RestartedOffset = 0x32E;

	/// <summary>The offset of the bee archive number (0 or 1).</summary>
	public const uint ArchiveNumberOffset = 0x33C;

	/// <summary>
	/// The <c>0x00677034</c> motion restart: once frame + speed (+0xC0, +0xC8) is no longer below the end frame (+0xC4), sets the restarted word (+0x32E), takes motion 1 of the archive numbered at +0x33C, and resets the frame to 0,
	/// the speed to 1.0 and the end frame to the motion's frame count.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677034)]
	public static void RestartMotionAtEnd(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double sum = (double)Ep4TailFields.ReadSingle(memory, instance + FrameOffset) + Ep4TailFields.ReadSingle(memory, instance + SpeedOffset);
		if (!(sum >= Ep4TailFields.ReadSingle(memory, instance + EndFrameOffset)))
			return;
		uint archive = memory.ReadUInt32(BeeArchivesGlobal + memory.ReadUInt32(instance + ArchiveNumberOffset) * 4);
		memory.WriteUInt16(instance + RestartedOffset, 1);
		uint motion = host.GetArchiveMotion(archive, 1);
		memory.WriteUInt32(instance + FrameOffset, 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		memory.WriteUInt32(instance + SpeedOffset, 0x3F800000);
		Ep4TailFields.WriteSingle(memory, instance + EndFrameOffset, (float)Ep4TailFields.FrameCount(motion, Ep4TailFields.BeeUnsignedFixTable, memory));
	}

	/// <summary>The <c>0x006770A0</c> draw (vtable slot 2): pushes the matrix stack, moves and turns it to the object, binds its textures and draws the model posed by the motion at the frame.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006770A0)]
	public static void Draw(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + MotionOffset), memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
	}

	/// <summary>The <c>0x006770E0</c> release: deletes each of the two bee archives (flags 1) and clears its global; a zero global is left alone.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006770E0)]
	public static void ReleaseBeeArchives(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint index = 0; index < 2; index++)
			Ep4TailFields.ReleaseArchive(BeeArchivesGlobal + index * 4, memory, host);
	}

	/// <summary>The <c>0x0067710C</c> initializer: stores the bee tuning floats 1.0 (+0x00A8FF2C), 8.0 (+0x00A8FF30) and 1.5 (+0x00A8FF34).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067710C)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A8FF2C, 0x3F800000);
		memory.WriteUInt32(0x00A8FF30, 0x41000000);
		memory.WriteUInt32(0x00A8FF34, 0x3FC00000);
	}

	/// <summary>The <c>0x0067712C</c> loader: constructs the two bee archives from the names in <see cref="BeeArchiveNames"/> and stores each (zero when its allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067712C)]
	public static void LoadBeeArchives(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint index = 0; index < 2; index++)
		{
			uint archive = host.New(0x440);
			if (archive != 0)
				host.LoadArchive(archive, 1, memory.ReadUInt32(BeeArchiveNames + index * 4));
			memory.WriteUInt32(BeeArchivesGlobal + index * 4, archive);
		}
	}

	/// <summary>The <c>0x006771DC</c> loader: constructs the nest archive from <see cref="NestArchiveRecord"/> and stores it (zero when the allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006771DC)]
	public static void LoadNestArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(NestArchiveGlobal, Ep4TailFields.ConstructArchive(NestArchiveRecord, host));
	}
}

/// <summary>The episode 4 crystal field object (vtable <c>0x00B37100</c>, 0x374 bytes) on the part model field object base, with its archive at <c>0x00A8FF4C</c> (<c>bm_obj_ep4_crystal.bml</c>).</summary>
public static class Ep4CrystalFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37100;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x374;

	/// <summary>The base class vtable the destructor stores last.</summary>
	public const uint BaseVtable = 0x00B25C20;

	/// <summary>The global holding the crystal archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FF4C;

	/// <summary>The global the factory passes as the parent task list.</summary>
	public const uint ParentGlobal = 0x00ACA34C;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9CE4;

	/// <summary>The collider template of the constructor (one entry).</summary>
	public const uint ColliderTemplate = 0x009C9CE8;

	/// <summary>The loader record of the crystal archive.</summary>
	public const uint ArchiveRecord = 0x009C9CD4;

	/// <summary>The float 6.0 added to the height in the constructor.</summary>
	public const uint HeightOffsetGlobal = 0x009C9CEC;

	/// <summary>The three break effect spawn records (76 bytes each).</summary>
	public const uint EffectTemplates = 0x0093AEE0;

	/// <summary>The three float thresholds of <see cref="SelectLevel"/> (3.0, 2.0 and 1.0).</summary>
	public const uint LevelThresholds = 0x0093AFC4;

	/// <summary>The offset of the restarted word the draw checks.</summary>
	public const uint HiddenOffset = 0x32E;

	/// <summary>The offset of the level selected from the float at +0x68.</summary>
	public const uint LevelOffset = 0x370;

	/// <summary>The <c>0x00677260</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677260)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The <c>0x00677284</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>), stores the base vtable, destroys the fade member at +0x348 and
	/// runs the field entity base destructor (<c>0x00770660</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677284)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyFadeMember(instance + 0x348);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The <c>0x0067730C</c> draw (vtable slot 3 of the <c>0x00B37240</c> table): when the model (+0x34) is set and the word at +0x32E is not 1, moves and turns the matrix stack to the object, binds its textures and draws the model.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067730C)]
	public static void Draw(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint model = memory.ReadUInt32(instance + 0x34);
		if (model == 0 || unchecked((short)memory.ReadUInt16(instance + HiddenOffset)) == 1)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00677354</c> message handler (vtable slot 4, ret 8): for a message whose word is 1, a non-zero <paramref name="flag"/> runs vtable slot 0x144 and then acts on the level at +0x370 (1 and 2 apply the position, 3 sends a 16-byte record);
	/// it then updates the collider state, frees the entity resources, sets the word at +0x32E to 1 and sets bit 0 of the word at +8.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="message">The address of the message record.</param>
	/// <param name="flag">The flag argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677354)]
	public static void HandleMessage(uint instance, uint message, uint flag, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((short)memory.ReadUInt16(message)) != 1)
			return;
		if (flag != 0)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x144), []);
			uint level = memory.ReadUInt32(instance + LevelOffset);
			if (level == 1)
			{
				host.ApplyPosition(instance, instance + 0x38, 1);
			}
			else if (level == 2)
			{
				host.ApplyPosition(instance, instance + 0x38, 0);
			}
			else if (level == 3)
			{
				Span<byte> record = stackalloc byte[16];
				record[0] = 0x67;
				record[1] = 4;
				System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + 0x1C));
				System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(0x00AAFCA0));
				System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(record[8..], memory.ReadUInt32(instance + 0x84));
				System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(record[12..], memory.ReadUInt32(0x00A9C4F4));
				host.SendRecord(record);
			}
		}
		host.UpdateColliderState(instance, 0, 1);
		host.FreeEntityResources(instance);
		memory.WriteUInt16(instance + HiddenOffset, 1);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The <c>0x00677424</c> break effects (vtable slot 0x144 of the crystal, run by the message handler): copies the three 76-byte spawn records of <see cref="EffectTemplates"/>, fills each with the object's position, the model and the texture list of archive entry 0, 1 and 2,
	/// constructs an effect for each (<c>0x006441F4</c>), then spawns sprite effects 0x45 and 0x46 and plays sound 0x94 at the position (+0x38).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677424)]
	public static void SpawnBreakEffects(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint[] records = new uint[57];
		for (uint word = 0; word < records.Length; word++)
			records[word] = memory.ReadUInt32(EffectTemplates + word * 4);
		for (uint entry = 0; entry < 3; entry++)
		{
			int record = (int)entry * 19;
			uint x = memory.ReadUInt32(instance + 0x38);
			uint y = memory.ReadUInt32(instance + 0x3C);
			uint z = memory.ReadUInt32(instance + 0x40);
			records[record + 3] = x;
			records[record + 4] = y;
			records[record + 5] = z;
			records[record + 14] = y;
			records[record + 16] = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entry);
			records[record + 17] = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), entry);
		}
		for (int entry = 0; entry < 3; entry++)
		{
			uint effect = host.Allocate(0x234);
			if (effect != 0)
				host.ConstructEffect(effect, memory.ReadUInt32(ParentGlobal), records.AsSpan(entry * 19, 19));
		}
		host.SpawnSpriteEffect(instance + 0x38, 0x45);
		host.SpawnSpriteEffect(instance + 0x38, 0x46);
		host.PlaySound(0x94, instance + 0x38);
	}

	/// <summary>The <c>0x006775F0</c> release: deletes the crystal archive (flags 1) and clears its global; a zero global is left alone.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006775F0)]
	public static void ReleaseArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Ep4TailFields.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>The <c>0x00677610</c> factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00677610)]
	public static uint Create(uint spawn, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0067768C</c> constructor (thiscall, parent and spawn record, ret 8): runs the part model base constructor, stores <see cref="Vtable"/> and the descriptor, binds the model and the level, applies the collider template and registers the entity,
	/// then copies the position and sets the heights at +0x78 and +0x304 to the height plus 6.0 and the word at +0x364 to 1000.0. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067768C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPartModelBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		BindModel(instance, memory, host);
		SelectLevel(instance, memory);
		host.ApplyColliderTemplate(instance, ColliderTemplate, 1);
		host.RegisterEntity(instance);
		uint z = memory.ReadUInt32(instance + 0x40);
		uint x = memory.ReadUInt32(instance + 0x38);
		float raised = (float)((double)Ep4TailFields.ReadSingle(memory, instance + 0x3C) + Ep4TailFields.ReadSingle(memory, HeightOffsetGlobal));
		Ep4TailFields.WriteSingle(memory, instance + 0x304, raised);
		Ep4TailFields.WriteSingle(memory, instance + 0x78, raised);
		memory.WriteUInt32(instance + 0x308, z);
		memory.WriteUInt32(instance + 0x300, x);
		memory.WriteUInt32(instance + 0x74, x);
		memory.WriteUInt32(instance + 0x7C, z);
		memory.WriteUInt32(instance + 0x364, 0x447A0000);
		return instance;
	}

	/// <summary>The <c>0x00677748</c> binding: stores the model (+0x34) and the texture list (+0x24) of archive entry 3.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677748)]
	public static void BindModel(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 3));
	}

	/// <summary>
	/// The <c>0x00677770</c> level selection: stores 0 at +0x370 when the float at +0x68 is below (or not comparable with) the first threshold, otherwise 1, 2 or 3 by the second and third thresholds
	/// (<see cref="LevelThresholds"/> holds 3.0, 2.0 and 1.0 at +0, +4 and +8).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00677770)]
	public static void SelectLevel(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float value = Ep4TailFields.ReadSingle(memory, instance + 0x68);
		uint level;
		if (!(value >= Ep4TailFields.ReadSingle(memory, LevelThresholds + 8)))
			level = 0;
		else if (Ep4TailFields.ReadSingle(memory, LevelThresholds + 4) > value)
			level = 1;
		else if (Ep4TailFields.ReadSingle(memory, LevelThresholds) > value)
			level = 2;
		else
			level = 3;
		memory.WriteUInt32(instance + LevelOffset, level);
	}

	/// <summary>The <c>0x006777F8</c> loader: constructs the crystal archive from <see cref="ArchiveRecord"/> and stores it (zero when the allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006777F8)]
	public static void LoadArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(ArchiveGlobal, Ep4TailFields.ConstructArchive(ArchiveRecord, host));
	}
}

/// <summary>The episode 4 door field object (vtable <c>0x00B37300</c>, 0xD4 bytes) on the field door base, with its archive at <c>0x00A8FF64</c> (<c>bm_obj_ep4_door.bml</c>).</summary>
public static class Ep4DoorFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37300;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD4;

	/// <summary>The global holding the door archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FF64;

	/// <summary>The global the factory passes as the parent task list.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9D34;

	/// <summary>The collider template of the constructor (one entry).</summary>
	public const uint ColliderTemplate = 0x009C9D38;

	/// <summary>The loader record of the door archive.</summary>
	public const uint ArchiveRecord = 0x009C9D24;

	/// <summary>The vtable slot 5 address the constructor calls with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B37314;

	/// <summary>The counter of the draw callback.</summary>
	public const uint CallbackCounterGlobal = 0x00A8FF58;

	/// <summary>The node whose flags the draw toggles when the door is latched (second, <c>0x00A8FF5C</c> the first).</summary>
	public const uint SecondNodeGlobal = 0x00A8FF60;

	/// <summary>The first node whose flags the draw toggles.</summary>
	public const uint FirstNodeGlobal = 0x00A8FF5C;

	/// <summary>The address of the draw callback (<see cref="DrawCallback"/>).</summary>
	public const uint CallbackAddress = 0x00677908;

	/// <summary>The <c>0x0067787C</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067787C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x006778A0</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs the field door base destructor (<c>0x00619B10</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006778A0)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	/// <summary>
	/// The <c>0x00677908</c> draw callback (cdecl, two stack arguments, the second is the flag): counts calls in <see cref="CallbackCounterGlobal"/>; while the count is 2 to 5 a zero flag disables the render state and returns without counting
	/// and a non-zero flag restores it first; the count is then incremented (outside 2 to 5 only for a non-zero flag).
	/// </summary>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677908)]
	public static void DrawCallback(uint flag, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)memory.ReadUInt32(CallbackCounterGlobal));
		if (count >= 2 && count <= 5)
		{
			if (flag == 0)
			{
				host.DisableRenderState();
				return;
			}
			host.RestoreRenderState();
			count = unchecked((int)memory.ReadUInt32(CallbackCounterGlobal));
		}
		else if (flag == 0)
		{
			return;
		}
		memory.WriteUInt32(CallbackCounterGlobal, unchecked((uint)(count + 1)));
	}

	/// <summary>
	/// The <c>0x00677944</c> draw (vtable slot 2): runs the in-view virtual (slot 9, the floats at +0xC0 and +0xC4) and the view check with margin 30.0, and unless the state at +0xAC is 2 draws the model in the stack: translated by (0, -1.52, 0) and to the object,
	/// turned, with the textures bound and the render-state flags of the two nodes set by bit 0 of +0xD0, under <see cref="DrawCallback"/>; state 0 draws the model plainly and any other state draws it posed by the motion (+0xBC) at the frame (+0xB0).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677944)]
	public static void Draw(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint visible = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]);
		if (visible == 0)
			return;
		if (host.IsInView(instance, 0x41F00000) == 0)
			return;
		if (memory.ReadUInt32(instance + 0xAC) == 2)
			return;
		host.PushMatrix();
		host.TranslateMatrixBy(0, 0xBFC28F5C, 0);
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		bool latched = (memory.ReadUInt32(instance + 0xD0) & 1) != 0;
		SetNodeFlag(memory.ReadUInt32(SecondNodeGlobal), latched, memory);
		SetNodeFlag(memory.ReadUInt32(memory.ReadUInt32(SecondNodeGlobal) + 0x30), latched, memory);
		SetNodeFlag(memory.ReadUInt32(FirstNodeGlobal), !latched, memory);
		SetNodeFlag(memory.ReadUInt32(memory.ReadUInt32(FirstNodeGlobal) + 0x30), !latched, memory);
		uint previous = host.SwapDrawCallback(CallbackAddress);
		uint state = memory.ReadUInt32(instance + 0xAC);
		memory.WriteUInt32(CallbackCounterGlobal, 0);
		if (state == 0)
			host.DrawModel(memory.ReadUInt32(instance + 0x34));
		else
			host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB0));
		host.SwapDrawCallback(previous);
		host.PopMatrix();
	}

	private static void SetNodeFlag(uint node, bool set, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(node);
		memory.WriteUInt32(node, set ? flags | 8 : flags & 0xFFFFFFF7);
	}

	/// <summary>The <c>0x00677A60</c> release: deletes the door archive (flags 1) and clears its global; a zero global is left alone.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677A60)]
	public static void ReleaseArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Ep4TailFields.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>The <c>0x00677A80</c> factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00677A80)]
	public static uint Create(uint spawn, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x00677AFC</c> constructor (thiscall, parent and spawn record, ret 8): runs the field door base constructor, stores <see cref="Vtable"/> and the descriptor and passes the spawn record to vtable slot 5. With an archive it takes the model (+0x34),
	/// the texture list (+0x24) and the motion (+0xBC) of entry 0 and stores the motion's last frame (+0xB4) and its duration in units of 30 frames (+0xB8). It then applies the collider template, registers the entity, runs vtable slot 17, and scales the floats
	/// at +0xC0 by 2.0 and +0xC4 by 1/3. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00677AFC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructDoorBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, 0));
			memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
			uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
			memory.WriteUInt32(instance + 0xBC, motion);
			double last = Ep4TailFields.FrameCount(motion, Ep4TailFields.DoorUnsignedFixTable, memory) + Ep4TailFields.ReadSingle(memory, 0x0093B04C);
			Ep4TailFields.WriteSingle(memory, instance + 0xB4, (float)last);
			Ep4TailFields.WriteSingle(memory, instance + 0xB8, (float)(last / Ep4TailFields.ReadSingle(memory, 0x0093B048)));
		}
		host.ApplyColliderTemplate(instance, ColliderTemplate, 1);
		host.RegisterEntity(instance);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x44), []);
		double scaled = (double)Ep4TailFields.ReadSingle(memory, instance + 0xC0) * Ep4TailFields.ReadSingle(memory, 0x0093B044);
		double divided = (double)Ep4TailFields.ReadSingle(memory, instance + 0xC4) / Ep4TailFields.ReadSingle(memory, 0x0093B040);
		Ep4TailFields.WriteSingle(memory, instance + 0xC0, (float)scaled);
		Ep4TailFields.WriteSingle(memory, instance + 0xC4, (float)divided);
		return instance;
	}

	/// <summary>
	/// The <c>0x00677C1C</c> loader: constructs the door archive from <see cref="ArchiveRecord"/> and stores it (zero when the allocation failed). With an archive it follows the node chain of its model 0
	/// (+0x2C, +0x30, +0x2C) and stores the node reached in <see cref="SecondNodeGlobal"/> and that node's word +0x2C in <see cref="FirstNodeGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677C1C)]
	public static void LoadArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = Ep4TailFields.ConstructArchive(ArchiveRecord, host);
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive == 0)
			return;
		uint model = host.GetArchiveModel(archive, 0);
		uint node = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 0x30) + 0x2C);
		memory.WriteUInt32(SecondNodeGlobal, node);
		memory.WriteUInt32(FirstNodeGlobal, memory.ReadUInt32(node + 0x2C));
	}
}

/// <summary>The episode 4 desert rock field object (vtable <c>0x00B37400</c>, 0xC8 bytes) on the animated map object base, with its archive at <c>0x00A8FF6C</c> (<c>bm_obj_ep4_iwa_desert.bml</c>).</summary>
public static class Ep4DesertRockFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37400;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xC8;

	/// <summary>The global holding the rock archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FF6C;

	/// <summary>The global the factory passes as the parent task list.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9E24;

	/// <summary>The collider templates, 44 bytes each, indexed by the kind at +0x84.</summary>
	public const uint ColliderTemplates = 0x009C9D80;

	/// <summary>The loader record of the rock archive.</summary>
	public const uint ArchiveRecord = 0x009C9E14;

	/// <summary>The float 1.5 the draw scales the radius at the pointer at +0xA4 by.</summary>
	public const uint RadiusScaleGlobal = 0x0093B0A0;

	/// <summary>The vtable slot 5 address the constructor calls with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B37414;

	/// <summary>The <c>0x00677CD0</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677CD0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x00677CF4</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs the animated map object destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677CF4)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMapObject(instance);
	}

	/// <summary>
	/// The <c>0x00677D5C</c> draw (vtable slot 2): reads the float at +0xC of the record at +0xA4 times 1.5 (also when the model at +0x34 is not set, where the original reads it and drops it) and, with a model, runs the in-view virtual (slot 9, 100.0 and the product)
	/// and draws the model at the object's position when it returns non-zero.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677D5C)]
	public static void Draw(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float radius = (float)((double)Ep4TailFields.ReadSingle(memory, memory.ReadUInt32(instance + 0xA4) + 0xC) * Ep4TailFields.ReadSingle(memory, RadiusScaleGlobal));
		if (memory.ReadUInt32(instance + 0x34) == 0)
			return;
		uint visible = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43C80000, BitConverter.SingleToUInt32Bits(radius)]);
		if (visible == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
	}

	/// <summary>The <c>0x00677DC4</c> release: deletes the rock archive (flags 1) and clears its global; a zero global is left alone.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677DC4)]
	public static void ReleaseArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Ep4TailFields.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>The <c>0x00677DE4</c> factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00677DE4)]
	public static uint Create(uint spawn, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x00677E60</c> constructor (thiscall, parent and spawn record, ret 8): runs the animated map object constructor, stores <see cref="Vtable"/> and the descriptor, passes the spawn record to vtable slot 5, applies the collider template of the kind
	/// at +0x84 (44 bytes each from <see cref="ColliderTemplates"/>), registers the entity and binds the model. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00677E60)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		host.ApplyColliderTemplate(instance, unchecked(ColliderTemplates + memory.ReadUInt32(instance + 0x84) * 44), 1);
		host.RegisterEntity(instance);
		BindModel(instance, memory, host);
		return instance;
	}

	/// <summary>The <c>0x00677F08</c> binding: stores the model (+0x34) and the texture list (+0x24) of the archive entry numbered by the kind at +0x84.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677F08)]
	public static void BindModel(uint instance, INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
	}

	/// <summary>The <c>0x00677F38</c> loader: constructs the rock archive from <see cref="ArchiveRecord"/> and stores it (zero when the allocation failed).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00677F38)]
	public static void LoadArchive(INativeMemory memory, IEp4TailObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(ArchiveGlobal, Ep4TailFields.ConstructArchive(ArchiveRecord, host));
	}
}
