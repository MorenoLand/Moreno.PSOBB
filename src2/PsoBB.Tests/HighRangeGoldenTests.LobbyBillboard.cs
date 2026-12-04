using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LobbyBillboardHost(LowRangeVector machine) : RecordingObjectHost(machine), ILobbyBillboardHost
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

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Ret(0x008009DC);
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyObjectBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return unchecked((int)Ret(0x004F7C84));
		}

		public uint GetLobbyEvent()
		{
			Machine.Call(0x00670FB8).Add();
			return Ret(0x00670FB8);
		}

		public void SetEffectParameter(uint effect, uint parameter) => Machine.Call(0x00508D4C).Ecx(effect).Arg(parameter).Add();

		public void MoveEffect(uint effect, ReadOnlySpan<uint> position) =>
			Machine.Call(0x00508DB8).Ecx(effect).Arg(LowRangeCall.Stack).Data<uint>(position).Add();

		public void HideEffect(uint effect) => Machine.Call(0x00508F48).Ecx(effect).Add();
		public void ShowEffect(uint effect) => Machine.Call(0x00509580).Ecx(effect).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Ret(function);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void SetStackHeadIdentity() => Machine.Call(0x00830CD8).Ecx(0u).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();

		public void TransformPoint(Span<uint> point)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(LowRangeCall.Stack).Data<uint>(point).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("xform").GetString()!).CopyTo(System.Runtime.InteropServices.MemoryMarshal.AsBytes(point));
		}

		public void ScaleMatrix(uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void BeginDrawState() => Machine.Call(0x00835F78).Ecx(0u).Add();
		public void EndDrawState() => Machine.Call(0x0083603C).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8610);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8638);
		}

		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
	}

	[Fact]
	public void LobbyBillboardLifecycle_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00671C0C_lobby_billboard_lifecycle.json", 24, m =>
		{
			var host = new LobbyBillboardHost(m);
			switch (m.Entry)
			{
				case 0x00671C0C: LobbyBillboardObject.LoadBillboardTextures(m, host); break;
				case 0x00671C20: LobbyBillboardObject.LoadMainTextures(m, host); break;
				case 0x00671C34: LobbyBillboardObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00671C58: LobbyBillboardObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void LobbyBillboardSteps_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00671D08_lobby_billboard_steps.json", 123, m =>
		{
			var host = new LobbyBillboardHost(m);
			switch (m.Entry)
			{
				case 0x00671D08: LobbyBillboardObject.Update(m.Ecx, m, host); break;
				case 0x00671D50: LobbyBillboardObject.ResetOnEventChange(m.Ecx, m, host); break;
				case 0x00671D78: Assert.Equal(m.Eax, LobbyBillboardObject.GetMappedLobbyEvent(host)); break;
				case 0x00671D94: LobbyBillboardObject.StepFadeIn(m.Ecx, m); break;
				case 0x00671DCC: LobbyBillboardObject.StepFadeOut(m.Ecx, m, host); break;
				case 0x00671E1C: LobbyBillboardObject.SelectAnimation(m.Ecx, m, host); break;
				case 0x00671ED4: LobbyBillboardObject.PositionEffects(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void LobbyBillboardSync_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00671FCC_lobby_billboard_sync.json", 142, m =>
		{
			var host = new LobbyBillboardHost(m);
			switch (m.Entry)
			{
				case 0x00671FCC: LobbyBillboardObject.SynchronizeDrawStates(m, host); break;
				case 0x00672008: LobbyBillboardObject.AdvanceFrame(m.Ecx, m, host); break;
				case 0x0067206C: LobbyBillboardObject.UpdateEffectVisibility(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void LobbyBillboardDraw_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("006720E8_lobby_billboard_draw.json", 39, m =>
		{
			var host = new LobbyBillboardHost(m);
			switch (m.Entry)
			{
				case 0x006720E8: LobbyBillboardObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
