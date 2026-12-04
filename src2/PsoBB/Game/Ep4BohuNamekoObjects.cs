using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the episode 4 bohu object, the nameko object and the nameko spore emitter and spore objects at <c>0x00677FBC..0x00678F33</c>.
/// </summary>
public interface IEp4BohuNamekoHost : INativeObjectHost
{
	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>Calls the vtable slot 5 function <paramref name="function"/> (0x007BA33C in the image) with the object in <c>ecx</c> and the spawn record (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>Calls the virtual <paramref name="function"/> on the object (object in <c>ecx</c>, the arguments pushed in order, callee pops); returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion record of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x004066A8: deletes an archive object, freeing it when bit 0 of the flags is set (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x0061347C: steps the motion frame at +0xB0 by the step at +0xB8 (thiscall).</summary>
	void AdvanceMotionFrame(uint instance);

	/// <summary>0x006132AC: tests the frame at +0xB0 against the float <paramref name="limitBits"/> and the span at +0xB8 (thiscall, one argument, ret 4); one when it passes.</summary>
	uint IsFrameInWindow(uint instance, uint limitBits);

	/// <summary>0x006797A0: clamps the signed kind at +0x84 to 0 or 1 (thiscall).</summary>
	void ClampKind(uint instance);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D990: pushes a copy of the matrix at <paramref name="matrix"/> on the matrix stack (matrix in <c>ecx</c>).</summary>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, zero for the stack head; angle in <c>edx</c>).</summary>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the horizontal axis (matrix in <c>ecx</c>, zero for the stack head; angle in <c>edx</c>).</summary>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, zero for the stack head; angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three raw float words (matrix in <c>ecx</c>, zero for the stack head; ret 12).</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint list);

	/// <summary>0x00830AA0: transforms the local point by the matrix stack head and writes the result back to the same record (<c>ecx</c> zero, the record in <c>edx</c> and as the one argument, ret 4).</summary>
	void TransformPointInPlace(Span<uint> point);

	/// <summary>0x008304E0: draws a model with a motion record and a frame (cdecl, four arguments; the second is zero).</summary>
	void DrawMotionModel(uint model, uint second, uint motion, uint frameBits);

	/// <summary>0x00830A28: draws a model record with a motion record at a frame (cdecl, three arguments).</summary>
	void DrawModelAtFrame(uint model, uint motion, uint frameBits);

	/// <summary>0x0082E760: draws a model through the second draw path (cdecl, one argument).</summary>
	void DrawModelSecondPath(uint model);

	/// <summary>0x0061CDB0: a one-byte nullsub that the draw calls with the float inverse of the scale (cdecl, one argument).</summary>
	void DebugPrintFloat(uint valueBits);

	/// <summary>0x00520E88: a debug routine that loads the globals at 0x00A9D4D0 and 0x00A9D4D4 into <c>ecx</c> and calls the nullsub 0x0061CDB0 with each (no arguments).</summary>
	void RunDebugHooks();

	/// <summary>0x007A8C04: adds the three floats at <paramref name="source"/> to the local vector (cdecl, destination and source).</summary>
	void AddToLocalVector(Span<uint> destination, uint source);

	/// <summary>0x0050B510: spawns a sprite effect of the given kind at the local position (cdecl, position and kind); zero on failure.</summary>
	uint SpawnEffect(Span<uint> position, int kind);

	/// <summary>0x0050CD1C: looks up the effect table entry of <paramref name="kind"/> (cdecl, one argument); the original ignores the result.</summary>
	void LookupEffectEntry(int kind);

	/// <summary>0x00508F08: stores the effect priority (thiscall, one argument, ret 4).</summary>
	void SetEffectPriority(uint effect, uint priority);

	/// <summary>0x00508EE4: sets the effect's color word (thiscall, one argument, ret 4).</summary>
	void SetEffectColor(uint effect, uint color);

	/// <summary>0x00508DD0: gives the effect the vector record at <paramref name="vector"/> (thiscall, one argument, ret 4).</summary>
	void SetEffectVector(uint effect, uint vector);

	/// <summary>0x00508DAC: sets the effect's float (thiscall, one argument, ret 4).</summary>
	void SetEffectLevel(uint effect, uint valueBits);

	/// <summary>0x00508DB8: moves the effect to the position record at <paramref name="position"/> (thiscall, one argument, ret 4).</summary>
	void SetEffectPosition(uint effect, uint position);

	/// <summary>0x0050981C: creates an effect task at the position record with two integer arguments (cdecl, three arguments); zero on failure.</summary>
	uint CreateEffectTask(uint position, int first, int second);

	/// <summary>0x00770748: the collision object base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructCollisionBase(uint instance, uint parent);

