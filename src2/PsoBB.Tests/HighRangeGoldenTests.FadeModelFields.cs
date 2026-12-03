using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FadeModelFieldTestHost(LowRangeVector machine) : ResultsRecordingHost(machine), IFadeModelFieldHost
	{
		uint INativeObjectHost.Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Next(0x005CABA4); }

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void ConstructFade(uint fade) => Machine.Call(0x0057713C).Ecx(fade).Add();
		public void StartFade(uint fade) => Machine.Call(0x0057739C).Ecx(fade).Add();
		public void StepFade(uint fade) => Machine.Call(0x005771A4).Ecx(fade).Add();
		public void DestroyFade(uint fade) => Machine.Call(0x005770EC).Ecx(fade).Add();
		public void SetFadeDecreasing(uint fade) => Machine.Call(0x00577234).Ecx(fade).Add();
		public void SetFadeIncreasing(uint fade) => Machine.Call(0x0057723C).Ecx(fade).Add();
		public uint IsFadeBelowThreshold(uint fade) { Machine.Call(0x00577244).Ecx(fade).Add(); return Next(0x00577244); }
		public uint GetBuildMode() { Machine.Call(0x006DC358).Add(); return Next(0x006DC358); }

		public void TransformPoint(uint point, Span<float> destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Edx(point).Arg(LowRangeCall.Stack).Data(point, 12).Add();
			for (int index = 0; index < 3; index++)
				destination[index] = BitConverter.UInt32BitsToSingle(Fill(0x00830AA0)[index]);
		}

		public uint GetArchiveTextures(uint archive, uint index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next(0x005B8624); }
		public uint GetArchiveModel(uint archive, uint index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(0x005B8610); }
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		public uint CreateSpawnHandle(ReadOnlySpan<uint> record)
		{
			Machine.Call(0x0065F960).Arg(LowRangeCall.Stack).Data(record).Add();
			return Next(0x0065F960);
		}
	}

	[Fact]
	public void FadeModelFieldObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00667C5C_fade_model_narrow.json", 23, m =>
		{
			var host = new FadeModelFieldTestHost(m);
			switch (m.Entry)
			{
				case 0x00667C5C: FadeModelFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00667C80: FadeModelFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x00667DE4: FadeModelFieldObject.Step(m.Ecx, host); break;
				case 0x00667DF0: FadeModelFieldObject.Draw(m.Ecx, m, host); break;
				case 0x00667EC8: Assert.Equal(m.Eax, FadeModelFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x00667F44: Assert.Equal(m.Eax, FadeModelFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void WideFadeModelFieldObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00667D20_fade_model_wide.json", 22, m =>
		{
			var host = new FadeModelFieldTestHost(m);
			switch (m.Entry)
			{
				case 0x00667D20: WideFadeModelFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00667D44: WideFadeModelFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x006680BC: WideFadeModelFieldObject.Draw(m.Ecx, m, host); break;
				case 0x00668194: Assert.Equal(m.Eax, WideFadeModelFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x00668210: Assert.Equal(m.Eax, WideFadeModelFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
