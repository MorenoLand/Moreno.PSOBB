using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	// The fixture routes the nullsub 0x0061CDB0 through one stub per argument count: the call sites with three arguments go to 0x0061CDC0, the
	// one with four to 0x0061CDD0 and the one with none to 0x0061CDE0 (a stub logs a fixed number of arguments).
	private sealed class ProximityPanelsTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IProximityPanelHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("alloc");
		}

		private float NextFloat(string name) => BitConverter.UInt32BitsToSingle(_values.Next(name));

		public void ConstructPanelRoot(uint instance, uint parent, uint argument) => Machine.Call(0x00668B74).Ecx(instance).Arg(parent).Arg(argument).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("player");
		}

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return NextFloat("distance");
		}

		public uint HasPlayerStateFlag(uint player)
		{
			Machine.Call(0x00689410).Ecx(player).Add();
			return _values.Next("flagged");
		}

		public uint GetPlayerControllerIndex(uint player)
		{
			Machine.Call(0x00694780).Ecx(player).Add();
			return _values.Next("controller");
		}

		public uint IsControllerButtonDown(uint controller, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(controller).Arg(mask).Add();
			return _values.Next("pressed");
		}

		public void ReleaseWindow(uint window) => Machine.Call(0x007127B0).Ecx(window).Add();

		public uint TestInterfaceSlot(uint slot)
		{
			Machine.Call(0x00716BA0).Arg(slot).Add();
			return _values.Next("slot_test");
		}

		public void SelectCursorMode(uint mode) => Machine.Call(0x00791748).Arg(mode).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"call_{function:X8}");
		}

		public uint GetSecondaryVariant(uint index)
		{
			Machine.Call(0x0080C2A4).Arg(index).Add();
			return _values.Next("variant");
		}

		public void StoreVariantRecord(uint record, uint index, uint variant) => Machine.Call(0x00815590).Ecx(record).Arg(index).Arg(variant).Add();
		public void RaiseSceneChange() => Machine.Call(0x007A6114).Add();
		public void RefreshPlayerSelection(uint slot) => Machine.Call(0x007B41F4).Arg(slot).Add();
		public void SendPlayerSelection(uint player, uint value) => Machine.Call(0x00692398).Ecx(player).Arg(value).Add();

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("model");
		}

		public uint GetArchiveMotion(uint archive, int index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("motion");
		}

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return _values.Next("build_mode");
		}

		public uint NewObject(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("new");
		}

		public void ConstructRadiusObject(uint instance, uint position, uint radius) =>
			Machine.Call(0x00640FB4).Ecx(instance).Arg(position).Arg(radius).Data(position, 12).Add();

		public void UpdatePanelBase(uint instance) => ProximityPanelBase.Update(instance, Machine, this);
		public void UpdatePickerBase(uint instance) => Machine.Call(0x00669048).Ecx(instance).Add();
		public void SetPartTextureFrame(uint part, uint frame) => Machine.Call(0x0081A588).Arg(part).Arg(frame).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void BeginMeshDraw() => Machine.Call(0x00835068).Add();
		public void EndMeshDraw() => Machine.Call(0x00835078).Add();
		public void DrawMesh(uint mesh) => Machine.Call(0x00835120).Ecx(mesh).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixEuler(uint x, uint y, uint z) => Machine.Call(0x0082DF5C).Ecx(0u).Edx(x).Arg(y).Arg(z).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		private uint[] Transformed()
		{
			var values = Machine.Vector.GetProperty("transformed");
			return [values[0].GetUInt32(), values[1].GetUInt32(), values[2].GetUInt32()];
		}

		public void TransformTablePoint(uint point, uint destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(destination).Data(point, 12).Add();
			uint[] result = Transformed();
			for (uint k = 0; k < 3; k++)
				Machine.WriteUInt32(destination + 4 * k, result[k]);
		}

		// The original's point is a local of its frame, so the fixture logs its address as "stack".
		public void TransformLocalPoint(Span<uint> point)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(LowRangeCall.Stack).Data<uint>(point).Add();
			Transformed().CopyTo(point);
		}

		public uint GetWindowTemplate(uint kind)
		{
			Machine.Call(0x0073EC50).Arg(kind).Add();
			return _values.Next("template");
		}

		public uint CreateTextWindow(uint template, uint kind, uint argument)
		{
			Machine.Call(0x007354FC).Arg(template).Arg(kind).Arg(argument).Add();
			return _values.Next("window");
		}

		public uint GetSceneMode()
		{
			Machine.Call(0x007A61A4).Add();
			return _values.Next("scene_mode");
		}

		public uint GetUnitxtString(uint group, uint index)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(index).Add();
			return _values.Next("unitxt");
		}

		public void SetWindowText(uint window, uint text, uint mode, uint first, uint second) =>
			Machine.Call(0x00735DB8).Ecx(window).Arg(text).Arg(mode).Arg(first).Arg(second).Add();

		public void LayoutWindowText(uint window) => Machine.Call(0x0073608C).Ecx(window).Add();
		public void FitWindow(uint window) => Machine.Call(0x00736458).Ecx(window).Add();
		public void PlaySound(uint sound, uint first, uint second, uint third) => Machine.Call(0x00814298).Arg(sound).Arg(first).Arg(second).Arg(third).Add();

		public uint ConstructCallbackTask(uint instance, uint owner, uint callback)
		{
			Machine.Call(0x00788938).Ecx(instance).Arg(owner).Arg(callback).Add();
			return _values.Next("task");
		}

		public uint AreSessionFlagsComplete()
		{
			Machine.Call(0x006D2DEC).Add();
			return _values.Next("flags_complete");
		}

		public void NotifyRuleChange(uint rule) => Machine.Call(0x006BB100).Arg(rule).Add();
		public void RequestScene(uint scene) => Machine.Call(0x007A60DC).Arg(scene).Add();

		public uint RunSceneRequests()
		{
			Machine.Call(0x006C2F54).Add();
			return _values.Next("scene_result");
		}

		public float GetPanelMotionLength()
		{
			Machine.Call(0x0066D274).Add();
			return NextFloat("motion_length");
		}

		public uint PollLocalSlotChange()
		{
			Machine.Call(0x0066D458).Add();
			return _values.Next("slot_change");
		}

		public void ApplyPanelPartStates(uint kind) => Machine.Call(0x0066D184).Arg(kind).Add();
		public void BindPanelTextures() => Machine.Call(0x0066D4A8).Add();
		public void DrawPanelModel(uint index) => Machine.Call(0x0066D210).Arg(index).Add();
		public void DrawPanelModelPosed(uint index, uint frame) => Machine.Call(0x0066D234).Arg(index).Arg(frame).Add();
		public void ShowDebugMarker() => Machine.Call(0x0061CDE0).Add();
		public void ShowDebugText(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Add();
		public void ShowDebugTextWith(uint id, uint format, uint argument) => Machine.Call(0x0061CDC0).Arg(id).Arg(format).Arg(argument).Add();

		// The two vectors are locals of the original's frame, so the fixture logs their addresses as "stack" and the bytes they hold.
		public void ShowDebugSegment(ReadOnlySpan<uint> from, ReadOnlySpan<uint> to, uint fromColor, uint toColor) =>
			Machine.Call(0x0061CDD0).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(fromColor).Arg(toColor).Data(from).Data(to).Add();

		public void ShowDebugSphere(uint position, uint radius) => Machine.Call(0x0061CDB0).Arg(position).Arg(radius).Add();
	}

	[Fact]
	public void ProximityPanelBase_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066982C_proximity_panel_base.json", 71, m =>
		{
			var host = new ProximityPanelsTestHost(m);
			switch (m.Entry)
			{
				case 0x0066982C: Assert.Equal(m.Eax, ProximityPanelBase.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00669A58: Assert.Equal(m.Eax, ProximityPanelBase.FindPlayerInRange(m.Ecx, m.Arg(0), m.Arg(1), host)); break;
				case 0x00669BD8: ProximityPanelBase.CopyAreaToSelection(m.Ecx, m, host); break;
				case 0x006698E0: ProximityPanelBase.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityPanelSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("00669884_proximity_panel_steps.json", 186, m =>
		{
			var host = new ProximityPanelsTestHost(m);
			switch (m.Entry)
			{
				case 0x00669884: ProximityPanelModels.StepAlpha(m.Ecx, m, host); break;
				case 0x00669E24: ProximityPanelModels.StepBravo(m.Ecx, m, host); break;
				case 0x0066A1BC: ProximityPanelModels.StepCharlie(m.Ecx, m, host); break;
				case 0x0066A2B8: ProximityPanelModels.StepDelta(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityPanelDraws_MatchUnicornGolden() =>
		LowRangeVector.Replay("00669AB0_proximity_panel_draws.json", 48, m =>
		{
			var host = new ProximityPanelsTestHost(m);
			switch (m.Entry)
			{
				case 0x00669AB0: ProximityPanelModels.DrawCharlie(m.Ecx, m, host); break;
				case 0x00669E80: ProximityPanelModels.DrawBravo(m.Ecx, m, host); break;
				case 0x0066A2F8: ProximityPanelModels.DrawDelta(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityPanelSelection_MatchUnicornGolden() =>
		LowRangeVector.Replay("00669BF8_proximity_panel_selection.json", 98, m =>
		{
			var host = new ProximityPanelsTestHost(m);
			switch (m.Entry)
			{
				case 0x00669BF8: ProximityPanelModels.CommitSelection(m.Ecx, m.Arg(0), m, host); break;
				case 0x00669FA8: ProximityPanelModels.ClampHeightAndSelector(m.Ecx, m, host); break;
				case 0x0066A218: ProximityPanelModels.ClampSelectorAfterCopy(m.Ecx, m, host); break;
				case 0x0066A3B0: ProximityPanelModels.ClampSelector(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityPanelBuilders_MatchUnicornGolden() =>
		LowRangeVector.Replay("00669CB4_proximity_panel_builders.json", 59, m =>
		{
			var host = new ProximityPanelsTestHost(m);
			switch (m.Entry)
			{
				case 0x00669CB4: Assert.Equal(m.Eax, ProximityPanelModels.ConstructBravo(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066A4C0: Assert.Equal(m.Eax, ProximityPanelModels.ConstructCharlie(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066A478: Assert.Equal(m.Eax, ProximityPanelModels.ConstructDelta(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066A3FC: Assert.Equal(m.Eax, ProximityPanelModels.CreateDelta(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityPanelWindows_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066A060_proximity_panel_windows.json", 22, m =>
		{
			var host = new ProximityPanelsTestHost(m);
			switch (m.Entry)
			{
				case 0x0066A060: ProximityPanelModels.CreateTextWindow(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066A138: Assert.Equal(m.Eax, ProximityPanelModels.CreateSessionCallbackTask(m, host)); break;
				case 0x0066A270: Assert.Equal(m.Eax, ProximityPanelModels.RunSessionCallback(m, host)); break;
				case 0x0066A610: ProximityPanelModels.UpdatePicker(m.Ecx, host); break;
				case 0x0066A618: ProximityPanelModels.ProbeFramePoints(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
