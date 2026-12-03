using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the area portal objects (<see cref="AreaPortalModelObject"/>, <see cref="AreaPortalSpawnerObject"/>, <see cref="AreaPortalEmitterObject"/> and <see cref="AreaPortalResources"/>) at <c>0x00663E0C..0x00664E20</c>.</summary>
public interface IAreaPortalHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from a vtable) with the object in <c>ecx</c> and the given stack arguments in parameter order; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00644120: the spawn record task destructor (thiscall).</summary>
	void DestroySpawnRecordTask(uint instance);

	/// <summary>0x006441F4: the spawn record task constructor given a parent and the 0x4C byte record (thiscall, parent and record pointer, ret 8).</summary>
	void ConstructSpawnRecordTask(uint instance, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x006442C0: the spawn record task constructor that also reads the extra record at +0x4C (thiscall, parent and record pointer, ret 8).</summary>
	void ConstructSpawnRecordTaskWithExtra(uint instance, uint parent, uint record);

	/// <summary>0x006445C4: the sphere visibility test (stdcall, point address, maximum depth bits and radius bits, ret 0xC); returns <c>eax</c>.</summary>
	uint IsSphereInView(uint point, uint maxDepth, uint radius);

	/// <summary>0x006443BC: 1 when the spawn record task is no longer active (thiscall); returns <c>eax</c>.</summary>
	uint IsSpawnRecordTaskInactive(uint instance);

	/// <summary>0x0082D7B0: pushes a copy of the matrix stack head (no arguments).</summary>
	void PushMatrixCopy();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0083A314: applies a part transform (<c>ecx</c> 0, selector in <c>edx</c>, then the two pushed words, ret 8).</summary>
	void ApplyPartTransform(uint selector, uint first, uint second);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame bits pushed, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x00805CC4: draws a model record plainly (cdecl, one argument).</summary>
	void DrawModelPlain(uint model);

	/// <summary>0x0082DAB0: enables the fog render state unless the fog override at 0x00ACBF14 is set (no arguments).</summary>
	void EnableFog();

	/// <summary>0x0082DBAC: disables the fog render state (no arguments).</summary>
	void DisableFog();

	/// <summary>0x00829CC8: binds a texture list (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00829DE0: releases a texture list (list in <c>ecx</c>).</summary>
	void ReleaseTextures(uint textures);

	/// <summary>0x0083A308: sets the draw callback (cdecl, one argument; zero clears it).</summary>
	void SetDrawCallback(uint callback);

	/// <summary>0x00835F78: resets the pending draw state (no arguments).</summary>
	void ResetDrawState();

	/// <summary>0x0083603C: releases the pending draw state (no arguments).</summary>
	void ReleaseDrawState();

	/// <summary>0x00816EEC: tests a flag by 16-bit index (cdecl, one argument); the answer is the low byte of <c>eax</c>.</summary>
	uint TestFlag(uint index);

	/// <summary>0x0061347C: advances the animation frame at +0xB0 by the speed at +0xB8 and wraps it at the count at +0xB4 (thiscall).</summary>
	void AdvanceAnimationFrame(uint instance);

	/// <summary>0x0082E900: the absolute value of a float passed as a raw dword (cdecl, one argument, ret 4; the result is the float in <c>st0</c>).</summary>
	float AbsoluteValue(uint valueBits);

	/// <summary>0x005B8610: the model of an archive entry (thiscall, entry index, ret 4); returns <c>eax</c>.</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion of an archive entry (thiscall, entry index, ret 4); returns <c>eax</c>.</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x005B7A84: constructs an archive object (thiscall, five arguments, ret 0x14).</summary>
	void ConstructArchive(uint archive, uint kind, uint descriptor, uint argument2, uint argument3, uint argument4);

	/// <summary>0x004066A8: the archive deleting destructor (thiscall, flags, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: operator new (cdecl, one argument); zero on failure.</summary>
	uint AllocateArchiveObject(int size);

	/// <summary>0x0082E960: frees a memory block (cdecl, one argument).</summary>
	void FreeBlock(uint block);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	uint GetAreaId();

	/// <summary>0x008009DC: loads a texture list from a descriptor (cdecl, one argument); returns the list or zero.</summary>
	uint LoadTextureList(uint descriptor);

	/// <summary>0x006132E4: the field task base constructor (thiscall, parent, ret 4).</summary>
	void ConstructFieldTaskBase(uint instance, uint parent);

	/// <summary>0x006347A4: the link base constructor (thiscall).</summary>
	void ConstructLinkBase(uint instance);

	/// <summary>0x007B9A88: applies a 44-byte setup row to an object (thiscall, row pointer and a flag, ret 8).</summary>
	void ApplySetupRow(uint instance, uint row, uint flag);

	/// <summary>0x007B4F54: finishes the object setup (thiscall).</summary>
	void FinishObjectSetup(uint instance);

	/// <summary>0x00509590: creates an effect at a position record (cdecl, position address and effect id); returns the effect.</summary>
	uint CreateEffect(uint position, uint effectId);

	/// <summary>0x006333A4: draws the base model of an object (thiscall).</summary>
	void DrawObjectBase(uint instance);

	/// <summary>0x0078E9B0: finds the part with a given index in a model record (cdecl, record and index); zero for a null record.</summary>
	uint GetModelPart(uint record, uint index);

	/// <summary>0x0066F3D4: creates a light effect handle on a model part (cdecl, mode, part and sound id); returns the handle.</summary>
	uint CreatePartEffect(uint mode, uint part, uint soundId);
}

