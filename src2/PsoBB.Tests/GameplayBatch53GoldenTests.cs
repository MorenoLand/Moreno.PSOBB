using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification and unit coverage for Batch 53 Physical Weapon Special Damage Calculator (<c>0x007753B4</c> family).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch53GoldenTests : IDisposable
{
	public GameplayBatch53GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		PhysicalDamageCalculator.ResetHooks();
		MagicDamageCalculator.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
		PlayerCharacter.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		ChallengeModeManager.EpisodeModeFlag = 0;
		GameState.CurrentScene = 0;
		EffectSpawn.SpriteCount = 1;
		EffectSpawn.StandardTableBase = 0;
		EffectSpawn.ExtendedTableBase = 0;
		EffectSpawn.DefaultListOwner = 0;
		EffectSpawn.BurstListOwner = 0;
		EffectSpawn.AlternateListOwner = 0;
		SoundSelection.OperationMode = 0;
	}

	private static PrcCipher CreateConstantPrng(uint word)
	{
		PrcCipher prng = new();
		var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		typeof(PrcCipher).GetField("_counter", flags)!.SetValue(prng, 1);
		uint[] values = (uint[])typeof(PrcCipher).GetField("_values", flags)!.GetValue(prng)!;
		values[2] = word;
		values[3] = word;
		return prng;
	}

	[Fact]
	public void Batch53_PhysicalDamageCalculator_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("007753B4.json"))
		{
			ResetAll();
			string label = dc.GetProperty("label").GetString()!;
			GameState.CurrentScene = 0;
			SoundSelection.OperationMode = dc.GetProperty("opMode").GetInt32();
			MagicDamageCalculator.DifficultyLevel = dc.GetProperty("diff").GetInt32();
			TechniqueStatCalculator.BattleModeFlag = dc.GetProperty("battle").GetInt32();
			EffectSpawn.SpriteCount = 300;
			EffectSpawn.StandardTableBase = 0x40130000u;
			EffectSpawn.ExtendedTableBase = 0x40130000u;
			EffectSpawn.DefaultListOwner = 0x4012A400u;
			EffectSpawn.BurstListOwner = 0x4012A440u;
			EffectSpawn.AlternateListOwner = 0x4012A480u;

			uint hookFlags = 0;
			int popupCount = 0;
			int pktCount = 0;
			MagicDamageCalculator.DamagePopupHandler = (_, _, _, _, _) => popupCount++;
			PhysicalDamageCalculator.SpecialPopupHandler = (_, _, _, _, _, _) => popupCount++;
			PlayerItemHotbar.BroadcastSink = _ => pktCount++;
			MagicDamageCalculator.RawSubcommandSink = _ => hookFlags |= 0x20u;

			uint randWord = dc.GetProperty("randWord").GetUInt32();
			short tAction = (short)dc.GetProperty("targetAction").GetInt32();
			bool flashZero = dc.GetProperty("flashZero").GetBoolean();

			CombatDamageActor target = new()
			{
				EntityId = (ushort)dc.GetProperty("targetEid").GetInt32(),
				GroupId = 1,
				EnemySubId = 2,
				CurrentHp = (short)dc.GetProperty("targetHpStart").GetInt32(),
				MaxHp = 500,
				CurrentTp = 300,
				MaxTp = 300,
				ResistFire = (short)dc.GetProperty("efr").GetInt32(),
				ResistThunder = (short)dc.GetProperty("eth").GetInt32(),
				ResistIce = 10,
				ResistDark = (short)dc.GetProperty("edk").GetInt32(),
				ResistLight = 10,
				TemplateStatusResist = (short)dc.GetProperty("tblDark").GetInt32(),
				ExpReward = 320,
				ActionState = tAction,
				CharacterLevel = 25,
				CombatPrng = CreateConstantPrng(randWord),
				OnApplyFreeze = _ => hookFlags |= 0x01u,
				OnApplyShock = () => hookFlags |= 0x02u,
				OnPlayerRecoil = _ => hookFlags |= 0x04u,
				OnApplyConfusion = () => hookFlags |= 0x08u,
				OnGainExp = _ => hookFlags |= 0x10u,
				OnSpecialFlash = (_, _) => flashZero ? 0.0 : 1.0,
			};

			CombatDamageActor attacker = new()
			{
				EntityId = (ushort)dc.GetProperty("attackerEid").GetInt32(),
				GroupId = 1,
				EnemySubId = 2,
				CurrentHp = (short)dc.GetProperty("attackerHpStart").GetInt32(),
				MaxHp = 500,
				CurrentTp = (short)dc.GetProperty("attackerTpStart").GetInt32(),
				MaxTp = 300,
				Meseta = dc.GetProperty("attackerMesetaStart").GetInt32(),
				ActionState = 1,
				CharacterLevel = 40,
				GetLevelProvider = () => 40,
				SpecialKind = (short)dc.GetProperty("specialKind").GetInt32(),
				SpecialPower = (short)dc.GetProperty("specialPower").GetInt32(),
				HitImpactKind = dc.GetProperty("attackerHitKind").GetUInt32(),
				ShieldSpecialBoost = 120,
				ShieldDarkBoost = 15,
				CombatPrng = CreateConstantPrng(randWord),
				OnSpecialFlash = (_, _) => 1.0,
			};
			attacker.EquippedItems[6] = new InventoryItemData { SubType = (byte)dc.GetProperty("weaponSubType").GetInt32() };

			CombatHitSource hitSrc = new()
			{
				HitFlags = dc.GetProperty("missSrc").GetBoolean() ? 0x06000000u : 0u,
				Origin = new Vector3(5.0f, 6.0f, 7.0f),
			};

			double result = PhysicalDamageCalculator.ApplyWeaponSpecialDamage(target, attacker, hitSrc);

			double expectedDmg = dc.GetProperty("resultDmg").GetDouble();
			Assert.True(Math.Abs(result - expectedDmg) < 1e-4, $"{label}: dmg actual={result}, expected={expectedDmg}");
			Assert.True(target.CurrentHp == (short)dc.GetProperty("targetEndHp").GetInt32(), $"{label}: targetEndHp actual={target.CurrentHp}, expected={dc.GetProperty("targetEndHp").GetInt32()}");
			Assert.True(target.CurrentTp == (short)dc.GetProperty("targetEndTp").GetInt32(), $"{label}: targetEndTp actual={target.CurrentTp}, expected={dc.GetProperty("targetEndTp").GetInt32()}");
			Assert.True(target.StateFlags == dc.GetProperty("targetStateFlags").GetUInt32(), $"{label}: stateFlags actual=0x{target.StateFlags:X}, expected=0x{dc.GetProperty("targetStateFlags").GetUInt32():X}");
			Assert.True(attacker.CurrentHp == (short)dc.GetProperty("attackerEndHp").GetInt32(), $"{label}: attackerEndHp actual={attacker.CurrentHp}, expected={dc.GetProperty("attackerEndHp").GetInt32()}");
			Assert.True(attacker.CurrentTp == (short)dc.GetProperty("attackerEndTp").GetInt32(), $"{label}: attackerEndTp actual={attacker.CurrentTp}, expected={dc.GetProperty("attackerEndTp").GetInt32()}");
			Assert.True(attacker.Meseta == dc.GetProperty("attackerEndMeseta").GetInt32(), $"{label}: meseta actual={attacker.Meseta}, expected={dc.GetProperty("attackerEndMeseta").GetInt32()}");
			Assert.True(hitSrc.HitFlags == dc.GetProperty("hitSrcFlags").GetUInt32(), $"{label}: hitFlags actual=0x{hitSrc.HitFlags:X}, expected=0x{dc.GetProperty("hitSrcFlags").GetUInt32():X}");
			Assert.True(hookFlags == dc.GetProperty("hookFlags").GetUInt32(), $"{label}: hookFlags actual=0x{hookFlags:X}, expected=0x{dc.GetProperty("hookFlags").GetUInt32():X}");
			Assert.True(popupCount == dc.GetProperty("popupCount").GetInt32(), $"{label}: popups actual={popupCount}, expected={dc.GetProperty("popupCount").GetInt32()}");
			Assert.True(pktCount == dc.GetProperty("pktCount").GetInt32(), $"{label}: pkts actual={pktCount}, expected={dc.GetProperty("pktCount").GetInt32()}");
		}
	}

	[Fact]
	public void Batch53_BattleSubcommandsAndWeaponSoundDispatch_EncodeExpectedPackets()
	{
		ResetAll();
		SoundSelection.OperationMode = 2;
		MagicDamageCalculator.DifficultyLevel = 1;
		TechniqueStatCalculator.BattleModeFlag = 1;
		var sent = new List<byte[]>();
		var rawSent = new List<byte[]>();
		PlayerItemHotbar.BroadcastSink = p => sent.Add(p);
		MagicDamageCalculator.RawSubcommandSink = p => rawSent.Add(p);

		int sfxCount = 0;
		bool lastFlagged = false;
		PhysicalDamageCalculator.WeaponSoundHandler = (_, _, _, _, flagged) => { sfxCount++; lastFlagged = flagged; };

		CombatDamageActor target = new()
		{
			EntityId = 0x0001,
			ActionState = 1,
			CurrentHp = 300,
			MaxHp = 500,
			CombatPrng = CreateConstantPrng(0x10000000u),
		};
		CombatDamageActor attacker = new()
		{
			EntityId = 0x0002,
			ActionState = 2,
			CurrentHp = 400,
			MaxHp = 500,
			SpecialKind = 1, // Draw
			SpecialPower = 17,
		};
		attacker.EquippedItems[6] = new InventoryItemData { Category = 0, EquipmentFlags = 0x400020u, WeaponSoundCategory = 3 };

		double dealt = PhysicalDamageCalculator.ApplyWeaponSpecialDamage(target, attacker);
		Assert.Equal(50.99999886, dealt, 3);
		Assert.Equal(2, sent.Count);
		Assert.Equal(0x9A, sent[0][0]);
		Assert.Equal((byte)3, sent[0][6]); // Drain mode 3
		Assert.Equal((byte)0, sent[1][6]); // Heal mode 0
		Assert.Equal((byte)50, sent[0][7]);

		PhysicalDamageCalculator.PlayWeaponHitSound(attacker, target, new Vector3(1, 2, 3), 1);
		Assert.Equal(1, sfxCount);
		Assert.True(lastFlagged);

		PhysicalDamageCalculator.SendDeathHpSyncIfAlive(0x0003, 0x0002, 125);
		Assert.Equal(3, sent.Count);
		Assert.Equal((byte)0x2F, sent[2][0]);
		Assert.Equal((ushort)0x0003, BinaryPrimitives.ReadUInt16LittleEndian(sent[2].AsSpan(2, 2)));
		Assert.Equal((short)125, BinaryPrimitives.ReadInt16LittleEndian(sent[2].AsSpan(10, 2)));
	}
}
