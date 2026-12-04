using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the warp floor label (vtable <c>0x00B352C0</c>).</summary>
public interface IFsWarpFloorLabelHost : INativeObjectHost
{
	/// <summary>0x00857DEC: copies at most <paramref name="count"/> wide characters from the caller's text buffer, up to and including the terminator (cdecl, three arguments).</summary>
	/// <param name="destination">The destination address.</param>
	/// <param name="source">The caller's text (a local buffer of the original, logged as a stack address).</param>
	/// <param name="count">The character count.</param>
	void CopyWideString(uint destination, ReadOnlySpan<ushort> source, int count);

	/// <summary>0x006DC358: the build mode (cdecl, called without an argument; the callee ignores the stack, so the log shows whatever word the caller left there).</summary>
	/// <returns>The value in <c>eax</c>.</returns>
	uint GetBuildMode();

	/// <summary>0x006DC358: the same function called with the position index pushed (cdecl, one argument); its result scales the table offset.</summary>
	/// <param name="index">The position index (a word).</param>
	/// <returns>The value in <c>eax</c>.</returns>
	uint GetBuildModeOffset(uint index);

	/// <summary>0x007AC344: the width in pixels the window for the text needs (cdecl, one argument).</summary>
	/// <param name="text">The text address.</param>
	/// <returns>The width.</returns>
	int MeasureTextWidth(uint text);

	/// <summary>0x007AC12C: draws a text at a screen position in a color (cdecl, four arguments).</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="text">The text address.</param>
	/// <param name="color">The color.</param>
	void DrawText(float x, float y, uint text, uint color);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();
}

/// <summary>
/// The warp floor label (vtable <see cref="Vtable"/>, 0x70 bytes): a floor text (such as "1F") that waits, fades in, holds, fades out and then marks itself
/// for release (state at +0x6C, countdown at +0x60, alpha at +0x64), drawn with a dark outline at a screen position picked by the word at +0x68.
/// </summary>
public static class FsWarpFloorLabelObject
{
	/// <summary>The vtable the constructor stores.</summary>
	public const uint Vtable = 0x00B352C0;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0x70;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA328;

	/// <summary>The dword stored at +4 of the object.</summary>
	public const uint ClassTagGlobal = 0x009C9550;

	/// <summary>The offset of the text copy.</summary>
	public const uint TextOffset = 0x1C;

	/// <summary>The number of wide characters the constructor copies.</summary>
	public const int TextLength = 0x20;

	/// <summary>The default screen position table (x and y floats per entry).</summary>
	public const uint DefaultPositionTable = 0x009C94A0;

	/// <summary>The positions used in the area 2 variant of the build mode 1 tables.</summary>
	public const uint AreaTwoPositionTable = 0x009C94A8;

	/// <summary>The positions used in the area 3 variant of the build mode 1 tables.</summary>
	public const uint AreaThreePositionTable = 0x009C94B8;

	/// <summary>The positions used in the area 4 variant of the build mode 1 tables.</summary>
	public const uint AreaFourPositionTable = 0x009C94D0;

	/// <summary>The area global the build mode 1 position lookup switches on.</summary>
	public const uint AreaGlobal = 0x00A48A3C;