	/// <summary>0x00770660: the collision object base destructor (thiscall).</summary>
	void DestroyCollisionBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructFieldEntity(uint instance, uint parent);

	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl, one argument).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the colliders of the object (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: allocates the collider entries of the object from a template (thiscall, template and count, ret 8).</summary>
	void ApplyColliderTemplate(uint instance, uint template, uint count);

	/// <summary>0x007B52C4: sets bits in the flags of a collider (thiscall, collider and bits, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B999C: updates the world centers of the colliders of the object (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x0068D5A8: the player object in slot <paramref name="slot"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x007B65B4: tests the player against the planar distance <paramref name="rangeBits"/> without setting hit flags (thiscall, two arguments, ret 8).</summary>
	uint ProbeEntityInRange(uint instance, uint entity, uint rangeBits);

	/// <summary>0x007B8338: tests the player against the planar distance <paramref name="rangeBits"/> and flags a hit (thiscall, two arguments, ret 8).</summary>
	uint HitEntityInRange(uint instance, uint entity, uint rangeBits);

	/// <summary>0x004F7C84: nonzero while the debug display is on (cdecl).</summary>
	uint IsDebugDisplayEnabled();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	void PlaySound(uint sound, uint position, uint third, uint fourth);

	/// <summary>0x0078EA2C: the squared distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	double DistanceSquared(uint first, uint second);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st(0) (angle in <c>ecx</c>).</summary>
	double Sine(uint angle);

	/// <summary>0x0082DDD8: the cosine of a fixed-point angle, returned in st(0) (angle in <c>ecx</c>).</summary>
	double Cosine(uint angle);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Random();

	/// <summary>0x0082EBAC: adds the three floats at <paramref name="addend"/> to the three floats at <paramref name="vector"/> (<c>ecx</c> = vector, <c>edx</c> = addend).</summary>
	void AddVector(uint vector, uint addend);
}

/// <summary>The offsets and float helpers the episode 4 bohu and nameko objects share.</summary>
internal static class Ep4BohuNamekoFields
{
	/// <summary>The offset of the texture list.</summary>
	public const uint Textures = 0x24;

	/// <summary>The offset of the model.</summary>
	public const uint Model = 0x34;

	/// <summary>The offset of the position (three floats).</summary>
	public const uint Position = 0x38;

	/// <summary>The offsets of the three angle words (horizontal, vertical, depth).</summary>
	public const uint AngleX = 0x5C, AngleY = 0x60, AngleZ = 0x64;

	/// <summary>The offset of the float copied to the frame step by the constructors.</summary>
	public const uint Speed = 0x68;

	/// <summary>The offset of the scale.</summary>
	public const uint Scale = 0x6C;

	/// <summary>The offset of the kind word, which indexes the archive entries.</summary>
	public const uint Kind = 0x84;

	/// <summary>The offsets of the frame, the frame limit, the frame step and the motion record.</summary>
	public const uint Frame = 0xB0, FrameLimit = 0xB4, FrameStep = 0xB8, Motion = 0xBC;

	/// <summary>The offset of the in-view virtual in the vtable.</summary>
	public const uint ViewSlot = 0x24;

	/// <summary>The float 400.0 and the float 20.0 the draws pass to the in-view virtual.</summary>
	public const uint ViewFirst = 0x43C80000, ViewSecond = 0x41A00000;

	/// <summary>The float 100.0 the range tests take.</summary>
	public const uint RangeBits = 0x42C80000;

	/// <summary>The table of two floats (0.0 and 4294967296.0) added to a signed count to make it unsigned.</summary>
	public const uint UnsignedFixTable = 0x0093B100;

	/// <summary>The float -1.0 the bohu object adds to its unsigned motion count.</summary>
	public const uint MinusOneGlobal = 0x0093B108;

	/// <summary>The global the players are matched against (their +0x3F0).</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>Reads a float.</summary>
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The bits of a float.</summary>
	public static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

	/// <summary>Reads vtable slot <paramref name="offset"/> of the object.</summary>
	public static uint ReadSlot(INativeMemory memory, uint instance, uint offset) => memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + offset));

	/// <summary>
	/// Sets bit 0 of the word at +8 (the release mark) of a task.
	/// </summary>
	public static void MarkReleased(INativeMemory memory, uint task) => memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));

	/// <summary>
	/// The motion count the constructors turn into the frame limit: the signed count at +4 of the motion record as an unsigned value, minus one, rounded to a float.
	/// </summary>
	public static float FrameLimitOf(INativeMemory memory, uint motion, uint tableAddress, uint minusOneAddress)
	{
		int count = unchecked((int)memory.ReadUInt32(motion + 4));
		double value = (double)count + ReadSingle(memory, tableAddress + (count < 0 ? 4u : 0u));
		value += ReadSingle(memory, minusOneAddress);
		return (float)value;
	}
}

