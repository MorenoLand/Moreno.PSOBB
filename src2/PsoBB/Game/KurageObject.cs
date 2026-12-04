using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the jellyfish field object (<see cref="KurageObject"/>).</summary>
public interface IKurageHost : INativeObjectHost
{
	/// <summary>0x006131F4: the destructor of the jellyfish's parent class (thiscall).</summary>
	void DestroyParent(uint instance);

	/// <summary>0x006132E4: the constructor of the jellyfish's parent class (thiscall, one argument).</summary>
	void ConstructParent(uint instance, uint argument);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns 1.</summary>
	int IsPaused();

	/// <summary>0x004FBF00: whether the object is the one picked in the debug view (cdecl, one argument; 1 when it is).</summary>
	int IsDebugSelected(uint instance);

	/// <summary>0x0061CDB0: the one byte no-op the debug view reports a range through (cdecl, two arguments).</summary>
	void ReportRange(uint id, uint label);

	/// <summary>0x0061347C: steps the frame counter of the animated map object (thiscall).</summary>
	void StepFrame(uint instance);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	int IsActorWithin(uint instance, float squaredRange);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Sine(uint angle);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082F9C4: subtracts the vector at <c>edx</c> from the vector at <c>ecx</c>, in place.</summary>
	void SubtractVector(Span<float> vector, uint other);

	/// <summary>0x0082EBAC: adds the vector at <c>edx</c> to the vector at <c>ecx</c>, in place.</summary>
	void AddVector(uint vector, uint other);

	/// <summary>0x0082DF08: the length of the vector in <c>ecx</c>, returned in st0.</summary>
	float VectorLength(ReadOnlySpan<float> vector);

	/// <summary>0x00836208: the distance between two points (cdecl, two pointers), returned in st0.</summary>
	float Distance(uint first, uint second);

	/// <summary>0x007A8C74: turns an angle toward a target by at most a step (cdecl, three arguments).</summary>
	uint StepAngle(uint current, uint target, uint step);

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082DF5C: rotates a matrix by three angles (matrix in <c>ecx</c>, first angle in <c>edx</c>, two stack arguments).</summary>
	void RotateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082EAB8: transforms a vector by a matrix (matrix in <c>ecx</c>, source in <c>edx</c>, destination on the stack).</summary>
	void TransformVector(uint matrix, ReadOnlySpan<float> source, Span<float> destination);

	/// <summary>0x0082EB80: pops <paramref name="count"/> entries off the matrix stack (count in <c>ecx</c>).</summary>
	void PopMatrices(uint count);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D710: sets the diffuse color record (cdecl, one pointer argument to four floats).</summary>
	void SetColor(uint color);

	/// <summary>0x008304E0: draws a model posed by two motions at a frame (cdecl, model, first motion, second motion, raw float frame).</summary>
	void DrawBlendedModel(uint model, uint motion, uint secondMotion, uint frame);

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
/// The jellyfish (bm_fs_obj_kurage.bml) field object, vtable <c>0x00B29F40</c>: it bobs and drifts around its spawn point
/// (behavior state at +0x100), turns back when it strays too far and flees when an actor comes close.
/// </summary>
public static class KurageObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B29F40;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5F94;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C5F84;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE70;

	/// <summary>The matrix the wander steps transform their velocity with.</summary>
	public const uint WanderMatrix = 0x00A21740;

	/// <summary>The default diffuse color record restored after the draw.</summary>
	public const uint DefaultColor = 0x009FF9B0;

	/// <summary>The global holding the render flags.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The global the draw saves the render flags in.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The offset of the position vector.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the previous position vector.</summary>
	public const int PreviousPositionOffset = 0x44;

