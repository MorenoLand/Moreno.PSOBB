using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Rendering;

namespace PsoBB.Enemy;

/// <summary>
/// The native callees of the NPC body with vtable <c>0x00B22960</c> (<see cref="NpcBodyB22960"/>): its base class
/// (<c>0x00606C28</c> / <c>0x00606190</c>), the constructor's setup routines and the draw routine's matrix-stack and
/// model-drawing calls.
/// </summary>
public interface INpcBodyB22960Host
{
	/// <summary>Runs the base constructor (<c>0x00606C28</c>, thiscall with one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor's first argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>Applies the spawn record (<c>0x00786848</c>, called through vtable slot <c>0x14C</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address.</param>
	void ApplySpawn(byte[] instance, uint spawn);

	/// <summary>Runs vtable slot <c>0x164</c> (<c>0x00606A34</c> for this vtable: the level clamp update), thiscall with two arguments.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="low">The lower level bound (always <c>0</c> here).</param>
	/// <param name="high">The upper level bound (always <c>1</c> here).</param>
	void UpdateLevel(byte[] instance, int low, int high);

	/// <summary>Returns the model of a loader entry (<c>0x005B8610</c>, thiscall on the loader).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint loader, int index);

	/// <summary>Returns the texture list of a loader entry (<c>0x005B8624</c>, thiscall on the loader).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint loader, int index);

	/// <summary>Sets up the object's motion (<c>0x007AA624</c>, thiscall with three arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The motion table address.</param>
	/// <param name="value">The loader's dword at <c>+0x430</c>.</param>
	/// <param name="flag">The sign-extended word at <c>+0xB8</c> of the object.</param>
	void SetMotion(byte[] instance, uint table, uint value, int flag);

	/// <summary>Applies a body shape record (<c>0x00771160</c>, thiscall with one argument; it is stored at <c>+0x2B4</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The shape record address.</param>
	void ApplyBodyShape(byte[] instance, uint record);

	/// <summary>Initializes the object's collider set (<c>0x007B9A88</c>, thiscall with two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The collider table address.</param>
	/// <param name="flag">The second argument (always <c>1</c> here).</param>
	void InitializeColliders(byte[] instance, uint table, uint flag);

	/// <summary>Registers the object in the field entity registry (<c>0x007B4F54</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterFieldEntity(byte[] instance);

	/// <summary>Updates the body center at <c>+0x300</c> from the position and the shape record (<c>0x0078730C</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void UpdateBodyCenter(byte[] instance);

	/// <summary>Runs the base destructor (<c>0x00606190</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>Frees the object's memory (<c>0x005C2F74</c>, cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>Runs vtable slot <c>0x24</c> of the object (thiscall with two arguments; <c>0x007BA468</c> for this vtable) and returns its <c>eax</c>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The dword at <c>+0x3A0</c>.</param>
	/// <param name="second">The dword at <c>+0x3A4</c>.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(byte[] instance, uint first, uint second);

	/// <summary>Makes a texture list current (<c>0x00829CC8</c>, list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>Pushes the transformation matrix stack (<c>0x0082D990</c>, source in <c>ecx</c>).</summary>
	/// <param name="source">The matrix to push (<c>0</c>: the current one).</param>
	void PushMatrix(uint source);

	/// <summary>Translates a matrix by a vector (<c>0x008316B4</c>, matrix in <c>ecx</c>, vector address in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="instance">The object holding the vector.</param>
	/// <param name="vectorOffset">The vector's offset in <paramref name="instance"/>.</param>
	void TranslateMatrix(uint matrix, byte[] instance, int vectorOffset);

	/// <summary>Rotates a matrix around the vertical axis (<c>0x0082D8BC</c>, matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the current one).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>Draws the object's model (<c>0x007AA668</c>, thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DrawModel(byte[] instance);

	/// <summary>Pops the transformation matrix stack (<c>0x0082DA80</c>).</summary>
	void PopMatrix();

	/// <summary>Runs the post-draw step (<c>0x00779D4C</c>, thiscall with two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (always <c>0</c> here).</param>
	/// <param name="second">The second argument (always <c>0</c> here).</param>
	void PostDraw(byte[] instance, uint first, uint second);
}

