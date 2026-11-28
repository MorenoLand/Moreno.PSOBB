using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using PsoBB.Mathematics;
using PsoBB.Net;
using PsoBB.Player;
using PsoBB.Save;
using PsoBB.Scenes;
using PsoBB.Text;

namespace PsoBB.Game;

/// <summary>
/// Represents one recorded challenge-mode teammate entry stored by <c>0x004DA7F8</c>.
/// </summary>
public sealed class ChallengeTeammateEntry
{
	/// <summary>Gets the XOR-obfuscated 12-unit team name (<c>+0</c>).</summary>
	public ushort[] ObfuscatedTeamName { get; } = new ushort[12];

	/// <summary>Gets the XOR-obfuscated 12-unit player name (<c>+24</c>).</summary>
	public ushort[] ObfuscatedPlayerName { get; } = new ushort[12];

	/// <summary>Gets or sets the recorded rank/clear time score (<c>+48</c>).</summary>
	public int Score { get; set; }
}

/// <summary>
/// Manages Challenge Mode stage configuration, time obfuscation/decoding, name obfuscation,
/// rank color conversions, elapsed-time splitting, and party teammate tables.
/// </summary>
public static class ChallengeModeManager
{
	private const ushort DefaultFallbackTimeKey = 0x3938;
	private const int MinimumClearSeconds = 60;
	private const int MaximumClearSeconds = 35999;

	/// <summary>Episode flag slot offsets in record structures (<c>0x00909898</c>).</summary>
	[OriginalGlobal(0x00909898)]
	public static IReadOnlyList<int> EpisodeFlagSlotOffsets { get; } = [0, 1, 2];

	/// <summary>Episode base stage indices into record time tables (<c>0x009098A4</c>).</summary>
	[OriginalGlobal(0x009098A4)]
	public static IReadOnlyList<int> EpisodeStageBaseIndices { get; } = [0, 9, 14];

	/// <summary>Stage counts indexed by resolved episode (<c>0x009098B0</c>).</summary>
	[OriginalGlobal(0x009098B0)]
	public static IReadOnlyList<int> EpisodeStageCounts { get; } = [9, 5, 9];

	/// <summary>Minimum-time stage multipliers (<c>0x009098BC</c>).</summary>
	[OriginalGlobal(0x009098BC)]
	public static IReadOnlyList<int> EpisodeMinTimeMultipliers { get; } = [9, 5, 9];

	/// <summary>Maximum-time stage multipliers (<c>0x009098C8</c>).</summary>
	[OriginalGlobal(0x009098C8)]
	public static IReadOnlyList<int> EpisodeMaxTimeMultipliers { get; } = [9, 5, 9];

	/// <summary>Gets or sets the global Episode 2 selector flag read by <c>0x004D91F8</c> (<c>0x00AAFDB8</c>).</summary>
	[OriginalGlobal(0x00AAFDB8)]
	public static int EpisodeModeFlag { get; set; }

	/// <summary>Gets or sets whether Challenge Mode state is active (<c>0x00A49510</c>).</summary>
	[OriginalGlobal(0x00A49510)]
	public static int IsEnabled { get; set; }

	/// <summary>Gets or sets the currently selected stage index (<c>0x00A48BE0</c>).</summary>
	[OriginalGlobal(0x00A48BE0)]
	public static int ActiveStageIndex { get; set; }

	/// <summary>Gets or sets the active party host client ID checked alongside <see cref="Scene2TransitionOverlay.DisplayId"/> (<c>0x00A9C4DC</c>).</summary>
	[OriginalGlobal(0x00A9C4DC)]
	public static uint LeaderClientId { get; set; }

	/// <summary>Gets or sets whether an online network session is attached (<c>0x00AAB284</c>).</summary>
	[OriginalGlobal(0x00AAB284)]
	public static bool HasNetworkSession { get; set; }

	/// <summary>Gets or sets the optional packet sender handler used by <c>0x004DA704</c>.</summary>
	public static GamePacketHandlers? PacketHandlers { get; set; }

	/// <summary>Gets or sets whether the stage timer has started (<c>0x00A48C08</c>).</summary>
	[OriginalGlobal(0x00A48C08)]
	public static int TimerStarted { get; set; }

	/// <summary>Gets or sets total elapsed challenge seconds (<c>0x00A48C14</c>).</summary>
	[OriginalGlobal(0x00A48C14)]
	public static int TotalElapsedSeconds { get; set; }

	/// <summary>Gets the per-stage elapsed seconds table (<c>0x00A48C18</c>).</summary>
	[OriginalGlobal(0x00A48C18)]
	public static int[] StageElapsedSeconds { get; } = new int[16];

	/// <summary>Gets or sets whether a custom rank title color is active (<c>0x00A48C00</c>).</summary>
	[OriginalGlobal(0x00A48C00)]
	public static int HasRankTitleColor { get; set; }

	/// <summary>Gets or sets the packed/stored rank title color returned by <c>0x004DA6F0</c> (<c>0x00A48C04</c>).</summary>
	[OriginalGlobal(0x00A48C04)]
	public static int RankTitleColorValue { get; set; }

	/// <summary>Gets or sets the active team name buffer (<c>0x00A48BA0</c>).</summary>
	[OriginalGlobal(0x00A48BA0)]
	public static string TeamName { get; set; } = string.Empty;

	/// <summary>Gets the decoded title output buffer filled by <c>0x004DA618</c> (<c>0x00A49524</c>).</summary>
	[OriginalGlobal(0x00A49524)]
	public static ushort[] DecodedTitleBuffer { get; } = new ushort[12];

	/// <summary>Gets or sets the count of recorded teammate entries (<c>0x00A48BFC</c>).</summary>
	[OriginalGlobal(0x00A48BFC)]
	public static int TeammateRecordCount { get; set; }

