using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the Dark Falz stage scenery objects (<see cref="DarkFalzScenery"/>, <see cref="DarkFalzBirds"/>,
/// <see cref="DarkFalzTower"/> and <see cref="DarkFalzRocks"/>): base task set-up and tear-down, the shared model archive,
/// memory, and the matrix-stack and model-drawing routines.
/// </summary>
public interface IDarkFalzSceneryHost
{
	/// <summary>0x007BA278: the shared render-task base constructor (thiscall, parent).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task (the original passes <see cref="DarkFalzScenery.ParentRoot"/>).</param>
	void ConstructTaskBase(byte[] instance, uint parent);

	/// <summary>0x00613A28: the scenery base destructor (restores vtable <c>0x00B252E0</c> and runs the task base destructor).</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees an object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>0x00857E98: frees a heap block (cdecl).</summary>
	/// <param name="block">The block address.</param>
	void FreeMemory(uint block);

	/// <summary>0x004066A8: the model archive's deleting destructor (thiscall on the archive, flags).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags (always 1 here).</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x007BA33C: copies the spawn record (position, rotation, scale and parameters) into the object; called through vtable slot <c>+0x14</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address.</param>
	void ApplySpawn(byte[] instance, uint spawn);

	/// <summary>0x005B8610: returns the model of a loader entry (thiscall on the loader).</summary>
	/// <param name="loader">The loader (the model archive).</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint loader, int index);

	/// <summary>0x005B8624: returns the texture list of a loader entry (thiscall on the loader).</summary>
	/// <param name="loader">The loader (the model archive).</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint loader, int index);

	/// <summary>0x008581C5: allocates memory (cdecl operator new).</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The block address.</returns>
	uint Allocate(int size);

	/// <summary>Vtable slot <c>+0x24</c> of the object (thiscall with two arguments; <c>0x007BA468</c> for these vtables).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at <c>+0x90</c>.</param>
	/// <param name="second">The dword at <c>+0x94</c>.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(byte[] instance, uint first, uint second);

	/// <summary>0x0082D7B0: pushes a copy of the current matrix.</summary>
	void PushMatrixCopy();

	/// <summary>0x0082D838: translates the current matrix by a vector (vector address in <c>ecx</c>).</summary>
	/// <param name="vector">The twelve-byte vector.</param>
	void TranslateByVector(ReadOnlySpan<byte> vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x00830B74: translates a matrix by three components (matrix in <c>ecx</c>, three stack arguments).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="x">The X offset.</param>
	/// <param name="y">The Y offset.</param>
	/// <param name="z">The Z offset.</param>
	void Translate(uint matrix, float x, float y, float z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the X axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x00830C04: rotates a matrix around the Z axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x0083BD00: draws an animated model (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawMotionModel(uint model, uint motion, uint frame);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D990: pushes a matrix on the matrix stack (source in <c>ecx</c>).</summary>
	/// <param name="source">The matrix to push.</param>
	void PushMatrix(uint source);

	/// <summary>0x0082EAB8: transforms a vector by a matrix (matrix in <c>ecx</c>, input address in <c>edx</c>, output address on the stack).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="source">The input vector's address.</param>
	/// <param name="destination">The output vector's address.</param>
	/// <param name="x">The input X.</param>
	/// <param name="y">The input Y.</param>
	/// <param name="z">The input Z.</param>
	/// <returns>The transformed vector the original writes to <paramref name="destination"/>.</returns>
	(float X, float Y, float Z) TransformVector(uint matrix, uint source, uint destination, float x, float y, float z);

	/// <summary>0x0082EB80: pops a number of matrices (count in <c>ecx</c>).</summary>
	/// <param name="count">The number of matrices.</param>
	void PopMatrices(int count);
}

/// <summary>
/// The shared base of the Dark Falz stage scenery objects (vtable <c>0x00B252E0</c>) built from the <c>bm_o_boss4.bml</c>
/// model archive (<c>df_obj_bird</c>, <c>df_obj_iwa_l/m/s1/s2</c> rocks, <c>fd_obj810_df2_tower</c>): its constructor, the
/// shared archive and the archive release.
/// </summary>
public static partial class DarkFalzScenery
{
	/// <summary>The base vtable the base constructor stores at +0.</summary>
	public const uint BaseVtable = 0x00B252E0;

	/// <summary>The vtable offset (+0).</summary>
	public const int VtableOffset = 0x00;

	/// <summary>The type-name word offset (+4).</summary>
	public const int TypeNameOffset = 0x04;

	/// <summary>The texture list offset (+0x24).</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The model offset (+0x34).</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The position vector offset (+0x38).</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the two draw-check dwords (+0x90, +0x94) passed to vtable slot <c>+0x24</c>.</summary>
	public const int DrawCheckOffset = 0x90;

	/// <summary>The draw-check value the base constructor stores at +0x90 (<c>2000.0f</c>).</summary>
	public const uint DrawRangeBits = 0x44FA0000;

	/// <summary>Gets or sets the parent task the base constructor attaches to (<c>0x00ACA350</c>).</summary>
	public static uint ParentRoot
	{
		get => MapObjectGlobals.FieldObjectParent;
		set => MapObjectGlobals.FieldObjectParent = value;
	}

	/// <summary>Gets or sets the shared <c>bm_o_boss4.bml</c> model archive at <c>0x00A8EA78</c> (0 when not loaded).</summary>
	public static uint Archive
	{
		get => Boss4MapObject.Model;
		set => Boss4MapObject.Model = value;
	}

	/// <summary>Gets or sets the type-table word at <c>0x009C4954</c> the base constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4954)]
	public static uint TypeName { get; set; } = 0x00A8EA88;

	/// <summary>
	/// The <c>0x00613BFC</c> base constructor: runs the render-task base constructor (0x7BA278) with <see cref="ParentRoot"/>,
	/// stores <see cref="BaseVtable"/>, <see cref="TypeName"/>, the draw range <c>2000.0f</c> at +0x90 and 0 at +0x94.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613BFC)]
	public static void ConstructBase(byte[] instance, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTaskBase(instance, ParentRoot);
		Write(instance, VtableOffset, BaseVtable);
		Write(instance, TypeNameOffset, TypeName);
		Write(instance, DrawCheckOffset, DrawRangeBits);
		Write(instance, DrawCheckOffset + 4, 0);
	}

	/// <summary>The <c>0x00613BDC</c> unloader: when <see cref="Archive"/> is set, deletes it (0x4066A8 with flags 1) and clears it.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x00613BDC)]
	public static void ReleaseArchive(IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = Archive;
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		Archive = 0;
	}

	/// <summary>
	/// The draw-check head shared by the draw routines: calls vtable slot <c>+0x24</c> with the dwords at +0x90 and +0x94.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the object may be drawn.</returns>
	internal static bool MayDraw(byte[] instance, IDarkFalzSceneryHost host) =>
		host.CheckDraw(instance, Read(instance, DrawCheckOffset), Read(instance, DrawCheckOffset + 4)) != 0;

	internal static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	internal static int ReadInt(byte[] instance, int offset) => BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset));

	internal static float ReadFloat(byte[] instance, int offset) => BitConverter.UInt32BitsToSingle(Read(instance, offset));

	internal static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);

	internal static void WriteFloat(byte[] instance, int offset, float value) => Write(instance, offset, BitConverter.SingleToUInt32Bits(value));

	internal static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	internal static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	internal static byte[] ReadVector(INativeMemory memory, uint address)
	{
		byte[] vector = new byte[12];
		for (int k = 0; k < 3; k++)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(vector.AsSpan(4 * k), memory.ReadUInt32(unchecked(address + (uint)(4 * k))));
		}
		return vector;
	}
}

