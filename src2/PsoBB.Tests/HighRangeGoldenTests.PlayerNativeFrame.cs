using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerNativeFrameTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerObjectNativeFrameHost, INativeObjectHost
	{
		private readonly Dictionary<uint, int> _used = [];

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		/// <summary>Applies the dword writes the vector's stub for <paramref name="ident"/> made before it returned.</summary>
		private void Stores(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("stores", out JsonElement stores) || !stores.TryGetProperty($"{ident:X8}", out JsonElement pairs))
				return;
			foreach (JsonElement pair in pairs.EnumerateArray())
				Machine.WriteUInt32(pair[0].GetUInt32(), pair[1].GetUInt32());
		}

		private void Thiscall(uint ident, uint instance) => Machine.Call(ident).Ecx(instance).Add();

		private uint ThiscallRet(uint ident, uint instance)
		{
			Machine.Call(ident).Ecx(instance).Add();
			return Ret(ident);
		}

		private uint CdeclRet(uint ident)
		{
			Machine.Call(ident).Add();
			return Ret(ident);
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Ret(0x005CABA4);
		}

		public void DeleteObjectVirtual(uint instance, uint function) => Machine.Call(function).Ecx(instance).Arg(1u).Add();
		public void UpdateObjectVirtual(uint instance, uint function) => Thiscall(function, instance);

		public void ConstructPlayerObject(uint instance, uint parent, uint index, uint recordHead, uint recordTail) =>
			Machine.Call(0x006862E8).Ecx(instance).Arg(parent).Arg(index).Arg(recordHead).Arg(recordTail).Add();

		public void NotifyPlayerSlotChanged(uint slot)
		{
			Machine.Call(0x00718108).Arg(slot).Add();
			Stores(0x00718108);
		}

		public void ResetEntityBaseState(uint instance) => Thiscall(0x007BA40C, instance);
		public void ClearAttachedRecord(uint instance) => Thiscall(0x007B4C1C, instance);
		public void ResetEntityTransformState(uint instance) => Thiscall(0x007A9FC4, instance);
		public void ResetEntityMotionState(uint instance) => Thiscall(0x00770A68, instance);
		public void UpdatePlayerModeState(uint instance) => Thiscall(0x00687684, instance);
		public uint IsOperationModeCategory13Active() => CdeclRet(0x00688B34);
		public void EvaluateLockBanState(uint instance) => Thiscall(0x00688B44, instance);
		public void RefreshPlayerSubObjects(uint instance) => Thiscall(0x00688CC4, instance);
		public void UpdateLinkedObject(uint instance) => Thiscall(0x00688D18, instance);
		public void ClearPlayerCounters(uint instance) => Thiscall(0x00688D28, instance);
		public void UpdatePlayerGameplayState(uint instance) => Thiscall(0x00688D60, instance);
		public void SendPlayerMessage31(uint instance) => Thiscall(0x00688F70, instance);
		public void SendPlayerMessage32(uint instance) => Thiscall(0x00688FA0, instance);
		public void ResetPlayerTargeting(uint instance) => Thiscall(0x00688FD0, instance);
		public uint HasPlayerStatusBit(uint instance) => ThiscallRet(0x00695388, instance);
		public void RefreshPlayerClassTables(uint instance) => Thiscall(0x00695420, instance);
		public void PublishPlayerPosition(uint instance) => Thiscall(0x0069D554, instance);

		public uint GetModePositionRecord(uint instance)
		{
			Machine.Call(0x006AC7A4).Arg(instance).Add();
			return Ret(0x006AC7A4);
		}

		public uint GetModeMessageValue(uint instance)
		{
			Machine.Call(0x006AC7C4).Arg(instance).Add();
			return Ret(0x006AC7C4);
		}

		public void SendPositionNotice(uint id, uint position, uint value) =>
			Machine.Call(0x00688EF1).Ecx(value).Edx(position).Arg(id).Data(position, 12).Add();

		public void SelectFieldMusicZone(uint zone) => Machine.Call(0x006427E8).Arg(zone).Add();

		public void ConstructPlayerEffectObject(uint instance, uint parent, uint player) =>
			Machine.Call(0x006CECB4).Ecx(instance).Arg(parent).Arg(player).Add();

		public void ConstructPlayerMarkerObject(uint instance, uint parent, uint id) =>
			Machine.Call(0x00698588).Ecx(instance).Arg(parent).Arg(id).Add();

		public void ResetScrollRecord(uint record) => Thiscall(0x006A2EBC, record);
		public void ResetScaleRecord(uint record) => Thiscall(0x006982EC, record);
		public void RefreshPositionTrail(uint record) => Thiscall(0x00697F48, record);
		public uint GetSceneMode() => CdeclRet(0x007A61A4);

		public uint FindPlayerStartPosition(uint id, uint position)
		{
			Machine.Call(0x006E9630).Arg(id).Arg(position).Add();
			Stores(0x006E9630);
			return Ret(0x006E9630);
		}

		public void UpdateEntityAnchor(uint instance) => Thiscall(0x0077A1F4, instance);
		public void ComputeHeadPosition(uint output, uint instance) => Machine.Call(0x006981D0).Ecx(output).Arg(instance).Add();
		public uint GetBuildMode() => CdeclRet(0x006DC358);
		public void SetCameraFollowTarget(uint target, uint flag) => Machine.Call(0x004D2FB4).Arg(target).Arg(flag).Add();
		public uint IsLocalPlayerEntity(uint instance) => ThiscallRet(0x007BA9D8, instance);

		public uint GetPlayerBySlot(uint slot)
		{
			Machine.Call(0x0068D5AC).Arg(slot).Add();
			return Ret(0x0068D5AC);
		}

		public uint GetSessionState(uint record) => ThiscallRet(0x00815648, record);

		public uint GetModeStartPosition(uint instance)
		{
			Machine.Call(0x006AC820).Arg(instance).Add();
			return Ret(0x006AC820);
		}

		public uint GetModeStartHeading(uint instance)
		{
			Machine.Call(0x006AC838).Arg(instance).Add();
			Stores(0x006AC838);
			return Ret(0x006AC838);
		}

		public void SendMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void DispatchMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008004FC).Ecx(LowRangeCall.Stack).Data(record).Add();

		public uint IsPadButtonHeld(uint pad, uint button)
		{
			Machine.Call(0x006BB450).Arg(pad).Arg(button).Add();
			return Ret(0x006BB450);
		}

		public uint GetAreaId() => CdeclRet(0x00807AC0);
		public uint IsBattleModeActive() => CdeclRet(0x00687C48);
		public uint IsOfflineBattleLobbyBlocked() => CdeclRet(0x00688B8C);
		public uint IsCurrentOperationModeCategory11() => CdeclRet(0x00807DB8);
		public uint IsActiveGameplayOperationMode() => CdeclRet(0x00807D60);
		public void ClearLockBanFlag(uint instance) => Thiscall(0x00688BAC, instance);
		public void SetLockBanFlag(uint instance) => Thiscall(0x00688BC0, instance);
	}

	private static void ReplayPlayerNativeFrame(string name, int count)
	{
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new PlayerNativeFrameTestHost(m);
			switch (m.Entry)
			{
				case 0x00687EF8: PlayerObjectNativeFrame.RebuildPlayerObjects(m, host); break;
				case 0x006880CC: PlayerObjectNativeFrame.UpdatePlayer(m.Ecx, m, host); break;
				case 0x0068839C: PlayerObjectNativeFrame.ResetPlayerState(m.Ecx, m, host); break;
				case 0x006884AC: PlayerObjectNativeFrame.UpdatePlayerPosition(m.Ecx, m, host); break;
				case 0x00688A10: Assert.Equal(m.Eax, PlayerObjectNativeFrame.IsPadLockBlocked(m, host)); break;
				case 0x00688B4C: Assert.Equal(m.Eax, PlayerObjectNativeFrame.EvaluateLockBan(m.Ecx, host) ? 1u : 0u); break;
				case 0x00688BD4: PlayerObjectNativeFrame.UpdateGameplayInputFlag(m.Ecx, m, host); break;
				case 0x00688C08: PlayerObjectNativeFrame.CopyAreaToPlayer(m.Ecx, m, host); break;
				case 0x00688C58: PlayerObjectNativeFrame.CacheAreaId(m.Ecx, m, host); break;
				case 0x00688C68: PlayerObjectNativeFrame.CacheAreaWord(m.Ecx, m); break;
				case 0x00688C74: PlayerObjectNativeFrame.AnnounceInScene(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void PlayerObjectRebuild_MatchesUnicornGolden() => ReplayPlayerNativeFrame("00687EF8_player_object_rebuild.json", 12);

	[Fact]
	public void PlayerStateReset_MatchesUnicornGolden() => ReplayPlayerNativeFrame("0068839C_player_state_reset.json", 24);

	[Fact]
	public void PlayerPositionUpdate_MatchesUnicornGolden() => ReplayPlayerNativeFrame("006884AC_player_position_update.json", 77);

	[Fact]
	public void PlayerLockAndFlagSteps_MatchesUnicornGolden() => ReplayPlayerNativeFrame("00688A10_player_lock_and_flag_steps.json", 174);

	[Fact]
	public void PlayerFrameUpdate_MatchesUnicornGolden() => ReplayPlayerNativeFrame("006880CC_player_frame_update.json", 33);
}
