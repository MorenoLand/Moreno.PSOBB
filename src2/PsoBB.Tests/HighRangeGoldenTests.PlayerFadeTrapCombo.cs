using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the player opacity fade record; the stub results come from the vector's "rets".</summary>
	private sealed class PlayerOpacityFadeRecordTestHost(LowRangeVector machine) : IPlayerOpacityFadeRecordHost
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

		public uint GetPlayerEntity(uint id) { Machine.Call(0x0068D5A8).Arg(id).Add(); return Ret(0x0068D5A8); }
		public void RefreshFadeDisplayState(uint player) => Machine.Call(0x00693240).Ecx(player).Add();
		public bool IsStatusBit23Set(uint player) { Machine.Call(0x00688E9C).Ecx(player).Add(); return Ret(0x00688E9C) != 0; }
		public uint GetFadeBlocker(uint player) { Machine.Call(0x006928A8).Ecx(player).Add(); return Ret(0x006928A8); }
		public bool IsOwnedByCurrentClient(uint player) { Machine.Call(0x006877B0).Ecx(player).Add(); return Ret(0x006877B0) != 0; }
		public void AnnounceFadeIn(uint id) => Machine.Call(0x005CBB04).Arg(id).Add();
		public void StartFadeInPresentation(uint player) => Machine.Call(0x0069357C).Ecx(player).Add();
		public void ResetFadePresentation(uint player) => Machine.Call(0x00692804).Ecx(player).Add();
	}

	/// <summary>The recording host of the player height ramp record; the virtual fills the vector stored under "fill".</summary>
	private sealed class PlayerHeightRampRecordTestHost(LowRangeVector machine) : IPlayerHeightRampRecordHost
	{
		private LowRangeVector Machine { get; } = machine;

		public void ReadEntityVector(uint entity, uint function, uint mode, Span<float> result)
		{
			Machine.Call(function).Ecx(entity).Arg(mode).Arg(LowRangeCall.Stack).Add();
			uint[] fill = Machine.Vector.GetProperty("fill").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			for (int index = 0; index < 3; index++)
				result[index] = BitConverter.UInt32BitsToSingle(fill[index]);
		}
	}

	/// <summary>The recording host of the player-slot task conditions at vtable 0x00B398B8.</summary>
	private sealed class PlayerAttachedTaskConditionsTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerAttachedTaskConditionsHost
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

		public uint ResolvePlayerSlot(uint binding) { Machine.Call(0x0069862C).Ecx(binding).Add(); return Ret(0x0069862C); }
		public bool CanPlayerTakePart(uint player) { Machine.Call(0x0068C0B4).Ecx(player).Add(); return Ret(0x0068C0B4) != 0; }
		public bool IsPlayerReadyForNotification(uint player) { Machine.Call(0x0068C160).Ecx(player).Add(); return Ret(0x0068C160) != 0; }
		public uint FindFieldObject(uint id) { Machine.Call(0x007B4D18).Arg(id).Add(); return Ret(0x007B4D18); }
		public void NotifyFieldObject(uint target, uint function, uint playerId) => Machine.Call(function).Ecx(target).Arg(playerId).Add();
	}

	/// <summary>The recording host of the player state entry dispatch.</summary>
	private sealed class PlayerStateEntryDispatchTestHost(LowRangeVector machine) : IPlayerStateEntryDispatchHost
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

		public uint EnterState01(uint player, int argument) { Machine.Call(0x006A1AC0).Ecx(player).Arg(argument).Add(); return Ret(0x006A1AC0); }
		public uint EnterState02(uint player, int argument) { Machine.Call(0x0069B93C).Ecx(player).Arg(argument).Add(); return Ret(0x0069B93C); }
		public uint EnterState03(uint player, int argument) { Machine.Call(0x006A1A60).Ecx(player).Arg(argument).Add(); return Ret(0x006A1A60); }
		public uint EnterState04(uint player, int argument) { Machine.Call(0x006A139C).Ecx(player).Arg(argument).Add(); return Ret(0x006A139C); }
		public uint EnterState05(uint player, int argument) { Machine.Call(0x006A0EB8).Ecx(player).Arg(argument).Add(); return Ret(0x006A0EB8); }
		public uint EnterState06(uint player, int argument) { Machine.Call(0x006A0994).Ecx(player).Arg(argument).Add(); return Ret(0x006A0994); }
		public uint EnterState07(uint player, int argument) { Machine.Call(0x006A0624).Ecx(player).Arg(argument).Add(); return Ret(0x006A0624); }
		public uint EnterState08(uint player, int argument) { Machine.Call(0x0069FE2C).Ecx(player).Arg(argument).Add(); return Ret(0x0069FE2C); }
		public uint EnterState09(uint player, int argument) { Machine.Call(0x0069F648).Ecx(player).Arg(argument).Add(); return Ret(0x0069F648); }
		public uint EnterState10(uint player, int argument) { Machine.Call(0x0069F384).Ecx(player).Arg(argument).Add(); return Ret(0x0069F384); }
		public uint EnterState11(uint player, int argument) { Machine.Call(0x0069F148).Ecx(player).Arg(argument).Add(); return Ret(0x0069F148); }
		public uint EnterState12(uint player, int argument) { Machine.Call(0x0069EF04).Ecx(player).Arg(argument).Add(); return Ret(0x0069EF04); }
		public uint EnterState13(uint player, int argument) { Machine.Call(0x0069EBC8).Ecx(player).Arg(argument).Add(); return Ret(0x0069EBC8); }
		public uint EnterState14(uint player, int argument) { Machine.Call(0x0069E718).Ecx(player).Arg(argument).Add(); return Ret(0x0069E718); }
		public uint EnterState15(uint player, int argument) { Machine.Call(0x0069E15C).Ecx(player).Arg(argument).Add(); return Ret(0x0069E15C); }
		public uint EnterState16(uint player, int argument) { Machine.Call(0x0069DD60).Ecx(player).Arg(argument).Add(); return Ret(0x0069DD60); }
		public uint EnterState18(uint player, int argument) { Machine.Call(0x0069D8F4).Ecx(player).Arg(argument).Add(); return Ret(0x0069D8F4); }
		public uint EnterState19(uint player, int argument) { Machine.Call(0x0069D43C).Ecx(player).Arg(argument).Add(); return Ret(0x0069D43C); }
		public uint EnterState20(uint player, int argument) { Machine.Call(0x0069D1E4).Ecx(player).Arg(argument).Add(); return Ret(0x0069D1E4); }
		public uint EnterState21(uint player, int argument) { Machine.Call(0x0069CD20).Ecx(player).Arg(argument).Add(); return Ret(0x0069CD20); }
		public uint EnterState22(uint player, int argument) { Machine.Call(0x0069C988).Ecx(player).Arg(argument).Add(); return Ret(0x0069C988); }
		public uint EnterState23(uint player, int argument) { Machine.Call(0x0069C6C0).Ecx(player).Arg(argument).Add(); return Ret(0x0069C6C0); }
		public uint EnterState24(uint player, int argument) { Machine.Call(0x0069BDF0).Ecx(player).Arg(argument).Add(); return Ret(0x0069BDF0); }
	}

	/// <summary>The recording host of the 0x3F and 0x43 subcommand receivers.</summary>
	private sealed class PlayerSubcommandReceiversTestHost(LowRangeVector machine) : IPlayerSubcommandReceiversHost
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

		public bool IsSetPositionRecordAllowed(ReadOnlySpan<byte> record) { Machine.Call(0x006A9B68).Ecx(LowRangeCall.Stack).Data(record).Add(); return Ret(0x006A9B68) != 0; }
		public bool IsAttackStartRecordAllowed(ReadOnlySpan<byte> record) { Machine.Call(0x006A9BD8).Ecx(LowRangeCall.Stack).Data(record).Add(); return Ret(0x006A9BD8) != 0; }
		public uint GetPlayerEntity(uint id) { Machine.Call(0x0068D5A8).Arg(id).Add(); return Ret(0x0068D5A8); }
		public uint GetFloorEntry(int floor) { Machine.Call(0x0080C2DC).Arg(floor).Add(); return Ret(0x0080C2DC); }
		public void SetPlayerRoom(uint player, int room) => Machine.Call(0x007BA924).Ecx(player).Arg(room).Add();
		public bool IsPlayerActive(uint player) { Machine.Call(0x00693468).Arg(player).Add(); return Ret(0x00693468) != 0; }
		public uint GetActionModePermission(uint player) { Machine.Call(0x0068A3FC).Ecx(player).Add(); return Ret(0x0068A3FC); }
		public uint EnterStandState(uint player, int argument) { Machine.Call(0x006A1AC0).Ecx(player).Arg(argument).Add(); return Ret(0x006A1AC0); }
		public uint EnterAttackState(uint player, int argument) { Machine.Call(0x006A0EB8).Ecx(player).Arg(argument).Add(); return Ret(0x006A0EB8); }
	}

	/// <summary>The recording host of the player attack combo step.</summary>
	private sealed class PlayerAttackComboStepTestHost(LowRangeVector machine) : IPlayerAttackComboStepHost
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

		public uint TurnAngleToward(uint angle, uint target) { Machine.Call(0x007A8CB8).Arg(angle).Arg(target).Add(); return Ret(0x007A8CB8); }
		public void StartComboSwing(uint player) => Machine.Call(0x006A2AD4).Ecx(player).Add();
		public uint IsSwingMotionStarted(uint player) { Machine.Call(0x007AA484).Ecx(player).Add(); return Ret(0x007AA484); }
		public void StepSwingFollowUp(uint player) => Machine.Call(0x00699384).Ecx(player).Add();
		public uint StepSwingEnding(uint player) { Machine.Call(0x0069941C).Ecx(player).Add(); return Ret(0x0069941C); }
		public uint GetEquipmentEntry(uint table, uint index) { Machine.Call(0x0069792C).Ecx(table).Arg(index).Add(); return Ret(0x0069792C); }
		public uint GetComboKind(uint player) { Machine.Call(0x00687670).Ecx(player).Add(); return Ret(0x00687670); }
		public float GetSwingHitFrame(uint player) { Machine.Call(0x006AC48C).Arg(player).Add(); return BitConverter.UInt32BitsToSingle(Ret(0x006AC48C)); }
		public bool HasMotionPassedFrame(uint player, float frame) { Machine.Call(0x007AAA30).Ecx(player).Arg(frame).Add(); return Ret(0x007AAA30) != 0; }
		public void CloseHitList(uint hits, uint player) { Machine.Call(0x006A2FB4).Ecx(hits).Arg(player).Add(); Ret(0x006A2FB4); }
		public bool IsActionModePermitted(uint player) { Machine.Call(0x0068A3FC).Ecx(player).Add(); return Ret(0x0068A3FC) != 0; }
		public bool HasPendingHits(uint hits, uint player) { Machine.Call(0x006A3004).Ecx(hits).Arg(player).Add(); return Ret(0x006A3004) != 0; }
		public uint GetForceLockout(uint player) { Machine.Call(0x00689B44).Ecx(player).Add(); return Ret(0x00689B44); }
		public void ConstructHitListRecord(Span<byte> record) => Machine.Call(0x006A2E30).Ecx(LowRangeCall.Stack).Add();
		public void SendPacket(ReadOnlySpan<byte> packet) => Machine.Call(0x008003E0).Data(packet).Add();
	}

	[Fact]
	public void PlayerOpacityFadeRecord_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00698374_player_opacity_fade.json", 40, m =>
		{
			var host = new PlayerOpacityFadeRecordTestHost(m);
			switch (m.Entry)
			{
				case 0x00698374: PlayerOpacityFadeRecord.Step(m.Ecx, m, host); break;
				case 0x00698678: Assert.Equal(m.Eax, PlayerOpacityFadeRecord.Restart(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerHeightRampRecord_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00698524_player_height_ramp.json", 17, m =>
		{
			switch (m.Entry)
			{
				case 0x00698524: PlayerHeightRampRecord.RecomputeProduct(m.Ecx, m); break;
				case 0x00698530: PlayerHeightRampRecord.CaptureHeightOffset(m.Ecx, m.Arg(0), m, new PlayerHeightRampRecordTestHost(m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerAttachedTaskConditions_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00698588_player_attached_task_conditions.json", 8, m =>
		{
			var host = new PlayerAttachedTaskConditionsTestHost(m);
			switch (m.Entry)
			{
				case 0x00698588: Assert.Equal(m.Eax, PlayerAttachedTaskConditions.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006985C8: Assert.Equal(m.Eax, PlayerAttachedTaskConditions.Update(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerStepSpeedTuning_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0069864C_player_step_speed_tuning.json", 3, m =>
		{
			switch (m.Entry)
			{
				case 0x0069864C: PlayerStepSpeedTuning.InitializeGlobals(m); break;
				case 0x006989E0: Assert.Equal(m.Eax, PlayerStepSpeedTuning.ResetRecord(m.Ecx, m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerSavedStartSlot_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006986AC_player_saved_start_slot.json", 7, m =>
		{
			switch (m.Entry)
			{
				case 0x006986AC: Assert.Equal(m.Eax, PlayerSavedStartSlot.Save(m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m)); break;
				case 0x006986EC: Assert.Equal(m.Eax, PlayerSavedStartSlot.SaveFromVector(m.Arg(0), m.Arg(1), m.Arg(2), m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void AndroidTrapStock_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0069872C_android_trap_stock.json", 220, m =>
		{
			switch (m.Entry)
			{
				case 0x00698790: Assert.Equal(m.Eax, unchecked((uint)AndroidTrapStock.MaxCount(m.IntArg(0), m.Arg(1), m.IntArg(2)))); break;
				case 0x00698748: Assert.Equal(m.Eax, AndroidTrapStock.IsFull(m.Ecx, m.IntArg(0), m.Arg(1), m)); break;
				case 0x0069891C: Assert.Equal(m.Eax, AndroidTrapStock.Refill(m.Ecx, m.IntArg(0), m.Arg(1), m)); break;
				case 0x00698954: Assert.Equal(m.Eax, AndroidTrapStock.Consume(m.Ecx, m.Arg(0), m.Arg(1), m)); break;
				case 0x0069872C: Assert.Equal(m.Eax, AndroidTrapStock.IsEmpty(m.Ecx, m.Arg(0), m)); break;
				case 0x006989A0: Assert.Equal(m.Eax, AndroidTrapStock.SetCount(m.Ecx, m.Arg(0), m.Arg(1), m)); break;
				case 0x006989C0: Assert.Equal(m.Eax, AndroidTrapStock.Clear(m.Ecx, m)); break;
				case 0x006989D0: Assert.Equal(m.Eax, AndroidTrapStock.Construct(m.Ecx, m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerStateEntryDispatch_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006989F0_player_state_entry.json", 34, m =>
		{
			switch (m.Entry)
			{
				case 0x006989F0: Assert.Equal(m.Eax, PlayerStateEntryDispatch.ClearStatusFlag200(m.Arg(0), m)); break;
				case 0x00698A08: Assert.Equal(m.Eax, PlayerStateEntryDispatch.EnterState(m.Ecx, m.Arg(0), m.Arg(1), new PlayerStateEntryDispatchTestHost(m))); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerSubcommandReceivers_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00698CD0_player_subcommand_receivers.json", 14, m =>
		{
			var host = new PlayerSubcommandReceiversTestHost(m);
			switch (m.Entry)
			{
				case 0x00698CD0: Assert.Equal(m.Eax, PlayerSubcommandReceivers.ApplySetPosition(m.Arg(0), m, host)); break;
				case 0x00698F10: Assert.Equal(m.Eax, PlayerSubcommandReceivers.ApplyAttackStart(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerAttackComboStep_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00698FA8_player_attack_combo.json", 49, m =>
		{
			var host = new PlayerAttackComboStepTestHost(m);
			switch (m.Entry)
			{
				case 0x00698FA8: Assert.Equal(m.Eax, PlayerAttackComboStep.Step(m.Ecx, m, host)); break;
				case 0x00699058: PlayerAttackComboStep.CountHits(m.Ecx, m, host); break;
				case 0x00699248: PlayerAttackComboStep.SendHitList(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
