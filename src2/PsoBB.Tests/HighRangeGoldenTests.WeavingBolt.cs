using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class WeavingBoltHost(LowRangeVector machine) : RecordingObjectHost(machine), IWeavingBoltHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();

		public uint FindEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("ret_007B4D18");
		}

		public uint SpawnTrailEffect(uint position, int kind)
		{
			Machine.Call(0x00509590).Arg(position).Arg(kind).Data(position, 12).Add();
			return _values.Next("ret_00509590");
		}

		public void SpawnBurstEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();

		public void SubtractVector(Span<uint> target, uint right) =>
			Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Edx(right).Data((ReadOnlySpan<uint>)target).Data(right, 12).Add();

		public float VectorLength(ReadOnlySpan<uint> vector)
		{
			Machine.Call(0x0083173C).Ecx(LowRangeCall.Stack).Data(vector).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret_0083173C"));
		}

		public float PointDistance(uint first, uint second)
		{
			Machine.Call(0x00836208).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret_00836208"));
		}

		public void AddVector(uint target, uint addend) => Machine.Call(0x0082EBAC).Ecx(target).Edx(addend).Data(target, 12).Data(addend, 12).Add();

		public void AddVectorToRecord(Span<uint> target, ReadOnlySpan<uint> addend) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Arg("edx=stack").Data((ReadOnlySpan<uint>)target).Data(addend).Add();

		public float SineOfAngle(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret_0082DCBC"));
		}

		public void PushMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();

		public void PopMatrices(int count) => Machine.Call(0x0082EB80).Ecx(unchecked((uint)count)).Add();

		public void RotateMatrixZ(uint matrix, int angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(unchecked((uint)angle)).Add();

		public void RotateMatrixY(uint matrix, int angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(unchecked((uint)angle)).Add();

		public void TransformPoint(uint matrix, ReadOnlySpan<uint> point, Span<uint> result)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg("edx=stack").Arg(LowRangeCall.Stack).Data(point).Add();
			for (int index = 0; index < 3; index++)
				result[index] = Machine.Vector.GetProperty("xform")[index].GetUInt32();
		}

		public void MoveEffect(uint effect, ReadOnlySpan<uint> position) => Machine.Call(0x00508DB8).Ecx(effect).Arg(LowRangeCall.Stack).Data(position).Add();
	}

	[Fact]
	public void WeavingBoltLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0067D87C_weaving_bolt_lifecycle.json", 26, m =>
		{
			var host = new WeavingBoltHost(m);
			switch (m.Entry)
			{
				case 0x0067D87C: WeavingBoltObject.Destroy(m.Ecx, m, host); break;
				case 0x0067D8F0: Assert.Equal(m.Eax, WeavingBoltObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void WeavingBoltUpdate_MatchUnicornGolden() =>
		LowRangeVector.Replay("0067DA44_weaving_bolt_update.json", 71, m =>
		{
			var host = new WeavingBoltHost(m);
			if (m.Entry != 0x0067DA44)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			WeavingBoltObject.Update(m.Ecx, m, host);
		});
}
