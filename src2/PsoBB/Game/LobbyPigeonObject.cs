using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the lobby pigeon (<see cref="LobbyPigeonObject"/>) and of the jungle seagull and bird flight set-ups
/// (<see cref="JungleKamomeSetup"/>, <see cref="JungleBirdSetup"/>). Points are three raw float dwords.
/// </summary>
public interface IBirdFlightHost : INativeObjectHost
{
	/// <summary>0x00653C74: the constructor of the pigeon's parent class (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first argument (the current task list).</param>
	/// <param name="argument">The second argument.</param>
	void ConstructParent(uint instance, uint parent, uint argument);

	/// <summary>0x00670FB8: the lobby event number the pigeons react to (cdecl, no arguments; it dispatches through a jump table).</summary>
	/// <returns>The event number.</returns>
	int GetLobbyEvent();

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive, which may be zero.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion record <paramref name="index"/> of the archive (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive, which may be zero.</param>
	/// <param name="index">The motion index.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	/// <returns>The next random number.</returns>
	int Rand();

	/// <summary>0x007A8C74: turns an angle toward a target by at most a step (cdecl, three arguments).</summary>
	/// <param name="current">The current angle.</param>
	/// <param name="target">The target angle.</param>
	/// <param name="step">The largest change.</param>
	/// <returns>The new angle.</returns>
	uint StepAngle(uint current, uint target, uint step);

	/// <summary>0x007A900C: the signed 16-bit difference of two angles (cdecl, two arguments).</summary>
	/// <param name="first">The first angle.</param>
	/// <param name="second">The second angle.</param>
	/// <returns>The difference.</returns>
	int AngleDifference(uint first, uint second);

	/// <summary>0x007A8D98: converts a direction vector to two angles written through two pointers (cdecl, three arguments).</summary>
	/// <param name="direction">The direction.</param>
	/// <param name="destination">The address argument 1 points at (the object field the first angle is written to), or zero when it is a local of the original's frame.</param>
	/// <param name="first">The first angle (argument 1); the caller stores it at <paramref name="destination"/> when that is not zero.</param>
	/// <param name="second">The second angle (argument 2, always a local).</param>
	void DirectionToAngles(ReadOnlySpan<uint> direction, uint destination, out int first, out int second);

	/// <summary>0x008304C8: sets the frame the motion in <c>ecx</c> is posed at (one raw float argument, ret 4).</summary>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	void SetMotionFrame(uint motion, uint frame);

	/// <summary>0x0082FACC: writes the model's pose point at <c>edx</c> and two further records through the three stack pointers (thiscall, ret 12).</summary>
	/// <param name="model">The model.</param>
	/// <param name="point">Receives the point.</param>
	void GetPosedPoint(uint model, Span<uint> point);

	/// <summary>0x00653FC4: samples the model's pose point for a motion at a frame into <paramref name="point"/> (cdecl-like, four stack arguments, ret 0x10).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	/// <param name="point">Receives the point.</param>
	/// <returns>Zero when the frame was clamped to the last one, otherwise one.</returns>
	uint SampleMotionPoint(uint model, uint motion, uint frame, Span<uint> point);

	/// <summary>0x0082F9C4: subtracts the vector at <c>edx</c> from the vector at <c>ecx</c>, in place.</summary>
	/// <param name="vector">The vector that is changed.</param>
	/// <param name="other">The vector that is subtracted.</param>
	void SubtractVector(Span<uint> vector, ReadOnlySpan<uint> other);

	/// <summary>0x00830CD8: sets a local matrix to identity (thiscall).</summary>
	/// <param name="matrix">The local matrix.</param>
	void SetIdentity(Span<uint> matrix);

	/// <summary>0x008316B4: adds the vector at <paramref name="position"/> to the translation of a local matrix (matrix in <c>ecx</c>, vector in <c>edx</c>).</summary>
	/// <param name="matrix">The local matrix.</param>
	/// <param name="position">The address of the vector.</param>
	void AddTranslation(Span<uint> matrix, uint position);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, zero for the stack head; angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082D8BC on a local matrix (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The local matrix.</param>
	/// <param name="angle">The angle.</param>
	void RotateLocalMatrixY(Span<uint> matrix, uint angle);

	/// <summary>0x00830AA0: transforms a point in place by a local matrix (matrix in <c>ecx</c>, point in <c>edx</c> and pushed, ret 4).</summary>
	/// <param name="matrix">The local matrix.</param>
	/// <param name="point">The point.</param>
	void TransformPoint(Span<uint> matrix, Span<uint> point);

	/// <summary>0x00830C04: rotates the stack head matrix around the depth axis (matrix in <c>ecx</c>, zero; angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x004F7C84: the pause check (cdecl); objects draw their debug path when it returns 1.</summary>
	/// <returns>The check result.</returns>
	int IsPaused();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="list">The texture list.</param>
	void BindTextures(uint list);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082FA0C: scales the matrix stack head by three raw float factors (<c>ecx</c> zero, three stack arguments, ret 12).</summary>
	/// <param name="x">The first factor.</param>
	/// <param name="y">The second factor.</param>
	/// <param name="z">The third factor.</param>
	void ScaleMatrix(uint x, uint y, uint z);

	/// <summary>0x0083046C: draws a model posed by a motion at a frame (cdecl, three arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0061CDB0: the one byte no-op the debug view draws a line through (cdecl, four arguments: two points and the color twice).</summary>
	/// <param name="start">The first point.</param>
	/// <param name="end">The second point.</param>
	/// <param name="color">The color, passed twice.</param>
	void DrawDebugLine(ReadOnlySpan<uint> start, ReadOnlySpan<uint> end, uint color);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The delete flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive object.</param>
	/// <param name="mode">The load mode.</param>
	/// <param name="record">The loader record.</param>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x00671000: the lobby texture list (cdecl, no arguments).</summary>
	/// <returns>The texture list.</returns>
	uint GetLobbyTextures();

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name string.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);
}

/// <summary>
/// The lobby pigeon (bm_obj_lobby_pigeon.bml), vtable <c>0x00B32094</c>: it fades in and out with the lobby event, advances its motion
/// frame and turns along the motion's path.
/// </summary>
public static class LobbyPigeonObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B32094;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F710;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8F70C;

