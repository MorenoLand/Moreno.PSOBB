using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the sliding field doors (<see cref="FieldDoor"/> and its three model variants).</summary>
public interface IFieldDoorHost : INativeObjectHost
{
	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	void DestroyMotionObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	void ConstructMotionObject(uint instance, uint argument);

	/// <summary>0x00613244: whether the object is in view with at least <paramref name="margin"/> radius (thiscall, one float argument).</summary>
	int IsInView(uint instance, float margin);

	/// <summary>0x006134C8: whether a player or NPC is within the squared range (thiscall, one float argument).</summary>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x007B52C4: ors <paramref name="bits"/> into the flags of collider <paramref name="collider"/> (thiscall, two arguments).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x008056B0: queues a debug marker at the position record with a color and an id (cdecl, five arguments; the last two are zero).</summary>
	void AddDebugMarker(uint position, uint color, uint id);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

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

	/// <summary>0x008321D8: draws a model (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, frame on the stack).</summary>
	void DrawPosedModel(uint root, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x00857E98: frees heap memory (cdecl).</summary>
	void FreeMemory(uint pointer);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads the texture archive named <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);
}

/// <summary>
/// The sliding field door base (vtable <c>0x00B26B40</c>, constructed by 0x00619DF0 on the animated map object 0x006132E4).
/// State +0xAC runs 0 closed, 1 opening, 2 open, 3 closing; +0xB0 is the slide position, +0xB4 its limit, +0xB8 its speed.
/// </summary>
public static class FieldDoor
{
	/// <summary>The vtable the base constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B26B40;

	/// <summary>The offset of the door position record.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the word turned into the matrix and the debug marker id.</summary>
	public const int AngleOffset = 0x60;

	/// <summary>The offset of the state (0 closed, 1 opening, 2 open, 3 closing).</summary>
	public const int StateOffset = 0xAC;

	/// <summary>The offset of the float slide position.</summary>
	public const int SlideOffset = 0xB0;

	/// <summary>The offset of the float slide limit.</summary>
	public const int SlideLimitOffset = 0xB4;

	/// <summary>The offset of the float slide speed.</summary>
	public const int SlideSpeedOffset = 0xB8;

	/// <summary>The offset of the switch flag id (the base constructor stores -1).</summary>
	public const int SwitchFlagOffset = 0xC8;

	/// <summary>The offset of the switch mode (1 always latched, 2 and 3 follow the switch flag).</summary>
	public const int ModeOffset = 0xCC;

	/// <summary>The offset of the door flags; bit 0 is the latch that lets the door open.</summary>
	public const int FlagsOffset = 0xD0;

	/// <summary>The table of per-area sound ids (five dwords per area): closed-to-opening, opening, open-to-closing, closing and latch.</summary>
	public const uint SoundTable = 0x009C4BE0;

	/// <summary>The legacy lobby-menu flag at <c>0x009F9860</c> that lets areas 0x10 and 0x11 step the door.</summary>
	public const uint LobbyMenuFlag = 0x009F9860;

	/// <summary>The global at <c>0x00A8EBA4</c> that, when nonzero, forces every door shut and unlatched.</summary>
	public const uint ForceShutFlag = 0x00A8EBA4;

	/// <summary>The squared distance at which a player opens a door (70 units).</summary>
	public const float OpenRangeSquared = 4900.0f;

	/// <summary>The squared distance past which a player no longer holds a door open (100 units).</summary>
	public const float HoldRangeSquared = 10000.0f;

	/// <summary>The debug marker color of a latched door.</summary>
	public const uint LatchedColor = 0xFF00FF00;

	/// <summary>The debug marker color of an unlatched door.</summary>
	public const uint UnlatchedColor = 0xFFFF0000;

	/// <summary>The sound the fixed-sound door variants play on opening and closing.</summary>
	public const int FixedSound = 0x479;

