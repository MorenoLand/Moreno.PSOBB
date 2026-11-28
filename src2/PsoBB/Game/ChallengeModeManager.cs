using System.Buffers.Binary;
using PsoBB.Mathematics;
using PsoBB.Net;
using PsoBB.Player;
using PsoBB.Scenes;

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
		if (Scene2TransitionOverlay.DisplayId == LeaderClientId && HasNetworkSession && PacketHandlers is not null)
		{
			byte[] packet = new byte[12];
			BinaryPrimitives.WriteUInt16LittleEndian(packet, 12);
			packet[2] = 0xDF;
			packet[3] = 0x01;
			BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(8, 4), stageIndex);
			GamePacketSenders.SendLengthPrefixed(PacketHandlers, packet);
		}
	}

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

	private static ChallengeTeammateEntry[] CreateEmptyTeammateTable()
	{
		ChallengeTeammateEntry[] entries = new ChallengeTeammateEntry[16];
		for (int i = 0; i < entries.Length; i++)
			entries[i] = new ChallengeTeammateEntry();
		return entries;
	}
}
