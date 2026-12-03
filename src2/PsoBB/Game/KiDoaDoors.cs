using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the lock doors that use the fs_obj_ki_doa models (<see cref="KiDoaDoorObject"/>, <see cref="KiDoa2DoorObject"/>) and their derived destructor.</summary>
public interface IKiDoaDoorHost : INativeObjectHost
{
	/// <summary>0x00619B10: the sliding field door destructor (thiscall).</summary>
	void DestroyFieldDoor(uint instance);

	/// <summary>0x00619DF0: the sliding field door constructor (thiscall, one argument).</summary>
	void ConstructFieldDoor(uint instance, uint argument);

	/// <summary>0x00619C10: plays the latch sound unless the door is already latched (thiscall).</summary>
	void PlayLatchSound(uint instance);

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

	/// <summary>0x007B52C4: ors <paramref name="bits"/> into the flags of collider <paramref name="collider"/> (thiscall, two arguments).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x006134C8: whether a player or NPC is within the squared range (thiscall, one float argument).</summary>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x00613244: whether the object is in view with at least <paramref name="margin"/> radius (thiscall, one float argument).</summary>
	int IsInView(uint instance, float margin);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments).</summary>
	void PlaySound(int sound, uint position, uint offset, uint flags);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x00830B74: translates <paramref name="matrix"/> (zero: the stack head) by three float words (<c>ecx</c> plus three stack arguments).</summary>
	void TranslateMatrixScalar(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, frame on the stack).</summary>
	void DrawPosedModel(uint root, uint motion, uint frame);

	/// <summary>0x0082D710: sets the four-float render color from the record at <paramref name="color"/> (cdecl).</summary>
	void SetRenderColor(uint color);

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

	/// <summary>0x0078B220: whether the alternate lobby texture variant is in use (cdecl; the result is tested against zero).</summary>
	int IsLobbyVariantActive();
}

/// <summary>The offsets, constants and routines the two ki_doa lock doors share.</summary>
internal static class KiDoaDoor
{
	public const int PositionOffset = 0x38;
	public const int AngleOffset = 0x60;
	public const int StateOffset = 0xAC;
	public const int SlideOffset = 0xB0;
	public const int SlideLimitOffset = 0xB4;
	public const int SlideSpeedOffset = 0xB8;
	public const int MotionOffset = 0xBC;
	public const int DrawRangeOffset = 0xC0;
	public const int DrawHeightOffset = 0xC4;
	public const int FlagsOffset = 0xD0;
	public const int ModelRootOffset = 0x34;
	public const int TextureListOffset = 0x24;
	public const uint SpawnSlot = 0x14;
	public const uint RangeSlot = 0x24;
	public const uint FinishSlot = 0x44;
	public const uint LobbyMenuFlag = 0x009F9860;
	public const uint RenderFlags = 0x00AF034C;
	public const uint SavedRenderFlags = 0x00AAB518;
	public const uint DefaultRenderColor = 0x009FF9B0;
	public const int ArchiveSize = 0x440;
	public const int OpenSound = 0x45A;
	public const float OpenRangeSquared = 4900.0f;
	public const float HoldRangeSquared = 10000.0f;
	public const float ViewMargin = 30.0f;
	public const float BlinkStep = 0.1f;
	public const uint One = 0x3F800000;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The closed state shared by both doors: a latched door with a player near opens, then the blink timer runs against the hidden flag.</summary>
	public static void StepClosed(uint instance, uint timerOffset, uint hiddenFlag, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint flags = memory.ReadUInt32(instance + FlagsOffset);
		if ((flags & 1) != 0 && host.IsPlayerNear(instance, OpenRangeSquared) == 1)
		{
			memory.WriteUInt32(instance + StateOffset, 1);
			host.SetColliderFlags(instance, 0, 8);
			host.PlaySound(OpenSound, instance + PositionOffset, 0, 0);
			flags = memory.ReadUInt32(instance + FlagsOffset);
		}
		if ((flags & hiddenFlag) != 0)
		{
			double timer = (double)BlinkStep + ReadSingle(memory, instance + timerOffset);
			WriteSingle(memory, instance + timerOffset, (float)timer);
			if (timer >= 1.0f)
				memory.WriteUInt32(instance + FlagsOffset, flags & ~hiddenFlag);
		}
		else
		{
			double timer = (double)ReadSingle(memory, instance + timerOffset) - BlinkStep;
			WriteSingle(memory, instance + timerOffset, (float)timer);
			if (!(timer > 0.0f))
				memory.WriteUInt32(instance + FlagsOffset, flags | hiddenFlag);
		}
	}

