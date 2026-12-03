using System;
using System.Linq;
using System.Runtime.InteropServices;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class BeatClockGlowTestHost : RecordingObjectHost, IBeatClockDigitTaskHost
	{
		private const string LocalAnglesSecond = "stack+18";
		private const string LocalAnglesThird = "stack+20";

		private readonly ReplayedValues _values;

		public BeatClockGlowTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		private uint[] Words(string name) => Machine.Vector.GetProperty(name).EnumerateArray().Select(e => e.GetUInt32()).ToArray();

		private double Float(uint ident) => BitConverter.UInt32BitsToSingle(_values.Next($"call_{ident:X8}"));

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next($"call_{0x005CABA4:X8}");
		}

		public void ConstructEntityBase(uint instance, uint taskList) => Machine.Call(0x00770748).Ecx(instance).Arg(taskList).Add();

		public void BindModelBank(uint instance, uint bank) => Machine.Call(0x007B9CCC).Ecx(instance).Arg(bank).Add();

		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public double GetVectorLength(uint vector)
		{
			Machine.Call(0x0083173C).Ecx(vector).Data(vector, 12).Add();
			return Float(0x0083173C);
		}

		public double GetLocalVectorLength(ReadOnlySpan<uint> vector)
		{
			Machine.Call(0x0083173C).Ecx(LowRangeCall.Stack).Data(vector).Add();
			return Float(0x0083173C);
		}

		public void RotateVector(uint destination, uint source, uint angle)
		{
			Machine.Call(0x007829F4).Arg(destination).Arg(source).Arg(angle).Data(source, 12).Add();
			uint[] rotated = Words("rot");
			for (uint index = 0; index < 3; index++)
				Machine.WriteUInt32(destination + 4 * index, rotated[index]);
		}

		public void ComputeDirectionTurns(ReadOnlySpan<uint> direction, uint firstAddress, uint secondAddress)
		{
			Machine.Call(0x007A8E2C).Arg(LowRangeCall.Stack).Arg(firstAddress).Arg(secondAddress).Data(direction).Add();
			uint[] turns = Words("turn_write");
			Machine.WriteUInt32(firstAddress, turns[0]);
			Machine.WriteUInt32(secondAddress, turns[1]);
		}

		public void NormalizeLocalVector(Span<uint> vector) => Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data((ReadOnlySpan<uint>)vector).Add();

		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();

		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();

		public void TransformPointInPlace(Span<uint> point) => Machine.Call(0x00830AA0).Ecx(0u).Arg(LowRangeCall.Stack).Data((ReadOnlySpan<uint>)point).Add();

		public void PopMatrices(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();

		public void SetDepthRange(uint first, uint second)
		{
			Machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();
			Machine.WriteUInt32(0x00AF034C, 0x13572468);
			Machine.WriteUInt32(0x00AF0360, 0x2468ACE0);
		}

		public uint TurnAngle(uint current, uint target, int step)
		{
			Machine.Call(0x007A8C74).Arg(current).Arg(target).Arg(step).Add();
			return _values.Next($"call_{0x007A8C74:X8}");
		}

		public void TranslateMatrixByLocal(uint matrix, ReadOnlySpan<uint> vector) => Machine.Call(0x008316B4).Ecx(matrix).Data(vector).Add();

		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();

		public void ApplyColor(uint color)
		{
			Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
			StoreColor();
		}

		public void ApplyLocalColor(ReadOnlySpan<uint> color)
		{
			Machine.Call(0x0082D710).Arg(LowRangeCall.Stack).Data(color).Add();
			StoreColor();
		}

		private void StoreColor()
		{
			Machine.WriteUInt32(0x00AF0370, 0x11111111);
			Machine.WriteUInt32(0x00AF0374, 0x22222222);
		}

		public double GetLocalVectorLengthSquared(ReadOnlySpan<uint> vector)
		{
			Machine.Call(0x0082DEF4).Ecx(LowRangeCall.Stack).Data(vector).Add();
			return Float(0x0082DEF4);
		}

		public void RotateMatrixAxis(uint matrix, ReadOnlySpan<uint> axis, uint angle) => Machine.Call(0x0083CDB0).Ecx(matrix).Arg(angle).Data(axis).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void SelectDrawPass3() => Machine.Call(0x007A954C).Add();

		public void SelectDrawPass2() => Machine.Call(0x007A9558).Add();

		public void SelectDrawPass0() => Machine.Call(0x007A9564).Add();

		public uint GetBankModel(uint bank, uint index)
		{
			Machine.Call(0x005B8610).Ecx(bank).Arg(index).Add();
			return _values.Next($"call_{0x005B8610:X8}");
		}

		public void DrawModel(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();

		public uint FindEntry(uint position, uint list, int count)
		{
			Machine.Call(0x007806DC).Arg(position).Arg(list).Arg(count).Data(position, 12).Add();
			return _values.Next($"call_{0x007806DC:X8}");
		}

		public double GetDistanceToLocal(ReadOnlySpan<uint> first, uint second)
		{
			Machine.Call(0x00836208).Arg(LowRangeCall.Stack).Arg(second).Data(first).Data(second, 12).Add();
			return Float(0x00836208);
		}

		public void ComputeDirectionAnglesAboutXZ(ReadOnlySpan<uint> direction, out uint turnAboutX, out uint turnAboutZ)
		{
			Machine.Call(0x007A8D98).Arg(LowRangeCall.Stack).Arg(LocalAnglesSecond).Arg(LocalAnglesThird).Data(direction).Add();
			uint[] angles = Words("angles_out");
			turnAboutX = angles[0];
			turnAboutZ = angles[1];
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(ReadOnlySpan<uint> vector) => Machine.Call(0x0082D838).Ecx(LowRangeCall.Stack).Data(vector).Add();

		public void TranslateMatrixBy(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();

		public void ScaleMatrixByLocal(ReadOnlySpan<uint> scale) => Machine.Call(0x00831290).Ecx(LowRangeCall.Stack).Data(scale).Add();

		public void BeginModelDraw() => Machine.Call(0x0082DBAC).Add();

		public void EndModelDraw() => Machine.Call(0x0082DAB0).Add();

		public void DrawSprite(ReadOnlySpan<uint> sprite, uint index, uint flags) => Machine.Call(0x0082BCB4).Arg(LowRangeCall.Stack).Arg(index).Arg(flags).Data(sprite).Add();

		public void DeleteHeldObject(uint instance, uint flags) => Machine.Call(0x004066A8).Ecx(instance).Arg(flags).Add();

		public void FreeBlock(uint block) => Machine.Call(0x00800B5C).Arg(block).Add();

		public uint PadWordHolds(uint pad, uint mask)
		{
			Machine.Call(0x007C1100).Ecx(pad).Arg(mask).Add();
			return _values.Next($"call_{0x007C1100:X8}");
		}

		public uint PadButtonPressed(uint pad, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(pad).Arg(mask).Add();
			return _values.Next($"call_{0x007C1160:X8}");
		}

		public int GetSwatchBeat()
		{
			Machine.Call(0x0077BAB4).Add();
			return unchecked((int)_values.Next($"call_{0x0077BAB4:X8}"));
		}

		public double GetAbsoluteValue(uint value)
		{
			Machine.Call(0x0082E900).Arg(value).Add();
			return Float(0x0082E900);
		}

		public void ConstructBeatMarker(uint instance, uint record, uint flag, uint size, uint taskList) =>
			Machine.Call(0x006671CC).Ecx(instance).Arg(record).Arg(flag).Arg(size).Arg(taskList).Data(record, 12).Add();

		public void ConstructBeatMarkerWithFlags(uint instance, uint record, uint firstFlag, uint secondFlag, uint size, uint taskList) =>
			Machine.Call(0x00667178).Ecx(instance).Arg(record).Arg(firstFlag).Arg(secondFlag).Arg(size).Arg(taskList).Data(record, 12).Add();
	}

	[Fact]
	public void BeatClockGlowTarget_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00665CAC_glow_target.json", 39, m =>
		{
			var host = new BeatClockGlowTestHost(m);
			switch (m.Entry)
			{
				case 0x00665CAC: BeatClockGlowObject.ApplyPendingTarget(m.Ecx, m, host); break;
				case 0x00665CFC: BeatClockGlowObject.ConfigureDirection(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BeatClockGlowDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00665DD0_glow_draw.json", 46, m =>
		{
			var host = new BeatClockGlowTestHost(m);
			switch (m.Entry)
			{
				case 0x00665DD0: BeatClockGlowObject.Draw(m.Ecx, m, host); break;
				case 0x006662D4: BeatClockGlowObject.DrawGlowSprites(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BeatClockGlowAssets_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066654C_glow_assets.json", 6, m =>
		{
			var host = new BeatClockGlowTestHost(m);
			switch (m.Entry)
			{
				case 0x0066654C: BeatClockGlowObject.ReleaseGlobalAssets(m, host); break;
				case 0x00666964: Assert.Equal(m.Eax, BeatClockGlowObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BeatClockGlowPendingTarget_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006665C0_glow_pending_target.json", 6, m =>
		{
			if (m.Entry != 0x006665C0)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			BeatClockGlowObject.StorePendingTarget(m.Arg(0), m);
		});

	[Fact]
	public void BeatClockDigitTask_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00666608_beat_digit_task.json", 44, m =>
		{
			var host = new BeatClockGlowTestHost(m);
			if (m.Entry != 0x00666608)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			BeatClockDigitTask.Update(m.Ecx, m, host);
		});
}
