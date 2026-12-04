using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using PsoBB.Net;
using PsoBB.Text;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden fixtures and protocol round-trip tests for <see cref="GamePacketSenders"/> and the
/// <c>0x007D3470</c> opcode router.
/// </summary>
[Collection("Game state")]
public sealed class GamePacketSendersGoldenTests : IDisposable
{
	public GamePacketSendersGoldenTests()
	{
		GamePacketHandlers.ResetGlobals();
		GamePacketSenders.ResetGlobals();
		WordFilter.ResetGlobals();
	}

	public void Dispose()
	{
		GamePacketHandlers.ResetGlobals();
		GamePacketSenders.ResetGlobals();
		WordFilter.ResetGlobals();
	}

	private static GamePacketHandlers CreateReadyHandlers(List<byte[]> sent) => new()
	{
		HasShipMenuList = true,
		BlockQueryIdA = 0x11223344u,
		BlockQueryIdB = 0x55667788u,
		SendPacket = sent.Add,
	};

	[Fact]
	public void SendBlockQueryA0MatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D35A4.json").Single();
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		GamePacketSenders.SendBlockQueryA0(handlers);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	[Fact]
	public void SendChatMessageMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D3950.json").Single();
		string message = vector.GetProperty("message").GetString()!;
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		GamePacketSenders.SendChatMessage(handlers, 7u, 0x22334455u, message);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	public static IEnumerable<object[]> SendMenuActionVectors() => GoldenVectors.Load("007D3B28.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("entryHex").GetString()!,
			vector.GetProperty("packetHex").GetString()!,
		});

	[Theory]
	[MemberData(nameof(SendMenuActionVectors))]
	public void SendMenuActionMatchesTheMachineCode(string entryHex, string packetHex)
	{
		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		byte[] entry = Convert.FromHexString(entryHex);
		byte[] expected = Convert.FromHexString(packetHex);

		GamePacketSenders.SendMenuAction(handlers, entry, "RoomOne", "Pass");

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	[Fact]
	public void SendLobbyMenuSelectionMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D4068.json").Single();
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		handlers.LobbyMenuEntries.Add(new LobbyMenuRecord(12u, 34u, 56u));

		GamePacketSenders.SendLobbyMenuSelection(handlers, 0);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	[Fact]
	public void SendSelection40MatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D40C4.json").Single();
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		GamePacketSenders.SendSelection40(handlers, 11u, 22u, 33u);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	[Fact]
	public void SendCommandC1MatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D4128.json").Single();
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		GamePacketSenders.SendCommandC1(handlers, "Alpha", "Beta", 1, 2, 3, 4, 5);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	[Fact]
	public void SendCommandC2MatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D7800.json").Single();
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		uint expectedTeamId = vector.GetProperty("lastTeamId").GetUInt32();

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		GamePacketSenders.SendCommandC2(handlers, [0x99887766u, 2u, 3u, 4u, 5u, 6u]);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
		Assert.Equal(expectedTeamId, handlers.LastTeamRequestId);
	}

	[Theory]
	[InlineData("007D7940.json", true)]
	[InlineData("007D7AA4.json", false)]
	public void AlignedUtf16SendersMatchTheMachineCode(string fixtureName, bool c7)
	{
		JsonElement vector = GoldenVectors.Load(fixtureName).Single();
		string text = vector.GetProperty("text").GetString()!;
		byte[] expected = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);

		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		if (c7)
			GamePacketSenders.SendCommandC7(handlers, text);
		else
			GamePacketSenders.SendCommandD9(handlers, text);

		Assert.Single(sent);
		Assert.Equal(expected, sent[0]);
	}

	[Fact]
	public void DispatchCommand8AMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007D7B7C.json").Single();
		byte[] packet = Convert.FromHexString(vector.GetProperty("packetHex").GetString()!);
		int expectedCalls = vector.GetProperty("callbackCalls").GetInt32();

		int calls = 0;
		byte[]? forwarded = null;
		GamePacketHandlers handlers = new() { OnCommand8A = body => { calls++; forwarded = body.ToArray(); } };
		handlers.DispatchCommand8A(packet);

		Assert.Equal(expectedCalls, calls);
		Assert.Equal(packet[8..40], forwarded);
	}

	[Fact]
	public void RemainingSendersAndRouterCoverAllPaths()
	{
		List<byte[]> sent = [];
		GamePacketHandlers handlers = CreateReadyHandlers(sent);
		handlers.ClientVersion = 0x1234;
		handlers.SelectedBlockSubFlag = 0x5A;
		handlers.BlockLabelA = "UserA";
		handlers.BlockLabelB = "PassB";

		GamePacketSenders.SendBlockSelect(handlers, 3);
		GamePacketSenders.SendBlockQueryA1(handlers);
		GamePacketSenders.SendGameListRequest(handlers);
		GamePacketSenders.SendMenuActionWithFlags(handlers, new byte[44], 9, null, null);
		GamePacketSenders.SendTargetPair09(handlers, [10u, 20u]);
		GamePacketSenders.SendSubcommand62(handlers, 77u, [1, 2, 3, 4]);
		GamePacketSenders.SendCommand6F(handlers);
		GamePacketSenders.SendCommand99(handlers);
		GamePacketSenders.SendCommandA2(handlers, 5u);
		GamePacketSenders.SendCommand96(handlers, 1u, 2u);
		GamePacketSenders.SendCommandA9(handlers);
		GamePacketSenders.SendCommandB1(handlers);
		GamePacketSenders.SendCommandC0(handlers);
		GamePacketSenders.SendCommandC3(handlers, [1u, 2u, 3u, 4u, 5u, 6u]);
		GamePacketSenders.SendCommandC6(handlers, new byte[120]);
		GamePacketSenders.SendCommandC8(handlers);
		GamePacketSenders.SendCommandD8(handlers);
		GamePacketSenders.SendCommand89(handlers, 0x44u);
		GamePacketSenders.SendCommand8A(handlers);
		Assert.Equal(19, sent.Count);
		Assert.Equal(3, handlers.SelectedBlockIndex);
		Assert.Equal(0x5A, sent[0][13]);

		List<byte[]> frames = [];
		GamePacketSenders.SendChunkedSubcommand(handlers, 99u, new byte[1400], frames.Add);
		Assert.Equal(2, frames.Count);
		Assert.Equal(GamePacketSenders.ChunkFrameSize, frames[0].Length);
		Assert.Equal(48, frames[1].Length);

		GamePacketSenders.ChatDebugMode = 2;
		int countBefore = sent.Count;
		GamePacketSenders.SendChatMessage(handlers, 1u, 2u, "debug");
		Assert.Equal(0, GamePacketSenders.ChatDebugMode);
		Assert.Equal(countBefore, sent.Count);

		WordFilter.GroupCount = 1;
		WordFilter.Enabled = true;
		WordFilter.PatternGroups = [[" bad "]];
		byte[] blockD8 = new byte[0x11A8];
		BinaryPrimitives.WriteUInt16LittleEndian(blockD8, 0x11A8);
		blockD8[2] = 0xD8;
		Encoding.Unicode.GetBytes("hi bad\0").CopyTo(blockD8, 8);
		Encoding.Unicode.GetBytes("say bad\0").CopyTo(blockD8, 40);
		byte[]? filteredD8 = null;
		handlers.OnFilteredEntryBlock = b => filteredD8 = b.ToArray();
		Assert.Equal(0, handlers.RoutePacket(blockD8));
		Assert.StartsWith("hi !@%", Encoding.Unicode.GetString(filteredD8!, 8, 12));

		byte[] pkt88 = new byte[0xC8];
		BinaryPrimitives.WriteUInt16LittleEndian(pkt88, 0xC8);
		pkt88[2] = 0x88;
		int got88 = 0;
		handlers.OnCommand88 = _ => got88++;
		Assert.Equal(0, handlers.RoutePacket(pkt88));
		Assert.Equal(1, got88);

		byte[] unknown = [8, 0, 0xFE, 0, 0, 0, 0, 0];
		Assert.Equal(1, handlers.RoutePacket(unknown));
		Assert.True(handlers.ProtocolError);
	}
}
