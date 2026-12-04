using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the turiten signal field objects (the <c>fs_obj_turiten_singo</c> model objects): map objects on the
/// base constructor <c>0x00770748</c> that play a motion when a player comes close and mark the players they touch.
/// </summary>
public interface ITuritenSignalHost : INativeObjectHost
{
	/// <summary>0x00770748: the map object constructor (thiscall, ret 4): the parent task.</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x00770660: the map object destructor (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (the callee pops them); the result is <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>Calls the virtual function at <paramref name="function"/> like <see cref="CallVirtual"/> for callees that return a float in <c>st0</c>.</summary>
	float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion record of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x005B90D0: prepares the textures of every archive entry once (thiscall).</summary>
	void FinalizeArchive(uint archive);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x00857E98: frees heap memory (cdecl).</summary>
	void FreeMemory(uint pointer);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns nonzero.</summary>
	int IsPaused();

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x0078EA50: the squared planar distance between two position records (cdecl, float in <c>st0</c>).</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x00835C3C: transforms the position record by the matrix stack head into <paramref name="result"/> (cdecl, three floats).</summary>
	void TransformPosition(uint position, Span<byte> result);

	/// <summary>0x008144B0: plays <paramref name="sound"/> for the object at the position record (cdecl, five arguments; the last two are zero).</summary>
	void PlaySoundAt(int sound, uint instance, uint position);

	/// <summary>0x007AAA30: whether the object's motion timer passes <paramref name="frame"/> within this step (thiscall, ret 4).</summary>
	int HasMotionPassedFrame(uint instance, float frame);

	/// <summary>0x0050B510: spawns effect <paramref name="effect"/> at the position record (cdecl, two arguments).</summary>
	void SpawnEffect(uint position, int effect);

	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/>, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x007B8338: whether <paramref name="entity"/> is within <paramref name="radius"/> of the object (thiscall, ret 8).</summary>
	int IsEntityWithinRadius(uint instance, uint entity, float radius);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00816E60: clears switch flag <paramref name="flag"/> (cdecl).</summary>
	void ClearSwitchFlag(uint flag);

	/// <summary>0x00835068: starts the render batch (cdecl).</summary>
	void BeginRender();

	/// <summary>0x00835078: ends the render batch (cdecl).</summary>
	void EndRender();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00835574: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00835120: draws a mesh (mesh in <c>ecx</c>).</summary>
	void DrawMesh(uint mesh);

	/// <summary>0x00835090: draws a map mesh node tree (root in <c>ecx</c>).</summary>
	void DrawMeshTree(uint root);
}

/// <summary>
/// The base of the turiten signal objects (vtable <c>0x00B28D80</c>): a state word at +0x32E (0 idle, 1 running, 2 finishing, 3 held), a
/// motion timer at +0xC0 with its limit at +0xC4 and step at +0xC8, and a table of up to four marked players at +0x344.
/// </summary>
public static class TuritenSignal
{
	/// <summary>The vtable of the base class, which the destructor chain stores at +0.</summary>
	public const uint Vtable = 0x00B28D80;

	/// <summary>The address of the base vtable's construct slot, called with the spawn record.</summary>
	public const uint ConstructSlotAddress = 0x00B28D94;

	/// <summary>The vtable offset of the in-view test slot (two float arguments).</summary>
	public const uint InViewSlot = 0x24;

	/// <summary>The vtable offset of the slot that resets the motion and state.</summary>
	public const uint ResetSlot = 0x144;

	/// <summary>The vtable offset of the per-step state machine slot.</summary>
	public const uint UpdateSlot = 0x148;

	/// <summary>The vtable offset of the slot that returns the mark strength for a parameter.</summary>
	public const uint StrengthSlot = 0x14C;

	/// <summary>The vtable offset of the player slot that receives the mark.</summary>
	public const uint MarkSlot = 0x60;

	/// <summary>The size of an object.</summary>
	public const int ObjectSize = 0x368;

	/// <summary>The offset of the loader model of the object.</summary>
	public const uint ModelOffset = 0x34;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the angle word.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the pointer to the collider block (+0x18 holds its flags).</summary>
	public const uint ColliderOffset = 0xA4;

	/// <summary>The offset of the float motion time.</summary>
	public const uint TimeOffset = 0xC0;

	/// <summary>The offset of the float motion limit.</summary>
	public const uint LimitOffset = 0xC4;

	/// <summary>The offset of the float motion step.</summary>
	public const uint StepOffset = 0xC8;

	/// <summary>The offset of the motion record.</summary>
	public const uint MotionOffset = 0xF8;

	/// <summary>The offset of the state word.</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The offset of the float mark parameter.</summary>
	public const uint MarkParameterOffset = 0x340;

	/// <summary>The offset of the four marked player pointers.</summary>
	public const uint MarkedOffset = 0x344;

