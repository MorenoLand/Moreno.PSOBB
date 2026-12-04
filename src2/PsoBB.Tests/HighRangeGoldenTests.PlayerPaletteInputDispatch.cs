using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerPaletteInputDispatchHost(LowRangeVector machine) : IPlayerPaletteInputDispatchHost
	{
		private readonly ReplayedValues _values = new(machine);

		public bool TestInputBank(uint bank, uint key)
		{
			machine.Call(0x006A7C24).Ecx(bank).Arg(key).Add();
			return _values.Next("ret_006A7C24") != 0;
		}

		public uint GetFirstInputKey(uint bank, uint playerId)
		{
			machine.Call(0x006A7CEC).Ecx(bank).Arg(playerId).Add();
			return _values.Next("ret_006A7CEC");
		}

		public uint GetSecondInputKey(uint bank, uint playerId)
		{
			machine.Call(0x006A7CC4).Ecx(bank).Arg(playerId).Add();
			return _values.Next("ret_006A7CC4");
		}

		public float GetInputStrength(uint bank)
		{
			machine.Call(0x006A7C8C).Ecx(bank).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret_006A7C8C"));
		}

		public uint GetInputAngle(uint bank)
		{
			machine.Call(0x006A7CAC).Ecx(bank).Add();
			return _values.Next("ret_006A7CAC");
		}

		public bool HasAttachedTargetRecord(uint instance)
		{
			machine.Call(0x0068C160).Ecx(instance).Add();
			return _values.Next("ret_0068C160") != 0;
		}

		public uint FindFieldEntity(uint id)
		{
			machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("ret_007B4D18");
		}

		public bool ValidateTouchDispatch(uint instance, uint mode, uint entity)
		{
			machine.Call(0x0068C190).Ecx(instance).Arg(mode).Arg(entity).Add();
			return _values.Next("ret_0068C190") != 0;
		}

		public void RecordInputPath(uint playerId, uint path)
		{
			machine.Call(0x0071825C).Arg(playerId).Arg(path).Add();
			_values.Next("ret_0071825C");
		}

		public bool IsPlayerQueueActive(uint playerId)
		{
			machine.Call(0x006A9F60).Arg(playerId).Add();
			return _values.Next("ret_006A9F60") != 0;
		}

		public bool CanRunQueuedAction(uint playerId)
		{
			machine.Call(0x0068C10D).Arg($"eax={playerId:x8}").Add();
			return _values.Next("ret_0068C10D") != 0;
		}

		public void RunQueuedAction(uint playerId) => machine.Call(0x006AA040).Arg(playerId).Add();

		public uint GetPaletteSlotCategory(uint instance, uint slot)
		{
			machine.Call(0x0068AA04).Ecx(instance).Arg(slot).Add();
			return _values.Next("ret_0068AA04");
		}

		public uint GetPaletteSlotSubAction(uint instance, uint slot)
		{
			machine.Call(0x0068AA6C).Ecx(instance).Arg(slot).Add();
			return _values.Next("ret_0068AA6C");
		}

		public bool HasUnlockedTargetLockBank(uint instance)
		{
			machine.Call(0x0068AA8C).Ecx(instance).Add();
			return _values.Next("ret_0068AA8C") != 0;
		}

		public bool UseHotbarItem(uint instance, int index)
		{
			machine.Call(0x0068AADC).Ecx(instance).Arg(index).Add();
			return _values.Next("ret_0068AADC") != 0;
		}

		public bool CanUsePaletteItem(uint instance, int value)
		{
			machine.Call(0x0069A8C0).Ecx(instance).Arg(value).Add();
			return _values.Next("ret_0069A8C0") != 0;
		}

		public bool CanUsePaletteTechnique(uint instance, int value)
		{
			machine.Call(0x0069A088).Ecx(instance).Arg(value).Add();
			return _values.Next("ret_0069A088") != 0;
		}

		public bool CanExecutePaletteAction(uint instance, int value)
		{
			machine.Call(0x006994D4).Ecx(instance).Arg(value).Add();
			return _values.Next("ret_006994D4") != 0;
		}

		public void StartPlayerAction(uint instance, uint action, uint parameter)
		{
			machine.Call(0x00698A08).Ecx(instance).Arg(action).Arg(parameter).Add();
			_values.Next("ret_00698A08");
		}

		public uint ConvertInputAngle(uint instance, uint angle)
		{
			machine.Call(0x0068C038).Ecx(instance).Arg(angle).Add();
			return _values.Next("ret_0068C038");
		}

		public bool IsFirstBlockingStateActive()
		{
			machine.Call(0x007C00C4).Add();
			return _values.Next("ret_007C00C4") != 0;
		}

		public bool IsSecondBlockingStateActive()
		{
			machine.Call(0x007C00D0).Add();
			return _values.Next("ret_007C00D0") != 0;
		}

		public bool IsThirdBlockingStateActive()
		{
			machine.Call(0x007C00DC).Add();
			return _values.Next("ret_007C00DC") != 0;
		}

		public uint GetHotkeyState()
		{
			machine.Call(0x00791B48).Add();
			return _values.Next("ret_00791B48");
		}

		public bool TestHotkeyDown(uint hotkeyState, uint key)
		{
			machine.Call(0x0078FD68).Ecx(hotkeyState).Arg(key).Add();
			return _values.Next("ret_0078FD68") != 0;
		}
	}

	[Fact]
	public void PlayerPaletteInputDispatch_MatchUnicornGolden() =>
		LowRangeVector.Replay("0068A40C_player_palette_input_dispatch.json", 235, m =>
		{
			var host = new PlayerPaletteInputDispatchHost(m);
			if (m.Entry != 0x0068A40C)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			Assert.Equal(m.Eax, PlayerPaletteInputDispatch.Dispatch(m.Ecx, m, host));
		});
}
