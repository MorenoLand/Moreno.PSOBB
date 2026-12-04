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
	/// <summary>The results the generator's stubs returned, per callee, in call order (the last one repeats).</summary>
	private sealed class VariantStubResults
	{
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];

		public VariantStubResults(LowRangeVector machine)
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

	private sealed class VariantSlotsHost(LowRangeVector machine) : IVariantArchiveSlotsHost
	{
		private readonly VariantStubResults _results = new(machine);

		public void DeleteArchive(uint archive, uint flags) => machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void DeleteInstance(uint instance, uint flags) => machine.Call(0x0044BBAC).Ecx(instance).Arg(flags).Add();

		public uint GetSceneMode()
		{
			machine.Call(0x007A61A4).Add();
			return _results.Next(0x007A61A4);
		}

		public uint Allocate(int size)
		{
			machine.Call(0x008581C5).Arg(size).Add();
			return _results.Next(0x008581C5);
		}

		public void LoadArchive(uint archive, uint mode, uint record) =>
			machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void ConstructInstance(uint instance, uint model, uint mode) => machine.Call(0x0052D584).Ecx(instance).Arg(model).Arg(mode).Add();
	}

	private sealed class ChoiceWindowHost(LowRangeVector machine) : IBitmaskChoiceWindowHost
	{
		private readonly VariantStubResults _results = new(machine);

		public void ComputeMask(uint value) => machine.Call(0x0064A428).Edx(value).Add();

		public uint LookupRecord(uint id)
		{
			machine.Call(0x0073EC50).Arg(id).Add();
			return 0x40510000;
		}

		public uint CreateWindow(uint record, int count, uint value)
		{
			machine.Call(0x007354FC).Arg(record).Arg(count).Arg(value).Add();
			return _results.Next(0x007354FC);
		}

		public uint GetSessionKind()
		{
			machine.Call(0x0078B1C4).Add();
			return _results.Next(0x0078B1C4);
		}

		public uint GetText(uint group, uint id)
		{
			machine.Call(0x00792FE8).Arg(group).Arg(id).Add();
			return _results.Next(0x00792FE8);
		}

		public void AddItem(uint window, uint text, uint style, int index) => machine.Call(0x00735C90).Ecx(window).Arg(text).Arg(style).Arg(index).Add();
		public void LayoutItems(uint window, uint width) => machine.Call(0x00736138).Ecx(window).Arg(width).Add();
		public void PlaceWindow(uint window, uint first, uint second) => machine.Call(0x007361D0).Ecx(window).Arg(first).Arg(second).Add();
		public void RefreshWindow(uint window) => machine.Call(0x00736458).Ecx(window).Add();
		public void FlushUi(uint value) => machine.Call(0x00791748).Arg(value).Add();
		public void MarkActiveWindow() => machine.Call(0x00717D68).Add();
	}

	[Fact]
	public void VariantSlots_Release_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006493F0_variant_slot_release.json", 12, m => VariantArchiveSlots.Release(m, new VariantSlotsHost(m)));

	[Fact]
	public void VariantSlots_Access_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064948C_variant_slot_access.json", 20, m =>
		{
			switch (m.Entry)
			{
				case 0x0064948C: Assert.Equal(m.Eax, VariantArchiveSlots.HasSelection(m)); break;
				case 0x006494A0: Assert.Equal(m.Eax, VariantArchiveSlots.GetSlotArchive(m.Arg(0), m)); break;
				case 0x006494AC: Assert.Equal(m.Eax, VariantArchiveSlots.GetSlotModel(m.Arg(0), m)); break;
				case 0x006494B8: VariantArchiveSlots.ClearFlags(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void VariantSlots_Load_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006494DC_variant_slot_load.json", 40, m => VariantArchiveSlots.Load(m, new VariantSlotsHost(m)));

	[Fact]
	public void VariantOVs2Objects_Destroy_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00649B1C_vs2_variant_destroy.json", 28, m =>
		{
			var host = new OVs2Host(m);
			switch (m.Entry)
			{
				case 0x00649B1C: OVs2VariantObjects.DeletingDestroyFirstStartGoal(m.Ecx, m.Arg(0), m, host); break;
				case 0x00649B40: OVs2VariantObjects.DestroyFirstStartGoal(m.Ecx, m, host); break;
				case 0x00649B90: OVs2VariantObjects.DeletingDestroySecondStartGoal(m.Ecx, m.Arg(0), m, host); break;
				case 0x00649BB4: OVs2VariantObjects.DestroySecondStartGoal(m.Ecx, m, host); break;
				case 0x00649C04: OVs2VariantObjects.DeletingDestroyFirstGate(m.Ecx, m.Arg(0), m, host); break;
				case 0x00649C28: OVs2VariantObjects.DestroyFirstGate(m.Ecx, m, host); break;
				case 0x00649C78: OVs2VariantObjects.DeletingDestroySecondGate(m.Ecx, m.Arg(0), m, host); break;
				case 0x00649C9C: OVs2VariantObjects.DestroySecondGate(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BitmaskChoiceWindow_Build_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00649CEC_choice_window.json", 61, m => BitmaskChoiceWindow.Build(m.Ecx, m.Arg(0), m, new ChoiceWindowHost(m)));
}
