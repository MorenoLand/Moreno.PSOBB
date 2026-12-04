using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the lobby scenery objects at <c>0x00672208..0x00673263</c>: the main scene object, the niji sprite object, the rainbow, stained glass and twin sprite objects, their factories
/// and resource loaders. All objects sit on the animated map object base (<c>0x006132E4</c>).
/// </summary>
public interface ILobbySceneryHost : INativeObjectHost
{
	/// <summary>0x006132E4: the animated map object constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>Calls the vtable slot 5 function <paramref name="function"/> (read from the vtable of the class) with the object in <c>ecx</c> and the spawn record (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x00509590: creates a sprite at the position <paramref name="position"/> with the given mode word (cdecl, two arguments); zero on failure.</summary>
	uint CreateSprite(uint position, uint mode);

	/// <summary>0x00508EFC: sets the flag word of a sprite (thiscall, one argument, ret 4).</summary>
	void SetSpriteFlags(uint sprite, uint flags);

	/// <summary>0x00508F48: refreshes a sprite (thiscall).</summary>
	void RefreshSprite(uint sprite);

	/// <summary>0x00508D4C: sets the frame of a sprite (thiscall, one argument, ret 4).</summary>
	void SetSpriteFrame(uint sprite, uint frame);

	/// <summary>0x00508DB8: places a sprite at the point <paramref name="position"/> (thiscall, one argument, ret 4).</summary>
	void PlaceSprite(uint sprite, uint position);

	/// <summary>0x00671E1C: stores the lobby stage at +0xCC of the object and the stage's word at +0xD0 (thiscall).</summary>
	void SelectStageWord(uint instance);

	/// <summary>0x00671ED4: when the word at +0xD0 is 3, poses the two sprites at +0xD8 and +0xDC under the object's matrix (thiscall).</summary>
	void PlaceStageSprites(uint instance);

	/// <summary>0x007B9A88: allocates the collider entries of the object from a template (thiscall, template and count, ret 8).</summary>
	void ApplyColliderTemplate(uint instance, uint template, uint count);

	/// <summary>0x007B999C: updates the world centers of the colliders of the object (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x00670FB8: the lobby event number (cdecl, no arguments).</summary>
	uint GetLobbyEvent();

	/// <summary>0x00671D78: the lobby stage (cdecl, no arguments): the event with 0xC mapped to 0 and 0xD mapped to 8.</summary>
	uint GetLobbyStage();

	/// <summary>0x00671040: whether the lobby event is not zero (cdecl, no arguments).</summary>
	uint HasLobbyEvent();

	/// <summary>0x00671008: whether bit 2 of the flags at +0x1C of the lobby record is set (cdecl, no arguments).</summary>
	uint IsLobbyFlagTwoSet();

	/// <summary>0x00671024: whether bit 4 of the flags at +0x1C of the lobby record is set (cdecl, no arguments).</summary>
	uint IsLobbyFlagFourSet();

	/// <summary>0x00671000: the lobby texture list (cdecl, no arguments).</summary>
	uint GetLobbyTextures();

	/// <summary>0x004F7C84: whether the debug display is on (cdecl); it is 1 when it is.</summary>
	uint IsDebugDisplayEnabled();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x0066F3D4: builds a scene object from a model node (cdecl, a leading 1, the node and a mode word); zero or the object.</summary>
	uint CreateSceneObject(uint first, uint node, uint mode);

	/// <summary>Calls the deleting destructor <paramref name="function"/> (read from vtable slot 0) on the object with the deletion flags (thiscall, one argument, ret 4).</summary>
	void DeleteVirtual(uint function, uint instance, uint flags);

	/// <summary>0x004066A8: deletes an archive object, freeing it when bit 0 of the flags is set (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint list);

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

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);
}

/// <summary>The fields and the fade arithmetic the lobby scenery objects share.</summary>
internal static class LobbySceneryFields
{
	/// <summary>The global the factories pass to the constructors as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The fade phase: 0 idle, 1 fading out, 2 fading in, 3 finished.</summary>
	public const uint Phase = 0xC8;

	/// <summary>The float fade amount.</summary>
	public const uint Alpha = 0xCC;

