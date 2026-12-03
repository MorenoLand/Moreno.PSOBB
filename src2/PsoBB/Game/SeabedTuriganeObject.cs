using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the seabed turigane object (<see cref="SeabedTuriganeObject"/>).</summary>
public interface ISeabedTuriganeHost : INativeObjectHost
{
	/// <summary>Calls the function <paramref name="function"/> (a vtable slot target) with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void RemoveFromEntityTable(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x0063A148: the destructor of the parent class (thiscall).</summary>
	void DestroyParent(uint instance);

	/// <summary>0x0063A198: the constructor of the parent class (thiscall, one argument, ret 4).</summary>
	void ConstructParent(uint instance, uint parent);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x0063EA98: clamps the spawn parameters of the object and derives its timing fields (thiscall).</summary>
	void ApplySpawnParameters(uint instance);

	/// <summary>0x007B9A88: initializes <paramref name="count"/> colliders from <paramref name="table"/> (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x008148D4: stops the sound with the given handle (cdecl).</summary>
	void StopSound(int handle);

	/// <summary>0x0063E3B0: releases the link the object holds to its switch partner (thiscall).</summary>
	void ReleaseSwitchLink(uint instance);

	/// <summary>0x008113BC: marks the object as finished (cdecl).</summary>
	void FinishObject(uint instance);

	/// <summary>0x00639E90: the parent class's linked-target write (thiscall, two arguments, ret 8); returns a float in st0.</summary>
	float SetLinkedTarget(uint instance, uint first, uint second);

	/// <summary>0x00482A10: nonzero while the trap state is active (cdecl, no arguments).</summary>
	uint IsTrapActive();

	/// <summary>0x00506798: nonzero when the object is currently the trap's target (cdecl, one argument).</summary>
	uint IsTrapTarget(uint instance);

	/// <summary>0x0063EA2C: the update step for the idle states 0 and 1 (thiscall).</summary>
	void StepIdle(uint instance);

	/// <summary>0x0063E834: the update step for the active states 2 and 3 (thiscall).</summary>
	void StepActive(uint instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x0078E9B0: builds the animated model of <paramref name="model"/> with <paramref name="frames"/> frames (cdecl, two arguments).</summary>
	uint BuildAnimatedModel(uint model, uint frames);

	/// <summary>0x0066F3D4: creates the model instance from a count, the animated model and the texture flag (cdecl, three arguments).</summary>
	uint CreateModelInstance(uint count, uint animatedModel, uint textureFlag);

	/// <summary>0x00829DE0: detaches a texture list from the renderer (thiscall).</summary>
	void DetachTextureList(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);
}

/// <summary>
/// The seabed turigane (<c>bm_obj_seabed_turigane.bml</c>, textures <c>obj_seabed_turigane.gvm</c>) on vtable <c>0x00B2DF80</c>, built on the
/// symbol chat model parent <c>0x0063A198</c>. Its model archive, texture list and prepared model instance live in globals at <c>0x00A8F240</c>.
/// </summary>
public static class SeabedTuriganeObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2DF80;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C6B00;

	/// <summary>The collider template table the constructor passes to the collider initializer.</summary>
	public const uint ColliderTable = 0x009C6B04;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6AF0;

	/// <summary>The name of the texture archive the loader reads.</summary>
	public const uint TextureArchiveName = 0x009345CC;

	/// <summary>The global holding the prepared model instance.</summary>
	public const uint InstanceGlobal = 0x00A8F240;

	/// <summary>The global the loader sets to the no-texture flag (0 when the textures loaded, -1 when not).</summary>
	public const uint TextureFlagGlobal = 0x00A8F244;

	/// <summary>The global the loader clears.</summary>
	public const uint ClearedGlobal = 0x00A8F248;

	/// <summary>The global holding the animated model.</summary>
	public const uint AnimatedModelGlobal = 0x00A8F24C;

	/// <summary>The global holding the texture list.</summary>
	public const uint TextureListGlobal = 0x00A8F250;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F254;

	/// <summary>The global compared against 1 by the update (the game mode).</summary>
	public const uint ModeGlobal = 0x00A16380;

	private const int ArchiveSize = 0x440;
	private const uint SpawnSlot = 0x14;
	private const uint DrawCheckSlot = 0x24;
	private const uint MessageSlot = 0x15C;

	/// <summary>The 0x0063EFF8 deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063EFF8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISeabedTuriganeHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0063EBBC destructor: stores <see cref="Vtable"/>, removes the object from the entity table, releases its colliders and runs the parent destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063EBBC)]
	public static void Destroy(uint instance, INativeMemory memory, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.RemoveFromEntityTable(instance);
		host.ReleaseColliders(instance);
		host.DestroyParent(instance);
	}

