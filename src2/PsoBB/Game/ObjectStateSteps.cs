using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// Small per-object state steps that read and write fields of an object whose full layout is
/// not known yet (<c>0x00601BC0</c>, <c>0x00603BC8</c>, <c>0x00603C24</c>, <c>0x00605080</c>).
/// The x87 arithmetic runs in double precision and is stored back as single precision.
/// </summary>
public static class ObjectStateSteps
{
	/// <summary>Offset of the single-precision ramp level read and written by <see cref="StepRamp"/>.</summary>
	public const int RampLevelOffset = 0x248;

	/// <summary>Offset of the 32-bit ramp state (0 idle, 1 falling, 2 rising, 3 holding).</summary>
	public const int RampStateOffset = 0x24C;

	/// <summary>Offset of the 32-bit flags word tested by <see cref="SelectMode"/>.</summary>
	public const int ModeFlagsOffset = 0x34;

	/// <summary>Offset of the signed kind byte tested by <see cref="SelectMode"/>.</summary>
	public const int ModeKindOffset = 0x31;

	/// <summary>Offset of the flags word whose bit 30 holds the wave direction for <see cref="StepWave"/>.</summary>
	public const int WaveFlagsOffset = 0x484;

	/// <summary>Offset of the single-precision wave level stepped by <see cref="StepWave"/>.</summary>
	public const int WaveLevelOffset = 0x494;

	/// <summary>Bit of the wave flags that is set while the level falls.</summary>
	public const uint WaveFallingBit = 0x40000000;

	/// <summary>Offset of the 16-bit selection word written by <see cref="UpdateSelectionWord"/>.</summary>
	public const int SelectionWordOffset = 0xB8;

	/// <summary>Offset of the 32-bit field (a pointer in the original) tested for zero by <see cref="UpdateSelectionWord"/>.</summary>
	public const int SelectionPointerOffset = 0x3C4;

	/// <summary>Offset of the unsigned byte multiplied by four by <see cref="UpdateSelectionWord"/>.</summary>
	public const int SelectionCountOffset = 0x49F;

	/// <summary>Ramp floor constant at <c>0x0092E1E8</c>.</summary>
	public const float RampFloor = 0.0f;

	/// <summary>Ramp step constant at <c>0x0092E1EC</c>.</summary>
	public const float RampStep = 0.5f;

	/// <summary>Ramp ceiling constant at <c>0x0092E1F0</c> (bits <c>0x3FB33333</c>).</summary>
	public const float RampCeiling = 1.4f;

	/// <summary>Wave step constant at <c>0x0092E31C</c> (bits <c>0x3CF5C28F</c>).</summary>
	public const float WaveStep = 0.03f;

	/// <summary>Wave lower bound constant at <c>0x0092E320</c>.</summary>
	public const float WaveFloor = 0.0f;

	/// <summary>Wave upper bound constant at <c>0x0092E324</c>.</summary>
	public const float WaveCeiling = 1.0f;

