using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 60 target lock-on cone configuration &amp; evaluation,
/// technique level resolution, weapon targeting rules, operation mode categories, and team affiliation
/// (<c>0x007A19C0</c>, <c>0x007A2B5C</c>, <c>0x005E4BA8</c>, <c>0x006AD17C</c>, <c>0x007B9F34</c>, <c>0x007BA980</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch60GoldenTests : IDisposable
{
	public GameplayBatch60GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		TechniqueStatCalculator.ResetGlobals();
		WeaponTargetingTable.ResetGlobals();
		TargetMarkerRegistry.ResetGlobals();
		GroundCollisionTracer.ResetGlobals();
		SoundSelection.OperationMode = 0;
	}

	private static WeaponTargetingTable BuildTestPmtTable()
	{
		WeaponTargetingRule[] rules = new WeaponTargetingRule[250];
		rules[0] = new(15.0f, 0.0f, 0x2000, 0x2000, 1);
		rules[5] = new(45.0f, 5.0f, 0x1000, 0x2000, 3);
		rules[20] = new(90.0f, 0.0f, 0x800, 0x1000, 1);
		rules[WeaponTargetingTable.BaseRuleCount + 2] = new(120.0f, 10.0f, 0x1800, 0x1800, 4);
		rules[WeaponTargetingTable.BaseRuleCount + 3] = new(140.0f, 12.0f, 0x4000, 0x2000, 5);
		return new WeaponTargetingTable
		{
			Rules = rules,
			Overrides =
			[
				new WeaponTargetingOverride(5, 255, 2, 0),
				new WeaponTargetingOverride(5, 9, 3, 1),
			],
		};
	}

	[Fact]
	public void Batch60_TargetLockConesAndTechniqueLevels_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("007A19C0.json"))
		{
			ResetAll();
			string label = vc.GetProperty("label").GetString()!;
			string mode = vc.GetProperty("mode").GetString()!;

			switch (mode)
			{
				case "opmode":
				{
					SoundSelection.OperationMode = vc.GetProperty("globalMode").GetInt32();
					int arg = vc.GetProperty("arg").GetInt32();
					bool expected = vc.GetProperty("expected").GetBoolean();
					bool actual = vc.GetProperty("fn").GetString() switch
					{
						"0x00807DF8" => PlayerItemHotbar.IsOperationModeCategory6(arg),
						"0x00807DE4" => PlayerItemHotbar.IsCurrentOperationModeCategory6(),
						"0x00807E24" => PlayerItemHotbar.IsOperationModeCategory13(arg),
						"0x00807E10" => PlayerItemHotbar.IsCurrentOperationModeCategory13(),
						_ => throw new InvalidOperationException(label),
					};
					Assert.Equal(expected, actual);
					break;
				}
				case "tech_level":
				{
					short techId = (short)vc.GetProperty("techId").GetInt32();
					PlayerTechniqueLevels levels = new();
					if (techId >= 0)
					{
						levels.LearnedLevels[techId] = (byte)vc.GetProperty("learned").GetInt32();
						levels.ClassMaxLevels[techId] = (byte)vc.GetProperty("classMax").GetInt32();
						levels.BoostedLevels[techId] = (byte)vc.GetProperty("boosted").GetInt32();
					}
					int actual = TechniqueStatCalculator.ResolveEffectiveTechniqueLevel(levels, techId);
					Assert.Equal(vc.GetProperty("expected").GetInt32(), actual);
					break;
				}
				case "pmt":
				{
					WeaponTargetingTable tbl = BuildTestPmtTable();
					bool isNull = vc.GetProperty("isNull").GetBoolean();
					int spec = vc.GetProperty("spec").GetInt32();
					InventoryItemData? weapon = isNull
						? null
						: new InventoryItemData
						{
							SubType = (byte)vc.GetProperty("subType").GetInt32(),
							SubArg = (byte)vc.GetProperty("subArg").GetInt32(),
							GetSpecialRangeFlag = _ => spec,
							GetFallbackTargetingPattern = _ => 20,
						};
					short combo = (short)vc.GetProperty("combo").GetInt32();
					WeaponTargetingRule actual = tbl.LookupRule(2, weapon, combo);
					JsonElement er = vc.GetProperty("rule");
					Assert.Equal(er[0].GetSingle(), actual.Range);
					Assert.Equal(er[1].GetSingle(), actual.Offset);
					Assert.Equal(er[2].GetInt32(), actual.HorizontalAngle);
					Assert.Equal(er[3].GetInt32(), actual.VerticalAngle);
					Assert.Equal(er[4].GetInt32(), actual.MaxTargets);
					break;
				}
				case "rhand":
				{
					EntityColliderState state = new()
					{
						EntryCount = 2,
						RuntimeHandles = [uint.MaxValue, uint.MaxValue],
					};
					EntityColliderSet.ClearRuntimeHandleMaskBit(state, 1, 5);
					Assert.Equal(vc.GetProperty("endMask").GetUInt32(), state.RuntimeHandles[1]);
					break;
				}
				case "team":
				{
					SoundSelection.OperationMode = vc.GetProperty("opmode").GetInt32();
					FieldEntityEntry entity = new((ushort)vc.GetProperty("eid").GetInt32())
					{
						GroupId = (ushort)vc.GetProperty("gid").GetInt32(),
						TeamId = (ushort)vc.GetProperty("tid").GetInt32(),
					};
					Assert.Equal(vc.GetProperty("expected").GetInt32(), FieldEntityRegistry.GetTeamAffiliation(entity));
					break;
				}
				case "configure":
				{
					WeaponTargetingTable.Active = BuildTestPmtTable();
					SoundSelection.OperationMode = 3;
					CombatDamageActor actor = new()
					{
						EntityId = 0x0001,
						Yaw = vc.GetProperty("yaw").GetInt32(),
						DefaultHitOrigin = new Vector3(10.0f, 2.0f, 20.0f),
						ActionState = (short)vc.GetProperty("actState").GetInt32(),
						PvpStatusOverride = vc.GetProperty("pvp").GetInt32(),
					};
					actor.TechniqueLevels.LearnedLevels[0] = 9;
					actor.TechniqueLevels.LearnedLevels[10] = 14;
					actor.TechniqueLevels.LearnedLevels[11] = 12;
					actor.TechniqueLevels.LearnedLevels[14] = 8;
					actor.TechniqueLevels.LearnedLevels[17] = 4;
					actor.EquippedItems[6] = new InventoryItemData { SubType = 5, SubArg = 1 };

					TargetLockConeSlot[] slots = [new TargetLockConeSlot { ActionCategory = 99 }];
					TargetLockCone.ConfigureTargetCone(
						actor,
						slots,
						0,
						(short)vc.GetProperty("cat").GetInt32(),
						(short)vc.GetProperty("sub").GetInt32());

					TargetLockConeSlot s = slots[0];
					JsonElement o = vc.GetProperty("out");
					Assert.Equal((byte)o.GetProperty("cat").GetInt32(), s.ActionCategory);
					Assert.Equal((byte)o.GetProperty("sub").GetInt32(), s.SubActionId);
					Assert.Equal((ushort)o.GetProperty("flags").GetInt32(), s.SlotFlags);
					Assert.Equal(o.GetProperty("maxTargets").GetInt32(), s.MaxTargets);
					Assert.Equal(o.GetProperty("colReq").GetUInt32(), s.ColliderRequiredMask);
					Assert.Equal(o.GetProperty("colEx").GetUInt32(), s.ColliderExcludedMask);
					Assert.Equal(o.GetProperty("entReq").GetUInt32(), s.EntityRequiredFlags);
					Assert.Equal(o.GetProperty("entEx").GetUInt32(), s.EntityExcludedFlags);
					JsonElement orig = o.GetProperty("origin");
					AssertClose(label + ".origin.X", orig[0].GetSingle(), s.Origin.X);
					AssertClose(label + ".origin.Y", orig[1].GetSingle(), s.Origin.Y);
					AssertClose(label + ".origin.Z", orig[2].GetSingle(), s.Origin.Z);
					AssertClose(label + ".outerR", o.GetProperty("outerR").GetSingle(), s.OuterRadius);
					AssertClose(label + ".innerR", o.GetProperty("innerR").GetSingle(), s.InnerRadius);
					AssertClose(label + ".cosH", o.GetProperty("cosH").GetSingle(), s.CosHorizontalAngle);
					AssertClose(label + ".cosV", o.GetProperty("cosV").GetSingle(), s.CosVerticalAngle);
					Assert.Equal(o.GetProperty("hAng").GetInt32(), s.HorizontalAngle);
					Assert.Equal(o.GetProperty("vAng").GetInt32(), s.VerticalAngle);
					break;
				}
				case "eval_cone":
				{
					SoundSelection.OperationMode = 3;
					int battle = vc.GetProperty("battle").GetInt32();
					TechniqueStatCalculator.BattleModeFlag = battle;
					TechniqueStatCalculator.ChallengeRuleStateByte = (byte)battle;
					if (vc.GetProperty("losHit").GetInt32() != 0)
					{
						Vector3[] wallVerts = [new(-10, -5, 5), new(10, 15, 5), new(10, -5, 5)];
						CollisionSector wall = new()
						{
							Center = new Vector3(0, 2, 5),
							Radius = 50.0f,
							Flags = 10400u,
							Vertices = wallVerts,
							Triangles = [new CollisionTriangle(0, 1, 2, 10400, new Vector3(0, 0, -1), new Vector3(0, 2, 5), 30.0f)],
						};
						GroundCollisionTracer.StageSectors = [wall];
					}

					float cos45 = MathF.Cos(MathF.PI / 4.0f);
					TargetLockConeSlot slot = new()
					{
						ActionCategory = 3,
						MaxTargets = 4,
						ColliderRequiredMask = 0x8000u,
						ColliderExcludedMask = 0u,
						EntityRequiredFlags = 0x60000000u,
						EntityExcludedFlags = 264192u,
						Origin = new Vector3(0.0f, 2.0f, 0.0f),
						OuterRadius = 20.0f,
						InnerRadius = vc.GetProperty("innerR").GetSingle(),
						CosHorizontalAngle = cos45,
						CosVerticalAngle = cos45,
						HorizontalAngle = 0x2000,
						VerticalAngle = 0x2000,
					};
					JsonElement cp = vc.GetProperty("candPos");
					Vector3 cPos = new(cp[0].GetSingle(), cp[1].GetSingle(), cp[2].GetSingle());
					FieldEntityEntry cand = new(0x1002)
					{
						GroupId = (ushort)vc.GetProperty("gC").GetInt32(),
						Flags = vc.GetProperty("eFlags").GetUInt32(),
						Position = cPos,
						ColliderState = new EntityColliderState
						{
							EntryCount = 1,
							Entries =
							[
								new EntityColliderEntry
								{
									Field0C = BitConverter.SingleToUInt32Bits(vc.GetProperty("candRad").GetSingle()),
									Field18 = vc.GetProperty("cFlags").GetUInt32(),
									WorldCenter = cPos,
								},
							],
						},
					};
					FieldEntityEntry att = new(0x0001)
					{
						GroupId = (ushort)vc.GetProperty("gA").GetInt32(),
						Position = new Vector3(0.0f, 2.0f, 0.0f),
						RotationY = 0,
						ColliderState = new EntityColliderState
						{
							EntryCount = 1,
							Entries = [new EntityColliderEntry { WorldCenter = new Vector3(0.0f, 2.0f, 0.0f) }],
						},
					};
					NearestTargetProbeHit nearest = new() { ColliderIndex = 0, EntityId = 0xFFFF, DistanceSquared = 100000.0f };

					bool matched = TargetLockCone.EvaluateEntityForTargetCone(slot, cand, att, ref nearest);
					Assert.Equal(vc.GetProperty("matched").GetBoolean(), matched);
					Assert.Equal(vc.GetProperty("candCount").GetInt32(), slot.CandidateCount);
					if (matched)
					{
						JsonElement fc = vc.GetProperty("firstCand");
						Assert.Equal((ushort)fc[0].GetInt32(), slot.Candidates[0].EntityId);
						Assert.Equal((ushort)fc[1].GetInt32(), slot.Candidates[0].ColliderIndex);
						AssertClose(label + ".candDist", fc[2].GetSingle(), slot.Candidates[0].DistanceSquared);
					}
					JsonElement ne = vc.GetProperty("nearest");
					Assert.Equal(ne[0].GetInt32(), nearest.ColliderIndex);
					Assert.Equal((ushort)ne[1].GetInt32(), nearest.EntityId);
					AssertClose(label + ".nearDist", ne[2].GetSingle(), nearest.DistanceSquared);
					break;
				}
				default:
					throw new InvalidOperationException($"Unknown mode '{mode}' in 007A19C0.json.");
			}
		}
	}

	private static void AssertClose(string context, float expected, float actual) =>
		Assert.True(Math.Abs(expected - actual) <= 1e-3f, $"{context} expected {expected}, got {actual}");
}