	/// <summary>Runs the draw range slot and the view check, then pushes the matrix and applies the door position and angle; false when the door is not drawn.</summary>
	public static bool BeginRender(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + RangeSlot), [range, height]) == 0)
			return false;
		if (host.IsInView(instance, ViewMargin) == 0)
			return false;
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		return true;
	}

	/// <summary>Raises the render flags 0x10 bit around a color change, remembering the previous flags.</summary>
	public static void EnterDimmed(uint color, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint flags = memory.ReadUInt32(RenderFlags);
		memory.WriteUInt32(SavedRenderFlags, flags);
		memory.WriteUInt32(RenderFlags, flags | 0x10);
		host.SetRenderColor(color);
	}

	/// <summary>Undoes <see cref="EnterDimmed"/>: restores the default render color and the saved render flags.</summary>
	public static void LeaveDimmed(INativeMemory memory, IKiDoaDoorHost host)
	{
		host.SetRenderColor(DefaultRenderColor);
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
	}

	/// <summary>Writes the float slide limit (the motion's frame count minus one) and the constant 0.5 speed.</summary>
	public static void WriteSlide(uint instance, uint motion, INativeMemory memory)
	{
		uint count = memory.ReadUInt32(motion + 4);
		memory.WriteUInt32(instance + SlideSpeedOffset, 0x3F000000);
		double frames = (double)unchecked((int)count);
		frames += (count >> 31) != 0 ? 4294967296.0f : 0.0f;
		frames += -1.0f;
		WriteSingle(memory, instance + SlideLimitOffset, (float)frames);
	}

	/// <summary>The constructor body both doors share up to the run of the finish slot.</summary>
	public static void ConstructBody(uint instance, uint argument, uint record, uint vtable, uint typeName, uint colliderTable, uint archiveGlobal,
		INativeMemory memory, IKiDoaDoorHost host)
	{
		host.ConstructFieldDoor(instance, argument);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(typeName));
		host.CallVirtual(instance, memory.ReadUInt32(vtable + SpawnSlot), [record]);
		uint archive = memory.ReadUInt32(archiveGlobal);
		memory.WriteUInt32(instance + ModelRootOffset, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		memory.WriteUInt32(instance + TextureListOffset, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + MotionOffset, motion);
		WriteSlide(instance, motion, memory);
		host.InitializeColliders(instance, colliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + FinishSlot), []);
	}

	/// <summary>The destructor body both doors share.</summary>
	public static void Destroy(uint instance, uint vtable, INativeMemory memory, IKiDoaDoorHost host)
	{
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldDoor(instance);
	}

	/// <summary>The release both doors share: frees the texture list and its holder, then deletes the model archive.</summary>
	public static void Release(uint holderGlobal, uint archiveGlobal, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint holder = memory.ReadUInt32(holderGlobal);
		if (holder != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(holder));
			holder = memory.ReadUInt32(holderGlobal);
			if (holder != 0)
			{
				host.FreeMemory(holder);
				memory.WriteUInt32(holderGlobal, 0);
			}
		}
		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(archiveGlobal, 0);
		}
	}

	/// <summary>The loader both doors share: builds the holder and the model archive (the alternate variant in the lobby) and the texture lists.</summary>
	public static void Load(uint holderGlobal, uint archiveGlobal, uint record, uint alternateRecord, uint name, uint alternateName,
		INativeMemory memory, IKiDoaDoorHost host)
	{
		memory.WriteUInt32(holderGlobal, host.New(8));
		bool alternate = memory.ReadUInt32(LobbyMenuFlag) == 1 && host.IsLobbyVariantActive() != 0;
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, alternate ? alternateRecord : record);
		memory.WriteUInt32(archiveGlobal, archive);
		uint list = host.LoadTextureArchive(alternate ? alternateName : name);
		memory.WriteUInt32(memory.ReadUInt32(holderGlobal), list);
		uint root = memory.ReadUInt32(memory.ReadUInt32(archiveGlobal) + 0x42C);
		memory.WriteUInt32(memory.ReadUInt32(holderGlobal) + 4, memory.ReadUInt32(root + 0xC));
	}
}

