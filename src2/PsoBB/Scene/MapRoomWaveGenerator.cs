using PsoBB.Data;

namespace PsoBB.Scene;

/// <summary>
/// 4-byte weighted monster-pool entry stored inside the secondary table of <c>[0x00AAFEB0]</c>.
/// </summary>
/// <param name="EnemyPoolIndex">Index into <see cref="MapRoomWaveGenerator.EnemyTypeTable"/> (<c>+0x00</c>).</param>
/// <param name="WavePresetKey">Key passed to <see cref="MapRandomSpawnSelector.ApplyRandomWavePreset"/> (<c>+0x01</c>).</param>
/// <param name="Weight">Selection probability weight (<c>+0x02</c>; zero entries never match).</param>
public readonly record struct MapWeightedSpawnEntry(byte EnemyPoolIndex, byte WavePresetKey, byte Weight);

/// <summary>
/// 24-byte random room wave group definition stored inside <c>[0x00AAFEB8]</c>.
/// </summary>
public readonly record struct MapRandomWaveGroupDef(
	int BaseWaveId,
	ushort SectionLow,
	ushort SectionHigh,
	ushort RoomKey,
	ushort InitialSubWaveIndex,
	short MinDelay,
	short MaxDelay,
	byte MinEnemiesPerWave,
	byte MaxEnemiesPerWave,
	short MaxSubWaveCount,
	uint ParentClearOffset);

/// <summary>
/// Root randomizer descriptor (<c>[0x00AAFEB8]</c>) describing a room's wave groups and trailing script bytes.
/// </summary>
public sealed class MapRandomRoomScript
{
	/// <summary>Gets or sets the ordered wave group definitions.</summary>
	public MapRandomWaveGroupDef[] Groups { get; set; } = [];

	/// <summary>Gets or sets the opaque clear-event tail appended after generated wave records.</summary>
	public byte[] ClearTailBytes { get; set; } = [];
}

/// <summary>
/// 72-byte procedural enemy spawn record assembled in <c>[0x00AAFEAC]</c> and committed to <c>[0x00AB0214]</c>.
/// </summary>
public struct MapEnemySpawnRecord
{
	/// <summary>PSO monster type ID (<c>+0x00</c>, from <c>0x00980760</c>).</summary>
	public ushort EnemyTypeId { get; set; }

	/// <summary>Sequential spawn instance index assigned by <c>0x0080EE4C</c> (<c>+0x04</c>).</summary>
	public ushort InstanceId { get; set; }

	/// <summary>Sub-entity/wave count (<c>+0x06</c>; rolled preset or table fallback).</summary>
	public short SubEntityCount { get; set; }

	/// <summary>Assigned entity handle (<c>0x1000 + cursor</c>) (<c>+0x0A</c>).</summary>
	public ushort EntityHandle { get; set; }

	/// <summary>Source room spawn key (<c>+0x0C</c>).</summary>
	public ushort RoomKey { get; set; }

	/// <summary>Generated sub-wave ordinal (<c>+0x0E</c>).</summary>
	public ushort SubWaveIndex { get; set; }

	/// <summary>28-byte spatial transform header copied from <see cref="MapRandomSpawnSelector"/> (<c>+0x14..+0x28</c>).</summary>
	public MapRandomSpawnTransform Transform;

	/// <summary>Wave preset parameters copied from <see cref="MapRandomWavePreset"/> (<c>+0x2C..+0x42</c>).</summary>
	public MapRandomWaveTarget WaveParams;
}

/// <summary>
/// Procedurally generates randomized room waves, enemy spawn lists, and clear-event bytecode,
/// and manages committed per-room enemy buffers (<c>0x0080E008</c>, <c>0x0080EE4C</c>,
/// <c>0x00810030..0x008123E4</c>).
/// </summary>
public static class MapRoomWaveGenerator
{
	/// <summary>Maximum cumulative committed enemy records allowed across all 18 rooms (<c>0x5A8</c>).</summary>
	public const int MaxCommittedEnemies = 0x5A8;

	/// <summary>Fixed byte stride of one <see cref="MapEnemySpawnRecord"/> (<c>0x48</c>).</summary>
	public const int EnemyRecordSize = 72;

	private static readonly ushort[] ShippedEnemyTypeIds =
	[
		68, 67, 65, 66, 64, 96, 97, 98, 99, 100, 101, 128, 129, 130,
		131, 132, 133, 160, 161, 162, 163, 164, 165, 166, 167, 168, 212, 213,
		214, 215, 216, 217, 218, 219, 220, 221, 222, 223, 224, 224, 225,
	];

