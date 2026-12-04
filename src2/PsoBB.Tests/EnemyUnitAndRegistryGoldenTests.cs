using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Enemy;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 30 (<see cref="EnemyUnit"/> and <see cref="FieldEntityRegistry"/>).
/// </summary>
[Collection("Game state")]
public sealed class EnemyUnitAndRegistryGoldenTests : IDisposable
{
	public EnemyUnitAndRegistryGoldenTests() => FieldEntityRegistry.Reset();

	public void Dispose() => FieldEntityRegistry.Reset();

	[Fact]
	public void InitializeStatsMatchesTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007868F8.json").Single();

		EnemyUnit unit = new(0x1001)
		{
			PrimaryStatScale = 0.25f,
			SecondaryStatScale = 0.5f,
			InitFlags = 0u,
		};

		byte[] tpl = new byte[32];
		short[] wTpl = [120, 45, 30, 200, 18, 22, 9];
		for (int i = 0; i < wTpl.Length; i++)
			BinaryPrimitives.WriteInt16LittleEndian(tpl.AsSpan(i * 2, 2), wTpl[i]);
		BinaryPrimitives.WriteInt32LittleEndian(tpl.AsSpan(24, 4), 50);

		byte[] area = new byte[6];
		BinaryPrimitives.WriteUInt16LittleEndian(area.AsSpan(0, 2), 15);
		BinaryPrimitives.WriteUInt16LittleEndian(area.AsSpan(2, 2), 75);
		BinaryPrimitives.WriteUInt16LittleEndian(area.AsSpan(4, 2), 11);

		byte[] elem = new byte[32];
		ushort[] wElem = [12, 10, 20, 30, 40, 50];
		for (int i = 0; i < wElem.Length; i++)
			BinaryPrimitives.WriteUInt16LittleEndian(elem.AsSpan(i * 2, 2), wElem[i]);
		BinaryPrimitives.WriteInt32LittleEndian(elem.AsSpan(28, 4), -5);

		Assert.True(unit.InitializeStats(tpl, area, elem));
		JsonElement s1 = vector.GetProperty("stats1");
		Assert.True(vector.GetProperty("stats1Ret").GetInt32() != 0);
		Assert.Equal(s1.GetProperty("curHp").GetInt16(), unit.CurrentHp);
		Assert.Equal(s1.GetProperty("curTp").GetInt16(), unit.CurrentTp);
		short[] expectedBase = [.. s1.GetProperty("base").EnumerateArray().Select(x => x.GetInt16())];
		Assert.Equal(expectedBase, new short[] { unit.BaseAtp, unit.BaseDfp, unit.BaseMst, unit.BaseEvp });
		short[] expectedEff = [.. s1.GetProperty("eff").EnumerateArray().Select(x => x.GetInt16())];
		Assert.Equal(expectedEff, new short[] { unit.EffectiveAtp, unit.EffectiveDfp, unit.EffectiveMst, unit.EffectiveEvp });
		Assert.Equal(s1.GetProperty("ata").GetUInt16(), unit.Ata);
		Assert.Equal(s1.GetProperty("lck").GetUInt16(), unit.Lck);
		ushort[] expectedRes = [.. s1.GetProperty("resists").EnumerateArray().Select(x => x.GetUInt16())];
		Assert.Equal(expectedRes, new ushort[] { unit.ResistFire, unit.ResistIce, unit.ResistThunder, unit.ResistLight, unit.ResistDark });
		Assert.Equal(s1.GetProperty("maxHp").GetInt16(), unit.MaxHp);
		Assert.Equal(s1.GetProperty("maxTp").GetInt16(), unit.MaxTp);
		Assert.Equal(s1.GetProperty("origMaxHp").GetInt16(), unit.OriginalMaxHp);

		EnemyUnit unit2 = new(0x1002)
		{
			PrimaryStatScale = 0.25f,
			SecondaryStatScale = 0.5f,
			InitFlags = 4u,
			AreaModifiers = area,
			ElementTable = elem,
		};
		byte[] tpl2 = new byte[32];
		short[] wTpl2 = [-41, 45, 30, 100, 18, 22, 9];
		for (int i = 0; i < wTpl2.Length; i++)
			BinaryPrimitives.WriteInt16LittleEndian(tpl2.AsSpan(i * 2, 2), wTpl2[i]);
		BinaryPrimitives.WriteInt32LittleEndian(tpl2.AsSpan(24, 4), 10);

