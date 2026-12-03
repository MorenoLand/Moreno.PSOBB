using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the tombo (dragonfly) map objects: the base class (vtable <c>0x00B281D0</c>) and the model class
/// (<c>fs_obj_ex_entombo</c>, vtable <c>0x00B28204</c>), both built on the animated map object (constructor <c>0x006132E4</c>,
/// destructor <c>0x006131F4</c>).
/// </summary>
public interface ITomboHost
{
	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyMotionObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructMotionObject(uint instance, uint argument);

	/// <summary>0x0061347C: the animation frame step (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void StepAnimation(uint instance);

	/// <summary>0x004F7C84: the pause check (cdecl); objects do not step when it returns 1.</summary>
	/// <returns>The check result.</returns>
	int IsPaused();

	/// <summary>0x0061CDB0: the empty function in vtable slot 12 of both classes (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void CallEmptySlot(uint instance);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeSquared">The squared range.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x008587A5: the next C runtime random number (cdecl).</summary>
	/// <returns>The random number.</returns>
	int Random();

	/// <summary>0x0082DCBC: the sine of a 16-bit angle (angle in <c>ecx</c>, result in <c>st0</c>).</summary>
	/// <param name="angle">The angle.</param>
	/// <returns>The x87 result.</returns>
	double GetSine(uint angle);

	/// <summary>0x007A9180: the squared horizontal distance between two position records (cdecl, two arguments, result in <c>st0</c>).</summary>
	/// <param name="first">The first record.</param>
	/// <param name="second">The second record.</param>
	/// <returns>The x87 result.</returns>
	double GetHorizontalDistanceSquared(uint first, uint second);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The destination vector.</param>
	/// <param name="addend">The vector added.</param>
	void AddVector(uint vector, uint addend);

	/// <summary>0x0082F9C4: subtracts the vector at <paramref name="subtrahend"/> (<c>edx</c>) from the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The destination vector.</param>
	/// <param name="subtrahend">The vector subtracted.</param>
	void SubtractVector(uint vector, uint subtrahend);

	/// <summary>0x007A9158: normalizes the vector in place (cdecl); returns 1 when it is long enough, else 0 and leaves it alone.</summary>
	/// <param name="vector">The vector.</param>
	/// <returns>1 when normalized.</returns>
	int NormalizeVector(uint vector);

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (source in <c>ecx</c>).</summary>
	/// <param name="source">The matrix to push.</param>
	void PushMatrixCopy(uint source);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms the vector at <paramref name="source"/> (<c>edx</c>) by a matrix (<c>ecx</c>) into <paramref name="destination"/> (stack, ret 4).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="source">The input vector.</param>
	/// <param name="destination">The output vector.</param>
	void TransformVector(uint matrix, uint source, uint destination);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x007BA468: vtable slot 9, whether the object may be drawn (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at +0xC0.</param>
	/// <param name="second">The dword at +0xC4.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x00830B74: translates a matrix by three components (matrix in <c>ecx</c>, three stack arguments, ret 0xC).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="x">The X offset.</param>
	/// <param name="y">The Y offset.</param>
	/// <param name="z">The Z offset.</param>
	void TranslateComponents(uint matrix, float x, float y, float z);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The native address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0083BD00: draws a model (<c>ecx</c>) posed by a motion (<c>edx</c>) at a frame (one stack argument, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	int GetAreaId();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);
}

/// <summary>
/// The tombo (dragonfly) base class (vtable <c>0x00B281D0</c>): a flier that wanders between random targets. State +0xAC is 0 resting,
/// 1 wandering, 2 hovering and 3 fleeing; +0xD4 is the target, +0xE0 the velocity, +0xF8 and +0xFC the bobbing phase speed and phase.
/// </summary>
public static class TomboBaseObject
{
	/// <summary>The vtable the base constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B281D0;

	/// <summary>The global holding the argument the base constructor passes to the animated map object constructor.</summary>
	public const uint ConstructorArgumentGlobal = 0x00ACA350;

	/// <summary>The global dword stored at +4 by the base constructor.</summary>
	public const uint OwnerSlotGlobal = 0x009C5644;

	/// <summary>The scratch vector (three floats, then a one-dword angle record) the target picking works in.</summary>
	public const uint ScratchVector = 0x00AAB4F0;

	/// <summary>The scratch dword holding the random heading angle.</summary>
	public const uint ScratchAngle = 0x00AAB4AC;

	/// <summary>The matrix the target picking rotates.</summary>
	public const uint ScratchMatrix = 0x00A21740;

