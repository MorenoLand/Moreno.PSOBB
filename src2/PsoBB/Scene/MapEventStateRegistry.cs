using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Player;

namespace PsoBB.Scene;

/// <summary>
/// Runtime 20-byte map wave event record owned per room by <see cref="MapEventStateRegistry"/>.
/// </summary>
public struct MapRoomEventEntry
{
	/// <summary>Gets or sets the script/wave event identifier (<c>+0x00</c>).</summary>
	public int EventId { get; set; }

	/// <summary>Gets or sets the runtime trigger/completion bitmask (<c>+0x04</c>).</summary>
	public ushort Flags { get; set; }
}

/// <summary>
/// Per-room 12-byte map variant descriptor stored at <c>0x00AAFCE0</c>.
/// </summary>
public struct MapRoomVariantInfo
{
	/// <summary>Gets or sets the primary variant/map section identifier (<c>+0x00</c>).</summary>
	public int PrimaryId { get; set; }

	/// <summary>Gets or sets the secondary room layout/sub-variant identifier (<c>+0x04</c>).</summary>
	public int SecondaryId { get; set; }

	/// <summary>Gets or sets the tertiary room tag/flags word (<c>+0x08</c>).</summary>
	public int TertiaryId { get; set; }
}

/// <summary>
/// Container for a single room's runtime event records (<c>[0x00AAFE00 + room * 4]</c>).
/// </summary>
public sealed class MapRoomEventTable
{
	/// <summary>Gets or sets the declared table byte length (<c>+0x00</c>).</summary>
	public int DeclaredByteSize { get; set; }

	/// <summary>Gets or sets the header size (<c>+0x04</c>, <c>0x10</c>).</summary>
	public int HeaderSize { get; set; } = MapEventFile.HeaderSize;

	/// <summary>Gets or sets the trailing reserved/marker word (<c>+0x0C</c>).</summary>
	public int ReservedWord { get; set; }

	/// <summary>Gets or sets the runtime event entries for this room (<c>+0x10</c>).</summary>
	public MapRoomEventEntry[] Entries { get; set; } = [];

	/// <summary>Gets or sets the opaque event tail bytes following <see cref="Entries"/>.</summary>
	public byte[] TailBytes { get; set; } = [];

	/// <summary>Gets or sets the variable clear-event script bytecode generated for random rooms.</summary>
	public byte[] ClearBytecode { get; set; } = [];
}

/// <summary>
/// Manages runtime room event trigger flags, map variant selection, and spawn scaling constants
/// across up to 18 map rooms (<c>0x0080C304..0x0080C3D0</c>, <c>0x0080D23C..0x0080D558</c>).
/// </summary>
public static class MapEventStateRegistry
{
	/// <summary>Maximum number of room slots tracked by the map event subsystem.</summary>
	public const int RoomCount = 18;

	private static readonly int[] InitialEpisodeAreaMapTable =
	[
		0, 11, 11, 12, 12, 12, 13, 13, 14, 14, 14, 0, 0, 0, 0, 0, 0, 0,
		0, 14, 14, 15, 15, 12, 12, 12, 12, 12, 13, 13, 0, 0, 0, 0, 0, 0,
		0,  9,  9,  9,  9,  9,  9,  9,  9,  0,  9, 0, 0, 0, 0, 0, 0, 0,
	];

	private static readonly int[] InitialBattleModeMapTable =
	[
		0, 11, 11, 12, 12, 12, 13, 13, 14, 14, 14, 0, 0, 0, 0, 0,
		0,  0,  0, 14, 14, 15, 15, 12, 12, 12, 12, 12, 13, 13, 0, 0,
		0,  0,  0,  0,  9,  9,  9,  9,  9,  9,  9,  9,  0,  0,  9,
	];

	/// <summary>Gets the 18 per-room variant descriptor slots (<c>0x00AAFCE0</c>).</summary>
	[OriginalGlobal(0x00AAFCE0)]
	public static MapRoomVariantInfo[] RoomVariants { get; } = new MapRoomVariantInfo[RoomCount];

	/// <summary>Gets the 18 per-room runtime event tables (<c>0x00AAFE00</c>).</summary>
	[OriginalGlobal(0x00AAFE00)]
	public static MapRoomEventTable?[] RoomTables { get; } = new MapRoomEventTable?[RoomCount];

	/// <summary>Gets or sets the primary spawn scaling constant reset by <c>0x0080D558</c> (<c>0x00AAFE48</c>).</summary>
	[OriginalGlobal(0x00AAFE48)]
	public static float DifficultyScalar1 { get; set; } = 1.0f;

