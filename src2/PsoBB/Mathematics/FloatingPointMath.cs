namespace PsoBB.Mathematics;

/// <summary>
/// The floating-point helpers the client uses for vector and angle work.
/// </summary>
public static class FloatingPointMath
{
	/// <summary>
	/// Returns the absolute value, preserving negative zero and clearing only a set sign bit.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>The absolute value.</returns>
	[Original(0x0082E900)]
	public static float Absolute(float value)
	{
		uint bits = BitConverter.SingleToUInt32Bits(value);
		return bits > 0x80000000u ? -value : value;
	}

	/// <summary>
	/// Returns the square root of a non-negative value; for a negative value it returns the
	/// negated square root of the magnitude instead of a NaN.
	/// </summary>
	/// <param name="value">The value to take the square root of.</param>
	/// <returns>The square root, with the sign of the input preserved.</returns>
	[Original(0x0082DC9C)]
	public static float SquareRoot(float value)
	{
		if (!(value >= 0.0f))
			return -(float)Math.Sqrt(-value);
		return (float)Math.Sqrt(value);
	}

	/// <summary>
	/// Converts a double to a 32-bit integer by truncating toward zero, returning
	/// <see cref="int.MinValue"/> for a NaN, an infinity or a value outside the integer range, as the x87
	/// integer store does.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>The truncated integer or the integer indefinite value.</returns>
	public static int TruncateToInt32(double value)
	{
		if (!(value > -2147483649.0 && value < 2147483648.0))
			return int.MinValue;
		return (int)value;
	}

	/// <summary>
	/// Converts a double to a 64-bit integer by truncating toward zero, returning
	/// <see cref="long.MinValue"/> for a NaN, an infinity or a value outside the integer range, as the x87
	/// integer store does. The original <c>__ftol</c> returns this value in <c>edx:eax</c>.
	/// </summary>
	/// <param name="value">The value to convert.</param>
	/// <returns>The truncated integer or the integer indefinite value.</returns>
	[Original(0x008CB1E8, "__ftol")]
	public static long TruncateToInt64(double value)
	{
		if (!(value >= -9223372036854775808.0 && value < 9223372036854775808.0))
			return long.MinValue;
		return (long)value;
	}

	/// <summary>
	/// Returns whether either component of a two-dimensional vector is an infinity or a NaN, recognized by its all-ones exponent.
	/// </summary>
	/// <param name="x">The first component.</param>
	/// <param name="y">The second component.</param>
	/// <returns><see langword="true"/> when either component is not finite.</returns>
	[Original(0x0078B26C)]
	public static bool HasNonFiniteComponent(float x, float y) => IsNonFinite(x) || IsNonFinite(y);

	/// <summary>
	/// Returns whether a single-precision value is an infinity or a NaN.
	/// </summary>
	/// <param name="value">The value to test.</param>
	/// <returns><see langword="true"/> when the value has an all-ones exponent.</returns>
	internal static bool IsNonFinite(float value) =>
		(BitConverter.SingleToUInt32Bits(value) & 0x7F800000u) == 0x7F800000u;

	/// <summary>
	/// Truncates a single-precision value toward zero in double precision, matching the x87 round-to-nearest-even adjustment used by the Ninja renderer.
	/// </summary>
	/// <param name="value">The value to truncate.</param>
	/// <returns>The integral value truncated toward zero.</returns>
	[Original(0x0083C230)]
	public static double TruncateTowardsZero(float value)
	{
		double abs = Absolute(value);
		double rounded = Math.Round(abs, MidpointRounding.ToEven);
		double adjusted = abs <= rounded && abs != rounded ? rounded + -1.0f : rounded;
		double result = abs != rounded ? adjusted : rounded;
		return value >= 0.0 ? result : -result;
	}

	/// <summary>
	/// Clamps a signed 32-bit integer into <c>[min, max]</c> (<c>0x007A8F0C</c>).
	/// </summary>
	/// <param name="value">The value to clamp.</param>
	/// <param name="min">Inclusive lower bound.</param>
	/// <param name="max">Inclusive upper bound.</param>
	/// <returns>The clamped integer (<paramref name="max"/> if <paramref name="max"/> &lt; <paramref name="min"/>).</returns>
	[Original(0x007A8F0C)]
	public static int Clamp(int value, int min, int max)
	{
		int result = value < min ? min : value;
		return result > max ? max : result;
	}
}
