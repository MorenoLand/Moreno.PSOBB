using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the mekatombo field object (<see cref="MekatomboObject"/>).</summary>
public interface IMekatomboHost : INativeObjectHost
{
	/// <summary>0x00622F58: the destructor of the mekatombo's parent class (thiscall).</summary>
	void DestroyParent(uint instance);

	/// <summary>0x00623690: the constructor of the mekatombo's parent class (thiscall, no stack arguments).</summary>
	void ConstructParent(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Sine(uint angle);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x0061347C: steps the frame counter of the animated map object (thiscall).</summary>
	void StepFrame(uint instance);

	/// <summary>0x006239EC: advances the idle turn machine (thiscall).</summary>
	void StepTurn(uint instance);

	/// <summary>0x0062333C: the state 0 behavior (thiscall).</summary>
	void StepState0(uint instance);

	/// <summary>0x006232B0: the state 1 behavior (thiscall).</summary>
	void StepState1(uint instance);

	/// <summary>0x00623070: the state 2 behavior (thiscall).</summary>
	void StepState2(uint instance);

	/// <summary>0x00623028: the state 3 behavior (thiscall).</summary>
	void StepState3(uint instance);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00830B74: translates a matrix by three floats given as raw dwords (matrix in <c>ecx</c>, three stack arguments).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082FAC4: installs the per-node callback of the posed model drawing (callback in <c>ecx</c>, zero removes it).</summary>
	void SetNodeCallback(uint callback);

	/// <summary>0x0083BD00: draws a model tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, frame on the stack).</summary>
	void DrawPosedModel(uint root, uint motion, uint frame);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x0060895C: inserts a motion test entry (cdecl, six arguments); the motion record is passed by address.</summary>
	void AddMotionEntry(uint id, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion);
}

/// <summary>
/// The mekatombo (bm_fs_obj_mekatombo.bml) field object, vtable <c>0x00B282D8</c>: a model that bobs on a sine of its
/// phase while an idle turn machine (state at +0x100) and a five state behavior (state at +0xAC) steer it.
/// </summary>
public static class MekatomboObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B282D8;

	/// <summary>The global holding the type name pointer the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C567C;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C566C;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8ECE4;

	/// <summary>The global holding the draw callback's call counter.</summary>
	public const uint CallbackCounter = 0x00A8ECEC;

	/// <summary>The global holding the angle the draw callback rotates by.</summary>
	public const uint CallbackAngle = 0x00A8ECE8;

	/// <summary>The global holding the half swing limit (9102 / 3.75).</summary>
	public const uint HalfSwingLimit = 0x00A8ECD4;

	/// <summary>The global holding the 3.75 divisor.</summary>
	public const uint HalfSwingDivisor = 0x00A8ECD8;

	/// <summary>The global holding the 30.0 divisor.</summary>
	public const uint SpinDivisor = 0x00A8ECDC;

	/// <summary>The global holding the spin limit (65536 * 360 / 30 / 360).</summary>
	public const uint SpinLimit = 0x00A8ECE0;

	/// <summary>The callback the draw installs while it draws the posed model.</summary>
	public const uint DrawCallback = 0x00623934;

	/// <summary>The offset of the position vector.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model root.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the angle word.</summary>
	public const int AngleOffset = 0x60;

	/// <summary>The offset of the first spawn parameter (bobbing amplitude, tenths over one).</summary>
	public const int AmplitudeParameterOffset = 0x84;

	/// <summary>The offset of the second spawn parameter (bobbing rate, tenths over one).</summary>
	public const int RateParameterOffset = 0x88;

	/// <summary>The offset of the behavior state (0 to 3).</summary>
	public const int StateOffset = 0xAC;

	/// <summary>The offset of the float frame.</summary>
	public const int FrameOffset = 0xB0;

	/// <summary>The offset of the float last frame.</summary>
	public const int LastFrameOffset = 0xB4;

	/// <summary>The offset of the float frame speed.</summary>
	public const int SpeedOffset = 0xB8;

	/// <summary>The offset of the motion pointer.</summary>
	public const int MotionOffset = 0xBC;

	/// <summary>The offset of the float draw range.</summary>
	public const int DrawRangeOffset = 0xC0;

	/// <summary>The offset of the draw height argument.</summary>
	public const int DrawHeightOffset = 0xC4;

	/// <summary>The offset of the float bobbing amplitude.</summary>
	public const int AmplitudeOffset = 0xEC;

	/// <summary>The offset of the float bobbing height.</summary>
	public const int HeightOffset = 0xF0;

