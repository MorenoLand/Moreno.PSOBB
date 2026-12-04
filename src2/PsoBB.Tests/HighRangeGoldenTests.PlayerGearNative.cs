using System;
using PsoBB.Player;
using PsoBB.Save;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerGearNativeTestHost(LowRangeVector machine) : IPlayerGearNativeHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"ret{ident:X8}");

		private uint Returning(LowRangeCall call, uint ident)
		{
			call.Add();
			return Next(ident);
		}

		public uint FindItemObject(uint item) => Returning(machine.Call(0x005C3A80).Arg(item).Data(item, 20), 0x005C3A80);

		public uint FindStackItemObject(ReadOnlySpan<byte> item, int offset) =>
			Returning(machine.Call(0x005C3A80).Arg(LowRangeCall.StackAt(offset)).Data(item), 0x005C3A80);

		public bool CanEquipItem(uint player, uint item) => Returning(machine.Call(0x00687904).Ecx(player).Arg(item), 0x00687904) != 0;
		public uint CallVirtual(uint instance, uint function) => Returning(machine.Call(function).Ecx(instance), function);
		public uint GetEquipmentSlot(uint table, int index) => Returning(machine.Call(0x0069792C).Ecx(table).Arg(index), 0x0069792C);

		public uint ReadInventoryItems(uint inventory, uint entries) =>
			Returning(machine.Call(0x006A5340).Ecx(inventory).Arg(entries).Data(entries, 0x348), 0x006A5340);

		public uint ReadInventoryItems(uint inventory, Span<byte> entries)
		{
			machine.Call(0x006A5340).Ecx(inventory).Arg(LowRangeCall.Stack).Data((ReadOnlySpan<byte>)entries).Add();
			if (machine.Vector.TryGetProperty("fill006A5340", out var fill))
				Convert.FromHexString(fill.GetString()!).CopyTo(entries);
			return Next(0x006A5340);
		}

		public void ReleaseInventory(uint inventory, uint owner) => machine.Call(0x006A4F94).Ecx(inventory).Arg(owner).Add();
		public void RebuildGearAfterRelease(uint player) => machine.Call(0x0068600C).Ecx(player).Add();
		public uint NextItemId(uint playerId) => Returning(machine.Call(0x005E3AAC).Arg(playerId), 0x005E3AAC);
		public void ApplyGearState(uint player, uint mode) => machine.Call(0x00687D30).Ecx(player).Arg(mode).Add();
		public bool IsUnlistedSession() => Returning(machine.Call(0x00807D60), 0x00807D60) != 0;
		public void ClearItemRecord(Span<byte> item) => CharacterSaveFixup.ClearItem(item);

		public uint FindInventoryEntry(uint inventory, ReadOnlySpan<byte> key) =>
			Returning(machine.Call(0x006A4E50).Ecx(inventory).Arg(LowRangeCall.Stack).Data(key), 0x006A4E50);

		public uint GetEntryItemObject(uint entry) => Returning(machine.Call(0x006A60DC).Ecx(entry), 0x006A60DC);
		public void SetInventoryPair(uint inventory, uint first, uint second) => machine.Call(0x006A6A08).Ecx(inventory).Arg(first).Arg(second).Add();
		public void RefreshInventory(uint inventory) => machine.Call(0x006A60F4).Ecx(inventory).Add();
		public uint ResolveValue(uint value) => Returning(machine.Call(0x008076D4).Arg(value), 0x008076D4);

		public uint FindInventoryEntryWithArgument(uint inventory, ReadOnlySpan<byte> key, uint argument) =>
			Returning(machine.Call(0x006A4B74).Ecx(inventory).Arg(LowRangeCall.Stack).Arg(argument).Data(key), 0x006A4B74);

		public bool AllParentsLive(uint node) => Returning(machine.Call(0x008173B4).Ecx(node), 0x008173B4) != 0;
		public void SendPacket(ReadOnlySpan<byte> packet) => machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(packet).Add();
		public void SetStatusEntry(uint table, uint slot, uint entry) => machine.Call(0x006A350C).Ecx(table).Arg(slot).Arg(entry).Add();
		public bool IsLocalPlayer(uint player) => Returning(machine.Call(0x006877B0).Ecx(player), 0x006877B0) != 0;
		public void PlaySound(uint sound, uint position) => machine.Call(0x00814298).Arg(sound).Arg(position).Arg(0u).Arg(0u).Add();
		public void SetFrame(uint player, int frame) => machine.Call(0x00770B58).Ecx(player).Arg(frame).Add();
		public bool CanUseActionMode(uint player) => Returning(machine.Call(0x0068A3FC).Ecx(player), 0x0068A3FC) != 0;
		public bool HasForceLockout(uint player) => Returning(machine.Call(0x00689B44).Ecx(player), 0x00689B44) != 0;
		public bool IsBattleModeActive() => Returning(machine.Call(0x00687C48), 0x00687C48) != 0;
		public uint TickPoison(uint actor) => Returning(machine.Call(0x00777BC8).Ecx(actor), 0x00777BC8);
		public uint TickParalysisOrShock(uint actor) => Returning(machine.Call(0x00777D10).Ecx(actor), 0x00777D10);
		public uint TickFreeze(uint actor) => Returning(machine.Call(0x00777F00).Ecx(actor), 0x00777F00);
		public uint TickConfuse(uint actor) => Returning(machine.Call(0x00777FD4).Ecx(actor), 0x00777FD4);
		public uint TickSlow(uint actor) => Returning(machine.Call(0x007780A8).Ecx(actor), 0x007780A8);
		public uint TickBindOrShock(uint actor) => Returning(machine.Call(0x0077818C).Ecx(actor), 0x0077818C);
		public uint TickAtpBuff(uint actor) => Returning(machine.Call(0x007782B4).Ecx(actor), 0x007782B4);
		public uint TickDfpBuff(uint actor) => Returning(machine.Call(0x00778580).Ecx(actor), 0x00778580);
		public bool ValidateSubcommand(ReadOnlySpan<byte> record) => Returning(machine.Call(0x006A9E70).Ecx(LowRangeCall.Stack).Data(record), 0x006A9E70) != 0;
		public uint GetPlayerBySlot(uint slot) => Returning(machine.Call(0x0068D5AC).Edx(slot), 0x0068D5AC);
		public void ApplyReceivedPair(uint player, uint first, uint second) => machine.Call(0x0068749C).Ecx(player).Arg(first).Arg(second).Add();
		public bool CheckCommandPair(uint player, uint first, uint second) => Returning(machine.Call(0x0068CB54).Ecx(player).Arg(first).Arg(second), 0x0068CB54) != 0;
		public uint GetCommandSound(uint player) => Returning(machine.Call(0x006AC6F8).Arg(player), 0x006AC6F8);
		public void RaiseFlagBlock(uint flags) => machine.Call(0x006982B0).Ecx(flags).Add();
		public void LowerFlagBlock(uint flags) => machine.Call(0x006982D8).Ecx(flags).Add();
	}

	[Fact]
	public void PlayerGearNativeEquip_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068F7F0_player_gear_equip.json", 29, m =>
		{
			var host = new PlayerGearNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068F7F0: PlayerGearNative.EquipItemRecord(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068F880: PlayerGearNative.DetachInventoryAndReequip(m.Ecx, m, host); break;
				case 0x0068FA2C: Assert.Equal(m.Eax, PlayerGearNative.CollectInventoryItems(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerGearNativeInventory_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068FA48_player_gear_inventory.json", 49, m =>
		{
			var host = new PlayerGearNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068FA48: Assert.Equal(m.Eax, PlayerGearNative.FindItemIdByKey(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0068FB3C: PlayerGearNative.SetInventoryPair(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068FB70: PlayerGearNative.RefreshInventory(m.Ecx, m, host); break;
				case 0x0068FB8C: Assert.Equal(m.Eax, PlayerGearNative.ResolveLinkedValue(m.Ecx, m, host)); break;
				case 0x0068FB9C: Assert.Equal(m.Eax, PlayerGearNative.FindInventoryEntryByKey(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m, host)); break;
				case 0x0068FBF4: PlayerGearNative.SendInventoryItemIds(m.Ecx, m, host); break;
				case 0x0068FD14: PlayerGearNative.ApplyStatusEntries(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerGearNativeFrame_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068FD68_player_gear_frame.json", 40, m =>
		{
			var host = new PlayerGearNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068FD68: PlayerGearNative.RestoreStoredFrameAndClearStateOf(m.Arg(0), m, host); break;
				case 0x0068FD74: PlayerGearNative.RestoreStoredFrameAndClearState(m.Ecx, m, host); break;
				case 0x0068FDA4: PlayerGearNative.ApplyStoredFrame(m.Ecx, m, host); break;
				case 0x0068FDC8: PlayerGearNative.ClearStateBitAndApplyScaledFrame(m.Ecx, m, host); break;
				case 0x0068FDDC: PlayerGearNative.ApplyScaledFrame(m.Ecx, m, host); break;
				case 0x006903A0: PlayerGearNative.RestoreStoredFrameForAlternatePlayers(m, host); break;
				case 0x0069046C: PlayerGearNative.RestoreScaledFrameAndClearState(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerGearNativeStatusTicks_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068FE48_player_gear_status_ticks.json", 32, m =>
		{
			var host = new PlayerGearNativeTestHost(m);
			uint result = m.Entry switch
			{
				0x0068FE48 => PlayerGearNative.TickPoisonWhenFree(m.Ecx, host),
				0x0068FE70 => PlayerGearNative.TickParalysisWhenFree(m.Ecx, host),
				0x0068FE98 => PlayerGearNative.TickFreezeWhenFree(m.Ecx, host),
				0x0068FEC0 => PlayerGearNative.TickConfuseWhenFree(m.Ecx, host),
				0x0068FEE8 => PlayerGearNative.TickSlowWhenFree(m.Ecx, host),
				0x0068FF10 => PlayerGearNative.TickBindWhenFree(m.Ecx, host),
				0x0068FF38 => PlayerGearNative.TickAtpBuffWhenActionable(m.Ecx, host),
				0x0068FF54 => PlayerGearNative.TickDfpBuffWhenActionable(m.Ecx, host),
				_ => throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}."),
			};
			Assert.Equal(m.Eax, result);
		});

	[Fact]
	public void PlayerGearNativePackets_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068FF70_player_gear_packets.json", 30, m =>
		{
			var host = new PlayerGearNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068FF70: PlayerGearNative.SendPairPacket(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x006903FC: PlayerGearNative.SendScaledFramePacket(m.Ecx, m, host); break;
				case 0x00690534: PlayerGearNative.SendEnterHeldModePacket(m.Ecx, m, host); break;
				case 0x006905D4: PlayerGearNative.SendLeaveHeldModePacket(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerGearNativeCommands_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00690018_player_gear_commands.json", 80, m =>
		{
			var host = new PlayerGearNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x00690018: PlayerGearNative.ReceivePairCommand(m.Arg(0), m, host); break;
				case 0x006902C0: PlayerGearNative.ReceiveVirtualCommand(m.Arg(0), m, host); break;
				case 0x00690300: PlayerGearNative.SetMotionScale(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host); break;
				case 0x00690344: Assert.Equal(m.Eax, PlayerGearNative.IsStateBit8Active(m.Ecx, m, host)); break;
				case 0x00690360: PlayerGearNative.ReceiveRestoreFrameCommand(m.Arg(0), m, host); break;
				case 0x0069042C: PlayerGearNative.ReceiveScaledFrameCommand(m.Arg(0), m, host); break;
				case 0x0069049C: PlayerGearNative.PlayCommandSound(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x006904CC: PlayerGearNative.PlayLocalSound(m.Ecx, m.Arg(0), host); break;
				case 0x006904F4: PlayerGearNative.SetFlagBlockBit1(m.Ecx, m); break;
				case 0x00690504: PlayerGearNative.ClearFlagBlockBit1(m.Ecx, m); break;
				case 0x00690514: PlayerGearNative.RaiseFlagBlock(m.Ecx, host); break;
				case 0x00690520: PlayerGearNative.LowerFlagBlock(m.Ecx, host); break;
				case 0x0069052C: Assert.Equal(m.Eax, PlayerGearNative.IsHeldMode(m.Ecx, m)); break;
				case 0x00690564: PlayerGearNative.ReceiveEnterHeldModeCommand(m.Arg(0), m, host); break;
				case 0x006905A4: PlayerGearNative.EnterHeldMode(m.Ecx, m); break;
				case 0x00690604: PlayerGearNative.ReceiveLeaveHeldModeCommand(m.Arg(0), m, host); break;
				case 0x00690644: PlayerGearNative.LeaveHeldMode(m.Ecx, m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