	/// <summary>
	/// The 0x0063EC24 constructor (thiscall, two arguments, ret 8): runs the parent constructor, stores the vtable and type name, hands
	/// <paramref name="spawn"/> to vtable slot 5, takes the model and motion of archive entry 0, applies the spawn parameters, sets up and
	/// registers the collider, sets the flag bits 0x60040000 and clears the state at +0x34C. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the parent constructor.</param>
	/// <param name="spawn">The spawn record handed to vtable slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063EC24)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructParent(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, 0));
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(instance + 0xC8, 0x3F800000);
		memory.WriteUInt32(instance + 0xF8, motion);
		memory.WriteUInt32(instance + 0xC0, 0);
		host.ApplySpawnParameters(instance);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0x34C, 0);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x60040000);
		memory.WriteUInt32(instance + 0x360, 0xFFFFFFFF);
		return instance;
	}

	/// <summary>
	/// The 0x0063ED14 message handler (vtable slot 4, ret 8): for a message whose type word is 4 it runs vtable slot 0x15C when
	/// <paramref name="mode"/> is 1, stops the sound handle at +0x360 (when not negative, then storing -1), releases the switch link,
	/// marks the object finished and sets bit 0 of the word at +8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="message">The message record (its type word is read).</param>
	/// <param name="mode">The mode argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063ED14)]
	public static void HandleMessage(uint instance, uint message, uint mode, INativeMemory memory, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((short)memory.ReadUInt16(message)) != 4)
			return;
		if (mode == 1)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + MessageSlot), []);
		int handle = unchecked((int)memory.ReadUInt32(instance + 0x360));
		if (handle >= 0)
		{
			host.StopSound(handle);
			memory.WriteUInt32(instance + 0x360, 0xFFFFFFFF);
		}

		host.ReleaseSwitchLink(instance);
		host.FinishObject(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>The 0x0063ED78 linked-target write (vtable slot 23, ret 8): releases the switch link, then runs the parent's write with both arguments and returns its float.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The parent's float result.</returns>
	[Original(0x0063ED78)]
	public static float SetLinkedTarget(uint instance, uint first, uint second, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ReleaseSwitchLink(instance);
		return host.SetLinkedTarget(instance, first, second);
	}

	/// <summary>
	/// The 0x0063ED98 update (vtable slot 2): nothing in mode 1; otherwise, unless the flag at +0x354 is set while the trap is active and
	/// targets this object, it runs the draw check (slot 9, 100 and 400) into +0x348 and, when it passes, runs the idle step for the state
	/// word at +0x32E of 0 or 1 and the active step for 2 or 3.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063ED98)]
	public static void Update(uint instance, INativeMemory memory, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(ModeGlobal) == 1)
			return;
		if (memory.ReadUInt32(instance + 0x354) != 0 && host.IsTrapActive() != 0 && host.IsTrapTarget(instance) != 0)
			return;
		uint result = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot), [0x43C80000, 0x42C80000]);
		memory.WriteUInt32(instance + 0x348, result);
		if (result != 1)
			return;
		int state = unchecked((short)memory.ReadUInt16(instance + 0x32E));
		if (state < 0)
			return;
		if (state <= 1)
			host.StepIdle(instance);
		else if (state <= 3)
			host.StepActive(instance);
	}

	/// <summary>The 0x0063EE8C release: deletes the model instance (through its vtable slot 0), frees the texture list and deletes the archive, clearing each global that was set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063EE8C)]
	public static void Release(INativeMemory memory, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = memory.ReadUInt32(InstanceGlobal);
		if (instance != 0)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance)), [1]);
			memory.WriteUInt32(InstanceGlobal, 0);
		}

		uint textures = memory.ReadUInt32(TextureListGlobal);
		if (textures != 0)
		{
			host.DetachTextureList(textures);
			host.FreeTextureList(memory.ReadUInt32(TextureListGlobal));
			memory.WriteUInt32(TextureListGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x0063EEEC loader: allocates and constructs the archive from <see cref="LoaderRecord"/>, loads the texture archive, builds the animated
	/// model (five frames) of archive entry 0, sets the texture flag from whether the textures loaded and creates the model instance.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063EEEC)]
	public static void Load(INativeMemory memory, ISeabedTuriganeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.NewMemory(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TextureListGlobal, host.LoadTextureArchive(TextureArchiveName));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0);
		uint animated = host.BuildAnimatedModel(model, 5);
		memory.WriteUInt32(ClearedGlobal, 0);
		memory.WriteUInt32(AnimatedModelGlobal, animated);
		memory.WriteUInt32(TextureFlagGlobal, memory.ReadUInt32(TextureListGlobal) != 0 ? 0u : 0xFFFFFFFF);
		memory.WriteUInt32(InstanceGlobal, 0);
		uint created = host.CreateModelInstance(1, memory.ReadUInt32(AnimatedModelGlobal), memory.ReadUInt32(TextureFlagGlobal));
		memory.WriteUInt32(InstanceGlobal, created);
	}
}
