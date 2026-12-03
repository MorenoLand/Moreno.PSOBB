using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class MenuRulePanelsHost(LowRangeVector machine) : RecordingObjectHost(machine), IMenuRulePanelHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocations");
		}

		public uint ReadQuestFlag(uint flag)
		{
			Machine.Call(0x006BB254).Arg(flag).Add();
			return _values.Next("quest_flags");
		}

		public uint IsGameModeEleven()
		{
			Machine.Call(0x00694CC8).Add();
			return _values.Next("mode_eleven");
		}

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return _values.Next("build_mode");
		}

		public void NotifyRuleChange(uint rule) => Machine.Call(0x006BB100).Arg(rule).Add();

		public uint GetVariantIdentifier(uint index)
		{
			Machine.Call(0x0080C2DC).Arg(index).Add();
			return _values.Next("variant_ids");
		}

		public uint IsVariantCategoryEleven(uint identifier)
		{
			Machine.Call(0x00807DC8).Arg(identifier).Add();
			return _values.Next("variant_category");
		}

		public void ReleaseHeldWindow(uint instance) => Machine.Call(0x00668638).Ecx(instance).Add();
		public void ClearActiveCursorFlag() => Machine.Call(0x00717D48).Add();

		public uint GetCursorSlot(uint window)
		{
			Machine.Call(0x007365F4).Ecx(window).Add();
			return _values.Next("cursor_slot");
		}

		public uint GetActiveWindow()
		{
			Machine.Call(0x00791B48).Add();
			return _values.Next("active_window");
		}

		public uint CheckWindowCategory(uint window, uint category)
		{
			Machine.Call(0x0078FD68).Ecx(window).Arg(category).Add();
			return _values.Next("window_category");
		}

		public uint GetSessionKind()
		{
			Machine.Call(0x0078B1C4).Add();
			return _values.Next("session_kind");
		}

		public uint RefreshPanelBase(uint instance)
		{
			Machine.Call(0x00669508).Ecx(instance).Add();
			return _values.Next("refresh");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"call_{function:X8}");
		}

		public void ConstructPanelBase(uint instance, uint parent, uint argument) => Machine.Call(0x0066982C).Ecx(instance).Arg(parent).Arg(argument).Add();
		public void ConstructPickerBase(uint instance, uint parent, uint argument) => Machine.Call(0x00668AD8).Ecx(instance).Arg(parent).Arg(argument).Add();
		public void UpdatePanelBase(uint instance) => Machine.Call(0x006698E0).Ecx(instance).Add();
		public void UpdatePickerBase(uint instance) => Machine.Call(0x00669048).Ecx(instance).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("archive_model");
		}

		public uint GetArchiveTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("archive_textures");
		}

		public uint GetArchiveMotion(uint archive, int index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("archive_motion");
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint GetWindowTemplate(uint kind)
		{
			Machine.Call(0x0073EC50).Arg(kind).Add();
			return _values.Next("window_template");
		}

		public uint CreateTextWindow(uint template, uint kind, uint argument)
		{
			Machine.Call(0x007354FC).Arg(template).Arg(kind).Arg(argument).Add();
			return _values.Next("created_window");
		}

		public uint GetUnitxtString(uint group, uint index)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(index).Add();
			return _values.Next("unitxt");
		}

		public void SetWindowText(uint window, uint text, uint group, uint first, uint second) =>
			Machine.Call(0x00735DB8).Ecx(window).Arg(text).Arg(group).Arg(first).Arg(second).Add();

		public void LayoutWindowText(uint window) => Machine.Call(0x0073608C).Ecx(window).Add();
		public void FitWindow(uint window) => Machine.Call(0x00736458).Ecx(window).Add();
		public void SelectCursorMode(uint mode) => Machine.Call(0x00791748).Arg(mode).Add();

		public uint FindPlayerRecord(uint player)
		{
			Machine.Call(0x0068CD34).Ecx(player).Add();
			return _values.Next("player_record");
		}

		public void PlaySound(uint sound, uint first, uint second, uint third) => Machine.Call(0x00814298).Arg(sound).Arg(first).Arg(second).Arg(third).Add();
		public void ShowDebugText(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Add();

		// The sixth call of 0x0064B258 pushes a third argument that the fixture's two-argument stub does not log, so its vector carries the expected pointer.
		public void ShowDebugTextWith(uint id, uint format, uint argument)
		{
			if (Machine.Entry == 0x0064B258)
			{
				Machine.Call(0x0061CDB0).Arg(id).Arg(format).Add();
				Assert.Equal(Machine.Vector.GetProperty("debug_pointer")[0].GetUInt32(), argument);
				return;
			}
			Machine.Call(0x0061CDB0).Arg(id).Arg(format).Arg(argument).Add();
		}
	}

	private static uint MenuRuleArgument(LowRangeVector machine) => machine.Vector.GetProperty("argument").GetUInt32();

	[Fact]
	public void MenuRuleFlags_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064A424_menu_rule_flags.json", 210, m =>
		{
			var host = new MenuRulePanelsHost(m);
			switch (m.Entry)
			{
				case 0x0064A424: MenuRuleFlags.ApplyModeFlags(m.Arg(0), m, host); break;
				case 0x0064A428: MenuRuleFlags.ApplyModeFlags(MenuRuleArgument(m), m, host); break;
				case 0x0064A650: Assert.Equal(m.Eax, MenuRuleFlags.IsRuleUnlocked(MenuRuleArgument(m), m, host)); break;
				case 0x0064A668: MenuRuleFlags.ApplyOnlineRuleFlags(m, host); break;
				case 0x0064AAB0: Assert.Equal(m.Eax, MenuRuleFlags.GetVariantBitIndex(MenuRuleArgument(m), m, host)); break;
				case 0x0064AA88: MenuRuleFlags.ClearVariantBit(m.Arg(0), m, host); break;
				case 0x0064AB74: MenuRuleFlags.SetVariantBit(MenuRuleArgument(m), m, host); break;
				case 0x0064AB70: MenuRuleFlags.SetVariantBitFromStack(m.Arg(0), m, host); break;
				case 0x0064AB00: MenuRuleFlags.ClearVariantMask(m); break;
				case 0x0064AB0C: MenuRuleFlags.SetVariantBitForMode(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void MenuRulePanelWindows_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064A6D0_menu_rule_panel_windows.json", 139, m =>
		{
			var host = new MenuRulePanelsHost(m);
			switch (m.Entry)
			{
				case 0x0064A6D0: MenuRulePanels.ReleaseWindow(m.Ecx, m, host); break;
				case 0x0064A6E8: Assert.Equal(m.Eax, MenuRulePanels.SelectCursorValue(m.Ecx, m, host)); break;
				case 0x0064A8B0: Assert.Equal(m.Eax, MenuRulePanels.CallSlotThreeC(m.Ecx, m, host)); break;
				case 0x0064A8B8: Assert.Equal(m.Eax, MenuRulePanels.RefreshUnlessLocal(m.Ecx, m, host)); break;
				case 0x0064AF24: Assert.Equal(m.Eax, MenuRulePanels.PlayCursorSound(m.Arg(0), m, host)); break;
				case 0x0064B038: MenuRulePanels.ClampThirdSelector(m.Ecx, m); break;
				case 0x0064B38C: MenuRulePanels.ClampFourthSelector(m.Ecx, m); break;
				case 0x0064B46C: MenuRulePanels.ReleaseArchive(m, host); break;
				case 0x0064ACC0: MenuRulePanels.CreateFirstWindow(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064AF7C: MenuRulePanels.CreateThirdWindow(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064B2D0: MenuRulePanels.CreateFourthWindow(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064AC70: MenuRulePanels.ShowSelectorDebugText(m.Ecx, m, host); break;
				case 0x0064B258: MenuRulePanels.ShowThirdDebugText(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void MenuRulePanelBuilders_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064A8DC_menu_rule_panel_builders.json", 33, m =>
		{
			var host = new MenuRulePanelsHost(m);
			switch (m.Entry)
			{
				case 0x0064A8DC: Assert.Equal(m.Eax, MenuRulePanels.CreateFirst(m.Arg(0), m, host)); break;
				case 0x0064AD68: Assert.Equal(m.Eax, MenuRulePanels.CreateSecond(m.Arg(0), m, host)); break;
				case 0x0064B058: Assert.Equal(m.Eax, MenuRulePanels.CreateThird(m.Arg(0), m, host)); break;
				case 0x0064B3AC: Assert.Equal(m.Eax, MenuRulePanels.CreateFourth(m.Arg(0), m, host)); break;
				case 0x0064ADE4: Assert.Equal(m.Eax, MenuRulePanels.ConstructSecond(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0064B0D4: Assert.Equal(m.Eax, MenuRulePanels.ConstructThird(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0064B428: Assert.Equal(m.Eax, MenuRulePanels.ConstructFourth(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void MenuRulePanelSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064AB90_menu_rule_panel_steps.json", 127, m =>
		{
			var host = new MenuRulePanelsHost(m);
			switch (m.Entry)
			{
				case 0x0064AB90: MenuRulePanels.StepFirst(m.Ecx, m, host); break;
				case 0x0064AE2C: MenuRulePanels.StepSecond(m.Ecx, m, host); break;
				case 0x0064B118: MenuRulePanels.StepThird(m.Ecx, m, host); break;
				case 0x0064B48C: MenuRulePanels.StepFourth(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void MenuRulePanelDraws_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064ABE8_menu_rule_panel_draws.json", 34, m =>
		{
			var host = new MenuRulePanelsHost(m);
			switch (m.Entry)
			{
				case 0x0064ABE8: MenuRulePanels.DrawFirst(m.Ecx, m, host); break;
				case 0x0064AEAC: MenuRulePanels.DrawSecond(m.Ecx, m, host); break;
				case 0x0064AF1C: MenuRulePanels.DrawSecondAlias(m.Ecx, m, host); break;
				case 0x0064AE94: MenuRulePanels.DrawSecondInModeEleven(m.Ecx, m, host); break;
				case 0x0064B198: MenuRulePanels.DrawThird(m.Ecx, m, host); break;
				case 0x0064B508: MenuRulePanels.DrawFourth(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
