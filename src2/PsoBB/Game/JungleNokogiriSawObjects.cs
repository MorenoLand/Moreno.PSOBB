using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the jungle nokogiri field objects (model <c>bm_obj_jungle_nokogiri.bml</c>) and of the blade object built on the motion map base.</summary>
public interface IJungleNokogiriSawHost : INativeObjectHost
{
	/// <summary>0x006131F4: the motion map object base destructor (thiscall).</summary>
	void DestroyMotionBase(uint instance);

	/// <summary>0x006132E4: the motion map object base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructMotionBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments; returns its <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>Calls a virtual function like <see cref="CallVirtual"/> and returns the float it leaves in <c>st(0)</c>.</summary>
	float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0063DC68: clears the four-dword block at +0xD8 of the saw (thiscall).</summary>
	void ClearSawBlock(uint instance);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x0063CFCC: the destructor of the first sibling class (thiscall).</summary>
	void DestroyFirstSibling(uint instance);

	/// <summary>0x0063D400: the destructor of the second sibling class (thiscall).</summary>
	void DestroySecondSibling(uint instance);

	/// <summary>0x0063D8DC: the destructor of the third sibling class (thiscall).</summary>
	void DestroyThirdSibling(uint instance);

	/// <summary>0x005B8610: the model root number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion number <paramref name="index"/> of a model archive (thiscall, one argument, ret 4).</summary>
	uint GetMotion(uint archive, uint index);

	/// <summary>0x0078E9B0: finds the node with number <paramref name="id"/> in a model tree (cdecl, two arguments).</summary>
	uint FindNode(uint model, uint id);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x005B90D0: registers the textures of a loaded model archive (thiscall).</summary>
	void RegisterArchiveTextures(uint archive);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	uint GetAreaId();

	/// <summary>0x008144B0: plays sound <paramref name="sound"/> for an owner at a position (cdecl, five arguments); returns the playing sound.</summary>
	uint PlayOwnedSound(uint sound, uint owner, uint position, uint first, uint second);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at a position (cdecl, four arguments); returns the playing sound.</summary>
	uint PlaySound(uint sound, uint position, uint offset, uint flags);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x00770738: the entity the object currently targets (thiscall).</summary>
	uint GetTargetEntity(uint instance);

	/// <summary>0x007706B0: makes <paramref name="entity"/> the target of the object (thiscall, one argument, ret 4).</summary>
	void SetTargetEntity(uint instance, uint entity);

	/// <summary>0x0068D5A8: the player record with the given id, or zero (cdecl).</summary>
	uint GetPlayer(uint id);

	/// <summary>0x00685514: releases a player held by the blade (thiscall on the player).</summary>
	void ReleasePlayer(uint player);

	/// <summary>0x007714CC: finds the player within a radius of the object and returns its id in the low word, 0xFFFF for none (thiscall, two arguments: the radius and an output position, ret 8).</summary>
	uint FindPlayerId(uint instance, uint radius, uint position);

	/// <summary>0x007A9180: the squared distance on the ground plane between two position vectors (cdecl, two arguments; result in <c>st(0)</c>).</summary>
	float GroundDistanceSquared(uint first, uint second);

	/// <summary>0x006937C8: sends a hit to a player (thiscall on the player, four arguments: position, force, -1 and 0, ret 0x10).</summary>
	void HitPlayer(uint player, uint position, uint force, uint first, uint second);

	/// <summary>0x006EA71C: whether the entity exists and its state word +0x96 is 1 (cdecl).</summary>
	uint IsLiveEntity(uint entity);

	/// <summary>0x007B52C4: sets bits in the flags of a collider of the object (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint flags);

	/// <summary>0x007B52EC: clears bits in the flags of a collider of the object (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint flags);

	/// <summary>0x007B51C4: clears the transient entity hit buffer (cdecl).</summary>
	void ClearHitBuffer();

	/// <summary>0x007B6894: sweeps the object's colliders against the other entities (thiscall).</summary>
	void SweepColliders(uint instance);

	/// <summary>0x0077A1F4: copies the position of the object into its collider center (thiscall).</summary>
	void CopyColliderCenter(uint instance);

	/// <summary>0x006946A8: updates the target lock label of the object (cdecl, two arguments).</summary>
	void UpdateLockLabel(uint instance, int argument);

