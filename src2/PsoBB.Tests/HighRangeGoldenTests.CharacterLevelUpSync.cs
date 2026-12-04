using System;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>Reads entry <paramref name="index"/> of a sixteen-entry return table a stub indexes by its input (b254_dv SelectStub).</summary>
	private static uint CharacterSyncIndexedReturn(LowRangeVector machine, string name, uint index) =>
		machine.Vector.TryGetProperty(name, out JsonElement table) ? table[(int)index].GetUInt32() : 0;

	private static readonly byte[] CharacterLevelUpSnapshotFill = Convert.FromHexString("11223344A5A6A7A8");
	private static readonly byte[] CharacterLevelUpDifferenceFill = Convert.FromHexString("0102030405060708090A0B0C0D0E0F101112131415161718191A1B1C");

	private sealed class CharacterLevelUpSyncTestHost(LowRangeVector machine) : RecordingObjectHost(machine), ICharacterLevelUpSyncHost
	{
		private const uint LevelPointers = 0x40410000;
		private readonly ReplayedValues _values = new(machine);
		private int _snapshots;

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public uint ValidateLevelUpRecord(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x006A9A78).Ecx(LowRangeCall.Stack).Data(record).Add();
			return _values.Next("ret006A9A78");
		}

		public uint GetActorById(uint id)
		{
			Machine.Call(0x0068D5AC).Edx(id).Add();
			return _values.Next("ret0068D5AC");
		}

		public uint CanRunPaletteAction(uint actor)
		{
			Machine.Call(0x0068A3FC).Ecx(actor).Add();
			return _values.Next("ret0068A3FC");
		}

		public float AttackScaleX(uint actor)
		{
			Machine.Call(0x006AC420).Arg(actor).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret006AC420"));
		}

		public float AttackScaleY(uint actor)
		{
			Machine.Call(0x006AC434).Arg(actor).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret006AC434"));
		}

		public void BindCombatAction(uint actor, uint template, uint source, uint target, float scaleX, float scaleY) =>
			Machine.Call(0x00770DA4).Ecx(actor).Arg(template).Arg(source).Arg(target).Arg(scaleX).Arg(scaleY).Add();

		public uint HasClearableStatusEffect(uint actor)
		{
			Machine.Call(0x00695388).Ecx(actor).Add();
			return _values.Next("ret00695388");
		}

		public uint ClearStatusEffect(uint actor)
		{
			Machine.Call(0x00695420).Ecx(actor).Add();
			return _values.Next("ret00695420");
		}

		public void ConstructLevelUpEffect(uint block, uint actorId, uint mode, uint duration, uint descriptor) =>
			Machine.Call(0x00789758).Ecx(block).Arg(actorId).Arg(mode).Arg(duration).Arg(descriptor).Add();

		public void QueueActorLevelUpRecord(uint actorId) => Machine.Call(0x00697C14).Arg(actorId).Add();

		public void ConstructGlowEffect(uint block, uint color, uint offset, uint count, uint scale, uint actor, uint parent) =>
			Machine.Call(0x006EB52C).Ecx(block).Arg(color).Arg(offset).Arg(count).Arg(scale).Arg(actor).Arg(parent).Add();

		public uint SetActorModelFade(uint actorId, uint first, uint second)
		{
			Machine.Call(0x00794984).Arg(actorId).Arg(first).Arg(second).Add();
			return _values.Next("ret00794984");
		}

		public uint PlaySound(uint sound, uint position, uint second, uint third)
		{
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(second).Arg(third).Add();
			return _values.Next("ret00814298");
		}

		public uint IsGameplayActive()
		{
			Machine.Call(0x00807D60).Add();
			return _values.Next("ret00807D60");
		}

		public uint LevelExperience(int classByte, int level)
		{
			Machine.Call(0x006AC5CC).Arg(classByte).Arg(level).Add();
			return _values.Next("ret006AC5CC");
		}

		public uint GetEquipSlotItem(uint list, uint slot)
		{
			Machine.Call(0x0069792C).Ecx(list).Arg(slot).Add();
			return CharacterSyncIndexedReturn(Machine, "ret0069792C", slot);
		}

		public uint AllParentsUnqueued(uint item)
		{
			Machine.Call(0x008173B4).Ecx(item).Add();
			return CharacterSyncIndexedReturn(Machine, "ret008173B4", Machine.ReadByte(item + 0x10));
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"ret{function:X8}");
		}

		public void ComputeStatSnapshot(Span<byte> snapshot, uint actor, uint stats, uint first, uint second)
		{
			Machine.Call(0x00698034).Arg(LowRangeCall.StackAt(0x1C * _snapshots++)).Arg(actor).Arg(stats).Arg(first).Arg(second).Data(stats, 0x20).Add();
			CharacterLevelUpSnapshotFill.CopyTo(snapshot);
		}

		public void DiffStatSnapshots(ReadOnlySpan<byte> before, ReadOnlySpan<byte> after, Span<byte> difference)
		{
			Machine.Call(0x00698150).Arg(LowRangeCall.Stack).Arg(LowRangeCall.StackAt(0x1C)).Arg(LowRangeCall.StackAt(0x38)).Data(before[..0x1A]).Data(after[..0x1A]).Add();
			CharacterLevelUpDifferenceFill.CopyTo(difference);
		}

		public uint ShowLevelUpStats(ReadOnlySpan<byte> difference, uint actorId)
		{
			Machine.Call(0x00718388).Arg(LowRangeCall.StackAt(0x38)).Arg(actorId).Data(difference[..0x1C]).Add();
			return _values.Next("ret00718388");
		}

		public uint LevelRecord(int classByte, int level)
		{
			Machine.Call(0x006AC570).Arg(classByte).Arg(level).Add();
			return Machine.ReadUInt32(LevelPointers + 4 * (uint)level);
		}

		public uint BaseStatRecord(int classByte)
		{
			Machine.Call(0x006AC950).Arg(classByte).Add();
			return _values.Next("ret006AC950");
		}

		public uint GrowthCapRecord(int classByte)
		{
			Machine.Call(0x006AC470).Arg(classByte).Add();
			return _values.Next("ret006AC470");
		}

		public uint IsLobbyCoopSession()
		{
			Machine.Call(0x00688B8C).Add();
			return _values.Next("ret00688B8C");
		}
	}

	[Fact]
	public void CharacterLevelUpSync_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006928E4_character_level_up_sync.json", 70, m =>
		{
			var host = new CharacterLevelUpSyncTestHost(m);
			uint eax = m.Entry switch
			{
				0x006928E4 => CharacterLevelUpSync.HandleLevelUpSubcommand(m.Arg(0), m, host),
				0x00692AA4 => CharacterLevelUpSync.SpawnLevelUpEffect(m.Ecx, m.Arg(0), m, host),
				0x00692BF4 => CharacterLevelUpSync.PlayLocalLevelUpSound(m.Ecx, m, host),
				0x00692C14 => CharacterLevelUpSync.ApplyLocalLevelUp(m.Ecx, m, host),
				0x00692E84 => CharacterLevelUpSync.RecomputeLevelAndStats(m.Ecx, m, host),
				0x00693200 => CharacterLevelUpSync.AddClampedStat(m.Arg(0), m.Arg(1), m.Arg(2), m),
				0x0069320E => CharacterLevelUpSync.AddClampedStatRegisters(m.Vector.GetProperty("eaxIn").GetUInt32(), m.Ecx, m.Edx, m),
				_ => throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}."),
			};
			Assert.Equal(m.Eax, eax);
		});
}