	private static readonly Dictionary<(int MapVariant, short EnemyType), int> ShippedEnemySubCounts = new()
	{
		[(1, 66)] = 30, [(2, 66)] = 30, [(3, 101)] = 2, [(4, 100)] = 4, [(5, 100)] = 4,
		[(5, 101)] = 2, [(6, 130)] = 4, [(6, 132)] = 8, [(7, 130)] = 4, [(7, 132)] = 8,
		[(8, 161)] = 2, [(8, 167)] = 4, [(9, 167)] = 4, [(10, 161)] = 2, [(10, 167)] = 4,
		[(12, 193)] = 19, [(13, 194)] = 35, [(14, 200)] = 512, [(16, 130)] = 4, [(17, 130)] = 4,
		[(19, 66)] = 30, [(20, 66)] = 30, [(21, 101)] = 2, [(22, 101)] = 2, [(22, 161)] = 2,
		[(23, 212)] = 4, [(24, 212)] = 4, [(25, 212)] = 4, [(26, 212)] = 4, [(27, 212)] = 4,
		[(31, 202)] = 512, [(32, 203)] = 47, [(33, 204)] = 5, [(35, 224)] = 4, [(44, 281)] = 24,
	};

	/// <summary>Gets the shipped 41-entry monster type ID lookup table (<c>0x00980760</c>).</summary>
	[OriginalGlobal(0x00980760)]
	public static IReadOnlyList<ushort> EnemyTypeTable => ShippedEnemyTypeIds;

	/// <summary>Gets the per-variant sparse enemy sub-count table (<c>0x009FBA60</c>).</summary>
	[OriginalGlobal(0x009FBA60)]
	public static IReadOnlyDictionary<(int MapVariant, short EnemyType), int> VariantEnemySubCounts => ShippedEnemySubCounts;

	/// <summary>Gets the 18 per-room object placement counts (<c>0x00AAFF00</c>).</summary>
	[OriginalGlobal(0x00AAFF00)]
	public static int[] RoomObjectCounts { get; } = new int[MapEventStateRegistry.RoomCount];

	/// <summary>Gets the 18 per-room committed enemy spawn counts (<c>0x00AAFF60</c>).</summary>
	[OriginalGlobal(0x00AAFF60)]
	public static int[] RoomEnemyCounts { get; } = new int[MapEventStateRegistry.RoomCount];

	/// <summary>Gets or sets the active random room script descriptor (<c>0x00AAFEB8</c>).</summary>
	[OriginalGlobal(0x00AAFEB8)]
	public static MapRandomRoomScript? ActiveRoomScript { get; set; }

	/// <summary>Gets or sets the weighted spawn entry pool (<c>0x00AAFEB0 + 4/C</c>).</summary>
	[OriginalGlobal(0x00AAFE94)]
	public static MapWeightedSpawnEntry[]? WeightedSpawnPool { get; set; }

	/// <summary>Gets the flat staging buffer of generated enemy spawn records (<c>0x00AAFEAC</c>).</summary>
	[OriginalGlobal(0x00AAFEAC)]
	public static MapEnemySpawnRecord[] StagingEnemies { get; } = new MapEnemySpawnRecord[512];

	/// <summary>Gets the flat staging buffer of generated wave events (<c>0x00AAFEA4</c>).</summary>
	[OriginalGlobal(0x00AAFEA4)]
	public static MapEvent[] StagingEvents { get; } = new MapEvent[256];

	/// <summary>Gets or sets the number of staged wave events in <see cref="StagingEvents"/> (<c>0x00AAFEA0</c>).</summary>
	[OriginalGlobal(0x00AAFEA0)]
	public static int StagingEventCount { get; set; }

	/// <summary>Gets the staging clear-event bytecode buffer (<c>0x00AAFE9C</c>).</summary>
	[OriginalGlobal(0x00AAFE9C)]
	public static byte[] StagingClearBytecode { get; } = new byte[0x1000];

	/// <summary>Gets or sets the number of written bytes in <see cref="StagingClearBytecode"/> (<c>0x00AAFE98</c>).</summary>
	[OriginalGlobal(0x00AAFE98)]
	public static int StagingClearByteCount { get; set; }

	/// <summary>Gets or sets the shared committed enemy destination buffer (<c>0x00AB0214</c>).</summary>
	[OriginalGlobal(0x00AB0214)]
	public static MapEnemySpawnRecord[]? CommittedEnemyBuffer { get; set; }