	/// <summary>The 0x00619AEC deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619AEC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00619B10 destructor: stores <see cref="Vtable"/> and runs the animated map object destructor (0x006131F4). The derived doors end theirs with it.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619B10)]
	public static void Destroy(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionObject(instance);
	}

	/// <summary>
	/// The 0x00619B60 latch update (vtable slot 12): mode 1 latches the door, modes 2 and 3 latch it while the switch flag
	/// (0x00816EEC, low byte) is 1 (mode 2 unlatches it otherwise, mode 3 leaves it), and any other mode unlatches it.
	/// Latching first plays the latch sound (<see cref="PlayUnlatchedSound"/>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619B60)]
	public static void UpdateLatch(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		uint mode = memory.ReadUInt32(instance + ModeOffset);
		switch (mode)
		{
			case 1:
				Latch(instance, memory, host);
				return;
			case 2:
				if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchFlagOffset)) == 1)
					Latch(instance, memory, host);
				else
					memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFE);
				return;
			case 3:
				if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchFlagOffset)) == 1)
					Latch(instance, memory, host);
				return;
			default:
				memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFE);
				return;
		}
	}

	/// <summary>
	/// The 0x00619C10 latch sound: unless bit 0 of the flags is set, plays the current area's latch sound
	/// (<see cref="SoundTable"/> entry +0x10, when it is not negative) at the door position.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619C10)]
	public static void PlayUnlatchedSound(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0)
			return;
		PlayAreaSound(instance, 0x10, memory, host);
	}

	/// <summary>
	/// The 0x00619C48 closed state (vtable slot 13): outside the lobby-menu areas, a latched door with a player within
	/// <see cref="OpenRangeSquared"/> starts opening (state 1), sets collider 0's flag 8 and plays the opening sound.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619C48)]
	public static void StepClosed(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		if (IsLobbyMenuArea(memory, host))
			return;
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
			return;
		if (host.IsPlayerNear(instance, OpenRangeSquared) != 1)
			return;
		memory.WriteUInt32(instance + StateOffset, 1);
		host.SetColliderFlags(instance, 0, 8);
		PlayAreaSound(instance, 0x00, memory, host);
	}

	/// <summary>
	/// The 0x00619CC0 opening state (vtable slot 14): adds the speed to the slide position; past the limit the slide
	/// snaps to the limit and the door is open (state 2). Plays the opening-state sound.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619CC0)]
	public static void StepOpening(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		double next = (double)ReadSingle(memory, instance + SlideOffset) + ReadSingle(memory, instance + SlideSpeedOffset);
		if (next > ReadSingle(memory, instance + SlideLimitOffset))
		{
			memory.WriteUInt32(instance + StateOffset, 2);
			memory.WriteUInt32(instance + SlideOffset, memory.ReadUInt32(instance + SlideLimitOffset));
		}
		else
		{
			WriteSingle(memory, instance + SlideOffset, (float)next);
		}
		PlayAreaSound(instance, 0x04, memory, host);
	}

	/// <summary>
	/// The 0x00619D20 open state (vtable slot 15): outside the lobby-menu areas, an unlatched door, or one with no player
	/// within <see cref="HoldRangeSquared"/>, starts closing (state 3), clears collider 0's flag 8 and plays the closing sound.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619D20)]
	public static void StepOpen(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		if (IsLobbyMenuArea(memory, host))
			return;
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, HoldRangeSquared) != 0)
			return;
		memory.WriteUInt32(instance + StateOffset, 3);
		host.ClearColliderFlags(instance, 0, 8);
		PlayAreaSound(instance, 0x08, memory, host);
	}

	/// <summary>
	/// The 0x00619D94 closing state (vtable slot 16): subtracts the speed from the slide position; below 0 the slide
	/// is 0 and the door is closed (state 0). Plays the closing-state sound.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619D94)]
	public static void StepClosing(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		double next = (double)ReadSingle(memory, instance + SlideOffset) - ReadSingle(memory, instance + SlideSpeedOffset);
		if (next >= 0.0f)
		{
			WriteSingle(memory, instance + SlideOffset, (float)next);
		}
		else
		{
			memory.WriteUInt32(instance + StateOffset, 0);
			memory.WriteUInt32(instance + SlideOffset, 0);
		}
		PlayAreaSound(instance, 0x0C, memory, host);
	}

	/// <summary>
	/// The 0x00619DF0 base constructor (thiscall, one argument): runs the animated map object constructor (0x006132E4)
	/// with <paramref name="argument"/>, stores <see cref="Vtable"/>, clears the mode, flags and state, sets the switch
	/// flag to -1 and the speed to 1. The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed to the animated map object constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00619DF0)]
	public static uint Construct(uint instance, uint argument, INativeMemory memory, IFieldDoorHost host)
	{
		host.ConstructMotionObject(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + ModeOffset, 0);
		memory.WriteUInt32(instance + FlagsOffset, 0);
		memory.WriteUInt32(instance + SwitchFlagOffset, 0xFFFFFFFF);
		memory.WriteUInt32(instance + StateOffset, 0);
		memory.WriteUInt32(instance + SlideSpeedOffset, 0x3F800000);
		return instance;
	}

	/// <summary>
	/// The 0x00619E34 update (vtable slot 1): unless the pause check (0x004F7C84) returns 1, forces the door shut
	/// (state 0, unlatched, collider 0's flag 8 cleared) when <see cref="ForceShutFlag"/> is set and otherwise runs the
	/// latch update (slot 12); then runs the state handler (slots 13 to 16) and queues a debug marker at the position,
	/// green when latched and red when not.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619E34)]
	public static void Update(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		if (host.IsPaused() == 1)
			return;
		if (memory.ReadUInt32(ForceShutFlag) != 0)
		{
			memory.WriteUInt32(instance + StateOffset, 0);
			memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFE);
			host.ClearColliderFlags(instance, 0, 8);
		}
		else
		{
			CallSlot(instance, 0x30, memory, host);
		}
		switch (memory.ReadUInt32(instance + StateOffset))
		{
			case 0:
				CallSlot(instance, 0x34, memory, host);
				break;
			case 1:
				CallSlot(instance, 0x38, memory, host);
				break;
			case 2:
				CallSlot(instance, 0x3C, memory, host);
				break;
			case 3:
				CallSlot(instance, 0x40, memory, host);
				break;
		}
		uint color = (memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 ? LatchedColor : UnlatchedColor;
		host.AddDebugMarker(instance + PositionOffset, color, memory.ReadUInt16(instance + AngleOffset));
	}

	/// <summary>
	/// The 0x0061A394 open state of the fixed-sound doors (vtable slot 15): an unlatched door, or one with no player
	/// within <see cref="HoldRangeSquared"/>, starts closing (state 3), clears collider 0's flag 8 and plays <see cref="FixedSound"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A394)]
	public static void StepOpenFixedSound(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, HoldRangeSquared) != 0)
			return;
		memory.WriteUInt32(instance + StateOffset, 3);
		host.ClearColliderFlags(instance, 0, 8);
		host.PlaySound(FixedSound, instance + PositionOffset, 0, 0);
	}

	/// <summary>
	/// The 0x0061A7F4 closed state of the fixed-sound doors (vtable slot 13): a latched door with a player within
	/// <see cref="OpenRangeSquared"/> starts opening (state 1), sets collider 0's flag 8 and plays <see cref="FixedSound"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A7F4)]
	public static void StepClosedFixedSound(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
			return;
		if (host.IsPlayerNear(instance, OpenRangeSquared) == 0)
			return;
		memory.WriteUInt32(instance + StateOffset, 1);
		host.SetColliderFlags(instance, 0, 8);
		host.PlaySound(FixedSound, instance + PositionOffset, 0, 0);
	}

	/// <summary>Reads the float at <paramref name="address"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address.</param>
	/// <returns>The float.</returns>
	internal static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>Writes the float at <paramref name="address"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="address">The address.</param>
	/// <param name="value">The value.</param>
	internal static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static void Latch(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		PlayUnlatchedSound(instance, memory, host);
		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 1);
	}

	private static bool IsLobbyMenuArea(INativeMemory memory, IFieldDoorHost host)
	{
		int area = host.GetAreaId();
		return area >= 0x10 && area <= 0x11 && memory.ReadUInt32(LobbyMenuFlag) == 0;
	}

	private static void PlayAreaSound(uint instance, uint entry, INativeMemory memory, IFieldDoorHost host)
	{
		uint area = unchecked((uint)host.GetAreaId());
		int sound = unchecked((int)memory.ReadUInt32(SoundTable + area * 20 + entry));
		if (sound >= 0)
			host.PlaySound(sound, instance + PositionOffset, 0, 0);
	}

	private static void CallSlot(uint instance, uint slot, INativeMemory memory, IFieldDoorHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + slot), []);
}