	/// <summary>The offset of the position record.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the position record the target is offset from.</summary>
	public const int HomeOffset = 0x50;

	/// <summary>The offset of the angle dword.</summary>
	public const int AngleOffset = 0x60;

	/// <summary>The offset of the float step length factor.</summary>
	public const int StepLengthOffset = 0x6C;

	/// <summary>The offset of the float arrival radius.</summary>
	public const int RadiusOffset = 0x70;

	/// <summary>The offset of the state.</summary>
	public const int StateOffset = 0xAC;

	/// <summary>The offset of the tick counter.</summary>
	public const int TickOffset = 0xCC;

	/// <summary>The offset of the float scale of the random target distance.</summary>
	public const int ReachOffset = 0xD0;

	/// <summary>The offset of the target record (three floats).</summary>
	public const int TargetOffset = 0xD4;

	/// <summary>The offset of the velocity record (three floats).</summary>
	public const int VelocityOffset = 0xE0;

	/// <summary>The offset of the float bobbing amplitude.</summary>
	public const int BobAmplitudeOffset = 0xEC;

	/// <summary>The offset of the float vertical bobbing offset.</summary>
	public const int BobOffset = 0xF0;

	/// <summary>The offset of the float derived from the spawn size (+0x84).</summary>
	public const int SizeScaleOffset = 0xF4;

	/// <summary>The offset of the bobbing phase speed.</summary>
	public const int BobSpeedOffset = 0xF8;

	/// <summary>The offset of the bobbing phase.</summary>
	public const int BobPhaseOffset = 0xFC;

	/// <summary>The squared range within which a player scares the dragonfly while it rests or wanders.</summary>
	public static readonly float ScareRangeSquared = BitConverter.UInt32BitsToSingle(0x44610000);

	/// <summary>The squared range within which a player scares the dragonfly while it hovers.</summary>
	public static readonly float HoverScareRangeSquared = BitConverter.UInt32BitsToSingle(0x44992000);

	private static readonly float ArrivalMargin = BitConverter.UInt32BitsToSingle(0x3727C5AC);

	private static readonly float SizeStep = BitConverter.UInt32BitsToSingle(0x3DCCCCCD);

	private static readonly float One = BitConverter.UInt32BitsToSingle(0x3F800000);

	private static readonly float FleeDistance = BitConverter.UInt32BitsToSingle(0x41F00000);

	private static readonly float Fifty = BitConverter.UInt32BitsToSingle(0x42480000);

	/// <summary>The 0x00622EC0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622EC0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x00622F58 destructor: stores <see cref="Vtable"/> and runs the animated map object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622F58)]
	public static void Destroy(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionObject(instance);
	}

	/// <summary>
	/// The 0x00622FA8 update (vtable slot 1): advances the bobbing phase, sets the vertical bobbing offset to the amplitude times
	/// the sine of the phase and, unless the pause check returns 1, steps the animation and runs the state handler (slot 12, the
	/// empty function, runs instead when paused).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622FA8)]
	public static void Update(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint phase = unchecked(memory.ReadUInt32(instance + BobPhaseOffset) + memory.ReadUInt32(instance + BobSpeedOffset));
		memory.WriteUInt32(instance + BobPhaseOffset, phase);
		WriteSingle(memory, instance + BobOffset, (float)((double)ReadSingle(memory, instance + BobAmplitudeOffset) * host.GetSine(phase)));
		if (host.IsPaused() == 1)
		{
			host.CallEmptySlot(instance);
			return;
		}
		host.StepAnimation(instance);
		switch (memory.ReadUInt32(instance + StateOffset))
		{
			case 0:
				StepResting(instance, memory, host);
				break;
			case 1:
				StepWandering(instance, memory, host);
				break;
			case 2:
				StepHovering(instance, memory, host);
				break;
			case 3:
				StepFleeing(instance, memory, host);
				break;
		}
	}

	/// <summary>
	/// The 0x00623028 state 3 step: when the squared horizontal distance to the target is not below the squared arrival radius
	/// (radius plus 1e-5) it moves the position by the velocity; otherwise the dragonfly hovers (state 2).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00623028)]
	public static void StepFleeing(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double distance = host.GetHorizontalDistanceSquared(instance + TargetOffset, instance + PositionOffset);
		if (ArrivalSquared(instance, memory) > distance)
		{
			memory.WriteUInt32(instance + StateOffset, 2);
			return;
		}
		host.AddVector(instance + PositionOffset, instance + VelocityOffset);
	}

