using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ProximityMotionObjectHost : RecordingObjectHost, IProximityMotionObjectHost
	{
		private readonly ReplayedValues _values;

		public ProximityMotionObjectHost(LowRangeVector machine) : base(machine) => _values = new ReplayedValues(machine);

		public void ConstructMotionBase(uint instance, uint parent, uint spawn, uint scale) =>
			Machine.Call(0x006460D8).Ecx(instance).Arg(parent).Arg(spawn).Arg(scale).Add();

		public uint GetModel(uint index)
		{
			Machine.Call(0x00645AE8).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetMotion(uint index)
		{
			Machine.Call(0x00645B00).Arg(index).Add();
			return _values.Next("motions");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x00645FEC:
					Machine.Call(function).Ecx(instance).Add();
					return _values.Next("visible");
				case 0x00645FB8:
				case 0x00645F88:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x006470E0:
					return ProximityMotionObjects.IsPlayerNearObject(instance, BitConverter.UInt32BitsToSingle(arguments[0]), Machine, this);
				case 0x006464AC:
					ProximityMotionObjects.PlayStopSound(instance, Machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();

		public uint PlaySound(uint sound, uint position, uint first, uint second)
		{
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();
			return _values.Next("handles");
		}

		public void SetSoundParameter(uint sound, uint value, uint flag) => Machine.Call(0x00814664).Arg(sound).Arg(value).Arg(flag).Add();

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return _values.Next("modes");
		}

		public uint GetSessionKind()
		{
			Machine.Call(0x0078B1C4).Add();
			return _values.Next("sessions");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("players");
		}

		public uint TestPlayerWord(uint value)
		{
			Machine.Call(0x00807E20).Arg(value).Add();
			return _values.Next("flags");
		}

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}
	}

	[Fact]
	public void ProximityMotionObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("006462D4_proximity_motion_objects.json", 164, m =>
		{
			var host = new ProximityMotionObjectHost(m);
			switch (m.Entry)
			{
				case 0x006462D4: Assert.Equal(m.Eax, ProximityMotionObjects.ConstructPlain(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00646360: ProximityMotionObjects.DrawPlain(m.Ecx, m, host); break;
				case 0x006463C0: ProximityMotionObjects.UpdateSound(m.Ecx, m, host); break;
				case 0x00646410: ProximityMotionObjects.AdvanceFrame(m.Ecx, m, host); break;
				case 0x00646478: ProximityMotionObjects.PlayLoopSound(m.Ecx, m, host); break;
				case 0x006464AC: ProximityMotionObjects.PlayStopSound(m.Ecx, m, host); break;
				case 0x0064654C: Assert.Equal(m.Eax, ProximityMotionObjects.ConstructSound(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006465D8: ProximityMotionObjects.UpdateStopped(m.Ecx, m, host); break;
				case 0x00646614: Assert.Equal(m.Eax, ProximityMotionObjects.IsAnimationEnabled(m, host)); break;
				case 0x00646670: ProximityMotionObjects.DrawSound(m.Ecx, m, host); break;
				case 0x00646770: Assert.Equal(m.Eax, ProximityMotionObjects.ConstructLowered(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006467FC: ProximityMotionObjects.RunStep(m.Ecx, m, host); break;
				case 0x00646804: ProximityMotionObjects.DrawLowered(m.Ecx, m, host); break;
				case 0x006470B4: ProximityMotionObjects.InitializeScaleGlobals(m); break;
				case 0x006470E0: Assert.Equal(m.Eax, ProximityMotionObjects.IsPlayerNearObject(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host)); break;
				case 0x006470F0: Assert.Equal(m.Eax, ProximityMotionObjects.IsPlayerNear(m.Arg(0), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
