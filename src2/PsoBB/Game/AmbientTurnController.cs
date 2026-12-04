namespace PsoBB.Game;

/// <summary>
/// Advances the 5-state idle angular oscillation / full-spin machine used by ambient field objects (<c>0x006239EC</c>).
/// </summary>
public sealed class AmbientTurnController
{
	private const int HalfSwingLimit = 9102;
	private const int FullTurnLimit = 65535;
	private const float RandScale = 32768.0f;

	/// <summary>Gets or sets the active angular step delta per tick (<c>0x00A8ECD4</c>).</summary>
	[OriginalGlobal(0x00A8ECD4)]
	public static int FrameStepDelta { get; set; }

	/// <summary>Gets or sets the active turn state (<c>+0x100</c>, <c>0..5</c>).</summary>
	public short State { get; set; }

	/// <summary>Gets or sets the completed half-swing / spin cycle counter (<c>+0x102</c>).</summary>
	public short CycleCount { get; set; }

	/// <summary>Gets or sets the accumulated angular displacement (<c>+0x104</c>).</summary>
	public int AngleAccumulator { get; set; }

	/// <summary>
	/// Resets static globals to defaults.
	/// </summary>
	public static void ResetGlobals() => FrameStepDelta = 0;

	/// <summary>
	/// Executes one frame tick using <see cref="Random.Shared"/> (<c>0x006239EC</c>).
	/// </summary>
	/// <returns>The updated state or angle accumulator.</returns>
	public int Step() => Step(static () => Random.Shared.Next(0, 32768));

	/// <summary>
	/// Executes one frame tick using the caller-supplied CRT-compatible <c>rand()</c> roll (<c>0x006239EC</c>).
	/// </summary>
	/// <param name="nextRand">Returns a 15-bit pseudo-random sample in <c>[0, 32767]</c>.</param>
	/// <returns>The updated state or angle accumulator.</returns>
	[Original(0x006239EC)]
	public int Step(Func<int> nextRand)
	{
		ArgumentNullException.ThrowIfNull(nextRand);

		switch (State)
		{
			case 0:
			{
				double roll = (double)nextRand() / RandScale;
				State = roll switch
				{
					<= 0.125 => 1,
					<= 0.25 => 2,
					<= 0.375 => 3,
					<= 0.5 => 4,
					_ => 5,
				};
				return State;
			}
			case 1:
				return AdvanceTurn(1, HalfSwingLimit, 4, 2);
			case 2:
				return AdvanceTurn(-1, -HalfSwingLimit, 4, 1);
			case 3:
				return AdvanceTurn(1, FullTurnLimit, 1, 4);
			case 4:
				return AdvanceTurn(-1, -FullTurnLimit, 1, 3);
			case 5:
				State = 0;
				AngleAccumulator = 0;
				CycleCount = 0;
				return 0;
			default:
				return State;
		}
	}

	private int AdvanceTurn(int sign, int limit, short maxCycles, short reverseState)
	{
		int next = sign > 0
			? AngleAccumulator + FrameStepDelta
			: AngleAccumulator - FrameStepDelta;
		bool reached = sign > 0 ? next >= limit : next <= limit;
		if (!reached)
		{
			AngleAccumulator = next;
			return next;
		}

		AngleAccumulator = limit;
		CycleCount++;
		short nextState = CycleCount >= maxCycles ? (short)5 : reverseState;
		State = nextState;
		return nextState;
	}
}