	/// <summary>The lobby stage at which the object is shown.</summary>
	public const uint TargetStage = 0xD0;

	/// <summary>The sprite held by the sprite objects.</summary>
	public const uint Sprite = 0xD4;

	/// <summary>The position of the object (three floats).</summary>
	public const uint Position = 0x38;

	/// <summary>The float 1.0.</summary>
	public const uint One = 0x3F800000;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>
	/// The model objects' fade-in step (phase 2): the alpha plus a step; below the limit it is stored, otherwise the phase becomes 3 and the alpha 1.0.
	/// </summary>
	public static void FadeIn(uint instance, uint stepGlobal, uint limitGlobal, INativeMemory memory)
	{
		double sum = (double)ReadSingle(memory, stepGlobal) + ReadSingle(memory, instance + Alpha);
		if (!(sum >= ReadSingle(memory, limitGlobal)))
		{
			memory.WriteUInt32(instance + Alpha, BitConverter.SingleToUInt32Bits((float)sum));
			return;
		}
		memory.WriteUInt32(instance + Phase, 3);
		memory.WriteUInt32(instance + Alpha, One);
	}

	/// <summary>
	/// The model objects' fade-out step (phase 1): the alpha plus a negative step; above the limit it is stored, otherwise the phase and the alpha become 0.
	/// </summary>
	public static void FadeOut(uint instance, uint stepGlobal, uint limitGlobal, INativeMemory memory)
	{
		double sum = (double)ReadSingle(memory, stepGlobal) + ReadSingle(memory, instance + Alpha);
		if (sum > ReadSingle(memory, limitGlobal))
		{
			memory.WriteUInt32(instance + Alpha, BitConverter.SingleToUInt32Bits((float)sum));
			return;
		}
		memory.WriteUInt32(instance + Phase, 0);
		memory.WriteUInt32(instance + Alpha, 0);
	}
}

