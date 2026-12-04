using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the path-following model objects (the vtables <c>0x00B3202C</c> and <c>0x00B32060</c>) and of their draws and resource releases.</summary>
public interface IPathFollowHost
{
	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateObject(int size);

	/// <summary>0x00653C74: the path-following base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument (the task list).</param>
	/// <param name="second">The second argument.</param>
	void ConstructPathBase(uint instance, uint first, uint second);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The motion record, whose frame count sits at +4.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00656280: resets the first variant's pose fields and samples its path (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void InitializePose(uint instance);

	/// <summary>0x006560A0: resets the second variant's pose fields and samples its path (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void InitializePoseSecond(uint instance);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	/// <returns>A value in 0..0x7FFF.</returns>
	int NextRandom();

	/// <summary>0x004F7C84: whether the debug view is on (returns 1 when a mode other than 2 and 4 is active; no arguments).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsDebugViewActive();

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the depth axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateZ(uint matrix, uint angle);

	/// <summary>0x0083046C: draws a model posed by a motion at a frame (cdecl, three arguments; the frame is a float).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame (float bits).</param>
	void DrawMotionModel(uint model, uint motion, uint frame);

	/// <summary>0x008304C8: sets the current frame of a motion (motion in <c>ecx</c>, one float argument, ret 4).</summary>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame.</param>
	void SetMotionFrame(uint motion, float frame);

	/// <summary>0x0082FACC: reads the transforms of a model's nodes into four stack records (model in <c>ecx</c>, the first record in <c>edx</c>, three record pointers on the stack, ret 0xC).</summary>
	/// <param name="model">The model.</param>
	void QueryModelFrame(uint model);

	/// <summary>0x0061CDB0: a one-byte no-op that takes four cdecl arguments (two stack records and two colors).</summary>
	/// <param name="first">The first color.</param>
	/// <param name="second">The second color.</param>
	void DrawDebugSegment(uint first, uint second);

	/// <summary>0x00829DE0: releases a texture list (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees heap memory (cdecl).</summary>
	/// <param name="pointer">The block.</param>
	void FreeMemory(uint pointer);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x00653FC4: samples a path (thiscall on the object; the model, the path, the float path time and a three-float output record on the stack, ret 0x10).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="model">The model.</param>
	/// <param name="path">The path motion.</param>
	/// <param name="time">The path time (float bits).</param>
	/// <param name="position">Receives the sampled point.</param>
	/// <returns>The result in <c>eax</c>; zero when the time ran past the end.</returns>
	uint SamplePath(uint instance, uint model, uint path, uint time, Span<uint> position);

	/// <summary>0x0082F9C4: subtracts <paramref name="other"/> from <paramref name="vector"/> in place (vector in <c>ecx</c>, other in <c>edx</c>).</summary>
	/// <param name="vector">The vector that is modified.</param>
	/// <param name="other">The vector that is subtracted.</param>
	void SubtractVector(Span<uint> vector, ReadOnlySpan<uint> other);

	/// <summary>0x007A8D98: converts a vector to two turn angles (cdecl, the vector and two output pointers).</summary>
	/// <param name="vector">The vector.</param>
	/// <param name="second">Receives the angle written through the second argument.</param>
	/// <param name="first">Receives the angle written through the third argument.</param>
	void VectorToAngles(ReadOnlySpan<uint> vector, out uint second, out uint first);

	/// <summary>0x007A8C74: moves a turn value toward a target by at most a step (cdecl, three arguments).</summary>
	/// <param name="current">The turn value.</param>
	/// <param name="target">The target.</param>
	/// <param name="step">The largest change.</param>
	/// <returns>The moved turn value.</returns>
	uint StepAngle(uint current, uint target, uint step);

	/// <summary>0x007A900C: the signed 16-bit difference <paramref name="second"/> - <paramref name="first"/> (cdecl, two arguments).</summary>
	/// <param name="first">The subtrahend.</param>
	/// <param name="second">The minuend.</param>
	/// <returns>The sign-extended difference.</returns>
	int AngleDifference(uint first, uint second);

