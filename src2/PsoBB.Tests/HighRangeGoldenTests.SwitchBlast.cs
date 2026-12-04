using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SwitchBlastHost : RecordingObjectHost, ISwitchBlastHost
	{
		private readonly ReplayedValues _values;

		public SwitchBlastHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("allocation");
		}

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00629824:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Arg(arguments[2]).Arg(arguments[3]).Arg(arguments[4]).Arg(arguments[5]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("flags");
		}

		public uint GetEntityPart(uint id, int part)
		{
			Machine.Call(0x007B9DF0).Arg(id).Arg(part).Add();
			return _values.Next("parts");
		}

		public uint FindEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("found");
		}

		public float Distance(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public void StartEffect(uint position, uint effect, uint flags) => Machine.Call(0x0050B7A4).Arg(position).Arg(effect).Arg(flags).Data(position, 12).Add();

		public void StartEffectAtVector(ReadOnlySpan<uint> position, uint effect, uint flags) =>
			Machine.Call(0x0050B7A4).Arg(LowRangeCall.Stack).Arg(effect).Arg(flags).Data(position).Add();

		public void RunEffectCode(uint code) => Machine.Call(0x004D4288).Arg(code).Add();

		public void PlaySound(int sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public uint CreateEffectRecord(uint position, ReadOnlySpan<uint> offset, uint effect, uint flags)
		{
			Machine.Call(0x00509DC4).Arg(position).Arg(LowRangeCall.Stack).Arg(effect).Arg(flags).Data(position, 12).Data(offset).Add();
			return _values.Next("effect");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("player");
		}

		public void HideEffectRecord(uint record) => Machine.Call(0x00508F48).Ecx(record).Add();
		public void ShowEffectRecord(uint record) => Machine.Call(0x00509580).Ecx(record).Add();
	}

	[Fact]
	public void SwitchBlast_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00638584_switch_blast.json", 241, m =>
		{
			var host = new SwitchBlastHost(m);
			switch (m.Entry)
			{
				case 0x00638584: SwitchBlastTrapObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006385A8: SwitchBlastTrapObject.Destroy(m.Ecx, m, host); break;
				case 0x00638688: Assert.Equal(m.Eax, SwitchBlastTrapObject.Create(m.Arg(0), m, host)); break;
				case 0x00638704: Assert.Equal(m.Eax, SwitchBlastTrapObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00638788: SwitchBlastTrapObject.Initialize(m.Ecx, m); break;
				case 0x00638844: SwitchBlastTrapObject.Update(m.Ecx, m, host); break;
				case 0x00638ED8: SwitchBlastTrapObject.InitializeConstants(m); break;
				case 0x006385F8: SwitchBlastEffectLink.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063861C: SwitchBlastEffectLink.Destroy(m.Ecx, m, host); break;
				case 0x00638B4C: Assert.Equal(m.Eax, SwitchBlastEffectLink.Create(m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m, host)); break;
				case 0x00638BC8:
					Assert.Equal(m.Eax, SwitchBlastEffectLink.Construct(m.Ecx, m.Arg(0), (ushort)m.Arg(1), (ushort)m.Arg(2), m.Arg(3), m.Arg(4), m, host));
					break;
				case 0x00638E1C: SwitchBlastEffectLink.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ChildLinkRecordSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("006384B8_child_link.json", 8, m =>
		{
			switch (m.Entry)
			{
				case 0x006384B8: ChildLinkRecordSteps.InitializeConstants(m); break;
				case 0x006384D8: ChildLinkRecordSteps.ResetUniform(m.Ecx, m); break;
				case 0x00638530: ChildLinkRecordSteps.ResetSplit(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
