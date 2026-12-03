using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the ancient trap field object (<see cref="AncientTrapObject"/>).</summary>
public interface IAncientTrapHost : INativeObjectHost
{
	/// <summary>0x0063A148: the destructor of the trap's parent class (thiscall).</summary>
	void DestroyParent(uint instance);

	/// <summary>0x0063A198: the constructor of the trap's parent class (thiscall, one argument, ret 4).</summary>
	void ConstructParent(uint instance, uint parent);

	/// <summary>0x0063B2CC: refreshes the trap's linked state before it reacts (thiscall).</summary>
	void RefreshState(uint instance);

	/// <summary>0x00639E90: the parent class's slot 0x5C: sets the linked target (thiscall, two arguments, ret 8), returning a float in st0.</summary>
	float SetTargetInParent(uint instance, uint first, uint second);

	/// <summary>0x0077A1F4: steps the shared entity base (thiscall).</summary>
	void StepBase(uint instance);

	/// <summary>0x007B999C: refreshes the entity's colliders (cdecl, one argument).</summary>
	void RefreshColliders(uint instance);

	/// <summary>0x006946A8: reports the entity's hit source (cdecl, entity and source, -1 for none).</summary>
	void SetHitSource(uint instance, int source);

	/// <summary>0x00770738: the entity linked to the object (thiscall; zero for none).</summary>
	uint GetLinkedEntity(uint instance);

	/// <summary>0x007706B0: links an entity record to the object (thiscall, one argument, ret 4).</summary>
	void SetLinkedEntity(uint instance, uint record);

	/// <summary>0x007714CC: finds the target for a search radius (thiscall, two arguments, ret 8); only the low word of eax is used.</summary>
	ushort FindTarget(uint instance, uint radius, uint mode);

	/// <summary>0x0068D5A8: the entity record of an id (cdecl, one argument).</summary>
	uint GetEntityRecord(uint id);

	/// <summary>0x00685514: activates an entity record (thiscall).</summary>
	void ActivateRecord(uint record);

	/// <summary>0x007A9180: the squared planar distance between two positions, returned in st0 (cdecl, two pointers).</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x006937C8: strikes an entity record at a position (thiscall on the record, four arguments, ret 0x10; the second is a raw float).</summary>
	void StrikeRecord(uint record, uint position, uint strength, uint source, uint flags);

	/// <summary>0x008113BC: clears the object's pending state (cdecl, one argument).</summary>
	void ClearPending(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>Like <see cref="CallVirtual"/> for a function that returns a float in st0.</summary>
	float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005771A4: resets the flash element's level (thiscall).</summary>
	void ResetFlash(uint flash);

	/// <summary>0x0057725C: steps the flash element against a position (thiscall, one argument, ret 4); 1 when it is ready.</summary>
	int StepFlash(uint flash, uint position);

	/// <summary>0x0057739C: starts the flash element (thiscall).</summary>
	void StartFlash(uint flash);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not jitter when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D838: translates the matrix stack head by a vector the caller built on its stack (<c>ecx</c> points at it).</summary>
	void TranslateByLocalVector(ReadOnlySpan<float> vector);

	/// <summary>0x0082D8BC: rotates the matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830B74: translates the matrix stack head (matrix in <c>ecx</c>, three raw float arguments, ret 0xC).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model (cdecl, one argument).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: disables the render state the model draw uses.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the textures of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x006086E8: registers a model and its textures under an id (cdecl, five arguments: id, model, textures, raw float, zero).</summary>
	void RegisterModel(uint id, uint model, uint textures, uint scale, uint flags);

	/// <summary>0x00858736: the C runtime vector constructor (stdcall, five arguments, ret 0x14).</summary>
	void ConstructVector(uint array, uint size, uint count, uint constructor, uint destructor);

	/// <summary>0x008586D6: the C runtime vector destructor (stdcall, four arguments, ret 0x10).</summary>
	void DestructVector(uint array, uint size, uint count, uint destructor);

	/// <summary>0x007B4E84: removes the entity from the field registry (cdecl, one argument).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the entity's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the entity's colliders from a table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007BA834: sets the entity's collision mode (thiscall, one argument, ret 4).</summary>
	void SetCollisionMode(uint instance, uint mode);

	/// <summary>0x007B4F54: registers the entity in the field registry (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B52C4: sets collider flag bits (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, int index, uint bits);

	/// <summary>0x007B51C4: runs the collider pass (cdecl, no arguments).</summary>
	void RunColliderPass();

	/// <summary>0x007B6894: moves the entity against its colliders (thiscall).</summary>
	void MoveWithColliders(uint instance);

	/// <summary>0x007A61A4: the current scene index (cdecl).</summary>
	int GetSceneIndex();

	/// <summary>0x00807AC0: the current area index (cdecl).</summary>
	int GetAreaIndex();

	/// <summary>0x0050B510: looks up the entity of a kind at a position (cdecl, position and kind); zero when none.</summary>
	uint FindEntityAt(uint position, uint kind);

	/// <summary>0x006441F4: constructs a burst effect from a 0x4C byte record (thiscall, parent and record pointer, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x00814298: spawns the scene effect <paramref name="code"/> at a position (cdecl, four arguments).</summary>
	void SpawnSceneEffect(uint code, uint position, uint first, uint second);

	/// <summary>0x008144B0: spawns the scene effect <paramref name="code"/> for an entity at a position (cdecl, five arguments).</summary>
	void SpawnEntityEffect(uint code, uint instance, uint position, uint first, uint second);
}

/// <summary>
/// The ancient trap (bm_o_trap_ancient01.bml) field object, vtable <c>0x00B2D4E0</c>: it tracks a nearby target, strikes it
/// when it is within range and bursts into effects, drawing a model with a flash element on top.
/// </summary>
public static class AncientTrapObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2D4E0;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C67CC;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C67BC;

