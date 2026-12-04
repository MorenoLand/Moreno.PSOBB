using System;
using System.Linq;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerSlotStateRestoreHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerSlotStateRestoreHost
	{
		private readonly ReplayedValues _values = new(machine);
		private readonly uint[] _slots = machine.Vector.GetProperty("ret0069792C").EnumerateArray().Select(e => e.GetUInt32()).ToArray();

		private uint Getter(uint ident, uint record)
		{
			Machine.Call(ident).Ecx(record).Add();
			return _values.Next($"ret{ident:X8}");
		}

		public void ClearRecordBlock(uint block) => Machine.Call(0x006A91F4).Ecx(block).Add();
		public uint ReadRecordMode(uint record) => Getter(0x006A8EB0, record);
		public uint ReadRecordByte1(uint record) => Getter(0x006A8EBC, record);
		public uint ReadRecordByte2(uint record) => Getter(0x006A8ECC, record);
		public uint ReadRecordByte3(uint record) => Getter(0x006A8EDC, record);
		public uint ReadRecordByte4(uint record) => Getter(0x006A8EEC, record);
		public uint ReadRecordByte5(uint record) => Getter(0x006A92C4, record);
		public uint ReadRecordByte7(uint record) => Getter(0x006A8EFC, record);
		public uint ReadRecordByte8(uint record) => Getter(0x006A8F0C, record);
		public uint ReadRecordByte9(uint record) => Getter(0x006A8F1C, record);
		public uint ReadRecordByteB(uint record) => Getter(0x006A8F3C, record);
		public uint ReadRecordByteC(uint record) => Getter(0x006A8F4C, record);
		public uint ReadRecordByteD(uint record) => Getter(0x006A8F5C, record);
		public uint ReadRecordByteE(uint record) => Getter(0x006A8F6C, record);
		public uint ReadRecordByte10(uint record) => Getter(0x006A8FB0, record);
		public uint ReadRecordByte11(uint record) => Getter(0x006A8FE0, record);
		public uint ReadRecordWord14(uint record) => Getter(0x006A9020, record);
		public uint ReadRecordByte13(uint record) => Getter(0x006A9068, record);

		public uint ReadRecordTableByte(uint record, uint index)
		{
			Machine.Call(0x006A9284).Ecx(record).Arg(index).Add();
			return _values.Next("ret006A9284");
		}

		public uint GetSlotObject(uint table, uint index)
		{
			Machine.Call(0x0069792C).Ecx(table).Arg(index).Add();
			return _slots[index];
		}

		public void ApplyHeldEffect(uint holder, uint player, uint effect) => Machine.Call(0x006A5998).Ecx(holder).Arg(player).Arg(effect).Add();
		public void ApplyHeldEffectRange(uint holder, uint player, uint first, uint second) =>
			Machine.Call(0x006A5D34).Ecx(holder).Arg(player).Arg(first).Arg(second).Add();

		public uint ProbeSlotObject(uint slotObject, uint player, uint output)
		{
			Machine.Call(0x005C4214).Ecx(slotObject).Arg(player).Arg(output).Add();
			return _values.Next("ret005C4214");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x40F00440:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x40F00480:
				case 0x40F004C0:
				case 0x40F00E40:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x40F007C0:
					Machine.Call(function).Ecx(instance).Add();
					return _values.Next("ret40F007C0");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetPlayerMotionIndex(uint player)
		{
			Machine.Call(0x00691468).Ecx(player).Add();
			return _values.Next("ret00691468");
		}

		public void SetPlayerMotion(uint player, uint motion) => Machine.Call(0x007AA4C8).Ecx(player).Arg(motion).Add();

		public uint AllParentsUnqueued(uint slotObject)
		{
			Machine.Call(0x008173B4).Ecx(slotObject).Add();
			return _values.Next("ret008173B4");
		}

		public void ResetSlotObjectAttachment(uint slotObject) => Machine.Call(0x005C42F4).Ecx(slotObject).Add();
		public void SetPlayerStateWord(uint player, int value) => Machine.Call(0x00770B58).Ecx(player).Arg(value).Add();
		public void UpdatePlayerAfterState(uint player) => Machine.Call(0x00775270).Ecx(player).Add();
		public void FinishPlayerStateUpdate(uint player) => Machine.Call(0x007776F8).Ecx(player).Add();
		public void RestorePlayerFromRecordWord(uint player, int value) => Machine.Call(0x00690D7C).Ecx(player).Arg(value).Add();
		public void FillBlockFromTable(uint block, uint selector) => Machine.Call(0x006ACE3C).Ecx(block).Arg(selector).Add();
		public void FillBlockBytes(uint block, uint value) => Machine.Call(0x006ACF78).Ecx(block).Arg(value).Add();
		public void FillBlockWithSelector(uint block, uint selector) => Machine.Call(0x006AD080).Ecx(block).Arg(selector).Add();
		public void StoreClampedPercent(uint target, uint value) => Machine.Call(0x00697944).Ecx(target).Arg(value).Add();
		public void StoreClampedTableByte(uint table, uint value, uint index) => Machine.Call(0x006989A0).Ecx(table).Arg(value).Arg(index).Add();
		public void CopyPlayerStateWords(uint player) => Machine.Call(0x0068FDA4).Ecx(player).Add();
		public void CopyPlayerToSlotRecord(uint slotRecord, uint player) => Machine.Call(0x006AA0F8).Ecx(slotRecord).Arg(player).Add();
	}

	private static void ReplayPlayerSlotStateRestore(LowRangeVector m)
	{
		switch (m.Entry)
		{
			case 0x00690674:
				PlayerSlotStateRestorer.RestoreSlots(m, new PlayerSlotStateRestoreHost(m));
				break;
			default:
				throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
		}
	}

	[Fact]
	public void PlayerSlotStateRestoreMatchesOriginal() =>
		LowRangeVector.Replay("00690674_player_slot_state_restore.json", 62, ReplayPlayerSlotStateRestore);

	[Fact]
	public void PlayerSlotStateRestoreMixedMatchesOriginal() =>
		LowRangeVector.Replay("00690674_player_slot_state_restore_mixed.json", 24, ReplayPlayerSlotStateRestore);
}
