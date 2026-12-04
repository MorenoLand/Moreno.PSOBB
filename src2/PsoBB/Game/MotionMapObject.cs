using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scene;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the animated map object (<see cref="MotionMapObject"/>, vtable <c>0x00B25048</c>) and the
/// <c>o_bind</c> map object (<see cref="BindObject"/>, vtable <c>0x00B25118</c>), both built on the field object base
/// (constructor <c>0x007B4B48</c>, destructor <c>0x007B4AEC</c>).
/// </summary>
public interface IMotionMapObjectHost
{
	/// <summary>0x007B4B48: the field object base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed on.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>0x007B4AEC: the field object base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>0x007B5264 (thiscall, one argument): the radius of collider <paramref name="index"/>, returned in <c>st0</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="index">The collider index.</param>
	/// <returns>The radius.</returns>
	float GetCollisionRadius(byte[] instance, int index);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vectorOffset"/> of the object (<c>ecx</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vectorOffset">The offset of the translation vector.</param>
	void TranslateMatrix(byte[] instance, int vectorOffset);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="angle">The angle in 16-bit turn units.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0083046C (cdecl, three arguments): draws a model posed by a motion at a frame.</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawMotionModel(uint model, uint motion, uint frame);

	/// <summary>0x0082E1E8 (cdecl): draws a model.</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x004F7C84: the pause check; the objects do not advance when it returns <c>1</c>.</summary>
	/// <returns>The callee's <c>eax</c>.</returns>
	int CheckPause();

	/// <summary>0x007B4E84 (cdecl): removes the object from the field entity table.</summary>
	/// <param name="instance">The object.</param>
	void UnregisterFieldEntity(byte[] instance);

	/// <summary>0x007B9C8C (thiscall): releases the object's colliders.</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(byte[] instance);

	/// <summary>0x0082DAB0: the render-state call made after the overlay model.</summary>
	void EndOverlay();

	/// <summary>0x0082DBAC: the render-state call made before the overlay model.</summary>
	void BeginOverlay();

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawSkinnedModel(uint model);

	/// <summary>0x0083BD00: draws a model (<c>ecx</c>) posed by a motion (<c>edx</c>) at a frame (one stack argument).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawAnimatedModel(uint model, uint motion, uint frame);

	/// <summary>0x007B52EC (thiscall, two arguments): hides the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void Hide(byte[] instance, int first, int second);

	/// <summary>0x005B8610 (thiscall on the archive, one argument): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624 (thiscall on the archive, one argument): the texture list of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x005B8638 (thiscall on the archive, one argument): the motion record of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The motion record (frame count dword at +4).</returns>
	uint GetArchiveMotion(uint archive, int index);

	/// <summary>0x007BA33C, vtable slot <c>0x14</c> (thiscall, one argument): copies the spawn record into the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawn(byte[] instance, uint spawn);

	/// <summary>0x007B9A88 (thiscall, two arguments): initializes the collider set from a template table.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(byte[] instance, uint table, int count);

	/// <summary>0x007B999C (cdecl): updates the collider centers.</summary>
	/// <param name="instance">The object.</param>
	void UpdateColliders(byte[] instance);

	/// <summary>0x007B4F54 (thiscall): registers the object in the field entity table.</summary>
	/// <param name="instance">The object.</param>
	void RegisterFieldEntity(byte[] instance);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>), given its flags.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes; zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="arg2">The third argument.</param>
	/// <param name="arg3">The fourth argument.</param>
	/// <param name="arg4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4);

	/// <summary>Vtable slot <c>0x20</c> of the animated map object (thiscall, three float arguments): whether it is within draw range.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="halfRange">The raw bits of half the draw range.</param>
	/// <param name="range">The raw bits of the draw range (+0xC0).</param>
	/// <param name="height">The raw bits of the float at +0xC4.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDrawRange(byte[] instance, uint halfRange, uint range, uint height);

	/// <summary>Vtable slot <c>0x24</c> of the <c>o_bind</c> object (thiscall, two arguments): whether it may be drawn.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The raw dword at +0xD0.</param>
	/// <param name="second">The raw dword at +0xD4.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(byte[] instance, uint first, uint second);
}