	/// <summary>The offset of the float bobbing rate.</summary>
	public const int RateOffset = 0xF4;

	/// <summary>The offset of the phase step.</summary>
	public const int PhaseStepOffset = 0xF8;

	/// <summary>The offset of the phase.</summary>
	public const int PhaseOffset = 0xFC;

	/// <summary>The offset of the idle turn state word.</summary>
	public const int TurnStateOffset = 0x100;

	/// <summary>The offset of the idle turn cycle word.</summary>
	public const int TurnCycleOffset = 0x102;

	/// <summary>The offset of the accumulated idle turn angle.</summary>
	public const int TurnAngleOffset = 0x104;

	/// <summary>The vtable slot the update calls when the game is paused.</summary>
	public const uint PausedSlot = 0x30;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The 0x006238C0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006238C0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMekatomboHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006238E4 destructor: stores <see cref="Vtable"/> and runs the parent destructor (0x00622F58).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006238E4)]
	public static void Destroy(uint instance, INativeMemory memory, IMekatomboHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyParent(instance);
	}

	/// <summary>
	/// The 0x00623934 node callback of the posed draw: on its seventh call (counter 6) it rotates the matrix by the angle
	/// in 0x00A8ECE8; it then counts the call.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00623934)]
	public static void NodeCallback(INativeMemory memory, IMekatomboHost host)
	{
		if (memory.ReadUInt32(CallbackCounter) == 6)
			host.RotateMatrixY(0, memory.ReadUInt32(CallbackAngle));
		memory.WriteUInt32(CallbackCounter, memory.ReadUInt32(CallbackCounter) + 1);
	}

	/// <summary>
	/// The 0x0062395C update (vtable slot 1): advances the phase by its step and sets the height to the sine of the phase
	/// times the amplitude. Paused (0x004F7C84 returns 1) it then calls vtable slot 12; otherwise it steps the frame
	/// (0x0061347C) and runs the handlers of the state at +0xAC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062395C)]
	public static void Update(uint instance, INativeMemory memory, IMekatomboHost host)
	{
		uint phase = unchecked(memory.ReadUInt32(instance + PhaseOffset) + memory.ReadUInt32(instance + PhaseStepOffset));
		memory.WriteUInt32(instance + PhaseOffset, phase);
		float sine = host.Sine(phase);
		WriteSingle(memory, instance + HeightOffset, (float)((double)sine * ReadSingle(memory, instance + AmplitudeOffset)));
		if (host.IsPaused() == 1)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x30), []);
			return;
		}
		host.StepFrame(instance);
		switch (memory.ReadUInt32(instance + StateOffset))
		{
			case 0:
				host.StepTurn(instance);
				host.StepState0(instance);
				break;
			case 1:
				host.StepState1(instance);
				break;
			case 2:
				host.StepTurn(instance);
				host.StepState2(instance);
				break;
			case 3:
				host.StepState3(instance);
				break;
		}
	}

	/// <summary>
	/// The 0x00623C64 draw (vtable slot 2): when the draw check (slot 9, range and height) passes, draws the posed model
	/// at the position lifted by the bobbing height, turned by the angle (less the idle turn angle in turn states 3 and 4).
	/// The node callback (<see cref="NodeCallback"/>) is installed around the model draw.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00623C64)]
	public static void Draw(uint instance, INativeMemory memory, IMekatomboHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + DrawRangeOffset);
		uint height = memory.ReadUInt32(instance + DrawHeightOffset);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [range, height]) == 0)
			return;
		host.PushMatrix();
		host.TranslateMatrix(0, 0, memory.ReadUInt32(instance + HeightOffset), 0);
		host.TranslateByVector(instance + PositionOffset);
		short turnState = unchecked((short)memory.ReadUInt16(instance + TurnStateOffset));
		uint angle = memory.ReadUInt32(instance + AngleOffset);
		if (turnState >= 3 && turnState <= 4)
			angle = unchecked(angle - memory.ReadUInt32(instance + TurnAngleOffset));
		host.RotateMatrixY(0, angle);
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		uint turnAngle = memory.ReadUInt32(instance + TurnAngleOffset);
		memory.WriteUInt32(CallbackCounter, 0);
		memory.WriteUInt32(CallbackAngle, turnAngle);
		host.SetNodeCallback(DrawCallback);
		host.DrawPosedModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), memory.ReadUInt32(instance + FrameOffset));
		host.SetNodeCallback(0);
		host.PopMatrix();
	}

	/// <summary>The 0x00623D18 release: deletes the archive in 0x00A8ECE4 (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00623D18)]
	public static void ReleaseArchive(INativeMemory memory, IMekatomboHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x00623DB0 constructor (thiscall, one argument): runs the parent constructor (0x00623690), stores the vtable and
	/// type name, calls vtable slot 5 with <paramref name="argument"/>, takes the model root, texture list and motion from
	/// the archive, derives the bobbing amplitude, rate and phase step from the two spawn parameters and starts the phase
	/// at a random angle. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00623DB0)]
	public static uint Construct(uint instance, uint argument, INativeMemory memory, IMekatomboHost host)
	{
		host.ConstructParent(instance);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + 0x14), [argument]);

		double amplitude = (double)unchecked((int)memory.ReadUInt32(instance + AmplitudeParameterOffset)) * 0.1f + 1.0f;
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint modelRecord = memory.ReadUInt32(archive + 0x42C);
		uint model = memory.ReadUInt32(modelRecord + 8);
		memory.WriteUInt32(instance + ModelOffset, model);
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(modelRecord + 0xC));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint frames = memory.ReadUInt32(motion + 4);
		double lastFrame = (double)unchecked((int)frames) + (frames >> 31 != 0 ? 4294967296.0f : 0.0f) + -1.0f;
		memory.WriteUInt32(instance + SpeedOffset, 0x3F800000);
		WriteSingle(memory, instance + LastFrameOffset, (float)lastFrame);
		memory.WriteUInt32(instance + DrawRangeOffset, 0x43FA0000);
		uint drawHeight = memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14);
		WriteSingle(memory, instance + RateOffset, (float)amplitude);
		double rate = 360.0f / (30.0f / amplitude) * 65536.0f / 360.0f;
		memory.WriteUInt32(instance + StateOffset, 0);
		memory.WriteUInt32(instance + DrawHeightOffset, drawHeight);
		memory.WriteUInt32(instance + PhaseStepOffset, unchecked((uint)FloatingPointMath.TruncateToInt32(rate)));

		int roll = host.Rand();
		double bob = (double)unchecked((int)memory.ReadUInt32(instance + RateParameterOffset)) * 0.1f + 1.0f;
		WriteSingle(memory, instance + AmplitudeOffset, (float)bob);
		int phase = FloatingPointMath.TruncateToInt32((double)roll / 32768.0f * 360.0f * 65536.0f / 360.0f);
		memory.WriteUInt32(instance + PhaseOffset, unchecked((uint)phase));
		float sine = host.Sine(unchecked((uint)phase));
		WriteSingle(memory, instance + HeightOffset, (float)((double)sine * ReadSingle(memory, instance + AmplitudeOffset)));
		memory.WriteUInt16(instance + TurnStateOffset, 0);
		memory.WriteUInt16(instance + TurnCycleOffset, 0);
		memory.WriteUInt32(instance + TurnAngleOffset, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00623F70 constant setup: stores 3.75, 30.0 and the two limits 9102 / 3.75 and 65536 * (360 / 30) / 360 (both
	/// truncated) in the globals the idle turn machine reads.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00623F70)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(HalfSwingDivisor, 0x40700000);
		memory.WriteUInt32(HalfSwingLimit, unchecked((uint)FloatingPointMath.TruncateToInt32(9102.0 / 3.75)));
		memory.WriteUInt32(SpinDivisor, 0x41F00000);
		memory.WriteUInt32(SpinLimit, unchecked((uint)FloatingPointMath.TruncateToInt32(360.0 / 30.0 * 65536.0 / 360.0)));
	}

	/// <summary>
	/// The 0x00623FEC loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/>, stores it
	/// in <see cref="ArchiveGlobal"/> (zero when the allocation failed) and registers the motion test entry 0x38 with the
	/// model and textures of the archive's first record.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00623FEC)]
	public static void Load(INativeMemory memory, IMekatomboHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(CallbackCounter, 0);
		memory.WriteUInt32(CallbackAngle, 0);
		Span<byte> motion = stackalloc byte[14];
		BitConverter.TryWriteBytes(motion, memory.ReadUInt32(archive + 0x430));
		BitConverter.TryWriteBytes(motion[4..], 0x009C564Cu);
		BitConverter.TryWriteBytes(motion[8..], (ushort)0);
		BitConverter.TryWriteBytes(motion[10..], (ushort)0);
		BitConverter.TryWriteBytes(motion[12..], (ushort)1);
		uint record = memory.ReadUInt32(archive + 0x42C);
		host.AddMotionEntry(0x38, memory.ReadUInt32(record + 8), memory.ReadUInt32(record + 0xC), 0x40400000, 0x41700000, motion);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
