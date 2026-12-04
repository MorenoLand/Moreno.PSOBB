using System.Text;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// Manages PSO's Swatch Internet Time (.beats) clock synchronization, elapsed beat ticks,
/// and beat-HUD helper calculations (<c>0x0077B950</c>..<c>0x0077BC80</c>).
/// </summary>
public static class SwatchBeatClock
{
	/// <summary>Number of beat-clock ticks per second (30 ticks/s).</summary>
	public const int TicksPerSecond = 30;

	/// <summary>Number of 30Hz ticks in one UTC+1 BMT hour (<c>0x1A5E0</c>).</summary>
	public const int BmtOffsetTicks = 0x1A5E0;

	/// <summary>Default clock offset ticks written by <see cref="Reset"/> (<c>0x1A5E00</c>).</summary>
	public const int DefaultOffsetTicks = SystemSave.Timestamp;

	/// <summary>Number of 30Hz ticks in one 24-hour day (<c>0x278D00</c>).</summary>
	public const int TicksPerDay = 0x278D00;

	/// <summary>Number of 30Hz ticks per Swatch <c>.beat</c> (2,592 ticks = 86.4 s).</summary>
	public const int TicksPerBeat = 2592;

	private const int NegativeFiveDayStepTicks = 0xC5C100;
	private const int NegativeSixDayThresholdTicks = 0xED4E00;

	/// <summary>Gets or sets the server-synchronized beat tick offset (<c>0x00A9B1E8</c>).</summary>
	[OriginalGlobal(0x00A9B1E8)]
	public static int BeatOffsetTicks { get; set; } = DefaultOffsetTicks;

	/// <summary>Gets or sets the floating animation timer accumulator (<c>0x00A9B1EC</c>).</summary>
	[OriginalGlobal(0x00A9B1EC)]
	public static float AnimationTimer { get; set; }

	/// <summary>
	/// Resets beat-clock globals to their startup defaults (<c>0x0077BC80</c>).
	/// </summary>
	[Original(0x0077BC80)]
	public static void Reset()
	{
		AnimationTimer = 0.0f;
		BeatOffsetTicks = DefaultOffsetTicks;
	}

	/// <summary>
	/// Returns the current Swatch beat clock expressed in 30Hz ticks (<c>0x0077B950</c>).
	/// </summary>
	/// <returns>The local time of day scaled by 30 plus <see cref="BeatOffsetTicks"/>.</returns>
	[Original(0x0077B950)]
	public static int GetBeatTicks() => ReadLocalTimeTicks() + BeatOffsetTicks;

	/// <summary>
	/// Computes the current Swatch Internet Time beat value in the range <c>0..999</c> (<c>0x0077BAB4</c>).
	/// </summary>
	/// <returns>The current beat index modulo 1000.</returns>
	[Original(0x0077BAB4)]
	public static int GetSwatchBeat() => (GetBeatTicks() / TicksPerBeat) % 1000;

	/// <summary>
	/// Packs a normalized <c>0..1</c> alpha factor into the top byte of a 32-bit ARGB color (<c>0x0077B9AC</c>).
	/// </summary>
	/// <param name="normalizedAlpha">Alpha multiplier scaled against 255.</param>
	/// <returns>The shifted <c>(alpha &lt;&lt; 24)</c> color bits.</returns>
	[Original(0x0077B9AC)]
	public static uint PackAlphaColorBits(float normalizedAlpha) =>
		unchecked((uint)(int)(normalizedAlpha * 255.0f)) << 24;

	/// <summary>
	/// Returns the vertical screen offset for the beat-clock overlay based on active scene (<c>0x0077BAF8</c>).
	/// </summary>
	/// <returns><c>-220.0f</c> in scene <c>0x0B</c> (lobby), otherwise <c>-163.0f</c>.</returns>
	[Original(0x0077BAF8)]
	public static float GetBeatHudOffsetY() => SceneManager.GetCurrentScene() == 0x0Bu ? -220.0f : -163.0f;

	/// <summary>
	/// Synchronizes <see cref="BeatOffsetTicks"/> from a server timestamp banner record (<c>0x0077BB68</c>).
	/// </summary>
	/// <param name="timestampRecord">Server timestamp record containing ASCII <c>HH:MM:SS</c> at offsets 12, 15, and 18.</param>
	[Original(0x0077BB68)]
	public static void SyncFromServerTimestamp(ReadOnlySpan<byte> timestampRecord)
	{
		int localTicks = ReadLocalTimeTicks();
		int ticks = ParseServerTimestampTicks(timestampRecord) - localTicks + BmtOffsetTicks;
		if (ticks < 0)
		{
			if (-ticks >= NegativeSixDayThresholdTicks)
			{
				while (ticks < -NegativeSixDayThresholdTicks)
					ticks += NegativeFiveDayStepTicks;
			}

			while (ticks < 0)
				ticks += TicksPerDay;
		}

		BeatOffsetTicks = ticks;
	}

	/// <summary>
	/// Synchronizes <see cref="BeatOffsetTicks"/> from an ASCII timestamp string (<c>0x0077BB68</c>).
	/// </summary>
	/// <param name="timestampText">Server timestamp text of at least 20 ASCII characters.</param>
	public static void SyncFromServerTimestamp(string timestampText)
	{
		ArgumentNullException.ThrowIfNull(timestampText);
		Span<byte> bytes = timestampText.Length <= 64
			? stackalloc byte[timestampText.Length]
			: new byte[timestampText.Length];
		Encoding.ASCII.GetBytes(timestampText, bytes);
		SyncFromServerTimestamp(bytes);
	}

	/// <summary>
	/// Parses a two-digit <c>HH:MM:SS</c> server banner timestamp at offsets 12, 15, and 18 into 30Hz ticks (<c>0x0077BBFC</c>).
	/// </summary>
	/// <param name="timestampRecord">Timestamp byte buffer of at least 20 bytes.</param>
	/// <returns>Seconds since midnight scaled by 30.</returns>
	[Original(0x0077BBFC)]
	public static int ParseServerTimestampTicks(ReadOnlySpan<byte> timestampRecord)
	{
		if (timestampRecord.Length < 20)
			throw new ArgumentException("Server timestamp record must contain at least 20 bytes.", nameof(timestampRecord));

		int hours = ParseTwoDigitAscii(timestampRecord[12..]);
		int minutes = ParseTwoDigitAscii(timestampRecord[15..]);
		int seconds = ParseTwoDigitAscii(timestampRecord[18..]);
		return ToDailyTicks(hours, minutes, seconds);
	}

	/// <summary>
	/// Parses two signed ASCII bytes into a decimal integer without validation (<c>0x0077BC60</c>).
	/// </summary>
	/// <param name="digits">Two-byte ASCII slice.</param>
	/// <returns>The parsed decimal value <c>(digits[0] - '0') * 10 + (digits[1] - '0')</c>.</returns>
	[Original(0x0077BC60)]
	public static int ParseTwoDigitAscii(ReadOnlySpan<byte> digits)
	{
		if (digits.Length < 2)
			throw new ArgumentException("At least two bytes are required.", nameof(digits));

		return (unchecked((sbyte)digits[0]) - '0') * 10 + (unchecked((sbyte)digits[1]) - '0');
	}

	private static int ReadLocalTimeTicks()
	{
		Span<byte> localTime = stackalloc byte[12];
		CharacterSaveLoad.WriteLocalTime(localTime);
		return ToDailyTicks(localTime[4], localTime[5], localTime[6]);
	}

	private static int ToDailyTicks(int hours, int minutes, int seconds) =>
		TicksPerSecond * ((hours * 60 + minutes) * 60 + seconds);
}
