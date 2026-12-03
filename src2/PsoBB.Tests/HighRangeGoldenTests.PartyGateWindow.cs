using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PartyGateWindowHost(LowRangeVector machine) : IPartyGateWindowHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint GetPlayer(uint slot)
		{
			machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("players");
		}

		public uint CheckPartyGate()
		{
			machine.Call(0x0052CF54).Add();
			return _values.Next("gate");
		}

		public uint GetSceneMode()
		{
			machine.Call(0x007A61A4).Add();
			return _values.Next("scene");
		}

		public float DistanceSquared(uint first, uint second)
		{
			machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("dist"));
		}

		public void SendMessage(ReadOnlySpan<byte> record) => machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void RunSlotHandler(uint instance, uint slot) => machine.Call(0x0064BEF4).Ecx(instance).Arg(slot).Add();
		public void RunSlotConfirmation(uint instance, uint slot) => machine.Call(0x0064CC10).Ecx(instance).Arg(slot).Add();
		public void ReleaseWindows(uint instance) => machine.Call(0x0064CB44).Ecx(instance).Add();

		public uint IsInRange(uint instance, uint radius)
		{
			machine.Call(0x0064CBB4).Ecx(instance).Arg(radius).Add();
			return _values.Next("range");
		}

		public void ReleaseWindow(uint window) => machine.Call(0x007127B0).Ecx(window).Add();

		public uint CreateInnerWindow(uint owner, uint slot)
		{
			machine.Call(0x0073CD8C).Arg(owner).Arg(slot).Add();
			return _values.Next("newinner");
		}

		public uint GetTextEntry(uint index)
		{
			machine.Call(0x0079317C).Arg(index).Add();
			return 0x7000;
		}

		public uint LookupText(uint id)
		{
			machine.Call(0x0073EC50).Arg(id).Add();
			return 0x6000;
		}

		public void SetInnerWindowTexts(uint window, uint entry, uint text, float width) =>
			machine.Call(0x0073CE70).Ecx(window).Arg(entry).Arg(text).Arg(width).Add();

		public void SetInnerWindowTextsAlternate(uint window, uint entry, uint text, float width) =>
			machine.Call(0x0073D0B0).Ecx(window).Arg(entry).Arg(text).Arg(width).Add();

		public void SetInnerWindowMode(uint window, int mode) => machine.Call(0x0073D148).Ecx(window).Arg(mode).Add();
		public void RaiseInnerWindowFlag(uint window) => machine.Call(0x0073D170).Ecx(window).Add();
		public void BeginLayer(uint layer) => machine.Call(0x00718078).Arg(layer).Add();
		public void MarkTopLayerChanged() => machine.Call(0x00717D68).Add();
		public void EndLayer(uint layer) => machine.Call(0x00717F08).Arg(layer).Add();

		public uint CreateOuterWindow(uint text, ReadOnlySpan<uint> position)
		{
			machine.Call(0x00714AB0).Arg(text).Arg(LowRangeCall.Stack).Data(position).Add();
			return _values.Next("newouter");
		}

		public void SetWindowName(uint window, uint buffer, int slot) => machine.Call(0x00714D34).Ecx(window).Arg(buffer).Arg(slot).Add();
		public void SetEntryEnabled(uint window, uint enabled, int slot) => machine.Call(0x00714D7C).Ecx(window).Arg(enabled).Arg(slot).Add();
		public void SetEntryColor(uint window, uint color, int slot) => machine.Call(0x00714DF8).Ecx(window).Arg(color).Arg(slot).Add();

		public uint HasInnerWindowFlag04(uint window)
		{
			machine.Call(0x0073D114).Ecx(window).Add();
			return _values.Next("flag4");
		}

		public uint HasInnerWindowFlag02(uint window)
		{
			machine.Call(0x0073CE50).Ecx(window).Add();
			return _values.Next("flag2");
		}

		public uint GetInnerWindowResult(uint window)
		{
			machine.Call(0x0073D134).Ecx(window).Add();
			return _values.Next("result");
		}

		public void SelectInterfaceLayer(uint layer) => machine.Call(0x00791748).Arg(layer).Add();
	}

	[Fact]
	public void PartyGateWindowStep_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064C304_party_gate_window_step.json", 123, m =>
		{
			Assert.Equal(0x0064C304u, m.Entry);
			PartyGateWindowObject.Step(m.Ecx, m, new PartyGateWindowHost(m));
		});
}
