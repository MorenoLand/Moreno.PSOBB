using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// Animates an expanding radial 6-sector particle shockwave ring with rotating RGB vertex colors
/// (<c>0x0053D704</c>, <c>0x0053DF30</c>).
/// </summary>
public sealed class RadialShockwaveEffect
{
	/// <summary>Number of radial ring segments (6 inner + 6 outer vertices).</summary>
	public const int SegmentCount = 6;

	/// <summary>Number of vertex color slots cycled around the ring.</summary>
	public const int RingVertexCount = 12;

	private const int AngleStep = 26214;
	private const float ColorScale = 255.0f;
	private const float RandomDivisor = 32768.0f;
	private const float RadiusStep = 7.0f;
	private const float AlphaDecay = 0.05000000074505806f;
	private const float RingHalfThickness = 3.0f;

	/// <summary>Gets the 6 precomputed XZ unit direction vectors (<c>0x00A73660</c>).</summary>
	[OriginalGlobal(0x00A73660)]
	public static Vector3[] Directions { get; } = new Vector3[SegmentCount];

	/// <summary>Gets the 12 24-bit RGB base vertex tints (<c>0x00A736A8</c>).</summary>
	[OriginalGlobal(0x00A736A8)]
	public static uint[] PaletteColors { get; } = new uint[RingVertexCount];

	/// <summary>Gets or sets the effect flags bitmask (<c>+0x08</c>; bit 0 set when faded out).</summary>
	public ushort Flags { get; set; }

	/// <summary>Gets or sets animation stage (<c>+0x1C</c>: <c>0</c> = expanding, <c>1</c> = fading).</summary>
	public int Stage { get; set; }

	/// <summary>Gets or sets world-space origin (<c>+0x20..+0x2B</c>).</summary>
	public Vector3 Position { get; set; }

	/// <summary>Gets or sets normalized fade alpha (<c>+0x2C</c>).</summary>
	public float Alpha { get; set; }

	/// <summary>Gets or sets the rotating color phase cursor (<c>+0x30</c>, <c>0..11</c>).</summary>
	public int ColorPhase { get; set; }

	/// <summary>Gets or sets ring spin angle in 16-bit units incremented by <c>2048</c> per tick (<c>+0x34</c>).</summary>
	public int SpinAngle { get; set; }

	/// <summary>Gets or sets current expansion radius (<c>+0x38</c>).</summary>
	public float Radius { get; set; }

	/// <summary>Gets or sets target maximum expansion radius (<c>+0x3C</c>).</summary>
	public float MaxRadius { get; set; }

	/// <summary>Gets the 6 outer ring vertex positions (<c>+0x40, +0x60, ..., +0xE0</c>).</summary>
	public Vector3[] OuterPositions { get; } = new Vector3[SegmentCount];

	/// <summary>Gets the 6 inner ring vertex positions (<c>+0x50, +0x70, ..., +0xF0</c>).</summary>
	public Vector3[] InnerPositions { get; } = new Vector3[SegmentCount];

	/// <summary>Gets the 12 packed ARGB colors updated each step (<c>+0x4C, +0x5C, ..., +0xFC</c>).</summary>
	public uint[] VertexColors { get; } = new uint[RingVertexCount];

	/// <summary>
	/// Resets static ring tables to zero.
	/// </summary>
	public static void ResetGlobals()
	{
		Array.Clear(Directions);
		Array.Clear(PaletteColors);
	}

