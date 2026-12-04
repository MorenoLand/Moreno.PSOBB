using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The results the generator's stubs returned, per callee, in call order (the last one repeats).</summary>
	private sealed class ShardStubResults
	{
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];

		public ShardStubResults(LowRangeVector machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement element))
				return;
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

	private sealed class ShardBreakHost(LowRangeVector machine) : RecordingObjectHost(machine), IShardBreakObjectHost
	{
		private readonly ShardStubResults _results = new(machine);

		private uint Slot(uint instance, uint offset) => Machine.ReadUInt32(Machine.ReadUInt32(instance) + offset);

		public uint AllocateObject(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _results.Next(0x005CABA4);
		}

		public uint AllocateBlock(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _results.Next(0x008581C5);
		}

		public void ConstructShardBase(uint instance, uint first, uint second) => Machine.Call(0x0064DF84).Ecx(instance).Arg(first).Arg(second).Add();

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _results.Next(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _results.Next(0x005B8624);
		}

		public void LoadArchive(uint archive, int mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return _results.Next(0x008009DC);
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)_results.Next(0x00807AC0));
		}

		public uint UsesAlternateTextures()
		{
			Machine.Call(0x0078B220).Add();
			return _results.Next(0x0078B220);
		}

		public uint FindModelNode(uint model, int id)
		{
			Machine.Call(0x0078E9B0).Arg(model).Arg(id).Add();
			return _results.Next(0x0078E9B0);
		}

		public void InsertMotionEntry(int first, uint model, uint textures, uint scale, int fifth) =>
			Machine.Call(0x006086E8).Arg(first).Arg(model).Arg(textures).Arg(scale).Arg(fifth).Add();

		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void StartEffect(uint position, uint effect, uint flags) => Machine.Call(0x0050B7A4).Arg(position).Arg(effect).Arg(flags).Data(position, 12).Add();

		public void ConstructFragment(uint instance, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void PlayBreakSound(uint instance) => Machine.Call(0x0064DE10).Ecx(instance).Add();

		public void SendEffectEvent(uint instance, uint position, uint value) =>
			Machine.Call(0x005C9874).Arg(instance).Arg(position).Arg(value).Data(position, 12).Add();

		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void DrawModelDirect(uint model) => Machine.Call(0x00805CC4).Arg(model).Add();

		public uint SwapDrawState(uint state)
		{
			Machine.Call(0x0082E8E4).Arg(state).Add();
			return _results.Next(0x0082E8E4);
		}

		public void DrawModelSecondPath(uint model) => Machine.Call(0x0082E760).Arg(model).Add();
		public void InvokeDrawCallback(uint callback, uint model, int phase) => Machine.Call(callback).Arg(model).Arg(phase).Add();
		public void CallSlot81(uint instance) => Machine.Call(Slot(instance, 0x144)).Ecx(instance).Add();
		public void MarkLinkedObject(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public void ApplyEntryRecord(uint instance, ReadOnlySpan<byte> record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();

		public void DispatchSubcommand(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
	}

	private const uint ShardEntryResult = 0x40F10000;

	[Fact]
	public void ShardBreakObjects_Construct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064E97C_shard_construct.json", 24, m =>
		{
			var host = new ShardBreakHost(m);
			switch (m.Entry)
			{
				case 0x0064E97C: ShardBreakObjects.ConstructSecondArchive(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0064EE44: ShardBreakObjects.ConstructLit(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0064EF28: ShardBreakObjects.ConstructPlain(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ShardBreakObjects_CreateLit_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064EDC8_shard_create.json", 4, m =>
			Assert.Equal(m.Eax, ShardBreakObjects.CreateLit(m.Arg(0), m, new ShardBreakHost(m))));

	[Fact]
	public void ShardBreakObjects_Draw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064EA4C_shard_draw.json", 24, m =>
		{
			var host = new ShardBreakHost(m);
			switch (m.Entry)
			{
				case 0x0064EA4C: ShardBreakObjects.DrawWhenIntact(m.Ecx, m, host); break;
				case 0x0064EFF8: ShardBreakObjects.DrawWhenIntactTwin(m.Ecx, m, host); break;
				case 0x0064EA84: ShardBreakObjects.DrawModel(m.Vector.GetProperty("model").GetUInt32(), m.Ecx, m.Edx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ShardBreakObjects_Break_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064EB14_shard_break.json", 18, m =>
		{
			var host = new ShardBreakHost(m);
			switch (m.Entry)
			{
				case 0x0064EB14: ShardBreakObjects.SendHitEffect(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064EB30: ShardBreakObjects.Break(m.Ecx, m, host); break;
				case 0x0064F190: ShardBreakObjects.BreakTwin(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ShardBreakObjects_Entry_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064F024_shard_entry.json", 12, m =>
		{
			var host = new ShardBreakHost(m);
			m.WriteUInt32(ShardEntryResult, BitConverter.SingleToUInt32Bits(ShardBreakObjects.SendEntry(m.Ecx, m, host)));
		});

	[Fact]
	public void ShardBreakObjects_Hit_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064F118_shard_hit.json", 18, m =>
		{
			switch (m.Entry)
			{
				case 0x0064F118: ShardBreakObjects.HandleHit(m.Ecx, m.Arg(0), m.Arg(1), m, new ShardBreakHost(m)); break;
				case 0x0064F428: ShardBreakObjects.ResetFloats(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ShardBreakObjects_SetUp_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064F448_shard_setup.json", 40, m =>
		{
			var host = new ShardBreakHost(m);
			switch (m.Entry)
			{
				case 0x0064F448: ShardBreakObjects.SetUpFirstSet(m, host); break;
				case 0x0064F674: ShardBreakObjects.SetUpSecondSet(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