/// <summary>Float helpers shared by the area portal objects.</summary>
internal static class AreaPortalMath
{
	/// <summary>The single-precision float at <paramref name="address"/>.</summary>
	internal static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The index the original builds from a signed dword: the dword as a float, its absolute value from the host, truncated.</summary>
	internal static int AbsoluteIndex(uint word, IAreaPortalHost host) =>
		FloatingPointMath.TruncateToInt32(host.AbsoluteValue(BitConverter.SingleToUInt32Bits((float)unchecked((int)word))));
}

/// <summary>
/// The area portal globals (0x00A8FAE0..0x00A8FB2C) and their shared routines: the archive and texture list loader, the effect handle creation and release, the
/// archive lookups and the fog draw callback.
/// </summary>
public static class AreaPortalResources
{
	/// <summary>The two effect handles of the spawner (0x00A8FAE0 and 0x00A8FAE4) and the frame stamp they were last restarted at (0x00A8FAE8).</summary>
	public const uint SpawnerHandleFirst = 0x00A8FAE0, SpawnerHandleSecond = 0x00A8FAE4, SpawnerFrameStamp = 0x00A8FAE8;

	/// <summary>The three effect handles of the model object (0x00A8FAEC..0x00A8FAF4) and the frame stamp they were last restarted at (0x00A8FAF8).</summary>
	public const uint ModelHandleFirst = 0x00A8FAEC, ModelHandleSecond = 0x00A8FAF0, ModelHandleThird = 0x00A8FAF4, ModelFrameStamp = 0x00A8FAF8;

	/// <summary>The three light model parts whose flag words the model object toggles (0x00A8FAFC..0x00A8FB04).</summary>
	public const uint LightPartFirst = 0x00A8FAFC, LightPartSecond = 0x00A8FB00, LightPartThird = 0x00A8FB04;

	/// <summary>The three archive parts the fog callback recognizes (0x00A8FB08..0x00A8FB10).</summary>
	public const uint FogPartFirst = 0x00A8FB08, FogPartSecond = 0x00A8FB0C, FogPartThird = 0x00A8FB10;

	/// <summary>The five sound ids chosen by the loader (0x00A8FB14..0x00A8FB24).</summary>
	public const uint SoundIdFirst = 0x00A8FB14, SoundIdSecond = 0x00A8FB18, SoundIdThird = 0x00A8FB1C, SoundIdFourth = 0x00A8FB20, SoundIdFifth = 0x00A8FB24;

	/// <summary>The texture list (0x00A8FB28) and the archive (0x00A8FB2C).</summary>
	public const uint TextureListGlobal = 0x00A8FB28, ArchiveGlobal = 0x00A8FB2C;

	/// <summary>The frame counter (0x00A9C4EC) and the parent task (0x00ACA350).</summary>
	public const uint FrameCounterGlobal = 0x00A9C4EC, ParentGlobal = 0x00ACA350;

	/// <summary>The address of the fog callback (<see cref="SelectFogState"/>).</summary>
	public const uint FogCallback = 0x006644C4;

	/// <summary>The 0x006644C4 fog callback (cdecl, one argument): disables fog for the three recognized archive parts and enables it for everything else.</summary>
	/// <param name="part">The part being drawn.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006644C4)]
	public static void SelectFogState(uint part, INativeMemory memory, IAreaPortalHost host)
	{
		if (part == memory.ReadUInt32(FogPartFirst) || part == memory.ReadUInt32(FogPartSecond) || part == memory.ReadUInt32(FogPartThird))
			host.DisableFog();
		else
			host.EnableFog();
	}

	/// <summary>The 0x006642FC archive model lookup (key in <c>eax</c>): the model of the archive entry, or zero without an archive.</summary>
	/// <param name="key">The entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The model, or 0.</returns>
	[Original(0x006642FC)]
	public static uint LookupArchiveModel(uint key, INativeMemory memory, IAreaPortalHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return archive == 0 ? 0 : host.GetArchiveModel(archive, key);
	}

	/// <summary>The 0x00664314 archive motion lookup (key in <c>eax</c>): the motion of the archive entry, or zero without an archive.</summary>
	/// <param name="key">The entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The motion, or 0.</returns>
	[Original(0x00664314)]
	public static uint LookupArchiveMotion(uint key, INativeMemory memory, IAreaPortalHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		return archive == 0 ? 0 : host.GetArchiveMotion(archive, key);
	}

	/// <summary>The 0x00663E80 release: deletes and clears the five effect handles, releases and clears the texture list, then deletes and clears the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663E80)]
	public static void Release(INativeMemory memory, IAreaPortalHost host)
	{
		ReleaseHandle(SpawnerHandleSecond, memory, host);
		ReleaseHandle(SpawnerHandleFirst, memory, host);
		ReleaseHandle(ModelHandleThird, memory, host);
		ReleaseHandle(ModelHandleSecond, memory, host);
		ReleaseHandle(ModelHandleFirst, memory, host);
		uint textures = memory.ReadUInt32(TextureListGlobal);
		if (textures != 0)
		{
			host.ReleaseTextures(textures);
			host.FreeBlock(memory.ReadUInt32(TextureListGlobal));
			memory.WriteUInt32(TextureListGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	private static void ReleaseHandle(uint global, INativeMemory memory, IAreaPortalHost host)
	{
		uint handle = memory.ReadUInt32(global);
		if (handle == 0)
			return;
		host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle)), [1]);
		memory.WriteUInt32(global, 0);
	}