	/// <summary>0x006649BC: constructs a blade child at <paramref name="child"/> from a 0x58 byte record (thiscall, two arguments: the parent and the record pointer, ret 8).</summary>
	void ConstructChild(uint child, uint parent, ReadOnlySpan<byte> record);

	/// <summary>0x00830CD8: sets a local matrix to identity (thiscall).</summary>
	void SetIdentity(Span<float> matrix);

	/// <summary>0x008316B4: adds the vector at <paramref name="position"/> to the translation of a local matrix (matrix in <c>ecx</c>, vector in <c>edx</c>).</summary>
	void AddTranslation(Span<float> matrix, uint position);

	/// <summary>0x0082D8BC: rotates a local matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateLocalMatrixY(Span<float> matrix, uint angle);

	/// <summary>0x00830AA0: transforms <paramref name="vector"/> in place by a local matrix (matrix in <c>ecx</c>, vector in <c>edx</c> and pushed).</summary>
	void TransformPoint(Span<float> matrix, Span<float> vector);

	/// <summary>0x0050B510: spawns the sprite effect <paramref name="sprite"/> at a position vector (cdecl, two arguments); returns the effect, or zero.</summary>
	uint SpawnSprite(ReadOnlySpan<float> position, uint sprite);

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00835F78: starts a motion draw (<c>ecx</c> is zero).</summary>
	void BeginMotion();

	/// <summary>0x0083603C: ends a motion draw.</summary>
	void EndMotion();

	/// <summary>0x0083A308: sets the draw callback (cdecl, one argument).</summary>
	void SetDrawCallback(uint callback);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates the matrix stack head around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830DF8: applies the rotation vector at <paramref name="rotation"/> (<c>ecx</c>) with the node's 0x20 flag in <c>edx</c>.</summary>
	void ApplyNodeRotation(uint rotation, uint flag);

	/// <summary>0x00831290: applies the scale vector at <paramref name="scale"/> (<c>ecx</c>).</summary>
	void ApplyNodeScale(uint scale);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x007A9350: applies the first blend state block (mode 2, 1, 0xBF, 1).</summary>
	void ApplyBlendStateOne();

	/// <summary>0x007A9380: applies the second blend state block (mode 2, 0, 0, 2).</summary>
	void ApplyBlendStateTwo();

	/// <summary>0x007A9318: applies the saved blend state block.</summary>
	void RestoreBlendState();

	/// <summary>0x007A94A0: sets the render pass (cdecl, one argument).</summary>
	void SetRenderPass(uint pass);

	/// <summary>0x007A94B0: restores the saved render pass.</summary>
	void RestoreRenderPass();

	/// <summary>0x00501FB8: begins a debug draw scope (cdecl, one argument).</summary>
	void BeginDebugScope(uint argument);

	/// <summary>0x005022DC: sets the debug scope color (cdecl, one argument).</summary>
	void SetDebugScopeColor(uint color);

	/// <summary>0x005022A0: ends the debug draw scope.</summary>
	void EndDebugScope();

	/// <summary>0x00482A10: the debug draw flag word at 0x00A46C5A.</summary>
	uint GetDebugDrawFlag();
}

/// <summary>
/// The jungle nokogiri field objects: the saw (vtable <c>0x00B2DCA0</c>, model <c>bm_obj_jungle_nokogiri.bml</c>) with its archive loader and releaser,
/// and the blade object (vtable <c>0x00B2E060</c>) that targets a player, spawns six children and draws a model tree.
/// </summary>
public static class JungleNokogiriSawObjects
{
	/// <summary>The vtable of the saw.</summary>
	public const uint SawVtable = 0x00B2DCA0;

	/// <summary>The spawn function slot of the saw vtable.</summary>
	public const uint SawSpawnSlot = 0x00B2DCB4;

	/// <summary>The global holding the type name pointer the saw stores at +4.</summary>
	public const uint SawTypeGlobal = 0x009C6A50;

	/// <summary>The file record of the saw archive.</summary>
	public const uint ArchiveRecord = 0x009C6A40;

	/// <summary>The global holding the saw model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F1F8;

	/// <summary>The size of the model archive object the loader allocates.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The first of the five node globals of model 4 (0x00A8F1FC is cleared only).</summary>
	public const uint MotionNodesGlobal = 0x00A8F200;

	/// <summary>The first of the four node globals of model 3 (0x00A8F210 is cleared only).</summary>
	public const uint ModelNodesGlobal = 0x00A8F214;

