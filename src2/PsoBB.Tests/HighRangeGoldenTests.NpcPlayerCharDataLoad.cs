using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class NpcPlayerCharDataLoadTestHost(LowRangeVector machine) : RecordingObjectHost(machine), INpcPlayerCharDataLoadHost
	{
		public void EnsureFileBuffer() => Machine.Call(0x007B34C0).Add();

		public void LoadDataFile(uint name, uint buffer, uint size, uint options) => Machine.Call(0x005BA3F4).Arg(name).Arg(buffer).Arg(size).Arg(options).Add();
	}

	[Fact]
	public void NpcPlayerCharDataLoadObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065A2E0_npcplayerchar_data_load.json", 30, m =>
		{
			var host = new NpcPlayerCharDataLoadTestHost(m);
			switch (m.Entry)
			{
				case 0x0065A2E0:
					Assert.Equal(m.Eax, NpcPlayerCharDataLoadObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), (ushort)m.Arg(2), m.Arg(3), m.Arg(4), m.Arg(5), m, host));
					break;
				case 0x0065A4E8: NpcPlayerCharDataLoadObject.ReleaseWhenLoadSizeIsOne(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
