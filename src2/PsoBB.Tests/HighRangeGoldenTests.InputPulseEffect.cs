using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class InputPulseEffectTestHost : RecordingObjectHost, IInputPulseEffectHost
	{
		private readonly ReplayedValues _values;

		public InputPulseEffectTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Next(0x005CABA4);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public uint GetSwatchBeat()
		{
			Machine.Call(0x0077BAB4).Add();
			return Next(0x0077BAB4);
		}

		public void EnsureSharedMember() => Machine.Call(0x00717E44).Add();

		public void SpawnSprite(uint position, int sprite, int flags) =>
			Machine.Call(0x0050B7A4).Arg(position).Arg(sprite).Arg(flags).Data(position, 12).Add();

		public void SpawnSpriteAtLocal(ReadOnlySpan<byte> position, int sprite, int flags) =>
			Machine.Call(0x0050B7A4).Arg(LowRangeCall.Stack).Arg(sprite).Arg(flags).Data(position).Add();

		public void SpawnSimpleSpriteAtLocal(ReadOnlySpan<byte> position, int sprite) =>
			Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(sprite).Data(position).Add();

		public void SetShakeLevel(int level) => Machine.Call(0x004D4288).Arg(level).Add();

		public void PlaySound(int sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public uint CreateEffectTask(uint position, ReadOnlySpan<byte> vector, int effect, int mode)
		{
			Machine.Call(0x00509DC4).Arg(position).Arg(LowRangeCall.Stack).Arg(effect).Arg(mode).Data(position, 12).Data(vector).Add();
			return Next(0x00509DC4);
		}

		public void SetEffectPosition(uint task, uint position) => Machine.Call(0x00508DB8).Ecx(task).Arg(position).Data(position, 12).Add();

		public void ConstructBurstEffect(uint instance, uint position, uint kind, uint sprite, uint flags, uint parent) =>
			Machine.Call(0x006EB9F8).Ecx(instance).Arg(position).Arg(kind).Arg(sprite).Arg(flags).Arg(parent).Data(position, 12).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();

		public void ScaleMatrixByFactors(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();

		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();

		public void DrawTransformedModel(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next(0x008009DC);
		}
	}

	[Fact]
	public void InputPulseController_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00666AD0_input_pulse_controller.json", 13, m =>
		{
			var host = new InputPulseEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x00666AD0: InputPulseEffectObjects.ClearButtonMask(m); break;
				case 0x00666AE4: Assert.Equal(m.Eax, InputPulseEffectObjects.CreateController(m, host)); break;
				case 0x00666B54: Assert.Equal(m.Eax, InputPulseEffectObjects.ConstructController(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00666BC8: InputPulseEffectObjects.InitializeTuningGlobals(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void InputPulseStep_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00666BE8_input_pulse_step.json", 88, m =>
		{
			var host = new InputPulseEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x00666BE8: InputPulseEffectObjects.RunPulseStep(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void InputPulseObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00666F90_input_pulse_objects.json", 164, m =>
		{
			var host = new InputPulseEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x00666F90: InputPulseEffectObjects.DrawPulse(m.Ecx, m, host); break;
				case 0x00667090: InputPulseEffectObjects.UpdatePulse(m.Ecx, m, host); break;
				case 0x00667128: InputPulseEffectObjects.DestroyPulse(m.Ecx, m, host); break;
				case 0x00667178: Assert.Equal(m.Eax, InputPulseEffectObjects.ConstructPulse(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m, host)); break;
				case 0x006671CC: Assert.Equal(m.Eax, InputPulseEffectObjects.ConstructPulsePlain(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m, host)); break;
				case 0x00667220: InputPulseEffectObjects.DrawBurst(m.Ecx, m, host); break;
				case 0x006672AC: InputPulseEffectObjects.UpdateBurst(m.Ecx, m, host); break;
				case 0x00667494: InputPulseEffectObjects.DestroyBurst(m.Ecx, m, host); break;
				case 0x00667500: Assert.Equal(m.Eax, InputPulseEffectObjects.ConstructBurst(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m, host)); break;
				case 0x006676CC: InputPulseEffectObjects.DeletingDestroyPulse(m.Ecx, m.Arg(0), m, host); break;
				case 0x006676F0: InputPulseEffectObjects.DeletingDestroyBurst(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void InputPulseResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("00667570_input_pulse_resources.json", 3, m =>
		{
			var host = new InputPulseEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x00667570: InputPulseEffectObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