	/// <summary>The offset of the number of marked players.</summary>
	public const uint MarkedCountOffset = 0x354;

	/// <summary>The offset of the float lower mesh threshold (the render compares the other float against it).</summary>
	public const uint ThresholdOffset = 0x35C;

	/// <summary>The offset of the float level of the mesh render.</summary>
	public const uint LevelOffset = 0x358;

	/// <summary>The offset of the render mode (0 stepped meshes, otherwise the switch tree).</summary>
	public const uint ModeOffset = 0x360;

	/// <summary>The offset of the switch flag word.</summary>
	public const uint SwitchOffset = 0x364;

	/// <summary>The loader archive global.</summary>
	public const uint ArchiveGlobal = 0x00A8ED80;

	/// <summary>The loader texture holder global (three texture lists).</summary>
	public const uint HolderGlobal = 0x00A8ED84;

	/// <summary>The mesh node tree root global.</summary>
	public const uint NodeGlobal = 0x00A8ED78;

	/// <summary>The archive entry of the object's model.</summary>
	public const uint ModelIndexGlobal = 0x00A8ED74;

	/// <summary>The archive entry of the object's motion.</summary>
	public const uint MotionIndexGlobal = 0x00A8ED70;

	/// <summary>The parent task global the factory passes to the constructors.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global whose value players must share to be marked.</summary>
	public const uint PlayerGroupGlobal = 0x00AAFCA0;

	/// <summary>The global that holds the camera record.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The collider template the constructor initializes the colliders from.</summary>
	public const uint ColliderTable = 0x009C5C18;

	/// <summary>The byte count of the loader archive block.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The byte count of the loader texture holder.</summary>
	public const int HolderSize = 0xC;

	/// <summary>The loader record of the alternate model archive (areas 0x13 and 0x14).</summary>
	public const uint AlternateRecord = 0x009C5BFC;

	/// <summary>The loader record of the model archive.</summary>
	public const uint Record = 0x009C5BDC;

	/// <summary>The texture archive name of the first texture list.</summary>
	public const uint TextureName = 0x00931F94;

	/// <summary>The texture archive name of the second texture list.</summary>
	public const uint LitTextureName = 0x00931FB0;

	/// <summary>The squared planar distance past which the object is idle (50 units).</summary>
	public const float ActiveRangeSquared = 2500.0f;

	/// <summary>The view-space depth past which the object is not active.</summary>
	public const float DepthLimit = -35.0f;

	/// <summary>The radius within which a player is marked.</summary>
	public const float MarkRadius = 100.0f;

	/// <summary>The motion frame at which the step spawns its effect.</summary>
	public const float EffectFrame = 8.0f;

	/// <summary>The effect the step spawns.</summary>
	public const int EffectId = 100;

	/// <summary>The number of player slots the marking scans.</summary>
	public const int PlayerSlots = 12;

	/// <summary>The 0x00626B7C deleting destructor of the base class: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626B7C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITuritenSignalHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00626C14 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626C14)]
	public static void Destroy(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyMapObject(instance);
	}

	/// <summary>The destructor body the derived classes share: stores their vtable, then runs <see cref="Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The derived vtable.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void DestroyDerived(uint instance, uint vtable, INativeMemory memory, ITuritenSignalHost host)
	{
		memory.WriteUInt32(instance, vtable);
		Destroy(instance, memory, host);
	}

	/// <summary>The 0x00626D64 vtable slot (slot 23, ret 8): returns 0.0.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The float constant 0.0 from <c>0x00931E98</c>.</returns>
	[Original(0x00626D64)]
	public static float ZeroSlot23(INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(0x00931E98));

	/// <summary>The 0x006271C8 vtable slot (slot 24, ret 0x18): returns 0.0.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The float constant 0.0 from <c>0x00931E64</c>.</returns>
	[Original(0x006271C8)]
	public static float ZeroSlot24(INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(0x00931E64));

	/// <summary>The 0x006271D4 vtable slot (slot 25, ret 8): returns 0.0.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The float constant 0.0 from <c>0x00931E60</c>.</returns>
	[Original(0x006271D4)]
	public static float ZeroSlot25(INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(0x00931E60));

