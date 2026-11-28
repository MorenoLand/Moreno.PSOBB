using System.Text.Json;
using PsoBB.Gui;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 28 (<see cref="ChatHudState"/>).
/// </summary>
[Collection("Game state")]
public sealed class ChatHudStateGoldenTests : IDisposable
{
	public ChatHudStateGoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		ChatHudState.ResetGlobals();
		PlayerCharacter.ResetGlobals();
	}

	[Fact]
	public void ChatHudOperationsMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("00720D94.json").Single();

		PlayerCharacter p1 = PlayerCharacter.Create(1, default, 0, new PlayerAnimationSet());
		p1.ActionId = 1;
		PlayerCharacter p3 = PlayerCharacter.Create(3, default, 0, new PlayerAnimationSet());
		p3.ActionId = 3;
		PlayerCharacter.Slots[1] = p1;
		PlayerCharacter.Slots[3] = p3;

		ChatHudState hud = new();
		foreach (JsonElement vector in root.GetProperty("nameplateCases").EnumerateArray())
		{
			ushort slot = (ushort)vector.GetProperty("slot").GetInt32();
			Assert.Equal(vector.GetProperty("color").GetUInt32(), hud.UpdatePartyNameplateColor(slot));
		}

		hud.ChatHistoryCursor = 29;
		Assert.Equal(29, hud.AdvanceChatLogWriteIndex());
		Assert.Equal(root.GetProperty("cursorAfterWrap").GetInt32(), hud.ChatHistoryCursor);
		Assert.Equal((byte)root.GetProperty("headByteAfterWrap").GetInt32(), ChatHudState.ChatLogHeadIndex);

		ChatHudState.ChatLogHistory[5] = "Hello";
		ChatHudState.ClearChatLogHistory();
		Assert.Equal(string.Empty, ChatHudState.ChatLogHistory[5]);

		hud.ApplyDialogModeTransition(1);
		byte[] expectedD1 = [.. root.GetProperty("dialogAfterMode1").EnumerateArray().Select(e => (byte)e.GetInt32())];
		Assert.Equal(expectedD1, new[] { hud.DialogMode, hud.DialogFlags });
		hud.ApplyDialogModeTransition(2);
		byte[] expectedD2 = [.. root.GetProperty("dialogAfterMode2").EnumerateArray().Select(e => (byte)e.GetInt32())];
		Assert.Equal(expectedD2, new[] { hud.DialogMode, hud.DialogFlags });

		for (int i = 0; i < 4; i++)
			hud.VisibilityWidgets[i] = new HudChildWidget { Flags = 4 };
		Assert.Equal(root.GetProperty("visAllOk").GetBoolean(), hud.AreAllChildWidgetsVisible());
		hud.VisibilityWidgets[2]!.Flags = 0;
		Assert.Equal(root.GetProperty("visOneOff").GetBoolean(), hud.AreAllChildWidgetsVisible());

		HudChildWidget[] actionWidgets = new HudChildWidget[5];
		Dictionary<HudChildWidget, int> ids = new();
		for (int i = 0; i < 5; i++)
		{
			actionWidgets[i] = new HudChildWidget { Title = i == 0 ? "Status" : "" };
			hud.ActionWidgets[i] = actionWidgets[i];
			ids[actionWidgets[i]] = i;
		}
		actionWidgets[0].Flags = 0x18;
		Assert.True(hud.MatchesActiveWindowTitle("Status"));
		Assert.Equal(0x10, hud.GetPrimaryWindowFlagBit4());

		List<int[]> calls = [];
		hud.DispatchChildWidgetActions([1, 5, 5, 0xFE, 3, 7], (w, arg) => calls.Add([ids[w!], arg]));
		int[][] expectedCalls = [.. root.GetProperty("dispatchCalls").EnumerateArray().Select(e => new[] { e[0].GetInt32(), e[1].GetInt32() })];
		Assert.Equal(expectedCalls, calls);

		Assert.Equal(root.GetProperty("rowHeight21").GetInt32(), ChatHudState.GetSelectionRowHeight(21));
		Assert.Equal(root.GetProperty("rowHeight10").GetInt32(), ChatHudState.GetSelectionRowHeight(10));

		hud.BannerFlags = 0x10;
		hud.PrimaryChoiceId = -1;
		hud.SecondaryChoiceId = 2;
		hud.PrimaryBannerValue = 111;
		hud.SecondaryBannerValue = 222;
		hud.RefreshSelectionBanner();
		Assert.Equal(root.GetProperty("bannerValue").GetInt32(), hud.ActiveBannerValue);
		Assert.Equal(root.GetProperty("bannerActiveId").GetInt32(), hud.ActiveChoiceId);
		Assert.Equal((byte)root.GetProperty("bannerFlags").GetInt32(), hud.BannerFlags);

		HudChildWidget b0 = new();
		HudChildWidget b1 = new();
		hud.BadgeWidgets.Add(b0);
		hud.BadgeWidgets.Add(b1);
		hud.AnchorX = 100.0f;
		hud.AnchorY = 50.0f;
		hud.BadgeIndices[0] = 1;
		hud.BadgeIndices[1] = -1;
		hud.BadgeIndices[2] = 0;
		hud.AlignBadgeWidgets();
		float[] expW0 = [.. root.GetProperty("alignedW0").EnumerateArray().Select(e => e.GetSingle())];
		float[] expW1 = [.. root.GetProperty("alignedW1").EnumerateArray().Select(e => e.GetSingle())];
		Assert.Equal((expW0[0], expW0[1]), (b0.X, b0.Y));
		Assert.Equal((expW1[0], expW1[1]), (b1.X, b1.Y));

		hud.SetBadgeBounds(1, 2, 30, 40);
		hud.SetBadgeOrigin(5, 6);
		Assert.Equal((1, 2, 30, 40, 5, 6), (hud.BadgeX, hud.BadgeY, hud.BadgeWidth, hud.BadgeHeight, hud.BadgeOriginX, hud.BadgeOriginY));

		List<int> sounds = [];
		hud.SelectionFlags = 0;
		hud.SelectionUpperExclusive = 5;
		hud.SelectionLowerInclusive = 1;
		hud.SelectionIndex = 4;
		hud.StepSelectionNext(sounds.Add);
		Assert.Equal((byte)root.GetProperty("stepNextWrapped").GetInt32(), hud.SelectionIndex);

		hud.SelectionFlags = 1;
		hud.StepSelectionPrevious(sounds.Add);
		Assert.Equal((byte)root.GetProperty("stepPrevClamped").GetInt32(), hud.SelectionIndex);
		Assert.Equal([UiSounds.Select, UiSounds.Select], sounds);
	}
}
