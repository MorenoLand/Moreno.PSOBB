using System;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerObjectStateTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerObjectStateHost, INativeObjectHost
	{
		private readonly ReplayedValues _values = new(machine);

		private string KeyPointer => Machine.Entry == 0x00687C98 ? $"{Machine.Arg(0):x8}" : LowRangeCall.Stack;

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		private void ApplyStores(uint ident)
		{
			if (!Machine.Vector.TryGetProperty($"store{ident:X8}", out JsonElement stores))
				return;
			foreach (JsonElement store in stores.EnumerateArray())
				Machine.WriteUInt32(store[0].GetUInt32(), store[1].GetUInt32());
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Return(0x005CABA4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Return(function);
		}

		public void ResetModeMovement(uint player) => Machine.Call(0x00695F28).Ecx(player).Add();
		public uint RefreshSlotModel(uint player) { Machine.Call(0x00685F9C).Ecx(player).Add(); return Return(0x00685F9C); }
		public void ResetPlayerState(uint player) => Machine.Call(0x00696454).Ecx(player).Add();
		public void ApplyAppearanceBlock(uint player, uint appearance) => Machine.Call(0x006960E4).Ecx(player).Arg(appearance).Add();

		public void ApplyPositionChange(uint player)
		{
			Machine.Call(0x0077A1F4).Ecx(player).Add();
			ApplyStores(0x0077A1F4);
		}

		public uint GetMotionSpeed(uint player) { Machine.Call(0x0069D1BC).Ecx(player).Add(); return Return(0x0069D1BC); }
		public void ApplyBodyMotion(uint player, uint motion, uint frames, uint speed) => Machine.Call(0x007AA624).Ecx(player).Arg(motion).Arg(frames).Arg(speed).Add();
		public uint ReadBodyVariant(uint state) { Machine.Call(0x006A7B64).Ecx(state).Add(); return Return(0x006A7B64); }
		public uint ReadBodyPose(uint state) { Machine.Call(0x006A7B80).Ecx(state).Add(); return Return(0x006A7B80); }
		public uint IsAreaOutsideList() { Machine.Call(0x00807D60).Add(); return Return(0x00807D60); }
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x008316B4).Ecx(0u).Edx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void DrawBodyModel(uint player, uint model, uint flags, uint size) => Machine.Call(0x007AAB2C).Ecx(player).Arg(model).Arg(flags).Arg(size).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void StartPlayerState(uint player, uint state, uint argument) => Machine.Call(0x00698A08).Ecx(player).Arg(state).Arg(argument).Add();
		public void StartDefaultBodyMotion(uint player) => Machine.Call(0x0069CB24).Ecx(player).Add();
		public void AllocateMotionRecord(uint player) => Machine.Call(0x00697988).Arg(player).Add();
		public void RunIdleStep(uint player) => Machine.Call(0x0069D554).Ecx(player).Add();
		public uint IsBattleRulesActive() { Machine.Call(0x0068BE84).Add(); return Return(0x0068BE84); }

		public void BuildInventory(uint player)
		{
			Machine.Call(0x0068600C).Ecx(player).Add();
			ApplyStores(0x0068600C);
		}

		public uint FindItemByKey(uint key) { Machine.Call(0x005C3A80).Arg(key).Add(); return Return(0x005C3A80); }
		public uint IsHeldSlotTaken(uint slots, uint slot) { Machine.Call(0x0069792C).Ecx(slots).Arg(slot).Add(); return Return(0x0069792C); }
		public uint IsStackableItem(uint kind, uint subKind) { Machine.Call(0x005C502C).Arg(kind).Arg(subKind).Add(); return Return(0x005C502C); }

		public void ReadItemKey(uint item, Span<byte> key)
		{
			Machine.Call(0x005C425C).Ecx(item).Arg(LowRangeCall.Stack).Add();
			if (Machine.Vector.TryGetProperty("fill005C425C", out JsonElement fill))
				Convert.FromHexString(fill[0].GetString()!).CopyTo(key);
		}

		public uint FindInventoryEntry(uint inventory, ReadOnlySpan<byte> key)
		{
			Machine.Call(0x006A4E50).Ecx(inventory).Arg(KeyPointer).Data(key).Add();
			return Return(0x006A4E50);
		}

		public uint GetEntryHolder(uint entry) { Machine.Call(0x006A60DC).Ecx(entry).Add(); return Return(0x006A60DC); }
		public void ConstructInventoryNode(uint node, uint argument) => Machine.Call(0x006A3D24).Ecx(node).Arg(argument).Add();
		public void AttachItemToNode(uint node, uint item) => Machine.Call(0x006A3DE4).Ecx(node).Arg(item).Add();
		public void SetItemHeldFlag(uint item, uint flag) => Machine.Call(0x005C4F94).Ecx(item).Arg(flag).Add();
		public void SetItemInventoryValue(uint item, uint value) => Machine.Call(0x008172D4).Ecx(item).Arg(value).Add();
		public void SetItemOwner(uint item, uint owner) => Machine.Call(0x005C4F2C).Ecx(item).Arg(owner).Add();
		public uint GetItemKeyValue(uint item) { Machine.Call(0x005C4F78).Ecx(item).Add(); return Return(0x005C4F78); }
		public void ApplyItemKeyValue(uint player, uint value) => Machine.Call(0x00770D30).Ecx(player).Arg(value).Add();
		public void SendMessage(uint code, uint position, uint first, uint second) => Machine.Call(0x00814298).Arg(code).Arg(position).Arg(first).Arg(second).Add();
		public uint GetChallengeRuleState(uint record) { Machine.Call(0x006A8F4C).Ecx(record).Add(); return Return(0x006A8F4C); }
		public uint ValidateRuleFlag(uint record) { Machine.Call(0x006A8EB0).Ecx(record).Add(); return Return(0x006A8EB0); }
		public uint GetHolderCount(uint holder) { Machine.Call(0x005C5064).Ecx(holder).Add(); return Return(0x005C5064); }

		public uint IsItemKeyValid(ReadOnlySpan<byte> key)
		{
			Machine.Call(0x005D24B0).Ecx(KeyPointer).Data(key).Add();
			return Return(0x005D24B0);
		}

		public uint GetItemKeyStackSize(ReadOnlySpan<byte> key)
		{
			Machine.Call(0x005D29B0).Ecx(KeyPointer).Data(key).Add();
			return Return(0x005D29B0);
		}

		public uint IsPoseModeActive(uint record) { Machine.Call(0x007A62F4).Ecx(record).Add(); return Return(0x007A62F4); }
		public void SelectMotionEntry(uint player, uint index) => Machine.Call(0x007A9E24).Ecx(player).Arg(index).Add();
		public void ClearFrameState(uint player) => Machine.Call(0x00696038).Ecx(player).Add();
		public void ClearFrameRecord(uint record) => Machine.Call(0x00698678).Ecx(record).Add();
	}

	[Fact]
	public void PlayerObjectControlMode_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00686984_player_control_mode.json", 43, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			Assert.Equal(0x00686984u, m.Entry);
			Assert.Equal(m.Eax, PlayerObjectStateRoutines.SetControlMode(m.Ecx, m.IntArg(0), m, host));
		});
	}

	[Fact]
	public void PlayerObjectRecordCopies_MatchUnicornGolden()
	{
		LowRangeVector.Replay("006871F0_player_record_copies.json", 19, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			switch (m.Entry)
			{
				case 0x006871F0: PlayerObjectStateRoutines.CopyBaseData(m.Ecx, m.Arg(0), m, host); break;
				case 0x00687348: PlayerObjectStateRoutines.ApplyCharacterRecord(m.Ecx, m.Arg(0), m, host); break;
				case 0x00687520: PlayerObjectStateRoutines.SetSpawnPosition(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void PlayerObjectStateHandlers_MatchUnicornGolden()
	{
		LowRangeVector.Replay("006873CC_player_state_handlers.json", 182, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			switch (m.Entry)
			{
				case 0x006873CC: PlayerObjectStateRoutines.ApplyFlaggedStateHandlers(m.Ecx, m, host); break;
				case 0x0068749C: PlayerObjectStateRoutines.DispatchStateHandler(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void PlayerObjectBodyMotion_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00687560_player_body_motion.json", 92, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			switch (m.Entry)
			{
				case 0x00687560: PlayerObjectStateRoutines.RebindSlotRecord(m.Ecx, m, host); break;
				case 0x006875A0: PlayerObjectStateRoutines.SelectBodyVariantIndex(m.Ecx, m); break;
				case 0x00687610: PlayerObjectStateRoutines.ApplyBodyMotionTable(m.Ecx, m, host); break;
				case 0x00687660: Assert.Equal(m.Eax, PlayerObjectStateRoutines.GetBodyVariant(m.Ecx, m, host)); break;
				case 0x00687670: Assert.Equal(m.Eax, unchecked((uint)PlayerObjectStateRoutines.GetBodyPose(m.Ecx, m, host))); break;
				case 0x00687684: PlayerObjectStateRoutines.RefreshBodyMotion(m.Ecx, m, host); break;
				case 0x006876B0: PlayerObjectStateRoutines.DrawBodyModel(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void PlayerObjectPoseMotion_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00687D30_player_pose_motion.json", 114, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			switch (m.Entry)
			{
				case 0x00687D30: PlayerObjectStateRoutines.SetBodyPose(m.Ecx, m.Arg(0), m, host); break;
				case 0x00687D88: PlayerObjectStateRoutines.ApplyPoseMotionEntry(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void PlayerObjectActionEnd_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("006876E8_player_action_end.json", 64, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			switch (m.Entry)
			{
				case 0x006876E8: PlayerObjectStateRoutines.EndActionState(m.Ecx, m, host); break;
				case 0x006877B0: Assert.Equal(m.Eax, PlayerObjectStateRoutines.IsLocalPlayer(m.Ecx, m)); break;
				case 0x006877C8: PlayerObjectStateRoutines.ClearActionCounter(m.Ecx, m); break;
				case 0x00687E54: PlayerObjectStateRoutines.ResetFrameState(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void PlayerObjectItemIntake_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00687904_player_item_intake.json", 113, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			switch (m.Entry)
			{
				case 0x00687904: Assert.Equal(m.Eax, PlayerObjectStateRoutines.AddItemToInventory(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00687BF8: PlayerObjectStateRoutines.SetBattleStatValue(m.Ecx, m.Arg(0), m, host); break;
				case 0x00687C70: Assert.Equal(m.Eax, PlayerObjectStateRoutines.CanAcceptItem(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00687C98: Assert.Equal(m.Eax, PlayerObjectStateRoutines.CanAcceptItemKey(m.Ecx, m.Bytes(m.Arg(0), 0x14), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
	}

	[Fact]
	public void PlayerObjectInventoryRestore_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("006877D8_player_inventory_restore.json", 46, m =>
		{
			var host = new PlayerObjectStateTestHost(m);
			Assert.Equal(0x006877D8u, m.Entry);
			PlayerObjectStateRoutines.RestoreHeldItems(m.Ecx, m.Arg(0), m, host);
		});
	}
}