	/// <summary>The 0x00626D70 release: frees the two texture lists and the holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626D70)]
	public static void Release(INativeMemory memory, ITuritenSignalHost host)
	{
		if (memory.ReadUInt32(HolderGlobal) != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal) + 4));
			host.FreeTextureList(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal)));
			uint holder = memory.ReadUInt32(HolderGlobal);
			if (holder != 0)
			{
				host.FreeMemory(holder);
				memory.WriteUInt32(HolderGlobal, 0);
			}
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x00626DC8 factory (cdecl): builds the object variant selected by the word at +0x38 of the spawn record (0 timed, 1 switched, 2 sequenced)
	/// on the parent task global, and returns zero for no record, another variant or an allocation failure.
	/// </summary>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00626DC8)]
	public static uint Create(uint record, INativeMemory memory, ITuritenSignalHost host)
	{
		if (record == 0)
			return 0;
		uint variant = memory.ReadUInt32(record + 0x38);
		if (variant > 2)
			return 0;
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		uint parent = memory.ReadUInt32(ParentGlobal);
		switch (variant)
		{
			case 0:
				TuritenSignalTimed.Construct(instance, parent, record, memory, host);
				break;
			case 1:
				TuritenSignalSwitched.Construct(instance, parent, record, memory, host);
				break;
			default:
				TuritenSignalSequenced.Construct(instance, parent, record, memory, host);
				break;
		}

		return instance;
	}

	/// <summary>
	/// The 0x00626FA0 constructor body (thiscall, ret 8): runs the map object constructor, stores <see cref="Vtable"/>, calls the construct slot with the
	/// spawn record, takes the model and motion of the archive, registers the colliders and the entity, clears the marked players and flags the collider.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00626FA0)]
	public static uint ConstructBase(uint instance, uint parent, uint record, INativeMemory memory, ITuritenSignalHost host)
	{
		host.ConstructMapObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		host.CallVirtual(instance, memory.ReadUInt32(ConstructSlotAddress), [record]);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(archive, memory.ReadUInt32(ModelIndexGlobal)));
		memory.WriteUInt32(instance + MotionOffset, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(MotionIndexGlobal)));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		ResetMarked(instance, memory);
		uint collider = memory.ReadUInt32(instance + ColliderOffset);
		memory.WriteUInt32(collider + 0x18, memory.ReadUInt32(collider + 0x18) | 0x1080);
		return instance;
	}

	/// <summary>The 0x00627070 reset: empties the marked player table and its count.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00627070)]
	public static void ResetMarked(uint instance, INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x10; offset += 4)
			memory.WriteUInt32(instance + MarkedOffset + offset, 0);
		memory.WriteUInt32(instance + MarkedCountOffset, 0);
	}

	/// <summary>
	/// The 0x00627090 parameter setup: copies the switch flag (+0x84), clamps the render mode (+0x8C) to at most 2, takes the mesh level (+0x358) and
	/// mark parameter (+0x340) from the position and runs the reset slot, then takes the mesh threshold from the angle.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627090)]
	public static void InitializeParameters(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		memory.WriteUInt32(instance + SwitchOffset, memory.ReadUInt32(instance + 0x84));
		uint mode = memory.ReadUInt32(instance + 0x8C);
		memory.WriteUInt32(instance + ModeOffset, mode < 3 ? mode : 2);
		float level = RoundToSingle((double)29.0f + Float(memory, instance + 0x68));
		float parameter = RoundToSingle((double)100.0f + Float(memory, instance + 0x70));
		WriteFloat(memory, instance + LevelOffset, level);
		WriteFloat(memory, instance + MarkParameterOffset, parameter);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + ResetSlot), []);
		WriteFloat(memory, instance + ThresholdOffset, RoundToSingle(1.0 - Float(memory, instance + 0x6C)));
	}

	/// <summary>The 0x006271E0 step (vtable slot 1): unless paused, runs the update slot and the state sound, then, when active and not held, spawns the effect once the motion passes the effect frame.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006271E0)]
	public static void Step(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		if (host.IsPaused() != 0)
			return;
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + UpdateSlot), []);
		PlayStateSound(instance, memory, host);
		if (IsActive(instance, memory, host) == 0)
			return;
		if ((short)memory.ReadUInt16(instance + StateOffset) == 3)
			return;
		if (host.HasMotionPassedFrame(instance, EffectFrame) == 0)
			return;
		host.SpawnEffect(instance + PositionOffset, EffectId);
	}

	/// <summary>
	/// The 0x00627234 state sound: while the state is 2 or 1, plays the sound of the current area (areas 0x13-0x14 and 0x15-0x16 have their own, every other area the default).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627234)]
	public static void PlayStateSound(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		int area = host.GetAreaId();
		int sound;
		switch ((short)memory.ReadUInt16(instance + StateOffset))
		{
			case 2:
				sound = area >= 0x13 && area <= 0x14 ? 0x49F : area >= 0x15 && area <= 0x16 ? 0x4B6 : 0x453;
				break;
			case 1:
				sound = area >= 0x13 && area <= 0x14 ? 0x4A0 : area >= 0x15 && area <= 0x16 ? 0x4B7 : 0x455;
				break;
			default:
				return;
		}

		host.PlaySoundAt(sound, instance, instance + PositionOffset);
	}

	/// <summary>
	/// The 0x006272B4 activity test: active (word +0x1E set to 1) when the camera is within the active range; otherwise active when the in-view slot
	/// accepts the object and its view-space depth is at most the depth limit.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when active, else 0.</returns>
	[Original(0x006272B4)]
	public static int IsActive(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		uint position = instance + PositionOffset;
		float distance = host.PlanarDistanceSquared(position, memory.ReadUInt32(CameraGlobal) + 0x178);
		if (!(distance >= ActiveRangeSquared))
		{
			memory.WriteUInt16(instance + 0x1E, 1);
			return 1;
		}

		uint accepted = host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + InViewSlot),
			[BitConverter.SingleToUInt32Bits(300.0f), BitConverter.SingleToUInt32Bits(50.0f)]);
		if (accepted == 0)
			return 0;
		Span<byte> view = stackalloc byte[12];
		host.TransformPosition(position, view);
		float depth = BitConverter.ToSingle(view[8..]);
		return depth > DepthLimit ? 0 : 1;
	}

	/// <summary>
	/// The 0x00627340 render (vtable slot 2): when active (or when the pause check returns 1), draws the posed model, then the mesh node tree either as
	/// three meshes lit by the level against the threshold or as the whole tree textured by the switch flag.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627340)]
	public static void Render(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		if (IsActive(instance, memory, host) == 0 && host.IsPaused() != 1)
			return;
		host.BeginRender();
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal) + 8));
		uint model = memory.ReadUInt32(instance + ModelOffset);
		if (model != 0)
		{
			uint motion = memory.ReadUInt32(instance + MotionOffset);
			if (motion != 0)
				host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + TimeOffset));
		}

		if (memory.ReadUInt32(NodeGlobal) != 0)
		{
			host.DisableRenderState();
			if (memory.ReadUInt32(instance + ModeOffset) == 0)
				DrawLevelMeshes(instance, memory, host);
			else
			{
				uint holder = memory.ReadUInt32(HolderGlobal);
				bool set = (byte)host.GetSwitchFlag((ushort)memory.ReadUInt16(instance + SwitchOffset)) == 1;
				host.BindTextures(memory.ReadUInt32(set ? holder : holder + 4));
				host.DrawMeshTree(memory.ReadUInt32(NodeGlobal));
			}

			host.RestoreRenderState();
		}

		host.PopMatrix();
		host.EndRender();
	}

	/// <summary>The 0x00627A34 motion advance: adds the step to the time, wrapping it to zero when it passes the limit.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00627A34)]
	public static void AdvanceTime(uint instance, INativeMemory memory)
	{
		double time = (double)Float(memory, instance + TimeOffset) + Float(memory, instance + StepOffset);
		if (time > Float(memory, instance + LimitOffset))
			memory.WriteUInt32(instance + TimeOffset, 0);
		else
			WriteFloat(memory, instance + TimeOffset, RoundToSingle(time));
	}

	/// <summary>Marks the players that came within the mark radius and are not marked yet (up to four), telling each one through its mark slot.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void MarkNearbyPlayers(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		for (uint slot = 0; slot < PlayerSlots; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			uint count = memory.ReadUInt32(instance + MarkedCountOffset);
			if (count != 0)
			{
				bool marked = false;
				uint index = 0;
				do
				{
					uint held = memory.ReadUInt32(instance + MarkedOffset + index * 4);
					index++;
					if (held == player)
					{
						marked = true;
						break;
					}
				}
				while (index != count);
				if (marked)
					continue;
			}

			if (memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(PlayerGroupGlobal))
				continue;
			if (host.IsEntityWithinRadius(instance, player, MarkRadius) == 0)
				continue;
			float strength = host.CallVirtualFloat(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + StrengthSlot),
				[memory.ReadUInt32(instance + MarkParameterOffset)]);
			host.CallVirtualFloat(player, memory.ReadUInt32(memory.ReadUInt32(player) + MarkSlot),
				[instance, 0, BitConverter.SingleToUInt32Bits(strength), 0, 0xFFFFFFFF, 0xFFFFFFFF]);
			memory.WriteUInt32(player + 0x30, memory.ReadUInt32(player + 0x30) | 0x400);
			int marks = unchecked((int)memory.ReadUInt32(instance + MarkedCountOffset));
			if (marks < 4)
			{
				memory.WriteUInt32(instance + MarkedCountOffset, unchecked((uint)(marks + 1)));
				memory.WriteUInt32(instance + MarkedOffset + unchecked((uint)marks) * 4, player);
			}
		}
	}

	/// <summary>Clears bit 3 of the collider flags.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	public static void ClearColliderBit(uint instance, INativeMemory memory)
	{
		uint collider = memory.ReadUInt32(instance + ColliderOffset);
		memory.WriteUInt32(collider + 0x18, memory.ReadUInt32(collider + 0x18) & 0xFFFFFFF7);
	}

	/// <summary>Sets bit 3 of the collider flags.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	public static void SetColliderBit(uint instance, INativeMemory memory)
	{
		uint collider = memory.ReadUInt32(instance + ColliderOffset);
		memory.WriteUInt32(collider + 0x18, memory.ReadUInt32(collider + 0x18) | 8);
	}

	/// <summary>Starts the motion at <paramref name="index"/> of the archive: stores the motion, zeroes the time, sets the step and the limit (frame count minus one).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="time">The start time.</param>
	/// <param name="memory">The native memory.</param>
	public static void StartMotion(uint instance, uint motion, float time, INativeMemory memory)
	{
		memory.WriteUInt32(instance + MotionOffset, motion);
		WriteFloat(memory, instance + TimeOffset, time);
		memory.WriteUInt32(instance + StepOffset, 0x3F800000);
		WriteFloat(memory, instance + LimitOffset, RoundToSingle((double)memory.ReadUInt32(motion + 4) - 1.0));
	}

	/// <summary>
	/// Moves a running object to state 2 (from the 0x006276BB tail of the update): the motion of the global entry starting at time 22.0 with the
	/// limit being the frame count minus one.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void EnterFinishing(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		memory.WriteUInt16(instance + StateOffset, 2);
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(MotionIndexGlobal));
		StartMotion(instance, motion, 22.0f, memory);
	}

	/// <summary>The reset the switched and sequenced signals share.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void ResetHeld(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		uint holder = memory.ReadUInt32(HolderGlobal);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(holder + 4));
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1);
		memory.WriteUInt32(instance + ThresholdOffset, 0);
		memory.WriteUInt32(instance + MotionOffset, motion);
		if ((short)memory.ReadUInt16(instance + StateOffset) != 3)
			memory.WriteUInt16(instance + StateOffset, 3);
		ClearColliderBit(instance, memory);
		StartMotion(instance, motion, 0.0f, memory);
		ResetMarked(instance, memory);
	}

	/// <summary>The 0x00627E88 initializer of the three float globals at <c>0x00A8ED64</c> (1.0, 8.0, 1.5).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00627E88)]
	public static void InitializeGlobals(INativeMemory memory)
	{
		memory.WriteUInt32(0x00A8ED64, 0x3F800000);
		memory.WriteUInt32(0x00A8ED68, 0x41000000);
		memory.WriteUInt32(0x00A8ED6C, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00627EA8 loader: loads the model archive (a different file in areas 0x13 and 0x14), prepares it and allocates the texture holder; outside those
	/// areas it also loads the two texture archives and takes the mesh node tree.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627EA8)]
	public static void Load(INativeMemory memory, ITuritenSignalHost host)
	{
		memory.WriteUInt32(ArchiveGlobal, 0);
		memory.WriteUInt32(HolderGlobal, 0);
		int area = host.GetAreaId();
		bool alternate = area >= 0x13 && area <= 0x14;
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 5, alternate ? AlternateRecord : Record);
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
			host.FinalizeArchive(archive);
		memory.WriteUInt32(HolderGlobal, host.New(HolderSize));
		if (alternate)
		{
			memory.WriteUInt32(memory.ReadUInt32(HolderGlobal) + 4, 0);
			memory.WriteUInt32(memory.ReadUInt32(HolderGlobal), 0);
			uint lit = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0);
			memory.WriteUInt32(memory.ReadUInt32(HolderGlobal) + 8, lit);
			memory.WriteUInt32(0x00A8ED7C, 0);
			memory.WriteUInt32(NodeGlobal, 0);
			memory.WriteUInt32(ModelIndexGlobal, 0);
			memory.WriteUInt32(MotionIndexGlobal, 0);
			return;
		}

		uint first = host.LoadTextureArchive(TextureName);
		memory.WriteUInt32(memory.ReadUInt32(HolderGlobal), first);
		uint second = host.LoadTextureArchive(LitTextureName);
		memory.WriteUInt32(memory.ReadUInt32(HolderGlobal) + 4, second);
		uint third = host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 1);
		memory.WriteUInt32(memory.ReadUInt32(HolderGlobal) + 8, third);
		uint node = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 2);
		memory.WriteUInt32(ModelIndexGlobal, 1);
		memory.WriteUInt32(NodeGlobal, node);
		memory.WriteUInt32(MotionIndexGlobal, 0);
	}

	/// <summary>Reads the float at <paramref name="address"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address.</param>
	/// <returns>The float.</returns>
	public static float Float(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>Writes the float <paramref name="value"/> at <paramref name="address"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address.</param>
	/// <param name="value">The value.</param>
	public static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>Rounds an x87 double result to the single the original stores.</summary>
	/// <param name="value">The value.</param>
	/// <returns>The single.</returns>
	public static float RoundToSingle(double value) => (float)value;

	/// <summary>The frame count of a motion record minus one (unsigned count, one double add and one rounding).</summary>
	/// <param name="frames">The frame count word.</param>
	/// <returns>The limit.</returns>
	public static float FrameLimit(uint frames) => (float)((double)frames + -1.0);

	private static void DrawLevelMeshes(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		double level = Float(memory, instance + LevelOffset);
		double threshold = Float(memory, instance + ThresholdOffset);
		bool first = level >= threshold;
		bool second = 2.0 * level >= threshold;
		bool third = 3.0 * level >= threshold;
		uint holder = memory.ReadUInt32(HolderGlobal);
		host.BindTextures(memory.ReadUInt32(holder + 4));
		if (first)
			host.DrawMesh(Mesh(memory, 1));
		if (second)
			host.DrawMesh(Mesh(memory, 2));
		if (third)
			host.DrawMesh(Mesh(memory, 3));
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal)));
		if (!first)
			host.DrawMesh(Mesh(memory, 1));
		if (!second)
			host.DrawMesh(Mesh(memory, 2));
		if (!third)
			host.DrawMesh(Mesh(memory, 3));
	}

	private static uint Mesh(INativeMemory memory, int depth)
	{
		uint node = memory.ReadUInt32(NodeGlobal);
		for (int level = 0; level < depth; level++)
			node = memory.ReadUInt32(node + 0x2C);
		return memory.ReadUInt32(node + 4);
	}
}

