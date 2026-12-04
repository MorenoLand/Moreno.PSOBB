using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the character figure at 0x00406714..0x0040733C calls.</summary>
public interface ICharacterFigureHost : INativeObjectHost
{
	/// <summary>0x8581C5: operator new (cdecl size); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x857E98: frees memory from operator new (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>0x4066CC: the figure model's deleting destructor (thiscall on the model, flags).</summary>
	void DeleteModel(uint model, int flags);

	/// <summary>0x4066A8: the motion archive's deleting destructor (thiscall on the archive, flags).</summary>
	void DeleteMotionArchive(uint archive, int flags);

	/// <summary>0x7A9F38: the player-object base destructor (thiscall).</summary>
	void DestroyFigureBase(uint instance);

	/// <summary>0x7A9E5C: the player-object base constructor, given the parent (thiscall, ret 4).</summary>
	void ConstructFigureBase(uint instance, uint parent);

	/// <summary>0x410500: creates the shared figure stage at <c>0xA3AF94</c> when absent (cdecl owner, mode).</summary>
	void CreateStage(uint owner, int mode);

	/// <summary>0x4104CC: tells the figure stage the figure's state (thiscall on the stage, ret 4).</summary>
	void SetStageState(uint stage, int state);

	/// <summary>0x6C1BCC: returns the player record pointer; the argument is ignored (cdecl).</summary>
	uint GetPlayerRecord(int which);

	/// <summary>0x4EBA6C: constructs the 0x4CC-byte figure model (thiscall on the model; owner, record, 0; ret 0xC).</summary>
	void ConstructModel(uint model, uint owner, uint record, int third);

	/// <summary>0x7AA094: advances the player animation (thiscall).</summary>
	void AnimatePlayer(uint instance);

	/// <summary>0x7AA4C8: applies a motion preset (thiscall, ret 4).</summary>
	void ApplyMotionPreset(uint instance, int preset);

	/// <summary>0x7AA8C8: updates the pose after its flags change (thiscall).</summary>
	void UpdatePose(uint instance);

	/// <summary>0x5B7A84: loads a BML archive into an archive object (thiscall, five arguments, ret 0x14).</summary>
	void LoadMotionArchive(uint archive, int mode, uint names, int third, int fourth, int fifth);

	/// <summary>0x82D7B0: pushes a copy of the current transformation matrix.</summary>
	void PushMatrixCopy();

	/// <summary>0x82D838: translates the current matrix by the vector of three floats at ecx.</summary>
	void Translate(uint vector);

	/// <summary>0x82D8BC: rotates a matrix (ecx, zero for none) about the vertical axis by edx turn units.</summary>
	void RotateY(uint matrix, int angle);

	/// <summary>0x82D990: pushes the matrix at ecx.</summary>
	void PushMatrix(uint matrix);

	/// <summary>0x82DA80: pops the transformation matrix.</summary>
	void PopMatrix();

	/// <summary>0x829CC8: binds a texture list (thiscall on the list).</summary>
	void BindTextureList(uint list);

	/// <summary>0x6926E8: draws a model (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x4E71A8: begins the blended pass (sets render flag bit 0).</summary>
	void BeginBlendPass();

	/// <summary>0x4E71C8: ends the blended pass (clears render flag bit 0).</summary>
	void EndBlendPass();

	/// <summary>0x82D710: stores the material colour from a record of four floats (cdecl pointer).</summary>
	void SetMaterialColor(ReadOnlySpan<float> color);
}

/// <summary>
/// The character figure (vtable <c>0xAF2308</c>, 0x194 bytes, one per slot in <c>0xA3ABD4</c>): a player model placed
/// for its mode and variant, built from the player record and cycled through its motions.
/// </summary>
public static class CharacterFigure
{
	/// <summary>The figure's vtable.</summary>
	public const uint Vtable = 0x00AF2308;

	/// <summary>The scale globals reset by <see cref="ResetScales"/>.</summary>
	public const uint Scales = 0x00A3ABC8;

	/// <summary>The figure per slot (four dwords).</summary>
	public const uint SlotTable = 0x00A3ABD4;

