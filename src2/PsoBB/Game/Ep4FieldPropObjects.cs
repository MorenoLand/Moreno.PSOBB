using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the Episode 4 field props at <c>0x00679ED8..0x0067ABF8</c> (<see cref="Ep4StalactiteFieldObject"/>, <see cref="Ep4SeaLilyFieldObject"/>,
/// <see cref="Ep4KogomiFieldObject"/> and <see cref="Ep4PlayerNameShowObject"/>). Floats cross the interface as raw dwords.
/// </summary>
public interface IEp4FieldPropHost : INativeObjectHost
{
	/// <summary>0x006132E4: the field object base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x006131F4: the field object base destructor (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>0x00770748: the task entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructTaskEntity(uint instance, uint parent);

	/// <summary>0x007BA1F0: the task entity base destructor (thiscall).</summary>
	void DestroyTaskEntity(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments in parameter order; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x008113BC: raises the changed bit of the record at +0x80 of the object (cdecl, one argument); the result is ignored.</summary>
	void MarkRecordChanged(uint instance);

	/// <summary>0x00679B70: runs the stalactite break effects (thiscall).</summary>
	void RunStalactiteBreakEffects(uint instance);

	/// <summary>
	/// 0x007B4C58: snaps the three-float position to the floor below it (thiscall, position and normal pointers, ret 8); the result is ignored. The host may rewrite
	/// <paramref name="position"/>, which stands for the caller's stack vector.
	/// </summary>
	void SnapToFloor(uint instance, Span<uint> position, uint normal);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007127B0: releases the effect handle held at +0x194 (thiscall).</summary>
	void ReleaseEffectHandle(uint effect);

	/// <summary>0x008587A5: the C runtime random number, 0..32767 (cdecl).</summary>
	uint Random();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three raw float words (matrix in <c>ecx</c>, ret 12); a null matrix means the stack head.</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0083046C: draws a model with a motion at a frame (cdecl, three arguments).</summary>
	void DrawModelWithMotion(uint model, uint motion, uint frame);

	/// <summary>0x008304E0: draws a model with a draw mode, a motion and a frame (cdecl, four arguments).</summary>
	void DrawModelWithMotionMode(uint model, uint mode, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x00451EE4: draws the icon of the player in slot <paramref name="slot"/> (cdecl, four arguments).</summary>
	void DrawPlayerIcon(uint slot, uint model, uint mode, uint scale);

	/// <summary>0x007A93D8: enters the text draw state.</summary>
	void BeginTextDraw();

	/// <summary>0x007A9318: leaves the text draw state.</summary>
	void EndTextDraw();

	/// <summary>0x007AC344: the pixel width of a text (cdecl, one pointer).</summary>
	uint GetTextWidth(uint text);

	/// <summary>0x007AC150: draws a text at a position (cdecl, five arguments: x, y, text, color, depth).</summary>
	void DrawText(uint x, uint y, uint text, uint color, uint depth);

	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when the slot is empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x004D31F4: switches the camera mode (cdecl, one argument).</summary>
	void SwitchCameraMode(uint mode);

	/// <summary>
	/// 0x004D3374: applies a camera override request (cdecl, a pointer to the caller's 0x34-byte stack record). The caller sets only the dwords at +0x14 and
	/// +0x1C..+0x30; they cross here in that order.
	/// </summary>
	void ApplyCameraOverride(ReadOnlySpan<uint> fields);

	/// <summary>0x004D3250: restores the default camera target and mode.</summary>
	void RestoreDefaultCamera();

	/// <summary>0x0067ABF8: the constructor of the player name show object (thiscall, one argument, ret 4).</summary>
	void ConstructPlayerNameShow(uint instance, uint argument);
}

/// <summary>Shared pieces of the Episode 4 field props.</summary>
internal static class Ep4FieldPropShared
{
	internal static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	internal static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	internal static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The common loader: allocates the archive, constructs it from the record (mode 1) when allocated and stores it (zero on failure) in the global.</summary>
	internal static void Load(uint global, uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, record);
		memory.WriteUInt32(global, archive);
	}

	/// <summary>The common release: deletes the archive in the global (when set) and clears the global.</summary>
	internal static void Release(uint global, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint archive = memory.ReadUInt32(global);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(global, 0);
	}

	/// <summary>The common constructor head: base constructor, vtable, descriptor and the spawn slot call.</summary>
	internal static void ConstructHead(uint instance, uint parent, uint record, uint vtable, uint descriptor, INativeMemory memory, IEp4FieldPropHost host)
	{
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(descriptor));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x14), [record]);
	}

	/// <summary>The draw range check of vtable slot 9 with the range pair 400.0 and 20.0.</summary>
	internal static bool DrawCheck(uint instance, INativeMemory memory, IEp4FieldPropHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43C80000, 0x41A00000]) != 0;

	/// <summary>The unsigned-corrected conversion of the archive motion's frame count (+4) plus -1.0, as the constructors derive the frame length.</summary>
	internal static float FrameLength(uint motion, uint correctionTable, uint constant, INativeMemory memory)
	{
		uint frames = memory.ReadUInt32(motion + 4);
		double value = (double)unchecked((int)frames);
		value += F(memory.ReadUInt32(correctionTable + (frames >> 31) * 4));
		value += F(memory.ReadUInt32(constant));
		return (float)value;
	}
}

