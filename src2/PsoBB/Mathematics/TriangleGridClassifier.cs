namespace PsoBB.Mathematics;

/// <summary>
/// Classifies a point of the unit square into one of the eight triangles of a three-column grid
/// (<c>0x006045E8</c>); its caller <c>0x00604550</c> uses the cell index to pick the triangle's
/// corners for barycentric weights. The x87 arithmetic runs in double precision.
/// </summary>
public static class TriangleGridClassifier
{
	/// <summary>One-third constant at <c>0x0092E300</c> (bits <c>0x3EAAAAAB</c>).</summary>
	public const float OneThird = 0.33333334f;

	/// <summary>Two-thirds constant at <c>0x0092E304</c> (bits <c>0x3F2AAAAB</c>).</summary>
	public const float TwoThirds = 0.6666667f;

	/// <summary>Scale constant at <c>0x0092E308</c>.</summary>
	public const float Three = 3.0f;

	/// <summary>One constant at <c>0x0092E30C</c>.</summary>
	public const float One = 1.0f;

	/// <summary>Negative two-thirds constant at <c>0x0092E310</c> (bits <c>0xBF2AAAAB</c>).</summary>
	public const float NegativeTwoThirds = -0.6666667f;

	/// <summary>
	/// Returns the triangle cell (0 to 7) of the point read from a two-float record passed in
	/// <c>eax</c> (<c>0x006045E8</c>). Above two-thirds in <paramref name="x"/> the cell is 7 when
	/// <c>(x - 2/3) * 3 &gt; y</c> and 6 otherwise. Between one-third and two-thirds it is 3 when
	/// <c>(y - 1) * -2/3 &gt;= x</c>, else 4 when <c>x &gt;= 2/3 * y</c>, else 5. At or below
	/// one-third (or NaN) it is 0 unless <c>2/3 * y &gt; x</c>, then 1 when
	/// <c>(y - 1) * -2/3 &gt;= x</c> and 2 otherwise. Unordered comparisons fall the same way as in
	/// the original's flag tests.
	/// </summary>
	/// <param name="x">The first float of the record.</param>
	/// <param name="y">The second float of the record.</param>
	/// <returns>The cell index.</returns>
	[Original(0x006045E8)]
	public static int Classify(float x, float y)
	{
		double a = x;
		double b = y;
		if (a > TwoThirds)
			return (a - TwoThirds) * Three > b ? 7 : 6;
		if (a > OneThird)
		{
			if ((b - One) * NegativeTwoThirds >= a)
				return 3;
			return a >= TwoThirds * b ? 4 : 5;
		}

		if (!(TwoThirds * b > a))
			return 0;
		return (b - One) * NegativeTwoThirds >= a ? 1 : 2;
	}
}
