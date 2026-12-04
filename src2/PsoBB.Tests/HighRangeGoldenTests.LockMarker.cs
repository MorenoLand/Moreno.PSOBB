using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LockMarkerHost : RecordingObjectHost, ILockMarkerHost
	{
		private readonly ReplayedValues _values;

		public LockMarkerHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret_005CABA4");
		}

		public void RunLockTeardown() => Machine.Call(0x00814EF8).Add();

		public void ClearLockedTargetFlags(uint slots) => Machine.Call(0x0069B640).Arg(slots).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("ret_0068D5A8");
		}

		public void ReleaseSlotEffect(uint slot) => Machine.Call(0x00718108).Arg(slot).Add();

		public void ReleaseTemporaryCameraMode() => Machine.Call(0x004D31DC).Add();

		public void RestoreCameraTarget() => Machine.Call(0x004D3250).Add();

		public void BindCameraTarget(uint player, int mode) => Machine.Call(0x004D2FB4).Arg(player).Arg(mode).Add();

		public void ReleaseSlotWindow(uint slot, int mode) => Machine.Call(0x005BCECC).Arg(slot).Arg(mode).Add();

		public void ConstructArray(uint array, int elementSize, int count, uint constructor, uint destructor) =>
			Machine.Call(0x00858736).Arg(array).Arg(elementSize).Arg(count).Arg(constructor).Arg(destructor).Add();

		public void DestroyArray(uint array, int elementSize, int count, uint destructor) =>
			Machine.Call(0x008586D6).Arg(array).Arg(elementSize).Arg(count).Arg(destructor).Add();

		public void ConstructPairListBase(uint instance) => Machine.Call(0x006A85F0).Ecx(instance).Add();

		public void RunCleanupTable(uint table, int size) => Machine.Call(0x0078B0A0).Arg(table).Arg(size).Add();

		public void DeleteResource(uint instance, int flags) => Machine.Call(0x004066A8).Ecx(instance).Arg(flags).Add();

		public void ApplyPlayerMarker(uint player, int value) => Machine.Call(0x006854A8).Ecx(player).Arg(value).Add();

		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();

		public void ResetCameraState(int mode) => Machine.Call(0x004D4288).Arg(mode).Add();

		public void ConstructCue(uint cue, uint cueGlobal, int kind, uint slot) => Machine.Call(0x006830E0).Ecx(cue).Arg(cueGlobal).Arg(kind).Arg(slot).Add();

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
	}

	[Fact]
	public void LockMarkerOwner_MatchUnicornGolden() =>
		LowRangeVector.Replay("0067DD48_lock_marker_owner.json", 54, m =>
		{
			var host = new LockMarkerHost(m);
			switch (m.Entry)
			{
				case 0x0067DD48: LockMarkerRecordTable.ToggleRenderState(host); break;
				case 0x0067DD54: LockMarkerRecordTable.InitializeTuning(m); break;
				case 0x0067DD74: LockMarkerOwnerObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067DF28: Assert.Equal(m.Eax, LockMarkerPairList.ConstructEntry(m.Ecx, m)); break;
				case 0x0067DF3C: Assert.Equal(m.Eax, LockMarkerPairList.Construct(m.Ecx, m, host)); break;
				case 0x0067DFA8: LockMarkerPairList.Destroy(m.Ecx, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LockMarkerTable_MatchUnicornGolden() =>
		LowRangeVector.Replay("0067E01C_lock_marker_table.json", 71, m =>
		{
			var host = new LockMarkerHost(m);
			switch (m.Entry)
			{
				case 0x0067E01C: LockMarkerRecordTable.Initialize(m, host); break;
				case 0x0067E0B0: LockMarkerRecordTable.StartPlayerCue(m.IntArg(0), m.Arg(1), m, host); break;
				case 0x0067E334: Assert.Equal(m.Eax, LockMarkerRecordTable.GetRecord(m.Arg(0), m.Arg(1), m)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
