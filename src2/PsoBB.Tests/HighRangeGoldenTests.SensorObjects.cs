using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SensorHost : RecordingObjectHost, ISensorObjectsHost
	{
		private readonly LowRangeVector _machine;
		private readonly ReplayedValues _values;

		public SensorHost(LowRangeVector machine) : base(machine)
		{
			_machine = machine;
			_values = new ReplayedValues(machine);
			Allocated = new ReplayedValues(machine).Next("allocation");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x0063654C: OSensor01Object.RaiseStep(instance, _machine); return 0;
				case 0x0063662C: OSensor01Object.LowerStep(instance, _machine); return 0;
				case 0x00636C5C: SensorRObject.LowerStep(instance, _machine); return 0;
				case 0x00636CF8: SensorRObject.RaiseStep(instance, _machine); return 0;
				case 0x00629784:
				case 0x00629814:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x00636218:
					Machine.Call(function).Ecx(instance).Add();
					return _values.Next("ready");
				case 0x00629950:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetCurrentMode()
		{
			Machine.Call(0x00807AC0).Add();
			return _values.Next("mode");
		}

		public void PlayObjectSound(uint sound, uint instance, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(first).Arg(second).Add();

		public void SendSwitchRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void DestroySensorBase(uint instance) => Machine.Call(0x006361C8).Ecx(instance).Add();
		public void ConstructSensorBase(uint instance, uint parent) => Machine.Call(0x00636310).Ecx(instance).Arg(parent).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnFlags(uint instance) => Machine.Call(0x0062974C).Ecx(instance).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModelNode(uint node) => Machine.Call(0x008321D8).Arg(node).Add();
		public void BeginOverlay() => Machine.Call(0x0082DBAC).Add();
		public void EndOverlay() => Machine.Call(0x0082DAB0).Add();

		public uint NewMemory(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return _values.Next("textures");
		}

		public void FreeTextureList(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();
	}

	[Fact]
	public void SensorUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00636344_sensor_update.json", 153, m =>
		{
			var host = new SensorHost(m);
			switch (m.Entry)
			{
				case 0x00636344: SensorPanelCommon.Update(m.Ecx, m, host); break;
				case 0x006363F8: SensorPanelCommon.PlayRaiseSound(m.Ecx, host); break;
				case 0x00636458: SensorPanelCommon.PlayLowerSound(m.Ecx, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void OSensor01Steps_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063654C_sensor01_steps.json", 66, m =>
		{
			var host = new SensorHost(m);
			switch (m.Entry)
			{
				case 0x006364B8: OSensor01Object.InitializeLimits(m); break;
				case 0x00636AD8: OSensor01Object.InitializeFadeStep(m); break;
				case 0x006364D8: OSensor01Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006364FC: OSensor01Object.Destroy(m.Ecx, m, host); break;
				case 0x0063654C: OSensor01Object.RaiseStep(m.Ecx, m); break;
				case 0x0063662C: OSensor01Object.LowerStep(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void OSensor01Fade_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006365B8_sensor01_fade.json", 170, m => OSensor01Object.StepFade(m.Ecx, m));

	[Fact]
	public void OSensor01Draw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00636644_sensor01_draw.json", 34, m => OSensor01Object.Draw(m.Ecx, m, new SensorHost(m)));

	[Fact]
	public void OSensor01Load_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00636888_sensor01_load.json", 24, m =>
		{
			var host = new SensorHost(m);
			switch (m.Entry)
			{
				case 0x00636888: OSensor01Object.Release(m, host); break;
				case 0x00636AE4: OSensor01Object.Load(m, host); break;
				case 0x0063696C: Assert.Equal(m.Eax, OSensor01Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006368F0: Assert.Equal(m.Eax, OSensor01Object.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SensorR_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00636BE8_sensor_r.json", 63, m =>
		{
			var host = new SensorHost(m);
			switch (m.Entry)
			{
				case 0x00636BE8: SensorRObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00636C0C: SensorRObject.Destroy(m.Ecx, m, host); break;
				case 0x00636C5C: SensorRObject.LowerStep(m.Ecx, m); break;
				case 0x00636CF8: SensorRObject.RaiseStep(m.Ecx, m); break;
				case 0x00636D18: SensorRObject.Draw(m.Ecx, m, host); break;
				case 0x00636E7C: SensorRObject.Release(m, host); break;
				case 0x00636F44: Assert.Equal(m.Eax, SensorRObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00636EC8: Assert.Equal(m.Eax, SensorRObject.Create(m.Arg(0), m, host)); break;
				case 0x00637058: SensorRObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void Dokanban_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00637118_dokanban.json", 15, m =>
		{
			var host = new SensorHost(m);
			switch (m.Entry)
			{
				case 0x00637118: DokanbanObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063713C: DokanbanObject.Destroy(m.Ecx, m, host); break;
				case 0x0063718C: DokanbanObject.Release(m, host); break;
				case 0x00637228: Assert.Equal(m.Eax, DokanbanObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006371AC: Assert.Equal(m.Eax, DokanbanObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
