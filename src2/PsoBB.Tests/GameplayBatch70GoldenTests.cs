using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Crt;
using PsoBB.Game;
using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scene;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Verifies Batch 70 Partner AI state machine, support triage, combo/technique dispatch, dialogue notifications,
/// and inventory/entity helpers (<c>0x007AEFD4</c>, <c>0x007B00BC..0x007B0FDC</c>, <c>0x007B2764..0x007B34E8</c>,
/// <c>0x00578C74</c>, <c>0x006EA71C</c>, <c>0x0067E408</c>, <c>0x0068FAA8</c>, <c>0x0068DBBC</c>, <c>0x007B4570</c>)
/// against Unicorn golden vectors.
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch70GoldenTests : IDisposable
{
	private const float Tolerance = 1e-4f;

	/// <summary>Resets all shared globals before test execution.</summary>
	public GameplayBatch70GoldenTests() => Dispose();

	/// <summary>Resets all shared registries and globals after each run.</summary>
	public void Dispose()
	{
		PlayerCharacter.ResetGlobals();
		FieldEntityRegistry.Reset();
		InventoryLookup.ResetGlobals();
		TechniqueStatCalculator.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		PartnerBehaviorController.ResetGlobals();
		MapEventStateRegistry.ResetGlobals();
		GroundCollisionTracer.ResetGlobals();
		SoundSelection.OperationMode = 0;
		CrtRandom.Srand(CrtRandom.InitialSeed);
	}

	/// <summary>Verifies all 30 Unicorn golden vectors in <c>007AEFD4.json</c>.</summary>
	[Fact]
	public void PartnerBehaviorController_MatchesUnicornGolden()
	{
		IReadOnlyList<JsonElement> cases = GoldenVectors.Load("007AEFD4.json");
		Assert.Equal(30, cases.Count);

		foreach (JsonElement vc in cases)
		{
			Dispose();
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;

			switch (mode)
			{
				case "live_lookup":
				{
					ushort live96 = (ushort)vc.GetProperty("live96").GetInt32();
					PlayerCharacter slotPlayer = CreatePlayer(1, new Vector3(1.0f, 0.0f, 2.0f), live96: live96);
					PlayerCharacter.Slots[1] = slotPlayer;

					FieldEntityEntry ownerEntry = new(0x0001) { Position = new Vector3(1.0f, 0.0f, 2.0f), LiveStateFlag = live96 };
					FieldEntityEntry enemyEntry = new(0x1002) { Position = new Vector3(5.0f, 0.0f, 6.0f), LiveStateFlag = live96 };
					FieldEntityRegistry.Register(ownerEntry);
					FieldEntityRegistry.Register(enemyEntry);

					bool isLive = FieldEntityRegistry.IsEntityLive(enemyEntry);
					object? found = FieldEntityRegistry.FindLiveById((ushort)vc.GetProperty("entityId").GetInt32());
					Assert.True(vc.GetProperty("isLiveObj").GetBoolean() == isLive, $"{label}.isLiveObj");
					Assert.True(vc.GetProperty("foundNonNull").GetBoolean() == (found is not null), $"{label}.foundNonNull");
					break;
				}
				case "item_use":
				{
					SoundSelection.OperationMode = vc.GetProperty("opMode").GetInt32();
					List<byte[]> sent = [];
					PlayerItemHotbar.BroadcastSink = pkt => sent.Add(pkt.ToArray());

					PlayerCharacter player = CreatePlayer(
						1,
						default,
						hp: (short)vc.GetProperty("hp").GetInt32(),
						tp: (short)vc.GetProperty("tp").GetInt32());
					player.Inventory = CreateConsumableInventory((0x11112222u, 0, 0), (0x33334444u, 1, 0));

					byte subType = (byte)vc.GetProperty("subType").GetInt32();
					int foundId = PlayerItemHotbar.FindItemIdByType(player, 3, subType);
					Assert.Equal(vc.GetProperty("foundItemId").GetInt32(), foundId);

					uint useId = foundId != -1 ? (uint)foundId : 0x11112222u;
					bool usedOk = PlayerItemHotbar.TryUseInventoryItemById(player, useId);
					Assert.Equal(vc.GetProperty("usedOk").GetBoolean(), usedOk);
					Assert.Equal(vc.GetProperty("sentCnt").GetInt32(), sent.Count);
					if (sent.Count > 0)
						Assert.Equal(vc.GetProperty("pktHex").GetString(), Convert.ToHexStringLower(sent[0]));
					break;
				}
				case "begin_frame":
				{
					bool slotPresent = vc.GetProperty("slotPresent").GetBoolean();
					ushort taskFl = (ushort)vc.GetProperty("taskFlags").GetInt32();
					PlayerCharacter ownerChar = CreatePlayer(0, new Vector3(1.0f, 0.0f, 2.0f));
					ownerChar.OwnerTask = new GameTask { Flags = (GameTaskFlags)taskFl };
					PlayerCharacter targetChar = CreatePlayer(1, new Vector3(10.0f, 2.0f, -5.0f));
					if (slotPresent)
						PlayerCharacter.Slots[0] = ownerChar;
					PlayerCharacter.Slots[1] = targetChar;

					FieldEntityEntry ownerEnt = new(0x0000) { Position = new Vector3(1.0f, 0.0f, 2.0f) };
					FieldEntityEntry targetEnt = new(0x0001) { Position = new Vector3(10.0f, 2.0f, -5.0f) };

					PartnerFollowState state = new()
					{
						Initialized = vc.GetProperty("inInit").GetInt32(),
						Owner = new PartnerFollowActor { ClientIndex = 0, Entity = ownerEnt, StateFlags = 0xFFu, AuxiliaryFlags = 0xFFu },
						Target = new PartnerFollowActor { ClientIndex = 1, Entity = targetEnt, StateFlags = 0xAAu, AuxiliaryFlags = 0xBBu },
					};

					PartnerBehaviorController.BeginFrameTick(state);
					bool missing = PartnerBehaviorController.IsActorMissingOrDestroyed(state.Owner);

					Assert.Equal(vc.GetProperty("outInit").GetInt32(), state.Initialized);
					AssertVec3Close(vc.GetProperty("outChase"), state.ChasePosition, $"{label}.chase");
					AssertVec3Close(vc.GetProperty("outDest"), state.Destination, $"{label}.dest");
					Assert.Equal(vc.GetProperty("outOwnerFlags")[0].GetUInt32(), state.Owner.StateFlags);
					Assert.Equal(vc.GetProperty("outOwnerFlags")[1].GetUInt32(), state.Owner.AuxiliaryFlags);
					Assert.Equal(vc.GetProperty("outTargetFlags")[0].GetUInt32(), state.Target.StateFlags);
					Assert.Equal(vc.GetProperty("outTargetFlags")[1].GetUInt32(), state.Target.AuxiliaryFlags);
					Assert.Equal(vc.GetProperty("actorMissing").GetBoolean(), missing);
					break;
				}
				case "tether_and_select":
				{
					Vector3 enemyPos = ReadVec3(vc.GetProperty("enemyPos"));
					FieldEntityEntry ownerEnt = new(0x0000) { Position = default, AimPoint = new Vector3(0.0f, 1.0f, 0.0f), LiveStateFlag = 1 };
					FieldEntityEntry targetEnt = new(0x0001) { Position = new Vector3(3.0f, 0.0f, 0.0f), AimPoint = new Vector3(3.0f, 2.0f, 4.0f), LiveStateFlag = 1 };
					FieldEntityEntry enemyEnt = new(0x1002) { Position = enemyPos, AimPoint = enemyPos, LiveStateFlag = 1 };
					FieldEntityRegistry.Register(ownerEnt);
					FieldEntityRegistry.Register(enemyEnt);

					PartnerFollowState engState = CreateTetherState(vc, ownerEnt, targetEnt);
					bool engRes = PartnerBehaviorController.EvaluateEngagementRange(engState);
					Assert.Equal(vc.GetProperty("engResult").GetBoolean(), engRes);
					Assert.Equal(vc.GetProperty("engNavFlags").GetUInt32(), engState.NavigationFlags);
					Assert.Equal(vc.GetProperty("engThrTick").GetInt32(), engState.ThreatRefreshTick);

					PartnerFollowState selState = CreateTetherState(vc, ownerEnt, targetEnt);
					bool selRes = PartnerBehaviorController.SelectPriorityThreatTarget(selState);
					Assert.Equal(vc.GetProperty("selResult").GetBoolean(), selRes);
					Assert.Equal(vc.GetProperty("selNavFlags").GetUInt32(), selState.NavigationFlags);
					Assert.Equal(vc.GetProperty("selActionId").GetInt32(), selState.ActionId);
					Assert.Equal(vc.GetProperty("selStallTick").GetInt32(), selState.StalledTargetTick);
					Assert.Equal(vc.GetProperty("selTargetEid").GetUInt32(), selState.Owner!.TargetEntityId);
					AssertVec3Close(vc.GetProperty("selAnchor"), selState.AnchorPosition, $"{label}.selAnchor");

					PartnerFollowState stepState = CreateTetherState(vc, ownerEnt, targetEnt);
					PartnerBehaviorController.StepTetherAnchor(stepState);
					AssertVec3Close(vc.GetProperty("steppedAnchor"), stepState.AnchorPosition, $"{label}.steppedAnchor");
					break;
				}
				case "support_need":
				{
					SoundSelection.OperationMode = 3;
					bool hasMate = vc.GetProperty("hasMate").GetBoolean();
					PlayerCharacter owCh = CreatePlayer(0, default, tp: 80, maxTp: 100);
					owCh.CombatStateFlags = 0x1Eu;
					owCh.ActionModeId = 3;
					owCh.TechniqueLevels.LearnedLevels[15] = 4;
					owCh.TechniqueLevels.LearnedLevels[16] = 4;
					if (hasMate)
						owCh.Inventory = CreateConsumableInventory((0x11112222u, 0, 0));

					PartnerFollowState state = new()
					{
						BehaviorMask = vc.GetProperty("behMask").GetUInt32(),
						Owner = new PartnerFollowActor
						{
							ClientIndex = 0,
							StateFlags = vc.GetProperty("owState").GetUInt32(),
							AuxiliaryFlags = vc.GetProperty("owAux").GetUInt32(),
							Entity = new FieldEntityEntry(0x0000),
							Character = owCh,
						},
						Target = new PartnerFollowActor
						{
							ClientIndex = 1,
							StateFlags = vc.GetProperty("tgState").GetUInt32(),
							AuxiliaryFlags = vc.GetProperty("tgAux").GetUInt32(),
							Entity = new FieldEntityEntry(0x0001) { Position = new Vector3(2.0f, 0.0f, 3.0f), AimPoint = new Vector3(2.0f, 1.0f, 3.0f) },
						},
					};

					bool ok = PartnerBehaviorController.EvaluateSupportNeed(state, vc.GetProperty("incTarget").GetInt32());
					Assert.Equal(vc.GetProperty("result").GetBoolean(), ok);
					Assert.Equal(vc.GetProperty("outPendingSupport").GetInt32(), state.PendingSupportAction);
					Assert.Equal(vc.GetProperty("outNavFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outActionId").GetInt32(), state.ActionId);
					Assert.Equal(vc.GetProperty("outOwnerAux").GetUInt32(), state.Owner.AuxiliaryFlags);
					break;
				}
				case "state_machine":
				{
					SoundSelection.OperationMode = vc.GetProperty("opMode").GetInt32();
					CrtRandom.Srand((uint)vc.GetProperty("inSeed").GetInt32());

					PlayerCharacter owCh = CreatePlayer(0, default);
					owCh.CombatStateFlags = 0x1Eu;
					owCh.ActionModeId = 3;
					FieldEntityEntry ownerEnt = new(0x0000) { AimPoint = new Vector3(1.0f, 2.0f, 3.0f) };
					FieldEntityEntry targetEnt = new(0x0001) { Position = new Vector3(5.0f, 0.0f, 5.0f), AimPoint = new Vector3(5.0f, 0.0f, 5.0f) };

					PartnerFollowState state = new()
					{
						CombatEngagementState = vc.GetProperty("inCombatEng").GetInt32(),
						CounterAttackChancePct = (byte)vc.GetProperty("cntPct").GetInt32(),
						NavigationFlags = vc.GetProperty("inNavFlags").GetUInt32(),
						TetherRadius = 15.0f,
						PlanarDistanceSquaredToTarget = 200.0f,
						Owner = new PartnerFollowActor
						{
							ClientIndex = 0,
							StateFlags = vc.GetProperty("owState").GetUInt32(),
							AuxiliaryFlags = vc.GetProperty("owAux").GetUInt32(),
							Entity = ownerEnt,
							Character = owCh,
						},
						Target = new PartnerFollowActor { ClientIndex = 1, Entity = targetEnt },
					};

					PartnerBehaviorController.UpdateBehaviorStateMachine(state);
					Assert.Equal(vc.GetProperty("outCombatEng").GetInt32(), state.CombatEngagementState);
					Assert.Equal(vc.GetProperty("outNavMode").GetInt32(), state.NavigationMode);
					Assert.Equal(vc.GetProperty("outNavFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outCooldown").GetInt32(), state.ActionCooldown);
					AssertVec3Close(vc.GetProperty("outAnchor"), state.AnchorPosition, $"{label}.anchor");
					break;
				}
				case "behavior_exec":
				{
					SoundSelection.OperationMode = 3;
					CrtRandom.Srand(1);
					List<byte[]> sent = [];
					PlayerItemHotbar.BroadcastSink = pkt => sent.Add(pkt.ToArray());

					uint owAux = vc.GetProperty("owAux").GetUInt32();
					PlayerCharacter owCh = CreatePlayer(0, default, hp: 40, tp: 80, live96: 1);
					owCh.CombatStateFlags = 0x1Eu;
					owCh.ActionModeId = 3;
					owCh.TechniqueLevels.LearnedLevels[0] = 4;
					owCh.TechniqueLevels.LearnedLevels[15] = 4;
					if (owAux == 0x20u)
						owCh.Inventory = CreateConsumableInventory((0x55556666u, 0, 0));

					PlayerCharacter tgCh = CreatePlayer(1, new Vector3(2.0f, 0.0f, 0.0f), live96: 1);
					PlayerCharacter.Slots[0] = owCh;
					PlayerCharacter.Slots[1] = tgCh;

					FieldEntityEntry ownerEnt = new(0x0000) { LiveStateFlag = 1 };
					FieldEntityEntry enemyEnt = new(0x1002) { Position = new Vector3(5.0f, 0.0f, 5.0f), LiveStateFlag = 1 };
					FieldEntityRegistry.Register(ownerEnt);
					FieldEntityRegistry.Register(enemyEnt);

					string kind = vc.GetProperty("kind").GetString()!;
					PartnerFollowState state = new()
					{
						NavigationMode = vc.GetProperty("navMode").GetInt32(),
						PendingSupportAction = (short)vc.GetProperty("suppKind").GetInt32(),
						ComboStep = (short)vc.GetProperty("inCombo").GetInt32(),
						BehaviorMask = vc.GetProperty("behMask").GetUInt32(),
						TechCastChancePct = (byte)vc.GetProperty("techPct").GetInt32(),
						NavigationFlags = kind == "support" ? 0x200u : 0u,
						ActivationRadiusOffset = 5.0f,
						Destination = new Vector3(10.0f, 0.0f, 0.0f),
						Owner = new PartnerFollowActor
						{
							ClientIndex = 0,
							AuxiliaryFlags = owAux,
							TargetEntityId = 0x1002u,
							TargetSlotFlags = 0x1002u,
							TargetColliderIndex = 1u,
							Entity = ownerEnt,
							Character = owCh,
						},
						Target = new PartnerFollowActor { ClientIndex = 1, Entity = new FieldEntityEntry(0x0001) { Position = new Vector3(2.0f, 0.0f, 0.0f) }, Character = tgCh },
					};

					int suppK = vc.GetProperty("suppKind").GetInt32();
					if (kind == "support")
						PartnerBehaviorController.ExecuteSupportAction(state, suppK);
					else if (kind == "combo")
						PartnerBehaviorController.AdvanceComboAttack(state);
					else if (kind == "combat")
						PartnerBehaviorController.ExecuteCombatAttackOrTech(state);
					else
						PartnerBehaviorController.DispatchCurrentBehavior(state);

					Assert.Equal(vc.GetProperty("sentCount").GetInt32(), sent.Count);
					if (sent.Count > 0)
						Assert.Equal(vc.GetProperty("pktHex").GetString(), Convert.ToHexStringLower(sent[0]));
					Assert.Equal(vc.GetProperty("outActionId").GetInt32(), state.ActionId);
					Assert.Equal(vc.GetProperty("outCombo").GetInt32(), state.ComboStep);
					Assert.Equal(vc.GetProperty("outNavFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outLockFlag").GetInt32(), owCh.ComboLockFlag);
					Assert.Equal((ushort)vc.GetProperty("outLockEid").GetInt32(), owCh.ComboTargetEntityId);
					Assert.Equal((ushort)vc.GetProperty("outLockCol").GetInt32(), owCh.ComboTargetColliderIndex);
					break;
				}
				case "speech_and_tick":
				{
					SoundSelection.OperationMode = 3;
					int bubbles = 0;
					PartnerBehaviorController.DialogueBubbleHandler = (_, _, _) => bubbles++;
					PartnerBehaviorController.DialogueOverrides.EntityIds[1, 1] = 0x0001;
					PartnerBehaviorController.DialogueOverrides.Messages[1, 1] = "Hi";

					PlayerCharacter owSpeechCh = CreatePlayer(0, default, mapId: 0);
					PlayerCharacter tgSpeechCh = CreatePlayer(1, new Vector3(5.0f, 0.0f, 0.0f), mapId: 0);
					PlayerCharacter.Slots[0] = owSpeechCh;
					PlayerCharacter.Slots[1] = tgSpeechCh;

					PartnerFollowState speechState = new()
					{
						ActionId = 1,
						ActionTimer = 400,
						NavigationFlags = 4u,
						Owner = new PartnerFollowActor { ClientIndex = 0, Entity = new FieldEntityEntry(0x0001) },
						Target = new PartnerFollowActor { ClientIndex = 1, Entity = new FieldEntityEntry(0x0002) },
					};
					PartnerBehaviorController.ProcessActionDialogueSpeech(speechState);

					Assert.Equal(vc.GetProperty("speechBubbleCnt").GetInt32(), bubbles);
					Assert.Equal(vc.GetProperty("speechOutActionId").GetInt32(), speechState.ActionId);
					Assert.Equal(vc.GetProperty("speechOutNavFlags").GetUInt32(), speechState.NavigationFlags);

					Dispose();
					SoundSelection.OperationMode = 3;
					List<byte[]> tickPackets = [];
					PlayerItemHotbar.BroadcastSink = pkt => tickPackets.Add(pkt.ToArray());

					PlayerCharacter owTickCh = CreatePlayer(0, default, live96: 1);
					owTickCh.CombatStateFlags = 0x1Eu;
					owTickCh.ActionModeId = 3;
					PlayerCharacter tgTickCh = CreatePlayer(1, new Vector3(25.0f, 0.0f, 0.0f), live96: 1);
					tgTickCh.CombatStateFlags = 0x1Eu;
					tgTickCh.ActionModeId = 3;
					PlayerCharacter.Slots[0] = owTickCh;
					PlayerCharacter.Slots[1] = tgTickCh;

					FieldEntityEntry owTickEnt = new(0x0000) { LiveStateFlag = 1 };
					FieldEntityEntry tgTickEnt = new(0x0001) { Position = new Vector3(25.0f, 0.0f, 0.0f), AimPoint = new Vector3(25.0f, 0.0f, 0.0f), LiveStateFlag = 1 };
					FieldEntityEntry probeEnt = new(0x0003)
					{
						ColliderState = new EntityColliderState { EntryCount = 1, Entries = [new EntityColliderEntry { Field18 = 0x0007u }] },
					};
					FieldEntityRegistry.Register(owTickEnt);
					FieldEntityRegistry.Register(tgTickEnt);

					PartnerFollowState tickState = new()
					{
						ActionId = 0,
						Initialized = 0,
						ActivationRadiusOffset = 5.0f,
						TetherRadius = 15.0f,
						Owner = new PartnerFollowActor { ClientIndex = 0, Entity = owTickEnt, ProbeEntity = probeEnt },
						Target = new PartnerFollowActor { ClientIndex = 1, Entity = tgTickEnt },
					};

					PartnerBehaviorController.Tick(tickState);
					Assert.Equal(vc.GetProperty("tickOutInit").GetInt32(), tickState.Initialized);
					Assert.Equal(vc.GetProperty("tickOutNavMode").GetInt32(), tickState.NavigationMode);
					AssertVec3Close(vc.GetProperty("tickOutDest"), tickState.Destination, $"{label}.tickDest");
					Assert.Equal(vc.GetProperty("tickSubcmdCnt").GetInt32(), tickPackets.Count);
					if (tickPackets.Count > 0)
						Assert.Equal(vc.GetProperty("tickSubcmdHex").GetString(), Convert.ToHexStringLower(tickPackets[0]));
					break;
				}
				default:
					Assert.Fail($"Unknown mode: {mode}");
					break;
			}
		}
	}

	private static PlayerCharacter CreatePlayer(
		int slot,
		Vector3 pos,
		short hp = 100,
		short maxHp = 100,
		short tp = 80,
		short maxTp = 100,
		ushort live96 = 1,
		int mapId = 0)
	{
		PlayerCharacter ch = PlayerCharacter.Create(slot, pos, 0, PlayerAnimationSet.Empty);
		ch.CurrentHp = hp;
		ch.MaxHp = maxHp;
		ch.CurrentTp = tp;
		ch.MaxTp = maxTp;
		ch.LiveStateFlag = live96;
		ch.MapId = mapId;
		return ch;
	}

	private static InventoryContainer CreateConsumableInventory(params (uint Id, byte SubType, byte SubArg)[] entries)
	{
		InventoryContainer inv = new();
		foreach ((uint id, byte subT, byte subA) in entries)
		{
			inv.TaskRoot.Add(new InventoryItemNode
			{
				Payload = new InventoryItemData { ItemId = id, Category = 3, SubType = subT, SubArg = subA },
			});
		}
		return inv;
	}

	private static PartnerFollowState CreateTetherState(JsonElement vc, FieldEntityEntry ownerEnt, FieldEntityEntry targetEnt) =>
		new()
		{
			BehaviorMask = vc.GetProperty("behMask").GetUInt32(),
			HasPriorityTarget = vc.GetProperty("hasPri").GetInt32(),
			TetherRadius = vc.GetProperty("tether").GetSingle(),
			MaxChaseRadius = vc.GetProperty("maxChase").GetSingle(),
			PlanarDistanceSquaredToTarget = vc.GetProperty("distTarget").GetSingle(),
			PlanarDistanceSquaredToOwner = vc.GetProperty("distOwner").GetSingle(),
			ThreatRefreshTick = (short)vc.GetProperty("thrTick").GetInt32(),
			StalledTargetTick = (short)vc.GetProperty("stallTick").GetInt32(),
			AnchorPosition = new Vector3(10.0f, 0.0f, 0.0f),
			Owner = CreateTetherActor(ownerEnt),
			Target = new PartnerFollowActor { ClientIndex = 1, Entity = targetEnt },
		};

	private static PartnerFollowActor CreateTetherActor(FieldEntityEntry ownerEnt)
	{
		PartnerFollowActor actor = new()
		{
			ClientIndex = 0,
			StateFlags = 2u,
			Entity = ownerEnt,
		};
		actor.Threats.Count = 3;
		actor.Threats.Entries[0] = new PartnerThreatEntry { EntityId = 0x1002, ColliderIndex = 1, DistanceSquared = 144.0f };
		actor.Threats.Entries[1] = new PartnerThreatEntry { EntityId = 0x1003, ColliderIndex = 0, DistanceSquared = 200.0f };
		actor.Threats.Entries[2] = new PartnerThreatEntry { EntityId = 0x1004, ColliderIndex = 0, DistanceSquared = 300.0f };
		return actor;
	}

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	private static void AssertVec3Close(JsonElement expectedArr, Vector3 actual, string label)
	{
		Vector3 expected = ReadVec3(expectedArr);
		Assert.True(MathF.Abs(expected.X - actual.X) <= Tolerance, $"{label}.X: expected {expected.X}, actual {actual.X}");
		Assert.True(MathF.Abs(expected.Y - actual.Y) <= Tolerance, $"{label}.Y: expected {expected.Y}, actual {actual.Y}");
		Assert.True(MathF.Abs(expected.Z - actual.Z) <= Tolerance, $"{label}.Z: expected {expected.Z}, actual {actual.Z}");
	}
}
