using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ChatSensorTestHost(LowRangeVector machine, uint value) : IChatSensorHost
	{
		public int MatchKeyword(uint keyword, ReadOnlySpan<ushort> text, uint version)
		{
			machine.Call(0x00814028).Arg(keyword).Arg(LowRangeCall.Stack).Arg(version).Data(text).Add();
			return unchecked((int)value);
		}

		public uint LoadFile(uint name)
		{
			machine.Call(0x005B9568).Arg(name).Add();
			return value;
		}
	}

	[Fact]
	public void ChatSensorKeywordMatch_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00616A64_keyword_match.json", 21, m =>
		{
			var host = new ChatSensorTestHost(m, m.Vector.GetProperty("matched").GetUInt32());
			Assert.Equal(unchecked((int)m.Eax), ChatSensor.MatchSlotKeyword(m, (ushort)m.Arg(0), m.Arg(1), host));
		});

	[Fact]
	public void ChatSensorSetup_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00616F38_chat_sensor.json", 4, m =>
		{
			switch (m.Entry)
			{
				case 0x00616F38:
					ChatSensor.ResetDefaults(m);
					break;
				case 0x00616F58:
					var host = new ChatSensorTestHost(m, m.Vector.GetProperty("loaded").GetUInt32());
					Assert.Equal(m.Eax, ChatSensor.LoadKeywordFile(m, host));
					break;
				default:
					throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
