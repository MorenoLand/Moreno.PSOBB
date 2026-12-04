using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerBagNativeTestHost(LowRangeVector machine) : IPlayerBagNativeHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Ret(uint ident) => _values.Next($"ret{ident:X8}");

		private static ReadOnlySpan<byte> Counted(ReadOnlySpan<byte> record) => record[..(record[1] * 4)];

		public uint FindPlayer(uint playerId) => playerId == 0xFFFF || playerId >= 12 ? 0 : machine.ReadUInt32(0x00A94254 + playerId * 4);

		public uint ReadOperationMode(uint player)
		{
			machine.Call(0x0068FB8C).Ecx(player).Add();
			return Ret(0x0068FB8C);
		}

		public void BroadcastRecord(ReadOnlySpan<byte> record) => machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(Counted(record)).Add();
		public void ApplyLocalRecord(ReadOnlySpan<byte> record) => machine.Call(0x00800518).Ecx(LowRangeCall.Stack).Data(Counted(record)).Add();
		public void SendEquipmentNotice(uint player) => machine.Call(0x0068DD44).Ecx(player).Add();

		private uint Check(uint ident, ReadOnlySpan<byte> record)
		{
			machine.Call(ident).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Ret(ident);
		}

		public uint ValidateEquipSlotRecord(ReadOnlySpan<byte> record) => Check(0x006A996C, record);
		public uint ValidateItemCountRecord(ReadOnlySpan<byte> record) => Check(0x006A9994, record);
		public uint ValidateDropRecord(ReadOnlySpan<byte> record) => Check(0x006A99BC, record);
		public uint ValidateTargetRecord(ReadOnlySpan<byte> record) => Check(0x006A9E70, Counted(record));

		public uint ValidateTargetRecordAt(uint record)
		{
			machine.Call(0x006A9E70).Ecx(record).Data(record, machine.ReadByte(record + 1) * 4).Add();
			return Ret(0x006A9E70);
		}

		private uint Thiscall(uint ident, uint ecx, params uint[] arguments)
		{
			LowRangeCall call = machine.Call(ident).Ecx(ecx);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Ret(ident);
		}

		public uint FindBagNodeById(uint bag, uint itemId) => Thiscall(0x006A6A60, bag, itemId);
		public uint ResolveBagNode(uint node) => Thiscall(0x006A60DC, node);
		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments) => Thiscall(function, instance, arguments.ToArray());

		public uint GetEquipmentSlot(uint table, int slot)
		{
			machine.Call(0x0069792C).Ecx(table).Arg(slot).Add();
			if (!machine.Vector.TryGetProperty("slotItems", out JsonElement items))
				return Ret(0x0069792C);
			uint[] entries = items.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			int index = slot & 0xFF;
			return index < entries.Length ? entries[index] : 0;
		}

		public uint IsTaskAlive(uint task) => Thiscall(0x008173B4, task);
		public void DetachEquippedItem(uint item) => Thiscall(0x005C42F4, item);
		public uint GetEquipmentMask(uint player) => Thiscall(0x00691468, player);
		public void ApplyEquipmentMask(uint player, uint mask) => Thiscall(0x007AA4C8, player, mask);
		public void RefreshAppearance(uint player, int value) => Thiscall(0x00770B58, player, unchecked((uint)value));
		public void RefreshDerivedStats(uint player) => Thiscall(0x00775270, player);
		public void RefreshCombatStats(uint player) => Thiscall(0x007776F8, player);
		public uint IsDescriptorValid(uint descriptor) => Thiscall(0x005D24B0, descriptor);
		public uint FindBagNodeByDescriptor(uint bag, uint descriptor) => Thiscall(0x006A4E50, bag, descriptor);
		public uint GetDescriptorStackLimit(uint descriptor) => Thiscall(0x005D6430, descriptor);
		public uint GetItemStackLimit(uint item) => Thiscall(0x005C5064, item);
		public uint GetDescriptorQuantity(uint descriptor) => Thiscall(0x005D29B0, descriptor);
		public uint UpdateBagPair(uint bag, uint player, uint first, uint second) => Thiscall(0x006A6540, bag, player, first, second);
		public uint UpdateBagTriple(uint bag, uint player, uint first, uint second, uint third) => Thiscall(0x006A6624, bag, player, first, second, third);

		public uint RemoveBagItems(uint bag, uint player, ReadOnlySpan<byte> itemIds, uint count)
		{
			machine.Call(0x006A67F4).Ecx(bag).Arg(player).Arg(LowRangeCall.Stack).Arg(count).Data(itemIds[..120]).Add();
			return Ret(0x006A67F4);
		}

		public void DropBagItem(uint bag, uint player, uint itemId, ReadOnlySpan<byte> position, int amount, int extra) =>
			machine.Call(0x006A6930).Ecx(bag).Arg(player).Arg(itemId).Arg(LowRangeCall.Stack).Arg(amount).Arg(extra).Data(position).Add();

		public uint IsItemBarLocked()
		{
			machine.Call(0x0068BE84).Add();
			return Ret(0x0068BE84);
		}

		public uint CanStoreDescriptor(uint player, uint descriptor) => Thiscall(0x00687C98, player, descriptor);
		public uint TrySpendMeseta(uint player, int amount) => Thiscall(0x007772BC, player, unchecked((uint)amount));

		public void AnnounceBoughtItem(uint descriptor, uint playerId, uint first, uint second) =>
			machine.Call(0x006D7FE4).Arg(descriptor).Arg(playerId).Arg(first).Arg(second).Add();

		public void AddMeseta(uint player, uint amount) => Thiscall(0x00770D30, player, amount);

		public uint NextSerial(uint key)
		{
			machine.Call(0x005E3AAC).Arg(key).Add();
			return Ret(0x005E3AAC);
		}

		public void ShowRecordPosition(ReadOnlySpan<byte> position) => machine.Call(0x0061CDB0).Ecx(LowRangeCall.Stack).Data(position).Add();

		public void ShowRecordPositionMode(ReadOnlySpan<byte> position, uint mode) =>
			machine.Call(0x00779DF0).Ecx(LowRangeCall.Stack).Arg(mode).Data(position).Add();

		public uint FindFieldItem(ReadOnlySpan<byte> position)
		{
			machine.Call(0x005C3A80).Arg(LowRangeCall.Stack).Data(position).Add();
			return Ret(0x005C3A80);
		}

		public uint TakeFieldItem(uint player, uint item) => Thiscall(0x00687904, player, item);
	}

	[Fact]
	public void PlayerBagUnequipMessage_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068EA40_player_bag_unequip.json", 14, m =>
			PlayerBagNativeCommands.HandleUnequipMessage(m.Arg(0), m, new PlayerBagNativeTestHost(m)));

	[Fact]
	public void PlayerBagPickupRoom_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068EC44_player_bag_room.json", 17, m =>
			Assert.Equal(m.Eax, PlayerBagNativeCommands.GetPickupRoom(m.Ecx, m.Arg(0), m, new PlayerBagNativeTestHost(m))));

	[Fact]
	public void PlayerBagRecordSenders_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068ECF8_player_bag_senders.json", 42, m =>
		{
			var host = new PlayerBagNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068ECF8: PlayerBagNativeCommands.BroadcastCommandCB(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host); break;
				case 0x0068EDAC: PlayerBagNativeCommands.BroadcastCommandCC(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068EE54: PlayerBagNativeCommands.BroadcastCommand29(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068F090: PlayerBagNativeCommands.BroadcastCommand2A(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host); break;
				case 0x0068F270: PlayerBagNativeCommands.BroadcastCommandC0(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068F344: PlayerBagNativeCommands.ApplyCommandBD(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068F6C4: PlayerBagNativeCommands.ApplyCommandBDSerial(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerBagUpdateHandlers_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068ED60_player_bag_updates.json", 45, m =>
		{
			var host = new PlayerBagNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068ED60: PlayerBagNativeCommands.HandleBagPairMessage(m.Arg(0), m, host); break;
				case 0x0068ED94: Assert.Equal(m.Eax, PlayerBagNativeCommands.ApplyBagPairUpdate(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0068EE0C: PlayerBagNativeCommands.HandleCheckedBagPairMessage(m.Arg(0), m, host); break;
				case 0x0068EEB4: PlayerBagNativeCommands.HandleBagPairMessageEarlyRead(m.Arg(0), m, host); break;
				case 0x0068EEEC: PlayerBagNativeCommands.HandleBagTripleMessage(m.Arg(0), m, host); break;
				case 0x0068EF28: Assert.Equal(m.Eax, PlayerBagNativeCommands.ApplyBagTripleUpdate(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0068EF44: PlayerBagNativeCommands.HandleBagItemListMessage(m.Arg(0), m, host); break;
				case 0x0068F118: PlayerBagNativeCommands.HandleBagDropMessage(m.Arg(0), m, host); break;
				case 0x0068F2CC: PlayerBagNativeCommands.HandleBagPairMessageC0(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerBagBuyAndMeseta_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068F1D0_player_bag_buy.json", 12, m =>
		{
			var host = new PlayerBagNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068F1D0: Assert.Equal(m.Eax, PlayerBagNativeCommands.TryBuyItem(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0068F230: Assert.Equal(m.Eax, PlayerBagNativeCommands.TryAddMeseta(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerBagFieldPickup_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068F3CC_player_bag_pickup.json", 33, m =>
		{
			var host = new PlayerBagNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068F3CC: PlayerBagNativeCommands.BroadcastPickupRecord(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068F48C: PlayerBagNativeCommands.ApplyPickupRecordLocally(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068F578:
					uint record = m.Vector.GetProperty("record").GetUInt32();
					PlayerBagNativeCommands.ApplyPickupRecord(m.Bytes(record, 28), m, host);
					break;
				case 0x0068F74C: PlayerBagNativeCommands.HandleFieldItemMessage(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
