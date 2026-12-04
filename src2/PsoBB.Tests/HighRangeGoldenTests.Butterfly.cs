using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ButterflyTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IButterflyHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint NextAllocation() => _values.Next("allocation");

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void FinishSetup(uint instance) => Machine.Call(0x00643720).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA468)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
			return _values.Next("check");
		}

		public float Sine(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("sines"));
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return (int)_values.Next("rands");
		}

		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();

		public void TransformVector(uint matrix, ReadOnlySpan<float> source, Span<float> destination)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source).Add();
			for (int index = 0; index < 3; index++)
				destination[index] = BitConverter.UInt32BitsToSingle(_values.Next("transformed"));
		}

		public void PopMatrices(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();
		public void AddVector(uint vector, uint other) => Machine.Call(0x0082EBAC).Ecx(vector).Edx(other).Data(vector, 12).Data(other, 12).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawMotionModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("motions");
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
	}

	[Fact]
	public void ButterflyUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00642DB0_butterfly_update.json", 452, m =>
		{
			var host = new ButterflyTestHost(m);
			ButterflyObject.Update(m.Ecx, m, host);
		});

	[Fact]
	public void ButterflyDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643504_butterfly_draw.json", 12, m =>
		{
			var host = new ButterflyTestHost(m);
			switch (m.Entry)
			{
				case 0x00643504: ButterflyObject.Draw(m.Ecx, m, host); break;
				case 0x0064353C: ButterflyObject.DrawBody(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ButterflyConstruct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643598_butterfly_construct.json", 6, m =>
		{
			var host = new ButterflyTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x00643598: Assert.Equal(m.Eax, ButterflyObject.Create(m.Arg(0), m, host)); break;
				case 0x00643614: Assert.Equal(m.Eax, ButterflyObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ButterflyArchive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064367C_butterfly_archive.json", 4, m =>
		{
			var host = new ButterflyTestHost(m);
			switch (m.Entry)
			{
				case 0x0064367C: ButterflyObject.ReleaseArchive(m, host); break;
				case 0x0064369C: ButterflyObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