/// <summary>
/// The lobby main scene object (vtable <c>0x00B35EA8</c>, 0xE0 bytes): two sprites at +0xD8 and +0xDC, the stage word at +0xD2 and the scenery archive that
/// <see cref="LoadResources"/> builds from <c>bm_obj_lobby_main.bml</c> into the globals at <c>0x00A8FDF0..0x00A8FE08</c>.
/// </summary>
public static class LobbyMainSceneObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35EA8;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xE0;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B35EBC;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9774;

	/// <summary>The collider template the constructor passes (one entry).</summary>
	public const uint ColliderTemplate = 0x009C9778;

	/// <summary>The loader record of <c>bm_obj_lobby_main.bml</c>.</summary>
	public const uint LoaderRecord = 0x009C9764;

	/// <summary>The globals the loader fills: the two scene objects, the two node payloads, a cleared word, the texture list and the archive.</summary>
	public const uint SceneObjectGlobal = 0x00A8FDF0, SecondSceneObjectGlobal = 0x00A8FDF4, FirstPayloadGlobal = 0x00A8FDF8, SecondPayloadGlobal = 0x00A8FDFC,
		ClearedGlobal = 0x00A8FE00, TexturesGlobal = 0x00A8FE04, ArchiveGlobal = 0x00A8FE08;

	/// <summary>The sprite mode both sprites are created with.</summary>
	public const uint SpriteMode = 0x222;

	/// <summary>The flags both sprites get.</summary>
	public const uint SpriteFlags = 0x40;

	/// <summary>
	/// The 0x00672208 function: deletes the two scene objects through their deleting destructors (vtable slot 0, flags 1) and clears their globals, then deletes the archive
	/// (0x004066A8, flags 1) and clears its global. Globals that are zero are left alone.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672208)]
	public static void ReleaseResources(INativeMemory memory, ILobbySceneryHost host)
	{
		foreach (uint global in new[] { SecondSceneObjectGlobal, SceneObjectGlobal })
		{
			uint sceneObject = memory.ReadUInt32(global);
			if (sceneObject == 0)
				continue;
			host.DeleteVirtual(memory.ReadUInt32(memory.ReadUInt32(sceneObject)), sceneObject, 1);
			memory.WriteUInt32(global, 0);
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00672254 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00672254)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(LobbySceneryFields.ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006722D0 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5 and creates the two sprites.
	/// It then sets the stage word, runs the two stage steps, starts fading in (phase 2, +0xC4 = 120.0) and registers the collider template and the entity. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006722D0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		foreach (uint offset in new uint[] { 0xD8, 0xDC })
		{
			uint sprite = host.CreateSprite(instance + LobbySceneryFields.Position, SpriteMode);
			memory.WriteUInt32(instance + offset, sprite);
			if (sprite != 0)
			{
				host.SetSpriteFlags(sprite, SpriteFlags);
				host.RefreshSprite(memory.ReadUInt32(instance + offset));
			}
		}
		SetStageWord(instance, memory);
		host.SelectStageWord(instance);
		host.PlaceStageSprites(instance);
		memory.WriteUInt32(instance + LobbySceneryFields.Sprite, LobbySceneryFields.One);
		memory.WriteUInt32(instance + LobbySceneryFields.Phase, 2);
		memory.WriteUInt32(instance + 0xC4, 0x42F00000);
		memory.WriteUInt32(instance + 0xB0, 0);
		host.ApplyColliderTemplate(instance, ColliderTemplate, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The 0x00672410 function: stores the kind at +0x84 into the word at +0xD2 when it is 1 to 9, otherwise zero.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00672410)]
	public static void SetStageWord(uint instance, INativeMemory memory)
	{
		uint kind = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt16(instance + 0xD2, kind - 1 <= 8 ? unchecked((ushort)kind) : (ushort)0);
	}

	/// <summary>
	/// The 0x006724B4 loader: constructs the archive from <see cref="LoaderRecord"/> (when the allocation worked) and stores it, then stores the lobby texture list. It reads the payloads of
	/// archive models 6 and 2 into the payload globals, clears three globals and builds the two scene objects from the nodes under models 6 and 2.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006724B4)]
	public static void LoadResources(INativeMemory memory, ILobbySceneryHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.GetLobbyTextures());
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 6);
		memory.WriteUInt32(SecondPayloadGlobal, memory.ReadUInt32(Descend(model, 6, memory) + 4));
		model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 2);
		memory.WriteUInt32(FirstPayloadGlobal, memory.ReadUInt32(Descend(model, 3, memory) + 4));
		memory.WriteUInt32(ClearedGlobal, 0);
		memory.WriteUInt32(SceneObjectGlobal, 0);
		memory.WriteUInt32(SecondSceneObjectGlobal, 0);
		model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 6);
		memory.WriteUInt32(SceneObjectGlobal, host.CreateSceneObject(1, Descend(model, 6, memory), 0xA));
		model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 2);
		memory.WriteUInt32(SecondSceneObjectGlobal, host.CreateSceneObject(1, Descend(model, 3, memory), 0x1A));
	}

	/// <summary>Follows the pointer at +0x2C of a model and then <paramref name="hops"/> pointers at +0x30.</summary>
	private static uint Descend(uint model, int hops, INativeMemory memory)
	{
		uint node = memory.ReadUInt32(model + 0x2C);
		for (int hop = 0; hop < hops; hop++)
			node = memory.ReadUInt32(node + 0x30);
		return node;
	}
}

