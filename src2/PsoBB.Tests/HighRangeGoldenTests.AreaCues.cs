using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class AreaCueObjectsTestHost(LowRangeVector machine) : RecordingObjectHost(machine),
		IQuestFlagGateHost, IScrollArchiveHost, IAreaSoundEmitterHost, IProximityNoticeHost, ISlotLinkedHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		/// <summary>Takes the allocation result the vector recorded for 0x005CABA4.</summary>
		public void PrepareAllocation() => Allocated = Next(0x005CABA4);

		public uint ReadQuestFlag(uint player, uint flag)
		{
			Machine.Call(0x006BB450).Arg(player).Arg(flag).Add();
			return Next(0x006BB450);
		}

		public void SetQuestFlag(uint player, uint flag) => Machine.Call(0x006BB2DC).Arg(player).Arg(flag).Add();

		public uint CallVirtual(uint instance, uint function)
		{
			Machine.Call(function).Ecx(instance).Add();
			return Next(function);
		}

		public uint CallVirtual(uint instance, uint function, uint argument)
		{
			Machine.Call(function).Ecx(instance).Arg(argument).Add();
			return Next(function);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public void PlaySound(uint sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public uint OperatorNew(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructFieldEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySetData(uint instance, uint setData) => Machine.Call(0x007BA33C).Ecx(instance).Arg(setData).Add();

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Next(0x006DC358);
		}

		public void PlayObjectSound(uint sound, uint instance, uint position, uint value, uint mode) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(value).Arg(mode).Add();

		public double DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA2C));
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		double ISlotLinkedHost.PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x007A9180));
		}

		public float AbsoluteValue(uint valueBits)
		{
			Machine.Call(0x0082E900).Arg(valueBits).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082E900));
		}

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();

		public uint GetPlayerSlotObject(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next(0x0068D5A8);
		}

		public void SendMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void RequestObjectAction(uint instance, uint action) => Machine.Call(0x0081137C).Arg(instance).Arg(action).Add();

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public uint ResolveLinkedKey(uint key)
		{
			Machine.Call(0x007ADBE0).Arg(key).Add();
			return Next(0x007ADBE0);
		}

		public uint FindLinkedEntity(uint word, uint kind, uint key)
		{
			Machine.Call(0x00686258).Arg(word).Arg(kind).Arg(key).Add();
			return Next(0x00686258);
		}

		public void PrepareLinkedEntity(uint entity) => Machine.Call(0x0069ADC8).Ecx(entity).Add();
		public void ReleaseLinkedEntity(uint word, uint record, uint value) => Machine.Call(0x00688EE4).Arg(word).Arg(record).Arg(value).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public void ConstructLinkedEffect(uint effect, uint position, uint first, uint slot, uint second, uint third, uint effectGlobal) =>
			Machine.Call(0x0065A2E0).Ecx(effect).Arg(position).Arg(first).Arg(slot).Arg(second).Arg(third).Arg(effectGlobal).Add();

		public uint SendRemoteMessage(uint slot, uint value, uint mode)
		{
			Machine.Call(0x0080D274).Arg(slot).Arg(value).Arg(mode).Add();
			return Next(0x0080D274);
		}

		public uint SendLocalMessage(uint slot, uint value)
		{
			Machine.Call(0x0080D188).Arg(slot).Arg(value).Add();
			return Next(0x0080D188);
		}
	}

	[Fact]
	public void QuestFlagGate_MatchUnicornGolden() =>
		LowRangeVector.Replay("00659144_quest_flag_gate.json", 45, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00659144: QuestFlagGateObjects.RefreshState(m.Ecx, m, host); break;
				case 0x006591A4: QuestFlagGateObjects.SetGateFlag(m.Ecx, m, host); break;
				case 0x006591C0: Assert.Equal(m.Eax, QuestFlagGateObjects.CallForwardedSlot(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ScrollArchive_MatchUnicornGolden() =>
		LowRangeVector.Replay("006591C8_scroll_archive.json", 35, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x006591C8: ScrollArchiveObjects.AdvanceScrollOffsets(m.Ecx, m, host); break;
				case 0x00659264: ScrollArchiveObjects.PlayAreaSound(m.Ecx, host); break;
				case 0x0065929C: Assert.Equal(m.Eax, ScrollArchiveObjects.LoadArchive(m, host)); break;
				case 0x00659320: ScrollArchiveObjects.InitializeTuningGlobals(m); break;
				case 0x00659F88: SlotLinkedFieldObjects.InitializeTuningGlobals(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaEmitterDestroy_MatchUnicornGolden() =>
		LowRangeVector.Replay("00659340_area_emitter_destroy.json", 24, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00659340: AreaSoundEmitterObjects.DeletingDestroyProximity(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00659364: AreaSoundEmitterObjects.DestroyProximity(m.Ecx, m, host); break;
				case 0x006593B4: AreaSoundEmitterObjects.DeletingDestroyRamp(m.Ecx, m.IntArg(0), m, host); break;
				case 0x006593D8: AreaSoundEmitterObjects.DestroyRamp(m.Ecx, m, host); break;
				case 0x00659428: AreaSoundEmitterObjects.DeletingDestroySteady(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0065944C: AreaSoundEmitterObjects.DestroySteady(m.Ecx, m, host); break;
				case 0x00659D24: ProximityNoticeObjects.DeletingDestroy(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00659D48: ProximityNoticeObjects.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaEmitterFirst_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065949C_area_emitter_first.json", 162, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x0065949C: AreaSoundEmitterObjects.StepProximity(m.Ecx, m, host); break;
				case 0x00659514:
					Assert.Equal(m.Eax, AreaSoundEmitterObjects.IsListenerInside(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host) ? 1u : 0u);
					break;
				case 0x00659544: Assert.Equal(m.Eax, AreaSoundEmitterObjects.IsSoundAudible(m.Arg(0), host) ? 1u : 0u); break;
				case 0x0065957C: Assert.Equal(m.Eax, AreaSoundEmitterObjects.InitializeProximity(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x00659648:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, AreaSoundEmitterObjects.CreateProximity(m.Arg(0), m, host));
					break;
				case 0x006596E0: Assert.Equal(m.Eax, AreaSoundEmitterObjects.ConstructProximity(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaEmitterRamp_MatchUnicornGolden() =>
		LowRangeVector.Replay("00659764_area_emitter_ramp.json", 154, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00659764: AreaSoundEmitterObjects.StepRamp(m.Ecx, m, host); break;
				case 0x006598E0: Assert.Equal(m.Eax, AreaSoundEmitterObjects.InitializeRamp(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x006599C0:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, AreaSoundEmitterObjects.CreateRamp(m.Arg(0), m, host));
					break;
				case 0x00659A58: Assert.Equal(m.Eax, AreaSoundEmitterObjects.ConstructRamp(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaEmitterThird_MatchUnicornGolden() =>
		LowRangeVector.Replay("00659AE8_area_emitter_third.json", 95, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00659AE8: AreaSoundEmitterObjects.StepSteady(m.Ecx, m, host); break;
				case 0x00659B58: Assert.Equal(m.Eax, AreaSoundEmitterObjects.InitializeSteady(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x00659C14:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, AreaSoundEmitterObjects.CreateSteady(m.Arg(0), m, host));
					break;
				case 0x00659CAC: Assert.Equal(m.Eax, AreaSoundEmitterObjects.ConstructSteady(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityNotice_MatchUnicornGolden() =>
		LowRangeVector.Replay("00659D98_proximity_notice.json", 38, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00659D98: ProximityNoticeObjects.Step(m.Ecx, m, host); break;
				case 0x00659E40:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, ProximityNoticeObjects.Create(m.Arg(0), m, host));
					break;
				case 0x00659EBC: Assert.Equal(m.Eax, ProximityNoticeObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SlotLinked_MatchUnicornGolden() =>
		LowRangeVector.Replay("00659F5C_slot_linked.json", 92, m =>
		{
			var host = new AreaCueObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00659F5C: Assert.Equal(m.Eax, SlotLinkedFieldObjects.DispatchSlotMessage(m.Arg(0), m, host)); break;
				case 0x00659FA8: SlotLinkedFieldObjects.DeletingDestroyTrigger(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00659FCC: SlotLinkedFieldObjects.DestroyTrigger(m.Ecx, m, host); break;
				case 0x0065A064: SlotLinkedFieldObjects.DeletingDestroyCollider(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0065A088: SlotLinkedFieldObjects.DestroyCollider(m.Ecx, m, host); break;
				case 0x0065A154:
					host.PrepareAllocation();
					SlotLinkedFieldObjects.StepTrigger(m.Ecx, m, host);
					break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
