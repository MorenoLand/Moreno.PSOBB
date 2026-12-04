using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the Episode 4 cactus field objects (<c>bm_obj_ep4_sabotena.bml</c>) at <c>0x0067610C..0x00677033</c>: the plain cactus on vtable <c>0x00B36A80</c>,
/// the breakable cactus on <c>0x00B36D60</c> and the needle burst it releases on <c>0x00B36EC0</c>.
/// </summary>
public interface ISabotenaCactusHost : INativeObjectHost
{
	/// <summary>0x004066A8: deletes a model archive, freeing it when bit 0 of the flags is set (thiscall, one argument, ret 4).</summary>
	void DeleteBank(uint bank, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion record <paramref name="index"/> of the archive (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00770748: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x0064DF84: the model entity base constructor (thiscall, parent and spawn record, ret 8).</summary>
	void ConstructModelBase(uint instance, uint parent, uint spawn);

	/// <summary>0x00770660: the field entity base destructor (thiscall).</summary>
	void DestroyFieldBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x006111BC: destroys the ambient fade object embedded in the entity (thiscall).</summary>
	void DestroyAmbientFade(uint fade);

	/// <summary>Calls the vtable slot 5 function <paramref name="function"/> (read from the vtable of the class) with the object in <c>ecx</c> and the spawn record (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x007B9A88: initializes the collider set from a template (thiscall, template and count, ret 8).</summary>
	void ApplyColliderTemplate(uint instance, uint template, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B52C4: sets bits in the flag word of collider <paramref name="index"/> (thiscall, index and bits, ret 8).</summary>
	void SetColliderFlagBits(uint instance, uint index, uint bits);

	/// <summary>0x007B52EC: clears bits in the flag word of collider <paramref name="index"/> (thiscall, index and bits, ret 8).</summary>
	void ClearColliderFlagBits(uint instance, uint index, uint bits);

	/// <summary>0x007706B0: stores the target entity of the object, or clears it for zero (thiscall, one argument, ret 4).</summary>
	void SetTargetEntity(uint instance, uint entity);

	/// <summary>0x00770738: the entity the object currently targets (thiscall); zero for none.</summary>
	uint GetTargetEntity(uint instance);

	/// <summary>0x007714CC: finds the player within <paramref name="rangeBits"/> (a float) and writes the offset to it into <paramref name="direction"/> (thiscall, range and record address, ret 8); returns the id in the low word, 0xFFFF for none.</summary>
	uint FindPlayerDirection(uint instance, uint rangeBits, Span<uint> direction);

	/// <summary>0x007B4D18: the entity with the id in the low word of <paramref name="id"/> (cdecl, one argument); zero for none.</summary>
	uint FindEntityById(uint id);

	/// <summary>0x007A9018: the absolute difference of two angles as a 16-bit value (cdecl, two arguments).</summary>
	uint AngleDistance(uint first, uint second);

	/// <summary>0x00771C8C: whether the point is reachable from the object (thiscall, three float words and a flag, ret 0x10).</summary>
	uint IsPointReachable(uint instance, uint x, uint y, uint z, uint flag);

	/// <summary>0x00772358: turns the object towards its target by at most <paramref name="maxStep"/> (thiscall, one argument, ret 4).</summary>
	void TurnTowardsTarget(uint instance, uint maxStep);

	/// <summary>0x00677034: the needle burst's step for state 0 (thiscall).</summary>
	void StepBurstSpawnState(uint instance);

	/// <summary>Calls the object's vtable slot 18 function <paramref name="function"/> with a float word and the yaw (thiscall, two arguments, ret 8; the float it leaves in <c>st0</c> is dropped).</summary>
	void CallVirtualTurn(uint function, uint instance, uint speedBits, uint yaw);

	/// <summary>Calls the object's vtable slot 81 function <paramref name="function"/> (thiscall, no arguments).</summary>
	void CallVirtualChunks(uint function, uint instance);

	/// <summary>Calls the player's vtable slot 24 function <paramref name="function"/> with the object in <c>ecx</c> and six stack arguments (ret 0x18).</summary>
	void CallVirtualPlayerEffect(uint function, uint player, uint source, uint kind, uint amountBits, uint zero, uint first, uint second);

	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA50: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x004F7C84: whether the debug display is on (cdecl); zero when it is off.</summary>
	uint IsDebugDisplayEnabled();

	/// <summary>0x0064D8C8: the model entity base step (thiscall).</summary>
	void StepModelBase(uint instance);

	/// <summary>0x0050B510: spawns a sprite of kind <paramref name="kind"/> at the position vector (cdecl, two arguments); zero on failure.</summary>
	uint SpawnSprite(uint position, uint kind);

	/// <summary>0x00508EE4: sets the color word of a sprite and bit 0x100 of its flags (thiscall, one argument, ret 4).</summary>
	void SetSpriteFlags(uint sprite, uint flags);

	/// <summary>0x00508DAC: sets the value of a sprite (thiscall, one argument, ret 4).</summary>
	void SetSpriteValue(uint sprite, uint value);

	/// <summary>0x006441F4: constructs an effect object with its 19 parameter dwords (thiscall, ret 8).</summary>
	void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters);

	/// <summary>0x008587A5: the C library <c>rand</c> (cdecl).</summary>
	uint Random();

	/// <summary>0x008144B0: plays a positional sound for an owner (cdecl, five arguments).</summary>
	void PlayPositionalSound(uint sound, uint owner, uint position, uint first, uint second);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to the vector at <paramref name="target"/> (<c>ecx</c>), in place.</summary>
	void AddVector(uint target, uint addend);

	/// <summary>0x0077FFFC: traces a segment between two positions against the collision mask (cdecl, three arguments); nonzero for a hit.</summary>
	uint TraceSegment(uint from, uint to, uint mask);

	/// <summary>0x007B999C: updates the world centers of the colliders of the object (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B8338: whether the player is within a float range of the object (thiscall, player and range, ret 8).</summary>
	uint IsPlayerInRange(uint instance, uint player, uint rangeBits);

	/// <summary>0x008113BC: sets bit 3 of the word at +2 of the record at +0x80 of the object (cdecl, one argument); 1 when there is such a record.</summary>
	uint RaiseObjectRecordFlag(uint instance);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, zero for the stack head; angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three raw float words (matrix in <c>ecx</c>, zero for the stack head; ret 12).</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint list);

	/// <summary>0x0082E760: draws a model plainly (cdecl, one argument).</summary>
	void DrawModel(uint model);

	/// <summary>0x00830A28: draws a model at the frame given as a raw float word (cdecl, model, motion record and frame).</summary>
	void DrawModelFrame(uint model, uint motion, uint frame);
}

/// <summary>Reads and writes the float fields of the cactus objects and shares the animation limit arithmetic.</summary>
internal static class SabotenaCactusMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	public static double ReadDouble(INativeMemory memory, uint address) =>
		BitConverter.UInt64BitsToDouble(((ulong)memory.ReadUInt32(address + 4) << 32) | memory.ReadUInt32(address));