	/// <summary>Gets or sets the running entity handle sequence base (<c>0x00AAFEDC</c>).</summary>
	[OriginalGlobal(0x00AAFEDC)]
	public static int NextEntityHandleIndex { get; set; }

	/// <summary>Gets or sets the running instance sequence counter (<c>0x00AAFEE4</c>).</summary>
	[OriginalGlobal(0x00AAFEE4)]
	public static int NextSpawnInstanceIndex { get; set; }

	/// <summary>Gets or sets an optional custom object-variant override resolver for <c>0x00812370</c>.</summary>
	public static Func<int, short, int>? ObjectSpawnWeightResolver { get; set; }

	/// <summary>Restores all staging, handle, and room-count globals to startup defaults.</summary>
	public static void ResetGlobals()
	{
		Array.Clear(RoomObjectCounts);
		Array.Clear(RoomEnemyCounts);
		Array.Clear(StagingEnemies);
		Array.Clear(StagingEvents);
		Array.Clear(StagingClearBytecode);
		ActiveRoomScript = null;
		WeightedSpawnPool = null;
		CommittedEnemyBuffer = null;
		StagingEventCount = 0;
		StagingClearByteCount = 0;
		NextEntityHandleIndex = 0;
		NextSpawnInstanceIndex = 0;
		ObjectSpawnWeightResolver = null;
	}

	/// <summary>
	/// Looks up an object spawn sub-count for <paramref name="mapVariant"/> and <paramref name="objectKey"/> (<c>0x00812370</c>).
	/// </summary>
	[Original(0x00812370)]
	public static int LookupVariantObjectSpawnWeight(int mapVariant, short objectKey) =>
		ObjectSpawnWeightResolver?.Invoke(mapVariant, objectKey) ?? 0;

	/// <summary>
	/// Looks up the shipped enemy sub-entity count for <paramref name="mapVariant"/> and <paramref name="enemyType"/> (<c>0x008123A4</c>).
	/// </summary>
	[Original(0x008123A4)]
	public static int LookupVariantEnemySubCount(int mapVariant, short enemyType) =>
		ShippedEnemySubCounts.TryGetValue((mapVariant, enemyType), out int count) ? count : 0;

	/// <summary>Returns the object count recorded for <paramref name="roomIndex"/> (<c>0x008123D8</c>).</summary>
	[Original(0x008123D8)]
	public static int GetRoomObjectCount(int roomIndex) => RoomObjectCounts[roomIndex];

	/// <summary>Returns the enemy spawn count recorded for <paramref name="roomIndex"/> (<c>0x008123E4</c>).</summary>
	[Original(0x008123E4)]
	public static int GetRoomEnemyCount(int roomIndex) => RoomEnemyCounts[roomIndex];

	/// <summary>Returns the sum of all 18 room enemy counts (<c>0x008100E4</c>).</summary>
	[Original(0x008100E4)]
	public static int GetTotalCommittedEnemyCount()
	{
		int total = 0;
		for (int i = 0; i < RoomEnemyCounts.Length; i++)
			total += RoomEnemyCounts[i];
		return total;
	}

	/// <summary>
	/// Appends <paramref name="byteLength"/> bytes of enemy spawn records to <see cref="CommittedEnemyBuffer"/>
	/// and records the room count when within <see cref="MaxCommittedEnemies"/> (<c>0x00810030</c>).
	/// </summary>
	[Original(0x00810030)]
	public static bool CommitRoomEnemySpawns(int roomIndex, ReadOnlySpan<MapEnemySpawnRecord> records, int byteLength)
	{
		int count = (int)((ulong)unchecked((uint)byteLength) / EnemyRecordSize);
		int existingTotal = GetTotalCommittedEnemyCount();
		if (existingTotal + count > MaxCommittedEnemies)
			return false;

		if (CommittedEnemyBuffer is not null)
		{
			for (int i = 0; i < count; i++)
				CommittedEnemyBuffer[existingTotal + i] = records[i];
		}

		RoomEnemyCounts[roomIndex] = count;
		return true;
	}

