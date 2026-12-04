using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the butterfly field object (<see cref="ButterflyObject"/>).</summary>
public interface IButterflyHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x00643720: finishes the butterfly's set-up after the constructor has copied the spawn record (thiscall).</summary>
	void FinishSetup(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in call order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Sine(uint angle);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the X axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms a vector by a matrix (matrix in <c>ecx</c>, source in <c>edx</c>, destination on the stack).</summary>
	void TransformVector(uint matrix, ReadOnlySpan<float> source, Span<float> destination);

	/// <summary>0x0082EB80: pops <paramref name="count"/> entries off the matrix stack (count in <c>ecx</c>).</summary>
	void PopMatrices(uint count);

	/// <summary>0x0082EBAC: adds the vector at <c>edx</c> to the vector at <c>ecx</c>, in place.</summary>
	void AddVector(uint vector, uint other);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawMotionModel(uint model, uint motion, uint frame);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the textures of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: motion <paramref name="index"/> of the archive (thiscall on the archive, one argument).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);
}

/// <summary>
/// The butterfly (bm_o_abe_butterfly.bml) field object, vtable <c>0x00B2F1B8</c>: it flutters around a bobbing hover height and drifts
/// along random headings in a small state machine (+0xB8) with a countdown (+0xB4).
/// </summary>
public static class ButterflyObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2F1B8;

	/// <summary>The size the factory allocates.</summary>
	public const int InstanceSize = 0xBC;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6FF8;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6FE8;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F338;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The matrix the wander steps transform their push with.</summary>
	public const uint WanderMatrix = 0x00A21740;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	private const uint HoverHeight = 0x94;
	private const uint Velocity = 0x9C;
	private const uint FlapPhase = 0xA8;
	private const uint FlapStrength = 0xAC;
	private const uint FlapRate = 0xB0;
	private const uint Timer = 0xB4;
	private const uint BobAngle = 0xB6;
	private const uint State = 0xB8;
	private const uint Gliding = 0xB9;
	private const uint TurnRight = 0xBA;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static readonly double BobScale = F(0x404CCCCD);
	private static readonly double RiseGain = 5.0;
	private static readonly double SinkGain = F(0xC0E00000);
	private static readonly double LiftFloor = F(0x3DCCCCCD);
	private static readonly double LiftCeiling = 4.0;
	private static readonly double StrengthScale = F(0x3C23D70A);
	private static readonly double StrengthBase = F(0x3E99999A);
	private static readonly double GlideStrengthBase = F(0x3EA3D70A);
	private static readonly double Two = 2.0;
	private static readonly double LiftScale = F(0x3CDD2F1B);
	private static readonly double LiftDamp = F(0x3DCCCCCD);
	private static readonly double Gravity = F(0xBCDD2F1B);
	private static readonly double GlideLiftScale = F(0xBF000000);
	private static readonly double PhaseLimit = 5.0;
	private static readonly double CeilingMargin = 12.0;
	private static readonly double FloorMargin = F(0xC0C00000);
	private static readonly double RandomRange = 32768.0;
	private static readonly double RestDamp = F(0x3F4CCCCD);
	private static readonly double GlideDamp = F(0x3F400000);
	private static readonly double HoverDamp = F(0x3F59999A);
	private static readonly double WanderDamp = F(0x3F3851EC);
	private static readonly double WanderKick = F(0x3AC49BA6);
	private static readonly double GlideWanderKick = F(0x3CCCCCCD);
	private static readonly double WanderForward = F(0x3D4CCCCD);
	private static readonly double MinusOne = -1.0;
	private static readonly double Half = 0.5;
	private static readonly double StopChance = F(0x3ECCCCCD);
	private static readonly double HeadingRange = 200.0;
	private static readonly double HoldBase = 50.0;
	private static readonly double FlyBase = 30.0;
	private static readonly double RestBase = 20.0;
	private static readonly double BobStepScale = 40.0;
	private static readonly double BobStepBase = 160.0;
	private static readonly uint SpinPitch = 0xFFFFE000;
	private static readonly uint DrawRange = 0x43C80000;
	private static readonly uint DrawHeight = 0x41A00000;

	/// <summary>
	/// The 0x00642DB0 update (vtable slot 1): bobs the target height on a sine of the angle at +0xB6, adjusts the flap rate, strength and
	/// phase and the vertical speed toward it, damps or randomly kicks the horizontal speed by state, moves the position by the speed and
	/// keeps its height between 6 below and 12 above the target. Then counts down the timer at +0xB4 (picking the next state and timer at
	/// zero) and advances the bob angle by a random step.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642DB0)]
	public static void Update(uint instance, INativeMemory memory, IButterflyHost host)
	{
		float sine = host.Sine(unchecked((uint)(int)(short)memory.ReadUInt16(instance + BobAngle)));
		float target = (float)((double)sine * BobScale + ReadSingle(memory, instance + HoverHeight));
		bool gliding = memory.ReadByte(instance + Gliding) != 0;
		if (!gliding)
			Flap(instance, memory, target);
		else
			gliding = Glide(instance, memory, target);

		switch (memory.ReadByte(instance + State))
		{
			case 0:
				Damp(instance, memory, RestDamp);
				break;
			case 1:
				if (gliding)
					Damp(instance, memory, HoverDamp);
				else
					Wander(instance, memory, host, WanderKick, WanderDamp);
				break;
			case 2:
				Turn(instance, memory, host);
				if (memory.ReadByte(instance + Gliding) != 0)
					Damp(instance, memory, GlideDamp);
				else
					Wander(instance, memory, host, GlideWanderKick, HoverDamp);
				break;
		}

		host.AddVector(instance + 0x38, instance + Velocity);
		KeepWithinTarget(instance, memory, target);

		short timer = unchecked((short)memory.ReadUInt16(instance + Timer));
		if (timer != 0)
			memory.WriteUInt16(instance + Timer, unchecked((ushort)(timer - 1)));
		else
			ChooseNextState(instance, memory, host);

		int step = host.Rand();
		long bob = FloatingPointMath.TruncateToInt64((double)step / RandomRange * BobStepScale + BobStepBase);
		memory.WriteUInt16(instance + BobAngle, unchecked((ushort)(memory.ReadUInt16(instance + BobAngle) + (ushort)bob)));
	}

	/// <summary>
	/// The 0x00643504 draw (vtable slot 2): when the draw check (slot 9, with the arguments 400.0 and 20.0) passes, binds the textures of
	/// archive entry 0 and runs <see cref="DrawBody"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00643504)]
	public static void Draw(uint instance, INativeMemory memory, IButterflyHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [DrawRange, DrawHeight]) == 0)
			return;
		host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		DrawBody(instance, memory, host);
	}

	/// <summary>
	/// The 0x0064353C body draw: translates to the position, turns by the yaw at +0x60 and tilts by -0x2000 around X, then draws entry 0 of
	/// the archive posed by its motion 0 at the frame at +0xA8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064353C)]
	public static void DrawBody(uint instance, INativeMemory memory, IButterflyHost host)
	{
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.RotateMatrixX(0, SpinPitch);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint model = host.GetArchiveModel(archive, 0);
		uint motion = host.GetArchiveMotion(archive, 0);
		host.DrawMotionModel(model, motion, memory.ReadUInt32(instance + FlapPhase));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00643598 factory (cdecl, one argument): allocates <see cref="InstanceSize"/> bytes and, when that works, runs
	/// <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00643598)]
	public static uint Create(uint spawn, INativeMemory memory, IButterflyHost host)
	{
		uint block = host.Allocate(InstanceSize);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00643614 constructor (thiscall, two arguments, ret 8): runs the field entity constructor with the parent, stores the vtable and
	/// type name, copies the position (+0x38) and the fields +0x5C..+0x70 from the spawn record and runs the set-up step. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00643614)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IButterflyHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(spawn + 0xC));
		memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(spawn + 0x10));
		memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(spawn + 0x14));
		memory.WriteUInt32(instance + 0x5C, memory.ReadUInt32(spawn + 0x18));
		memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(spawn + 0x1C));
		memory.WriteUInt32(instance + 0x64, memory.ReadUInt32(spawn + 0x20));
		memory.WriteUInt32(instance + 0x68, memory.ReadUInt32(spawn + 0x24));
		memory.WriteUInt32(instance + 0x6C, memory.ReadUInt32(spawn + 0x28));
		memory.WriteUInt32(instance + 0x70, memory.ReadUInt32(spawn + 0x2C));
		host.FinishSetup(instance);
		return instance;
	}

	/// <summary>The 0x0064367C release: deletes the archive in <see cref="ArchiveGlobal"/> (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064367C)]
	public static void ReleaseArchive(INativeMemory memory, IButterflyHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x0064369C loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> when the allocation worked
	/// and stores it (or zero) in <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064369C)]
	public static void Load(INativeMemory memory, IButterflyHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}

	/// <summary>The flapping climb: the flap rate follows five times the gap to the target, within 0.1 and 4.0; the vertical speed and strength follow it and the phase advances, restarting at 0 above 5.0.</summary>
	private static void Flap(uint instance, INativeMemory memory, float target)
	{
		double lift = ClampLift(instance, memory, ((double)target - ReadSingle(memory, instance + 0x3C)) * RiseGain);
		double strength = lift * StrengthScale * Two + StrengthBase;
		double speed = lift * LiftScale * LiftDamp + ReadSingle(memory, instance + Velocity + 4) + Gravity;
		WriteSingle(memory, instance + FlapStrength, (float)strength);
		WriteSingle(memory, instance + Velocity + 4, (float)speed);
		double phase = ReadSingle(memory, instance + FlapPhase) + strength;
		if (phase > PhaseLimit)
			memory.WriteUInt32(instance + FlapPhase, 0);
		else
			WriteSingle(memory, instance + FlapPhase, (float)phase);
	}

	/// <summary>The gliding sink: like <see cref="Flap"/> but driven by seven times the gap below the target; returns false (clearing the flag at +0xB9) once the phase passes 5.0.</summary>
	private static bool Glide(uint instance, INativeMemory memory, float target)
	{
		double lift = ClampLift(instance, memory, ((double)target - ReadSingle(memory, instance + 0x3C)) * SinkGain);
		double strength = LiftDamp * lift * Two + GlideStrengthBase;
		double speed = lift * LiftScale * GlideLiftScale + ReadSingle(memory, instance + Velocity + 4) + Gravity;
		WriteSingle(memory, instance + FlapStrength, (float)strength);
		WriteSingle(memory, instance + Velocity + 4, (float)speed);
		double phase = strength + ReadSingle(memory, instance + FlapPhase);
		if (phase > PhaseLimit)
		{
			memory.WriteUInt32(instance + FlapPhase, 0);
			memory.WriteByte(instance + Gliding, 0);
			return false;
		}
		WriteSingle(memory, instance + FlapPhase, (float)phase);
		return true;
	}

	/// <summary>Clamps the lift to 0.1..4.0 (a lift below 0.1 or NaN gives 0.1), stores it as the flap rate and returns it unrounded.</summary>
	private static double ClampLift(uint instance, INativeMemory memory, double lift)
	{
		if (!(lift >= LiftFloor))
		{
			memory.WriteUInt32(instance + FlapRate, 0x3DCCCCCD);
			return LiftFloor;
		}
		double clamped = LiftCeiling > lift ? lift : LiftCeiling;
		WriteSingle(memory, instance + FlapRate, (float)clamped);
		return clamped;
	}

	/// <summary>Scales the horizontal speed (+0x9C and +0xA4) by <paramref name="factor"/>.</summary>
	private static void Damp(uint instance, INativeMemory memory, double factor)
	{
		WriteSingle(memory, instance + Velocity, (float)(ReadSingle(memory, instance + Velocity) * factor));
		WriteSingle(memory, instance + Velocity + 8, (float)(ReadSingle(memory, instance + Velocity + 8) * factor));
	}

	/// <summary>Adds a random push, turned by the yaw at +0x60, to the horizontal speed and damps the result.</summary>
	private static void Wander(uint instance, INativeMemory memory, IButterflyHost host, double kick, double damping)
	{
		int first = host.Rand();
		float x = (float)((((double)first / RandomRange * Two + MinusOne) * kick) * Two);
		int second = host.Rand();
		float z = (float)((double)second / RandomRange * kick * Two + WanderForward);
		Span<float> push = [x, 0.0f, z];
		Span<float> turned = stackalloc float[3];
		host.LoadMatrix(WanderMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.TransformVector(0, push, turned);
		host.PopMatrices(1);
		double newX = (double)turned[0] + ReadSingle(memory, instance + Velocity);
		double newZ = (double)turned[2] + ReadSingle(memory, instance + Velocity + 8);
		WriteSingle(memory, instance + Velocity, (float)(newX * damping));
		WriteSingle(memory, instance + Velocity + 8, (float)(newZ * damping));
	}

	/// <summary>Turns the yaw at +0x60 by a random amount of up to 200 (down to -200 when the flag at +0xBA is set).</summary>
	private static void Turn(uint instance, INativeMemory memory, IButterflyHost host)
	{
		int roll = host.Rand();
		double range = memory.ReadByte(instance + TurnRight) == 0 ? HeadingRange : -HeadingRange;
		double yaw = (double)unchecked((int)memory.ReadUInt32(instance + 0x60)) + (range + (double)roll / RandomRange * range);
		memory.WriteUInt32(instance + 0x60, unchecked((uint)FloatingPointMath.TruncateToInt32(yaw)));
	}

	/// <summary>Keeps the height at +0x3C between the target minus 6 and the target plus 12 (a height above the range is set to the top; one below it, to the bottom).</summary>
	private static void KeepWithinTarget(uint instance, INativeMemory memory, float target)
	{
		double height = ReadSingle(memory, instance + 0x3C);
		double top = CeilingMargin + target;
		if (height > top)
		{
			WriteSingle(memory, instance + 0x3C, (float)top);
			return;
		}
		double bottom = (double)target + FloorMargin;
		WriteSingle(memory, instance + 0x3C, bottom > height ? (float)bottom : (float)height);
	}

	/// <summary>Stores a countdown of <paramref name="start"/> plus <paramref name="roll"/> over 32768 times <paramref name="scale"/> (truncated) as the word at +0xB4.</summary>
	private static void SetTimer(uint instance, INativeMemory memory, double start, int roll, double scale) =>
		memory.WriteUInt16(instance + Timer, unchecked((ushort)FloatingPointMath.TruncateToInt32(start + (double)roll / RandomRange * scale)));

	/// <summary>Picks the next state when the countdown has run out: state 0 goes to 1; states 1 and 2 go to the turn state (2), back to rest (0, from 1) or to 1 (from 2), each with a fresh countdown.</summary>
	private static void ChooseNextState(uint instance, INativeMemory memory, IButterflyHost host)
	{
		switch (memory.ReadByte(instance + State))
		{
			case 0:
				memory.WriteByte(instance + State, 1);
				SetTimer(instance, memory, RestBase, host.Rand(), RestBase * Two);
				break;
			case 1:
				if ((double)host.Rand() / RandomRange < Half)
					EnterTurnState(instance, memory, host);
				else
				{
					memory.WriteByte(instance + State, 0);
					SetTimer(instance, memory, FlyBase, host.Rand(), FlyBase);
				}
				break;
			case 2:
				if ((double)host.Rand() / RandomRange < StopChance)
					EnterTurnState(instance, memory, host);
				else
				{
					memory.WriteByte(instance + State, 1);
					SetTimer(instance, memory, FlyBase, host.Rand(), FlyBase * Two);
				}
				break;
		}
	}

	/// <summary>Sets state 2 with a countdown of 50 plus up to 50 and picks the turn direction from a coin flip.</summary>
	private static void EnterTurnState(uint instance, INativeMemory memory, IButterflyHost host)
	{
		memory.WriteByte(instance + State, 2);
		SetTimer(instance, memory, HoldBase, host.Rand(), HoldBase);
		memory.WriteByte(instance + TurnRight, (double)host.Rand() / RandomRange < Half ? (byte)0 : (byte)1);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