	/// <summary>
	/// The animation length the objects store at +0xC4: the frame count at +4 of the motion record as an integer, plus the float at <paramref name="correctionTable"/>
	/// indexed by the sign bit of that count.
	/// </summary>
	public static float AnimationLimit(uint motion, uint correctionTable, INativeMemory memory)
	{
		uint frames = memory.ReadUInt32(motion + 4);
		return (float)((double)unchecked((int)frames) + ReadSingle(memory, unchecked(correctionTable + (frames >> 31) * 4)));
	}
}

/// <summary>The three floats the tuning initializer stores at <c>0x00A8FEF8</c>.</summary>
public static class SabotenaCactusTuning
{
	/// <summary>The first tuning global.</summary>
	public const uint FirstGlobal = 0x00A8FEF8;

	/// <summary>The 0x006762C4 initializer: stores 1.0, 8.0 and 1.5 at <see cref="FirstGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006762C4)]
	public static void Initialize(INativeMemory memory)
	{
		memory.WriteUInt32(FirstGlobal, 0x3F800000);
		memory.WriteUInt32(FirstGlobal + 4, 0x41000000);
		memory.WriteUInt32(FirstGlobal + 8, 0x3FC00000);
	}
}

/// <summary>
/// The plain cactus (vtable <c>0x00B36A80</c>, 0x340 bytes) and the resources it shares: the cactus archive at <c>0x00A8FF20</c> that <see cref="LoadResources"/> builds from
/// <c>bm_obj_ep4_sabotena.bml</c>, and the link globals at <c>0x00A8FF04..0x00A8FF1C</c> that it clears.
/// </summary>
public static class SabotenaPlainCactus
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36A80;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x340;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B36A94;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9B44;

	/// <summary>The collider templates, 44 bytes for each kind.</summary>
	public const uint ColliderTemplates = 0x009C9AA0;

	/// <summary>The loader record of <c>bm_obj_ep4_sabotena.bml</c>.</summary>
	public const uint LoaderRecord = 0x009C9B34;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FF20;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The 0x0067610C function: deletes the archive (0x004066A8, flags 1) and clears its global; a null global is left alone.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067610C)]
	public static void ReleaseResources(INativeMemory memory, ISabotenaCactusHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteBank(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x0067612C factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0067612C)]
	public static uint Create(uint spawn, INativeMemory memory, ISabotenaCactusHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006761A8 constructor (thiscall, parent and spawn record, ret 8): runs the field entity base constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5,
	/// registers the collider template of the kind at +0x84 (a kind beyond the templates points past them, as the original does) and the entity, sets collider 0 to 0x1080, scales the model bounds and binds the archive entries.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006761A8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISabotenaCactusHost host)
	{
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		uint kind = memory.ReadUInt32(instance + 0x84);
		host.ApplyColliderTemplate(instance, unchecked(ColliderTemplates + kind * 44), 1);
		host.RegisterEntity(instance);
		host.SetColliderFlagBits(instance, 0, 0x1080);
		ScaleModelBounds(instance, memory);
		BindArchiveEntries(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x00676268 function: stores the integer at +0x88 as a float at +0x33C and multiplies the floats at +0xC and +0x10 of the record at +0xA4 by the scale at +0x68.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00676268)]
	public static void ScaleModelBounds(uint instance, INativeMemory memory)
	{
		SabotenaCactusMemory.WriteSingle(memory, instance + 0x33C, unchecked((int)memory.ReadUInt32(instance + 0x88)));
		uint record = memory.ReadUInt32(instance + 0xA4);
		SabotenaCactusMemory.WriteSingle(memory, record + 0xC, (float)((double)SabotenaCactusMemory.ReadSingle(memory, record + 0xC) * SabotenaCactusMemory.ReadSingle(memory, instance + 0x68)));
		record = memory.ReadUInt32(instance + 0xA4);
		SabotenaCactusMemory.WriteSingle(memory, record + 0x10, (float)((double)SabotenaCactusMemory.ReadSingle(memory, record + 0x10) * SabotenaCactusMemory.ReadSingle(memory, instance + 0x68)));
	}

	/// <summary>The 0x00676294 function: stores the archive model of the kind at +0x84 at +0x34 and its texture list at +0x24.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676294)]
	public static void BindArchiveEntries(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
	}

	/// <summary>
	/// The 0x006762E4 loader: constructs the archive from <see cref="LoaderRecord"/> (when the allocation of 0x440 bytes worked), stores it in <see cref="ArchiveGlobal"/>
	/// (zero when the allocation failed) and clears the link globals.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006762E4)]
	public static void LoadResources(INativeMemory memory, ISabotenaCactusHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		ResetLinkGlobals(memory);
	}

	/// <summary>The 0x00676374 function: sets the four words at 0x00A8FF04, 0x00A8FF06, 0x00A8FF08 and 0x00A8FF0A to 0xFFFF and the dwords at 0x00A8FF0C..0x00A8FF1C to zero.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00676374)]
	public static void ResetLinkGlobals(INativeMemory memory)
	{
		memory.WriteUInt16(0x00A8FF04, 0xFFFF);
		memory.WriteUInt16(0x00A8FF06, 0xFFFF);
		memory.WriteUInt32(0x00A8FF1C, 0);
		memory.WriteUInt32(0x00A8FF0C, 0);
		memory.WriteUInt32(0x00A8FF10, 0);
		memory.WriteUInt32(0x00A8FF14, 0);
		memory.WriteUInt16(0x00A8FF08, 0xFFFF);
		memory.WriteUInt32(0x00A8FF18, 0);
		memory.WriteUInt16(0x00A8FF0A, 0xFFFF);
	}
}

