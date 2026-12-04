using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerAuxiliaryRecordsTestHost(LowRangeVector machine) : IPlayerAuxiliaryRecordsHost
	{
		private readonly Dictionary<uint, int> _used = [];

		private uint Ret(uint ident)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint GetAreaValue(uint entity)
		{
			machine.Call(0x007BA980).Ecx(entity).Add();
			return Ret(0x007BA980);
		}

		public uint IsTimerActive(uint table, uint value)
		{
			machine.Call(0x008114B0).Arg(table).Arg(value).Add();
			return Ret(0x008114B0);
		}

		public uint SetStatusDisplay(uint enabled)
		{
			machine.Call(0x00814C5C).Arg(enabled).Add();
			return Ret(0x00814C5C);
		}

		public void SetRenderFlags(uint flags) => machine.Call(0x0082D6F0).Arg(flags).Add();
		public void SetDepthRange(uint first, uint second) => machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();

		public uint ApplyColor(uint color)
		{
			machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
			return Ret(0x0082D710);
		}
	}

	private static void ReplayPlayerAuxiliaryRecords(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new PlayerAuxiliaryRecordsTestHost(m);
			switch (m.Entry)
			{
				case 0x00697944: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.SetBoundedCount(m.Ecx, m.IntArg(0), m)); break;
				case 0x00697958: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.GetBoundedCount(m.Ecx, m)); break;
				case 0x00697968: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.SpendCount(m.Ecx, m.IntArg(0), m)); break;
				case 0x00697F48: PlayerAuxiliaryRecords.ClearPositionTrail(m.Ecx, m); break;
				case 0x00698034: PlayerAuxiliaryRecords.SnapshotCombatStats(m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m); break;
				case 0x00698150: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.SubtractCombatStats(m.Arg(0), m.Arg(1), m.Arg(2), m)); break;
				case 0x006981D0: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.ComputeHeadPosition(m.Ecx, m.Arg(0), m)); break;
				case 0x006981F8: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.SpendSecondCount(m.Ecx, m.IntArg(0), m)); break;
				case 0x0069821C: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.StepStatusTimer(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006982B0: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.ArmStatusTimer(m.Ecx, m, host)); break;
				case 0x006982BC: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.CountDownStatusTimer(m.Ecx, m)); break;
				case 0x006982D8: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.StopStatusTimer(m.Ecx, m, host)); break;
				case 0x006982EC: PlayerAuxiliaryRecords.ResetRenderScales(m.Ecx, m); break;
				case 0x0069830C: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.CaptureRenderState(m.Ecx, m)); break;
				case 0x00698348: Assert.Equal(m.Eax, PlayerAuxiliaryRecords.ApplyRenderState(m.Ecx, m, host)); break;
				case 0x0069836C: PlayerAuxiliaryRecords.ResetFirstRenderScale(m.Ecx, m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerAuxiliaryRecords_CombatStatsOverflow_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0069807C_player_combat_stats_overflow.json", 9, m =>
		{
			Assert.Equal(0x0069807Cu, m.Entry);
			Span<byte> stats = stackalloc byte[22];
			PlayerStatusController.CombineCombatStats(stats, m.Bytes(m.Arg(2), 14), m.Bytes(m.Arg(3), 6), m.Bytes(m.Arg(4), 30));
			for (int i = 0; i < stats.Length; i++)
				m.WriteByte(m.Arg(0) + (uint)i, stats[i]);
		});

	[Fact]
	public void PlayerAuxiliaryRecords_CountersTimersAndRenderState_MatchesUnicornGolden() => ReplayPlayerAuxiliaryRecords("00697944_player_auxiliary_records.json", 79);
}
