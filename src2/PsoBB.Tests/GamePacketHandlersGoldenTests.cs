using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using PsoBB.Net;
using PsoBB.Text;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden fixtures and dispatch tests for the server reply packet handlers (<c>0x007C834C</c>
/// through <c>0x007C94AC</c> and guild card staging <c>0x0074EEF0</c>/<c>0x0074EF0C</c>).
/// </summary>
[Collection("Game state")]
public sealed class GamePacketHandlersGoldenTests : IDisposable
{
	public GamePacketHandlersGoldenTests()
	{
		GamePacketHandlers.ResetGlobals();
		WordFilter.ResetGlobals();
	}

	public void Dispose()
	{
		GamePacketHandlers.ResetGlobals();
		WordFilter.ResetGlobals();
	}

	public static IEnumerable<object[]> StageGuildCardVectors() => GoldenVectors.Load("0074EEF0.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("active").GetBoolean(),
			vector.GetProperty("result").GetBoolean(),
			vector.GetProperty("entryHex").GetString()!,
			vector.GetProperty("flagsOut").GetByte(),
			vector.GetProperty("stagedHex").GetString()!,
		});

	[Theory]
	[MemberData(nameof(StageGuildCardVectors))]
	public void StageGuildCardMatchesTheMachineCode(bool active, bool result, string entryHex, byte flagsOut, string stagedHex)
	{
		GamePacketHandlers handlers = new();
		GamePacketHandlers.GuildCardStagingActive = active;
		byte[] entry = Convert.FromHexString(entryHex);

		bool actualResult = handlers.StageGuildCardEntry(entry);

		Assert.Equal(result, actualResult);
		Assert.Equal(flagsOut, handlers.GuildCardStagingFlags);
		Assert.Equal(Convert.FromHexString(stagedHex), handlers.StagedGuildCardEntry);
	}

	[Theory]
	[InlineData("007C8380.json", true)]
	[InlineData("007C92E4.json", false)]
	public void MenuListHandlersMatchTheMachineCode(string fixtureName, bool shipMode)
	{
		JsonElement vector = GoldenVectors.Load(fixtureName).Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		bool expectedShipList = vector.GetProperty("hasShipList").GetBoolean();
		int expectedCount = vector.GetProperty("count").GetInt32();
		byte[] expectedEntries = Convert.FromHexString(vector.GetProperty("entriesHex").GetString()!);
		int expectedCalls = vector.GetProperty("callbackCalls").GetInt32();

		int calls = 0;
		GamePacketHandlers handlers = new();
		if (shipMode)
		{
			handlers.OnShipMenuList = (_, _, _) => calls++;
			handlers.HandleShipMenuList(packet);
		}
		else
		{
			handlers.OnAlternateMenuList = (_, _, _) => calls++;
			handlers.HandleAlternateMenuList(packet);
		}

		Assert.Equal(expectedShipList, handlers.HasShipMenuList);
		Assert.Equal(expectedCount, handlers.MenuEntryCount);
		Assert.Equal(expectedCalls, calls);
		byte[] actual = handlers.MenuEntries.SelectMany(static row => row).ToArray();
		Assert.Equal(expectedEntries, actual);
	}

	[Fact]
	public void HandleGameJoinSyncMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007C85C8.json").Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		bool hasJoinSync = vector.GetProperty("hasJoinSync").GetBoolean();
		uint[] expectedSync = vector.GetProperty("joinSyncData").EnumerateArray().Select(static e => e.GetUInt32()).ToArray();
		int expectedCalls = vector.GetProperty("callbackCalls").GetInt32();

		int calls = 0;
		GamePacketHandlers handlers = new() { OnJoinSync = _ => calls++ };
		handlers.HandleGameJoinSync(packet);

		Assert.Equal(hasJoinSync, handlers.HasJoinSync);
		Assert.Equal(expectedCalls, calls);
		Assert.Equal(expectedSync, GamePacketHandlers.JoinSyncData);
	}

	[Theory]
	[InlineData("007C8700.json", true)]
	[InlineData("007C8E94.json", false)]
	public void TaggedAckRepliesMatchTheMachineCode(string fixtureName, bool chatMode)
	{
		JsonElement vector = GoldenVectors.Load(fixtureName).Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		int expectedSendCalls = vector.GetProperty("sendCalls").GetInt32();
		uint[] expectedHeaderAndTag = vector.GetProperty("sendHeaderAndTag").EnumerateArray().Select(static e => e.GetUInt32()).ToArray();
		string expectedName = vector.GetProperty("sendName").GetString()!;
		int expectedCalls = vector.GetProperty("callbackCalls").GetInt32();

		List<byte[]> sent = [];
		int calls = 0;
		GamePacketHandlers handlers = new() { SendPacket = sent.Add };
		if (chatMode)
		{
			handlers.OnChatMessage = _ => calls++;
			handlers.HandleChatMessageReply(packet);
		}
		else
		{
			handlers.OnTeamInvite = _ => calls++;
			handlers.HandleTeamInviteReply(packet);
		}

		Assert.Equal(expectedCalls, calls);
		Assert.Equal(expectedSendCalls, sent.Count);
		Assert.Equal(24, sent[0].Length);
		Assert.Equal(expectedHeaderAndTag[0], BinaryPrimitives.ReadUInt32LittleEndian(sent[0].AsSpan(0, 4)));
		Assert.Equal(expectedHeaderAndTag[1], BinaryPrimitives.ReadUInt32LittleEndian(sent[0].AsSpan(4, 4)));
		Assert.Equal(expectedName, Encoding.ASCII.GetString(sent[0].AsSpan(8, expectedName.Length)));
	}

	[Fact]
	public void HandleLobbyMenuReplyMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007C89EC.json").Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		int expectedCount = vector.GetProperty("count").GetInt32();
		uint[] flatRecords = vector.GetProperty("records").EnumerateArray().Select(static e => e.GetUInt32()).ToArray();

		GamePacketHandlers handlers = new();
		handlers.HandleLobbyMenuReply(packet);

		Assert.Equal(expectedCount, handlers.LobbyMenuCount);
		Assert.Equal(expectedCount, handlers.LobbyMenuEntries.Count);
		for (int i = 0; i < expectedCount; i++)
		{
			Assert.Equal(flatRecords[i * 3], handlers.LobbyMenuEntries[i].MenuId);
			Assert.Equal(flatRecords[i * 3 + 1], handlers.LobbyMenuEntries[i].ItemId);
			Assert.Equal(flatRecords[i * 3 + 2], handlers.LobbyMenuEntries[i].PlayerCount);
		}
	}

	[Fact]
	public void SendCommand1DAckMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007C8BFC.json").Single();
		int expectedCalls = vector.GetProperty("sendCalls").GetInt32();
		int expectedLen = vector.GetProperty("sendLen").GetInt32();
		byte[] expectedPacket = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = new() { SendPacket = sent.Add };
		handlers.SendCommand1DAck();

		Assert.Equal(expectedCalls, sent.Count);
		Assert.Equal(expectedLen, sent[0].Length);
		Assert.Equal(expectedPacket, sent[0]);
	}

	[Fact]
	public void HandleMemberRecordListMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007C8F94.json").Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		int expectedCount = vector.GetProperty("count").GetInt32();
		byte[] expectedRecords = Convert.FromHexString(vector.GetProperty("recordsHex").GetString()!);
		int expectedCalls = vector.GetProperty("callbackCalls").GetInt32();

		int calls = 0;
		GamePacketHandlers handlers = new() { OnMemberRecordList = (_, _) => calls++ };
		handlers.HandleMemberRecordList(packet);

		Assert.Equal(expectedCount, handlers.MenuEntryCount);
		Assert.Equal(expectedCalls, calls);
		byte[] actual = handlers.MemberRecords.SelectMany(static r => r).ToArray();
		Assert.Equal(expectedRecords, actual);
	}

	[Fact]
	public void HandleTimestampStatusMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007C93E4.json").Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		uint expectedValue = vector.GetProperty("statusTimestampValue").GetUInt32();
		int expectedCalls = vector.GetProperty("callbackCalls").GetInt32();

		int calls = 0;
		GamePacketHandlers handlers = new() { OnTimestampStatus = _ => calls++ };
		handlers.HandleTimestampStatus(packet);

		Assert.Equal(expectedValue, GamePacketHandlers.StatusTimestampValue);
		Assert.Equal(expectedCalls, calls);
	}

	[Fact]
	public void FilteringAndDispatchHelpersWorkTogether()
	{
		WordFilter.GroupCount = 1;
		WordFilter.Enabled = true;
		WordFilter.PatternGroups = [[" bad "]];

		string? filteredReply = null;
		byte[]? errorBody = null;
		uint errorCode = 0;
		byte[]? bannerBody = null;
		byte[]? simpleMail = null;
		int noticeCalls = 0;

		GamePacketHandlers handlers = new()
		{
			OnFilteredTextReply = (_, text) => filteredReply = text,
			OnErrorNotification = (body, code) => { errorBody = body.ToArray(); errorCode = code; },
			OnBannerMessage = body => bannerBody = body.ToArray(),
			OnSimpleMail = pkt => simpleMail = pkt.ToArray(),
			OnTeamMemberChunk = _ => noticeCalls++,
			OnTeamInfo = _ => noticeCalls++,
			OnTeamActionReply = _ => noticeCalls++,
			OnTeamNotice = _ => noticeCalls++,
			OnTeamNoticeAlternate = _ => noticeCalls++,
			OnQuestRankTable = _ => noticeCalls++,
			OnQuestRankLargeTable = _ => noticeCalls++,
			OnGuildCardEntry = _ => noticeCalls++,
			OnGuildMail = _ => noticeCalls++,
			OnTeamStatusReply = _ => noticeCalls++,
		};

		byte[] textPacket = new byte[64];
		Encoding.Unicode.GetBytes("hi bad ok\0").CopyTo(textPacket, 16);
		handlers.DispatchFilteredTextReply(textPacket);
		Assert.Equal("hi !@% ok", filteredReply);

		byte[] errPacket = new byte[0x410];
		BinaryPrimitives.WriteUInt32LittleEndian(errPacket.AsSpan(4, 4), 77u);
		errPacket[16] = 0x5A;
		handlers.DispatchErrorNotification(errPacket);
		Assert.Equal(77u, errorCode);
		Assert.Equal(0x5A, errorBody![0]);

		byte[] bannerPacket = new byte[0x808];
		bannerPacket[8] = 0x42;
		handlers.DispatchCommand1ABanner(bannerPacket);
		Assert.Equal(0x42, bannerBody![0]);

		byte[] mailPacket = new byte[160];
		Encoding.Unicode.GetBytes("say bad\0").CopyTo(mailPacket, 92);
		handlers.DispatchFilteredSimpleMail(mailPacket);
		Assert.Equal("say !@%", Encoding.Unicode.GetString(simpleMail!, 92, 14));

		handlers.HandleGuildCardEntry(new byte[0x130]);
		handlers.DispatchTeamMemberChunk(new byte[0x2510]);
		handlers.DispatchTeamInfo(new byte[0x248]);
		handlers.DispatchTeamActionReply(new byte[0x248]);
		handlers.DispatchTeamNotice(new byte[0x410]);
		handlers.DispatchTeamNoticeAlternate(new byte[0x410]);
		handlers.DispatchQuestRankTable(new byte[0xD28]);
		handlers.DispatchQuestRankLargeTable(new byte[0x2B08]);
		handlers.HandleGuildMailReply(new byte[0x41C]);
		handlers.HandleTeamStatusReply(new byte[0x58]);
		Assert.Equal(10, noticeCalls);

		LobbyWorld world = new();
		byte[] blockMenu = new byte[0xB34];
		BinaryPrimitives.WriteInt32LittleEndian(blockMenu.AsSpan(4, 4), 1);
		Encoding.Unicode.GetBytes("bad ship\0").CopyTo(blockMenu, 52 + GamePacketHandlers.MenuEntryTextOffset);
		handlers.HandleBlockMenuList(blockMenu);
		Assert.Single(handlers.MenuEntries);
		Assert.StartsWith("b@% ship", Encoding.Unicode.GetString(handlers.MenuEntries[0], GamePacketHandlers.MenuEntryTextOffset, 16));

		byte[] varCmd = new byte[0x408];
		BinaryPrimitives.WriteUInt16LittleEndian(varCmd, 8);
		Assert.Equal(0, GamePacketHandlers.ForwardVariableCommand(varCmd, world));
	}
}
