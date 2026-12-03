using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class KeyCountGateHost : RecordingObjectHost, IKeyCountGateHost
	{
		private readonly ReplayedValues _values;

		public KeyCountGateHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("allocation");
		}

		public void DestroyKeyBase(uint instance) => Machine.Call(0x006296C8).Ecx(instance).Add();
		public void ConstructKeyBase(uint instance, uint parent) => Machine.Call(0x0062998C).Ecx(instance).Arg(parent).Add();
		public void ReadKeyId(uint instance) => Machine.Call(0x0062974C).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x006299FC:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x00629B64:
					Machine.Call(function).Ecx(instance).Add();
					return _values.Next("counts");
				case 0x00638F6C:
					KeyCountGateObject.SendState(instance, Machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetEntityCount()
		{
			Machine.Call(0x005C5598).Add();
			return _values.Next("listed");
		}

		public uint GetEntityAt(uint index)
		{
			Machine.Call(0x005C55A0).Arg(index).Add();
			return _values.Next("entities");
		}

		public uint CountContribution(uint entity)
		{
			Machine.Call(0x005C4F78).Ecx(entity).Add();
			return _values.Next("contributions");
		}

		public float Distance(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public void SendMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public int IsDebugOverlayEnabled()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("debug");
		}

		public void DrawDebugRange(uint position, float radius, ReadOnlySpan<float> color) =>
			Machine.Call(0x0061CDB0).Arg(position).Arg(radius).Arg(LowRangeCall.Stack).Data(color).Add();
	}

	[Fact]
	public void KeyCountGate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00638EF8_key_count_gate.json", 118, m =>
		{
			var host = new KeyCountGateHost(m);
			switch (m.Entry)
			{
				case 0x00638EF8: KeyCountGateObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00638F1C: KeyCountGateObject.Destroy(m.Ecx, m, host); break;
				case 0x00638F6C: KeyCountGateObject.SendState(m.Ecx, m, host); break;
				case 0x00638FC4: Assert.Equal(m.Eax, KeyCountGateObject.Create(m.Arg(0), m, host)); break;
				case 0x00639040: Assert.Equal(m.Eax, KeyCountGateObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006390C0: KeyCountGateObject.Initialize(m.Ecx, m, host); break;
				case 0x00639104: KeyCountGateObject.Update(m.Ecx, m, host); break;
				case 0x006392C8: KeyCountGateObject.DrawDebugRange(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class SwitchLatchHost : RecordingObjectHost, ISwitchLatchHost
	{
		public SwitchLatchHost(LowRangeVector machine) : base(machine) => Allocated = new ReplayedValues(machine).Next("allocation");

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructLatch(uint instance, uint parent, uint spawn) => Machine.Call(0x00639440).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void SetSwitchFlagValue(uint flag, int value) => Machine.Call(0x00816E78).Arg(flag).Arg(value).Add();
	}

	[Fact]
	public void SwitchLatch_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00639324_switch_latch.json", 44, m =>
		{
			var host = new SwitchLatchHost(m);
			switch (m.Entry)
			{
				case 0x00639324: SwitchLatchObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00639348: SwitchLatchObject.Destroy(m.Ecx, m, host); break;
				case 0x006393C4: Assert.Equal(m.Eax, SwitchLatchObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
