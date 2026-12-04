using System.Text.Json;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Verifies Batch 68 NPC/partner follow navigator functions (<c>0x007B1134..0x007B267C</c>)
/// against Unicorn golden execution vectors.
/// </summary>
public sealed class GameplayBatch68GoldenTests : IDisposable
{
	private const float Tolerance = 1e-4f;

	/// <summary>Resets ground collision sectors after each test.</summary>
	public void Dispose() => GroundCollisionTracer.ResetGlobals();

	/// <summary>Verifies every branch of <see cref="PartnerFollowNavigator"/> against Unicorn vectors.</summary>
	[Fact]
	public void PartnerFollowNavigator_MatchesUnicornGolden()
	{
		IReadOnlyList<JsonElement> cases = GoldenVectors.Load("007B1134.json");
		Assert.Equal(22, cases.Count);

		foreach (JsonElement vc in cases)
		{
			string mode = vc.GetProperty("mode").GetString()!;
			string label = vc.GetProperty("label").GetString()!;
			GroundCollisionTracer.ResetGlobals();

			switch (mode)
			{
				case "activation_range":
				{
					PartnerFollowState state = new()
					{
						NavigationFlags = vc.GetProperty("navFlags").GetUInt32(),
						ActivationRadiusOffset = vc.GetProperty("radOff").GetSingle(),
						AnchorPosition = ReadVec3(vc.GetProperty("anchor")),
						Owner = new PartnerFollowActor { Entity = new FieldEntityEntry(1) { Position = ReadVec3(vc.GetProperty("ownerPos")) } },
					};
					bool result = PartnerFollowNavigator.ShouldFollowAnchor(state);
					Assert.Equal(vc.GetProperty("result").GetBoolean(), result);
					Assert.Equal(vc.GetProperty("outFlags").GetUInt32(), state.NavigationFlags);
					AssertClose(vc.GetProperty("outDistSq").GetSingle(), state.PlanarDistanceSquaredToOwner, label);
					break;
				}
				case "ray_and_stepback":
				{
					ConfigureWall(vc.GetProperty("hasWall").GetBoolean());
					Vector3 start = ReadVec3(vc.GetProperty("start"));
					Vector3 end = ReadVec3(vc.GetProperty("end"));
					Vector3 hitPoint = default;
					Vector3 hitNormal = default;
					bool rayHit = PartnerFollowNavigator.TryTraceSightRay(start, end, ref hitPoint, ref hitNormal);
					Assert.Equal(vc.GetProperty("rayHit").GetBoolean(), rayHit);
					AssertVec3(vc.GetProperty("hitPoint"), hitPoint, label + ".hitPoint");
					AssertVec3(vc.GetProperty("hitNormal"), hitNormal, label + ".hitNormal");

					Vector3 safePoint = default;
					bool sbHit = PartnerFollowNavigator.TryStepBackFromObstacle(start, end, ref safePoint);
					Assert.Equal(vc.GetProperty("stepBackHit").GetBoolean(), sbHit);
					AssertVec3(vc.GetProperty("safePoint"), safePoint, label + ".safePoint");
					break;
				}
				case "flank_point":
				{
					ConfigureWall(vc.GetProperty("hasWall").GetBoolean());
					PartnerFollowState state = new()
					{
						AnchorPosition = ReadVec3(vc.GetProperty("anchor")),
						Owner = new PartnerFollowActor { Entity = new FieldEntityEntry(1) { AimPoint = ReadVec3(vc.GetProperty("ownerAim")) } },
						Target = new PartnerFollowActor { Entity = new FieldEntityEntry(2) { AimPoint = ReadVec3(vc.GetProperty("targetAim")) } },
					};
					Vector3 waypoint = default;
					Vector3 clearPoint = default;
					bool clear = PartnerFollowNavigator.TryFindClearFlankPoint(
						state,
						ReadVec3(vc.GetProperty("start")),
						ReadVec3(vc.GetProperty("end")),
						ReadVec3(vc.GetProperty("normal")),
						ref waypoint,
						ref clearPoint);
					Assert.Equal(vc.GetProperty("clear").GetBoolean(), clear);
					AssertVec3(vc.GetProperty("waypoint"), waypoint, label + ".waypoint");
					AssertVec3(vc.GetProperty("clearPoint"), clearPoint, label + ".clearPoint");
					break;
				}
				case "perpendicular":
				{
					PartnerFollowState state = new() { BlockedStreak = (sbyte)vc.GetProperty("streak").GetInt32() };
					Vector3 res = PartnerFollowNavigator.ComputePerpendicularOffset(
						state,
						ReadVec3(vc.GetProperty("origin")),
						ReadVec3(vc.GetProperty("target")),
						ReadVec3(vc.GetProperty("normal")));
					AssertVec3(vc.GetProperty("result"), res, label);
					break;
				}
				case "select_ray":
				{
					PartnerFollowNavigator.SelectBestAvoidanceRay(
						ReadVec3(vc.GetProperty("a1")),
						ReadVec3(vc.GetProperty("a2")),
						ReadVec3(vc.GetProperty("b1")),
						ReadVec3(vc.GetProperty("b2")),
						ReadVec3(vc.GetProperty("probe")),
						out Vector3 dir,
						out float clearance);
					AssertVec3(vc.GetProperty("dir"), dir, label + ".dir");
					AssertClose(vc.GetProperty("clearance").GetSingle(), clearance, label + ".clearance");
					break;
				}
				case "unstick":
				{
					ConfigureWall(vc.GetProperty("hasWall").GetBoolean());
					Vector3 center = ReadVec3(vc.GetProperty("center"));
					PartnerFollowState state = new()
					{
						BlockedStreak = (sbyte)vc.GetProperty("streak").GetInt32(),
						AnchorPosition = ReadVec3(vc.GetProperty("anchor")),
						Owner = new PartnerFollowActor
						{
							UnstickProbeMode = vc.GetProperty("probeMode").GetInt32(),
							RotationY = vc.GetProperty("rotY").GetInt32(),
							UnstickBoxHalfWidth = vc.GetProperty("hw").GetSingle(),
							UnstickBoxHalfDepth = vc.GetProperty("hd").GetSingle(),
							UnstickBoxCenter = center,
							Entity = new FieldEntityEntry(1)
							{
								Position = ReadVec3(vc.GetProperty("ownerPos")),
								AimPoint = ReadVec3(vc.GetProperty("ownerAim")),
							},
						},
						Target = new PartnerFollowActor
						{
							Entity = new FieldEntityEntry(2) { Position = ReadVec3(vc.GetProperty("targetPos")) },
						},
					};
					Vector3 res = PartnerFollowNavigator.ComputeUnstickWaypoint(state);
					AssertVec3(vc.GetProperty("result"), res, label);
					break;
				}
				case "stuck_state":
				{
					PartnerFollowState state = new()
					{
						Destination = ReadVec3(vc.GetProperty("dest")),
						ChasePosition = ReadVec3(vc.GetProperty("chase")),
						BlockedStreak = (sbyte)vc.GetProperty("inStreak").GetInt32(),
						ActionId = vc.GetProperty("inActionId").GetInt32(),
						MoveTimer = (short)vc.GetProperty("inMoveTimer").GetInt32(),
						ActionTimer = (short)vc.GetProperty("inActTimer").GetInt32(),
						NavigationFlags = vc.GetProperty("inFlags").GetUInt32(),
					};
					bool ok = PartnerFollowNavigator.UpdateStuckActionState(state);
					Assert.Equal(vc.GetProperty("result").GetBoolean(), ok);
					Assert.Equal(vc.GetProperty("outActionId").GetInt32(), state.ActionId);
					Assert.Equal(vc.GetProperty("outActTimer").GetInt32(), state.ActionTimer);
					Assert.Equal(vc.GetProperty("outMoveTimer").GetInt32(), state.MoveTimer);
					Assert.Equal(vc.GetProperty("outFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outStreak").GetInt32(), state.BlockedStreak);
					break;
				}
				case "full_update":
				{
					ConfigureWall(vc.GetProperty("hasWall").GetBoolean());
					PartnerFollowState state = new()
					{
						NavigationFlags = vc.GetProperty("inNavFlags").GetUInt32(),
						NavigationMode = vc.GetProperty("inNavMode").GetInt32(),
						ActivationRadiusOffset = vc.GetProperty("radOff").GetSingle(),
						BlockedStreak = (sbyte)vc.GetProperty("inStreak").GetInt32(),
						PreviousStreak = (sbyte)vc.GetProperty("inPrevStreak").GetInt32(),
						AnchorPosition = ReadVec3(vc.GetProperty("inAnchor")),
						Owner = new PartnerFollowActor
						{
							StateFlags = vc.GetProperty("ownerFlags").GetUInt32(),
							UnstickProbeMode = 0,
							UnstickBoxHalfWidth = 10.0f,
							UnstickBoxHalfDepth = 10.0f,
							FlankReferencePoint = ReadVec3(vc.GetProperty("flankRef")),
							Entity = new FieldEntityEntry(1)
							{
								Position = ReadVec3(vc.GetProperty("ownerPos")),
								AimPoint = ReadVec3(vc.GetProperty("ownerAim")),
							},
						},
						Target = new PartnerFollowActor
						{
							Entity = new FieldEntityEntry(2)
							{
								Position = ReadVec3(vc.GetProperty("targetPos")),
								AimPoint = ReadVec3(vc.GetProperty("targetAim")),
							},
						},
					};
					bool res = PartnerFollowNavigator.UpdateNavigation(state);
					Assert.Equal(vc.GetProperty("result").GetBoolean(), res);
					Assert.Equal(vc.GetProperty("outNavMode").GetInt32(), state.NavigationMode);
					Assert.Equal(vc.GetProperty("outNavFlags").GetUInt32(), state.NavigationFlags);
					Assert.Equal(vc.GetProperty("outBypassTicks").GetInt32(), state.ObstacleBypassTicks);
					AssertVec3(vc.GetProperty("outTangent"), state.ObstacleTangent, label + ".tangent");
					AssertVec3(vc.GetProperty("outWaypoint"), state.Waypoint, label + ".waypoint");
					AssertVec3(vc.GetProperty("outDest"), state.Destination, label + ".dest");
					AssertVec3(vc.GetProperty("outChase"), state.ChasePosition, label + ".chase");
					AssertVec3(vc.GetProperty("outAnchor"), state.AnchorPosition, label + ".anchor");
					break;
				}
				default:
					Assert.Fail($"Unknown vector mode: {mode}");
					break;
			}
		}
	}

