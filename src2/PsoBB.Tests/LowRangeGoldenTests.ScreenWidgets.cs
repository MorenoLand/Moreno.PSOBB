using System;
using System.Text.Json;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class ScreenWidgetHost(LowRangeVector machine) : RecordingObjectHost(machine), IEndingSaveMenuHost, ISlotScreenHost, IScreenWidgetHost
	{
		private static readonly byte[] NoData = [.. System.Text.Encoding.Unicode.GetBytes("No data"), .. new byte[0x20 - 14]];
		private readonly int[] _next = new int[8];

		private uint Next(int slot, string name)
		{
			uint[] values = Words(Machine, name);
			return values[Math.Min(_next[slot]++, values.Length - 1)];
		}

		public int CanSave(uint instance)
		{
			Machine.Call(0x0040AE0C).Ecx(instance).Add();
			return (int)Word(Machine, "selected");
		}

		public uint CreateChoiceList(uint position, int count, int flags)
		{
			Machine.Call(0x007354FC).Arg(position).Arg(count).Arg(flags).Add();
			return Word(Machine, "choices");
		}

		public uint GetMessage(int group, int id)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(id).Add();
			return Machine.Vector.TryGetProperty("texts", out JsonElement _) ? Next(0, "texts") : Word(Machine, "message");
		}

		public void SetChoiceText(uint list, uint text, int flags, int index) =>
			Machine.Call(0x00735C90).Ecx(list).Arg(text).Arg(flags).Arg(index).Add();
		public void SetListWidth(uint list, float width) => Machine.Call(0x00736138).Ecx(list).Arg(width).Add();
		public void RefreshList(uint list) => Machine.Call(0x00736458).Ecx(list).Add();

		public void CreatePanels(uint parent)
		{
			Machine.Call(0x00414D60).Arg(parent).Add();
			Machine.WriteUInt32(SlotScreen.MainPanel, Words(Machine, "created")[0]);
		}

		public void CreateSummaryWindows(uint parent)
		{
			Machine.Call(0x0040E2F0).Arg(parent).Add();
			Machine.WriteUInt32(SlotScreen.SummaryWindows, Words(Machine, "created")[1]);
		}

		public void CreateFrameWindows(uint parent)
		{
			Machine.Call(0x0040D520).Arg(parent).Add();
			Machine.WriteUInt32(SlotScreen.FrameWindow, Words(Machine, "created")[2]);
		}

		public void MovePanel(uint panel, uint position) => Machine.Call(0x00414C94).Ecx(panel).Arg(position).Data(position, 8).Add();
		public void SetFrameRecord(uint window, ReadOnlySpan<byte> record) =>
			Machine.Call(0x0040D3AC).Ecx(window).Arg(LowRangeCall.Stack).Data(record).Add();

		public uint FindCharacterRecord(int slot)
		{
			Machine.Call(0x006C4480).Arg(slot).Add();
			return Next(1, "found");
		}

		public uint WidenText(uint text)
		{
			Machine.Call(0x007087DC).Arg(text).Add();
			return Next(2, "widened");
		}

		public void FormatMessage(Span<byte> destination, uint format)
		{
			Machine.Call(0x00857E29).Arg(LowRangeCall.Stack).Arg(format).Add();
			NoData.CopyTo(destination);
		}

		public void SetSummaryRecord(uint window, ReadOnlySpan<byte> record) =>
			Machine.Call(0x0040E3F8).Ecx(window).Arg(LowRangeCall.Stack).Data(record).Add();

		public uint CreateChild(uint parent, int type, int flags)
		{
			Machine.Call(0x004088B8).Arg(parent).Arg(type).Arg(flags).Add();
			return Machine.Vector.TryGetProperty("children", out JsonElement _) ? Next(3, "children") : 0x40290000;
		}

		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void RegisterTextureList(uint name, uint list) => Machine.Call(0x0081A934).Arg(name).Arg(list).Data(name, 16).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void BeginSprites(int mode) => Machine.Call(0x0082BB30).Ecx((uint)mode).Add();
		public void SelectTexture(int index, int color) => Machine.Call(0x0082BB60).Ecx((uint)index).Edx((uint)color).Add();
		public void DrawSprite(uint record, float argument) => Machine.Call(0x0082B440).Ecx(record).Arg(argument).Data(record, 32).Add();
		public void FlushSprites() => Machine.Call(0x004AC444).Add();
		public void DrawText(float x, float y, uint text) => Machine.Call(0x007AB534).Arg(x).Arg(y).Arg(text).Add();

		public int MeasureText(uint text)
		{
			Machine.Call(0x007AC344).Arg(text).Add();
			return (int)Next(4, "widths");
		}

		public void DrawColoredText(float x, float y, uint text, uint color) =>
			Machine.Call(0x007AC12C).Arg(x).Arg(y).Arg(text).Arg(color).Add();

		public uint SpawnEffect(uint position, uint angles, int sprite, int owned, int flags)
		{
			Machine.Call(0x0050A664).Arg(position).Arg(angles).Arg(sprite).Arg(owned).Arg(flags).Data(position, 12).Data(angles, 12).Add();
			return Next(5, "effects");
		}

		public uint SpawnOffsetEffect(uint position, uint vector, int sprite, int owned)
		{
			Machine.Call(0x0050A3A0).Arg(position).Arg(vector).Arg(sprite).Arg(owned).Data(position, 12).Data(vector, 12).Add();
			return Next(5, "effects");
		}

		public int IsPadPressed(uint mask)
		{
			Machine.Call(0x0040E210).Arg(mask).Add();
			return (int)Word(Machine, "pressed");
		}

		public void SetEffectAngles(uint effect, uint angles) => Machine.Call(0x00508DD0).Ecx(effect).Arg(angles).Data(angles, 12).Add();
		public void SetEffectColor(uint effect, uint color) => Machine.Call(0x00508EE4).Ecx(effect).Arg(color).Add();
	}

	[Fact]
	public void ScreenWidgets_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0040AE34_family.json", 96, m =>
		{
			var host = new ScreenWidgetHost(m) { Allocated = Word(m, "allocated") };
			switch (m.Entry)
			{
				case 0x0040AE34: EndingSaveMenu.OpenChoices(m.Ecx, m, host); break;
				case 0x0040AF00: SlotScreen.StepBuild(m.Ecx, m, host); break;
				case 0x0040B0F8: SlotScreen.ReleaseTextures(m, host); break;
				case 0x0040B114: SlotScreen.RegisterTextures(m, host); break;
				case 0x0040B65C: ScreenIconPanel.ResetCells(m); break;
				case 0x0040B1B4: Assert.Equal(m.Eax, ScreenIconPanel.InitDescriptor(m.Ecx, m)); break;
				case 0x0040B154: ScreenIconPanel.Destroy(m.Ecx, m, host); break;
				case 0x0040B130: ScreenIconPanel.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040B378: Assert.Equal(m.Eax, ScreenIconPanel.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040B1EC: ScreenIconPanel.Create(m.Arg(0), m.Arg(1), m, host); break;
				case 0x0040B3C0: ScreenIconPanel.Configure(m.Ecx, m.Arg(0), m); break;
				case 0x0040B49C: ScreenIconPanel.Step(m.Ecx, m); break;
				case 0x0040B5E0: ScreenIconPanel.Draw(m.Ecx, m, host); break;
				case 0x0040B6D4: ScreenCaptions.Destroy(m.Ecx, m, host); break;
				case 0x0040B6B0: ScreenCaptions.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040B72C: Assert.Equal(m.Eax, ScreenCaptions.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040B7B4: ScreenCaptions.SetText(m.Ecx, m.IntArg(0), m.Arg(1), m); break;
				case 0x0040B7D8: ScreenCaptions.Step(m.Ecx, m, host); break;
				case 0x0040B85C: ScreenCaptions.Draw(m.Ecx, m, host); break;
				case 0x0040B8B0: ScreenCursorEffects.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040B990: Assert.Equal(m.Eax, ScreenCursorEffects.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0040BB70: ScreenCursorEffects.Step(m.Ecx, m, host); break;
				case 0x0040BE68: ScreenBurstEffects.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0040BF40: Assert.Equal(m.Eax, ScreenBurstEffects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
