using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class AncientKeyHost(LowRangeVector machine) : RecordingObjectHost(machine), IAncientKeyHost
	{
		private readonly Dictionary<uint, int> _calls = [];

		/// <summary>The next value the generator's stub for <paramref name="ident"/> returned (the last one repeats).</summary>
		private uint Return(uint ident)
		{
			if (Machine.Vector.TryGetProperty("stores", out JsonElement stores) && stores.TryGetProperty(ident.ToString("x8"), out JsonElement writes))
				foreach (JsonElement write in writes.EnumerateArray())
					Machine.WriteUInt32(write[0].GetUInt32(), write[1].GetUInt32());
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty(ident.ToString("x8"), out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_calls.TryGetValue(ident, out int index);
			_calls[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public void DestroyMotionObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionObject(uint instance, uint argument) => Machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add();
		public void AdvanceMotionFrame(uint instance) => Machine.Call(0x0061347C).Ecx(instance).Add();

		public uint CheckDraw(uint instance, uint first, uint second)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return Return(0x007BA468);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function == 0x00629950)
				return AncientKeyBase.CheckDrawRange(instance, arguments[0], arguments[1], Machine, this);
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Return(function);
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();

		public void PlaySound(int sound, uint position, uint first, uint second)
		{
			LowRangeCall call = Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second);
			if (position == 0)
				call.Arg("+null");
			else
				call.Data(position, 12);
			call.Add();
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Return(0x00816EEC);
		}

		public void SetSwitchFlag(uint flag) => Machine.Call(0x00816DD8).Arg(flag).Add();
		public void ClearSwitchFlag(uint flag) => Machine.Call(0x00816E60).Arg(flag).Add();

		public int GetAreaIndex()
		{
			Machine.Call(0x00807E78).Add();
			return (int)Return(0x00807E78);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Return(0x0068D5A8);
		}

		public uint HeadingBetween(uint from, uint to)
		{
			Machine.Call(0x007A90A8).Arg(from).Arg(to).Data(from, 12).Data(to, 12).Add();
			return Return(0x007A90A8);
		}

		public void RequestPlayerAction(uint player, uint action, uint heading) =>
			Machine.Call(0x00694430).Ecx(player).Arg(action).Arg(heading).Add();

		public uint GetControllerIndex()
		{
			Machine.Call(0x00694C6C).Add();
			return Return(0x00694C6C);
		}

		public uint IsButtonPressed(uint controller, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(controller).Arg(mask).Add();
			return Return(0x007C1160);
		}

		public void BroadcastTargetProbe(uint instance, int mode) => Machine.Call(0x006946A8).Arg(instance).Arg(mode).Add();

		public void SendMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0078EA2C));
		}

		public void DebugPrint(uint first, uint second, uint third) => Machine.Call(0x0061CDB0).Arg(first).Arg(second).Arg(third).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint vector) => Machine.Call(0x0083C0A0).Ecx(matrix).Edx(vector).Data(vector, 12).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DrawPosedModel(uint root, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(root).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void SetRenderColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void FreeMemory(uint pointer) => Machine.Call(0x00857E98).Arg(pointer).Add();

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Return(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Return(0x005B8624);
		}

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Return(0x008009DC);
		}

		public void FreeTextureList(uint textures)
		{
			Machine.Call(0x00800B5C).Arg(textures).Add();
			_ = Return(0x00800B5C);
		}
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
	}

	[Fact]
	public void AncientKeyBase_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006296A4_ancient_key_base.json", 167, m =>
		{
			var host = new AncientKeyHost(m);
			switch (m.Entry)
			{
				case 0x006296A4: AncientKeyBase.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006296C8: AncientKeyBase.Destroy(m.Ecx, m, host); break;
				case 0x00629718: AncientKeyBase.ApplySetData(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062974C: AncientKeyBase.ReadKeyId(m.Ecx, m); break;
				case 0x00629784: AncientKeyBase.RefreshTurned(m.Ecx, m, host); break;
				case 0x006297C4: Assert.Equal(m.Eax, AncientKeyBase.IsInteracting(m.Ecx, m, host)); break;
				case 0x00629814: Assert.Equal(m.Eax, AncientKeyBase.RunSlot20(m.Ecx, m, host)); break;
				case 0x0062981C: Assert.Equal(m.Eax, AncientKeyBase.RunSlot21(m.Ecx, m, host)); break;
				case 0x00629824: AncientKeyBase.ProbeTarget(m.Ecx, m, host); break;
				case 0x0062986C: AncientKeyBase.SendKeyMessage(m.Ecx, m, host); break;
				case 0x006298B4: AncientKeyBase.PlayStateSound(m.Ecx, m, host); break;
				case 0x00629918: AncientKeyBase.PlayAreaSound(m.Ecx, m, host); break;
				case 0x00629950: Assert.Equal(m.Eax, AncientKeyBase.CheckDrawRange(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062998C: Assert.Equal(m.Eax, AncientKeyBase.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006299FC: AncientKeyBase.Update(m.Ecx, m, host); break;
				case 0x00629A64: AncientKeyBase.NormalizeKeyId(m.Ecx, m, host); break;
				case 0x00629AD4: AncientKeyBase.HandleKeyMessage(m.Ecx, m.Arg(0), m, host); break;
				case 0x00629B64: AncientKeyBase.TurnPlayerToward(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void AncientKeyRadius_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00629C44_ancient_key_radius.json", 32, m =>
		{
			var host = new AncientKeyHost(m);
			switch (m.Entry)
			{
				case 0x00629C44: AncientKeyBase.InitializeParameters(m); break;
				case 0x00629C64: Assert.Equal(m.Eax, AncientKeyBase.IsAnyEntityWithinRadius(m.Ecx, m, host)); break;
				case 0x00629CC8: Assert.Equal(m.Eax, AncientKeyBase.IsLocalPlayerWithinRadius(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void AncientKey01_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00629D14_ancient_key01.json", 38, m =>
		{
			var host = new AncientKeyHost(m);
			switch (m.Entry)
			{
				case 0x00629D14: AncientKey01Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00629D38: AncientKey01Object.Destroy(m.Ecx, m, host); break;
				case 0x00629DA0: AncientKey01Object.StepMotion(m.Ecx, m, host); break;
				case 0x00629DB4: AncientKey01Object.Draw(m.Ecx, m, host); break;
				case 0x00629E64: AncientKey01Object.Release(m, host); break;
				case 0x00629F4C: Assert.Equal(m.Eax, AncientKey01Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062A0A8: AncientKey01Object.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void AncientKey02_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062A194_ancient_key02.json", 66, m =>
		{
			var host = new AncientKeyHost(m);
			switch (m.Entry)
			{
				case 0x0062A194: AncientKey02Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062A1B8: AncientKey02Object.Destroy(m.Ecx, m, host); break;
				case 0x0062A220: AncientKey02Object.StepPulseFast(m.Ecx, m, host); break;
				case 0x0062A2A8: AncientKey02Object.StepPulseSlow(m.Ecx, m, host); break;
				case 0x0062A330: AncientKey02Object.Draw(m.Ecx, m, host); break;
				case 0x0062A450: AncientKey02Object.Release(m, host); break;
				case 0x0062A520: Assert.Equal(m.Eax, AncientKey02Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062A650: AncientKey02Object.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void AncientDoorPanel_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062A728_ancient_door_panel.json", 64, m =>
		{
			var host = new AncientKeyHost(m);
			switch (m.Entry)
			{
				case 0x0062A728: AncientDoorPanelObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062A74C: AncientDoorPanelObject.Destroy(m.Ecx, m, host); break;
				case 0x0062A79C: AncientDoorPanelObject.SlideDown(m.Ecx, m); break;
				case 0x0062A7B8: AncientDoorPanelObject.StepFade(m.Ecx, m); break;
				case 0x0062A840: AncientDoorPanelObject.PlayUseSound(m.Ecx, host); break;
				case 0x0062A858: AncientDoorPanelObject.Draw(m.Ecx, m, host); break;
				case 0x0062A958: AncientDoorPanelObject.Release(m, host); break;
				case 0x0062AA20: Assert.Equal(m.Eax, AncientDoorPanelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0062AB58: AncientDoorPanelObject.InitializeStep(m); break;
				case 0x0062AB64: AncientDoorPanelObject.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
