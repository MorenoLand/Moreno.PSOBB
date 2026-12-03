using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The stub results the generator recorded in a vector, handed out in call order (the last one repeats).</summary>
	private sealed class BlockCueRecordedResults
	{
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];

		public BlockCueRecordedResults(LowRangeVector machine)
		{
			if (machine.Vector.TryGetProperty("rets", out JsonElement element))
				foreach (JsonProperty property in element.EnumerateObject())
					_values[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		public uint Next(uint ident)
		{
			if (!_values.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}
	}

	/// <summary>The recording host of the switch rise blocks; the stub results and the transformed and projected records come from the vector.</summary>
	private sealed class SwitchRiseBlockHost : ISwitchRiseBlockHost
	{
		private readonly LowRangeVector _machine;
		private readonly BlockCueRecordedResults _results;
		private readonly uint[] _view = [0, 0, 0];
		private readonly uint[] _screen = [0, 0];

		public SwitchRiseBlockHost(LowRangeVector machine)
		{
			_machine = machine;
			_results = new BlockCueRecordedResults(machine);
			if (machine.Vector.TryGetProperty("view", out JsonElement view))
				_view = view.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
			if (machine.Vector.TryGetProperty("screen", out JsonElement screen))
				_screen = screen.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		private LowRangeCall Call(uint ident) => _machine.Call(ident);

		public uint Allocate(int size)
		{
			Call(0x005CABA4).Arg(size).Add();
			return _results.Next(0x005CABA4);
		}

		public void Free(uint pointer) => Call(0x005C2F74).Arg(pointer).Add();

		public uint AllocateArchive(int size)
		{
			Call(0x008581C5).Arg(size).Add();
			return _results.Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint kind, uint name, uint first, uint second, uint third) =>
			Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(name).Arg(first).Arg(second).Arg(third).Add();

		public void DeleteArchive(uint archive, uint flags) => Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void ConstructAnimatedObject(uint instance, uint parent) => Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void DestroyBlockBase(uint instance) => Call(0x0065B710).Ecx(instance).Add();
		public void ApplySetData(uint instance, uint record) => Call(0x007BA33C).Ecx(instance).Arg(record).Add();

		public uint IsSwitchFlagSet(uint flag)
		{
			Call(0x00816EEC).Arg(flag).Add();
			return _results.Next(0x00816EEC);
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _results.Next(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _results.Next(0x005B8624);
		}

		public void InitializeColliders(uint instance, uint template, uint count) => Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void RegisterEntity(uint instance) => Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Call(0x007B9C8C).Ecx(instance).Add();
		public void EnableCollider(uint instance, uint index, uint flags) => Call(0x007B52C4).Ecx(instance).Arg(index).Arg(flags).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function == 0x0065B980)
				return SwitchRiseBlockObjects.CheckDrawRange(instance, BitConverter.UInt32BitsToSingle(arguments[0]), BitConverter.UInt32BitsToSingle(arguments[1]), _machine, this);
			LowRangeCall call = Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _results.Next(function);
		}

		public void PushMatrix() => Call(0x0082D7B0).Add();
		public void PopMatrix() => Call(0x0082DA80).Add();
		public void Translate(uint vector) => Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Call(0x00831758).Ecx(model).Add();
		public void DrawMotionModel(uint model, uint motion, uint frame) => Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();

		public float SquaredDistance(uint first, uint second)
		{
			Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_results.Next(0x0078EA50));
		}

		public void TransformPoint(uint matrix, uint point, Span<uint> result)
		{
			Call(0x00830AA0).Ecx(matrix).Edx(point).Arg(LowRangeCall.Stack).Data(point, 12).Add();
			_view.CopyTo(result);
		}

		public void ProjectPoint(ReadOnlySpan<uint> point, Span<uint> result)
		{
			Call(0x0082F09C).Ecx("00000000 edx=" + LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(point).Add();
			_screen.CopyTo(result);
		}
	}

	[Fact]
	public void SwitchRiseBlocks_Destroy_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065B784_switch_rise_destroy.json", 13, m =>
		{
			var host = new SwitchRiseBlockHost(m);
			switch (m.Entry)
			{
				case 0x0065B784: SwitchRiseBlockObjects.DestroySecond(m.Ecx, m, host); break;
				case 0x0065B810: SwitchRiseBlockObjects.DestroyThird(m.Ecx, m, host); break;
				case 0x0065B7EC: SwitchRiseBlockObjects.DeleteThird(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SwitchRiseBlocks_Step_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065B878_switch_rise_step.json", 46, m => SwitchRiseBlockObjects.Step(m.Ecx, m, new SwitchRiseBlockHost(m)));

	[Fact]
	public void SwitchRiseBlocks_Range_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065B980_switch_rise_range.json", 103, m =>
			Assert.Equal(m.Eax, SwitchRiseBlockObjects.CheckDrawRange(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, new SwitchRiseBlockHost(m))));

	[Fact]
	public void SwitchRiseBlocks_Draw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065B918_switch_rise_draw.json", 26, m => SwitchRiseBlockObjects.Draw(m.Ecx, m, new SwitchRiseBlockHost(m)));

	[Fact]
	public void SwitchRiseBlocks_Archives_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065BB5C_switch_rise_archives.json", 18, m =>
		{
			var host = new SwitchRiseBlockHost(m);
			switch (m.Entry)
			{
				case 0x0065BB5C: SwitchRiseBlockObjects.ReleaseFirstArchive(m, host); break;
				case 0x0065BD8C: SwitchRiseBlockObjects.ReleaseSecondArchive(m, host); break;
				case 0x0065BEF8: SwitchRiseBlockObjects.ReleaseThirdArchive(m, host); break;
				case 0x0065C178: Assert.Equal(m.Eax, SwitchRiseBlockObjects.LoadFirstArchive(m, host)); break;
				case 0x0065C0F4: Assert.Equal(m.Eax, SwitchRiseBlockObjects.LoadSecondArchive(m, host)); break;
				case 0x0065C070: Assert.Equal(m.Eax, SwitchRiseBlockObjects.LoadThirdArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SwitchRiseBlocks_Construct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065BB7C_switch_rise_construct.json", 47, m =>
		{
			var host = new SwitchRiseBlockHost(m);
			switch (m.Entry)
			{
				case 0x0065BCA0: Assert.Equal(m.Eax, SwitchRiseBlockObjects.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065BBF8: Assert.Equal(m.Eax, SwitchRiseBlockObjects.ConstructFirst(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065BE28: Assert.Equal(m.Eax, SwitchRiseBlockObjects.ConstructSecond(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065BF94: Assert.Equal(m.Eax, SwitchRiseBlockObjects.ConstructThird(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065BB7C: Assert.Equal(m.Eax, SwitchRiseBlockObjects.CreateFirst(m.Arg(0), m, host)); break;
				case 0x0065BDAC: Assert.Equal(m.Eax, SwitchRiseBlockObjects.CreateSecond(m.Arg(0), m, host)); break;
				case 0x0065BF18: Assert.Equal(m.Eax, SwitchRiseBlockObjects.CreateThird(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
