using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 44 (<see cref="EffectSpawn"/> remaining spawner variants
/// <c>0x0050A0EC..0x0050BD5C</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch44GoldenTests : IDisposable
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
	public void EffectSpawn_AllVariants_MatchUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("0050A0EC.json");
		uint[] vec1 = [0xAAAA0001u, 0xAAAA0002u, 0xAAAA0003u];
		uint[] vec2 = [0xBBBB0001u, 0xBBBB0002u, 0xBBBB0003u];

		foreach (JsonElement item in vectors)
		{
			string name = item.GetProperty("name").GetString()!;
			bool useExt = name.Contains("ext") || name.EndsWith("alt") && name.StartsWith("50A664");
			SeedSpawnGlobals(useExt ? 1 : 600);

			EffectSpawnRecord? rec = name switch
			{
				"50A0EC_std_self" => EffectSpawn.CreateSelfOwned(vec1, 0, selfOwned: true),
				"50A0EC_ext_list" => EffectSpawn.CreateSelfOwned(vec1, 1, selfOwned: false),
				"50A3A0_std_self" => EffectSpawn.CreateOrientedSelfOwned(vec1, vec2, 0, selfOwned: true),
				"50A3A0_ext_list" => EffectSpawn.CreateOrientedSelfOwned(vec1, vec2, 1, selfOwned: false),
				"50A664_self" => EffectSpawn.CreateOrientedSelfOwned(vec1, vec2, 0, selfOwned: true, unchecked((short)0x8400)),
				"50A664_alt" => EffectSpawn.CreateOrientedSelfOwned(vec1, vec2, 1, selfOwned: false, unchecked((short)0x8400)),
				"50AF30_std" => EffectSpawn.CreateOrientedWithParams(vec1, vec2, 0, 7, 19),
				"50AF30_ext" => EffectSpawn.CreateOrientedWithParams(vec1, vec2, 1, 7, 19),
				"50B1DC_alt" => EffectSpawn.CreateOrientedWithParams(vec1, vec2, 0, 9, 21, unchecked((short)0x8400)),
				"50B1DC_ext" => EffectSpawn.CreateOrientedWithParams(vec1, vec2, 1, 9, 21, unchecked((short)0x8000)),
				"50B510_std" => EffectSpawn.CreateSimple(vec1, 0),
				"50B510_ext" => EffectSpawn.CreateSimple(vec1, 1),
				"50BAB4_std" => EffectSpawn.CreateOriented(vec1, vec2, 0),
				"50BAB4_ext" => EffectSpawn.CreateOriented(vec1, vec2, 1),
				"50BD5C_alt" => EffectSpawn.CreateOriented(vec1, vec2, 0, unchecked((short)0x8400)),
				"50BD5C_ext" => EffectSpawn.CreateOriented(vec1, vec2, 1, unchecked((short)0x8000)),
				_ => throw new InvalidOperationException($"Unknown case {name}"),
			};

			Assert.NotNull(rec);
			Assert.Equal(item.GetProperty("selfOwned5C").GetBoolean(), rec.IsSelfOwned);
			Assert.Equal(Convert.FromHexString(item.GetProperty("record").GetString()!), PackFullRecord(rec));
		}
	}

	private static void SeedSpawnGlobals(int spriteCount)
	{
		EffectSpawn.SpriteCount = spriteCount;
		EffectSpawn.StandardTableBase = StandardTableBase;
		EffectSpawn.ExtendedTableBase = ExtendedTableBase;
		EffectSpawn.DefaultListOwner = DefaultListOwner;
		EffectSpawn.AlternateListOwner = AlternateListOwner;
		EffectSpawn.NodeVtableValue = NodeVtableValue;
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
