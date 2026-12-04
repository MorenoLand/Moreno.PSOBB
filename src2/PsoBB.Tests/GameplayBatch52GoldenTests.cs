using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 52 Magic/Technique Damage Calculator (<c>0x00773AFC</c> family).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch52GoldenTests : IDisposable
{
	public GameplayBatch52GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		MagicDamageCalculator.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
		PlayerCharacter.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		ChallengeModeManager.EpisodeModeFlag = 0;
		SceneManager.GetCurrentScene();
		EffectSpawn.SpriteCount = 1;
		EffectSpawn.StandardTableBase = 0;
		EffectSpawn.ExtendedTableBase = 0;
		EffectSpawn.DefaultListOwner = 0;
		EffectSpawn.BurstListOwner = 0;
		EffectSpawn.AlternateListOwner = 0;
		SoundSelection.OperationMode = 0;
	}

	[Fact]
	public void Batch52_MagicDamageCalculator_MatchesUnicornGolden()
	{
		foreach (JsonElement dc in GoldenVectors.Load("00773AFC.json"))
		{
			ResetAll();
			TechniqueStatCalculator.ResetGlobals();
			SoundSelection.OperationMode = 2;
			EffectSpawn.SpriteCount = 300;
			EffectSpawn.StandardTableBase = 0x4012A000u;
			EffectSpawn.ExtendedTableBase = 0x4012A000u;
			EffectSpawn.DefaultListOwner = 0x40129F00u;
			EffectSpawn.BurstListOwner = 0x40129F40u;
			EffectSpawn.AlternateListOwner = 0x40129F80u;

			// Initialize SceneManager internal scene state via reflection or public setter if exposed; tests use GameState.CurrentScene.
			PsoBB.Game.GameState.CurrentScene = (uint)dc.GetProperty("scene").GetInt32();

			int hookFlags = 0;
			int popupCount = 0;
			int popupVal = -1;
			MagicDamageCalculator.DamagePopupHandler = (_, _, _, val, isText) =>
			{
				popupCount++;
				if (!isText && dc.GetProperty("kind").GetInt32() == 6)
					popupVal = val;
			};

			short tAction = (short)dc.GetProperty("tAction").GetInt32();
			short shield = (short)dc.GetProperty("shield").GetInt32();
			ushort tgtEid = tAction == 1 || shield > 0 ? (ushort)0 : (ushort)0x1010;

			PrcCipher prng = new();
			// Realign counter=1 with two deterministic rolls matching Unicorn (0.25 then 0.0625)
			SetPrngWords(prng, 0x40000000u, 0x10000000u);

			CombatDamageActor target = new()
			{
				EntityId = tgtEid,
				ActionState = tAction,
				CurrentHp = (short)dc.GetProperty("startHp").GetInt32(),
				MaxHp = 500,
				CharacterLevel = 10,
				ShieldBlockStat = shield,
				ResistFire = (short)dc.GetProperty("efr").GetInt32(),
				ResistThunder = (short)dc.GetProperty("eth").GetInt32(),
				ResistIce = (short)dc.GetProperty("eic").GetInt32(),
				ResistDark = (short)dc.GetProperty("edk").GetInt32(),
				ResistLight = (short)dc.GetProperty("elt").GetInt32(),
				DefaultHitOrigin = new(1.0f, 2.0f, 3.0f),
				CombatPrng = prng,
				OnApplyFreeze = _ => hookFlags |= 1,
				OnApplyShock = () => hookFlags |= 2,
				OnPlayerRecoil = _ => hookFlags |= 4,
			};

			CombatDamageActor attacker = new()
			{
				EntityId = (ushort)dc.GetProperty("atkEid").GetInt32(),
				AttackerMstBonus = (short)dc.GetProperty("atkMst").GetInt32(),
			};

			CombatHitSource src = new() { Origin = new(5.0f, 6.0f, 7.0f) };

			double actual = MagicDamageCalculator.ApplyTechniqueDamage(
				target,
				attacker,
				dc.GetProperty("kind").GetInt32(),
				dc.GetProperty("basePower").GetSingle(),
				src,
				dc.GetProperty("techId").GetInt32(),
				0);

			Assert.Equal(dc.GetProperty("resultDmg").GetDouble(), actual, 4);
			Assert.Equal((short)dc.GetProperty("endHp").GetInt32(), target.CurrentHp);
			Assert.Equal(dc.GetProperty("stateFlags").GetUInt32(), target.StateFlags);
			Assert.Equal(dc.GetProperty("hookFlags").GetInt32(), hookFlags);
			Assert.Equal(dc.GetProperty("popupCount").GetInt32(), popupCount);
			Assert.Equal(dc.GetProperty("popupVal").GetInt32(), popupVal);
		}
	}

	private static void SetPrngWords(PrcCipher prng, uint first, uint second)
	{
		var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		typeof(PrcCipher).GetField("_counter", flags)!.SetValue(prng, 1);
		uint[] values = (uint[])typeof(PrcCipher).GetField("_values", flags)!.GetValue(prng)!;
		values[2] = first;
		values[3] = second;
	}
}