	/// <summary>0x00830CD8: loads the identity into a stack matrix (matrix in <c>ecx</c>).</summary>
	void LoadScratchIdentity();

	/// <summary>0x008316B4: translates the stack matrix by the vector at <paramref name="vector"/> (matrix in <c>ecx</c>, vector in <c>edx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateScratch(uint vector);

	/// <summary>0x0082D8BC: rotates the stack matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateScratchY(uint angle);

	/// <summary>0x00830AA0: transforms the zeroed stack point by the stack matrix in place (matrix in <c>ecx</c>, point in <c>edx</c>, output pointer on the stack, ret 4).</summary>
	void TransformScratchOrigin();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position record.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint first, uint second);
}

/// <summary>
/// The path-following model objects: a model that moves along an archive path (+0xA0, time at +0xA4) while turning toward the point
/// ahead of it, with a debug trail drawn when the debug view is on. The offsets are shared by both variants (vtables <c>0x00B3202C</c> and <c>0x00B32060</c>).
/// </summary>
public static class PathFollowObjects
{
	/// <summary>The vtable of the first variant.</summary>
	public const uint FirstVtable = 0x00B3202C;

	/// <summary>The vtable of the second variant.</summary>
	public const uint SecondVtable = 0x00B32060;

	/// <summary>The archive of the first variant.</summary>
	public const uint FirstArchiveGlobal = 0x00A8F720;

	/// <summary>The texture list of the first variant.</summary>
	public const uint FirstTexturesGlobal = 0x00A8F71C;

	/// <summary>The archive of the second variant.</summary>
	public const uint SecondArchiveGlobal = 0x00A8F718;

	/// <summary>The texture list of the second variant.</summary>
	public const uint SecondTexturesGlobal = 0x00A8F714;

	/// <summary>The texture list of the draw at <c>0x006546F4</c>.</summary>
	public const uint BaseTexturesGlobal = 0x00A8F724;

	/// <summary>The global the debug trail checks; the trail is drawn only while it is zero.</summary>
	public const uint TrailSuppressGlobal = 0x00A16380;

	/// <summary>The task list the factories construct under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The size of the first variant's object.</summary>
	public const int FirstObjectSize = 0xCC;

	/// <summary>The size of the second variant's object.</summary>
	public const int SecondObjectSize = 0xD0;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the heading word.</summary>
	public const uint AngleOffset = 0x60;

	/// <summary>The offset of the raw variant from the spawn data.</summary>
	public const uint RawVariantOffset = 0x84;

	/// <summary>The offset of the second variant's float timer constant.</summary>
	public const uint ConstantOffset = 0x90;

	/// <summary>The offset of the model.</summary>
	public const uint ModelOffset = 0x98;

	/// <summary>The offset of the motion.</summary>
	public const uint MotionOffset = 0x9C;

	/// <summary>The offset of the path motion.</summary>
	public const uint PathOffset = 0xA0;

	/// <summary>The offset of the float path time.</summary>
	public const uint PathTimeOffset = 0xA4;

	/// <summary>The offset of the float motion frame.</summary>
	public const uint FrameOffset = 0xA8;

	/// <summary>The offset of the sampled path point (three floats).</summary>
	public const uint PathPointOffset = 0xAC;

	/// <summary>The offset of the turn toward the path.</summary>
	public const uint HeadingOffset = 0xB8;

	/// <summary>The offset of the pitch toward the path.</summary>
	public const uint PitchOffset = 0xBC;

	/// <summary>The offset of the bank angle.</summary>
	public const uint BankOffset = 0xC0;

	/// <summary>The offset of the bank velocity.</summary>
	public const uint BankVelocityOffset = 0xC4;