/// <summary>
/// The four-lock door (vtable <c>0x00B277C0</c>, model fs_obj_ki_doa_r.gvm): +0xD8 is the number of switches, +0xD4 how many
/// are set, bits 16 to 19 of the flags light one panel each, and +0xE0 is the blink timer of the 0x100000 flag.
/// </summary>
public static class KiDoaDoorObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B277C0;

	/// <summary>The global holding the pair of texture lists (the archive list, then the model root's list).</summary>
	public const uint HolderGlobal = 0x00A8EC38;

	/// <summary>The global holding the model archive object.</summary>
	public const uint ArchiveGlobal = 0x00A8EC3C;

	/// <summary>The offset of the switch flag id base (flag i is this plus i).</summary>
	public const int SwitchFlagOffset = 0xC8;

	/// <summary>The offset of the switch mode (1 always latched, 2 and 3 count the switches).</summary>
	public const int ModeOffset = 0xCC;

	/// <summary>The offset of the number of set switches.</summary>
	public const int SetCountOffset = 0xD4;

	/// <summary>The offset of the number of switches.</summary>
	public const int SwitchCountOffset = 0xD8;

	/// <summary>The offset of the render color of the dimmed panels.</summary>
	public const int PanelColorOffset = 0xDC;

	/// <summary>The offset of the float blink timer.</summary>
	public const int BlinkOffset = 0xE0;

	private const uint TypeName = 0x009C5370;
	private const uint ColliderTable = 0x009C5374;
	private const uint Record = 0x009C5340;
	private const uint AlternateRecord = 0x009C5360;
	private const uint Name = 0x00931060;
	private const uint AlternateName = 0x00931048;
	private const uint BlinkFlag = 0x100000;

	/// <summary>The 0x0061E7C4 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E7C4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IKiDoaDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0061E7E8 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the field door destructor (0x00619B10).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E7E8)]
	public static void Destroy(uint instance, INativeMemory memory, IKiDoaDoorHost host) => KiDoaDoor.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The 0x0061E850 latch update (vtable slot 12): mode 1 latches the door and lights all four panels; modes 2 and 3 count the
	/// set switches (mode 2 first clears the panel bits and unlatches the door when not all are set), light one panel per set switch and latch once all are set; any other mode clears the latch and the panel bits.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061E850)]
	public static void UpdateLatch(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		switch (memory.ReadUInt32(instance + ModeOffset))
		{
			case 1:
				host.PlayLatchSound(instance);
				memory.WriteUInt32(instance + KiDoaDoor.FlagsOffset, memory.ReadUInt32(instance + KiDoaDoor.FlagsOffset) | 0xF0001);
				memory.WriteUInt32(instance + SetCountOffset, 4);
				return;
			case 2:
				UpdateLatchCounting(instance, memory, host);
				return;
			case 3:
				UpdateLatchAccumulating(instance, memory, host);
				return;
			default:
				memory.WriteUInt32(instance + KiDoaDoor.FlagsOffset, memory.ReadUInt32(instance + KiDoaDoor.FlagsOffset) & 0xFFF0FFFE);
				return;
		}
	}

	/// <summary>The 0x0061EAD8 closed state (vtable slot 13): a latched door with a player within 70 units starts opening (state 1), sets collider 0's flag 8 and plays the opening sound; then the blink timer at +0xE0 moves by 0.1 against the 0x100000 flag.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061EAD8)]
	public static void StepClosed(uint instance, INativeMemory memory, IKiDoaDoorHost host) =>
		KiDoaDoor.StepClosed(instance, BlinkOffset, BlinkFlag, memory, host);

	/// <summary>The 0x0061F2A8 open state shared by both ki_doa doors (vtable slot 15): an unlatched door, or one with no player within 100 units, starts closing (state 3), clears collider 0's flag 8 and plays the opening sound.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F2A8)]
	public static void StepOpen(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		if ((memory.ReadUInt32(instance + KiDoaDoor.FlagsOffset) & 1) != 0 && host.IsPlayerNear(instance, KiDoaDoor.HoldRangeSquared) == 1)
			return;
		memory.WriteUInt32(instance + KiDoaDoor.StateOffset, 3);
		host.ClearColliderFlags(instance, 0, 8);
		host.PlaySound(KiDoaDoor.OpenSound, instance + KiDoaDoor.PositionOffset, 0, 0);
	}

	/// <summary>
	/// The 0x0061EB94 render (vtable slot 2): when the draw range slot (+0x24) and the view check pass, closed it draws the frame and
	/// four panels, each panel with the texture list its flag bit (0x10000 to 0x80000) picks and the dimmed child pair of <see cref="DrawPanelPair"/>; otherwise it draws the posed model at the slide position.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061EB94)]
	public static void Render(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		if (!KiDoaDoor.BeginRender(instance, memory, host))
			return;
		if (memory.ReadUInt32(instance + KiDoaDoor.StateOffset) != 0)
		{
			host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal) + 4));
			host.DrawPosedModel(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset), memory.ReadUInt32(instance + KiDoaDoor.MotionOffset),
				memory.ReadUInt32(instance + KiDoaDoor.SlideOffset));
			host.PopMatrix();
			return;
		}
		uint first = memory.ReadUInt32(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset) + 0x2C);
		uint lit = BindPanelTextures(instance, 0x10000, memory, host);
		host.PushMatrix();
		DrawNode(first, memory, host);
		DrawPanelPair(instance, memory.ReadUInt32(first + 0x2C), lit, memory, host);
		host.PopMatrix();

		first = memory.ReadUInt32(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset) + 0x2C);
		uint second = memory.ReadUInt32(first + 0x30);
		lit = BindPanelTextures(instance, 0x20000, memory, host);
		host.PushMatrix();
		DrawNode(second, memory, host);
		uint child = memory.ReadUInt32(second + 0x2C);
		DrawPanelPair(instance, child, lit, memory, host);
		uint third = memory.ReadUInt32(child + 0x30);
		lit = BindPanelTextures(instance, 0x40000, memory, host);
		DrawPanelPair(instance, third, lit, memory, host);
		host.PopMatrix();

		first = memory.ReadUInt32(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset) + 0x2C);
		uint fourth = memory.ReadUInt32(memory.ReadUInt32(first + 0x30) + 0x30);
		lit = BindPanelTextures(instance, 0x80000, memory, host);
		host.PushMatrix();
		DrawNode(fourth, memory, host);
		DrawPanelPair(instance, memory.ReadUInt32(fourth + 0x2C), lit, memory, host);
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0061ED5C panel pair draw (ret 8): draws the node and its child with render state 0x1C off, dimmed with the color at +0xDC
	/// (and render flag 0x10 set) unless <paramref name="lit"/> is 1, each in its own pushed matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="node">The first model node.</param>
	/// <param name="lit">One when the panel's switch is set.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061ED5C)]
	public static void DrawPanelPair(uint instance, uint node, uint lit, INativeMemory memory, IKiDoaDoorHost host)
	{
		if (lit != 1)
			KiDoaDoor.EnterDimmed(instance + PanelColorOffset, memory, host);
		host.DisableRenderState();
		host.PushMatrix();
		DrawNode(node, memory, host);
		uint child = memory.ReadUInt32(node + 0x2C);
		host.PushMatrix();
		DrawNode(child, memory, host);
		host.PopMatrix();
		host.PopMatrix();
		host.RestoreRenderState();
		if (lit != 1)
			KiDoaDoor.LeaveDimmed(memory, host);
	}

	/// <summary>The 0x0061EDFC release: frees the texture list and its holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061EDFC)]
	public static void Release(INativeMemory memory, IKiDoaDoorHost host) => KiDoaDoor.Release(HolderGlobal, ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x0061EEC4 constructor (thiscall, two arguments): runs the field door constructor (0x00619DF0), stores <see cref="Vtable"/>
	/// and the type word, applies the spawn record through vtable slot 5, takes the model root, texture list and motion from the loaded
	/// archive, derives the slide limit (frame count - 1) and the 0.5 speed, sets up and registers the colliders and runs vtable slot 17;
	/// then clamps the switch count at +0x88 to 0 to 4, stores it as the set count and 4 minus it as the number of switches, and sets the
	/// panel color and blink timer to 1.0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061EEC4)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IKiDoaDoorHost host)
	{
		KiDoaDoor.ConstructBody(instance, argument, record, Vtable, TypeName, ColliderTable, ArchiveGlobal, memory, host);
		int count = unchecked((int)memory.ReadUInt32(instance + 0x88));
		if (count >= 4)
			count = 4;
		if (count <= 0)
			count = 0;
		memory.WriteUInt32(instance + PanelColorOffset, KiDoaDoor.One);
		memory.WriteUInt32(instance + 0x88, unchecked((uint)count));
		memory.WriteUInt32(instance + BlinkOffset, KiDoaDoor.One);
		memory.WriteUInt32(instance + SetCountOffset, unchecked((uint)count));
		memory.WriteUInt32(instance + SwitchCountOffset, unchecked((uint)(4 - count)));
		memory.WriteUInt32(instance + 0xE4, KiDoaDoor.One);
		memory.WriteUInt32(instance + 0xE8, KiDoaDoor.One);
		return instance;
	}

	/// <summary>The 0x0061F014 loader: builds the texture list holder and the model archive (the alternate variant when the lobby variant is active), then the door texture archive and the model root's list.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F014)]
	public static void Load(INativeMemory memory, IKiDoaDoorHost host) =>
		KiDoaDoor.Load(HolderGlobal, ArchiveGlobal, Record, AlternateRecord, Name, AlternateName, memory, host);

	private static void DrawNode(uint node, INativeMemory memory, IKiDoaDoorHost host)
	{
		host.TranslateMatrixScalar(0, memory.ReadUInt32(node + 8), memory.ReadUInt32(node + 0xC), memory.ReadUInt32(node + 0x10));
		host.DrawModel(memory.ReadUInt32(node + 4));
	}

	private static uint BindPanelTextures(uint instance, uint panelFlag, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint lit = (memory.ReadUInt32(instance + KiDoaDoor.FlagsOffset) & panelFlag) != 0 ? 1u : 0u;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal) + lit * 4));
		return lit;
	}

	private static void UpdateLatchCounting(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint flagsOffset = instance + KiDoaDoor.FlagsOffset;
		memory.WriteUInt32(flagsOffset, memory.ReadUInt32(flagsOffset) & 0xFFF0FFFF);
		int count = unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset));
		int set;
		if (count == 1)
		{
			if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchFlagOffset)) != 1)
			{
				memory.WriteUInt32(instance + SetCountOffset, 0);
				set = 0;
			}
			else
			{
				uint flags = memory.ReadUInt32(flagsOffset) | 0xF0000;
				memory.WriteUInt32(instance + SetCountOffset, 4);
				set = 4;
				memory.WriteUInt32(flagsOffset, flags);
			}
		}
		else
		{
			memory.WriteUInt32(instance + SetCountOffset, unchecked((uint)(4 - count)));
			set = 4 - count;
			if (count > 0)
			{
				int index = 0;
				do
				{
					uint flag = (ushort)(index + unchecked((int)memory.ReadUInt32(instance + SwitchFlagOffset)));
					if ((byte)host.GetSwitchFlag(flag) == 1)
						memory.WriteUInt32(instance + SetCountOffset, memory.ReadUInt32(instance + SetCountOffset) + 1);
					index++;
				}
				while (index < unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset)));
				set = unchecked((int)memory.ReadUInt32(instance + SetCountOffset));
			}
			if (set > 0)
			{
				uint flags = memory.ReadUInt32(flagsOffset);
				for (int bit = 0; bit < set; bit++)
					flags |= 1u << (bit + 0x10);
				memory.WriteUInt32(flagsOffset, flags);
			}
		}
		if (set == 4)
		{
			host.PlayLatchSound(instance);
			memory.WriteUInt32(flagsOffset, memory.ReadUInt32(flagsOffset) | 1);
		}
		else
		{
			memory.WriteUInt32(flagsOffset, memory.ReadUInt32(flagsOffset) & 0xFFFFFFFE);
		}
	}

	private static void UpdateLatchAccumulating(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		uint flagsOffset = instance + KiDoaDoor.FlagsOffset;
		int count = unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset));
		int set;
		if (count == 1)
		{
			if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + SwitchFlagOffset)) != 1)
			{
				memory.WriteUInt32(instance + SetCountOffset, 0);
				return;
			}
			memory.WriteUInt32(flagsOffset, memory.ReadUInt32(flagsOffset) | 0xF0000);
			memory.WriteUInt32(instance + SetCountOffset, 4);
			set = 4;
		}
		else
		{
			memory.WriteUInt32(instance + SetCountOffset, unchecked((uint)(4 - count)));
			set = 4 - count;
			if (count > 0)
			{
				int index = 0;
				do
				{
					uint flag = (ushort)(index + unchecked((int)memory.ReadUInt32(instance + SwitchFlagOffset)));
					if ((byte)host.GetSwitchFlag(flag) == 1)
					{
						memory.WriteUInt32(instance + SetCountOffset, memory.ReadUInt32(instance + SetCountOffset) + 1);
						memory.WriteUInt32(flagsOffset, memory.ReadUInt32(flagsOffset) | (1u << (index + 0x10)));
					}
					index++;
				}
				while (index < unchecked((int)memory.ReadUInt32(instance + SwitchCountOffset)));
				set = unchecked((int)memory.ReadUInt32(instance + SetCountOffset));
			}
		}
		if (set != 4)
			return;
		host.PlayLatchSound(instance);
		memory.WriteUInt32(flagsOffset, memory.ReadUInt32(flagsOffset) | 1);
	}
}

