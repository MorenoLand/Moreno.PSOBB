using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The stub results of a range latch trigger vector, by callee address (the last value repeats once the list is used up).</summary>
	private sealed class RangeLatchRecordedResults
	{
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];

		public RangeLatchRecordedResults(LowRangeVector machine)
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

	/// <summary>The recording host of the range latch triggers; the stub results come from the vector.</summary>
	private sealed class RangeLatchTriggerHost(LowRangeVector machine) : IRangeLatchTriggerHost
	{
		private readonly RangeLatchRecordedResults _results = new(machine);

		private LowRangeCall Call(uint ident) => machine.Call(ident);

		public uint Allocate(int size)
		{
			Call(0x005CABA4).Arg(size).Add();
			return _results.Next(0x005CABA4);
		}

		public void ConstructTriggerBase(uint instance, uint parent, uint record) => Call(0x00661EEC).Ecx(instance).Arg(parent).Arg(record).Add();
		public void ConstructPlainTrigger(uint instance, uint parent, uint record) => Call(0x00661EC4).Ecx(instance).Arg(parent).Arg(record).Add();
		public void ConstructSiblingThreadTrigger(uint instance, uint parent, uint record) => Call(0x00662F6C).Ecx(instance).Arg(parent).Arg(record).Add();

		public uint GetRangeState(uint instance, uint radiusBits)
		{
			Call(0x00661DA8).Ecx(instance).Arg(radiusBits).Add();
			return _results.Next(0x00661DA8);
		}

		public uint GetPlayer(uint slot)
		{
			Call(0x0068D5A8).Arg(slot).Add();
			return _results.Next(0x0068D5A8);
		}

		public float SquaredDistance(uint first, uint second)
		{
			Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_results.Next(0x0078EA2C));
		}

		public float PlanarSquaredDistance(uint first, uint second)
		{
			Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_results.Next(0x0078EA50));
		}

		public uint IsPlayerLocked(uint player)
		{
			Call(0x00689410).Ecx(player).Add();
			return _results.Next(0x00689410);
		}

		public uint IsPlayerBusy(uint player)
		{
			Call(0x0068CEC0).Ecx(player).Add();
			return _results.Next(0x0068CEC0);
		}

		public void ClearPlayerRequest(uint player) => Call(0x00688D3C).Ecx(player).Add();
		public void RaisePlayerRequest(uint player) => Call(0x00693684).Ecx(player).Add();

		public uint GetControllerIndex()
		{
			Call(0x00694C6C).Add();
			return _results.Next(0x00694C6C);
		}

		public uint IsButtonPressed(uint controller, uint mask)
		{
			Call(0x007C1160).Ecx(controller).Arg(mask).Add();
			return _results.Next(0x007C1160);
		}

		public void ShowLabel(uint instance, uint player) => Call(0x006946A8).Arg(instance).Arg(player).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void UpdateColliderCenters(uint instance) => Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _results.Next(function);
		}

		public void NotifyScaledRange(uint position, uint scaledBits, uint tag) => Call(0x0061CDB0).Arg(position).Arg(scaledBits).Arg(tag).Add();

		public uint CreateScriptThread(uint label)
		{
			Call(0x006BC86C).Arg(label).Add();
			return _results.Next(0x006BC86C);
		}

		public void ConstructScriptThread(uint thread, uint holder, uint label) => Call(0x006BC800).Ecx(thread).Arg(holder).Arg(label).Add();
		public void AttachTask(uint task, uint parent) => Call(0x008172D4).Ecx(task).Arg(parent).Add();
		public void SubmitRequest(uint kind, uint record) => Call(0x007B3D2C).Arg(kind).Arg(record).Data(record, 12).Add();
		public void RunTasks(uint holder) => Call(0x00817574).Ecx(holder).Add();
		public void ConstructTask(uint instance, uint parent) => Call(0x008193CC).Ecx(instance).Arg(parent).Add();
	}

	[Fact]
	public void RangeLatchTriggers_Constructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00662188_trigger_constructors.json", 47, m =>
		{
			var host = new RangeLatchTriggerHost(m);
			switch (m.Entry)
			{
				case 0x00662188: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructButtonTrigger(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066244C: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructAnyPlayerRangeTrigger(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066259C: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructCompanionRangeTrigger(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00662748: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructRequestRecordTrigger(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066292C: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructRequestStepTask(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00662248: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructLabelButtonTrigger(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00662CBC: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ConstructLabelButtonThreadTrigger(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RangeLatchTriggers_Factories_MatchUnicornGolden() =>
		LowRangeVector.Replay("00661FC8_trigger_factories.json", 29, m =>
		{
			var host = new RangeLatchTriggerHost(m);
			switch (m.Entry)
			{
				case 0x00661FC8: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreatePlainTriggerWithId(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066210C: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateButtonTrigger(m.Arg(0), m, host)); break;
				case 0x006621B0: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateButtonTriggerWithId(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006622F4: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateLabelButtonTriggerWithId(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00662474: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateAnyPlayerRangeTriggerWithId(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006625CC: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateCompanionRangeTriggerWithId(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00662798: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateRequestRecordTriggerWithId(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00662C40: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateLabelButtonThreadTrigger(m.Arg(0), m, host)); break;
				case 0x00662EF0: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateSiblingThreadTrigger(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RangeLatchTriggers_Buttons_MatchUnicornGolden() =>
		LowRangeVector.Replay("00662060_trigger_buttons.json", 60, m =>
		{
			var host = new RangeLatchTriggerHost(m);
			switch (m.Entry)
			{
				case 0x00662060: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CheckButtonTrigger(m.Ecx, m, host)); break;
				case 0x00662AB4: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CheckLabelButtonTrigger(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RangeLatchTriggers_Ranges_MatchUnicornGolden() =>
		LowRangeVector.Replay("006623F4_trigger_ranges.json", 56, m =>
		{
			var host = new RangeLatchTriggerHost(m);
			switch (m.Entry)
			{
				case 0x006623F4: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CheckAnyPlayerInRange(m.Ecx, m, host)); break;
				case 0x0066250C: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CheckCompanionInRange(m.Ecx, m, host)); break;
				case 0x00662664: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CheckRequestRecordInRange(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RangeLatchTriggers_Slots_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066238C_trigger_slots.json", 96, m =>
		{
			var host = new RangeLatchTriggerHost(m);
			switch (m.Entry)
			{
				case 0x0066238C: RangeLatchTriggerObjects.NotifyLabelButtonRange(m.Ecx, m, host); break;
				case 0x00662DB8: RangeLatchTriggerObjects.NotifyLabelButtonThreadRange(m.Ecx, m, host); break;
				case 0x00662724: Assert.Equal(m.Eax, RangeLatchTriggerObjects.ReleaseTriggerThread(m.Ecx, m, host)); break;
				case 0x0066283C: RangeLatchTriggerObjects.SubmitRequestRecord(m, host); break;
				case 0x00662858: RangeLatchTriggerObjects.StepRequestTask(m, host); break;
				case 0x00662B70: Assert.Equal(m.Eax, RangeLatchTriggerObjects.SpawnLabelButtonScriptThread(m.Ecx, m, host)); break;
				case 0x00662E20: Assert.Equal(m.Eax, RangeLatchTriggerObjects.SpawnSiblingScriptThread(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RangeLatchTriggers_Tasks_MatchUnicornGolden() =>
		LowRangeVector.Replay("00662874_trigger_tasks.json", 42, m =>
		{
			var host = new RangeLatchTriggerHost(m);
			switch (m.Entry)
			{
				case 0x00662874: Assert.Equal(m.Eax, RangeLatchTriggerObjects.CreateRequestTasks(m, host)); break;
				case 0x00662950: RangeLatchTriggerObjects.MarkTriggerById(m.IntArg(0), m); break;
				case 0x00662A0C: Assert.Equal(m.Eax, RangeLatchTriggerObjects.FindTriggerByKey((ushort)m.Arg(0), m)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
