using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerBattleSubcommandsTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerBattleSubcommandsHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Returned(uint ident) => _values.Next($"r{ident:x8}");

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Returned(function);
		}

		public void StartMessage() => Machine.Call(0x00816D30).Add();
		public void AppendMessage(uint text) => Machine.Call(0x00816CB8).Arg(text).Add();
		public void AppendMessageNumber(int value) => Machine.Call(0x00815F24).Arg(value).Add();

		public uint ShowMessage(uint buffer, int size)
		{
			Machine.Call(0x00718300).Arg(buffer).Arg(size).Add();
			return Returned(0x00718300);
		}

		public uint GetBattleTeamRule(uint rules)
		{
			Machine.Call(0x006A8F2C).Ecx(rules).Add();
			return Returned(0x006A8F2C);
		}

		public uint AccumulateBattleScore(uint tracker, uint target, int damage)
		{
			Machine.Call(0x006A9078).Ecx(tracker).Arg(target).Arg(damage).Add();
			return Returned(0x006A9078);
		}

		public uint PlaySound(int sound, uint position, uint second, uint third)
		{
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(second).Arg(third).Add();
			return Returned(0x00814298);
		}

		public uint IsBattleModeActive()
		{
			Machine.Call(0x00687C48).Add();
			return Returned(0x00687C48);
		}

		public uint ValidateTargetedSubcommand(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9800).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Returned(0x006A9800);
		}

		public uint ValidateSlotSubcommand(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9828).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Returned(0x006A9828);
		}

		public uint ValidateSubcommandSender(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9E70).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Returned(0x006A9E70);
		}

		public uint GetPlayerById(uint id)
		{
			Machine.Call(0x0068D5AC).Edx(id).Add();
			return Returned(0x0068D5AC);
		}

		public uint FindFieldEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return Returned(0x007B4D18);
		}

		public void MarkCollisionEntryBit30(uint player, uint collision, uint entry) => Machine.Call(0x007BA0BC).Ecx(player).Arg(collision).Arg(entry).Add();
		public void MarkCollisionEntryBit31(uint player, uint collision, uint entry) => Machine.Call(0x007BA0EC).Ecx(player).Arg(collision).Arg(entry).Add();
		public void DispatchSubcommand(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
	}

	private static void ReplayPlayerBattleSubcommands(LowRangeVector m)
	{
		var host = new PlayerBattleSubcommandsTestHost(m);
		switch (m.Entry)
		{
			case 0x00691578: Assert.Equal(m.Eax, PlayerBattleSubcommands.PrintScoreLine(m.Arg(0), m.Arg(1), m, host)); break;
			case 0x006915C8: Assert.Equal(m.Eax, PlayerBattleSubcommands.PrintNameLine(m.Arg(0), m.Arg(1), host)); break;
			case 0x00691600: Assert.Equal(m.Eax, unchecked((uint)PlayerBattleSubcommands.ComputeBattleScore(m.Ecx, m))); break;
			case 0x006916DC: Assert.Equal(m.Eax, PlayerBattleSubcommands.PrintNamedScoreLine(m.Arg(0), m.Arg(1), m.IntArg(2), host)); break;
			case 0x00691728: Assert.Equal(m.Eax, PlayerBattleSubcommands.AddDealtDamageScore(m.Ecx, m.Arg(0), m.IntArg(1), m, host)); break;
			case 0x0069178C: Assert.Equal(m.Eax, PlayerBattleSubcommands.AddTakenDamageScore(m.Ecx, m.Arg(0), m.IntArg(1), host)); break;
			case 0x006918B4: Assert.Equal(m.Eax, PlayerBattleSubcommands.AddKillDamageScore(m.Ecx, m.Arg(0), m.IntArg(1), m, host)); break;
			case 0x006918FC: PlayerBattleSubcommands.HandleBattleDamageSubcommand(m.Arg(0), m, host); break;
			case 0x006919B0: PlayerBattleSubcommands.HandleBattleTeamSubcommand(m.Arg(0), m, host); break;
			case 0x00691A28: PlayerBattleSubcommands.SendFlagSetSubcommand(m.Ecx, m, host); break;
			case 0x00691A58: PlayerBattleSubcommands.HandleFlagSetSubcommand(m.Arg(0), m, host); break;
			case 0x00691A98: Assert.Equal(m.Eax, PlayerBattleSubcommands.SetSubcommandFlag(m.Ecx, m)); break;
			case 0x00691AAC: PlayerBattleSubcommands.SendFlagClearSubcommand(m.Ecx, m, host); break;
			case 0x00691ADC: PlayerBattleSubcommands.HandleFlagClearSubcommand(m.Arg(0), m, host); break;
			case 0x00691B1C: Assert.Equal(m.Eax, PlayerBattleSubcommands.ClearSubcommandFlag(m.Ecx, m)); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}

	[Fact]
	public void PlayerBattleScoreLines_MatchUnicornGolden() => LowRangeVector.Replay("00691578_player_battle_score.json", 20, ReplayPlayerBattleSubcommands);

	[Fact]
	public void PlayerBattleDamageScores_MatchUnicornGolden() => LowRangeVector.Replay("00691728_player_battle_damage.json", 27, ReplayPlayerBattleSubcommands);

	[Fact]
	public void PlayerBattleSyncSubcommands_MatchUnicornGolden() => LowRangeVector.Replay("006918FC_player_battle_sync.json", 16, ReplayPlayerBattleSubcommands);

	[Fact]
	public void PlayerBattleFlagSubcommands_MatchUnicornGolden() => LowRangeVector.Replay("00691A28_player_battle_flags.json", 38, ReplayPlayerBattleSubcommands);
}
