using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Player;
using PsoBB.Scene;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 66 <see cref="MapEventStateRegistry"/> and
/// <see cref="MapRandomSpawnSelector"/> (<c>0x0080C304..0x0080D558</c>, <c>0x0080E744..0x0080E930</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch66GoldenTests : IDisposable
{
	public GameplayBatch66GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		MapEventStateRegistry.ResetGlobals();
		MapRandomSpawnSelector.ResetGlobals();
		ChallengeModeManager.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
		SoundSelection.OperationMode = 0;
	}

	[Fact]
	public void Batch66_MapEventRegistryAndRandomSpawnSelector_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("0080E744.json"))
		{
			ResetAll();
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;

			switch (mode)
			{
				case "sub_event_select":
					MapEventStateRegistry.SelectedSubEventId = vc.GetProperty("initSelected").GetInt32();
					bool claimed = MapEventStateRegistry.TrySelectSubEventId(vc.GetProperty("argId").GetInt32());
					Assert.True(vc.GetProperty("claimed").GetBoolean() == claimed, $"{label}.claimed");
					Assert.True(vc.GetProperty("outSelected").GetInt32() == MapEventStateRegistry.SelectedSubEventId, $"{label}.outSelected");
					break;

				case "area_variant":
					ChallengeModeManager.EpisodeModeFlag = vc.GetProperty("ep").GetInt32();
					MapEventStateRegistry.CurrentAreaId = vc.GetProperty("area").GetInt32();
					SoundSelection.OperationMode = vc.GetProperty("opMode").GetInt32();
					PlayerItemHotbar.LocalMultiplayerFlag = vc.GetProperty("localMulti").GetInt32();
					int bFlg = vc.GetProperty("battle").GetInt32();
					TechniqueStatCalculator.BattleModeFlag = bFlg;
					Assert.True(vc.GetProperty("variant").GetInt32() == MapEventStateRegistry.GetAreaMapVariantIndex(), $"{label}.variant");
					break;

				case "ep_save_restore":
					ChallengeModeManager.EpisodeModeFlag = 2;
					MapEventStateRegistry.SaveEpisodeMode();
					Assert.Equal(vc.GetProperty("savedEp").GetInt32(), MapEventStateRegistry.SavedEpisodeMode);
					ChallengeModeManager.EpisodeModeFlag = 0;
					MapEventStateRegistry.RestoreEpisodeMode();
					Assert.Equal(vc.GetProperty("restoredEp").GetInt32(), ChallengeModeManager.EpisodeModeFlag);
					break;

				case "room_events":
					Assert.Equal(vc.GetProperty("allocOk").GetBoolean(), MapEventStateRegistry.AllocateRoomEventTable(3, 5) is not null);
					Assert.Equal(vc.GetProperty("allocDup").GetBoolean(), MapEventStateRegistry.AllocateRoomEventTable(3, 5) is not null);
					Assert.Equal(vc.GetProperty("allocOob").GetBoolean(), MapEventStateRegistry.AllocateRoomEventTable(18, 5) is not null);

					MapEventStateRegistry.ResetGlobals();
					MapEventStateRegistry.RoomTables[0] = new MapRoomEventTable
					{
						Entries =
						[
							new() { EventId = 10, Flags = 0x0003 },
							new() { EventId = 20, Flags = 0x0002 },
							new() { EventId = 10, Flags = 0x0004 },
							new() { EventId = 30, Flags = 0x0000 },
							new() { EventId = 40, Flags = 0x0001 },
							new() { EventId = 50, Flags = 0x0007 },
							new() { EventId = 10, Flags = 0x0000 },
						],
					};
					MapEventStateRegistry.RoomTables[5] = new MapRoomEventTable
					{
						Entries =
						[
							new() { EventId = 100, Flags = 0x0002 },
							new() { EventId = 200, Flags = 0x0009 },
						],
					};

					Assert.Equal(vc.GetProperty("setOk").GetBoolean(), MapEventStateRegistry.SetRoomEventFlags(0, 10, 0x0008));
					Assert.Equal(vc.GetProperty("setMissingRoom").GetBoolean(), MapEventStateRegistry.SetRoomEventFlags(1, 10, 0x0008));

					ushort[] serialized = new ushort[9];
					int serLen = MapEventStateRegistry.SerializeRoomEventFlags(serialized);
					Assert.Equal(vc.GetProperty("serializedLen").GetInt32(), serLen);
					ushort[] expectedSer = [.. vc.GetProperty("serializedFlags").EnumerateArray().Select(static e => e.GetUInt16())];
					Assert.Equal(expectedSer, serialized);

					MapEventStateRegistry.ClearAllRoomEventFlags();
					ushort[] expectedClrR0 = [.. vc.GetProperty("clearedFlagsR0").EnumerateArray().Select(static e => e.GetUInt16())];
					ushort[] expectedClrR5 = [.. vc.GetProperty("clearedFlagsR5").EnumerateArray().Select(static e => e.GetUInt16())];
					Assert.Equal(expectedClrR0, MapEventStateRegistry.RoomTables[0]!.Entries.Select(static e => e.Flags).ToArray());
					Assert.Equal(expectedClrR5, MapEventStateRegistry.RoomTables[5]!.Entries.Select(static e => e.Flags).ToArray());

					MapEventStateRegistry.DeserializeRoomEventFlags(serialized);
					ushort[] expectedRestR0 = [.. vc.GetProperty("restoredFlagsR0").EnumerateArray().Select(static e => e.GetUInt16())];
					ushort[] expectedRestR5 = [.. vc.GetProperty("restoredFlagsR5").EnumerateArray().Select(static e => e.GetUInt16())];
					Assert.Equal(expectedRestR0, MapEventStateRegistry.RoomTables[0]!.Entries.Select(static e => e.Flags).ToArray());
					Assert.Equal(expectedRestR5, MapEventStateRegistry.RoomTables[5]!.Entries.Select(static e => e.Flags).ToArray());

					MapEventStateRegistry.DifficultyScalar1 = 9.0f;
					MapEventStateRegistry.DifficultyScalar2 = 9.0f;
					MapEventStateRegistry.DifficultyScalar3 = 9.0f;
					MapEventStateRegistry.ResetDifficultyScalars();
					float[] expectedScl = [.. vc.GetProperty("scalars").EnumerateArray().Select(static e => e.GetSingle())];
					Assert.Equal(expectedScl, new[] { MapEventStateRegistry.DifficultyScalar1, MapEventStateRegistry.DifficultyScalar2, MapEventStateRegistry.DifficultyScalar3 });
					break;

				case "wave_preset":
					PrcCipher wPrng = new();
					wPrng.Initialize(vc.GetProperty("seed").GetUInt32());
					MapRandomSpawnSelector.SpawnPrng = wPrng;
					MapRandomSpawnSelector.WavePresets =
					[
						new(0x11110005, 0x11110006, 0x11110007, 0x11110008, 0x11110009, 0xAA05, 0xBB05, 5, 1, 3),
						new(0x2222000A, 0x2222000B, 0x2222000C, 0x2222000D, 0x2222000E, 0xAA0A, 0xBB0A, 10, 4, 8),
						new(0x33330014, 0x33330015, 0x33330016, 0x33330017, 0x33330018, 0xAA14, 0xBB14, 20, 12, 12),
					];
					MapRandomWaveTarget dst = default;
					MapRandomSpawnSelector.ApplyRandomWavePreset(ref dst, vc.GetProperty("key").GetInt16());
					Assert.True(vc.GetProperty("rolledCount").GetInt16() == dst.RolledCount, $"{label}.rolledCount");
					uint[] expWords = [.. vc.GetProperty("words2C").EnumerateArray().Select(static e => e.GetUInt32())];
					Assert.Equal(expWords, new[] { dst.Word2C, dst.Word30, dst.Word34, dst.Word38, dst.Word3C });
					Assert.Equal(vc.GetProperty("word40").GetUInt16(), dst.Word40);
					Assert.Equal(vc.GetProperty("word42").GetUInt16(), dst.Word42);
					break;

				case "room_shuffle":
					PrcCipher sPrng = new();
					sPrng.Initialize(vc.GetProperty("seed").GetUInt32());
					MapRandomSpawnTemplate[] allTemplates = Enumerable.Range(0, 10).Select(static i => new MapRandomSpawnTemplate(
						(uint)(0x100 + i), (uint)(0x200 + i), (uint)(0x300 + i),
						(uint)(0x400 + i), (uint)(0x500 + i), (uint)(0x600 + i),
						(ushort)(0xA0 + i), (ushort)(0xB0 + i))).ToArray();
					MapRandomSpawnSelector.RoomSpawnGroups =
					[
						new(3, allTemplates[..6]),
						new(8, allTemplates[6..]),
					];
					int[] indices = new int[16];
					MapSpawnPermutationState perm = new()
					{
						Prng = sPrng,
						Indices = indices,
						ReadCursor = 99,
						Count = 0,
					};
					MapRandomSpawnSelector.PermutationState = perm;
					MapRandomSpawnSelector.PrepareShuffledRoomSpawns(vc.GetProperty("roomKey").GetInt16());

					Assert.Equal(vc.GetProperty("templateCount").GetInt32(), perm.Count);
					int[] expShuf = [.. vc.GetProperty("shuffledIndices").EnumerateArray().Select(static e => e.GetInt32())];
					Assert.Equal(expShuf, indices[..6]);

					JsonElement expXforms = vc.GetProperty("appliedTransforms");
					for (int step = 0; step < expXforms.GetArrayLength(); step++)
					{
						MapRandomSpawnTransform tx = default;
						MapRandomSpawnSelector.ApplyNextShuffledSpawn(ref tx);
						uint[] expTx = [.. expXforms[step].EnumerateArray().Select(static e => e.GetUInt32())];
						Assert.Equal(expTx, new[] { tx.Word14, tx.Word18, tx.Word1C, tx.Word20, tx.Word24, tx.Word28 });
					}
					break;

				default:
					throw new InvalidOperationException($"Unknown mode {mode}");
			}
		}
	}
}