	/// <summary>
	/// Advances the ramp state machine (<c>0x00601BC0</c>). State 1 lowers the level by 0.5 and
	/// switches to state 0 with a zero level once it would reach zero or below (a level already at
	/// or below zero, or NaN, is left alone). State 2 raises the level by 0.5 and switches to
	/// state 3 with the level pinned at 1.4 once it would reach 1.4 (a level already at or above
	/// 1.4 is left alone). State 3 switches to state 1; any other state does nothing.
	/// </summary>
	/// <param name="owner">The object bytes, at least <c>0x250</c> long.</param>
	[Original(0x00601BC0)]
	public static void StepRamp(Span<byte> owner)
	{
		int state = BinaryPrimitives.ReadInt32LittleEndian(owner[RampStateOffset..]);
		double level = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(owner[RampLevelOffset..]));
		if (state == 1)
		{
			if (!(level > RampFloor))
				return;
			double lowered = level - RampStep;
			if (lowered > RampFloor)
			{
				WriteSingle(owner, RampLevelOffset, lowered);
				return;
			}

			BinaryPrimitives.WriteInt32LittleEndian(owner[RampStateOffset..], 0);
			BinaryPrimitives.WriteInt32LittleEndian(owner[RampLevelOffset..], 0);
		}
		else if (state == 2)
		{
			if (level >= RampCeiling)
				return;
			double raised = level + RampStep;
			if (RampCeiling > raised)
			{
				WriteSingle(owner, RampLevelOffset, raised);
				return;
			}

			BinaryPrimitives.WriteInt32LittleEndian(owner[RampStateOffset..], 3);
			BinaryPrimitives.WriteInt32LittleEndian(owner[RampLevelOffset..], 0x3FB33333);
		}
		else if (state == 3)
		{
			BinaryPrimitives.WriteInt32LittleEndian(owner[RampStateOffset..], 1);
		}
	}

	/// <summary>
	/// Picks a mode for the object passed in <c>eax</c> (<c>0x00603BC8</c>): 0 when bit 0 of the
	/// flags word at <c>+0x34</c> is set, otherwise 2 when the signed kind byte at <c>+0x31</c> is 6,
	/// otherwise 1.
	/// </summary>
	/// <param name="owner">The object bytes, at least <c>0x38</c> long.</param>
	/// <returns>The mode: 0, 1 or 2.</returns>
	[Original(0x00603BC8)]
	public static int SelectMode(ReadOnlySpan<byte> owner)
	{
		if ((BinaryPrimitives.ReadUInt32LittleEndian(owner[ModeFlagsOffset..]) & 1) != 0)
			return 0;
		return (sbyte)owner[ModeKindOffset] == 6 ? 2 : 1;
	}

	/// <summary>
	/// Steps a triangle wave between 0 and 1 by 0.03 (<c>0x00603C24</c>). The level rises while bit 30
	/// of the flags at <c>+0x484</c> is clear and falls while it is set. Reaching 1 or more pins the
	/// level at 1 and sets the bit; reaching 0 or less (or NaN) zeroes the level and clears the bit.
	/// The flags word is written only when one of the bounds is reached.
	/// </summary>
	/// <param name="owner">The object bytes, at least <c>0x498</c> long.</param>
	[Original(0x00603C24)]
	public static void StepWave(Span<byte> owner)
	{
		uint flags = BinaryPrimitives.ReadUInt32LittleEndian(owner[WaveFlagsOffset..]);
		double level = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(owner[WaveLevelOffset..]));
		double next = (flags & WaveFallingBit) == 0 ? level + WaveStep : level - WaveStep;
		if (next >= WaveCeiling)
		{
			flags |= WaveFallingBit;
			BinaryPrimitives.WriteUInt32LittleEndian(owner[WaveFlagsOffset..], flags);
			next = WaveCeiling;
		}

		if (next > WaveFloor)
		{
			WriteSingle(owner, WaveLevelOffset, next);
			return;
		}

		BinaryPrimitives.WriteInt32LittleEndian(owner[WaveLevelOffset..], 0);
		BinaryPrimitives.WriteUInt32LittleEndian(owner[WaveFlagsOffset..], flags & ~WaveFallingBit);
	}

	/// <summary>
	/// Writes the 16-bit selection word at <c>+0xB8</c> (<c>0x00605080</c>): 0 when
	/// <paramref name="mode"/> is 1 and 1 otherwise, plus 2 when the 32-bit field at <c>+0x3C4</c>
	/// is zero, plus four times the unsigned byte at <c>+0x49F</c>.
	/// </summary>
	/// <param name="owner">The object bytes, at least <c>0x4A0</c> long.</param>
	/// <param name="mode">The stack argument compared with 1.</param>
	[Original(0x00605080)]
	public static void UpdateSelectionWord(Span<byte> owner, int mode)
	{
		int value = mode == 1 ? 0 : 1;
		if (BinaryPrimitives.ReadInt32LittleEndian(owner[SelectionPointerOffset..]) == 0)
			value += 2;
		value += owner[SelectionCountOffset] * 4;
		BinaryPrimitives.WriteUInt16LittleEndian(owner[SelectionWordOffset..], unchecked((ushort)value));
	}

	private static void WriteSingle(Span<byte> owner, int offset, double value) =>
		BinaryPrimitives.WriteInt32LittleEndian(owner[offset..], BitConverter.SingleToInt32Bits((float)value));
}
