using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>A recording host whose results and filled buffers come from the vector ("rets" and "fills", keyed by callee address).</summary>
	private abstract class ResultsRecordingHost : RecordingObjectHost
	{
		private readonly Dictionary<uint, uint[]> _results = [];
		private readonly Dictionary<uint, uint[]> _fills = [];
		private readonly Dictionary<uint, int> _used = [];

		protected ResultsRecordingHost(LowRangeVector machine) : base(machine)
		{
			Load(machine, "rets", _results);
			Load(machine, "fills", _fills);
		}

		private static void Load(LowRangeVector machine, string name, Dictionary<uint, uint[]> target)
		{
			if (!machine.Vector.TryGetProperty(name, out JsonElement element))
				return;
			foreach (JsonProperty property in element.EnumerateObject())
				target[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		protected uint Next(uint ident)
		{
			if (!_results.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		protected uint[] Fill(uint ident) => _fills[ident];
	}

	private sealed class FlashMarkerTestHost(LowRangeVector machine) : ResultsRecordingHost(machine), IFlashMarkerHost
	{
		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public uint GetBuildMode() { Machine.Call(0x006DC358).Add(); return Next(0x006DC358); }
		public uint StepFlashElement(uint element, uint position) { Machine.Call(0x0057725C).Ecx(element).Arg(position).Add(); return Next(0x0057725C); }
		public void ConstructFlashElement(uint element) => Machine.Call(0x0057713C).Ecx(element).Add();
		public void StartFlashElement(uint element) => Machine.Call(0x0057739C).Ecx(element).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x0066E2E8).Ecx(instance).Arg(parent).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public uint GetArchiveModel(uint archive, int index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(0x005B8610); }
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void ReleaseTextureBinding(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public uint AllocateModelMemory(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return Next(0x008581C5); }

		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument3).Arg(argument4).Arg(argument5).Add();

		public uint LoadTextureArchive(uint name) { Machine.Call(0x008009DC).Arg(name).Add(); return Next(0x008009DC); }

		public void TransformPoint(uint point, Span<float> destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Edx(point).Arg(LowRangeCall.Stack).Data(point, 12).Add();
			for (int index = 0; index < 3; index++)
				destination[index] = BitConverter.UInt32BitsToSingle(Fill(0x00830AA0)[index]);
		}

		public void ProjectPoint(ReadOnlySpan<float> vector, Span<float> output)
		{
			Machine.Call(0x0082F09C).Ecx(0u).Arg("edx=" + LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data<float>(vector).Add();
			for (int index = 0; index < 3; index++)
				output[index] = BitConverter.UInt32BitsToSingle(Fill(0x0082F09C)[index]);
		}

		public float SquaredDistance(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA2C));
		}
	}

	[Fact]
	public void FlashMarkerObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00651644_flash_marker.json", 73, m =>
		{
			var host = new FlashMarkerTestHost(m);
			switch (m.Entry)
			{
				case 0x00651644: FlashMarkerObject.Draw(m.Ecx, m, host); break;
				case 0x00651734: FlashMarkerObject.ReleaseResources(m, host); break;
				case 0x00651778: Assert.Equal(m.Eax, FlashMarkerObject.Create(m.Arg(0), m, host)); break;
				case 0x00651934:
					Assert.Equal(m.Eax, FlashMarkerObject.IsInView(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, host));
					break;
				case 0x00651AA4: FlashMarkerObject.InitializeTuning(m); break;
				case 0x00651AC4: Assert.Equal(m.Eax, FlashMarkerObject.LoadResources(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