	/// <summary>The 0x00664AEC spawner handle creation: clears the two spawner handles, then creates them on parts 2 and 8 of archive entries 0x0B and 0x21 with the sound ids at 0x00A8FB18 and 0x00A8FB1C.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664AEC)]
	public static void CreateSpawnerHandles(INativeMemory memory, IAreaPortalHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(SpawnerHandleFirst, 0);
		memory.WriteUInt32(SpawnerHandleSecond, 0);
		uint entry = archive == 0 ? 0 : host.GetArchiveModel(archive, 0x0B);
		uint soundId = memory.ReadUInt32(SoundIdSecond);
		uint part = host.GetModelPart(entry, 2);
		memory.WriteUInt32(SpawnerHandleFirst, host.CreatePartEffect(1, part, soundId));
		archive = memory.ReadUInt32(ArchiveGlobal);
		entry = archive == 0 ? 0 : host.GetArchiveModel(archive, 0x21);
		soundId = memory.ReadUInt32(SoundIdThird);
		part = host.GetModelPart(entry, 8);
		memory.WriteUInt32(SpawnerHandleSecond, host.CreatePartEffect(1, part, soundId));
	}

	/// <summary>The 0x00664B64 model handle creation: clears the three model handles, then creates them on part 4 of archive entry 0x0C and on the light parts at 0x00A8FB04 and 0x00A8FAFC with the sound ids at 0x00A8FB14, 0x00A8FB24 and 0x00A8FB20.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664B64)]
	public static void CreateModelHandles(INativeMemory memory, IAreaPortalHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(ModelHandleFirst, 0);
		memory.WriteUInt32(ModelHandleSecond, 0);
		memory.WriteUInt32(ModelHandleThird, 0);
		uint entry = archive == 0 ? 0 : host.GetArchiveModel(archive, 0x0C);
		uint soundId = memory.ReadUInt32(SoundIdFirst);
		uint part = host.GetModelPart(entry, 4);
		uint handle = host.CreatePartEffect(1, part, soundId);
		uint secondSound = memory.ReadUInt32(SoundIdFifth);
		uint secondPart = memory.ReadUInt32(LightPartThird);
		memory.WriteUInt32(ModelHandleFirst, handle);
		handle = host.CreatePartEffect(1, secondPart, secondSound);
		uint thirdSound = memory.ReadUInt32(SoundIdFourth);
		uint thirdPart = memory.ReadUInt32(LightPartFirst);
		memory.WriteUInt32(ModelHandleSecond, handle);
		memory.WriteUInt32(ModelHandleThird, host.CreatePartEffect(1, thirdPart, thirdSound));
	}

	/// <summary>
	/// The 0x00664BDC loader: in area 0x1D it builds the archive (descriptor 0x009C8FAC) and loads the texture list 0x00939594 with the sound ids 0x13, 0x14, 6, 0x1A and 0x0F, in every
	/// other area the archive 0x009C8F90 and the texture list 0x009395AC with 0x10, 0x11, 1, 0x17 and 0x0D (the ids are set only when the texture list loads). It then reads the model
	/// parts of archive entries 0x0C and 0x0D, sets bit 20 of the three light part flag words and creates the model and spawner handles.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664BDC)]
	public static void Load(INativeMemory memory, IAreaPortalHost host)
	{
		bool caves = host.GetAreaId() == 0x1D;
		uint archive = host.AllocateArchiveObject(0x440);
		if (archive != 0)
			host.ConstructArchive(archive, 1, caves ? 0x009C8FACu : 0x009C8F90u, 0, 0, 0);
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint textures = host.LoadTextureList(caves ? 0x00939594u : 0x009395ACu);
		memory.WriteUInt32(TextureListGlobal, textures);
		if (textures != 0)
		{
			memory.WriteUInt32(SoundIdFirst, caves ? 0x13u : 0x10u);
			memory.WriteUInt32(SoundIdSecond, caves ? 0x14u : 0x11u);
			memory.WriteUInt32(SoundIdThird, caves ? 6u : 1u);
			memory.WriteUInt32(SoundIdFourth, caves ? 0x1Au : 0x17u);
			memory.WriteUInt32(SoundIdFifth, caves ? 0x0Fu : 0x0Du);
		}

		uint entry = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0x0C);
		if (entry != 0)
		{
			memory.WriteUInt32(FogPartFirst, host.GetModelPart(entry, 1));
			memory.WriteUInt32(FogPartSecond, host.GetModelPart(entry, 2));
			memory.WriteUInt32(FogPartThird, host.GetModelPart(entry, 4));
		}