	private static void ConfigureWall(bool hasWall)
	{
		if (!hasWall)
		{
			GroundCollisionTracer.StageSectors = null;
			return;
		}

		Vector3[] verts =
		[
			new(-50.0f, -10.0f, 0.0f), new(50.0f, -10.0f, 0.0f), new(50.0f, 30.0f, 0.0f),
			new(-50.0f, -10.0f, 0.0f), new(50.0f, 30.0f, 0.0f), new(-50.0f, 30.0f, 0.0f),
		];
		CollisionSector sector = new()
		{
			Center = new Vector3(0.0f, 10.0f, 0.0f),
			Radius = 80.0f,
			Flags = 0x2100u,
			Vertices = verts,
			Triangles =
			[
				new CollisionTriangle(0, 1, 2, 0x0100, new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, 10.0f, 0.0f), 70.0f),
				new CollisionTriangle(3, 4, 5, 0x0100, new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, 10.0f, 0.0f), 70.0f),
			],
		};
		GroundCollisionTracer.StageSectors = [sector, null];
	}

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	private static void AssertClose(float expected, float actual, string label) =>
		Assert.True(MathF.Abs(expected - actual) <= Tolerance, $"{label}: expected {expected}, actual {actual}");

	private static void AssertVec3(JsonElement expectedArr, Vector3 actual, string label)
	{
		Vector3 expected = ReadVec3(expectedArr);
		AssertClose(expected.X, actual.X, label + ".X");
		AssertClose(expected.Y, actual.Y, label + ".Y");
		AssertClose(expected.Z, actual.Z, label + ".Z");
	}
}