	/// <summary>The global holding the motion archive.</summary>
	public const uint MotionArchiveHeld = 0x00A3ABE4;

	/// <summary>The global holding the shared figure stage.</summary>
	public const uint StageInstance = 0x00A3AF94;

	/// <summary>The global the step stores the figure's model in while a stage exists.</summary>
	public const uint StageModel = 0x00A3AF98;

	/// <summary>The dword the figure copies to +4 on initialization.</summary>
	public const uint FigureTag = 0x009A2F50;

	/// <summary>The motion table stored at +0xD8 by <see cref="ApplyIdleMotion"/>.</summary>
	public const uint MotionTable = 0x009A2EC0;

	/// <summary>The archive name table for "charamakingmot.bml".</summary>
	public const uint MotionArchiveNames = 0x009B1308;

	/// <summary>The yaw the fixed placements and a new model start with.</summary>
	public const uint FacingYaw = 0xF3D5;

	/// <summary>The render flags global.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The first render global saved and restored around the tinted pass.</summary>
	public const uint RenderStateA = 0x00AF0360;

	/// <summary>The second render global saved and restored around the tinted pass.</summary>
	public const uint RenderStateB = 0x00AF0364;

	/// <summary>The save cell for <see cref="RenderFlags"/>.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The save cell for <see cref="RenderStateA"/>.</summary>
	public const uint SavedRenderStateA = 0x00AAB504;

	/// <summary>The save cell for <see cref="RenderStateB"/>.</summary>
	public const uint SavedRenderStateB = 0x00AAB500;

	private const uint State = 0xFC;
	private const uint PendingState = 0x100;
	private const uint Mode = 0x104;
	private const uint Variant = 0x108;
	private const uint Slot = 0x10C;
	private const uint Counter = 0x118;
	private const uint Spinning = 0x11C;
	private const uint Record = 0x120;
	private const uint Model = 0x190;
	private const uint Buffer = 0xE0;
	private const uint Yaw = 0x60;

	/// <summary>The colour scale at <c>0x8F89B4</c> (1/255).</summary>
	public static readonly float ColorScale = BitConverter.UInt32BitsToSingle(0x3B808081);

	/// <summary>The yaw scale numerator at <c>0x8F89F0</c> (65536).</summary>
	public static readonly float TurnUnits = BitConverter.UInt32BitsToSingle(0x47800000);

	/// <summary>The yaw scale denominator at <c>0x8F89EC</c> (360).</summary>
	public static readonly float FullCircle = BitConverter.UInt32BitsToSingle(0x43B40000);

	private static readonly uint[] SpotX = [0xC1AC0000, 0xC1000000, 0x40E00000, 0x41BC0000];
	private static readonly uint[] SpotZ = [0xC2DC0000, 0xC2ED1EB8, 0xC2DC0000, 0xC2ED1EB8];
	private static readonly uint[] SpotYaw = [0x4139999A, 0x40770A3D, 0xC068F5C3, 0xC1335C29];

	/// <summary>
	/// The destructor: clears its slot in <c>0xA3ABD4</c>, frees the buffer (+0xE0), deletes the model (+0x190, clearing
	/// <c>0xA3AF98</c> when a stage exists) and runs the base destructor.
	/// </summary>
	[Original(0x00406714)]
	public static void Destroy(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		uint cell = SlotTable + 4 * memory.ReadUInt32(instance + Slot);
		if (memory.ReadUInt32(cell) != 0)
			memory.WriteUInt32(cell, 0);
		uint buffer = memory.ReadUInt32(instance + Buffer);
		if (buffer != 0)
		{
			host.FreeMemory(buffer);
			memory.WriteUInt32(instance + Buffer, 0);
		}
		uint model = memory.ReadUInt32(instance + Model);
		if (model != 0)
		{
			host.DeleteModel(model, 1);
			uint stage = memory.ReadUInt32(StageInstance);
			memory.WriteUInt32(instance + Model, 0);
			if (stage != 0)
				memory.WriteUInt32(StageModel, 0);
		}
		host.DestroyFigureBase(instance);
	}