		entry = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0x0D);
		if (entry != 0)
		{
			memory.WriteUInt32(LightPartFirst, host.GetModelPart(entry, 1));
			memory.WriteUInt32(LightPartSecond, host.GetModelPart(entry, 2));
			memory.WriteUInt32(LightPartThird, host.GetModelPart(entry, 3));
			SetLightPartBit(LightPartFirst, memory);
			SetLightPartBit(LightPartSecond, memory);
			SetLightPartBit(LightPartThird, memory);
		}

		CreateModelHandles(memory, host);
		CreateSpawnerHandles(memory, host);
	}

	private static void SetLightPartBit(uint global, INativeMemory memory)
	{
		uint part = memory.ReadUInt32(global);
		if (part != 0)
			memory.WriteUInt32(part, memory.ReadUInt32(part) | 0x00100000);
	}
}

/// <summary>
/// The area portal model object (vtable <c>0x00B34500</c>, 0xDC bytes): one of four portal kinds from the setting at +0x84 with an archive model (+0xD4), motion (+0xBC), a draw
/// range (+0xC0, +0xC4) and, for the fourth kind, a flag window (+0xCC count, +0xD0 first flag) that decides whether the shared light parts are lit.
/// </summary>
public static class AreaPortalModelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34500;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C), and the type name global it stores at +4.</summary>
	public const uint SpawnRecordSlotAddress = 0x00B34514, TypeNameGlobal = 0x009C8FBC;

	/// <summary>The kind table (four 24-byte rows from 0x009C8A80: model key, motion key or -1, motion speed, effect id, range, range) and the setup row table (four 44-byte rows from 0x009C8AE0).</summary>
	public const uint KindTable = 0x009C8A80, SetupRowTable = 0x009C8AE0;

	/// <summary>The unsigned integer adjustment table (0x009390C8, two floats) and the frame count bias (0x009390F8).</summary>
	public const uint UnsignedAdjustTable = 0x009390C8, FrameCountBias = 0x009390F8;

	/// <summary>The 0x00664328 factory (cdecl, one argument): allocates 0xDC bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00664328)]
	public static uint Create(uint spawn, INativeMemory memory, IAreaPortalHost host)
	{
		uint block = host.Allocate(0xDC);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(AreaPortalResources.ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x006643A4 constructor (thiscall, parent and spawn record, ret 8): runs the field task base constructor, stores the vtable and type name, applies the spawn record
	/// through the vtable, loads the kind, applies the setup row of the kind, finishes the setup and creates the kind's effect at the position (+0xD8, or zero for a negative id).
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006643A4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IAreaPortalHost host)
	{
		host.ConstructFieldTaskBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		LoadKind(instance, memory, host);
		int kind = AreaPortalMath.AbsoluteIndex(memory.ReadUInt32(instance + 0x84), host);
		if (kind > 3)
			kind = 3;
		memory.WriteUInt32(instance + 0xC8, unchecked((uint)kind));
		host.ApplySetupRow(instance, unchecked(SetupRowTable + (uint)kind * 44), 1);
		host.FinishObjectSetup(instance);
		uint stored = memory.ReadUInt32(instance + 0xC8);
		int effectId = unchecked((int)memory.ReadUInt32(unchecked(KindTable + 0x0C + stored * 24)));
		memory.WriteUInt32(instance + 0xD8, effectId < 0 ? 0 : host.CreateEffect(instance + 0x38, unchecked((uint)effectId)));
		return instance;
	}

	/// <summary>
	/// The 0x00664190 kind loader: takes the kind from the absolute value of the setting at +0x84 (at most 3, stored at +0xC8), and copies the kind row: the archive model (+0xD4), the
	/// motion (+0xBC, zero for key -1) with its speed (+0xB8) and frame count (+0xB4, the motion's unsigned count plus the bias), and the range pair (+0xC0, +0xC4). For kind 3 the high
	/// half of the word at +0x88 (at most 255) is the flag count (+0xCC) and the low half the first flag, limited to what is left of 256 (+0xD0); other kinds clear both.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664190)]
	public static void LoadKind(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		int kind = AreaPortalMath.AbsoluteIndex(memory.ReadUInt32(instance + 0x84), host);
		if (kind > 3)
			kind = 3;
		memory.WriteUInt32(instance + 0xC8, unchecked((uint)kind));
		uint model = AreaPortalResources.LookupArchiveModel(memory.ReadUInt32(unchecked(KindTable + (uint)kind * 24)), memory, host);
		uint stored = memory.ReadUInt32(instance + 0xC8);
		memory.WriteUInt32(instance + 0xD4, model);
		uint row = unchecked(KindTable + stored * 24);
		uint motionKey = memory.ReadUInt32(row + 4);
		uint motion;
		if (motionKey == 0xFFFFFFFF)
		{
			memory.WriteUInt32(instance + 0xBC, 0);
			motion = 0;
			memory.WriteUInt32(instance + 0xB8, 0);
		}
		else
		{
			motion = AreaPortalResources.LookupArchiveMotion(motionKey, memory, host);
			stored = memory.ReadUInt32(instance + 0xC8);
			memory.WriteUInt32(instance + 0xBC, motion);
			row = unchecked(KindTable + stored * 24);
			memory.WriteUInt32(instance + 0xB8, memory.ReadUInt32(row + 8));
		}

		if (motion != 0)
		{
			int count = unchecked((int)memory.ReadUInt32(motion + 4));
			uint high = memory.ReadUInt32(motion + 4) >> 31;
			double sum = (double)count + AreaPortalMath.ReadSingle(memory, UnsignedAdjustTable + high * 4);
			sum += AreaPortalMath.ReadSingle(memory, FrameCountBias);
			memory.WriteUInt32(instance + 0xB4, BitConverter.SingleToUInt32Bits((float)sum));
		}

		memory.WriteUInt32(instance + 0xC0, memory.ReadUInt32(row + 0x10));
		memory.WriteUInt32(instance + 0xC4, memory.ReadUInt32(row + 0x14));
		if (stored != 3)
		{
			memory.WriteUInt32(instance + 0xCC, 0);
			memory.WriteUInt32(instance + 0xD0, 0);
			return;
		}

		uint setting = memory.ReadUInt32(instance + 0x88);
		int flagCount = unchecked((int)(setting >> 16));
		if (flagCount >= 0xFF)
			flagCount = 0xFF;
		if (flagCount <= 0)
			flagCount = 0;
		memory.WriteUInt32(instance + 0xCC, unchecked((uint)flagCount));
		int first = (int)(setting & 0xFFFF);
		int window = 0x100 - flagCount;
		if (!(window < first))
			window = first;
		memory.WriteUInt32(instance + 0xD0, unchecked((uint)window));
	}

	/// <summary>The 0x00664180 virtual (slot 1): steps the animation frame when the object has a motion (+0xBC).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664180)]
	public static void Step(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		if (memory.ReadUInt32(instance + 0xBC) != 0)
			host.AdvanceAnimationFrame(instance);
	}

	/// <summary>
	/// The 0x00663F1C draw (virtual slot 2): when the virtual at slot 9 accepts the range (+0xC0, +0xC4) it enables fog, updates the effects, binds the textures, draws the model
	/// (posed by the motion at the frame +0xB0 when there is one, plainly otherwise) at the position and angle, clears the draw callback and ends the effects.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663F1C)]
	public static void Draw(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint accepted = host.CallVirtual(instance, memory.ReadUInt32(vtable + 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]);
		if (accepted == 0)
			return;
		host.EnableFog();
		UpdateEffects(instance, memory, host);
		host.BindTextures(memory.ReadUInt32(AreaPortalResources.TextureListGlobal));
		host.PushMatrixCopy();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint motion = memory.ReadUInt32(instance + 0xBC);
		if (motion != 0)
			host.DrawPosedModel(memory.ReadUInt32(instance + 0xD4), motion, memory.ReadUInt32(instance + 0xB0));
		else
			host.DrawModelPlain(memory.ReadUInt32(instance + 0xD4));
		host.PopMatrix();
		host.SetDrawCallback(0);
		EndEffects(instance, memory, host);
	}

	/// <summary>The 0x00663FA4 effect update: kind 2 restarts and sets up its effect, kind 3 lights the shared light parts when every flag of its window is set and restarts and sets up its two effects; other kinds do nothing.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663FA4)]
	public static void UpdateEffects(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0xC8);
		if (kind == 0)
			return;
		if (kind == 2)
		{
			UpdateKindTwoEffect(memory, host);
			return;
		}

		if (kind != 3)
			return;
		bool all = true;
		int count = unchecked((int)memory.ReadUInt32(instance + 0xCC));
		if (count > 0)
		{
			int index = 0;
			do
			{
				uint flag = unchecked((uint)(index + (int)memory.ReadUInt32(instance + 0xD0))) & 0xFFFF;
				if ((host.TestFlag(flag) & 0xFF) == 0)
					all = false;
				index++;
			}
			while (index < unchecked((int)memory.ReadUInt32(instance + 0xCC)));
		}

		if (all)
		{
			ClearLightBit(AreaPortalResources.LightPartSecond, memory);
			ClearLightBit(AreaPortalResources.LightPartThird, memory);
		}
		else
		{
			SetLightBit(AreaPortalResources.LightPartSecond, memory);
			SetLightBit(AreaPortalResources.LightPartThird, memory);
		}

		uint stamp = memory.ReadUInt32(AreaPortalResources.ModelFrameStamp);
		if (stamp != memory.ReadUInt32(AreaPortalResources.FrameCounterGlobal))
		{
			RestartHandle(AreaPortalResources.ModelHandleSecond, 1, memory, host);
			RestartHandle(AreaPortalResources.ModelHandleThird, 3, memory, host);
			memory.WriteUInt32(AreaPortalResources.ModelFrameStamp, memory.ReadUInt32(AreaPortalResources.FrameCounterGlobal));
		}

		host.ResetDrawState();
		StartHandle(AreaPortalResources.ModelHandleSecond, AreaPortalResources.SoundIdFifth, memory, host);
		StartHandle(AreaPortalResources.ModelHandleThird, AreaPortalResources.SoundIdFourth, memory, host);
	}

	private static void ClearLightBit(uint global, INativeMemory memory)
	{
		uint word = memory.ReadUInt32(global);
		if (word != 0)
			memory.WriteUInt32(word, memory.ReadUInt32(word) & 0xFFFFFFF7);
	}

	private static void SetLightBit(uint global, INativeMemory memory)
	{
		uint word = memory.ReadUInt32(global);
		if (word != 0)
			memory.WriteUInt32(word, memory.ReadUInt32(word) | 8);
	}

	private static void RestartHandle(uint global, uint mode, INativeMemory memory, IAreaPortalHost host)
	{
		uint handle = memory.ReadUInt32(global);
		if (handle != 0)
			host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 8), [0, mode]);
	}

	private static void StartHandle(uint global, uint soundGlobal, INativeMemory memory, IAreaPortalHost host)
	{
		uint handle = memory.ReadUInt32(global);
		if (handle != 0)
			host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 0x0C), [memory.ReadUInt32(soundGlobal)]);
	}

	/// <summary>The 0x006640C4 kind 2 effect update: restarts the first model handle when the frame counter moved, then sets up its effect with the sound id and installs the fog callback.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006640C4)]
	public static void UpdateKindTwoEffect(INativeMemory memory, IAreaPortalHost host)
	{
		uint frame = memory.ReadUInt32(AreaPortalResources.FrameCounterGlobal);
		uint handle;
		if (frame != memory.ReadUInt32(AreaPortalResources.ModelFrameStamp))
		{
			handle = memory.ReadUInt32(AreaPortalResources.ModelHandleFirst);
			if (handle != 0)
			{
				host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 8), [1, 0]);
				frame = memory.ReadUInt32(AreaPortalResources.FrameCounterGlobal);
				handle = memory.ReadUInt32(AreaPortalResources.ModelHandleFirst);
			}

			memory.WriteUInt32(AreaPortalResources.ModelFrameStamp, frame);
		}
		else
		{
			handle = memory.ReadUInt32(AreaPortalResources.ModelHandleFirst);
		}

		if (handle != 0)
		{
			host.ResetDrawState();
			handle = memory.ReadUInt32(AreaPortalResources.ModelHandleFirst);
			host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 0x0C), [memory.ReadUInt32(AreaPortalResources.SoundIdFirst)]);
		}

		host.SetDrawCallback(AreaPortalResources.FogCallback);
	}

	/// <summary>The 0x00664124 effect end: dispatches on the kind to <see cref="EndKindTwoEffect"/> (2) or <see cref="EndKindThreeEffects"/> (3).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664124)]
	public static void EndEffects(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0xC8);
		if (kind == 0)
			return;
		if (kind == 2)
			EndKindTwoEffect(memory, host);
		else if (kind == 3)
			EndKindThreeEffects(memory, host);
	}

	/// <summary>The 0x00664144 kind 3 effect end: stops the second and third model handles and releases the draw state.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664144)]
	public static void EndKindThreeEffects(INativeMemory memory, IAreaPortalHost host)
	{
		StopHandle(AreaPortalResources.ModelHandleSecond, memory, host);
		StopHandle(AreaPortalResources.ModelHandleThird, memory, host);
		host.ReleaseDrawState();
	}

	/// <summary>The 0x00664168 kind 2 effect end: stops the first model handle and, when there is one, releases the draw state.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664168)]
	public static void EndKindTwoEffect(INativeMemory memory, IAreaPortalHost host)
	{
		uint handle = memory.ReadUInt32(AreaPortalResources.ModelHandleFirst);
		if (handle == 0)
			return;
		host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 0x10), []);
		host.ReleaseDrawState();
	}

	private static void StopHandle(uint global, INativeMemory memory, IAreaPortalHost host)
	{
		uint handle = memory.ReadUInt32(global);
		if (handle != 0)
			host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 0x10), []);
	}
}

