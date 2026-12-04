using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 49 Technique stat/boost/cost/range routines (<c>0x006DED21</c> family).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch49GoldenTests : IDisposable
{
	public GameplayBatch49GoldenTests()
	{
		PlayerCharacter.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
	}

	public void Dispose()
	{
		PlayerCharacter.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
	}

	[Fact]
	public void Batch49_TechniqueStatsAndBoostHelpers_MatchUnicornGolden()
	{
		JsonElement root = GoldenVectors.Load("006DED21.json")[0];

		foreach (JsonElement fc in root.GetProperty("flagCases").EnumerateArray())
			Assert.Equal(fc.GetProperty("res").GetUInt32(), TechniqueStatCalculator.ValidateBinaryFlag((byte)fc.GetProperty("val").GetInt32()));

		foreach (JsonElement cc in root.GetProperty("clampCases").EnumerateArray())
			Assert.Equal(cc.GetProperty("res").GetInt32(), TechniqueStatCalculator.ClampNonNegative(cc.GetProperty("val").GetInt32()));

		foreach (JsonElement cb in root.GetProperty("classBoostCases").EnumerateArray())
		{
			sbyte cls = unchecked((sbyte)cb.GetProperty("clsId").GetInt32());
			short tid = (short)cb.GetProperty("techId").GetInt32();
			Assert.Equal(cb.GetProperty("boost").GetSingle(), TechniqueStatCalculator.GetClassBaseTechniqueBoost(cls, tid), 5);
		}

		foreach (JsonElement calc in root.GetProperty("calcCases").EnumerateArray())
		{
			PlayerCharacter.ResetGlobals();
			TechniqueStatCalculator.ResetGlobals();

			sbyte cls = unchecked((sbyte)calc.GetProperty("clsId").GetInt32());
			PlayerCharacter player = PlayerCharacter.Create(0, default, 0, PlayerAnimationSet.Empty);
			player.ClassId = cls;
			PlayerCharacter.Slots[0] = player;

			TechniqueStatCalculator.BattleModeFlag = calc.GetProperty("battleMode").GetInt32();
			TechniqueStatCalculator.ChallengeRuleStateByte = (byte)calc.GetProperty("ruleByte").GetInt32();

			foreach (JsonElement boostEntry in calc.GetProperty("boosts").EnumerateArray())
			{
				ushort pslot = (ushort)boostEntry[0].GetInt32();
				int sidx = boostEntry[1].GetInt32();
				short btid = (short)boostEntry[2].GetInt32();
				ushort mask = (ushort)boostEntry[3].GetInt32();
				float bval = boostEntry[4].GetSingle();
				TechniqueStatCalculator.SetEquipmentBoost(pslot, sidx, new TechniqueBoostSlot(btid, mask, bval));
			}

			int techId = calc.GetProperty("techId").GetInt32();
			int level = calc.GetProperty("level").GetInt32();
			ushort slot = (ushort)calc.GetProperty("slot").GetInt32();

			TechniqueStatBlock actual = TechniqueStatCalculator.CalculateStats(techId, level, slot);
			Assert.Equal(calc.GetProperty("range").GetSingle(), actual.Range, 3);
			Assert.Equal(calc.GetProperty("radius").GetSingle(), actual.Radius, 3);
			Assert.Equal(calc.GetProperty("power").GetSingle(), actual.Power, 3);
			Assert.Equal(calc.GetProperty("aux").GetSingle(), actual.AuxParam, 3);
			Assert.Equal((short)calc.GetProperty("tpCost").GetInt32(), actual.TpCost);
			Assert.Equal((short)calc.GetProperty("castFrames").GetInt32(), actual.CastFrames);
			Assert.Equal((short)calc.GetProperty("secondary").GetInt32(), actual.SecondaryValue);
			Assert.Equal((short)calc.GetProperty("element").GetInt32(), actual.ElementType);
			Assert.Equal(calc.GetProperty("angle").GetInt32(), actual.Angle);
			Assert.Equal(calc.GetProperty("spreadAngle").GetInt32(), actual.SpreadAngle);
			Assert.Equal((short)calc.GetProperty("recovery").GetInt32(), actual.RecoveryFrames);
			Assert.Equal((byte)calc.GetProperty("multiTarget").GetInt32(), actual.MultiTargetFlag);
			Assert.Equal((byte)calc.GetProperty("tpGrowth").GetInt32(), actual.TpGrowthPercent);
		}

		foreach (JsonElement ef in root.GetProperty("effPowerCases").EnumerateArray())
		{
			PlayerCharacter.ResetGlobals();
			TechniqueStatCalculator.ResetGlobals();
			TechniqueStatCalculator.BattleModeFlag = ef.GetProperty("battleMode").GetInt32();
			TechniqueStatCalculator.ChallengeRuleStateByte = (byte)ef.GetProperty("ruleByte").GetInt32();

			double actualPower = TechniqueStatCalculator.GetEffectivePower(
				(uint)ef.GetProperty("techId").GetInt32(),
				ef.GetProperty("level").GetInt32());
			Assert.Equal(ef.GetProperty("power").GetSingle(), (float)actualPower, 2);
		}

		TechniqueStatCalculator.EquipmentBoosts[0, 0] = new TechniqueBoostSlot(5, 1, 2.0f);
		TechniqueStatCalculator.SecondaryBoosts[0, 0] = new TechniqueBoostSlot(5, 1, 2.0f);
		TechniqueStatCalculator.ResetBoostTables();
		JsonElement scalars = root.GetProperty("resetScalars");
		Assert.Equal(scalars[0].GetSingle(), TechniqueStatCalculator.Scalar6640, 3);
		Assert.Equal(scalars[1].GetSingle(), TechniqueStatCalculator.Scalar6644, 5);
		Assert.Equal(scalars[2].GetSingle(), TechniqueStatCalculator.Scalar6648, 5);
		Assert.Equal(scalars[3].GetSingle(), TechniqueStatCalculator.Scalar664C, 5);
		Assert.Equal(TechniqueBoostSlot.Empty, TechniqueStatCalculator.EquipmentBoosts[0, 0]);
		Assert.Equal(TechniqueBoostSlot.Empty, TechniqueStatCalculator.SecondaryBoosts[0, 0]);

		foreach (JsonElement hc in root.GetProperty("helperCases").EnumerateArray())
		{
			PlayerCharacter.ResetGlobals();
			TechniqueStatCalculator.ResetGlobals();
			PlayerCharacter player = PlayerCharacter.Create(0, default, 0, PlayerAnimationSet.Empty);
			player.ClassId = unchecked((sbyte)hc.GetProperty("clsId").GetInt32());
			PlayerCharacter.Slots[0] = player;

			foreach (JsonElement boostEntry in hc.GetProperty("boosts").EnumerateArray())
			{
				TechniqueStatCalculator.SetEquipmentBoost(
					(ushort)boostEntry[0].GetInt32(),
					boostEntry[1].GetInt32(),
					new TechniqueBoostSlot((short)boostEntry[2].GetInt32(), (ushort)boostEntry[3].GetInt32(), boostEntry[4].GetSingle()));
			}

			int tid = hc.GetProperty("techId").GetInt32();
			uint lvl = (uint)hc.GetProperty("level").GetInt32();
			ushort pslot = (ushort)hc.GetProperty("slot").GetInt32();
			Assert.Equal(hc.GetProperty("totalBoost").GetSingle(), (float)TechniqueStatCalculator.GetTotalPowerBoost(tid, pslot), 4);
			Assert.Equal(hc.GetProperty("flagMask").GetInt32(), TechniqueStatCalculator.GetTechniqueFlagMask(tid, pslot));
			Assert.Equal(hc.GetProperty("tier").GetInt32(), TechniqueStatCalculator.GetBoostTier(tid, lvl, pslot));
		}

		TechniqueStatCalculator.ResetGlobals();
		JsonElement setSlot = root.GetProperty("setSlotCheck");
		TechniqueStatCalculator.SetEquipmentBoost(2, 5, new TechniqueBoostSlot(9, 0x1234, 0.75f));
		TechniqueBoostSlot stored = TechniqueStatCalculator.EquipmentBoosts[2, 5];
		Assert.Equal((short)setSlot.GetProperty("techId").GetInt32(), stored.TechniqueId);
		Assert.Equal((ushort)setSlot.GetProperty("mask").GetInt32(), stored.FlagsMask);
		Assert.Equal(setSlot.GetProperty("boost").GetSingle(), stored.PowerBoost, 5);
	}
}
