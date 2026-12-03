using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldActorEntityTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldActorEntityHost, IActorItemStorageHost
	{
		private readonly ReplayedValues _values = new(machine);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void DispatchSubcommand(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void SendSubcommand(ReadOnlySpan<byte> record) => Machine.Call(0x00800518).Ecx(LowRangeCall.Stack).Data(record).Add();

		public uint GetMotionWord(uint instance)
		{
			Machine.Call(0x0069D1BC).Ecx(instance).Add();
			return _values.Next("motion");
		}

		public uint GetActorById(uint id)
		{
			Machine.Call(0x0068D5AC).Edx(id).Add();
			return _values.Next("actor");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x004066A8)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
			return 0;
		}

		public uint RegisterEntityId(uint instance)
		{
			Machine.Call(0x007B4D98).Arg(instance).Add();
			return _values.Next("registered");
		}

		public void ApplyActorState(uint instance, uint state) => Machine.Call(0x00687D30).Ecx(instance).Arg(state).Add();
		public void ConstructSubsystem(uint block, uint actor) => Machine.Call(0x006A4994).Ecx(block).Arg(actor).Add();
		public void ConstructSubsystemMember(uint member, uint subsystem) => Machine.Call(0x006A3D24).Ecx(member).Arg(subsystem).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();

		public void ConstructVector(uint array, uint size, uint count, uint constructor, uint destructor) =>
			Machine.Call(0x00858736).Arg(array).Arg(size).Arg(count).Arg(constructor).Arg(destructor).Add();

		public void DestructVector(uint array, uint size, uint count, uint destructor) =>
			Machine.Call(0x008586D6).Arg(array).Arg(size).Arg(count).Arg(destructor).Add();

		public void ClearItem(uint item) => Machine.Call(0x005D6A3C).Ecx(item).Add();
		public void ConstructMemberAt358(uint member) => Machine.Call(0x006A8CAC).Ecx(member).Add();
		public void ConstructMemberAt380(uint member) => Machine.Call(0x006A6E50).Ecx(member).Add();
		public void ConstructMemberAt390(uint member) => Machine.Call(0x006A3754).Ecx(member).Add();
		public void ConstructMemberAt460(uint member) => Machine.Call(0x006ACC9C).Ecx(member).Add();
		public void ConstructMemberAt4E4(uint member) => Machine.Call(0x006A7D34).Ecx(member).Add();
		public void ConstructMemberAt628(uint member) => Machine.Call(0x006A7BBC).Ecx(member).Add();
		public void ConstructMemberAt6B8(uint member) => Machine.Call(0x006989E0).Ecx(member).Add();
		public void ConstructMemberAt6E0(uint member) => Machine.Call(0x006982EC).Ecx(member).Add();
		public void ConstructMemberAt724(uint member) => Machine.Call(0x007C11C0).Ecx(member).Add();
		public void ConstructMemberAt784(uint member) => Machine.Call(0x00697F48).Ecx(member).Add();
		public void ConstructMemberAt82C(uint member) => Machine.Call(0x006A90E4).Ecx(member).Add();
		public void ConstructMemberAt89C(uint member) => Machine.Call(0x006989D0).Ecx(member).Add();
		public void ConstructMemberAt8D0(uint member) => Machine.Call(0x006A2E30).Ecx(member).Add();
		public void ConstructMemberAt8A4(uint member) => Machine.Call(0x006A2EBC).Ecx(member).Add();
		public void InitializeActorState(uint instance) => Machine.Call(0x00696454).Ecx(instance).Add();
		public void InitializeHitRecord(uint instance) => Machine.Call(0x00695F28).Ecx(instance).Add();
		public void ApplySpawnHeader(uint instance, uint spawn) => Machine.Call(0x00696370).Ecx(instance).Arg(spawn).Add();
		public void ApplySpawnAppearance(uint instance, uint appearance) => Machine.Call(0x006960E4).Ecx(instance).Arg(appearance).Add();
		public void ResetStatusBlock(uint block) => Machine.Call(0x006A92E8).Ecx(block).Add();
		public void ReleaseSharedArchive() => Machine.Call(0x007A3C6C).Add();
		public void ReleaseNameBuffer() => Machine.Call(0x006A7B20).Add();
		public void ReleaseTextureHolder() => Machine.Call(0x006970A0).Add();
		public void DeleteObject(uint instance, uint flags) => Machine.Call(0x006850E8).Ecx(instance).Arg(flags).Add();
		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
		public void Nullsub(uint argument) => Machine.Call(0x0061CDB0).Arg(argument).Add();

		public void ConstructDerivedActor(uint instance, uint parent, uint first, uint second, uint third) =>
			Machine.Call(0x006862E8).Ecx(instance).Arg(parent).Arg(first).Arg(second).Arg(third).Add();
	}

	private static void ReplayFieldActorEntity(LowRangeVector m)
	{
		var host = new FieldActorEntityTestHost(m);
		switch (m.Entry)
		{
			case 0x00685514: FieldActorEntity.SendActivation(m.Ecx, m, host); break;
			case 0x00685544: Assert.Equal(m.Eax, FieldActorEntity.StartLockedMotionCdecl(m.Arg(0), m, host)); break;
			case 0x00685550: Assert.Equal(m.Eax, FieldActorEntity.StartLockedMotion(m.Ecx, m, host)); break;
			case 0x006855A4: Assert.Equal(m.Eax, FieldActorEntity.EndLockedMotionCdecl(m.Arg(0), m)); break;
			case 0x006855B0: Assert.Equal(m.Eax, FieldActorEntity.EndLockedMotion(m.Ecx, m)); break;
			case 0x006855DC: Assert.Equal(m.Eax, ActorItemStorage.Construct(m.Ecx, m, host)); break;
			case 0x00685724: ActorItemStorage.Destruct(m.Ecx, host); break;
			case 0x006857F0: Assert.Equal(m.Eax, ActorItemStorage.ResetCharacterItems(m.Ecx, m, host)); break;
			case 0x006859A0: FieldActorEntity.SendActorCommand(m.Ecx, m.Arg(0), m, host); break;
			case 0x006859CC: Assert.Equal(m.Eax, FieldActorEntity.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x00685F9C: Assert.Equal(m.Eax, FieldActorEntity.RegisterInActorTable(m.Ecx, m, host)); break;
			case 0x00685FE4: FieldActorEntity.FinishConstruction(m.Ecx, m, host); break;
			case 0x0068600C: FieldActorEntity.CreateSubsystem(m.Ecx, m, host); break;
			case 0x006861C4: FieldActorEntity.ResetGlobals(m, host); break;
			case 0x00686204: FieldActorEntity.ReleaseBuffers(m, host); break;
			case 0x00686258: Assert.Equal(m.Eax, FieldActorEntity.Create(m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}

	[Fact]
	public void FieldActorSubcommands_MatchUnicornGolden() => LowRangeVector.Replay("00685514_field_actor_subcommands.json", 89, ReplayFieldActorEntity);

	[Fact]
	public void ActorItemStorage_MatchesUnicornGolden() => LowRangeVector.Replay("006855DC_actor_item_storage.json", 6, ReplayFieldActorEntity);

	[Fact]
	public void FieldActorConstruct_MatchesUnicornGolden() => LowRangeVector.Replay("006859CC_field_actor_construct.json", 43, ReplayFieldActorEntity);

	[Fact]
	public void FieldActorGlobals_MatchUnicornGolden() => LowRangeVector.Replay("006861C4_field_actor_globals.json", 16, ReplayFieldActorEntity);
}