	/// <summary>Gets the fixed-capacity 16-slot teammate record table (<c>0x00A48C48</c>).</summary>
	[OriginalGlobal(0x00A48C48)]
	public static ChallengeTeammateEntry[] TeammateRecords { get; } = CreateEmptyTeammateTable();

	/// <summary>Gets the 12-unit encoded active team title buffer (<c>0x00A48C30</c>).</summary>
	[OriginalGlobal(0x00A48C30)]
	public static ushort[] EncodedTeamTitleBuffer { get; } = new ushort[12];

	/// <summary>Gets or sets the active team title ARGB color (<c>0x00A48BF8</c>).</summary>
	[OriginalGlobal(0x00A48BF8)]
	public static uint TeamTitleColor { get; set; }

	/// <summary>Gets the 12-unit decoded local-player Challenge title buffer (<c>0x00A49540</c>).</summary>
	[OriginalGlobal(0x00A49540)]
	public static ushort[] DecodedLocalTitleBuffer { get; } = new ushort[12];

	/// <summary>Gets the three rank threshold clear-time values in seconds (<c>0x00A48F88</c>).</summary>
	[OriginalGlobal(0x00A48F88)]
	public static int[] RankThresholdTimes { get; } = new int[3];

	/// <summary>Gets the three rank threshold reward masks (<c>0x00A48F8C</c>).</summary>
	[OriginalGlobal(0x00A48F8C)]
	public static uint[] RankRewardMasks { get; } = new uint[3];

	/// <summary>Gets or sets the base estimated start seconds (<c>0x00A48BEC</c>).</summary>
	[OriginalGlobal(0x00A48BEC)]
	public static int EstimatedStartSeconds { get; set; }

