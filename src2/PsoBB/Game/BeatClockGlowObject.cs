using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the beat clock glow object (vtable <c>0x00B347E0</c>) and its global state.</summary>
public interface IBeatClockGlowHost : INativeObjectHost
{
	/// <summary>0x00770748 (thiscall, one argument, ret 4): the field entity base constructor, given the task list.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructEntityBase(uint instance, uint taskList);

	/// <summary>0x007B9CCC (thiscall, one argument, ret 4): binds a model bank to the object.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="bank">The address of the bank record inside the object.</param>
	void BindModelBank(uint instance, uint bank);

	/// <summary>0x007B4F54 (thiscall): registers the object as a field entity.</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x0083173C (thiscall, vector in <c>ecx</c>): the length of a vector in memory, returned in <c>st0</c>.</summary>
	/// <param name="vector">The address of the three floats.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetVectorLength(uint vector);

	/// <summary>0x0083173C (thiscall, vector in <c>ecx</c>) on a local vector: its length, returned in <c>st0</c>.</summary>
	/// <param name="vector">The three float words of the local vector.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetLocalVectorLength(ReadOnlySpan<uint> vector);

	/// <summary>0x007829F4 (cdecl, three arguments): rotates the vector at <paramref name="source"/> by an angle into <paramref name="destination"/>.</summary>
	/// <param name="destination">The address that receives the rotated vector.</param>
	/// <param name="source">The address of the vector to rotate.</param>
	/// <param name="angle">The angle.</param>
	void RotateVector(uint destination, uint source, uint angle);

	/// <summary>0x007A8E2C (cdecl, three arguments): stores the two turn values of a direction through the given addresses.</summary>
	/// <param name="direction">The three float words of the local direction.</param>
	/// <param name="firstAddress">The address that receives the first turn value.</param>
	/// <param name="secondAddress">The address that receives the second turn value.</param>
	void ComputeDirectionTurns(ReadOnlySpan<uint> direction, uint firstAddress, uint secondAddress);

	/// <summary>0x0082DF08 (thiscall, vector in <c>ecx</c>): normalizes a local vector in place; the length it leaves in <c>st0</c> is discarded.</summary>
	/// <param name="vector">The three float words of the local vector.</param>
	void NormalizeLocalVector(Span<uint> vector);

	/// <summary>0x0082D990 (thiscall, matrix in <c>ecx</c>): pushes a copy of a matrix on the matrix stack.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082D8BC (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates a matrix about Y.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E9E4 (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates a matrix about X.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x00830C04 (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates a matrix about Z.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixZ(uint matrix, uint angle);

	/// <summary>0x00830AA0 (ecx 0, point in <c>edx</c> and pushed, ret 4): transforms a local point by the matrix stack head in place.</summary>
	/// <param name="point">The three float words of the local point.</param>
	void TransformPointInPlace(Span<uint> point);

	/// <summary>0x0082EB80 (count in <c>ecx</c>): pops matrices off the matrix stack.</summary>
	/// <param name="count">The number of matrices.</param>
	void PopMatrices(uint count);

	/// <summary>0x0082D6FC (cdecl, two arguments): sets the depth range registers.</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void SetDepthRange(uint first, uint second);

	/// <summary>0x007A8C74 (cdecl, three arguments): turns an angle toward a target by at most a step; returns <c>eax</c>.</summary>
	/// <param name="current">The current angle.</param>
	/// <param name="target">The target angle.</param>
	/// <param name="step">The step.</param>
	/// <returns>The new angle.</returns>
	uint TurnAngle(uint current, uint target, int step);

	/// <summary>0x008316B4 (matrix in <c>ecx</c>, local vector in <c>edx</c>): translates a matrix by a local vector.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="vector">The three float words of the local vector.</param>
	void TranslateMatrixByLocal(uint matrix, ReadOnlySpan<uint> vector);

