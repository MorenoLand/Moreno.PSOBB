using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the small player-slot tasks; the stub results come from the vector's "rets".</summary>
	private sealed class PlayerAttachedTasksTestHost : RecordingObjectHost, IPlayerAttachedTasksHost
	{
		private readonly Dictionary<uint, int> _used = [];

		public PlayerAttachedTasksTestHost(LowRangeVector machine) : base(machine) => Allocated = Ret(0x005CABA4);

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint FindPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Ret(0x0068D5A8);
		}
	}

	[Fact]
	public void PlayerAttachedTasks_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006970FC_player_attached_tasks.json", 62, m =>
		{
			var host = new PlayerAttachedTasksTestHost(m);
			switch (m.Entry)
			{
				case 0x006970FC: PlayerAttachedTasks.DeleteSpinMarker(m.Ecx, m.Arg(0), m, host); break;
				case 0x00697160: PlayerAttachedTasks.DeleteLinkedEffect(m.Ecx, m.Arg(0), m, host); break;
				case 0x00697184: PlayerAttachedTasks.DeleteLinkedFollower(m.Ecx, m.Arg(0), m, host); break;
				case 0x006971A8: PlayerAttachedTasks.DestroyLinkedFollower(m.Ecx, m, host); break;
				case 0x006971F8: PlayerAttachedTasks.DestroyLinkedEffect(m.Ecx, m, host); break;
				case 0x00697268: Assert.Equal(m.Eax, PlayerAttachedTasks.GetLinkedEffect(m.Ecx, m)); break;
				case 0x00697288: PlayerAttachedTasks.DeleteCountdownNotify(m.Ecx, m.Arg(0), m, host); break;
				case 0x006972AC: PlayerAttachedTasks.DestroyCountdownNotify(m.Ecx, m, host); break;
				case 0x006972FC: PlayerAttachedTasks.DeleteCallback(m.Ecx, m.Arg(0), m, host); break;
				case 0x00697360: PlayerAttachedTasks.DeleteDelayedCallback(m.Ecx, m.Arg(0), m, host); break;
				case 0x006973C4: PlayerAttachedTasks.DeleteCondition(m.Ecx, m.Arg(0), m, host); break;
				case 0x0069748C: Assert.Equal(m.Eax, PlayerAttachedTasks.CreateSpinMarker(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00697550: Assert.Equal(m.Eax, PlayerAttachedTasks.SpinMarker(m.Ecx, m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
