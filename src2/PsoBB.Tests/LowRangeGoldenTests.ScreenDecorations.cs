using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class ScreenDecorationHost(LowRangeVector machine) : IScreenDecorationHost
	{
		private int _allocation;
		private LowRangeVector Machine { get; } = machine;

		// The allocator answers in order from the vector's "allocations" list (or its single "allocated" value).
		public uint[] Allocations { get; set; } = [];

		// The 0x50A0EC stub answers table[low byte of the position], from the vector's "effects" table.
		public byte[] Effects { get; set; } = new byte[0x100];

		public void DestroyBase(uint instance) => Machine.Call(0x008171E8).Ecx(instance).Add();
		public void Free(uint instance) => Machine.Call(0x005C2F74).Arg(instance).Add();
		public void ConstructBase(uint instance, uint parent) => Machine.Call(0x008193CC).Ecx(instance).Arg(parent).Add();
		public uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Allocations[Math.Min(_allocation++, Allocations.Length - 1)];
		}
		public void SetEffectPrimaryVector(uint effect, uint vector) =>
			Machine.Call(0x00508DB8).Ecx(effect).Arg(vector).Data(vector, 12).Add();
		public void SetEffectSecondaryVector(uint effect, uint vector) =>
			Machine.Call(0x00508DD0).Ecx(effect).Arg(vector).Data(vector, 12).Add();
		public uint SpawnEffect(uint position, int sprite, int selfOwned)
		{
			Machine.Call(0x0050A0EC).Arg(position).Arg(sprite).Arg(selfOwned).Data(position, 12).Add();
			return Effects[position & 0xFF];
		}
		public void SetEffectFlags(uint effect, int flags) => Machine.Call(0x00508EFC).Ecx(effect).Arg(flags).Add();
		public void MarkEffect(uint effect) => Machine.Call(0x00508F48).Ecx(effect).Add();
		public void ConstructDecorationChild(uint instance, uint parent) => Machine.Call(0x0040B990).Ecx(instance).Arg(parent).Add();
		public void DrawLines(ReadOnlySpan<uint> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, uint depth, int mode) =>
			Machine.Call(0x0082B558).Arg(LowRangeCall.Stack).Arg(count).Arg(depth).Arg(mode)
				.Data([recordField8, (uint)recordCount]).Data(positions).Data(colors).Add();
		public void DrawPolygon(ReadOnlySpan<uint> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, uint depth, int mode) =>
			Machine.Call(0x0082B5D8).Arg(LowRangeCall.Stack).Arg(count).Arg(depth).Arg(mode)
				.Data([recordField8, (uint)recordCount]).Data(positions).Data(colors).Add();
	}

	[Fact]
	public void ScreenDecorations_MatchUnicornGolden()
	{
		LowRangeVector.Replay("0040C03C_family.json", 104, m =>
		{
			var host = new ScreenDecorationHost(m);
			if (m.Vector.TryGetProperty("allocations", out JsonElement list))
				host.Allocations = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			else if (m.Vector.TryGetProperty("allocated", out JsonElement single))
				host.Allocations = [single.GetUInt32()];
			if (m.Vector.TryGetProperty("effects", out JsonElement effects))
				host.Effects = Convert.FromHexString(effects.GetString()!);
			switch (m.Entry)
			{
				case 0x0040C03C: DecorationEffectRow.ApplyVectors(m.Ecx, m, host); break;
				case 0x0040C078: DecorationOverlay.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040C09C: DecorationOverlay.Destroy(m.Ecx, m, host); break;
				case 0x0040C104: Assert.Equal(m.Eax, DecorationOverlay.Create(m.Arg(0), m.IntArg(1), m, host)); break;
				case 0x0040C194: Assert.Equal(m.Eax, DecorationOverlay.Construct(m.Ecx, m.Arg(0), m.IntArg(1), m, host)); break;
				case 0x0040C1C8: DecorationOverlay.Step(m.Ecx, m, host); break;
				case 0x0040C1E8: DecorationOverlay.Draw(m.Ecx, m, host); break;
				case 0x0040C4E8: DecorationSet.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040C624: Assert.Equal(m.Eax, DecorationSet.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040C714: FramePanels.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040C738: FramePanels.Destroy(m.Ecx, m, host); break;
				case 0x0040C7A0: Assert.Equal(m.Eax, FramePanels.Create(m.Arg(0), m.IntArg(1), m, host)); break;
				case 0x0040C830: Assert.Equal(m.Eax, FramePanels.Construct(m.Ecx, m.Arg(0), m.IntArg(1), m, host)); break;
				case 0x0040C864: FramePanels.Step(m.Ecx, m, host); break;
				case 0x0040C884: FramePanels.Draw(m.Ecx, m, host); break;
				case 0x0040C89C: FramePanels.DrawFrameQuads(m, host); break;
				case 0x0040CBA8: FramePanels.DrawPanelGroups(m, host); break;
				case 0x0040CDD4: EffectGrid.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040CE9C: Assert.Equal(m.Eax, EffectGrid.Create(m.Arg(0), m.IntArg(1), m, host)); break;
				case 0x0040CF30: Assert.Equal(m.Eax, EffectGrid.Construct(m.Ecx, m.Arg(0), m.IntArg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
