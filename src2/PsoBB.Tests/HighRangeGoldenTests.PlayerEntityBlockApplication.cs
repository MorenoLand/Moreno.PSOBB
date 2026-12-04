using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the player entity block setup; the stub results come from the vector's "rets", the stub stores from "stores".</summary>
	private sealed class PlayerEntityBlockApplicationTestHost : RecordingObjectHost, IPlayerEntityBlockApplicationHost
	{
		private readonly Dictionary<uint, int> _used = [];

		public PlayerEntityBlockApplicationTestHost(LowRangeVector machine) : base(machine) => Allocated = Ret(0x005CABA4);

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		private void Store(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("stores", out JsonElement stores) || !stores.TryGetProperty($"{ident:X8}", out JsonElement element))
				return;
			foreach (JsonElement pair in element.EnumerateArray())
				Machine.WriteUInt32(pair[0].GetUInt32(), pair[1].GetUInt32());
		}

		public void RefreshAfterAppearanceFirst(uint instance) => Machine.Call(0x00695058).Ecx(instance).Add();
		public void RefreshAfterAppearanceSecond(uint instance) => Machine.Call(0x00695088).Ecx(instance).Add();
		public void RefreshAfterAppearanceThird(uint instance) => Machine.Call(0x006951A0).Ecx(instance).Add();

		public uint GetBaseStatRecord(uint instance)
		{
			Machine.Call(0x006ACC5C).Arg(instance).Add();
			return Ret(0x006ACC5C);
		}

		public uint GetGrowthStatRecord(uint instance)
		{
			Machine.Call(0x006ACC80).Arg(instance).Add();
			return Ret(0x006ACC80);
		}

		public float GetFirstStatFactor(uint instance)
		{
			Machine.Call(0x006AC420).Arg(instance).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x006AC420));
		}

		public float GetSecondStatFactor(uint instance)
		{
			Machine.Call(0x006AC434).Arg(instance).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x006AC434));
		}

		public void ComputeCombatStats(uint instance, uint appearance, uint baseStats, uint growthStats, float first, float second)
		{
			Machine.Call(0x00770DA4).Ecx(instance).Arg(appearance).Arg(baseStats).Arg(growthStats).Arg(first).Arg(second).Add();
			Store(0x00770DA4);
		}

		public uint InitializeSlotRecord(uint record, uint id, int slot)
		{
			Machine.Call(0x006A7BE8).Ecx(record).Arg(id).Arg(slot).Add();
			return Ret(0x006A7BE8);
		}

		public void ApplyHeaderFirstPass(uint instance) => Machine.Call(0x004E660C).Arg(instance).Add();
		public void ApplyHeaderSecondPass(uint instance) => Machine.Call(0x0078C418).Arg(instance).Add();

		public uint CopyWideString(uint destination, uint source)
		{
			Machine.Call(0x00857FED).Arg(destination).Arg(source).Add();
			return Ret(0x00857FED);
		}

		public void ConstructSmallRecord(uint record) => Machine.Call(0x006A7730).Ecx(record).Add();
		public void ConstructLargeRecord(uint record) => Machine.Call(0x006A726C).Ecx(record).Add();

		public void ResetPlayerState(uint instance)
		{
			Machine.Call(0x0068839C).Ecx(instance).Add();
			Store(0x0068839C);
		}

		public uint ClearTriple(uint triple)
		{
			Machine.Call(0x007087D0).Ecx(triple).Add();
			return Ret(0x007087D0);
		}
	}

	[Fact]
	public void PlayerEntityBlockApplication_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006960E4_player_entity_block_application.json", 40, m =>
		{
			var host = new PlayerEntityBlockApplicationTestHost(m);
			switch (m.Entry)
			{
				case 0x006960E4: Assert.Equal(m.Eax, PlayerEntityBlockApplication.ApplyAppearanceBlock(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00696334: Assert.Equal(m.Eax, PlayerEntityBlockApplication.ApplySlotRecord(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00696370: Assert.Equal(m.Eax, PlayerEntityBlockApplication.ApplyHeaderBlock(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00696454: Assert.Equal(m.Eax, PlayerEntityBlockApplication.ResetRuntimeState(m.Ecx, m, host)); break;
				case 0x00697428: Assert.Equal(m.Eax, PlayerEntityBlockApplication.ClassifyFlagBits(m.Ecx, m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
