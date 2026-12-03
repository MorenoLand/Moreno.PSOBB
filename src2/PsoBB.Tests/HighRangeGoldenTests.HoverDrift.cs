using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class HoverDriftTestHost(LowRangeVector machine) : IHoverDriftHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void RunBaseUpdate(uint instance) => machine.Call(0x006703C4).Ecx(instance).Add();

		public float Sine(uint angle)
		{
			machine.Call(0x0082DCBC).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("sines"));
		}

		public int Rand()
		{
			machine.Call(0x008587A5).Add();
			return (int)_values.Next("rands");
		}

		public void LoadMatrix(uint matrix) => machine.Call(0x0082D990).Ecx(matrix).Add();

		public void RotateMatrixY(uint matrix, uint angle) => machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformVector(uint matrix, ReadOnlySpan<float> source, Span<float> destination)
		{
			machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source).Add();
			for (int index = 0; index < 3; index++)
				destination[index] = BitConverter.UInt32BitsToSingle(_values.Next("transformed"));
		}

		public void PopMatrices(uint count) => machine.Call(0x0082EB80).Ecx(count).Add();

		public uint TraceSegment(uint from, ReadOnlySpan<uint> to, uint flags)
		{
			machine.Call(0x0077FFFC).Arg(from).Arg(LowRangeCall.Stack).Arg(flags).Data(from, 12).Data(to).Add();
			return _values.Next("traces");
		}
	}

	[Fact]
	public void HoverDriftUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066FB34_hover_drift_update.json", 267, m =>
			HoverDriftObject.Update(m.Ecx, m, new HoverDriftTestHost(m)));
}
