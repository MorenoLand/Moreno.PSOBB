using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ScaleClampTestHost : RecordingObjectHost, IScaleClampTaskHost
	{
		public ScaleClampTestHost(LowRangeVector machine)
			: base(machine)
		{
			Allocated = new ReplayedValues(machine).Next($"call_{0x005CABA4:X8}");
		}

		public void ConstructEntityBase(uint instance, uint taskList) => Machine.Call(0x007BA278).Ecx(instance).Arg(taskList).Add();

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return 0;
		}
	}

	[Fact]
	public void ScaleClampTaskObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006616B4_scale_clamp.json", 35, m =>
		{
			var host = new ScaleClampTestHost(m);
			switch (m.Entry)
			{
				case 0x006616B4: ScaleClampTaskObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006616D8: ScaleClampTaskObject.Destroy(m.Ecx, m, host); break;
				case 0x00661728: Assert.Equal(m.Eax, ScaleClampTaskObject.Create(m.Arg(0), m, host)); break;
				case 0x006617A4: Assert.Equal(m.Eax, ScaleClampTaskObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
