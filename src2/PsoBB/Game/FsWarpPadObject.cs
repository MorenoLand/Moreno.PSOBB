using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the warp pad (vtable <c>0x00B35260</c>) and its resource and tuning initializers.</summary>
public interface IFsWarpPadHost : IFsWarpFloorLabelHost
{
	/// <summary>0x00668B74: the warp pad base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void ConstructPadBase(uint instance, uint first, uint second);

	/// <summary>0x0082D990: pushes a copy of a matrix onto the matrix stack (matrix in <c>ecx</c>).</summary>
	/// <param name="matrix">The matrix.</param>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830AA0: transforms the point at <paramref name="point"/> (<c>edx</c>) by the matrix stack head (<c>ecx</c> zero) into <paramref name="destination"/> (pushed, ret 4).</summary>
	/// <param name="point">The point.</param>
	/// <param name="destination">The result vector.</param>
	void TransformByStackHead(uint point, uint destination);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation.</returns>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The loader record.</param>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x005B90D0: finishes the freshly constructed archive (thiscall).</summary>
	/// <param name="archive">The archive.</param>
	void FinishArchive(uint archive);

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	/// <param name="name">The name address.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00857E29: formats a wide string into the buffer (cdecl, buffer, format, one value).</summary>
	/// <param name="buffer">The caller's local buffer.</param>
	/// <param name="format">The format string address.</param>
	/// <param name="value">The value.</param>
	void FormatText(Span<ushort> buffer, uint format, uint value);

	/// <summary>0x00859B37: converts one wide character (cdecl, one argument); the low word of <c>eax</c> replaces it.</summary>
	/// <param name="character">The character.</param>
	/// <returns>The converted character.</returns>
	uint ConvertCharacter(uint character);
}

/// <summary>
/// The warp pad (vtable <see cref="Vtable"/>): constructs its four anchor points from the model-space table, shows its floor number as a <see cref="FsWarpFloorLabelObject"/>
/// and owns the archive and texture list of <c>fs_obj_warp.gvm</c>.
/// </summary>
public static class FsWarpPadObject
{
	/// <summary>The vtable of the intermediate constructor stage (overwritten before the constructor returns).</summary>
	public const uint BaseStageVtable = 0x00B35020;

	/// <summary>The vtable the constructor leaves.</summary>
	public const uint Vtable = 0x00B35260;

	/// <summary>The dword stored at +4 during the intermediate stage.</summary>
	public const uint BaseStageTagGlobal = 0x009C9534;

	/// <summary>The dword stored at +4 of the finished object.</summary>
	public const uint ClassTagGlobal = 0x009C954C;

	/// <summary>The matrix the anchor loop pushes a copy of.</summary>
	public const uint AnchorMatrix = 0x00A21740;

	/// <summary>The model-space anchor points (four vectors of three floats).</summary>
	public const uint AnchorTable = 0x009C955C;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C951C;

	/// <summary>The name of the texture archive.</summary>
	public const uint TextureName = 0x00939B38;

	/// <summary>The wide format string of the floor text.</summary>
	public const uint FloorFormat = 0x00939BB0;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FCBC;

	/// <summary>The global holding the texture list.</summary>
	public const uint TexturesGlobal = 0x00A8FCB8;

	/// <summary>The first of the three tuning globals the initializer sets.</summary>
	public const uint TuningGlobals = 0x00A8FCA8;

	/// <summary>The offset of the anchor results (four vectors).</summary>
	public const uint AnchorResultOffset = 0xC0;

	/// <summary>The offset of the four cleared dwords after the anchors.</summary>
	public const uint ClearedOffset = 0xF0;

	/// <summary>The offset of the dword that selects whether the floor label is shown.</summary>
	public const uint LabelEnabledOffset = 0x100;

	/// <summary>The offset of the floor number the label text shows.</summary>
	public const uint FloorOffset = 0x88;

	/// <summary>The offset of the signed value that decides whether the label flag is set.</summary>
	public const uint LabelModeOffset = 0x8C;

	/// <summary>
	/// The <c>0x0066A7C0</c> constructor (ret 8): runs the pad base constructor, then for each of four anchors pushes a copy of the matrix at <see cref="AnchorMatrix"/>, translates by the
	/// vector at +0x68, rotates by the heading at +0x60, transforms the anchor point into +0xC0 and pops the matrix, clearing the dword at +0xF0 beside it. It then stores the final vtable and class
	/// tag, sets the label flag at +0x100 from the signed value at +0x8C (1 when it is not positive) and marks the child at +0xB4 with flag bits 0x10 and 4.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066A7C0)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IFsWarpPadHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPadBase(instance, first, second);
		memory.WriteUInt32(instance, BaseStageVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(BaseStageTagGlobal));
		for (uint anchor = 0; anchor < 4; anchor++)
		{
			host.PushMatrixCopy(AnchorMatrix);
			host.TranslateMatrix(instance + 0x68);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformByStackHead(AnchorTable + 12 * anchor, instance + AnchorResultOffset + 12 * anchor);
			host.PopMatrix();
			memory.WriteUInt32(instance + ClearedOffset + 4 * anchor, 0);
		}

		int mode = unchecked((int)memory.ReadUInt32(instance + LabelModeOffset));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassTagGlobal));
		memory.WriteUInt32(instance + LabelEnabledOffset, mode <= 0 ? 1u : 0u);
		uint child = memory.ReadUInt32(instance + 0xB4);
		if (child != 0)
		{
			memory.WriteUInt16(child + 8, (ushort)(memory.ReadUInt16(child + 8) | 0x10));
			child = memory.ReadUInt32(instance + 0xB4);
			memory.WriteUInt16(child + 8, (ushort)(memory.ReadUInt16(child + 8) | 4));
		}

		return instance;
	}

	/// <summary>
	/// The <c>0x0066A8B4</c> floor label request (vtable slot 16, ret 4): when the label flag at +0x100 is set it formats the floor number at +0x88 with <see cref="FloorFormat"/>,
	/// converts every character up to the terminator, and creates a <see cref="FsWarpFloorLabelObject"/> for the position index (the low word of the argument). The original's text buffer
	/// holds 0x20 characters and the conversion loop has no bound, so a formatted text without a terminator would run into the saved registers.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="positionIndex">The position index (the low word of the argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Always 1.</returns>
	[Original(0x0066A8B4)]
	public static uint ShowFloorLabel(uint instance, uint positionIndex, INativeMemory memory, IFsWarpPadHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + LabelEnabledOffset) != 0)
		{
			Span<ushort> text = stackalloc ushort[FsWarpFloorLabelObject.TextLength];
			host.FormatText(text, FloorFormat, memory.ReadUInt32(instance + FloorOffset));
			for (int index = 0; text[index] != 0; index++)
				text[index] = (ushort)host.ConvertCharacter(text[index]);
			FsWarpFloorLabelObject.Create(text, (ushort)positionIndex, memory, host);
		}

		return 1;
	}

	/// <summary>The <c>0x0066AD00</c> tuning initializer: stores 1.0, 8.0 and 1.5 (floats) at <see cref="TuningGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066AD00)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x0066AD38</c> resource load (one SEH frame): allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/>, stores it at <see cref="ArchiveGlobal"/> (zero when the
	/// allocation failed), finishes it when it exists and stores the texture list of <see cref="TextureName"/> at <see cref="TexturesGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066AD38)]
	public static void LoadResources(INativeMemory memory, IFsWarpPadHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
			host.FinishArchive(archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureName));
	}
}
