using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerAttachedTaskUpdatesTestHost : RecordingObjectHost, IPlayerAttachedTaskUpdatesHost
	{
		private readonly Dictionary<uint, int> _used = [];

		public PlayerAttachedTaskUpdatesTestHost(LowRangeVector machine) : base(machine)
		{
			Allocated = Values(0x005CABA4)[0];
		}

		private uint[] Values(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return [0];
			return element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
		}

		private uint Ret(uint ident)
		{
			uint[] values = Values(ident);
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Ret(0x0068D5A8);
		}

		public uint SpawnEffect(uint position, uint kind)
		{
			Machine.Call(0x00509590).Arg(position).Arg(kind).Add();
			return Ret(0x00509590);
		}

		public uint StartEffect(uint position, uint effect, uint flags)
		{
			Machine.Call(0x0050B7A4).Arg(position).Arg(effect).Arg(flags).Add();
			return Ret(0x0050B7A4);
		}

		public void TagEffectSlot(uint effect, uint slot) => Machine.Call(0x00508F14).Ecx(effect).Arg(slot).Add();

		public uint IsActiveGameplayMode()
		{
			Machine.Call(0x00807D60).Add();
			return Ret(0x00807D60);
		}

		public uint HasCurrentTag(uint player)
		{
			Machine.Call(0x006877B0).Ecx(player).Add();
			return Ret(0x006877B0);
		}

		public uint GetLiveEffect(uint task)
		{
			Machine.Call(0x00697268).Ecx(task).Add();
			return Ret(0x00697268);
		}

		public void GetAttachPoint(uint player, uint function, uint index, Span<uint> point)
		{
			Machine.Call(function).Ecx(player).Arg(index).Arg(LowRangeCall.Stack).Add();
			JsonElement values = Machine.Vector.GetProperty("point");
			for (int i = 0; i < 3; i++)
				point[i] = values[i].GetUInt32();
		}

		public uint MoveEffect(uint effect, ReadOnlySpan<uint> position)
		{
			Machine.Call(0x00508DB8).Ecx(effect).Arg(LowRangeCall.Stack).Data(position).Add();
			return Ret(0x00508DB8);
		}

		public void InvokeCallback(uint function, uint player)
		{
			Machine.Call(function).Arg(player).Add();
			Ret(function);
		}

		public uint AreParentsUnqueued(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Ret(0x008173B4);
		}

		public uint IsLockedOut(uint player)
		{
			Machine.Call(0x00689B44).Ecx(player).Add();
			return Ret(0x00689B44);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void TranslateStackHead(uint vector) =>
			Machine.Call(0x008316B4).Ecx(0u).Edx(vector).Data(vector, 12).Data(PlayerAttachedTaskUpdates.RenderFlagsGlobal, 4).Add();

		public void RotateStackHeadY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void ScaleStackHead(uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void ApplyColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();

		public void DrawModel(uint model)
		{
			Machine.Call(0x0082E1E8).Arg(model).Add();
			Machine.WriteUInt32(PlayerAttachedTaskUpdates.RenderFlagsGlobal, 0x0BAD0001);
			for (uint i = 0; i < 4; i++)
				Machine.WriteUInt32(PlayerAttachedTaskUpdates.RenderColorGlobal + 4 * i, 0x0BAD0002 + i);
		}

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public uint PopMatrix()
		{
			Machine.Call(0x0082DA80).Add();
			return Ret(0x0082DA80);
		}
	}

	private static void ReplayPlayerAttachedTaskUpdates(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new PlayerAttachedTaskUpdatesTestHost(m);
			uint eax = m.Entry switch
			{
				0x0069755C => PlayerAttachedTaskUpdates.Draw(m.Ecx, m, host),
				0x006976A8 => PlayerAttachedTaskUpdates.GetLevel(m.Ecx, m),
				0x00697988 => PlayerAttachedTaskUpdates.CreateEffectFollower(m.Arg(0), m, host),
				0x00697A50 => PlayerAttachedTaskUpdates.ConstructEffectFollower(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				0x00697B00 => PlayerAttachedTaskUpdates.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				0x00697B2C => PlayerAttachedTaskUpdates.GetSlotPlayer(m.Ecx, m, host),
				0x00697B38 => PlayerAttachedTaskUpdates.UpdateEffectFollower(m.Ecx, m, host),
				0x00697BC0 => PlayerAttachedTaskUpdates.UpdateDelayedBurst(m.Ecx, m, host),
				0x00697C14 => PlayerAttachedTaskUpdates.CreateDelayedBurst(m.Arg(0), m, host),
				0x00697C88 => PlayerAttachedTaskUpdates.ConstructDelayedBurst(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				0x00697D28 => PlayerAttachedTaskUpdates.UpdateGatedCallback(m.Ecx, m, host),
				0x00697D60 => PlayerAttachedTaskUpdates.CreateCallbackTask(m.Arg(0), m.Arg(1), m, host),
				0x00697DD8 => PlayerAttachedTaskUpdates.ConstructCallbackTask(m.Ecx, m.Arg(0), m.Arg(1), m, host),
				0x00697E10 => PlayerAttachedTaskUpdates.UpdateCallbackTask(m.Ecx, m, host),
				0x00697E3C => PlayerAttachedTaskUpdates.CreateDelayedCallbackTask(m.Arg(0), m.Arg(1), m.Arg(2), m, host),
				0x00697EB8 => PlayerAttachedTaskUpdates.ConstructDelayedCallbackTask(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host),
				0x00697EF8 => PlayerAttachedTaskUpdates.UpdateDelayedCallbackTask(m.Ecx, m, host),
				_ => throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}."),
			};
			Assert.Equal(m.Eax, eax);
		});

	[Fact]
	public void PlayerAttachedTaskUpdates_Marker_MatchesUnicornGolden() => ReplayPlayerAttachedTaskUpdates("0069755C_player_attached_task_marker.json", 23);

	[Fact]
	public void PlayerAttachedTaskUpdates_Steps_MatchesUnicornGolden() => ReplayPlayerAttachedTaskUpdates("00697988_player_attached_task_updates.json", 69);
}
