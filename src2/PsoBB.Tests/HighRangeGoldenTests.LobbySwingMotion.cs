using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LobbySwingMotionTestHost : RecordingObjectHost, ILobbySwingMotionHost
	{
		private readonly ReplayedValues _values;

		public LobbySwingMotionTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void SetColliderMask(uint instance, uint index, uint mask) => Machine.Call(0x007B52C4).Ecx(instance).Arg(index).Arg(mask).Add();
		public void ReleaseTimerHandle(uint instance) => Machine.Call(0x0067437C).Ecx(instance).Add();
		public void DestroySwingRoot(uint instance) => Machine.Call(0x0067439C).Ecx(instance).Add();
		public void DestroySwingPhaseBase(uint instance) => Machine.Call(0x00674410).Ecx(instance).Add();
		public void ConstructSwingMotionBase(uint instance, uint parent, uint spawn) => Machine.Call(0x00675008).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void ConstructSwingPhaseBase(uint instance, uint parent, uint spawn) => Machine.Call(0x006752C0).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void RegisterPhaseTimer(uint instance) => Machine.Call(0x00675278).Ecx(instance).Add();

		public void AddVector(uint destination, uint source)
		{
			Machine.Call(0x007A8C04).Arg(destination).Arg(source).Data(destination, 12).Data(source, 12).Add();
			for (uint k = 0; k < 12; k += 4)
			{
				float sum = (float)((double)BitConverter.UInt32BitsToSingle(Machine.ReadUInt32(source + k)) + BitConverter.UInt32BitsToSingle(Machine.ReadUInt32(destination + k)));
				Machine.WriteUInt32(destination + k, BitConverter.SingleToUInt32Bits(sum));
			}
		}

		public void NoOperation(uint instance) => Machine.Call(0x0061CDB0).Ecx(instance).Add();
		public void UpdatePlayerContacts(uint instance) => Machine.Call(0x00674B1C).Ecx(instance).Add();
		public void UpdatePlayerContactMask(uint instance) => Machine.Call(0x006744D4).Ecx(instance).Add();
		public void AdvanceExpiryTimer(uint instance) => Machine.Call(0x00674474).Ecx(instance).Add();

		public uint HasExpired(uint instance)
		{
			Machine.Call(0x00674460).Ecx(instance).Add();
			return _values.Next("ret00674460");
		}

		public void PlayExpirySound(uint instance) => Machine.Call(0x006744A4).Ecx(instance).Add();
		public void SendIdleNotification(uint instance) => Machine.Call(0x006744BC).Ecx(instance).Add();
		public void RunContactResponseFirst(uint instance) => Machine.Call(0x00674E6C).Ecx(instance).Add();
		public void RunContactResponseSecond(uint instance) => Machine.Call(0x00674D24).Ecx(instance).Add();
		public void MoveAttachedPlayers(uint instance) => Machine.Call(0x00674F18).Ecx(instance).Add();
		public void ReleaseAttachedPlayers(uint instance) => Machine.Call(0x00674FD0).Ecx(instance).Add();
		public void BroadcastSwingState(uint instance, uint state) => Machine.Call(0x00674AA0).Ecx(instance).Arg(state).Add();
		public void BroadcastPhaseState(uint instance, uint state) => Machine.Call(0x00675248).Ecx(instance).Arg(state).Add();

		public uint BroadcastState(uint instance, uint state)
		{
			Machine.Call(0x00674AB4).Ecx(instance).Arg(state).Arg(0xFFFFFFFFu).Add();
			return _values.Next("ret00674AB4");
		}

		public uint RunSwingSlot12(uint instance)
		{
			Machine.Call(0x006755AC).Ecx(instance).Add();
			return _values.Next("ret006755AC");
		}

		public uint RunSwingSlot14(uint instance)
		{
			Machine.Call(0x006755A4).Ecx(instance).Add();
			return _values.Next("ret006755A4");
		}

		public uint RunPhaseSlot12(uint instance)
		{
			Machine.Call(0x00675594).Ecx(instance).Add();
			return _values.Next("ret00675594");
		}

		public void RunPhaseSlot14(uint instance) => Machine.Call(0x00675544).Ecx(instance).Add();
	}

	[Fact]
	public void LobbySwingMotion_MatchUnicornGolden() =>
		LowRangeVector.Replay("00673DD0_lobby_swing_motion.json", 86, m =>
		{
			var host = new LobbySwingMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x00673DD0: LobbySwingMotionObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00673DF4: LobbySwingMotionObject.Destroy(m.Ecx, m, host); break;
				case 0x00673EE8: Assert.Equal(m.Eax, LobbySwingMotionObject.BroadcastNoTarget(m.Ecx, m.Arg(0), host)); break;
				case 0x00673EF8: LobbySwingMotionObject.Tick(m.Ecx, host); break;
				case 0x00673F44: LobbySwingMotionObject.Step(m.Ecx, m, host); break;
				case 0x00673FB8: Assert.Equal(m.Eax, LobbySwingMotionObject.Create(m.Arg(0), m, host)); break;
				case 0x00674268: LobbySwingMotionObject.Restart(m.Ecx, m, host); break;
				case 0x006742C8: Assert.Equal(m.Eax, LobbySwingMotionObject.RunSlot14(m.Ecx, host)); break;
				case 0x006742D0: Assert.Equal(m.Eax, LobbySwingMotionObject.RunSlot12(m.Ecx, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbySwingPhase_MatchUnicornGolden() =>
		LowRangeVector.Replay("00673E5C_lobby_swing_phase.json", 36, m =>
		{
			var host = new LobbySwingMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x00673E5C: LobbySwingPhaseObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00673E80: LobbySwingPhaseObject.Destroy(m.Ecx, m, host); break;
				case 0x006740A8: LobbySwingPhaseObject.Tick(m.Ecx, host); break;
				case 0x006740E0: LobbySwingPhaseObject.ExpireToFinalPhase(m.Ecx, m, host); break;
				case 0x006740FC: LobbySwingPhaseObject.ExpireToSecondPhase(m.Ecx, m, host); break;
				case 0x00674118: Assert.Equal(m.Eax, LobbySwingPhaseObject.Create(m.Arg(0), m, host)); break;
				case 0x00674194: Assert.Equal(m.Eax, LobbySwingPhaseObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00674230: LobbySwingPhaseObject.ResetCounter(m.Ecx, m, host); break;
				case 0x00674248: LobbySwingPhaseObject.RestartCounter(m.Ecx, m, host); break;
				case 0x00674260: Assert.Equal(m.Eax, LobbySwingPhaseObject.RunSlot12(m.Ecx, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbySwingTuning_MatchUnicornGolden() =>
		LowRangeVector.Replay("00674210_lobby_swing_tuning.json", 2, m =>
		{
			switch (m.Entry)
			{
				case 0x00674210: LobbySwingTuning.Initialize(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbySwingBase_MatchUnicornGolden() =>
		LowRangeVector.Replay("006742D8_lobby_swing_base.json", 13, m =>
		{
			var host = new LobbySwingMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x006742D8: LobbySwingRootObject.Delete(m.Ecx, m.Arg(0), host); break;
				case 0x006742FC: LobbySwingBaseObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00674320: LobbySwingBaseObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