/// <summary>
/// The Dark Falz stage bird flock (vtable <c>0x00B2530C</c>, model <c>df_obj_bird</c> with its motion): its draw routine
/// (vtable slot 2) and update (vtable slot 1). The flock flies toward random points around its home position.
/// </summary>
public static partial class DarkFalzBirds
{
	/// <summary>The vtable of the bird flock.</summary>
	public const uint Vtable = 0x00B2530C;

	/// <summary>The yaw angle offset (+0x60).</summary>
	public const int YawOffset = 0x60;

	/// <summary>The home position offset (+0x50).</summary>
	public const int HomeOffset = 0x50;

	/// <summary>The motion offset (+0x98).</summary>
	public const int MotionOffset = 0x98;

	/// <summary>The frame count offset (float, +0x9C).</summary>
	public const int FrameCountOffset = 0x9C;

	/// <summary>The frame step offset (float, +0xA0).</summary>
	public const int FrameStepOffset = 0xA0;

	/// <summary>The current frame offset (float, +0xA4).</summary>
	public const int FrameOffset = 0xA4;

	/// <summary>The flying speed offset (float, +0xA8).</summary>
	public const int SpeedOffset = 0xA8;

	/// <summary>The vertical spread of a new target (float, +0xAC).</summary>
	public const int HeightSpreadOffset = 0xAC;

