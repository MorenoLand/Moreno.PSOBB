using System;
using PsoBB.Core;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class EquipSlotSyncReplayHost(LowRangeVector machine) : IEquipSlotSyncHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Ret(uint ident) => _values.Next($"ret{ident:X8}");

		public uint GetSlotObject(uint slotTable, int index)
		{
			machine.Call(0x0069792C).Ecx(slotTable).Arg(index).Add();
			return Ret(0x0069792C);
		}

		public uint QuerySlotObjectState(uint slotObject, uint player, int flag)
		{
			machine.Call(0x005C4214).Ecx(slotObject).Arg(player).Arg(flag).Add();
			return Ret(0x005C4214);
		}

		public uint DispatchSubcommand(ReadOnlySpan<byte> record)
		{
			machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(0x008003E0);
		}

		public uint CanApplyRecord(ReadOnlySpan<byte> record)
		{
			machine.Call(0x006A9E70).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(0x006A9E70);
		}

		public uint ValidateEquipRecord(ReadOnlySpan<byte> record)
		{
			machine.Call(0x006A996C).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(0x006A996C);
		}

		public uint GetPlayerByClientId(uint clientId)
		{
			machine.Call(0x0068D5AC).Arg(clientId).Add();
			return Ret(0x0068D5AC);
		}

		public uint FindInventoryNode(uint inventory, uint itemId)
		{
			machine.Call(0x006A6A60).Ecx(inventory).Arg(itemId).Add();
			return Ret(0x006A6A60);
		}

		public uint GetInventoryItemData(uint node)
		{
			machine.Call(0x006A60DC).Ecx(node).Add();
			return Ret(0x006A60DC);
		}

		public void CombineItems(uint first, uint second) => machine.Call(0x005C507C).Ecx(first).Arg(second).Add();

		public uint IsBattleSettingsActive()
		{
			machine.Call(0x00687C48).Add();
			return Ret(0x00687C48);
		}

		public uint GetBattleRuleMode(uint settings)
		{
			machine.Call(0x006A8ECC).Ecx(settings).Add();
			return Ret(0x006A8ECC);
		}

		public uint GetBattleRuleSubmode(uint settings)
		{
			machine.Call(0x006A8EDC).Ecx(settings).Add();
			return Ret(0x006A8EDC);
		}

		public void ApplySlotEquip(uint player, uint equipValue, uint itemData) =>
			machine.Call(0x00691210).Ecx(equipValue).Edx(itemData).Arg(player).Add();

		public void BuildRecordStatBlocks(uint record, uint player, Span<byte> itemBlock, Span<byte> unitBlock, Span<byte> statBlock, int flag) =>
			machine.Call(0x005D330C).Ecx(record).Arg(player).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(flag)
				.Data(record, 12).Data(itemBlock).Data(unitBlock).Data(statBlock).Add();

		public uint GetClassStatRecord(uint player)
		{
			machine.Call(0x006AC458).Arg(player).Add();
			return Ret(0x006AC458);
		}

		public int Clamp(int value, int min, int max)
		{
			machine.Call(0x007A8F0C).Arg(value).Arg(min).Arg(max).Add();
			return (int)Ret(0x007A8F0C);
		}

		public void CombineEffectiveStats(uint output, uint player, ReadOnlySpan<byte> statBlock, ReadOnlySpan<byte> itemBlock, ReadOnlySpan<byte> unitBlock)
		{
			machine.Call(0x0069807C).Arg(output).Arg(player).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack)
				.Data(statBlock).Data(itemBlock).Data(unitBlock).Add();
			for (int index = 0; index < 5; index++)
				machine.WriteUInt32(output + (uint)index * 4, machine.Vector.GetProperty("fill")[index].GetUInt32());
		}

		public void ApplySlotStats(uint slotObject, uint function, Span<byte> itemBlock, Span<byte> unitBlock, Span<byte> statBlock)
		{
			machine.Call(function).Ecx(slotObject).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack)
				.Data(itemBlock).Data(unitBlock).Data(statBlock).Add();
			Ret(function);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Ret(function);
		}

		public uint GetPlayerStateCode(uint player)
		{
			machine.Call(0x00691468).Ecx(player).Add();
			return Ret(0x00691468);
		}

		public void SetEntityStateValue(uint player, uint value)
		{
			machine.Call(0x007AA4C8).Ecx(player).Arg(value).Add();
			Ret(0x007AA4C8);
		}

		public uint IsTaskChainLive(uint slotObject)
		{
			machine.Call(0x008173B4).Ecx(slotObject).Add();
			return Ret(0x008173B4);
		}

		public void RefreshSlotObject(uint slotObject) => machine.Call(0x005C42F4).Ecx(slotObject).Add();
		public void SetPrimaryStatWord(uint player, int value) => machine.Call(0x00770B58).Ecx(player).Arg(value).Add();
		public void ClampPrimaryStatWord(uint player) => machine.Call(0x00775270).Ecx(player).Add();
		public void ClampSecondaryStatWord(uint player) => machine.Call(0x007776F8).Ecx(player).Add();
	}

	[Fact]
	public void EquipSlotSyncNotices_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068DD44_equip_slot_notices.json", 32, m =>
		{
			var host = new EquipSlotSyncReplayHost(m);
			switch (m.Entry)
			{
				case 0x0068DD44: Assert.Equal(m.Eax, EquipSlotSync.NotifySlot6Released(m.Ecx, m, host)); break;
				case 0x0068DE54: Assert.Equal(m.Eax, EquipSlotSync.BroadcastItemEquip(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0068DEB8: Assert.Equal(m.Eax, EquipSlotSync.CanEquipUnderBattleRules(m.Ecx, m.Arg(0), m, host) ? 1u : 0u); break;
				case 0x0068DFD8: Assert.Equal(m.Eax, EquipSlotSync.BroadcastItemUnequip(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EquipSlotSyncRecords_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068DDB4_equip_slot_records.json", 14, m =>
		{
			var host = new EquipSlotSyncReplayHost(m);
			switch (m.Entry)
			{
				case 0x0068DDB4: EquipSlotSync.ApplyItemPairRecord(m.Arg(0), m, host); break;
				case 0x0068DF54: EquipSlotSync.ApplyEquipRecord(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EquipSlotSyncStats_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068E030_equip_slot_stats.json", 35, m =>
		{
			var host = new EquipSlotSyncReplayHost(m);
			switch (m.Entry)
			{
				case 0x0068E030: Assert.Equal(m.Eax, EquipSlotSync.BuildRecordEffectiveStats(m.Ecx, m.Arg(0), m.Arg(1), m, host) ? 1u : 0u); break;
				case 0x0068E4E8: Assert.Equal(m.Eax, (uint)EquipSlotSync.BuildItemEffectiveStats(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EquipSlotSyncRelease_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068E8A8_equip_slot_release.json", 11, m =>
		{
			var host = new EquipSlotSyncReplayHost(m);
			switch (m.Entry)
			{
				case 0x0068E8A8: EquipSlotSync.ReleaseSlotObject(m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
