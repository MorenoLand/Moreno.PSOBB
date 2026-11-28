using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Net;
using PsoBB.Player;
using PsoBB.Save;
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

	[Fact]
	public void RecordQueriesAndRankBroadcastsMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("004DA42C.json").Single();
		CharacterSaveLoad.Reset();

		byte[] systemRecord = new byte[CharacterSaveLoad.SystemChunkLength];
		int[] stageSecs = [100, 110, 120, 130, 140, 150, 160, 170, 200];
		for (int i = 0; i < stageSecs.Length; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(systemRecord.AsSpan(10208 + 4 * i, 4), (0x3938u << 16) | (uint)(stageSecs[i] ^ 0x3938));
		BinaryPrimitives.WriteUInt32LittleEndian(systemRecord.AsSpan(10452, 4), (0x3938u << 16) | (uint)(1280 ^ 0x3938));
		BinaryPrimitives.WriteUInt16LittleEndian(systemRecord.AsSpan(0x27DC, 2), 0x4215);
		BinaryPrimitives.WriteInt16LittleEndian(systemRecord.AsSpan(0x2840, 2), -15);
		ushort[] localTitle = new ushort[12];
		ChallengeModeManager.EncodeObfuscatedName(localTitle, ToNullTerminatedUInt16("CHAL_RANK"), 12);
		for (int i = 0; i < 12; i++)
			BinaryPrimitives.WriteUInt16LittleEndian(systemRecord.AsSpan(0x28E8 + i * 2, 2), localTitle[i]);

		byte[] playerRecord = new byte[CharacterSaveLoad.PlayerChunkLength];
		playerRecord[0] = 23;
		CharacterSaveLoad.PlayerRecord = playerRecord;
		CharacterSaveLoad.SystemRecord = systemRecord;

		ChallengeModeManager.EpisodeModeFlag = 0;
		ChallengeModeManager.IsEnabled = 1;
		ChallengeModeManager.EstimatedStartSeconds = 450;

		Assert.Equal(root.GetProperty("stage2Seconds").GetInt32(), ChallengeModeManager.GetRecordedStageSeconds(2, 0xFFFF, -1));
		Assert.Equal(root.GetProperty("totalRecordedSeconds").GetInt32(), ChallengeModeManager.GetTotalRecordedTimeSeconds(0xFFFF, -1));
		Assert.Equal(root.GetProperty("estimatedSeconds").GetInt32(), ChallengeModeManager.GetEstimatedCompletionSeconds());
		Assert.Equal(root.GetProperty("bestEpisodeRankTime").GetInt32(), ChallengeModeManager.GetBestEpisodeRankTime(0xFFFF));
		Assert.Equal(root.GetProperty("playerColorArgb").GetUInt32(), ChallengeModeManager.GetPlayerChallengeColorArgb(0xFFFF));
		Assert.Equal(root.GetProperty("rankPoints").GetInt32(), ChallengeModeManager.GetChallengeRankPoints());
		Assert.Equal(root.GetProperty("remainingSlots").GetInt32(), ChallengeModeManager.GetRemainingInventorySlots());

		ChallengeModeManager.DecodeLocalPlayerChallengeTitle();
		ushort[] expectedLocal = [.. root.GetProperty("decodedLocalTitle").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		Assert.Equal(expectedLocal, ChallengeModeManager.DecodedLocalTitleBuffer);

		List<byte[]> sent = [];
		ChallengeModeManager.LeaderClientId = 0;
		ChallengeModeManager.HasNetworkSession = true;
		ChallengeModeManager.PacketHandlers = new GamePacketHandlers { SendPacket = sent.Add };

		uint color = ChallengeModeManager.SetAndBroadcastTeamTitle(ToNullTerminatedUInt16("PSO_TEAM1"), 0x00123456u);
		Assert.Equal(root.GetProperty("teamTitleColor").GetUInt32(), color);
		ushort[] expectedTeam = [.. root.GetProperty("encodedTeamTitle").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		Assert.Equal(expectedTeam, ChallengeModeManager.EncodedTeamTitleBuffer);
		Assert.Single(sent);
		Assert.Equal(36, BinaryPrimitives.ReadUInt16LittleEndian(sent[0]));
		Assert.Equal(0xDF, sent[0][2]);
		Assert.Equal(0x05, sent[0][3]);

		Assert.Equal(root.GetProperty("rank0Accepted").GetBoolean(), ChallengeModeManager.RegisterRankThreshold(0, 3000, 0x10u));
		Assert.Equal(root.GetProperty("rank1Accepted").GetBoolean(), ChallengeModeManager.RegisterRankThreshold(1, 10000, 0x20u));
		Assert.Equal(root.GetProperty("rank2Rejected").GetBoolean(), !ChallengeModeManager.RegisterRankThreshold(2, 20000, 0x40u));
		Assert.Equal(root.GetProperty("rank0Time").GetInt32(), ChallengeModeManager.RankThresholdTimes[0]);
		Assert.Equal(root.GetProperty("rank1Time").GetInt32(), ChallengeModeManager.RankThresholdTimes[1]);
		Assert.Equal(root.GetProperty("rank1Mask").GetUInt32(), ChallengeModeManager.RankRewardMasks[1]);
		Assert.Equal(3, sent.Count);
		Assert.Equal(20, BinaryPrimitives.ReadUInt16LittleEndian(sent[2]));
		Assert.Equal(0xDF, sent[2][2]);
		Assert.Equal(0x06, sent[2][3]);

		// Batch 31: 0x004D9218 TryRecordStageClearTime
		JsonElement b31 = GoldenVectors.Load("0077CBC0.json").Single();
		byte[] sysRec = new byte[CharacterSaveLoad.SystemChunkLength];
		CharacterSaveLoad.Attach(
			new byte[CharacterSaveLoad.PlayerChunkLength],
			sysRec,
			new byte[CharacterSaveLoad.SaveLength],
			new byte[SystemSave.DefaultPages << SystemSave.PageShift]);
		ChallengeModeManager.ResetGlobals();
		ChallengeModeManager.EpisodeModeFlag = 0;
		ChallengeModeManager.ActiveStageIndex = 2;
		ChallengeModeManager.TeammateRecordCount = 1;
		ChallengeModeManager.EncodeObfuscatedName(ChallengeModeManager.EncodedTeamTitleBuffer, ToNullTerminatedUInt16("TEAM_X"), 12);
		ChallengeModeManager.TeamTitleColor = 0xFF102030u;
		ChallengeModeManager.EncodeObfuscatedName(ChallengeModeManager.TeammateRecords[0].ObfuscatedTeamName, ToNullTerminatedUInt16("TEAM_X"), 12);
		ChallengeModeManager.EncodeObfuscatedName(ChallengeModeManager.TeammateRecords[0].ObfuscatedPlayerName, ToNullTerminatedUInt16("ACE_P1"), 12);
		ChallengeModeManager.TeammateRecords[0].Score = unchecked((int)0xFFF88040u);
		ushort[] savedPreTitle = new ushort[12];
		ChallengeModeManager.EncodeObfuscatedName(savedPreTitle, ToNullTerminatedUInt16("TEAM_X"), 12);
		for (int i = 0; i < 12; i++)
			BinaryPrimitives.WriteUInt16LittleEndian(sysRec.AsSpan(0x28E8 + i * 2, 2), savedPreTitle[i]);

		Assert.True(ChallengeModeManager.TryRecordStageClearTime(500));
		Assert.Equal(500, ChallengeModeManager.GetRecordedStageSeconds(2, 0xFFFF, 0));
		Assert.Equal(b31.GetProperty("rec1Color555").GetUInt16(), BinaryPrimitives.ReadUInt16LittleEndian(sysRec.AsSpan(0x27DC, 2)));
		ushort[] expectedSavedTitle = [.. b31.GetProperty("rec1SavedTitle").EnumerateArray().Select(e => (ushort)e.GetInt32())];
		ushort[] actualSavedTitle = new ushort[12];
		for (int i = 0; i < 12; i++)
			actualSavedTitle[i] = BinaryPrimitives.ReadUInt16LittleEndian(sysRec.AsSpan(0x28E8 + i * 2, 2));
		Assert.Equal(expectedSavedTitle, actualSavedTitle);
		Assert.False(ChallengeModeManager.TryRecordStageClearTime(600));
		Assert.True(ChallengeModeManager.TryRecordStageClearTime(420));
		Assert.Equal(420, ChallengeModeManager.GetRecordedStageSeconds(2, 0xFFFF, 0));

		CharacterSaveLoad.Reset();
	}
}