		Assert.True(unit2.InitializeStats(tpl2));
		JsonElement s2 = vector.GetProperty("stats2");
		Assert.Equal(s2.GetProperty("curHp").GetInt16(), unit2.CurrentHp);
		Assert.Equal(s2.GetProperty("curTp").GetInt16(), unit2.CurrentTp);
		Assert.Equal(s2.GetProperty("effAtp").GetInt16(), unit2.EffectiveAtp);
		Assert.Equal(s2.GetProperty("maxHp").GetInt16(), unit2.MaxHp);
		Assert.Equal(s2.GetProperty("maxTp").GetInt16(), unit2.MaxTp);
	}

	[Fact]
	public void FieldEntityRegisterUnregisterAndChainMatchTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("007868F8.json").Single();

		FieldEntityEntry npc = new(0x0005);
		FieldEntityEntry m1 = new(0x1010);
		FieldEntityEntry m2 = new(0x1005);
		FieldEntityEntry obj = new(0x5001);
		FieldEntityEntry dup = new(0x1005);

		FieldEntityRegistry.Register(m1);
		FieldEntityRegistry.Register(npc);
		FieldEntityRegistry.Register(obj);
		FieldEntityRegistry.Register(m2);
		FieldEntityRegistry.Register(dup);
		Assert.Equal((ushort)0xFFFF, FieldEntityRegistry.Unregister(dup));
		Assert.Equal((ushort)0x1005, FieldEntityRegistry.Unregister(m2));

		int[] expectedCounts = [.. vector.GetProperty("registryCountsAfter").EnumerateArray().Select(x => x.GetInt32())];
		Assert.Equal(expectedCounts, new int[] { FieldEntityRegistry.ObjectCount, FieldEntityRegistry.EnemyCount, FieldEntityRegistry.NpcCount, FieldEntityRegistry.EntityCount });

		Dictionary<FieldEntityEntry, string> names = new(ReferenceEqualityComparer.Instance)
		{
			[npc] = "npc",
			[m1] = "m1",
			[m2] = "m2",
			[obj] = "obj",
		};
		string[] expectedOrder = [.. vector.GetProperty("registryOrderAfter").EnumerateArray().Select(x => x.GetString()!)];
		for (int i = 0; i < 3; i++)
			Assert.Equal(expectedOrder[i], names[FieldEntityRegistry.Entities[i]!]);

		FieldEntityRegistry.Reset();
		EnemyUnit e0 = new(0x1001) { SubtypeId = 7, ChainRole = 2, ChainGroupId = 3 };
		EnemyUnit e1 = new(0x1002) { SubtypeId = 7, ChainRole = 1, ChainGroupId = 3 };
		EnemyUnit e2 = new(0x1003) { SubtypeId = 7, ChainRole = 1, ChainGroupId = 3 };
		EnemyUnit e3 = new(0x1004) { SubtypeId = 7, ChainRole = 0, ChainGroupId = 3 };
		FieldEntityRegistry.Register(e0.Entry);
		FieldEntityRegistry.Register(e1.Entry);
		FieldEntityRegistry.Register(e2.Entry);
		FieldEntityRegistry.Register(e3.Entry);
		e1.LinkChain();
		e2.LinkChain();
		e3.LinkChain();

		Dictionary<EnemyUnit, string> unitNames = new(ReferenceEqualityComparer.Instance)
		{
			[e0] = "e0",
			[e1] = "e1",
			[e2] = "e2",
			[e3] = "e3",
		};
		AssertLinksMatch(vector.GetProperty("linkedState"), unitNames, [e0, e1, e2, e3]);

		Assert.True(e2.HasChainRootParent());
		Assert.False(e0.HasChainRootParent());
		Assert.Equal(2, e0.CountChainChildren());
		Assert.Equal(0, e1.CountChainChildren());
		Assert.Equal(1, e2.CountChainChildren());
		Assert.Same(e2.Entry, FieldEntityRegistry.FindEnemyById(0x1003));
		Assert.Null(FieldEntityRegistry.FindEnemyById(0x0005));
		Assert.Null(FieldEntityRegistry.FindEnemyById(0x1099));

		JsonElement extra = GoldenVectors.Load("00780874.json").Single();
		Assert.Equal(extra.GetProperty("e2HasRoot").GetBoolean(), e2.HasChainRootParent());
		Assert.Equal(extra.GetProperty("e0ChildCount").GetInt32(), e0.CountChainChildren());
		Assert.Equal(extra.GetProperty("foundE2Id").GetUInt16(), FieldEntityRegistry.FindEnemyById(0x1003)!.EntityId);

		e1.UnlinkChain();
		AssertLinksMatch(vector.GetProperty("unlinkedState"), unitNames, [e0, e1, e2, e3]);
	}

	private static void AssertLinksMatch(JsonElement expectedMap, Dictionary<EnemyUnit, string> unitNames, EnemyUnit[] units)
	{
		foreach (EnemyUnit unit in units)
		{
			string?[] expected = [.. expectedMap.GetProperty(unitNames[unit]).EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Null ? null : x.GetString())];
			string?[] actual =
			[
				unit.ChainParent is null ? null : unitNames[unit.ChainParent],
				unit.ChainPrevious is null ? null : unitNames[unit.ChainPrevious],
				unit.ChainNext is null ? null : unitNames[unit.ChainNext],
				unit.ChainChild is null ? null : unitNames[unit.ChainChild],
			];
			Assert.Equal(expected, actual);
		}
	}
}
