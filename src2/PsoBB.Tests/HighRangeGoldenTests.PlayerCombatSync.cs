using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerCombatSyncFrameStepTestHost(LowRangeVector machine) : IPlayerCombatSyncFrameStepHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint GetBodyPose(uint instance)
		{
			machine.Call(0x00687670).Ecx(instance).Add();
			return _values.Next("ret_00687670");
		}

		public float AdvanceMotionTrack(uint instance, uint deltaX, uint deltaZ)
		{
			machine.Call(0x007AAC60).Ecx(instance).Arg(deltaX).Arg(deltaZ).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret_007AAC60"));
		}

		public void ClearPendingVelocity(uint instance)
		{
			machine.Call(0x0077774C).Ecx(instance).Add();
			_values.Next("ret_0077774C");
		}

		public uint ProbePendingStepGround(uint instance)
		{
			machine.Call(0x00694198).Ecx(instance).Add();
			return _values.Next("ret_00694198");
		}

		public uint EvaluatePendingStep(uint instance)
		{
			machine.Call(0x00693844).Ecx(instance).Add();
			return _values.Next("ret_00693844");
		}

		public uint ApplyPendingVelocity(uint instance)
		{
			machine.Call(0x00777724).Ecx(instance).Add();
			return _values.Next("ret_00777724");
		}

		public uint TickArmedComboTimer(uint window)
		{
			machine.Call(0x006A3180).Ecx(window).Add();
			return _values.Next("ret_006A3180");
		}

		public uint TickComboTimer(uint window)
		{
			machine.Call(0x006A3190).Ecx(window).Add();
			return _values.Next("ret_006A3190");
		}

		public uint GetEquipmentSlot(uint table, int slot)
		{
			machine.Call(0x0069792C).Ecx(table).Arg(slot).Add();
			return _values.Next("ret_0069792C");
		}
	}

	private sealed class PlayerCombatSyncSubcommandTestHost(LowRangeVector machine) : IPlayerCombatSyncSubcommandHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void ResetHitListRecord(Span<byte> record) => machine.Call(0x006A2E30).Ecx(LowRangeCall.Stack).Add();

		public bool ValidateHitListSubcommand(ReadOnlySpan<byte> record) => Validate(0x006A9C00, record);

		public bool ValidateAttackStepSubcommand(ReadOnlySpan<byte> record) => Validate(0x006A9BD8, record);

		public bool ValidateTechniqueCastSubcommand(ReadOnlySpan<byte> record) => Validate(0x006A9C48, record);

		public bool ValidateTechniqueLevelSubcommand(ReadOnlySpan<byte> record) => Validate(0x006A9CC0, record);

		public bool ValidateReviveSubcommand(ReadOnlySpan<byte> record) => Validate(0x006A9ADC, record);

		public uint FindPlayer(uint slot)
		{
			machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("ret_0068D5A8");
		}

		public bool IsPlayerOnActiveMap(uint player)
		{
			machine.Call(0x00693468).Arg(player).Add();
			return _values.Next("ret_00693468") != 0;
		}

		public uint CanUseActionMode(uint player)
		{
			machine.Call(0x0068A3FC).Ecx(player).Add();
			return _values.Next("ret_0068A3FC");
		}

		public uint GetEquipmentSlot(uint table, int slot)
		{
			machine.Call(0x0069792C).Ecx(table).Arg(slot).Add();
			return _values.Next("ret_0069792C");
		}

		public uint CallWeaponHitListVirtual(uint function, uint item)
		{
			machine.Call(function).Ecx(item).Add();
			return _values.Next($"ret_{function:X8}");
		}

		public uint CallPlayerHitListVirtual(uint function, uint player, float scale)
		{
			machine.Call(function).Ecx(player).Arg(scale).Add();
			return _values.Next($"ret_{function:X8}");
		}

		public uint StartPlayerReaction(uint player, uint reaction) => Thiscall(0x006904CC, player, reaction);

		public uint StartHeavyAttackStep(uint player, uint mode) => Thiscall(0x006A0994, player, mode);

		public uint StartSpecialAttackStep(uint player, uint mode) => Thiscall(0x006A0624, player, mode);

		public uint GetTechniqueSubSlot(uint levels)
		{
			machine.Call(0x006AD1E0).Ecx(levels).Add();
			return _values.Next("ret_006AD1E0");
		}

		public bool IsValidTechniqueSubSlot(uint value)
		{
			machine.Call(0x006AD144).Arg(value).Add();
			return _values.Next("ret_006AD144") != 0;
		}

		public bool CanCastTechniqueLevel(uint levels, int technique, uint level)
		{
			machine.Call(0x006ACEC8).Ecx(levels).Arg(technique).Arg(level).Add();
			return _values.Next("ret_006ACEC8") != 0;
		}

		public void SetTechniqueLevel(uint player, uint level, int technique)
		{
			machine.Call(0x00699FD8).Ecx(player).Arg(level).Arg(technique).Add();
			_values.Next("ret_00699FD8");
		}

		public void SetTechniqueTargetCount(uint levels, int count)
		{
			machine.Call(0x006AD1EC).Ecx(levels).Arg(count).Add();
			_values.Next("ret_006AD1EC");
		}

		public uint StartTechniqueCast(uint player, uint mode) => Thiscall(0x0069FE2C, player, mode);

		public uint SendSubcommand(ReadOnlySpan<byte> record)
		{
			machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret_008003E0");
		}

		public uint SpawnReviveEffect(uint player, uint position, ReadOnlySpan<byte> parameters, uint kind)
		{
			machine.Call(0x006EF8A4).Arg(player).Arg(position).Arg(LowRangeCall.Stack).Arg(kind).Data(parameters).Add();
			return _values.Next("ret_006EF8A4");
		}

		private bool Validate(uint ident, ReadOnlySpan<byte> record)
		{
			machine.Call(ident).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next($"ret_{ident:X8}") != 0;
		}

		private uint Thiscall(uint ident, uint instance, uint argument)
		{
			machine.Call(ident).Ecx(instance).Arg(argument).Add();
			return _values.Next($"ret_{ident:X8}");
		}
	}

	private sealed class PlayerCombatSyncHitListTestHost(LowRangeVector machine) : IPlayerCombatSyncHitListHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint FindHitTarget(uint id, int hitbox)
		{
			machine.Call(0x007B9DF0).Arg(id).Arg(hitbox).Add();
			return _values.Next("ret_007B9DF0");
		}

		public bool TestTargetHitbox(uint target, int hitbox, uint mask)
		{
			machine.Call(0x007B5290).Ecx(target).Arg(hitbox).Arg(mask).Add();
			return _values.Next("ret_007B5290") != 0;
		}

		public uint GetComboState(uint window)
		{
			machine.Call(0x006A2E8C).Ecx(window).Add();
			return _values.Next("ret_006A2E8C");
		}

		public uint GetComboStep(uint window)
		{
			machine.Call(0x006A3250).Ecx(window).Add();
			return _values.Next("ret_006A3250");
		}

		public uint GetEquipmentSlot(uint table, int slot)
		{
			machine.Call(0x0069792C).Ecx(table).Arg(slot).Add();
			return _values.Next("ret_0069792C");
		}

		public uint CallWeaponComboAccuracyVirtual(uint function, uint item)
		{
			machine.Call(function).Ecx(item).Add();
			return _values.Next($"ret_{function:X8}");
		}

		public uint CallTargetHitRollVirtual(uint function, uint target, uint attacker, int hitbox, float accuracy)
		{
			machine.Call(function).Ecx(target).Arg(attacker).Arg(hitbox).Arg(accuracy).Add();
			return _values.Next($"ret_{function:X8}");
		}

		public float CallTargetDamageVirtual(uint function, uint target, uint attacker, float power)
		{
			machine.Call(function).Ecx(target).Arg(attacker).Arg(power).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next($"ret_{function:X8}"));
		}

		public float CallTargetSpecialHitVirtual(uint function, uint target, uint attacker, uint hitboxEntry)
		{
			machine.Call(function).Ecx(target).Arg(attacker).Arg(hitboxEntry).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next($"ret_{function:X8}"));
		}

		public void CallTargetKnockbackVirtual(uint function, uint target, uint attacker, float strength)
		{
			machine.Call(function).Ecx(target).Arg(attacker).Arg(strength).Add();
			_values.Next($"ret_{function:X8}");
		}

		public void CallPlayerDamageRatioVirtual(uint function, uint player, float ratio)
		{
			machine.Call(function).Ecx(player).Arg(ratio).Add();
			_values.Next($"ret_{function:X8}");
		}

		public uint GetMaximumLevel()
		{
			machine.Call(0x006931F8).Add();
			return _values.Next("ret_006931F8");
		}

		public void RecordDamageDealt(uint player, uint target, int damage)
		{
			machine.Call(0x006918B4).Ecx(player).Arg(target).Arg(damage).Add();
			_values.Next("ret_006918B4");
		}

		public void InitializeHitReport(Span<byte> report)
		{
			machine.Call(0x005E4AAC).Ecx(LowRangeCall.Stack).Add();
			report.Clear();
		}

		public void SubmitHitReport(ReadOnlySpan<byte> report)
		{
			machine.Call(0x005E5098).Arg(LowRangeCall.Stack).Data(report).Add();
			_values.Next("ret_005E5098");
		}

		public void ShowMissPopup(uint target, int hitbox)
		{
			machine.Call(0x007775C4).Ecx(target).Arg(hitbox).Add();
			_values.Next("ret_007775C4");
		}
	}

	[Fact]
	public void PlayerCombatSyncFrameSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("00699384_player_combat_sync_frame_steps.json", 163, m =>
		{
			var host = new PlayerCombatSyncFrameStepTestHost(m);
			uint eax = m.Entry switch
			{
				0x00699384 => PlayerCombatSyncFrameSteps.StepMotionTrack(m.Ecx, m, host),
				0x0069941C => PlayerCombatSyncFrameSteps.TickComboWindow(m.Ecx, m, host),
				_ => throw new InvalidOperationException($"entry {m.Entry:X8}"),
			};
			Assert.Equal(m.Eax, eax);
		});

	[Fact]
	public void PlayerCombatSyncSubcommands_MatchUnicornGolden() =>
		LowRangeVector.Replay("00699574_player_combat_sync_subcommands.json", 243, m =>
		{
			var host = new PlayerCombatSyncSubcommandTestHost(m);
			uint eax = m.Entry switch
			{
				0x00699574 => PlayerCombatSyncSubcommands.ReceiveHitListSubcommand(m.Arg(0), m, host),
				0x00699CAC => PlayerCombatSyncSubcommands.ReceiveHeavyAttackStepSubcommand(m.Arg(0), m, host),
				0x00699D50 => PlayerCombatSyncSubcommands.ReceiveSpecialAttackStepSubcommand(m.Arg(0), m, host),
				0x00699DF4 => PlayerCombatSyncSubcommands.ReceiveTechniqueCastSubcommand(m.Arg(0), m, host),
				0x0069A030 => PlayerCombatSyncSubcommands.ReceiveTechniqueSubSlotSubcommand(m.Arg(0), m, host),
				0x0069A18C => PlayerCombatSyncSubcommands.SendReviveRequest(m.Arg(0), m.Arg(1), m, host),
				0x0069A1E0 => PlayerCombatSyncSubcommands.ReceiveReviveSubcommand(m.Arg(0), m, host),
				_ => throw new InvalidOperationException($"entry {m.Entry:X8}"),
			};
			Assert.Equal(m.Eax, eax);
		});

	[Fact]
	public void PlayerCombatSyncHitList_MatchUnicornGolden() =>
		LowRangeVector.Replay("006996F4_player_combat_sync_hit_list.json", 145, m =>
		{
			var host = new PlayerCombatSyncHitListTestHost(m);
			if (m.Entry != 0x006996F4)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			Assert.Equal(m.Eax, PlayerCombatSyncHitList.ApplyHitList(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host));
		});
}