	/// <summary>
	/// Resets all Challenge Mode globals to clean defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		EpisodeModeFlag = 0;
		IsEnabled = 0;
		ActiveStageIndex = 0;
		LeaderClientId = 0;
		HasNetworkSession = false;
		PacketHandlers = null;
		TimerStarted = 0;
		TotalElapsedSeconds = 0;
		Array.Clear(StageElapsedSeconds);
		HasRankTitleColor = 0;
		RankTitleColorValue = 0;
		TeamName = string.Empty;
		Array.Clear(DecodedTitleBuffer);
		Array.Clear(EncodedTeamTitleBuffer);
		TeamTitleColor = 0;
		Array.Clear(DecodedLocalTitleBuffer);
		Array.Clear(RankThresholdTimes);
		Array.Clear(RankRewardMasks);
		EstimatedStartSeconds = 0;
		TeammateRecordCount = 0;
		for (int i = 0; i < TeammateRecords.Length; i++)
			TeammateRecords[i] = new ChallengeTeammateEntry();
	}

	/// <summary>
	/// Resolves an explicit episode index or returns the active episode (<c>1</c> when <see cref="EpisodeModeFlag"/> is <c>1</c>, otherwise <c>0</c>) when passed <c>-1</c>.
	/// </summary>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> to query <see cref="EpisodeModeFlag"/>.</param>
	/// <returns>The resolved episode index.</returns>
	[Original(0x004D91F8)]
	public static int ResolveEpisodeIndex(int episodeOrAuto) =>
		episodeOrAuto == -1 ? (EpisodeModeFlag == 1 ? 1 : 0) : episodeOrAuto;

	/// <summary>
	/// Counts the number of 1 bits in an unsigned 32-bit integer.
	/// </summary>
	/// <param name="value">The value to inspect.</param>
	/// <returns>The number of set bits.</returns>
	[Original(0x004DA2E8)]
	public static int CountSetBits(uint value)
	{
		int count = 0;
		for (; value != 0; value >>= 1)
		{
			if ((value & 1u) != 0)
				count++;
		}
		return count;
	}

	/// <summary>
	/// Returns whether a single-stage clear duration in seconds falls outside the valid range <c>[60, 35999]</c>.
	/// </summary>
	/// <param name="seconds">The duration in seconds.</param>
	/// <returns><see langword="true"/> when out of range.</returns>
	[Original(0x004D953C)]
	public static bool IsTimeOutOfBounds(int seconds) =>
		seconds < MinimumClearSeconds || seconds > MaximumClearSeconds;

	/// <summary>
	/// Encodes a non-zero valid clear duration with a random 16-bit XOR key whose popcount lies in <c>[4, 12]</c>.
	/// </summary>
	/// <param name="seconds">The duration in seconds.</param>
	/// <param name="randomProvider">Optional RNG returning <c>0..32767</c> for deterministic testing.</param>
	/// <returns>The packed key-and-time word, or <c>0</c> if <paramref name="seconds"/> is invalid.</returns>
	[Original(0x004D9558)]
	public static uint TryEncodeChallengeTime(int seconds, Func<int>? randomProvider = null) =>
		seconds == 0 || IsTimeOutOfBounds(seconds) ? 0u : EncodeTimeWithKey(unchecked((ushort)seconds), randomProvider);

	/// <summary>
	/// Generates a 16-bit XOR key with 4 to 12 set bits (or falls back to <c>0x3938</c> after 8 tries) and packs <c>(key &lt;&lt; 16) | (seconds ^ key)</c>.
	/// </summary>
	/// <param name="seconds">The 16-bit duration value.</param>
	/// <param name="randomProvider">Optional RNG returning <c>0..32767</c>; defaults to <see cref="Random.Shared"/>.</param>
	/// <returns>The packed 32-bit key and obfuscated time.</returns>
	[Original(0x004D9580)]
	public static uint EncodeTimeWithKey(ushort seconds, Func<int>? randomProvider = null)
	{
		ushort key = DefaultFallbackTimeKey;
		for (int attempt = 0; attempt < 8; attempt++)
		{
			int rawRand = randomProvider is not null ? randomProvider() : Random.Shared.Next(0x8000);
			ushort candidate = unchecked((ushort)FloatingPointMath.TruncateToInt32((double)rawRand / 32768.0f * 65535.0f));
			int bits = CountSetBits(candidate);
			if (bits >= 4 && bits <= 12)
			{
				key = candidate;
				break;
			}
		}
		return ((uint)key << 16) | (uint)(seconds ^ key);
	}

	/// <summary>
	/// Decodes a packed Challenge Mode time word, returning <c>-1</c> if the upper 16-bit key fails popcount validation.
	/// </summary>
	/// <param name="encoded">The packed 32-bit time word.</param>
	/// <returns>The decoded 16-bit duration, or <c>-1</c> when the key is invalid.</returns>
	[Original(0x004D9634)]
	public static int DecodeChallengeTimeRaw(uint encoded)
	{
		ushort low = unchecked((ushort)encoded);
		ushort key = unchecked((ushort)(encoded >> 16));
		int bits = CountSetBits(key);
		return bits < 4 || bits > 12 ? -1 : low ^ key;
	}

	/// <summary>
	/// Decodes a packed Challenge Mode time word, clamping invalid key failures to <c>0</c>.
	/// </summary>
	/// <param name="encoded">The packed 32-bit time word.</param>
	/// <returns>The decoded duration, or <c>0</c> if invalid.</returns>
	[Original(0x004D9664)]
	public static int DecodeChallengeTimeOrZero(uint encoded)
	{
		int decoded = DecodeChallengeTimeRaw(encoded);
		return decoded < 0 ? 0 : decoded;
	}

	/// <summary>
	/// Decodes a packed Challenge Mode time word and validates that it lies inside <c>[60, 35999]</c>.
	/// </summary>
	/// <param name="encoded">The packed 32-bit time word.</param>
	/// <returns>The decoded duration in seconds, or <c>0</c> when missing or out of bounds.</returns>
	[Original(0x004D9604)]
	public static int DecodeValidatedChallengeTime(uint encoded)
	{
		if (encoded == 0)
			return 0;
		int decoded = DecodeChallengeTimeRaw(encoded);
		return IsTimeOutOfBounds(decoded) ? 0 : decoded;
	}

	/// <summary>
	/// Sets the team name global truncated to at most 31 characters.
	/// </summary>
	/// <param name="name">The team name.</param>
	[Original(0x004D9ED0)]
	public static void SetTeamNameRaw(string name)
	{
		ArgumentNullException.ThrowIfNull(name);
		TeamName = name.Length > 31 ? name[..31] : name;
	}

	/// <summary>
	/// Encodes a null-terminated UTF-16 string using adjacent-character deltas XORed with <c>0x7F</c>.
	/// </summary>
	/// <param name="destination">Output UTF-16 buffer.</param>
	/// <param name="source">Null-terminated source characters.</param>
	/// <param name="bufferCapacity">Maximum total code units including the trailing null terminator (clamped to <c>[1, 32]</c>).</param>
	[Original(0x004D9EEC)]
	public static void EncodeObfuscatedName(Span<ushort> destination, ReadOnlySpan<ushort> source, int bufferCapacity)
	{
		int maxChars = Math.Clamp(bufferCapacity, 1, 32) - 1;
		int index = 0;
		for (; index < maxChars; index++)
		{
			ushort ch = source[index];
			if (ch == 0)
				break;
			ushort delta = index == 0 ? ch : unchecked((ushort)(ch - source[index - 1]));
			destination[index] = (ushort)(delta ^ 0x7Fu);
		}
		destination[index] = 0;
	}

	/// <summary>
	/// Decodes a delta-XOR-<c>0x7F</c> UTF-16 string produced by <see cref="EncodeObfuscatedName"/>.
	/// </summary>
	/// <param name="destination">Output UTF-16 buffer.</param>
	/// <param name="source">Null-terminated obfuscated source code units.</param>
	/// <param name="bufferCapacity">Maximum total code units including the trailing null terminator (clamped to <c>[1, 32]</c>).</param>
	[Original(0x004D9F78)]
	public static void DecodeObfuscatedName(Span<ushort> destination, ReadOnlySpan<ushort> source, int bufferCapacity)
	{
		int maxChars = Math.Clamp(bufferCapacity, 1, 32) - 1;
		int index = 0;
		for (; index < maxChars; index++)
		{
			ushort encoded = source[index];
			if (encoded == 0)
				break;
			if (index == 0)
				destination[0] = (ushort)(encoded ^ 0x7Fu);
			else
				destination[index] = unchecked((ushort)((sbyte)destination[index - 1] + (sbyte)(encoded ^ 0x7Fu)));
		}
		destination[index] = 0;
	}

	/// <summary>
	/// Splits a duration in seconds into hours (clamped at 99), minutes, and seconds.
	/// </summary>
	/// <param name="totalSeconds">Total elapsed seconds.</param>
	/// <param name="hours">Resulting hours (<c>&lt;= 99</c>).</param>
	/// <param name="minutes">Resulting minutes (<c>0..59</c>).</param>
	/// <param name="seconds">Resulting seconds (<c>0..59</c>).</param>
	[Original(0x004DA01C)]
	public static void SplitPlayTime(int totalSeconds, out int hours, out int minutes, out int seconds)
	{
		int h = totalSeconds / 3600;
		if (h >= 99)
			h = 99;
		hours = h;
		minutes = totalSeconds / 60 % 60;
		seconds = totalSeconds % 60;
	}

	/// <summary>
	/// Counts the number of occupied party player slots (<c>0..3</c>).
	/// </summary>
	/// <returns>The occupied party slot count.</returns>
	[Original(0x004DA0A0)]
	public static int CountActivePartyPlayers()
	{
		int count = 0;
		for (int slot = 0; slot < 4; slot++)
		{
			if (PlayerCharacter.GetSlot(slot) is not null)
				count++;
		}
		return count;
	}

	/// <summary>
	/// Marks the challenge timer as started when Challenge Mode is enabled and not yet started.
	/// </summary>
	/// <returns>Previous <see cref="TimerStarted"/> value if enabled; otherwise <c>0</c>.</returns>
	[Original(0x004DA0C8)]
	public static int BeginChallengeTimer()
	{
		if (IsEnabled == 0)
			return 0;
		int previous = TimerStarted;
		if (previous == 0)
			TimerStarted = 1;
		return previous;
	}

	/// <summary>
	/// Returns <see cref="TotalElapsedSeconds"/> when Challenge Mode is enabled; otherwise <c>0</c>.
	/// </summary>
	/// <returns>Total elapsed seconds.</returns>
	[Original(0x004DA0E8)]
	public static int GetTotalElapsedSeconds() => IsEnabled != 0 ? TotalElapsedSeconds : 0;

	/// <summary>
	/// Returns the elapsed seconds for a specific stage when Challenge Mode is enabled.
	/// </summary>
	/// <param name="stageIndex">Zero-based stage index.</param>
	/// <returns>Stage elapsed seconds, or <c>0</c> when disabled.</returns>
	[Original(0x004DA0FC)]
	public static int GetStageElapsedSeconds(int stageIndex) =>
		IsEnabled != 0 ? StageElapsedSeconds[stageIndex] : 0;

	/// <summary>
	/// Computes the byte offset of the episode's Challenge title/completion flags within a character challenge record.
	/// </summary>
	/// <param name="recordBase">The base record pointer/offset.</param>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>The computed byte offset.</returns>
	[Original(0x004DA114)]
	public static int GetRecordFlagsByteOffset(int recordBase, int episodeOrAuto) =>
		recordBase + 244 + 8 * EpisodeFlagSlotOffsets[ResolveEpisodeIndex(episodeOrAuto)];

	/// <summary>
	/// Computes the byte offset of the episode's Challenge clear-time entries within a character challenge record.
	/// </summary>
	/// <param name="recordBase">The base record pointer/offset.</param>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>The computed byte offset.</returns>
	[Original(0x004DA138)]
	public static int GetRecordTimesByteOffset(int recordBase, int episodeOrAuto) =>
		recordBase + 4 + 4 * EpisodeStageBaseIndices[ResolveEpisodeIndex(episodeOrAuto)];

	/// <summary>
	/// Returns the number of Challenge Mode stages for the specified or active episode.
	/// </summary>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>Stage count (<c>9</c> for Ep1, <c>5</c> for Ep2).</returns>
	[Original(0x004DA158)]
	public static int GetStageCount(int episodeOrAuto) =>
		EpisodeStageCounts[ResolveEpisodeIndex(episodeOrAuto)];

	/// <summary>
	/// Returns the minimum allowed total clear time in seconds (<c>300 * multiplier</c>) for the episode.
	/// </summary>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>Minimum total time in seconds.</returns>
	[Original(0x004DA16C)]
	public static int GetMinimumClearTimeSeconds(int episodeOrAuto) =>
		300 * EpisodeMinTimeMultipliers[ResolveEpisodeIndex(episodeOrAuto)];

	/// <summary>
	/// Returns the maximum allowed total clear time in seconds (<c>35999 * multiplier</c>) for the episode.
	/// </summary>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>Maximum total time in seconds.</returns>
	[Original(0x004DA194)]
	public static int GetMaximumClearTimeSeconds(int episodeOrAuto) =>
		MaximumClearSeconds * EpisodeMaxTimeMultipliers[ResolveEpisodeIndex(episodeOrAuto)];

	/// <summary>
	/// Returns <see cref="ActiveStageIndex"/> when Challenge Mode is enabled, or <c>-1</c>.
	/// </summary>
	/// <returns>The active stage index or <c>-1</c>.</returns>
	[Original(0x004DA1AC)]
	public static int GetActiveStageIndex() => IsEnabled != 0 ? ActiveStageIndex : -1;

	/// <summary>
	/// Decodes a 12-unit obfuscated Challenge title string into <see cref="DecodedTitleBuffer"/> when an obfuscated title slice is provided.
	/// </summary>
	/// <param name="obfuscatedTitle">The 12-unit obfuscated title source, or empty when absent.</param>
	/// <returns>A read-only span referencing the decoded title or an empty buffer.</returns>
	[Original(0x004DA618)]
	public static ReadOnlySpan<ushort> DecodeChallengeTitle(ReadOnlySpan<ushort> obfuscatedTitle)
	{
		if (obfuscatedTitle.IsEmpty)
			return ReadOnlySpan<ushort>.Empty;
		DecodeObfuscatedName(DecodedTitleBuffer, obfuscatedTitle, 12);
		return DecodedTitleBuffer;
	}

	/// <summary>
	/// Unpacks an XRGB1555 color value to opaque ARGB8888, returning <c>0xFFFFFFFF</c> when absent.
	/// </summary>
	/// <param name="rgb555">The 16-bit XRGB1555 value, or <see langword="null"/>.</param>
	/// <returns>The unpacked 32-bit ARGB8888 color.</returns>
	[Original(0x004DA668)]
	public static uint UnpackRgb555ToArgb8888(ushort? rgb555)
	{
		if (rgb555 is not ushort color)
			return 0xFFFFFFFFu;
		uint blue = (uint)((color & 0x1F) * 8);
		uint green = (uint)((color & 0x3E0) << 6);
		uint red = (uint)((color & 0x7C00) << 9);
		return blue | green | red | 0xFF000000u;
	}

	/// <summary>
	/// Packs an 8-bit-per-channel ARGB8888 color into XRGB1555 bits.
	/// </summary>
	/// <param name="argb">The 32-bit ARGB8888 color.</param>
	/// <returns>The 15-bit packed RGB555 value.</returns>
	[Original(0x004DA6C8)]
	public static uint PackArgb8888ToRgb555(uint argb) =>
		((argb & 0xF8u) >> 3) | ((argb & 0xF800u) >> 6) | ((argb & 0xF80000u) >> 9);

	/// <summary>
	/// Returns <see cref="RankTitleColorValue"/> when <see cref="HasRankTitleColor"/> is non-zero; otherwise <c>0</c>.
	/// </summary>
	/// <returns>The rank title color flag or <c>0</c>.</returns>
	[Original(0x004DA6F0)]
	public static int GetRankTitleColorFlag() => HasRankTitleColor != 0 ? RankTitleColorValue : 0;

	/// <summary>
	/// Validates and selects the active stage index and broadcasts command <c>0xDF</c> subcommand <c>0x01</c> when acting as session host.
	/// </summary>
	/// <param name="stageIndex">The requested stage index.</param>
	[Original(0x004DA704)]
	public static void SelectActiveStage(int stageIndex)
	{
		int stageCount = GetStageCount(-1);
		if (stageIndex < 0 || stageIndex >= stageCount)
			stageIndex = 0;
		ActiveStageIndex = stageIndex;
		if (IsHostSessionReady())
		{
			byte[] packet = new byte[12];
			BinaryPrimitives.WriteUInt16LittleEndian(packet, 12);
			packet[2] = 0xDF;
			packet[3] = 0x01;
			BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(8, 4), stageIndex);
			GamePacketSenders.SendLengthPrefixed(PacketHandlers!, packet);
		}
	}

	/// <summary>
	/// Returns the decoded clear duration in seconds for a single recorded Challenge stage.
	/// </summary>
	/// <param name="stageIndex">Zero-based stage index.</param>
	/// <param name="slotId">Save slot identifier forwarded to <see cref="CharacterSaveLoad.GetSystemRecord"/>.</param>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>The decoded duration in seconds, or <c>0</c> if missing or invalid.</returns>
	[Original(0x004DA42C)]
	public static int GetRecordedStageSeconds(int stageIndex, ushort slotId, int episodeOrAuto)
	{
		_ = slotId;
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		int stageCount = GetStageCount(episodeOrAuto);
		if (stageIndex < 0 || stageIndex >= stageCount || systemRecord is null)
			return 0;
		int offset = GetRecordTimesByteOffset(10204, episodeOrAuto) + 4 * stageIndex;
		uint encoded = BinaryPrimitives.ReadUInt32LittleEndian(systemRecord.AsSpan(offset, 4));
		return DecodeValidatedChallengeTime(encoded);
	}

	/// <summary>
	/// Sums all recorded stage clear durations for an episode, returning <c>0</c> if any stage is incomplete or invalid.
	/// </summary>
	/// <param name="slotId">Save slot identifier.</param>
	/// <param name="episodeOrAuto">Explicit episode index or <c>-1</c> for auto.</param>
	/// <returns>Total recorded seconds across all stages, or <c>0</c> if incomplete.</returns>
	[Original(0x004DA47C)]
	public static int GetTotalRecordedTimeSeconds(ushort slotId, int episodeOrAuto)
	{
		_ = slotId;
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		if (systemRecord is null)
			return 0;
		int timesBase = GetRecordTimesByteOffset(10204, episodeOrAuto);
		int stageCount = GetStageCount(episodeOrAuto);
		int total = 0;
		for (int i = 0; i < stageCount; i++)
		{
			uint encoded = BinaryPrimitives.ReadUInt32LittleEndian(systemRecord.AsSpan(timesBase + 4 * i, 4));
			int decoded = DecodeValidatedChallengeTime(encoded);
			if (decoded == 0)
				return 0;
			total += decoded;
		}
		return total;
	}

	/// <summary>
	/// Computes the estimated total episode clear time from completed prior stages plus <see cref="EstimatedStartSeconds"/>.
	/// </summary>
	/// <returns>The estimated total seconds, or <see cref="GetMaximumClearTimeSeconds"/> when unavailable.</returns>
	[Original(0x004DA4E8)]
	public static int GetEstimatedCompletionSeconds()
	{
		int fallback = GetMaximumClearTimeSeconds(-1);
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		if (IsEnabled == 0 || systemRecord is null)
			return fallback;
		int priorStages = GetStageCount(-1) - 1;
		int timesBase = GetRecordTimesByteOffset(10204, -1);
		int sum = 0;
		for (int i = 0; i < priorStages; i++)
		{
			uint encoded = BinaryPrimitives.ReadUInt32LittleEndian(systemRecord.AsSpan(timesBase + 4 * i, 4));
			int decoded = DecodeValidatedChallengeTime(encoded);
			if (decoded == 0)
				return fallback;
			sum += decoded;
		}
		return EstimatedStartSeconds + sum;
	}

	/// <summary>
	/// Decodes the character's recorded best episode rank duration, clamping key failures to zero.
	/// </summary>
	/// <param name="slotId">Save slot identifier.</param>
	/// <returns>Best clear time in seconds, or <c>0</c>.</returns>
	[Original(0x004DA5BC)]
	public static int GetBestEpisodeRankTime(ushort slotId)
	{
		_ = slotId;
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		if (systemRecord is null)
			return 0;
		int ep = ResolveEpisodeIndex(-1);
		uint encoded = BinaryPrimitives.ReadUInt32LittleEndian(systemRecord.AsSpan(10452 + 8 * ep, 4));
		return DecodeChallengeTimeOrZero(encoded);
	}

	/// <summary>
	/// Reads and unpacks the player's XRGB1555 challenge rank color to ARGB8888.
	/// </summary>
	/// <param name="slotId">Save slot identifier.</param>
	/// <returns>The unpacked 32-bit ARGB color, or <c>0xFFFFFFFF</c> when unavailable.</returns>
	[Original(0x004DA640)]
	public static uint GetPlayerChallengeColorArgb(ushort slotId)
	{
		_ = slotId;
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		if (systemRecord is null)
			return 0xFFFFFFFFu;
		ushort rgb555 = BinaryPrimitives.ReadUInt16LittleEndian(systemRecord.AsSpan(0x27DC, 2));
		return UnpackRgb555ToArgb8888(rgb555);
	}

	/// <summary>
	/// Reads the local player's signed 16-bit Challenge rank points from the system record, or <c>999</c> when missing.
	/// </summary>
	/// <returns>The rank points value.</returns>
	[Original(0x004DA6A0)]
	public static int GetChallengeRankPoints() =>
		CharacterSaveLoad.GetSystemRecord() is { } systemRecord
			? BinaryPrimitives.ReadInt16LittleEndian(systemRecord.AsSpan(0x2840, 2))
			: 999;

	/// <summary>
	/// Encodes a team title string into <see cref="EncodedTeamTitleBuffer"/>, stores <see cref="TeamTitleColor"/>, and broadcasts <c>0xDF</c> subcommand <c>0x05</c> when hosting.
	/// </summary>
	/// <param name="teamTitle">Null-terminated UTF-16 source characters (up to 11 chars).</param>
	/// <param name="colorBits">RGB24 or ARGB color value (alpha forced to <c>0xFF</c>).</param>
	/// <returns>The stored opaque color word (<see cref="TeamTitleColor"/>).</returns>
	[Original(0x004DA768)]
	public static uint SetAndBroadcastTeamTitle(ReadOnlySpan<ushort> teamTitle, uint colorBits)
	{
		EncodeObfuscatedName(EncodedTeamTitleBuffer, teamTitle, 12);
		TeamTitleColor = colorBits | 0xFF000000u;
		if (IsHostSessionReady())
		{
			byte[] packet = new byte[36];
			BinaryPrimitives.WriteUInt16LittleEndian(packet, 36);
			packet[2] = 0xDF;
			packet[3] = 0x05;
			BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), TeamTitleColor);
			for (int i = 0; i < 12; i++)
				BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(12 + i * 2, 2), EncodedTeamTitleBuffer[i]);
			GamePacketSenders.SendLengthPrefixed(PacketHandlers!, packet);
		}
		return TeamTitleColor;
	}

	/// <summary>
	/// Decodes the local player's custom Challenge title from <c>+0x28E8</c> in the system record into <see cref="DecodedLocalTitleBuffer"/>.
	/// </summary>
	/// <returns>A read-only span over <see cref="DecodedLocalTitleBuffer"/>.</returns>
	[Original(0x004DA868)]
	public static ReadOnlySpan<ushort> DecodeLocalPlayerChallengeTitle()
	{
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		ReadOnlySpan<ushort> encoded = systemRecord is not null
			? MemoryMarshal.Cast<byte, ushort>(systemRecord.AsSpan(0x28E8, 24))
			: ReadOnlySpan<ushort>.Empty;
		if (encoded.IsEmpty)
			return ReadOnlySpan<ushort>.Empty;
		DecodeObfuscatedName(DecodedLocalTitleBuffer, encoded, 12);
		return DecodedLocalTitleBuffer;
	}

	/// <summary>
	/// Registers a rank threshold clear time and reward mask, verifies strict decreasing ordering across ranks 0..2, and broadcasts <c>0xDF</c> subcommand <c>0x06</c> when hosting.
	/// </summary>
	/// <param name="rankTier">Rank slot index (<c>0..2</c>).</param>
	/// <param name="timeSeconds">Required clear-time ceiling in seconds.</param>
	/// <param name="rewardMask">Bitmask reward awarded for this rank.</param>
	/// <returns><see langword="true"/> when accepted and strictly ordered; otherwise <see langword="false"/>.</returns>
	[Original(0x004DA890)]
	public static bool RegisterRankThreshold(uint rankTier, int timeSeconds, uint rewardMask)
	{
		if (rankTier > 2 || timeSeconds < GetMinimumClearTimeSeconds(-1))
			return false;
		if (rankTier == 0)
			timeSeconds = GetMaximumClearTimeSeconds(-1);
		if (RankThresholdTimes[rankTier] != 0)
			return false;

		RankThresholdTimes[rankTier] = timeSeconds;
		RankRewardMasks[rankTier] = rewardMask;

		int ceiling = int.MaxValue;
		for (int i = 0; i < RankThresholdTimes.Length; i++)
		{
			int entryTime = RankThresholdTimes[i];
			if (entryTime != 0)
			{
				if (ceiling <= entryTime)
					return false;
				ceiling = entryTime;
			}
		}

		if (IsHostSessionReady())
		{
			byte[] packet = new byte[20];
			BinaryPrimitives.WriteUInt16LittleEndian(packet, 20);
			packet[2] = 0xDF;
			packet[3] = 0x06;
			BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), rankTier);
			BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(12, 4), timeSeconds);
			BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(16, 4), rewardMask);
			GamePacketSenders.SendLengthPrefixed(PacketHandlers!, packet);
		}
		return true;
	}

	/// <summary>
	/// Returns the remaining free slots out of the 30-item inventory capacity based on the first byte of <see cref="CharacterSaveLoad.PlayerRecord"/>.
	/// </summary>
	/// <returns>Remaining inventory item capacity (<c>0..30</c>).</returns>
	[Original(0x004DAA7C)]
	public static int GetRemainingInventorySlots()
	{
		byte[]? playerRecord = CharacterSaveLoad.GetPlayerRecord();
		if (playerRecord is null)
			return 0;
		int remaining = 30 - playerRecord[0];
		return remaining < 0 ? 0 : remaining;
	}

	private static bool IsHostSessionReady() =>
		Scene2TransitionOverlay.DisplayId == LeaderClientId && HasNetworkSession && PacketHandlers is not null;

	/// <summary>
	/// Encodes and records one teammate rank entry when Challenge Mode is enabled and fewer than 16 entries exist.
	/// </summary>
	/// <param name="teamName">The null-terminated source team name (up to 11 chars).</param>
	/// <param name="playerName">The null-terminated source player name (up to 11 chars).</param>
	/// <param name="score">The teammate score/time value.</param>
	/// <returns><see langword="true"/> when recorded; <see langword="false"/> if disabled or full.</returns>
	[Original(0x004DA7F8)]
	public static bool TryAddTeammateRecord(ReadOnlySpan<ushort> teamName, ReadOnlySpan<ushort> playerName, int score)
	{
		if (IsEnabled == 0 || (uint)TeammateRecordCount >= (uint)TeammateRecords.Length)
			return false;
		ChallengeTeammateEntry entry = TeammateRecords[TeammateRecordCount];
		EncodeObfuscatedName(entry.ObfuscatedTeamName, teamName, 12);
		EncodeObfuscatedName(entry.ObfuscatedPlayerName, playerName, 12);
		entry.Score = score;
		TeammateRecordCount++;
		return true;
	}

	/// <summary>
	/// Records a single-stage Challenge Mode clear duration into the system save record when faster than any existing valid record,
	/// also updating the saved team/teammate title and RGB555 color on a first clear in Episode 1.
	/// </summary>
	/// <param name="clearSeconds">The achieved stage clear duration in seconds.</param>
	/// <param name="randomProvider">Optional deterministic RNG passed to <see cref="TryEncodeChallengeTime"/>.</param>
	/// <returns><see langword="true"/> when a new record was written; otherwise <see langword="false"/>.</returns>
	[Original(0x004D9218)]
	public static bool TryRecordStageClearTime(int clearSeconds, Func<int>? randomProvider = null)
	{
		byte[]? systemRecord = CharacterSaveLoad.GetSystemRecord();
		int stageCount = GetStageCount(-1);
		if (systemRecord is null || ActiveStageIndex < 0 || ActiveStageIndex >= stageCount)
			return false;

		int slotOffset = GetRecordTimesByteOffset(10204, -1) + 4 * ActiveStageIndex;
		uint existingEncoded = BinaryPrimitives.ReadUInt32LittleEndian(systemRecord.AsSpan(slotOffset, 4));
		if (existingEncoded != 0)
		{
			int existingSeconds = DecodeValidatedChallengeTime(existingEncoded);
			if (IsTimeOutOfBounds(existingSeconds))
			{
				BinaryPrimitives.WriteUInt32LittleEndian(systemRecord.AsSpan(slotOffset, 4), 0u);
				return false;
			}
			if (clearSeconds >= existingSeconds)
				return false;
		}
		else if (EpisodeModeFlag != 1 && EncodedTeamTitleBuffer[0] != 0)
		{
			UpdateSavedChallengeTitle(systemRecord);
		}

		uint encoded = TryEncodeChallengeTime(clearSeconds, randomProvider);
		BinaryPrimitives.WriteUInt32LittleEndian(systemRecord.AsSpan(slotOffset, 4), encoded);
		return true;
	}

	private static void UpdateSavedChallengeTitle(byte[] systemRecord)
	{
		ReadOnlySpan<ushort> selectedTitle = EncodedTeamTitleBuffer;
		uint selectedColor = TeamTitleColor;

		if (TeammateRecordCount > 0)
		{
			Span<ushort> currentEncoded = stackalloc ushort[12];
			for (int i = 0; i < currentEncoded.Length; i++)
				currentEncoded[i] = BinaryPrimitives.ReadUInt16LittleEndian(systemRecord.AsSpan(0x28E8 + i * 2, 2));

			Span<ushort> currentDecoded = stackalloc ushort[12];
			DecodeObfuscatedName(currentDecoded, currentEncoded, 12);

			Span<ushort> teammateDecoded = stackalloc ushort[12];
			for (int i = 0; i < TeammateRecordCount; i++)
			{
				ChallengeTeammateEntry entry = TeammateRecords[i];
				DecodeObfuscatedName(teammateDecoded, entry.ObfuscatedTeamName, 12);
				if (NullTerminatedEquals12(teammateDecoded, currentDecoded))
				{
					selectedTitle = entry.ObfuscatedPlayerName;
					selectedColor = unchecked((uint)entry.Score);
					break;
				}
			}
		}

		for (int i = 0; i < 11; i++)
		{
			ushort codeUnit = i < selectedTitle.Length ? selectedTitle[i] : (ushort)0;
			if (codeUnit == 0)
			{
				for (int pad = i; pad < 11; pad++)
					BinaryPrimitives.WriteUInt16LittleEndian(systemRecord.AsSpan(0x28E8 + pad * 2, 2), 0);
				break;
			}
			BinaryPrimitives.WriteUInt16LittleEndian(systemRecord.AsSpan(0x28E8 + i * 2, 2), codeUnit);
		}
		BinaryPrimitives.WriteUInt16LittleEndian(systemRecord.AsSpan(0x28FE, 2), 0);
		BinaryPrimitives.WriteUInt16LittleEndian(systemRecord.AsSpan(0x27DC, 2), unchecked((ushort)PackArgb8888ToRgb555(selectedColor)));
	}

	private static bool NullTerminatedEquals12(ReadOnlySpan<ushort> left, ReadOnlySpan<ushort> right)
	{
		for (int i = 0; i < 12; i++)
		{
			if (left[i] != right[i])
				return false;
			if (left[i] == 0)
				return true;
		}
		return true;
	}

	private static ChallengeTeammateEntry[] CreateEmptyTeammateTable()
	{
		ChallengeTeammateEntry[] entries = new ChallengeTeammateEntry[16];
		for (int i = 0; i < entries.Length; i++)
			entries[i] = new ChallengeTeammateEntry();
		return entries;
	}

	private static readonly string[] StageRankLabels = ["", "B", "A", "S"];

	/// <summary>
	/// Formats the multi-line Challenge Mode stage clear summary string into <paramref name="summary"/> (<c>0x004DD29C</c>).
	/// </summary>
	/// <param name="summary">The summary state to format into.</param>
	/// <param name="unitxt">The group-12 text lookup table.</param>
	/// <returns>The formatted summary string.</returns>
	public static string FormatStageSummary(ChallengeStageSummary summary, UnitxtTable unitxt)
	{
		ArgumentNullException.ThrowIfNull(unitxt);
		return FormatStageSummary(summary, unitxt.GetCharacterCreationString);
	}

	/// <summary>
	/// Formats the multi-line Challenge Mode stage clear summary string into <paramref name="summary"/> (<c>0x004DD29C</c>).
	/// </summary>
	/// <param name="summary">The summary state to format into.</param>
	/// <param name="getGroup12String">Group-12 string resolver matching <c>0x007930DC</c>.</param>
	/// <returns>The formatted summary string.</returns>
	[Original(0x004DD29C)]
	public static string FormatStageSummary(ChallengeStageSummary summary, Func<int, string> getGroup12String)
	{
		ArgumentNullException.ThrowIfNull(summary);
		ArgumentNullException.ThrowIfNull(getGroup12String);

		StringBuilder sb = new();
		char stageChar = (char)unchecked((sbyte)(summary.StageIndex + 49));
		SplitPlayTime(summary.CurrentTime, out int curH, out int curM, out int curS);
		string stageWord = getGroup12String(83);
		string clearLabel = getGroup12String(84);
		AppendChunk(sb, $"{clearLabel} < {stageWord}{stageChar} >\n   {curH}'{curM:D2}\"{curS:D2}\n");

		if (summary.BestTime != 0)
		{
			SplitPlayTime(summary.BestTime, out int bestH, out int bestM, out int bestS);
			string bestLabel = getGroup12String(85);
			AppendChunk(sb, $"{bestLabel}\n  {bestH:D2}'{bestM:D2}\"{bestS:D2}\n");
		}

		if (summary.PreviousTime != 0)
		{
			int diff = summary.CurrentTime - summary.PreviousTime;
			if (diff == 0)
			{
				AppendChunk(sb, "   0'00\"00\n");
			}
			else if (diff < 0)
			{
				SplitPlayTime(-diff, out int dh, out int dm, out int ds);
				string newRecordLabel = getGroup12String(86);
				AppendChunk(sb, $"  -{dh}'{dm:D2}\"{ds:D2}  {newRecordLabel}\n");
			}
			else
			{
				SplitPlayTime(diff, out int dh, out int dm, out int ds);
				AppendChunk(sb, $"  +{dh}'{dm:D2}\"{ds:D2}\n");
			}
		}
		else
		{
			AppendChunk(sb, "    ");
			AppendChunk(sb, getGroup12String(86));
		}

		sb.Append('\n');

		if (ResolveEpisodeIndex(-1) == 0)
		{
			string titleLabel = getGroup12String(87);
			string prevTitle = summary.PreviousTitle ?? string.Empty;
			string curTitle = summary.CurrentTitle ?? string.Empty;
			bool changed = prevTitle.Length > 0 && !EqualsPrefix12(prevTitle, curTitle);
			AppendChunk(sb, changed
				? $"{titleLabel}\n  {prevTitle} -> {curTitle}\n"
				: $"{titleLabel}\n  {curTitle}\n");
			sb.Append('\n');
		}

		if (summary.CurrentRank != 0)
		{
			string rankLabel = getGroup12String(88);
			string curRank = StageRankLabels[summary.CurrentRank];
			if (summary.PreviousRank != 0 && summary.PreviousRank != summary.CurrentRank)
				AppendChunk(sb, $"{rankLabel}\n  {StageRankLabels[summary.PreviousRank]} -> {curRank}\n");
			else
				AppendChunk(sb, $"{rankLabel}\n  {curRank}\n");
		}

		string formatted = sb.ToString();
		summary.FormattedText = formatted;
		return formatted;
	}

	private static void AppendChunk(StringBuilder sb, string chunk)
	{
		if (chunk.Length > 48)
			sb.Append(chunk.AsSpan(0, 48));
		else
			sb.Append(chunk);
	}

	private static bool EqualsPrefix12(string a, string b)
	{
		ReadOnlySpan<char> sa = a.AsSpan(0, Math.Min(a.Length, 12));
		ReadOnlySpan<char> sb = b.AsSpan(0, Math.Min(b.Length, 12));
		return sa.SequenceEqual(sb);
	}
}