	/// <summary>0x0082FA0C (matrix in <c>ecx</c>, three stack arguments, ret 12): scales a matrix by three float words.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="x">The first factor.</param>
	/// <param name="y">The second factor.</param>
	/// <param name="z">The third factor.</param>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D710 (cdecl, one argument): makes the four-dword color record at an address current when it is not null.</summary>
	/// <param name="color">The record address.</param>
	void ApplyColor(uint color);

	/// <summary>0x0082D710 (cdecl, one argument) on a local color record.</summary>
	/// <param name="color">The four dwords of the local record.</param>
	void ApplyLocalColor(ReadOnlySpan<uint> color);

	/// <summary>0x0082DEF4 (thiscall, vector in <c>ecx</c>): the squared length of a local vector, returned in <c>st0</c>.</summary>
	/// <param name="vector">The three float words of the local vector.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetLocalVectorLengthSquared(ReadOnlySpan<uint> vector);

	/// <summary>0x0083CDB0 (matrix in <c>ecx</c>, axis in <c>edx</c>, angle pushed, ret 4): rotates a matrix about a local axis.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="axis">The three float words of the local axis.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixAxis(uint matrix, ReadOnlySpan<uint> axis, uint angle);

	/// <summary>0x00829CC8 (thiscall): makes a texture list current.</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x007A954C: selects draw pass 3 (cdecl, no arguments).</summary>
	void SelectDrawPass3();

	/// <summary>0x007A9558: selects draw pass 2 (cdecl, no arguments).</summary>
	void SelectDrawPass2();

	/// <summary>0x007A9564: selects draw pass 0 (cdecl, no arguments).</summary>
	void SelectDrawPass0();

	/// <summary>0x005B8610 (thiscall on the bank, one argument, ret 4): the model of a bank entry.</summary>
	/// <param name="bank">The bank.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetBankModel(uint bank, uint index);

	/// <summary>0x0082E1E8 (cdecl, one argument): draws a model.</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x007806DC (cdecl, three arguments): finds the entry of a position in a list; zero when none.</summary>
	/// <param name="position">The address of the position.</param>
	/// <param name="list">The address of the list.</param>
	/// <param name="count">The count argument.</param>
	/// <returns>The entry address or zero.</returns>
	uint FindEntry(uint position, uint list, int count);

	/// <summary>0x00836208 (cdecl, two pointers): the distance between a local position and a position in memory, returned in <c>st0</c>.</summary>
	/// <param name="first">The three float words of the local position.</param>
	/// <param name="second">The address of the second position.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetDistanceToLocal(ReadOnlySpan<uint> first, uint second);

	/// <summary>
	/// 0x007A8D98 (cdecl, three pointers): stores two turn values of a local direction through the pointers the original passes in argument 1
	/// (the turn about X) and argument 2 (the turn about Z).
	/// </summary>
	/// <param name="direction">The three float words of the local direction.</param>
	/// <param name="turnAboutX">The value stored through argument 1.</param>
	/// <param name="turnAboutZ">The value stored through argument 2.</param>
	void ComputeDirectionAnglesAboutXZ(ReadOnlySpan<uint> direction, out uint turnAboutX, out uint turnAboutZ);

	/// <summary>0x0082D7B0: pushes a matrix on the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops a matrix off the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838 (vector in <c>ecx</c>): translates the matrix stack head by a local vector.</summary>
	/// <param name="vector">The three float words of the local vector.</param>
	void TranslateMatrix(ReadOnlySpan<uint> vector);

