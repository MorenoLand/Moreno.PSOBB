using System;
using PsoBB.Game;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerRangeFieldUpdateTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerRangeFieldUpdateHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint address) => _values.Next($"call_{address:X8}");

		public void ReleaseObject(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public uint FindPlayerWithin(uint instance, uint radius)
		{
			Machine.Call(0x0064CBB4).Ecx(instance).Arg(radius).Add();
			return Next(0x0064CBB4);
		}

		public void ClearPlayerHold(uint instance, uint slot) => Machine.Call(0x0064BEF4).Ecx(instance).Arg(slot).Add();

		public void MarkPlayer(uint instance, uint slot) => Machine.Call(0x0064CC10).Ecx(instance).Arg(slot).Add();

		public uint GetPlayer(uint index)
		{
			Machine.Call(0x0068D5A8).Arg(index).Add();
			return Next(0x0068D5A8);
		}

		public float GetDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		public uint IsSessionActive()
		{
			Machine.Call(0x0052CF54).Add();
			return Next(0x0052CF54);
		}

		public uint GetCurrentScene()
		{
			Machine.Call(0x007A61A4).Add();
			return Next(0x007A61A4);
		}

		public void SendRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public uint IsPromptSuppressed(uint instance)
		{
			Machine.Call(0x0066C254).Ecx(instance).Add();
			return Next(0x0066C254);
		}

		public void FocusTalkPlayer(uint instance, uint slot) => Machine.Call(0x0066C268).Ecx(instance).Arg(slot).Add();

		public void ReleaseWindows(uint instance) => Machine.Call(0x0066C2AC).Ecx(instance).Add();

		public uint ShouldCancel(uint instance)
		{
			Machine.Call(0x0066C340).Ecx(instance).Add();
			return Next(0x0066C340);
		}

		public uint CreatePromptWindow(uint instance, uint player)
		{
			Machine.Call(0x0073CD8C).Arg(instance).Arg(player).Add();
			return Next(0x0073CD8C);
		}

		public uint GetMessageText(uint id)
		{
			Machine.Call(0x0079317C).Arg(id).Add();
			return Next(0x0079317C);
		}

		public uint LookupText(uint id)
		{
			Machine.Call(0x0073EC50).Arg(id).Add();
			return Next(0x0073EC50);
		}

		public void LayoutPromptWindow(uint window, uint message, uint text, uint width) => Machine.Call(0x0073CE70).Ecx(window).Arg(message).Arg(text).Arg(width).Add();

		public void LayoutSecondPromptWindow(uint window, uint message, uint text, uint width) => Machine.Call(0x0073D0B0).Ecx(window).Arg(message).Arg(text).Arg(width).Add();

		public void ShowPromptChild(uint window, int value) => Machine.Call(0x0073D148).Ecx(window).Arg(value).Add();

		public void FinishPromptWindow(uint window) => Machine.Call(0x0073D170).Ecx(window).Add();

		public void OpenTalk() => Machine.Call(0x00717D68).Add();

		public void ShowTalkPrompt(uint id) => Machine.Call(0x00717F08).Arg(id).Add();

		public uint IsPromptFlagFour(uint window)
		{
			Machine.Call(0x0073D114).Ecx(window).Add();
			return Next(0x0073D114);
		}

		public uint IsPromptFlagTwo(uint window)
		{
			Machine.Call(0x0073CE50).Ecx(window).Add();
			return Next(0x0073CE50);
		}

		public uint GetPromptResult(uint window)
		{
			Machine.Call(0x0073D134).Ecx(window).Add();
			return Next(0x0073D134);
		}

		public uint CreateListingWindow(uint text, ReadOnlySpan<uint> position)
		{
			Machine.Call(0x00714AB0).Arg(text).Arg(LowRangeCall.Stack).Data(position).Add();
			return Next(0x00714AB0);
		}

		public void AddListingEntry(uint window, uint name, uint index) => Machine.Call(0x00714D34).Ecx(window).Arg(name).Arg(index).Add();

		public void SetListingEntryEnabled(uint window, uint enabled, uint index) => Machine.Call(0x00714D7C).Ecx(window).Arg(enabled).Arg(index).Add();

		public void SetListingEntryColor(uint window, uint color, uint index) => Machine.Call(0x00714DF8).Ecx(window).Arg(color).Arg(index).Add();

		public void PrepareListing(uint value) => Machine.Call(0x00791748).Arg(value).Add();
	}

	[Xunit.Fact]
	public void PlayerRangeFieldUpdateBasic_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066B9E0_player_range_update_basic.json", 45, m =>
			PlayerRangeFieldUpdate.Update(m.Ecx, m, new PlayerRangeFieldUpdateTestHost(m)));

	[Xunit.Fact]
	public void PlayerRangeFieldUpdateStateOne_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066B9E0_player_range_update_one.json", 91, m =>
			PlayerRangeFieldUpdate.Update(m.Ecx, m, new PlayerRangeFieldUpdateTestHost(m)));

	[Xunit.Fact]
	public void PlayerRangeFieldUpdateStateTwo_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066B9E0_player_range_update_two.json", 96, m =>
			PlayerRangeFieldUpdate.Update(m.Ecx, m, new PlayerRangeFieldUpdateTestHost(m)));
}