/// <summary>The per-variant data of a door model: its vtable and the globals its constructor, renderer and loader use.</summary>
internal readonly record struct DoorModel(uint Vtable, uint TypeName, uint ColliderTable, uint Textures, uint Model, uint BmlRecord, uint ArchiveName)
{
	/// <summary>The offset of the texture list pair pointer (the second list, the door texture archive).</summary>
	public const int TextureListOffset = 0x24;

	/// <summary>The offset of the root model node.</summary>
	public const int ModelRootOffset = 0x34;

	/// <summary>The offset of the motion.</summary>
	public const int MotionOffset = 0xBC;

	/// <summary>The offset of the float draw range passed to the view slot.</summary>
	public const int DrawRangeOffset = 0xC0;

	/// <summary>The offset of the float draw height passed to the view slot.</summary>
	public const int DrawHeightOffset = 0xC4;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The view margin the renderer checks (30).</summary>
	public const float ViewMargin = 30.0f;

	/// <summary>The divisor that turns the motion frame count into the slide speed.</summary>
	public const double FramesPerStep = 30.0;

	/// <summary>The offset of the vtable slot that applies the spawn record.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The offset of the vtable slot the constructor runs last.</summary>
	public const uint FinishSlot = 0x44;

	/// <summary>The offset of the vtable slot that checks the draw range.</summary>
	public const uint RangeSlot = 0x24;

	public void Destroy(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		FieldDoor.Destroy(instance, memory, host);
	}

	public uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IFieldDoorHost host)
	{
		FieldDoor.Construct(instance, argument, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [record]);
		uint model = memory.ReadUInt32(Model);
		uint textures = memory.ReadUInt32(Textures);
		uint root = memory.ReadUInt32(memory.ReadUInt32(model + 0x42C) + 8);
		memory.WriteUInt32(instance + ModelRootOffset, root);
		memory.WriteUInt32(instance + TextureListOffset, memory.ReadUInt32(textures + 4));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(model + 0x430) + 4);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count);
		frames += (count >> 31) != 0 ? 4294967296.0f : 0.0f;
		frames += -1.0f;
		FieldDoor.WriteSingle(memory, instance + FieldDoor.SlideLimitOffset, (float)frames);
		FieldDoor.WriteSingle(memory, instance + FieldDoor.SlideSpeedOffset, (float)(frames / FramesPerStep));
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + FinishSlot), []);
		return instance;
	}

	public void Render(uint instance, INativeMemory memory, IFieldDoorHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + RangeSlot), [range, height]) == 0)
			return;
		if (host.IsInView(instance, ViewMargin) == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(instance + FieldDoor.PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + FieldDoor.AngleOffset));
		uint list = (memory.ReadUInt32(instance + FieldDoor.FlagsOffset) & 1) != 0 ? 1u : 0u;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(Textures) + list * 4));
		if (memory.ReadUInt32(instance + FieldDoor.StateOffset) == 0)
		{
			uint node = memory.ReadUInt32(instance + ModelRootOffset);
			host.TranslateMatrix(node + 8);
			host.DrawModel(memory.ReadUInt32(node + 4));
			node = memory.ReadUInt32(node + 0x2C);
			host.PushMatrix();
			host.TranslateMatrix(node + 8);
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
			host.DisableRenderState();
			node = memory.ReadUInt32(node + 0x30);
			host.PushMatrix();
			host.TranslateMatrix(node + 8);
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
			node = memory.ReadUInt32(node + 0x30);
			host.PushMatrix();
			host.TranslateMatrix(node + 8);
			host.DrawModel(memory.ReadUInt32(node + 4));
			host.PopMatrix();
			host.RestoreRenderState();
		}
		else
		{
			host.DrawPosedModel(memory.ReadUInt32(instance + ModelRootOffset), memory.ReadUInt32(instance + MotionOffset),
				memory.ReadUInt32(instance + FieldDoor.SlideOffset));
		}
		host.PopMatrix();
	}

	public void Release(INativeMemory memory, IFieldDoorHost host)
	{
		uint textures = memory.ReadUInt32(Textures);
		if (textures != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(textures + 4));
			textures = memory.ReadUInt32(Textures);
			if (textures != 0)
			{
				host.FreeMemory(textures);
				memory.WriteUInt32(Textures, 0);
			}
		}
		uint model = memory.ReadUInt32(Model);
		if (model != 0)
		{
			host.DeleteArchive(model, 1);
			memory.WriteUInt32(Model, 0);
		}
	}

	public void Load(INativeMemory memory, IFieldDoorHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, BmlRecord);
		memory.WriteUInt32(Model, archive);
		uint holder = host.New(8);
		uint root = memory.ReadUInt32(memory.ReadUInt32(Model) + 0x42C);
		uint first = memory.ReadUInt32(root + 0xC);
		memory.WriteUInt32(Textures, holder);
		memory.WriteUInt32(holder, first);
		uint list = host.LoadTextureArchive(ArchiveName);
		memory.WriteUInt32(memory.ReadUInt32(Textures) + 4, list);
	}
}

