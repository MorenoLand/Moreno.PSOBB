using PsoBB.Mathematics;

namespace PsoBB.Graphics;

/// <summary>
/// Software color-blending and interpolation helpers.
/// </summary>
public static class ColorMath
{
	/// <summary>
	/// Pulses a base RGB color smoothly to white and back across a periodic frame window.
	/// </summary>
	/// <param name="red">Base red channel.</param>
	/// <param name="green">Base green channel.</param>
	/// <param name="blue">Base blue channel.</param>
	/// <param name="frame">Current frame counter.</param>
	/// <param name="period">Cycle length in frames.</param>
	/// <param name="start">Cycle frame where the highlight ramp starts.</param>
	/// <param name="peak">Cycle frame where the highlight reaches full white.</param>
	/// <param name="end">Cycle frame where the highlight finishes returning to base.</param>
	/// <returns>Opaque <c>0xAARRGGBB</c> color value.</returns>
	[Original(0x007A919C)]
	public static uint PulseToWhite(byte red, byte green, byte blue, int frame, int period, int start, int peak, int end)
	{
		int cycleFrame = frame % period;
		if (cycleFrame < start || cycleFrame > end)
			return blue | ((uint)green << 8) | ((uint)red << 16) | 0xFF000000u;

		double factor = cycleFrame >= peak
			? (double)(end - cycleFrame) / (double)(end - peak)
			: (double)(cycleFrame - start) / (double)(peak - start);

		byte r = unchecked((byte)FloatingPointMath.TruncateToInt64(red + (255 - red) * factor));
		byte g = unchecked((byte)FloatingPointMath.TruncateToInt64(green + (255 - green) * factor));
		byte b = unchecked((byte)FloatingPointMath.TruncateToInt64(blue + (255 - blue) * factor));
		return b | ((uint)g << 8) | ((uint)r << 16) | 0xFF000000u;
	}
}
