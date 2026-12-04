using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private const uint PlayerBodyScaleResultAddress = 0x40F10000;

	private sealed class PlayerBodyScaleRecordTestHost(LowRangeVector machine) : IPlayerBodyScaleRecordHost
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

		public uint GetPlayer(uint slot)
		{
			machine.Call(0x0068D5A8).Arg(slot).Add();
			return Ret(0x0068D5A8);
		}

		public uint SendSubcommand(ReadOnlySpan<byte> record)
		{
			machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(0x008003E0);
		}

		public uint SetExternalView(uint eyeOffset, uint targetOffset, uint mask)
		{
			machine.Call(0x004D85BC).Arg(eyeOffset).Arg(targetOffset).Arg(mask).Data(eyeOffset, 12).Data(targetOffset, 12).Add();
			return Ret(0x004D85BC);
		}

		public uint ValidateScaleSubcommand(ReadOnlySpan<byte> record)
		{
			machine.Call(0x006A9B30).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(0x006A9B30);
		}

		public uint ValidateClearSubcommand(ReadOnlySpan<byte> record)
		{
			machine.Call(0x006A9E70).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(0x006A9E70);
		}

		public uint IsSlowedDown(uint player)
		{
			machine.Call(0x00690344).Ecx(player).Add();
			return Ret(0x00690344);
		}
	}

	private static void ReplayPlayerBodyScaleRecord(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new PlayerBodyScaleRecordTestHost(m);
			uint eax;
			float speed;
			switch (m.Entry)
			{
				case 0x006976B8: eax = PlayerBodyScaleRecord.SendScale(m.Ecx, m, host); break;
				case 0x00697714: eax = PlayerBodyScaleRecord.ApplyCameraOffsets(m.Ecx, m, host); break;
				case 0x00697770: eax = PlayerBodyScaleRecord.SendClear(m.Ecx, m, host); break;
				case 0x006977B0: eax = PlayerBodyScaleRecord.HandleScale(m.Arg(0), m, host); break;
				case 0x00697810: eax = PlayerBodyScaleRecord.SetScale(m.Ecx, m.Arg(0), m); break;
				case 0x00697824: eax = PlayerBodyScaleRecord.HandleClear(m.Arg(0), m, host); break;
				case 0x0069786C: eax = PlayerBodyScaleRecord.ClearScale(m.Ecx, m); break;
				case 0x00697878: eax = PlayerMoveSpeedRecord.StoreBaseSpeed(m.Ecx, m.Arg(0), m, host); break;
				case 0x0069788C:
					speed = PlayerMoveSpeedRecord.ComputeBaseSpeed(m.Ecx, m.Arg(0), m, host, out eax);
					m.WriteUInt32(PlayerBodyScaleResultAddress, BitConverter.SingleToUInt32Bits(speed));
					break;
				case 0x006978A0:
					speed = PlayerMoveSpeedRecord.ComputeSpeed(m.Ecx, m.Arg(0), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, host, out eax);
					m.WriteUInt32(PlayerBodyScaleResultAddress, BitConverter.SingleToUInt32Bits(speed));
					break;
				case 0x00697914: eax = PlayerMoveSpeedRecord.StoreSpeed(m.Ecx, m.Arg(0), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
			Assert.Equal(m.Eax, eax);
		});

	[Fact]
	public void PlayerBodyScaleRecord_SubcommandsAndSpeed_MatchesUnicornGolden() => ReplayPlayerBodyScaleRecord("006976B8_player_body_scale_record.json", 97);
}
