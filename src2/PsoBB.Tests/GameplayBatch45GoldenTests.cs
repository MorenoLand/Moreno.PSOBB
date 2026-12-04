using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 45 (<see cref="Angle.DirectionToAngles"/>,
/// <see cref="EntityColliderSet"/>, and <see cref="PhotonBlastEmitterSpawner"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch45GoldenTests : IDisposable
{
	private const uint StandardTableBase = 0x40101200u;
	private const uint ExtendedTableBase = 0x40101400u;
	private const uint DefaultListOwner = 0x40101000u;
	private const uint AlternateListOwner = 0x40101100u;
	private const uint NodeVtableValue = 0x00A72C18u;

	public void Dispose()
	{
		EffectSpawn.SpriteCount = 1;
		EffectSpawn.StandardTableBase = 0;
		EffectSpawn.ExtendedTableBase = 0;
		EffectSpawn.DefaultListOwner = 0;
		EffectSpawn.AlternateListOwner = 0;
		EffectSpawn.NodeVtableValue = NodeVtableValue;
	}

	[Fact]
	public void Batch45_DirectionColliderAndEmitterSpawner_MatchUnicornGolden()
	{
		JsonElement root = GoldenVectors.Load("0067D660.json")[0];

		foreach (JsonElement dir in root.GetProperty("directions").EnumerateArray())
		{
			Vector3 vec = new(
				dir.GetProperty("x").GetSingle(),
				dir.GetProperty("y").GetSingle(),
				dir.GetProperty("z").GetSingle());
			Angle.DirectionToAngles(vec, out int ax, out int az);
			Assert.Equal(dir.GetProperty("angleX").GetInt32(), ax);
			Assert.Equal(dir.GetProperty("angleZ").GetInt32(), az);
		}

		EntityColliderEntry[] templates =
		[
			new() { LocalCenter = new(1.0f, 2.0f, 3.0f), Field0C = 11, Field10 = 22, Field14 = 33, Field18 = 44, WorldCenter = new(-1.0f, -2.0f, -3.0f), Field28 = 55 },
			new() { LocalCenter = new(-2.5f, 0.75f, 4.25f), Field0C = 101, Field10 = 102, Field14 = 103, Field18 = 104, Field28 = 105 },
			new() { LocalCenter = new(0.0f, -6.0f, 1.5f), Field0C = 201, Field10 = 202, Field14 = 203, Field18 = 204, WorldCenter = new(9.0f, 8.0f, 7.0f), Field28 = 205 },
		];

		EntityColliderState initState = new()
		{
			Position = new(12.5f, -4.0f, 25.25f),
			RotationY = 16384,
		};
		EntityColliderEntry[] initialized = EntityColliderSet.InitializeAndUpdate(initState, templates);
		Assert.Equal(root.GetProperty("colliderInitCount").GetInt32(), initState.EntryCount);
		Assert.NotNull(initState.RuntimeHandles);
		Assert.Equal(
			root.GetProperty("colliderInitHandles").EnumerateArray().Select(e => e.GetUInt32()).ToArray(),
			initState.RuntimeHandles);
		AssertColliderWorlds(root.GetProperty("colliderInitWorlds"), initialized);

		EntityColliderState updateState = new()
		{
			Position = new(-3.5f, 9.25f, 14.75f),
			RotationY = -12345,
			Entries = templates.Select(t => t.Clone()).ToArray(),
			EntryCount = templates.Length,
			RuntimeHandles = new uint[templates.Length],
			OwnerTask = new GameTask(),
		};
		EntityColliderSet.UpdateWorldCenters(updateState);
		AssertColliderWorlds(root.GetProperty("colliderUpdateWorlds"), updateState.Entries);

		EntityColliderState skippedState = new()
		{
			Position = new(-3.5f, 9.25f, 14.75f),
			RotationY = -12345,
			Entries = templates.Select(t => t.Clone()).ToArray(),
			EntryCount = templates.Length,
			RuntimeHandles = new uint[templates.Length],
			OwnerTask = new GameTask(),
		};
		skippedState.OwnerTask.QueueDestruction();
		EntityColliderSet.UpdateWorldCenters(skippedState);
		AssertColliderWorlds(root.GetProperty("colliderSkippedWorlds"), skippedState.Entries);

		EffectSpawn.SpriteCount = 600;
		EffectSpawn.StandardTableBase = StandardTableBase;
		EffectSpawn.ExtendedTableBase = ExtendedTableBase;
		EffectSpawn.DefaultListOwner = DefaultListOwner;
		EffectSpawn.AlternateListOwner = AlternateListOwner;
		EffectSpawn.NodeVtableValue = NodeVtableValue;

		foreach (JsonElement emitterCase in root.GetProperty("emitters").EnumerateArray())
		{
			int blastType = emitterCase.GetProperty("blastType").GetInt32();
			PhotonBlastEmitterInstance[]? instances = PhotonBlastEmitterSpawner.InitializeEmitters(
				blastType,
				new Vector3(12.5f, -4.0f, 25.25f),
				12345);
			Assert.NotNull(instances);
			Assert.Equal(emitterCase.GetProperty("count").GetInt32(), instances.Length);

			int idx = 0;
			foreach (JsonElement slot in emitterCase.GetProperty("slots").EnumerateArray())
			{
				PhotonBlastEmitterInstance inst = instances[idx++];
				Assert.Equal(slot.GetProperty("delayFrames").GetInt32(), inst.DelayFrames);
				Assert.Equal(slot.GetProperty("angleX").GetInt32(), inst.AngleX);
				Assert.Equal(slot.GetProperty("angleY").GetInt32(), inst.AngleY);
				Assert.Equal(slot.GetProperty("angleZ").GetInt32(), inst.AngleZ);
				Assert.NotNull(inst.SpawnRecord);
				Assert.Equal(Convert.FromHexString(slot.GetProperty("recordHex").GetString()!), PackFullRecord(inst.SpawnRecord));
			}
		}
	}

	private static void AssertColliderWorlds(JsonElement expectedArray, EntityColliderEntry[] entries)
	{
		int idx = 0;
		foreach (JsonElement coords in expectedArray.EnumerateArray())
		{
			float[] xyz = coords.EnumerateArray().Select(c => c.GetSingle()).ToArray();
			Assert.Equal(BitConverter.SingleToInt32Bits(xyz[0]), BitConverter.SingleToInt32Bits(entries[idx].WorldCenter.X));
			Assert.Equal(BitConverter.SingleToInt32Bits(xyz[1]), BitConverter.SingleToInt32Bits(entries[idx].WorldCenter.Y));
			Assert.Equal(BitConverter.SingleToInt32Bits(xyz[2]), BitConverter.SingleToInt32Bits(entries[idx].WorldCenter.Z));
			idx++;
		}
	}

	private static byte[] PackFullRecord(EffectSpawnRecord record)
	{
		byte[] data = new byte[EffectSpawn.RecordSize];
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x00), EffectSpawnRecord.RecordVtableTag);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x04), EffectSpawn.NodeVtableValue);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x14), EffectSpawn.DefaultListOwner);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x24), record.Scale24);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x28), record.DefinitionBase);
		BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x2C), record.Flags);
		BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(0x30), record.Tag);
		BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(0x34), record.Field34);
		BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(0x38), record.Param38);
		BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(0x3C), record.Param3C);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x44), record.Scale44);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x48), record.Scale48);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x5C), record.ListOwner);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x64), record.Scale64);
		BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(0x68), record.Scale68);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x6C), record.Vector6C);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x70), record.Vector70);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x74), record.Vector74);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x78), record.Vector78);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x7C), record.Vector7C);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x80), record.Vector80);
		return data;
	}
}