	/// <summary>The collider table the constructor initializes the colliders from.</summary>
	public const uint ColliderTable = 0x009C67D0;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F1AC;

	/// <summary>The global holding the parent the factory hands the constructor.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the parent the burst effects are constructed with.</summary>
	public const uint EffectParentGlobal = 0x00ACA348;

	/// <summary>The three burst effect templates (0x4C bytes each).</summary>
	public static readonly uint[] EffectTemplates = [0x00933E20, 0x00933DC0, 0x00933D60];

	/// <summary>The table of the sixteen entities the detonation walks.</summary>
	public const uint EntityTable = 0x00AAD6E0;

	/// <summary>The global holding the entity type the detonation reacts to.</summary>
	public const uint EntityTypeGlobal = 0x009CB9A8;

	/// <summary>The global holding the render flags.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The globals holding the render state words saved next to the flags.</summary>
	public const uint RenderStateA = 0x00AF0360;

	/// <summary>The second render state word.</summary>
	public const uint RenderStateB = 0x00AF0364;

	/// <summary>Where the draw saves the render flags.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>Where the draw saves the first render state word.</summary>
	public const uint SavedRenderStateA = 0x00AAB504;

	/// <summary>Where the draw saves the second render state word.</summary>
	public const uint SavedRenderStateB = 0x00AAB500;

	/// <summary>The three globals <see cref="InitializeGlobals"/> sets.</summary>
	public const uint GlobalA = 0x00A8F1A0;

	/// <summary>The second of the three globals.</summary>
	public const uint GlobalB = 0x00A8F1A4;

	/// <summary>The third of the three globals.</summary>
	public const uint GlobalC = 0x00A8F1A8;

	/// <summary>The offset of the array of four flash elements.</summary>
	public const int FlashOffset = 0x360;

	/// <summary>The size of a flash element.</summary>
	public const int FlashSize = 0x1C;

	private static readonly float Zero = F(0x00000000);
	private static readonly float MinusOne = F(0xBF800000);
	private static readonly float BackScale = F(0x41F00000);
	private static readonly float BackOffset = F(0x41F00000);
	private static readonly float SlowScale = F(0x3EA8F5C3);
	private static readonly float One = F(0x3F800000);
	private static readonly float Half = F(0x3F000000);
	private static readonly float JitterScale = F(0x3DCCCCCD);
	private static readonly float JitterDivisor = F(0x47000000);
	private static readonly float JitterOffset = F(0xBD4CCCCD);

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static uint Slot(INativeMemory memory, uint instance, uint offset) => memory.ReadUInt32(memory.ReadUInt32(instance) + offset);