	/// <summary>The first and last address cleared with the archive globals.</summary>
	public const uint ClearedGlobalsStart = 0x00A8F1FC;

	/// <summary>The three float globals reset by <see cref="ResetParameters"/>.</summary>
	public const uint Parameter1 = 0x00A8F234;

	/// <summary>The second float global.</summary>
	public const uint Parameter2 = 0x00A8F238;

	/// <summary>The third float global.</summary>
	public const uint Parameter3 = 0x00A8F23C;

	/// <summary>The effect object whose virtual functions the blade draw drives.</summary>
	public const uint PassObjectGlobal = 0x00A8F240;

	/// <summary>The value the pass object is given.</summary>
	public const uint PassValueGlobal = 0x00A8F244;

	/// <summary>The frame number the pass object was last prepared on.</summary>
	public const uint LastFrameGlobal = 0x00A8F248;

	/// <summary>The pass id that selects the render state of the draw callback.</summary>
	public const uint PassIdGlobal = 0x00A8F24C;

	/// <summary>The texture list of the blade models.</summary>
	public const uint TexturesGlobal = 0x00A8F250;

	/// <summary>The model archive of the blade children.</summary>
	public const uint ChildArchiveGlobal = 0x00A8F254;

	/// <summary>The current frame number.</summary>
	public const uint FrameGlobal = 0x00A9C4EC;

	/// <summary>The id of the local player.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The type id the blade matches on the live entities.</summary>
	public const uint BladeTypeGlobal = 0x009CB9A8;

	/// <summary>The 16 entity pointers the blade notifies.</summary>
	public const uint EntityTable = 0x00AAD6E0;

	/// <summary>The vtable of the blade.</summary>
	public const uint BladeVtable = 0x00B2E060;

	/// <summary>The record initializer of the blade children copies this template.</summary>
	public const uint ChildTemplate = 0x00934480;

	/// <summary>The six child descriptors, 20 bytes each: model index, three floats, a word.</summary>
	public const uint ChildTable = 0x009C6A60;

	/// <summary>The identity table the blade clamps its model index through.</summary>
	public const uint IndexTable = 0x009344E8;

	/// <summary>The size of one blade child object.</summary>
	public const int ChildSize = 0x24C;

	/// <summary>The size of the record a blade child is constructed from.</summary>
	public const int ChildRecordSize = 0x58;

	/// <summary>The bits of 15.0f.</summary>
	public const uint FifteenBits = 0x41700000;

	private const uint Float0_1 = 0x3DCCCCCD;
	private const uint Float10 = 0x41200000;
	private const uint Float2To32 = 0x4F800000;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	// ------------------------------------------------------------------------------------------------------------------
	// The saw.

	/// <summary>The 0x0063DE5C destructor: stores the saw vtable and runs the motion map base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063DE5C)]
	public static void DestroySaw(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		memory.WriteUInt32(instance, SawVtable);
		host.DestroyMotionBase(instance);
	}

	/// <summary>The 0x0063E22C deleting destructor (ret 4) of the saw: destroys it and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E22C)]
	public static void DeletingDestroySaw(uint instance, uint flags, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		DestroySaw(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0063E1C0 deleting destructor (ret 4) of the first sibling class.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E1C0)]
	public static void DeletingDestroyFirstSibling(uint instance, uint flags, IJungleNokogiriSawHost host)
	{
		host.DestroyFirstSibling(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0063E1E4 deleting destructor (ret 4) of the second sibling class.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E1E4)]
	public static void DeletingDestroySecondSibling(uint instance, uint flags, IJungleNokogiriSawHost host)
	{
		host.DestroySecondSibling(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0063E208 deleting destructor (ret 4) of the third sibling class.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E208)]
	public static void DeletingDestroyThirdSibling(uint instance, uint flags, IJungleNokogiriSawHost host)
	{
		host.DestroyThirdSibling(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0063DEAC constructor (ret 8): runs the motion map base constructor, stores the vtable and type name, applies the spawn record through the vtable and clears the saw's state.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the base constructor.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063DEAC)]
	public static uint ConstructSaw(uint instance, uint parent, uint record, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		host.ConstructMotionBase(instance, parent);
		memory.WriteUInt32(instance, SawVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SawTypeGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SawSpawnSlot), [record]);
		host.ClearSawBlock(instance);
		memory.WriteUInt32(instance + 0xD4, 0);
		memory.WriteUInt32(instance + 0xCC, 0);
		memory.WriteUInt32(instance + 0xD0, 0);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 0xF4, 0);
		memory.WriteUInt32(instance + 0xE8, 0);
		memory.WriteUInt32(instance + 0xEC, 0);
		return instance;
	}

