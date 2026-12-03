using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class TriModelHost(LowRangeVector machine) : RecordingObjectHost(machine), ITriModelHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocations");
		}

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void InitializeColliderRecord(uint instance, ReadOnlySpan<uint> record, int count) =>
			Machine.Call(0x007B9A88).Ecx(instance).Arg(LowRangeCall.Stack).Arg(count).Data(record).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"call_{function:X8}");
		}

		public uint SpawnChildTask(ReadOnlySpan<uint> position, int kind)
		{
			Machine.Call(0x00509590).Arg(LowRangeCall.Stack).Arg(kind).Data(position).Add();
			return _values.Next("spawned");
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void TranslateMatrixBy(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();

		public uint GetPartModel(int index)
		{
			Machine.Call(0x00645AE8).Arg(index).Add();
			return _values.Next("part_model");
		}

		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawModelRecord(uint record) => Machine.Call(0x0082E1E8).Arg(record).Add();
		public void DrawModelRecordSecondPath(uint record) => Machine.Call(0x0082E760).Arg(record).Add();
		public void DrawMotionRecord(uint record, uint motion, uint frame) => Machine.Call(0x00830A28).Arg(record).Arg(motion).Arg(frame).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void SelectDrawPassThree() => Machine.Call(0x007A954C).Add();
		public void SelectDrawPassTwo() => Machine.Call(0x007A9558).Add();
		public void SelectDrawPassZero() => Machine.Call(0x007A9564).Add();
		public void ConstructSiblingObject(uint instance, uint parent, uint spawn) => Machine.Call(0x0064835C).Ecx(instance).Arg(parent).Arg(spawn).Add();
	}

	[Fact]
	public void TriModelSwing_MatchUnicornGolden() =>
		LowRangeVector.Replay("006472C8_tri_model_swing.json", 114, m =>
		{
			var host = new TriModelHost(m);
			switch (m.Entry)
			{
				case 0x006472C8: TriModelSwing.Step(m.Ecx, m); break;
				case 0x00647394: TriModelSwing.Draw(m.Ecx, m, host); break;
				case 0x00647404: TriModelSwing.Reset(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TriModelDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064741C_tri_model_destructors.json", 95, m =>
		{
			var host = new TriModelHost(m);
			switch (m.Entry)
			{
				case 0x0064741C: TriModelObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006474FC: TriModelObjects.Destroy(m.Ecx, m, host); break;
				case 0x00647440: TriModelObjects.DeletingDestroyB2FE58(m.Ecx, m.Arg(0), m, host); break;
				case 0x00647464: TriModelObjects.DestroyB2FE58(m.Ecx, m, host); break;
				case 0x0064756C: TriModelObjects.DeletingDestroyB2FE88(m.Ecx, m.Arg(0), m, host); break;
				case 0x00647590: TriModelObjects.DestroyB2FE88(m.Ecx, m, host); break;
				case 0x00647604: TriModelObjects.DeletingDestroyB2FEB8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00647628: TriModelObjects.DestroyB2FEB8(m.Ecx, m, host); break;
				case 0x0064769C: TriModelObjects.DeletingDestroyB2FEE8(m.Ecx, m.Arg(0), m, host); break;
				case 0x006476C0: TriModelObjects.DestroyB2FEE8(m.Ecx, m, host); break;
				case 0x00647710: TriModelObjects.DeletingDestroyB2FF14(m.Ecx, m.Arg(0), m, host); break;
				case 0x00647734: TriModelObjects.DestroyB2FF14(m.Ecx, m, host); break;
				case 0x00647784: TriModelObjects.DeletingDestroyB2FF40(m.Ecx, m.Arg(0), m, host); break;
				case 0x006477A8: TriModelObjects.DestroyB2FF40(m.Ecx, m, host); break;
				case 0x0064781C: TriModelObjects.DeletingDestroyB2FF70(m.Ecx, m.Arg(0), m, host); break;
				case 0x00647840: TriModelObjects.DestroyB2FF70(m.Ecx, m, host); break;
				case 0x00647890: TriModelObjects.DeletingDestroyB2FFA4(m.Ecx, m.Arg(0), m, host); break;
				case 0x006478B4: TriModelObjects.DestroyB2FFA4(m.Ecx, m, host); break;
				case 0x00647904: TriModelObjects.DeletingDestroyB2FFD0(m.Ecx, m.Arg(0), m, host); break;
				case 0x00647928: TriModelObjects.DestroyB2FFD0(m.Ecx, m, host); break;
				case 0x00647978: TriModelObjects.DeletingDestroyB30000(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064799C: TriModelObjects.DestroyB30000(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TriModelConstructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00647A08_tri_model_constructors.json", 50, m =>
		{
			var host = new TriModelHost(m);
			switch (m.Entry)
			{
				case 0x00647A84: Assert.Equal(m.Eax, TriModelObjects.ConstructB2FE58(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00647D5C: Assert.Equal(m.Eax, TriModelObjects.ConstructB2FE88(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00648050: Assert.Equal(m.Eax, TriModelObjects.ConstructB2FEB8(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00647A08: Assert.Equal(m.Eax, TriModelObjects.CreateB2FE58(m.Arg(0), m, host)); break;
				case 0x00647CE0: Assert.Equal(m.Eax, TriModelObjects.CreateB2FE88(m.Arg(0), m, host)); break;
				case 0x00647FD4: Assert.Equal(m.Eax, TriModelObjects.CreateB2FEB8(m.Arg(0), m, host)); break;
				case 0x006482E0: Assert.Equal(m.Eax, TriModelObjects.CreateSibling(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TriModelSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("00647C30_tri_model_steps.json", 51, m =>
		{
			switch (m.Entry)
			{
				case 0x00647C30: TriModelObjects.StepB2FE58(m.Ecx, m); break;
				case 0x00647ED0: TriModelObjects.StepB2FE88(m.Ecx, m); break;
				case 0x006481C4: TriModelObjects.StepB2FEB8(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TriModelDraws_MatchUnicornGolden() =>
		LowRangeVector.Replay("00647C68_tri_model_draws.json", 21, m =>
		{
			var host = new TriModelHost(m);
			switch (m.Entry)
			{
				case 0x00647C68: TriModelObjects.DrawB2FE58(m.Ecx, m, host); break;
				case 0x00647F30: TriModelObjects.DrawB2FE88(m.Ecx, m, host); break;
				case 0x00648224: TriModelObjects.DrawB2FEB8(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