/// <summary>
/// The episode 4 bohu object (vtable <c>0x00B374D0</c>, 0xCC bytes): a model of <c>bm_obj_ep4_bohu.bml</c> (archive global <c>0x00A8FF78</c>) that spawns a sprite effect above itself while in range.
/// </summary>
public static class Ep4BohuObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B374D0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xCC;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B374E4;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9E64;

	/// <summary>The loader record of <c>bm_obj_ep4_bohu.bml</c>.</summary>
	public const uint LoaderRecord = 0x009C9E54;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FF78;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The matrix the step pushes a copy of.</summary>
	public const uint StepMatrix = 0x00A21740;

	/// <summary>The effect kind the step spawns.</summary>
	public const int EffectKind = 0x92;

	/// <summary>The float 7.0 the step passes to the frame window test.</summary>
	public const uint WindowLimitBits = 0x40E00000;

	/// <summary>The float (10.0) the effect lift is scaled from, the float (0.3) the effect size is scaled from and the table of the two effect colors.</summary>
	public const uint LiftGlobal = 0x0093B124, SizeGlobal = 0x0093B120, ColorTable = 0x0093B118;

	/// <summary>The float 1.0 the draw divides the scale into.</summary>
	public const uint OneGlobal = 0x0093B10C;

	/// <summary>The 0x00677FBC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00677FBC)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IEp4BohuNamekoHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00677FE0 destructor: stores the vtable and runs the map object destructor.</summary>
	[Original(0x00677FE0)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMapObject(instance);
	}

	/// <summary>
	/// The 0x00678030 step (vtable slot 1): advances the motion frame when there is a motion record and, while the frame is inside its window and the word at +0x1E is not zero, spawns effect <see cref="EffectKind"/>
	/// above the object (the lift rotated by the object's angles). The original indexes the color table with the unchecked kind at +0x84.
	/// </summary>
	[Original(0x00678030)]
	public static void Step(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		if (memory.ReadUInt32(instance + Ep4BohuNamekoFields.Motion) != 0)
			host.AdvanceMotionFrame(instance);
		if (host.IsFrameInWindow(instance, WindowLimitBits) == 0)
			return;
		if (memory.ReadUInt16(instance + 0x1E) == 0)
			return;

		float scale = Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.Scale);
		float lift = (float)((double)Ep4BohuNamekoFields.ReadSingle(memory, LiftGlobal) * scale);
		Span<uint> point = [0, Ep4BohuNamekoFields.Bits(lift), 0];
		host.PushMatrixCopy(StepMatrix);
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleZ));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleX));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleY));
		host.TransformPointInPlace(point);
		host.PopMatrix();
		host.AddToLocalVector(point, instance + Ep4BohuNamekoFields.Position);
		uint effect = host.SpawnEffect(point, EffectKind);
		if (effect == 0)
			return;

		host.LookupEffectEntry(EffectKind);
		uint size = Ep4BohuNamekoFields.Bits((float)((double)Ep4BohuNamekoFields.ReadSingle(memory, SizeGlobal) * scale));
		host.SetEffectPriority(effect, 7);
		host.SetEffectColor(effect, memory.ReadUInt32(unchecked(ColorTable + memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind) * 4)));
		memory.WriteUInt32(effect + 0x44, size);
		memory.WriteUInt32(effect + 0x48, size);
		host.SetEffectVector(effect, instance + Ep4BohuNamekoFields.AngleX);
	}

	/// <summary>
	/// The 0x00678138 draw (vtable slot 2): nothing unless the in-view virtual (+0x24, given 400.0 and 20.0) accepts. Otherwise it pushes the matrix, translates by the position, rotates by the three angles,
	/// binds the texture list (+0x24), scales by the scale (+0x6C), draws the model (+0x34) with the motion record and frame, and pops the matrix.
	/// </summary>
	[Original(0x00678138)]
	public static void Draw(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		if (host.CallVirtual(instance, Ep4BohuNamekoFields.ReadSlot(memory, instance, Ep4BohuNamekoFields.ViewSlot), [Ep4BohuNamekoFields.ViewFirst, Ep4BohuNamekoFields.ViewSecond]) == 0)
			return;

		host.PushMatrix();
		host.TranslateMatrix(instance + Ep4BohuNamekoFields.Position);
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleZ));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleX));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleY));
		host.BindTextures(memory.ReadUInt32(instance + Ep4BohuNamekoFields.Textures));
		uint scale = memory.ReadUInt32(instance + Ep4BohuNamekoFields.Scale);
		host.ScaleMatrix(0, scale, scale, scale);
		host.DebugPrintFloat(Ep4BohuNamekoFields.Bits((float)(Ep4BohuNamekoFields.ReadSingle(memory, OneGlobal) / (double)BitConverter.UInt32BitsToSingle(scale))));
		host.DrawMotionModel(memory.ReadUInt32(instance + Ep4BohuNamekoFields.Model), 0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Motion),
			memory.ReadUInt32(instance + Ep4BohuNamekoFields.Frame));
		host.RunDebugHooks();
		host.PopMatrix();
	}

	/// <summary>The 0x006781CC function: deletes the archive (0x004066A8, flags 1) and clears its global, unless it is zero.</summary>
	[Original(0x006781CC)]
	public static void ReleaseResources(INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x006781EC factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	[Original(0x006781EC)]
	public static uint Create(uint spawn, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00678268 constructor (thiscall, parent and spawn record, ret 8): runs the map object constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5, normalizes the kind
	/// and binds the archive entry. Returns the object.
	/// </summary>
	[Original(0x00678268)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		NormalizeKind(instance, memory);
		BindArchiveEntry(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x006782E8 function: turns the signed kind at +0x84 into 1 when it is positive and 0 otherwise, and copies the float at +0x68 to the frame step at +0xB8.</summary>
	[Original(0x006782E8)]
	public static void NormalizeKind(uint instance, INativeMemory memory)
	{
		int kind = unchecked((int)memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind));
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Kind, kind > 0 ? 1u : 0u);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.FrameStep, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Speed));
	}

	/// <summary>
	/// The 0x00678310 function: takes the model (+0x34), texture list (+0x24) and motion record (+0xBC, entry 0) of the archive and stores the motion count minus one, as an unsigned value, as the frame limit (+0xB4).
	/// The original reads the motion record without a null check.
	/// </summary>
	[Original(0x00678310)]
	public static void BindArchiveEntry(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Model, host.GetArchiveModel(archive, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind)));
		archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Textures, host.GetArchiveTextures(archive, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind)));
		archive = memory.ReadUInt32(ArchiveGlobal);
		uint motion = host.GetArchiveMotion(archive, 0);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Motion, motion);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.FrameLimit, Ep4BohuNamekoFields.Bits(
			Ep4BohuNamekoFields.FrameLimitOf(memory, motion, Ep4BohuNamekoFields.UnsignedFixTable, Ep4BohuNamekoFields.MinusOneGlobal)));
	}

	/// <summary>The 0x0067836C loader: constructs the archive from <see cref="LoaderRecord"/> (mode 1, when the allocation worked) and stores it, or zero, in the archive global.</summary>
	[Original(0x0067836C)]
	public static void LoadResources(INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}
}

