using System.Text.Json;
using PsoBB.Chat;
using PsoBB.Gui;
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