/// <summary>
/// The NPC body with vtable <c>0x00B22960</c> (derived from the <c>0x00606C28</c> object, like
/// <see cref="NpcBodyB1FC40"/>) whose model and textures come from entry 0 of the shared loader at <c>0x00A72D38</c>:
/// its constructor, destructors and draw routine (vtable slot 2).
/// </summary>
public static class NpcBodyB22960
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B22960;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E8F8</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4448;

	/// <summary>The global holding the shared model loader.</summary>
	public const uint LoaderGlobal = 0x00A72D38;

	/// <summary>The offset, in the loader, of the dword passed to <c>0x007AA624</c>.</summary>
	public const int LoaderMotionOffset = 0x430;

	/// <summary>The motion table passed to <c>0x007AA624</c>.</summary>
	public const uint MotionTable = 0x009C4478;

	/// <summary>The body shape record passed to <c>0x00771160</c>.</summary>
	public const uint BodyShapeRecord = 0x009C3E8C;

	/// <summary>The collider table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C444C;

	/// <summary>The value the constructor stores at <see cref="ParameterRecordOffset"/>.</summary>
	public const uint ParameterRecord = 0x009C3EB0;

	/// <summary>The offset of the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position (three floats) the spawn record sets.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the current position copy.</summary>
	public const int CurrentPositionOffset = 0x44;

	/// <summary>The offset of the vertical rotation angle.</summary>
	public const int RotationYOffset = 0x60;

	/// <summary>The offset of the copy of the body center made at the end of the constructor.</summary>
	public const int CenterCopyOffset = 0x74;

	/// <summary>The offset of the word passed, sign-extended, to <c>0x007AA624</c>.</summary>
	public const int MotionFlagOffset = 0xB8;

	/// <summary>The offset of the previous position copy.</summary>
	public const int PreviousPositionOffset = 0x298;

	/// <summary>The offset of the home position copy.</summary>
	public const int HomePositionOffset = 0x2A4;

	/// <summary>The offset of the body center (three floats) <c>0x0078730C</c> computes.</summary>
	public const int CenterOffset = 0x300;

	/// <summary>The offset of the parameter record pointer.</summary>
	public const int ParameterRecordOffset = 0x358;

	/// <summary>The offset of the draw mode (the body is drawn only when it is <c>1</c>).</summary>
	public const int DrawModeOffset = 0x398;

	/// <summary>The offset of the first argument of the vtable slot <c>0x24</c> check.</summary>
	public const int DrawCheckFirstOffset = 0x3A0;

	/// <summary>The offset of the second argument of the vtable slot <c>0x24</c> check.</summary>
	public const int DrawCheckSecondOffset = 0x3A4;

	/// <summary>
	/// The <c>0x0060DF14</c> constructor: runs the base constructor <c>0x00606C28</c>, stores <see cref="Vtable"/> and the
	/// type word, applies the spawn record, copies the position to the home, previous and current positions, runs vtable
	/// slot <c>0x164</c> with <c>(0, 1)</c>, takes the model (+0x34) and textures (+0x24) from entry 0 of the loader at
	/// <see cref="LoaderGlobal"/>, sets up the motion, stores <see cref="ParameterRecord"/> at +0x358, applies the body
	/// shape, initializes the colliders, registers the field entity, updates the body center and copies it to +0x74.
	/// </summary>
	/// <param name="instance">The object bytes (at least 0x3A8 bytes).</param>
	/// <param name="baseArg">The first argument (passed to the base constructor).</param>
	/// <param name="spawn">The second argument, the spawn record.</param>
	/// <param name="memory">Native memory holding the type word global, the loader global and the loader.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DF14)]
	public static void Construct(byte[] instance, uint baseArg, uint spawn, INativeMemory memory, INpcBodyB22960Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArg);
		Write(instance, 0, Vtable);
		Write(instance, 4, memory.ReadUInt32(TypeWordGlobal));
		host.ApplySpawn(instance, spawn);
		instance.AsSpan(PositionOffset, 12).CopyTo(instance.AsSpan(HomePositionOffset));
		instance.AsSpan(HomePositionOffset, 12).CopyTo(instance.AsSpan(PreviousPositionOffset));
		instance.AsSpan(PreviousPositionOffset, 12).CopyTo(instance.AsSpan(CurrentPositionOffset));
		host.UpdateLevel(instance, 0, 1);
		Write(instance, ModelOffset, host.GetLoaderModel(memory.ReadUInt32(LoaderGlobal), 0));
		Write(instance, TexturesOffset, host.GetLoaderTextures(memory.ReadUInt32(LoaderGlobal), 0));
		uint loader = memory.ReadUInt32(LoaderGlobal);
		short flag = BinaryPrimitives.ReadInt16LittleEndian(instance.AsSpan(MotionFlagOffset));
		host.SetMotion(instance, MotionTable, memory.ReadUInt32(unchecked(loader + LoaderMotionOffset)), flag);
		Write(instance, ParameterRecordOffset, ParameterRecord);
		host.ApplyBodyShape(instance, BodyShapeRecord);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterFieldEntity(instance);
		host.UpdateBodyCenter(instance);
		instance.AsSpan(CenterOffset, 12).CopyTo(instance.AsSpan(CenterCopyOffset));
	}

	/// <summary>The <c>0x0060DD78</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00606190</c>.</summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DD78)]
	public static void Destroy(byte[] instance, INpcBodyB22960Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, Vtable);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The <c>0x0060DD54</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DD54)]
	public static void DeletingDestroy(byte[] instance, int flags, INpcBodyB22960Host host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x0060DDC8</c> draw routine (vtable slot 2): when vtable slot <c>0x24</c>, given the dwords at +0x3A0 and
	/// +0x3A4, returns non-zero and the draw mode at +0x398 is <c>1</c>, sets bit 0 of
	/// <see cref="NinjaMaterialState.LightingModeFlags"/>, binds the textures at +0x24, pushes the matrix stack, translates
	/// by the position at +0x38, rotates by the angle at +0x60, draws the model, pops the matrix stack, clears bit 0 again
	/// and runs the post-draw step with <c>(0, 0)</c>.
	/// </summary>
	/// <param name="instance">The object bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DDC8)]
	public static void Draw(byte[] instance, INpcBodyB22960Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, Read(instance, DrawCheckFirstOffset), Read(instance, DrawCheckSecondOffset)) == 0 || Read(instance, DrawModeOffset) != 1)
		{
			return;
		}
		NinjaMaterialState.LightingModeFlags |= 1;
		host.BindTextures(Read(instance, TexturesOffset));
		host.PushMatrix(0);
		host.TranslateMatrix(0, instance, PositionOffset);
		host.RotateMatrixY(0, Read(instance, RotationYOffset));
		host.DrawModel(instance);
		host.PopMatrix();
		NinjaMaterialState.LightingModeFlags &= ~1u;
		host.PostDraw(instance, 0, 0);
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}