	/// <summary>0x00830B74 (matrix in <c>ecx</c>, three stack arguments, ret 12): translates a matrix by three float words.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="x">The first component.</param>
	/// <param name="y">The second component.</param>
	/// <param name="z">The third component.</param>
	void TranslateMatrixBy(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00831290 (scale vector in <c>ecx</c>): scales the matrix stack head by a local vector.</summary>
	/// <param name="scale">The three float words of the local scale.</param>
	void ScaleMatrixByLocal(ReadOnlySpan<uint> scale);

	/// <summary>0x0082DBAC: begins a model draw (no arguments).</summary>
	void BeginModelDraw();

	/// <summary>0x0082DAB0: ends a model draw (no arguments).</summary>
	void EndModelDraw();

	/// <summary>0x0082BCB4 (cdecl, three arguments): draws a sprite described by a local eight-dword record.</summary>
	/// <param name="sprite">The eight dwords of the local record.</param>
	/// <param name="index">The second argument.</param>
	/// <param name="flags">The third argument.</param>
	void DrawSprite(ReadOnlySpan<uint> sprite, uint index, uint flags);

	/// <summary>0x004066A8 (thiscall, one argument, ret 4): the deleting destructor of the held object.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteHeldObject(uint instance, uint flags);

	/// <summary>0x00800B5C (cdecl, one argument): frees a block.</summary>
	/// <param name="block">The block's address.</param>
	void FreeBlock(uint block);
}

/// <summary>
/// The beat clock glow object (vtable <see cref="Vtable"/>, 0x3AC bytes): a field entity that turns a direction vector, draws a glow model and sprites from it,
/// and keeps its settings in the globals at <c>0x00A8FBA0</c>.
/// </summary>
public static class BeatClockGlowObject
{
	/// <summary>The vtable the constructor stores.</summary>
	public const uint Vtable = 0x00B347E0;

	/// <summary>The setting table (0x54 bytes): the digit row the constructor reads its two dwords from.</summary>
	public const uint SettingsGlobal = 0x00A8FBA0;

	/// <summary>The dword read as the first tuning float (stored at +0x350/+0x398 or +0x354/+0x398).</summary>
	public const uint FirstDirectionGlobal = 0x00A8FBAC;

	/// <summary>The dword read as the second tuning float.</summary>
	public const uint SecondDirectionGlobal = 0x00A8FBB0;

	/// <summary>The float (glow size) the draw reads.</summary>
	public const uint GlowSizeGlobal = 0x00A8FBBC;

	/// <summary>The three floats (position) the constructor copies to +0x38.</summary>
	public const uint PositionGlobal = 0x00A8FBC0;

	/// <summary>The word that selects the draw variant.</summary>
	public const uint DrawVariantGlobal = 0x00A8FBE8;

	/// <summary>The first alternative direction dword, used when <see cref="AlternateDirectionFlagGlobal"/> is 1.</summary>
	public const uint AlternateFirstDirectionGlobal = 0x00A8FBEC;

	/// <summary>The second alternative direction dword.</summary>
	public const uint AlternateSecondDirectionGlobal = 0x00A8FBF0;

	/// <summary>The pending target position (three floats).</summary>
	public const uint PendingPositionGlobal = 0x00A8FC00;

	/// <summary>The pending target angle argument.</summary>
	public const uint PendingAngleGlobal = 0x00A8FC0C;

	/// <summary>The word the constructor clears.</summary>
	public const uint ClearedWordGlobal = 0x00A8FC10;

	/// <summary>The word that is zero until the first target is applied.</summary>
	public const uint AppliedWordGlobal = 0x00A8FC12;

	/// <summary>The serial the pending target carries.</summary>
	public const uint PendingSerialGlobal = 0x00A8FC14;

	/// <summary>The byte that selects the alternate direction (it is compared with 1 after sign extension).</summary>
	public const uint AlternateDirectionFlagGlobal = 0x00A8FC18;

	/// <summary>The model bank of the draw.</summary>
	public const uint ModelBankGlobal = 0x00A8FC1C;

	/// <summary>The nine texture list slots (0x00A8FC20, 4 bytes each) freed by <see cref="ReleaseGlobalAssets"/>.</summary>
	public const uint TextureListsGlobal = 0x00A8FC20;

	/// <summary>The constant color record the draw ends with.</summary>
	public const uint ConstantColor = 0x009FF9B0;

	/// <summary>The matrix the draw pushes first.</summary>
	public const uint ViewMatrix = 0x00A21740;

	/// <summary>The texture of the sprite record.</summary>
	public const uint SpriteTextureGlobal = 0x00A73344;

	/// <summary>The table the sprite record points at.</summary>
	public const uint SpriteTable = 0x009C9388;

