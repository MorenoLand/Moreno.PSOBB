using System.Text.Json;
using PsoBB.Data;
using PsoBB.Scene;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 67 procedural room wave generator, room variants,
/// and enemy spawn buffer commitment (<c>0x0080BF30..0x0080C2DC</c>, <c>0x0080E008</c>,
/// <c>0x0080EE4C</c>, <c>0x00810030..0x008123E4</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch67GoldenTests : IDisposable
{
	public GameplayBatch67GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		MapEventStateRegistry.ResetGlobals();
		MapRandomSpawnSelector.ResetGlobals();
		MapRoomWaveGenerator.ResetGlobals();
	}

	[Fact]
	public void Batch67_MapRoomWaveGeneratorAndVariants_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("0080E008.json"))
		{
			ResetAll();
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;

			switch (mode)
			{
				case "variants_and_lookups":
					MapEventStateRegistry.RoomVariants[2] = new MapRoomVariantInfo
					{
						PrimaryId = 5,
						SecondaryId = 11,
						TertiaryId = 22,
					};
					for (int i = 0; i < 18; i++)
					{
						MapRoomWaveGenerator.RoomObjectCounts[i] = 100 + i;
						MapRoomWaveGenerator.RoomEnemyCounts[i] = 200 + i;
					}

					Assert.Equal(vc.GetProperty("primary2").GetInt32(), MapEventStateRegistry.GetRoomVariantPrimaryId(2));
					Assert.Equal(vc.GetProperty("primaryOob").GetInt32(), MapEventStateRegistry.GetRoomVariantPrimaryId(18));
					Assert.Equal(vc.GetProperty("secondary2").GetInt32(), MapEventStateRegistry.GetRoomVariantSecondaryId(2));
					MapEventStateRegistry.SetRoomVariantSecondaryId(2, 777);
					Assert.Equal(vc.GetProperty("updatedSecondary2").GetInt32(), MapEventStateRegistry.GetRoomVariantSecondaryId(2));
					Assert.Equal(vc.GetProperty("roomObj4").GetInt32(), MapRoomWaveGenerator.GetRoomObjectCount(4));
					Assert.Equal(vc.GetProperty("roomEnm4").GetInt32(), MapRoomWaveGenerator.GetRoomEnemyCount(4));
					Assert.Equal(vc.GetProperty("subCount_1_66").GetInt32(), MapRoomWaveGenerator.LookupVariantEnemySubCount(1, 66));
					Assert.Equal(vc.GetProperty("subCount_6_132").GetInt32(), MapRoomWaveGenerator.LookupVariantEnemySubCount(6, 132));
					Assert.Equal(vc.GetProperty("subCount_1_65").GetInt32(), MapRoomWaveGenerator.LookupVariantEnemySubCount(1, 65));
					Assert.Equal(vc.GetProperty("objWeight_1_1").GetInt32(), MapRoomWaveGenerator.LookupVariantObjectSpawnWeight(1, 1));
					break;

				case "assign_and_commit":
					MapRoomWaveGenerator.NextEntityHandleIndex = 5;
					MapRoomWaveGenerator.NextSpawnInstanceIndex = 20;
					MapRoomWaveGenerator.RoomEnemyCounts[0] = 10;
					MapEnemySpawnRecord[] committed = new MapEnemySpawnRecord[MapRoomWaveGenerator.MaxCommittedEnemies];
					MapRoomWaveGenerator.CommittedEnemyBuffer = committed;

					MapEnemySpawnRecord[] batch =
					[
						new MapEnemySpawnRecord { EnemyTypeId = 66, SubEntityCount = 0 },
						new MapEnemySpawnRecord { EnemyTypeId = 65, SubEntityCount = 3 },
						new MapEnemySpawnRecord { EnemyTypeId = 64, SubEntityCount = 0 },
					];
					MapRoomWaveGenerator.AssignEnemySpawnIdsAndSubCounts(batch, 3, 1);

					Assert.Equal(vc.GetProperty("nextHandle").GetInt32(), MapRoomWaveGenerator.NextEntityHandleIndex);
					Assert.Equal(vc.GetProperty("nextInst").GetInt32(), MapRoomWaveGenerator.NextSpawnInstanceIndex);

					JsonElement expRecs = vc.GetProperty("records");
					for (int i = 0; i < 3; i++)
					{
						Assert.Equal(expRecs[i][0].GetUInt16(), batch[i].EnemyTypeId);
						Assert.Equal(expRecs[i][2].GetUInt16(), batch[i].InstanceId);
						Assert.Equal(expRecs[i][3].GetInt16(), batch[i].SubEntityCount);
						Assert.Equal(expRecs[i][5].GetUInt16(), batch[i].EntityHandle);
					}

					bool cOk = MapRoomWaveGenerator.CommitRoomEnemySpawns(2, batch, 3 * MapRoomWaveGenerator.EnemyRecordSize);
					Assert.Equal(vc.GetProperty("commitOk").GetBoolean(), cOk);
					Assert.Equal(vc.GetProperty("totalCommitted").GetInt32(), MapRoomWaveGenerator.GetTotalCommittedEnemyCount());
					Assert.Equal(vc.GetProperty("room2Count").GetInt32(), MapRoomWaveGenerator.RoomEnemyCounts[2]);

					bool cOverflow = MapRoomWaveGenerator.CommitRoomEnemySpawns(3, batch, 1440 * MapRoomWaveGenerator.EnemyRecordSize);
					Assert.Equal(vc.GetProperty("commitOverflowOk").GetBoolean(), cOverflow);
					break;

				case "generate_room":
					MapEventStateRegistry.RoomVariants[2] = new MapRoomVariantInfo
					{
						PrimaryId = 5,
						SecondaryId = 11,
						TertiaryId = 22,
					};
					PrcCipher prng = new();
					prng.Initialize(vc.GetProperty("seed").GetUInt32());
					MapRandomSpawnSelector.SpawnPrng = prng;
					MapRoomWaveGenerator.CommittedEnemyBuffer = new MapEnemySpawnRecord[MapRoomWaveGenerator.MaxCommittedEnemies];

					MapRandomSpawnTemplate[] templates = Enumerable.Range(0, 8).Select(static i => new MapRandomSpawnTemplate(
						(uint)(0x1000 + i), (uint)(0x2000 + i), (uint)(0x3000 + i),
						(uint)(0x4000 + i), (uint)(0x5000 + i), (uint)(0x6000 + i),
						1, 2)).ToArray();

					MapRandomSpawnSelector.RoomSpawnGroups =
					[
						new(3, templates[..5]),
						new(8, templates[5..]),
					];
					MapRandomSpawnSelector.PermutationState = new MapSpawnPermutationState
					{
						Prng = prng,
						Indices = new int[16],
					};
					MapRandomSpawnSelector.WavePresets =
					[
						new(0x1111, 0x1112, 0x1113, 0x1114, 0x1115, 0xA05, 0xB05, 5, 2, 4),
						new(0x2221, 0x2222, 0x2223, 0x2224, 0x2225, 0xA0A, 0xB0A, 10, 1, 3),
					];
					MapRoomWaveGenerator.WeightedSpawnPool =
					[
						new(0, 5, 3),
						new(2, 10, 7),
						new(3, 5, 0),
					];
					MapRoomWaveGenerator.ActiveRoomScript = new MapRandomRoomScript
					{
						Groups =
						[
							new(100, 1, 2, 3, 1, 5, 15, 2, 4, 7, 0x10),
							new(200, 4, 5, 8, 0, 10, 10, 1, 1, 1, 0x20),
						],
						ClearTailBytes = [0xDE, 0xAD, 0xBE, 0xEF],
					};

					MapRoomWaveGenerator.GenerateRoomWavesAndSpawns(vc.GetProperty("roomIndex").GetInt32());

					Assert.Equal(vc.GetProperty("eventCount").GetInt32(), MapRoomWaveGenerator.StagingEventCount);
					Assert.Equal(vc.GetProperty("bytecodeLen").GetInt32(), MapRoomWaveGenerator.StagingClearByteCount);
					Assert.Equal(vc.GetProperty("enemyCount").GetInt32(), MapRoomWaveGenerator.GetRoomEnemyCount(2));
					Assert.Equal(vc.GetProperty("roomTableAllocated").GetBoolean(), MapEventStateRegistry.RoomTables[2] is not null);
					Assert.Equal(vc.GetProperty("nextHandle").GetInt32(), MapRoomWaveGenerator.NextEntityHandleIndex);
					Assert.Equal(vc.GetProperty("nextInst").GetInt32(), MapRoomWaveGenerator.NextSpawnInstanceIndex);

					JsonElement expEvs = vc.GetProperty("events");
					for (int i = 0; i < MapRoomWaveGenerator.StagingEventCount; i++)
					{
						MapEvent actual = MapRoomWaveGenerator.StagingEvents[i];
						JsonElement ee = expEvs[i];
						Assert.True(ee[0].GetUInt32() == actual.EventId, $"{label}.ev[{i}].id expected {ee[0].GetUInt32()}, got {actual.EventId}");
						Assert.True(ee[1].GetUInt16() == actual.Flags, $"{label}.ev[{i}].flags");
						Assert.True(ee[2].GetUInt16() == actual.Reserved, $"{label}.ev[{i}].res");
						Assert.True(ee[3].GetUInt16() == actual.Section, $"{label}.ev[{i}].sec");
						Assert.True(ee[4].GetUInt16() == actual.WaveNumber, $"{label}.ev[{i}].wave");
						Assert.True(ee[5].GetUInt32() == actual.Delay, $"{label}.ev[{i}].delay expected {ee[5].GetUInt32()}, got {actual.Delay}");
						Assert.True(ee[6].GetUInt32() == actual.ClearEventsIndex, $"{label}.ev[{i}].off10 expected {ee[6].GetUInt32()}, got {actual.ClearEventsIndex}");
					}

					JsonElement expEnms = vc.GetProperty("enemies");
					for (int i = 0; i < expEnms.GetArrayLength(); i++)
					{
						MapEnemySpawnRecord actual = MapRoomWaveGenerator.StagingEnemies[i];
						JsonElement e = expEnms[i];
						Assert.True(e[0].GetUInt16() == actual.EnemyTypeId, $"{label}.enm[{i}].id");
						Assert.True(e[1].GetUInt16() == actual.InstanceId, $"{label}.enm[{i}].inst");
						Assert.True(e[2].GetInt16() == actual.SubEntityCount, $"{label}.enm[{i}].subc");
						Assert.True(e[3].GetUInt16() == actual.EntityHandle, $"{label}.enm[{i}].hdl");
						Assert.True(e[4].GetUInt16() == actual.RoomKey, $"{label}.enm[{i}].rkey");
						Assert.True(e[5].GetUInt16() == actual.SubWaveIndex, $"{label}.enm[{i}].sw");
						Assert.True(e[6].GetUInt32() == actual.Transform.Word14, $"{label}.enm[{i}].w14");
					}

					Assert.Equal(vc.GetProperty("bytecodeHex").GetString(), Convert.ToHexStringLower(MapRoomWaveGenerator.StagingClearBytecode.AsSpan(0, MapRoomWaveGenerator.StagingClearByteCount)));
					break;

				default:
					throw new InvalidOperationException($"Unknown mode {mode}");
			}
		}
	}
}
