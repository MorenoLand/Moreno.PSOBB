using System;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerNetSyncTestHost(LowRangeVector machine) : IPlayerNetSyncHost
	{
		private readonly ReplayedValues _values = new(machine);
		private int? _recordBase;

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public uint GetEquipmentObject(uint table, uint index)
		{
			machine.Call(0x0069792C).Ecx(table).Arg(index).Add();
			return Next(0x0069792C);
		}

		public void CallVirtual(uint instance, uint function, uint argument) => machine.Call(function).Ecx(instance).Arg(argument).Add();

		public uint CallVirtual(uint instance, uint function)
		{
			machine.Call(function).Ecx(instance).Add();
			return Next(function);
		}

		public uint FillEffectRecord(uint table, uint buffer)
		{
			machine.Call(0x006A5340).Ecx(table).Arg(buffer).Add();
			return Next(0x006A5340);
		}

		public void PackSlotByte(byte value, uint first, uint second) => machine.Call(0x006AD238).Arg((uint)value).Arg(first).Arg(second).Add();

		public void ApplySlotValue(uint instance, uint value) => machine.Call(0x00770B58).Ecx(instance).Arg(value).Add();

		public void Nullsub(uint ecx, uint argument) => machine.Call(0x0061CDB0).Ecx(ecx).Arg(argument).Add();

		private uint Validate(uint ident, ReadOnlySpan<byte> record)
		{
			machine.Call(ident).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Next(ident);
		}

		public uint ValidateSubcommand21(ReadOnlySpan<byte> record) => Validate(0x006A98C0, record);

		public uint ValidateSubcommand1F(ReadOnlySpan<byte> record) => Validate(0x006A9850, record);

		public uint ValidateSubcommand20(ReadOnlySpan<byte> record) => Validate(0x006A9888, record);

		public uint ValidateSubcommandAE(ReadOnlySpan<byte> record) => Validate(0x006A98E8, record);

		public uint ValidateSubcommand2C(ReadOnlySpan<byte> record) => Validate(0x006A99FC, record);

		public uint ValidateSubcommand27(ReadOnlySpan<byte> record) => Validate(0x006A9E70, record);

		public uint ConvertValue(uint value)
		{
			machine.Call(0x0080C2DC).Arg(value).Add();
			return Next(0x0080C2DC);
		}

		public void QueueLocalRecord(ReadOnlySpan<byte> record) => machine.Call(0x008004FC).Ecx(LowRangeCall.Stack).Data(record).Add();

		public void SendRecord(ReadOnlySpan<byte> record) => machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public uint GetHotbarLock()
		{
			machine.Call(0x0068BE84).Add();
			return Next(0x0068BE84);
		}

		public void SendRecordForSlot(ReadOnlySpan<byte> record, uint slot) => machine.Call(0x00800464).Ecx(LowRangeCall.Stack).Arg(slot).Data(record).Add();

		public void RunAction(uint instance, uint action, uint parameter) => machine.Call(0x00698A08).Ecx(instance).Arg(action).Arg(parameter).Add();

		public void ShiftTimerTable() => machine.Call(0x0077D578).Add();

		public uint IsSyncedPlayer(uint instance)
		{
			machine.Call(0x006877B0).Ecx(instance).Add();
			return Next(0x006877B0);
		}

		public void ApplyPositionPair(uint instance, int first, int second) => machine.Call(0x00578EB0).Arg(instance).Arg(first).Arg(second).Add();

		public uint GetNetworkMode()
		{
			machine.Call(0x006A47EC).Add();
			return Next(0x006A47EC);
		}

		public int GetBuildByte()
		{
			machine.Call(0x00415CEC).Add();
			return unchecked((int)Next(0x00415CEC));
		}

		public uint GetBuildMode(int value)
		{
			machine.Call(0x006DC358).Arg(value).Add();
			return Next(0x006DC358);
		}

		public uint EchoValue(int value)
		{
			machine.Call(0x0082C204).Arg(value).Add();
			return Next(0x0082C204);
		}

		public void ReportAssertion(uint code) => machine.Call(0x00814298).Arg(code).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint FindEffectEntry(uint table, uint id)
		{
			machine.Call(0x006A6A60).Ecx(table).Arg(id).Add();
			return Next(0x006A6A60);
		}

		public uint GetEntryObject(uint entry)
		{
			machine.Call(0x006A60DC).Ecx(entry).Add();
			return Next(0x006A60DC);
		}

		public void QueueEffect(uint table, uint first, uint player, ReadOnlySpan<byte> buffer, uint last) =>
			machine.Call(0x006A43B8).Ecx(table).Arg(first).Arg(player).Arg(LowRangeCall.Stack).Arg(last).Data(buffer).Add();

		public void ReadObjectState(uint instance, Span<byte> buffer)
		{
			machine.Call(0x005C425C).Ecx(instance).Arg(LowRangeCall.Stack).Add();
			if (machine.Vector.TryGetProperty("fill5C425C", out JsonElement fill))
				Convert.FromHexString(fill.GetString()!).CopyTo(buffer);
		}

		public void UpdateRecordByte(Span<byte> buffer, uint value) => machine.Call(0x005D2484).Ecx(LowRangeCall.Stack).Arg(value).Data(buffer).Add();

		public void InitializeRecord(Span<byte> buffer, int offset, uint value)
		{
			_recordBase ??= offset;
			machine.Call(0x005D2998).Ecx(LowRangeCall.StackAt(offset - _recordBase.Value)).Arg(value).Add();
		}

		public uint GetLocalGameFlag()
		{
			machine.Call(0x00687C48).Add();
			return Next(0x00687C48);
		}

		public int CollectEffects(uint table, uint player, Span<byte> array)
		{
			machine.Call(0x006A57D8).Ecx(table).Arg(player).Arg(LowRangeCall.Stack).Add();
			return unchecked((int)Next(0x006A57D8));
		}

		public void QueueEffects(uint table, uint positionRecord, uint player, ReadOnlySpan<byte> array, int count) =>
			machine.Call(0x006A3F9C).Ecx(table).Arg(positionRecord).Arg(player).Arg(LowRangeCall.Stack).Arg(count).Data(positionRecord, 12).Data(array).Add();

		public void ApplyEffect(uint table, uint player, uint id, uint flag) => machine.Call(0x006A6540).Ecx(table).Arg(player).Arg(id).Arg(flag).Add();

		public void RefreshEffectObject(uint instance) => machine.Call(0x0068DD44).Ecx(instance).Add();
	}

	[Fact]
	public void PlayerNetSyncRecordPacker_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068CEE8_player_sync_record.json", 16, m =>
		{
			var host = new PlayerNetSyncTestHost(m);
			switch (m.Entry)
			{
				case 0x0068CEE8: PlayerNetSyncHandlers.PackSyncRecord(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068D3E0: Assert.Equal(m.Eax, PlayerNetSyncHandlers.ReadValueBelowEightOrOne(m.Ecx, m)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerNetSyncHandlers_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068D3F8_player_net_handlers.json", 98, m =>
		{
			var host = new PlayerNetSyncTestHost(m);
			switch (m.Entry)
			{
				case 0x0068D3F8: PlayerNetSyncHandlers.HandleSubcommand21(m.Arg(0), m, host); break;
				case 0x0068D488: PlayerNetSyncHandlers.HandleSubcommand1F(m.Arg(0), m, host); break;
				case 0x0068D5C8: PlayerNetSyncHandlers.HandleSubcommand20(m.Arg(0), m, host); break;
				case 0x0068D690: PlayerNetSyncHandlers.HandleSubcommandAE(m.Arg(0), m, host); break;
				case 0x0068D734: PlayerNetSyncHandlers.HandleSubcommand2C(m.Arg(0), m, host); break;
				case 0x0068D878: PlayerNetSyncHandlers.QueueEffectForId(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068D9C4: PlayerNetSyncHandlers.QueueActiveEffects(m.Ecx, m, host); break;
				case 0x0068DAE8: Assert.Equal(m.Eax, PlayerNetSyncHandlers.HasStatusFlag1000000(m.Ecx, m)); break;
				case 0x0068DB00: PlayerNetSyncHandlers.QueueCountEffect(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0068DC5C: PlayerNetSyncHandlers.HandleSubcommand27(m.Arg(0), m, host); break;
				case 0x0068DCC8: PlayerNetSyncHandlers.SendSubcommand28AndApplyEffect(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068DCF8: PlayerNetSyncHandlers.SendSubcommand28(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
