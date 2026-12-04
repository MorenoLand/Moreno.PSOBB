using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class CharacterStatusRelayTestHost(LowRangeVector machine) : ICharacterStatusRelayHost
	{
		private readonly ReplayedValues _values = new(machine);

		private LowRangeVector Machine { get; } = machine;

		public uint GetActorById(uint id)
		{
			Machine.Call(0x0068D5AC).Edx(id).Add();
			return _values.Next("ret0068D5AC");
		}

		public uint SetColliderFlags(uint actor, uint collider, uint bits)
		{
			Machine.Call(0x007B52C4).Ecx(actor).Arg(collider).Arg(bits).Add();
			return _values.Next("ret007B52C4");
		}

		public uint ClearColliderFlags(uint actor, uint collider, uint bits)
		{
			Machine.Call(0x007B52EC).Ecx(actor).Arg(collider).Arg(bits).Add();
			return _values.Next("ret007B52EC");
		}

		public uint DispatchSubcommand(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret008003E0");
		}

		public uint ValidateTargetRecord(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9E70).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret006A9E70");
		}

		public uint ValidateHitPointRecord(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9A34).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret006A9A34");
		}

		public uint ValidatePositionRecord(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9E44).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret006A9E44");
		}

		public uint SetHitPoints(uint actor, uint amount)
		{
			Machine.Call(0x00770B58).Ecx(actor).Arg(amount).Add();
			return _values.Next("ret00770B58");
		}

		public uint AddHitPoints(uint actor, uint amount)
		{
			Machine.Call(0x007773D4).Ecx(actor).Arg(amount).Add();
			return _values.Next("ret007773D4");
		}

		public void CopyPositionToCollider(uint actor) => Machine.Call(0x0077A1F4).Ecx(actor).Add();

		public uint QueueActorRecord(uint actorId, uint kind, uint handler)
		{
			Machine.Call(0x00697E3C).Arg(actorId).Arg(kind).Arg(handler).Add();
			return _values.Next("ret00697E3C");
		}

		public uint RefreshLocalView(uint actor, uint mode)
		{
			Machine.Call(0x004D2FB4).Arg(actor).Arg(mode).Add();
			return _values.Next("ret004D2FB4");
		}

		public uint GetEquipSlotItem(uint list, uint slot)
		{
			Machine.Call(0x0069792C).Ecx(list).Arg(slot).Add();
			return CharacterSyncIndexedReturn(Machine, "ret0069792C", slot);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"ret{function:X8}");
		}

		public uint GetEventRecord(uint id)
		{
			Machine.Call(0x0080C2A4).Arg(id).Add();
			return _values.Next("ret0080C2A4");
		}

		public void StoreEventRecord(uint table, uint id, uint record) => Machine.Call(0x00815590).Ecx(table).Arg(id).Arg(record).Add();

		public void SetSceneRefresh() => Machine.Call(0x007A6114).Add();

		public uint AreaSpawnAngle(uint actor)
		{
			Machine.Call(0x006AC804).Arg(actor).Add();
			return _values.Next("ret006AC804");
		}

		public uint AreaSpawnPosition(uint actor)
		{
			Machine.Call(0x006AC7D4).Arg(actor).Add();
			return _values.Next("ret006AC7D4");
		}

		public void StoreSpawnRecord(uint actorId, uint angle, uint position) =>
			Machine.Call(0x006986EC).Arg(actorId).Arg(angle).Arg(position).Data(position, 12).Add();

		public void SendPlayerEvent(uint actor, uint eventId)
		{
			Machine.Call(0x00692398).Ecx(actor).Arg(eventId).Add();
			Machine.WriteUInt32(CharacterStatusRelay.AreaEventGlobal, _values.Next("eventStore"));
		}

		public uint CurrentAreaRecord()
		{
			Machine.Call(0x007B48C8).Add();
			return _values.Next("ret007B48C8");
		}

		public uint CurrentAreaValue()
		{
			Machine.Call(0x007B48E0).Add();
			return _values.Next("ret007B48E0");
		}

		public uint StartAreaEvent(uint eventId, uint record, uint value)
		{
			Machine.Call(0x007B4234).Arg(eventId).Arg(record).Arg(value).Add();
			return _values.Next("ret007B4234");
		}

		public uint GrowthCapRecord(uint actor)
		{
			Machine.Call(0x006AC458).Arg(actor).Add();
			return _values.Next("ret006AC458");
		}

		public uint ClassRecord(uint actor)
		{
			Machine.Call(0x006ACC5C).Arg(actor).Add();
			return _values.Next("ret006ACC5C");
		}

		public uint ClassExtraRecord(uint actor)
		{
			Machine.Call(0x006ACC80).Arg(actor).Add();
			return _values.Next("ret006ACC80");
		}

		public void ApplyClassRecords(uint target, uint actor, uint growthCaps, uint classRecord, uint extraRecord) =>
			Machine.Call(0x0069807C).Arg(target).Arg(actor).Arg(growthCaps).Arg(classRecord).Arg(extraRecord).Add();

		public void NotifyTalkCleared(uint actor) => Machine.Call(0x00688D54).Ecx(actor).Add();
	}

	[Fact]
	public void CharacterStatusRelay_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00693240_character_status_relay.json", 68, m =>
		{
			var host = new CharacterStatusRelayTestHost(m);
			uint eax = m.Entry switch
			{
				0x00693240 => CharacterStatusRelay.ClearStateBit25AndSetCollider(m.Ecx, m, host),
				0x00693258 => CharacterStatusRelay.SendSubcommand7A(m.Ecx, m, host),
				0x00693288 => CharacterStatusRelay.HandleSubcommand7A(m.Arg(0), m, host),
				0x006932C8 => CharacterStatusRelay.SetStatusBit23(m.Ecx, m, host),
				0x006932E8 => CharacterStatusRelay.HandleSubcommand7B(m.Arg(0), m, host),
				0x00693328 => CharacterStatusRelay.ClearStatusBit23(m.Ecx, m, host),
				0x006933C0 => CharacterStatusRelay.HandleHitPointSubcommand(m.Arg(0), m, host),
				0x00693498 => CharacterStatusRelay.HandlePositionSubcommand(m.Arg(0), m, host),
				0x0069357C => CharacterStatusRelay.CallSlotOneItemHook(m.Ecx, m, host),
				0x00693598 => CharacterStatusRelay.WarpToAreaStart(m.Ecx, m, host),
				0x00693620 => CharacterStatusRelay.ApplyClassRecordsTo(m.Arg(0), m.Arg(1), host),
				0x00693660 => CharacterStatusRelay.SetRefreshFlagsWide(m.Ecx, m),
				0x00693684 => CharacterStatusRelay.SetRefreshFlagsNarrow(m.Ecx, m),
				0x006936A8 => CharacterStatusRelay.BlockAt428(m.Ecx),
				0x006936B4 => CharacterStatusRelay.FlattenNameNewlines(m.Ecx, m),
				0x006936EC => CharacterStatusRelay.SuspendInputMasks(m.Ecx, m),
				0x00693728 => CharacterStatusRelay.ResumeInputMasks(m.Ecx, m, host),
				_ => throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}."),
			};
			Assert.Equal(m.Eax, eax);
		});
}
