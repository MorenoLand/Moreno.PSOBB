using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SlotGateModelTestHost : RecordingObjectHost, ISlotGateModelHost
	{
		private readonly ReplayedValues _values;

		public SlotGateModelTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void ConstructGateBase(uint instance, uint parent, uint spawn) => Machine.Call(0x006750E8).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void SendGateMessage(uint instance, int code, uint slot) => Machine.Call(0x00674AB4).Ecx(instance).Arg(code).Arg(slot).Add();

		public uint HasPlayerBit(uint instance, uint player)
		{
			Machine.Call(0x00674D00).Ecx(instance).Arg(player).Add();
			return _values.Next("ret00674D00");
		}

		public void SetColliderFlags(uint instance, uint index, uint flags) => Machine.Call(0x007B52C4).Ecx(instance).Arg(index).Arg(flags).Add();
		public void ClearColliderFlags(uint instance, uint index, uint flags) => Machine.Call(0x007B52EC).Ecx(instance).Arg(index).Arg(flags).Add();

		public uint FindPlayer(uint index)
		{
			Machine.Call(0x0068D5A8).Arg(index).Add();
			return _values.Next("ret0068D5A8");
		}

		public void SendPlayerBeginCommand(uint player, int value) => Machine.Call(0x006854A8).Ecx(player).Arg(value).Add();
		public void SendPlayerEndCommand(uint player) => Machine.Call(0x00685514).Ecx(player).Add();
		public void ClearPlayerBitMask(uint player) => Machine.Call(0x00688D54).Ecx(player).Add();
		public void SetPlayerBit(uint player, uint bit) => Machine.Call(0x00694C24).Ecx(player).Arg(bit).Add();
		public void SetHudMarkerBit() => Machine.Call(0x00717D68).Add();
		public void ClearHudMarkerBit() => Machine.Call(0x00717D48).Add();
		public void RunHudSlotActionFirst(uint slot) => Machine.Call(0x00718078).Arg(slot).Add();
		public void RunHudSlotActionSecond(uint slot) => Machine.Call(0x00717F08).Arg(slot).Add();
		public void RunHudSlotActionThird(uint slot) => Machine.Call(0x00718048).Arg(slot).Add();
		public void RunHudSlotActionFourth(uint slot) => Machine.Call(0x00717ED8).Arg(slot).Add();

		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructLinkBase(uint instance) => Machine.Call(0x006347A4).Ecx(instance).Add();
		public void DestroyLinkBase(uint instance) => Machine.Call(0x0063323C).Ecx(instance).Add();
		public void DestroyProximityBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();
		public void ApplyColliderTemplate(uint instance, uint template, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8610");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8624");
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint IsInView(uint function, uint instance, uint first, uint second)
		{
			Machine.Call(function).Ecx(instance).Arg(first).Arg(second).Add();
			return _values.Next($"ret{function:X8}");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PushMatrixFrom(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void PopMatrices(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void TransformDirection(Span<uint> vector) => Machine.Call(0x0082EAB8).Ecx(0u).Arg(LowRangeCall.Stack).Data<uint>(vector).Add();
		public void AddVector(Span<uint> destination, ReadOnlySpan<uint> addend) => Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Data<uint>(destination).Data(addend).Add();
		public void ReportDrawScale(uint scale) => Machine.Call(0x0061CDB0).Arg(scale).Add();
		public void DrawModelTree(uint model) => Machine.Call(0x0082E760).Arg(model).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();
		public void ResetDrawState() => Machine.Call(0x00520E88).Add();
		public void ConstructBurstEffect(uint effect, uint parent, ReadOnlySpan<uint> record) => Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();
		public void CollidePlayerWithin(uint instance, uint player, uint distance) => Machine.Call(0x007B65B4).Ecx(instance).Arg(player).Arg(distance).Add();

		public uint CollidePlayerRadius(uint instance, uint player, uint radius)
		{
			Machine.Call(0x007B8338).Ecx(instance).Arg(player).Arg(radius).Add();
			return _values.Next("ret007B8338");
		}

		public void ApplyPlayerImpulse(uint function, uint player, uint source, uint amount) =>
			Machine.Call(function).Ecx(player).Arg(source).Arg(0u).Arg(amount).Arg(0u).Arg(0xFFFFFFFFu).Arg(0xFFFFFFFFu).Add();
	}

	[Fact]
	public void SlotTableGate_MatchUnicornGolden() =>
		LowRangeVector.Replay("006751A8_slot_table_gate.json", 189, m =>
		{
			var host = new SlotGateModelTestHost(m);
			switch (m.Entry)
			{
				case 0x006751A8: Assert.Equal(m.Eax, SlotTableGateObject.RegisterByGroup(m.Arg(0), m, host)); break;
				case 0x00675248: SlotTableGateObject.SendGateCode(m.Ecx, unchecked((short)m.Arg(0)), m, host); break;
				case 0x0067525C: SlotTableGateObject.SendGateCodeFour(m.Ecx, m, host); break;
				case 0x00675278: Assert.Equal(m.Eax, SlotTableGateObject.EnableColliders(m.Ecx, m, host)); break;
				case 0x006752C0: Assert.Equal(m.Eax, SlotTableGateObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00675354: Assert.Equal(m.Eax, SlotTableGateObject.RegisterBySlot(m.Arg(0), m, host)); break;
				case 0x0067541C: SlotTableGateObject.InitializeTuning(m); break;
				case 0x0067543C: SlotTableGateObject.ApplyPlayerEntry(m.Ecx, m, host); break;
				case 0x006754D0: SlotTableGateObject.ApplyPlayerExit(m.Ecx, m, host); break;
				case 0x00675544: SlotTableGateObject.DisableColliders(m.Ecx, m, host); break;
				case 0x00675594: SlotTableGateObject.ClearFlagBitEight(m.Ecx, m); break;
				case 0x006755A4: SlotTableGateObject.ApplyPlayerEntryThunk(m.Ecx, m, host); break;
				case 0x006755AC: SlotTableGateObject.ApplyPlayerExitAndClearFlag(m.Ecx, m, host); break;
				case 0x006755C8: SlotTableGateObject.ClearSlotTable(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ScaledColliderModel_MatchUnicornGolden() =>
		LowRangeVector.Replay("00675600_scaled_collider_model.json", 130, m =>
		{
			var host = new SlotGateModelTestHost(m);
			switch (m.Entry)
			{
				case 0x00675600: ScaledColliderModelObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00675624: ScaledColliderModelObject.Destroy(m.Ecx, m, host); break;
				case 0x0067568C: ScaledColliderModelObject.Draw(m.Ecx, m, host); break;
				case 0x00675728: ScaledColliderModelObject.ReleaseResources(m, host); break;
				case 0x00675748: Assert.Equal(m.Eax, ScaledColliderModelObject.Create(m.Arg(0), m, host)); break;
				case 0x006757C4: Assert.Equal(m.Eax, ScaledColliderModelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00675874: ScaledColliderModelObject.ScaleColliderExtents(m.Ecx, m); break;
				case 0x00675894: ScaledColliderModelObject.ApplyArchiveModel(m.Ecx, m, host); break;
				case 0x006758C4: ScaledColliderModelObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BurstColliderModel_MatchUnicornGolden() =>
		LowRangeVector.Replay("00675948_burst_collider_model.json", 48, m =>
		{
			var host = new SlotGateModelTestHost(m);
			switch (m.Entry)
			{
				case 0x00675948: BurstColliderModelObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067596C: BurstColliderModelObject.Destroy(m.Ecx, m, host); break;
				case 0x006759D4: BurstColliderModelObject.SpawnBursts(m.Ecx, m, host); break;
				case 0x00675B8C: BurstColliderModelObject.Draw(m.Ecx, m, host); break;
				case 0x00675BD8: BurstColliderModelObject.ReleaseResources(m, host); break;
				case 0x00675BF8: Assert.Equal(m.Eax, BurstColliderModelObject.Create(m.Arg(0), m, host)); break;
				case 0x00675C74: Assert.Equal(m.Eax, BurstColliderModelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00675D50: BurstColliderModelObject.ApplyArchiveModel(m.Ecx, m, host); break;
				case 0x00675D78: BurstColliderModelObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityRepel_MatchUnicornGolden() =>
		LowRangeVector.Replay("00675DFC_proximity_repel.json", 451, m =>
		{
			var host = new SlotGateModelTestHost(m);
			switch (m.Entry)
			{
				case 0x00675DFC: ProximityRepelObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00675E20: ProximityRepelObject.Destroy(m.Ecx, m, host); break;
				case 0x00675E88: ProximityRepelObject.Step(m.Ecx, m, host); break;
				case 0x00675F1C: Assert.Equal(m.Eax, ProximityRepelObject.MatchCooldownEntry(m.Arg(0), m.Arg(1), m)); break;
				case 0x00675F25: Assert.Equal(m.Eax, ProximityRepelObject.MatchCooldown(m.Vector.GetProperty("eaxIn").GetUInt32(), m.Edx, m)); break;
				case 0x00675F78: ProximityRepelObject.ClearCooldownEntry(m.Arg(0), m); break;
				case 0x00675F7C: ProximityRepelObject.ClearCooldown(m.Vector.GetProperty("eaxIn").GetUInt32(), m); break;
				case 0x00675F9C: ProximityRepelObject.Repel(m.Ecx, m.Arg(0), m, host); break;
				case 0x00676008:
					long expected = BitConverter.ToInt64(Convert.FromHexString(m.Vector.GetProperty("st0").GetString()!));
					Assert.Equal(expected, BitConverter.DoubleToInt64Bits(ProximityRepelObject.ComputeImpulse(m.Ecx, m)));
					break;
				case 0x00676044: ProximityRepelObject.StartCooldownEntry(m.Arg(0), m.Arg(1), m); break;
				case 0x0067604D: ProximityRepelObject.StartCooldown(m.Vector.GetProperty("eaxIn").GetUInt32(), m.Edx, m); break;
				case 0x00676070: ProximityRepelObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