	/// <summary>The horizontal spread of a new target, also the squared arrival distance (float, +0xB0).</summary>
	public const int ReachOffset = 0xB0;

	/// <summary>The state offset (+0xB4: 0 pick a target, 1 fly toward it).</summary>
	public const int StateOffset = 0xB4;

	/// <summary>The bird count offset (+0xB8).</summary>
	public const int CountOffset = 0xB8;

	/// <summary>The offset of the pointer to the per-bird offset vectors (+0xBC).</summary>
	public const int OffsetsOffset = 0xBC;

	/// <summary>The offset of the pointer to the per-bird yaw angles (+0xC0).</summary>
	public const int AnglesOffset = 0xC0;

	/// <summary>The target position offset (+0xC4).</summary>
	public const int TargetOffset = 0xC4;

	/// <summary>The bob amplitude offset (float, +0xD0).</summary>
	public const int BobAmplitudeOffset = 0xD0;

	/// <summary>The bob height offset (float, +0xD4).</summary>
	public const int BobHeightOffset = 0xD4;

	/// <summary>The bob phase step offset (+0xDC).</summary>
	public const int BobStepOffset = 0xDC;

	/// <summary>The bob phase offset (+0xE0).</summary>
	public const int BobPhaseOffset = 0xE0;

	/// <summary>The flight timer offset (+0xE4).</summary>
	public const int TimerOffset = 0xE4;

	/// <summary>The matrix the update pushes before rotating (<c>0x00A21740</c>).</summary>
	public const uint IdentityMatrix = 0x00A21740;

	/// <summary>The address of <see cref="ScratchStep"/>.</summary>
	public const uint ScratchStepAddress = 0x00AAB4E4;

	/// <summary>The address of <see cref="ScratchOffset"/>.</summary>
	public const uint ScratchOffsetAddress = 0x00AAB4F0;

	/// <summary>Gets or sets the raw bits of the scratch step vector at <c>0x00AAB4E4</c> (three floats).</summary>
	[OriginalGlobal(0x00AAB4E4)]
	public static uint[] ScratchStep { get; set; } = new uint[3];

	/// <summary>Gets or sets the raw bits of the scratch offset vector at <c>0x00AAB4F0</c> (three floats).</summary>
	[OriginalGlobal(0x00AAB4F0)]
	public static uint[] ScratchOffset { get; set; } = new uint[3];