	/// <summary>The global the debug view checks before it draws the motion path.</summary>
	public const uint DebugGlobal = 0x00A16380;

	/// <summary>The global holding the current task list the object is parented to.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C7AA0;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0xE0;

	/// <summary>The table of three 20-byte records (motion number, frame step, path step, look-ahead, turn step).</summary>
	public const uint TuningTable = 0x00937508;

	/// <summary>The byte size of one tuning record.</summary>
	private const uint TuningStride = 20;

	private const uint Position = 0x38;
	private const uint Rotation = 0x60;
	private const uint Mode = 0x84;
	private const uint Count = 0x88;
	private const uint Flag = 0x8C;
	private const uint Fade = 0x98;
	private const uint Scale = 0x9C;
	private const uint Visible = 0xA0;
	private const uint Target = 0xA4;
	private const uint Model = 0xA8;
	private const uint IdleMotion = 0xAC;
	private const uint PathMotion = 0xB0;
	private const uint PathFrame = 0xB4;
	private const uint Walk = 0xB8;
	private const uint Anchor = 0xBC;
	private const uint Heading = 0xC8;
	private const uint Pitch = 0xCC;
	private const uint Roll = 0xD0;
	private const uint RollStep = 0xD4;
	private const uint Variant = 0xD8;
	private const uint Timer = 0xDC;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint Bits(double value) => BitConverter.SingleToUInt32Bits((float)value);

	private static double Double(INativeMemory memory, uint address) =>
		BitConverter.UInt64BitsToDouble(memory.ReadUInt32(address) | (ulong)memory.ReadUInt32(address + 4) << 32);

	/// <summary>The motion's last frame as the compiler's unsigned conversion of <c>count - 1</c> (the fixup table adds 2^32 for a negative count).</summary>
	private static double LastFrame(INativeMemory memory, uint fixupTable, uint count)
	{
		int last = unchecked((int)count - 1);
		return last + (double)Single(memory, fixupTable + ((uint)last >> 31) * 4);
	}

