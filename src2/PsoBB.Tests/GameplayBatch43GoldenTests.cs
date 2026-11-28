using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 43 (<see cref="EffectSpawn.CreateDefault"/>,
/// <see cref="PhotonBlastBurstSpawner"/>, and <see cref="BlastRenderTasks"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch43GoldenTests : IDisposable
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
		BlastRenderTasks.ResetGlobals();
	}

	[Fact]
	public void EffectSpawn_CreateDefault_And_BurstSpawner_MatchUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0068327C.json")[0];
		uint[] vec = [0xAAAA0001u, 0xAAAA0002u, 0xAAAA0003u];

		foreach (JsonElement item in v.GetProperty("defaultSpawns").EnumerateArray())
		{
			string name = item.GetProperty("name").GetString()!;
			SeedSpawnGlobals(name is "extended" or "overflow" ? 1 : 600);
			EffectSpawnRecord? rec = EffectSpawn.CreateDefault(vec, item.GetProperty("spriteId").GetInt32(), 13, 29);
			string? expectedHex = item.GetProperty("record").GetString();
			if (expectedHex is null)
				Assert.Null(rec);
			else
				Assert.Equal(Convert.FromHexString(expectedHex), PackRecord(rec!));
		}

		SeedSpawnGlobals(600);
		Vector3 entityPos = new(12.5f, -4.0f, 25.25f);
		foreach (JsonElement burst in v.GetProperty("bursts").EnumerateArray())
		{
			int blastType = burst.GetProperty("blastType").GetInt32();
			List<EffectSpawnRecord?> records = PhotonBlastBurstSpawner.SpawnForEntity(blastType, entityPos, 16384);
			JsonElement expectedRecords = burst.GetProperty("records");
			Assert.Equal(expectedRecords.GetArrayLength(), records.Count);
			for (int i = 0; i < records.Count; i++)
				Assert.Equal(Convert.FromHexString(expectedRecords[i].GetString()!), PackRecord(records[i]!));
		}
	}

	[Fact]
	public void BlastRenderTasks_MatchUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0068327C.json")[0];
		BlastRenderTasks.Assets = new BlastAssetBundle
		{
			AuraMeshHandle = 0x55110028u,
			AuraTextureHandle = 0x5511002Cu,
			AuraCounterHandle = 0x40117F00u,
			AuraCounterLength = 9,
			RingHandlesDefault = [0x6600005Cu, 0x6600007Cu, 0x66000058u, 0x66000078u],
			RingHandlesMode1 = [0x7700006Cu, 0x7700008Cu, 0x77000068u, 0x77000088u],
		};
		Vector3 pos = new(3.5f, -7.25f, 19.0f);

		BlastTaskObject tBase = new();
		Array.Fill(tBase.State, (byte)0xCD);
		BlastRenderTasks.InitializeBase(tBase);
		Assert.Equal(Convert.FromHexString(v.GetProperty("taskBaseHex").GetString()!), tBase.State.AsSpan(0, 132).ToArray());

		BlastTaskObject tAura1 = new();
		Array.Fill(tAura1.State, (byte)0xCD);
		BlastRenderTasks.InitializeAuraDefault(tAura1, 2, pos, 120);
		Assert.Equal(Convert.FromHexString(v.GetProperty("auraDefaultHex").GetString()!), tAura1.State);

		BlastTaskObject tAura2 = new();
		Array.Fill(tAura2.State, (byte)0xCD);
		BlastRenderTasks.InitializeAura(tAura2, 4, pos, 90, 0.25f);
		Assert.Equal(Convert.FromHexString(v.GetProperty("auraCustomHex").GetString()!), tAura2.State);

		BlastTaskObject tRing1 = new();
		Array.Fill(tRing1.State, (byte)0xCD);
		BinaryPrimitives.WriteInt32LittleEndian(tRing1.State.AsSpan(0xA8), 1);
		BlastRenderTasks.InitializeRing(tRing1, pos);
		Assert.Equal(Convert.FromHexString(v.GetProperty("ringMode1Hex").GetString()!), tRing1.State);

		BlastTaskObject tRing0 = new();
		Array.Fill(tRing0.State, (byte)0xCD);
		BinaryPrimitives.WriteInt32LittleEndian(tRing0.State.AsSpan(0xA8), 0);
		BlastRenderTasks.InitializeRing(tRing0, pos);
		Assert.Equal(Convert.FromHexString(v.GetProperty("ringMode0Hex").GetString()!), tRing0.State);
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

	private static byte[] PackRecord(EffectSpawnRecord record)
	{
		byte[] data = new byte[EffectSpawn.RecordSize];
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x00), EffectSpawnRecord.RecordVtableTag);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x04), EffectSpawn.NodeVtableValue);
		BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(0x14), record.ListOwner);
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
		return data;
	}
}
