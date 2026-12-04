using System.Text.Json;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Net;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 58 <see cref="EntityColliderSet"/> spatial sweeps,
/// push-out resolution (<c>0x007B65B4..0x007B9788</c>), and <see cref="Angle.SignedDifference"/> (<c>0x007A900C</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch58GoldenTests : IDisposable
{
	private readonly int _savedLobbyFlag = GamePacketHandlers.LobbyMenuUseDeclaredCount;

	public GameplayBatch58GoldenTests() => ResetAll();

	public void Dispose()
	{
		ResetAll();
		GamePacketHandlers.LobbyMenuUseDeclaredCount = _savedLobbyFlag;
	}

	private static void ResetAll()
	{
		FieldEntityRegistry.Reset();
		Array.Clear(FieldEntityRegistry.HitEntities);
		Array.Clear(FieldEntityRegistry.HitPairs);
		FieldEntityRegistry.HitPairCount = 0;
		GroundCollisionTracer.ResetGlobals();
		GamePacketHandlers.LobbyMenuUseDeclaredCount = 1;
	}

	private static Vector3 ReadVec3(JsonElement arr) =>
		new(arr[0].GetSingle(), arr[1].GetSingle(), arr[2].GetSingle());

	private static EntityColliderEntry MakeEntry(float f0c, float f10, uint f14, uint f18, Vector3 localCenter = default) => new()
	{
		LocalCenter = localCenter,
		Field0C = BitConverter.SingleToUInt32Bits(f0c),
		Field10 = BitConverter.SingleToUInt32Bits(f10),
		Field14 = f14,
		Field18 = f18,
	};

	private static FieldEntityEntry MakeActor(ushort entityId, ushort groupId, Vector3 pos, Vector3 prevPos, int rotY, EntityColliderEntry entry) => new(entityId)
	{
		GroupId = groupId,
		Position = pos,
		PreviousPosition = prevPos,
		RotationY = rotY,
		ColliderState = new EntityColliderState
		{
			Position = pos,
			RotationY = rotY,
			Entries = [entry],
			EntryCount = 1,
		},
	};

	private static void SetupFlatFloorSector(float planeY)
	{
		Vector3 center = new(0.0f, planeY, 0.0f);
		CollisionSector sector = new()
		{
			Center = center,
			Radius = 5000.0f,
			Flags = 0x55u,
			Vertices =
			[
				new Vector3(-1000.0f, planeY, -1000.0f),
				new Vector3(-1000.0f, planeY, 3000.0f),
				new Vector3(3000.0f, planeY, -1000.0f),
			],
			Triangles =
			[
				new CollisionTriangle(0, 1, 2, 0x55, new Vector3(0.0f, 1.0f, 0.0f), center, 5000.0f),
			],
		};
		GroundCollisionTracer.StageSectors = [sector];
	}

	[Fact]
	public void Batch58_EntityColliderSweepsAndPushOut_MatchUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("007B8D90.json"))
		{
			ResetAll();
			string label = vc.GetProperty("label").GetString()!;
			string mode = vc.GetProperty("mode").GetString()!;

			switch (mode)
			{
				case "signed_delta":
				{
					short target = unchecked((short)vc.GetProperty("target").GetInt32());
					short current = unchecked((short)vc.GetProperty("current").GetInt32());
					int expected = vc.GetProperty("expected").GetInt32();
					Assert.Equal(expected, Angle.SignedDifference(target, current));
					break;
				}
				case "pair_check":
				{
					FieldEntityEntry a = MakeActor(0x0001, 1, default, default, 0, MakeEntry(3.0f, 0.0f, 0u, 7u));
					FieldEntityEntry b = MakeActor(0x1001, 1, new Vector3(4.0f, 0.0f, 0.0f), new Vector3(4.0f, 0.0f, 0.0f), 0, MakeEntry(3.0f, 0.0f, 0u, 7u));
					float limit = vc.GetProperty("limit").GetSingle();
					string fn = vc.GetProperty("fn").GetString()!;
					EntityColliderEntry? hit = fn == "0x007B65B4"
						? EntityColliderSet.CheckEntityCollisionWithinDistanceSquared(a, b, limit)
						: EntityColliderSet.CheckEntityCollisionWithinRadius(a, b, limit);

					int expectedHit = vc.GetProperty("hit").GetInt32();
					Assert.Equal(expectedHit != 0, hit is not null);
					Assert.Equal(vc.GetProperty("bField18").GetUInt32(), b.ColliderState!.Entries![0].Field18);
					Assert.Equal(vc.GetProperty("hitEntity0").GetBoolean(), ReferenceEquals(FieldEntityRegistry.HitEntities[0], b));
					break;
				}
				case "scan_radius":
				{
					FieldEntityEntry a = MakeActor(0x1001, 1, default, default, 0, MakeEntry(3.0f, 0.0f, 0u, 7u));
					FieldEntityEntry b = MakeActor(0x0001, 1, new Vector3(4.0f, 0.0f, 0.0f), new Vector3(4.0f, 0.0f, 0.0f), 0, MakeEntry(3.0f, 0.0f, 0u, 7u));
					FieldEntityRegistry.Register(b);

					EntityColliderSet.ScanNpcCollisionsWithinRadius(a, 10.0f);
					Assert.Equal(vc.GetProperty("aField18").GetUInt32(), a.ColliderState!.Entries![0].Field18);
					Assert.Equal(vc.GetProperty("bField18").GetUInt32(), b.ColliderState!.Entries![0].Field18);
					Assert.Equal(vc.GetProperty("hitEntity0").GetBoolean(), ReferenceEquals(FieldEntityRegistry.HitEntities[0], b));
					break;
				}
				case "push_out":
				{
					Vector3 probePos = ReadVec3(vc.GetProperty("probePos"));
					SetupFlatFloorSector(probePos.Y);

					JsonElement colBJson = vc.GetProperty("colB");
					Vector3 posB = ReadVec3(vc.GetProperty("posB"));
					EntityColliderEntry colB = MakeEntry(
						colBJson[0].GetSingle(),
						colBJson[1].GetSingle(),
						colBJson[2].GetUInt32(),
						colBJson[3].GetUInt32());
					colB.WorldCenter = posB;

					FieldEntityEntry a = MakeActor(
						(ushort)vc.GetProperty("eidA").GetInt32(),
						1,
						ReadVec3(vc.GetProperty("posA")),
						ReadVec3(vc.GetProperty("prevA")),
						vc.GetProperty("rotA").GetInt32(),
						MakeEntry(2.0f, 0.0f, 0u, 7u));
					FieldEntityEntry b = MakeActor(
						(ushort)vc.GetProperty("eidB").GetInt32(),
						1,
						posB,
						posB,
						vc.GetProperty("rotB").GetInt32(),
						colB);

					string fn = vc.GetProperty("fn").GetString()!;
					bool res = fn == "0x007B6E14"
						? EntityColliderSet.ResolveBoxPushOut(a, b, colB)
						: EntityColliderSet.ResolveSpherePushOut(a, colB);

					Assert.Equal(vc.GetProperty("result").GetUInt32() != 0, res);
					AssertVec3Close(label + ".endPos", ReadVec3(vc.GetProperty("endPos")), a.Position);
					AssertVec3Close(label + ".endPrevPos", ReadVec3(vc.GetProperty("endPrevPos")), a.PreviousPosition);
					break;
				}
				case "category_push":
				{
					SetupFlatFloorSector(0.0f);
					if (label == "scan_npcs_push_excluded")
					{
						FieldEntityEntry a = MakeActor(0x0001, 1, new Vector3(10, 0, 5), new Vector3(10, 0, 5), 0x4000,
							MakeEntry(3.0f, 0.0f, 0u, 0x2007u, new Vector3(1, 0, 0)));
						FieldEntityEntry b = MakeActor(0x0002, 1, new Vector3(12, 0, 5), new Vector3(12, 0, 5), 0,
							MakeEntry(3.0f, 0.0f, 0u, 0x0107u));
						FieldEntityRegistry.Register(b);

						EntityColliderSet.ScanNpcCollisionsAndPushOut(a);
						Assert.Equal(vc.GetProperty("aField18").GetUInt32(), a.ColliderState!.Entries![0].Field18);
						AssertVec3Close(label + ".wc", ReadVec3(vc.GetProperty("aWorldCenter")), a.ColliderState.Entries[0].WorldCenter);
						AssertVec3Close(label + ".pos", ReadVec3(vc.GetProperty("endPos")), a.Position);
					}
					else if (label == "scan_npcs_no_hit_transforms")
					{
						FieldEntityEntry a = MakeActor(0x0001, 1, new Vector3(10, 0, 5), new Vector3(10, 0, 5), 0x4000,
							MakeEntry(3.0f, 0.0f, 0u, 0x0007u, new Vector3(0, 0, 2)));

						EntityColliderSet.ScanNpcCollisionsAndPushOut(a);
						Assert.Equal(vc.GetProperty("aField18").GetUInt32(), a.ColliderState!.Entries![0].Field18);
						AssertVec3Close(label + ".wc", ReadVec3(vc.GetProperty("aWorldCenter")), a.ColliderState.Entries[0].WorldCenter);
					}
					else
					{
						FieldEntityEntry a = MakeActor(0x1001, 5, new Vector3(0, 0, 1), new Vector3(0, 0, 0), 2000,
							MakeEntry(4.0f, 0.0f, 0u, 0x0007u));
						FieldEntityEntry b = MakeActor(0x1002, 5, new Vector3(0, 0, 2), new Vector3(0, 0, 2), 0,
							MakeEntry(4.0f, 0.0f, 0u, 0x0007u));
						FieldEntityEntry c = MakeActor(0x4001, 9, new Vector3(0, 0, 3), new Vector3(0, 0, 3), 0,
							MakeEntry(4.0f, 2.0f, 1u, 0x0007u));
						FieldEntityRegistry.Register(b);
						FieldEntityRegistry.Register(c);

						if (label == "scan_enemies_push")
							EntityColliderSet.ScanEnemyCollisionsAndPushOut(a);
						else
							EntityColliderSet.ScanObjectCollisionsAndPushOut(a);

						Assert.Equal(vc.GetProperty("aField18").GetUInt32(), a.ColliderState!.Entries![0].Field18);
						AssertVec3Close(label + ".pos", ReadVec3(vc.GetProperty("endPos")), a.Position);
					}
					break;
				}
				case "query_sweep":
				{
					EntityQueryVolume query = new()
					{
						Entries =
						[
							MakeEntry(5.0f, 5.0f, 1u, 7u, new Vector3(2.0f, 0.5f, 4.0f)),
							MakeEntry(6.0f, 0.0f, 0u, 7u, new Vector3(1.0f, -1.0f, 3.0f)),
						],
						EntryCount = 2,
						Position = new Vector3(10.0f, 1.0f, 20.0f),
						RotationY = 0x2000,
					};
					FieldEntityEntry a = MakeActor(0x0001, 1, new Vector3(12, 1, 22), new Vector3(12, 1, 22), 0, MakeEntry(3.0f, 0.0f, 0u, 7u));
					FieldEntityEntry b = MakeActor(0x1001, 1, new Vector3(13, 1, 23), new Vector3(13, 1, 23), 0, MakeEntry(3.0f, 3.0f, 1u, 7u));
					FieldEntityEntry c = MakeActor(0x4001, 1, new Vector3(11, 1, 21), new Vector3(11, 1, 21), 0x1000, MakeEntry(4.0f, 0.0f, 0u, 7u));
					FieldEntityEntry[] registered = [a, b, c];
					FieldEntityRegistry.Register(a);
					FieldEntityRegistry.Register(b);
					FieldEntityRegistry.Register(c);

					if (label == "sweep_npcs")
						EntityColliderSet.SweepQueryNpcColliders(query);
					else if (label == "sweep_enemies")
						EntityColliderSet.SweepQueryEnemyColliders(query);
					else
						EntityColliderSet.SweepQueryObjectColliders(query);

					AssertVec3Close(label + ".q0", ReadVec3(vc.GetProperty("q0World")), query.Entries[0].WorldCenter);
					AssertVec3Close(label + ".q1", ReadVec3(vc.GetProperty("q1World")), query.Entries[1].WorldCenter);

					int expectedPairs = vc.GetProperty("pairCount").GetInt32();
					Assert.Equal(expectedPairs, FieldEntityRegistry.HitPairCount);
					JsonElement pairs = vc.GetProperty("pairs");
					for (int i = 0; i < expectedPairs; i++)
					{
						int tag = pairs[i][0].GetInt32();
						int cidx = pairs[i][1].GetInt32();
						Assert.Same(registered[tag], FieldEntityRegistry.HitPairs[i].Entity);
						Assert.Equal(cidx, FieldEntityRegistry.HitPairs[i].ColliderIndex);
					}
					break;
				}
				default:
					throw new InvalidOperationException($"Unknown mode '{mode}' in 007B8D90.json.");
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
