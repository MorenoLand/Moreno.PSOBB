using System;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ActorRosterOpsRecordingHost(LowRangeVector machine) : RecordingObjectHost(machine), IActorRosterOpsHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"r{ident:x8}");

		public uint DispatchRosterSubcommand(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
			return Next(0x008003E0);
		}

		public uint ProbeRosterGround(uint instance, ReadOnlySpan<byte> point, Span<byte> result)
		{
			Machine.Call(0x007B62A0).Ecx(instance).Arg(instance).Arg(LowRangeCall.Stack).Arg(LowRangeCall.StackAt(0xC)).Data(point).Add();
			if (Machine.Vector.TryGetProperty("probe_fill", out JsonElement fill))
				Convert.FromHexString(fill.GetString()!).CopyTo(result);
			return Next(0x007B62A0);
		}

		public float DotRosterVector(ReadOnlySpan<byte> vector, uint other)
		{
			Machine.Call(0x0082F9E0).Ecx(LowRangeCall.StackAt(0x38)).Edx(other).Data(vector).Data(other, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082F9E0));
		}

		public uint GetRosterMotionWord(uint instance)
		{
			Machine.Call(0x0069D1BC).Ecx(instance).Add();
			return Next(0x0069D1BC);
		}

		public void PushRosterMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void LoadRosterMatrix(uint destination, uint source) => Machine.Call(0x0083B410).Ecx(destination).Edx(source).Data(source, 0x40).Add();

		public uint GetRosterInverseViewMatrix()
		{
			Machine.Call(0x004D455C).Add();
			return Next(0x004D455C);
		}

		public void MultiplyRosterMatrix(uint first, uint matrix) => Machine.Call(0x0083A668).Arg(first).Arg(matrix).Add();
		public void TransformRosterPoint(uint matrix, ReadOnlySpan<byte> point, uint destination) => Machine.Call(0x00830AA0).Ecx(matrix).Arg(destination).Data(point).Add();

		public uint PopRosterMatrix()
		{
			Machine.Call(0x0082DA80).Add();
			return Next(0x0082DA80);
		}

		public uint StartRosterLockedMotion(uint actor)
		{
			Machine.Call(0x00685544).Arg(actor).Add();
			return Next(0x00685544);
		}

		public uint EndRosterLockedMotion(uint actor)
		{
			Machine.Call(0x006855A4).Arg(actor).Add();
			return Next(0x006855A4);
		}

		public uint FinishRosterLockedMotions()
		{
			Machine.Call(0x0069B69C).Add();
			return Next(0x0069B69C);
		}

		public uint GetRosterActorById(uint id)
		{
			Machine.Call(0x0068D5AC).Edx(id).Add();
			return Next(0x0068D5AC);
		}

		public uint TestRosterActorState(uint actor)
		{
			Machine.Call(0x006877B0).Ecx(actor).Add();
			return Next(0x006877B0);
		}

		public void HandleRosterInventoryRecord(uint record, uint target, uint actor, uint inventoryTail) =>
			Machine.Call(0x007A2B5C).Ecx(record).Arg(target).Arg(actor).Arg(inventoryTail).Add();

		public uint GetRosterAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public uint CallRosterVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public uint LookupRosterLevelValue(uint kind, uint level)
		{
			Machine.Call(0x006AC5CC).Arg(kind).Arg(level).Add();
			return Next(0x006AC5CC);
		}

		public uint GetRosterLevelCap(uint actor)
		{
			Machine.Call(0x006AC5E4).Arg(actor).Add();
			return Next(0x006AC5E4);
		}

		public void RefreshRosterSpawnRecord(uint record) => Machine.Call(0x006AA17C).Ecx(record).Add();
		public void SaveRosterSpawnRecord(uint record, uint actor) => Machine.Call(0x006AA0F8).Ecx(record).Arg(actor).Add();

		public uint AllocateRosterActor(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public uint ConstructRosterActor(uint instance, uint parent, uint index, uint setup, uint baseData)
		{
			Machine.Call(0x006862E8).Ecx(instance).Arg(parent).Arg(index).Arg(setup).Arg(baseData).Add();
			return Next(0x006862E8);
		}

		public void ResetRosterStatusBlock(uint block) => Machine.Call(0x006A92E8).Ecx(block).Add();

		public void ConstructRosterVector(uint array, uint size, uint count, uint constructor, uint destructor) =>
			Machine.Call(0x00858736).Arg(array).Arg(size).Arg(count).Arg(constructor).Arg(destructor).Add();

		public uint DestroyRosterVector(uint array, uint size, uint count, uint destructor)
		{
			Machine.Call(0x008586D6).Arg(array).Arg(size).Arg(count).Arg(destructor).Add();
			return Next(0x008586D6);
		}

		public uint RegisterRosterExit(uint function)
		{
			Machine.Call(0x0085909D).Arg(function).Add();
			return Next(0x0085909D);
		}

		public uint IsRosterActorFlagged(uint actor)
		{
			Machine.Call(0x00689410).Ecx(actor).Add();
			return Next(0x00689410);
		}

		public uint GetRosterKeyboardLocale()
		{
			Machine.Call(0x007917B8).Add();
			return Next(0x007917B8);
		}

		public uint TestRosterActorOption(uint id, uint option)
		{
			Machine.Call(0x007BE19C).Arg(id).Arg(option).Add();
			return Next(0x007BE19C);
		}

		public uint TestRosterInputKey(uint block, uint key)
		{
			Machine.Call(0x006A7C58).Ecx(block).Arg(key).Add();
			return Next(0x006A7C58);
		}

		public uint GetRosterTextWindow()
		{
			Machine.Call(0x00791B48).Add();
			return Next(0x00791B48);
		}

		public uint TestRosterTextWindow(uint window, uint state)
		{
			Machine.Call(0x0078FCD4).Ecx(window).Arg(state).Add();
			return Next(0x0078FCD4);
		}

		public uint GetRosterPaletteBank(uint actor)
		{
			Machine.Call(0x0068AA24).Ecx(actor).Add();
			return Next(0x0068AA24);
		}

		public uint ApplyRosterPaletteBank(uint bank, uint actor)
		{
			Machine.Call(0x006AB3F0).Ecx(bank).Arg(actor).Add();
			return Next(0x006AB3F0);
		}

		public uint AllocateRosterBuffer(uint size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public uint TestRosterControllerButton(uint controller, uint mask)
		{
			Machine.Call(0x007C1160).Ecx(controller).Arg(mask).Add();
			return Next(0x007C1160);
		}

		public uint GetRosterBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Next(0x006DC358);
		}

		public uint GetRosterSessionKind()
		{
			Machine.Call(0x0078B1C4).Add();
			return Next(0x0078B1C4);
		}

		public uint GetRosterSceneMode()
		{
			Machine.Call(0x007A61A4).Add();
			return Next(0x007A61A4);
		}
	}

	private static void ReplayActorRosterOps(LowRangeVector m)
	{
		var host = new ActorRosterOpsRecordingHost(m);
		switch (m.Entry)
		{
			case 0x0069375C: Assert.Equal(m.Eax, FieldActorEntity.SendRosterPositionSubcommand(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x006937C8: Assert.Equal(m.Eax, FieldActorEntity.SendRosterRadiusSubcommand(m.Ecx, m.Arg(0), BitConverter.UInt32BitsToSingle(m.Arg(1)), m.Arg(2), m.Arg(3), m, host)); break;
			case 0x00694198: Assert.Equal(m.Eax, FieldActorEntity.ProbeRosterSlideBlocked(m.Ecx, m, host)); break;
			case 0x00694230: FieldActorEntity.DampRosterVelocity(m.Ecx, m); break;
			case 0x006942A4: Assert.Equal(m.Eax, FieldActorEntity.MatchesRosterTargetWord(m.Ecx, m.Arg(0), m)); break;
			case 0x006942CC: Assert.Equal(m.Eax, FieldActorEntity.ForceRosterLockedMotion(m.Ecx, m, host)); break;
			case 0x00694308: Assert.Equal(m.Eax, FieldActorEntity.LeaveRosterLockedMotion(m.Ecx, m)); break;
			case 0x00694320: Assert.Equal(m.Eax, FieldActorEntity.TransformRosterBoneOrigin(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x00694390: Assert.Equal(m.Eax, FieldActorEntity.SetRosterActorState(m.Ecx, m.Arg(0), m.Arg(1), m)); break;
			case 0x006943E0: Assert.Equal(m.Eax, FieldActorEntity.StartRosterLockedMotionWith(m.Ecx, m.Arg(0), m)); break;
			case 0x00694430: Assert.Equal(m.Eax, FieldActorEntity.StartRosterLockedMotionFor(m.Ecx, m.Arg(0), m)); break;
			case 0x0069448C: Assert.Equal(m.Eax, FieldActorEntity.StartRosterLockedMotions(m, host)); break;
			case 0x006944B8: Assert.Equal(m.Eax, FieldActorEntity.EndRosterLockedMotions(m, host)); break;
			case 0x006944EC: Assert.Equal(m.Eax, FieldActorEntity.FindRosterReadyActor(m.Arg(0), host)); break;
			case 0x00694514: Assert.Equal(m.Eax, FieldActorEntity.ForceRosterLockedMotions(m, host)); break;
			case 0x00694580: FieldActorEntity.LeaveRosterLockedMotions(m); break;
			case 0x006945FC: FieldActorEntity.HandleRosterInventory(m.Arg(0), m.Arg(1), m, host); break;
			case 0x00694754: Assert.Equal(m.Eax, FieldActorEntity.GetRosterInventoryWord(m.Arg(0), m, host)); break;
			case 0x00694780: Assert.Equal(m.Eax, FieldActorEntity.GetRosterValue3DC(m.Ecx, m)); break;
			case 0x00694788: Assert.Equal(m.Eax, FieldActorEntity.GetRosterStance(m.Ecx, m)); break;
			case 0x0069479C: Assert.Equal(m.Eax, FieldActorEntity.GetRosterAreaIdThunk(host)); break;
			case 0x006947A4: Assert.Equal(m.Eax, FieldActorEntity.LookupRosterNextLevelValue(m.Ecx, m, host)); break;
			case 0x006947DC: Assert.Equal(m.Eax, FieldActorEntity.AddRosterRecordValue(m.Ecx, m.Arg(0), m, host)); break;
			case 0x00694818: Assert.Equal(m.Eax, FieldActorEntity.AdvanceRosterCooldown(m.Ecx, m, host)); break;
			case 0x00694848: Assert.Equal(m.Eax, FieldActorEntity.GetRosterCooldown(m.Ecx, m, host)); break;
			case 0x00694C24: Assert.Equal(m.Eax, FieldActorEntity.SetRosterMaskBit(m.Ecx, m.Arg(0), m)); break;
			case 0x00694C3C: Assert.Equal(m.Eax, FieldActorEntity.IsRosterMaskBitClear(m.Ecx, m.Arg(0), m)); break;
			case 0x00694C60: Assert.Equal(m.Eax, FieldActorEntity.GetRosterRecord41C(m.Ecx)); break;
			case 0x00694C6C: Assert.Equal(m.Eax, FieldActorEntity.GetRosterLocalValue3DC(m, host)); break;
			case 0x00694C8C: Assert.Equal(m.Eax, FieldActorEntity.IsRosterBuildModeOne(host)); break;
			case 0x00694CA0: Assert.Equal(m.Eax, FieldActorEntity.IsRosterSessionKindOne(host)); break;
			case 0x00694CB4: Assert.Equal(m.Eax, FieldActorEntity.IsRosterSessionKindTwo(host)); break;
			case 0x00694CC8: Assert.Equal(m.Eax, FieldActorEntity.IsRosterSceneModeEleven(host)); break;
			case 0x00694CDC: FieldActorEntity.SaveAndDeleteRosterActors(m, host); break;
			case 0x00694D44: FieldActorEntity.RebuildRosterActors(m, host); break;
			case 0x00694E6C: Assert.Equal(m.Eax, FieldActorEntity.InitializeRosterGlobals(m, host)); break;
			case 0x00694EF4: Assert.Equal(m.Eax, FieldActorEntity.DestroyRosterSpawnRecords(host)); break;
			case 0x00694F0C: Assert.Equal(m.Eax, FieldActorEntity.UpdateRosterInputHeld(m.Ecx, m, host)); break;
			case 0x00695044: Assert.Equal(m.Eax, FieldActorEntity.ApplyRosterPaletteBank(m.Ecx, host)); break;
			case 0x00695058: FieldActorEntity.SetRosterStanceFromFlags(m.Ecx, m); break;
			case 0x00695088: FieldActorEntity.SetRosterGradeFromFlags(m.Ecx, m); break;
			case 0x006950B8: FieldActorEntity.AllocateRosterBuffers(m, host); break;
			case 0x00695188: FieldActorEntity.SetRosterMotionWord(m.Ecx, m.Arg(0), m, host); break;
			case 0x006951A0: Assert.Equal(m.Eax, FieldActorEntity.SetRosterDrawMode(m.Ecx, m)); break;
			case 0x00695214: Assert.Equal(m.Eax, FieldActorEntity.FindRosterPressedController(m.Arg(0), m, host)); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}

	[Fact]
	public void ActorRosterOpsSubcommands_MatchUnicornGolden() => LowRangeVector.Replay("0069375C_roster_subcommands.json", 35, ReplayActorRosterOps);

	[Fact]
	public void ActorRosterOpsMotion_MatchesUnicornGolden() => LowRangeVector.Replay("00694198_roster_motion.json", 118, ReplayActorRosterOps);

	[Fact]
	public void ActorRosterOpsTable_MatchesUnicornGolden() => LowRangeVector.Replay("0069448C_roster_table.json", 71, ReplayActorRosterOps);

	[Fact]
	public void ActorRosterOpsFields_MatchUnicornGolden() => LowRangeVector.Replay("00694780_roster_fields.json", 169, ReplayActorRosterOps);

	[Fact]
	public void ActorRosterOpsSpawn_MatchesUnicornGolden() => LowRangeVector.Replay("00694CDC_roster_spawn.json", 17, ReplayActorRosterOps);
}
