using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the player entity frame steps; the stub results come from the vector's "rets".</summary>
	private sealed class PlayerEntityFrameStepsHost(LowRangeVector machine) : IPlayerEntityFrameStepsHost
	{
		private readonly Dictionary<uint, int> _used = [];

		private LowRangeVector Machine { get; } = machine;

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		private float RetFloat(uint ident) => BitConverter.UInt32BitsToSingle(Ret(ident));

		public void ReleaseActionQueue(uint queue, uint owner) => Machine.Call(0x006A37BC).Ecx(queue).Arg(owner).Add();
		public void ResetEffectRecord(uint record) => Machine.Call(0x00698678).Ecx(record).Add();
		public void ResetSlotEntityEffect(uint entity) => Machine.Call(0x00692014).Arg(entity).Add();
		public void ReleaseLinkedObject(uint linked) => Machine.Call(0x007A3C98).Ecx(linked).Add();
		public void ClearDispatchFlags(uint instance) => Machine.Call(0x00688D3C).Ecx(instance).Add();

		public bool IsClientModeOutsideTable()
		{
			Machine.Call(0x00807D60).Add();
			return Ret(0x00807D60) != 0;
		}

		public uint GetEquipmentEntry(uint table, uint index)
		{
			Machine.Call(0x0069792C).Ecx(table).Arg(index).Add();
			return Ret(0x0069792C);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007A00A4:
					Machine.Call(function).Ecx(instance).Add();
					return Ret(function);
				case 0x0068FF70:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return 0;
				case 0x0069204C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return Ret(function);
				case 0x007787DC:
				case 0x0068FE48:
				case 0x0068FE70:
				case 0x0068FE98:
				case 0x0068FEC0:
				case 0x0068FEE8:
				case 0x0068FF10:
				case 0x0068FF38:
				case 0x0068FF54:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void ApplyEquipmentState(uint instance, uint state) => Machine.Call(0x00687D30).Ecx(instance).Arg(state).Add();

		public bool IsHotbarLockedByMode()
		{
			Machine.Call(0x0068BE84).Add();
			return Ret(0x0068BE84) != 0;
		}

		public void ClearActionRecordAndNotify(uint record) => Machine.Call(0x006A7D6C).Ecx(record).Add();
		public void FlagActionRecordIfTimerElapsed(uint record) => Machine.Call(0x006A7E6C).Ecx(record).Add();
		public void RefreshActionMonitor() => Machine.Call(0x006A2834).Add();
		public void SendEffectStatePacket(uint record) => Machine.Call(0x00697770).Ecx(record).Add();
		public void ClearTargetTable() => Machine.Call(0x006AA0CC).Add();

		public uint CreateTrackedHandle(uint id, uint mode)
		{
			Machine.Call(0x00789C1C).Arg(id).Arg(mode).Add();
			return Ret(0x00789C1C);
		}

		public void SendPacket(ReadOnlySpan<byte> packet) => Machine.Call(0x008003E0).Data(packet).Add();

		/// <summary>The original 0x0068D5AC takes its id in eax, so the fixture runs it for real over the slot table and logs nothing.</summary>
		public uint GetPlayerEntity(uint id) => id >= 12 ? 0 : Machine.ReadUInt32(0x00A94254 + 4 * id);

		public void ApplyActionSlot(uint queue, uint slot) => Machine.Call(0x006A3720).Ecx(queue).Arg(slot).Add();

		public bool IsOwnedByCurrentClient(uint instance)
		{
			Machine.Call(0x006877B0).Ecx(instance).Add();
			return Ret(0x006877B0) != 0;
		}

		public bool HasForceLockoutEffect(uint instance)
		{
			Machine.Call(0x00689B44).Ecx(instance).Add();
			return Ret(0x00689B44) != 0;
		}

		public void RaiseGameEvent(uint code, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(code).Arg(position).Arg(first).Arg(second).Add();

		public void RequestAction(uint instance, uint action, uint mode) => Machine.Call(0x00698A08).Ecx(instance).Arg(action).Arg(mode).Add();

		public uint GetFieldModeId()
		{
			Machine.Call(0x007A61A4).Add();
			return Ret(0x007A61A4);
		}

		public uint FindObjectById(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return Ret(0x007B4D18);
		}

		public bool MatchesObjectRecord(uint instance, uint record)
		{
			Machine.Call(0x00687C70).Ecx(instance).Arg(record).Add();
			return Ret(0x00687C70) != 0;
		}

		public bool ListContainsValue(uint list, uint value)
		{
			Machine.Call(0x006A7C24).Ecx(list).Arg(value).Add();
			return Ret(0x006A7C24) != 0;
		}

		public bool IsTargetLockSuppressed(uint instance)
		{
			Machine.Call(0x00689410).Ecx(instance).Add();
			return Ret(0x00689410) != 0;
		}

		public void RecordPositionHistory(uint instance) => Machine.Call(0x00689714).Ecx(instance).Add();
		public void StepAnimationState(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();
		public void StepEntityBase(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void StepEffectGroup(uint group, uint owner) => Machine.Call(0x006981D0).Ecx(group).Arg(owner).Add();
		public void RefreshColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RunColliderPass(uint instance) => Machine.Call(0x007B6894).Ecx(instance).Add();
		public void RunColliderFollowUp(uint instance) => Machine.Call(0x007B798C).Ecx(instance).Add();
		public void RunColliderTail(uint instance) => Machine.Call(0x007B7E9C).Ecx(instance).Add();
		public void RefreshTrailEffect(uint instance) => Machine.Call(0x006952D4).Ecx(instance).Add();
		public void ActivateRecord(uint record) => Machine.Call(0x00685514).Ecx(record).Add();
		public void StepEffectTimer(uint timer, uint owner) => Machine.Call(0x0069821C).Ecx(timer).Arg(owner).Add();
		public void FlushEffectCounter(uint counter) => Machine.Call(0x00697714).Ecx(counter).Add();

		public uint GetLocalPlayerSlotId()
		{
			Machine.Call(0x0069B6A8).Add();
			return Ret(0x0069B6A8);
		}

		public void AssignActionTarget(uint record, uint instance, uint target) => Machine.Call(0x006A80B4).Ecx(record).Arg(instance).Arg(target).Add();
		public void ClearActionTarget(uint record) => Machine.Call(0x006A820C).Ecx(record).Add();

		public bool IsActionRecordReady(uint record)
		{
			Machine.Call(0x006A8220).Ecx(record).Add();
			return Ret(0x006A8220) != 0;
		}

		public uint GetUiManager()
		{
			Machine.Call(0x00791B48).Add();
			return Ret(0x00791B48);
		}

		public bool IsPanelOpen(uint manager, uint panel)
		{
			Machine.Call(0x0078FD68).Ecx(manager).Arg(panel).Add();
			return Ret(0x0078FD68) != 0;
		}

		public void UpdateEffectState(uint state) => Machine.Call(0x00698374).Ecx(state).Add();
		public void ReadClientState() => Machine.Call(0x00807AC0).Add();

		public uint LookupEntityWord(uint id)
		{
			Machine.Call(0x00807BD4).Arg(id).Add();
			return Ret(0x00807BD4);
		}

		public void SetEffectLevel(uint effect, uint level) => Machine.Call(0x006981F8).Ecx(effect).Arg(level).Add();

		public bool IsBattleModeActive()
		{
			Machine.Call(0x00687C48).Add();
			return Ret(0x00687C48) != 0;
		}

		public uint GetActionQueueTable()
		{
			Machine.Call(0x006AFCC8).Add();
			return Ret(0x006AFCC8);
		}

		public bool IsActionQueueEnabled()
		{
			Machine.Call(0x006AFC7C).Add();
			return Ret(0x006AFC7C) != 0;
		}

		public void QueueActionSlot(uint queue, uint slot, uint code) => Machine.Call(0x006A350C).Ecx(queue).Arg(slot).Arg(code).Add();
		public void AppendPendingEntry(uint queue, uint entry) => Machine.Call(0x006A36BC).Ecx(queue).Arg(entry).Add();

		public float GetVectorLength(ReadOnlySpan<uint> vector)
		{
			Machine.Call(0x00782868).Arg(LowRangeCall.Stack).Data(vector).Add();
			return RetFloat(0x00782868);
		}

		public float GetSine(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return RetFloat(0x0082DCBC);
		}

		public float GetCosine(uint angle)
		{
			Machine.Call(0x0082DDD8).Ecx(angle).Add();
			return RetFloat(0x0082DDD8);
		}

		public float GetDotProduct(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second)
		{
			// LowRangeCall has no string overload for edx, so the line "ecx=stack edx=stack" is written through the ecx text.
			Machine.Call(0x0082F9E0).Ecx($"{LowRangeCall.Stack} edx={LowRangeCall.Stack}").Data(first).Data(second).Add();
			return RetFloat(0x0082F9E0);
		}
	}

	private static void ReplayPlayerEntityFrameSteps(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new PlayerEntityFrameStepsHost(m);
			uint instance = m.Ecx;
			switch (m.Entry)
			{
				case 0x00688CC4: PlayerEntityFrameSteps.ReleaseEntityLinks(instance, m, host); break;
				case 0x00688D18: PlayerEntityFrameSteps.ReleaseLinkedObject(instance, m, host); break;
				case 0x00688D28: PlayerEntityFrameSteps.ResetPaletteSelectors(instance, m, host); break;
				case 0x00688D54: PlayerEntityFrameSteps.ClearPendingTargetWord(instance, m); break;
				case 0x00688D60: PlayerEntityFrameSteps.UpdateFrame(instance, m, host); break;
				case 0x00688E40: PlayerEntityFrameSteps.RefreshTrackedHandle(instance, m, host); break;
				case 0x00688E9C: Assert.Equal(m.Eax, PlayerEntityFrameSteps.IsStatusBit23Set(instance, m) ? 1u : 0u); break;
				case 0x00688EB4: PlayerEntityFrameSteps.SendEntityCommand7B(instance, m, host); break;
				case 0x00688F70: PlayerEntityFrameSteps.SendEntityCommand31(instance, m, host); break;
				case 0x00688FA0: PlayerEntityFrameSteps.SendEntityCommand32(instance, m, host); break;
				case 0x00688EE4: PlayerEntityFrameSteps.SendTargetedCommand24FromStack(m.Arg(0), m.Arg(1), m.Arg(2), m, host); break;
				case 0x00688EF1:
					PlayerEntityFrameSteps.SendTargetedCommand24((ushort)m.Vector.GetProperty("eaxIn").GetUInt32(), m.Edx, m.Ecx, m, host);
					break;
				case 0x00688FD0: PlayerEntityFrameSteps.RefreshActionQueue(instance, m, host); break;
				case 0x00689020: PlayerEntityFrameSteps.StepEntity(instance, m, host); break;
				case 0x00689174: PlayerEntityFrameSteps.RequestKindActions(instance, m, host); break;
				case 0x006892E8: PlayerEntityFrameSteps.UpdateLinkedObjectTargeting(instance, m, host); break;
				case 0x006893F0: Assert.Equal(m.Eax, PlayerEntityFrameSteps.GetPaletteBankAddress(instance, m.Arg(0))); break;
				case 0x00689428: Assert.Equal(m.Eax, PlayerEntityFrameSteps.IsStatusBit10Set(instance, m) ? 1u : 0u); break;
				case 0x00689440: PlayerEntityFrameSteps.StepLocalPlayer(instance, m, host); break;
				case 0x006894D4: PlayerEntityFrameSteps.SyncFlagTransitions(instance, m, host); break;
				case 0x006895D4: PlayerEntityFrameSteps.SendEntityCommand0D(instance, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00689620: PlayerEntityFrameSteps.ActivateRecordWhenLinkedDepleted(instance, m, host); break;
				case 0x00689648: PlayerEntityFrameSteps.SyncLockTargetChange(instance, m, host); break;
				case 0x006896A0: Assert.Equal(m.Eax, PlayerEntityFrameSteps.IsActionTargetAvailable(instance, m, host) ? 1u : 0u); break;
				case 0x00689790: PlayerEntityFrameSteps.UpdateEntityState(instance, m, host); break;
				case 0x006898CC: Assert.Equal(m.Eax, PlayerEntityFrameSteps.UpdateLinkedObjectRange(instance, m, host) ? 1u : 0u); break;
				case 0x00689998: Assert.Equal(m.Eax, PlayerEntityFrameSteps.IsTargetWithinViewCone(instance, m.Arg(0), m, host) ? 1u : 0u); break;
				case 0x00689A74: PlayerEntityFrameSteps.UpdateActionQueueFlags(instance, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerEntitySmallSteps_MatchUnicornGolden() => ReplayPlayerEntityFrameSteps("00688CC4_player_entity_small_steps.json", 58);

	[Fact]
	public void PlayerEntityTargetedCommand_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00688EE4_player_entity_targeted_command.json", 15);

	[Fact]
	public void PlayerEntityFrameUpdate_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00688D60_player_entity_frame_update.json", 20);

	[Fact]
	public void PlayerEntityActionRequests_MatchUnicornGolden() => ReplayPlayerEntityFrameSteps("00689174_player_entity_action_requests.json", 51);

	[Fact]
	public void PlayerEntityTargetTracking_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("006892E8_player_entity_target_tracking.json", 22);

	[Fact]
	public void PlayerEntityLocalStep_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00689440_player_entity_local_step.json", 58);

	[Fact]
	public void PlayerEntityLockTarget_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00689648_player_entity_lock_target.json", 55);

	[Fact]
	public void PlayerEntityStep_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00689020_player_entity_step.json", 17);

	[Fact]
	public void PlayerEntityStateUpdate_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00689790_player_entity_state_update.json", 43);

	[Fact]
	public void PlayerEntityRangeCheck_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("006898CC_player_entity_range_check.json", 51);

	[Fact]
	public void PlayerEntityViewCone_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00689998_player_entity_view_cone.json", 27);

	[Fact]
	public void PlayerEntityQueueFlags_MatchesUnicornGolden() => ReplayPlayerEntityFrameSteps("00689A74_player_entity_queue_flags.json", 62);
}
