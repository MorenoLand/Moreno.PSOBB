using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Player;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 65 action-palette cone rebuilding, per-frame target-lock
/// orchestration, and player action/technique predicates (<c>0x007A1548</c>, <c>0x007A1728</c>,
/// <c>0x006946A8</c>, <c>0x00688B34..0x0069A0C4</c>, <c>0x005E9534</c>, <c>0x006AD158</c>, <c>0x00807D8C</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch65GoldenTests : IDisposable
{
	public GameplayBatch65GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		PlayerCharacter.ResetGlobals();
		GameState.Reset();
		TechniqueStatCalculator.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		WeaponTargetingTable.ResetGlobals();
		FieldCameraController.CutsceneCameraActive = 0;
		SoundSelection.OperationMode = 0;
	}

	private static void InstallTestPmtTable()
	{
		WeaponTargetingRule[] rules = new WeaponTargetingRule[250];
		rules[0] = new(15.0f, 0.0f, 0x2000, 0x2000, 1);
		rules[5] = new(45.0f, 5.0f, 0x1000, 0x2000, 3);
		WeaponTargetingTable.Active = new WeaponTargetingTable
		{
			Rules = rules,
			Overrides = [new WeaponTargetingOverride(5, 255, 2, 0)],
		};
	}

	private static PlayerCharacter CreatePlayer(int slot = 0) =>
		PlayerCharacter.Create(slot, default, 0, new PlayerAnimationSet());

	[Fact]
	public void Batch65_ActionPaletteAndTargetCones_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("007A1548.json"))
		{
			ResetAll();
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;

			switch (mode)
			{
				case "eval_ban":
					SoundSelection.OperationMode = vc.GetProperty("opMode").GetInt32();
					int battle = vc.GetProperty("battle").GetInt32();
					TechniqueStatCalculator.BattleModeFlag = battle;
					TechniqueStatCalculator.ChallengeRuleStateByte = (byte)battle;
					PlayerItemHotbar.LobbyModeEnableFlag = vc.GetProperty("lobby").GetInt32();
					PlayerItemHotbar.LocalMultiplayerFlag = vc.GetProperty("localMulti").GetInt32();
					PlayerCharacter banPlayer = CreatePlayer();
					banPlayer.StatusFlags = vc.GetProperty("initStatus").GetUInt32();
					bool allowed = banPlayer.EvaluateLockBanState();
					Assert.True(vc.GetProperty("allowed").GetBoolean() == allowed, $"{label}.allowed");
					Assert.True(vc.GetProperty("outStatus").GetUInt32() == banPlayer.StatusFlags, $"{label}.outStatus");
					break;

				case "predicate":
					SoundSelection.OperationMode = 3;
					PlayerItemHotbar.LobbyModeEnableFlag = vc.GetProperty("lobby").GetInt32();
					PlayerItemHotbar.LocalMultiplayerFlag = vc.GetProperty("localMulti").GetInt32();
					PlayerCharacter pp = CreatePlayer();
					pp.ActionId = (short)vc.GetProperty("actionId").GetInt32();
					pp.StatusFlags = vc.GetProperty("statusFlags").GetUInt32();
					pp.EffectFlags = vc.GetProperty("effectFlags").GetUInt32();
					pp.CombatStateFlags = vc.GetProperty("combatFlags").GetUInt32();
					pp.CurrentTp = (short)vc.GetProperty("tp").GetInt32();
					pp.ActionModeId = 3;
					pp.AndroidTrapState = vc.GetProperty("trapState").GetInt32();
					pp.ColliderMaskFlags = vc.GetProperty("colMask").GetUInt32();
					pp.TargetLockBank = new PlayerTargetLockBank { BankFlags = vc.GetProperty("bankFlags").GetUInt32() };
					int arg = vc.GetProperty("arg").GetInt32();
					if (vc.GetProperty("hasWeapon").GetBoolean())
					{
						pp.EquippedItems[6] = new InventoryItemData
						{
							SubType = 5,
							EquipmentFlags = vc.GetProperty("weaponFlags").GetUInt32(),
							WeaponSoundCategory = vc.GetProperty("weaponSound").GetByte(),
						};
					}

					string kind = vc.GetProperty("kind").GetString()!;
					bool actualPred;
					if (kind == "action")
					{
						actualPred = pp.CanExecutePaletteAction(arg);
					}
					else
					{
						pp.TechniqueLevels.LearnedLevels[arg] = vc.GetProperty("techLevel").GetByte();
						actualPred = pp.CanUsePaletteTechnique(arg);
					}

					Assert.True(vc.GetProperty("expected").GetBoolean() == actualPred, $"{label}.expected");
					break;

				case "cone_orchestrator":
					InstallTestPmtTable();
					SoundSelection.OperationMode = vc.GetProperty("opMode").GetInt32();
					FieldCameraController.CutsceneCameraActive = vc.GetProperty("cutscene").GetInt32();
					GameState.CurrentScene = vc.GetProperty("scene").GetUInt32();

					PlayerCharacter cp = CreatePlayer();
					cp.StatusFlags = vc.GetProperty("statusFlags").GetUInt32();
					cp.CombatStateFlags = 0x43001Eu;
					cp.CurrentTp = 100;
					cp.ActionModeId = 3;
					cp.TechniqueLevels.LearnedLevels[10] = 5;
					cp.PaletteControlFlags = vc.GetProperty("paletteCtrl").GetUInt32();
					cp.AlternatePalette.PageSelector = vc.GetProperty("altSelector").GetInt32();
					cp.AlternatePalette.BackEntries[0] = new(3, 10, 0);
					cp.AlternatePalette.BackEntries[1] = new(2, 0, 0);
					cp.AlternatePalette.BackEntries[2] = new(5, 4, 0);
					cp.AlternatePalette.BackEntries[3] = new(4, 9, 0);
					cp.AlternatePalette.BackEntries[4] = new(1, 0, 0);
					cp.AlternatePalette.BackEntries[5] = new(3, 0, 0);
					cp.EquippedItems[6] = new InventoryItemData
					{
						SubType = 5,
						EquipmentFlags = 0x400000u,
					};

					(short Priority, short SlotIndex)[] pairs = new (short, short)[6];
					PlayerTargetLockBank bank = new()
					{
						BankFlags = vc.GetProperty("bankFlags").GetUInt32(),
						PlayerSlot = 0,
						PriorityPairCount = 6,
						PriorityPairs = pairs,
						PrimaryActionCategory = 2,
						PrimarySubActionId = 5,
						PrimaryEntityId = 0x1234,
						PrimaryColliderIndex = 3,
						PreviousEntityId = 0,
						PreviousColliderIndex = 0,
						PreviousLockWord = 0x2222,
						CurrentLockWord = 0x3333,
						CurrentLockDistanceSquared = 55.0f,
						DefaultCategory = vc.GetProperty("defaultCategory").GetByte(),
						DefaultSubAction = vc.GetProperty("defaultSub").GetByte(),
						DefaultConeFlags = vc.GetProperty("defaultFlags").GetUInt16(),
					};
					for (int s = 0; s < PlayerTargetLockBank.SlotCount; s++)
						bank.Slots[s].SlotFlags = 1;

					cp.TargetLockBank = bank;
					PlayerCharacter.Slots[0] = cp;

					if (vc.GetProperty("useUpdate").GetBoolean())
					{
						PlayerTargetLockController controller = new() { PlayerSlot = 0 };
						TargetLockCone.UpdatePlayerTargetLockCones(controller);
					}
					else
					{
						TargetLockCone.RebuildActionPaletteCones(bank);
					}

					JsonElement expectedSlots = vc.GetProperty("slots");
					for (int s = 0; s < 6; s++)
					{
						JsonElement es = expectedSlots[s];
						TargetLockConeSlot actualSlot = bank.Slots[s];
						Assert.True(es.GetProperty("cat").GetByte() == actualSlot.ActionCategory, $"{label}.slot[{s}].cat");
						Assert.True(es.GetProperty("sub").GetByte() == actualSlot.SubActionId, $"{label}.slot[{s}].sub");
						Assert.True(es.GetProperty("flags").GetUInt16() == actualSlot.SlotFlags, $"{label}.slot[{s}].flags");
						Assert.True(es.GetProperty("maxTargets").GetInt32() == actualSlot.MaxTargets, $"{label}.slot[{s}].maxTargets");
						Assert.True(MathF.Abs(es.GetProperty("outerRadius").GetSingle() - actualSlot.OuterRadius) < 1e-4f, $"{label}.slot[{s}].outerRadius");
					}

					JsonElement expectedPairs = vc.GetProperty("pairs");
					for (int s = 0; s < 6; s++)
					{
						Assert.True(expectedPairs[s][0].GetInt16() == pairs[s].Priority, $"{label}.pair[{s}].pri");
						Assert.True(expectedPairs[s][1].GetInt16() == pairs[s].SlotIndex, $"{label}.pair[{s}].idx");
					}

					Assert.True(vc.GetProperty("prevEntity").GetUInt16() == bank.PreviousEntityId, $"{label}.prevEntity");
					Assert.True(vc.GetProperty("prevCol").GetUInt16() == bank.PreviousColliderIndex, $"{label}.prevCol");
					Assert.True(vc.GetProperty("primEntity").GetUInt16() == bank.PrimaryEntityId, $"{label}.primEntity");
					Assert.True(MathF.Abs(vc.GetProperty("currLockDist").GetSingle() - bank.CurrentLockDistanceSquared) < 1e-4f, $"{label}.currLockDist");
					break;

				default:
					throw new InvalidOperationException($"Unknown mode {mode}");
			}
		}
	}
}