	private const uint SpawnSlot = 0x14;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static readonly float BobScale = F(0x404CCCCD);
	private static readonly float SpeedFloor = F(0x3DCCCCCD);
	private static readonly float SpeedCeiling = F(0x40800000);
	private static readonly float Five = F(0x40A00000);
	private static readonly float Two = F(0x40000000);
	private static readonly float MinusOne = F(0xBF800000);
	private static readonly float RiseScale = F(0x3C23D70A);
	private static readonly float RiseOffset = F(0x3E99999A);
	private static readonly float HeldRiseOffset = F(0x3EA3D70A);
	private static readonly float FloatScale = F(0x3CDD2F1B);
	private static readonly float FloatOffset = F(0xBCDD2F1B);
	private static readonly float HeldSpeedScale = F(0xC0E00000);
	private static readonly float HeldFloatScale = F(0xBF000000);
	private static readonly float TurnStep = F(0x43480000);
	private static readonly float TurnStepBack = F(0xC3480000);
	private static readonly float RandomRange = F(0x47000000);
	private static readonly float HeldSlowdown = F(0x3F400000);
	private static readonly float FastWanderSpread = F(0x3AC49BA6);
	private static readonly float SlowWanderSpread = F(0x3CCCCCCD);
	private static readonly float WanderOffset = F(0x3D4CCCCD);
	private static readonly float FastDamping = F(0x3F3851EC);
	private static readonly float SlowDamping = F(0x3F59999A);
	private static readonly float IdleDamping = F(0x3F4CCCCD);
	private static readonly float CeilingMargin = F(0x41400000);
	private static readonly float FloorMargin = F(0xC0C00000);
	private static readonly float FadeStep = F(0xBC23D70A);
	private static readonly float StartChance = F(0x3F000000);
	private static readonly float LongRestChance = F(0x3ECCCCCD);
	private static readonly float CycleChance = F(0x3F000000);
	private static readonly float RestBase = F(0x42480000);
	private static readonly float RestShort = F(0x41F00000);
	private static readonly float RestStart = F(0x41A00000);
	private static readonly float PhaseStepScale = F(0x42200000);
	private static readonly float PhaseStepBase = F(0x43200000);
	private static readonly float HeadingScale = F(0x45BB8000);
	private static readonly float HeadingScaleBack = F(0xC5BB8000);
	private static readonly float TwoToThe32 = F(0x4F800000);

	/// <summary>The 0x0062C11C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062C11C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IKurageHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0062C140 destructor: stores <see cref="Vtable"/> and runs the parent destructor (0x006131F4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062C140)]
	public static void Destroy(uint instance, INativeMemory memory, IKurageHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyParent(instance);
	}