	private const uint FadeStepGlobal = 0x009399D0;
	private const uint FadeLowGlobal = 0x009399D4;
	private const uint FadeHighGlobal = 0x009399CC;
	private const uint OffsetPositiveGlobal = 0x009399C4;
	private const uint OffsetNegativeGlobal = 0x009399C8;
	private const uint UnsignedCorrectionGlobal = 0x00939990;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>
	/// The <c>0x0066A92C</c> factory (cdecl, two arguments; one SEH frame): allocates <see cref="ObjectSize"/> bytes and, when that succeeds, constructs the label under
	/// the task list at <see cref="TaskListGlobal"/>.
	/// </summary>
	/// <param name="text">The text (the caller's local buffer).</param>
	/// <param name="positionIndex">The screen position index (the low word of the second argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0066A92C)]
	public static uint Create(ReadOnlySpan<ushort> text, ushort positionIndex, INativeMemory memory, IFsWarpFloorLabelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(TaskListGlobal), text, positionIndex, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0066A9AC</c> constructor (ret 0xC): runs the task object base constructor, stores the vtable and class tag, copies the text, and starts the label at alpha 0, state 0 with
	/// a countdown of 0x18 and the position index.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="text">The text (the caller's local buffer).</param>
	/// <param name="positionIndex">The screen position index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066A9AC)]
	public static uint Construct(uint instance, uint parent, ReadOnlySpan<ushort> text, ushort positionIndex, INativeMemory memory, IFsWarpFloorLabelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassTagGlobal));
		host.CopyWideString(instance + TextOffset, text, TextLength);
		memory.WriteUInt32(instance + 0x5C, 0xFFFFFFFF);
		memory.WriteUInt16(instance + 0x5A, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt16(instance + 0x68, positionIndex);
		memory.WriteUInt32(instance + 0x6C, 0);
		memory.WriteUInt32(instance + 0x60, 0x18);
		return instance;
	}

	/// <summary>The <c>0x0066AA08</c> step (vtable slot 1): runs the handler of the state at +0x6C (0 wait, 1 fade in, 2 hold, 3 fade out); any other state does nothing.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066AA08)]
	public static void Step(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		switch (memory.ReadUInt32(instance + 0x6C))
		{
			case 0:
				StepWait(instance, memory);
				break;
			case 1:
				StepFadeIn(instance, memory);
				break;
			case 2:
				StepHold(instance, memory);
				break;
			case 3:
				StepFadeOut(instance, memory);
				break;
		}
	}

	/// <summary>The <c>0x0066AD20</c> wait handler: counts the dword at +0x60 down by one and moves to the fade-in state when it goes negative.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066AD20)]
	public static void StepWait(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int remaining = unchecked((int)memory.ReadUInt32(instance + 0x60)) - 1;
		memory.WriteUInt32(instance + 0x60, unchecked((uint)remaining));
		if (remaining < 0)
			memory.WriteUInt32(instance + 0x6C, 1);
	}

	/// <summary>
	/// The <c>0x0066AA80</c> fade-in handler: raises the alpha at +0x64 by the fade step; when the sum exceeds the fade ceiling it moves to the hold state with alpha 255.0 and a countdown
	/// of 0x5A, otherwise it stores the sum.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066AA80)]
	public static void StepFadeIn(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double alpha = (double)ReadSingle(memory, FadeStepGlobal) + ReadSingle(memory, instance + 0x64);
		if (alpha > ReadSingle(memory, FadeHighGlobal))
		{
			memory.WriteUInt32(instance + 0x6C, 2);
			memory.WriteUInt32(instance + 0x64, 0x437F0000);
			memory.WriteUInt32(instance + 0x60, 0x5A);
		}
		else
		{
			WriteSingle(memory, instance + 0x64, (float)alpha);
		}
	}

	/// <summary>The <c>0x0066AA68</c> hold handler: counts the dword at +0x60 down by one and moves to the fade-out state when it goes negative.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066AA68)]
	public static void StepHold(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int remaining = unchecked((int)memory.ReadUInt32(instance + 0x60)) - 1;
		memory.WriteUInt32(instance + 0x60, unchecked((uint)remaining));
		if (remaining < 0)
			memory.WriteUInt32(instance + 0x6C, 3);
	}

