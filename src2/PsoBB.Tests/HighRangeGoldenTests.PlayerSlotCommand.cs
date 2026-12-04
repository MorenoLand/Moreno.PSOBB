using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private const uint PlayerSlotResultCell = 0x40190000;

	private sealed class PlayerSlotCommandTestHost(LowRangeVector machine) : IPlayerSlotCommandHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint IsTargetLockSuppressed(uint player)
		{
			machine.Call(0x00689410).Ecx(player).Add();
			return _values.Next("ret00689410");
		}

		public uint HasUnlockedTargetLockBank(uint player)
		{
			machine.Call(0x0068AABC).Ecx(player).Add();
			return _values.Next("ret0068AABC");
		}

		public uint IsOperationModeAllowed()
		{
			machine.Call(0x00807D60).Add();
			return _values.Next("ret00807D60");
		}

		public int NextRandom()
		{
			machine.Call(0x008587A5).Add();
			return unchecked((int)_values.Next("ret008587A5"));
		}

		public uint CanUseActionMode(uint player)
		{
			machine.Call(0x0068A3FC).Ecx(player).Add();
			return _values.Next("ret0068A3FC");
		}

		public uint GetSlotObject(uint slotId)
		{
			machine.Call(0x0068D5AC).Edx(slotId).Add();
			return _values.Next("ret0068D5AC");
		}

		public uint IsSlotIdValid(uint slotId)
		{
			machine.Call(0x006A9F0C).Arg(slotId).Add();
			return _values.Next("ret006A9F0C");
		}

		public uint IsSlotIdReady(uint slotId)
		{
			machine.Call(0x006A9FE8).Arg(slotId).Add();
			return _values.Next("ret006A9FE8");
		}

		public uint GetActivePaletteBank(uint player)
		{
			machine.Call(0x0068AA24).Ecx(player).Add();
			return _values.Next("ret0068AA24");
		}

		public uint GetPaletteSlotCategory(uint player, uint slot)
		{
			machine.Call(0x0068AA04).Ecx(player).Arg(slot).Add();
			return _values.Next("ret0068AA04");
		}

		public uint GetPaletteSlotSubAction(uint player, uint slot)
		{
			machine.Call(0x0068AA6C).Ecx(player).Arg(slot).Add();
			return _values.Next("ret0068AA6C");
		}

		public void StartAction(uint player, uint kind, uint step) => machine.Call(0x00698A08).Ecx(player).Arg(kind).Arg(step).Add();

		public uint TrySelectTechnique(uint player, uint subAction)
		{
			machine.Call(0x006994D4).Ecx(player).Arg(subAction).Add();
			return _values.Next("ret006994D4");
		}

		public uint TrySelectWeaponAction(uint player, uint subAction)
		{
			machine.Call(0x0069A088).Ecx(player).Arg(subAction).Add();
			return _values.Next("ret0069A088");
		}

		public uint TrySelectItemAction(uint player, uint subAction)
		{
			machine.Call(0x0069A8C0).Ecx(player).Arg(subAction).Add();
			return _values.Next("ret0069A8C0");
		}

		public uint UseHotbarItem(uint player, uint subAction)
		{
			machine.Call(0x0068AADC).Ecx(player).Arg(subAction).Add();
			return _values.Next("ret0068AADC");
		}

		public float GetChargeValue(uint chargeObject)
		{
			machine.Call(0x006A7C8C).Ecx(chargeObject).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret006A7C8C"));
		}

		public uint GetChargeStep(uint chargeObject)
		{
			machine.Call(0x006A7CAC).Ecx(chargeObject).Add();
			return _values.Next("ret006A7CAC");
		}

		public void ActivateSlot(uint slotId) => machine.Call(0x006AA040).Arg(slotId).Add();

		public void CallVirtual(uint function, uint instance, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
		}

		public float GetArgumentFloat(uint first, uint second)
		{
			machine.Call(0x007732B8).Arg(first).Arg(second).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret007732B8"));
		}

		public uint GetPlayerRecord(uint player)
		{
			machine.Call(0x006AC778).Arg(player).Add();
			return _values.Next("ret006AC778");
		}

		public float GetFirstFloat(uint player)
		{
			machine.Call(0x006AC420).Arg(player).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret006AC420"));
		}

		public float GetSecondFloat(uint player)
		{
			machine.Call(0x006AC434).Arg(player).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret006AC434"));
		}

		public void ApplyFloatPair(uint player, uint first, uint second, uint third, float firstFloat, float secondFloat) =>
			machine.Call(0x00770DA4).Ecx(player).Arg(first).Arg(second).Arg(third).Arg(firstFloat).Arg(secondFloat).Add();

		public void RefreshPlayerPrimary(uint player) => machine.Call(0x00775270).Ecx(player).Add();

		public void RefreshPlayerSecondary(uint player) => machine.Call(0x007776F8).Ecx(player).Add();

		public uint IsPlayerCheckBlocked()
		{
			machine.Call(0x0067E408).Add();
			return _values.Next("ret0067E408");
		}

		public uint RunPlayerCheck(uint player)
		{
			machine.Call(0x0077A23C).Ecx(player).Add();
			return _values.Next("ret0077A23C");
		}

		public uint LookUpRecord(ReadOnlySpan<byte> record)
		{
			machine.Call(0x006A979C).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret006A979C");
		}

		public void StoreSlotByte(uint slotObject, uint value) => machine.Call(0x006ACFBC).Ecx(slotObject).Arg(value).Add();

		public uint GetStatLimits(uint player)
		{
			machine.Call(0x006AC458).Arg(player).Add();
			return _values.Next("ret006AC458");
		}

		public uint GetTableEntry(uint table, uint kind)
		{
			machine.Call(0x0069792C).Ecx(table).Arg(kind).Add();
			return _values.Next("ret0069792C");
		}

		public uint MatchBankEntry(uint entry, uint category, uint subAction)
		{
			machine.Call(0x007A31BC).Ecx(entry).Arg(category).Arg(subAction).Add();
			return _values.Next("ret007A31BC");
		}

		public void FillRecord(uint function, uint instance, uint id, Span<uint> record)
		{
			machine.Call(function).Ecx(instance).Arg(id).Arg(LowRangeCall.Stack).Add();
			byte[] fill = Convert.FromHexString(machine.Vector.GetProperty("record").GetString()!);
			for (int index = 0; index < record.Length; index++)
				record[index] = BitConverter.ToUInt32(fill, 4 * index);
		}

		public void ConsumeRecord(ReadOnlySpan<uint> record) => machine.Call(0x005030BC).Arg(LowRangeCall.Stack).Data(record).Add();

		public uint GetPaletteBankByKind(uint player, uint kind)
		{
			machine.Call(0x006893F0).Ecx(player).Arg(kind).Add();
			return _values.Next("ret006893F0");
		}

		public uint IsPaletteOverrideOn(uint player)
		{
			machine.Call(0x00689428).Ecx(player).Add();
			return _values.Next("ret00689428");
		}
	}

	private static void AssertPlayerSlotEax(LowRangeVector m, uint actual) => Assert.Equal(m.Eax, actual);

	[Fact]
	public void PlayerSlotDispatch_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068AA8C_player_slot_dispatch.json", 216, m =>
		{
			var host = new PlayerSlotCommandTestHost(m);
			switch (m.Entry)
			{
				case 0x0068AA8C: AssertPlayerSlotEax(m, PlayerSlotCommandNative.CanUseLockedAction(m.Ecx, host) ? 1u : 0u); break;
				case 0x0068C098: AssertPlayerSlotEax(m, PlayerSlotCommandNative.IsActionModeFlagged(m.Ecx, m, host)); break;
				case 0x0068C038: AssertPlayerSlotEax(m, unchecked((uint)PlayerSlotCommandNative.ScaleChargeAngle(m.Ecx, m.IntArg(0), m, host))); break;
				case 0x0068C0B4: AssertPlayerSlotEax(m, PlayerSlotCommandNative.CanUsePaletteBank(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x0068C10D: AssertPlayerSlotEax(m, PlayerSlotCommandNative.CanActivateSlot(m.Vector.GetProperty("argEax").GetUInt32(), host) ? 1u : 0u); break;
				case 0x0068C160: AssertPlayerSlotEax(m, PlayerSlotCommandNative.HasActivePaletteEntryEnabledByte(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x0068C190: AssertPlayerSlotEax(m, PlayerSlotCommandNative.ExecutePaletteSlot(m.Ecx, m.Arg(0), m.Arg(1), m, host) ? 1u : 0u); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerSlotBanks_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068C330_player_slot_banks.json", 394, m =>
		{
			var host = new PlayerSlotCommandTestHost(m);
			switch (m.Entry)
			{
				case 0x0068C330:
					m.WriteUInt32(PlayerSlotResultCell, BitConverter.SingleToUInt32Bits(PlayerSlotCommandNative.GetModeFloat(m.Ecx, m.Arg(0), m.Arg(1), m, host)));
					break;
				case 0x0068C358: PlayerSlotCommandNative.CallPlayerSlot10C(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068C378: PlayerSlotCommandNative.StoreShortcutByte(m.Arg(0), m, host); break;
				case 0x0068C414: AssertPlayerSlotEax(m, PlayerSlotCommandNative.RunPlayerCheckUnlessBlocked(m.Ecx, m, host)); break;
				case 0x0068C478: PlayerSlotCommandNative.RefreshPlayerFloats(m.Ecx, host); break;
				case 0x0068C4C4: PlayerSlotCommandNative.ApplyStatDeltas(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068C8E8: PlayerSlotCommandNative.RunTableEntryOrFillRecord(m.Ecx, m, host); break;
				case 0x0068CBD8: PlayerSlotCommandNative.CallSlot3CWithMember(m.Ecx, m, host); break;
				case 0x0068CD34: AssertPlayerSlotEax(m, PlayerSlotCommandNative.FindMatchingBankEntry(m.Ecx, m, host)); break;
				case 0x0068CDA4: PlayerSlotCommandNative.SetPaletteBankFlag(m.Ecx, m); break;
				case 0x0068CDB8: AssertPlayerSlotEax(m, PlayerSlotCommandNative.GetPaletteEntryByte(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0068CDE0: PlayerSlotCommandNative.SetPaletteEntryBytes(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m.Arg(4), m, host); break;
				case 0x0068CE14: AssertPlayerSlotEax(m, PlayerSlotCommandNative.IsActiveBankFirstHalf(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x0068CE58: AssertPlayerSlotEax(m, PlayerSlotCommandNative.IsPaletteSlotUsable(m.Ecx, m.Arg(0), m, host) ? 1u : 0u); break;
				case 0x0068CEC0: AssertPlayerSlotEax(m, PlayerSlotCommandNative.ProbeActiveBankEntryByte(m.Ecx, m, host) ? 1u : 0u); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class PlayerAttachedEffectTestHost(LowRangeVector machine) : IPlayerAttachedEffectHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint HasForceLockoutEffect(uint player)
		{
			machine.Call(0x00689B44).Ecx(player).Add();
			return _values.Next("ret00689B44");
		}

		public uint IsEffectSuppressed(uint player)
		{
			machine.Call(0x00688E9C).Ecx(player).Add();
			return _values.Next("ret00688E9C");
		}

		public void ApplyEffect(uint manager, uint entityId, uint kind) => machine.Call(0x006A350C).Ecx(manager).Arg(entityId).Arg(kind).Add();
		public void RemoveEffect(uint manager, uint entityId, uint kind) => machine.Call(0x006A354C).Ecx(manager).Arg(entityId).Arg(kind).Add();
		public void ApplyEffectAtPosition(uint manager, uint position, uint kind) => machine.Call(0x006A34F8).Ecx(manager).Arg(position).Arg(kind).Add();
		public void ApplyEffectToPosition(uint manager, uint position) => machine.Call(0x006A35AC).Ecx(manager).Arg(position).Add();
		public void ApplySecondEffectToPosition(uint manager, uint position) => machine.Call(0x006A3658).Ecx(manager).Arg(position).Add();
		public void ApplyEffectStateOne(uint manager, uint player) => machine.Call(0x006A39E8).Ecx(manager).Arg(player).Add();
		public void ApplyEffectStateTwo(uint manager, uint player) => machine.Call(0x006A39FC).Ecx(manager).Arg(player).Add();

		public uint GetEffectMode(uint modeBlock)
		{
			machine.Call(0x00697428).Ecx(modeBlock).Add();
			return _values.Next("ret00697428");
		}

		public uint GetModeTableEntry()
		{
			machine.Call(0x00807ED0).Add();
			return _values.Next("ret00807ED0");
		}

		public uint IsValueInRange(uint player, uint value)
		{
			machine.Call(0x007AAA30).Ecx(player).Arg(value).Add();
			return _values.Next("ret007AAA30");
		}

		public uint FindHitRecord(ReadOnlySpan<uint> position, uint area, uint kind)
		{
			machine.Call(0x007806DC).Arg(LowRangeCall.Stack).Arg(area).Arg(kind).Data(position).Add();
			return _values.Next("ret007806DC");
		}
	}

	[Fact]
	public void PlayerAttachedEffect_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068C92C_player_attached_effect.json", 305, m =>
		{
			var host = new PlayerAttachedEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x0068C92C: PlayerAttachedEffectNative.ApplyLinkedTargetEffects(m.Ecx, m, host); break;
				case 0x0068C984: PlayerAttachedEffectNative.RemoveLinkedTargetEffects(m.Ecx, m, host); break;
				case 0x0068C9DC: PlayerAttachedEffectNative.ApplyOwnEntityEffect(m.Ecx, m, host); break;
				case 0x0068CA14: PlayerAttachedEffectNative.RemoveOwnEntityEffect(m.Ecx, m, host); break;
				case 0x0068CA4C: PlayerAttachedEffectNative.ApplyHitEffect(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0068CB24: PlayerAttachedEffectNative.ApplyEffectState(m.Ecx, m.Arg(0), host); break;
				case 0x0068CB54: AssertPlayerSlotEax(m, PlayerAttachedEffectNative.ClassifyHitValues(m.Ecx, m.Arg(0), m.Arg(1), host)); break;
				case 0x0068CB90: PlayerAttachedEffectNative.ApplySecondTargetPairEffects(m.Ecx, m, host); break;
				case 0x0068CBE4: AssertPlayerSlotEax(m, PlayerAttachedEffectNative.LookUpHitRecord(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
