using System;
using System.Linq;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldActorRuntimeTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldActorRuntimeHost
	{
		private const uint EntitySlot38 = 0x00770D1C;
		private const uint ItemSlot7C = 0x00406700;
		private const uint ItemSlot48 = 0x00406720;

		private readonly ReplayedValues _values = new(machine);

		private uint Logged(LowRangeCall call, string name)
		{
			call.Add();
			return _values.Next(name);
		}

		private double LoggedFloat(LowRangeCall call, string name) => BitConverter.UInt32BitsToSingle(Logged(call, name));

		uint INativeObjectHost.Allocate(int size) => Logged(Machine.Call(0x005CABA4).Arg(size), "allocation");

		public uint FindGroundHit(ReadOnlySpan<byte> point, uint collision, uint mask) =>
			Logged(Machine.Call(0x007806DC).Arg(LowRangeCall.Stack).Arg(collision).Arg(mask).Data(point), "ground");

		public double AngleSine(uint angle) => LoggedFloat(Machine.Call(0x0082DCBC).Ecx(angle), "sine");
		public double AngleCosine(uint angle) => LoggedFloat(Machine.Call(0x0082DDD8).Ecx(angle), "cosine");
		public void RefreshMotionState(uint instance) => Machine.Call(0x00694F0C).Ecx(instance).Add();
		public void ResetExtension(uint extension) => Machine.Call(0x007A406C).Ecx(extension).Add();
		public uint ReadModeTableEntry() => Logged(Machine.Call(0x00807ED0), "table");
		public uint GetClassStatRow(uint instance) => Logged(Machine.Call(0x006ACC5C).Arg(instance), "row_a");
		public uint GetClassGrowthRow(uint instance) => Logged(Machine.Call(0x006ACC80).Arg(instance), "row_b");

		public void CombineCombatStats(uint output, uint instance, uint stats, uint statRow, uint growthRow) =>
			Machine.Call(0x0069807C).Arg(output).Arg(instance).Arg(stats).Arg(statRow).Arg(growthRow).Add();

		public uint IsCountSlotEmpty(uint table, uint slot) => Logged(Machine.Call(0x0069872C).Ecx(table).Arg(slot), "slot_check");
		public uint IsStatusFlagged() => Logged(Machine.Call(0x00687C48), "status");

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			Assert.Equal(0, arguments.Length);
			return function switch
			{
				EntitySlot38 => Logged(Machine.Call(function).Ecx(instance), "slot38"),
				ItemSlot7C => Logged(Machine.Call(function).Ecx(instance), "slot7c"),
				ItemSlot48 => Logged(Machine.Call(function).Ecx(instance), "unused_slot48"),
				_ => throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}."),
			};
		}

		public uint ProbeCountTable(uint table, uint key, int classId) => Logged(Machine.Call(0x00698748).Ecx(table).Arg(key).Arg(classId), "probe");
		public uint QueryCountTable(uint table, uint key, int classId) => Logged(Machine.Call(0x0069891C).Ecx(table).Arg(key).Arg(classId), "probe_b");
		public double PlanarDistanceSquared(uint from, uint to) => LoggedFloat(Machine.Call(0x007A9180).Arg(from).Arg(to), "distance");
		public uint Random() => Logged(Machine.Call(0x008587A5), "random");

		public uint DispatchSubcommand(ReadOnlySpan<byte> record) =>
			Logged(Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record), "unused_dispatch");

		public uint ValidateSubcommandRecord(ReadOnlySpan<byte> record) => Logged(Machine.Call(0x006A9EA4).Ecx(LowRangeCall.Stack).Data(record), "valid");
		public uint GetActorById(uint id) => Logged(Machine.Call(0x0068D5AC).Edx(id), "actor");
		public uint CreateAttendant(uint owner, int kind, int variant) => Logged(Machine.Call(0x0062F830).Arg(owner).Arg(kind).Arg(variant), "attendant");
		public uint SpendCount(uint table, uint amount, int slot) => Logged(Machine.Call(0x00698954).Ecx(table).Arg(amount).Arg(slot), "spend");
		public uint NotifyPartyMember(uint id) => Logged(Machine.Call(0x007191D0).Arg(id), "notify");
		public void AllocateSlotBuffers() => Machine.Call(0x006950B8).Add();
		public void AllocateNameBuffer() => Machine.Call(0x006A7AF4).Add();
		public void CreateNameArchive() => Machine.Call(0x006A796C).Add();
		public void ReadNameArchive() => Machine.Call(0x006A7ABC).Add();
		public void RegisterNameData() => Machine.Call(0x006A7A84).Add();
		public void ReleaseNameArchive() => Machine.Call(0x006A7A18).Add();
		public void CreateSharedObject() => Machine.Call(0x007A41D0).Add();
		public void LoadTextureHolder() => Machine.Call(0x006970E8).Add();
		public uint ClearPartyRecords() => Logged(Machine.Call(0x006AA0CC), "cleared");
		public uint IsShortcutLocked() => Logged(Machine.Call(0x0068BE84), "shortcut");
		public void RaiseSendFlag(uint instance) => Machine.Call(0x00692804).Ecx(instance).Add();
		public uint GetConnectionMode() => Logged(Machine.Call(0x00793228), "mode");
		public void MarkConfigured(uint instance) => Machine.Call(0x00691A98).Ecx(instance).Add();
		public void CreateSubsystem(uint instance) => Machine.Call(0x0068600C).Ecx(instance).Add();
		public void ApplyActorState(uint instance, uint state) => Machine.Call(0x00687D30).Ecx(instance).Arg(state).Add();
		public uint NextItemCounter(uint id) => Logged(Machine.Call(0x005E3AAC).Arg(id), "counter");
		public uint CreateItem(uint record) => Logged(Machine.Call(0x005C3A80).Arg(record), "item");
		public uint CanHoldItem(uint instance, uint item) => Logged(Machine.Call(0x00687904).Ecx(instance).Arg(item), "accepted");
		public uint GetEquippedItem(uint table, int slot) => Logged(Machine.Call(0x0069792C).Ecx(table).Arg(slot), "equipped");
		public uint IsOutsideLobby() => Logged(Machine.Call(0x00807D60), "lobby");
		public void StampTime(uint instance) => Machine.Call(0x00688C58).Ecx(instance).Add();
		public uint StampFrame(uint instance) => Logged(Machine.Call(0x00688C68).Ecx(instance), "stamp");
		public uint GetAppearanceBlock(uint instance, uint which) => Logged(Machine.Call(0x006893F0).Ecx(instance).Arg(which), "block");
		public uint GetSystemMode() => Logged(Machine.Call(0x006DC358), "system");
		public void ConstructExtension(uint extension, uint instance, uint id) => Machine.Call(0x007A37DC).Ecx(extension).Arg(instance).Arg(id).Add();
		public uint BindHitRecord(uint instance, uint record) => Logged(Machine.Call(0x007B9CCC).Ecx(instance).Arg(record), "bound");
		public void SetClassMotion(uint instance) => Machine.Call(0x006875A0).Ecx(instance).Add();
		public void SetMotionOwner(uint instance, uint id) => Machine.Call(0x00695188).Ecx(instance).Arg(id).Add();
		public void ApplyMotionPose(uint instance) => Machine.Call(0x00687610).Ecx(instance).Add();
		public uint PlaceModel(uint instance) => Logged(Machine.Call(0x006876B0).Ecx(instance), "placed");
		public void CopyOwnerId(uint member, uint instance) => Machine.Call(0x006A3A30).Ecx(member).Arg(instance).Add();
		public void LoadClassTechniques(uint block, int classId) => Machine.Call(0x006AD264).Ecx(block).Arg(classId).Add();
		public void FillTechniqueCaps(uint block, uint count) => Machine.Call(0x006ACE3C).Ecx(block).Arg(count).Add();
		public void ComputeClassTechnique(int classId, uint technique, uint level) => Machine.Call(0x006AD0E4).Arg(classId).Arg(technique).Arg(level).Add();

		public uint SetTechniqueLevel(uint instance, uint level, uint technique)
		{
			Machine.Call(0x00699FD8).Ecx(instance).Arg(level).Arg(technique).Add();
			return Machine.Vector.GetProperty("technique_table").EnumerateArray().Select(e => e.GetUInt32()).ElementAt((int)(level & 0xFF));
		}
	}

	private static void ReplayFieldActorRuntime(LowRangeVector m)
	{
		var host = new FieldActorRuntimeTestHost(m);
		switch (m.Entry)
		{
			case 0x00695254: Assert.Equal(m.Eax, FieldActorEntity.RestoreHistoryPosition(m.Ecx, m, host)); break;
			case 0x006952D4: Assert.Equal(m.Eax, FieldActorEntity.RefreshDirection(m.Ecx, m, host)); break;
			case 0x00695340: Assert.Equal(m.Eax, FieldActorEntity.BuildCombatStats(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00695374: Assert.Equal(m.Eax, FieldActorEntity.IsCountSlotEmpty(m.Ecx, m.Arg(0), host)); break;
			case 0x00695388: Assert.Equal(m.Eax, FieldActorEntity.IsFlag10SetWithoutStatus(m.Ecx, m, host)); break;
			case 0x006953F0: Assert.Equal(m.Eax, FieldActorEntity.ProbeCountTable(m.Ecx, m, host)); break;
			case 0x00695420: Assert.Equal(m.Eax, FieldActorEntity.QueryCountTable(m.Ecx, m, host)); break;
			case 0x00695444: Assert.Equal(m.Eax, FieldActorEntity.SendRandomNearbyPosition(m.Ecx, m, host)); break;
			case 0x00695650: FieldActorEntity.SendRankedNodePosition(m.Ecx, m.Arg(0), m, host); break;
			case 0x00695930: Assert.Equal(m.Eax, FieldActorEntity.HandleAttendantSubcommand(m.Arg(0), m, host)); break;
			case 0x00695A80: Assert.Equal(m.Eax, FieldActorEntity.SetUpRuntimeGlobals(m, host)); break;
			case 0x00695AD4: Assert.Equal(m.Eax, FieldActorEntity.PackBaseDataBytes(m.Ecx, m.Arg(0), m)); break;
			case 0x00695B48: Assert.Equal(m.Eax, FieldActorEntity.ApplyBaseDataFlags(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00695C10: Assert.Equal(m.Eax, FieldActorEntity.ApplyBaseDataEquipment(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00695D8C: Assert.Equal(m.Eax, FieldActorEntity.RefreshKind6Stamps(m.Ecx, m, host)); break;
			case 0x00695DAC: Assert.Equal(m.Eax, FieldActorEntity.CopyBaseDataAppearance(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00695DD8: Assert.Equal(m.Eax, FieldActorEntity.MarkAppearanceBlocks(m.Ecx, m, host)); break;
			case 0x00695E00: Assert.Equal(m.Eax, FieldActorEntity.CreateExtension(m.Ecx, m, host)); break;
			case 0x00695F28: Assert.Equal(m.Eax, FieldActorEntity.FillHitRecord(m.Ecx, m, host)); break;
			case 0x00695FFC: Assert.Equal(m.Eax, FieldActorEntity.BindSlotBuffer(m.Ecx, m, host)); break;
			case 0x00696038: Assert.Equal(m.Eax, FieldActorEntity.CopyIdToMembers(m.Ecx, m, host)); break;
			case 0x00696060: Assert.Equal(m.Eax, FieldActorEntity.ApplyBaseDataTechniques(m.Ecx, m.Arg(0), m, host)); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}

	[Fact]
	public void FieldActorRuntimeMotion_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00695254_field_actor_runtime_motion.json", 37, ReplayFieldActorRuntime);

	[Fact]
	public void FieldActorRuntimeNeighbours_MatchUnicornGolden() =>
		LowRangeVector.Replay("00695444_field_actor_runtime_neighbours.json", 33, ReplayFieldActorRuntime);

	[Fact]
	public void FieldActorRuntimeSetup_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00695A80_field_actor_runtime_setup.json", 21, ReplayFieldActorRuntime);

	[Fact]
	public void FieldActorRuntimeSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("00695D8C_field_actor_runtime_steps.json", 43, ReplayFieldActorRuntime);
}