	/// <summary>
	/// The 0x0063A270 step: runs the entity base and the collider refresh; with a negative count at +0x84 it also tells the linked
	/// entity (vtable slot 0x5C with a strength of one) and activates its record when that is a type-1 record flagged in +0x33C.
	/// It ends by clearing the hit source.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A270)]
	public static void StepAndNotifyLinked(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		host.StepBase(instance);
		host.RefreshColliders(instance);
		if (unchecked((int)memory.ReadUInt32(instance + 0x84)) < 0)
		{
			uint linked = host.GetLinkedEntity(instance);
			host.CallVirtualFloat(instance, Slot(memory, instance, 0x5C), [linked, 0x3F800000]);
			if (linked != 0)
			{
				uint id = memory.ReadUInt16(linked + 0x1C);
				if (id < 0x1000)
				{
					uint record = host.GetEntityRecord(id);
					if (unchecked((short)memory.ReadUInt16(record + 0x32C)) == 1 && (memory.ReadUInt32(record + 0x33C) & 1) != 0)
						host.ActivateRecord(record);
				}
			}
		}
		host.SetHitSource(instance, -1);
	}

	/// <summary>
	/// The 0x0063A2F8 strike step: runs the entity base, finds the target for the radius at +0x33C (the word is kept at +0x344) and
	/// links its record. When the linked entity is within the squared range at +0x340 it enters state 3 and strikes a type-1 record;
	/// otherwise the target is dropped.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A2F8)]
	public static void UpdateTargetStrike(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		host.StepBase(instance);
		ushort found = host.FindTarget(instance, memory.ReadUInt32(instance + 0x33C), 0);
		memory.WriteUInt16(instance + 0x344, found);
		if (found == 0xFFFF)
		{
			host.SetLinkedEntity(instance, 0);
			return;
		}
		uint record = host.GetEntityRecord(found);
		host.SetLinkedEntity(instance, record);
		uint linked = host.GetLinkedEntity(instance);
		if (linked == 0)
			return;
		float distance = host.PlanarDistanceSquared(linked + 0x38, instance + 0x38);
		double range = ReadSingle(memory, instance + 0x340);
		if (range * range > distance)
		{
			memory.WriteUInt16(instance + 0x32E, 3);
			if (unchecked((short)memory.ReadUInt16(linked + 0x32C)) == 1)
				host.StrikeRecord(linked, instance + 0x38, memory.ReadUInt32(instance + 0x340), memory.ReadUInt32(instance + 0x84), 0);
			return;
		}
		memory.WriteUInt16(instance + 0x344, 0xFFFF);
		host.SetLinkedEntity(instance, 0);
	}

	/// <summary>The 0x0063A3BC reset: clears the hit source and runs vtable slot 0x144 (the approach step).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A3BC)]
	public static void ResetAndApproach(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		host.SetHitSource(instance, -1);
		host.CallVirtual(instance, Slot(memory, instance, 0x144), []);
	}

	/// <summary>
	/// The 0x0063A3D8 approach step: like <see cref="UpdateTargetStrike"/> up to the range test, but a target inside the squared
	/// range only moves the object to state 2 and a target that is gone drops the link.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A3D8)]
	public static void UpdateTargetApproach(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		host.StepBase(instance);
		ushort found = host.FindTarget(instance, memory.ReadUInt32(instance + 0x33C), 0);
		memory.WriteUInt16(instance + 0x344, found);
		if (found == 0xFFFF)
		{
			host.SetLinkedEntity(instance, 0);
			return;
		}
		uint record = host.GetEntityRecord(found);
		host.SetLinkedEntity(instance, record);
		uint linked = host.GetLinkedEntity(instance);
		if (linked == 0)
		{
			memory.WriteUInt16(instance + 0x344, 0xFFFF);
			host.SetLinkedEntity(instance, 0);
			return;
		}
		float distance = host.PlanarDistanceSquared(linked + 0x38, instance + 0x38);
		double range = ReadSingle(memory, instance + 0x33C);
		if (range * range > distance)
			memory.WriteUInt16(instance + 0x32E, 2);
	}

