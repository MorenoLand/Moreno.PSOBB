using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// Updates the 32x32 caustic/water UV displacement buffer and shared 360-degree sine lookup table
/// (<c>0x00503750</c>, <c>0x00503B98</c>, <c>0x005041F0</c>, <c>0x0050431A</c>, <c>0x00504776</c>, <c>0x00504CF8</c>).
/// </summary>
public static class CausticWaterGrid
{
	/// <summary>Width and height of one caustic tile quadrant in texels.</summary>
	public const int GridSide = 32;

	/// <summary>Row stride (in 16-bit entries) of the 64x64 <see cref="IndexLut"/> table.</summary>
	public const int LutRowStride = 64;

	/// <summary>Number of angular samples stored in <see cref="SineLut"/>.</summary>
	public const int SineTableLength = 360;

	private const float AngleCircle = 360.0f;
	private const float AngleTurnUnits = 65536.0f;

	/// <summary>Gets or sets the 360-entry sine lookup table allocated by <see cref="InitializeSineLut"/> (<c>0x00A72B28</c>).</summary>
	[OriginalGlobal(0x00A72B28)]
	public static float[]? SineLut { get; set; }

	/// <summary>Gets or sets the 64x64 texel indirection LUT (<c>0x00A72B2C</c>).</summary>
	[OriginalGlobal(0x00A72B2C)]
	public static ushort[]? IndexLut { get; set; }

	/// <summary>
	/// Resets both LUT references to <see langword="null"/>.
	/// </summary>
	public static void ResetGlobals()
	{
		SineLut = null;
		IndexLut = null;
	}

	/// <summary>
	/// Releases <see cref="SineLut"/> if allocated (<c>0x00503750</c>).
	/// </summary>
	/// <returns>The previously allocated table, or <see langword="null"/>.</returns>
	[Original(0x00503750)]
	public static float[]? ReleaseSineLut()
	{
		float[]? previous = SineLut;
		if (previous is not null)
			SineLut = null;
		return previous;
	}

	/// <summary>
	/// Allocates and populates the 360-degree sine lookup table via <see cref="FixedPointTrigonometry.Sine"/> (<c>0x00504CF8</c>).
	/// </summary>
	[Original(0x00504CF8)]
	public static void InitializeSineLut()
	{
		float[] table = new float[SineTableLength];
		for (int degree = 0; degree < SineTableLength; degree++)
		{
			int angle = (int)((double)degree * AngleTurnUnits / AngleCircle);
			table[degree] = (float)FixedPointTrigonometry.Sine(angle);
		}
		SineLut = table;
	}

	/// <summary>
	/// Samples <see cref="SineLut"/> for an arbitrary signed degree value (<c>0x005041F0</c>).
	/// </summary>
	/// <param name="degrees">Angle in degrees.</param>
	/// <returns>The sine value from <see cref="SineLut"/>.</returns>
	[Original(0x005041F0)]
	public static double LookupSine(double degrees)
	{
		int truncated = (int)degrees;
		int index = Math.Abs(truncated % SineTableLength);
		return SineLut![index];
	}

	/// <summary>
	/// Steps the packed 16-bit UV grid using <see cref="IndexLut"/> target addresses and folds the quadrant (<c>0x0050431A</c>).
	/// </summary>
	/// <param name="grid">The packed UV buffer (<c>u | (v &lt;&lt; 8)</c>).</param>
	/// <param name="amplitudeU">Horizontal sine amplitude.</param>
	/// <param name="amplitudeV">Vertical sine amplitude.</param>
	/// <param name="phaseU">Initial U phase.</param>
	/// <param name="phaseV">Initial V phase.</param>
	/// <param name="phaseStep">Phase increment per grid step.</param>
	/// <returns>The last mirrored UV value written.</returns>
	[Original(0x0050431A)]
	public static ushort StepIndexedUv(
		Span<ushort> grid,
		byte amplitudeU,
		byte amplitudeV,
		int phaseU,
		int phaseV,
		byte phaseStep) =>
		StepGridCore(grid, amplitudeU, amplitudeV, phaseU, phaseV, phaseStep, useIndexedTarget: true);

	/// <summary>
	/// Steps a contiguous 32x32 block of the packed UV grid linearly and folds the quadrant (<c>0x00504776</c>).
	/// </summary>
	/// <param name="grid">The packed UV buffer (<c>u | (v &lt;&lt; 8)</c>).</param>
	/// <param name="amplitudeU">Horizontal sine amplitude.</param>
	/// <param name="amplitudeV">Vertical sine amplitude.</param>
	/// <param name="phaseU">Initial U phase.</param>
	/// <param name="phaseV">Initial V phase.</param>
	/// <param name="phaseStep">Phase increment per grid step.</param>
	/// <returns>The last mirrored UV value written.</returns>
	[Original(0x00504776)]
	public static ushort StepLinearUv(
		Span<ushort> grid,
		byte amplitudeU,
		byte amplitudeV,
		int phaseU,
		int phaseV,
		byte phaseStep) =>
		StepGridCore(grid, amplitudeU, amplitudeV, phaseU, phaseV, phaseStep, useIndexedTarget: false);

