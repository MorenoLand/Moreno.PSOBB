using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldTriggerMarkerTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldTriggerMarkerHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public uint GetSceneMode()
		{
			Machine.Call(0x007A61A4).Add();
			return Next(0x007A61A4);
		}

		public uint GetHostCondition()
		{
			Machine.Call(0x004DB8E0).Add();
			return Next(0x004DB8E0);
		}

		public void PrepareSlot(uint slot) => Machine.Call(0x00718078).Arg(slot).Add();

		public uint GetPlayerCharacter(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next(0x0068D5A8);
		}

		public void ResetPlayerChannel(uint player, uint channel) => Machine.Call(0x00694C24).Ecx(player).Arg(channel).Add();

		public void ReleaseEffect(uint effect) => Machine.Call(0x0073D160).Ecx(effect).Add();

		public void ReleaseWidget(uint widget) => Machine.Call(0x007127B0).Ecx(widget).Add();

		public void ReleaseSlotHold(uint instance, uint slot) => Machine.Call(0x0066B4D8).Ecx(instance).Arg(slot).Add();

		public void ResetOverlay() => Machine.Call(0x00717D48).Add();

		public void RestoreOverlayLayer(uint layer) => Machine.Call(0x00717ED8).Arg(layer).Add();

		public uint IsOverlayLayerActive(uint layer)
		{
			Machine.Call(0x00716BA0).Arg(layer).Add();
			return Next(0x00716BA0);
		}

		public void SetOverlayVisible(uint visible) => Machine.Call(0x00791748).Arg(visible).Add();

		public uint GetSelectedRowIndex()
		{
			Machine.Call(0x00694C6C).Add();
			return Next(0x00694C6C);
		}

		public uint IsPlayerInRange(uint instance, uint radius)
		{
			Machine.Call(0x0064CBB4).Ecx(instance).Arg(radius).Add();
			return Next(0x0064CBB4);
		}

		public void RegisterMarker(uint instance, uint slot) => Machine.Call(0x0064CC10).Ecx(instance).Arg(slot).Add();

		public void PlayPositionalSound(uint soundId, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(soundId).Arg(position).Arg(offset).Arg(flags).Add();

		public uint IsGameConnected()
		{
			Machine.Call(0x0052CF54).Add();
			return Next(0x0052CF54);
		}

		public void SendTriggerPacket(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public uint CreateEffect(uint instance, uint slot)
		{
			Machine.Call(0x0073CD8C).Arg(instance).Arg(slot).Add();
			return Next(0x0073CD8C);
		}

		public uint GetString(uint id)
		{
			Machine.Call(0x0079317C).Arg(id).Add();
			return Next(0x0079317C);
		}

		public uint GetResource(uint id)
		{
			Machine.Call(0x0073EC50).Arg(id).Add();
			return Next(0x0073EC50);
		}

		public void SetEffectText(uint effect, uint text, uint resource, uint range) =>
			Machine.Call(0x0073CE70).Ecx(effect).Arg(text).Arg(resource).Arg(range).Add();

		public void SetEffectMode(uint effect, uint mode) => Machine.Call(0x0073D148).Ecx(effect).Arg(mode).Add();

		public void StartEffect(uint effect) => Machine.Call(0x0073D170).Ecx(effect).Add();

		public void SetEffectAlternateText(uint effect, uint text, uint resource, uint range) =>
			Machine.Call(0x0073D0B0).Ecx(effect).Arg(text).Arg(resource).Arg(range).Add();

		public void RebuildOverlay() => Machine.Call(0x00717D68).Add();

		public void ActivateOverlayLayer(uint layer) => Machine.Call(0x00717F08).Arg(layer).Add();

		public uint CreateWidget(uint resource, ReadOnlySpan<uint> size)
		{
			Machine.Call(0x00714AB0).Arg(resource).Arg(LowRangeCall.Stack).Data(size).Add();
			return Next(0x00714AB0);
		}

		public void AddWidgetEntry(uint widget, uint record, uint index) => Machine.Call(0x00714D34).Ecx(widget).Arg(record).Arg(index).Data(record, 0x30).Add();

		public void SetWidgetEntryEnabled(uint widget, uint enabled, uint index) => Machine.Call(0x00714D7C).Ecx(widget).Arg(enabled).Arg(index).Add();

		public void SetWidgetEntryColor(uint widget, uint color, uint index) => Machine.Call(0x00714DF8).Ecx(widget).Arg(color).Arg(index).Add();

		public double GetPositionDistance(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		public uint CallDrawGate(uint instance, uint function, uint range, uint height)
		{
			Machine.Call(function).Ecx(instance).Arg(range).Arg(height).Add();
			return Next(0x007BA468);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void BeginMarkerDraw() => Machine.Call(0x00835068).Add();

		public void SelectMarkerModel(uint model) => Machine.Call(0x00835090).Ecx(model).Add();

		public void BeginModelDraw() => Machine.Call(0x0082DBAC).Add();

		public void DrawMarkerModel(uint model, uint secondModel, uint argument) => Machine.Call(0x00835574).Ecx(model).Edx(secondModel).Arg(argument).Add();

		public void EndModelDraw() => Machine.Call(0x0082DAB0).Add();

		public void EndMarkerDraw() => Machine.Call(0x00835078).Add();
	}

	[Fact]
	public void FieldTriggerMarkerHelpers_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066B5E4_marker_helpers.json", 134, m =>
		{
			var host = new FieldTriggerMarkerTestHost(m);
			switch (m.Entry)
			{
				case 0x0066B5E4: Assert.Equal(m.Eax, FieldTriggerMarkerObject.ReadGlobalInMode11(m, host)); break;
				case 0x0066C254: Assert.Equal(m.Eax, FieldTriggerMarkerObject.IsHostConditionMet(host) ? 1u : 0u); break;
				case 0x0066C268: FieldTriggerMarkerObject.ResetAllChannels((ushort)m.Arg(0), host); break;
				case 0x0066C2AC: FieldTriggerMarkerObject.ReleaseResources(m.Ecx, m, host); break;
				case 0x0066C340: Assert.Equal(m.Eax, FieldTriggerMarkerObject.IsInactive(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FieldTriggerMarkerUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066B5F8_marker_update.json", 88, m =>
		{
			if (m.Entry != 0x0066B5F8)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			FieldTriggerMarkerObject.Update(m.Ecx, m, new FieldTriggerMarkerTestHost(m));
		});

	[Fact]
	public void FieldTriggerMarkerDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066C38C_marker_draw.json", 29, m =>
		{
			if (m.Entry != 0x0066C38C)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			FieldTriggerMarkerObject.Draw(m.Ecx, m, new FieldTriggerMarkerTestHost(m));
		});
}
