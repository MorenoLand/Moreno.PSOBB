using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerTaskDrawPassTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerTaskDrawPassHost
	{
		private readonly Dictionary<uint, int> _used = [];

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Ret(0x00807AC0);
		}

		public uint MeasureDrawRange(uint instance, uint first, uint second, uint third)
		{
			Machine.Call(0x007BA638).Ecx(instance).Arg(first).Arg(second).Arg(third).Add();
			return Ret(0x007BA638);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			Assert.Equal(0x00689B50u, function);
			return PlayerTaskDrawPass.IsWithinDrawRange(instance, this);
		}

		public void GetAttachPoint(uint instance, uint function, uint index, Span<uint> point)
		{
			Machine.Call(function).Ecx(instance).Arg(index).Arg(LowRangeCall.Stack).Add();
			JsonElement values = Machine.Vector.GetProperty("point");
			for (int i = 0; i < 3; i++)
				point[i] = values[i].GetUInt32();
		}

		public uint IsOverlayAreaActive()
		{
			Machine.Call(0x00505B00).Add();
			return Ret(0x00505B00);
		}

		public uint BeginPlayerOverlay(uint slot, uint mode)
		{
			Machine.Call(0x00505A9C).Arg(slot).Arg(mode).Add();
			return Ret(0x00505A9C);
		}

		public void EndPlayerOverlay(uint mode) => Machine.Call(0x00505BF8).Arg(mode).Add();

		public uint IsPositionInViewRadius(uint position, uint radius)
		{
			Machine.Call(0x00502C78).Arg(position).Arg(radius).Add();
			return Ret(0x00502C78);
		}

		public uint IsStatusBit800000Set(uint instance)
		{
			Machine.Call(0x00688E9C).Ecx(instance).Add();
			return Ret(0x00688E9C);
		}

		public uint IsFlag100WithoutFlag4000000(uint instance)
		{
			Machine.Call(0x0069D6D8).Ecx(instance).Add();
			return Ret(0x0069D6D8);
		}

		public uint CanUseActionMode(uint instance)
		{
			Machine.Call(0x0068A3FC).Ecx(instance).Add();
			return Ret(0x0068A3FC);
		}

		public void StartAction(uint instance, int action, uint priority) => Machine.Call(0x00698A08).Ecx(instance).Arg(action).Arg(priority).Add();
		public void PrepareDrawState(uint instance) => Machine.Call(0x00794548).Arg(instance).Add();
		public void RestoreDrawState() => Machine.Call(0x00794750).Add();
		public void InitializeRenderStateRecord(uint record) => Machine.Call(0x0069830C).Ecx(record).Add();
		public void ApplyRenderStateRecord(uint record) => Machine.Call(0x00698348).Ecx(record).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void TranslateStackHead(ReadOnlySpan<uint> vector) => Machine.Call(0x008316B4).Data(vector).Add();
		public void RotateStackHeadY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void RotateStackHeadX(uint angle) => Machine.Call(0x0082E9E4).Ecx(0u).Edx(angle).Add();
		public void RotateStackHeadZ(uint angle) => Machine.Call(0x00830C04).Ecx(0u).Edx(angle).Add();
		public void TranslateStackHead(uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void ScaleStackHead(uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();

		public void ComputeDirectionAngles(uint direction, out uint first, out uint second)
		{
			Machine.Call(0x007A8D98).Arg(direction).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(direction, 12).Add();
			JsonElement angles = Machine.Vector.GetProperty("angles");
			first = angles[0].GetUInt32();
			second = angles[1].GetUInt32();
		}

		public void SetRenderFlags(uint flags) => Machine.Call(0x0082D6F0).Arg(flags).Add();
		public void SetDepthRange(int first, uint second) => Machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();
		public void ApplyColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void ResetViewRenderState() => Machine.Call(0x007A9044).Add();
		public void ApplyDimRenderColor() => Machine.Call(0x007A950C).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void BeginPosedModelDraw() => Machine.Call(0x0082FA9C).Add();
		public void EndPosedModelDraw() => Machine.Call(0x0082FAAC).Add();
		public void UpdateModelPose(uint instance) => Machine.Call(0x007AA8C8).Ecx(instance).Add();
		public void UpdateModelPoseFlagged(uint instance) => Machine.Call(0x007AA984).Ecx(instance).Add();
		public void UpdateBodyModel(uint instance, uint first, uint second, uint third) => Machine.Call(0x007AAB2C).Ecx(instance).Arg(first).Arg(second).Arg(third).Add();
		public void DrawBlobShadow(uint mode) => Machine.Call(0x0052D46C).Arg(mode).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();
		public void SelectDrawPass(uint pass) => Machine.Call(0x007A94A0).Arg(pass).Add();
		public void RestoreDrawPass() => Machine.Call(0x007A94B0).Add();
		public void BeginAttachmentOverlay() => Machine.Call(0x004E71A8).Add();
		public void EndAttachmentOverlay() => Machine.Call(0x004E71C8).Add();
		public void DrawAttachment(uint model, uint record, uint value, uint dim) => Machine.Call(0x004E70C4).Arg(model).Arg(record).Arg(value).Arg(dim).Add();
	}

	private static void ReplayPlayerTaskDrawPass(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new PlayerTaskDrawPassTestHost(m);
			switch (m.Entry)
			{
				case 0x00689B50: Assert.Equal(m.Eax, PlayerTaskDrawPass.IsWithinDrawRange(m.Ecx, host)); break;
				case 0x00689B80: PlayerTaskDrawPass.Render(m.Ecx, m, host); break;
				case 0x00689D2C: PlayerTaskDrawPass.RenderWithOverlayDistance(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host); break;
				case 0x00689DEC: PlayerTaskDrawPass.DrawPlayerModel(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068A088: PlayerTaskDrawPass.DrawAttachedModels(m.Ecx, m, host); break;
				case 0x0068A1A8: PlayerTaskDrawPass.PoseBodyModel(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068A1E4: PlayerTaskDrawPass.ApplyFadeRenderState(m.Ecx, m, host); break;
				case 0x0068A22C: PlayerTaskDrawPass.RenderNearView(m.Ecx, m, host); break;
				case 0x0068A320: Assert.Equal(m.Eax, PlayerTaskDrawPass.StartPendingAction(m.Ecx, m, host)); break;
				case 0x0068A3E0: Assert.Equal(m.Eax, PlayerTaskDrawPass.IsActionReady(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerTaskDrawPass_Range_MatchesUnicornGolden() => ReplayPlayerTaskDrawPass("00689B50_player_task_draw_range.json", 96);

	[Fact]
	public void PlayerTaskDrawPass_Model_MatchesUnicornGolden() => ReplayPlayerTaskDrawPass("00689DEC_player_task_draw_model.json", 99);

	[Fact]
	public void PlayerTaskDrawPass_NearViewAndActions_MatchesUnicornGolden() => ReplayPlayerTaskDrawPass("0068A22C_player_task_near_view.json", 73);
}
