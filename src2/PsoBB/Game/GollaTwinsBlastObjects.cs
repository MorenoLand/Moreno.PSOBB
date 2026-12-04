using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the Golla and Twins photon blast objects (vtables <c>0x00B38620</c>, <c>0x00B386C0</c>, <c>0x00B388D8</c> and
/// <c>0x00B38960</c>) at <c>0x00681D18..0x00682D60</c>.
/// </summary>
public interface IGollaTwinsBlastHost : INativeObjectHost
{
	/// <summary>0x007B4D18: the field entity of an id, or zero (cdecl, one argument).</summary>
	uint GetEntity(uint id);

	/// <summary>0x0067D8F0: constructs the debris object at <paramref name="instance"/> from a 14-dword record built on the caller's stack, its owner and an entity id (thiscall, three arguments, ret 0xC).</summary>
	void ConstructDebris(uint instance, ReadOnlySpan<uint> record, uint owner, uint entityId);

	/// <summary>0x0082F9C4: subtracts the vector at <paramref name="source"/> from the local vector in <c>ecx</c> (<c>edx</c> holds the source).</summary>
	void SubtractFromLocal(Span<uint> destination, uint source);

	/// <summary>0x0082DF08: normalizes the local vector in <c>ecx</c> in place; the length it leaves in <c>st0</c> is discarded.</summary>
	void NormalizeLocalVector(Span<uint> vector);

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (matrix in <c>ecx</c>).</summary>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms a local direction by a matrix into a local result (matrix in <c>ecx</c>, direction in <c>edx</c>, result address on the stack, ret 4).</summary>
	void TransformDirection(uint matrix, ReadOnlySpan<uint> direction, Span<uint> result);

	/// <summary>0x0082EB80: pops matrices off the matrix stack (count in <c>ecx</c>).</summary>
	void PopMatrices(uint count);

	/// <summary>0x0082EBAC: adds a local vector to a local vector (destination in <c>ecx</c>, source in <c>edx</c>).</summary>
	void AddLocalToLocal(Span<uint> destination, ReadOnlySpan<uint> source);

	/// <summary>0x0082EBAC: adds a local vector to the vector at <paramref name="destination"/> (destination in <c>ecx</c>, source in <c>edx</c>).</summary>
	void AddLocalToMemory(uint destination, ReadOnlySpan<uint> source);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="source"/> to the vector at <paramref name="destination"/> (destination in <c>ecx</c>, source in <c>edx</c>).</summary>
	void AddMemoryToMemory(uint destination, uint source);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0052DDAC: shifts the texture coordinates of the model in <c>ecx</c> by two offsets (thiscall, two arguments, ret 8).</summary>
	void ShiftModelTexture(uint model, int first, int second);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x00830B74: translates a matrix by three float words (matrix in <c>ecx</c>, three stack arguments, ret 0xC).</summary>
	void TranslateMatrixBy(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0067D5E0: prepares the blast's draw state from the object in <c>ecx</c> (thiscall).</summary>
	void PrepareBlastDraw(uint instance);

	/// <summary>0x0067CCC8: finishes the blast's draw state of the object in <c>ecx</c> (thiscall).</summary>
	void FinishBlastDraw(uint instance);

	/// <summary>0x0082FA9C: opens a posed-model draw (no arguments).</summary>
	void BeginPosedDraw();

	/// <summary>0x0082FAAC: closes the posed-model draw (no arguments).</summary>
	void EndPosedDraw();

	/// <summary>0x0082D6FC: sets the depth range registers (cdecl, two arguments).</summary>
	void SetDepthRange(uint first, uint second);

	/// <summary>0x0082D710: sets the four-float render color from the record at <paramref name="color"/> (cdecl, one pointer).</summary>
	void ApplyColor(uint color);

	/// <summary>0x007AA668: draws the blast's posed model (thiscall).</summary>
	void DrawPosedBlast(uint instance);

	/// <summary>0x0052D584: constructs the model instance at <paramref name="instance"/> from a model (thiscall, two arguments, ret 8).</summary>
	void ConstructModelInstance(uint instance, uint model, uint flag);

	/// <summary>0x0044BBAC: the deleting destructor of a model instance (thiscall, one argument, ret 4).</summary>
	void DeleteModelInstance(uint instance, int flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x00509590: starts the effect of a kind at the three-float position and returns its handle (cdecl, position and kind).</summary>
	uint StartEffect(uint position, int kind);

	/// <summary>0x0050B510: spawns an effect of a kind at the three-float position (cdecl, position and kind).</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x00508DB8: moves an effect handle to the three-float position (handle in <c>ecx</c>, one argument, ret 4).</summary>
	void MoveEffect(uint effect, uint position);

	/// <summary>0x00770748: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x00770660: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4E84: removes the entity from the field entity registry (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the entity's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x0068327C: constructs the aura render task at <paramref name="instance"/> for an owner, blast type, local position and duration (thiscall, four arguments, ret 0x10).</summary>
	void ConstructAura(uint instance, uint owner, int blastType, ReadOnlySpan<uint> position, int duration);

	/// <summary>0x0067C75C: starts the blast cutscene camera of a clip (thiscall, one argument, ret 4).</summary>
	void StartCutscene(uint instance, uint clip);

	/// <summary>0x0067D660: spawns the emitters of a blast type (thiscall, one argument, ret 4).</summary>
	void SpawnEmitters(uint instance, uint blastType);

	/// <summary>0x0067D488: adds a secondary target marker (cdecl, four arguments).</summary>
	void AddSecondaryMarker(uint entityId, uint targetType, uint tag, uint allowDuplicate);

	/// <summary>0x0067C7D8: runs the blast's first per-frame step (thiscall).</summary>
	void StepBlastFirst(uint instance);

	/// <summary>0x007AA094: advances the object's animation (thiscall).</summary>
	void AdvanceAnimation(uint instance);

	/// <summary>0x0067CC34: runs the blast's last per-frame step (thiscall).</summary>
	void StepBlastLast(uint instance);

	/// <summary>0x008144B0: plays an entity sound (cdecl, sound, object, position and two flag words).</summary>
	void PlayEntitySound(uint sound, uint instance, uint position, uint first, uint second);

	/// <summary>0x0067CB70: the blast's release step, run through the vtable slot at <c>0x00B3890C</c> (thiscall).</summary>
	void ReleaseBlastTargets(uint instance);

	/// <summary>0x0067CC20: frees the blast's track buffer at +0x148 (thiscall).</summary>
	void FreeBlastTrack(uint instance);

	/// <summary>0x0067C61C: the destructor of the blast base (thiscall).</summary>
	void DestroyBlastBase(uint instance);
}

/// <summary>The float and truncation helpers and the draw globals the Golla and Twins blast ports share.</summary>
internal static class GollaTwinsBlastMemory
{
	public const uint DrawFlagsGlobal = 0x00AF034C;
	public const uint DrawFirstGlobal = 0x00AF0360;
	public const uint DrawSecondGlobal = 0x00AF0364;
	public const uint DrawLocalGlobal = 0x00AF0370;
	public const uint DrawSavedFlags = 0x00AAB518;
	public const uint DrawSavedFirst = 0x00AAB504;
	public const uint DrawSavedSecond = 0x00AAB500;
	public const uint DrawSavedLocal = 0x00AAB508;
	public const uint BlastAssetRoot = 0x00A9049C;
	public const uint BlastMatrix = 0x00A21740;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The truncating <c>fistp</c> with the round-toward-zero control word: out-of-range values and NaN give the integer indefinite.</summary>
	public static int TruncateToInt(double value) =>
		double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)Math.Truncate(value);

	/// <summary>Copies the draw state globals to the save area and turns on the posed-draw flag bits (0x200820).</summary>
	public static void SaveDrawGlobals(INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(DrawFlagsGlobal);
		memory.WriteUInt32(DrawSavedFlags, flags);
		memory.WriteUInt32(DrawSavedLocal, memory.ReadUInt32(DrawLocalGlobal));
		memory.WriteUInt32(DrawSavedLocal + 4, memory.ReadUInt32(DrawLocalGlobal + 4));
		memory.WriteUInt32(DrawSavedLocal + 8, memory.ReadUInt32(DrawLocalGlobal + 8));
		memory.WriteUInt32(DrawSavedLocal + 12, memory.ReadUInt32(DrawLocalGlobal + 12));
		memory.WriteUInt32(DrawSavedFirst, memory.ReadUInt32(DrawFirstGlobal));
		memory.WriteUInt32(DrawSavedSecond, memory.ReadUInt32(DrawSecondGlobal));
		memory.WriteUInt32(DrawFlagsGlobal, flags | 0x00200820);
	}

	/// <summary>Copies the saved draw state back to the draw globals.</summary>
	public static void RestoreDrawGlobals(INativeMemory memory)
	{
		memory.WriteUInt32(DrawFirstGlobal, memory.ReadUInt32(DrawSavedFirst));
		memory.WriteUInt32(DrawSecondGlobal, memory.ReadUInt32(DrawSavedSecond));
		memory.WriteUInt32(DrawLocalGlobal, memory.ReadUInt32(DrawSavedLocal));
		memory.WriteUInt32(DrawLocalGlobal + 4, memory.ReadUInt32(DrawSavedLocal + 4));
		memory.WriteUInt32(DrawLocalGlobal + 8, memory.ReadUInt32(DrawSavedLocal + 8));
		memory.WriteUInt32(DrawLocalGlobal + 12, memory.ReadUInt32(DrawSavedLocal + 12));
		memory.WriteUInt32(DrawFlagsGlobal, memory.ReadUInt32(DrawSavedFlags));
	}
}

/// <summary>The Golla photon blast body (vtable <c>0x00B38620</c>): the debris spawn, the draw, its tuning globals and its shared model.</summary>
public static class GollaBlastBody
{
	/// <summary>The global holding the shared model instance.</summary>
	public const uint ModelGlobal = 0x00A904F4;

	/// <summary>The first of the three tuning globals.</summary>
	public const uint TuningGlobal = 0x00A904E8;

	/// <summary>
	/// The 0x00681D18 spawn: takes the start and heading from the anchor entity at +0x1A8 (+0x300) when +0x19C is set, else from the entity's rotated
	/// offset added to the position at +0x38; subtracts the vector at +0x1AC from the heading, normalizes it and builds a debris object from a record of
	/// both vectors, a random angle and the anchor. The original reads the offset's Y from an uninitialized stack slot when the entity is missing; the port
	/// models that slot as zero.
	/// </summary>
	[Original(0x00681D18)]
	public static void SpawnDebris(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		uint[] start = new uint[3];
		uint[] heading = new uint[3];
		if (memory.ReadUInt32(instance + 0x19C) != 0)
		{
			uint anchor = memory.ReadUInt32(instance + 0x1A8);
			for (uint index = 0; index < 3; index++)
				start[index] = heading[index] = memory.ReadUInt32(anchor + 0x300 + index * 4);
		}
		else
		{
			uint entity = host.GetEntity(memory.ReadUInt16(instance + 0x158));
			uint[] offset = [0, 0, 0x42C80000];
			if (entity != 0)
				offset[1] = memory.ReadUInt32(entity + 0x3C);
			host.PushMatrixCopy(GollaTwinsBlastMemory.BlastMatrix);
			if (entity != 0)
				host.RotateMatrixY(0, memory.ReadUInt32(entity + 0x60));
			uint[] rotated = new uint[3];
			host.TransformDirection(0, offset, rotated);
			host.PopMatrices(1);
			for (uint index = 0; index < 3; index++)
				start[index] = memory.ReadUInt32(instance + 0x38 + index * 4);
			host.AddLocalToLocal(start, rotated);
			start.CopyTo(heading, 0);
		}
		host.SubtractFromLocal(heading, instance + 0x1AC);
		host.NormalizeLocalVector(heading);
		double angle = (double)host.Rand() / 32768.0;
		angle *= 360.0;
		angle += 1.0;
		int turns = GollaTwinsBlastMemory.TruncateToInt(angle);
		uint[] record =
		[
			memory.ReadUInt32(instance + 0x1AC), memory.ReadUInt32(instance + 0x1B0), memory.ReadUInt32(instance + 0x1B4),
			start[0], start[1], start[2],
			heading[0], heading[1], heading[2],
			0x43FA0000, 0x40A00000, 0x41F00000,
			memory.ReadUInt32(instance + 0x1A8), unchecked((uint)turns),
		];
		uint debris = host.Allocate(0x10C);
		if (debris != 0)
			host.ConstructDebris(debris, record, instance, memory.ReadUInt16(instance + 0x158));
	}

	/// <summary>
	/// The 0x00681F70 draw: when +0x1C4 is set, shifts the shared model's texture, binds the object's textures, places it at +0x38 turned by +0x60 and draws the
	/// posed model with the posed-draw flag bits on and the color at +0x15C, restoring the draw globals afterwards.
	/// </summary>
	[Original(0x00681F70)]
	public static void Draw(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		if (memory.ReadUInt32(instance + 0x1C4) == 0)
			return;
		host.ShiftModelTexture(memory.ReadUInt32(ModelGlobal), (short)memory.ReadUInt16(instance + 0x14C), 0);
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.PrepareBlastDraw(instance);
		GollaTwinsBlastMemory.SaveDrawGlobals(memory);
		host.BeginPosedDraw();
		host.SetDepthRange(0xFFFFFFFF, 0x800);
		host.ApplyColor(instance + 0x15C);
		host.DrawPosedBlast(instance);
		host.EndPosedDraw();
		GollaTwinsBlastMemory.RestoreDrawGlobals(memory);
		host.FinishBlastDraw(instance);
		host.PopMatrix();
		host.RestoreRenderState();
	}

	/// <summary>The 0x006820A4 tuning initializer: stores 1.0, 8.0 and 1.5 in the three tuning globals.</summary>
	[Original(0x006820A4)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>The 0x006820C4 loader: builds the shared model instance from the asset table entry at +0x48 and stores it (or zero) in the model global; returns it.</summary>
	[Original(0x006820C4)]
	public static uint LoadModel(INativeMemory memory, IGollaTwinsBlastHost host)
	{
		uint model = host.New(0x14);
		if (model != 0)
		{
			uint table = memory.ReadUInt32(memory.ReadUInt32(GollaTwinsBlastMemory.BlastAssetRoot) + 0x42C);
			host.ConstructModelInstance(model, memory.ReadUInt32(table + 0x48), 0);
		}
		memory.WriteUInt32(ModelGlobal, model);
		return model;
	}
}

/// <summary>The Golla trail effect object (vtable <c>0x00B386C0</c>): a drifting emitter anchored to an entity.</summary>
public static class GollaBlastTrail
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B386C0;

	/// <summary>The global holding the task list the constructor stores at +4.</summary>
	public const uint TaskListGlobal = 0x009CB784;

	/// <summary>The first of the three tuning globals.</summary>
	public const uint TuningGlobal = 0x00A904FC;

	/// <summary>The 0x00682148 deleting destructor: runs the destructor, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00682148)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGollaTwinsBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0068216C destructor: stores the vtable, unregisters the entity, releases its colliders and the effect handle at +0x36C, then runs the entity base destructor.</summary>
	[Original(0x0068216C)]
	public static void Destroy(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		NativeObjects.ReleaseChild(instance, 0x36C, memory);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x006821F8 constructor (thiscall, three arguments, ret 0xC): runs the entity base constructor, stores the vtable and task list, copies the position
	/// record (+0x348 and +0x33C), the entity id (+0x378), the velocity scaled by the record's factor (+0x354) and two further words, starts the effect
	/// (kind 0x134) and clears the counter at +0x374. Returns the object.
	/// </summary>
	[Original(0x006821F8)]
	public static uint Construct(uint instance, uint record, uint parent, ushort entityId, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TaskListGlobal));
		uint x = memory.ReadUInt32(record);
		uint y = memory.ReadUInt32(record + 4);
		uint z = memory.ReadUInt32(record + 8);
		memory.WriteUInt32(instance + 0x348, x);
		memory.WriteUInt32(instance + 0x34C, y);
		memory.WriteUInt32(instance + 0x350, z);
		memory.WriteUInt32(instance + 0x33C, x);
		memory.WriteUInt32(instance + 0x340, y);
		memory.WriteUInt32(instance + 0x344, z);
		memory.WriteUInt16(instance + 0x378, entityId);
		for (uint offset = 0; offset < 12; offset += 4)
			memory.WriteUInt32(instance + 0x354 + offset, memory.ReadUInt32(record + 0x18 + offset));
		double scale = GollaTwinsBlastMemory.ReadSingle(memory, record + 0x28);
		for (uint offset = 0; offset < 12; offset += 4)
			GollaTwinsBlastMemory.WriteSingle(memory, instance + 0x354 + offset, (float)(GollaTwinsBlastMemory.ReadSingle(memory, record + 0x18 + offset) * scale));
		memory.WriteUInt32(instance + 0x360, memory.ReadUInt32(record + 0x24));
		memory.WriteUInt32(instance + 0x364, memory.ReadUInt32(record + 0x2C));
		uint effect = host.StartEffect(instance + 0x348, 0x134);
		memory.WriteUInt32(instance + 0x36C, effect);
		memory.WriteUInt32(instance + 0x374, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00682320 update: advances the timer at +0x370, turns a (0, 0, 10) offset by the counter at +0x374 as a 16-bit angle and adds it to the position
	/// (+0x348), steps the counter by 0x24, adds the velocity (+0x354) and moves the effect handle. While the entity's height (+0x3C) is above the position's Y
	/// (+0x34C) nothing more happens; otherwise it releases the handle, zeroes the velocity and, with the entity present, spawns the effect (kind 0x13D) and marks itself.
	/// </summary>
	[Original(0x00682320)]
	public static void Update(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		GollaTwinsBlastMemory.WriteSingle(memory, instance + 0x370, (float)(1.0 + GollaTwinsBlastMemory.ReadSingle(memory, instance + 0x370)));
		uint[] offset = [0, 0, 0x41200000];
		host.PushMatrixCopy(GollaTwinsBlastMemory.BlastMatrix);
		int count = unchecked((int)memory.ReadUInt32(instance + 0x374));
		double turn = (double)count + (count < 0 ? 4294967296.0 : 0.0);
		turn *= 65536.0;
		turn /= 360.0;
		host.RotateMatrixY(0, unchecked((uint)GollaTwinsBlastMemory.TruncateToInt(turn)));
		uint[] rotated = new uint[3];
		host.TransformDirection(0, offset, rotated);
		host.PopMatrices(1);
		host.AddLocalToMemory(instance + 0x348, rotated);
		memory.WriteUInt32(instance + 0x374, unchecked(memory.ReadUInt32(instance + 0x374) + 0x24));
		host.AddMemoryToMemory(instance + 0x348, instance + 0x354);
		uint effect = memory.ReadUInt32(instance + 0x36C);
		if (effect != 0)
			host.MoveEffect(effect, instance + 0x348);
		uint entity = host.GetEntity(memory.ReadUInt16(instance + 0x378));
		if (entity != 0)
		{
			if (GollaTwinsBlastMemory.ReadSingle(memory, instance + 0x34C) >= GollaTwinsBlastMemory.ReadSingle(memory, entity + 0x3C))
				return;
			NativeObjects.ReleaseChild(instance, 0x36C, memory);
			memory.WriteUInt32(instance + 0x354, 0);
			memory.WriteUInt32(instance + 0x358, 0);
			memory.WriteUInt32(instance + 0x35C, 0);
			host.SpawnEffect(instance + 0x348, 0x13D);
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		}
		else
		{
			NativeObjects.ReleaseChild(instance, 0x36C, memory);
			memory.WriteUInt32(instance + 0x354, 0);
			memory.WriteUInt32(instance + 0x358, 0);
			memory.WriteUInt32(instance + 0x35C, 0);
		}
	}

	/// <summary>The 0x006824C8 tuning initializer: stores 1.0, 8.0 and 1.5 in the three tuning globals.</summary>
	[Original(0x006824C8)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}
}

/// <summary>The Twins photon blast body (vtable <c>0x00B388D8</c>): its destructors, per-frame update, draw, tuning globals and shared model.</summary>
public static class TwinsBlastBody
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B388D8;

	/// <summary>The global holding the shared model instance.</summary>
	public const uint ModelGlobal = 0x00A90518;

	/// <summary>The first of the three tuning globals.</summary>
	public const uint TuningGlobal = 0x00A9050C;

	private const double CounterFadeStep = -0.15;

	/// <summary>The 0x006824E8 deleting destructor: runs the destructor, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x006824E8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGollaTwinsBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0068250C destructor: stores the vtable, runs the release step the vtable slot at <c>0x00B3890C</c> names, frees the track buffer and runs the blast base destructor.</summary>
	[Original(0x0068250C)]
	public static void Destroy(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.ReleaseBlastTargets(instance);
		host.FreeBlastTrack(instance);
		host.DestroyBlastBase(instance);
	}

	/// <summary>The 0x00682574 release: deletes the shared model instance when there is one and clears the model global.</summary>
	[Original(0x00682574)]
	public static void ReleaseModel(INativeMemory memory, IGollaTwinsBlastHost host)
	{
		uint model = memory.ReadUInt32(ModelGlobal);
		if (model != 0)
			host.DeleteModelInstance(model, 1);
		memory.WriteUInt32(ModelGlobal, 0);
	}

	/// <summary>
	/// The 0x00682894 update: counts the frame counter at +0x1AC up (at 50 the first time it starts the aura at the entity's position raised by 30 and
	/// restarts the count; afterwards it runs the cutscene and emitter hand-off when the state at +0xB8 is 1), copies the state to +0x190, runs the
	/// three per-frame steps, advances the frame word at +0x14C by 15 (mod 256), registers a target marker at count 130, fades the scale at +0x180
	/// by 0.15 after count 109 and plays sound 0xB6 once +0x19C is set. The original reads the aura position from uninitialized stack slots when the
	/// entity is missing; the port models them as zero.
	/// </summary>
	[Original(0x00682894)]
	public static void Update(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		int counter = unchecked((int)memory.ReadUInt32(instance + 0x1AC) + 1);
		if (counter == 0x32)
		{
			if (memory.ReadUInt32(instance + 0x19C) != 0)
				memory.WriteUInt32(instance + 0x1AC, unchecked((uint)counter));
			else
			{
				ushort entityId = memory.ReadUInt16(instance + 0x17C);
				memory.WriteUInt32(instance + 0x19C, 1);
				memory.WriteUInt32(instance + 0x1AC, 0);
				uint entity = host.GetEntity(entityId);
				uint[] position = new uint[3];
				if (entity != 0)
				{
					position[0] = memory.ReadUInt32(entity + 0x38);
					position[1] = memory.ReadUInt32(entity + 0x3C);
					position[2] = memory.ReadUInt32(entity + 0x40);
				}
				position[1] = BitConverter.SingleToUInt32Bits((float)(30.0 + BitConverter.UInt32BitsToSingle(position[1])));
				uint aura = host.Allocate(0xD0);
				if (aura != 0)
					host.ConstructAura(aura, instance, 4, position, 0x78);
				counter = unchecked((int)memory.ReadUInt32(instance + 0x1AC));
			}
		}
		else
			memory.WriteUInt32(instance + 0x1AC, unchecked((uint)counter));
		if (counter == 50 && (short)memory.ReadUInt16(instance + 0xB8) == 1)
		{
			host.StartCutscene(instance, 2);
			memory.WriteUInt32(instance + 0x1AC, 0);
			memory.WriteUInt16(instance + 0xB8, 0);
			host.SpawnEmitters(instance, 4);
		}
		memory.WriteUInt16(instance + 0x190, memory.ReadUInt16(instance + 0xB8));
		host.StepBlastFirst(instance);
		host.AdvanceAnimation(instance);
		host.StepBlastLast(instance);
		int frameCounter = unchecked((int)memory.ReadUInt32(instance + 0x1AC));
		memory.WriteUInt16(instance + 0x14C, (byte)(memory.ReadUInt16(instance + 0x14C) + 0xF));
		if (frameCounter == 130)
		{
			uint marker = host.GetEntity(memory.ReadUInt16(instance + 0x17C));
			if (marker != 0)
				host.AddSecondaryMarker(memory.ReadUInt16(marker + 0x1C), 4, memory.ReadUInt32(instance + 0x150), 0);
			frameCounter = unchecked((int)memory.ReadUInt32(instance + 0x1AC));
		}
		if (frameCounter > 109)
		{
			float scale = GollaTwinsBlastMemory.ReadSingle(memory, instance + 0x180);
			if (scale > -1.0f)
				GollaTwinsBlastMemory.WriteSingle(memory, instance + 0x180, (float)((double)scale + CounterFadeStep));
		}
		if (memory.ReadUInt32(instance + 0x19C) != 0)
			host.PlayEntitySound(0xB6, instance, 0, 0, 0);
	}

	/// <summary>
	/// The 0x00682AE8 draw: when +0x19C is set, shifts the shared model's texture, binds the object's textures, places it at +0x38 turned by +0x60 and draws the
	/// posed model with the posed-draw flag bits on and the color at +0x180, restoring the draw globals after the finishing step.
	/// </summary>
	[Original(0x00682AE8)]
	public static void Draw(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		if (memory.ReadUInt32(instance + 0x19C) == 0)
			return;
		host.ShiftModelTexture(memory.ReadUInt32(ModelGlobal), (short)memory.ReadUInt16(instance + 0x14C), 0);
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrixBy(0, memory.ReadUInt32(instance + 0x38), memory.ReadUInt32(instance + 0x3C), memory.ReadUInt32(instance + 0x40));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		GollaTwinsBlastMemory.SaveDrawGlobals(memory);
		host.BeginPosedDraw();
		host.SetDepthRange(0xFFFFFFFF, 0x800);
		host.ApplyColor(instance + 0x180);
		host.PrepareBlastDraw(instance);
		host.DrawPosedBlast(instance);
		host.EndPosedDraw();
		host.FinishBlastDraw(instance);
		GollaTwinsBlastMemory.RestoreDrawGlobals(memory);
		host.PopMatrix();
		host.RestoreRenderState();
	}

	/// <summary>The 0x00682C28 tuning initializer: stores 1.0, 8.0 and 1.5 in the three tuning globals.</summary>
	[Original(0x00682C28)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>The 0x00682C48 loader: builds the shared model instance from the asset table's second entry (+0x2C of the record at +8) and stores it (or zero) in the model global; returns it.</summary>
	[Original(0x00682C48)]
	public static uint LoadModel(INativeMemory memory, IGollaTwinsBlastHost host)
	{
		uint model = host.New(0x14);
		if (model != 0)
		{
			uint table = memory.ReadUInt32(memory.ReadUInt32(GollaTwinsBlastMemory.BlastAssetRoot) + 0x42C);
			host.ConstructModelInstance(model, memory.ReadUInt32(memory.ReadUInt32(table + 8) + 0x2C), 0);
		}
		memory.WriteUInt32(ModelGlobal, model);
		return model;
	}
}

/// <summary>The Twins blast's collider object (vtable <c>0x00B38960</c>): its destructors.</summary>
public static class TwinsBlastColliderObject
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B38960;

	/// <summary>The 0x00682CD4 deleting destructor: runs the destructor, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x00682CD4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IGollaTwinsBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00682CF8 destructor: stores the vtable, unregisters the entity, releases its colliders and runs the entity base destructor.</summary>
	[Original(0x00682CF8)]
	public static void Destroy(uint instance, INativeMemory memory, IGollaTwinsBlastHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}
}