	/// <summary>
	/// The 0x00623070 state 2 step: counts ticks and after 30 of them picks a new target. A player within the hover scare range
	/// makes it flee (state 3, target 30 plus the step length away); otherwise it wanders (state 1) toward a random signed
	/// fraction of the step length.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00623070)]
	public static void StepHovering(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int tick = unchecked((int)memory.ReadUInt32(instance + TickOffset));
		memory.WriteUInt32(instance + TickOffset, unchecked((uint)(tick + 1)));
		if (tick <= 0x1E)
		{
			return;
		}
		if (host.IsPlayerNear(instance, HoverScareRangeSquared) == 1)
		{
			if (PickTarget(instance, FleeArgument(instance, memory), memory, host) == 1)
			{
				memory.WriteUInt32(instance + StateOffset, 3);
				memory.WriteUInt32(instance + TickOffset, 0);
			}
			return;
		}
		if (PickTarget(instance, RandomArgument(instance, memory, host), memory, host) == 1)
		{
			memory.WriteUInt32(instance + StateOffset, 1);
			memory.WriteUInt32(instance + TickOffset, 0);
		}
	}

	/// <summary>
	/// The 0x00623120 target picking (thiscall, one float argument, ret 4): rolls a random target in the scratch vector (Y the
	/// argument, Z a random fraction of +0xD0, rotated by a random heading and added to the home position), stores it at
	/// +0xD4, turns the object toward it (+0x60) and sets the velocity (+0xE0) to its direction times the arrival radius.
	/// Returns 1 and enters state 1 when the direction normalizes, else 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The float argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when a target was set, else 0.</returns>
	[Original(0x00623120)]
	public static int PickTarget(uint instance, float argument, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(ScratchVector, 0);
		WriteSingle(memory, ScratchVector + 4, argument);
		WriteSingle(memory, ScratchVector + 8, (float)((double)host.Random() / 32768.0 * ReadSingle(memory, instance + ReachOffset)));
		double heading = (double)host.Random() / 32768.0 * 360.0 * 65536.0 / 360.0;
		memory.WriteUInt32(ScratchAngle, unchecked((uint)TruncateToInt(heading)));
		host.PushMatrixCopy(ScratchMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(ScratchAngle));
		host.TransformVector(0, ScratchVector, ScratchVector);
		host.PopMatrix();
		host.AddVector(ScratchVector, instance + HomeOffset);
		memory.WriteUInt32(instance + TargetOffset, memory.ReadUInt32(ScratchVector));
		memory.WriteUInt32(instance + TargetOffset + 4, memory.ReadUInt32(ScratchVector + 4));
		memory.WriteUInt32(instance + TargetOffset + 8, memory.ReadUInt32(ScratchVector + 8));
		host.SubtractVector(ScratchVector, instance + PositionOffset);
		if (host.NormalizeVector(ScratchVector) != 1)
		{
			return 0;
		}
		float x = ReadSingle(memory, ScratchVector);
		float z = ReadSingle(memory, ScratchVector + 8);
		memory.WriteUInt32(instance + StateOffset, 1);
		memory.WriteUInt32(instance + TickOffset, 0);
		double angle = Math.Atan2(x, z) * 65536.0 / 6.283184051513672;
		double radius = ReadSingle(memory, instance + RadiusOffset);
		float y = ReadSingle(memory, ScratchVector + 4);
		memory.WriteUInt32(instance + AngleOffset, unchecked((uint)TruncateToInt(angle)));
		WriteSingle(memory, instance + VelocityOffset, (float)(x * radius));
		WriteSingle(memory, instance + VelocityOffset + 4, (float)(y * radius));
		WriteSingle(memory, instance + VelocityOffset + 8, (float)(z * radius));
		return 1;
	}

	/// <summary>
	/// The 0x006232B0 state 1 step: a player within the scare range makes it flee (state 3, as in <see cref="StepHovering"/>);
	/// otherwise it moves toward the target like <see cref="StepFleeing"/> and rests (state 0) on arrival.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006232B0)]
	public static void StepWandering(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPlayerNear(instance, ScareRangeSquared) != 1)
		{
			double distance = host.GetHorizontalDistanceSquared(instance + TargetOffset, instance + PositionOffset);
			if (ArrivalSquared(instance, memory) > distance)
			{
				memory.WriteUInt32(instance + StateOffset, 0);
				return;
			}
			host.AddVector(instance + PositionOffset, instance + VelocityOffset);
			return;
		}
		if (PickTarget(instance, FleeArgument(instance, memory), memory, host) == 1)
		{
			memory.WriteUInt32(instance + StateOffset, 3);
			memory.WriteUInt32(instance + TickOffset, 0);
		}
	}