	/// <summary>
	/// 0x00655604: deletes the model archive (deleting destructor, flag 1) when there is one and clears the global.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00655604)]
	public static void ReleaseArchive(INativeMemory memory, IBirdFlightHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// 0x00655624 (not in the function table): allocates the object and constructs it under the current task list; zero when the allocation fails.
	/// </summary>
	/// <param name="argument">The constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00655624)]
	public static uint Create(uint argument, INativeMemory memory, IBirdFlightHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// 0x006556A0: constructs the pigeon: parent constructor, state flags, the archive's model and motions for its variant (+0x84 clamped to 0..2) and the pose set-up.
	/// It ends with a random timer of 150 to 270.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first constructor argument.</param>
	/// <param name="argument">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006556A0)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IBirdFlightHost host)
	{
		host.ConstructParent(instance, parent, argument);
		memory.WriteUInt32(instance, Vtable);
		InitializeState(instance, memory, host);
		uint visible = memory.ReadUInt32(instance + Visible);
		memory.WriteUInt32(instance + Scale, 0x3F800000);
		memory.WriteUInt32(instance + Model, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), visible));
		memory.WriteUInt32(instance + IdleMotion, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0));
		int variant = unchecked((int)memory.ReadUInt32(instance + Mode));
		if (variant >= 2)
			variant = 2;
		if (variant <= 0)
			variant = 0;
		memory.WriteUInt32(instance + Variant, unchecked((uint)variant));
		memory.WriteUInt32(instance + PathMotion, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(TuningTable + (uint)variant * TuningStride)));
		memory.WriteUInt32(instance + PathFrame, 0);
		memory.WriteUInt32(instance + Walk, 0);
		InitializePose(instance, memory, host);
		memory.WriteUInt32(instance + 0x90, 0x447A0000);
		memory.WriteUInt32(instance + Timer, unchecked((uint)RandomTimer(memory, host)));
		return instance;
	}

	/// <summary>The random timer both the constructor and the update draw: <c>rand / 32768 * 4 * 30 + 150</c>, truncated.</summary>
	private static int RandomTimer(INativeMemory memory, IBirdFlightHost host)
	{
		double value = (double)host.Rand() / Single(memory, 0x00937598) * Single(memory, 0x00937594) * Single(memory, 0x00937590) + Single(memory, 0x0093759C);
		return FloatingPointMath.TruncateToInt32(value);
	}

	/// <summary>
	/// 0x006557EC: sets the visible flag (+0xA0) from +0x8C and the target lobby event (+0xA4) from the count (+0x88) and the flag.
	/// The fade state (+0x98) becomes 3 when the current lobby event already is the target, otherwise 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006557EC)]
	public static void InitializeState(uint instance, INativeMemory memory, IBirdFlightHost host)
	{
		bool flagged = unchecked((int)memory.ReadUInt32(instance + Flag)) > 0;
		memory.WriteUInt32(instance + Visible, flagged ? 1u : 0u);
		int count = unchecked((int)memory.ReadUInt32(instance + Count));
		if (count <= 0)
			memory.WriteUInt32(instance + Target, 0);
		else if (flagged)
			memory.WriteUInt32(instance + Target, 5);
		else
			memory.WriteUInt32(instance + Target, count > 1 ? 3u : 0xAu);
		memory.WriteUInt32(instance + Fade, GetLobbyEvent(host) == unchecked((int)memory.ReadUInt32(instance + Target)) ? 3u : 0u);
	}

	/// <summary>
	/// 0x00655A90: the lobby event number, with event 9 folded into 3.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The event number.</returns>
	[Original(0x00655A90)]
	public static int GetLobbyEvent(IBirdFlightHost host)
	{
		int lobbyEvent = host.GetLobbyEvent();
		return lobbyEvent == 3 || lobbyEvent == 9 ? 3 : lobbyEvent;
	}

	/// <summary>
	/// 0x006559D0: moves the fade state (+0x98) on: 0 becomes 2 when the lobby event is the target, 2 raises the scale (+0x9C) by 0.1 up to 1.0 and then becomes 3.
	/// State 1 lowers the scale until it is no longer above zero and then becomes 0; any other state becomes 1 once the lobby event leaves the target.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006559D0)]
	public static void UpdateFade(uint instance, INativeMemory memory, IBirdFlightHost host)
	{
		uint state = memory.ReadUInt32(instance + Fade);
		if (state == 0)
		{
			if (GetLobbyEvent(host) == unchecked((int)memory.ReadUInt32(instance + Target)))
				memory.WriteUInt32(instance + Fade, 2);
			return;
		}
		if (state == 2)
		{
			double value = (double)Single(memory, 0x0093756C) + Single(memory, instance + Scale);
			if (!(value >= Single(memory, 0x00937568)))
			{
				memory.WriteUInt32(instance + Scale, Bits(value));
				return;
			}
			memory.WriteUInt32(instance + Fade, 3);
			memory.WriteUInt32(instance + Scale, 0x3F800000);
			return;
		}
		if (state == 1)
		{
			double value = (double)Single(memory, 0x00937574) + Single(memory, instance + Scale);
			if (value > Single(memory, 0x00937570))
			{
				memory.WriteUInt32(instance + Scale, Bits(value));
				return;
			}
			memory.WriteUInt32(instance + Fade, 0);
			memory.WriteUInt32(instance + Scale, 0);
			return;
		}
		if (GetLobbyEvent(host) != unchecked((int)memory.ReadUInt32(instance + Target)))
			memory.WriteUInt32(instance + Fade, 1);
	}

	/// <summary>
	/// 0x00655880: one update step: the fade, the path frame advance (back to zero when the path ends) and the walk frame advance (zero past the idle motion's last frame).
	/// When the timer runs out it also transforms the zero vector through the pigeon's local matrix and draws a new random timer.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00655880)]
	public static void Update(uint instance, INativeMemory memory, IBirdFlightHost host)
	{
		UpdateFade(instance, memory, host);
		uint record = TuningTable + memory.ReadUInt32(instance + Variant) * TuningStride;
		memory.WriteUInt32(instance + PathFrame, Bits((double)Single(memory, instance + PathFrame) + Single(memory, record + 4)));
		if (FollowPath(instance, memory, host) == 0)
			memory.WriteUInt32(instance + PathFrame, 0);
		record = TuningTable + memory.ReadUInt32(instance + Variant) * TuningStride;
		double walk = (double)Single(memory, instance + Walk) + Single(memory, record + 8);
		memory.WriteUInt32(instance + Walk, Bits(walk));
		double last = LastFrame(memory, 0x009373F8, memory.ReadUInt32(memory.ReadUInt32(instance + IdleMotion) + 4));
		if (!(last >= walk))
			memory.WriteUInt32(instance + Walk, 0);
		int timer = unchecked((int)memory.ReadUInt32(instance + Timer)) - 1;
		memory.WriteUInt32(instance + Timer, unchecked((uint)timer));
		if (timer >= 0)
			return;
		Span<uint> matrix = stackalloc uint[12];
		Span<uint> point = stackalloc uint[3];
		host.SetIdentity(matrix);
		host.AddTranslation(matrix, instance + Position);
		host.RotateLocalMatrixY(matrix, memory.ReadUInt32(instance + Rotation));
		host.AddTranslation(matrix, instance + Anchor);
		host.TransformPoint(matrix, point);
		memory.WriteUInt32(instance + Timer, unchecked((uint)RandomTimer(memory, host)));
	}

	/// <summary>
	/// 0x00655AA8: samples the path motion's point at the current frame (stored at +0xBC) and a look-ahead frame, and turns the pitch (+0xCC) and heading (+0xC8) toward the direction between them.
	/// The roll (+0xD0) and its step (+0xD4) then follow how far the heading still has to turn: past 0x30 either way they build up by 0x40 per step (roll held to +-0x2000), otherwise the roll relaxes by 0x100.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the look-ahead sample (zero when it was clamped to the last frame).</returns>
	[Original(0x00655AA8)]
	public static uint FollowPath(uint instance, INativeMemory memory, IBirdFlightHost host)
	{
		Span<uint> current = stackalloc uint[3];
		Span<uint> ahead = stackalloc uint[3];
		Span<uint> direction = stackalloc uint[3];
		uint model = memory.ReadUInt32(instance + Model);
		uint motion = memory.ReadUInt32(instance + PathMotion);
		host.SampleMotionPoint(model, motion, memory.ReadUInt32(instance + PathFrame), current);
		for (uint k = 0; k < 3; k++)
			memory.WriteUInt32(instance + Anchor + 4 * k, current[(int)k]);
		uint record = TuningTable + memory.ReadUInt32(instance + Variant) * TuningStride;
		uint lookAhead = Bits((double)Single(memory, instance + PathFrame) + Single(memory, record + 0xC));
		uint result = host.SampleMotionPoint(model, motion, lookAhead, ahead);
		ahead.CopyTo(direction);
		host.SubtractVector(direction, current);
		host.DirectionToAngles(direction, 0, out int pitch, out _);
		record = TuningTable + memory.ReadUInt32(instance + Variant) * TuningStride;
		uint step = memory.ReadUInt32(record + 0x10);
		uint turned = host.StepAngle(memory.ReadUInt32(instance + Pitch), unchecked((uint)pitch), step);
		double dx = (double)BitConverter.UInt32BitsToSingle(ahead[0]) - BitConverter.UInt32BitsToSingle(current[0]);
		double dz = (double)BitConverter.UInt32BitsToSingle(ahead[2]) - BitConverter.UInt32BitsToSingle(current[2]);
		uint previous = memory.ReadUInt32(instance + Heading);
		memory.WriteUInt32(instance + Pitch, turned);
		uint azimuth = unchecked((uint)FloatingPointMath.TruncateToInt32(Math.Atan2(dx, dz) * Double(memory, 0x009373F0) / Double(memory, 0x009373E8)));
		memory.WriteUInt32(instance + Heading, host.StepAngle(previous, azimuth, memory.ReadUInt32(TuningTable + memory.ReadUInt32(instance + Variant) * TuningStride + 0x10)));
		int difference = host.AngleDifference(previous, azimuth);
		int roll = unchecked((int)memory.ReadUInt32(instance + Roll));
		if (difference > 0x30)
		{
			int speed = unchecked((int)memory.ReadUInt32(instance + RollStep));
			speed = (speed < 0 ? speed : 0) - 0x40;
			if (speed <= -0x200)
				speed = -0x200;
			memory.WriteUInt32(instance + RollStep, unchecked((uint)speed));
			roll = unchecked(roll + speed);
			memory.WriteUInt32(instance + Roll, unchecked((uint)(roll < -0x2000 ? -0x2000 : roll)));
		}
		else if (difference < -0x30)
		{
			int speed = unchecked((int)memory.ReadUInt32(instance + RollStep));
			speed = (speed > 0 ? speed : 0) + 0x40;
			if (speed >= 0x200)
				speed = 0x200;
			memory.WriteUInt32(instance + RollStep, unchecked((uint)speed));
			roll = unchecked(roll + speed);
			memory.WriteUInt32(instance + Roll, unchecked((uint)(roll > 0x2000 ? 0x2000 : roll)));
		}
		else
		{
			memory.WriteUInt32(instance + RollStep, 0);
			if (roll > 0x100)
				roll -= 0x100;
			else
			{
				if (!(roll < -0x100))
					roll = -0x100;
				roll += 0x100;
			}
			memory.WriteUInt32(instance + Roll, unchecked((uint)roll));
		}
		return result;
	}

	/// <summary>
	/// 0x00655CEC: the draw: when the pause check returns 1 and the debug global is clear it first draws the motion path as debug lines, one frame at a time.
	/// Then, when the fade state is not 0 and the texture list exists, it draws the model posed by the idle motion at the walk frame (scaled by +0x9C unless the fade state is 3).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00655CEC)]
	public static void Draw(uint instance, INativeMemory memory, IBirdFlightHost host)
	{
		if (host.IsPaused() == 1 && memory.ReadUInt32(DebugGlobal) == 0)
			DrawPath(instance, memory, host);
		if (memory.ReadUInt32(instance + Fade) == 0)
			return;
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures == 0)
			return;
		host.BindTextures(textures);
		host.PushMatrix();
		host.TranslateMatrix(instance + Position);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + Rotation));
		host.TranslateMatrix(instance + Anchor);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + Heading));
		host.RotateMatrixZ(0, memory.ReadUInt32(instance + Roll));
		if (memory.ReadUInt32(instance + Fade) != 3)
		{
			uint scale = memory.ReadUInt32(instance + Scale);
			host.ScaleMatrix(scale, scale, scale);
		}
		host.DrawPosedModel(memory.ReadUInt32(instance + Model), memory.ReadUInt32(instance + IdleMotion), memory.ReadUInt32(instance + Walk));
		host.PopMatrix();
	}

	/// <summary>The debug path of the draw: posed points at consecutive frames joined by lines until the motion's last frame.</summary>
	private static void DrawPath(uint instance, INativeMemory memory, IBirdFlightHost host)
	{
		Span<uint> first = stackalloc uint[3];
		Span<uint> second = stackalloc uint[3];
		float frame = Single(memory, 0x00937564);
		uint model = memory.ReadUInt32(instance + Model);
		uint motion = memory.ReadUInt32(instance + PathMotion);
		bool more;
		do
		{
			double value = frame;
			double last = LastFrame(memory, 0x009373E0, memory.ReadUInt32(motion + 4));
			if (!(last >= value))
				value = last;
			host.SetMotionFrame(motion, Bits(value));
			host.GetPosedPoint(model, first);
			double next = (double)frame + Single(memory, 0x00937560);
			frame = (float)next;
			more = true;
			last = LastFrame(memory, 0x009373E0, memory.ReadUInt32(motion + 4));
			if (!(last >= next))
			{
				next = last;
				more = false;
			}
			host.SetMotionFrame(motion, Bits(next));
			host.GetPosedPoint(model, second);
			host.PushMatrix();
			host.TranslateMatrix(instance + Position);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + Rotation));
			host.DrawDebugLine(first, second, 0xFFF0F0F0);
			host.PopMatrix();
		}
		while (more);
	}

	/// <summary>
	/// 0x00655EC8: clears the heading, pitch and roll words, poses the path motion at frame 0 and stores the point at +0xBC.
	/// It then samples the look-ahead point and sets the heading (+0xC8) and pitch (+0xCC) from the direction between the two points.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the look-ahead sample.</returns>
	[Original(0x00655EC8)]
	public static uint InitializePose(uint instance, INativeMemory memory, IBirdFlightHost host) =>
		BirdPose.Initialize(instance, Heading, 0x0093755C, 0x009373C8, 0x00937514, 0x009373D8, 0x009373D0, memory, host);

	/// <summary>
	/// 0x0065600C: constructs the pigeon model archive from its loader record (when the allocation worked) and stores it, or zero, in the archive global.
	/// The lobby texture list goes into the texture global.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065600C)]
	public static void LoadResources(INativeMemory memory, IBirdFlightHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.GetLobbyTextures());
	}
}