/// <summary>The Episode 4 stalactite prop (<c>bm_obj_ep4_syounyuuseki</c>, vtable <c>0x00B37C00</c>): the break handler, constructor and archive loading.</summary>
public static class Ep4StalactiteFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37C00;

	/// <summary>The vtable slot 5 the constructor passes the spawn record to.</summary>
	public const uint SpawnSlotAddress = 0x00B37C14;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9FB4;

	/// <summary>The model archive of the prop.</summary>
	public const uint ArchiveGlobal = 0x00A8FFD0;

	/// <summary>The parent task global the factory passes to the constructor.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The loader record of the archive.</summary>
	public const uint LoaderRecord = 0x009C9FA4;

	/// <summary>The collider template the constructor initializes the colliders from.</summary>
	public const uint ColliderTable = 0x009C9FB8;

	/// <summary>The three default parameter globals set to 1.0, 8.0 and 1.5.</summary>
	public const uint DefaultsBase = 0x00A8FFC4;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x344;

	/// <summary>The 0x00679ED8 state record handler (vtable slot 4, ret 8): breaks the stalactite when the record's state word is 1.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The record whose first word is the state.</param>
	/// <param name="flag">The second argument, passed on to <see cref="Break"/>.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679ED8)]
	public static void ApplyStateRecord(uint instance, uint record, uint flag, INativeMemory memory, IEp4FieldPropHost host)
	{
		if (unchecked((short)memory.ReadUInt16(record)) == 1)
			Break(instance, flag, memory, host);
	}

	/// <summary>
	/// The 0x00679EF4 break (thiscall, one argument, ret 4): clears bit 0 of the flags of collider 0, marks the record changed, sets the state word (+0x32E) to 2, marks
	/// the object for release (+8 bit 0) and, when <paramref name="runEffects"/> is nonzero, runs the break effects.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="runEffects">Nonzero to run the break effects.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679EF4)]
	public static void Break(uint instance, uint runEffects, INativeMemory memory, IEp4FieldPropHost host)
	{
		host.ClearColliderFlags(instance, 0, 1);
		host.MarkRecordChanged(instance);
		ushort word = memory.ReadUInt16(instance + 8);
		memory.WriteUInt16(instance + 0x32E, 2);
		memory.WriteUInt16(instance + 8, (ushort)(word | 1));
		if (runEffects != 0)
			host.RunStalactiteBreakEffects(instance);
	}

	/// <summary>The 0x00679F38 release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679F38)]
	public static void ReleaseArchive(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Release(ArchiveGlobal, memory, host);

	/// <summary>The 0x00679F58 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x00679F58)]
	public static uint Create(uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), record, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00679FD4 constructor (thiscall, parent and spawn record, ret 8): runs the task entity base constructor, stores the vtable and descriptor, hands the record to
	/// slot 5, sets up the colliders, flags collider 0 (0x1F00), registers the entity, takes the model and textures, clears the state (+0x32E, +0x33C), snaps the position
	/// (+0x38..+0x40) to the floor and stores the height it dropped (+0x3C minus the snapped height) at +0x340. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00679FD4)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		host.ConstructTaskEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [record]);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.SetColliderFlags(instance, 0, 0x1F00);
		host.RegisterFieldEntity(instance);
		TakeArchiveModel(instance, memory, host);
		Span<uint> position = [memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40)];
		memory.WriteUInt16(instance + 0x32E, 0);
		memory.WriteUInt32(instance + 0x33C, 0);
		host.SnapToFloor(instance, position, 0);
		Ep4FieldPropShared.WriteSingle(memory, instance + 0x340,
			(float)((double)Ep4FieldPropShared.ReadSingle(memory, instance + 0x3C) - Ep4FieldPropShared.F(position[1])));
		return instance;
	}

	/// <summary>The 0x0067A0B4 model setup (thiscall): takes the model (+0x34) and texture list (+0x24) of archive entry 3.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A0B4)]
	public static void TakeArchiveModel(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 3));
	}

	/// <summary>The 0x0067A0DC defaults initializer: sets the three parameter globals from <see cref="DefaultsBase"/> to 1.0, 8.0 and 1.5.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067A0DC)]
	public static void SetDefaults(INativeMemory memory)
	{
		memory.WriteUInt32(DefaultsBase, 0x3F800000);
		memory.WriteUInt32(DefaultsBase + 4, 0x41000000);
		memory.WriteUInt32(DefaultsBase + 8, 0x3FC00000);
	}

	/// <summary>The 0x0067A0FC loader: allocates the archive, constructs it from <see cref="LoaderRecord"/> when allocated and stores it (zero on failure) in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A0FC)]
	public static void Load(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Load(ArchiveGlobal, LoaderRecord, memory, host);
}