/// <summary>
/// The timed turiten signal (vtable <c>0x00B28EE0</c>): idles for a countdown, then runs motion 0 once and marks the players that come close.
/// </summary>
public static class TuritenSignalTimed
{
	/// <summary>The vtable of the class.</summary>
	public const uint Vtable = 0x00B28EE0;

	/// <summary>The type name pointer the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5C0C;

	/// <summary>The 0x00626BA0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626BA0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITuritenSignalHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00626BC4 destructor: stores <see cref="Vtable"/>, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626BC4)]
	public static void Destroy(uint instance, INativeMemory memory, ITuritenSignalHost host) =>
		TuritenSignal.DestroyDerived(instance, Vtable, memory, host);

	/// <summary>The 0x00627160 constructor (thiscall, ret 8): the base construction, then <see cref="Vtable"/>, the type name and the parameter setup.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00627160)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, ITuritenSignalHost host)
	{
		TuritenSignal.ConstructBase(instance, parent, record, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		TuritenSignal.InitializeParameters(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00627758 reset slot: takes the motion and first texture list, scales the mesh level into the threshold, returns to state 0 and
	/// restarts the motion with the limit at the frame count minus one.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627758)]
	public static void Reset(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(TuritenSignal.ArchiveGlobal), memory.ReadUInt32(TuritenSignal.MotionIndexGlobal));
		double scaled = 4.0 * TuritenSignal.Float(memory, instance + TuritenSignal.LevelOffset);
		memory.WriteUInt32(instance + TuritenSignal.MotionOffset, motion);
		uint holder = memory.ReadUInt32(TuritenSignal.HolderGlobal);
		uint textures = memory.ReadUInt32(holder);
		TuritenSignal.WriteFloat(memory, instance + TuritenSignal.ThresholdOffset, TuritenSignal.RoundToSingle(scaled));
		memory.WriteUInt32(instance + 0x24, textures);
		if ((short)memory.ReadUInt16(instance + TuritenSignal.StateOffset) != 0)
			memory.WriteUInt16(instance + TuritenSignal.StateOffset, 0);
		TuritenSignal.SetColliderBit(instance, memory);
		TuritenSignal.StartMotion(instance, memory.ReadUInt32(instance + TuritenSignal.MotionOffset), 0.0f, memory);
	}

	/// <summary>
	/// The 0x00627530 update slot: in state 0 counts the threshold down and then starts running (clearing the marked players); in state 1 advances the motion, marks nearby players
	/// and clears the collider bit at frame 4 or finishes at frame 23; in state 2 advances the motion, sets the collider bit at frame 50 and resets at the limit.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627530)]
	public static void Update(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		switch ((short)memory.ReadUInt16(instance + TuritenSignal.StateOffset))
		{
			case 0:
				float threshold = TuritenSignal.Float(memory, instance + TuritenSignal.ThresholdOffset);
				if (threshold > 0.0f)
				{
					TuritenSignal.WriteFloat(memory, instance + TuritenSignal.ThresholdOffset, TuritenSignal.RoundToSingle((double)threshold + -1.0));
					return;
				}

				memory.WriteUInt16(instance + TuritenSignal.StateOffset, 1);
				TuritenSignal.ResetMarked(instance, memory);
				return;
			case 1:
				TuritenSignal.AdvanceTime(instance, memory);
				TuritenSignal.MarkNearbyPlayers(instance, memory, host);
				double time = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
				if (TuritenSignalCompare.EqualOrUnordered(time, 4.0))
					TuritenSignal.ClearColliderBit(instance, memory);
				else if (TuritenSignalCompare.EqualOrUnordered(time, 23.0) && (short)memory.ReadUInt16(instance + TuritenSignal.StateOffset) != 2)
					TuritenSignal.EnterFinishing(instance, memory, host);
				return;
			case 2:
				TuritenSignal.AdvanceTime(instance, memory);
				double running = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
				if (TuritenSignalCompare.EqualOrUnordered(running, 50.0))
					TuritenSignal.SetColliderBit(instance, memory);
				else if (TuritenSignalCompare.EqualOrUnordered(running, TuritenSignal.Float(memory, instance + TuritenSignal.LimitOffset)))
					host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + TuritenSignal.ResetSlot), []);
				return;
		}
	}
}