	/// <summary>
	/// The 0x0062333C state 0 step: a player within the scare range makes it flee (state 3); otherwise it counts ticks and after
	/// 30 of them wanders (state 1) toward a random signed fraction of the step length.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062333C)]
	public static void StepResting(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPlayerNear(instance, ScareRangeSquared) == 1)
		{
			if (PickTarget(instance, FleeArgument(instance, memory), memory, host) == 1)
			{
				memory.WriteUInt32(instance + StateOffset, 3);
				memory.WriteUInt32(instance + TickOffset, 0);
			}
			return;
		}
		int tick = unchecked((int)memory.ReadUInt32(instance + TickOffset));
		memory.WriteUInt32(instance + TickOffset, unchecked((uint)(tick + 1)));
		if (tick <= 0x1E)
		{
			return;
		}
		if (PickTarget(instance, RandomArgument(instance, memory, host), memory, host) == 1)
		{
			memory.WriteUInt32(instance + StateOffset, 1);
			memory.WriteUInt32(instance + TickOffset, 0);
		}
	}

	/// <summary>The 0x006233E4 draw (vtable slot 2): when the draw check passes, draws the posed model at the position raised by the bobbing offset.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006233E4)]
	public static void Draw(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.TranslateComponents(0, 0.0f, ReadSingle(memory, instance + BobOffset), 0.0f);
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB0));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00623690 base constructor (thiscall, no arguments): runs the animated map object constructor with
	/// <see cref="ConstructorArgumentGlobal"/>, sets the size scale (+0xF4), reach (+0xD0 = 50 plus +0x68) and bobbing speed
	/// (+0xF8) from the spawn sizes (+0x84, +0x88), copies the position into the target, clears the state, tick and velocity and
	/// rolls the bobbing phase. The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00623690)]
	public static uint Construct(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMotionObject(instance, memory.ReadUInt32(ConstructorArgumentGlobal));
		double scale = (double)unchecked((int)memory.ReadUInt32(instance + 0x84)) * SizeStep + One;
		double reach = (double)Fifty + ReadSingle(memory, instance + 0x68);
		WriteSingle(memory, instance + ReachOffset, (float)reach);
		WriteSingle(memory, instance + SizeScaleOffset, (float)scale);
		double speed = 360.0 / (30.0 / scale) * 65536.0 / 360.0;
		memory.WriteUInt32(instance + TargetOffset, memory.ReadUInt32(instance + PositionOffset));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		memory.WriteUInt32(instance + TargetOffset + 4, memory.ReadUInt32(instance + PositionOffset + 4));
		memory.WriteUInt32(instance + TickOffset, 0);
		memory.WriteUInt32(instance + TargetOffset + 8, memory.ReadUInt32(instance + PositionOffset + 8));
		memory.WriteUInt32(instance + BobSpeedOffset, unchecked((uint)TruncateToInt(speed)));
		memory.WriteUInt32(instance + VelocityOffset + 8, 0);
		memory.WriteUInt32(instance + VelocityOffset + 4, 0);
		memory.WriteUInt32(instance + VelocityOffset, 0);
		RollBobbing(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006237D4 loader: allocates and constructs the model archive for the current area (the entombo archive in area 0x10 and
	/// areas 0x15 and 0x16, the tombo archive elsewhere) and publishes it in <see cref="TomboObject.ArchiveGlobal"/>; returns the archive.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or <c>0</c> when the allocation failed.</returns>
	[Original(0x006237D4)]
	public static uint LoadArchive(INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int area = host.GetAreaId();
		uint descriptor = area == 0x10 || (area >= 0x15 && area <= 0x16) ? TomboObject.ExtraArchiveDescriptor : TomboObject.ArchiveDescriptor;
		uint archive = host.Allocate(TomboObject.ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, descriptor, 0, 0, 0);
		}
		memory.WriteUInt32(TomboObject.ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>The 0x0062344C release: deletes the model archive when there is one and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062344C)]
	public static void ReleaseArchive(INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(TomboObject.ArchiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(TomboObject.ArchiveGlobal, 0);
	}

	/// <summary>Rolls the bobbing amplitude (+0xEC) and phase (+0xFC) from the second spawn size (+0x88) and a random number, then the vertical offset (+0xF0).</summary>
	internal static void RollBobbing(uint instance, INativeMemory memory, ITomboHost host)
	{
		int random = host.Random();
		double amplitude = (double)unchecked((int)memory.ReadUInt32(instance + 0x88)) * SizeStep + One;
		WriteSingle(memory, instance + BobAmplitudeOffset, (float)amplitude);
		double phase = (double)random / 32768.0 * 360.0 * 65536.0 / 360.0;
		uint angle = unchecked((uint)TruncateToInt(phase));
		memory.WriteUInt32(instance + BobPhaseOffset, angle);
		WriteSingle(memory, instance + BobOffset, (float)((double)ReadSingle(memory, instance + BobAmplitudeOffset) * host.GetSine(angle)));
	}

	internal static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	internal static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The x87 truncating store to a 32-bit integer: out-of-range values and NaN give the integer indefinite value.</summary>
	internal static int TruncateToInt(double value) =>
		double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;

	private static double ArrivalSquared(uint instance, INativeMemory memory)
	{
		double reach = (double)ArrivalMargin + ReadSingle(memory, instance + RadiusOffset);
		return reach * reach;
	}

	private static float FleeArgument(uint instance, INativeMemory memory) =>
		(float)((double)FleeDistance + ReadSingle(memory, instance + StepLengthOffset));

	private static float RandomArgument(uint instance, INativeMemory memory, ITomboHost host) =>
		(float)(((double)host.Random() / 32768.0 * 2.0 + -1.0) * ReadSingle(memory, instance + StepLengthOffset));
}

/// <summary>The tombo model class (vtable <c>0x00B28204</c>, archive global <c>0x00A8ECC8</c>): the base class with the model, textures and motion of its archive.</summary>
public static class TomboObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B28204;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8ECC8;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5648;

	/// <summary>The BML descriptor of the archive loaded outside areas 0x10, 0x15 and 0x16 (<c>bm_fs_obj_tombo.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C5614;

	/// <summary>The BML descriptor of the archive loaded in areas 0x10, 0x15 and 0x16 (<c>fs_obj_ex_entombo.bml</c>).</summary>
	public const uint ExtraArchiveDescriptor = 0x009C5634;

	/// <summary>The size of the model archive.</summary>
	public const int ArchiveSize = 0x440;

	private static readonly float SizeStep = BitConverter.UInt32BitsToSingle(0x3DCCCCCD);

	private static readonly float One = BitConverter.UInt32BitsToSingle(0x3F800000);

	/// <summary>The 0x00622EE4 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622EE4)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x00622F08 destructor: stores <see cref="Vtable"/> and runs the base class destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00622F08)]
	public static void Destroy(uint instance, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, Vtable);
		TomboBaseObject.Destroy(instance, memory, host);
	}

	/// <summary>
	/// The 0x006234E4 constructor (thiscall, one argument, ret 4): runs the base constructor, stores <see cref="Vtable"/>, applies
	/// the spawn record, takes the model, textures and motion from the archive, sets the frame count (+0xB4), speed (1.1), draw
	/// range (+0xC0 = 500 and +0xC4 from the model), size scale and bobbing speed from the spawn size and rolls the bobbing phase.
	/// The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006234E4)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, ITomboHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		TomboBaseObject.Construct(instance, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(OwnerSlotGlobal));
		host.ApplySpawn(instance, spawn);
		double scale = (double)unchecked((int)memory.ReadUInt32(instance + 0x84)) * SizeStep + One;
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint model = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8);
		memory.WriteUInt32(instance + 0x34, model);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + 0xBC, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + ((count >> 31) != 0 ? 4294967296.0 : 0.0) + -1.0;
		memory.WriteUInt32(instance + 0xB8, 0x3F8CCCCD);
		TomboBaseObject.WriteSingle(memory, instance + 0xB4, (float)frames);
		memory.WriteUInt32(instance + 0xC0, 0x43FA0000);
		uint drawRange = memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14);
		TomboBaseObject.WriteSingle(memory, instance + TomboBaseObject.SizeScaleOffset, (float)scale);
		double speed = 360.0 / (30.0 / scale) * 65536.0 / 360.0;
		memory.WriteUInt32(instance + TomboBaseObject.StateOffset, 0);
		memory.WriteUInt32(instance + 0xC4, drawRange);
		memory.WriteUInt32(instance + TomboBaseObject.BobSpeedOffset, unchecked((uint)TomboBaseObject.TruncateToInt(speed)));
		TomboBaseObject.RollBobbing(instance, memory, host);
		return instance;
	}
}