	/// <summary>
	/// Assigns instance indices, entity handles, and table sub-counts across <paramref name="count"/> records (<c>0x0080EE4C</c>).
	/// </summary>
	[Original(0x0080EE4C)]
	public static void AssignEnemySpawnIdsAndSubCounts(Span<MapEnemySpawnRecord> records, int count, int mapVariant)
	{
		for (int i = 0; i < count; i++)
		{
			ref MapEnemySpawnRecord rec = ref records[i];
			int curHandle = NextEntityHandleIndex;
			int curInst = NextSpawnInstanceIndex;
			rec.EntityHandle = unchecked((ushort)(curHandle + 0x1000));
			rec.InstanceId = unchecked((ushort)curInst);

			int subCount = rec.SubEntityCount;
			if (subCount > 0)
			{
				NextSpawnInstanceIndex = subCount + curInst + 1;
				NextEntityHandleIndex = subCount + curHandle + 1;
			}
			else
			{
				NextSpawnInstanceIndex = curInst + 1;
				NextEntityHandleIndex = curHandle + 1;
				int lookupCount = LookupVariantEnemySubCount(mapVariant, unchecked((short)rec.EnemyTypeId));
				if (lookupCount > 0)
				{
					NextSpawnInstanceIndex += lookupCount;
					rec.SubEntityCount = unchecked((short)lookupCount);
					NextEntityHandleIndex += lookupCount;
				}
			}
		}
	}

	/// <summary>
	/// Runs procedural wave and enemy spawn generation for <paramref name="roomIndex"/>, staging records,
	/// emitting clear-event bytecode, assigning IDs, committing enemies, and attaching the room event table (<c>0x0080E008</c>).
	/// </summary>
	[Original(0x0080E008)]
	public static void GenerateRoomWavesAndSpawns(int roomIndex)
	{
		if (ActiveRoomScript is not { } script)
			return;

		Array.Clear(StagingEnemies);
		Array.Clear(StagingEvents);
		StagingEventCount = 0;
		Array.Clear(StagingClearBytecode);
		StagingClearByteCount = 0;

		int stagingEnemyCount = 0;
		MapRandomWaveGroupDef[] groups = script.Groups;

		for (int g = 0; g < groups.Length; g++)
		{
			MapRandomWaveGroupDef grp = groups[g];
			uint waveLimit = unchecked((uint)(grp.MaxSubWaveCount + 1));
			uint rolledWaves = DrawScaledCount(waveLimit);
			int waveCount = rolledWaves < 1u ? 1 : unchecked((int)rolledWaves);
			int subWaveIndex = grp.InitialSubWaveIndex;
			int currentWaveEventId = unchecked((short)grp.BaseWaveId);

			if (waveCount > 0)
			{
				uint enemyMaxPlusOne = unchecked((uint)(grp.MaxEnemiesPerWave + 1));
				uint delayMaxPlusOne = unchecked((uint)(grp.MaxDelay + 1));

				for (int w = 0; w < waveCount; w++)
				{
					uint rolledEnemies = DrawScaledCount(enemyMaxPlusOne);
					int enemyTargetCount = rolledEnemies < grp.MinEnemiesPerWave
						? grp.MinEnemiesPerWave
						: unchecked((int)rolledEnemies);

					MapRandomSpawnSelector.PrepareShuffledRoomSpawns(unchecked((short)grp.RoomKey));

					for (int e = 0; e < enemyTargetCount; e++)
					{
						if (TrySelectWeightedSpawnEntry(out MapWeightedSpawnEntry entry))
						{
							ref MapEnemySpawnRecord rec = ref StagingEnemies[stagingEnemyCount];
							rec.EnemyTypeId = ShippedEnemyTypeIds[entry.EnemyPoolIndex];
							MapRandomSpawnSelector.ApplyRandomWavePreset(ref rec.WaveParams, entry.WavePresetKey);
							rec.SubEntityCount = rec.WaveParams.RolledCount;
							MapRandomSpawnSelector.ApplyNextShuffledSpawn(ref rec.Transform);
							rec.SubWaveIndex = unchecked((ushort)subWaveIndex);
							rec.RoomKey = grp.RoomKey;
							stagingEnemyCount++;
						}
					}

					if (w >= waveCount - 1)
						continue;

					uint rolledDelay = DrawScaledCount(delayMaxPlusOne);
					int delayFrames = rolledDelay < unchecked((uint)(int)grp.MinDelay)
						? grp.MinDelay
						: unchecked((int)rolledDelay);

					int evIdx = StagingEventCount;
					int subEventId = unchecked((short)(grp.BaseWaveId + subWaveIndex + 10000));
					int bytecodeOff = StagingClearByteCount;
					int clearTailLen = script.ClearTailBytes.Length;

					StagingEvents[evIdx] = new MapEvent(
						unchecked((uint)currentWaveEventId),
						grp.SectionLow,
						grp.SectionHigh,
						grp.RoomKey,
						unchecked((ushort)subWaveIndex),
						unchecked((uint)delayFrames),
						unchecked((uint)(clearTailLen + bytecodeOff)));

					// Native 0x0080E401 appends a 6-byte clear trigger token [0x0C, (int)subEventId, 0x01].
					AppendClearBytecodeToken(subEventId);
					currentWaveEventId = subEventId;
					StagingEventCount = evIdx + 1;
					subWaveIndex++;
				}
			}

			int parentIdx = StagingEventCount;
			uint rolledParentDelay = DrawScaledCount(unchecked((uint)(grp.MaxDelay + 1)));
			int parentDelay = rolledParentDelay < unchecked((uint)(int)grp.MinDelay)
				? grp.MinDelay
				: unchecked((int)rolledParentDelay);

			StagingEvents[parentIdx] = new MapEvent(
				unchecked((uint)currentWaveEventId),
				grp.SectionLow,
				grp.SectionHigh,
				grp.RoomKey,
				unchecked((ushort)subWaveIndex),
				unchecked((uint)parentDelay),
				grp.ParentClearOffset);
			StagingEventCount = parentIdx + 1;
		}

		if (stagingEnemyCount > 0)
		{
			int mapVariant = MapEventStateRegistry.GetRoomVariantPrimaryId(roomIndex);
			AssignEnemySpawnIdsAndSubCounts(StagingEnemies.AsSpan(0, stagingEnemyCount), stagingEnemyCount, mapVariant);
			CommitRoomEnemySpawns(roomIndex, StagingEnemies.AsSpan(0, stagingEnemyCount), stagingEnemyCount * EnemyRecordSize);
		}

		if (StagingEventCount <= 0)
			return;

		int alignedClearBytes = (StagingClearByteCount + 3) & ~3;
		int tailLen = script.ClearTailBytes.Length;
		int eventBytes = StagingEventCount * MapEventFile.EventSize;
		int totalTableBytes = eventBytes + tailLen + alignedClearBytes + MapEventFile.HeaderSize;

		if (MapEventStateRegistry.AllocateRoomEventTable(roomIndex, StagingEventCount) is { } roomTable)
		{
			roomTable.DeclaredByteSize = eventBytes + MapEventFile.HeaderSize;
			roomTable.HeaderSize = MapEventFile.HeaderSize;
			for (int i = 0; i < StagingEventCount; i++)
			{
				MapEvent ev = StagingEvents[i];
				roomTable.Entries[i] = new MapRoomEventEntry { EventId = unchecked((int)ev.EventId) };
			}
			roomTable.TailBytes = script.ClearTailBytes.ToArray();
			roomTable.ClearBytecode = StagingClearBytecode[..Math.Min(alignedClearBytes, StagingClearBytecode.Length)];
			_ = totalTableBytes;
		}
	}