	/// <summary>
	/// The <c>0x0066AA38</c> fade-out handler: lowers the alpha at +0x64 by the fade step and stores it while it stays at or above the fade floor; otherwise it clears the alpha and sets bit 0 of
	/// the flag word at +8 (the object is released).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066AA38)]
	public static void StepFadeOut(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double alpha = (double)ReadSingle(memory, instance + 0x64) - ReadSingle(memory, FadeStepGlobal);
		if (alpha >= ReadSingle(memory, FadeLowGlobal))
		{
			WriteSingle(memory, instance + 0x64, (float)alpha);
			return;
		}

		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The <c>0x0066AC98</c> position lookup (ret 8): copies the two floats of the default table, or, when the build mode is 1, of the table of the area at <see cref="AreaGlobal"/> (2, 3 or 4, else the default)
	/// advanced by eight times the second build mode query of the index.
	/// </summary>
	/// <param name="destination">The two-dword destination.</param>
	/// <param name="index">The position index (a word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The destination.</returns>
	[Original(0x0066AC98)]
	public static uint LookupPosition(uint destination, ushort index, INativeMemory memory, IFsWarpFloorLabelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ReadPosition(index, memory, host, out uint x, out uint y);
		memory.WriteUInt32(destination, x);
		memory.WriteUInt32(destination + 4, y);
		return destination;
	}

	private static void ReadPosition(ushort index, INativeMemory memory, IFsWarpFloorLabelHost host, out uint x, out uint y)
	{
		uint table = DefaultPositionTable;
		if (host.GetBuildMode() == 1)
		{
			uint area = memory.ReadUInt32(AreaGlobal);
			if (area == 2)
				table = AreaTwoPositionTable;
			else if (area == 3)
				table = AreaThreePositionTable;
			else if (area == 4)
				table = AreaFourPositionTable;
			uint offset = host.GetBuildModeOffset(index);
			table = unchecked(table + (offset << 3));
		}

		x = memory.ReadUInt32(table);
		y = memory.ReadUInt32(table + 4);
	}

	/// <summary>
	/// The <c>0x0066AAB4</c> draw (vtable slot 2): looks the position up, centers it on half the text width, draws the text eight times offset by 2.0 in every direction in the alpha
	/// color (outline), then with render state 0x1C off once in white at the alpha.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066AAB4)]
	public static void Draw(uint instance, INativeMemory memory, IFsWarpFloorLabelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ReadPosition(memory.ReadUInt16(instance + 0x68), memory, host, out uint positionX, out uint positionY);
		uint text = instance + TextOffset;
		uint half = (uint)host.MeasureTextWidth(text) >> 1;
		float negative = ReadSingle(memory, OffsetNegativeGlobal);
		float positive = ReadSingle(memory, OffsetPositiveGlobal);
		float y = BitConverter.UInt32BitsToSingle(positionY);
		double alpha = ReadSingle(memory, instance + 0x64);
		double shifted = BitConverter.UInt32BitsToSingle(positionX) - ((double)unchecked((int)half) + ReadSingle(memory, UnsignedCorrectionGlobal + (half >> 31) * 4));
		uint outline = unchecked((uint)FloatingPointMath.TruncateToInt64(alpha)) << 24;
		float x = (float)shifted;
		host.DrawText((float)(negative + shifted), (float)((double)y + negative), text, outline);
		host.DrawText(x, (float)(negative + (double)y), text, outline);
		host.DrawText((float)(positive + (double)x), (float)(negative + (double)y), text, outline);
		host.DrawText((float)(negative + (double)x), y, text, outline);
		host.DrawText((float)(positive + (double)x), y, text, outline);
		host.DrawText((float)(negative + (double)x), (float)(positive + (double)y), text, outline);
		host.DrawText(x, (float)(positive + (double)y), text, outline);
		host.DrawText((float)((double)x + positive), (float)(positive + (double)y), text, outline);
		uint color = (unchecked((uint)FloatingPointMath.TruncateToInt64(ReadSingle(memory, instance + 0x64))) << 24) | 0xFFFFFF;
		host.DisableRenderState();
		host.DrawText(x, y, text, color);
		host.RestoreRenderState();
	}
}