	/// <summary>The 0x0063DDC0 virtual (slot 13): clamps the switch id +0x84 to 0..255 into +0xE8, latches its switch flag into +0xF0 and splits +0x88 into the words +0xCC and +0xD0 and +0x8C into the 0/1 flag +0xF4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063DDC0)]
	public static void RefreshSwitch(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint id = memory.ReadUInt16(instance + 0x84);
		if (id >= 0xFF)
			id = 0xFF;
		memory.WriteUInt32(instance + 0xE8, id);
		memory.WriteUInt32(instance + 0xF0, (host.GetSwitchFlag(id) & 0xFF) == 1 ? 1u : 0u);
		uint pair = memory.ReadUInt32(instance + 0x88);
		memory.WriteUInt32(instance + 0xCC, pair >> 16);
		memory.WriteUInt32(instance + 0xD0, pair & 0xFFFF);
		uint flag = memory.ReadUInt32(instance + 0x8C) >> 16;
		memory.WriteUInt32(instance + 0xF4, flag >= 1 ? 1u : flag);
	}

	/// <summary>The 0x0063DF50 virtual (slot 1): runs the virtual functions at +0x58 and +0x3C, then latches the switch flag of the id word +0xE8 into +0xF0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063DF50)]
	public static void RunSwitchCheck(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x58), []);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x3C), []);
		uint id = memory.ReadUInt16(instance + 0xE8);
		memory.WriteUInt32(instance + 0xF0, (host.GetSwitchFlag(id) & 0xFF) == 1 ? 1u : 0u);
	}

	/// <summary>The 0x0063DF90 virtual (slot 2): runs the virtual function at +0x24 with 400.0 and 50.0 and, when it returns 1, the one at +0x5C.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063DF90)]
	public static void CheckRange(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x24), [0x43C80000, 0x42480000]) != 1)
			return;
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x5C), []);
	}

	/// <summary>The 0x0063DFB4 accessor (cdecl, one argument): the texture list <paramref name="index"/> of the saw archive, or zero without one.</summary>
	/// <param name="index">The list number.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list.</returns>
	[Original(0x0063DFB4)]
	public static uint GetArchiveTextures(uint index, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return archive == 0 ? 0 : host.GetTextures(archive, index);
	}

	/// <summary>The 0x0063DFCC accessor (cdecl, one argument): the motion <paramref name="index"/> of the saw archive, or zero without one.</summary>
	/// <param name="index">The motion number.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The motion.</returns>
	[Original(0x0063DFCC)]
	public static uint GetArchiveMotion(uint index, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return archive == 0 ? 0 : host.GetMotion(archive, index);
	}

	/// <summary>The 0x0063DFE4 accessor (cdecl, one argument): the model root <paramref name="index"/> of the saw archive, or zero without one.</summary>
	/// <param name="index">The model number.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The model root.</returns>
	[Original(0x0063DFE4)]
	public static uint GetArchiveModel(uint index, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return archive == 0 ? 0 : host.GetModel(archive, index);
	}

	private static void ClearArchiveGlobals(INativeMemory memory)
	{
		for (uint address = ClearedGlobalsStart; address <= 0x00A8F220; address += 4)
			memory.WriteUInt32(address, 0);
	}

	/// <summary>The 0x0063DFFC release: deletes the saw archive when loaded and clears the archive global and the ten node globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063DFFC)]
	public static void ReleaseArchive(INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
		ClearArchiveGlobals(memory);
	}

	/// <summary>The 0x0063E050 loader: builds the saw archive, registers its textures, clears the node globals and looks up the nodes 3..6 of models 3 and 4.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E050)]
	public static void LoadArchive(INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 5, ArchiveRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
		{
			host.RegisterArchiveTextures(archive);
			archive = memory.ReadUInt32(ArchiveGlobal);
		}
		ClearArchiveGlobals(memory);
		if (archive == 0)
			return;
		uint model = host.GetModel(archive, 3);
		if (model != 0)
			for (uint id = 3; id <= 6; id++)
				memory.WriteUInt32(ModelNodesGlobal + (id - 3) * 4, host.FindNode(model, id));
		model = host.GetModel(memory.ReadUInt32(ArchiveGlobal), 4);
		if (model != 0)
			for (uint id = 3; id <= 6; id++)
				memory.WriteUInt32(MotionNodesGlobal + (id - 3) * 4, host.FindNode(model, id));
	}

	/// <summary>The 0x0063E250 reset: stores 1.0, 8.0 and 1.5 in the three blade parameter globals.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0063E250)]
	public static void ResetParameters(INativeMemory memory)
	{
		WriteSingle(memory, Parameter1, 1.0f);
		WriteSingle(memory, Parameter2, 8.0f);
		WriteSingle(memory, Parameter3, 1.5f);
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The blade.

	/// <summary>The 0x0063E270 draw callback (cdecl, one argument): turns render state 0x1C off for the pass in 0x00A8F24C and back on for any other.</summary>
	/// <param name="pass">The pass id.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E270)]
	public static void SelectPassState(uint pass, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		if (pass == memory.ReadUInt32(PassIdGlobal))
			host.DisableRenderState();
		else
			host.RestoreRenderState();
	}

	/// <summary>The 0x0063E288 area sound: plays the blade's sound of the current area (areas 0x17..0x23) at its position and stores the playing sound in +0x360.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E288)]
	public static void PlayAreaOwnedSound(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint area = host.GetAreaId();
		uint sound = area switch
		{
			>= 0x17 and <= 0x1B => 0x4DA,
			0x1C or 0x1D => 0x4FE,
			0x22 => 0x547,
			0x23 => 0x523,
			_ => 0,
		};
		if (sound == 0)
			return;
		memory.WriteUInt32(instance + 0x360, host.PlayOwnedSound(sound, instance, instance + 0x38, 0, 0));
	}

	/// <summary>The 0x0063E320 area sound without an owner: plays the blade's sound of the current area (areas 0x17..0x23) at its position and stores the playing sound in +0x360.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E320)]
	public static void PlayAreaSound(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint area = host.GetAreaId();
		uint sound = area switch
		{
			>= 0x17 and <= 0x1B => 0x4D2,
			0x1C or 0x1D => 0x4F6,
			0x22 => 0x53F,
			0x23 => 0x51B,
			_ => 0,
		};
		if (sound == 0)
			return;
		memory.WriteUInt32(instance + 0x360, host.PlaySound(sound, instance + 0x38, 0, 0));
	}

	private static bool IsHeld(uint player, INativeMemory memory) => (memory.ReadUInt32(player + 0x33C) & 1) != 0;

	/// <summary>The 0x0063E3B0 release: releases the targeted player when it is held; in build mode 1 it also clears bit 17 of the player's flags +0x30.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E3B0)]
	public static void ReleaseTargetPlayer(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		uint target = host.GetTargetEntity(instance);
		if (host.GetBuildMode() == 1)
		{
			if (target == 0)
				return;
			uint player = host.GetPlayer(memory.ReadUInt16(target + 0x1C));
			if (player == 0)
				return;
			if (IsHeld(player, memory))
				host.ReleasePlayer(player);
			memory.WriteUInt32(player + 0x30, memory.ReadUInt32(player + 0x30) & 0xFFFDFFFF);
			return;
		}
		if (target == 0)
			return;
		uint local = memory.ReadUInt32(LocalPlayerGlobal);
		if (memory.ReadUInt16(target + 0x1C) != local)
			return;
		uint held = host.GetPlayer(local);
		if (held != 0 && IsHeld(held, memory))
			host.ReleasePlayer(held);
	}

	/// <summary>The 0x0063E444 target search: looks up a player in range (id in +0x344), takes it as the target and keeps it only while its ground distance is within the range +0x340; otherwise the target is cleared and the area sound plays.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E444)]
	public static void FindTarget(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		host.SetTargetEntity(instance, 0);
		ushort id = (ushort)host.FindPlayerId(instance, memory.ReadUInt32(instance + 0x33C), 0);
		memory.WriteUInt16(instance + 0x344, id);
		if (id == 0xFFFF)
			return;
		host.SetTargetEntity(instance, host.GetPlayer(id));
		uint target = host.GetTargetEntity(instance);
		if (target == 0)
			return;
		uint position = instance + 0x38;
		float distance = host.GroundDistanceSquared(target + 0x38, position);
		uint data = memory.ReadUInt32(target + 0xA4);
		double range = (double)ReadSingle(memory, instance + 0x340) - ReadSingle(memory, data + 0xC);
		WriteSingle(memory, instance + 0x340, (float)range);
		if (!(range * range > distance))
		{
			memory.WriteUInt16(instance + 0x344, 0xFFFF);
			host.SetTargetEntity(instance, 0);
			return;
		}
		if (host.GetBuildMode() == 1 || memory.ReadUInt16(instance + 0x344) == memory.ReadUInt32(LocalPlayerGlobal))
			host.HitPlayer(target, position, memory.ReadUInt32(instance + 0x340), 0xFFFFFFFF, 0);
		PlayAreaOwnedSound(instance, memory, host);
	}

	/// <summary>The 0x0063E524 virtual (slot 13, ret 4): tells every live entity of the blade's type in the entity table to take the blade's state (+0x358, +0x35C) and, below state 5, the follow-up virtual at +0x68.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1.</returns>
	[Original(0x0063E524)]
	public static uint NotifyEntities(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		for (uint slot = 0; slot < 0x40; slot += 4)
		{
			uint entity = memory.ReadUInt32(EntityTable + slot);
			if (host.IsLiveEntity(entity) == 0 || memory.ReadUInt32(entity + 4) != memory.ReadUInt32(BladeTypeGlobal))
				continue;
			host.CallVirtualFloat(entity, memory.ReadUInt32(memory.ReadUInt32(entity) + 0x60),
				[instance, memory.ReadUInt32(instance + 0x358), memory.ReadUInt32(instance + 0x35C), 0, 0xFFFFFFFF, 0xFFFFFFFF]);
			if (unchecked((int)memory.ReadUInt32(instance + 0x358)) < 5)
				host.CallVirtual(entity, memory.ReadUInt32(memory.ReadUInt32(entity) + 0x68), [instance, 0]);
		}
		return 1;
	}

	/// <summary>The 0x0063E594 virtual (slot 31): builds the six blade children from the child table, each with a model of the child archive, then plays the area sound.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E594)]
	public static void SpawnChildren(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		Span<byte> record = stackalloc byte[ChildRecordSize];
		for (int offset = 0; offset < 0x4C; offset += 4)
			BitConverter.TryWriteBytes(record[offset..], memory.ReadUInt32(ChildTemplate + (uint)offset));
		BitConverter.TryWriteBytes(record[0x44..], memory.ReadUInt32(TexturesGlobal));
		Span<float> matrix = stackalloc float[16];
		Span<float> vector = stackalloc float[3];
		for (uint child = 0; child < 6; child++)
		{
			uint row = ChildTable + child * 20;
			BitConverter.TryWriteBytes(record[0xC..], memory.ReadUInt32(row + 4));
			BitConverter.TryWriteBytes(record[0x10..], memory.ReadUInt32(row + 8));
			BitConverter.TryWriteBytes(record[0x14..], memory.ReadUInt32(row + 0xC));
			BitConverter.TryWriteBytes(record[0x40..], host.GetModel(memory.ReadUInt32(ChildArchiveGlobal), memory.ReadUInt32(row)));
			BitConverter.TryWriteBytes(record[0x50..], memory.ReadUInt32(row + 0x10));
			uint created = host.Allocate(ChildSize);
			if (created != 0)
				host.ConstructChild(created, instance, record);
			vector[0] = BitConverter.ToSingle(record[0xC..]);
			vector[1] = 0;
			vector[2] = BitConverter.ToSingle(record[0x14..]);
			host.SetIdentity(matrix);
			host.AddTranslation(matrix, instance + 0x38);
			host.RotateLocalMatrixY(matrix, memory.ReadUInt32(instance + 0x60));
			host.TransformPoint(matrix, vector);
			uint effect = host.SpawnSprite(vector, 0x8B);
			if (effect != 0)
			{
				WriteSingle(memory, effect + 0x44, 0.5f);
				WriteSingle(memory, effect + 0x48, 0.5f);
			}
		}
		PlayAreaSound(instance, memory, host);
	}

	/// <summary>The 0x0063E72C virtual (slot 28): counts the timer +0x350 down; when it runs out the blade resets its radius to 15.0, flags its collider 0 with 0x100, sweeps its colliders and runs its virtuals at +0x114 and +0x5C with 1.0; otherwise it plays the area sound. It ends by updating the lock label.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E72C)]
	public static void Step(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		int timer = unchecked((int)memory.ReadUInt32(instance + 0x350)) - 1;
		memory.WriteUInt32(instance + 0x350, unchecked((uint)timer));
		if (timer < 0)
		{
			memory.WriteUInt32(memory.ReadUInt32(instance + 0xA4) + 0xC, FifteenBits);
			host.SetColliderFlags(instance, 0, 0x100);
			host.ClearHitBuffer();
			host.SweepColliders(instance);
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x114), [0x3F800000]);
			uint target = host.GetTargetEntity(instance);
			host.CallVirtualFloat(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x5C), [target, 0x3F800000]);
		}
		else
		{
			PlayAreaOwnedSound(instance, memory, host);
		}
		host.UpdateLockLabel(instance, -1);
	}

	/// <summary>The 0x0063E7A4 virtual (slot 27): advances the frame +0xC0 by the speed +0xC8; past the last frame of the motion at +0xF8 it clamps to it, enters state 3, clears the collider flags and searches a target.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E7A4)]
	public static void Advance(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		double frame = (double)ReadSingle(memory, instance + 0xC0) + ReadSingle(memory, instance + 0xC8);
		uint motion = memory.ReadUInt32(instance + 0xF8);
		WriteSingle(memory, instance + 0xC0, (float)frame);
		int last = unchecked((int)(memory.ReadUInt32(motion + 4) - 1));
		double limit = (double)last + (last < 0 ? (double)BitConverter.UInt32BitsToSingle(Float2To32) : 0.0);
		if (!(frame > limit))
			return;
		WriteSingle(memory, instance + 0xC0, (float)limit);
		memory.WriteUInt16(instance + 0x32E, 3);
		host.CopyColliderCenter(instance);
		host.ClearColliderFlags(instance, 0, 0x08001F04);
		host.SetColliderFlags(instance, 0, 0x8003);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) & 0xFFFBFFFF);
		FindTarget(instance, memory, host);
	}

	/// <summary>The 0x0063E834 draw: prepares the pass object once per frame, draws the model at +0x34 posed by the motion at +0xF8 in two blend passes and finishes the pass object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E834)]
	public static void Draw(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		uint frame = memory.ReadUInt32(FrameGlobal);
		if (frame != memory.ReadUInt32(LastFrameGlobal))
		{
			if (memory.ReadUInt32(PassIdGlobal) != 0 && memory.ReadUInt32(PassValueGlobal) != 0xFFFFFFFF)
			{
				uint pass = memory.ReadUInt32(PassObjectGlobal);
				if (pass != 0)
				{
					host.CallVirtual(pass, memory.ReadUInt32(memory.ReadUInt32(pass) + 8), [0, 0xFFFFFFEC]);
					frame = memory.ReadUInt32(FrameGlobal);
				}
			}
			memory.WriteUInt32(LastFrameGlobal, frame);
		}
		if (memory.ReadUInt32(PassObjectGlobal) != 0)
		{
			host.BeginMotion();
			uint pass = memory.ReadUInt32(PassObjectGlobal);
			host.CallVirtual(pass, memory.ReadUInt32(memory.ReadUInt32(pass) + 0xC), [memory.ReadUInt32(PassValueGlobal)]);
		}
		host.SetDrawCallback(0x0063E270);
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.ApplyBlendStateOne();
		host.SetRenderPass(1);
		host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xF8), memory.ReadUInt32(instance + 0xC0));
		host.RestoreRenderPass();
		host.RestoreBlendState();
		host.DisableRenderState();
		host.ApplyBlendStateTwo();
		host.SetRenderPass(2);
		host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xF8), memory.ReadUInt32(instance + 0xC0));
		host.RestoreRenderPass();
		host.RestoreBlendState();
		host.RestoreRenderState();
		host.PopMatrix();
		host.SetDrawCallback(0);
		uint last = memory.ReadUInt32(PassObjectGlobal);
		if (last != 0)
		{
			host.CallVirtual(last, memory.ReadUInt32(memory.ReadUInt32(last) + 0x10), []);
			host.EndMotion();
		}
	}

	/// <summary>The 0x0063E970 node tree draw (ret 4): draws a chain of model nodes with their children, applying each node's translation, rotation and scale unless its flag bits 0, 1 and 2 are set, drawing its model unless bit 3 is set and recursing into the child at +0x2C unless bit 4 is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="node">The first node.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063E970)]
	public static void DrawNodeTree(uint instance, uint node, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		while (true)
		{
			uint flags = memory.ReadUInt32(node);
			host.PushMatrix();
			if ((flags & 1) == 0)
				host.TranslateMatrix(node + 8);
			if ((flags & 2) == 0)
				host.ApplyNodeRotation(node + 0x14, flags & 0x20);
			if ((flags & 4) == 0)
				host.ApplyNodeScale(node + 0x20);
			if ((flags & 8) == 0)
			{
				if (memory.ReadUInt32(instance + 0x354) == 0)
				{
					host.DrawModel(memory.ReadUInt32(node + 4));
				}
				else
				{
					host.BeginDebugScope(0);
					host.BindTextures(memory.ReadUInt32(TexturesGlobal));
					host.SetDebugScopeColor(0x38E);
					host.DrawModel(memory.ReadUInt32(node + 4));
					host.EndDebugScope();
				}
			}
			if ((flags & 0x10) == 0)
			{
				uint child = memory.ReadUInt32(node + 0x2C);
				if (child != 0)
					DrawNodeTree(instance, child, memory, host);
			}
			host.PopMatrix();
			node = memory.ReadUInt32(node + 0x30);
			if (node == 0)
				return;
		}
	}

	/// <summary>The 0x0063EA2C draw: draws the node tree at +0x34 in the first blend pass at the object's position and heading; with the flag +0x354 set it draws only when the debug draw flag is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063EA2C)]
	public static void DrawTree(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		if (memory.ReadUInt32(instance + 0x354) != 0 && host.GetDebugDrawFlag() == 0)
			return;
		host.ApplyBlendStateOne();
		host.SetRenderPass(1);
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		DrawNodeTree(instance, memory.ReadUInt32(instance + 0x34), memory, host);
		host.PopMatrix();
		host.RestoreRenderState();
		host.RestoreRenderPass();
		host.RestoreBlendState();
	}

	/// <summary>The 0x0063EA98 setup: clamps the speed +0x68 to 0.1..10, the length +0x84 to 1..60 and the flag +0x88 and the model index +0x8C to their ranges, resets the radii and the timer, and takes the blade's state from the virtual at +0x164.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063EA98)]
	public static void ApplySpawnParameters(uint instance, INativeMemory memory, IJungleNokogiriSawHost host)
	{
		float speed = ReadSingle(memory, instance + 0x68);
		if (!(speed >= BitConverter.UInt32BitsToSingle(Float0_1)))
			speed = BitConverter.UInt32BitsToSingle(Float0_1);
		else if (!(BitConverter.UInt32BitsToSingle(Float10) > speed))
			speed = BitConverter.UInt32BitsToSingle(Float10);
		WriteSingle(memory, instance + 0x68, speed);
		int length = unchecked((int)memory.ReadUInt32(instance + 0x84));
		if (length >= 0x3C)
			length = 0x3C;
		if (!(length > 1))
			length = 1;
		memory.WriteUInt32(instance + 0x33C, FifteenBits);
		int flag = unchecked((int)memory.ReadUInt32(instance + 0x88));
		memory.WriteUInt32(instance + 0x340, FifteenBits);
		memory.WriteUInt32(instance + 0x84, unchecked((uint)length));
		if (flag >= 1)
			flag = 1;
		if (!(flag > 0))
			flag = 0;
		memory.WriteUInt32(instance + 0x88, unchecked((uint)flag));
		memory.WriteUInt16(instance + 0x32E, 0);
		memory.WriteUInt32(instance + 0x350, unchecked((uint)(length * 30)));
		memory.WriteUInt32(instance + 0x354, flag != 0 ? 1u : 0u);
		WriteSingle(memory, instance + 0xC8, speed);
		float reach = ReadSingle(memory, instance + 0x6C);
		if (!(reach > 0.0f))
			reach = 0.0f;
		WriteSingle(memory, instance + 0x6C, reach);
		float result = host.CallVirtualFloat(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x164), [BitConverter.SingleToUInt32Bits(reach)]);
		WriteSingle(memory, instance + 0x35C, result);
		int index = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		if (index < 0)
			index = 0;
		if (index >= 5)
			index = 5;
		memory.WriteUInt32(instance + 0x358, memory.ReadUInt32(IndexTable + (uint)index * 4));
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)index));
	}
}
