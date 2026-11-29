using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Game.Tasks;
using PsoBB.Mathematics;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Verifies Batch 69 NPC/partner combat sensor, threat scanning, health/damage monitoring,
/// and action subcommand dispatch (<c>0x007AF1A8..0x007AFCA8</c>, <c>0x007ADA38</c>, <c>0x007B4420</c>,
/// <c>0x007B298C..0x007B2BC0</c>) against Unicorn golden vectors.
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch69GoldenTests : IDisposable
{
	private const float Tolerance = 1e-4f;

	/// <summary>Resets static world registries and dispatch delegates before running tests.</summary>
	public GameplayBatch69GoldenTests() => Dispose();

	/// <summary>Resets static world registries and dispatch delegates between tests.</summary>
	public void Dispose()
	{
		PlayerCharacter.ResetGlobals();
		FieldEntityRegistry.Reset();
		TechniqueStatCalculator.ResetGlobals();
		PlayerItemHotbar.ResetGlobals();
		SoundSelection.OperationMode = 0;
	}

	/// <summary>Verifies all 27 Unicorn golden vectors for <see cref="PartnerCombatSensor"/>.</summary>
	[Fact]
	public void PartnerCombatSensor_MatchesUnicornGolden()
	{
		IReadOnlyList<JsonElement> cases = GoldenVectors.Load("007AF1A8.json");
		Assert.Equal(27, cases.Count);

		foreach (JsonElement vc in cases)
		{
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;
			FieldEntityRegistry.Reset();
			TechniqueStatCalculator.ResetGlobals();
			PlayerItemHotbar.ResetGlobals();
			SoundSelection.OperationMode = 3;

			switch (mode)
			{
				case "targetable":
				{
					FieldEntityEntry? ent = vc.GetProperty("isNull").GetBoolean()
						? null
						: new FieldEntityEntry(0x1001)
						{
							Flags = vc.GetProperty("entityFlags").GetUInt32(),
							Target = new GameTask { Flags = (GameTaskFlags)vc.GetProperty("taskFlags").GetInt32() },
						};
					Assert.Equal(vc.GetProperty("expected").GetBoolean(), PartnerCombatSensor.IsTargetableEnemyCollider(ent));
					break;
				}
				case "movement_flag":
				{
					PartnerFollowActor actor = new()
					{
						Entity = new FieldEntityEntry(1)
						{
							Position = ReadVec3(vc.GetProperty("pos")),
							PreviousPosition = ReadVec3(vc.GetProperty("prevPos")),
						},
					};
					bool moved = PartnerCombatSensor.UpdateActorMovementFlag(actor);
					Assert.Equal(vc.GetProperty("moved").GetBoolean(), moved);
					Assert.Equal(vc.GetProperty("outStateFlags").GetUInt32(), actor.StateFlags);
					break;
				}
				case "health_status":
				{
					PartnerFollowActor actor = new()
					{
						StateFlags = vc.GetProperty("inStateFlags").GetUInt32(),
						AuxiliaryFlags = vc.GetProperty("inAuxFlags").GetUInt32(),
						Character = CreateTestCharacter(
							effectFlags: vc.GetProperty("effectFlags").GetUInt32(),
							hp: (short)vc.GetProperty("hp").GetInt32(),
							maxHp: (short)vc.GetProperty("maxHp").GetInt32(),
							tp: (short)vc.GetProperty("tp").GetInt32(),
							maxTp: (short)vc.GetProperty("maxTp").GetInt32()),
					};
					bool alerted = PartnerCombatSensor.MonitorActorHealthAndStatus(actor);
					Assert.Equal(vc.GetProperty("alerted").GetBoolean(), alerted);
					Assert.Equal(vc.GetProperty("outStateFlags").GetUInt32(), actor.StateFlags);
					Assert.Equal(vc.GetProperty("outAuxFlags").GetUInt32(), actor.AuxiliaryFlags);
					break;
				}
				case "hp_drop":
				{
					PartnerFollowActor actor = new()
					{
						PreviousHp = (short)vc.GetProperty("prevHp").GetInt32(),
						Character = CreateTestCharacter(
							hp: (short)vc.GetProperty("curHp").GetInt32(),
							maxHp: (short)vc.GetProperty("maxHp").GetInt32()),
					};
					bool changed = PartnerCombatSensor.MonitorHpDamageDrop(actor);
					Assert.Equal(vc.GetProperty("changed").GetBoolean(), changed);
					Assert.Equal(vc.GetProperty("outPrevHp").GetInt32(), actor.PreviousHp);
					Assert.Equal(vc.GetProperty("outAuxFlags").GetUInt32(), actor.AuxiliaryFlags);
					break;
				}
				case "sort_threats":
				{
					JsonElement inp = vc.GetProperty("input");
					PartnerThreatEntry[] arr = new PartnerThreatEntry[inp.GetArrayLength()];
					for (int i = 0; i < arr.Length; i++)
					{
						arr[i] = new PartnerThreatEntry
						{
							EntityId = (ushort)inp[i][0].GetInt32(),
							ColliderIndex = inp[i][1].GetInt32(),
							DistanceSquared = inp[i][2].GetSingle(),
						};
					}
					PartnerCombatSensor.SortEnemyThreatEntries(arr, 0, arr.Length - 1);
					JsonElement exp = vc.GetProperty("expected");
					for (int i = 0; i < arr.Length; i++)
					{
						Assert.Equal(exp[i][0].GetInt32(), arr[i].EntityId);
						Assert.Equal(exp[i][1].GetInt32(), arr[i].ColliderIndex);
						AssertClose(exp[i][2].GetSingle(), arr[i].DistanceSquared, $"{label}[{i}]");
					}
					break;
				}
				case "scan_threats":
				{
					PartnerFollowActor actor = SeedScanWorld();
					bool allFound = PartnerCombatSensor.DetectHostileInRange(actor, 20.0f);
					Assert.Equal(vc.GetProperty("allFound").GetBoolean(), allFound);
					Assert.Equal(vc.GetProperty("allStateFlags").GetUInt32(), actor.StateFlags);
					AssertThreats(vc.GetProperty("allHits"), actor.Threats, label + ".all");

					actor.StateFlags = 0;
					bool oneFound = PartnerCombatSensor.DetectHostileNearTarget(actor, 20.0f, 0x1002);
					Assert.Equal(vc.GetProperty("oneFound").GetBoolean(), oneFound);
					Assert.Equal(vc.GetProperty("oneStateFlags").GetUInt32(), actor.StateFlags);
					AssertThreats(vc.GetProperty("oneHits"), actor.Threats, label + ".one");
					break;
				}
				case "owner_protection":
				{
					SeedScanWorld();
					FieldEntityEntry targetEnt = new(0x0002)
					{
						Position = new Vector3(2.0f, 0.0f, 0.0f),
						PreviousPosition = default,
					};
					PartnerFollowState state = new()
					{
						ActionId = 5,
						Owner = new PartnerFollowActor { Entity = FieldEntityRegistry.Entities[0] },
						Target = new PartnerFollowActor
						{
							Entity = targetEnt,
							Character = CreateTestCharacter(
								effectFlags: 0x01u,
								hp: 20,
								maxHp: 100,
								tp: 10,
								maxTp: 100),
						},
					};
					PartnerCombatSensor.UpdateOwnerProtectionAndCombat(state);
					Assert.Equal(vc.GetProperty("outActionId").GetInt32(), state.ActionId);
					Assert.Equal(vc.GetProperty("outFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outRecoveryTick").GetInt32(), state.RecoveryTick);
					Assert.Equal(vc.GetProperty("outPriorityTick").GetInt32(), state.PriorityTick);
					Assert.Equal(vc.GetProperty("outTargetStateFlags").GetUInt32(), state.Target!.StateFlags);
					Assert.Equal(vc.GetProperty("outTargetAuxFlags").GetUInt32(), state.Target.AuxiliaryFlags);
					break;
				}
				case "target_tracking":
				{
					FieldEntityEntry ownerEnt = new(0x0001)
					{
						Position = default,
						PreviousPosition = default,
						Target = new GameTask(),
					};
					FieldEntityEntry targetEnt = new(0x0002)
					{
						Position = new Vector3(3.0f, 0.0f, 4.0f),
						Target = new GameTask(),
					};
					FieldEntityEntry probeEnt = new(0x0003)
					{
						ColliderState = new EntityColliderState
						{
							EntryCount = 1,
							Entries = [new EntityColliderEntry { Field18 = 0x0007u, WorldCenter = default }],
						},
					};
					FieldEntityEntry enemy = new(0x1002)
					{
						Flags = 0x20000000u,
						Position = new Vector3(5.0f, 0.0f, 0.0f),
						Target = new GameTask(),
						ColliderState = new EntityColliderState
						{
							EntryCount = 1,
							Entries = [new EntityColliderEntry { Field18 = 0x8007u, WorldCenter = new Vector3(5.0f, 0.0f, 0.0f) }],
						},
					};
					FieldEntityEntry obj = new(0x4001)
					{
						Flags = 0x40000000u,
						RotationY = 0x2000,
						Position = new Vector3(1.0f, 0.0f, 0.0f),
						Target = new GameTask(),
						ColliderState = new EntityColliderState
						{
							EntryCount = 1,
							Entries = [new EntityColliderEntry { Field18 = 0x8007u, WorldCenter = new Vector3(1.0f, 0.0f, 0.0f), Field28 = 0x3F800000u }],
						},
					};
					FieldEntityRegistry.Register(ownerEnt);
					FieldEntityRegistry.Register(enemy);
					FieldEntityRegistry.Register(obj);

					PartnerFollowState state = new()
					{
						ScanRange = 25.0f,
						NavigationMode = 1,
						AnchorPosition = new Vector3(0.0f, 0.0f, 10.0f),
						Owner = new PartnerFollowActor
						{
							PreviousHp = 100,
							ClientIndex = 1,
							Entity = ownerEnt,
							ProbeEntity = probeEnt,
							Character = CreateTestCharacter(
								hp: 60,
								maxHp: 100,
								tp: 80,
								maxTp: 100),
						},
						Target = new PartnerFollowActor
						{
							ClientIndex = 0x1002,
							Entity = targetEnt,
						},
					};

					PartnerCombatSensor.UpdateTargetTrackingAndLock(state);
					Assert.Equal(vc.GetProperty("outActionId").GetInt32(), state.ActionId);
					AssertClose(vc.GetProperty("outDistToTarget").GetSingle(), state.PlanarDistanceSquaredToTarget, label + ".distSq");
					Assert.Equal(vc.GetProperty("outNavFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outStreak").GetInt32(), state.BlockedStreak);
					Assert.Equal(vc.GetProperty("outOwnerFlags").GetUInt32(), state.Owner!.StateFlags);
					Assert.Equal(vc.GetProperty("outOwnerAuxFlags").GetUInt32(), state.Owner.AuxiliaryFlags);
					Assert.Equal(vc.GetProperty("outHeadingY").GetInt32(), state.Owner.HeadingY);
					Assert.Equal(vc.GetProperty("outObstacleRotY").GetInt32(), state.Owner.MatchedObstacleRotationY);
					break;
				}
				case "subcommand":
				{
					byte[]? captured = null;
					int count = 0;
					PlayerItemHotbar.LocalSubcommandHandler = pkt =>
					{
						captured = pkt.ToArray();
						count++;
					};

					TechniqueStatCalculator.ResetGlobals();
					SoundSelection.OperationMode = 3;

					int techId = vc.GetProperty("techId").GetInt32();
					PlayerCharacter ch = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
					ch.EffectFlags = vc.GetProperty("effFlags").GetUInt32();
					ch.CombatStateFlags = vc.GetProperty("combatFlags").GetUInt32();
					ch.ActionModeId = 3;
					ch.CurrentHp = 100;
					ch.MaxHp = 100;
					ch.CurrentTp = 80;
					ch.MaxTp = 100;
					ch.TechniqueLevels.LearnedLevels[techId] = 4;

					PartnerFollowState state = new()
					{
						Destination = new Vector3(12.5f, 1.0f, -7.25f),
						Owner = new PartnerFollowActor
						{
							ClientIndex = 3,
							TargetEntityId = 0x1005,
							TargetColliderIndex = 2,
							Character = ch,
						},
						Target = new PartnerFollowActor { ClientIndex = 1 },
					};

					string kind = vc.GetProperty("kind").GetString()!;
					if (kind == "follow")
						PartnerCombatSensor.DispatchFollowSubcommand(state);
					else if (kind == "arrive")
						PartnerCombatSensor.DispatchArriveSubcommand(state);
					else
						PartnerCombatSensor.CastPartnerTechnique(state, techId);

					Assert.Equal(vc.GetProperty("dispatchedCount").GetInt32(), count);
					if (count > 0)
					{
						Assert.NotNull(captured);
						Assert.Equal(vc.GetProperty("packetHex").GetString(), Convert.ToHexStringLower(captured!));
					}
					Assert.Equal(vc.GetProperty("outActionId").GetInt32(), state.ActionId);
					Assert.Equal(vc.GetProperty("outNavFlags").GetUInt32(), state.NavigationFlags);
					break;
				}
				default:
					Assert.Fail($"Unknown vector mode: {mode}");
					break;
			}
		}
	}

	private static PartnerFollowActor SeedScanWorld()
	{
		FieldEntityEntry ownerEnt = new(0x0001) { Position = default, Target = new GameTask() };
		FieldEntityEntry enm0 = new(0x1002)
		{
			Flags = 0x20000000u,
			Position = new Vector3(10.0f, 0.0f, 0.0f),
			Target = new GameTask(),
			ColliderState = new EntityColliderState
			{
				EntryCount = 2,
				Entries =
				[
					new EntityColliderEntry { Field18 = 0x8000u, WorldCenter = new Vector3(10.0f, 0.0f, 0.0f) },
					new EntityColliderEntry { Field18 = 0x0001u, WorldCenter = new Vector3(2.0f, 0.0f, 0.0f) },
				],
			},
		};
		FieldEntityEntry enm1 = new(0x1001)
		{
			Flags = 0x20000000u,
			Position = new Vector3(4.0f, 0.0f, 0.0f),
			Target = new GameTask(),
			ColliderState = new EntityColliderState
			{
				EntryCount = 1,
				Entries = [new EntityColliderEntry { Field18 = 0x8000u, WorldCenter = new Vector3(4.0f, 0.0f, 0.0f) }],
			},
		};
		FieldEntityEntry obj0 = new(0x4001)
		{
			Flags = 0x40000000u,
			Position = new Vector3(1.0f, 0.0f, 0.0f),
			Target = new GameTask(),
			ColliderState = new EntityColliderState
			{
				EntryCount = 1,
				Entries = [new EntityColliderEntry { Field18 = 0x8000u, WorldCenter = new Vector3(1.0f, 0.0f, 0.0f) }],
			},
		};
		FieldEntityRegistry.Register(ownerEnt);
		FieldEntityRegistry.Register(enm0);
		FieldEntityRegistry.Register(enm1);
		FieldEntityRegistry.Register(obj0);
		return new PartnerFollowActor { Entity = ownerEnt };
	}

	private static void AssertThreats(JsonElement expected, PartnerThreatList actual, string label)
	{
		Assert.Equal(expected.GetArrayLength(), actual.Count);
		for (int i = 0; i < expected.GetArrayLength(); i++)
		{
			Assert.Equal(expected[i][0].GetInt32(), actual.Entries[i].EntityId);
			Assert.Equal(expected[i][1].GetInt32(), actual.Entries[i].ColliderIndex);
			AssertClose(expected[i][2].GetSingle(), actual.Entries[i].DistanceSquared, $"{label}[{i}]");
		}
	}

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	private static PlayerCharacter CreateTestCharacter(
		uint effectFlags = 0,
		short hp = 100,
		short maxHp = 100,
		short tp = 80,
		short maxTp = 100)
	{
		PlayerCharacter ch = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());
		ch.EffectFlags = effectFlags;
		ch.CurrentHp = hp;
		ch.MaxHp = maxHp;
		ch.CurrentTp = tp;
		ch.MaxTp = maxTp;
		return ch;
	}

	private static void AssertClose(float expected, float actual, string label) =>
		Assert.True(MathF.Abs(expected - actual) <= Tolerance, $"{label}: expected {expected}, actual {actual}");
}