	/// <summary>
	/// Builds the 6 hexagonal direction vectors and 12 random RGB palette colors (<c>0x0053DF30</c>).
	/// </summary>
	/// <param name="randomProvider">Optional RNG returning <c>0..32767</c>; defaults to <see cref="Random.Shared"/>.</param>
	[Original(0x0053DF30)]
	public static void InitializeTables(Func<int>? randomProvider = null)
	{
		Func<int> nextRand = randomProvider ?? (static () => Random.Shared.Next(0x8000));
		int angle = 0;
		for (int i = 0; i < SegmentCount; i++, angle += AngleStep)
		{
			float sin = (float)FixedPointTrigonometry.Sine(angle);
			float cos = (float)FixedPointTrigonometry.Cosine(angle);
			Directions[i] = new Vector3(sin, 0.0f, cos);
		}

		uint b0 = unchecked((uint)(byte)(long)((double)nextRand() / RandomDivisor * ColorScale));
		uint b1 = unchecked((uint)(byte)(long)((double)nextRand() / RandomDivisor * ColorScale));
		uint shiftState = b1 | (b0 << 8);
		for (int i = 0; i < RingVertexCount; i++)
		{
			uint nextByte = unchecked((uint)(byte)(long)((double)nextRand() / RandomDivisor * ColorScale));
			shiftState = nextByte | ((shiftState << 8) & 0xFFFF00u);
			PaletteColors[i] = shiftState;
		}
	}

	/// <summary>
	/// Constructs a shockwave ring effect at <paramref name="position"/> expanding out to <paramref name="maxRadius"/> (<c>0x0053D420</c>).
	/// </summary>
	/// <param name="position">World-space effect origin.</param>
	/// <param name="maxRadius">Maximum expansion radius.</param>
	/// <returns>The initialized <see cref="RadialShockwaveEffect"/>.</returns>
	[Original(0x0053D420)]
	public static RadialShockwaveEffect Create(Vector3 position, float maxRadius)
	{
		RadialShockwaveEffect effect = new()
		{
			Position = position,
			Radius = 10.0f,
			Alpha = 1.0f,
			Stage = 0,
			MaxRadius = maxRadius,
			SpinAngle = 0,
			ColorPhase = 0,
		};
		effect.UpdateRingGeometry(13.0f, 7.0f);
		effect.UpdateVertexColors(1.0, 0);
		return effect;
	}

	/// <summary>
	/// Advances radial expansion, opacity decay, spin angle, and rotating vertex colors (<c>0x0053D704</c>).
	/// </summary>
	/// <returns>The final tail-loop index written (<c>ColorPhase</c>), or <c>0</c> if faded out.</returns>
	[Original(0x0053D704)]
	public int Step()
	{
		double alpha;
		if (Stage == 0)
		{
			double nextRadius = RadiusStep + Radius;
			if (MaxRadius > nextRadius)
			{
				Radius = (float)nextRadius;
			}
			else
			{
				nextRadius = MaxRadius;
				Stage = 1;
				Radius = MaxRadius;
			}

			UpdateRingGeometry(nextRadius + RingHalfThickness, nextRadius - RingHalfThickness);
			alpha = Alpha;
		}
		else if (Stage == 1)
		{
			alpha = Alpha - AlphaDecay;
			if (alpha < 0.0f)
			{
				Alpha = 0.0f;
				Flags |= 1;
				return 0;
			}

			Alpha = (float)alpha;
		}
		else
		{
			alpha = Alpha;
		}

		SpinAngle += 2048;
		int nextPhase = ColorPhase + 1;
		if (nextPhase >= RingVertexCount)
			nextPhase = 0;
		ColorPhase = nextPhase;

		UpdateVertexColors(alpha, nextPhase);
		return nextPhase;
	}

	private void UpdateRingGeometry(double outerRadius, double innerRadius)
	{
		for (int i = 0; i < SegmentCount; i++)
		{
			Vector3 dir = Directions[i];
			OuterPositions[i] = new Vector3((float)(dir.X * outerRadius), 0.0f, (float)(dir.Z * outerRadius));
			InnerPositions[i] = new Vector3((float)(dir.X * innerRadius), 0.0f, (float)(dir.Z * innerRadius));
		}
	}

	private void UpdateVertexColors(double alpha, int phase)
	{
		uint alphaBits = unchecked((uint)(long)(alpha * ColorScale)) << 24;
		uint activeTint = alphaBits | PaletteColors[phase];
		uint wrapTint = alphaBits | PaletteColors[0];

		int headCount = RingVertexCount - phase;
		for (int i = 0; i < headCount; i++)
			VertexColors[i] = activeTint;
		for (int i = 0; i < phase; i++)
			VertexColors[headCount + i] = wrapTint;
	}
}