	/// <summary>Gets or sets the secondary spawn scaling constant reset by <c>0x0080D558</c> (<c>0x00AAFE4C</c>).</summary>
	[OriginalGlobal(0x00AAFE4C)]
	public static float DifficultyScalar2 { get; set; } = 8.0f;

	/// <summary>Gets or sets the tertiary spawn scaling constant reset by <c>0x0080D558</c> (<c>0x00AAFE50</c>).</summary>
	[OriginalGlobal(0x00AAFE50)]
	public static float DifficultyScalar3 { get; set; } = 1.5f;

	/// <summary>Gets or sets the active area index within the current episode (<c>0x00AAFCA0</c>).</summary>
	[OriginalGlobal(0x00AAFCA0)]
	public static int CurrentAreaId { get; set; }

	/// <summary>Gets or sets the saved episode mode backed up by <c>0x0080C3C4</c> (<c>0x00A1185C</c>).</summary>
	[OriginalGlobal(0x00A1185C)]
	public static int SavedEpisodeMode { get; set; }

	/// <summary>Gets or sets the active sub-event lock identifier (<c>0x00A11858</c>, <c>-1</c> = none).</summary>
	[OriginalGlobal(0x00A11858)]
	public static int SelectedSubEventId { get; set; } = -1;

	/// <summary>Gets the 3x18 episode/area map script table (<c>0x0097F380</c>).</summary>
	[OriginalGlobal(0x0097F380)]
	public static IReadOnlyList<int> EpisodeAreaMapTable => InitialEpisodeAreaMapTable;

	/// <summary>Gets the 47-entry multiplayer/battle-mode map script table (<c>0x0097F2C0</c>).</summary>
	[OriginalGlobal(0x0097F2C0)]
	public static IReadOnlyList<int> BattleModeMapTable => InitialBattleModeMapTable;

	/// <summary>Restores all registry globals to startup defaults.</summary>
	public static void ResetGlobals()
	{
		Array.Clear(RoomVariants);
		Array.Clear(RoomTables);
		DifficultyScalar1 = 1.0f;
		DifficultyScalar2 = 8.0f;
		DifficultyScalar3 = 1.5f;
		CurrentAreaId = 0;
		SavedEpisodeMode = 0;
		SelectedSubEventId = -1;
	}

	/// <summary>
	/// Copies the three variant integers for <paramref name="roomIndex"/> into <paramref name="variant"/> (<c>0x0080BF30</c>).
	/// </summary>
	[Original(0x0080BF30)]
	public static bool TryGetRoomMapVariant(int roomIndex, out MapRoomVariantInfo variant)
	{
		if (roomIndex > 17)
		{
			variant = default;
			return false;
		}

		variant = RoomVariants[Math.Max(0, roomIndex)];
		return true;
	}

	/// <summary>Returns the primary variant identifier for <paramref name="roomIndex"/>, or <c>-1</c> (<c>0x0080C2DC</c>).</summary>
	[Original(0x0080C2DC)]
	public static int GetRoomVariantPrimaryId(int roomIndex) =>
		TryGetRoomMapVariant(roomIndex, out MapRoomVariantInfo variant) ? variant.PrimaryId : -1;

	/// <summary>Returns the secondary variant identifier for <paramref name="roomIndex"/>, or <c>0</c> (<c>0x0080C2A4</c>).</summary>
	[Original(0x0080C2A4)]
	public static int GetRoomVariantSecondaryId(int roomIndex) =>
		roomIndex > 17 ? 0 : RoomVariants[Math.Max(0, roomIndex)].SecondaryId;

	/// <summary>Sets the secondary variant identifier for <paramref name="roomIndex"/> when in range (<c>0x0080C2C0</c>).</summary>
	[Original(0x0080C2C0)]
	public static void SetRoomVariantSecondaryId(int roomIndex, int secondaryId)
	{
		if (roomIndex <= 17 && roomIndex >= 0)
			RoomVariants[roomIndex].SecondaryId = secondaryId;
	}

	/// <summary>
	/// Attempts to claim <see cref="SelectedSubEventId"/> when unset (<c>-1</c>) (<c>0x0080C304</c>).
	/// </summary>
	[Original(0x0080C304)]
	public static bool TrySelectSubEventId(int eventId)
	{
		if (SelectedSubEventId != -1)
			return false;

		SelectedSubEventId = eventId;
		return true;
	}