/// <summary>
/// The switched turiten signal (vtable <c>0x00B29040</c>): runs motion 1 while its switch flag is off and holds in state 3 until it is set.
/// </summary>
public static class TuritenSignalSwitched
{
	/// <summary>The vtable of the class.</summary>
	public const uint Vtable = 0x00B29040;

	/// <summary>The type name pointer the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5C10;

	/// <summary>The 0x00626C7C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626C7C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITuritenSignalHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00626CA0 destructor: stores <see cref="Vtable"/>, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626CA0)]
	public static void Destroy(uint instance, INativeMemory memory, ITuritenSignalHost host) =>
		TuritenSignal.DestroyDerived(instance, Vtable, memory, host);

	/// <summary>The 0x006270F8 constructor (thiscall, ret 8): the base construction, then <see cref="Vtable"/>, the type name and the parameter setup.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006270F8)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, ITuritenSignalHost host)
	{
		TuritenSignal.ConstructBase(instance, parent, record, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		TuritenSignal.InitializeParameters(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x00627A60 reset slot: takes motion 1 and the second texture list, enters state 3 and restarts the motion with the limit at the frame count minus one.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627A60)]
	public static void Reset(uint instance, INativeMemory memory, ITuritenSignalHost host) => TuritenSignal.ResetHeld(instance, memory, host);

	/// <summary>
	/// The 0x006277FC update slot: in state 1 advances the motion, marks nearby players, clears the collider bit at frame 4 and at frame 23 runs the reset slot and clears the switch flag; in state 2
	/// advances the motion, sets the collider bit at frame 50 and returns to state 1 at the limit; in state 3 starts the finishing motion once the switch flag is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006277FC)]
	public static void Update(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		switch ((short)memory.ReadUInt16(instance + TuritenSignal.StateOffset))
		{
			case 3:
				bool set = (byte)host.GetSwitchFlag(memory.ReadUInt16(instance + TuritenSignal.SwitchOffset)) == 1;
				if (set && !(TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset) > TuritenSignal.Float(memory, instance + TuritenSignal.LimitOffset))
					&& (short)memory.ReadUInt16(instance + TuritenSignal.StateOffset) != 2)
					TuritenSignal.EnterFinishing(instance, memory, host);
				TuritenSignal.AdvanceTime(instance, memory);
				return;
			case 1:
				TuritenSignal.AdvanceTime(instance, memory);
				TuritenSignal.MarkNearbyPlayers(instance, memory, host);
				double time = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
				if (TuritenSignalCompare.EqualOrUnordered(time, 4.0))
					TuritenSignal.ClearColliderBit(instance, memory);
				else if (TuritenSignalCompare.EqualOrUnordered(time, 23.0))
				{
					host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + TuritenSignal.ResetSlot), []);
					host.ClearSwitchFlag(memory.ReadUInt16(instance + TuritenSignal.SwitchOffset));
				}

