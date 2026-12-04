using System.Text.Json;
using PsoBB.Chat;
using PsoBB.Gui;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 31 (<see cref="ChatShortcutTokenQueue"/> and <see cref="DualPanelFlipWidget"/>).
/// </summary>
[Collection("Game state")]
public sealed class ChatShortcutAndFlipWidgetGoldenTests : IDisposable
{
	public ChatShortcutAndFlipWidgetGoldenTests() => ChatShortcutTokenQueue.ResetGlobals();

	public void Dispose() => ChatShortcutTokenQueue.ResetGlobals();

	[Fact]
	public void ChatShortcutTokenParserAndQueueMatchTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("0077CBC0.json").Single();

		foreach (JsonElement kCase in vector.GetProperty("knownCases").EnumerateArray())
		{
			bool actual = ChatShortcutTokenQueue.IsKnownToken(kCase.GetProperty("token").GetString()!);
			Assert.Equal(kCase.GetProperty("expected").GetBoolean(), actual);
		}

		foreach (JsonElement pCase in vector.GetProperty("parseCases").EnumerateArray())
		{
			ChatShortcutTokenQueue.ResetGlobals();
			string text = pCase.GetProperty("text").GetString()!;
			int ret = ChatShortcutTokenQueue.ParseVisibleLengthAndQueueTokens(text);
			Assert.Equal(pCase.GetProperty("ret").GetInt32(), ret);
			Assert.Equal((ushort)pCase.GetProperty("queuedCount").GetInt32(), ChatShortcutTokenQueue.QueuedTokenCount);
			Assert.Equal(pCase.GetProperty("cooldown").GetInt32(), ChatShortcutTokenQueue.CooldownFrames);
			string[] expectedTokens = [.. pCase.GetProperty("queued").EnumerateArray().Select(x => x.GetString()!)];
			Assert.Equal(expectedTokens, ChatShortcutTokenQueue.QueuedTokens[..expectedTokens.Length]);
		}

		ChatShortcutTokenQueue.ResetGlobals();
		ChatShortcutTokenQueue.ParseVisibleLengthAndQueueTokens("{f1} {A} {0}");
		int popRet = ChatShortcutTokenQueue.PopQueuedToken();
		Assert.Equal(vector.GetProperty("popRet").GetInt32(), popRet);
		Assert.Equal((ushort)vector.GetProperty("popCount").GetInt32(), ChatShortcutTokenQueue.QueuedTokenCount);
		Assert.Equal(vector.GetProperty("popCooldown").GetInt32(), ChatShortcutTokenQueue.CooldownFrames);
		string[] expectedAfterPop = [.. vector.GetProperty("popRemaining").EnumerateArray().Select(x => x.GetString()!)];
		Assert.Equal(expectedAfterPop, ChatShortcutTokenQueue.QueuedTokens[..expectedAfterPop.Length]);

		// Batch 33: 0x0077CEC0 DispatchFrontToken across all 46 tokens
		JsonElement b33 = GoldenVectors.Load("00780284.json").Single();
		Assert.Equal(-1, ChatShortcutTokenQueue.DispatchFrontToken());
		PlayerCharacter.Slots[0] = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
		RecordingDispatcher dispatcher = new();
		PlayerCharacter.Slots[0]!.ActionDispatcher = dispatcher;
		foreach (JsonElement tCase in b33.GetProperty("dispatchCases").EnumerateArray())
		{
			ChatShortcutTokenQueue.ResetGlobals();
			ChatShortcutTokenQueue.QueuedTokens[0] = tCase.GetProperty("token").GetString()!;
			ChatShortcutTokenQueue.QueuedTokenCount = 1;
			Assert.Equal(tCase.GetProperty("expected").GetInt32(), ChatShortcutTokenQueue.DispatchFrontToken());
		}
		PlayerCharacter.ResetGlobals();
	}

	private sealed class RecordingDispatcher : ILobbyActionDispatcher
	{
		public short ExecuteSlot(int vtableByteOffset) => unchecked((short)vtableByteOffset);
	}

	[Fact]
	public void DualPanelFlipWidgetMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("0077CBC0.json").Single();

		foreach (JsonElement fCase in vector.GetProperty("flipCases").EnumerateArray())
		{
			DualPanelFlipWidget widget = new()
			{
				TargetSide = (sbyte)fCase.GetProperty("targetSide").GetInt32(),
				Angle = fCase.GetProperty("startAngle").GetInt32(),
			};
			widget.StepAnimation();

			Assert.Equal(fCase.GetProperty("endAngle").GetInt32(), widget.Angle);
			Assert.Equal((byte)fCase.GetProperty("flagA").GetInt32(), widget.PrimaryFrontFlag);
			Assert.Equal((byte)fCase.GetProperty("flagB").GetInt32(), widget.SecondaryFrontFlag);
			Assert.Equal(fCase.GetProperty("pX").GetSingle(), widget.PrimaryPanel.X, 4);
			Assert.Equal(fCase.GetProperty("pY").GetSingle(), widget.PrimaryPanel.Y, 4);
			Assert.Equal(fCase.GetProperty("pZ").GetSingle(), widget.PrimaryPanel.Depth, 4);
			Assert.Equal(fCase.GetProperty("pColor").GetUInt32(), widget.PrimaryPanel.Color);
			Assert.Equal(fCase.GetProperty("sX").GetSingle(), widget.SecondaryPanel.X, 4);
			Assert.Equal(fCase.GetProperty("sY").GetSingle(), widget.SecondaryPanel.Y, 4);
			Assert.Equal(fCase.GetProperty("sZ").GetSingle(), widget.SecondaryPanel.Depth, 4);
			Assert.Equal(fCase.GetProperty("sColor").GetUInt32(), widget.SecondaryPanel.Color);
		}
	}
}