	/// <summary>
	/// The <c>0x00613C34</c> draw routine: when the draw check passes, pushes the matrix, translates by the position,
	/// binds the textures (+0x24), and for each of the +0xB8 birds pushes the matrix, translates by (0, bob height, 0),
	/// translates by the bird's offset vector, rotates by the flock yaw and the bird's yaw, draws the animated model
	/// (+0x34, motion +0x98, frame +0xA4) and pops; then pops the outer matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the per-bird arrays.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613C34)]
	public static void Render(byte[] instance, INativeMemory memory, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!DarkFalzScenery.MayDraw(instance, host))
		{
			return;
		}
		host.PushMatrixCopy();
		host.TranslateByVector(instance.AsSpan(DarkFalzScenery.PositionOffset, 12));
		host.BindTextures(DarkFalzScenery.Read(instance, DarkFalzScenery.TexturesOffset));
		for (int i = 0; i < DarkFalzScenery.ReadInt(instance, CountOffset); i++)
		{
			host.PushMatrixCopy();
			host.Translate(0, 0.0f, DarkFalzScenery.ReadFloat(instance, BobHeightOffset), 0.0f);
			uint offsets = DarkFalzScenery.Read(instance, OffsetsOffset);
			host.TranslateByVector(DarkFalzScenery.ReadVector(memory, unchecked(offsets + (uint)(12 * i))));
			host.RotateMatrixY(0, DarkFalzScenery.Read(instance, YawOffset));
			host.RotateMatrixY(0, memory.ReadUInt32(unchecked(DarkFalzScenery.Read(instance, AnglesOffset) + (uint)(4 * i))));
			host.DrawMotionModel(DarkFalzScenery.Read(instance, DarkFalzScenery.ModelOffset), DarkFalzScenery.Read(instance, MotionOffset),
				DarkFalzScenery.Read(instance, FrameOffset));
			host.PopMatrix();
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x00613D08</c> update: advances the motion frame (wrapping past the frame count), advances the bob phase and
	/// sets the bob height to sine(phase) times the amplitude; in state 0 picks a new target (home plus a random offset
	/// rotated by a random yaw) and enters state 1; in state 1 turns the yaw toward the target by at most 0x100, moves
	/// forward by the speed, and drops back to state 0 once within reach or after 151 frames.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="rand">The C runtime <c>rand</c> (0x8587A5).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613D08)]
	public static void Update(byte[] instance, Func<int> rand, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(rand);
		ArgumentNullException.ThrowIfNull(host);
		double frame = (double)DarkFalzScenery.ReadFloat(instance, FrameOffset) + DarkFalzScenery.ReadFloat(instance, FrameStepOffset);
		float frames = DarkFalzScenery.ReadFloat(instance, FrameCountOffset);
		DarkFalzScenery.WriteFloat(instance, FrameOffset, frames >= frame ? (float)frame : (float)(frame - frames));
		int phase = unchecked(DarkFalzScenery.ReadInt(instance, BobPhaseOffset) + DarkFalzScenery.ReadInt(instance, BobStepOffset));
		DarkFalzScenery.Write(instance, BobPhaseOffset, unchecked((uint)phase));
		DarkFalzScenery.WriteFloat(instance, BobHeightOffset,
			(float)(FixedPointTrigonometry.Sine(phase) * DarkFalzScenery.ReadFloat(instance, BobAmplitudeOffset)));
		int state = DarkFalzScenery.ReadInt(instance, StateOffset);
		if (state == 0)
		{
			DarkFalzScenery.Write(instance, StateOffset, 1);
			ScratchOffset[0] = 0;
			ScratchOffset[1] = BitConverter.SingleToUInt32Bits((float)(rand() / 32768.0 * DarkFalzScenery.ReadFloat(instance, HeightSpreadOffset)));
			ScratchOffset[2] = BitConverter.SingleToUInt32Bits((float)(rand() / 32768.0 * DarkFalzScenery.ReadFloat(instance, ReachOffset)));
			host.PushMatrix(IdentityMatrix);
			int yaw = FloatingPointMath.TruncateToInt32(rand() / 32768.0 * 360.0 * 65536.0 / 360.0);
			host.RotateMatrixY(0, unchecked((uint)yaw));
			Transform(ScratchOffset, ScratchOffsetAddress, host);
			host.PopMatrices(1);
			for (int k = 0; k < 3; k++)
			{
				DarkFalzScenery.Write(instance, TargetOffset + 4 * k, DarkFalzScenery.Read(instance, HomeOffset + 4 * k));
			}
			AddVector(instance, TargetOffset, ScratchOffset);
			return;
		}
		if (state != 1)
		{
			return;
		}
		for (int k = 0; k < 3; k++)
		{
			float component = DarkFalzScenery.ReadFloat(instance, TargetOffset + 4 * k) - DarkFalzScenery.ReadFloat(instance, DarkFalzScenery.PositionOffset + 4 * k);
			ScratchOffset[k] = BitConverter.SingleToUInt32Bits(component);
		}
		int heading = FloatingPointMath.TruncateToInt32(
			Math.Atan2(BitConverter.UInt32BitsToSingle(ScratchOffset[0]), BitConverter.UInt32BitsToSingle(ScratchOffset[2])) * 65536.0 / 6.283184051513672);
		ushort turned = Angle.StepTowards(unchecked((ushort)DarkFalzScenery.Read(instance, YawOffset)), unchecked((ushort)heading), 0x100);
		DarkFalzScenery.Write(instance, YawOffset, turned);
		ScratchStep[1] = 0;
		ScratchStep[0] = 0;
		ScratchStep[2] = DarkFalzScenery.Read(instance, SpeedOffset);
		host.PushMatrix(IdentityMatrix);
		host.RotateMatrixY(0, DarkFalzScenery.Read(instance, YawOffset));
		Transform(ScratchStep, ScratchStepAddress, host);
		host.PopMatrices(1);
		AddVector(instance, DarkFalzScenery.PositionOffset, ScratchStep);
		Vector3 target = ReadVector3(instance, TargetOffset);
		double distance = target.PlanarDistanceSquared(ReadVector3(instance, DarkFalzScenery.PositionOffset));
		int timer = DarkFalzScenery.ReadInt(instance, TimerOffset);
		if (!(distance >= DarkFalzScenery.ReadFloat(instance, ReachOffset)) || timer > 0x96)
		{
			DarkFalzScenery.Write(instance, StateOffset, 0);
			DarkFalzScenery.Write(instance, TimerOffset, 0);
			return;
		}
		DarkFalzScenery.Write(instance, TimerOffset, unchecked((uint)(timer + 1)));
	}

	private static void Transform(uint[] vector, uint address, IDarkFalzSceneryHost host)
	{
		(float x, float y, float z) = host.TransformVector(0, address, address, BitConverter.UInt32BitsToSingle(vector[0]),
			BitConverter.UInt32BitsToSingle(vector[1]), BitConverter.UInt32BitsToSingle(vector[2]));
		vector[0] = BitConverter.SingleToUInt32Bits(x);
		vector[1] = BitConverter.SingleToUInt32Bits(y);
		vector[2] = BitConverter.SingleToUInt32Bits(z);
	}

	/// <summary>The in-place vector add of 0x0082EBAC (destination in <c>ecx</c>, addend in <c>edx</c>).</summary>
	private static void AddVector(byte[] instance, int offset, uint[] addend)
	{
		for (int k = 0; k < 3; k++)
		{
			DarkFalzScenery.WriteFloat(instance, offset + 4 * k,
				DarkFalzScenery.ReadFloat(instance, offset + 4 * k) + BitConverter.UInt32BitsToSingle(addend[k]));
		}
	}

	private static Vector3 ReadVector3(byte[] instance, int offset) =>
		new(DarkFalzScenery.ReadFloat(instance, offset), DarkFalzScenery.ReadFloat(instance, offset + 4), DarkFalzScenery.ReadFloat(instance, offset + 8));
}

/// <summary>
/// The Dark Falz stage tower (vtable <c>0x00B25338</c>, archive entry 5 <c>fd_obj810_df2_tower</c>): its constructor and destructor.
/// </summary>
public static partial class DarkFalzTower
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25338;