				return;
			case 2:
				TuritenSignal.AdvanceTime(instance, memory);
				double running = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
				if (TuritenSignalCompare.EqualOrUnordered(running, 50.0))
					TuritenSignal.SetColliderBit(instance, memory);
				else if (TuritenSignalCompare.EqualOrUnordered(running, TuritenSignal.Float(memory, instance + TuritenSignal.LimitOffset)) && (short)memory.ReadUInt16(instance + TuritenSignal.StateOffset) != 1)
					memory.WriteUInt16(instance + TuritenSignal.StateOffset, 1);
				return;
		}
	}
}

/// <summary>
/// The sequenced turiten signal (vtable <c>0x00B291A0</c>): like the switched signal, but its running motion restarts at one of five frames chosen by how far the motion has played.
/// </summary>
public static class TuritenSignalSequenced
{
	/// <summary>The vtable of the class.</summary>
	public const uint Vtable = 0x00B291A0;

	/// <summary>The type name pointer the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5C14;

	/// <summary>The 0x00626CF0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626CF0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITuritenSignalHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00626D14 destructor: stores <see cref="Vtable"/>, then runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00626D14)]
	public static void Destroy(uint instance, INativeMemory memory, ITuritenSignalHost host) =>
		TuritenSignal.DestroyDerived(instance, Vtable, memory, host);