/// <summary>The first door model (vtable <c>0x00B26C40</c>, texture archive fe_obj_o_door01g.gvm).</summary>
public static class Door01Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B26C40;

	/// <summary>The global holding the model archive object.</summary>
	public const uint ModelGlobal = 0x00A8EBAC;

	/// <summary>The global holding the pair of texture lists.</summary>
	public const uint TexturesGlobal = 0x00A8EBA8;

	private static readonly DoorModel Model = new(Vtable, 0x009C4FC0, 0x009C4FC4, TexturesGlobal, ModelGlobal, 0x009C4FB0, 0x009308E4);

	/// <summary>The 0x00619EF4 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619EF4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00619F18 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table (0x007B4E84), releases its colliders (0x007B9C8C) and runs <see cref="FieldDoor.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619F18)]
	public static void Destroy(uint instance, INativeMemory memory, IFieldDoorHost host) => Model.Destroy(instance, memory, host);

	/// <summary>
	/// The 0x00619F80 render (vtable slot 2): when the draw range slot (+0x24) and the view check (0x00613244, margin 30)
	/// pass, draws the door at its position and angle with its latched or unlatched texture list; closed it draws the
	/// root model with two panels (the second between render-state toggles), otherwise the posed model at the slide position.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00619F80)]
	public static void Render(uint instance, INativeMemory memory, IFieldDoorHost host) => Model.Render(instance, memory, host);

	/// <summary>The 0x0061A088 release: frees the texture lists and their holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A088)]
	public static void Release(INativeMemory memory, IFieldDoorHost host) => Model.Release(memory, host);

	/// <summary>
	/// The 0x0061A150 constructor (thiscall, two arguments): runs <see cref="FieldDoor.Construct"/>, stores <see cref="Vtable"/>
	/// and the type word, applies the spawn record through vtable slot 5, takes the model root, texture list and motion from
	/// the loaded archive, derives the slide limit (frame count - 1) and speed (limit / 30), sets up and registers the colliders and runs vtable slot 17.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061A150)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IFieldDoorHost host) =>
		Model.Construct(instance, argument, record, memory, host);

	/// <summary>The 0x0061A248 loader: builds the model archive from its file record, then the texture list holder (the root's list and the door texture archive).</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A248)]
	public static void Load(INativeMemory memory, IFieldDoorHost host) => Model.Load(memory, host);
}

