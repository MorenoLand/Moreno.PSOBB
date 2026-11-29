using System.Buffers.Binary;
using PsoBB.Save;

namespace PsoBB.Audio;

/// <summary>
/// Manages PSO's 49-track Sound Test music catalog, display names, filenames, and persistent unlock graph
/// stored inside <see cref="CharacterSaveLoad.LoadBuffer"/> (<c>0x0077BC98</c>..<c>0x0077BF30</c>).
/// </summary>
public static class SoundTestRegistry
{
	/// <summary>Total number of cataloged Sound Test tracks (<c>0x31</c>).</summary>
	public const int TrackCount = CharacterSave.FlagCount;

	/// <summary>Number of area progression slots supported by <see cref="UnlockAreaSlot"/> (<c>0x0C</c>).</summary>
	public const int AreaSlotCount = 12;

	private const int WordsPerTrackFlags = 2;

	/// <summary>Represents one track entry in the Sound Test catalog.</summary>
	/// <param name="DisplayTitle">English/localized Sound Test title (<c>0x009F7E20</c>).</param>
	/// <param name="Filename">Legacy ADX filename (<c>0x009F7F00</c>).</param>
	public readonly record struct TrackCatalogEntry(string DisplayTitle, string Filename);

	/// <summary>Represents a directed follow-up unlock edge <c>(TriggerTrackId, LinkedTrackId)</c>.</summary>
	/// <param name="TriggerTrackId">Track ID that triggers unlocking <paramref name="LinkedTrackId"/>.</param>
	/// <param name="LinkedTrackId">Secondary track ID unlocked recursively.</param>
	public readonly record struct UnlockFollowUpEdge(int TriggerTrackId, int LinkedTrackId);

	/// <summary>
	/// Gets all 49 cataloged Sound Test entries (<c>0x009F7E20</c>).
	/// </summary>
	[OriginalGlobal(0x009F7E20)]
	public static IReadOnlyList<TrackCatalogEntry> Catalog => CatalogEntries;

	private static readonly TrackCatalogEntry[] CatalogEntries =
	[
		new("A song for eternal story", "title.adx"),
		new("OPENING THEME -The whole new world-", "opening.adx"),
		new("Prenotion", "advr.adx"),
		new("Image of hero", "CHARA.adx"),
		new("Day dawns", "LOBBY.ADX"),
		new("Pioneer2", "city.adx"),
		new("Crossing3084", "GUILD.adx"),
		new("Healing", "MEDICAL.adx"),
		new("Chaotic bar", "SHOP.adx"),
		new("Codes of silence", "soutoku.adx"),
		new("Mother earth of dishonesty PART1", "forest_n.adx"),
		new("Mother earth of dishonesty PART2", "forest_b.adx"),
		new("Growl,from the depths of earth", "dragon.adx"),
		new("The kink in the wind and the way PART1", "cave_n.adx"),
		new("The kink in the wind and the way PART2", "cave_b.adx"),
		new("From seeing the rough wave", "delo.adx"),
		new("Empty space out of control PART1", "machin_n.adx"),
		new("Empty space out of control PART2", "machin_b.adx"),
		new("The crazy program", "vol_opt1.adx"),
		new("You have nowhere to go", "vol_opt2.adx"),
		new("Revolution to the origin PART1", "ship_n.adx"),
		new("Revolution to the origin PART2", "ship_b.adx"),
		new("The nearest place to the heaven PART1", "dark_b1.adx"),
		new("The nearest place to the heaven PART2", "dark_b2.adx"),
		new("Pray, for \"IDOLA\" the distorted", "dark1.adx"),
		new("Cry, for \"IDOLA\" the holy", "dark2.adx"),
		new("Versus1 -Tricktrack-", "DUEL1.adx"),
		new("Versus2 -A longing to ancient times-", "DUEL2.adx"),
		new("Valentine", "Valentine.adx"),
		new("Easter", "Easter.adx"),
		new("After the story1", "epi1.adx"),
		new("After the story2", "epi2.adx"),
		new("Can still see the light -ENDING THEME-", "ending.adx"),
		new("The whole new world -EPISODE2-", "CUBE_OPENING.adx"),
		new("Silent palace", "labo.adx"),
		new("A longing to ancient times PART1", "R_N.adx"),
		new("A longing to ancient times PART2", "R_B.adx"),
		new("Revive the secred of rough wave", "delo2.adx"),
		new("Tricktrack PART1", "S_N.adx"),
		new("Tricktrack PART2", "S_B.adx"),
		new("Growl, from the digital haze", "dragon2.adx"),
		new("Jungle -A lush load-", "J_N.adx"),
		new("Jungle -A forest cage-", "J_B.adx"),
		new("The frenzy wilds", "gryphon.adx"),
		new("Abysmal ball -intermission-", "W_N.adx"),
		new("Abysmal ball -banquet-", "W_B.adx"),
		new("\"IDOLA\" have the immortal feather", "proto1.adx"),
		new("\"IDOLA\" have the divine blade", "proto2.adx"),
		new("World with me -EPISODE2 ENDING THEME-", "CUBE_ENDING.adx"),
	];