	/// <summary>The archive entry of the tower model.</summary>
	public const int ArchiveEntry = 5;

	/// <summary>The draw-check value the constructor stores at +0x94 (<c>60.0f</c>).</summary>
	public const uint DrawRadiusBits = 0x42700000;

	/// <summary>Gets or sets the type-table word at <c>0x009C495C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C495C)]
	public static uint TypeName { get; set; } = 0x00A8EA80;

	/// <summary>
	/// The <c>0x00614390</c> constructor: the scenery base constructor (<see cref="DarkFalzScenery.ConstructBase"/>), then
	/// <see cref="Vtable"/> and <see cref="TypeName"/>, the spawn record (0x7BA33C), the model of archive entry 5 at +0x34,
	/// <c>60.0f</c> at +0x94 and the entry's textures at +0x24.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address (the stack argument).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00614390)]
	public static void Construct(byte[] instance, uint spawn, IDarkFalzSceneryHost host)
	{
		DarkFalzScenery.ConstructBase(instance, host);
		DarkFalzScenery.Write(instance, DarkFalzScenery.VtableOffset, Vtable);
		DarkFalzScenery.Write(instance, DarkFalzScenery.TypeNameOffset, TypeName);
		host.ApplySpawn(instance, spawn);
		uint model = host.GetLoaderModel(DarkFalzScenery.Archive, ArchiveEntry);
		DarkFalzScenery.Write(instance, DarkFalzScenery.DrawCheckOffset + 4, DrawRadiusBits);
		DarkFalzScenery.Write(instance, DarkFalzScenery.ModelOffset, model);
		DarkFalzScenery.Write(instance, DarkFalzScenery.TexturesOffset, host.GetLoaderTextures(DarkFalzScenery.Archive, ArchiveEntry));
	}