	/// <summary>
	/// Resolves the active map variant script index based on multiplayer session kind, episode, and area (<c>0x0080C340</c>).
	/// </summary>
	[Original(0x0080C340)]
	public static int GetAreaMapVariantIndex()
	{
		if (PlayerItemHotbar.GetMultiplayerSessionKind() == 1)
			return InitialBattleModeMapTable[SoundSelection.CurrentMode()];

		return InitialEpisodeAreaMapTable[ChallengeModeManager.EpisodeModeFlag * RoomCount + CurrentAreaId];
	}

	/// <summary>Saves <see cref="ChallengeModeManager.EpisodeModeFlag"/> into <see cref="SavedEpisodeMode"/> (<c>0x0080C3C4</c>).</summary>
	[Original(0x0080C3C4)]
	public static void SaveEpisodeMode() => SavedEpisodeMode = ChallengeModeManager.EpisodeModeFlag;

	/// <summary>Restores <see cref="ChallengeModeManager.EpisodeModeFlag"/> from <see cref="SavedEpisodeMode"/> (<c>0x0080C3D0</c>).</summary>
	[Original(0x0080C3D0)]
	public static void RestoreEpisodeMode() => ChallengeModeManager.EpisodeModeFlag = SavedEpisodeMode;

	/// <summary>
	/// Allocates a new <see cref="MapRoomEventTable"/> with <paramref name="entryCount"/> records for
	/// <paramref name="roomIndex"/> if the slot is valid and unoccupied (<c>0x0080D23C</c>).
	/// </summary>
	[Original(0x0080D23C)]
	public static MapRoomEventTable? AllocateRoomEventTable(int roomIndex, int entryCount)
	{
		if ((uint)roomIndex >= RoomCount || RoomTables[roomIndex] is not null)
			return null;

		MapRoomEventTable table = new() { Entries = new MapRoomEventEntry[Math.Max(0, entryCount)] };
		RoomTables[roomIndex] = table;
		return table;
	}

	/// <summary>
	/// ORs <paramref name="flagMask"/> into every entry matching <paramref name="eventId"/> inside
	/// <paramref name="roomIndex"/>'s table (<c>0x0080D274</c>).
	/// </summary>
	[Original(0x0080D274)]
	public static bool SetRoomEventFlags(int roomIndex, int eventId, ushort flagMask)
	{
		if ((uint)roomIndex >= RoomCount || RoomTables[roomIndex] is not { } table)
			return false;

		MapRoomEventEntry[] entries = table.Entries;
		for (int i = 0; i < entries.Length; i++)
		{
			if (entries[i].EventId == eventId)
				entries[i].Flags |= flagMask;
		}
		return true;
	}

	/// <summary>Clears all runtime event flags across all attached rooms (<c>0x0080D2CC</c>).</summary>
	[Original(0x0080D2CC)]
	public static void ClearAllRoomEventFlags()
	{
		foreach (MapRoomEventTable? table in RoomTables)
		{
			if (table is null)
				continue;

			MapRoomEventEntry[] entries = table.Entries;
			for (int i = 0; i < entries.Length; i++)
				entries[i].Flags = 0;
		}
	}

	/// <summary>
	/// Copies runtime event flags (masking out bit <c>0x0002</c>) sequentially into
	/// <paramref name="destination"/> and returns the serialized byte length (<c>0x0080D32C</c>).
	/// </summary>
	[Original(0x0080D32C)]
	public static int SerializeRoomEventFlags(Span<ushort> destination)
	{
		int cursor = 0;
		foreach (MapRoomEventTable? table in RoomTables)
		{
			if (table is null)
				continue;

			MapRoomEventEntry[] entries = table.Entries;
			for (int i = 0; i < entries.Length; i++)
			{
				destination[cursor] = unchecked((ushort)(entries[i].Flags & 0xFFFDu));
				cursor++;
			}
		}
		return cursor * sizeof(ushort);
	}

	/// <summary>Restores runtime event flags sequentially from <paramref name="source"/> across all rooms (<c>0x0080D4D8</c>).</summary>
	[Original(0x0080D4D8)]
	public static void DeserializeRoomEventFlags(ReadOnlySpan<ushort> source)
	{
		int cursor = 0;
		foreach (MapRoomEventTable? table in RoomTables)
		{
			if (table is null)
				continue;

			MapRoomEventEntry[] entries = table.Entries;
			for (int i = 0; i < entries.Length; i++)
			{
				entries[i].Flags = source[cursor];
				cursor++;
			}
		}
	}

	/// <summary>Restores the three spawn difficulty scaling constants (<c>0x0080D558</c>).</summary>
	[Original(0x0080D558)]
	public static void ResetDifficultyScalars()
	{
		DifficultyScalar1 = 1.0f;
		DifficultyScalar2 = 8.0f;
		DifficultyScalar3 = 1.5f;
	}
}
