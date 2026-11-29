using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 55 combat accuracy (<c>0x007730EC</c>, <c>0x00777664</c>),
/// melee hitbox targeting (<c>0x00772C08</c>, <c>0x00772E60</c>, <c>0x0077758C</c>, <c>0x007775C4</c>, <c>0x007775EC</c>),
/// and poison tick (<c>0x00777BC8</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch55GoldenTests : IDisposable
{
	public GameplayBatch55GoldenTests() => ResetAll();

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

	private static PrcCipher CreateConstantPrng(uint word)
	{
		PrcCipher prng = new();
		var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		typeof(PrcCipher).GetField("_counter", flags)!.SetValue(prng, 1);
		uint[] values = (uint[])typeof(PrcCipher).GetField("_values", flags)!.GetValue(prng)!;
		values[2] = word;
		return prng;
	}

	[Fact]
	public void Batch55_AccuracyTargetingAndPoison_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("007730EC.json"))
		{
			ResetAll();
			string kind = dc.GetProperty("kind").GetString()!;
			string label = dc.GetProperty("label").GetString()!;

			if (kind == "acc")
			{
				int popupCount = 0;
				PhysicalDamageCalculator.SpecialPopupHandler = (_, _, _, _, _, _) => popupCount++;
				CombatDamageActor target = new()
				{
					EntityId = 0x1010,
					Evp = (short)dc.GetProperty("evp").GetInt32(),
					CombatPrng = CreateConstantPrng(dc.GetProperty("randW").GetUInt32()),
				};
				CombatHitboxEntry hb = new() { Origin = new(dc.GetProperty("distX").GetSingle(), 0, 0) };
				CombatDamageActor attacker = new()
				{
					EntityId = 0,
					Ata = (short)dc.GetProperty("ata").GetInt32(),
					ShieldIgnoreRangePenalty = (short)dc.GetProperty("shPen").GetInt32(),
				};

				uint fn = dc.GetProperty("fn").GetUInt32();
				float ataScale = dc.GetProperty("ataScale").GetSingle();
				int res = fn == 0x007730ECu
					? (PhysicalDamageCalculator.EvaluatePhysicalAccuracyCheck(target, attacker, hb, null, ataScale) ? 1 : 0)
					: (PhysicalDamageCalculator.EvaluateSimpleAccuracyCheck(target, attacker, ataScale) ? 1 : 0);

				Assert.True(res == dc.GetProperty("result").GetInt32(), $"{label}: res actual={res}, expected={dc.GetProperty("result").GetInt32()}");
				Assert.True(target.StateFlags == dc.GetProperty("flagsEnd").GetUInt32(), $"{label}: flags actual=0x{target.StateFlags:X}, expected=0x{dc.GetProperty("flagsEnd").GetUInt32():X}");
				Assert.True(target.HitReactionFlags == dc.GetProperty("hitReactEnd").GetUInt32(), $"{label}: react actual=0x{target.HitReactionFlags:X}, expected=0x{dc.GetProperty("hitReactEnd").GetUInt32():X}");
				Assert.True(hb.HitFlags == dc.GetProperty("hb0Flags").GetUInt32(), $"{label}: hb0Flags actual=0x{hb.HitFlags:X}, expected=0x{dc.GetProperty("hb0Flags").GetUInt32():X}");
				Assert.True(popupCount == dc.GetProperty("popupCount").GetInt32(), $"{label}: popups actual={popupCount}, expected={dc.GetProperty("popupCount").GetInt32()}");
			}
			else if (kind == "cone")
			{
				uint hookFlags = 0;
				JsonElement tpos = dc.GetProperty("tgtPos");
				JsonElement lpos = dc.GetProperty("localPos");
				CombatDamageActor target = new()
				{
					EntityId = 0x1010,
					Position = new(tpos[0].GetSingle(), tpos[1].GetSingle(), tpos[2].GetSingle()),
					Yaw = dc.GetProperty("tYaw").GetInt32(),
					OnConfirmMeleeHit = (_, _, _) => { hookFlags |= 1u; return true; },
					OnEvaluateHitbox = (_, _, _) => { hookFlags |= 2u; return true; },
					OnEvaluateAttackHit = (_, _) => { hookFlags |= 4u; return true; },
				};
				target.Hitboxes.Add(new CombatHitboxEntry
				{
					LocalCenter = new(lpos[0].GetSingle(), lpos[1].GetSingle(), lpos[2].GetSingle()),
					Radius = dc.GetProperty("hbRad").GetSingle(),
				});
				CombatDamageActor attacker = new()
				{
					Yaw = dc.GetProperty("aYaw").GetInt32(),
					WeaponHitRange = dc.GetProperty("wpnRange").GetSingle(),
					WeaponHitConeAngle = dc.GetProperty("wpnCone").GetInt32(),
				};

				uint fn = dc.GetProperty("fn").GetUInt32();
				int res = fn switch
				{
					0x00772C08u => PhysicalDamageCalculator.FindHitboxInMeleeCone(target, 0, attacker),
					0x00772E60u => PhysicalDamageCalculator.TryTriggerMeleeHitboxHit(target, 0, attacker) ? 1 : 0,
					0x0077758Cu => PhysicalDamageCalculator.TryEvaluateHitboxHit(target, attacker, 0) ? 1 : 0,
					0x007775ECu => PhysicalDamageCalculator.MarkHitboxStruck(target, attacker, 0) ? 1 : 0,
					_ => throw new InvalidOperationException(),
				};

				Assert.True(res == dc.GetProperty("result").GetInt32(), $"{label}: res actual={res}, expected={dc.GetProperty("result").GetInt32()}");
				Assert.True(hookFlags == dc.GetProperty("hookFlags").GetUInt32(), $"{label}: hooks actual=0x{hookFlags:X}, expected=0x{dc.GetProperty("hookFlags").GetUInt32():X}");
				Assert.True(target.Hitboxes[0].HitFlags == dc.GetProperty("hb0Flags").GetUInt32(), $"{label}: hb0Flags actual=0x{target.Hitboxes[0].HitFlags:X}, expected=0x{dc.GetProperty("hb0Flags").GetUInt32():X}");
				Assert.True(target.HitReactionFlags == dc.GetProperty("hitReactEnd").GetUInt32(), $"{label}: react actual=0x{target.HitReactionFlags:X}, expected=0x{dc.GetProperty("hitReactEnd").GetUInt32():X}");
			}
			else if (kind == "poison")
			{
				MagicDamageCalculator.DifficultyLevel = dc.GetProperty("diff").GetInt32();
				EffectSpawn.SpriteCount = 300;
				EffectSpawn.StandardTableBase = 0x40130000u;
				EffectSpawn.ExtendedTableBase = 0x40130000u;
				EffectSpawn.DefaultListOwner = 0x4012A400u;
				int sfxCount = 0;
				int sfxLast = -1;
				PhysicalDamageCalculator.PositionalSoundHandler = (id, _) => { sfxCount++; sfxLast = id; };

				CombatDamageActor actor = new()
				{
					EntityId = 0x0001,
					StateFlags = 1u,
					SecondaryStatusTimer = dc.GetProperty("timerStart").GetInt32(),
					CurrentHp = (short)dc.GetProperty("hpStart").GetInt32(),
					MaxHp = 500,
					Position = new(1, 2, 3),
					DefaultHitOrigin = new(4, 5, 6),
				};

				int res = CombatStatusTicker.TickPoisonStatus(actor);
				Assert.True(res == dc.GetProperty("result").GetInt32(), $"{label}: res actual={res}, expected={dc.GetProperty("result").GetInt32()}");
				Assert.True(actor.CurrentHp == (short)dc.GetProperty("hpEnd").GetInt32(), $"{label}: hp actual={actor.CurrentHp}, expected={dc.GetProperty("hpEnd").GetInt32()}");
				Assert.True(actor.SecondaryStatusTimer == dc.GetProperty("timerEnd").GetInt32(), $"{label}: timer actual={actor.SecondaryStatusTimer}, expected={dc.GetProperty("timerEnd").GetInt32()}");
				Assert.True(sfxCount == dc.GetProperty("sfxCount").GetInt32(), $"{label}: sfxCnt actual={sfxCount}, expected={dc.GetProperty("sfxCount").GetInt32()}");
				Assert.True(sfxLast == dc.GetProperty("sfxLast").GetInt32(), $"{label}: sfxLast actual={sfxLast}, expected={dc.GetProperty("sfxLast").GetInt32()}");
			}
		}
	}

	[Fact]
	public void Batch55_TryEvaluateHitboxHit_EmitsMissPopupOnFailure()
	{
		ResetAll();
		int missCount = 0;
		PhysicalDamageCalculator.SpecialPopupHandler = (_, _, _, label, _, _) => { if (label == "Miss") missCount++; };
		CombatDamageActor target = new()
		{
			EntityId = 0x1010,
			OnEvaluateHitbox = (_, _, _) => false,
		};
		target.Hitboxes.Add(new CombatHitboxEntry { Origin = new(1, 2, 3) });

		Assert.False(PhysicalDamageCalculator.TryEvaluateHitboxHit(target, new CombatDamageActor(), 0));
		Assert.Equal(1, missCount);
	}
}
