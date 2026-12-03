using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ProbeWallScriptTestHost : RecordingObjectHost, IProbeWallScriptHost
	{
		private readonly ReplayedValues _values;

		public ProbeWallScriptTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Return(0x005CABA4);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		private double ReturnFloat(uint ident) => BitConverter.UInt32BitsToSingle(Return(ident));

		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void DestroyFieldEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructLightEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ConstructFieldEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void ClearLinkedHitBits(uint instance, uint mask) => Machine.Call(0x0081139C).Arg(instance).Arg(mask).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700030:
				case 0x0061CDB0:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x0065FDF0:
					ScriptLabelFieldObject.ReleaseFinishedThread(instance, Machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void RegisterWithManager(uint manager, uint instance) => Machine.Call(0x007A7B30).Ecx(manager).Arg(instance).Add();
		public void UnregisterFromManager(uint manager, uint instance) => Machine.Call(0x007A7BC8).Ecx(manager).Arg(instance).Add();

		public double SquaredDistance(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return ReturnFloat(0x0078EA2C);
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return ReturnFloat(0x007A9180);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Return(0x0068D5A8);
		}

		public void AddPrimaryLight(uint entityId, uint source) => Machine.Call(0x00794388).Arg(entityId).Arg(source).Data(source + 0xE4, 28).Add();

		public double SineOfAngle(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return ReturnFloat(0x0082DCBC);
		}

		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void PopMatrices(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x008316B4).Ecx(0u).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void TransformPoint(ReadOnlySpan<uint> point, uint destination) => Machine.Call(0x00830AA0).Ecx(0u).Arg(destination).Data(point).Add();
		public void TransformDirection(uint source, uint destination) => Machine.Call(0x0082EAB8).Ecx(0u).Arg(destination).Data(source, 12).Add();

		public double VectorLength(uint vector)
		{
			Machine.Call(0x0083173C).Ecx(vector).Data(vector, 12).Add();
			return ReturnFloat(0x0083173C);
		}

		public void NormalizeVector(uint vector) => Machine.Call(0x0082DF08).Ecx(vector).Data(vector, 12).Add();

		public uint IsAreaMissingFromTable()
		{
			Machine.Call(0x00807D60).Add();
			return Return(0x00807D60);
		}

		public uint IsAreaKindFourteen()
		{
			Machine.Call(0x0080A640).Add();
			return Return(0x0080A640);
		}

		public uint IsTaskLive(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Return(0x008173B4);
		}

		public void ConstructScriptThread(uint thread, uint holder, uint label) => Machine.Call(0x006BC800).Ecx(thread).Arg(holder).Arg(label).Add();
		public void AttachTask(uint task, uint parent) => Machine.Call(0x008172D4).Ecx(task).Arg(parent).Add();
		public void PrintDebug(uint flags, uint format, uint value) => Machine.Call(0x0061CDB0).Arg(flags).Arg(format).Arg(value).Add();
	}

	[Fact]
	public void LightProbeLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065F170_light_probe_lifecycle.json", 17, m =>
		{
			var host = new ProbeWallScriptTestHost(m);
			switch (m.Entry)
			{
				case 0x0065F170: LightProbeFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065F194: LightProbeFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0065F6FC: Assert.Equal(m.Eax, LightProbeFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x0065F778: Assert.Equal(m.Eax, LightProbeFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LightProbeUpdate_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065F1F8_light_probe_update.json", 132, m =>
		{
			var host = new ProbeWallScriptTestHost(m);
			switch (m.Entry)
			{
				case 0x0065F1F8: LightProbeFieldObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TriangleWallLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065F8B0_triangle_wall_lifecycle.json", 59, m =>
		{
			var host = new ProbeWallScriptTestHost(m);
			switch (m.Entry)
			{
				case 0x0065F8B0: TriangleWallFieldObject.InitializeTuning(m); break;
				case 0x0065F8D0: TriangleWallFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065F8F4: TriangleWallFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0065F960: Assert.Equal(m.Eax, TriangleWallFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x0065F9E4: Assert.Equal(m.Eax, TriangleWallFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065FB08: TriangleWallFieldObject.SelectSurfaceFlags(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TriangleWallFaces_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065FB4C_triangle_wall_faces.json", 12, m =>
		{
			var host = new ProbeWallScriptTestHost(m);
			switch (m.Entry)
			{
				case 0x0065FB4C: TriangleWallFieldObject.BuildFaceRecords(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ScriptLabelTrigger_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065FD7C_script_label_trigger.json", 50, m =>
		{
			var host = new ProbeWallScriptTestHost(m);
			switch (m.Entry)
			{
				case 0x0065FD7C: ScriptLabelFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065FDA0: ScriptLabelFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0065FDF0: ScriptLabelFieldObject.ReleaseFinishedThread(m.Ecx, m, host); break;
				case 0x0065FE18: Assert.Equal(m.Eax, ScriptLabelFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065FED0: ScriptLabelFieldObject.Dispatch(m.Ecx, m, host); break;
				case 0x0065FEEC: ScriptLabelFieldObject.PrintState(m.Ecx, m, host); break;
				case 0x0065FF5C: ScriptLabelFieldObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