/// <summary>The Episode 4 sea lily prop (<c>bm_obj_ep4_umiyuri</c>, vtable <c>0x00B37E00</c>): destructors, draw, constructor and archive loading.</summary>
public static class Ep4SeaLilyFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37E00;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009CA004;

	/// <summary>The model archive of the prop.</summary>
	public const uint ArchiveGlobal = 0x00A8FFDC;

	/// <summary>The parent task global the factory passes to the constructor.</summary>
	public const uint ParentGlobal = 0x00ACA34C;

	/// <summary>The loader record of the archive.</summary>
	public const uint LoaderRecord = 0x009C9FF4;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xC8;

	/// <summary>The 0x0067A180 deleting destructor (thiscall, flags, ret 4): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A180)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IEp4FieldPropHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0067A1A4 destructor: stores <see cref="Vtable"/> and runs the field object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A1A4)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0067A1F4 draw: when the draw range check (400.0, 20.0) passes, draws the model with its textures and motion at the object's position.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A1F4)]
	public static void Draw(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		if (!Ep4FieldPropShared.DrawCheck(instance, memory, host))
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModelWithMotion(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB0));
		host.PopMatrix();
	}

	/// <summary>The 0x0067A244 release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A244)]
	public static void ReleaseArchive(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Release(ArchiveGlobal, memory, host);

	/// <summary>The 0x0067A264 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x0067A264)]
	public static uint Create(uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), record, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0067A2E0 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor, hands the record to slot 5, takes
	/// the model, textures and motion of archive entry 0, sets the frame (+0xB0) to its default 1.0 at +0xB8 and derives the frame length (+0xB4) from the motion's
	/// frame count. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067A2E0)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		Ep4FieldPropShared.ConstructHead(instance, parent, record, Vtable, DescriptorGlobal, memory, host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(archive, 0));
		uint motion = host.GetArchiveMotion(archive, 0);
		memory.WriteUInt32(instance + 0xBC, motion);
		memory.WriteUInt32(instance + 0xB8, 0x3F800000);
		Ep4FieldPropShared.WriteSingle(memory, instance + 0xB4, Ep4FieldPropShared.FrameLength(motion, 0x0093B790, 0x0093B798, memory));
		return instance;
	}

	/// <summary>The 0x0067A3B0 loader: allocates the archive, constructs it from <see cref="LoaderRecord"/> when allocated and stores it (zero on failure) in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A3B0)]
	public static void Load(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Load(ArchiveGlobal, LoaderRecord, memory, host);
}

