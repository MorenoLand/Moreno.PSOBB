using System.Text.Json;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 61 <see cref="StageCellVisibility"/> PVS portal, frustum cone,
/// depth clip, and distance helpers (<c>0x0078EA2C..0x00809098</c>, <c>0x0083A0DC</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch61GoldenTests : IDisposable
{
	private readonly FieldCameraController? _savedCam = FieldCameraController.Current;
	private readonly int _savedEp2 = ChallengeModeManager.EpisodeModeFlag;

	public GameplayBatch61GoldenTests() => ResetAll();

	public void Dispose()
	{
		ResetAll();
		FieldCameraController.Current = _savedCam;
		ChallengeModeManager.EpisodeModeFlag = _savedEp2;
	}

	private static void ResetAll()
	{
		StageCellVisibility.ResetGlobals();
		FieldCameraController.ResetGlobals();
		FieldCameraController.Current = null;
		ChallengeModeManager.EpisodeModeFlag = 0;
	}

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	private static (StageVisibilityTable pvs, StagePortalTable portals, StageGeometryInstanceRef[] statRefs, StageGeometryInstanceRef[] animRefs) BuildScene(
		Vector3 eye,
		uint subcullFlag)
	{
		FieldCameraController.Current = new FieldCameraController
		{
			Eye = eye,
			YawAngle = 0,
			FieldOfView = 0x2000,
		};

		StageGeometryNode n0 = new() { Bounds = new StageGeometryBounds { Radius = 5.0f }, Position = new Vector3(0.0f, 0.0f, -50.0f) };
		StageGeometryNode n1 = new() { Bounds = new StageGeometryBounds { Radius = 3.0f }, Position = new Vector3(0.0f, 0.0f, -800.0f) };
		StageGeometryInstanceRef[] statRefs = [new() { Node = n0 }, new() { Node = n1 }];
		StageGeometryInstanceRef[] animRefs = [new() { Node = n1 }];

		StageVisibilityTable pvs = new()
		{
			MaxViewDistance = 500.0f,
			Cells =
			[
				new StageVisibilityCell
				{
					CellId = 10,
					Center = default,
					Radius = 30.0f,
					StaticInstances = statRefs,
					AnimatedInstances = animRefs,
					Flags = 0x80000u | subcullFlag,
				},
				new StageVisibilityCell { CellId = -1, Center = new Vector3(0.0f, 0.0f, -80.0f), Radius = 10.0f },
				new StageVisibilityCell { CellId = -2, Center = new Vector3(0.0f, 0.0f, 120.0f), Radius = 10.0f },
				new StageVisibilityCell { CellId = 20, Center = new Vector3(0.0f, 0.0f, -150.0f), Radius = 15.0f },
			],
		};
		StagePortalTable portals = new()
		{
			Entries = [new PortalVisibilityEntry(10, [20])],
		};
		return (pvs, portals, statRefs, animRefs);
	}

	[Fact]
	public void Batch61_StageVisibilityAndDistanceHelpers_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("008086A8.json"))
		{
			ResetAll();
			string label = vc.GetProperty("label").GetString()!;
			string mode = vc.GetProperty("mode").GetString()!;

			switch (mode)
			{
				case "dist":
				{
					Vector3 p1 = ReadVec3(vc.GetProperty("p1"));
					Vector3 p2 = ReadVec3(vc.GetProperty("p2"));
					AssertClose(label + ".d3", vc.GetProperty("dist3d").GetDouble(), StageCellVisibility.DistanceSquared3D(p1, p2));
					AssertClose(label + ".dxz", vc.GetProperty("distXz").GetDouble(), StageCellVisibility.PlanarDistanceSquaredXZ(p1, p2));
					double lineDist = StageCellVisibility.DistancePointToLine(p1, default, new Vector3(0.0f, 0.0f, 1.0f), out Vector3 closest);
					AssertClose(label + ".dline", vc.GetProperty("distLine").GetDouble(), lineDist);
					Vector3 expClosest = ReadVec3(vc.GetProperty("closest"));
					AssertClose(label + ".cx", expClosest.X, closest.X);
					AssertClose(label + ".cy", expClosest.Y, closest.Y);
					AssertClose(label + ".cz", expClosest.Z, closest.Z);
					break;
				}
				case "depth_clip":
				{
					bool actual = StageCellVisibility.IsPointWithinDepthClip(
						ReadVec3(vc.GetProperty("pt")),
						10000.0f,
						Matrix4x4.Identity);
					Assert.Equal(vc.GetProperty("expected").GetBoolean(), actual);
					break;
				}
				case "frustum_edge":
				{
					FieldCameraController.Current = new FieldCameraController();
					bool actual = StageCellVisibility.IsSphereNearFrustumEdge(
						ReadVec3(vc.GetProperty("sph")),
						ReadVec3(vc.GetProperty("toS")),
						ReadVec3(vc.GetProperty("edgeD")),
						vc.GetProperty("rad").GetSingle());
					Assert.Equal(vc.GetProperty("expected").GetBoolean(), actual);
					break;
				}
				case "cull_pass":
				{
					Vector3 eye = ReadVec3(vc.GetProperty("camEye"));
					uint subcull = vc.GetProperty("subcull").GetUInt32();
					(StageVisibilityTable pvs, StagePortalTable portals, var statRefs, var animRefs) = BuildScene(eye, subcull);
					StageCellVisibility.ActivePvsTable = pvs;
					StageCellVisibility.ActivePortalTable = portals;
					StageCellVisibility.DepthBiasPadding = 50.0f;
					ChallengeModeManager.EpisodeModeFlag = vc.GetProperty("ep2").GetInt32();

					StageVisibilityState state = new();
					Matrix4x4 view = Matrix4x4.Identity;
					switch (vc.GetProperty("fn").GetString()!)
					{
						case "0x008086A8":
							StageCellVisibility.EvaluatePortalVisibility(state, in view);
							break;
						case "0x00807F8C":
							StageCellVisibility.EvaluateFrustumAndDepthCells(state, in view);
							break;
						case "0x00809098":
							StageCellVisibility.EvaluateAllCellsFallback(state, in view);
							break;
						default:
							throw new InvalidOperationException(label);
					}

					Assert.Equal(vc.GetProperty("visCount").GetInt32(), state.VisibleCellCount);
					JsonElement cflags = vc.GetProperty("cellFlags");
					for (int i = 0; i < 4; i++)
						Assert.Equal(cflags[i].GetUInt32(), pvs.Cells[i].Flags);

					JsonElement sflags = vc.GetProperty("statFlags");
					Assert.Equal(sflags[0].GetUInt32(), statRefs[0].Flags);
					Assert.Equal(sflags[1].GetUInt32(), statRefs[1].Flags);
					Assert.Equal(vc.GetProperty("animFlags").GetUInt32(), animRefs[0].Flags);
					break;
				}
				default:
					throw new InvalidOperationException($"Unknown mode '{mode}' in 008086A8.json.");
			}
		}
	}

	private static void AssertClose(string context, double expected, double actual) =>
		Assert.True(Math.Abs(expected - actual) <= 1e-4, $"{context} expected {expected}, got {actual}");
}
