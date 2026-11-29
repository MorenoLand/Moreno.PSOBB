using System.Text.Json;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 59 wall-slide avoidance &amp; cached sphere sweep
/// (<c>0x00693844..0x00694148</c>, <c>0x007812C8</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch59GoldenTests : IDisposable
{
	public GameplayBatch59GoldenTests() => GroundCollisionTracer.ResetGlobals();

	public void Dispose() => GroundCollisionTracer.ResetGlobals();

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	private static void SetupWallArena()
	{
		const float s2 = 0.7071067690849304f;
		Vector3[] verts =
		[
			new Vector3(0.0f, -5.0f, 10.0f),
			new Vector3(0.0f, 15.0f, 10.0f),
			new Vector3(10.0f, -5.0f, 0.0f),
			new Vector3(-20.0f, -5.0f, 25.0f),
			new Vector3(20.0f, 15.0f, 25.0f),
			new Vector3(20.0f, -5.0f, 25.0f),
		];
		CollisionTriangle[] tris =
		[
			new CollisionTriangle(0, 1, 2, 10400, new Vector3(-s2, 0.0f, -s2), new Vector3(5.0f, 5.0f, 5.0f), 20.0f),
			new CollisionTriangle(3, 4, 5, 10400, new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, 5.0f, 25.0f), 30.0f),
		];
		CollisionSector sector = new()
		{
			Center = default,
			Radius = 80.0f,
			Flags = 10400u,
			Vertices = verts,
			Triangles = tris,
		};
		GroundCollisionTracer.StageSectors = [sector];
	}

	[Fact]
	public void Batch59_WallSlideAndCachedSphereSweep_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("00693900.json"))
		{
			GroundCollisionTracer.ResetGlobals();
			string label = vc.GetProperty("label").GetString()!;
			string mode = vc.GetProperty("mode").GetString()!;

			switch (mode)
			{
				case "vec_helper":
				{
					Vector3 va = ReadVec3(vc.GetProperty("va"));
					Vector3 vb = ReadVec3(vc.GetProperty("vb"));
					Vector3 expected = ReadVec3(vc.GetProperty("out"));
					Vector3 actual = label switch
					{
						"scale_planar" => CombatActorLocomotion.ScalePlanarVectorByLength(vb, vc.GetProperty("scalar").GetSingle()),
						"project_planar" => CombatActorLocomotion.ProjectPlanarDirection(va, vb),
						"slide_along_normal" => CombatActorLocomotion.ProjectSlideAlongNormal(va, vb),
						_ => throw new InvalidOperationException(label),
					};
					AssertVec3Close(label, expected, actual);
					break;
				}
				case "boundary":
				{
					JsonElement anchor = vc.GetProperty("anchorXZ");
					CombatDamageActor actor = new()
					{
						NavigationFlags = vc.GetProperty("navFlags").GetUInt32(),
						BoundaryMinDistanceSquared = vc.GetProperty("minSq").GetSingle(),
						BoundaryAnchor = new Vector3(anchor[0].GetSingle(), 0.0f, anchor[1].GetSingle()),
					};
					bool expected = vc.GetProperty("result").GetBoolean();
					bool actual = CombatActorLocomotion.HasExceededBoundaryDistance(actor, ReadVec3(vc.GetProperty("cand")));
					Assert.Equal(expected, actual);
					break;
				}
				case "wall_slide":
				case "eval":
				{
					SetupWallArena();
					Vector3 pos = ReadVec3(vc.GetProperty("pos"));
					bool valOk = vc.GetProperty("valOk").GetInt32() != 0;
					CombatDamageActor actor = new()
					{
						Position = pos,
						Velocity = ReadVec3(vc.GetProperty("vel")),
						LookaheadTarget = ReadVec3(vc.GetProperty("look")),
						PrimaryColliderFlags = vc.GetProperty("colFlags").GetUInt32(),
						HasNavCollider = true,
						NavColliderRadius = vc.GetProperty("rad").GetSingle(),
						ForwardStepSpeed = vc.GetProperty("stepSpd").GetSingle(),
						NavigationFlags = vc.GetProperty("navFlags").GetUInt32(),
						Yaw = vc.GetProperty("yaw").GetInt32(),
						BoundaryMinDistanceSquared = vc.GetProperty("bndSq").GetSingle(),
						BoundaryAnchor = new Vector3(pos.X, 0.0f, pos.Z),
						OnValidateMovePosition = (_, _) => valOk,
					};

					uint expectedRes = vc.GetProperty("result").GetUInt32();
					if (mode == "wall_slide")
					{
						SphereSweepResult? res = CombatActorLocomotion.ResolveWallSlideAvoidance(actor);
						Assert.Equal(expectedRes != 0, res is not null);
					}
					else
					{
						int status = CombatActorLocomotion.EvaluateMovementStepStatus(actor);
						Assert.Equal((int)expectedRes, status);
					}

					AssertVec3Close(label + ".endPos", ReadVec3(vc.GetProperty("endPos")), actor.Position);
					AssertVec3Close(label + ".endVel", ReadVec3(vc.GetProperty("endVel")), actor.Velocity);
					AssertVec3Close(label + ".endLook", ReadVec3(vc.GetProperty("endLook")), actor.LookaheadTarget);
					break;
				}
				default:
					throw new InvalidOperationException($"Unknown mode '{mode}' in 00693900.json.");
			}
		}
	}

	private static void AssertVec3Close(string context, Vector3 expected, Vector3 actual)
	{
		Assert.True(Math.Abs(expected.X - actual.X) <= 1e-4f, $"{context}.X expected {expected.X}, got {actual.X}");
		Assert.True(Math.Abs(expected.Y - actual.Y) <= 1e-4f, $"{context}.Y expected {expected.Y}, got {actual.Y}");
		Assert.True(Math.Abs(expected.Z - actual.Z) <= 1e-4f, $"{context}.Z expected {expected.Z}, got {actual.Z}");
	}
}
