using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Save;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 64 <see cref="SwatchBeatClock"/> and
/// <see cref="SoundTestRegistry"/> (<c>0x0077B950</c>..<c>0x0077BF30</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch64GoldenTests : IDisposable
{
	public GameplayBatch64GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		SystemSave.Reset();
		GameState.Reset();
		CharacterSaveLoad.LoadBuffer = null;
		SwatchBeatClock.Reset();
	}

	[Fact]
	public void Batch64_SwatchBeatAndSoundTest_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("0077BB68.json"))
		{
			ResetAll();
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;

			switch (mode)
			{
				case "beat_reset":
					SwatchBeatClock.BeatOffsetTicks = 12345;
					SwatchBeatClock.AnimationTimer = 3.5f;
					SwatchBeatClock.Reset();
					Assert.Equal(vc.GetProperty("offsetTicks").GetInt32(), SwatchBeatClock.BeatOffsetTicks);
					Assert.Equal(vc.GetProperty("timerBits").GetUInt32(), BitConverter.SingleToUInt32Bits(SwatchBeatClock.AnimationTimer));
					break;

				case "parse_digits":
					byte[] pair = vc.GetProperty("bytes").EnumerateArray().Select(e => e.GetByte()).ToArray();
					Assert.Equal(vc.GetProperty("result").GetInt32(), SwatchBeatClock.ParseTwoDigitAscii(pair));
					break;

				case "parse_timestamp":
					byte[] record = Convert.FromHexString(vc.GetProperty("recordHex").GetString()!);
					Assert.Equal(vc.GetProperty("ticks").GetInt32(), SwatchBeatClock.ParseServerTimestampTicks(record));
					break;

				case "sync_and_beat":
					int[] loc = vc.GetProperty("localTime").EnumerateArray().Select(e => e.GetInt32()).ToArray();
					int[] qry = vc.GetProperty("queryTime").EnumerateArray().Select(e => e.GetInt32()).ToArray();
					byte[] tsBytes = Convert.FromHexString(vc.GetProperty("recordHex").GetString()!);
					SystemSave.Clock = () => new DateTime(2026, 11, 28, loc[0], loc[1], loc[2]);
					SwatchBeatClock.SyncFromServerTimestamp(tsBytes);
					Assert.Equal(vc.GetProperty("offsetTicks").GetInt32(), SwatchBeatClock.BeatOffsetTicks);

					SystemSave.Clock = () => new DateTime(2026, 11, 28, qry[0], qry[1], qry[2]);
					Assert.Equal(vc.GetProperty("beatTicks").GetInt32(), SwatchBeatClock.GetBeatTicks());
					Assert.Equal(vc.GetProperty("swatchBeat").GetInt32(), SwatchBeatClock.GetSwatchBeat());
					break;

				case "seeded_beat":
					int[] sQry = vc.GetProperty("queryTime").EnumerateArray().Select(e => e.GetInt32()).ToArray();
					SwatchBeatClock.BeatOffsetTicks = vc.GetProperty("offsetTicks").GetInt32();
					SystemSave.Clock = () => new DateTime(2026, 11, 28, sQry[0], sQry[1], sQry[2]);
					Assert.Equal(vc.GetProperty("beatTicks").GetInt32(), SwatchBeatClock.GetBeatTicks());
					Assert.Equal(vc.GetProperty("swatchBeat").GetInt32(), SwatchBeatClock.GetSwatchBeat());
					break;

				case "pack_alpha":
					uint packed = SwatchBeatClock.PackAlphaColorBits(vc.GetProperty("alpha").GetSingle());
					Assert.Equal(vc.GetProperty("result").GetUInt32(), packed);
					break;

				case "hud_y":
					GameState.CurrentScene = vc.GetProperty("scene").GetUInt32();
					Assert.Equal(vc.GetProperty("result").GetSingle(), SwatchBeatClock.GetBeatHudOffsetY());
					break;

				case "sound_loc":
					byte[] charBufLoc = new byte[CharacterSave.Length];
					CharacterSaveLoad.LoadBuffer = charBufLoc;
					bool valid = SoundTestRegistry.TryResolveTrackFlagLocation(vc.GetProperty("trackId").GetInt32(), out int offset, out uint mask);
					Assert.Equal(vc.GetProperty("valid").GetBoolean(), valid);
					Assert.Equal(vc.GetProperty("offset").GetInt32(), offset);
					Assert.Equal(vc.GetProperty("mask").GetUInt32(), mask);
					break;

				case "sound_names":
					int tid = vc.GetProperty("trackId").GetInt32();
					Assert.Equal(vc.GetProperty("title").GetString(), SoundTestRegistry.GetTrackTitle(tid));
					Assert.Equal(vc.GetProperty("filename").GetString(), SoundTestRegistry.GetTrackFilename(tid));
					break;

				case "sound_op":
					byte[] charBufOp = new byte[CharacterSave.Length];
					BinaryPrimitives.WriteUInt64LittleEndian(charBufOp.AsSpan(CharacterSave.FlagsOffset), vc.GetProperty("initFlags").GetUInt64());
					CharacterSaveLoad.LoadBuffer = charBufOp;

					string op = vc.GetProperty("op").GetString()!;
					int actualRet = 0;
					switch (op)
					{
						case "unlock_track":
							SoundTestRegistry.UnlockTrack(vc.GetProperty("argInt").GetInt32());
							break;
						case "unlock_area":
							SoundTestRegistry.UnlockAreaSlot(vc.GetProperty("argInt").GetInt32());
							break;
						case "unlock_filename":
							SoundTestRegistry.UnlockTrackByFilename(vc.GetProperty("argStr").GetString()!);
							break;
						case "is_unlocked":
							actualRet = SoundTestRegistry.IsTrackUnlocked(vc.GetProperty("argInt").GetInt32()) ? 1 : 0;
							break;
						case "query_playable":
							actualRet = SoundTestRegistry.QueryTrackPlayable(vc.GetProperty("argInt").GetInt32());
							break;
						default:
							throw new InvalidOperationException($"Unknown op {op}");
					}

					Assert.True(vc.GetProperty("returnVal").GetInt32() == actualRet, $"{label}.returnVal");
					ulong outFlags = BinaryPrimitives.ReadUInt64LittleEndian(charBufOp.AsSpan(CharacterSave.FlagsOffset));
					Assert.True(vc.GetProperty("outFlags").GetUInt64() == outFlags, $"{label}.outFlags expected 0x{vc.GetProperty("outFlags").GetUInt64():X}, got 0x{outFlags:X}");
					break;

				default:
					throw new InvalidOperationException($"Unknown mode {mode}");
			}
		}
	}
}