/// <summary>
/// The lobby niji sprite object (vtable <c>0x00B35F50</c>, 0xD8 bytes): one sprite at +0xD4 whose frame comes from the float at +0x68 and whose flags follow the floats and words of the spawn record.
/// </summary>
public static class LobbyNijiSpriteObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35F50;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD8;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B35F64;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C97C0;

	/// <summary>The fade-in step (0.1) and limit (1.0), the fade-out limit (0.0) and step (-0.1), and the flag mode threshold (0.0).</summary>
	public const uint FadeInStepGlobal = 0x0093A7C4, FadeInLimitGlobal = 0x0093A7C8, FadeOutLimitGlobal = 0x0093A7CC, FadeOutStepGlobal = 0x0093A7D0, FlagLimitGlobal = 0x0093A7D4;

	/// <summary>The number of sprite frames; the frame is clamped to the last one.</summary>
	public const int FrameCount = 0x240;

	/// <summary>The 0x00672618 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672618)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySceneryHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0067263C destructor: stores the vtable, marks the sprite at +0xD4 for release (word +8 |= 1) and clears the field, then runs the map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067263C)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		uint sprite = memory.ReadUInt32(instance + LobbySceneryFields.Sprite);
		memory.WriteUInt32(instance, Vtable);
		if (sprite != 0)
		{
			memory.WriteUInt16(sprite + 8, (ushort)(memory.ReadUInt16(sprite + 8) | 1));
			memory.WriteUInt32(instance + LobbySceneryFields.Sprite, 0);
		}
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x006726B0 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x006726B0)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(LobbySceneryFields.ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0067272C constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5, creates the sprite
	/// at +0xD4, applies the stage state and sets the alpha to 1.0. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067272C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		memory.WriteUInt32(instance + LobbySceneryFields.Sprite, host.CreateSprite(instance + LobbySceneryFields.Position, 1));
		ApplyStageState(instance, memory, host);
		memory.WriteUInt32(instance + LobbySceneryFields.Alpha, LobbySceneryFields.One);
		return instance;
	}

	/// <summary>
	/// The 0x006727C4 function: maps the kind at +0x84 (1 to 9) to the target stage at +0xD0, sets the phase to 3 when the lobby stage is that stage and to 0 otherwise, and sets the sprite frame from the float at +0x68 (clamped to 0..0x23F).
	/// It then builds the sprite flags from the float at +0x70 and the words at +0x88 and +0x8C, sets them on the sprite and places it at the object's position.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006727C4)]
	public static void ApplyStageState(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		uint kind = memory.ReadUInt32(instance + 0x84);
		uint target = kind - 1 <= 8 ? StageTargets[kind - 1] : 0;
		memory.WriteUInt32(instance + LobbySceneryFields.TargetStage, target);
		memory.WriteUInt32(instance + LobbySceneryFields.Phase, host.GetLobbyStage() == memory.ReadUInt32(instance + LobbySceneryFields.TargetStage) ? 3u : 0u);
		int frame = FloatingPointMath.TruncateToInt32(LobbySceneryFields.ReadSingle(memory, instance + 0x68));
		if (frame < 0)
			frame = 0;
		if (frame >= FrameCount)
			frame = FrameCount - 1;
		uint sprite = memory.ReadUInt32(instance + LobbySceneryFields.Sprite);
		if (sprite != 0)
		{
			host.SetSpriteFrame(sprite, unchecked((uint)frame));
			sprite = memory.ReadUInt32(instance + LobbySceneryFields.Sprite);
		}
		uint flags = 0;
		float mode = LobbySceneryFields.ReadSingle(memory, instance + 0x70);
		bool first = memory.ReadUInt32(instance + 0x88) == 1;
		if (!(mode >= LobbySceneryFields.ReadSingle(memory, FlagLimitGlobal)))
		{
			flags = first ? 0x42u : 2u;
		}
		else
		{
			switch (FloatingPointMath.TruncateToInt32(mode))
			{
				case 2:
					flags = memory.ReadUInt32(instance + 0x88) == 1 ? 0x48u : 8u;
					break;
				case 3:
					flags = memory.ReadUInt32(instance + 0x88) == 1 ? 0x44u : 4u;
					break;
				default:
					if (memory.ReadUInt32(instance + 0x88) == 1)
						flags = 0x40;
					break;
			}
		}
		if (memory.ReadUInt32(instance + 0x8C) == 1)
			flags |= 0x2000;
		if (sprite == 0)
			return;
		host.SetSpriteFlags(sprite, flags);
		sprite = memory.ReadUInt32(instance + LobbySceneryFields.Sprite);
		if (sprite != 0)
			host.PlaceSprite(sprite, instance + LobbySceneryFields.Position);
	}

	/// <summary>
	/// The 0x006729D0 function: does nothing while the debug display is on (1). Otherwise it steps the phase: idle becomes fading in once the lobby stage is the target stage (the sprite is refreshed), fading in and out ramp the alpha by 0.1 and copy it into the sprite,
	/// and any other phase becomes fading out once the lobby stage leaves the target stage.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006729D0)]
	public static void Step(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		if (host.IsDebugDisplayEnabled() == 1)
			return;
		uint phase = memory.ReadUInt32(instance + LobbySceneryFields.Phase);
		if (phase == 0)
		{
			if (host.GetLobbyStage() == memory.ReadUInt32(instance + LobbySceneryFields.TargetStage))
				memory.WriteUInt32(instance + LobbySceneryFields.Phase, 2);
			uint sprite = memory.ReadUInt32(instance + LobbySceneryFields.Sprite);
			if (sprite != 0)
				host.RefreshSprite(sprite);
			return;
		}
		if (phase == 2)
		{
			double sum = (double)LobbySceneryFields.ReadSingle(memory, FadeInStepGlobal) + LobbySceneryFields.ReadSingle(memory, instance + LobbySceneryFields.Alpha);
			uint alpha;
			if (!(sum >= LobbySceneryFields.ReadSingle(memory, FadeInLimitGlobal)))
			{
				alpha = BitConverter.SingleToUInt32Bits((float)sum);
				memory.WriteUInt32(instance + LobbySceneryFields.Alpha, alpha);
			}
			else
			{
				alpha = memory.ReadUInt32(FadeInLimitGlobal);
				memory.WriteUInt32(instance + LobbySceneryFields.Phase, 3);
				memory.WriteUInt32(instance + LobbySceneryFields.Alpha, LobbySceneryFields.One);
			}
			StoreSpriteAlpha(instance, alpha, memory);
			return;
		}
		if (phase == 1)
		{
			double sum = (double)LobbySceneryFields.ReadSingle(memory, FadeOutStepGlobal) + LobbySceneryFields.ReadSingle(memory, instance + LobbySceneryFields.Alpha);
			if (!(sum > LobbySceneryFields.ReadSingle(memory, FadeOutLimitGlobal)))
			{
				memory.WriteUInt32(instance + LobbySceneryFields.Phase, 0);
				memory.WriteUInt32(instance + LobbySceneryFields.Alpha, 0);
				return;
			}
			uint alpha = BitConverter.SingleToUInt32Bits((float)sum);
			memory.WriteUInt32(instance + LobbySceneryFields.Alpha, alpha);
			StoreSpriteAlpha(instance, alpha, memory);
			return;
		}
		if (host.GetLobbyStage() != memory.ReadUInt32(instance + LobbySceneryFields.TargetStage))
			memory.WriteUInt32(instance + LobbySceneryFields.Phase, 1);
	}

	/// <summary>The target stage of each kind (1 to 9).</summary>
	private static readonly uint[] StageTargets = [1, 5, 7, 3, 9, 8, 4, 0xA, 0xB];

	private static void StoreSpriteAlpha(uint instance, uint alpha, INativeMemory memory)
	{
		uint sprite = memory.ReadUInt32(instance + LobbySceneryFields.Sprite);
		if (sprite == 0)
			return;
		memory.WriteUInt32(sprite + 0x44, alpha);
		memory.WriteUInt32(sprite + 0x48, LobbySceneryFields.One);
	}
}