/// <summary>The single-lock door (vtable <c>0x00B278E0</c>, model fs_obj_ki_doa2_r.gvm): bit 16 of the flags hides the lit panel texture and +0xD8 is the blink timer.</summary>
public static class KiDoa2DoorObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B278E0;

	/// <summary>The global holding the pair of texture lists (the archive list, then the model root's list).</summary>
	public const uint HolderGlobal = 0x00A8EC44;

	/// <summary>The global holding the model archive object.</summary>
	public const uint ArchiveGlobal = 0x00A8EC48;

	/// <summary>The offset of the render color of the dimmed panels.</summary>
	public const int PanelColorOffset = 0xD4;

	/// <summary>The offset of the float blink timer.</summary>
	public const int BlinkOffset = 0xD8;

	private const uint TypeName = 0x009C53E0;
	private const uint ColliderTable = 0x009C53E4;
	private const uint Record = 0x009C53B0;
	private const uint AlternateRecord = 0x009C53D0;
	private const uint Name = 0x009310F0;
	private const uint AlternateName = 0x009310D8;
	private const uint BlinkFlag = 0x10000;

	/// <summary>The 0x0061F160 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F160)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IKiDoaDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0061F184 destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the field door destructor (0x00619B10).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F184)]
	public static void Destroy(uint instance, INativeMemory memory, IKiDoaDoorHost host) => KiDoaDoor.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x0061F1EC closed state (vtable slot 13): a latched door with a player within 70 units starts opening (state 1), sets collider 0's flag 8 and plays the opening sound; then the blink timer at +0xD8 moves by 0.1 against the 0x10000 flag.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F1EC)]
	public static void StepClosed(uint instance, INativeMemory memory, IKiDoaDoorHost host) =>
		KiDoaDoor.StepClosed(instance, BlinkOffset, BlinkFlag, memory, host);

	/// <summary>
	/// The 0x0061F2F4 render (vtable slot 2): when the draw range slot (+0x24) and the view check pass, binds the texture list the latch picks;
	/// closed it draws the frame and the three panel nodes (the first panel dimmed with the color at +0xD4 unless latched) and the frame's next sibling, otherwise the posed model at the slide position.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F2F4)]
	public static void Render(uint instance, INativeMemory memory, IKiDoaDoorHost host)
	{
		if (!KiDoaDoor.BeginRender(instance, memory, host))
			return;
		uint lit = (memory.ReadUInt32(instance + KiDoaDoor.FlagsOffset) & 1) != 0 ? 1u : 0u;
		host.BindTextures(memory.ReadUInt32(memory.ReadUInt32(HolderGlobal) + lit * 4));
		if (memory.ReadUInt32(instance + KiDoaDoor.StateOffset) != 0)
		{
			host.DrawPosedModel(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset), memory.ReadUInt32(instance + KiDoaDoor.MotionOffset),
				memory.ReadUInt32(instance + KiDoaDoor.SlideOffset));
			host.PopMatrix();
			return;
		}
		uint first = memory.ReadUInt32(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset) + 0x2C);
		DrawNode(first, memory, host);
		if (lit != 1)
			KiDoaDoor.EnterDimmed(instance + PanelColorOffset, memory, host);
		host.PushMatrix();
		uint second = memory.ReadUInt32(first + 0x2C);
		DrawNode(second, memory, host);
		host.PopMatrix();
		host.PushMatrix();
		uint third = memory.ReadUInt32(second + 0x30);
		DrawNode(third, memory, host);
		host.PopMatrix();
		if (lit != 1)
			KiDoaDoor.LeaveDimmed(memory, host);
		uint fourth = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(instance + KiDoaDoor.ModelRootOffset) + 0x2C) + 0x30);
		DrawNode(fourth, memory, host);
		host.PopMatrix();
	}

	/// <summary>The 0x0061F438 release: frees the texture list and its holder, then deletes the model archive, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F438)]
	public static void Release(INativeMemory memory, IKiDoaDoorHost host) => KiDoaDoor.Release(HolderGlobal, ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x0061F500 constructor (thiscall, two arguments): the same construction as <see cref="KiDoaDoorObject.Construct"/> with this model;
	/// afterwards the panel color, blink timer and the two floats after them are set to 1.0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0061F500)]
	public static uint Construct(uint instance, uint argument, uint record, INativeMemory memory, IKiDoaDoorHost host)
	{
		KiDoaDoor.ConstructBody(instance, argument, record, Vtable, TypeName, ColliderTable, ArchiveGlobal, memory, host);
		memory.WriteUInt32(instance + 0xD4, KiDoaDoor.One);
		memory.WriteUInt32(instance + 0xD8, KiDoaDoor.One);
		memory.WriteUInt32(instance + 0xDC, KiDoaDoor.One);
		memory.WriteUInt32(instance + 0xE0, KiDoaDoor.One);
		return instance;
	}

	/// <summary>The 0x0061F61C loader: see <see cref="KiDoaDoorObject.Load"/> with this model.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F61C)]
	public static void Load(INativeMemory memory, IKiDoaDoorHost host) =>
		KiDoaDoor.Load(HolderGlobal, ArchiveGlobal, Record, AlternateRecord, Name, AlternateName, memory, host);

	private static void DrawNode(uint node, INativeMemory memory, IKiDoaDoorHost host)
	{
		host.TranslateMatrix(node + 8);
		host.DrawModel(memory.ReadUInt32(node + 4));
	}
}

/// <summary>The destructors of the door with vtable <c>0x00B27A20</c>.</summary>
public static class FsExDoorDestructors
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B27A20;

	/// <summary>The 0x0061F768 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F768)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IKiDoaDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0061F78C destructor: stores <see cref="Vtable"/>, removes the object from the field entity table, releases its colliders and runs the field door destructor (0x00619B10).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061F78C)]
	public static void Destroy(uint instance, INativeMemory memory, IKiDoaDoorHost host) => KiDoaDoor.Destroy(instance, Vtable, memory, host);
}