	/// <summary>The <c>0x00613A9C</c> destructor: restores <see cref="Vtable"/> and runs the scenery base destructor (0x613A28).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613A9C)]
	public static void Destroy(byte[] instance, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		DarkFalzScenery.Write(instance, DarkFalzScenery.VtableOffset, Vtable);
		host.DestroyBase(instance);
	}
}

/// <summary>
/// The Dark Falz stage rock field (vtable <c>0x00B25364</c>): one to eight rocks with random archive models (entries 0..3)
/// that rise from the ground at random spots, spinning, and respawn once above 2000 units. Holds six heap arrays: models
/// (+0xA0), textures (+0xA4), positions (+0xA8), rise speeds (+0xAC), rotations (+0xB0) and spins (+0xB4).
/// </summary>
public static partial class DarkFalzRocks
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25364;

	/// <summary>The archive entry of the initial model.</summary>
	public const int ArchiveEntry = 1;

	/// <summary>The spread offset (float, +0x98: spawn base plus 50).</summary>
	public const int SpreadOffset = 0x98;

	/// <summary>The rise speed base offset (float, +0x6C).</summary>
	public const int SpeedBaseOffset = 0x6C;

	/// <summary>The spawn base offset (float, +0x68).</summary>
	public const int SpawnBaseOffset = 0x68;

	/// <summary>The requested rock count offset (+0x84, from the spawn record).</summary>
	public const int RequestedCountOffset = 0x84;

	/// <summary>The rock count offset (+0x9C).</summary>
	public const int CountOffset = 0x9C;

	/// <summary>The offset of the model array pointer (+0xA0).</summary>
	public const int ModelsOffset = 0xA0;

	/// <summary>The offset of the texture array pointer (+0xA4).</summary>
	public const int TexturesOffset = 0xA4;

	/// <summary>The offset of the position array pointer (+0xA8).</summary>
	public const int PositionsOffset = 0xA8;

	/// <summary>The offset of the rise speed array pointer (+0xAC).</summary>
	public const int SpeedsOffset = 0xAC;

	/// <summary>The offset of the rotation array pointer (+0xB0).</summary>
	public const int RotationsOffset = 0xB0;

	/// <summary>The offset of the spin array pointer (+0xB4).</summary>
	public const int SpinsOffset = 0xB4;

	/// <summary>Gets or sets the type-table word at <c>0x009C4960</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4960)]
	public static uint TypeName { get; set; } = 0x00A8EA7C;

	/// <summary>
	/// The <c>0x006148B8</c> constructor: the scenery base constructor, <see cref="Vtable"/> and <see cref="TypeName"/>, the
	/// spawn record (0x7BA33C), the model of archive entry 1 at +0x34 with the dword at +0x14 of the record its +4 points at
	/// stored at +0x94, the spread <c>50 + spawn base</c> at +0x98, the entry's textures at +0x24, the absolute speed base
	/// at +0x6C, the rock count clamped to 1..8 at +0x9C, the six arrays (0x8581C5), and a random spawn for every rock.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address (the stack argument).</param>
	/// <param name="rand">The C runtime <c>rand</c> (0x8587A5).</param>
	/// <param name="memory">Memory holding the model record and the arrays.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006148B8)]
	public static void Construct(byte[] instance, uint spawn, Func<int> rand, INativeMemory memory, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(rand);
		ArgumentNullException.ThrowIfNull(memory);
		DarkFalzScenery.ConstructBase(instance, host);
		DarkFalzScenery.Write(instance, DarkFalzScenery.VtableOffset, Vtable);
		DarkFalzScenery.Write(instance, DarkFalzScenery.TypeNameOffset, TypeName);
		host.ApplySpawn(instance, spawn);
		uint model = host.GetLoaderModel(DarkFalzScenery.Archive, ArchiveEntry);
		DarkFalzScenery.Write(instance, DarkFalzScenery.ModelOffset, model);
		DarkFalzScenery.Write(instance, DarkFalzScenery.DrawCheckOffset + 4, memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(model + 4)) + 0x14)));
		uint textures = host.GetLoaderTextures(DarkFalzScenery.Archive, ArchiveEntry);
		DarkFalzScenery.WriteFloat(instance, SpreadOffset, 50.0f + DarkFalzScenery.ReadFloat(instance, SpawnBaseOffset));
		DarkFalzScenery.Write(instance, DarkFalzScenery.TexturesOffset, textures);
		DarkFalzScenery.Write(instance, SpeedBaseOffset, DarkFalzScenery.Read(instance, SpeedBaseOffset) & 0x7FFFFFFF);
		int count = DarkFalzScenery.ReadInt(instance, RequestedCountOffset);
		if (count >= 8)
		{
			count = 8;
		}
		if (count <= 1)
		{
			count = 1;
		}
		DarkFalzScenery.Write(instance, CountOffset, (uint)count);
		ReadOnlySpan<(int Offset, int Stride)> arrays = [(ModelsOffset, 4), (TexturesOffset, 4), (PositionsOffset, 12), (SpeedsOffset, 4), (RotationsOffset, 12), (SpinsOffset, 12)];
		foreach ((int offset, int stride) in arrays)
		{
			DarkFalzScenery.Write(instance, offset, host.Allocate(unchecked(DarkFalzScenery.ReadInt(instance, CountOffset) * stride)));
		}
		for (int i = 0; i < DarkFalzScenery.ReadInt(instance, CountOffset); i++)
		{
			Respawn(instance, i, rand, memory, host);
		}
	}

	/// <summary>The <c>0x00613B10</c> destructor: restores <see cref="Vtable"/>, frees each non-null array (0x857E98, +0xA0 to +0xB4 in order) and runs the scenery base destructor (0x613A28).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613B10)]
	public static void Destroy(byte[] instance, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		DarkFalzScenery.Write(instance, DarkFalzScenery.VtableOffset, Vtable);
		for (int offset = ModelsOffset; offset <= SpinsOffset; offset += 4)
		{
			uint block = DarkFalzScenery.Read(instance, offset);
			if (block != 0)
			{
				host.FreeMemory(block);
			}
		}
		host.DestroyBase(instance);
	}

	/// <summary>The <c>0x00613AEC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613AEC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IDarkFalzSceneryHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x00614508</c> update: for each rock adds its spin to its rotation and its rise speed to its height, and when
	/// the height is no longer at most 2000 (or is NaN) respawns it with a random model, spot, speed, rotation and spin.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="rand">The C runtime <c>rand</c> (0x8587A5).</param>
	/// <param name="memory">Memory holding the arrays.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00614508)]
	public static void Update(byte[] instance, Func<int> rand, INativeMemory memory, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		for (int i = 0; i < DarkFalzScenery.ReadInt(instance, CountOffset); i++)
		{
			uint rotation = unchecked(DarkFalzScenery.Read(instance, RotationsOffset) + (uint)(12 * i));
			uint spin = unchecked(DarkFalzScenery.Read(instance, SpinsOffset) + (uint)(12 * i));
			for (uint k = 0; k < 12; k += 4)
			{
				memory.WriteUInt32(unchecked(rotation + k), unchecked(memory.ReadUInt32(unchecked(rotation + k)) + memory.ReadUInt32(unchecked(spin + k))));
			}
			uint height = unchecked(DarkFalzScenery.Read(instance, PositionsOffset) + (uint)(12 * i) + 4);
			float speed = DarkFalzScenery.ReadFloat(memory, unchecked(DarkFalzScenery.Read(instance, SpeedsOffset) + (uint)(4 * i)));
			DarkFalzScenery.WriteFloat(memory, height, DarkFalzScenery.ReadFloat(memory, height) + speed);
			if (!(2000.0f >= DarkFalzScenery.ReadFloat(memory, height)))
			{
				Respawn(instance, i, rand, memory, host);
			}
		}
	}

	/// <summary>
	/// The <c>0x0061442C</c> draw routine: when the draw check passes, pushes the matrix and translates by the position; for
	/// each rock binds its textures, pushes the matrix, translates by its position, rotates by its Z, X and Y rotation,
	/// draws its model (0x831758) and pops; then pops the outer matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory holding the arrays.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061442C)]
	public static void Render(byte[] instance, INativeMemory memory, IDarkFalzSceneryHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!DarkFalzScenery.MayDraw(instance, host))
		{
			return;
		}
		host.PushMatrixCopy();
		host.TranslateByVector(instance.AsSpan(DarkFalzScenery.PositionOffset, 12));
		for (int i = 0; i < DarkFalzScenery.ReadInt(instance, CountOffset); i++)
		{
			host.BindTextures(memory.ReadUInt32(unchecked(DarkFalzScenery.Read(instance, TexturesOffset) + (uint)(4 * i))));
			host.PushMatrixCopy();
			host.TranslateByVector(DarkFalzScenery.ReadVector(memory, unchecked(DarkFalzScenery.Read(instance, PositionsOffset) + (uint)(12 * i))));
			uint rotation = unchecked(DarkFalzScenery.Read(instance, RotationsOffset) + (uint)(12 * i));
			host.RotateMatrixZ(0, memory.ReadUInt32(unchecked(rotation + 8)));
			host.RotateMatrixX(0, memory.ReadUInt32(rotation));
			host.RotateMatrixY(0, memory.ReadUInt32(unchecked(rotation + 4)));
			host.DrawModel(memory.ReadUInt32(unchecked(DarkFalzScenery.Read(instance, ModelsOffset) + (uint)(4 * i))));
			host.PopMatrix();
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The respawn shared by the constructor and the update: a random archive entry (0..3) for the model and textures, a
	/// random X and Z in [0, spread) at height 0, a rise speed in [base/2, base), three random rotations below 65535 and
	/// three random spins below 4096, drawing <c>rand</c> in that order.
	/// </summary>
	private static void Respawn(byte[] instance, int i, Func<int> rand, INativeMemory memory, IDarkFalzSceneryHost host)
	{
		int entry = FloatingPointMath.TruncateToInt32(rand() / 32768.0 * 4.0);
		memory.WriteUInt32(Element(instance, ModelsOffset, i, 4), host.GetLoaderModel(DarkFalzScenery.Archive, entry));
		memory.WriteUInt32(Element(instance, TexturesOffset, i, 4), host.GetLoaderTextures(DarkFalzScenery.Archive, entry));
		uint position = Element(instance, PositionsOffset, i, 12);
		DarkFalzScenery.WriteFloat(memory, position, (float)(rand() / 32768.0 * DarkFalzScenery.ReadFloat(instance, SpreadOffset)));
		memory.WriteUInt32(unchecked(position + 4), 0);
		DarkFalzScenery.WriteFloat(memory, unchecked(position + 8), (float)(rand() / 32768.0 * DarkFalzScenery.ReadFloat(instance, SpreadOffset)));
		double half = DarkFalzScenery.ReadFloat(instance, SpeedBaseOffset) * 0.5;
		DarkFalzScenery.WriteFloat(memory, Element(instance, SpeedsOffset, i, 4), (float)(half + rand() / 32768.0 * half));
		uint rotation = Element(instance, RotationsOffset, i, 12);
		for (uint k = 0; k < 12; k += 4)
		{
			memory.WriteUInt32(unchecked(rotation + k), unchecked((uint)FloatingPointMath.TruncateToInt32(rand() / 32768.0 * 65535.0)));
		}
		uint spin = Element(instance, SpinsOffset, i, 12);
		for (uint k = 0; k < 12; k += 4)
		{
			memory.WriteUInt32(unchecked(spin + k), unchecked((uint)FloatingPointMath.TruncateToInt32(rand() / 32768.0 * 4096.0)));
		}
	}

	private static uint Element(byte[] instance, int arrayOffset, int index, int stride) =>
		unchecked(DarkFalzScenery.Read(instance, arrayOffset) + (uint)(index * stride));
}
