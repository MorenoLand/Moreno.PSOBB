using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerGrowthEquipmentTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerGrowthEquipmentHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Returned(uint ident) => _values.Next($"r{ident:x8}");

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Returned(function);
		}

		public uint GetEquippedItem(uint slots, int slot)
		{
			Machine.Call(0x0069792C).Ecx(slots).Arg(slot).Add();
			return Returned(0x0069792C);
		}

		public void ReapplyOwnerItems(uint owner, uint player) => Machine.Call(0x006A55F0).Ecx(owner).Arg(player).Add();

		public uint GetClassBaseStats(int classId)
		{
			Machine.Call(0x006AC950).Arg(classId).Add();
			return Returned(0x006AC950);
		}

		public uint GetClassGrowthTable(int classId, int level)
		{
			Machine.Call(0x006AC570).Arg(classId).Arg(level).Add();
			return Returned(0x006AC570);
		}

		public uint GetClassMaxStats(int classId)
		{
			Machine.Call(0x006AC470).Arg(classId).Add();
			return Returned(0x006AC470);
		}

		public uint GetClassLevelExperience(int classId, int level)
		{
			Machine.Call(0x006AC5CC).Arg(classId).Arg(level).Add();
			return Returned(0x006AC5CC);
		}

		public float GetBodyScaleX(uint player)
		{
			Machine.Call(0x006AC420).Arg(player).Add();
			return BitConverter.UInt32BitsToSingle(Returned(0x006AC420));
		}

		public float GetBodyScaleY(uint player)
		{
			Machine.Call(0x006AC434).Arg(player).Add();
			return BitConverter.UInt32BitsToSingle(Returned(0x006AC434));
		}

		public void ConfigureCombatWindow(uint player, uint template, uint source, uint targetStats, float scaleX, float scaleY) =>
			Machine.Call(0x00770DA4).Ecx(player).Arg(template).Arg(source).Arg(targetStats).Arg(scaleX).Arg(scaleY).Add();

		public uint CanEquipItem(uint item, uint player)
		{
			Machine.Call(0x005C4214).Ecx(item).Arg(player).Arg(LowRangeCall.Stack).Add();
			return Returned(0x005C4214);
		}

		public void ApplyMotionPreset(uint player, uint preset) => Machine.Call(0x007AA4C8).Ecx(player).Arg(preset).Add();

		public uint IsTaskAlive(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Returned(0x008173B4);
		}

		public void ReapplyItemEffect(uint item) => Machine.Call(0x005C42F4).Ecx(item).Add();
		public void SetHitPoints(uint player, int hitPoints) => Machine.Call(0x00770B58).Ecx(player).Arg(hitPoints).Add();
		public void ClampHitPoints(uint player) => Machine.Call(0x00775270).Ecx(player).Add();
		public void ClampTechniquePoints(uint player) => Machine.Call(0x007776F8).Ecx(player).Add();

		public uint GetDefaultMotionWord(uint player)
		{
			Machine.Call(0x0069D1BC).Ecx(player).Add();
			return Returned(0x0069D1BC);
		}

		public uint GetIdleMotionWord(uint player)
		{
			Machine.Call(0x006A20A4).Ecx(player).Add();
			return Returned(0x006A20A4);
		}

		public uint IsLobbyCoopSession()
		{
			Machine.Call(0x00688B8C).Add();
			return Returned(0x00688B8C);
		}

		public uint GetPlayerClassMaxStats(uint player)
		{
			Machine.Call(0x006AC458).Arg(player).Add();
			return Returned(0x006AC458);
		}

		public void AddClampedStatWord(int amount, int cap, uint stat) => Machine.Call(0x0069320E).Ecx(unchecked((uint)cap)).Edx(stat).Arg(amount).Add();

		public uint CountMaterialUse(uint counters, int classId, int material, int amount)
		{
			Machine.Call(0x006A6EF4).Ecx(counters).Arg(classId).Arg(material).Arg(amount).Add();
			return Returned(0x006A6EF4);
		}
	}

	private static void ReplayPlayerGrowthEquipment(LowRangeVector m)
	{
		var host = new PlayerGrowthEquipmentTestHost(m);
		switch (m.Entry)
		{
			case 0x00690D7C: PlayerGrowthEquipment.SetLevel(m.Ecx, m.IntArg(0), m, host); break;
			case 0x00691204: PlayerGrowthEquipment.EquipItemCdecl(m.Arg(0), m.Arg(1), m.Arg(2), m, host); break;
			case 0x00691210: PlayerGrowthEquipment.EquipItem(m.Vector.GetProperty("eax_in").GetUInt32(), m.Edx, unchecked((int)m.Ecx), m, host); break;
			case 0x00691468: Assert.Equal(m.Eax, PlayerGrowthEquipment.GetCurrentMotionWord(m.Ecx, m, host)); break;
			case 0x00691478: Assert.Equal(m.Eax, PlayerGrowthEquipment.GetMotionWordForKind(m.Ecx, m.IntArg(0), m, host)); break;
			case 0x00691B30: Assert.Equal(m.Eax, PlayerGrowthEquipment.RefreshMotionStateWord(m.Ecx, m, host)); break;
			case 0x00691B74: Assert.Equal(m.Eax, PlayerGrowthEquipment.ApplyPowerMaterial(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00691BB8: PlayerGrowthEquipment.AddCappedFirstStat(m.Ecx, m.IntArg(0), m, host); break;
			case 0x00691BE0: Assert.Equal(m.Eax, PlayerGrowthEquipment.ApplyMindMaterial(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00691C28: PlayerGrowthEquipment.AddCappedSecondStat(m.Ecx, m.IntArg(0), m, host); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}

	[Fact]
	public void PlayerGrowthLevel_MatchesUnicornGolden() => LowRangeVector.Replay("00690D7C_player_growth_level.json", 18, ReplayPlayerGrowthEquipment);

	[Fact]
	public void PlayerGrowthEquip_MatchesUnicornGolden() => LowRangeVector.Replay("00691204_player_growth_equip.json", 32, ReplayPlayerGrowthEquipment);

	[Fact]
	public void PlayerGrowthMotionWord_MatchesUnicornGolden() => LowRangeVector.Replay("00691468_player_growth_motion.json", 27, ReplayPlayerGrowthEquipment);

	[Fact]
	public void PlayerGrowthMaterial_MatchesUnicornGolden() => LowRangeVector.Replay("00691B30_player_growth_material.json", 64, ReplayPlayerGrowthEquipment);
}