	/// <summary>The 0x0062C190 release: deletes the archive in 0x00A8EE70 (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062C190)]
	public static void ReleaseArchive(INativeMemory memory, IKurageHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x0062C22C constructor (thiscall, two arguments): runs the parent constructor with <paramref name="argument"/>, stores
	/// the vtable and type name, calls vtable slot 5 with <paramref name="spawn"/>, takes the model, textures and both motions from
	/// the archive, derives the last frame, sets the draw range and height and resets the behavior (<see cref="ResetState"/>).
	/// Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument of the parent constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062C22C)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IKurageHost host)
	{
		host.ConstructParent(instance, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(archive, 0));
		memory.WriteUInt32(instance + 0xBC, host.GetArchiveMotion(archive, 0));
		memory.WriteUInt32(instance + 0xC8, host.GetArchiveMotion(archive, 1));
		memory.WriteUInt32(instance + 0xB8, 0x3F000000);
		uint motion = memory.ReadUInt32(instance + 0xBC);
		uint frames = memory.ReadUInt32(motion + 4);
		double lastFrame = (double)unchecked((int)frames) + (frames >> 31 != 0 ? TwoToThe32 : 0.0f) + MinusOne;
		memory.WriteUInt32(instance + 0xC0, 0x43FA0000);
		WriteSingle(memory, instance + 0xB4, (float)lastFrame);
		memory.WriteUInt32(instance + 0xC4, 0x42C80000);
		ResetState(instance, memory);
		return instance;
	}

	/// <summary>
	/// The 0x0062C330 draw (vtable slot 2): when the draw check (slot 9, range and height) passes, draws the model with both
	/// motions at the position, rotated by the three angles. In state 4 it fades the color alpha down (falling back to state 3 once
	/// it runs out); otherwise it restores an alpha of one when an actor is within the squared range at +0x70.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062C330)]
	public static void Draw(uint instance, INativeMemory memory, IKurageHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint range = memory.ReadUInt32(instance + 0xC0);
		uint height = memory.ReadUInt32(instance + 0xC4);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [range, height]) == 0)
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + PositionOffset);
		host.RotateMatrix(0, memory.ReadUInt32(instance + 0x5C), memory.ReadUInt32(instance + 0x60), memory.ReadUInt32(instance + 0x64));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		if (memory.ReadByte(instance + 0x100) == 4)
		{
			uint flags = memory.ReadUInt32(RenderFlags);
			double alpha = ReadSingle(memory, instance + 0x104);
			memory.WriteUInt32(SavedRenderFlags, flags);
			memory.WriteUInt32(RenderFlags, flags | 0x10);
			if (alpha >= 0.0)
				WriteSingle(memory, instance + 0x104, (float)(alpha + FadeStep));
			else
				memory.WriteByte(instance + 0x100, 3);
		}
		else
		{
			float squaredRange = (float)((double)ReadSingle(memory, instance + 0x70) * ReadSingle(memory, instance + 0x70));
			if (host.IsActorWithin(instance, squaredRange) == 0 && !(ReadSingle(memory, instance + 0x104) >= 0.0f))
				memory.WriteUInt32(instance + 0x104, 0x3F800000);
			uint flags = memory.ReadUInt32(RenderFlags);
			memory.WriteUInt32(SavedRenderFlags, flags);
			memory.WriteUInt32(RenderFlags, flags | 0x10);
		}
		host.SetColor(instance + 0x104);
		host.DrawBlendedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xC8), memory.ReadUInt32(instance + 0xB0));
		host.SetColor(DefaultColor);
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0062C448 update (vtable slot 1): remembers the position, then (unless paused) steps the frame, bobs the height toward
	/// a sine of the phase, runs the movement of the state at +0x100, applies the velocity, keeps the height inside its band and
	/// runs the state transitions when the timer at +0xFC has run out. It then runs the three follow-up checks
	/// (<see cref="TurnBackWhenFar"/>, <see cref="FleeWhenActorNear"/>, <see cref="TurnToHeading"/>) and advances the phase by a random step.
	/// Paused it only runs <see cref="ReportRangesWhenSelected"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062C448)]
	public static void Update(uint instance, INativeMemory memory, IKurageHost host)
	{
		memory.WriteUInt32(instance + PreviousPositionOffset, memory.ReadUInt32(instance + PositionOffset));
		memory.WriteUInt32(instance + PreviousPositionOffset + 4, memory.ReadUInt32(instance + PositionOffset + 4));
		memory.WriteUInt32(instance + PreviousPositionOffset + 8, memory.ReadUInt32(instance + PositionOffset + 8));
		if (host.IsPaused() == 1)
		{
			ReportRangesWhenSelected(instance, host);
			return;
		}
		if (memory.ReadUInt32(instance + 0xBC) != 0)
			host.StepFrame(instance);
		float sine = host.Sine(unchecked((uint)(int)unchecked((short)memory.ReadUInt16(instance + 0xFE))));
		float bob = (float)((double)sine * BobScale + ReadSingle(memory, instance + 0xD0));
		byte held = memory.ReadByte(instance + 0x101);
		double y = ReadSingle(memory, instance + 0x3C);
		double gap = (double)bob - y;
		double speed = gap * (held == 0 ? Five : (double)HeldSpeedScale);
		double scaled;
		if (!(speed >= SpeedFloor))
		{
			scaled = SpeedFloor;
			memory.WriteUInt32(instance + 0xF8, 0x3DCCCCCD);
		}
		else
		{
			scaled = SpeedCeiling > speed ? speed : SpeedCeiling;
			WriteSingle(memory, instance + 0xF8, (float)scaled);
		}
		if (held == 0)
		{
			double rise = ((double)RiseScale * scaled) * Two + RiseOffset;
			double lift = scaled * FloatScale * SpeedFloor;
			double floatHeight = lift + ReadSingle(memory, instance + 0xDC) + FloatOffset;
			WriteSingle(memory, instance + 0xF4, (float)rise);
			WriteSingle(memory, instance + 0xDC, (float)floatHeight);
		}
		else
		{
			double rise = (double)SpeedFloor * scaled * Two + HeldRiseOffset;
			double lift = scaled * FloatScale * HeldFloatScale;
			double floatHeight = lift + ReadSingle(memory, instance + 0xDC) + FloatOffset;
			WriteSingle(memory, instance + 0xF4, (float)rise);
			WriteSingle(memory, instance + 0xDC, (float)floatHeight);
			double hold = rise + ReadSingle(memory, instance + 0xF0);
			if (!(hold > Five))
				WriteSingle(memory, instance + 0xF0, (float)hold);
			else
			{
				memory.WriteUInt32(instance + 0xF0, 0);
				memory.WriteByte(instance + 0x101, 0);
				held = 0;
			}
		}

		switch (memory.ReadByte(instance + 0x100))
		{
			case 0:
				Damp(instance, memory, IdleDamping);
				break;
			case 1:
				if (held != 0)
					Damp(instance, memory, SlowDamping);
				else
					Wander(instance, memory, host, FastWanderSpread, FastDamping);
				break;
			case 2:
				RollHeading(instance, memory, host, memory.ReadByte(instance + 0x102) == 0 ? TurnStep : TurnStepBack);
				if (memory.ReadByte(instance + 0x101) != 0)
					Damp(instance, memory, HeldSlowdown);
				else
					Wander(instance, memory, host, SlowWanderSpread, SlowDamping);
				break;
			case 3:
				{
					Span<float> toward = [ReadSingle(memory, instance + 0xE4), ReadSingle(memory, instance + 0xE8), ReadSingle(memory, instance + 0xEC)];
					host.SubtractVector(toward, instance + PositionOffset);
					host.VectorLength(toward);
					SetVelocity(instance, memory, toward);
					double distance = host.Distance(instance + 0xE4, instance + PositionOffset);
					if ((double)ReadSingle(memory, instance + 0x6C) / Five > distance)
						memory.WriteByte(instance + 0x100, 1);
					break;
				}
			case 4:
				{
					Span<float> away = [ReadSingle(memory, instance + 0x38), ReadSingle(memory, instance + 0x3C), ReadSingle(memory, instance + 0x40)];
					host.SubtractVector(away, instance + 0xE4);
					host.VectorLength(away);
					SetVelocity(instance, memory, away);
					break;
				}
		}

		host.AddVector(instance + PositionOffset, instance + 0xD8);
		double height = ReadSingle(memory, instance + 0x3C);
		double top = (double)bob + CeilingMargin;
		double settled;
		if (height > top)
		{
			settled = top;
			WriteSingle(memory, instance + 0x3C, (float)settled);
		}
		else
		{
			double bottom = (double)bob + FloorMargin;
			settled = bottom > height ? bottom : height;
			WriteSingle(memory, instance + 0x3C, (float)settled);
		}

		short timer = unchecked((short)memory.ReadUInt16(instance + 0xFC));
		if (timer != 0)
			memory.WriteUInt16(instance + 0xFC, unchecked((ushort)(timer - 1)));
		else
			Transition(instance, memory, host, (float)settled);

		TurnBackWhenFar(instance, memory, host);
		FleeWhenActorNear(instance, memory, host);
		TurnToHeading(instance, memory, host);
		int step = host.Rand();
		long phaseStep = FloatingPointMath.TruncateToInt64((double)step / RandomRange * PhaseStepScale + PhaseStepBase);
		memory.WriteUInt16(instance + 0xFE, unchecked((ushort)(memory.ReadUInt16(instance + 0xFE) + unchecked((ushort)phaseStep))));
	}

	/// <summary>The 0x0062CE8C check: when the target at +0xE4 is farther than the range at +0x6C from the position and the state is not 4, switches to state 3.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062CE8C)]
	public static void TurnBackWhenFar(uint instance, INativeMemory memory, IKurageHost host)
	{
		double distance = host.Distance(instance + 0xE4, instance + PositionOffset);
		if (distance > ReadSingle(memory, instance + 0x6C) && memory.ReadByte(instance + 0x100) != 4)
			memory.WriteByte(instance + 0x100, 3);
	}

	/// <summary>The 0x0062CEC0 check: switches to state 4 when an actor is within the squared range at +0x68.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062CEC0)]
	public static void FleeWhenActorNear(uint instance, INativeMemory memory, IKurageHost host)
	{
		float range = ReadSingle(memory, instance + 0x68);
		if (host.IsActorWithin(instance, (float)((double)range * range)) == 1)
			memory.WriteByte(instance + 0x100, 4);
	}

	/// <summary>
	/// The 0x0062CEE4 heading step: turns the angles at +0x5C and +0x64 toward the heading of the movement since the previous
	/// position (the z and x deltas scaled by 6000 and -6000), by at most 0x40 each.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062CEE4)]
	public static void TurnToHeading(uint instance, INativeMemory memory, IKurageHost host)
	{
		uint first = memory.ReadUInt32(instance + 0x5C);
		uint second = memory.ReadUInt32(instance + 0x64);
		int firstTarget = FloatingPointMath.TruncateToInt32(((double)ReadSingle(memory, instance + 0x40) - ReadSingle(memory, instance + 0x4C)) * HeadingScale);
		int secondTarget = FloatingPointMath.TruncateToInt32(((double)ReadSingle(memory, instance + 0x38) - ReadSingle(memory, instance + 0x44)) * HeadingScaleBack);
		memory.WriteUInt32(instance + 0x64, unchecked((uint)secondTarget));
		memory.WriteUInt32(instance + 0x5C, unchecked((uint)firstTarget));
		memory.WriteUInt32(instance + 0x5C, host.StepAngle(first, unchecked((uint)firstTarget), 0x40));
		memory.WriteUInt32(instance + 0x64, host.StepAngle(second, memory.ReadUInt32(instance + 0x64), 0x40));
	}

	/// <summary>The 0x0062CF68 debug report: when the debug view has this object picked (0x004FBF00), reports its three ranges through the no-op 0x0061CDB0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062CF68)]
	public static void ReportRangesWhenSelected(uint instance, IKurageHost host)
	{
		if (host.IsDebugSelected(instance) != 1)
			return;
		host.ReportRange(0x0013001C, 0x0093286C);
		host.ReportRange(0x0013001D, 0x0093287C);
		host.ReportRange(0x0013001E, 0x00932888);
	}

	/// <summary>
	/// The 0x0062CFA8 loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> and stores it in
	/// <see cref="ArchiveGlobal"/> (zero when the allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062CFA8)]
	public static void Load(INativeMemory memory, IKurageHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}

	/// <summary>
	/// The 0x0062D02C reset: sets the origin (+0xCC), target (+0xE4) and base height to the position, clears the velocity and
	/// state bytes, sets the timer to 30, the phase to 0 and the color to opaque white.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062D02C)]
	public static void ResetState(uint instance, INativeMemory memory)
	{
		uint x = memory.ReadUInt32(instance + 0x38);
		uint y = memory.ReadUInt32(instance + 0x3C);
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0xD8, 0);
		memory.WriteUInt32(instance + 0xCC, x);
		memory.WriteUInt32(instance + 0xD0, y);
		memory.WriteUInt32(instance + 0xDC, 0);
		memory.WriteUInt32(instance + 0xD4, z);
		memory.WriteUInt32(instance + 0xE4, x);
		memory.WriteUInt32(instance + 0xE8, y);
		memory.WriteUInt32(instance + 0xE0, 0);
		memory.WriteUInt32(instance + 0xEC, z);
		memory.WriteByte(instance + 0x100, 0);
		memory.WriteUInt32(instance + 0xF8, 0);
		memory.WriteByte(instance + 0x101, 0);
		memory.WriteUInt16(instance + 0xFC, 0x1E);
		memory.WriteUInt32(instance + 0x104, 0x3F800000);
		memory.WriteUInt16(instance + 0xFE, 0);
		memory.WriteUInt32(instance + 0x108, 0x3F800000);
		memory.WriteUInt32(instance + 0x10C, 0x3F800000);
		memory.WriteUInt32(instance + 0x110, 0x3F800000);
	}

	/// <summary>Scales the horizontal velocity (+0xD8 and +0xE0) by <paramref name="factor"/>.</summary>
	private static void Damp(uint instance, INativeMemory memory, float factor)
	{
		WriteSingle(memory, instance + 0xD8, (float)((double)ReadSingle(memory, instance + 0xD8) * factor));
		WriteSingle(memory, instance + 0xE0, (float)((double)ReadSingle(memory, instance + 0xE0) * factor));
	}

	/// <summary>Takes <paramref name="vector"/> divided by five as the velocity (+0xD8, +0xDC, +0xE0), updating the vector as well.</summary>
	private static void SetVelocity(uint instance, INativeMemory memory, Span<float> vector)
	{
		vector[0] = (float)((double)vector[0] / Five);
		WriteSingle(memory, instance + 0xD8, vector[0]);
		vector[1] = (float)((double)vector[1] / Five);
		WriteSingle(memory, instance + 0xDC, vector[1]);
		vector[2] = (float)((double)vector[2] / Five);
		WriteSingle(memory, instance + 0xE0, vector[2]);
	}

	/// <summary>Adds a random horizontal push, turned by the angle at +0x60, to the velocity and damps it.</summary>
	private static void Wander(uint instance, INativeMemory memory, IKurageHost host, float spread, float damping)
	{
		int first = host.Rand();
		float x = (float)(Two * (((double)first / RandomRange * Two + MinusOne) * spread));
		int second = host.Rand();
		float z = (float)((double)second / RandomRange * spread * Two + WanderOffset);
		Span<float> push = [x, 0.0f, z];
		Span<float> turned = stackalloc float[3];
		host.LoadMatrix(WanderMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.TransformVector(0, push, turned);
		host.PopMatrices(1);
		double newX = (double)turned[0] + ReadSingle(memory, instance + 0xD8);
		double newZ = (double)turned[2] + ReadSingle(memory, instance + 0xE0);
		WriteSingle(memory, instance + 0xD8, (float)(newX * damping));
		WriteSingle(memory, instance + 0xE0, (float)(newZ * damping));
	}

	/// <summary>Turns the angle at +0x60 by a random amount around <paramref name="center"/>.</summary>
	private static void RollHeading(uint instance, INativeMemory memory, IKurageHost host, float center)
	{
		int roll = host.Rand();
		double angle = (double)unchecked((int)memory.ReadUInt32(instance + 0x60)) + (center + (double)roll / RandomRange * center);
		memory.WriteUInt32(instance + 0x60, unchecked((uint)FloatingPointMath.TruncateToInt32(angle)));
	}

	/// <summary>Stores the low word of <paramref name="value"/> (truncated) as the timer at +0xFC.</summary>
	private static void SetTimer(uint instance, INativeMemory memory, double value) =>
		memory.WriteUInt16(instance + 0xFC, unchecked((ushort)FloatingPointMath.TruncateToInt32(value)));

	/// <summary>The state transitions the update runs once the timer at +0xFC has run out; <paramref name="height"/> is the settled height.</summary>
	private static void Transition(uint instance, INativeMemory memory, IKurageHost host, float height)
	{
		switch (memory.ReadByte(instance + 0x100))
		{
			case 0:
				{
					memory.WriteByte(instance + 0x100, 1);
					int roll = host.Rand();
					SetTimer(instance, memory, RestStart + (double)roll / RandomRange * RestStart * Two);
					break;
				}
			case 1:
				{
					int roll = host.Rand();
					if ((double)roll / RandomRange < StartChance)
					{
						memory.WriteByte(instance + 0x100, 2);
						int timer = host.Rand();
						SetTimer(instance, memory, RestBase + (double)timer / RandomRange * RestBase);
						int cycle = host.Rand();
						memory.WriteByte(instance + 0x102, (double)cycle / RandomRange < CycleChance ? (byte)0 : (byte)1);
					}
					else
					{
						memory.WriteByte(instance + 0x100, 0);
						int timer = host.Rand();
						SetTimer(instance, memory, RestShort + (double)timer / RandomRange * RestShort);
					}
					break;
				}
			case 2:
				{
					int roll = host.Rand();
					if (!((double)roll / RandomRange < LongRestChance))
					{
						memory.WriteByte(instance + 0x100, 1);
						int timer = host.Rand();
						SetTimer(instance, memory, RestShort + (double)timer / RandomRange * RestShort * Two);
					}
					else
					{
						memory.WriteByte(instance + 0x100, 2);
						int timer = host.Rand();
						SetTimer(instance, memory, RestBase + (double)timer / RandomRange * RestBase);
						int cycle = host.Rand();
						memory.WriteByte(instance + 0x102, (double)cycle / RandomRange < CycleChance ? (byte)0 : (byte)1);
					}
					break;
				}
			case 3:
				{
					RollHeading(instance, memory, host, memory.ReadByte(instance + 0x102) == 0 ? TurnStep : TurnStepBack);
					if (memory.ReadByte(instance + 0x101) == 0)
					{
						host.LoadMatrix(WanderMatrix);
						host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
						host.PopMatrices(1);
					}
					double distance = host.Distance(instance + 0xE4, instance + PositionOffset);
					if ((double)ReadSingle(memory, instance + 0x6C) / Five > distance)
						memory.WriteByte(instance + 0x100, 1);
					break;
				}
			case 4:
				{
					Span<float> away = [ReadSingle(memory, instance + 0x38), height, ReadSingle(memory, instance + 0x40)];
					host.SubtractVector(away, instance + 0xE4);
					host.VectorLength(away);
					SetVelocity(instance, memory, away);
					break;
				}
		}
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