	/// <summary>Stores the low word of <paramref name="value"/> at +0x94 (thiscall, ret 4).</summary>
	[Original(0x004067DC)]
	public static void SetWord94(uint instance, ushort value, INativeMemory memory) => memory.WriteUInt16(instance + 0x94, value);

	/// <summary>Deletes the motion archive held at <c>0xA3ABE4</c> and clears the global.</summary>
	[Original(0x004067EC)]
	public static void DeleteMotionArchive(INativeMemory memory, ICharacterFigureHost host)
	{
		uint archive = memory.ReadUInt32(MotionArchiveHeld);
		if (archive == 0)
			return;
		host.DeleteMotionArchive(archive, 1);
		memory.WriteUInt32(MotionArchiveHeld, 0);
	}

	/// <summary>
	/// Places the figure for its mode (+0x104) and variant (+0x108): position +0x38..+0x40, angles +0x5C..+0x64 and the
	/// spin flag +0x11C. The stack argument (ret 4) is ignored.
	/// </summary>
	[Original(0x0040680C)]
	public static void Place(uint instance, INativeMemory memory)
	{
		int mode = (int)memory.ReadUInt32(instance + Mode);
		if (mode is >= 0 and <= 2)
		{
			memory.WriteUInt32(instance + 0x38, mode == 0 ? 0x41880000u : 0u);
			memory.WriteUInt32(instance + 0x5C, 0);
			memory.WriteUInt32(instance + 0x64, 0);
			memory.WriteUInt32(instance + 0x3C, 0xC1280000);
			memory.WriteUInt32(instance + 0x40, 0xC2200000);
			memory.WriteUInt32(instance + Yaw, FacingYaw);
			memory.WriteUInt32(instance + Spinning, 1);
			return;
		}
		memory.WriteUInt32(instance + Spinning, 0);
		int variant = (int)memory.ReadUInt32(instance + Variant);
		switch (mode)
		{
			case 3:
				PlaceInRow(instance, variant, 0x41E00000, 0xC1600000, 0xC1680000, 0x40E80000, memory);
				break;
			case 4:
				PlaceInRow(instance, variant, 0x41980000, 0xC1980000, 0xC11CCCCD, 0x411CCCCD, memory);
				break;
			case 5:
				memory.WriteUInt32(instance + 0x38, SpotX[variant]);
				memory.WriteUInt32(instance + 0x40, SpotZ[variant]);
				memory.WriteUInt32(instance + 0x5C, 0);
				memory.WriteUInt32(instance + 0x64, 0);
				double turn = (double)BitConverter.UInt32BitsToSingle(SpotYaw[variant]) * TurnUnits / FullCircle;
				memory.WriteUInt32(instance + 0x3C, 0xC1200000);
				memory.WriteUInt32(instance + Yaw, (uint)FloatingPointMath.TruncateToInt32(turn));
				break;
		}
	}