/// <summary>
/// The lobby rainbow model object (vtable <c>0x00B36020</c>, 0xD0 bytes): a model from <c>bm_obj_lobby_rainbow.bml</c> (the archive at <c>0x00A8FE14</c>) drawn with a fading scale, shown while the
/// lobby has an event.
/// </summary>
public static class LobbyRainbowModelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36020;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD0;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B36034;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C97DC;

	/// <summary>The loader record of <c>bm_obj_lobby_rainbow.bml</c>.</summary>
	public const uint LoaderRecord = 0x009C97CC;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FE14;

	/// <summary>The fade-in step (0.1) and limit (1.0), and the fade-out limit (0.0) and step (-0.1).</summary>
	public const uint FadeInLimitGlobal = 0x0093A7E0, FadeInStepGlobal = 0x0093A7E4, FadeOutLimitGlobal = 0x0093A7E8, FadeOutStepGlobal = 0x0093A7EC;

	/// <summary>The 0x00672AE8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672AE8)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySceneryHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00672B0C destructor: stores the vtable and runs the map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672B0C)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x00672B5C function: deletes the archive (0x004066A8, flags 1) and clears its global, unless it is zero.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672B5C)]
	public static void ReleaseResources(INativeMemory memory, ILobbySceneryHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00672B7C factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00672B7C)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(LobbySceneryFields.ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00672BF8 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor and passes the spawn record to vtable slot 5. The phase becomes 0 when
	/// the lobby has an event and 3 otherwise, the alpha 1.0, and the model (+0x34) and texture list (+0x24) come from the first entry of the archive. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00672BF8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		memory.WriteUInt32(instance + LobbySceneryFields.Phase, host.HasLobbyEvent() != 0 ? 0u : 3u);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + LobbySceneryFields.Alpha, LobbySceneryFields.One);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC));
		return instance;
	}

	/// <summary>
	/// The 0x00672CB8 function: steps the phase. Idle (0) becomes fading in (2) when bit 4 of the lobby flags is set; fading in and out ramp the alpha (+0xCC) by 0.1 up to 1.0 (then phase 3) and down to 0.0 (then
	/// phase 0); any other phase becomes fading out (1) when bit 2 of the lobby flags is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672CB8)]
	public static void Step(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		uint phase = memory.ReadUInt32(instance + LobbySceneryFields.Phase);
		if (phase == 0)
		{
			if (host.IsLobbyFlagFourSet() != 0)
				memory.WriteUInt32(instance + LobbySceneryFields.Phase, 2);
		}
		else if (phase == 2)
			LobbySceneryFields.FadeIn(instance, FadeInStepGlobal, FadeInLimitGlobal, memory);
		else if (phase == 1)
			LobbySceneryFields.FadeOut(instance, FadeOutStepGlobal, FadeOutLimitGlobal, memory);
		else if (host.IsLobbyFlagTwoSet() != 0)
			memory.WriteUInt32(instance + LobbySceneryFields.Phase, 1);
	}

	/// <summary>
	/// The 0x00672D6C function: draws nothing while idle (phase 0). Otherwise it turns the render state off, binds the texture list (+0x24), pushes the matrix, translates by the position (+0x38), rotates by
	/// the word at +0x60, scales by (alpha, 1.0, alpha) unless the phase is 3, draws the model (+0x34), pops the matrix and restores the render state.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672D6C)]
	public static void Draw(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		if (memory.ReadUInt32(instance + LobbySceneryFields.Phase) == 0)
			return;
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrix(instance + LobbySceneryFields.Position);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		if (memory.ReadUInt32(instance + LobbySceneryFields.Phase) != 3)
		{
			uint alpha = memory.ReadUInt32(instance + LobbySceneryFields.Alpha);
			host.ScaleMatrix(0, alpha, LobbySceneryFields.One, alpha);
		}
		host.DrawModel(memory.ReadUInt32(instance + 0x34));
		host.PopMatrix();
		host.RestoreRenderState();
	}

	/// <summary>The 0x00672DD4 loader: constructs the archive from <see cref="LoaderRecord"/> (mode 1, when the allocation worked) and stores it, or zero, in the archive global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672DD4)]
	public static void LoadResources(INativeMemory memory, ILobbySceneryHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}
}

