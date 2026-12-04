using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>Replays the values a vector lists under a name (a single number or a list), repeating the last.</summary>
	private sealed class ReplayedValues(LowRangeVector machine)
	{
		private readonly Dictionary<string, int> _next = [];

		public uint Next(string name)
		{
			if (!machine.Vector.TryGetProperty(name, out JsonElement element))
				return 0;
			uint[] values = element.ValueKind == JsonValueKind.Array ? element.EnumerateArray().Select(e => e.GetUInt32()).ToArray() : [element.GetUInt32()];
			if (values.Length == 0)
				return 0;
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}
	}

	private sealed class MekatomboHost(LowRangeVector machine) : RecordingObjectHost(machine), IMekatomboHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void DestroyParent(uint instance) => Machine.Call(0x00622F58).Ecx(instance).Add();
		public void ConstructParent(uint instance) => Machine.Call(0x00623690).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x0061CDB0:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public float Sine(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("sines"));
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return (int)_values.Next("rand");
		}

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public void StepFrame(uint instance) => Machine.Call(0x0061347C).Ecx(instance).Add();
		public void StepTurn(uint instance) => Machine.Call(0x006239EC).Ecx(instance).Add();
		public void StepState0(uint instance) => Machine.Call(0x0062333C).Ecx(instance).Add();
		public void StepState1(uint instance) => Machine.Call(0x006232B0).Ecx(instance).Add();
		public void StepState2(uint instance) => Machine.Call(0x00623070).Ecx(instance).Add();
		public void StepState3(uint instance) => Machine.Call(0x00623028).Ecx(instance).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void SetNodeCallback(uint callback) => Machine.Call(0x0082FAC4).Ecx(callback).Add();
		public void DrawPosedModel(uint root, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(root).Edx(motion).Arg(frame).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void AddMotionEntry(uint id, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion) =>
			Machine.Call(0x0060895C).Arg(id).Arg(model).Arg(textures).Arg(recordValue).Arg(height).Arg(LowRangeCall.Stack).Data(motion).Add();
	}

	[Fact]
	public void Mekatombo_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006238C0_mekatombo.json", 71, m =>
		{
			var host = new MekatomboHost(m);
			switch (m.Entry)
			{
				case 0x006238C0: MekatomboObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006238E4: MekatomboObject.Destroy(m.Ecx, m, host); break;
				case 0x00623934: MekatomboObject.NodeCallback(m, host); break;
				case 0x0062395C: MekatomboObject.Update(m.Ecx, m, host); break;
				case 0x00623C64: MekatomboObject.Draw(m.Ecx, m, host); break;
				case 0x00623D18: MekatomboObject.ReleaseArchive(m, host); break;
				case 0x00623DB0: Assert.Equal(m.Eax, MekatomboObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00623F70: MekatomboObject.InitializeConstants(m); break;
				case 0x00623FEC: MekatomboObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
