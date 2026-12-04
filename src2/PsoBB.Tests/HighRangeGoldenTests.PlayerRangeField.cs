using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerRangeFieldHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerRangeFieldHost
	{
		private readonly ReplayedValues _values = new(machine);
		private uint _debugStackWord = 0x5E5E5E5E;

		private uint Next(uint address) => _values.Next($"call_{address:X8}");

		public void RefreshDebugFields(uint instance) => Machine.Call(0x0064B38C).Ecx(instance).Add();

		public void ShowDebugText(uint id, uint text)
		{
			Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(_debugStackWord).Add();
			_debugStackWord = id;
		}

		public void ShowDebugValue(uint id, uint text, uint value) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(value).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void ApplyClearedFlagState() => Machine.Call(0x0064A428).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseHeldObjects(uint instance) => Machine.Call(0x0064CB44).Ecx(instance).Add();
		public void DestroyRangeBase(uint instance) => Machine.Call(0x0066873C).Ecx(instance).Add();
		public void ConstructRangeBase(uint instance, uint first, uint second) => Machine.Call(0x0066982C).Ecx(instance).Arg(first).Arg(second).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4D98).Arg(instance).Add();

		public uint GetAreaMode()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public uint IsFrameSuspended()
		{
			Machine.Call(0x004F7C84).Add();
			return Next(0x004F7C84);
		}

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

		public uint GetPlayerName(uint player)
		{
			Machine.Call(0x006936B4).Ecx(player).Add();
			return Next(0x006936B4);
		}

		public void CopyWideString(uint destination, uint source) => Machine.Call(0x00857FED).Arg(destination).Arg(source).Add();
		public void ReleaseObject(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public uint IsPlayerRangeFlagged(uint player)
		{
			Machine.Call(0x0068BFA0).Ecx(player).Add();
			return Next(0x0068BFA0);
		}

		public void SetPlayerRangeFlag(uint player) => Machine.Call(0x00688BC0).Ecx(player).Add();
		public void ClearPlayerRangeFlag(uint player) => Machine.Call(0x00688BAC).Ecx(player).Add();
		public void RunPhaseZeroStep(uint instance) => Machine.Call(0x0064C304).Ecx(instance).Add();

		public uint FindPlayerInRange(uint instance, uint radius)
		{
			Machine.Call(0x0064CBB4).Ecx(instance).Arg(radius).Add();
			return Next(0x0064CBB4);
		}

		public uint IsAnnouncementFinished(uint slot)
		{
			Machine.Call(0x00816EEC).Arg(slot).Add();
			return Next(0x00816EEC);
		}

		public uint GetSessionBlock(uint instance)
		{
			Machine.Call(0x0066B5E4).Ecx(instance).Add();
			return Next(0x0066B5E4);
		}

		public void NotifyPlayerReleased(uint player) => Machine.Call(0x00685514).Ecx(player).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return 0;
		}

		public void PlaySound(int sound, uint position, uint first, uint second) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Add();

		public uint LookupText(uint id)
		{
			Machine.Call(0x0073EC50).Arg(id).Add();
			return Next(0x0073EC50);
		}

		public uint GetMessageText(uint id)
		{
			Machine.Call(0x0079317C).Arg(id).Add();
			return Next(0x0079317C);
		}

		public uint CreateTextControl(uint text, uint capacity)
		{
			Machine.Call(0x00735708).Arg(text).Arg(capacity).Add();
			return Next(0x00735708);
		}

		public void SetControlRecord(uint control, uint text, uint first, uint second, int third) =>
			Machine.Call(0x00735DB8).Ecx(control).Arg(text).Arg(first).Arg(second).Arg(third).Add();

		public void FinishControl(uint control) => Machine.Call(0x0073608C).Ecx(control).Add();
		public void PlaceControl(uint control) => Machine.Call(0x00736458).Ecx(control).Add();
		public void ClearTalkPlayer(uint id) => Machine.Call(0x00718048).Arg(id).Add();
		public void CloseTalk() => Machine.Call(0x00717D48).Add();
		public void HideTalkPrompt(uint id) => Machine.Call(0x00717ED8).Arg(id).Add();
		public void SetTalkPlayer(uint id) => Machine.Call(0x00718078).Arg(id).Add();
		public void OpenTalk() => Machine.Call(0x00717D68).Add();
		public void ShowTalkPrompt(uint id) => Machine.Call(0x00717F08).Arg(id).Add();

		public uint CreatePromptWindow(uint instance, uint player)
		{
			Machine.Call(0x0073CD8C).Arg(instance).Arg(player).Add();
			return Next(0x0073CD8C);
		}

		public void LayoutPromptWindow(uint window, uint message, uint text, uint width) => Machine.Call(0x0073CE70).Ecx(window).Arg(message).Arg(text).Arg(width).Add();
		public void LayoutSecondPromptWindow(uint window, uint message, uint text, uint width) => Machine.Call(0x0073D0B0).Ecx(window).Arg(message).Arg(text).Arg(width).Add();
		public void ShowPromptChild(uint window, int value) => Machine.Call(0x0073D148).Ecx(window).Arg(value).Add();
		public void FinishPromptWindow(uint window) => Machine.Call(0x0073D170).Ecx(window).Add();

		public uint CreateListingWindow(uint text, ReadOnlySpan<uint> position)
		{
			Machine.Call(0x00714AB0).Arg(text).Arg(LowRangeCall.Stack).Data(position).Add();
			return Next(0x00714AB0);
		}

		public void AddListingEntry(uint window, uint name, uint index) => Machine.Call(0x00714D34).Ecx(window).Arg(name).Arg(index).Add();
		public void SetListingEntryEnabled(uint window, uint enabled, uint index) => Machine.Call(0x00714D7C).Ecx(window).Arg(enabled).Arg(index).Add();
		public void SetListingEntryColor(uint window, uint color, uint index) => Machine.Call(0x00714DF8).Ecx(window).Arg(color).Arg(index).Add();
		public void PrepareListing(uint value) => Machine.Call(0x00791748).Arg(value).Add();
		public void ShowRangePrompt(uint instance, uint player) => Machine.Call(0x0064CC10).Ecx(instance).Arg(player).Add();

		public uint IsSessionActive()
		{
			Machine.Call(0x0052CF54).Add();
			return Next(0x0052CF54);
		}

		public void SendRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
	}

	[Fact]
	public void PlayerRangeFieldObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064B5E4_player_range_object.json", 26, m =>
		{
			var host = new PlayerRangeFieldHost(m);
			switch (m.Entry)
			{
				case 0x0064B5E4: PlayerRangeFieldObject.ShowDebugReadout(m.Ecx, m, host); break;
				case 0x0064B65C: PlayerRangeFieldObject.InitializeTuningGlobals(m); break;
				case 0x0064B688: Assert.Equal(m.Eax, PlayerRangeFieldObject.CreateArchive(m, host)); break;
				case 0x0064B70C: PlayerRangeFieldObject.ResetFlagState(m, host); break;
				case 0x0064B720: PlayerRangeFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064B744: PlayerRangeFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0064B7AC: Assert.Equal(m.Eax, PlayerRangeFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeFieldStep_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064B948_player_range_step.json", 66, m =>
		{
			var host = new PlayerRangeFieldHost(m);
			PlayerRangeFieldObject.Step(m.Ecx, m, host);
		});

	[Fact]
	public void PlayerRangeFieldPhases_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064BC3C_player_range_phases.json", 83, m =>
		{
			var host = new PlayerRangeFieldHost(m);
			switch (m.Entry)
			{
				case 0x0064BBFC: PlayerRangeFieldObject.DispatchPhase(m.Ecx, m, host); break;
				case 0x0064BC3C: PlayerRangeFieldObject.StepPhaseFour(m.Ecx, m, host); break;
				case 0x0064BC90: PlayerRangeFieldObject.StepPhaseThree(m.Ecx, m, host); break;
				case 0x0064BDF0: PlayerRangeFieldObject.StepPhaseTwo(m.Ecx, m, host); break;
				case 0x0064BEF4: PlayerRangeFieldObject.ClearPlayerHold(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeFieldPhaseOne_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064BF20_player_range_phase_one.json", 130, m =>
			PlayerRangeFieldObject.StepPhaseOne(m.Ecx, m, new PlayerRangeFieldHost(m)));
}