	private static uint DrawScaledCount(uint upperExclusive)
	{
		uint word = MapRandomSpawnSelector.SpawnPrng?.NextWord() ?? 0u;
		return MapRandomSpawnSelector.ScaleUniformUint32(word, upperExclusive);
	}

	private static bool TrySelectWeightedSpawnEntry(out MapWeightedSpawnEntry selected)
	{
		selected = default;
		MapWeightedSpawnEntry[]? pool = WeightedSpawnPool;
		if (pool is null || pool.Length == 0)
			return false;

		int totalWeight = 0;
		for (int i = 0; i < pool.Length; i++)
			totalWeight += pool[i].Weight;

		uint roll = DrawScaledCount(unchecked((uint)totalWeight));
		for (int i = 0; i < pool.Length; i++)
		{
			byte w = pool[i].Weight;
			if (w == 0)
				continue;
			if (roll < w)
			{
				selected = pool[i];
				return true;
			}
			roll -= w;
		}
		return false;
	}

	private static void AppendClearBytecodeToken(int subEventId)
	{
		int cursor = StagingClearByteCount;
		StagingClearBytecode[cursor] = 0x0C;
		uint u = unchecked((uint)subEventId);
		StagingClearBytecode[cursor + 1] = (byte)(u & 0xFFu);
		StagingClearBytecode[cursor + 2] = (byte)((u >> 8) & 0xFFu);
		StagingClearBytecode[cursor + 3] = (byte)((u >> 16) & 0xFFu);
		StagingClearBytecode[cursor + 4] = (byte)((u >> 24) & 0xFFu);
		StagingClearBytecode[cursor + 5] = 0x01;
		StagingClearByteCount = cursor + 6;
	}
}
