using System;
using System.Collections.Generic;
using System.Text.Json;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class SlotListHost(LowRangeVector machine)
		: RecordingObjectHost(machine), IEffectSweepHost, IFrameWindowHost, IScene2ChoiceScreenHost, ISlotListHost
	{
		// Each queue answers successive calls like the generator's stub return table (the last value repeats).
		public Queue<uint> Allocations { get; } = new();
		public Queue<uint> Texts { get; } = new();
		public int Pressed { get; set; }

		private static uint Next(Queue<uint> values) => values.Count > 1 ? values.Dequeue() : values.Peek();

		// Replays the dwords the generator's stub for ident stored before it returned (the vector's "stores").
		private void Stores(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("stores", out JsonElement stores))
				return;
			foreach (JsonElement store in stores.EnumerateArray())
				if (store[0].GetUInt32() == ident)
					Machine.WriteUInt32(store[1].GetUInt32(), store[2].GetUInt32());
		}

		public new uint Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Next(Allocations); }

		public void ShowEffect(uint effect) { Machine.Call(0x00509580).Ecx(effect).Add(); Stores(0x00509580); }
		public void HideEffect(uint effect) => Machine.Call(0x00508F48).Ecx(effect).Add();
		public void SetEffectPosition(uint effect, uint position)
		{
			Machine.Call(0x00508DB8).Ecx(effect).Arg(position).Data(position, 12).Add();
			Stores(0x00508DB8);
		}

		public void SetRenderState(int index, int value) => Machine.Call(0x0082ACFC).Arg(index).Arg(value).Add();
		public void DrawPolygon(ReadOnlySpan<float> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, float depth, int mode)
		{
			Machine.Call(0x0082B5D8).Arg(LowRangeCall.Stack).Arg(count).Arg(depth).Arg(mode)
				.Data([recordField8, (uint)recordCount]).Data(positions).Data(colors).Add();
			Stores(0x0082B5D8);
		}

		public void SetSceneParameter(uint value) => Machine.Call(0x007A6198).Arg(value).Add();
		public void ConstructWindowElement(uint element, uint owner) => Machine.Call(0x004010B0).Ecx(element).Arg(owner).Add();
		public void ConstructWindowCursor(uint cursor, uint owner) => Machine.Call(0x004012CC).Ecx(cursor).Arg(owner).Add();
		public void ConstructVtableAF2E88(uint instance, uint owner) => Machine.Call(0x00410934).Ecx(instance).Arg(owner).Add();
		public void ConstructVtableAF3500(uint instance, uint owner, int value) =>
			Machine.Call(0x00415154).Ecx(instance).Arg(owner).Arg(value).Add();
		public void ConstructVtableAF3538(uint instance, uint owner) => Machine.Call(0x0041571C).Ecx(instance).Arg(owner).Add();
		public void ConstructVtableAF3280(uint instance, uint owner, uint record, int index) =>
			Machine.Call(0x00412F2C).Ecx(instance).Arg(owner).Arg(record).Arg(index).Add();
		public void ConstructMenu(uint menu, uint owner, uint positions, uint layout, int flags) =>
			Machine.Call(0x00412354).Ecx(menu).Arg(owner).Arg(positions).Arg(layout).Arg(flags).Add();
		public void AddMenuItem(uint menu, uint position) => Machine.Call(0x00412094).Ecx(menu).Arg(position).Add();
		public void ConstructLabel(uint label, uint owner) => Machine.Call(0x0040B72C).Ecx(label).Arg(owner).Add();
		public void SetLabelText(uint label, int line, uint text)
		{
			Machine.Call(0x0040B7B4).Ecx(label).Arg(line).Arg(text).Add();
			Stores(0x0040B7B4);
		}

		public uint GetMessage(int group, int id) { Machine.Call(0x00792FE8).Arg(group).Arg(id).Add(); return Next(Texts); }
		public uint CreateChild(uint parent, int type, int flags)
		{
			Machine.Call(0x004088B8).Arg(parent).Arg(type).Arg(flags).Add();
			return 0x40700000;
		}

		public void ResetCamera() => Machine.Call(0x0081E1F4).Add();
		public int IsPressedOrRepeating(uint mask) { Machine.Call(0x0040E220).Arg(mask).Add(); return Pressed; }
		public void PlaySound(int sound, uint position, int offset, int flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Add();
		public void RequestScene(uint scene) => Machine.Call(0x007A60DC).Arg(scene).Add();
		public void SelectLobbyScreenState() => Machine.Call(0x008215A0).Add();
		public void SelectScreenState5() => Machine.Call(0x0081E1D4).Add();
		public void SelectScreenState3() => Machine.Call(0x00821560).Add();

		public void HoldListTextures() { Machine.Call(0x0040E1F8).Add(); Stores(0x0040E1F8); }
		public void RunStep(uint handler, uint instance) { Machine.Call(handler).Ecx(instance).Add(); Stores(handler); }
		public void BeginSprites(int mode) => Machine.Call(0x0082BB30).Ecx((uint)mode).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void SelectTexture(int index, uint color) => Machine.Call(0x0082BB60).Ecx((uint)index).Edx(color).Add();
		public void DrawSprite(uint rectangle, uint argument) =>
			Machine.Call(0x0082B440).Ecx(rectangle).Arg(argument).Data(rectangle, 32).Add();
		public void FlushSprites() => Machine.Call(0x004AC444).Add();
	}

	[Fact]
	public void SlotList_MatchUnicornGolden()
	{
		LowRangeVector.Replay("0040D234_family.json", 111, m =>
		{
			var host = new SlotListHost(m);
			switch (m.Entry)
			{
				case 0x0040D234: EffectSweep.Step(m.Ecx, m, host); break;
				case 0x0040D338: FrameWindows.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040D3AC: FrameWindows.AddRecord(m.Ecx, m.Arg(0), m); break;
				case 0x0040D520:
					Fill(host.Allocations, m, "allocated");
					FrameWindows.Create(m.Arg(0), m, host); break;
				case 0x0040D65C: FrameWindows.Step(m.Ecx, m); break;
				case 0x0040D6F8: FrameWindows.Draw(m.Ecx, m, host); break;
				case 0x0040D870: Scene2ChoiceScreen.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040D894: Scene2ChoiceScreen.Destroy(m.Ecx, m, host); break;
				case 0x0040D8EC:
					Fill(host.Allocations, m, "allocated");
					Fill(host.Texts, m, "texts");
					Assert.Equal(m.Eax, Scene2ChoiceScreen.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040DC18:
					host.Pressed = Extra(m, "pressed");
					host.Texts.Enqueue((uint)Extra(m, "text"));
					Scene2ChoiceScreen.Step(m.Ecx, m, host); break;
				case 0x0040DCB0: SlotListEntry.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040DCD4: SlotListEntry.Destroy(m.Ecx, m, host); break;
				case 0x0040DD24: SlotList.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040DE04: Assert.Equal(m.Eax, SlotListEntry.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040DE70: Assert.Equal(m.Eax, SlotListEntry.Step(m.Ecx, m, host)); break;
				case 0x0040DE9C: SlotListEntry.Draw(m.Ecx, m, host); break;
				case 0x0040DF24: SlotListEntry.Slide(m.Ecx, m); break;
				case 0x0040DFCC: SlotListEntry.Fade(m.Ecx, m); break;
				case 0x0040E004:
					Fill(host.Allocations, m, "allocated");
					Assert.Equal(m.Eax, SlotList.Create(m.Arg(0), m.IntArg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
