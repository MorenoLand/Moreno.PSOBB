using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Net;
using PsoBB.Player;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 25 (<see cref="ChallengeModeManager"/>).
/// </summary>
[Collection("Game state")]
public sealed class ChallengeModeManagerGoldenTests : IDisposable
{
	public ChallengeModeManagerGoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		ChallengeModeManager.ResetGlobals();
		PlayerCharacter.ResetGlobals();
		Scene2TransitionOverlay.DisplayId = 0;
	}

	private static ushort[] ToNullTerminatedUInt16(string text)
	{
		ushort[] result = new ushort[text.Length + 1];
		for (int i = 0; i < text.Length; i++)
			result[i] = text[i];
		return result;
	}

	[Fact]
	public void TimeCodecPopCountAndBoundsMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("004D9558.json").Single();

		foreach (JsonElement vector in root.GetProperty("popCases").EnumerateArray())
			Assert.Equal(vector.GetProperty("bits").GetInt32(), ChallengeModeManager.CountSetBits(vector.GetProperty("value").GetUInt32()));

		foreach (JsonElement vector in root.GetProperty("boundsCases").EnumerateArray())
			Assert.Equal(vector.GetProperty("outOfBounds").GetBoolean(), ChallengeModeManager.IsTimeOutOfBounds(vector.GetProperty("seconds").GetInt32()));

		Assert.Equal(root.GetProperty("encodedFallback").GetUInt32(), ChallengeModeManager.EncodeTimeWithKey(1845, () => 0));
		Assert.Equal(root.GetProperty("encodedZeroArg").GetUInt32(), ChallengeModeManager.TryEncodeChallengeTime(59, () => 0));
		Assert.Equal(root.GetProperty("encodedValidArg").GetUInt32(), ChallengeModeManager.TryEncodeChallengeTime(3600, () => 0));

		foreach (JsonElement vector in root.GetProperty("decodeCases").EnumerateArray())
		{
			uint enc = vector.GetProperty("encoded").GetUInt32();
			Assert.Equal(vector.GetProperty("raw").GetInt32(), ChallengeModeManager.DecodeChallengeTimeRaw(enc));
			Assert.Equal(vector.GetProperty("orZero").GetInt32(), ChallengeModeManager.DecodeChallengeTimeOrZero(enc));
			Assert.Equal(vector.GetProperty("validated").GetInt32(), ChallengeModeManager.DecodeValidatedChallengeTime(enc));
		}
	}

	[Fact]
	public void ObfuscatedNamesAndTimeSplitMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("004D9558.json").Single();

		ushort[] encoded = new ushort[12];
		ChallengeModeManager.EncodeObfuscatedName(encoded, ToNullTerminatedUInt16("PSO_TEAM1"), 12);
		ushort[] expectedEncoded = [.. root.GetProperty("encodedName").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		Assert.Equal(expectedEncoded, encoded);

		ushort[] decoded = new ushort[12];
		ChallengeModeManager.DecodeObfuscatedName(decoded, encoded, 12);
		ushort[] expectedDecoded = [.. root.GetProperty("decodedName").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		Assert.Equal(expectedDecoded, decoded);

		ChallengeModeManager.SetTeamNameRaw(new string('A', 40));
		Assert.Equal(31, ChallengeModeManager.TeamName.Length);

		foreach (JsonElement vector in root.GetProperty("timeSplits").EnumerateArray())
		{
			ChallengeModeManager.SplitPlayTime(vector.GetProperty("totalSeconds").GetInt32(), out int h, out int m, out int s);
			Assert.Equal(vector.GetProperty("hours").GetInt32(), h);
			Assert.Equal(vector.GetProperty("minutes").GetInt32(), m);
			Assert.Equal(vector.GetProperty("seconds").GetInt32(), s);
		}
	}

	[Fact]
	public void EpisodeTablesColorsTeammatesAndStageSelectionMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("004D9558.json").Single();

		foreach (JsonElement vector in root.GetProperty("episodeCases").EnumerateArray())
		{
			ChallengeModeManager.EpisodeModeFlag = vector.GetProperty("epFlag").GetInt32();
			int epArg = vector.GetProperty("epArg").GetInt32();
			Assert.Equal(vector.GetProperty("resolved").GetInt32(), ChallengeModeManager.ResolveEpisodeIndex(epArg));
			Assert.Equal(vector.GetProperty("flagsOffset").GetInt32(), ChallengeModeManager.GetRecordFlagsByteOffset(1000, epArg));
			Assert.Equal(vector.GetProperty("timesOffset").GetInt32(), ChallengeModeManager.GetRecordTimesByteOffset(1000, epArg));
			Assert.Equal(vector.GetProperty("stageCount").GetInt32(), ChallengeModeManager.GetStageCount(epArg));
			Assert.Equal(vector.GetProperty("minSeconds").GetInt32(), ChallengeModeManager.GetMinimumClearTimeSeconds(epArg));
			Assert.Equal(vector.GetProperty("maxSeconds").GetInt32(), ChallengeModeManager.GetMaximumClearTimeSeconds(epArg));
		}

		foreach (JsonElement vector in root.GetProperty("colorCases").EnumerateArray())
		{
			ushort rgb555 = (ushort)vector.GetProperty("rgb555").GetInt32();
			uint argb = ChallengeModeManager.UnpackRgb555ToArgb8888(rgb555);
			Assert.Equal(vector.GetProperty("argb").GetUInt32(), argb);
			Assert.Equal(vector.GetProperty("repacked").GetUInt32(), ChallengeModeManager.PackArgb8888ToRgb555(argb));
		}
		Assert.Equal(root.GetProperty("nullColor").GetUInt32(), ChallengeModeManager.UnpackRgb555ToArgb8888(null));

		ChallengeModeManager.IsEnabled = 1;
		ChallengeModeManager.TeammateRecordCount = 2;
		bool added = ChallengeModeManager.TryAddTeammateRecord(ToNullTerminatedUInt16("PSO_TEAM1"), ToNullTerminatedUInt16("HUmar01"), 12345);
		Assert.Equal(root.GetProperty("teammateAdded").GetBoolean(), added);
		Assert.Equal(root.GetProperty("teammateNewCount").GetInt32(), ChallengeModeManager.TeammateRecordCount);
		ushort[] expectedTeam = [.. root.GetProperty("teammateEncodedTeam").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		ushort[] expectedPlayer = [.. root.GetProperty("teammateEncodedPlayer").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		Assert.Equal(expectedTeam, ChallengeModeManager.TeammateRecords[2].ObfuscatedTeamName);
		Assert.Equal(expectedPlayer, ChallengeModeManager.TeammateRecords[2].ObfuscatedPlayerName);
		Assert.Equal(root.GetProperty("teammateScore").GetInt32(), ChallengeModeManager.TeammateRecords[2].Score);

		PlayerCharacter.Slots[0] = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
		PlayerCharacter.Slots[2] = PlayerCharacter.Create(2, default, 0, new PlayerAnimationSet());
		PlayerCharacter.Slots[3] = PlayerCharacter.Create(3, default, 0, new PlayerAnimationSet());
		Assert.Equal(root.GetProperty("partyCount").GetInt32(), ChallengeModeManager.CountActivePartyPlayers());

		ChallengeModeManager.ActiveStageIndex = 4;
		ChallengeModeManager.TotalElapsedSeconds = 777;
		ChallengeModeManager.StageElapsedSeconds[2] = 30;
		ChallengeModeManager.HasRankTitleColor = 1;
		ChallengeModeManager.RankTitleColorValue = 0x11223344;
		ChallengeModeManager.BeginChallengeTimer();
		Assert.Equal(root.GetProperty("timerStartedAfterBegin").GetInt32(), ChallengeModeManager.TimerStarted);
		Assert.Equal(root.GetProperty("totalElapsed").GetInt32(), ChallengeModeManager.GetTotalElapsedSeconds());
		Assert.Equal(root.GetProperty("stage2Elapsed").GetInt32(), ChallengeModeManager.GetStageElapsedSeconds(2));
		Assert.Equal(root.GetProperty("activeStage").GetInt32(), ChallengeModeManager.GetActiveStageIndex());
		Assert.Equal(root.GetProperty("rankColorFlag").GetInt32(), ChallengeModeManager.GetRankTitleColorFlag());

		List<byte[]> sent = [];
		ChallengeModeManager.EpisodeModeFlag = 0;
		ChallengeModeManager.LeaderClientId = 0;
		ChallengeModeManager.HasNetworkSession = true;
		ChallengeModeManager.PacketHandlers = new GamePacketHandlers { SendPacket = sent.Add };
		ChallengeModeManager.SelectActiveStage(3);
		Assert.Equal(3, ChallengeModeManager.ActiveStageIndex);
		Assert.Single(sent);
		Assert.Equal(12, BinaryPrimitives.ReadUInt16LittleEndian(sent[0]));
		Assert.Equal(0xDF, sent[0][2]);
		Assert.Equal(0x01, sent[0][3]);
		Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(sent[0].AsSpan(8, 4)));
	}
}