	/// <summary>The offset of the variant index (0..2).</summary>
	public const uint VariantOffset = 0xC8;

	/// <summary>The offset of the second variant's countdown.</summary>
	public const uint CountdownOffset = 0xCC;

	/// <summary>The size of one variant record in the tuning tables.</summary>
	public const uint VariantStride = 20;

	/// <summary>The first variant's table (path index, time step, frame step, look-ahead, turn step per variant).</summary>
	public const uint FirstVariantTable = 0x00937490;

	/// <summary>The second variant's table, laid out like <see cref="FirstVariantTable"/>.</summary>
	public const uint SecondVariantTable = 0x009374CC;

	/// <summary>The sound the second variant plays when its countdown ends.</summary>
	public const int CountdownSound = 0x4C0;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static double Double(INativeMemory memory, uint address) =>
		BitConverter.UInt64BitsToDouble(memory.ReadUInt32(address) | ((ulong)memory.ReadUInt32(unchecked(address + 4)) << 32));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static uint Entry(uint table, uint variant, uint field) => unchecked(table + variant * VariantStride + field);

	/// <summary>The frame count of a motion minus one as a float, with the table's correction added for a negative count (the table is at <paramref name="table"/>).</summary>
	private static double LastFrame(INativeMemory memory, uint motion, uint table)
	{
		int last = unchecked((int)memory.ReadUInt32(unchecked(motion + 4)) - 1);
		return (double)last + Single(memory, unchecked(table + ((uint)last >> 31) * 4));
	}