/// <summary>
/// The animated map object whose vtable is <c>0x00B25048</c> (constructor <c>0x006132E4</c>, destructor
/// <c>0x006131F4</c>), the base of many map objects: a model (+0x34) and textures (+0x24) drawn at the position (+0x38)
/// turned by +0x60, optionally posed by a motion (+0xBC) whose frame (+0xB0) advances by a speed (+0xB8) and wraps at a
/// frame count (+0xB4). The object is modelled as raw bytes; <c>this</c> is the first parameter.
/// </summary>
public static partial class MotionMapObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25048;

	/// <summary>The offset of the flags dword whose bit 30 the constructor sets.</summary>
	public const int FlagsOffset = 0x30;

	/// <summary>The offset of the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position (three floats).</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the vertical rotation angle.</summary>
	public const int RotationYOffset = 0x60;

	/// <summary>The offset of the collider record pointer (the view check is skipped without one).</summary>
	public const int ColliderRecordOffset = 0xA4;

	/// <summary>The offset of the dword the constructor clears.</summary>
	public const int ClearedOffset = 0xAC;

	/// <summary>The offset of the float motion frame.</summary>
	public const int FrameOffset = 0xB0;

	/// <summary>The offset of the float frame count the frame wraps at.</summary>
	public const int FrameCountOffset = 0xB4;

	/// <summary>The offset of the float frame speed.</summary>
	public const int FrameSpeedOffset = 0xB8;

	/// <summary>The offset of the motion (<c>0</c>: the model is drawn unposed and the frame does not advance).</summary>
	public const int MotionOffset = 0xBC;

	/// <summary>The offset of the float draw range passed to vtable slot <c>0x20</c>.</summary>
	public const int DrawRangeOffset = 0xC0;

	/// <summary>The offset of the float passed as the third argument of vtable slot <c>0x20</c>.</summary>
	public const int DrawHeightOffset = 0xC4;

	/// <summary>The minimum view-check radius the draw uses (<c>0x0092FF88</c>).</summary>
	public const float DrawMargin = 30.0f;

	/// <summary>Gets or sets the first tuning float at <c>0x00A8EA58</c> (set to 1 by <see cref="InitializeParameters"/>).</summary>
	[OriginalGlobal(0x00A8EA58)]
	public static float Parameter1 { get; set; }

	/// <summary>Gets or sets the second tuning float at <c>0x00A8EA5C</c> (set to 8 by <see cref="InitializeParameters"/>).</summary>
	[OriginalGlobal(0x00A8EA5C)]
	public static float Parameter2 { get; set; }

	/// <summary>Gets or sets the third tuning float at <c>0x00A8EA60</c> (set to 1.5 by <see cref="InitializeParameters"/>).</summary>
	[OriginalGlobal(0x00A8EA60)]
	public static float Parameter3 { get; set; }

	/// <summary>The <c>0x006131F4</c> destructor: stores <see cref="Vtable"/> and runs the base destructor (<c>0x007B4AEC</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006131F4)]
	public static void Destroy(byte[] instance, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, Vtable);
		host.DestroyBase(instance);
	}

	/// <summary>The <c>0x006131D0</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006131D0)]
	public static void DeletingDestroy(byte[] instance, uint flags, IMotionMapObjectHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x006132E4</c> constructor: runs the base constructor (<c>0x007B4B48</c>) with <paramref name="argument"/>,
	/// stores <see cref="Vtable"/>, clears +0xAC, the frame, frame count and motion, sets bit 30 of the flags, the speed
	/// to 1, the draw range to 800 and +0xC4 to 30. The original returns <c>this</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument passed to the base constructor.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006132E4)]
	public static void Construct(byte[] instance, uint argument, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, argument);
		uint flags = Read(instance, FlagsOffset);
		Write(instance, 0, Vtable);
		Write(instance, ClearedOffset, 0);
		Write(instance, FrameOffset, 0);
		Write(instance, MotionOffset, 0);
		Write(instance, FrameCountOffset, 0);
		Write(instance, FlagsOffset, flags | 0x40000000);
		WriteSingle(instance, FrameSpeedOffset, 1.0f);
		WriteSingle(instance, DrawRangeOffset, 800.0f);
		WriteSingle(instance, DrawHeightOffset, 30.0f);
	}

	/// <summary>
	/// The <c>0x00613244</c> view check: <c>1</c> without a collider record; otherwise the larger of collider 0's radius
	/// (<c>0x007B5264</c>) and <paramref name="margin"/> is taken and the position is transformed by
	/// <paramref name="view"/> (<c>0x00830AA0</c> on the matrix-stack head); <c>1</c> when the transformed depth is at most
	/// minus that radius (in front of the camera), else <c>0</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="margin">The minimum radius.</param>
	/// <param name="view">The current matrix-stack head.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>1</c> when the object is in view, else <c>0</c>.</returns>
	[Original(0x00613244)]
	public static int IsInView(byte[] instance, float margin, Matrix4x4 view, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (Read(instance, ColliderRecordOffset) == 0)
		{
			return 1;
		}
		return InFront(instance, margin, view, host) ? 1 : 0;
	}

	/// <summary>
	/// The <c>0x006132AC</c> frame window: <c>1</c> when the frame is above <paramref name="frame"/> and no further than
	/// one speed step past it (<paramref name="frame"/> &lt; frame &lt;= <paramref name="frame"/> + speed), else <c>0</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="frame">The frame to test.</param>
	/// <returns><c>1</c> when the frame just passed <paramref name="frame"/>, else <c>0</c>.</returns>
	[Original(0x006132AC)]
	public static int JustPassedFrame(byte[] instance, float frame)
	{
		ArgumentNullException.ThrowIfNull(instance);
		float current = ReadSingle(instance, FrameOffset);
		if (!(current > frame))
		{
			return 0;
		}
		double reach = (double)ReadSingle(instance, FrameSpeedOffset) + frame;
		return reach >= current ? 1 : 0;
	}

	/// <summary>
	/// The <c>0x0061334C</c> draw: asks vtable slot <c>0x20</c> with half the draw range, the range and +0xC4; when that
	/// allows it and, with a collider record, the object is in view with a radius of at least <see cref="DrawMargin"/>
	/// (as <see cref="IsInView"/>), pushes the matrix, translates it to the position, turns it by +0x60, binds the
	/// textures and draws the model posed at the frame (<c>0x0083046C</c>) when there is a motion, else plainly
	/// (<c>0x0082E1E8</c>), then pops the matrix.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="view">The current matrix-stack head.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061334C)]
	public static void Draw(byte[] instance, Matrix4x4 view, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		float range = ReadSingle(instance, DrawRangeOffset);
		uint half = unchecked((uint)BitConverter.SingleToInt32Bits((float)(0.5 * range)));
		if (host.CheckDrawRange(instance, half, Read(instance, DrawRangeOffset), Read(instance, DrawHeightOffset)) == 0)
		{
			return;
		}
		if (Read(instance, ColliderRecordOffset) != 0 && !InFront(instance, DrawMargin, view, host))
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(instance, PositionOffset);
		host.RotateMatrixY(0, Read(instance, RotationYOffset));
		host.BindTextures(Read(instance, TexturesOffset));
		uint motion = Read(instance, MotionOffset);
		if (motion != 0)
		{
			host.DrawMotionModel(Read(instance, ModelOffset), motion, Read(instance, FrameOffset));
		}
		else
		{
			host.DrawModel(Read(instance, ModelOffset));
		}
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0061345C</c> update: unless the pause check (<c>0x004F7C84</c>) returns <c>1</c>, advances the frame
	/// (<see cref="AdvanceFrame"/>) when there is a motion.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061345C)]
	public static void Update(byte[] instance, IMotionMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckPause() != 1 && Read(instance, MotionOffset) != 0)
		{
			AdvanceFrame(instance);
		}
	}

	/// <summary>
	/// The <c>0x0061347C</c> frame step: adds the speed to the frame and, when the sum passes the frame count, wraps it
	/// back by the count (see <see cref="StepFrame"/>).
	/// </summary>
	/// <param name="instance">The object.</param>
	[Original(0x0061347C)]
	public static void AdvanceFrame(byte[] instance) => StepFrame(instance, FrameOffset, FrameCountOffset, FrameSpeedOffset);

	/// <summary>The <c>0x006134A8</c> initializer: sets <see cref="Parameter1"/> to 1, <see cref="Parameter2"/> to 8 and <see cref="Parameter3"/> to 1.5.</summary>
	[Original(0x006134A8)]
	public static void InitializeParameters()
	{
		Parameter1 = 1.0f;
		Parameter2 = 8.0f;
		Parameter3 = 1.5f;
	}

	/// <summary>
	/// The <c>0x006134C8</c> proximity check: walks the first <see cref="FieldEntityRegistry.NpcCount"/> entries of the
	/// field entity table (<c>0x00AAD720</c>, a 16-bit index) and returns <c>1</c> at the first one that is set, has an id
	/// below <c>0x1000</c>, is in <see cref="MapEventStateRegistry.CurrentAreaId"/> (+0x3F0) and whose squared horizontal
	/// distance from the position (<c>0x007A9180</c>) is not at least <paramref name="rangeSquared"/>; otherwise <c>0</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeSquared">The squared range.</param>
	/// <param name="entities">The field entity table (each entry the entity's bytes, or <see langword="null"/>).</param>
	/// <returns><c>1</c> when a player or NPC is within range, else <c>0</c>.</returns>
	[Original(0x006134C8)]
	public static int IsPlayerNear(byte[] instance, float rangeSquared, IReadOnlyList<byte[]?> entities)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(entities);
		int count = FieldEntityRegistry.NpcCount;
		if (count <= 0)
		{
			return 0;
		}
		Vector3 position = ReadVector(instance, PositionOffset);
		ushort index = 0;
		do
		{
			byte[]? entity = entities[index];
			if (entity is not null && BinaryPrimitives.ReadUInt16LittleEndian(entity.AsSpan(0x1C)) < 0x1000
				&& BinaryPrimitives.ReadInt32LittleEndian(entity.AsSpan(0x3F0)) == MapEventStateRegistry.CurrentAreaId
				&& !(position.PlanarDistanceSquared(ReadVector(entity, PositionOffset)) >= rangeSquared))
			{
				return 1;
			}
			index++;
		}
		while (index < count);
		return 0;
	}

	/// <summary>
	/// The frame step shared by this object and <see cref="BindObject"/>: frame + speed (unrounded) is stored when the
	/// count is at least that sum, else the sum minus the count.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="frameOffset">The offset of the float frame.</param>
	/// <param name="countOffset">The offset of the float frame count.</param>
	/// <param name="speedOffset">The offset of the float speed.</param>
	public static void StepFrame(byte[] instance, int frameOffset, int countOffset, int speedOffset)
	{
		ArgumentNullException.ThrowIfNull(instance);
		double next = (double)ReadSingle(instance, frameOffset) + ReadSingle(instance, speedOffset);
		float count = ReadSingle(instance, countOffset);
		WriteSingle(instance, frameOffset, count >= next ? (float)next : (float)(next - count));
	}

	private static bool InFront(byte[] instance, float margin, Matrix4x4 view, IMotionMapObjectHost host)
	{
		float radius = host.GetCollisionRadius(instance, 0);
		float limit = radius >= margin ? radius : margin;
		Vector3 transformed = view.TransformPosition(ReadVector(instance, PositionOffset));
		return -limit >= transformed.Z;
	}

	private static Vector3 ReadVector(byte[] bytes, int offset) =>
		new(ReadSingle(bytes, offset), ReadSingle(bytes, offset + 4), ReadSingle(bytes, offset + 8));

	internal static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	internal static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);

	internal static float ReadSingle(byte[] instance, int offset) => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset)));

	internal static void WriteSingle(byte[] instance, int offset, float value) => BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(offset), BitConverter.SingleToInt32Bits(value));
}