/// <summary>The second door model (vtable <c>0x00B26D40</c>, texture archive fe_obj_o_door03g.gvm).</summary>
public static class Door03Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B26D40;

	/// <summary>The global holding the model archive object.</summary>
	public const uint ModelGlobal = 0x00A8EBB8;

	/// <summary>The global holding the pair of texture lists.</summary>
	public const uint TexturesGlobal = 0x00A8EBB4;

	private static readonly DoorModel Model = new(Vtable, 0x009C5010, 0x009C5014, TexturesGlobal, ModelGlobal, 0x009C5000, 0x0093094C);

	/// <summary>The 0x0061A308 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A308)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0061A32C destructor: see <see cref="Door01Object.Destroy"/> with this vtable.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A32C)]
	public static void Destroy(uint instance, INativeMemory memory, IFieldDoorHost host) => Model.Destroy(instance, memory, host);

	/// <summary>The 0x0061A3E0 render: see <see cref="Door01Object.Render"/> with this model's texture lists.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A3E0)]
	public static void Render(uint instance, INativeMemory memory, IFieldDoorHost host) => Model.Render(instance, memory, host);

	/// <summary>The 0x0061A4E8 release: see <see cref="Door01Object.Release"/> with this model's globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A4E8)]
	public static void Release(INativeMemory memory, IFieldDoorHost host) => Model.Release(memory, host);

	/// <summary>The 0x0061A5B0 constructor (thiscall, two arguments): see <see cref="Door01Object.Construct"/> with this model.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061A5B0)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IFieldDoorHost host) =>
		Model.Construct(instance, argument, record, memory, host);

	/// <summary>The 0x0061A6A8 loader: see <see cref="Door01Object.Load"/> with this model.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A6A8)]
	public static void Load(INativeMemory memory, IFieldDoorHost host) => Model.Load(memory, host);
}

