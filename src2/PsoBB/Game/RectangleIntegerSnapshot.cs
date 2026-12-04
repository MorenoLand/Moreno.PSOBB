using System.Buffers.Binary;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// Clamps an object's level into a range and refreshes the integer copy of its floating-point rectangle,
/// moving coordinates of 1000 or more back by 1000.
/// </summary>
public static class RectangleIntegerSnapshot
{
	/// <summary>Offset of the dword copied into <see cref="SourceCopyOffset"/>.</summary>
	public const int SourceOffset = 0x60;

	/// <summary>Offset of the float X coordinate.</summary>
	public const int XOffset = 0x360;

	/// <summary>Offset of the float Y coordinate.</summary>
	public const int YOffset = 0x364;

	/// <summary>Offset of the float height.</summary>
	public const int HeightOffset = 0x368;

	/// <summary>Offset of the float width.</summary>
	public const int WidthOffset = 0x36C;

	/// <summary>Offset of the 32-bit level clamped into the requested range.</summary>
	public const int LevelOffset = 0x370;

	/// <summary>Offset that receives a copy of the dword at <see cref="SourceOffset"/>.</summary>
	public const int SourceCopyOffset = 0x38C;

	/// <summary>Offset of the flag set to 1 when either coordinate was moved back by 1000.</summary>
	public const int WrappedFlagOffset = 0x394;

	/// <summary>Offset of the float extent chosen from the integer height.</summary>
	public const int ExtentOffset = 0x3A0;

	/// <summary>Offset of the integer X coordinate.</summary>
	public const int IntegerXOffset = 0x3A8;

	/// <summary>Offset of the integer Y coordinate.</summary>
	public const int IntegerYOffset = 0x3AC;

	/// <summary>Offset of the integer width.</summary>
	public const int IntegerWidthOffset = 0x3B0;

	/// <summary>Offset of the integer height.</summary>
	public const int IntegerHeightOffset = 0x3B4;

	/// <summary>Raw bits of 400.0f, the extent for a positive height.</summary>
	public const uint PositiveExtentBits = 0x43C80000u;

	/// <summary>Raw bits of 250.0f, the extent for a zero or negative height.</summary>
	public const uint OtherExtentBits = 0x437A0000u;

	/// <summary>
	/// Runs the update at 0x00606A34: the level becomes <paramref name="low"/> when it is at or below it, else
	/// <paramref name="high"/> when it is at or above it; X (when <c>X &gt;= 1000</c>) and Y (when not <c>Y &lt; 1000</c>,
	/// so also for a NaN) are reduced by 1000 before truncation and set the wrapped flag; all four rectangle values are
	/// truncated toward zero as the x87 integer store does; the dword at <c>+0x60</c> is copied, and the extent becomes
	/// 400 for a positive integer height and 250 otherwise.
	/// </summary>
	/// <param name="self">The object (at least 0x3B8 bytes).</param>
	/// <param name="low">The lower level bound.</param>
	/// <param name="high">The upper level bound.</param>
	[Original(0x00606A34)]
	public static void Update(Span<byte> self, int low, int high)
	{
		int level = BinaryPrimitives.ReadInt32LittleEndian(self[LevelOffset..]);
		if (level <= low)
			level = low;
		else if (level >= high)
			level = high;
		BinaryPrimitives.WriteInt32LittleEndian(self[LevelOffset..], level);

		float x = ReadSingle(self, XOffset);
		if (x >= 1000.0f)
		{
			WriteInt(self, IntegerXOffset, FloatingPointMath.TruncateToInt32((double)x - 1000.0));
			WriteInt(self, WrappedFlagOffset, 1);
		}
		else
		{
			WriteInt(self, IntegerXOffset, FloatingPointMath.TruncateToInt32(x));
		}

		float y = ReadSingle(self, YOffset);
		if (!(y < 1000.0f))
		{
			WriteInt(self, IntegerYOffset, FloatingPointMath.TruncateToInt32((double)y - 1000.0));
			WriteInt(self, WrappedFlagOffset, 1);
		}
		else
		{
			WriteInt(self, IntegerYOffset, FloatingPointMath.TruncateToInt32(y));
		}

		WriteInt(self, IntegerWidthOffset, FloatingPointMath.TruncateToInt32(ReadSingle(self, WidthOffset)));
		int height = FloatingPointMath.TruncateToInt32(ReadSingle(self, HeightOffset));
		WriteInt(self, IntegerHeightOffset, height);
		BinaryPrimitives.WriteUInt32LittleEndian(self[SourceCopyOffset..], BinaryPrimitives.ReadUInt32LittleEndian(self[SourceOffset..]));
		BinaryPrimitives.WriteUInt32LittleEndian(self[ExtentOffset..], height > 0 ? PositiveExtentBits : OtherExtentBits);
	}

	private static float ReadSingle(ReadOnlySpan<byte> self, int offset) => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(self[offset..]));

	private static void WriteInt(Span<byte> self, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(self[offset..], value);
}
