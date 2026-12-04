using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LobbySwingRiderTestHost(LowRangeVector machine) : RecordingObjectHost(machine), ILobbySwingRiderHost
	{
		private readonly Dictionary<uint, int> _calls = [];

		/// <summary>Applies the memory writes of the generator's stub for <paramref name="ident"/> and returns its next value (the last one repeats; zero when it had none).</summary>
		private uint Finish(uint ident)
		{
			string key = ident.ToString("x8");
			if (Machine.Vector.TryGetProperty("stores", out JsonElement stores) && stores.TryGetProperty(key, out JsonElement writes))
				foreach (JsonElement write in writes.EnumerateArray())
					Machine.WriteUInt32(write[0].GetUInt32(), write[1].GetUInt32());
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty(key, out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_calls.TryGetValue(ident, out int index);
			_calls[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public void ReleasePanelHandle(uint handle) { Machine.Call(0x007127B0).Ecx(handle).Add(); Finish(0x007127B0); }
		public void DestroyMotionObject(uint instance) { Machine.Call(0x006131F4).Ecx(instance).Add(); Finish(0x006131F4); }
		public void ConstructMotionObject(uint instance, uint argument) { Machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add(); Finish(0x006132E4); }

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Finish(function);
		}

		public uint IsDebugDisplayEnabled() { Machine.Call(0x004F7C84).Add(); return Finish(0x004F7C84); }

		public void PlaySound(int sound, uint position, uint first, uint second)
		{
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();
			Finish(0x00814298);
		}

		public void EvaluateObjectTarget(uint instance, int mode) { Machine.Call(0x006946A8).Arg(instance).Arg(mode).Add(); Finish(0x006946A8); }
		public uint GetPlayer(uint slot) { Machine.Call(0x0068D5A8).Arg(slot).Add(); return Finish(0x0068D5A8); }
		public uint GetEntityIndex(uint slot) { Machine.Call(0x007B4D18).Arg(slot).Add(); return Finish(0x007B4D18); }

		public uint TestEntity(uint instance, uint first, uint second, uint third)
		{
			Machine.Call(0x007B647C).Ecx(instance).Arg(first).Arg(second).Arg(third).Add();
			return Finish(0x007B647C);
		}

		public uint HeadingBetween(uint from, uint to) { Machine.Call(0x007A90A8).Arg(from).Arg(to).Add(); return Finish(0x007A90A8); }

		public void RequestPlayerAction(uint player, uint action, uint heading)
		{
			Machine.Call(0x00694430).Ecx(player).Arg(action).Arg(heading).Add();
			Finish(0x00694430);
		}

		public void ReleaseMemory(uint memory) { Machine.Call(0x00857E98).Arg(memory).Add(); Finish(0x00857E98); }

		public void SendCommandRecord(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
			Finish(0x008003E0);
		}

		public uint GetPlayerName(uint player) { Machine.Call(0x006936B4).Ecx(player).Add(); return Finish(0x006936B4); }
		public void CopyWideString(uint destination, uint source) { Machine.Call(0x00857FED).Arg(destination).Arg(source).Add(); Finish(0x00857FED); }
		public uint IsPlayerLockable(uint player) { Machine.Call(0x0068BFA0).Ecx(player).Add(); return Finish(0x0068BFA0); }
		public void LockPlayer(uint player) { Machine.Call(0x00688BC0).Ecx(player).Add(); Finish(0x00688BC0); }
		public void UnlockPlayer(uint player) { Machine.Call(0x00688BAC).Ecx(player).Add(); Finish(0x00688BAC); }
		public uint HasPlayerReadyFlag(uint player) { Machine.Call(0x00689410).Ecx(player).Add(); return Finish(0x00689410); }
		public void ApplyPlayerPosition(uint player) { Machine.Call(0x0069D554).Ecx(player).Add(); Finish(0x0069D554); }
		public uint LoadPanelResource(uint resource) { Machine.Call(0x0073EC50).Arg(resource).Add(); return Finish(0x0073EC50); }

		public uint CreatePanel(uint resource, float x, float y)
		{
			Machine.Call(0x00714AB0).Arg(resource).Arg(LowRangeCall.Stack).Data<float>([x, y]).Add();
			return Finish(0x00714AB0);
		}

		public void SetPanelRowText(uint panel, uint text, uint row) { Machine.Call(0x00714D34).Ecx(panel).Arg(text).Arg(row).Add(); Finish(0x00714D34); }
		public void SetPanelRowMarker(uint panel, uint marked, uint row) { Machine.Call(0x00714D7C).Ecx(panel).Arg(marked).Arg(row).Add(); Finish(0x00714D7C); }
		public void SetPanelRowColor(uint panel, uint color, uint row) { Machine.Call(0x00714DF8).Ecx(panel).Arg(color).Arg(row).Add(); Finish(0x00714DF8); }
		public void PushTransformation(uint matrix) { Machine.Call(0x0082D990).Ecx(matrix).Add(); Finish(0x0082D990); }

		public void TranslateTransformation(uint vector)
		{
			Machine.Call(0x008316B4).Ecx(0u).Edx(vector).Data(vector, 12).Add();
			Finish(0x008316B4);
		}

		public void RotateTransformationY(uint angle) { Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add(); Finish(0x0082D8BC); }

		public void TransformPoint(ReadOnlySpan<uint> point, uint destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(destination).Data(point).Add();
			for (uint k = 0; k < 3; k++)
				Machine.WriteUInt32(destination + 4 * k, Machine.Vector.GetProperty("xform")[(int)k].GetUInt32());
			Finish(0x00830AA0);
		}

		public void PopTransformation() { Machine.Call(0x0082DA80).Add(); Finish(0x0082DA80); }
		public void AddVector(uint destination, uint source) { Machine.Call(0x007A8C04).Arg(destination).Arg(source).Add(); Finish(0x007A8C04); }
		public void FillMemory(uint destination, uint value, uint size) { Machine.Call(0x0086B688).Arg(destination).Arg(value).Arg(size).Add(); Finish(0x0086B688); }
		public void InitializeRiderObject(uint instance) { Machine.Call(0x006751A8).Arg(instance).Add(); Finish(0x006751A8); }
	}

	[Fact]
	public void LobbySwingRiderLifecycle_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0067437C_lobby_swing_rider_lifecycle.json", 23, m =>
		{
			var host = new LobbySwingRiderTestHost(m);
			switch (m.Entry)
			{
				case 0x0067437C: LobbySwingRootSetupObject.ReleasePanel(m.Ecx, m, host); break;
				case 0x0067439C: LobbySwingRootSetupObject.Destroy(m.Ecx, m, host); break;
				case 0x006743EC: LobbySwingRiderPhaseObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00674410: LobbySwingRiderPhaseObject.Destroy(m.Ecx, m, host); break;
				case 0x006750E8: Assert.Equal(m.Eax, LobbySwingRootSetupObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00675008: Assert.Equal(m.Eax, LobbySwingRiderBaseObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void LobbySwingRiderState_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00674460_lobby_swing_rider_state.json", 223, m =>
		{
			var host = new LobbySwingRiderTestHost(m);
			switch (m.Entry)
			{
				case 0x00674460: Assert.Equal(m.Eax, LobbySwingRootSetupObject.IsFinished(m.Ecx, m)); break;
				case 0x00674474: LobbySwingRootSetupObject.CountDown(m.Ecx, m); break;
				case 0x006744A4: LobbySwingRootSetupObject.PlayRideSound(m.Ecx, host); break;
				case 0x006744BC: LobbySwingRootSetupObject.EvaluateTarget(m.Ecx, m, host); break;
				case 0x006744D4: LobbySwingRootSetupObject.MarkMatchingPlayers(m.Ecx, m, host); break;
				case 0x00674564: LobbySwingRootSetupObject.RunStateHandlers(m.Ecx, m, host); break;
				case 0x0067463C: LobbySwingRootSetupObject.FacePlayer(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067468C: LobbySwingSeatTable.ReleaseAll(m, host); break;
				case 0x006748EC: Assert.Equal(m.Eax, LobbySwingSeatTable.GetHead(unchecked((int)m.Vector.GetProperty("index").GetUInt32()), m)); break;
				case 0x006748E8: Assert.Equal(m.Eax, LobbySwingSeatTable.GetHeadFromArgument(m.IntArg(0), m)); break;
				case 0x00674914: LobbySwingSeatTable.SendCommandToSeat(m.Ecx, m.Arg(0), m, host); break;
				case 0x006746BC: LobbySwingSeatTable.Broadcast(m.Arg(0), m, host); break;
				case 0x00674AA0: LobbySwingRootSetupObject.SendPhaseCommand(m.Ecx, m.Arg(0), m, host); break;
				case 0x00674AB4: LobbySwingRootSetupObject.SendCommand(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00674AF4: LobbySwingRootSetupObject.SelectSeat(m.Ecx, m.Arg(0), m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void LobbySwingRiderRoster_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00674B1C_lobby_swing_rider_roster.json", 144, m =>
		{
			var host = new LobbySwingRiderTestHost(m);
			switch (m.Entry)
			{
				case 0x00674B1C: LobbySwingRootSetupObject.RefreshRoster(m.Ecx, m, host); break;
				case 0x00674D00: Assert.Equal(m.Eax, LobbySwingRootSetupObject.IsMarked(m.Ecx, m.Arg(0), m)); break;
				case 0x00674D24: LobbySwingRootSetupObject.UpdatePanel(m.Ecx, m, host); break;
				case 0x00674E6C: LobbySwingRootSetupObject.UpdatePanelHighlight(m.Ecx, m, host); break;
				case 0x00674F18: LobbySwingRootSetupObject.PlaceRiders(m.Ecx, m, host); break;
				case 0x00674FD0: LobbySwingRootSetupObject.ApplyLocalPlayerPosition(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