/// <summary>
/// The area portal spawner (vtable <c>0x00B344A0</c>, 0xC0 bytes): a link object whose kind (0..2, from the setting at +0x88) picks a row of the portal table; it draws its model
/// through the link base, plays its sound effects by kind and spawns the kind's seventeen emitters.
/// </summary>
public static class AreaPortalSpawnerObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B344A0;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C), and the type name global it stores at +4.</summary>
	public const uint SpawnRecordSlotAddress = 0x00B344B4, TypeNameGlobal = 0x009C8FC0;

	/// <summary>The portal table: three 0x120-byte rows from 0x009C8BA0 (the model key, then seventeen 16-byte emitter entries from +0x10), and the setup row table (three 44-byte rows from 0x009C8F00).</summary>
	public const uint PortalTable = 0x009C8BA0, SetupRowTable = 0x009C8F00;

	/// <summary>The 0x006644EC factory (cdecl, one argument): allocates 0xC0 bytes and, when that works, runs <see cref="Construct"/> with the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x006644EC)]
	public static uint Create(uint spawn, INativeMemory memory, IAreaPortalHost host)
	{
		uint block = host.Allocate(0xC0);
		if (block == 0)
			return 0;
		Construct(block, spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00664564 constructor (thiscall, spawn record, ret 4): runs the link base constructor, stores the vtable and type name, applies the spawn record through the vtable,
	/// takes the kind (at most 2) from the absolute value of the word at +0x88, selects the kind row, stores the sound index of +0x84 at +0xB8 (-1 outside 0..255), applies the
	/// setup row of the kind and finishes the setup. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00664564)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IAreaPortalHost host)
	{
		host.ConstructLinkBase(instance);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		int kind = AreaPortalMath.AbsoluteIndex(memory.ReadUInt32(instance + 0x88), host);
		if (kind >= 2)
			kind = 2;
		memory.WriteUInt32(instance + 0xBC, unchecked((uint)kind));
		SelectKind(instance, memory, host);
		int sound = unchecked((int)memory.ReadUInt32(instance + 0x84));
		memory.WriteUInt32(instance + 0xB8, sound < 0 || sound >= 0x100 ? 0xFFFFFFFF : unchecked((uint)sound));
		uint stored = memory.ReadUInt32(instance + 0xBC);
		host.ApplySetupRow(instance, unchecked(SetupRowTable + stored * 44), 1);
		host.FinishObjectSetup(instance);
		return instance;
	}

	/// <summary>The 0x0066466C kind selection: stores the archive model of the kind row (+0x34), the draw range 40.0 (+0xB0) and the texture list (+0x24).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066466C)]
	public static void SelectKind(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0xBC);
		uint model = AreaPortalResources.LookupArchiveModel(memory.ReadUInt32(unchecked(PortalTable + kind * 0x120)), memory, host);
		memory.WriteUInt32(instance + 0xB0, 0x42200000);
		memory.WriteUInt32(instance + 0x34, model);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(AreaPortalResources.TextureListGlobal));
	}

	/// <summary>The 0x006646A4 draw (virtual slot 2): runs the virtual at slot 12 (<see cref="PlaySound"/>), draws through the link base and runs the virtual at slot 13 (<see cref="StopSound"/>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006646A4)]
	public static void Draw(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x30), []);
		host.DrawObjectBase(instance);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x34), []);
	}

	/// <summary>
	/// The 0x006646C0 emitter spawn (virtual slot 14): builds the 0x4C-byte spawn record from the position, the texture list and fixed tuning, then for each of the seventeen entries of the
	/// kind row with a non-negative id it looks up the archive model, fills the entry position, allocates 0x24C bytes, runs the spawn record task constructor and turns the object into an
	/// emitter that follows this object (position and angle copied, state 0, 20 parts).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006646C0)]
	public static void SpawnEmitters(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint positionX = memory.ReadUInt32(instance + 0x38);
		uint positionY = memory.ReadUInt32(instance + 0x3C);
		uint positionZ = memory.ReadUInt32(instance + 0x40);
		Span<uint> record =
		[
			0x3EB33333, 0x3D8F5C29, 0x3F0A3D71, positionX, positionY, positionZ, 0x40200000, 0x40800000, 0x40200000, 0x200,
			0x150, 0x200, 1, 0x3C, positionY, 0x3F800000, 0, memory.ReadUInt32(AreaPortalResources.TextureListGlobal), 0x11,
		];
		uint entry = unchecked(PortalTable + 0x10 + memory.ReadUInt32(instance + 0xBC) * 0x120);
		for (int index = 0; index < 0x11; index++, entry += 0x10)
		{
			uint id = memory.ReadUInt32(entry);
			if (unchecked((int)id) < 0)
				continue;
			uint archive = memory.ReadUInt32(AreaPortalResources.ArchiveGlobal);
			record[16] = archive == 0 ? 0 : host.GetArchiveModel(archive, id);
			record[3] = memory.ReadUInt32(entry + 4);
			record[4] = memory.ReadUInt32(entry + 8);
			record[5] = memory.ReadUInt32(entry + 0xC);
			uint emitter = host.Allocate(0x24C);
			if (emitter == 0)
				continue;
			host.ConstructSpawnRecordTask(emitter, memory.ReadUInt32(AreaPortalResources.ParentGlobal), record);
			memory.WriteUInt32(emitter, AreaPortalEmitterObject.Vtable);
			memory.WriteUInt32(emitter + 4, memory.ReadUInt32(AreaPortalEmitterObject.TypeNameGlobal));
			AreaPortalEmitterObject.FollowOwner(emitter, instance, memory);
		}
	}

	/// <summary>
	/// The 0x006648B4 sound play (virtual slot 12): kind 0 restarts the second spawner handle when the frame counter moved and plays it with the sound id at 0x00A8FB1C; kind 2 does the
	/// same with the first handle and the sound id at 0x00A8FB18; kind 1 does nothing. A moved frame counter is stored at 0x00A8FAE8 first.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006648B4)]
	public static void PlaySound(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0xBC);
		if (kind == 2)
		{
			PlayHandle(AreaPortalResources.SpawnerHandleFirst, AreaPortalResources.SoundIdSecond, memory, host);
			kind = memory.ReadUInt32(instance + 0xBC);
		}

		if (kind == 0)
			PlayHandle(AreaPortalResources.SpawnerHandleSecond, AreaPortalResources.SoundIdThird, memory, host);
	}

	private static void PlayHandle(uint global, uint soundGlobal, INativeMemory memory, IAreaPortalHost host)
	{
		uint frame = memory.ReadUInt32(AreaPortalResources.FrameCounterGlobal);
		uint handle;
		if (frame != memory.ReadUInt32(AreaPortalResources.SpawnerFrameStamp))
		{
			handle = memory.ReadUInt32(global);
			memory.WriteUInt32(AreaPortalResources.SpawnerFrameStamp, frame);
			if (handle != 0)
			{
				host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 8), [0, 1]);
				handle = memory.ReadUInt32(global);
			}
		}
		else
		{
			handle = memory.ReadUInt32(global);
		}

		if (handle == 0)
			return;
		host.ResetDrawState();
		host.CallVirtual(memory.ReadUInt32(global), memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(global)) + 0x0C), [memory.ReadUInt32(soundGlobal)]);
	}

	/// <summary>The 0x00664978 sound stop (virtual slot 13): stops the first spawner handle for kind 2, or the second for kind 0, and releases the draw state when one was stopped.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664978)]
	public static void StopSound(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0xBC);
		if (kind == 2)
		{
			uint handle = memory.ReadUInt32(AreaPortalResources.SpawnerHandleFirst);
			if (handle != 0)
			{
				host.CallVirtual(handle, memory.ReadUInt32(memory.ReadUInt32(handle) + 0x10), []);
				host.ReleaseDrawState();
				kind = memory.ReadUInt32(instance + 0xBC);
			}
		}

		if (kind != 0)
			return;
		uint second = memory.ReadUInt32(AreaPortalResources.SpawnerHandleSecond);
		if (second == 0)
			return;
		host.CallVirtual(second, memory.ReadUInt32(memory.ReadUInt32(second) + 0x10), []);
		host.ReleaseDrawState();
	}
}