/// <summary>
/// The needle burst (vtable <c>0x00B36EC0</c>, 0x344 bytes) the breakable cactus releases: it has three states at +0x32E (0 spawning, 1 chasing a player, 2 flying), plays the animation
/// of the archive table entry at <c>0x00A8FF38 + kind * 4</c> and hurts the players it touches, remembering them in the bit mask at +0x340.
/// </summary>
public static class SabotenaNeedleBurst
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36EC0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x344;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9CA0;

	/// <summary>The collider templates, 44 bytes for each kind.</summary>
	public const uint ColliderTemplates = 0x009C9BC0;

	/// <summary>The table of archives, one for each kind.</summary>
	public const uint ArchiveTable = 0x00A8FF38;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The global holding the area the players must be in.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The global indexing the damage table.</summary>
	public const uint DifficultyGlobal = 0x00A9CD68;

	/// <summary>The damage table indexed by <see cref="DifficultyGlobal"/>.</summary>
	public const uint DamageTable = 0x0093ACCC;

	/// <summary>
	/// The 0x00676460 deleting destructor (vtable slot 0, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676460)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISabotenaCactusHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00676484 destructor: stores <see cref="Vtable"/>, unregisters the entity (0x007B4E84), releases the colliders (0x007B9C8C) and runs the field entity base destructor (0x00770660).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676484)]
	public static void Destroy(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x006765C0 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record (the breakable cactus passes itself). Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x006765C0)]
	public static uint Create(uint spawn, INativeMemory memory, ISabotenaCactusHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0067663C constructor (thiscall, parent and spawn record, ret 8): runs the field entity base constructor, stores the vtable and descriptor, copies the position (three times), +0x60 and
	/// the kind from the spawn record, clears the target and the state, starts the animation of the kind's archive, then registers the collider template and the entity. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067663C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISabotenaCactusHost host)
	{
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		uint x = memory.ReadUInt32(spawn + 0x38);
		uint y = memory.ReadUInt32(spawn + 0x3C);
		uint z = memory.ReadUInt32(spawn + 0x40);
		memory.WriteUInt32(instance + 0x50, x);
		memory.WriteUInt32(instance + 0x54, y);
		memory.WriteUInt32(instance + 0x58, z);
		memory.WriteUInt32(instance + 0x44, x);
		memory.WriteUInt32(instance + 0x48, y);
		memory.WriteUInt32(instance + 0x4C, z);
		memory.WriteUInt32(instance + 0x38, x);
		memory.WriteUInt32(instance + 0x3C, y);
		memory.WriteUInt32(instance + 0x40, z);
		memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(spawn + 0x60));
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(spawn + 0x84));
		memory.WriteUInt32(instance + 0x340, 0);
		host.SetTargetEntity(instance, 0);
		memory.WriteUInt16(instance + 0x32E, 0);
		uint motion = host.GetArchiveMotion(ArchiveOf(instance, memory), 0);
		memory.WriteUInt32(instance + 0xC0, 0);
		memory.WriteUInt32(instance + 0xF8, motion);
		memory.WriteUInt32(instance + 0xC8, 0x3F800000);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0xC4, SabotenaCactusMemory.AnimationLimit(motion, 0x0093AC78, memory));
		BindArchiveEntries(instance, memory, host);
		host.ApplyColliderTemplate(instance, unchecked(ColliderTemplates + memory.ReadUInt32(instance + 0x33C) * 44), 1);
		host.SetColliderFlagBits(instance, 0, 0x1F00);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>
	/// The 0x00676784 function: stores the model, the texture list and the motion record 0 of the archive of the kind at +0x33C at +0x34, +0x24 and +0xF8.
	/// The archive table is indexed by the kind without a range check, as in the original.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676784)]
	public static void BindArchiveEntries(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(ArchiveOf(instance, memory), 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(ArchiveOf(instance, memory), 0));
		memory.WriteUInt32(instance + 0xF8, host.GetArchiveMotion(ArchiveOf(instance, memory), 0));
	}

	/// <summary>
	/// The 0x00676D00 function (thiscall, one argument, ret 4): sets the bit of the player id in the mask at +0x340 (the shift count wraps at 32, as on the hardware).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="player">The player id.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00676D00)]
	public static void MarkPlayerHit(uint instance, uint player, INativeMemory memory) =>
		memory.WriteUInt32(instance + 0x340, memory.ReadUInt32(instance + 0x340) | (1u << unchecked((int)player)));

	/// <summary>
	/// The 0x00676D18 step (vtable slot 1): advances the animation time at +0xC0 (wrapping at the limit +0xC4), refreshes the center at +0x300 and plays sound 0x6BF; then state 0 runs
	/// <see cref="ISabotenaCactusHost.StepBurstSpawnState"/>, state 1 runs <see cref="StepChasing"/> and state 2 moves the center and traces it against the walls (a hit flags the object),
	/// otherwise hurting every player that is in range, not yet hit and in the same area, with the chance given by the difficulty table.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676D18)]
	public static void Step(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		if (host.IsDebugDisplayEnabled() != 0)
			return;
		double sum = (double)SabotenaCactusMemory.ReadSingle(memory, instance + 0xC0) + SabotenaCactusMemory.ReadSingle(memory, instance + 0xC8);
		float limit = SabotenaCactusMemory.ReadSingle(memory, instance + 0xC4);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0xC0, limit > sum ? (float)sum : (float)(sum - limit));
		SabotenaCactusMemory.WriteSingle(memory, instance + 0x304, (float)((double)SabotenaCactusMemory.ReadSingle(memory, 0x0093ACB8) + SabotenaCactusMemory.ReadSingle(memory, instance + 0x3C)));
		memory.WriteUInt32(instance + 0x308, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0x300, memory.ReadUInt32(instance + 0x38));
		uint position = instance + 0x38;
		host.PlayPositionalSound(0x6BF, instance, position, 0, 0);
		short state = unchecked((short)memory.ReadUInt16(instance + 0x32E));
		if (state == 0)
		{
			host.StepBurstSpawnState(instance);
			return;
		}
		if (state == 1)
		{
			StepChasing(instance, memory, host);
			return;
		}
		if (state != 2)
			return;
		memory.WriteUInt32(instance + 0x310, 0);
		memory.WriteUInt32(instance + 0x44, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x48, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x4C, memory.ReadUInt32(instance + 0x40));
		host.AddVector(position, instance + 0x30C);
		if (host.TraceSegment(instance + 0x44, position, 0x1EEF) != 0)
		{
			memory.WriteUInt16(instance + 8, unchecked((ushort)(memory.ReadUInt16(instance + 8) | 1)));
			return;
		}
		host.UpdateColliderCenters(instance);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			if (memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(AreaGlobal))
				continue;
			if ((memory.ReadUInt32(player + 0x30) & 0x4000E00) != 0)
				continue;
			if ((memory.ReadUInt32(instance + 0x340) & (1u << (int)slot)) != 0)
				continue;
			if (host.IsPlayerInRange(instance, player, 0x42C80000) == 0)
				continue;
			double roll = (double)unchecked((int)host.Random()) / SabotenaCactusMemory.ReadSingle(memory, 0x0093ACAC) * SabotenaCactusMemory.ReadSingle(memory, 0x0093ACA8);
			float chance = SabotenaCactusMemory.ReadSingle(memory, unchecked(DamageTable + memory.ReadUInt32(DifficultyGlobal) * 4));
			if (!(roll >= chance))
			{
				float amount = (float)((double)chance * SabotenaCactusMemory.ReadSingle(memory, 0x0093ACA4));
				host.CallVirtualPlayerEffect(memory.ReadUInt32(memory.ReadUInt32(player) + 0x60), player, instance, 0x10, BitConverter.SingleToUInt32Bits(amount), 0, 0xFFFFFFFF, 0xFFFFFFFF);
			}
			MarkPlayerHit(instance, memory.ReadUInt16(player + 0x1C), memory);
		}
	}

	/// <summary>
	/// The 0x00676EF4 function (state 1 of <see cref="Step"/>): without a target it looks for a player within 200.0 and, when the angle to him is within 0x2000 of the yaw, targets that entity;
	/// with a target it turns towards it when it is reachable. When the animation time plus its step has reached the limit it calls vtable slot 18 with (2.5, yaw), enters state 2 and restarts the animation at motion 2.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676EF4)]
	public static void StepChasing(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		uint target = host.GetTargetEntity(instance);
		if (target == 0)
		{
			Span<uint> direction = stackalloc uint[3];
			uint found = host.FindPlayerDirection(instance, 0x43480000, direction);
			if (unchecked((ushort)found) != 0xFFFF)
			{
				double angle = Math.Atan2(BitConverter.UInt32BitsToSingle(direction[0]), BitConverter.UInt32BitsToSingle(direction[2]))
					* SabotenaCactusMemory.ReadDouble(memory, 0x0093AC60) / SabotenaCactusMemory.ReadDouble(memory, 0x0093AC58);
				int turn = FloatingPointMath.TruncateToInt32(angle);
				if (host.AngleDistance(memory.ReadUInt32(instance + 0x60), unchecked((uint)turn)) < 0x2000)
					host.SetTargetEntity(instance, host.FindEntityById(found));
			}
		}
		else if (host.IsPointReachable(instance, memory.ReadUInt32(target + 0x38), memory.ReadUInt32(target + 0x3C), memory.ReadUInt32(target + 0x40), 1) != 0)
		{
			host.TurnTowardsTarget(instance, 0x100);
		}
		double next = (double)SabotenaCactusMemory.ReadSingle(memory, instance + 0xC0) + SabotenaCactusMemory.ReadSingle(memory, instance + 0xC8);
		if (!(next >= SabotenaCactusMemory.ReadSingle(memory, instance + 0xC4)))
			return;
		host.CallVirtualTurn(memory.ReadUInt32(memory.ReadUInt32(instance) + 0x48), instance, 0x40200000, memory.ReadUInt32(instance + 0x60));
		memory.WriteUInt16(instance + 0x32E, 2);
		uint motion = host.GetArchiveMotion(ArchiveOf(instance, memory), 2);
		memory.WriteUInt32(instance + 0xC0, 0);
		memory.WriteUInt32(instance + 0xF8, motion);
		memory.WriteUInt32(instance + 0xC8, 0x3F800000);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0xC4, SabotenaCactusMemory.AnimationLimit(motion, 0x0093AC50, memory));
	}

	private static uint ArchiveOf(uint instance, INativeMemory memory) =>
		memory.ReadUInt32(unchecked(ArchiveTable + memory.ReadUInt32(instance + 0x33C) * 4));
}