	/// <summary>
	/// Gets the 49 legacy ADX filenames in Sound Test catalog order (<c>0x009F7F00</c>).
	/// </summary>
	[OriginalGlobal(0x009F7F00)]
	public static IReadOnlyList<string> TrackFilenames { get; } = [.. CatalogEntries.Select(static e => e.Filename)];

	private static readonly UnlockFollowUpEdge[] SharedFollowUpEdges =
	[
		new(11, 10),
		new(14, 13),
		new(17, 16),
		new(21, 20),
		new(42, 41),
		new(45, 44),
		new(36, 35),
		new(39, 38),
		new(2, 0),
		new(2, 1),
		new(2, 33),
		new(36, 27),
		new(39, 26),
		new(32, 28),
		new(32, 4),
		new(48, 29),
		new(48, 4),
	];

	/// <summary>Gets the follow-up unlock table consulted by <see cref="UnlockTrackByFilename"/> (<c>0x009784C0</c>).</summary>
	[OriginalGlobal(0x009784C0)]
	public static IReadOnlyList<UnlockFollowUpEdge> FilenameFollowUps => SharedFollowUpEdges;

	/// <summary>Gets the follow-up unlock table consulted by <see cref="UnlockTrack"/> (<c>0x00978560</c>).</summary>
	[OriginalGlobal(0x00978560)]
	public static IReadOnlyList<UnlockFollowUpEdge> TrackFollowUps => SharedFollowUpEdges;

	/// <summary>Gets the follow-up unlock table consulted by <see cref="UnlockAreaSlot"/> (<c>0x00978600</c>).</summary>
	[OriginalGlobal(0x00978600)]
	public static IReadOnlyList<UnlockFollowUpEdge> AreaFollowUps => SharedFollowUpEdges;

	/// <summary>Gets the 12 base track IDs indexed by area slot (<c>0x00978690</c>).</summary>
	[OriginalGlobal(0x00978690)]
	public static IReadOnlyList<int> AreaSlotBaseTracks { get; } = [11, 14, 17, 21, 22, 42, 45, 36, 39, 0, 0, 0];

	/// <summary>
	/// Returns the Sound Test display title for <paramref name="trackId"/> (<c>0x0077BC98</c>).
	/// </summary>
	/// <param name="trackId">Track index <c>0..48</c>.</param>
	/// <returns>The localized track title, or <c>null</c> when out of range.</returns>
	[Original(0x0077BC98)]
	public static string? GetTrackTitle(int trackId) =>
		(uint)trackId < (uint)CatalogEntries.Length ? CatalogEntries[trackId].DisplayTitle : null;

	/// <summary>
	/// Returns the ADX track filename for <paramref name="trackId"/> (<c>0x0077BCB0</c>).
	/// </summary>
	/// <param name="trackId">Track index <c>0..48</c>.</param>
	/// <returns>The track filename, or <c>null</c> when out of range.</returns>
	[Original(0x0077BCB0)]
	public static string? GetTrackFilename(int trackId) =>
		(uint)trackId < (uint)CatalogEntries.Length ? CatalogEntries[trackId].Filename : null;

	/// <summary>
	/// Queries unlock availability for <paramref name="trackId"/> and always returns <c>1</c> (<c>0x0077BCC8</c>).
	/// </summary>
	/// <param name="trackId">Track index.</param>
	/// <returns>Always <c>1</c>.</returns>
	[Original(0x0077BCC8)]
	public static int QueryTrackPlayable(int trackId)
	{
		_ = IsTrackUnlocked(trackId);
		return 1;
	}

