using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class EmitterEffectTestHost : RecordingObjectHost, IEmitterEffectHost
	{
		private readonly ReplayedValues _values;

		public EmitterEffectTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Next(0x005CABA4);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public uint IsTaskLive(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Next(0x008173B4);
		}

		public void SetEffectPosition(uint task, uint position) => Machine.Call(0x00508DB8).Ecx(task).Arg(position).Data(position, 12).Add();

		public void SetEffectVector(uint task, uint vector) => Machine.Call(0x00508DD0).Ecx(task).Arg(vector).Data(vector, 12).Add();

		public void SetEffectShown(uint task, uint value) => Machine.Call(0x00508DAC).Ecx(task).Arg(value).Add();

		public void SetEffectMatrix(uint task, uint matrix) => Machine.Call(0x00508DEC).Ecx(task).Arg(matrix).Add();

		public void SetEffectPriority(uint task, uint priority) => Machine.Call(0x00508F08).Ecx(task).Arg(priority).Add();

		public uint CreateEffectTask(uint position, uint vector, int effect, uint flags)
		{
			Machine.Call(0x00509DC4).Arg(position).Arg(vector).Arg(effect).Arg(flags).Data(position, 12).Data(vector, 12).Add();
			return Next(0x00509DC4);
		}

		public void TransformPoint(uint matrix, uint point, uint destination) =>
			Machine.Call(0x00830AA0).Ecx(matrix).Edx(point).Arg(destination).Data(point, 12).Add();

		public float SignedSquareRoot(float value)
		{
			Machine.Call(0x0082DC9C).Arg(value).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082DC9C));
		}

		public void AddVector(uint vector, uint addend) => Machine.Call(0x0082EBAC).Ecx(vector).Edx(addend).Data(vector, 12).Data(addend, 12).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void ConstructEmitterBase(uint instance, uint taskList, uint definition) => Machine.Call(0x00660A1C).Ecx(instance).Arg(taskList).Arg(definition).Add();

		public uint IsEffectIdValid(int effect)
		{
			Machine.Call(0x00660CE4).Arg(effect).Add();
			return Next(0x00660CE4);
		}

		public void StartEffect(uint instance) => Machine.Call(0x00660D00).Ecx(instance).Add();

		public uint IsFlaggedSuppressed(uint instance)
		{
			Machine.Call(0x00660F20).Ecx(instance).Add();
			return Next(0x00660F20);
		}

		public void RestartCounters(uint instance) => Machine.Call(0x00660F38).Ecx(instance).Add();

		public void DebugPrint(ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(0x0061CDB0);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
		}

		public int GetFileSize(uint name)
		{
			Machine.Call(0x005B9328).Arg(name).Add();
			return unchecked((int)Next(0x005B9328));
		}

		public void ReadFile(uint name, uint buffer) => Machine.Call(0x005B9910).Arg(name).Arg(buffer).Add();

		public uint OperatorNew(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void CopyMemory(uint destination, ReadOnlySpan<byte> source) =>
			Machine.Call(0x0086B6B8).Arg(destination).Arg(LowRangeCall.Stack).Arg(source.Length).Data(source).Add();
	}

	[Fact]
	public void EmitterEffectObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00660F68_emitter_effect.json", 281, m =>
		{
			var host = new EmitterEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x00660F68: EmitterEffectObjects.Update(m.Ecx, m, host); break;
				case 0x00660FD4: EmitterEffectObjects.UpdateCounting(m.Ecx, m, host); break;
				case 0x00661054: EmitterEffectObjects.TickLifetime(m.Ecx, m, host); break;
				case 0x0066107C: EmitterEffectObjects.ShowEffect(m.Ecx, m, host); break;
				case 0x006610A0: EmitterEffectObjects.UpdateFlagged(m.Ecx, m, host); break;
				case 0x00661124: EmitterEffectObjects.Place(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066167C: EmitterEffectObjects.HideEffect(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EmitterEffectFactories_MatchUnicornGolden() =>
		LowRangeVector.Replay("00661158_emitter_effect_factories.json", 34, m =>
		{
			var host = new EmitterEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x00661158: Assert.Equal(m.Eax, EmitterEffectObjects.CreateDefault(m.Arg(0), m, host)); break;
				case 0x006614CC: Assert.Equal(m.Eax, EmitterEffectObjects.CreateFromRecord(m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EmitterEffectTable_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006612A0_emitter_effect_table.json", 38, m =>
		{
			var host = new EmitterEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x006612A0: Assert.Equal(m.Eax, EmitterEffectTable.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00661430: Assert.Equal(m.Eax, EmitterEffectTable.IsLoaded(m.Ecx, m) ? 1u : 0u); break;
				case 0x00661448: Assert.Equal(m.Eax, EmitterEffectTable.CreateEffect(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m, host)); break;
				case 0x0066165C: EmitterEffectObjects.InitializeTuningGlobals(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
