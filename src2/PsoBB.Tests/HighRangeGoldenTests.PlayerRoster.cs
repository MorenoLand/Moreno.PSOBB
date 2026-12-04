using System;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>Replays the player roster callees: return values come from the vector's "rXXXXXXXX" lists and stub stores from "sXXXXXXXX".</summary>
	private sealed class PlayerRosterTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerRosterRevivalHost, IPlayerRosterMaterialsHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"r{ident:X8}");

		private void ApplyStores(uint ident)
		{
			if (!Machine.Vector.TryGetProperty($"s{ident:X8}", out JsonElement stores))
				return;
			foreach (JsonElement store in stores.EnumerateArray())
				Machine.WriteUInt32(store[0].GetUInt32(), store[1].GetUInt32());
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public uint IsOfflineBattleLobbyBlocked() { Machine.Call(0x00688B8C).Add(); return Next(0x00688B8C); }
		public uint GetClassStatCaps(uint player) { Machine.Call(0x006AC458).Arg(player).Add(); return Next(0x006AC458); }
		public void AddClampedStatWord(uint delta, uint cap, uint stat) => Machine.Call(0x0069320E).Arg($"eax={delta:x8}").Ecx(cap).Edx(stat).Add();

		public uint AddMaterialCount(uint counters, uint classId, uint kind, uint amount)
		{
			Machine.Call(0x006A6EF4).Ecx(counters).Arg(classId).Arg(kind).Arg(amount).Add();
			return Next(0x006A6EF4);
		}

		public uint AddMaterialWord2C0(uint player, uint amount) { Machine.Call(0x00770BA4).Ecx(player).Arg(amount).Add(); return Next(0x00770BA4); }
		public uint AddMaterialWord2C2(uint player, uint amount) { Machine.Call(0x00770C18).Ecx(player).Arg(amount).Add(); return Next(0x00770C18); }

		public void DispatchSubcommand(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public uint GetCharacterRecord(uint id) { Machine.Call(0x006C1BD4).Arg(id).Add(); return Next(0x006C1BD4); }
		public void RunAfterField634Reset(uint player) => Machine.Call(0x0077D578).Ecx(player).Add();
		public void StoreIdPair(uint member, uint id, uint value) => Machine.Call(0x006A7BE8).Ecx(member).Arg(id).Arg(value).Add();
		public uint QueryLinkState() { Machine.Call(0x0068BE84).Add(); return Next(0x0068BE84); }
		public uint CreateIdObject(uint id, uint value) { Machine.Call(0x0069748C).Arg(id).Arg(value).Add(); return Next(0x0069748C); }
		public void RefreshMember70C(uint member) => Machine.Call(0x00698678).Ecx(member).Add();
		public void PostIdEvent(uint code, uint group, uint id) => Machine.Call(0x006FF4AC).Arg(code).Arg(group).Arg(id).Add();
		public uint ForwardHandle(uint handle) { Machine.Call(0x0082E1E8).Arg(handle).Add(); return Next(0x0082E1E8); }

		public uint QueueObjectUpdate(uint instance, uint first, uint second)
		{
			Machine.Call(0x007B52EC).Ecx(instance).Arg(first).Arg(second).Add();
			ApplyStores(0x007B52EC);
			return Next(0x007B52EC);
		}

		public uint GetPlayerById(uint id) { Machine.Call(0x0068D5AC).Edx(id).Add(); return Next(0x0068D5AC); }
		public uint IsRecordSenderValid(ReadOnlySpan<byte> record) { Machine.Call(0x006A9E70).Ecx(LowRangeCall.Stack).Data(record).Add(); return Next(0x006A9E70); }
		public void InvokeRosterCallback(uint callback, uint player) { Machine.Call(callback).Arg(player).Add(); Next(callback); }
		public void CallVirtualWithArgument(uint player, uint function, uint argument) => Machine.Call(function).Ecx(player).Arg(argument).Add();

		public void ClearItemQuery(Span<byte> query)
		{
			Machine.Call(0x005D6A3C).Ecx(LowRangeCall.Stack).Add();
			query[..0x14].Clear();
			query[0xC..0x10].Fill(0xFF);
		}

		public uint FindInventoryItem(uint inventory, ReadOnlySpan<byte> query)
		{
			Machine.Call(0x006A4E50).Ecx(inventory).Arg(LowRangeCall.Stack).Data(query).Add();
			return Next(0x006A4E50);
		}

		public uint ResolveInventoryItem(uint node) { Machine.Call(0x006A60DC).Ecx(node).Add(); return Next(0x006A60DC); }

		public void PrepareRevivalItemUse(uint player)
		{
			Machine.Call(0x0068FD74).Ecx(player).Add();
			ApplyStores(0x0068FD74);
		}

		public uint IsRevivalItemUseHandled(uint player) { Machine.Call(0x0068FB8C).Ecx(player).Add(); return Next(0x0068FB8C); }
		public void CompleteRevivalItemUse(uint player) => Machine.Call(0x0068DD44).Ecx(player).Add();
		public uint IsRoomStateActive() { Machine.Call(0x00687C48).Add(); return Next(0x00687C48); }
		public uint GetRoomStateMode(uint state) { Machine.Call(0x006A8EFC).Ecx(state).Add(); return Next(0x006A8EFC); }
		public uint TakeMember82CFlag(uint member) { Machine.Call(0x006A9248).Ecx(member).Add(); return Next(0x006A9248); }
		public void FinishRevival(uint player) => Machine.Call(0x0069ACD4).Ecx(player).Add();
		public void ApplyRoomRevival(uint player) => Machine.Call(0x00695444).Ecx(player).Add();
		public uint GetRoomStateWord16(uint state) { Machine.Call(0x006A8F7C).Ecx(state).Add(); return Next(0x006A8F7C); }
		public uint GetPlayerWord2D8(uint player) { Machine.Call(0x007778D8).Ecx(player).Add(); return Next(0x007778D8); }
		public uint ClassifyEntityKind(uint word) { Machine.Call(0x007BA9EC).Arg(word).Add(); return Next(0x007BA9EC); }
		public void SendRoomValue(uint player, uint value) => Machine.Call(0x006859A0).Ecx(player).Arg(value).Add();
		public uint GetRoomStateWord18(uint state) { Machine.Call(0x006A8F8C).Ecx(state).Add(); return Next(0x006A8F8C); }
		public void CallVirtual(uint player, uint function) => Machine.Call(function).Ecx(player).Add();
		public uint GetGameMode() { Machine.Call(0x007A61A4).Add(); return Next(0x007A61A4); }
		public uint GetSlotTableEntry(uint index) { Machine.Call(0x0080C2A4).Arg(index).Add(); return Next(0x0080C2A4); }
		public void SetSlotTableEntry(uint table, uint slot, uint value) => Machine.Call(0x00815590).Ecx(table).Arg(slot).Arg(value).Add();
		public void RefreshGameMode() => Machine.Call(0x007A6114).Add();
		public void ReleaseHeldValue(uint held) => Machine.Call(0x007B41F4).Arg(held).Add();
		public uint GetRespawnValueA(uint player) { Machine.Call(0x006AC804).Arg(player).Add(); return Next(0x006AC804); }
		public uint GetRespawnValueB(uint player) { Machine.Call(0x006AC7D4).Arg(player).Add(); return Next(0x006AC7D4); }
		public uint GetRestoreValueA(uint player) { Machine.Call(0x006AC7C4).Arg(player).Add(); return Next(0x006AC7C4); }
		public uint GetRestoreValueB(uint player) { Machine.Call(0x006AC7A4).Arg(player).Add(); return Next(0x006AC7A4); }
		public void ApplyPlayerPlacement(uint id, uint first, uint second) => Machine.Call(0x006986EC).Arg(id).Arg(first).Arg(second).Add();
		public uint GetRespawnPairFirst() { Machine.Call(0x007B48C8).Add(); return Next(0x007B48C8); }
		public uint GetRespawnPairSecond() { Machine.Call(0x007B48E0).Add(); return Next(0x007B48E0); }
		public uint GetRestorePairFirst() { Machine.Call(0x007B48A0).Add(); return Next(0x007B48A0); }
		public uint GetRestorePairSecond() { Machine.Call(0x007B48B8).Add(); return Next(0x007B48B8); }
		public void ApplyHeldPair(uint held, uint first, uint second) => Machine.Call(0x007B4234).Arg(held).Arg(first).Arg(second).Add();
		public void ConstructTask378(uint task, uint parent, uint id) => Machine.Call(0x0073F0EC).Ecx(task).Arg(parent).Arg(id).Add();
	}

	[Fact]
	public void PlayerRosterMaterials_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00691C54_player_roster_materials.json", 105, m =>
		{
			PlayerRosterTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00691C54: Assert.Equal(m.Eax, PlayerRosterMaterials.UseEvadeMaterial(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00691C98: PlayerRosterMaterials.AddEvadeStat(m.Ecx, m.Arg(0), m, host); break;
				case 0x00691CC4: Assert.Equal(m.Eax, PlayerRosterMaterials.UseDefenseMaterial(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00691D08: PlayerRosterMaterials.AddDefenseStat(m.Ecx, m.Arg(0), m, host); break;
				case 0x00691D34: Assert.Equal(m.Eax, PlayerRosterMaterials.UseLuckMaterial(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00691D78: PlayerRosterMaterials.AddLuckStat(m.Ecx, m.Arg(0), m, host); break;
				case 0x00691DA4: Assert.Equal(m.Eax, PlayerRosterMaterials.UseMaterialWord2C0(m.Ecx, m.Arg(0), host)); break;
				case 0x00691DD0: Assert.Equal(m.Eax, PlayerRosterMaterials.UseMaterialWord2C2(m.Ecx, m.Arg(0), host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerRosterMember_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00691DFC_player_roster_member.json", 100, m =>
		{
			PlayerRosterTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00691DFC: Assert.Equal(m.Eax, PlayerRosterMember.GetCharacterRecordField218(m.Ecx, m, host)); break;
				case 0x00691E10: PlayerRosterMember.ResetField634IfLocal(m.Ecx, m, host); break;
				case 0x00691E2C: PlayerRosterMember.StoreIdPairIfLocal(m.Ecx, m, host); break;
				case 0x00691E54: Assert.Equal(m.Eax, PlayerRosterMember.GetClassGroup(m.Ecx, m)); break;
				case 0x00691E80: Assert.Equal(m.Eax, PlayerRosterMember.SetAttachedObjectByte(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00692014: PlayerRosterMember.RefreshMember70CAndClearRemoteFlag(m.Arg(0), m, host); break;
				case 0x0069204C: Assert.Equal(m.Eax, PlayerRosterMember.MatchesMaskedId(m.Ecx, m.Arg(0), m)); break;
				case 0x00692068: PlayerRosterMember.PostIdEventIfLocal(m.Ecx, m, host); break;
				case 0x0069208C: PlayerRosterMember.SendSubcommandC5(m.Ecx, m, host); break;
				case 0x006926BC: Assert.Equal(m.Eax, PlayerRosterMember.HasFlag92CBit1(m.Ecx, m)); break;
				case 0x006926D0: PlayerRosterMember.ClearReviveState(m.Ecx, m); break;
				case 0x006926DC: PlayerRosterMember.SetReviveState(m.Ecx, m); break;
				case 0x006926E8: Assert.Equal(m.Eax, PlayerRosterMember.ForwardHandle(m.Arg(0), host)); break;
				case 0x00692804: Assert.Equal(m.Eax, PlayerRosterMember.FlagForUpdate(m.Ecx, m, host)); break;
				case 0x006928A8: Assert.Equal(m.Eax, PlayerRosterMember.IsLocked(m.Ecx, m)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerRosterFlagTask_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00691ECC_player_roster_flag_task.json", 10, m =>
		{
			PlayerRosterTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00691ECC: Assert.Equal(m.Eax, CompositeBlastTaskObject.CreateSecondMemberForPlayer(m.Ecx, m, host)); break;
				case 0x00691F5C: CompositeBlastTaskObject.SetSecondMemberTargetFlags(m.Arg(0), m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerRosterTable_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00691F70_player_roster_table.json", 60, m =>
		{
			PlayerRosterTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00691F70: Assert.Equal(m.Eax, PlayerRosterTable.CountOccupiedSlots(m)); break;
				case 0x006926F4: PlayerRosterTable.ForEachPlayer(m.Arg(0), m, host); break;
				case 0x0069271C: PlayerRosterTable.ForEachLocalPlayer(m.Arg(0), m, host); break;
				case 0x00692748: PlayerRosterTable.SendLockSubcommand(m, host); break;
				case 0x0069278C: PlayerRosterTable.ApplyLockRecord(m.Arg(0), m, host); break;
				case 0x0069281C: PlayerRosterTable.SendUnlockSubcommand(m, host); break;
				case 0x00692860: PlayerRosterTable.ApplyUnlockRecord(m.Arg(0), m, host); break;
				case 0x006928C0: PlayerRosterTable.ApplyVirtualRecord(m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerRosterRevivalHelpers_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00692398_player_roster_revival_helpers.json", 51, m =>
		{
			PlayerRosterTestHost host = new(m);
			switch (m.Entry)
			{
				case 0x00692398: PlayerRosterRevival.SendSubcommand21(m.Ecx, m.Arg(0), m, host); break;
				case 0x006923DC: Assert.Equal(m.Eax, PlayerRosterRevival.UseRevivalItem(m.Ecx, m, host)); break;
				case 0x0069248C: Assert.Equal(m.Eax, PlayerRosterRevival.FindRevivalItem(m.Ecx, m, host)); break;
				case 0x00692510: Assert.Equal(m.Eax, PlayerRosterRevival.CreateTask378(m.Ecx, m, host)); break;
				case 0x006925D8: PlayerRosterRevival.RestoreRevivalState(m.Ecx, m, host); break;
				case 0x0069266C: PlayerRosterRevival.SendSubcommand9B(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PlayerRosterRevivalHandler_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006920AC_player_roster_revival_handler.json", 38, m =>
		{
			Assert.Equal(0x006920ACu, m.Entry);
			PlayerRosterRevival.HandleReviveRecord(m.Arg(0), m, new PlayerRosterTestHost(m));
		});
}