	/// <summary>The 0x00626F2C constructor (thiscall, ret 8): the base construction, then <see cref="Vtable"/>, the type name, the parameter setup and the mark parameter from the height.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00626F2C)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, ITuritenSignalHost host)
	{
		TuritenSignal.ConstructBase(instance, parent, record, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		TuritenSignal.InitializeParameters(instance, memory, host);
		TuritenSignal.WriteFloat(memory, instance + TuritenSignal.MarkParameterOffset, TuritenSignal.RoundToSingle(100.0 + TuritenSignal.Float(memory, instance + 0x70)));
		return instance;
	}

	/// <summary>The 0x00627DE8 reset slot: takes motion 1 and the second texture list, enters state 3 and restarts the motion with the limit at the frame count minus one.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627DE8)]
	public static void Reset(uint instance, INativeMemory memory, ITuritenSignalHost host) => TuritenSignal.ResetHeld(instance, memory, host);

	/// <summary>
	/// The 0x00627B00 update slot: in state 1 advances the motion, marks nearby players, clears the collider bit above frame 4 and at frame 23 runs the reset slot; in state 2, while the switch
	/// flag is off, restarts the motion at one of the five frame steps and returns to state 1, and while it is on holds the collider bit at frame 50; in state 3 starts the finishing motion once the switch flag is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00627B00)]
	public static void Update(uint instance, INativeMemory memory, ITuritenSignalHost host)
	{
		switch ((short)memory.ReadUInt16(instance + TuritenSignal.StateOffset))
		{
			case 3:
				if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + TuritenSignal.SwitchOffset)) == 1
					&& !(TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset) > TuritenSignal.Float(memory, instance + TuritenSignal.LimitOffset))
					&& (short)memory.ReadUInt16(instance + TuritenSignal.StateOffset) != 2)
					TuritenSignal.EnterFinishing(instance, memory, host);
				TuritenSignal.AdvanceTime(instance, memory);
				return;
			case 1:
				TuritenSignal.AdvanceTime(instance, memory);
				TuritenSignal.MarkNearbyPlayers(instance, memory, host);
				double time = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
				if (time > 4.0f)
					TuritenSignal.ClearColliderBit(instance, memory);
				if (TuritenSignalCompare.EqualOrUnordered(TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset), 23.0))
					host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + TuritenSignal.ResetSlot), []);
				return;
			case 2:
				if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + TuritenSignal.SwitchOffset)) == 1)
				{
					double held = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
					if (!TuritenSignalCompare.EqualOrUnordered(held, 0.0f))
					{
						TuritenSignal.AdvanceTime(instance, memory);
						held = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
					}

					if (!(held < 50.0f) && !(held > 50.0f))
						TuritenSignal.SetColliderBit(instance, memory);
					return;
				}

				RestartFromStep(instance, memory);
				if ((short)memory.ReadUInt16(instance + TuritenSignal.StateOffset) != 1)
					memory.WriteUInt16(instance + TuritenSignal.StateOffset, 1);
				return;
		}
	}

	private static void RestartFromStep(uint instance, INativeMemory memory)
	{
		double time = TuritenSignal.Float(memory, instance + TuritenSignal.TimeOffset);
		float restart;
		if (TuritenSignalCompare.BelowOrUnordered(time, 85.0) || time > TuritenSignal.Float(memory, instance + TuritenSignal.LimitOffset))
		{
			if (!TuritenSignalCompare.BelowOrUnordered(time, 77.0))
				restart = 1.0f;
			else if (!TuritenSignalCompare.BelowOrUnordered(time, 73.0))
				restart = 2.0f;
			else if (!TuritenSignalCompare.BelowOrUnordered(time, 65.0))
				restart = 3.0f;
			else if (!TuritenSignalCompare.BelowOrUnordered(time, 53.0))
				restart = 4.0f;
			else
				restart = 5.0f;
		}
		else
			restart = 0.0f;
		TuritenSignal.WriteFloat(memory, instance + TuritenSignal.TimeOffset, restart);
	}
}

/// <summary>The x87 comparison outcomes (the flags <c>fcom</c> and <c>sahf</c> leave) the signal updates branch on; an unordered operand sets zero and carry like an equal and a below result.</summary>
public static class TuritenSignalCompare
{
	/// <summary>The outcome of <c>je</c> after a compare: equal or unordered.</summary>
	/// <param name="a">The left operand.</param>
	/// <param name="b">The right operand.</param>
	/// <returns>Whether the zero flag is set.</returns>
	public static bool EqualOrUnordered(double a, double b) => !(a < b) && !(a > b);

	/// <summary>The outcome of <c>jb</c> after a compare: below or unordered.</summary>
	/// <param name="a">The left operand.</param>
	/// <param name="b">The right operand.</param>
	/// <returns>Whether the carry flag is set.</returns>
	public static bool BelowOrUnordered(double a, double b) => !(a >= b);
}