/// <summary>
/// The episode 4 nameko object (vtable <c>0x00B375A0</c>, 0xC8 bytes): a model of <c>bm_obj_ep4_nameko.bml</c> (archive global <c>0x00A8FF8C</c>) with a collider that plays its motion once a player comes within range.
/// </summary>
public static class Ep4NamekoObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B375A0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xC8;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B375B4;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9E8C;

	/// <summary>The collider template the constructor passes (one entry).</summary>
	public const uint ColliderTemplate = 0x009C9E90;

	/// <summary>The loader record of <c>bm_obj_ep4_nameko.bml</c>.</summary>
	public const uint LoaderRecord = 0x009C9E7C;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FF8C;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The offset of the state: 0 waiting for a player, 1 playing the motion.</summary>
	public const uint State = 0xAC;

	/// <summary>The table of two floats (0.0 and 4294967296.0) and the float -1.0 the constructor builds the frame limit from.</summary>
	public const uint UnsignedFixTable = 0x0093B188, MinusOneGlobal = 0x0093B19C;

	/// <summary>The 0x006783F0 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x006783F0)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IEp4BohuNamekoHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00678414 destructor: stores the vtable, removes the object from the field entity table, releases the colliders and runs the map object destructor.</summary>
	[Original(0x00678414)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMapObject(instance);
	}

	/// <summary>
	/// The 0x0067847C step (vtable slot 1): while waiting (state 0) it moves to state 1 when any of the four players of the current area is within 100.0 (the loop does not stop at the first); while playing
	/// (state 1) it runs <see cref="AdvanceFrame"/>.
	/// </summary>
	[Original(0x0067847C)]
	public static void Step(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint state = memory.ReadUInt32(instance + State);
		if (state == 0)
		{
			for (uint slot = 0; slot < 4; slot++)
			{
				uint player = host.GetPlayer(slot);
				if (player == 0 || memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(Ep4BohuNamekoFields.AreaGlobal))
					continue;
				if (host.ProbeEntityInRange(instance, player, Ep4BohuNamekoFields.RangeBits) != 0)
					memory.WriteUInt32(instance + State, 1);
			}
		}
		else if (state == 1)
			AdvanceFrame(instance, memory);
	}

	/// <summary>
	/// The 0x006784EC function: adds the frame step (+0xB8) to the frame (+0xB0); above the frame limit (+0xB4) the frame and the state return to 0, otherwise the sum is stored.
	/// </summary>
	[Original(0x006784EC)]
	public static void AdvanceFrame(uint instance, INativeMemory memory)
	{
		double sum = (double)Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.Frame) + Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.FrameStep);
		if (sum > Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.FrameLimit))
		{
			memory.WriteUInt32(instance + Ep4BohuNamekoFields.Frame, 0);
			memory.WriteUInt32(instance + State, 0);
			return;
		}
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Frame, Ep4BohuNamekoFields.Bits((float)sum));
	}

	/// <summary>
	/// The 0x00678524 draw (vtable slot 2): nothing unless the in-view virtual (+0x24, given 400.0 and 20.0) accepts. Otherwise it pushes the matrix, translates by the position, rotates by the three angles, binds
	/// the texture list and draws the model with the motion record and frame while playing (state 1) or through the second draw path otherwise, then pops the matrix.
	/// </summary>
	[Original(0x00678524)]
	public static void Draw(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		if (host.CallVirtual(instance, Ep4BohuNamekoFields.ReadSlot(memory, instance, Ep4BohuNamekoFields.ViewSlot), [Ep4BohuNamekoFields.ViewFirst, Ep4BohuNamekoFields.ViewSecond]) == 0)
			return;

		host.PushMatrix();
		host.TranslateMatrix(instance + Ep4BohuNamekoFields.Position);
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleZ));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleX));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleY));
		host.BindTextures(memory.ReadUInt32(instance + Ep4BohuNamekoFields.Textures));
		if (memory.ReadUInt32(instance + State) == 1)
			host.DrawModelAtFrame(memory.ReadUInt32(instance + Ep4BohuNamekoFields.Model), memory.ReadUInt32(instance + Ep4BohuNamekoFields.Motion),
				memory.ReadUInt32(instance + Ep4BohuNamekoFields.Frame));
		else
			host.DrawModelSecondPath(memory.ReadUInt32(instance + Ep4BohuNamekoFields.Model));
		host.PopMatrix();
	}

	/// <summary>The 0x006785A8 function: deletes the archive (0x004066A8, flags 1) and clears its global, unless it is zero.</summary>
	[Original(0x006785A8)]
	public static void ReleaseResources(INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x006785C8 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	[Original(0x006785C8)]
	public static uint Create(uint spawn, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00678644 constructor (thiscall, parent and spawn record, ret 8): runs the map object constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5, clamps the kind, sets up
	/// the collider and registers the object, binds the archive entry, then copies the speed to the frame step, clears the state and stores the frame limit. Returns the object.
	/// </summary>
	[Original(0x00678644)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		host.ClampKind(instance);
		host.ApplyColliderTemplate(instance, ColliderTemplate, 1);
		host.SetColliderFlags(instance, 0, 0x1F00);
		host.RegisterEntity(instance);
		BindArchiveEntry(instance, memory, host);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.FrameStep, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Speed));
		float limit = Ep4BohuNamekoFields.FrameLimitOf(memory, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Motion), UnsignedFixTable, MinusOneGlobal);
		memory.WriteUInt32(instance + State, 0);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.FrameLimit, Ep4BohuNamekoFields.Bits(limit));
		return instance;
	}

	/// <summary>The 0x00678724 function: takes the model (+0x34), texture list (+0x24) and motion record (+0xBC, entry 0) of the archive for the kind at +0x84.</summary>
	[Original(0x00678724)]
	public static void BindArchiveEntry(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Model, host.GetArchiveModel(archive, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind)));
		archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Textures, host.GetArchiveTextures(archive, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind)));
		archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Motion, host.GetArchiveMotion(archive, 0));
	}

	/// <summary>The 0x00678784 loader: constructs the archive from <see cref="LoaderRecord"/> (mode 1, when the allocation worked) and stores it, or zero, in the archive global.</summary>
	[Original(0x00678784)]
	public static void LoadResources(INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}
}

