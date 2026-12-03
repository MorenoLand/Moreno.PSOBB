using System;
using System.Runtime.InteropServices;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FsWarpPadTestHost : RecordingObjectHost, IFsWarpPadHost
	{
		private readonly ReplayedValues _values;

		public FsWarpPadTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Next(0x005CABA4);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public void CopyWideString(uint destination, ReadOnlySpan<ushort> source, int count) =>
			Machine.Call(0x00857DEC).Arg(destination).Arg(LowRangeCall.Stack).Arg(count).Data(source).Add();

		public uint GetBuildMode()
		{
			// The stub logs the word at the callee's first stack slot, which is the caller's ebp (zero under the harness).
			Machine.Call(0x006DC358).Arg(0u).Add();
			return Next(0x006DC358);
		}

		public uint GetBuildModeOffset(uint index)
		{
			Machine.Call(0x006DC358).Arg(index).Add();
			return Next(0x006DC358);
		}

		public int MeasureTextWidth(uint text)
		{
			Machine.Call(0x007AC344).Arg(text).Add();
			return unchecked((int)Next(0x007AC344));
		}

		public void DrawText(float x, float y, uint text, uint color) => Machine.Call(0x007AC12C).Arg(x).Arg(y).Arg(text).Arg(color).Add();

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public void ConstructPadBase(uint instance, uint first, uint second) => Machine.Call(0x00668B74).Ecx(instance).Arg(first).Arg(second).Add();

		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformByStackHead(uint point, uint destination) => Machine.Call(0x00830AA0).Ecx(0u).Edx(point).Arg(destination).Data(point, 12).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void FinishArchive(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next(0x008009DC);
		}

		public void FormatText(Span<ushort> buffer, uint format, uint value)
		{
			Machine.Call(0x00857E29).Arg(LowRangeCall.Stack).Arg(format).Arg(value).Add();
			Span<uint> target = MemoryMarshal.Cast<ushort, uint>(buffer);
			int index = 0;
			foreach (JsonElement element in Machine.Vector.GetProperty("format_dwords").EnumerateArray())
				target[index++] = element.GetUInt32();
		}

		public uint ConvertCharacter(uint character)
		{
			Machine.Call(0x00859B37).Arg(character).Add();
			return Next(0x00859B37);
		}
	}

	[Fact]
	public void FsWarpPad_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066A7C0_warp_pad.json", 18, m =>
		{
			var host = new FsWarpPadTestHost(m);
			switch (m.Entry)
			{
				case 0x0066A7C0: Assert.Equal(m.Eax, FsWarpPadObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066A8B4: Assert.Equal(m.Eax, FsWarpPadObject.ShowFloorLabel(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0066AD00: FsWarpPadObject.InitializeTuningGlobals(m); break;
				case 0x0066AD38: FsWarpPadObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FsWarpFloorLabel_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066AA08_warp_floor_label.json", 78, m =>
		{
			var host = new FsWarpPadTestHost(m);
			switch (m.Entry)
			{
				case 0x0066AA08: FsWarpFloorLabelObject.Step(m.Ecx, m); break;
				case 0x0066AD20: FsWarpFloorLabelObject.StepWait(m.Ecx, m); break;
				case 0x0066AA80: FsWarpFloorLabelObject.StepFadeIn(m.Ecx, m); break;
				case 0x0066AA68: FsWarpFloorLabelObject.StepHold(m.Ecx, m); break;
				case 0x0066AA38: FsWarpFloorLabelObject.StepFadeOut(m.Ecx, m); break;
				case 0x0066AC98: Assert.Equal(m.Eax, FsWarpFloorLabelObject.LookupPosition(m.Arg(0), (ushort)m.Arg(1), m, host)); break;
				case 0x0066AAB4: FsWarpFloorLabelObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class TalkRangeTestHost : RecordingObjectHost, ITalkRangeFieldHost
	{
		private readonly ReplayedValues _values;

		public TalkRangeTestHost(LowRangeVector machine)
			: base(machine) => _values = new ReplayedValues(machine);

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();

		public void DestroyRangeBase(uint instance) => Machine.Call(0x0066873C).Ecx(instance).Add();

		public void ReleaseHeldObjects(uint instance) => Machine.Call(0x0066C2AC).Ecx(instance).Add();

		public uint IsFrameSuspended()
		{
			Machine.Call(0x004F7C84).Add();
			return Next(0x004F7C84);
		}

		public uint GetPlayer(uint index)
		{
			Machine.Call(0x0068D5A8).Arg(index).Add();
			return Next(0x0068D5A8);
		}

		public float GetDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		public uint GetPlayerName(uint player)
		{
			Machine.Call(0x006936B4).Ecx(player).Add();
			return Next(0x006936B4);
		}

		public void CopyWideString(uint destination, uint source) => Machine.Call(0x00857FED).Arg(destination).Arg(source).Add();

		public void ReleaseObject(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public uint IsPlayerRangeFlagged(uint player)
		{
			Machine.Call(0x0068BFA0).Ecx(player).Add();
			return Next(0x0068BFA0);
		}

		public void SetPlayerRangeFlag(uint player) => Machine.Call(0x00688BC0).Ecx(player).Add();

		public void ClearPlayerRangeFlag(uint player) => Machine.Call(0x00688BAC).Ecx(player).Add();

		public void RunPhaseZero(uint instance) => Machine.Call(0x0066B9E0).Ecx(instance).Add();

		public void RunPhaseOne(uint instance) => Machine.Call(0x0066B5F8).Ecx(instance).Add();

		public void RunPhaseFour(uint instance) => Machine.Call(0x0064BC3C).Ecx(instance).Add();

		public uint IsPlayerLockSuppressed(uint player)
		{
			Machine.Call(0x00689410).Ecx(player).Add();
			return Next(0x00689410);
		}

		public uint FindPlayerInRange(uint instance, uint radius)
		{
			Machine.Call(0x0064CBB4).Ecx(instance).Arg(radius).Add();
			return Next(0x0064CBB4);
		}

		public void ClearPlayerHold(uint slot) => Machine.Call(0x0064BEF4).Arg(slot).Add();

		public uint GetSessionBlock(uint instance)
		{
			Machine.Call(0x0066B5E4).Ecx(instance).Add();
			return Next(0x0066B5E4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public uint LookupText(uint id)
		{
			Machine.Call(0x0073EC50).Arg(id).Add();
			return Next(0x0073EC50);
		}

		public uint GetMessageText(uint id)
		{
			Machine.Call(0x0079317C).Arg(id).Add();
			return Next(0x0079317C);
		}

		public uint CreateTextControl(uint text, uint capacity)
		{
			Machine.Call(0x00735708).Arg(text).Arg(capacity).Add();
			return Next(0x00735708);
		}

		public void SetControlRecord(uint control, uint text, uint first, uint second, int third) =>
			Machine.Call(0x00735DB8).Ecx(control).Arg(text).Arg(first).Arg(second).Arg(third).Add();

		public void FinishControl(uint control) => Machine.Call(0x0073608C).Ecx(control).Add();

		public void PlaceControl(uint control) => Machine.Call(0x00736458).Ecx(control).Add();

		public void SelectTalkPlayer(uint instance, uint slot) => Machine.Call(0x0066C268).Ecx(instance).Arg(slot).Add();

		public void OpenTalk() => Machine.Call(0x00717D68).Add();

		public void CloseTalk() => Machine.Call(0x00717D48).Add();

		public void ShowTalkPrompt(uint id) => Machine.Call(0x00717F08).Arg(id).Add();

		public void HideTalkPrompt(uint id) => Machine.Call(0x00717ED8).Arg(id).Add();

		public void ClearTalkPlayer(uint id) => Machine.Call(0x00718048).Arg(id).Add();

		public void NotifyTalkCleared(uint player) => Machine.Call(0x00688D54).Ecx(player).Add();
	}

	[Fact]
	public void TalkRangeDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066ADDC_talk_range_destroy.json", 14, m =>
		{
			var host = new TalkRangeTestHost(m);
			switch (m.Entry)
			{
				case 0x0066ADDC: TalkRangeFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066AE00: TalkRangeFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0066AE68: TalkRangePlainFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066AE8C: TalkRangePlainFieldObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TalkRangeStep_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066AEEC_talk_range_step.json", 82, m =>
		{
			var host = new TalkRangeTestHost(m);
			switch (m.Entry)
			{
				case 0x0066AEEC: TalkRangeFieldObject.Step(m.Ecx, m, host); break;
				case 0x0066B21C: TalkRangeFieldObject.UpdateHeldWindowFlags(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TalkRangePhases_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066B370_talk_range_phases.json", 53, m =>
		{
			var host = new TalkRangeTestHost(m);
			switch (m.Entry)
			{
				case 0x0066B370: TalkRangeFieldObject.StepPhaseThree(m.Ecx, m, host); break;
				case 0x0066B4D8: TalkRangeFieldObject.ReleaseTalkPlayer(m.Arg(0), m, host); break;
				case 0x0066B4FC: TalkRangeFieldObject.StepPhaseTwo(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
