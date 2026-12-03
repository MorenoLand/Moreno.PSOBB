using System;
using System.Linq;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class BurstEffectTestHost(LowRangeVector machine) : IBurstEffectHost
	{
		private int _randomUsed;

		private uint[] Words(string name) => machine.Vector.GetProperty(name).EnumerateArray().Select(v => v.GetUInt32()).ToArray();

		public int Random()
		{
			machine.Call(0x008587A5).Add();
			uint[] values = Words("rand");
			return unchecked((int)values[_randomUsed++]);
		}

		public void TransformPoint(uint point, Span<float> result)
		{
			machine.Call(0x00830AA0).Ecx(0).Edx(point).Arg(LowRangeCall.Stack).Data(point, 12).Add();
			uint[] view = Words("view");
			for (int k = 0; k < 3; k++)
				result[k] = BitConverter.UInt32BitsToSingle(view[k]);
		}

		public void TransformVector(ReadOnlySpan<float> vector, Span<float> result)
		{
			machine.Call(0x0082F09C).Ecx(0).Arg(LowRangeCall.Stack).Data(vector).Add();
			uint[] edge = Words("edge");
			for (int k = 0; k < 3; k++)
				result[k] = BitConverter.UInt32BitsToSingle(edge[k]);
		}

		public void SelectModel(uint model) => machine.Call(0x00829CC8).Ecx(model).Add();
		public void CallSlot(uint instance, uint function) => machine.Call(function).Ecx(instance).Add();
		public void PushMatrix() => machine.Call(0x0082D7B0).Add();
		public void Translate(uint vector) => machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void Rotate(int first, int second, int third) => machine.Call(0x0083A314).Ecx(0).Edx(unchecked((uint)first)).Arg(second).Arg(third).Add();
		public void Scale(uint factorBits) => machine.Call(0x0082FA0C).Ecx(0).Arg(factorBits).Arg(factorBits).Arg(factorBits).Add();
		public void DrawModel(uint model) => machine.Call(0x00831758).Ecx(model).Add();
		public void DrawModelAlternate(uint model) => machine.Call(0x0082E1E8).Arg(model).Add();
		public void PopMatrix() => machine.Call(0x0082DA80).Add();
		public void SetRenderStates(uint first, uint second, uint thirdArgument, uint fourthArgument) => machine.Call(0x00836248).Ecx(first).Edx(second).Arg(thirdArgument).Arg(fourthArgument).Add();
		public void SetColor(ReadOnlySpan<float> color) => machine.Call(0x0082D710).Arg(LowRangeCall.Stack).Data(color).Add();
		public void SetColorFromRecord(uint record) => machine.Call(0x0082D710).Arg(record).Data(record, 16).Add();
		public void SetDepthRange(int first, int second) => machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();
	}

	[Fact]
	public void BurstEffectStepsParticles()
	{
		LowRangeVector.Replay("006443D0_burst_step.json", 51, m => BurstEffectObjects.StepParticles(m.Ecx, m));
	}

	[Fact]
	public void BurstEffectTestsViewVisibility()
	{
		LowRangeVector.Replay("006445C4_burst_view.json", 28, m =>
		{
			var host = new BurstEffectTestHost(m);
			bool visible = BurstEffectObjects.IsSphereInView(m.Arg(0), BitConverter.UInt32BitsToSingle(m.Arg(1)), BitConverter.UInt32BitsToSingle(m.Arg(2)), m, host);
			Assert.Equal(visible ? 1u : 0u, m.Eax);
		});
	}

	[Fact]
	public void BurstEffectDrawsParticles()
	{
		LowRangeVector.Replay("006446F4_burst_draw.json", 52, m =>
		{
			var host = new BurstEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x006446F4: BurstEffectObjects.SelectModelAndRunSlot(m.Ecx, m, host); break;
				case 0x00644718: BurstEffectObjects.DrawParticles(m.Ecx, m, host); break;
				case 0x0064487C: BurstEffectObjects.DrawParticlesAlternate(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void BurstEffectSpawnsParticles()
	{
		LowRangeVector.Replay("00644B3C_burst_spawn.json", 44, m =>
		{
			var host = new BurstEffectTestHost(m);
			bool spawned = m.Entry switch
			{
				0x00644B3C => BurstEffectObjects.SpawnParticles(m.Ecx, m.Arg(0), m, host),
				0x00644CD0 => BurstEffectObjects.SpawnParticlesUpright(m.Ecx, m, host),
				_ => throw new InvalidOperationException($"entry {m.Entry:X8}"),
			};
			Assert.Equal(spawned ? 1u : 0u, m.Eax);
		});
	}
}