	/// <summary>The 0x0063A46C deleting destructor: runs the parent destructor, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A46C)]
	public static void DeletingDestroyParent(uint instance, uint flags, IAncientTrapHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), host.DestroyParent, host);

	/// <summary>The 0x0063A490 initializer: sets the three globals at 0x00A8F1A0 to 1.0, 8.0 and 1.5.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0063A490)]
	public static void InitializeGlobals(INativeMemory memory)
	{
		memory.WriteUInt32(GlobalA, 0x3F800000);
		memory.WriteUInt32(GlobalB, 0x41000000);
		memory.WriteUInt32(GlobalC, 0x3FC00000);
	}

	/// <summary>
	/// The 0x0063A4B0 event handler (vtable slot 4, ret 8): for an event record whose word is 4 it runs vtable slot 0x15C first when
	/// <paramref name="flag"/> is 1, then refreshes the state, clears the pending state and sets bit 0 of the word at +8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The event record.</param>
	/// <param name="flag">The flag that selects the burst.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A4B0)]
	public static void HandleEvent(uint instance, uint record, uint flag, INativeMemory memory, IAncientTrapHost host)
	{
		if (unchecked((short)memory.ReadUInt16(record)) != 4)
			return;
		if (flag == 1)
			host.CallVirtual(instance, Slot(memory, instance, 0x15C), []);
		host.RefreshState(instance);
		host.ClearPending(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>The 0x0063A4F8 target setter (vtable slot 0x5C, ret 8): refreshes the state, then forwards both arguments to the parent's setter and returns its float.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The parent setter's float result.</returns>
	[Original(0x0063A4F8)]
	public static float SetTarget(uint instance, uint first, uint second, IAncientTrapHost host)
	{
		host.RefreshState(instance);
		return host.SetTargetInParent(instance, first, second);
	}

	/// <summary>
	/// The factory at 0x0063A518 (cdecl, one argument): allocates 0x3D0 bytes and constructs the trap in them with the parent from
	/// 0x00ACA350. Returns the object, or zero when the allocation fails.
	/// </summary>
	/// <param name="spawn">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0063A518)]
	public static uint Create(uint spawn, INativeMemory memory, IAncientTrapHost host)
	{
		uint instance = host.Allocate(0x3D0);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>The 0x0063A594 release: deletes the archive in 0x00A8F1AC (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A594)]
	public static void ReleaseArchive(INativeMemory memory, IAncientTrapHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x0063A5B4 loader: constructs the 0x440 byte archive from the loader record (stored in 0x00A8F1AC, zero when the
	/// allocation fails) and registers its entry 3 model and textures under id 0x39.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A5B4)]
	public static void Load(INativeMemory memory, IAncientTrapHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3);
		uint textures = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 3);
		host.RegisterModel(0x39, model, textures, 0x41A00000, 0);
	}

	/// <summary>
	/// The 0x0063A66C draw (vtable slot 2): resets the flash element and, when the draw check (slot 9, 400 and 20) passes, draws the
	/// model and its child at the position. While the flash is ready the render state words are saved around slots 6 and 7 of the flash.
	/// Unless paused or the height at +0x6C is positive the position jitters randomly.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A66C)]
	public static void Draw(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		uint flash = instance + FlashOffset;
		uint position = instance + 0x38;
		host.ResetFlash(flash);
		uint ready = host.CallVirtual(instance, Slot(memory, instance, 0x24), [0x43C80000, 0x41A00000]);
		memory.WriteUInt32(instance + 0x348, ready);
		if (ready != 1)
			return;
		if (host.StepFlash(flash, position) == 1)
		{
			uint flags = memory.ReadUInt32(RenderFlags);
			uint stateA = memory.ReadUInt32(RenderStateA);
			uint stateB = memory.ReadUInt32(RenderStateB);
			memory.WriteUInt32(SavedRenderFlags, flags);
			memory.WriteUInt32(SavedRenderStateA, stateA);
			memory.WriteUInt32(SavedRenderStateB, stateB);
			host.CallVirtual(flash, Slot(memory, flash, 0x18), []);
		}
		host.PushMatrix();
		host.TranslateByVector(position);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		if (host.IsPaused() != 1 && !((double)ReadSingle(memory, instance + 0x6C) > Zero))
		{
			float x = (float)((double)host.Rand() / JitterDivisor * JitterScale + JitterOffset);
			float z = (float)((double)host.Rand() / JitterDivisor * JitterScale + JitterOffset);
			host.TranslateByLocalVector([x, 0.0f, z]);
		}
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		uint model = memory.ReadUInt32(instance + 0x34);
		host.PushMatrix();
		host.TranslateMatrix(0, 0, memory.ReadUInt32(instance + 0x6C), 0);
		host.TranslateByVector(model + 8);
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(instance + 0x34) + 4));
		uint child = memory.ReadUInt32(model + 0x2C);
		host.PushMatrix();
		host.TranslateByVector(child + 8);
		host.DisableRenderState();
		host.DrawModel(memory.ReadUInt32(child + 4));
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
		host.PopMatrix();
		if (host.StepFlash(flash, position) != 1)
			return;
		host.CallVirtual(flash, Slot(memory, flash, 0x1C), []);
		memory.WriteUInt32(RenderStateA, memory.ReadUInt32(SavedRenderStateA));
		memory.WriteUInt32(RenderStateB, memory.ReadUInt32(SavedRenderStateB));
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
	}

	/// <summary>The 0x0063A81C destructor: stores <see cref="Vtable"/>, runs the entity destructors, destructs the four flash elements and runs the parent destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A81C)]
	public static void Destroy(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestructVector(instance + FlashOffset, FlashSize, 4, 0x005770EC);
		host.DestroyParent(instance);
	}

	/// <summary>
	/// The 0x0063A8A0 constructor (ret 8): runs the parent constructor with <paramref name="parent"/>, stores the vtable, constructs
	/// the four flash elements, stores the type name and calls vtable slot 5 with <paramref name="spawn"/>. It then copies the
	/// position into the home and previous position fields, takes the model and textures from the archive (entry 3), derives the
	/// ranges and the glow level, clamps the counters, sets the flags and starts the flash elements. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the parent constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063A8A0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IAncientTrapHost host)
	{
		host.ConstructParent(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		host.ConstructVector(instance + FlashOffset, FlashSize, 4, 0x0057713C, 0x005770EC);
		uint vtable = memory.ReadUInt32(instance);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x14), [spawn]);
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x2A4, x);
		memory.WriteUInt32(instance + 0x2A8, y);
		memory.WriteUInt32(instance + 0x2AC, z);
		memory.WriteUInt32(instance + 0x298, memory.ReadUInt32(instance + 0x2A4));
		memory.WriteUInt32(instance + 0x29C, memory.ReadUInt32(instance + 0x2A8));
		memory.WriteUInt32(instance + 0x2A0, memory.ReadUInt32(instance + 0x2AC));
		memory.WriteUInt32(instance + 0x44, memory.ReadUInt32(instance + 0x298));
		memory.WriteUInt32(instance + 0x48, memory.ReadUInt32(instance + 0x29C));
		memory.WriteUInt32(instance + 0x4C, memory.ReadUInt32(instance + 0x2A0));
		host.StepBase(instance);
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3);
		memory.WriteUInt32(instance + 0x34, model);
		uint textures = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 3);

		double glow = (double)unchecked((int)memory.ReadUInt32(instance + 0x8C)) + BackScale;
		double reach = (double)ReadSingle(memory, instance + 0x68) * Half + BackOffset;
		WriteSingle(memory, instance + 0x33C, (float)reach);
		WriteSingle(memory, instance + 0x358, (float)glow);
		memory.WriteUInt32(instance + 0x24, textures);
		memory.WriteUInt16(instance + 0x32E, 0);
		double height = ReadSingle(memory, instance + 0x6C);
		if (!(height > Zero))
			height = Zero;
		double radius = ReadSingle(memory, instance + 0x70);
		if (!(radius > One))
			radius = One;
		WriteSingle(memory, instance + 0x6C, (float)height);
		WriteSingle(memory, instance + 0x70, (float)radius);
		WriteSingle(memory, instance + 0x354, (float)(-height / radius));

		double level = ReadSingle(memory, instance + 0x358);
		if (host.GetSceneIndex() == 0x0A)
			level = ReadSingle(memory, instance + 0x358) * (double)SlowScale;
		if (Zero >= level)
			level = Zero;
		WriteSingle(memory, instance + 0x358, (float)level);
		WriteSingle(memory, instance + 0x35C, (float)level);

		int count = unchecked((int)memory.ReadUInt32(instance + 0x84));
		if (count <= 0)
			count = 0;
		memory.WriteUInt32(instance + 0x84, unchecked((uint)count));
		float rate = host.CallVirtualFloat(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x164), [BitConverter.SingleToUInt32Bits((float)count)]);
		WriteSingle(memory, instance + 0x350, rate);
		int stage = unchecked((int)memory.ReadUInt32(instance + 0x88));
		memory.WriteUInt32(instance + 0x340, 0x41700000);
		if (stage >= 5)
			stage = 5;
		if (stage <= 0)
			stage = 0;
		memory.WriteUInt32(instance + 0x88, unchecked((uint)stage));
		memory.WriteUInt32(instance + 0x34C, unchecked((uint)stage));
		memory.WriteUInt16(instance + 0x344, 0xFFFF);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RefreshColliders(instance);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x60040000);
		host.SetCollisionMode(instance, 0);
		host.RegisterEntity(instance);
		for (uint index = 0; index < 4; index++)
			host.StartFlash(instance + FlashOffset + index * FlashSize);
		return instance;
	}

	/// <summary>
	/// The 0x0063AB4C burst (vtable slot 0x15C): builds three effect records from the templates at 0x00933E20, 0x00933DC0 and 0x00933D60
	/// (position at +0x0C, height again at +0x38, model and textures of archive entries 0 to 2), constructs a 0x234 byte effect from
	/// each, widens the entity found at the position and spawns the scene effect the area selects.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063AB4C)]
	public static void SpawnBurstEffects(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		uint[][] records = new uint[3][];
		for (uint index = 0; index < 3; index++)
		{
			uint[] record = new uint[19];
			for (uint word = 0; word < 19; word++)
				record[word] = memory.ReadUInt32(EffectTemplates[index] + word * 4);
			record[3] = memory.ReadUInt32(instance + 0x38);
			record[4] = memory.ReadUInt32(instance + 0x3C);
			record[5] = memory.ReadUInt32(instance + 0x40);
			record[14] = memory.ReadUInt32(instance + 0x3C);
			record[16] = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index);
			record[17] = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), index);
			records[index] = record;
		}
		foreach (uint[] record in records)
		{
			uint effect = host.Allocate(0x234);
			if (effect != 0)
				host.ConstructEffect(effect, memory.ReadUInt32(EffectParentGlobal), record);
		}
		uint found = host.FindEntityAt(instance + 0x38, 0x8B);
		if (found != 0)
		{
			memory.WriteUInt32(found + 0x44, 0x3FA00000);
			memory.WriteUInt32(found + 0x48, 0x3FA00000);
		}
		uint code = host.GetAreaIndex() switch
		{
			0x13 or 0x14 => 0x495u,
			0x15 or 0x16 => 0x4ACu,
			0x1C or 0x1D => 0x4F8u,
			0x22 => 0x542u,
			0x23 => 0x51Eu,
			_ => 0x483u,
		};
		host.SpawnSceneEffect(code, instance + 0x38, 0, 0);
	}

	/// <summary>
	/// The 0x0063AFD0 countdown (vtable slot 0x150): runs the entity base and counts the timer at +0x35C down by one. When it runs
	/// out the collider flags are set, the object is moved, every consecutive matching entity of the table is told to fire (slot 0x60) and
	/// to settle (slot 0x68) and the linked entity is told with strength one. It ends by clearing the hit source and spawning the entity
	/// effect of the area.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063AFD0)]
	public static void CountDownAndDetonate(uint instance, INativeMemory memory, IAncientTrapHost host)
	{
		host.StepBase(instance);
		double timer = (double)MinusOne + ReadSingle(memory, instance + 0x35C);
		WriteSingle(memory, instance + 0x35C, (float)timer);
		if (!(timer >= Zero))
		{
			memory.WriteUInt32(memory.ReadUInt32(instance + 0xA4) + 0x0C, 0x41700000);
			host.SetColliderFlags(instance, 0, 0x100);
			host.RunColliderPass();
			host.MoveWithColliders(instance);
			for (uint slot = 0; slot < 0x40; slot += 4)
			{
				uint entity = memory.ReadUInt32(EntityTable + slot);
				if (entity == 0 || memory.ReadUInt16(entity + 0x96) != 1 || memory.ReadUInt32(entity + 4) != memory.ReadUInt32(EntityTypeGlobal))
					break;
				host.CallVirtualFloat(entity, Slot(memory, entity, 0x60), [instance, memory.ReadUInt32(instance + 0x34C), memory.ReadUInt32(instance + 0x350), 0, 0xFFFFFFFF, 0xFFFFFFFF]);
				if (unchecked((int)memory.ReadUInt32(instance + 0x34C)) < 5)
					host.CallVirtual(entity, Slot(memory, entity, 0x68), [instance, 0]);
			}
			uint linked = host.GetLinkedEntity(instance);
			host.CallVirtualFloat(instance, Slot(memory, instance, 0x5C), [linked, 0x3F800000]);
		}
		host.SetHitSource(instance, -1);
		uint area = unchecked((uint)host.GetAreaIndex());
		uint code = area switch
		{
			8 or 9 or 10 => 0x489u,
			0x15 or 0x16 => 0x4B5u,
			_ => 0u,
		};
		if (code != 0)
			host.SpawnEntityEffect(code, instance, instance + 0x38, 0, 0);
	}
}
