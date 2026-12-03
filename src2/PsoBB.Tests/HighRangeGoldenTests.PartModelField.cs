using System;
using System.Collections.Generic;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PartModelFieldHost : IPartModelFieldHost
	{
		private readonly LowRangeVector _machine;
		private readonly Dictionary<string, Queue<uint>> _queues = [];

		public PartModelFieldHost(LowRangeVector machine)
		{
			_machine = machine;
			foreach (string name in new[] { "allocated", "models", "areas", "exchanged" })
			{
				var queue = new Queue<uint>();
				if (machine.Vector.TryGetProperty(name, out JsonElement values))
					foreach (JsonElement value in values.EnumerateArray())
						queue.Enqueue(value.GetUInt32());
				_queues[name] = queue;
			}
		}

		private uint Next(string name)
		{
			Queue<uint> queue = _queues[name];
			if (queue.Count == 0)
				return 0;
			return queue.Count > 1 ? queue.Dequeue() : queue.Peek();
		}

		public uint Allocate(int size) { _machine.Call(0x005CABA4).Arg(size).Add(); return Next("allocated"); }
		public void ConstructTaskEntity(uint instance, uint parent) => _machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void ConstructAmbientFade(uint fade) => _machine.Call(0x0061120C).Ecx(fade).Add();
		public void ResetAmbientFade(uint fade) => _machine.Call(0x00611408).Ecx(fade).Add();
		public void CallVirtual(uint instance, uint function, uint argument) => _machine.Call(function).Ecx(instance).Arg(argument).Add();
		public void CallVirtual(uint instance, uint function, uint first, uint second) => _machine.Call(function).Ecx(instance).Arg(first).Arg(second).Add();
		public uint GetArchiveModel(uint archive, int index) { _machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next("models"); }
		public void InitializeColliders(uint instance, uint table, int count) => _machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterFieldEntity(uint instance) => _machine.Call(0x007B4F54).Ecx(instance).Add();
		public void PlaySound(uint position, uint sound, uint flags) => _machine.Call(0x0050B7A4).Arg(position).Arg(sound).Arg(flags).Data(position, 12).Add();
		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters) =>
			_machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(parameters).Add();
		public uint GetCurrentArea() { _machine.Call(0x00807E78).Add(); return Next("areas"); }
		public void PlaySoundAtPosition(uint sound, uint position, uint third, uint fourth) =>
			_machine.Call(0x00814298).Arg(sound).Arg(position).Arg(third).Arg(fourth).Data(position, 12).Add();
		public void ApplyTableRecord(uint instance, ReadOnlySpan<byte> record) =>
			_machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();
		public void DispatchSubcommand(ReadOnlySpan<byte> record) => _machine.Call(0x008003E0).Ecx(LowRangeCall.StackAt(4)).Data(record).Add();
		public void BindTextureList(uint list) => _machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => _machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => _machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => _machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => _machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => _machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public uint ExchangeDrawState(uint value) { _machine.Call(0x0082E8E4).Arg(value).Add(); return Next("exchanged"); }
		public void DrawModelRecordSecondPath(uint record) => _machine.Call(0x0082E760).Arg(record).Add();
		public void DrawModelRecord(uint record) => _machine.Call(0x00805CC4).Arg(record).Add();
		public void CallDrawHook(uint hook, uint record, uint phase) => _machine.Call(hook).Arg(record).Arg(phase).Add();
		public void DebugTrace(uint first, uint second, uint third) => _machine.Call(0x0061CDB0).Arg(first).Arg(second).Arg(third).Add();
		public void ConstructThird(uint instance, uint parent, uint argument) => _machine.Call(0x0064E97C).Ecx(instance).Arg(parent).Arg(argument).Add();
	}

	private static void AssertPartModelFloat(LowRangeVector m, float result) =>
		Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(result));

	[Fact]
	public void PartModelField_TechniqueDamage_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064D9AC_part_model_technique.json", 14, m =>
			AssertPartModelFloat(m, PartModelFieldObjects.HandleTechniqueDamage(m.Ecx, m.Arg(1), m, new PartModelFieldHost(m))));

	[Fact]
	public void PartModelField_Activations_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064D9E4_part_model_activation.json", 33, m =>
		{
			var host = new PartModelFieldHost(m);
			switch (m.Entry)
			{
				case 0x0064D9E4: AssertPartModelFloat(m, PartModelFieldObjects.RecordFirstActivation(m.Ecx, m, host)); break;
				case 0x0064E0DC: AssertPartModelFloat(m, PartModelFieldObjects.BroadcastSecondActivation(m.Ecx, m, host)); break;
				case 0x0064E5B4: AssertPartModelFloat(m, PartModelFieldObjects.RecordThirdActivation(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PartModelField_Draws_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064DA98_part_model_draw.json", 30, m =>
		{
			var host = new PartModelFieldHost(m);
			switch (m.Entry)
			{
				case 0x0064DAD0: PartModelFieldObjects.DrawModelPart(m.Vector.GetProperty("model").GetUInt32(), m.Edx, m.Ecx, m, host); break;
				case 0x0064DA98: PartModelFieldObjects.DrawFirst(m.Ecx, m, host); break;
				case 0x0064E0B0: PartModelFieldObjects.DrawSecond(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PartModelField_Effects_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064DB78_part_model_effects.json", 24, m =>
		{
			var host = new PartModelFieldHost(m);
			switch (m.Entry)
			{
				case 0x0064DB78: PartModelFieldObjects.SpawnFirstEffects(m.Ecx, m, host); break;
				case 0x0064E1D0: PartModelFieldObjects.SpawnSecondEffects(m.Ecx, m, host); break;
				case 0x0064E668: PartModelFieldObjects.SpawnThirdEffects(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PartModelField_Sounds_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064DE10_part_model_sounds.json", 11, m =>
		{
			var host = new PartModelFieldHost(m);
			switch (m.Entry)
			{
				case 0x0064DE10: PartModelFieldObjects.PlayAreaSound(m.Ecx, m, host); break;
				case 0x0064E080: PartModelFieldObjects.TraceObject(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PartModelField_Factories_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064DE38_part_model_factories.json", 12, m =>
		{
			var host = new PartModelFieldHost(m);
			uint result = m.Entry switch
			{
				0x0064DE38 => PartModelFieldObjects.CreateFirst(m.Arg(0), m, host),
				0x0064E468 => PartModelFieldObjects.CreateSecond(m.Arg(0), m, host),
				0x0064E900 => PartModelFieldObjects.CreateThird(m.Arg(0), m, host),
				_ => throw new InvalidOperationException($"entry {m.Entry:X8}")
			};
			Assert.Equal(m.Eax, result);
		});

	[Fact]
	public void PartModelField_Constructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064DEB4_part_model_constructors.json", 33, m =>
		{
			var host = new PartModelFieldHost(m);
			uint result = m.Entry switch
			{
				0x0064DF84 => PartModelFieldObjects.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				0x0064DEB4 => PartModelFieldObjects.ConstructFirst(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				0x0064E4E4 => PartModelFieldObjects.ConstructSecond(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				_ => throw new InvalidOperationException($"entry {m.Entry:X8}")
			};
			Assert.Equal(m.Eax, result);
		});
}