	/// <summary>
	/// The <c>0x00654960</c> constructor of the first variant (ret 8): runs the base constructor, stores <see cref="FirstVtable"/>, takes the model and
	/// motion of entry 0 and the path of the variant's table entry from the archive, and resets the pose (<c>0x00656280</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first constructor argument.</param>
	/// <param name="second">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00654960)]
	public static uint ConstructFirst(uint instance, uint first, uint second, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPathBase(instance, first, second);
		memory.WriteUInt32(instance, FirstVtable);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(FirstArchiveGlobal), 0));
		memory.WriteUInt32(instance + MotionOffset, host.GetArchiveMotion(memory.ReadUInt32(FirstArchiveGlobal), 0));
		uint variant = ClampVariant(memory.ReadUInt32(instance + RawVariantOffset));
		memory.WriteUInt32(instance + VariantOffset, variant);
		uint path = host.GetArchiveMotion(memory.ReadUInt32(FirstArchiveGlobal), memory.ReadUInt32(Entry(FirstVariantTable, variant, 0)));
		memory.WriteUInt32(instance + PathTimeOffset, 0);
		memory.WriteUInt32(instance + PathOffset, path);
		memory.WriteUInt32(instance + FrameOffset, 0);
		host.InitializePose(instance);
		return instance;
	}

	/// <summary>
	/// The <c>0x006548E4</c> factory of the first variant (cdecl, one argument; not in functions.tsv): allocates <see cref="FirstObjectSize"/> bytes and,
	/// when that succeeds, runs <see cref="ConstructFirst"/> with the task list at <see cref="TaskListGlobal"/> and the argument.
	/// </summary>
	/// <param name="argument">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006548E4)]
	public static uint CreateFirst(uint argument, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.AllocateObject(FirstObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		ConstructFirst(instance, memory.ReadUInt32(TaskListGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x00654F80</c> constructor of the second variant (ret 8): like <see cref="ConstructFirst"/> with <see cref="SecondVtable"/>, the second archive
	/// and the pose reset <c>0x006560A0</c>, then it stores 1000.0 at +0x90 and a random countdown at +0xCC.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first constructor argument.</param>
	/// <param name="second">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00654F80)]
	public static uint ConstructSecond(uint instance, uint first, uint second, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPathBase(instance, first, second);
		memory.WriteUInt32(instance, SecondVtable);
		memory.WriteUInt32(instance + ModelOffset, host.GetArchiveModel(memory.ReadUInt32(SecondArchiveGlobal), 0));
		memory.WriteUInt32(instance + MotionOffset, host.GetArchiveMotion(memory.ReadUInt32(SecondArchiveGlobal), 0));
		uint variant = ClampVariant(memory.ReadUInt32(instance + RawVariantOffset));
		memory.WriteUInt32(instance + VariantOffset, variant);
		uint path = host.GetArchiveMotion(memory.ReadUInt32(SecondArchiveGlobal), memory.ReadUInt32(Entry(SecondVariantTable, variant, 0)));
		memory.WriteUInt32(instance + PathTimeOffset, 0);
		memory.WriteUInt32(instance + PathOffset, path);
		memory.WriteUInt32(instance + FrameOffset, 0);
		host.InitializePoseSecond(instance);
		memory.WriteUInt32(instance + ConstantOffset, 0x447A0000);
		memory.WriteUInt32(instance + CountdownOffset, RandomCountdown(memory, host));
		return instance;
	}

	/// <summary>
	/// The <c>0x00654F04</c> factory of the second variant (cdecl, one argument; not in functions.tsv): allocates <see cref="SecondObjectSize"/> bytes and,
	/// when that succeeds, runs <see cref="ConstructSecond"/> with the task list at <see cref="TaskListGlobal"/> and the argument.
	/// </summary>
	/// <param name="argument">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00654F04)]
	public static uint CreateSecond(uint argument, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.AllocateObject(SecondObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		ConstructSecond(instance, memory.ReadUInt32(TaskListGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>The variant index: the raw value (signed) limited to 0..2.</summary>
	private static uint ClampVariant(uint raw)
	{
		int variant = unchecked((int)raw);
		if (variant >= 2)
		{
			variant = 2;
		}

		if (variant <= 0)
		{
			variant = 0;
		}

		return unchecked((uint)variant);
	}

	/// <summary>The second variant's random countdown: <c>rand / 0x9375D4 * 0x9375D0 * 0x9375CC + 0x9375D8</c>, truncated.</summary>
	private static uint RandomCountdown(INativeMemory memory, IPathFollowHost host)
	{
		double value = (double)host.NextRandom() / Single(memory, 0x009375D4) * Single(memory, 0x009375D0) * Single(memory, 0x009375CC) + Single(memory, 0x009375D8);
		return unchecked((uint)FloatingPointMath.TruncateToInt32(value));
	}

	/// <summary>
	/// The <c>0x006548A0</c> resource release of the first variant: releases and frees the texture list at <see cref="FirstTexturesGlobal"/> and clears it,
	/// then deletes the archive at <see cref="FirstArchiveGlobal"/> (<c>0x004066A8</c> with 1) and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006548A0)]
	public static void ReleaseFirst(INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Release(FirstTexturesGlobal, FirstArchiveGlobal, memory, host);
	}

	/// <summary>The <c>0x00654EC0</c> resource release of the second variant: like <see cref="ReleaseFirst"/> with the globals <see cref="SecondTexturesGlobal"/> and <see cref="SecondArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00654EC0)]
	public static void ReleaseSecond(INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Release(SecondTexturesGlobal, SecondArchiveGlobal, memory, host);
	}

	private static void Release(uint texturesGlobal, uint archiveGlobal, INativeMemory memory, IPathFollowHost host)
	{
		uint textures = memory.ReadUInt32(texturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextureList(textures);
			host.FreeMemory(memory.ReadUInt32(texturesGlobal));
			memory.WriteUInt32(texturesGlobal, 0);
		}

		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
		}

		memory.WriteUInt32(archiveGlobal, 0);
	}

	/// <summary>
	/// The <c>0x006546F4</c> draw (thiscall): the shared path draw with the texture list at <see cref="BaseTexturesGlobal"/> and the trail tables 0x00937440, 0x009375FC and 0x009375F8.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006546F4)]
	public static void DrawBase(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Draw(instance, BaseTexturesGlobal, 0x00937440, 0x009375FC, 0x009375F8, memory, host);
	}

	/// <summary>The <c>0x00654D14</c> draw (thiscall) of the first variant: the shared path draw with <see cref="FirstTexturesGlobal"/> and the trail tables 0x00937420, 0x009375E8 and 0x009375E4.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00654D14)]
	public static void DrawFirst(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Draw(instance, FirstTexturesGlobal, 0x00937420, 0x009375E8, 0x009375E4, memory, host);
	}

	/// <summary>The <c>0x00655458</c> draw (thiscall) of the second variant: the shared path draw with <see cref="SecondTexturesGlobal"/> and the trail tables 0x00937400, 0x009375B0 and 0x009375AC.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00655458)]
	public static void DrawSecond(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Draw(instance, SecondTexturesGlobal, 0x00937400, 0x009375B0, 0x009375AC, memory, host);
	}

	private static void Draw(uint instance, uint texturesGlobal, uint frameTable, uint startGlobal, uint stepGlobal, INativeMemory memory, IPathFollowHost host)
	{
		if (host.IsDebugViewActive() == 1 && memory.ReadUInt32(TrailSuppressGlobal) == 0)
		{
			DrawTrail(instance, frameTable, startGlobal, stepGlobal, memory, host);
		}

		host.BindTextures(memory.ReadUInt32(texturesGlobal));
		host.PushMatrix();
		host.Translate(instance + PositionOffset);
		host.RotateY(0, memory.ReadUInt32(instance + AngleOffset));
		host.Translate(instance + PathPointOffset);
		host.RotateY(0, memory.ReadUInt32(instance + HeadingOffset));
		host.RotateZ(0, memory.ReadUInt32(instance + BankOffset));
		host.DrawMotionModel(memory.ReadUInt32(instance + ModelOffset), memory.ReadUInt32(instance + MotionOffset), memory.ReadUInt32(instance + FrameOffset));
		host.PopMatrix();
	}

	/// <summary>
	/// The debug trail: steps a float time from the start constant by the step constant, posing the path motion at each time (limited to its last frame) and
	/// drawing a debug segment at the object's position, until the time passes the last frame.
	/// </summary>
	private static void DrawTrail(uint instance, uint frameTable, uint startGlobal, uint stepGlobal, INativeMemory memory, IPathFollowHost host)
	{
		uint model = memory.ReadUInt32(instance + ModelOffset);
		uint path = memory.ReadUInt32(instance + PathOffset);
		float time = Single(memory, startGlobal);
		bool again;
		do
		{
			double last = LastFrame(memory, path, frameTable);
			host.SetMotionFrame(path, (float)(last >= time ? (double)time : last));
			host.QueryModelFrame(model);
			double sum = (double)time + Single(memory, stepGlobal);
			time = (float)sum;
			last = LastFrame(memory, path, frameTable);
			again = last >= sum;
			host.SetMotionFrame(path, (float)(again ? sum : last));
			host.QueryModelFrame(model);
			host.PushMatrix();
			host.Translate(instance + PositionOffset);
			host.RotateY(0, memory.ReadUInt32(instance + AngleOffset));
			host.DrawDebugSegment(0xFFF0F0F0, 0xFFF0F0F0);
			host.PopMatrix();
		}
		while (again);
	}

	/// <summary>
	/// The <c>0x00654A48</c> step of the first variant (thiscall): advances the path time (+0xA4) and the frame (+0xA8) by the variant's steps, aims along the path
	/// (<see cref="AimFirst"/>), zeroes the path time when that reports the end and zeroes the frame when it passes the last frame of the motion at +0x9C.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00654A48)]
	public static void StepFirst(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Step(instance, FirstVariantTable, 0x00937438, AimFirst, memory, host);
	}

	private static void Step(uint instance, uint table, uint frameTable, Func<uint, INativeMemory, IPathFollowHost, uint> aim, INativeMemory memory, IPathFollowHost host)
	{
		uint variant = memory.ReadUInt32(instance + VariantOffset);
		WriteSingle(memory, instance + PathTimeOffset, (float)((double)Single(memory, instance + PathTimeOffset) + Single(memory, Entry(table, variant, 4))));
		if (aim(instance, memory, host) == 0)
		{
			memory.WriteUInt32(instance + PathTimeOffset, 0);
		}

		variant = memory.ReadUInt32(instance + VariantOffset);
		double frame = (double)Single(memory, instance + FrameOffset) + Single(memory, Entry(table, variant, 8));
		WriteSingle(memory, instance + FrameOffset, (float)frame);
		if (!(LastFrame(memory, memory.ReadUInt32(instance + MotionOffset), frameTable) >= frame))
		{
			memory.WriteUInt32(instance + FrameOffset, 0);
		}
	}

	/// <summary>
	/// The <c>0x006550B4</c> step of the second variant (thiscall): the same advance as <see cref="StepFirst"/> with the second table (<see cref="AimSecond"/>, last-frame table 0x00937418),
	/// then counts down +0xCC and, when it goes below zero, plays <see cref="CountdownSound"/> at the position and draws a new random countdown.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006550B4)]
	public static void StepSecond(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Step(instance, SecondVariantTable, 0x00937418, AimSecond, memory, host);
		int countdown = unchecked((int)memory.ReadUInt32(instance + CountdownOffset) - 1);
		memory.WriteUInt32(instance + CountdownOffset, unchecked((uint)countdown));
		if (countdown >= 0)
		{
			return;
		}

		host.LoadScratchIdentity();
		host.TranslateScratch(instance + PositionOffset);
		host.RotateScratchY(memory.ReadUInt32(instance + AngleOffset));
		host.TranslateScratch(instance + PathPointOffset);
		host.TransformScratchOrigin();
		host.PlaySound(CountdownSound, instance + PositionOffset, 0x7F, 0);
		memory.WriteUInt32(instance + CountdownOffset, RandomCountdownShort(memory, host));
	}

	/// <summary>The second step's random countdown: <c>rand / 0x9375BC * 0x9375B8 * 0x9375B4 + 0x9375C0</c>, truncated.</summary>
	private static uint RandomCountdownShort(INativeMemory memory, IPathFollowHost host)
	{
		double value = (double)host.NextRandom() / Single(memory, 0x009375BC) * Single(memory, 0x009375B8) * Single(memory, 0x009375B4) + Single(memory, 0x009375C0);
		return unchecked((uint)FloatingPointMath.TruncateToInt32(value));
	}

	/// <summary>
	/// The <c>0x00654AD0</c> aim of the first variant (thiscall): samples the path at the current time and slightly ahead (the variant's look-ahead), stores the current point
	/// at +0xAC, turns the pitch (+0xBC) and heading (+0xB8) toward the direction between them and sets the bank (+0xC0) and its velocity (+0xC4) from the heading change.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the second path sample.</returns>
	[Original(0x00654AD0)]
	public static uint AimFirst(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return Aim(instance, FirstVariantTable, 0x00937430, 0x00937428, memory, host);
	}

	/// <summary>The <c>0x00655214</c> aim of the second variant (thiscall): like <see cref="AimFirst"/> with the second table and the angle constants 0x00937410 and 0x00937408.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the second path sample.</returns>
	[Original(0x00655214)]
	public static uint AimSecond(uint instance, INativeMemory memory, IPathFollowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return Aim(instance, SecondVariantTable, 0x00937410, 0x00937408, memory, host);
	}

	private static uint Aim(uint instance, uint table, uint scaleConstant, uint divisorConstant, INativeMemory memory, IPathFollowHost host)
	{
		Span<uint> current = stackalloc uint[3];
		uint model = memory.ReadUInt32(instance + ModelOffset);
		uint path = memory.ReadUInt32(instance + PathOffset);
		host.SamplePath(instance, model, path, memory.ReadUInt32(instance + PathTimeOffset), current);
		memory.WriteUInt32(instance + PathPointOffset, current[0]);
		memory.WriteUInt32(instance + PathPointOffset + 4, current[1]);
		memory.WriteUInt32(instance + PathPointOffset + 8, current[2]);
		uint variant = memory.ReadUInt32(instance + VariantOffset);
		float ahead = (float)((double)Single(memory, instance + PathTimeOffset) + Single(memory, Entry(table, variant, 0xC)));
		Span<uint> target = stackalloc uint[3];
		uint result = host.SamplePath(instance, model, path, BitConverter.SingleToUInt32Bits(ahead), target);
		Span<uint> direction = stackalloc uint[3];
		target.CopyTo(direction);
		host.SubtractVector(direction, current);
		host.VectorToAngles(direction, out uint pitchAngle, out _);
		variant = memory.ReadUInt32(instance + VariantOffset);
		uint heading = memory.ReadUInt32(instance + HeadingOffset);
		memory.WriteUInt32(instance + PitchOffset, host.StepAngle(memory.ReadUInt32(instance + PitchOffset), pitchAngle, memory.ReadUInt32(Entry(table, variant, 0x10))));
		double dx = (double)BitConverter.UInt32BitsToSingle(target[0]) - BitConverter.UInt32BitsToSingle(current[0]);
		double dz = (double)BitConverter.UInt32BitsToSingle(target[2]) - BitConverter.UInt32BitsToSingle(current[2]);
		int wanted = FloatingPointMath.TruncateToInt32(Math.Atan2(dx, dz) * Double(memory, scaleConstant) / Double(memory, divisorConstant));
		variant = memory.ReadUInt32(instance + VariantOffset);
		memory.WriteUInt32(instance + HeadingOffset, host.StepAngle(heading, unchecked((uint)wanted), memory.ReadUInt32(Entry(table, variant, 0x10))));
		int difference = host.AngleDifference(heading, unchecked((uint)wanted));
		if (difference > 0x30)
		{
			int velocity = unchecked((int)memory.ReadUInt32(instance + BankVelocityOffset));
			if (!(velocity < 0))
			{
				velocity = 0;
			}

			velocity = unchecked(velocity - 0x40);
			if (!(velocity > -0x200))
			{
				velocity = -0x200;
			}

			memory.WriteUInt32(instance + BankVelocityOffset, unchecked((uint)velocity));
			int bank = unchecked((int)memory.ReadUInt32(instance + BankOffset) + velocity);
			memory.WriteUInt32(instance + BankOffset, unchecked((uint)(bank < -0x2000 ? -0x2000 : bank)));
		}
		else if (difference < -0x30)
		{
			int velocity = unchecked((int)memory.ReadUInt32(instance + BankVelocityOffset));
			if (!(velocity > 0))
			{
				velocity = 0;
			}

			velocity = unchecked(velocity + 0x40);
			if (!(velocity < 0x200))
			{
				velocity = 0x200;
			}

			memory.WriteUInt32(instance + BankVelocityOffset, unchecked((uint)velocity));
			int bank = unchecked((int)memory.ReadUInt32(instance + BankOffset) + velocity);
			memory.WriteUInt32(instance + BankOffset, unchecked((uint)(bank > 0x2000 ? 0x2000 : bank)));
		}
		else
		{
			int bank = unchecked((int)memory.ReadUInt32(instance + BankOffset));
			memory.WriteUInt32(instance + BankVelocityOffset, 0);
			if (bank > 0x100)
			{
				bank = unchecked(bank - 0x100);
			}
			else
			{
				bank = bank < -0x100 ? unchecked(bank + 0x100) : 0;
			}

			memory.WriteUInt32(instance + BankOffset, unchecked((uint)bank));
		}

		return result;
	}
}
