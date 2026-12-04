using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldPropTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldPropHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint NextAllocation() => _values.Next("allocation");

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint instance, uint spawn) => Machine.Call(0x007BA33C).Ecx(instance).Arg(spawn).Add();
		public void ConstructColliderEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();

		public void InitializeColliders(uint instance, ReadOnlySpan<uint> entry, uint count) =>
			Machine.Call(0x007B9A88).Ecx(instance).Arg(LowRangeCall.Stack).Arg(count).Data(entry).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CreateCollisionHandle(ReadOnlySpan<float> position, uint size)
		{
			Machine.Call(0x00509590).Arg(LowRangeCall.Stack).Arg(size).Data(position).Add();
			return _values.Next("handle");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA468)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
			return _values.Next("check");
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();
		public void DrawModelObject(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawMotionModel(uint model, uint motion, uint frame) => Machine.Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();
		public void SetSpriteFrame(uint sprite, uint first, uint second) => Machine.Call(0x0052DDAC).Ecx(sprite).Arg(first).Arg(second).Add();

		public void DrawGroundMark(ReadOnlySpan<float> position, ReadOnlySpan<float> direction, uint yaw, ReadOnlySpan<float> scale) =>
			Machine.Call(0x00520D18).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(yaw).Arg(LowRangeCall.Stack).Data(position).Data(direction).Data(scale).Add();

		public void NoteDebug(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Add();

		// The note fixture's no-op stub logs two arguments (the same address is also called with two), the effect fixture's logs four.
		public void StartEffect(uint position, uint velocity, ReadOnlySpan<float> vector, ReadOnlySpan<float> colour)
		{
			LowRangeCall call = Machine.Call(0x0061CDB0).Arg(position).Arg(velocity);
			if (Machine.Entry != 0x006490B4)
				call.Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(vector).Data(colour);
			call.Add();
		}

		public uint IsEmitterActive(uint instance)
		{
			Machine.Call(0x0064948C).Ecx(instance).Add();
			return _values.Next("pending");
		}

		public void SubtractVector(Span<float> vector, uint other) =>
			Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Edx(other).Data(vector).Data(other, 12).Add();

		public float NormalizeVector(Span<float> vector)
		{
			Machine.Call(0x00782868).Arg(LowRangeCall.Stack).Data(vector).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("lengths"));
		}

		public float DotProduct(ReadOnlySpan<float> vector, uint other)
		{
			Machine.Call(0x0082F9E0).Ecx(LowRangeCall.Stack).Edx(other).Data(vector).Data(other, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("dots"));
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return (int)_values.Next("rands");
		}

		public uint StartTrackedSound(uint position, uint sound, uint flags)
		{
			Machine.Call(0x0050981C).Arg(position).Arg(sound).Arg(flags).Data(position, 12).Add();
			return _values.Next("created");
		}

		public void MoveTrackedSound(uint handle, uint position) => Machine.Call(0x00508DB8).Ecx(handle).Arg(position).Data(position, 12).Add();
		public void PlaySound(uint position, uint sound, uint flags) => Machine.Call(0x0050B7A4).Arg(position).Arg(sound).Arg(flags).Data(position, 12).Add();

		public void PlaySoundWithParameters(uint position, ReadOnlySpan<int> parameters, uint sound, uint flags) =>
			Machine.Call(0x0050BD5C).Arg(position).Arg(LowRangeCall.Stack).Arg(sound).Arg(flags).Data(position, 12).Data(parameters).Add();
	}

	[Fact]
	public void FieldPropStatic_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064835C_fieldprop_static.json", 26, m =>
		{
			var host = new FieldPropTestHost(m);
			switch (m.Entry)
			{
				case 0x0064835C: Assert.Equal(m.Eax, FieldPropObjects.ConstructStaticModelProp(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006483CC: FieldPropObjects.DrawStaticModelProp(m.Ecx, m, host); break;
				case 0x006484A8: Assert.Equal(m.Eax, FieldPropObjects.ConstructSpinningModelProp(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00648518: FieldPropObjects.UpdateSpinningModelProp(m.Ecx, m); break;
				case 0x0064852C: FieldPropObjects.DrawSpinningModelProp(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldPropConstruct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00648608_fieldprop_construct.json", 29, m =>
		{
			var host = new FieldPropTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x00648608: Assert.Equal(m.Eax, FieldPropObjects.ConstructLoopingModelProp(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00648928: Assert.Equal(m.Eax, FieldPropObjects.ConstructClipModelProp(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00648C6C: Assert.Equal(m.Eax, FieldPropObjects.ConstructScrollingModelProp(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00648E00: Assert.Equal(m.Eax, FieldPropObjects.ConstructSoundCueEmitter(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0064858C: Assert.Equal(m.Eax, FieldPropObjects.CreateLoopingModelProp(m.Arg(0), m, host)); break;
				case 0x006488AC: Assert.Equal(m.Eax, FieldPropObjects.CreateClipModelProp(m.Arg(0), m, host)); break;
				case 0x00648BF0: Assert.Equal(m.Eax, FieldPropObjects.CreateScrollingModelProp(m.Arg(0), m, host)); break;
				case 0x00648D84: Assert.Equal(m.Eax, FieldPropObjects.CreateSoundCueEmitter(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldPropLooping_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00648788_fieldprop_looping.json", 54, m =>
		{
			var host = new FieldPropTestHost(m);
			switch (m.Entry)
			{
				case 0x00648788: FieldPropObjects.UpdateLoopingModelProp(m.Ecx, m); break;
				case 0x0064880C: FieldPropObjects.DrawLoopingModelProp(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldPropClip_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00648A38_fieldprop_clip.json", 133, m =>
		{
			var host = new FieldPropTestHost(m);
			switch (m.Entry)
			{
				case 0x00648A38: Assert.Equal(m.Eax, FieldPropObjects.UpdateClipModelProp(m.Ecx, m)); break;
				case 0x00648A54: Assert.Equal(m.Eax, FieldPropObjects.ClipIndex(m.Ecx, m)); break;
				case 0x00648A6C: Assert.Equal(m.Eax, FieldPropObjects.AdvanceClipFrame(m.Ecx, m.Arg(0), m.Arg(1), m)); break;
				case 0x00648ADC: FieldPropObjects.DrawClipModelProp(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldPropScrolling_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00648BDC_fieldprop_scrolling.json", 20, m =>
		{
			var host = new FieldPropTestHost(m);
			switch (m.Entry)
			{
				case 0x00648BDC: FieldPropObjects.NoteClipModelProp(host); break;
				case 0x00648CE4: FieldPropObjects.UpdateScrollingModelProp(m.Ecx, m); break;
				case 0x00648D08: FieldPropObjects.DrawScrollingModelProp(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldPropEmitter_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00648E78_fieldprop_emitter.json", 104, m =>
		{
			var host = new FieldPropTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x0064905C: Assert.Equal(m.Eax, FieldPropObjects.ConstructSoundCue(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x00648E78: FieldPropObjects.UpdateSoundCueEmitter(m.Ecx, m, host); break;
				case 0x006490FC: FieldPropObjects.StartEmitterEffect(m.Ecx, m, host); break;
				case 0x006490B4: FieldPropObjects.NoteSoundCueEmitter(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldPropCue_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00649174_fieldprop_cue.json", 73, m =>
		{
			var host = new FieldPropTestHost(m);
			FieldPropObjects.UpdateSoundCue(m.Ecx, m, host);
		});
}