/// <summary>
/// The breakable cactus (vtable <c>0x00B36D60</c>, 0x374 bytes) on the model entity base: it draws one archive model, counts down while a player is near and releases a needle burst, and
/// once hit breaks into three chunks and a sprite. The state word at +0x32E is 1 once it is broken.
/// </summary>
public static class SabotenaBreakableCactus
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36D60;

	/// <summary>The vtable of the base class the destructor leaves on the object.</summary>
	public const uint BaseVtable = 0x00B25C20;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x374;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B36D74;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9C9C;

	/// <summary>The collider templates, 44 bytes for each kind.</summary>
	public const uint ColliderTemplates = 0x009C9B60;

	/// <summary>The global holding the archive of the breakable cactus.</summary>
	public const uint ArchiveGlobal = 0x00A8FF40;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The global the chunk constructor receives as its parent.</summary>
	public const uint ChunkParentGlobal = 0x00ACA34C;

	/// <summary>The template of the three chunk records, 0x4C bytes each.</summary>
	public const uint ChunkTemplate = 0x0093AB60;

	/// <summary>The global holding the slot of the player the cactus watches.</summary>
	public const uint WatchedSlotGlobal = 0x00A9C4F4;

	/// <summary>The 0x00676ABC function: deletes the archive (0x004066A8, flags 1) and clears its global; a null global is left alone.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676ABC)]
	public static void ReleaseResources(INativeMemory memory, ISabotenaCactusHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteBank(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x006763B4 deleting destructor (vtable slot 0, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006763B4)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ISabotenaCactusHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x006763D8 destructor: stores <see cref="Vtable"/>, unregisters the entity (0x007B4E84) and releases the colliders (0x007B9C8C), then stores <see cref="BaseVtable"/>, destroys the ambient fade at +0x348
	/// (0x006111BC) and runs the field entity base destructor (0x00770660).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006763D8)]
	public static void Destroy(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyAmbientFade(instance + 0x348);
		host.DestroyFieldBase(instance);
	}

	/// <summary>
	/// The 0x006764EC step (vtable slot 82): runs the model entity base step, advances the animation time at +0xC0 while it is below the limit, and counts +0x370 down for every call while the watched
	/// player is within the squared range at 0x0093AD24; when it reaches zero it releases a needle burst (copying the word at +0x28 to it), restarts at 300 and spawns sprite 0xF3 at +0x300.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006764EC)]
	public static void StepPlayerProximity(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		if (host.IsDebugDisplayEnabled() != 0)
			return;
		host.StepModelBase(instance);
		float time = SabotenaCactusMemory.ReadSingle(memory, instance + 0xC0);
		if (!(time >= SabotenaCactusMemory.ReadSingle(memory, instance + 0xC4)))
			SabotenaCactusMemory.WriteSingle(memory, instance + 0xC0, (float)((double)time + SabotenaCactusMemory.ReadSingle(memory, 0x0093AD28)));
		uint player = host.GetPlayer(memory.ReadUInt32(WatchedSlotGlobal));
		if (player == 0)
			return;
		double distance = host.PlanarDistanceSquared(instance + 0x38, player + 0x38);
		if (distance >= SabotenaCactusMemory.ReadSingle(memory, 0x0093AD24))
			return;
		int count = unchecked((int)memory.ReadUInt32(instance + 0x370) - 1);
		memory.WriteUInt32(instance + 0x370, unchecked((uint)count));
		if (count > 0)
			return;
		uint burst = SabotenaNeedleBurst.Create(instance, memory, host);
		if (burst != 0)
			memory.WriteUInt16(burst + 0x28, memory.ReadUInt16(instance + 0x28));
		memory.WriteUInt32(instance + 0xC0, 0);
		memory.WriteUInt32(instance + 0x370, 0x12C);
		uint sprite = host.SpawnSprite(instance + 0x300, 0xF3);
		if (sprite == 0)
			return;
		host.SetSpriteFlags(sprite, 0xFFBFFF3F);
		host.SetSpriteValue(sprite, 0x40000000);
	}

	/// <summary>
	/// The 0x006767D4 draw (vtable slot 83): unless the model at +0x34 is missing or the cactus is broken it pushes the matrix, translates to +0x38, turns by the yaw at +0x60, scales by +0x68, +0x6C, +0x68,
	/// binds the textures at +0x24 and draws the model, at the frame +0xC0 of the motion at +0xF8 while that is below the limit +0xC4, otherwise plainly; then pops the matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006767D4)]
	public static void Draw(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		if (memory.ReadUInt32(instance + 0x34) == 0)
			return;
		if (unchecked((short)memory.ReadUInt16(instance + 0x32E)) == 1)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint scale = memory.ReadUInt32(instance + 0x68);
		host.ScaleMatrix(0, scale, memory.ReadUInt32(instance + 0x6C), scale);
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		uint frame = memory.ReadUInt32(instance + 0xC0);
		if (!(BitConverter.UInt32BitsToSingle(frame) >= SabotenaCactusMemory.ReadSingle(memory, instance + 0xC4)))
			host.DrawModelFrame(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xF8), frame);
		else
			host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00676854 hit handler (vtable slot 4, ret 8): does nothing unless the word of the hit record is 1. Otherwise, when <paramref name="spawnBurst"/> is nonzero it runs the object's
	/// vtable slot 81 (<see cref="SpawnChunks"/>) and releases a needle burst; then it clears collider 0's bit 1, flags the object record, enters state 1 and sets bit 0 of the word at +8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="hit">The hit record.</param>
	/// <param name="spawnBurst">Whether the break spawns the chunks and the burst.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676854)]
	public static void Hit(uint instance, uint hit, uint spawnBurst, INativeMemory memory, ISabotenaCactusHost host)
	{
		if (unchecked((short)memory.ReadUInt16(hit)) != 1)
			return;
		if (spawnBurst != 0)
		{
			host.CallVirtualChunks(memory.ReadUInt32(memory.ReadUInt32(instance) + 0x144), instance);
			SabotenaNeedleBurst.Create(instance, memory, host);
		}
		host.ClearColliderFlagBits(instance, 0, 1);
		host.RaiseObjectRecordFlag(instance);
		memory.WriteUInt16(instance + 0x32E, 1);
		memory.WriteUInt16(instance + 8, unchecked((ushort)(memory.ReadUInt16(instance + 8) | 1)));
	}

	/// <summary>
	/// The 0x006768B0 function (vtable slot 81): copies the three chunk records of <see cref="ChunkTemplate"/> and fills each with the position, the archive model and textures of entries 2 to 4 of the
	/// archive at <see cref="ArchiveGlobal"/> and the scale of the kind at +0x84 (0.5 or 1.0), and constructs one effect object (0x234 bytes) from each, then spawns sprite 0x45 at +0x38 and recolors it.
	/// The original indexes a two-entry stack table with the kind without a range check, so a kind of 2 or 3 reads its frame (modelled as 0 and the previous allocation).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006768B0)]
	public static void SpawnChunks(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		Span<uint> records = stackalloc uint[57];
		for (uint index = 0; index < 57; index++)
			records[(int)index] = memory.ReadUInt32(ChunkTemplate + index * 4);
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		for (int chunk = 0; chunk < 3; chunk++)
		{
			int baseIndex = chunk * 19;
			records[baseIndex + 3] = x;
			records[baseIndex + 4] = y;
			records[baseIndex + 5] = z;
			records[baseIndex + 14] = y;
			records[baseIndex + 16] = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), (uint)(chunk + 2));
			records[baseIndex + 17] = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), (uint)(chunk + 2));
		}
		uint kind = memory.ReadUInt32(instance + 0x84);
		uint previousAllocation = 0;
		for (int chunk = 0; chunk < 3; chunk++)
		{
			uint scale = kind == 0 ? 0x3F000000 : kind == 1 ? 0x3F800000 : kind == 3 ? previousAllocation : 0;
			records[chunk * 19 + 15] = scale;
			uint effect = host.Allocate(0x234);
			previousAllocation = effect;
			if (effect != 0)
				host.ConstructEffect(effect, memory.ReadUInt32(ChunkParentGlobal), records.Slice(chunk * 19, 19));
		}
		uint sprite = host.SpawnSprite(instance + 0x38, 0x45);
		if (sprite == 0)
			return;
		host.SetSpriteFlags(sprite, 0xFFBFFF3F);
		memory.WriteUInt16(sprite + 0x2E, unchecked((ushort)(memory.ReadUInt16(sprite + 0x2E) | 8)));
		memory.WriteUInt32(sprite + 0x64, 0x40000000);
		host.SetSpriteValue(sprite, 0x3F400000);
	}

	/// <summary>The 0x00676ADC factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00676ADC)]
	public static uint Create(uint spawn, INativeMemory memory, ISabotenaCactusHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00676B58 constructor (thiscall, parent and spawn record, ret 8): runs the model entity base constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5, rolls the
	/// countdown at +0x370, selects the kind, registers the collider template and the entity, scales the bound at +0xC of the record at +0xA4, places the center and sets +0x364 to 1000.0. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00676B58)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISabotenaCactusHost host)
	{
		host.ConstructModelBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		double roll = (double)unchecked((int)host.Random()) / SabotenaCactusMemory.ReadSingle(memory, 0x0093ACFC) * SabotenaCactusMemory.ReadSingle(memory, 0x0093AD00);
		memory.WriteUInt32(instance + 0x370, unchecked((uint)FloatingPointMath.TruncateToInt32(roll)));
		SelectKind(instance, memory, host);
		host.ApplyColliderTemplate(instance, unchecked(ColliderTemplates + memory.ReadUInt32(instance + 0x84) * 44), 1);
		host.RegisterEntity(instance);
		uint record = memory.ReadUInt32(instance + 0xA4);
		SabotenaCactusMemory.WriteSingle(memory, record + 0xC, (float)((double)SabotenaCactusMemory.ReadSingle(memory, record + 0xC) * SabotenaCactusMemory.ReadSingle(memory, instance + 0x68)));
		PlaceCenter(instance, memory);
		memory.WriteUInt32(instance + 0x364, 0x447A0000);
		return instance;
	}

	/// <summary>
	/// The 0x00676C58 function: clamps the signed kind at +0x84 to 0 or 1, stores it, binds the model, texture list and motion 0 of the archive at <see cref="ArchiveGlobal"/>
	/// and sets the animation time at +0xC0 and limit at +0xC4 to the length of that motion.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00676C58)]
	public static void SelectKind(uint instance, INativeMemory memory, ISabotenaCactusHost host)
	{
		int kind = unchecked((int)memory.ReadUInt32(instance + 0x84));
		if (kind >= 1)
			kind = 1;
		if (kind <= 0)
			kind = 0;
		memory.WriteUInt32(instance + 0x84, unchecked((uint)kind));
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), unchecked((uint)kind)));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(instance + 0x84)));
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(instance + 0xF8, motion);
		float limit = SabotenaCactusMemory.AnimationLimit(motion, 0x0093AC70, memory);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0xC4, limit);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0xC0, limit);
	}

	/// <summary>The 0x00676CD4 function: stores the position with the height raised by the float at 0x009C9B64 at +0x300 and +0x74, and the same raised height at +0x304 and +0x78.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00676CD4)]
	public static void PlaceCenter(uint instance, INativeMemory memory)
	{
		float height = (float)((double)SabotenaCactusMemory.ReadSingle(memory, 0x009C9B64) + SabotenaCactusMemory.ReadSingle(memory, instance + 0x3C));
		uint z = memory.ReadUInt32(instance + 0x40);
		uint x = memory.ReadUInt32(instance + 0x38);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0x304, height);
		SabotenaCactusMemory.WriteSingle(memory, instance + 0x78, height);
		memory.WriteUInt32(instance + 0x308, z);
		memory.WriteUInt32(instance + 0x300, x);
		memory.WriteUInt32(instance + 0x74, x);
		memory.WriteUInt32(instance + 0x7C, z);
	}
}