/// <summary>
/// The lobby stained glass model object (vtable <c>0x00B360F0</c>, 0xD4 bytes): a model from <c>bm_obj_lobby_stendglass.bml</c> (the archive at <c>0x00A8FE24</c>) shown while the lobby event matches the
/// target stage (0 when the word at +0x84 is not positive, else 1).
/// </summary>
public static class LobbyStendGlassModelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B360F0;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xD4;

	/// <summary>The vtable slot 5 the constructor calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B36104;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C97F8;

	/// <summary>The loader record of <c>bm_obj_lobby_stendglass.bml</c>.</summary>
	public const uint LoaderRecord = 0x009C97E8;

	/// <summary>The globals holding the texture list and the archive.</summary>
	public const uint TexturesGlobal = 0x00A8FE20, ArchiveGlobal = 0x00A8FE24;

	/// <summary>The fade-in limit (1.0) and step (0.1), and the fade-out limit (0.0) and step (-0.1).</summary>
	public const uint FadeInLimitGlobal = 0x0093A828, FadeInStepGlobal = 0x0093A82C, FadeOutLimitGlobal = 0x0093A830, FadeOutStepGlobal = 0x0093A834;

	/// <summary>The 0x00672E58 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672E58)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySceneryHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00672E7C destructor: stores the vtable and runs the map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672E7C)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMapObject(instance);
	}

	/// <summary>The 0x00672ECC function: deletes the archive (0x004066A8, flags 1) and clears its global, unless it is zero.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00672ECC)]
	public static void ReleaseResources(INativeMemory memory, ILobbySceneryHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00672EEC factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00672EEC)]
	public static uint Create(uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(LobbySceneryFields.ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00672F68 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor, passes the spawn record to vtable slot 5 and selects the stage.
	/// The alpha becomes 1.0, the model (+0x34) comes from the first entry of the archive and the texture list (+0x24) from its global. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00672F68)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ILobbySceneryHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		SelectStage(instance, memory, host);
		memory.WriteUInt32(instance + LobbySceneryFields.Alpha, LobbySceneryFields.One);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + 0x42C) + 8));
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(TexturesGlobal));
		return instance;
	}

	/// <summary>The 0x0067300C function: the target stage (+0xD0) becomes 1 when the word at +0x84 is positive, else 0; the phase becomes 3 when the lobby event is that stage, else 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067300C)]
	public static void SelectStage(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		memory.WriteUInt32(instance + LobbySceneryFields.TargetStage, unchecked((int)memory.ReadUInt32(instance + 0x84)) > 0 ? 1u : 0u);
		memory.WriteUInt32(instance + LobbySceneryFields.Phase, host.GetLobbyEvent() == memory.ReadUInt32(instance + LobbySceneryFields.TargetStage) ? 3u : 0u);
	}

	/// <summary>
	/// The 0x00673054 function: asks for the debug display and ignores the answer, then steps the phase. Idle (0) becomes fading in (2) when the lobby event is the target stage; fading in and out ramp the
	/// alpha (+0xCC) by 0.1 up to 1.0 (then phase 3) and down to 0.0 (then phase 0); any other phase becomes fading out (1) when the lobby event leaves the target stage.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673054)]
	public static void Step(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		_ = host.IsDebugDisplayEnabled();
		uint phase = memory.ReadUInt32(instance + LobbySceneryFields.Phase);
		if (phase == 0)
		{
			if (host.GetLobbyEvent() == memory.ReadUInt32(instance + LobbySceneryFields.TargetStage))
				memory.WriteUInt32(instance + LobbySceneryFields.Phase, 2);
		}
		else if (phase == 2)
			LobbySceneryFields.FadeIn(instance, FadeInStepGlobal, FadeInLimitGlobal, memory);
		else if (phase == 1)
			LobbySceneryFields.FadeOut(instance, FadeOutStepGlobal, FadeOutLimitGlobal, memory);
		else if (host.GetLobbyEvent() != memory.ReadUInt32(instance + LobbySceneryFields.TargetStage))
			memory.WriteUInt32(instance + LobbySceneryFields.Phase, 1);
	}

	/// <summary>The 0x00673114 loader: constructs the archive from <see cref="LoaderRecord"/> (mode 5, when the allocation worked), stores it, then stores the lobby texture list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00673114)]
	public static void LoadResources(INativeMemory memory, ILobbySceneryHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.GetLobbyTextures());
	}
}

/// <summary>The lobby twin sprite object (vtable <c>0x00B361C0</c>): two sprites at +0xD4 and +0xD8 that its destructor marks for release.</summary>
public static class LobbyTwinSpriteObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B361C0;

	/// <summary>The offset of the second sprite.</summary>
	public const uint SecondSprite = 0xD8;

	/// <summary>The 0x006731A8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006731A8)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, ILobbySceneryHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006731CC destructor: stores the vtable, marks both sprites for release (word +8 |= 1) and clears their fields, then runs the map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006731CC)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySceneryHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, (int)LobbySceneryFields.Sprite, memory);
		NativeObjects.ReleaseChild(instance, (int)SecondSprite, memory);
		host.DestroyMapObject(instance);
	}
}