	/// <summary>
	/// Scrolls the 32x32 caustic UV quadrant along <paramref name="scrollU"/> and/or <paramref name="scrollV"/>,
	/// applies a global sine-modulated delta from <paramref name="degrees"/> and <paramref name="amplitude"/>,
	/// and mirrors the quadrant into the full 64x64 grid when scrolling (<c>0x00503B98</c>).
	/// </summary>
	/// <param name="grid">The packed UV buffer (<c>u | (v &lt;&lt; 8)</c>).</param>
	/// <param name="scrollU">Horizontal texel shift applied modulo 32 (non-zero enables U pass).</param>
	/// <param name="scrollV">Vertical texel shift applied modulo 32 (non-zero enables V pass).</param>
	/// <param name="amplitude">Global modulation amplitude byte.</param>
	/// <param name="degrees">Phase angle in degrees passed to <see cref="LookupSine"/>.</param>
	/// <returns>The loop completion value (<c>64</c> when scrolled, or the halved modulation delta otherwise).</returns>
	[Original(0x00503B98)]
	public static int ScrollAndStepUv(Span<ushort> grid, int scrollU, int scrollV, byte amplitude, int degrees)
	{
		double sinValue = LookupSine((double)unchecked((uint)degrees));
		int scaled = Math.Clamp((int)unchecked((short)(int)(sinValue * amplitude)), 0, 255);
		int halfDelta = scaled / 2;

		uint axisFlags = 0;
		int passCount = 0;
		if (scrollU != 0)
		{
			axisFlags = 1u;
			passCount = 1;
		}
		if (scrollV != 0)
		{
			axisFlags |= 2u;
			passCount++;
		}

		if (axisFlags == 0)
		{
			for (int i = 0; i < GridSide * GridSide; i++)
				grid[i] = PackClampedUv(grid[i], halfDelta);
			return halfDelta;
		}

		int stepU = scrollU & (GridSide - 1);
		int stepV = scrollV & (GridSide - 1);
		ushort[]? indexLut = IndexLut;
		Span<ushort> scratch = stackalloc ushort[GridSide * 2];

		for (int pass = 0; pass < passCount; pass++)
		{
			bool horizontal = (axisFlags & 1u) != 0;
			int initialStep = horizontal ? stepU : stepV;

			for (int row = 0; row < GridSide; row++)
			{
				uint dstCol = unchecked((uint)initialStep);
				for (int col = 0; col < GridSide; col++)
				{
					int srcIndex = horizontal
						? LookupGridIndex(indexLut, row, unchecked((byte)dstCol))
						: LookupGridIndex(indexLut, unchecked((byte)dstCol), row);

					scratch[2 * (col + 1) - 1] = PackClampedUv(grid[srcIndex], halfDelta);
					scratch[2 * unchecked((int)dstCol)] = unchecked((ushort)srcIndex);

					dstCol++;
					if (dstCol >= GridSide)
						dstCol -= GridSide;
				}

				for (int k = 0; k < GridSide; k++)
					grid[scratch[2 * k]] = scratch[2 * k + 1];
			}

			axisFlags &= horizontal ? ~1u : ~2u;
		}

		MirrorQuadrant(grid, indexLut);
		return GridSide * 2;
	}

	private static ushort StepGridCore(
		Span<ushort> grid,
		byte amplitudeU,
		byte amplitudeV,
		int phaseU,
		int phaseV,
		byte phaseStep,
		bool useIndexedTarget)
	{
		float[] sineLut = SineLut!;
		ushort[]? indexLut = IndexLut;
		int linearIndex = 0;

		for (int row = 0; row < GridSide; row++)
		{
			double vPhase = (double)unchecked((uint)phaseV);
			int vIdx = Math.Abs(FloatingPointMath.TruncateToInt32(vPhase) % SineTableLength);
			short rowBase = unchecked((short)(int)(sineLut[vIdx] * amplitudeV));

			int curUPhase = phaseU;
			for (int col = 0; col < GridSide; col++)
			{
				double uPhase = (double)unchecked((uint)curUPhase);
				int uIdx = Math.Abs(FloatingPointMath.TruncateToInt32(uPhase) % SineTableLength);
				int combined = unchecked((short)(int)(sineLut[uIdx] * amplitudeU + rowBase));
				combined = Math.Clamp(combined, 0, 255);
				int delta = combined / 2;

				int dst = useIndexedTarget
					? LookupGridIndex(indexLut, row, col)
					: linearIndex++;

				grid[dst] = PackClampedUv(grid[dst], delta);
				curUPhase = unchecked(curUPhase + phaseStep);
			}

			phaseV = unchecked(phaseV + phaseStep);
		}

		return MirrorQuadrant(grid, indexLut);
	}

	private static ushort PackClampedUv(ushort packed, int delta)
	{
		int hi = Math.Clamp((int)unchecked((ushort)((ushort)delta + ((packed & 0xFF00) >> 8))), 0, 255);
		int lo = Math.Clamp((int)unchecked((ushort)((ushort)delta + (packed & 0xFF))), 0, 255);
		return unchecked((ushort)(lo | (hi << 8)));
	}

	private static ushort MirrorQuadrant(Span<ushort> grid, ushort[]? indexLut)
	{
		ushort last = 0;
		for (int row = 0; row < GridSide; row++)
		{
			int mirrorRow = row + GridSide;
			for (int col = 0; col < GridSide; col++)
			{
				int mirrorCol = col + GridSide;
				int src = LookupGridIndex(indexLut, row, col);
				int dstRight = LookupGridIndex(indexLut, row, mirrorCol);
				int dstBottom = LookupGridIndex(indexLut, mirrorRow, col);
				int dstCorner = LookupGridIndex(indexLut, mirrorRow, mirrorCol);

				last = grid[src];
				grid[dstRight] = last;
				grid[dstBottom] = last;
				grid[dstCorner] = last;
			}
		}

		return last;
	}

	private static int LookupGridIndex(ushort[]? indexLut, int row, int col) =>
		indexLut is not null ? indexLut[(row << 6) + col] : 0;
}