/// <summary>
/// Holds input fields and formatted text buffer passed to <see cref="ChallengeModeManager.FormatStageSummary(ChallengeStageSummary, Func{int, string})"/>.
/// </summary>
public sealed class ChallengeStageSummary
{
	/// <summary>Gets or sets the formatted UTF-16 summary buffer (<c>+0x2C..+0x22B</c>).</summary>
	public string FormattedText { get; set; } = string.Empty;

	/// <summary>Gets or sets the 0-based stage index (<c>+0x22C</c>).</summary>
	public int StageIndex { get; set; }

	/// <summary>Gets or sets the prior personal best clear time in seconds (<c>+0x234</c>).</summary>
	public int BestTime { get; set; }

	/// <summary>Gets or sets the previous record clear time in seconds (<c>+0x238</c>).</summary>
	public int PreviousTime { get; set; }

	/// <summary>Gets or sets the previous title name (<c>+0x23C</c>, up to 12 chars compared).</summary>
	public string PreviousTitle { get; set; } = string.Empty;

	/// <summary>Gets or sets the previous stage rank (<c>+0x254</c>: <c>0..3</c>).</summary>
	public int PreviousRank { get; set; }

	/// <summary>Gets or sets the newly recorded stage clear time in seconds (<c>+0x258</c>).</summary>
	public int CurrentTime { get; set; }

	/// <summary>Gets or sets the current title name (<c>+0x25C</c>).</summary>
	public string CurrentTitle { get; set; } = string.Empty;

	/// <summary>Gets or sets the newly awarded stage rank (<c>+0x274</c>: <c>0..3</c>).</summary>
	public int CurrentRank { get; set; }
}
