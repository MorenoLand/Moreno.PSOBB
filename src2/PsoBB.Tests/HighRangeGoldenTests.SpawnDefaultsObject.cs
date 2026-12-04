using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SpawnDefaultsObjectHost(LowRangeVector machine) : RecordingObjectHost(machine), ISpawnDefaultsObjectHost
	{
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA33C)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
			return 0;
		}
	}

	[Fact]
	public void SpawnDefaultsObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00647148_spawn_defaults_object.json", 8, m =>
		{
			var host = new SpawnDefaultsObjectHost(m);
			switch (m.Entry)
			{
				case 0x00647148: SpawnDefaultsObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064716C: SpawnDefaultsObject.Destroy(m.Ecx, m, host); break;
				case 0x00647238: Assert.Equal(m.Eax, SpawnDefaultsObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