/// <summary>The third door model (vtable <c>0x00B26E40</c>, texture archive fe_obj_o_door04g.gvm).</summary>
public static class Door04Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B26E40;

	/// <summary>The global holding the model archive object.</summary>
	public const uint ModelGlobal = 0x00A8EBC4;

	/// <summary>The global holding the pair of texture lists.</summary>
	public const uint TexturesGlobal = 0x00A8EBC0;

	private static readonly DoorModel Model = new(Vtable, 0x009C5060, 0x009C5064, TexturesGlobal, ModelGlobal, 0x009C5050, 0x009309CC);

	/// <summary>The 0x0061A768 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A768)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0061A78C destructor: see <see cref="Door01Object.Destroy"/> with this vtable.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A78C)]
	public static void Destroy(uint instance, INativeMemory memory, IFieldDoorHost host) => Model.Destroy(instance, memory, host);

	/// <summary>The 0x0061A840 render: see <see cref="Door01Object.Render"/> with this model's texture lists.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A840)]
	public static void Render(uint instance, INativeMemory memory, IFieldDoorHost host) => Model.Render(instance, memory, host);

	/// <summary>The 0x0061A948 release: see <see cref="Door01Object.Release"/> with this model's globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061A948)]
	public static void Release(INativeMemory memory, IFieldDoorHost host) => Model.Release(memory, host);

	/// <summary>The 0x0061AA10 constructor (thiscall, two arguments): see <see cref="Door01Object.Construct"/> with this model.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061AA10)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IFieldDoorHost host) =>
		Model.Construct(instance, argument, record, memory, host);

	/// <summary>The 0x0061AB08 loader: see <see cref="Door01Object.Load"/> with this model.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061AB08)]
	public static void Load(INativeMemory memory, IFieldDoorHost host) => Model.Load(memory, host);
}