/// <summary>The Episode 4 kogomi prop (<c>bm_obj_ep4_kogomi</c>, vtable <c>0x00B37ED0</c>): destructors, draw, constructor and archive loading.</summary>
public static class Ep4KogomiFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37ED0;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009CA02C;

	/// <summary>The model archive of the prop.</summary>
	public const uint ArchiveGlobal = 0x00A8FFE4;

	/// <summary>The parent task global the factory passes to the constructor.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The loader record of the archive.</summary>
	public const uint LoaderRecord = 0x009CA01C;

	/// <summary>The collider template the constructor initializes the colliders from.</summary>
	public const uint ColliderTable = 0x009CA030;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xC8;

	/// <summary>The 0x0067A434 deleting destructor (thiscall, flags, ret 4): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A434)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IEp4FieldPropHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0067A458 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the field object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A458)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0067A4C0 draw: when the draw range check (400.0, 20.0) passes, draws the model at the object's position, angle and scale.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A4C0)]
	public static void Draw(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		if (!Ep4FieldPropShared.DrawCheck(instance, memory, host))
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.ScaleMatrix(0, memory.ReadUInt32(instance + 0x68), memory.ReadUInt32(instance + 0x6C), memory.ReadUInt32(instance + 0x68));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModelWithMotionMode(memory.ReadUInt32(instance + 0x34), 0, memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB0));
		host.PopMatrix();
	}

	/// <summary>The 0x0067A528 release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A528)]
	public static void ReleaseArchive(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Release(ArchiveGlobal, memory, host);

	/// <summary>The 0x0067A548 factory (cdecl, one argument): allocates the object, constructs it under the parent task global and returns it, or zero.</summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x0067A548)]
	public static uint Create(uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), record, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0067A5C4 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor, hands the record to slot 5, sets up
	/// the colliders, registers the entity, scales the first collider's float at +0xC by the scale at +0x68, takes the model, textures and motion (entry 1) and, when the
	/// motion exists, derives the frame length (+0xB4) and a random start frame (+0xB0) from it. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067A5C4)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IEp4FieldPropHost host)
	{
		Ep4FieldPropShared.ConstructHead(instance, parent, record, Vtable, DescriptorGlobal, memory, host);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterFieldEntity(instance);
		uint collider = memory.ReadUInt32(instance + 0xA4);
		Ep4FieldPropShared.WriteSingle(memory, collider + 0xC,
			(float)((double)Ep4FieldPropShared.ReadSingle(memory, collider + 0xC) * Ep4FieldPropShared.ReadSingle(memory, instance + 0x68)));
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(archive, 0));
		uint motion = host.GetArchiveMotion(archive, 1);
		memory.WriteUInt32(instance + 0xBC, motion);
		if (motion != 0)
		{
			Ep4FieldPropShared.WriteSingle(memory, instance + 0xB4, Ep4FieldPropShared.FrameLength(motion, 0x0093B7F0, 0x0093B7FC, memory));
			int random = unchecked((int)host.Random());
			Ep4FieldPropShared.WriteSingle(memory, instance + 0xB0,
				(float)((double)random / Ep4FieldPropShared.ReadSingle(memory, 0x0093B7F8) * Ep4FieldPropShared.ReadSingle(memory, instance + 0xB4)));
		}

		return instance;
	}

	/// <summary>The 0x0067A6D8 loader: allocates the archive, constructs it from <see cref="LoaderRecord"/> when allocated and stores it (zero on failure) in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A6D8)]
	public static void Load(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Load(ArchiveGlobal, LoaderRecord, memory, host);
}

