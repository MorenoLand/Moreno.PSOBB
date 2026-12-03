using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ShatterPairHost(LowRangeVector machine) : RecordingObjectHost(machine), IShatterPairHost
	{
		private readonly ReplayedValues _values = new(machine);
		private uint _debugStackWord;

		private uint Next(uint address) => _values.Next($"call_{address:X8}");

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void ConstructFieldObject(uint instance, uint first, uint second) => Machine.Call(0x0064DF84).Ecx(instance).Arg(first).Arg(second).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void InitializeColliderTemplate(uint instance, uint template, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveTextureList(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next(0x005B8624);
		}

		public void ShowDebugText(uint id, uint text)
		{
			Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(_debugStackWord).Add();
			_debugStackWord = id;
		}

		public void ShowDebugValue(uint id, uint text, uint value)
		{
			Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(value).Add();
			_debugStackWord = id;
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void EnableRenderState() => Machine.Call(0x0082DAB0).Add();
		public void SendEntityRecord(uint instance, ReadOnlySpan<byte> record) => Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();
		public void BroadcastRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void MarkEntityUpdated(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void StartEffect(uint position, uint effect, uint third) => Machine.Call(0x0050B7A4).Arg(position).Arg(effect).Arg(third).Add();

		public void ConstructFragment(uint fragment, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(fragment).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void PlayBreakSound(uint instance) => Machine.Call(0x0064DE10).Ecx(instance).Add();

		public uint AllocateArchiveMemory(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
	}

	[Fact]
	public void ShatterPairConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("00652714_shatter_pair_construct.json", 38, m =>
		{
			var host = new ShatterPairHost(m);
			switch (m.Entry)
			{
				case 0x00652714: Assert.Equal(m.Eax, ShatterPairBaseObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00652E34: Assert.Equal(m.Eax, ShatterPairObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00652804: ShatterPairObject.LoadModels(m.Ecx, m, host); break;
				case 0x006527D0: ShatterPairObject.ShowDebugReadout(m.Ecx, m, host); break;
				case 0x00652DB8: Assert.Equal(m.Eax, ShatterPairObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ShatterPairDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("00652948_shatter_pair_draw.json", 54, m =>
		{
			var host = new ShatterPairHost(m);
			switch (m.Entry)
			{
				case 0x00652948: ShatterPairObject.Draw(m.Ecx, m, host); break;
				case 0x006529B4: ShatterPairObject.AnnounceLinkedState(m.Ecx, m, host); break;
				case 0x00652AA8: ShatterPairObject.HandleBreakRequest(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00652B38: ShatterPairObject.SpawnFragments(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ShatterPairArchives_MatchUnicornGolden() =>
		LowRangeVector.Replay("00652EF8_shatter_pair_archives.json", 5, m =>
		{
			var host = new ShatterPairHost(m);
			switch (m.Entry)
			{
				case 0x00652EF8: ShatterPairObject.InitializeTuningGlobals(m); break;
				case 0x00652F18: Assert.Equal(m.Eax, ShatterPairObject.CreatePrimaryArchive(m, host)); break;
				case 0x00652FB4: Assert.Equal(m.Eax, ShatterPairObject.CreateAlternateArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