	// Float constants of the draw.
	private const uint SpriteScaleConstant = 0x009396A8;
	private const uint AdvanceFactorConstant = 0x009396AC;
	private const uint TurnDivisorConstant = 0x009396B0;
	private const uint TurnScaleConstant = 0x009396B4;
	private const uint LengthFactorConstant = 0x009396B8;
	private const uint ZeroConstant = 0x009396BC;
	private const uint GlowDividerConstant = 0x009396C4;
	private const uint DistanceFactorConstant = 0x009396A0;
	private const uint DistanceBiasConstant = 0x0093969C;
	private const uint DistanceHalfConstant = 0x00939698;
	private const uint OneConstant = 0x009396A4;

	// Saved render registers.
	private const uint RenderModeGlobal = 0x00AF034C;
	private const uint RenderFirstGlobal = 0x00AF0360;
	private const uint RenderSecondGlobal = 0x00AF0364;
	private const uint ColorGlobal = 0x00AF0370;
	private const uint SavedRenderModeGlobal = 0x00AAB518;
	private const uint SavedColorGlobal = 0x00AAB508;
	private const uint SavedFirstGlobal = 0x00AAB504;
	private const uint SavedSecondGlobal = 0x00AAB500;

	/// <summary>
	/// The <c>0x00665CAC</c> function: once the applied word is zero and the pending serial is not below the one at +0x35C, takes the pending position and serial and
	/// runs <see cref="ConfigureDirection"/> with the pending angle; always sets the applied word to 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665CAC)]
	public static void ApplyPendingTarget(uint instance, INativeMemory memory, IBeatClockGlowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(AppliedWordGlobal) == 0)
		{
			uint serial = memory.ReadUInt32(PendingSerialGlobal);
			if (unchecked((int)serial) >= unchecked((int)memory.ReadUInt32(instance + 0x35C)))
			{
				uint angle = memory.ReadUInt32(PendingAngleGlobal);
				uint second = memory.ReadUInt32(PendingPositionGlobal + 4);
				memory.WriteUInt32(instance + 0x35C, serial);
				memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(PendingPositionGlobal));
				memory.WriteUInt32(instance + 0x3C, second);
				memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(PendingPositionGlobal + 8));
				ConfigureDirection(instance, angle, memory, host);
			}
		}
		memory.WriteUInt16(AppliedWordGlobal, 1);
	}

	/// <summary>
	/// The <c>0x00665CFC</c> function (ret 4): picks the direction dwords (the alternate pair when the signed byte at <see cref="AlternateDirectionFlagGlobal"/> is 1),
	/// stores them at +0x398/+0x39C and swapped at +0x350/+0x354 (as floats), sets the two turn rates, clears the vector at +0x34C, keeps its length at +0x3A8,
	/// rotates it by <paramref name="angle"/> and records the angle at +0x33C and the vector's first and third words at +0x50 and +0x58.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="angle">The angle argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665CFC)]
	public static void ConfigureDirection(uint instance, uint angle, INativeMemory memory, IBeatClockGlowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint first;
		uint second;
		if ((sbyte)memory.ReadByte(AlternateDirectionFlagGlobal) == 1)
		{
			first = memory.ReadUInt32(AlternateFirstDirectionGlobal);
			second = memory.ReadUInt32(AlternateSecondDirectionGlobal);
		}
		else
		{
			first = memory.ReadUInt32(FirstDirectionGlobal);
			second = memory.ReadUInt32(SecondDirectionGlobal);
		}
		memory.WriteUInt32(instance + 0x39C, second);
		memory.WriteUInt32(instance + 0x398, first);
		memory.WriteUInt32(instance + 0x350, second);
		memory.WriteUInt32(instance + 0x354, first);
		uint vector = instance + 0x34C;
		memory.WriteUInt32(instance + 0x3A0, 0x3DCCCCCD);
		memory.WriteUInt32(instance + 0x3A4, 0x3DCCCCCD);
		memory.WriteUInt32(vector, 0);
		double length = host.GetVectorLength(vector);
		memory.WriteUInt32(instance + 0x3A8, BitConverter.SingleToUInt32Bits((float)length));
		host.RotateVector(vector, vector, angle);
		uint x = memory.ReadUInt32(vector);
		uint z = memory.ReadUInt32(instance + 0x354);
		memory.WriteUInt32(instance + 0x54, 0);
		memory.WriteUInt32(instance + 0x33C, angle);
		memory.WriteUInt32(instance + 0x50, x);
		memory.WriteUInt32(instance + 0x58, z);
	}

	/// <summary>
	/// The <c>0x00665DD0</c> draw (vtable slot 2): derives the turn values from the direction, draws the glow model of the variant in the word at
	/// <see cref="DrawVariantGlobal"/> under a rotated, scaled matrix with the render registers saved and restored around it, then runs <see cref="DrawGlowSprites"/>.
	/// The test of the constant address <c>0x00A8FC20</c> in the original is always true and is not repeated.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00665DD0)]
	public static void Draw(uint instance, INativeMemory memory, IBeatClockGlowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double size = Single(memory, GlowSizeGlobal);
		float positionY = Single(memory, instance + 0x3C);
		double lifted = (size + positionY) - (size + size) / Single(memory, GlowDividerConstant);
		uint positionX = memory.ReadUInt32(instance + 0x38);
		uint positionZ = memory.ReadUInt32(instance + 0x40);
		Span<uint> point = [positionX, BitConverter.SingleToUInt32Bits((float)lifted), positionZ];
		uint colorFirst = memory.ReadUInt32(instance + 0x360) != 0 ? 0u : 0xBF400000u;
		Span<uint> direction = [memory.ReadUInt32(instance + 0x34C), 0, memory.ReadUInt32(instance + 0x354)];
		float length = (float)host.GetLocalVectorLength(direction);
		host.ComputeDirectionTurns(direction, instance + 0x60, instance + 0x64);
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt16(instance + 0x33C));
		memory.WriteUInt32(instance + 0x60, memory.ReadUInt16(instance + 0x60));
		float zero = Single(memory, ZeroConstant);
		if (!(length < zero || length > zero))
		{
			direction[0] = memory.ReadUInt32(instance + 0x44);
			direction[1] = memory.ReadUInt32(instance + 0x48);
			direction[2] = memory.ReadUInt32(instance + 0x4C);
		}
		else
		{
			host.NormalizeLocalVector(direction);
			memory.WriteUInt32(instance + 0x44, direction[0]);
			memory.WriteUInt32(instance + 0x48, direction[1]);
			memory.WriteUInt32(instance + 0x4C, direction[2]);
		}
		host.PushMatrixCopy(ViewMatrix);
		host.RotateMatrixY(0, 0x4000);
		host.TransformPointInPlace(direction);
		host.PopMatrices(1);
		uint renderMode = memory.ReadUInt32(RenderModeGlobal);
		memory.WriteUInt32(SavedRenderModeGlobal, renderMode);
		memory.WriteUInt32(SavedColorGlobal, memory.ReadUInt32(ColorGlobal));
		memory.WriteUInt32(SavedColorGlobal + 4, memory.ReadUInt32(ColorGlobal + 4));
		memory.WriteUInt32(SavedColorGlobal + 8, memory.ReadUInt32(ColorGlobal + 8));
		memory.WriteUInt32(SavedColorGlobal + 12, memory.ReadUInt32(ColorGlobal + 12));
		memory.WriteUInt32(SavedFirstGlobal, memory.ReadUInt32(RenderFirstGlobal));
		memory.WriteUInt32(SavedSecondGlobal, memory.ReadUInt32(RenderSecondGlobal));
		memory.WriteUInt32(RenderModeGlobal, renderMode | 0x821);
		host.SetDepthRange(0xFFFFFFFF, 0x800);
		double turnScale = Single(memory, TurnScaleConstant);
		double turnDivisor = Single(memory, TurnDivisorConstant);
		int step = FloatingPointMath.TruncateToInt32(Single(memory, LengthFactorConstant) * (double)length * turnScale / turnDivisor);
		if ((double)step != zero)
		{
			uint turned = host.TurnAngle(memory.ReadUInt32(instance + 0x33C), memory.ReadUInt32(instance + 0x60), step);
			uint secondCurrent = memory.ReadUInt32(instance + 0x340);
			uint secondTarget = memory.ReadUInt32(instance + 0x5C);
			memory.WriteUInt32(instance + 0x33C, turned);
			memory.WriteUInt32(instance + 0x340, host.TurnAngle(secondCurrent, secondTarget, step));
		}
		int advance = FloatingPointMath.TruncateToInt32(turnScale * ((double)length * Single(memory, AdvanceFactorConstant)) / turnDivisor);
		memory.WriteUInt32(instance + 0x5C, unchecked(memory.ReadUInt32(instance + 0x5C) + (uint)advance));
		host.PushMatrixCopy(0);
		host.TranslateMatrixByLocal(0, point);
		uint scale = BitConverter.SingleToUInt32Bits((float)(size * Single(memory, SpriteScaleConstant)));
		host.ScaleMatrix(0, scale, scale, scale);
		host.ApplyLocalColor([colorFirst, 0, 0, 0]);
		double squared = host.GetLocalVectorLengthSquared(direction);
		if (!(squared == zero) && !double.IsNaN(squared))
			host.RotateMatrixAxis(0, direction, memory.ReadUInt32(instance + 0x340));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x33C));
		uint bank = memory.ReadUInt32(ModelBankGlobal);
		if (bank != 0)
		{
			switch (memory.ReadUInt16(DrawVariantGlobal))
			{
				case 0: DrawVariantModel(memory, host, TextureListsGlobal, 3); break;
				case 1: DrawVariantModel(memory, host, TextureListsGlobal + 4, 0); break;
				case 2: DrawVariantModel(memory, host, TextureListsGlobal + 8, 0); break;
				case 3: DrawVariantModel(memory, host, TextureListsGlobal + 12, 0); break;
				case 6: DrawVariantModel(memory, host, TextureListsGlobal + 24, 2); break;
			}
		}
		host.ApplyColor(ConstantColor);
		host.PopMatrices(1);
		memory.WriteUInt32(RenderFirstGlobal, memory.ReadUInt32(SavedFirstGlobal));
		memory.WriteUInt32(RenderSecondGlobal, memory.ReadUInt32(SavedSecondGlobal));
		memory.WriteUInt32(ColorGlobal, memory.ReadUInt32(SavedColorGlobal));
		memory.WriteUInt32(ColorGlobal + 4, memory.ReadUInt32(SavedColorGlobal + 4));
		memory.WriteUInt32(ColorGlobal + 8, memory.ReadUInt32(SavedColorGlobal + 8));
		memory.WriteUInt32(ColorGlobal + 12, memory.ReadUInt32(SavedColorGlobal + 12));
		memory.WriteUInt32(RenderModeGlobal, memory.ReadUInt32(SavedRenderModeGlobal));
		DrawGlowSprites(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x006662D4</c> function: finds the entry at the object's position in the list at +0x128, takes its first six floats and the distance from them to the
	/// object, and, when the sprite texture at <see cref="SpriteTextureGlobal"/> is set, draws four glow sprites scaled by that distance; the color registers
	/// are restored at the end.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006662D4)]
	public static void DrawGlowSprites(uint instance, INativeMemory memory, IBeatClockGlowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint entry = host.FindEntry(instance + 0x38, instance + 0x128, 0x15);
		if (entry == 0)
			return;
		uint record = memory.ReadUInt32(entry + 4);
		Span<uint> area = stackalloc uint[6];
		for (uint index = 0; index < 6; index++)
			area[(int)index] = memory.ReadUInt32(record + 4 * index);
		double distance = host.GetDistanceToLocal(area, instance + 0x38);
		double quotient = Single(memory, DistanceFactorConstant) / (distance + Single(memory, OneConstant));
		double bright = Single(memory, DistanceBiasConstant) + quotient;
		double alpha = quotient + (Single(memory, DistanceHalfConstant) + quotient);
		memory.WriteUInt32(SavedColorGlobal, memory.ReadUInt32(ColorGlobal));
		memory.WriteUInt32(SavedColorGlobal + 4, memory.ReadUInt32(ColorGlobal + 4));
		memory.WriteUInt32(SavedColorGlobal + 8, memory.ReadUInt32(ColorGlobal + 8));
		memory.WriteUInt32(SavedColorGlobal + 12, memory.ReadUInt32(ColorGlobal + 12));
		float one = Single(memory, OneConstant);
		if (alpha >= one)
			alpha = one;
		if (memory.ReadUInt32(SpriteTextureGlobal) != 0)
		{
			uint scale = BitConverter.SingleToUInt32Bits((float)bright);
			host.ComputeDirectionAnglesAboutXZ(area[3..6], out uint turnAboutX, out uint turnAboutZ);
			host.PushMatrix();
			host.TranslateMatrix(area[0..3]);
			host.TranslateMatrixBy(0, 0, 0x3E99999A, 0);
			host.RotateMatrixZ(0, turnAboutZ);
			host.RotateMatrixX(0, turnAboutX);
			host.RotateMatrixY(0, 0);
			host.ScaleMatrixByLocal([scale, scale, scale]);
			host.RotateMatrixX(0, 0xFFFFC000);
			uint texture = memory.ReadUInt32(SpriteTextureGlobal);
			host.ApplyLocalColor([BitConverter.SingleToUInt32Bits((float)alpha), 0x3F800000, 0x3F800000, 0x3F800000]);
			host.BeginModelDraw();
			DrawSprite(host, 0xC0A00000, 0, texture, 0x22);
			DrawSprite(host, 0, 0, texture, 0x26);
			DrawSprite(host, 0xC0A00000, 0xC0A00000, texture, 0x2A);
			DrawSprite(host, 0, 0xC0A00000, texture, 0x2E);
			host.EndModelDraw();
			host.ApplyColor(ConstantColor);
			host.PopMatrix();
		}
		memory.WriteUInt32(ColorGlobal, memory.ReadUInt32(SavedColorGlobal));
		memory.WriteUInt32(ColorGlobal + 4, memory.ReadUInt32(SavedColorGlobal + 4));
		memory.WriteUInt32(ColorGlobal + 8, memory.ReadUInt32(SavedColorGlobal + 8));
		memory.WriteUInt32(ColorGlobal + 12, memory.ReadUInt32(SavedColorGlobal + 12));
	}

	/// <summary>
	/// The <c>0x0066654C</c> function: resets the pending target to its defaults (position 63, 0, 63, angle 0, applied word 1), deletes the model bank object when
	/// one is held and frees and clears the nine texture list slots.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066654C)]
	public static void ReleaseGlobalAssets(INativeMemory memory, IBeatClockGlowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint bank = memory.ReadUInt32(ModelBankGlobal);
		memory.WriteUInt32(PendingPositionGlobal, 0x427C0000);
		memory.WriteUInt16(AppliedWordGlobal, 1);
		memory.WriteUInt32(PendingPositionGlobal + 4, 0);
		memory.WriteUInt32(PendingPositionGlobal + 8, 0x427C0000);
		memory.WriteUInt32(PendingAngleGlobal, 0);
		if (bank != 0)
			host.DeleteHeldObject(bank, 1);
		memory.WriteUInt32(ModelBankGlobal, 0);
		for (uint offset = 0; offset < 0x24; offset += 4)
		{
			host.FreeBlock(memory.ReadUInt32(TextureListsGlobal + offset));
			memory.WriteUInt32(TextureListsGlobal + offset, 0);
		}
	}

	/// <summary>
	/// The <c>0x006665C0</c> function (cdecl, one argument; not listed in the function table): stores the pending target from a record: clears the applied word, takes the
	/// position's first and third words from +0xC and +0x10 (the second is zero), the angle from +8, the signed-byte flag from +0x14 and the serial from +4.
	/// </summary>
	/// <param name="record">The record's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006665C0)]
	public static void StorePendingTarget(uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt16(AppliedWordGlobal, 0);
		memory.WriteUInt32(PendingPositionGlobal, memory.ReadUInt32(record + 0xC));
		memory.WriteUInt32(PendingPositionGlobal + 4, 0);
		memory.WriteUInt32(PendingPositionGlobal + 8, memory.ReadUInt32(record + 0x10));
		memory.WriteUInt32(PendingAngleGlobal, memory.ReadUInt32(record + 8));
		memory.WriteByte(AlternateDirectionFlagGlobal, memory.ReadByte(record + 0x14));
		memory.WriteUInt32(PendingSerialGlobal, memory.ReadUInt32(record + 4));
	}

	/// <summary>
	/// The <c>0x00666964</c> constructor (ret 4): runs the field entity base constructor, stores the vtable, takes the position from the globals at 0x00A8FBC0 and
	/// the direction pair from the setting table, clears the motion state, sets the bank record at +0x36C, binds it, registers the object and clears the applied
	/// words.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00666964)]
	public static uint Construct(uint instance, uint taskList, INativeMemory memory, IBeatClockGlowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, taskList);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0x398, 0);
		memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(PositionGlobal));
		memory.WriteUInt32(instance + 0x39C, 0);
		memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(PositionGlobal + 4));
		memory.WriteUInt32(instance + 0x3A0, 0);
		memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(PositionGlobal + 8));
		uint settingFirst = memory.ReadUInt32(SettingsGlobal);
		uint settingSecond = memory.ReadUInt32(SettingsGlobal + 4);
		memory.WriteUInt32(instance + 0x3A4, 0);
		memory.WriteUInt32(instance + 0x358, 0);
		memory.WriteUInt32(instance + 0x34C, 0);
		memory.WriteUInt32(instance + 0x35C, 0);
		memory.WriteUInt32(instance + 0x33C, 0);
		memory.WriteUInt32(instance + 0x340, 0);
		memory.WriteUInt32(instance + 0x350, 0);
		memory.WriteUInt32(instance + 0x344, settingFirst);
		memory.WriteUInt32(instance + 0x348, settingSecond);
		memory.WriteUInt32(instance + 0x360, 0);
		memory.WriteUInt32(instance + 0x354, 0);
		uint bank = instance + 0x36C;
		memory.WriteUInt32(bank, 0);
		memory.WriteUInt32(instance + 0x370, 0);
		memory.WriteUInt32(instance + 0x374, 0);
		memory.WriteUInt32(instance + 0x378, 0x40000000);
		memory.WriteUInt32(instance + 0x37C, 0x3F800000);
		memory.WriteUInt32(instance + 0x380, 1);
		memory.WriteUInt32(instance + 0x384, 0x00040107);
		host.BindModelBank(instance, bank);
		host.RegisterFieldEntity(instance);
		memory.WriteUInt32(instance + 0x364, 0);
		memory.WriteUInt16(ClearedWordGlobal, 0);
		memory.WriteByte(AlternateDirectionFlagGlobal, 0);
		memory.WriteUInt32(instance + 0x368, 0);
		return instance;
	}

	private static void DrawVariantModel(INativeMemory memory, IBeatClockGlowHost host, uint textureSlot, uint index)
	{
		host.BindTextures(memory.ReadUInt32(textureSlot));
		host.SelectDrawPass3();
		host.DrawModel(host.GetBankModel(memory.ReadUInt32(ModelBankGlobal), index));
		host.SelectDrawPass2();
		host.DrawModel(host.GetBankModel(memory.ReadUInt32(ModelBankGlobal), index));
		host.SelectDrawPass0();
	}

	private static void DrawSprite(IBeatClockGlowHost host, uint x, uint y, uint texture, uint flags) =>
		host.DrawSprite([x, y, 0, 0x3F800000, 0x3F800000, 0, texture, SpriteTable], 0, flags);

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