/// <summary>
/// The episode 4 nameko spore emitter (vtable <c>0x00B376C0</c>, 0x94 bytes): a field entity that counts down a delay (+0x90) and, when it runs out and the camera is far enough, throws a
/// <see cref="Ep4NamekoSporeObject"/> along its angles.
/// </summary>
public static class Ep4NamekoSporeEmitterObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B376C0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x94;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B376D4;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9EBC;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the camera record whose +0x178 position the step measures against.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The squared distance (100000.0) below which the emitter throws a spore.</summary>
	public const uint DistanceLimitGlobal = 0x0093B270;

	/// <summary>The float 32768.0 the random number is divided by.</summary>
	public const uint RandomRangeGlobal = 0x0093B264;

	/// <summary>The offset of the countdown.</summary>
	public const uint Countdown = 0x90;

	/// <summary>The 0x00678808 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00678808)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IEp4BohuNamekoHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0067882C destructor: stores the vtable and runs the field entity destructor.</summary>
	[Original(0x0067882C)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>
	/// The 0x0067892C step (vtable slot 1): counts the delay down while it stays positive. When it runs out it restarts from the kind (+0x84) and throws a spore unless the squared distance to the camera
	/// (+0x178 of the camera record) reaches the limit.
	/// </summary>
	[Original(0x0067892C)]
	public static void Step(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		int remaining = unchecked((int)memory.ReadUInt32(instance + Countdown) - 1);
		if (remaining > 0)
		{
			memory.WriteUInt32(instance + Countdown, unchecked((uint)remaining));
			return;
		}

		uint camera = memory.ReadUInt32(CameraGlobal);
		memory.WriteUInt32(instance + Countdown, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind));
		double distance = host.DistanceSquared(instance + Ep4BohuNamekoFields.Position, unchecked(camera + 0x178));
		if (distance >= Ep4BohuNamekoFields.ReadSingle(memory, DistanceLimitGlobal))
			return;
		SpawnSpore(instance, memory, host);
	}

	/// <summary>
	/// The 0x00678980 function: builds the velocity from the angles at +0x5C and +0x60 and the speed at +0x68, throws a spore from the position with the limit at +0x6C, and gives it the word at +0x28.
	/// </summary>
	[Original(0x00678980)]
	public static void SpawnSpore(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint angleY = memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleY);
		uint angleX = memory.ReadUInt32(instance + Ep4BohuNamekoFields.AngleX);
		float speed = Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.Speed);
		float cosineY = (float)host.Cosine(angleY);
		float depth = (float)(host.Cosine(angleX) * (double)cosineY * speed);
		float sineY = (float)host.Sine(angleY);
		float side = (float)(host.Cosine(angleX) * (double)sineY * speed);
		float rise = (float)(host.Sine(angleX) * speed);
		ReadOnlySpan<uint> velocity = [Ep4BohuNamekoFields.Bits(side), Ep4BohuNamekoFields.Bits(rise), Ep4BohuNamekoFields.Bits(depth)];
		uint spore = Ep4NamekoSporeObject.Create(instance + Ep4BohuNamekoFields.Position, velocity, memory.ReadUInt32(instance + Ep4BohuNamekoFields.Scale), memory, host);
		if (spore != 0)
			memory.WriteUInt16(spore + 0x28, memory.ReadUInt16(instance + 0x28));
	}

	/// <summary>The 0x00678C00 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	[Original(0x00678C00)]
	public static uint Create(uint spawn, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00678C7C constructor (thiscall, parent and spawn record, ret 8): runs the field entity constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5, and starts the
	/// countdown (+0x90) at a random fraction of the kind (+0x84), truncated. Returns the object.
	/// </summary>
	[Original(0x00678C7C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		host.ConstructFieldEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		int kind = unchecked((int)memory.ReadUInt32(instance + Ep4BohuNamekoFields.Kind));
		int random = host.Random();
		double scaled = kind * (random / (double)Ep4BohuNamekoFields.ReadSingle(memory, RandomRangeGlobal));
		memory.WriteUInt32(instance + Countdown, unchecked((uint)TruncateToInt32(scaled)));
		return instance;
	}

	/// <summary>The truncating <c>fistp</c> with the x87 rounding control set to truncate: a NaN or a value outside the 32-bit range gives the integer indefinite value.</summary>
	private static int TruncateToInt32(double value)
	{
		double truncated = Math.Truncate(value);
		if (double.IsNaN(truncated) || truncated >= 2147483648.0 || truncated < -2147483648.0)
			return int.MinValue;
		return (int)truncated;
	}
}

/// <summary>
/// The episode 4 nameko spore (vtable <c>0x00B37700</c>, 0x348 bytes): a collision object with an effect task at +0x33C, a velocity at +0x30C that gravity bends, and a mask (+0x344) of the player slots it has hit.
/// </summary>
public static class Ep4NamekoSporeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B37700;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x348;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9EC0;

	/// <summary>The collider template the constructor passes (one entry).</summary>
	public const uint ColliderTemplate = 0x009C9EC4;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The offset of the effect task.</summary>
	public const uint Effect = 0x33C;

	/// <summary>The offset of the float velocity (three floats).</summary>
	public const uint Velocity = 0x30C;

	/// <summary>The offset of the rise limit.</summary>
	public const uint RiseLimit = 0x340;

	/// <summary>The offset of the mask of hit player slots.</summary>
	public const uint HitMask = 0x344;

	/// <summary>The offset of the collider record pointer.</summary>
	public const uint Collider = 0xA4;

	/// <summary>The offset of the start position (three floats).</summary>
	public const uint StartPosition = 0x50;

	/// <summary>The float 0.0 the velocity is compared with, the gravity added to the vertical velocity (-0.109) and the vertical margin (25.0) around the player.</summary>
	public const uint ZeroGlobal = 0x0093B244, GravityGlobal = 0x0093B248, MarginGlobal = 0x0093B240;

	/// <summary>The float 100.0 the damage scales from and the global of the difficulty index.</summary>
	public const uint DamageBaseGlobal = 0x0093B24C, DifficultyGlobal = 0x00A9CD68;

	/// <summary>The player flags that exclude a hit, the flag a hit sets and the sound a hit plays.</summary>
	public const uint ExcludedPlayerFlags = 0x04000E00, HitPlayerFlag = 0x400, HitSound = 0xAF;

	/// <summary>The 0x0067887C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x0067887C)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IEp4BohuNamekoHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x006788A0 destructor: stores the vtable, marks the effect task for release and clears it, removes the object from the field entity table, releases the colliders and runs the collision base destructor.
	/// </summary>
	[Original(0x006788A0)]
	public static void Destroy(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, (int)Effect, memory);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyCollisionBase(instance);
	}

	/// <summary>
	/// The 0x00678A08 factory (cdecl, position, velocity and limit): allocates the object and, when that works, runs the constructor with the parent global. Returns the object or zero.
	/// </summary>
	[Original(0x00678A08)]
	public static uint Create(uint position, uint velocity, uint limit, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), position, velocity, limit, memory, host);
		return instance;
	}

	/// <summary>The factory of <see cref="Create(uint, uint, uint, INativeMemory, IEp4BohuNamekoHost)"/> for a velocity the caller built as a local record.</summary>
	internal static uint Create(uint position, ReadOnlySpan<uint> velocity, uint limit, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), position, velocity, limit, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00678A8C constructor (thiscall, parent, position record, velocity record and limit, ret 0x10): see <see cref="Construct(uint, uint, uint, ReadOnlySpan{uint}, uint, INativeMemory, IEp4BohuNamekoHost)"/>.
	/// </summary>
	[Original(0x00678A8C)]
	public static uint Construct(uint instance, uint parent, uint position, uint velocity, uint limit, INativeMemory memory, IEp4BohuNamekoHost host) =>
		Construct(instance, parent, position, [memory.ReadUInt32(velocity), memory.ReadUInt32(velocity + 4), memory.ReadUInt32(velocity + 8)], limit, memory, host);

	/// <summary>
	/// The constructor body: runs the collision base constructor, stores the vtable and descriptor, copies the position to the position and the start position, the velocity to the velocity, stores the limit and clears
	/// the hit mask, sets up the collider and registers the object, then creates the effect task at the position. A failed effect marks the object itself for release; otherwise the effect gets its priority, color,
	/// size and level. Returns the object.
	/// </summary>
	internal static uint Construct(uint instance, uint parent, uint position, ReadOnlySpan<uint> velocity, uint limit, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		host.ConstructCollisionBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		uint x = memory.ReadUInt32(position);
		uint y = memory.ReadUInt32(position + 4);
		uint z = memory.ReadUInt32(position + 8);
		memory.WriteUInt32(instance + StartPosition, x);
		memory.WriteUInt32(instance + StartPosition + 4, y);
		memory.WriteUInt32(instance + StartPosition + 8, z);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Position, x);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Position + 4, y);
		memory.WriteUInt32(instance + Ep4BohuNamekoFields.Position + 8, z);
		memory.WriteUInt32(instance + Velocity, velocity[0]);
		memory.WriteUInt32(instance + Velocity + 4, velocity[1]);
		memory.WriteUInt32(instance + Velocity + 8, velocity[2]);
		memory.WriteUInt32(instance + HitMask, 0);
		memory.WriteUInt32(instance + RiseLimit, limit);
		host.ApplyColliderTemplate(instance, ColliderTemplate, 1);
		host.SetColliderFlags(instance, 0, 0x1F00);
		host.RegisterEntity(instance);
		uint effect = host.CreateEffectTask(position, 0xA, 0x40);
		memory.WriteUInt32(instance + Effect, effect);
		if (effect == 0)
		{
			Ep4BohuNamekoFields.MarkReleased(memory, instance);
			return instance;
		}

		host.SetEffectPriority(effect, 7);
		host.SetEffectColor(effect, 0xFFFFBF7F);
		memory.WriteUInt32(effect + 0x44, 0x40800000);
		memory.WriteUInt32(effect + 0x48, 0x40800000);
		host.SetEffectLevel(effect, 0x40000000);
		return instance;
	}

	/// <summary>
	/// The 0x00678D2C function: the damage of a hit, 100.0 times the multiplier (1, 2, 3 or 6) the difficulty index at 0x00A9CD68 selects, returned in <c>st(0)</c>. The original indexes a four-float array on its
	/// stack without a range check, so an index above 3 reads other stack words.
	/// </summary>
	[Original(0x00678D2C)]
	public static double GetHitDamage(INativeMemory memory)
	{
		ReadOnlySpan<float> multipliers = [1.0f, 2.0f, 3.0f, 6.0f];
		return (double)Ep4BohuNamekoFields.ReadSingle(memory, DamageBaseGlobal) * multipliers[unchecked((int)memory.ReadUInt32(DifficultyGlobal))];
	}

	/// <summary>The 0x00678D64 function (thiscall, one argument, ret 4): sets bit <paramref name="slot"/> (modulo 32) of the hit mask at +0x344.</summary>
	[Original(0x00678D64)]
	public static void MarkSlotHit(uint instance, uint slot, INativeMemory memory) =>
		memory.WriteUInt32(instance + HitMask, memory.ReadUInt32(instance + HitMask) | (1u << (int)(slot & 31)));

	/// <summary>
	/// The 0x00678D7C step (vtable slot 1): bends the vertical velocity by the gravity, moves the effect task with the object and refreshes the colliders. A falling spore that has not risen above its limit marks itself
	/// for release. Unless the debug display is on, each of the four player slots that is in the current area, not excluded by its flags, not hit before, vertically within reach (the collider radius plus 25.0 below)
	/// and within 100.0 takes a hit: the damage virtual (+0x60) runs, the player gets flag 0x400, sound 0xAF plays and its slot joins the hit mask. The original does not check the effect task for zero.
	/// </summary>
	[Original(0x00678D7C)]
	public static void Step(uint instance, INativeMemory memory, IEp4BohuNamekoHost host)
	{
		double velocityY = (double)Ep4BohuNamekoFields.ReadSingle(memory, GravityGlobal) + Ep4BohuNamekoFields.ReadSingle(memory, instance + Velocity + 4);
		memory.WriteUInt32(instance + Velocity + 4, Ep4BohuNamekoFields.Bits((float)velocityY));
		host.AddVector(instance + Ep4BohuNamekoFields.Position, instance + Velocity);
		host.SetEffectPosition(memory.ReadUInt32(instance + Effect), instance + Ep4BohuNamekoFields.Position);
		host.UpdateColliderCenters(instance);

		if (!(Ep4BohuNamekoFields.ReadSingle(memory, instance + Velocity + 4) >= Ep4BohuNamekoFields.ReadSingle(memory, ZeroGlobal)))
		{
			double risen = (double)Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.Position + 4) - Ep4BohuNamekoFields.ReadSingle(memory, instance + StartPosition + 4);
			if (!(risen >= Ep4BohuNamekoFields.ReadSingle(memory, instance + RiseLimit)))
			{
				Ep4BohuNamekoFields.MarkReleased(memory, instance);
				return;
			}
		}

		if (host.IsDebugDisplayEnabled() != 0)
			return;

		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(Ep4BohuNamekoFields.AreaGlobal))
				continue;
			if ((memory.ReadUInt32(player + 0x30) & ExcludedPlayerFlags) != 0)
				continue;
			if ((memory.ReadUInt32(instance + HitMask) & (1u << (int)slot)) != 0)
				continue;

			double centerY = Ep4BohuNamekoFields.ReadSingle(memory, instance + Ep4BohuNamekoFields.Position + 4);
			double radius = Ep4BohuNamekoFields.ReadSingle(memory, memory.ReadUInt32(instance + Collider) + 0xC);
			double low = centerY - radius;
			double high = centerY + radius;
			double playerY = Ep4BohuNamekoFields.ReadSingle(memory, player + Ep4BohuNamekoFields.Position + 4);
			if (playerY >= high)
				continue;
			if (low >= playerY + Ep4BohuNamekoFields.ReadSingle(memory, MarginGlobal))
				continue;
			if (host.HitEntityInRange(instance, player, Ep4BohuNamekoFields.RangeBits) == 0)
				continue;

			uint damage = Ep4BohuNamekoFields.Bits((float)GetHitDamage(memory));
			host.CallVirtual(player, Ep4BohuNamekoFields.ReadSlot(memory, player, 0x60), [instance, 1, damage, 0, 0xFFFFFFFF, 0xFFFFFFFF]);
			memory.WriteUInt32(player + 0x30, memory.ReadUInt32(player + 0x30) | HitPlayerFlag);
			host.PlaySound(HitSound, player + Ep4BohuNamekoFields.Position, 0, 0);
			MarkSlotHit(instance, memory.ReadUInt16(player + 0x1C), memory);
		}
	}
}