/// <summary>
/// The area portal emitter (vtable <c>0x00B34530</c>, 0x24C bytes): a spawn record task that follows its spawner (position +0x234, angle +0x240, state +0x244, parts +0x248) and draws
/// its parts at the spawner's position.
/// </summary>
public static class AreaPortalEmitterObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34530;

	/// <summary>The type name global stored at +4.</summary>
	public const uint TypeNameGlobal = 0x009C8FC4;

	/// <summary>The 0x00663E0C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/> and frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663E0C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IAreaPortalHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00663E30 destructor: stores the vtable and runs the spawn record task destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663E30)]
	public static void Destroy(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroySpawnRecordTask(instance);
	}

	/// <summary>
	/// The 0x006649BC constructor (thiscall, owner and spawn record, ret 8): runs the spawn record task constructor with the extra record, stores the vtable and type name and follows
	/// the owner (see <see cref="FollowOwner"/>). Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="owner">The object the emitter follows, or zero.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006649BC)]
	public static uint Construct(uint instance, uint owner, uint record, INativeMemory memory, IAreaPortalHost host)
	{
		host.ConstructSpawnRecordTaskWithExtra(instance, memory.ReadUInt32(AreaPortalResources.ParentGlobal), record);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		FollowOwner(instance, owner, memory);
		return instance;
	}

	/// <summary>Copies the owner's position (+0x38..+0x40) and angle (+0x60) to +0x234..+0x240 (all three of x, y and angle zero without an owner; +0x23C stays) and sets state 0 and 20 parts.</summary>
	/// <param name="instance">The emitter.</param>
	/// <param name="owner">The owner, or zero.</param>
	/// <param name="memory">The native memory.</param>
	internal static void FollowOwner(uint instance, uint owner, INativeMemory memory)
	{
		if (owner != 0)
		{
			memory.WriteUInt32(instance + 0x234, memory.ReadUInt32(owner + 0x38));
			memory.WriteUInt32(instance + 0x238, memory.ReadUInt32(owner + 0x3C));
			memory.WriteUInt32(instance + 0x23C, memory.ReadUInt32(owner + 0x40));
			memory.WriteUInt32(instance + 0x240, memory.ReadUInt32(owner + 0x60));
		}
		else
		{
			memory.WriteUInt32(instance + 0x238, 0);
			memory.WriteUInt32(instance + 0x234, 0);
			memory.WriteUInt32(instance + 0x240, 0);
		}

		memory.WriteUInt32(instance + 0x244, 0);
		memory.WriteUInt32(instance + 0x248, 0x14);
	}

	/// <summary>The 0x00664A48 virtual (slot 8, three arguments, ret 0xC): the sphere visibility test of the position at +0x234 with the second and third arguments (the first is unused).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="unused">The first argument, ignored.</param>
	/// <param name="maxDepth">The maximum depth bits.</param>
	/// <param name="radius">The radius bits.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The visibility result.</returns>
	[Original(0x00664A48)]
	public static uint IsVisible(uint instance, uint unused, uint maxDepth, uint radius, IAreaPortalHost host) =>
		host.IsSphereInView(instance + 0x234, maxDepth, radius);

	/// <summary>The 0x00664A60 virtual (slot 6): whether the spawn record task is inactive.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The inactive flag.</returns>
	[Original(0x00664A60)]
	public static uint IsInactive(uint instance, IAreaPortalHost host) => host.IsSpawnRecordTaskInactive(instance);

	/// <summary>The 0x00664A68 draw (virtual slot 10): unless the state at +0x244 is 1 it draws each of the parts (count at +0x54, records of 0x38 bytes from +0x70) under the emitter's position and angle.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00664A68)]
	public static void DrawParts(uint instance, INativeMemory memory, IAreaPortalHost host)
	{
		if (memory.ReadUInt32(instance + 0x244) == 1)
			return;
		host.PushMatrixCopy();
		host.TranslateMatrix(instance + 0x234);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x240));
		if (unchecked((int)memory.ReadUInt32(instance + 0x54)) > 0)
		{
			uint part = instance + 0x70;
			int index = 0;
			do
			{
				host.PushMatrixCopy();
				host.TranslateMatrix(part);
				host.ApplyPartTransform(memory.ReadUInt32(part + 0x18), memory.ReadUInt32(part + 0x1C), memory.ReadUInt32(part + 0x20));
				host.DrawModel(memory.ReadUInt32(instance + 0x64));
				host.PopMatrix();
				part += 0x38;
				index++;
			}
			while (index < unchecked((int)memory.ReadUInt32(instance + 0x54)));
		}

		host.PopMatrix();
	}
}
