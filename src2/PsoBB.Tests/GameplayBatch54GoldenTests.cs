using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 54 physical attack damage (<c>0x007732B8</c>), critical-hit record (<c>0x0050140C</c>),
/// and status/buff condition tickers (<c>0x00777D10..0x007787DC</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch54GoldenTests : IDisposable
{
	public GameplayBatch54GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		CombatStatusTicker.ResetHooks();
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

	private static PrcCipher CreateTwoWordPrng(uint first, uint second)
	{
		PrcCipher prng = new();
		var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		typeof(PrcCipher).GetField("_counter", flags)!.SetValue(prng, 1);
		uint[] values = (uint[])typeof(PrcCipher).GetField("_values", flags)!.GetValue(prng)!;
		values[2] = first;
		values[3] = second;
		values[4] = second;
		return prng;
	}

	[Fact]
	public void Batch54_PhysicalAttackDamage_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("007732B8.json"))
		{
			ResetAll();
			string label = dc.GetProperty("label").GetString()!;
			GameState.CurrentScene = 0;
			SoundSelection.OperationMode = 2;
			TechniqueStatCalculator.BattleModeFlag = dc.GetProperty("battle").GetInt32();
			EffectSpawn.SpriteCount = 300;
			EffectSpawn.StandardTableBase = 0x40130000u;
			EffectSpawn.ExtendedTableBase = 0x40130000u;
			EffectSpawn.DefaultListOwner = 0x4012A400u;
			EffectSpawn.BurstListOwner = 0x4012A440u;
			EffectSpawn.AlternateListOwner = 0x4012A480u;

			uint hookFlags = 0;
			int popupCount = 0;
			int sfxCount = 0;
			int sfxLast = -1;
			MagicDamageCalculator.DamagePopupHandler = (_, _, _, _, _) => popupCount++;
			PhysicalDamageCalculator.PositionalSoundHandler = (id, _) => { sfxCount++; sfxLast = id; };

			ushort targetEid = (ushort)dc.GetProperty("targetEid").GetInt32();
			CombatDamageActor target = new()
			{
				EntityId = targetEid,
				CurrentHp = (short)dc.GetProperty("targetHpStart").GetInt32(),
				MaxHp = 600,
				Dfp = (short)dc.GetProperty("targetDfp").GetInt32(),
				ActionState = (short)dc.GetProperty("targetAction").GetInt32(),
				StateFlags = dc.GetProperty("targetFlagsStart").GetUInt32(),
				HitImpactKind = dc.GetProperty("targetHitKind").GetUInt32(),
				ShieldPhysicalDodgeStat = (short)dc.GetProperty("shieldDodge").GetInt32(),
				ResistFire = (short)dc.GetProperty("resistFire").GetInt32(),
				DefaultHitOrigin = new(1.0f, 2.0f, 3.0f),
				CharacterLevel = 15,
				CombatPrng = CreateTwoWordPrng(dc.GetProperty("rand1").GetUInt32(), dc.GetProperty("rand2").GetUInt32()),
				OnPostHit = _ => hookFlags |= 0x01u,
				OnPlayerRecoil = _ => hookFlags |= 0x04u,
			};
			foreach (JsonElement hb in dc.GetProperty("hitboxes").EnumerateArray())
			{
				target.Hitboxes.Add(new CombatHitboxEntry
				{
					HitFlags = hb[0].GetUInt32(),
					Origin = new(hb[1].GetSingle(), hb[2].GetSingle(), hb[3].GetSingle()),
					PartDefenseOffset = hb[4].GetSingle(),
				});
			}

			ushort attackerEid = (ushort)dc.GetProperty("attackerEid").GetInt32();
			CombatDamageActor attacker = new()
			{
				EntityId = attackerEid,
				ActionState = (short)(attackerEid < 0x1000 ? 1 : 0),
				AtpMin = (short)dc.GetProperty("atpMin").GetInt32(),
				AtpRange = (short)dc.GetProperty("atpRange").GetInt32(),
				WeaponBaseAtp = (short)dc.GetProperty("wpnAtp").GetInt32(),
				Luck = (short)dc.GetProperty("luck").GetInt32(),
				WeaponElementFire = (short)dc.GetProperty("elemFire").GetInt32(),
			};
			attacker.WeaponAttributes[0] = ((byte)dc.GetProperty("attrKind").GetInt32(), (sbyte)dc.GetProperty("attrPct").GetInt32());

			double actualDmg = PhysicalDamageCalculator.ApplyPhysicalAttackDamage(target, attacker, dc.GetProperty("comboMul").GetSingle());

			Assert.True(Math.Abs(actualDmg - dc.GetProperty("resultDmg").GetDouble()) < 1e-3, $"{label}: dmg actual={actualDmg}, expected={dc.GetProperty("resultDmg").GetDouble()}");
			Assert.True(target.CurrentHp == (short)dc.GetProperty("targetEndHp").GetInt32(), $"{label}: hp actual={target.CurrentHp}, expected={dc.GetProperty("targetEndHp").GetInt32()}");
			Assert.True(target.StateFlags == dc.GetProperty("targetStateFlags").GetUInt32(), $"{label}: flags actual=0x{target.StateFlags:X}, expected=0x{dc.GetProperty("targetStateFlags").GetUInt32():X}");
			Assert.True(target.Hitboxes[0].HitFlags == dc.GetProperty("hb0Flags").GetUInt32(), $"{label}: hb0Flags actual=0x{target.Hitboxes[0].HitFlags:X}, expected=0x{dc.GetProperty("hb0Flags").GetUInt32():X}");
			Assert.True(hookFlags == dc.GetProperty("hookFlags").GetUInt32(), $"{label}: hooks actual=0x{hookFlags:X}, expected=0x{dc.GetProperty("hookFlags").GetUInt32():X}");
			Assert.True(popupCount == dc.GetProperty("popupCount").GetInt32(), $"{label}: popups actual={popupCount}, expected={dc.GetProperty("popupCount").GetInt32()}");
			Assert.True(sfxCount == dc.GetProperty("sfxCount").GetInt32(), $"{label}: sfxCnt actual={sfxCount}, expected={dc.GetProperty("sfxCount").GetInt32()}");
			Assert.True(sfxLast == dc.GetProperty("sfxLast").GetInt32(), $"{label}: sfxLast actual={sfxLast}, expected={dc.GetProperty("sfxLast").GetInt32()}");
		}
	}

	[Fact]
	public void Batch54_CombatStatusTicker_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("00777D10.json"))
		{
			ResetAll();
			string label = dc.GetProperty("label").GetString()!;
			EffectSpawn.SpriteCount = 300;
			EffectSpawn.StandardTableBase = 0x40130000u;
			EffectSpawn.ExtendedTableBase = 0x40130000u;
			EffectSpawn.DefaultListOwner = 0x4012A400u;
			EffectSpawn.BurstListOwner = 0x4012A440u;
			EffectSpawn.AlternateListOwner = 0x4012A480u;

			uint hookFlags = 0;
			int sfxCount = 0;
			int sfxLast = -1;
			PhysicalDamageCalculator.PositionalSoundHandler = (id, _) => { sfxCount++; sfxLast = id; };

			CombatDamageActor actor = new()
			{
				EntityId = (ushort)dc.GetProperty("eid").GetInt32(),
				StateFlags = dc.GetProperty("flagsStart").GetUInt32(),
				ActionState = (short)dc.GetProperty("act").GetInt32(),
				Position = new(1, 2, 3),
				DefaultHitOrigin = new(4, 5, 6),
				SecondaryStatusKind = 16,
				SecondaryStatusTimer = dc.GetProperty("st2").GetInt32(),
				SecondaryStatusScalar = dc.GetProperty("sc2").GetSingle(),
				PrimaryStatusKind = 2,
				PrimaryStatusTimer = dc.GetProperty("st1").GetInt32(),
				PrimaryStatusScalar = dc.GetProperty("sc1").GetSingle(),
				AtpBuffKind = dc.GetProperty("atpKind").GetInt32(),
				AtpBuffScalar = dc.GetProperty("atpSc").GetSingle(),
				AtpBuffTimer = dc.GetProperty("atpTimer").GetInt32(),
				DfpBuffKind = dc.GetProperty("dfpKind").GetInt32(),
				DfpBuffScalar = dc.GetProperty("dfpSc").GetSingle(),
				DfpBuffTimer = dc.GetProperty("dfpTimer").GetInt32(),
				BaseAtpMin = 100,
				BaseAtpRange = (short)dc.GetProperty("baseAtpRange").GetInt32(),
				BaseEvp = (short)dc.GetProperty("baseEvp").GetInt32(),
				BaseDfp = 100,
				AtpMin = 200,
				AtpRange = 120,
				Evp = (short)dc.GetProperty("evpStart").GetInt32(),
				Dfp = (short)dc.GetProperty("dfpStart").GetInt32(),
				OnAntiCureStatus = () => hookFlags |= 0x08u,
				OnBuffTickVisual = _ => hookFlags |= 0x10u,
			};

			uint fn = dc.GetProperty("fn").GetUInt32();
			int actualRes = fn switch
			{
				0x00777D10u => CombatStatusTicker.TickSecondaryParalysisOrShock(actor),
				0x00777F00u => CombatStatusTicker.TickFreezeStatus(actor),
				0x00777FD4u => CombatStatusTicker.TickConfuseStatus(actor),
				0x007780A8u => CombatStatusTicker.TickSlowStatus(actor),
				0x0077818Cu => CombatStatusTicker.TickBindOrShockStatus(actor),
				0x007782B4u => CombatStatusTicker.TickAtpBuffDebuff(actor),
				0x00778580u => CombatStatusTicker.TickDfpBuffDebuff(actor),
				0x007787DCu => CombatStatusTicker.TickStatusCleanup(actor),
				_ => throw new InvalidOperationException($"Unknown fn 0x{fn:X8}"),
			};

			Assert.True(actualRes == dc.GetProperty("result").GetInt32(), $"{label}: res actual={actualRes}, expected={dc.GetProperty("result").GetInt32()}");
			Assert.True(actor.StateFlags == dc.GetProperty("flagsEnd").GetUInt32(), $"{label}: flags actual=0x{actor.StateFlags:X}, expected=0x{dc.GetProperty("flagsEnd").GetUInt32():X}");
			Assert.True(actor.AtpMin == (short)dc.GetProperty("atpMinEnd").GetInt32(), $"{label}: atpMin actual={actor.AtpMin}, expected={dc.GetProperty("atpMinEnd").GetInt32()}");
			Assert.True(actor.AtpRange == (short)dc.GetProperty("atpRangeEnd").GetInt32(), $"{label}: atpRange actual={actor.AtpRange}, expected={dc.GetProperty("atpRangeEnd").GetInt32()}");
			Assert.True(actor.Evp == (short)dc.GetProperty("evpEnd").GetInt32(), $"{label}: evp actual={actor.Evp}, expected={dc.GetProperty("evpEnd").GetInt32()}");
			Assert.True(actor.Dfp == (short)dc.GetProperty("dfpEnd").GetInt32(), $"{label}: dfp actual={actor.Dfp}, expected={dc.GetProperty("dfpEnd").GetInt32()}");
			Assert.True(sfxCount == dc.GetProperty("sfxCount").GetInt32(), $"{label}: sfxCnt actual={sfxCount}, expected={dc.GetProperty("sfxCount").GetInt32()}");
			Assert.True(sfxLast == dc.GetProperty("sfxLast").GetInt32(), $"{label}: sfxLast actual={sfxLast}, expected={dc.GetProperty("sfxLast").GetInt32()}");
			Assert.True(hookFlags == dc.GetProperty("hookFlags").GetUInt32(), $"{label}: hooks actual=0x{hookFlags:X}, expected=0x{dc.GetProperty("hookFlags").GetUInt32():X}");
		}
	}
}