/// <summary>The pose set-up shared by the pigeon and the jungle seagull and bird: all offsets lie around the heading field.</summary>
internal static class BirdPose
{
	/// <summary>
	/// Clears the four words from the heading, poses the motion at the start frame (clamped to its last frame) and stores the posed point at heading-0xC.
	/// It then samples the look-ahead point of the variant at heading+0x10 and turns the direction between the points into the pitch and the heading.
	/// </summary>
	public static uint Initialize(uint instance, uint heading, uint startFrame, uint fixupTable, uint lookAheadTable, uint multiplier, uint divisor,
		INativeMemory memory, IBirdFlightHost host)
	{
		uint model = memory.ReadUInt32(instance + heading - 0x20);
		uint motion = memory.ReadUInt32(instance + heading - 0x18);
		memory.WriteUInt32(instance + heading, 0);
		memory.WriteUInt32(instance + heading + 4, 0);
		memory.WriteUInt32(instance + heading + 8, 0);
		memory.WriteUInt32(instance + heading + 12, 0);
		double frame = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(startFrame));
		int lastIndex = unchecked((int)memory.ReadUInt32(motion + 4) - 1);
		double last = lastIndex + (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(fixupTable + ((uint)lastIndex >> 31) * 4));
		if (!(last >= frame))
			frame = last;
		host.SetMotionFrame(motion, BitConverter.SingleToUInt32Bits((float)frame));
		Span<uint> current = stackalloc uint[3];
		Span<uint> ahead = stackalloc uint[3];
		Span<uint> direction = stackalloc uint[3];
		host.GetPosedPoint(model, current);
		for (uint k = 0; k < 3; k++)
			memory.WriteUInt32(instance + heading - 0xC + 4 * k, current[(int)k]);
		uint variant = memory.ReadUInt32(instance + heading + 0x10);
		uint result = host.SampleMotionPoint(model, motion, memory.ReadUInt32(lookAheadTable + variant * 20), ahead);
		ahead.CopyTo(direction);
		host.SubtractVector(direction, current);
		host.DirectionToAngles(direction, instance + heading + 4, out int pitch, out _);
		memory.WriteUInt32(instance + heading + 4, unchecked((uint)pitch));
		double dx = (double)BitConverter.UInt32BitsToSingle(ahead[0]) - BitConverter.UInt32BitsToSingle(current[0]);
		double dz = (double)BitConverter.UInt32BitsToSingle(ahead[2]) - BitConverter.UInt32BitsToSingle(current[2]);
		double scale = BitConverter.UInt64BitsToDouble(memory.ReadUInt32(multiplier) | (ulong)memory.ReadUInt32(multiplier + 4) << 32);
		double turn = BitConverter.UInt64BitsToDouble(memory.ReadUInt32(divisor) | (ulong)memory.ReadUInt32(divisor + 4) << 32);
		memory.WriteUInt32(instance + heading, unchecked((uint)FloatingPointMath.TruncateToInt32(Math.Atan2(dx, dz) * scale / turn)));
		return result;
	}
}