/// <summary>
/// The Episode 4 player name show (vtable <c>0x00B37FC8</c>, model archive <c>0x00A90018</c>): a camera show that lists the players' names and icons for 450 frames;
/// its destructors, update, draw and archive release and factory. Its constructor lies outside this range.
/// </summary>
public static class Ep4PlayerNameShowObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37FC8;

	/// <summary>The model archive of the show.</summary>
	public const uint ArchiveGlobal = 0x00A90018;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x19C;

	/// <summary>The flag byte: bit 0 once the show position was captured, bit 1 once the text layout table was derived.</summary>
	public const uint FlagsGlobal = 0x00A8FFEC;

	/// <summary>The camera show position, three floats (x, y, z), the third being rebuilt at every first draw.</summary>
	public const uint CameraPositionGlobal = 0x00A8FFF0;

	/// <summary>The captured show position the draw translates by, three floats.</summary>
	public const uint ShowPositionGlobal = 0x00A8FFFC;

	/// <summary>The height offset added to the captured show position.</summary>
	public const uint HeightOffsetGlobal = 0x00A90008;

	/// <summary>The scale float of the show model.</summary>
	public const uint ModelScaleGlobal = 0x009CA560;

	/// <summary>The text layout table: eight bytes per slot, the x anchor at 0x009CA53C and the y at 0x009CA540 of the slot's row.</summary>
	public const uint LayoutBase = 0x009CA53C;

	/// <summary>The offset float added to both layout rows when the table is derived.</summary>
	public const uint LayoutOffsetGlobal = 0x009CA55C;

	/// <summary>The size of a slot record.</summary>
	public const uint SlotSize = 0x38;

	/// <summary>The offset of the first slot record.</summary>
	public const uint SlotsOffset = 0xA8;

	/// <summary>The 0x0067A75C deleting destructor (thiscall, flags, ret 4): destroys the object and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A75C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IEp4FieldPropHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x0067A780 destructor: stores <see cref="Vtable"/>, marks the held child task (+0x198) for release and clears it, releases the effect handle, restores the default
	/// camera and runs the task entity base destructor.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A780)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint child = memory.ReadUInt32(instance + 0x198);
		memory.WriteUInt32(instance, Vtable);
		if (child != 0)
		{
			memory.WriteUInt16(child + 8, (ushort)(memory.ReadUInt16(child + 8) | 1));
			memory.WriteUInt32(instance + 0x198, 0);
		}

		ReleaseEffectHandle(instance, memory, host);
		host.RestoreDefaultCamera();
		host.DestroyTaskEntity(instance);
	}

	/// <summary>The 0x0067A808 effect handle release (thiscall): releases the handle held at +0x194 and clears it.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A808)]
	public static void ReleaseEffectHandle(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		uint handle = memory.ReadUInt32(instance + 0x194);
		if (handle == 0)
			return;
		host.ReleaseEffectHandle(handle);
		memory.WriteUInt32(instance + 0x194, 0);
	}

	/// <summary>
	/// The 0x0067A828 update: clears the slots whose player is gone, then steps the state at +0xA4: 0 to 1; 1 switches to camera mode 9, applies the camera override and
	/// goes to 2; 2 and beyond advance the draw frame (+0x190) by 0.3 up to 17.0 and count frames (+0x18C), marking the object for release (+8 bit 0) at 450.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A828)]
	public static void Update(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		int limit = unchecked((int)memory.ReadUInt32(instance + 0x188));
		for (int index = 0; index < limit; index++)
		{
			uint slot = unchecked(instance + SlotsOffset + (uint)index * SlotSize);
			if (memory.ReadUInt32(slot) == 0)
				continue;
			if (host.GetPlayer(memory.ReadUInt16(slot + 4)) == 0)
				memory.WriteUInt32(slot, 0);
			limit = unchecked((int)memory.ReadUInt32(instance + 0x188));
		}

		uint state = memory.ReadUInt32(instance + 0xA4);
		if (state == 0)
		{
			memory.WriteUInt32(instance + 0xA4, 1);
			return;
		}

		if (state == 1)
		{
			host.SwitchCameraMode(9);
			host.ApplyCameraOverride([
				0x1999,
				0x469C4000, 0, 0,
				memory.ReadUInt32(CameraPositionGlobal), memory.ReadUInt32(CameraPositionGlobal + 4), memory.ReadUInt32(CameraPositionGlobal + 8)]);
			memory.WriteUInt32(instance + 0xA4, 2);
			return;
		}

		double frame = (double)Ep4FieldPropShared.ReadSingle(memory, 0x0093B8BC) + Ep4FieldPropShared.ReadSingle(memory, instance + 0x190);
		if (!(frame >= Ep4FieldPropShared.ReadSingle(memory, 0x0093B8B8)))
			Ep4FieldPropShared.WriteSingle(memory, instance + 0x190, (float)frame);
		else
			memory.WriteUInt32(instance + 0x190, 0x41880000);
		int frames = unchecked((int)memory.ReadUInt32(instance + 0x18C)) + 1;
		memory.WriteUInt32(instance + 0x18C, unchecked((uint)frames));
		if (frames >= 0x1C2)
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The 0x0067A970 draw: captures the show position once, draws the show model, then draws each live slot's player icon and centred name text, deriving the text
	/// layout table once. The layout table is indexed by the slot index without a bound check (the original reads past it for more than four slots).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067A970)]
	public static void Draw(uint instance, INativeMemory memory, IEp4FieldPropHost host)
	{
		byte flags = memory.ReadByte(FlagsGlobal);
		if ((flags & 1) == 0)
		{
			uint x = memory.ReadUInt32(CameraPositionGlobal);
			uint y = memory.ReadUInt32(CameraPositionGlobal + 4);
			Ep4FieldPropShared.WriteSingle(memory, ShowPositionGlobal + 8,
				(float)((double)Ep4FieldPropShared.ReadSingle(memory, CameraPositionGlobal + 8) + Ep4FieldPropShared.ReadSingle(memory, HeightOffsetGlobal)));
			memory.WriteUInt32(ShowPositionGlobal, x);
			memory.WriteUInt32(ShowPositionGlobal + 4, y);
			memory.WriteByte(FlagsGlobal, (byte)(flags | 1));
		}

		host.DisableRenderState();
		host.PushMatrix();
		host.TranslateByVector(ShowPositionGlobal);
		host.ScaleMatrix(0, memory.ReadUInt32(ModelScaleGlobal), 0x3F800000, 0x3F800000);
		host.BindTextures(memory.ReadUInt32(instance + 0x94));
		host.DrawModelWithMotion(memory.ReadUInt32(instance + 0x90), memory.ReadUInt32(instance + 0x98), memory.ReadUInt32(instance + 0x190));
		host.PopMatrix();
		int limit = unchecked((int)memory.ReadUInt32(instance + 0x188));
		for (int index = 0; index < limit; index++)
		{
			uint slot = unchecked(instance + SlotsOffset + (uint)index * SlotSize);
			if (memory.ReadUInt32(slot) == 0)
				continue;
			host.PushMatrix();
			host.TranslateByVector(ShowPositionGlobal);
			host.TranslateByVector(memory.ReadUInt32(slot + 0x28));
			host.RotateMatrixY(0, memory.ReadUInt32(slot + 0x2C));
			uint scale = memory.ReadUInt32(slot + 0x30);
			host.ScaleMatrix(0, scale, scale, scale);
			host.DrawPlayerIcon(memory.ReadUInt16(slot + 4), memory.ReadUInt32(slot + 0x34), 0, 0x3F800000);
			host.PopMatrix();
			host.BeginTextDraw();
			byte state = memory.ReadByte(FlagsGlobal);
			if ((state & 2) == 0)
			{
				float first = (float)((double)Ep4FieldPropShared.ReadSingle(memory, 0x0093B8AC) + Ep4FieldPropShared.ReadSingle(memory, LayoutOffsetGlobal));
				Ep4FieldPropShared.WriteSingle(memory, LayoutBase + 4, first);
				Ep4FieldPropShared.WriteSingle(memory, LayoutBase + 0x1C, first);
				float second = (float)((double)Ep4FieldPropShared.ReadSingle(memory, 0x0093B8A8) + Ep4FieldPropShared.ReadSingle(memory, LayoutOffsetGlobal));
				Ep4FieldPropShared.WriteSingle(memory, LayoutBase + 0xC, second);
				Ep4FieldPropShared.WriteSingle(memory, LayoutBase + 0x14, second);
				memory.WriteByte(FlagsGlobal, (byte)(state | 2));
			}

			uint text = slot + 6;
			uint half = host.GetTextWidth(text) >> 1;
			uint row = unchecked((uint)index * 8);
			uint y = memory.ReadUInt32(LayoutBase + 4 + row);
			double centre = (double)unchecked((int)half) + Ep4FieldPropShared.ReadSingle(memory, 0x0093B880 + (half >> 31) * 4);
			float x = (float)(Ep4FieldPropShared.ReadSingle(memory, unchecked(LayoutBase + row)) - centre);
			host.DrawText(BitConverter.SingleToUInt32Bits(x), y, text, 0xFFFFFFFF, 0x3DCCCCCD);
			host.EndTextDraw();
			limit = unchecked((int)memory.ReadUInt32(instance + 0x188));
		}

		host.RestoreRenderState();
	}

	/// <summary>The 0x0067AB60 release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067AB60)]
	public static void ReleaseArchive(INativeMemory memory, IEp4FieldPropHost host) => Ep4FieldPropShared.Release(ArchiveGlobal, memory, host);

	/// <summary>The 0x0067AB80 factory (cdecl, one argument): allocates the object, runs its constructor with the argument and returns it, or zero.</summary>
	/// <param name="argument">The constructor argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x0067AB80)]
	public static uint Create(uint argument, IEp4FieldPropHost host)
	{
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		host.ConstructPlayerNameShow(instance, argument);
		return instance;
	}
}