	/// <summary>Initializes the figure for <paramref name="mode"/>: clears its state, allocates the 0x1000-byte buffer, creates the stage and places it.</summary>
	[Original(0x00406A58)]
	public static void Initialize(uint instance, int mode, INativeMemory memory, ICharacterFigureHost host)
	{
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(FigureTag));
		memory.WriteUInt32(instance + State, 0);
		memory.WriteUInt32(instance + PendingState, 0);
		memory.WriteUInt32(instance + 0x110, 0);
		memory.WriteUInt32(instance + Mode, (uint)mode);
		memory.WriteUInt32(instance + Model, 0);
		memory.WriteUInt32(instance + Buffer, host.NewMemory(0x1000));
		host.CreateStage(instance, mode);
		Place(instance, memory);
	}

	/// <summary>Creates the figure of <paramref name="slot"/> (0x194 bytes) unless one exists; returns the slot's figure (cdecl).</summary>
	[Original(0x00406AB4)]
	public static uint Create(uint parent, int mode, int variant, int slot, INativeMemory memory, ICharacterFigureHost host)
	{
		uint cell = SlotTable + 4 * (uint)slot;
		uint existing = memory.ReadUInt32(cell);
		if (existing != 0)
			return existing;
		uint instance = host.Allocate(0x194);
		if (instance != 0)
			Construct(instance, parent, mode, variant, slot, memory, host);
		memory.WriteUInt32(cell, instance);
		return instance;
	}

	/// <summary>The constructor (thiscall parent, mode, variant, slot; ret 0x10): runs the base constructor, stores slot and variant, then initializes.</summary>
	[Original(0x00406B50)]
	public static uint Construct(uint instance, uint parent, int mode, int variant, int slot, INativeMemory memory, ICharacterFigureHost host)
	{
		host.ConstructFigureBase(instance, parent);
		memory.WriteUInt32(instance + Slot, (uint)slot);
		memory.WriteUInt32(instance + Variant, (uint)variant);
		memory.WriteUInt32(instance, Vtable);
		Initialize(instance, mode, memory, host);
		return instance;
	}

	/// <summary>
	/// The step: state 0/1 drop the model, 1 builds it from the player record (mode 0) and goes to 2, 2 waits for it to load
	/// and goes to 3, 3 spins and cycles the motions; a non-zero pending state n (+0x100) sets the state to n - 1 instead.
	/// </summary>
	[Original(0x00406BD8)]
	public static void Step(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		switch ((int)memory.ReadUInt32(instance + State))
		{
			case 0:
				ReleaseModel(instance, memory, host);
				TakePendingState(instance, memory);
				break;
			case 1:
				ReleaseModel(instance, memory, host);
				if (!TakePendingState(instance, memory))
					BuildModel(instance, memory, host);
				break;
			case 2:
				if (memory.ReadUInt32(instance + PendingState) != 0)
				{
					ReleaseModel(instance, memory, host);
					TakePendingState(instance, memory);
				}
				else if (memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4C8) == 0)
				{
					memory.WriteUInt32(instance + State, 3);
					memory.WriteUInt32(instance + Counter, 0);
				}
				break;
			case 3:
				if (memory.ReadUInt32(instance + PendingState) != 0)
				{
					ReleaseModel(instance, memory, host);
					TakePendingState(instance, memory);
				}
				else
					Cycle(instance, memory, host);
				break;
		}
		uint stage = memory.ReadUInt32(StageInstance);
		if (stage == 0)
			return;
		host.SetStageState(stage, (int)memory.ReadUInt32(instance + State));
		memory.WriteUInt32(StageModel, memory.ReadUInt32(instance + Model));
	}

	/// <summary>Sets the motion at +0xB8 to 6, 7 or 8 by the record flags.</summary>
	[Original(0x00406FC8)]
	public static void SetThirdMotion(uint instance, INativeMemory memory) =>
		memory.WriteUInt16(instance + 0xB8, (ushort)PickMotion(instance, 6, memory));

	/// <summary>Sets the motion at +0xB8 to 3, 4 or 5 by the record flags.</summary>
	[Original(0x00407008)]
	public static void SetSecondMotion(uint instance, INativeMemory memory) =>
		memory.WriteUInt16(instance + 0xB8, (ushort)PickMotion(instance, 3, memory));

	/// <summary>Sets the motion at +0xB8 to 0, 1 or 2 by the record flags.</summary>
	[Original(0x00407048)]
	public static void SetIdleMotion(uint instance, INativeMemory memory) =>
		memory.WriteUInt16(instance + 0xB8, (ushort)PickMotion(instance, 0, memory));

	/// <summary>Draws the figure when it is in state 3.</summary>
	[Original(0x00407084)]
	public static void Draw(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		if (memory.ReadUInt32(instance + State) == 3)
			DrawModel(instance, memory, host);
	}

	/// <summary>
	/// Draws the model at the position (+0x38) and yaw (+0x60): the base pass, then the blended pass (+0x4BC) and the
	/// tinted pass (+0x4B8) when the model holds them.
	/// </summary>
	[Original(0x00407098)]
	public static void DrawModel(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		host.PushMatrixCopy();
		host.Translate(instance + 0x38);
		host.RotateY(0, (int)memory.ReadUInt32(instance + Yaw));
		host.BindTextureList(memory.ReadUInt32(instance + Model) + 0x4B0);
		SetPose(instance, memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4C4), memory, host);
		host.PushMatrix(memory.ReadUInt32(instance + Buffer) + 0xE80);
		host.BindTextureList(memory.ReadUInt32(instance + Model) + 0x344);
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4C0));
		host.PopMatrix();
		uint glow = memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4BC);
		if (glow != 0)
		{
			host.PushMatrix(memory.ReadUInt32(instance + Buffer) + 0xEC0);
			host.BindTextureList(memory.ReadUInt32(instance + Model) + 0x1D8);
			host.BeginBlendPass();
			host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4BC));
			host.EndBlendPass();
			host.PopMatrix();
		}
		uint tint = memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4B8);
		if (tint != 0)
		{
			host.PushMatrix(memory.ReadUInt32(instance + Buffer) + 0xEC0);
			host.BindTextureList(memory.ReadUInt32(instance + Model) + 0x1D8);
			host.BeginBlendPass();
			DrawTinted(memory.ReadUInt32(memory.ReadUInt32(instance + Model) + 0x4B8), instance + Record, memory, host);
			host.EndBlendPass();
			host.PopMatrix();
		}
		host.PopMatrix();
	}

	/// <summary>Stores <paramref name="value"/> at +0x34, sets bit 7 of the pose word (+0xF8)+0xA and updates the pose (thiscall, ret 4).</summary>
	[Original(0x004071C4)]
	public static void SetPose(uint instance, uint value, INativeMemory memory, ICharacterFigureHost host)
	{
		memory.WriteUInt32(instance + 0x34, value);
		uint pose = memory.ReadUInt32(instance + 0xF8);
		memory.WriteUInt16(pose + 0xA, (ushort)(memory.ReadUInt16(pose + 0xA) | 0x80));
		host.UpdatePose(instance);
	}

	/// <summary>
	/// Draws <paramref name="model"/> with render flag 0x10 and the material colour (1, r, g, b) from the record's words
	/// +0x42..+0x46 over 255, restoring the render globals after (ret 8).
	/// </summary>
	[Original(0x004071E8)]
	public static void DrawTinted(uint model, uint record, INativeMemory memory, ICharacterFigureHost host)
	{
		uint flags = memory.ReadUInt32(RenderFlags);
		memory.WriteUInt32(SavedRenderFlags, flags);
		memory.WriteUInt32(SavedRenderStateA, memory.ReadUInt32(RenderStateA));
		memory.WriteUInt32(SavedRenderStateB, memory.ReadUInt32(RenderStateB));
		memory.WriteUInt32(RenderFlags, flags | 0x10);
		ReadOnlySpan<float> color =
		[
			1f,
			(float)((short)memory.ReadUInt16(record + 0x42) * (double)ColorScale),
			(float)((short)memory.ReadUInt16(record + 0x44) * (double)ColorScale),
			(float)((short)memory.ReadUInt16(record + 0x46) * (double)ColorScale),
		];
		host.SetMaterialColor(color);
		host.DrawModel(model);
		memory.WriteUInt32(RenderStateA, memory.ReadUInt32(SavedRenderStateA));
		memory.WriteUInt32(RenderStateB, memory.ReadUInt32(SavedRenderStateB));
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
	}

	/// <summary>Stores the scales 1, 8 and 1.5 at <c>0xA3ABC8..D0</c>.</summary>
	[Original(0x00407298)]
	public static void ResetScales(INativeMemory memory)
	{
		memory.WriteUInt32(Scales, 0x3F800000);
		memory.WriteUInt32(Scales + 4, 0x41000000);
		memory.WriteUInt32(Scales + 8, 0x3FC00000);
	}

	/// <summary>Creates the 0x440-byte motion archive, loads "charamakingmot.bml" into it and holds it at <c>0xA3ABE4</c>; returns it.</summary>
	[Original(0x004072B8)]
	public static uint CreateMotionArchive(INativeMemory memory, ICharacterFigureHost host)
	{
		uint archive = host.NewMemory(0x440);
		if (archive != 0)
			host.LoadMotionArchive(archive, 1, MotionArchiveNames, 0, 0, 0);
		memory.WriteUInt32(MotionArchiveHeld, archive);
		return archive;
	}

	/// <summary>Binds the motion table and the archive's +0x430 (+0xD8/+0xDC), sets the idle motion (+0xB8) and applies it as a preset.</summary>
	[Original(0x0040733C)]
	public static void ApplyIdleMotion(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		memory.WriteUInt32(instance + 0xD8, MotionTable);
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(memory.ReadUInt32(MotionArchiveHeld) + 0x430));
		int preset = PickMotion(instance, 0, memory);
		memory.WriteUInt16(instance + 0xB8, (ushort)preset);
		host.ApplyMotionPreset(instance, preset);
	}

	private static int PickMotion(uint instance, int first, INativeMemory memory)
	{
		if ((memory.ReadUInt32(instance + 0x154) & 2) == 0)
			return first;
		return (sbyte)memory.ReadByte(instance + 0x151) == 6 ? first + 2 : first + 1;
	}

	private static void PlaceInRow(uint instance, int variant, uint spacing, uint offset, uint turnStep, uint turnOffset, INativeMemory memory)
	{
		double x = (double)variant * BitConverter.UInt32BitsToSingle(spacing) + BitConverter.UInt32BitsToSingle(offset);
		double turn = ((double)variant * BitConverter.UInt32BitsToSingle(turnStep) + BitConverter.UInt32BitsToSingle(turnOffset)) * TurnUnits / FullCircle;
		memory.WriteUInt32(instance + 0x38, BitConverter.SingleToUInt32Bits((float)x));
		memory.WriteUInt32(instance + Yaw, (uint)FloatingPointMath.TruncateToInt32(turn));
		memory.WriteUInt32(instance + 0x3C, 0xC1200000);
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(instance + 0x40, 0xC2DC0000);
	}

	private static void ReleaseModel(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		uint model = memory.ReadUInt32(instance + Model);
		if (model == 0)
			return;
		host.DeleteModel(model, 1);
		memory.WriteUInt32(instance + Model, 0);
	}

	private static bool TakePendingState(uint instance, INativeMemory memory)
	{
		uint pending = memory.ReadUInt32(instance + PendingState);
		if (pending == 0)
			return false;
		memory.WriteUInt32(instance + PendingState, 0);
		memory.WriteUInt32(instance + State, pending - 1);
		return true;
	}

	private static void BuildModel(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		if (memory.ReadUInt32(instance + Mode) == 0)
		{
			uint player = host.GetPlayerRecord(0xFFFF) + 0x370;
			for (uint offset = 0; offset < 0x70; offset += 4)
				memory.WriteUInt32(instance + Record + offset, memory.ReadUInt32(player + offset));
			uint model = host.NewMemory(0x4CC);
			if (model != 0)
				host.ConstructModel(model, instance, instance + Record, 0);
			memory.WriteUInt32(instance + Model, model);
			memory.WriteUInt32(instance + Yaw, FacingYaw);
		}
		ApplyIdleMotion(instance, memory, host);
		memory.WriteUInt32(instance + State, 2);
	}

	private static void Cycle(uint instance, INativeMemory memory, ICharacterFigureHost host)
	{
		if (memory.ReadUInt32(instance + Spinning) == 1)
			memory.WriteUInt32(instance + Yaw, memory.ReadUInt32(instance + Yaw) - 0x100);
		uint counter = memory.ReadUInt32(instance + Counter) + 1;
		memory.WriteUInt32(instance + Counter, counter);
		switch (counter)
		{
			case 900:
			case 1800:
				SetSecondMotion(instance, memory);
				break;
			case 1350:
				SetThirdMotion(instance, memory);
				break;
			case 2250:
				SetIdleMotion(instance, memory);
				memory.WriteUInt32(instance + Counter, 0);
				break;
		}
		host.AnimatePlayer(instance);
	}
}