	/// <summary>
	/// Resolves the byte offset inside <see cref="CharacterSaveLoad.LoadBuffer"/> and bitmask for
	/// <paramref name="trackId"/> (<c>0x0077BE58</c>).
	/// </summary>
	/// <param name="trackId">Track index <c>0..48</c>.</param>
	/// <param name="byteOffset">Receives the byte offset into <see cref="CharacterSaveLoad.LoadBuffer"/>.</param>
	/// <param name="bitMask">Receives the single-bit mask within that 32-bit word.</param>
	/// <returns><c>true</c> if <paramref name="trackId"/> and the character load buffer are valid.</returns>
	[Original(0x0077BE58)]
	public static bool TryResolveTrackFlagLocation(int trackId, out int byteOffset, out uint bitMask)
	{
		byteOffset = 0;
		bitMask = 0;

		if ((uint)trackId >= (uint)TrackCount)
			return false;

		int wordIndex = trackId >> 5;
		if ((uint)wordIndex >= WordsPerTrackFlags)
			return false;

		byte[]? loadBuffer = CharacterSaveLoad.LoadBuffer;
		if (loadBuffer is null || loadBuffer.Length < CharacterSave.FlagsOffset + WordsPerTrackFlags * sizeof(uint))
			return false;

		byteOffset = CharacterSave.FlagsOffset + wordIndex * sizeof(uint);
		bitMask = 1u << (trackId & 31);
		return true;
	}

	/// <summary>
	/// Checks whether Sound Test track <paramref name="trackId"/> is unlocked (<c>0x0077BF30</c>).
	/// </summary>
	/// <param name="trackId">Track index <c>0..48</c>.</param>
	/// <returns><c>true</c> if unlocked; otherwise <c>false</c>.</returns>
	[Original(0x0077BF30)]
	public static bool IsTrackUnlocked(int trackId)
	{
		if (!TryResolveTrackFlagLocation(trackId, out int byteOffset, out uint bitMask))
			return false;

		uint word = BinaryPrimitives.ReadUInt32LittleEndian(CharacterSaveLoad.LoadBuffer!.AsSpan(byteOffset));
		return (word & bitMask) != 0;
	}

	/// <summary>
	/// Marks Sound Test track <paramref name="trackId"/> as unlocked and unlocks linked tracks (<c>0x0077BDD8</c>).
	/// </summary>
	/// <param name="trackId">Track index <c>0..48</c>.</param>
	[Original(0x0077BDD8)]
	public static void UnlockTrack(int trackId) => UnlockTrackWithFollowUps(trackId, SharedFollowUpEdges);

	/// <summary>
	/// Marks the base Sound Test track for <paramref name="areaSlot"/> and its linked tracks as unlocked (<c>0x0077BE98</c>).
	/// </summary>
	/// <param name="areaSlot">Area progression slot <c>0..11</c>.</param>
	[Original(0x0077BE98)]
	public static void UnlockAreaSlot(int areaSlot)
	{
		if ((uint)areaSlot >= (uint)AreaSlotCount)
			return;

		UnlockTrackWithFollowUps(AreaSlotBaseTracks[areaSlot], SharedFollowUpEdges);
	}

	/// <summary>
	/// Unlocks every track whose <see cref="TrackCatalogEntry.Filename"/> exactly matches <paramref name="filename"/>
	/// and propagates follow-up unlocks (<c>0x0077BCDC</c>).
	/// </summary>
	/// <param name="filename">Exact case-sensitive track filename (for example <c>"forest_b.adx"</c>).</param>
	[Original(0x0077BCDC)]
	public static void UnlockTrackByFilename(string filename)
	{
		ArgumentNullException.ThrowIfNull(filename);
		for (int i = 0; i < CatalogEntries.Length; i++)
		{
			if (!IsTrackUnlocked(i) && string.Equals(CatalogEntries[i].Filename, filename, StringComparison.Ordinal))
				UnlockTrackWithFollowUps(i, SharedFollowUpEdges);
		}
	}

	private static void UnlockTrackWithFollowUps(int trackId, ReadOnlySpan<UnlockFollowUpEdge> followUps)
	{
		if (IsTrackUnlocked(trackId))
			return;

		if (!TryResolveTrackFlagLocation(trackId, out int byteOffset, out uint bitMask))
			return;

		Span<byte> wordSpan = CharacterSaveLoad.LoadBuffer!.AsSpan(byteOffset);
		uint updated = BinaryPrimitives.ReadUInt32LittleEndian(wordSpan) | bitMask;
		BinaryPrimitives.WriteUInt32LittleEndian(wordSpan, updated);

		for (int i = 0; i < followUps.Length; i++)
		{
			if (followUps[i].TriggerTrackId == trackId)
				UnlockTrack(followUps[i].LinkedTrackId);
		}
	}
}
