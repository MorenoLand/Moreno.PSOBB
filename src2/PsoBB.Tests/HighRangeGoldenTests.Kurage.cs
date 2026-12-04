using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private static readonly float[] KurageTransformedVector = [1.25f, 0.5f, -2.5f];

	private sealed class KurageHost(LowRangeVector machine) : RecordingObjectHost(machine), IKurageHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void DestroyParent(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructParent(uint instance, uint argument) => Machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public int IsDebugSelected(uint instance)
		{
			Machine.Call(0x004FBF00).Arg(instance).Add();
			return (int)_values.Next("selected");
		}

		public void ReportRange(uint id, uint label) => Machine.Call(0x0061CDB0).Arg(id).Arg(label).Add();
		public void StepFrame(uint instance) => Machine.Call(0x0061347C).Ecx(instance).Add();

		public int IsActorWithin(uint instance, float squaredRange)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(squaredRange).Add();
			return (int)_values.Next("within");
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

		public void SubtractVector(Span<float> vector, uint other) =>
			Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Edx(other).Data<float>(vector).Data(other, 12).Add();

		public void AddVector(uint vector, uint other) => Machine.Call(0x0082EBAC).Ecx(vector).Edx(other).Data(vector, 12).Data(other, 12).Add();

		public float VectorLength(ReadOnlySpan<float> vector)
		{
			Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data(vector).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("lengths"));
		}

		public float Distance(uint first, uint second)
		{
			Machine.Call(0x00836208).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public uint StepAngle(uint current, uint target, uint step)
		{
			Machine.Call(0x007A8C74).Arg(current).Arg(target).Arg(step).Add();
			return _values.Next("steps");
		}

		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082DF5C).Ecx(matrix).Edx(x).Arg(y).Arg(z).Add();

		public void TransformVector(uint matrix, ReadOnlySpan<float> source, Span<float> destination)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source).Add();
			KurageTransformedVector.CopyTo(destination);
		}

		public void PopMatrices(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void SetColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void DrawBlendedModel(uint model, uint motion, uint secondMotion, uint frame) => Machine.Call(0x008304E0).Arg(model).Arg(motion).Arg(secondMotion).Arg(frame).Add();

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
	public void Kurage_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062C11C_kurage.json", 91, m =>
		{
			var host = new KurageHost(m);
			switch (m.Entry)
			{
				case 0x0062C11C: KurageObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062C140: KurageObject.Destroy(m.Ecx, m, host); break;
				case 0x0062C190: KurageObject.ReleaseArchive(m, host); break;
				case 0x0062C22C: Assert.Equal(m.Eax, KurageObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062C330: KurageObject.Draw(m.Ecx, m, host); break;
				case 0x0062CE8C: KurageObject.TurnBackWhenFar(m.Ecx, m, host); break;
				case 0x0062CEC0: KurageObject.FleeWhenActorNear(m.Ecx, m, host); break;
				case 0x0062CEE4: KurageObject.TurnToHeading(m.Ecx, m, host); break;
				case 0x0062CF68: KurageObject.ReportRangesWhenSelected(m.Ecx, host); break;
				case 0x0062CFA8: KurageObject.Load(m, host); break;
				case 0x0062D02C: KurageObject.ResetState(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void KurageUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062C448_kurage_update.json", 184, m =>
		{
			var host = new KurageHost(m);
			KurageObject.Update(m.Ecx, m, host);
		});

	private sealed class LightMachineHost(LowRangeVector machine) : RecordingObjectHost(machine), ILightMachineHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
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

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void DrawLightSprite(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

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
	public void LightMachine_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062D0D0_light_machine.json", 32, m =>
		{
			var host = new LightMachineHost(m);
			switch (m.Entry)
			{
				case 0x0062D0D0: LightMachineObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062D0F4: LightMachineObject.Destroy(m.Ecx, m, host); break;
				case 0x0062D144: LightMachineObject.Draw(m.Ecx, m, host); break;
				case 0x0062D1EC: LightMachineObject.Update(m.Ecx, m, host); break;
				case 0x0062D224: LightMachineObject.ReleaseArchive(m, host); break;
				case 0x0062D2BC: Assert.Equal(m.Eax, LightMachineObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0062D44C: LightMachineObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