/// <summary>The two tuning global initializers between the episode 4 bohu and nameko objects.</summary>
public static class Ep4BohuNamekoTuningGlobals
{
	/// <summary>The three floats the first initializer stores: 1.0, 8.0 and 1.5.</summary>
	public const uint FirstBase = 0x00A8FF80;

	/// <summary>The three floats the second initializer stores: 1.0, 8.0 and 1.5.</summary>
	public const uint SecondBase = 0x00A8FF94;

	/// <summary>The 0x00678764 initializer: stores 1.0, 8.0 and 1.5 at 0x00A8FF80, 0x00A8FF84 and 0x00A8FF88.</summary>
	[Original(0x00678764)]
	public static void InitializeFirst(INativeMemory memory) => Store(memory, FirstBase);

	/// <summary>The 0x00678F14 initializer: stores 1.0, 8.0 and 1.5 at 0x00A8FF94, 0x00A8FF98 and 0x00A8FF9C.</summary>
	[Original(0x00678F14)]
	public static void InitializeSecond(INativeMemory memory) => Store(memory, SecondBase);

	private static void Store(INativeMemory memory, uint address)
	{
		memory.WriteUInt32(address, 0x3F800000);
		memory.WriteUInt32(address + 4, 0x41000000);
		memory.WriteUInt32(address + 8, 0x3FC00000);
	}
}
