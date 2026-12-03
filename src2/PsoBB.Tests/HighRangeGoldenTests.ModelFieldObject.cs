using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ModelFieldObjectHost(LowRangeVector machine) : RecordingObjectHost(machine), IModelFieldObjectHost
	{
		public Queue<uint> Allocations { get; } = new();
		public Queue<uint> Models { get; } = new();
		public Queue<uint> Textures { get; } = new();
		public Queue<uint> Texts { get; } = new();
		public uint Mode { get; set; }
		public uint Returned { get; set; }
		public uint Technique { get; set; }

		private static uint Next(Queue<uint> values) => values.Count > 1 ? values.Dequeue() : values.Peek();

		public new uint Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Next(Allocations); }
		public void ConstructFieldObject(uint instance, uint parent, uint argument) =>
			Machine.Call(0x0064DF84).Ecx(instance).Arg(parent).Arg(argument).Add();
		public void InitializeColliders(uint instance, uint table, int count) =>
			Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterFieldEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x0078638C).Ecx(instance).Add();
		public uint GetArchiveModel(uint archive, int index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(Models); }
		public uint GetArchiveTextures(uint archive, int index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next(Textures); }
		public void DestroyParentOfB261A0(uint instance) => Machine.Call(0x00617784).Ecx(instance).Add();
		public void DestroyParentOfB25EE0(uint instance) => Machine.Call(0x0061758C).Ecx(instance).Add();
		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Add();
		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters) =>
			Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(parameters).Add();
		public void PlayObjectSound(uint instance) => Machine.Call(0x0064DE10).Ecx(instance).Add();
		public void SendEntityEvent(uint instance, uint position, int value) =>
			Machine.Call(0x005C9874).Arg(instance).Arg(position).Arg(value).Add();
		public void FlagEntityRecord(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
		public void CallVirtual(uint instance, uint target) => Machine.Call(target).Ecx(instance).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModelNode(uint node) => Machine.Call(0x008321D8).Arg(node).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void BeginOverlay() => Machine.Call(0x0082DBAC).Add();
		public void EndOverlay() => Machine.Call(0x0082DAB0).Add();
		public void ApplyTableRecord(uint instance, ReadOnlySpan<byte> record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();
		public void DispatchSubcommand(ReadOnlySpan<byte> record) =>
			Machine.Call(0x008003E0).Ecx(LowRangeCall.StackAt(4)).Data(record).Add();
		public int GetCurrentMode() { Machine.Call(0x00807AC0).Add(); return (int)Mode; }
		public uint NewMemory(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return Next(Allocations); }
		public void LoadMotionArchive(uint archive, int mode, uint names, int third, int fourth, int fifth) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(names).Arg(third).Arg(fourth).Arg(fifth).Add();
		public uint LoadTextureArchive(uint name) { Machine.Call(0x008009DC).Arg(name).Add(); return Next(Texts); }
		public uint TestMeleeHit(uint instance, uint first, uint second) { Machine.Call(0x00772E60).Ecx(instance).Arg(first).Arg(second).Add(); return Returned; }
		public float ApplyTechniqueDamage(uint instance, uint first, uint second, uint third, uint fourth, int fifth, int sixth)
		{
			Machine.Call(0x00773AFC).Ecx(instance).Arg(first).Arg(second).Arg(third).Arg(fourth).Arg(fifth).Arg(sixth).Add();
			return BitConverter.UInt32BitsToSingle(Technique);
		}

		public uint EvaluateHitbox(uint instance, uint first, uint second, uint third)
		{
			Machine.Call(0x0077758C).Ecx(instance).Arg(first).Arg(second).Arg(third).Add();
			return Returned;
		}

		public uint MarkHitboxStruck(uint instance, uint first, uint second, uint third)
		{
			Machine.Call(0x007775EC).Ecx(instance).Arg(first).Arg(second).Arg(third).Add();
			return Returned;
		}
	}

	private static void ModelFillQueue(Queue<uint> queue, LowRangeVector machine, string name)
	{
		foreach (JsonElement value in machine.Vector.GetProperty(name).EnumerateArray())
			queue.Enqueue(value.GetUInt32());
	}

	private static uint ModelExtra(LowRangeVector machine, string name) => machine.Vector.GetProperty(name).GetUInt32();

	[Fact]
	public void ModelFieldObjectConstructors_MatchUnicornGolden()
	{
		LowRangeVector.Replay("00617C98_constructors.json", 35, m =>
		{
			var host = new ModelFieldObjectHost(m);
			ModelFillQueue(host.Models, m, "models");
			ModelFillQueue(host.Textures, m, "textures");
			uint result = m.Entry switch
			{
				0x00617C98 => ModelFieldObject.ConstructB26300(m.Ecx, m.Arg(0), m, host),
				0x00617CBC => ModelFieldObject.ConstructBaseB25D80(m.Ecx, m.Arg(0), m, host),
				0x00617E1C => ModelFieldObject.ConstructB26460(m.Ecx, m.Arg(0), m, host),
				0x00618638 => ModelFieldObject.ConstructB25EE0(m.Ecx, m.Arg(0), m, host),
				0x006183E4 => ModelFieldObject.ConstructB265C0(m.Ecx, m.Arg(0), m, host),
				0x00618408 => ModelFieldObject.ConstructBaseB26040(m.Ecx, m.Arg(0), m, host),
				0x00618560 => ModelFieldObject.ConstructB261A0(m.Ecx, m.Arg(0), m, host),
				_ => throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.")
			};
			Assert.Equal(m.Eax, result);
		});
	}

	[Fact]
	public void ModelFieldObjectDrawAndActivation_MatchUnicornGolden()
	{
		LowRangeVector.Replay("00617E40_draw_and_activation.json", 38, m =>
		{
			var host = new ModelFieldObjectHost(m);
			switch (m.Entry)
			{
				case 0x00617E40: ModelFieldObject.Draw(m.Ecx, m, host); break;
				case 0x00617EEC:
					Assert.Equal(ModelExtra(m, "st0"), BitConverter.SingleToUInt32Bits(ModelFieldObject.BroadcastActivation(m.Ecx, m, host)));
					break;
				case 0x00617FE0: ModelFieldObject.MarkBroken(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00618590: ModelFieldObject.MarkBrokenWithEvent(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void ModelFieldObjectBreakEffects_MatchUnicornGolden()
	{
		LowRangeVector.Replay("0061802C_break_effects.json", 8, m =>
		{
			var host = new ModelFieldObjectHost(m);
			ModelFillQueue(host.Allocations, m, "allocated");
			ModelFillQueue(host.Models, m, "models");
			ModelFillQueue(host.Textures, m, "textures");
			ModelFieldObject.SpawnBreakEffects(m.Ecx, m, host);
		});
	}

	[Fact]
	public void ModelFieldObjectDestructors_MatchUnicornGolden()
	{
		LowRangeVector.Replay("006184F0_destructors.json", 23, m =>
		{
			var host = new ModelFieldObjectHost(m);
			switch (m.Entry)
			{
				case 0x006184F0: ModelFieldObject.SetEffectScales(m); break;
				case 0x00618510: ModelFieldObject.DestroyB261A0(m.Ecx, m, host); break;
				case 0x006185E8: ModelFieldObject.DestroyB25EE0(m.Ecx, m, host); break;
				case 0x00618940: ModelFieldObject.DestroyB267C0(m.Ecx, m, host); break;
				case 0x006188D4: ModelFieldObject.DeleteB261A0(m.Ecx, m.IntArg(0), m, host); break;
				case 0x006188F8: ModelFieldObject.DeleteB25EE0(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0061891C: ModelFieldObject.DeleteB267C0(m.Ecx, m.IntArg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void ModelFieldObjectEffectArchives_MatchUnicornGolden()
	{
		LowRangeVector.Replay("00618668_effect_archives.json", 20, m =>
		{
			var host = new ModelFieldObjectHost(m) { Mode = ModelExtra(m, "mode") };
			ModelFillQueue(host.Allocations, m, "allocated");
			ModelFillQueue(host.Texts, m, "texts");
			ModelFieldObject.LoadEffectArchives(m, host);
		});
	}

	[Fact]
	public void ModelFieldObjectForwarders_MatchUnicornGolden()
	{
		LowRangeVector.Replay("006189A8_forwarders.json", 21, m =>
		{
			var host = new ModelFieldObjectHost(m);
			if (m.Vector.TryGetProperty("returned", out JsonElement returned))
				host.Returned = returned.GetUInt32();
			if (m.Vector.TryGetProperty("technique", out JsonElement technique))
				host.Technique = technique.GetUInt32();
			switch (m.Entry)
			{
				case 0x006189A8: Assert.Equal(m.Eax, ModelFieldObject.ForwardMeleeHit(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006189C8:
					Assert.Equal(ModelExtra(m, "st0"), BitConverter.SingleToUInt32Bits(
						ModelFieldObject.ForwardTechniqueDamage(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m, host)));
					break;
				case 0x006189FC: Assert.Equal(m.Eax, ModelFieldObject.ForwardHitboxEvaluation(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x00618A20: Assert.Equal(m.Eax, ModelFieldObject.ForwardHitboxStruck(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x00618A44: ModelFieldObject.IgnoreTwoArguments(); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
