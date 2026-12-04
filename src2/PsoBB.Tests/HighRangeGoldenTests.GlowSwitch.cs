using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class GlowSwitchHost : RecordingObjectHost, IGlowSwitchHost
	{
		private readonly ReplayedValues _values;

		public GlowSwitchHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("allocation");
		}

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

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("switch");
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)_values.Next("area");
		}

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public void BindTextureList(uint textures) => Machine.Call(0x0081A9B8).Arg(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082DF5C).Ecx(matrix).Edx(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleByVector(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void SetColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
	}

	private static void ReplayGlow(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new GlowSwitchHost(m);
			switch (m.Entry)
			{
				case 0x006240EC: GlowSwitchObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00624110: GlowSwitchObject.Destroy(m.Ecx, m, host); break;
				case 0x00624160: GlowSwitchMarker.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00624184: GlowSwitchMarker.Destroy(m.Ecx, m, host); break;
				case 0x00624250: Assert.Equal(m.Eax, GlowSwitchObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00624320: GlowSwitchObject.Initialize(m.Ecx, m, host); break;
				case 0x00624514: GlowSwitchObject.Draw(m.Ecx, m, host); break;
				case 0x00624628: GlowSwitchObject.Update(m.Ecx, m, host); break;
				case 0x00624870: Assert.Equal(m.Eax, GlowSwitchMarker.Construct(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x00624908: GlowSwitchMarker.PlaySound(m.Ecx, m, host); break;
				case 0x006249BC: GlowSwitchMarker.Update(m.Ecx, m, host); break;
				case 0x006249E0: GlowSwitchObject.InitializeStep(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GlowSwitch_MatchesUnicornGolden() => ReplayGlow("006240EC_glow_switch.json", 106);

	[Fact]
	public void GlowSwitchDecoder_MatchesUnicornGolden() => ReplayGlow("00624320_glow_decoder.json", 48);

	[Fact]
	public void GlowSwitchUpdate_MatchesUnicornGolden() => ReplayGlow("00624628_glow_update.json", 170);
}
