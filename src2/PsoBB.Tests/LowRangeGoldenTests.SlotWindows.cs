using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class SlotWindowHost(LowRangeVector machine) : RecordingObjectHost(machine), IControllerStepHost, ISaveProbeHost
	{
		private static readonly byte[] LevelText = [0x4C, 0, 0x76, 0, 0x35, 0, 0, 0];
		private int _lookups;
		private int _children;

		public uint[] Found { get; set; } = [0];
		public uint[] Children { get; set; } = [0];
		public uint Message { get; set; }
		public int Formatted { get; set; } = 3;
		public uint SaveName { get; set; }
		public int Result { get; set; }

		public uint LoadSlotInfo(int slot)
		{
			Machine.Call(0x006C44D0).Arg(slot).Add();
			return Found[Math.Min(_lookups++, Found.Length - 1)];
		}

		public uint GetMessage(int group, int id)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(id).Add();
			return Message;
		}

		public int FormatText(Span<byte> destination, uint format, int value)
		{
			Machine.Call(0x00857E29).Arg(LowRangeCall.Stack).Arg(format).Arg(value).Add();
			LevelText.CopyTo(destination);
			return Formatted;
		}

		public void SetFrameRecord(uint window, ReadOnlySpan<byte> record) =>
			Machine.Call(0x0040D3AC).Ecx(window).Arg(LowRangeCall.Stack).Data(record).Add();
		public void SetSummaryRecord(uint window, ReadOnlySpan<byte> record) =>
			Machine.Call(0x0040E3F8).Ecx(window).Arg(LowRangeCall.Stack).Data(record).Add();
		public void SetTextRecord(uint window, ReadOnlySpan<byte> record) =>
			Machine.Call(0x0040E424).Ecx(window).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack)
				.Arg(LowRangeCall.Stack).Data(record).Add();
		public void SetListEntry(uint list, int index, ReadOnlySpan<byte> record) =>
			Machine.Call(0x0040E148).Ecx(list).Arg(index).Arg(LowRangeCall.Stack).Data(record).Add();
		public void SetListValue(uint list, int index, uint value) => Machine.Call(0x0040E19C).Ecx(list).Arg(index).Arg(value).Add();
		public void CreatePanels(uint parent) => Machine.Call(0x00414D60).Arg(parent).Add();
		public void CreateCounter(uint parent, int argument) => Machine.Call(0x0040F008).Arg(parent).Arg(argument).Add();
		public void CreateFrameWindows(uint parent) => Machine.Call(0x0040D520).Arg(parent).Add();
		public void CreateSummaryWindows(uint parent) => Machine.Call(0x0040E2F0).Arg(parent).Add();
		public void CreateSlotList(uint parent, int layout) => Machine.Call(0x0040E004).Arg(parent).Arg(layout).Add();

		public uint CreateChild(uint parent, int type, int flags)
		{
			Machine.Call(0x004088B8).Arg(parent).Arg(type).Arg(flags).Add();
			return Children[Math.Min(_children++, Children.Length - 1)];
		}

		public void MovePanel(uint panel, uint position) => Machine.Call(0x00414C94).Ecx(panel).Arg(position).Data(position, 8).Add();

		public uint GetCharacterSaveName()
		{
			Machine.Call(0x006C44AC).Add();
			return SaveName;
		}

		public int CheckSaveFile(int handle, uint name)
		{
			Machine.Call(0x0082C198).Arg(handle).Arg(name).Add();
			return Result;
		}

		public int StartSystemLoad()
		{
			Machine.Call(0x006C3158).Add();
			return Result;
		}
	}

	private static uint[] Words(LowRangeVector m, string name) =>
		m.Vector.TryGetProperty(name, out JsonElement list) ? list.EnumerateArray().Select(e => e.GetUInt32()).ToArray() : [0];

	private static uint Word(LowRangeVector m, string name) =>
		m.Vector.TryGetProperty(name, out JsonElement value) ? unchecked((uint)value.GetInt64()) : 0;

	[Fact]
	public void SlotWindows_MatchUnicornGolden()
	{
		LowRangeVector.Replay("004015F8_family.json", 76, m =>
		{
			var host = new SlotWindowHost(m)
			{
				Found = Words(m, "found"),
				Children = Words(m, "children"),
				Message = Word(m, "message"),
				SaveName = Word(m, "name"),
				Result = unchecked((int)Word(m, "result")),
			};
			switch (m.Entry)
			{
				case 0x00401664: SlotWindows.Fill(m.IntArg(0), m.IntArg(1), m, host); break;
				case 0x00402604:
					host.Formatted = (int)Word(m, "formatted");
					byte[] destination = new byte[0x80];
					Assert.Equal(m.Eax, (uint)SlotWindows.FormatNumber(destination, m.IntArg(1), host));
					break;
				case 0x00402624: AdvertisementScreens.CreateLayoutChildren(m.Ecx, m.IntArg(0), m, host); break;
				case 0x004026B0: AdvertisementScreens.PlaceSidePanels(m.IntArg(0), m, host); break;
				case 0x00402750: AdvertisementScreens.PlaceMainPanels(m.IntArg(0), m, host); break;
				case 0x00402730: AdvertisementScreens.ResetSecondScales(m); break;
				case 0x00402710: AdvertisementScreens.StepRefresh(m.Ecx, m, host); break;
				case 0x004015F8: AdvertisementScreens.StepBuild(m.Ecx, m, host); break;
				case 0x004027A0: AdvertisementScreens.StepOpen(m.Ecx, m, host); break;
				case 0x004027C8: SaveProbeSteps.StepCheckCharacterSave(m.Ecx, m, host); break;
				case 0x004027E8: SaveProbeSteps.StepStartSystemLoad(m.Ecx, m, host); break;
				case 0x00402824: IdleStepTask.Destroy(m.Ecx, m, host); break;
				case 0x00402800: IdleStepTask.Delete(m.Ecx, m.IntArg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
