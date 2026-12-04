using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 48 (<see cref="BoundingVolume.SpheresIntersect"/>,
/// <see cref="Matrix4x4.TransformDirectionScaled"/>, <see cref="EntityColliderSet.FindIntersectingEntry"/>,
/// <see cref="EntityColliderSet.ScanEnemyCollisions"/>, and <see cref="PhotonBlastInitializers.InitializeGolla"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch48GoldenTests : IDisposable
{
	private const uint StandardTableBase = 0x40101200u;
	private const uint ExtendedTableBase = 0x40101400u;
	private const uint DefaultListOwner = 0x40101000u;
	private const uint AlternateListOwner = 0x40101100u;
	private const uint NodeVtableValue = 0x00A72C18u;

	public void Dispose()
	{
		Matrix4x4.NormalizeDirections = false;
		MusicLibrary.IsAudioReady = false;
		MusicLibrary.PlayTrackHandler = null;
		FieldEntityRegistry.Reset();
		FieldEntityRegistry.ClearHitBuffer();
		FieldEntityRegistry.ObjectIdBase = 0x4000;
		FieldEntityRegistry.NextObjectId = 0x4000;
		TargetMarkerRegistry.ResetGlobals();
		BlastRenderTasks.ResetGlobals();
		FieldCameraController.ResetGlobals();
		SoundSelection.OperationMode = 0;
		EffectSpawn.SpriteCount = 1;
		EffectSpawn.StandardTableBase = 0;
		EffectSpawn.ExtendedTableBase = 0;
		EffectSpawn.DefaultListOwner = 0;
		EffectSpawn.AlternateListOwner = 0;
		EffectSpawn.NodeVtableValue = NodeVtableValue;
	}

	[Fact]
	public void Batch48_ColliderSweepEnemyScanAndGolla_MatchUnicornGolden()
	{
		JsonElement root = GoldenVectors.Load("007B5318.json")[0];

		// 1. SpheresIntersect (0x0083DBD4)
		foreach (JsonElement sc in root.GetProperty("spheres").EnumerateArray())
		{
			float[] a = sc.GetProperty("a").EnumerateArray().Select(v => v.GetSingle()).ToArray();
			float[] b = sc.GetProperty("b").EnumerateArray().Select(v => v.GetSingle()).ToArray();
			Assert.Equal(
				sc.GetProperty("hit").GetBoolean(),
				BoundingVolume.SpheresIntersect(new Vector3(a[0], a[1], a[2]), a[3], new Vector3(b[0], b[1], b[2]), b[3]));
		}

		// 2. Matrix4x4.TransformDirectionScaled (0x0082EAB8)
		Matrix4x4 testMatrix = new(
			0.5f, 1.25f, -0.75f, 0.0f,
			-2.0f, 0.25f, 1.5f, 0.0f,
			0.75f, -1.0f, 2.25f, 0.0f,
			10.0f, 20.0f, 30.0f, 1.0f);
		foreach (JsonElement td in root.GetProperty("transformDirScaled").EnumerateArray())
		{
			Matrix4x4.NormalizeDirections = td.GetProperty("normalize").GetBoolean();
			Vector3 res = testMatrix.TransformDirectionScaled(new Vector3(1.5f, -2.5f, 3.25f));
			float[] expected = td.GetProperty("outVec").EnumerateArray().Select(v => v.GetSingle()).ToArray();
			Assert.Equal(expected[0], res.X);
			Assert.Equal(expected[1], res.Y);
			Assert.Equal(expected[2], res.Z);
		}
		Matrix4x4.NormalizeDirections = false;

		// 3. EntityColliderSet.FindIntersectingEntry (0x007B5318)
		foreach (JsonElement sw in root.GetProperty("sweeps").EnumerateArray())
		{
			string cname = sw.GetProperty("name").GetString()!;
			(EntityColliderState src, EntityColliderState dst) = cname switch
			{
				"sph_sph_hit" => (Col(0, 2, 0, 0, 3, (1, 0, 1), 0), Col(0, 2, 0, 0, 3, (4, 0, 1), 0)),
				"sph_sph_miss" => (Col(0, 1, 0, 0, 3, (1, 0, 1), 0), Col(0, 1, 0, 0, 3, (4, 0, 1), 0)),
				"box_sph_hit" => (Col(0, 3, 4, 1, 3, (0, 0, 0), 4096), Col(0, 1.5f, 0, 0, 3, (3, 0, 2), 0)),
				"sph_box_hit" => (Col(0, 1.5f, 0, 0, 3, (3, 0, 2), 0), Col(0, 3, 4, 1, 3, (0, 0, 0), 4096)),
				"box_box_hit" => (Col(0, 3, 3, 1, 3, (0, 0, 0), 0), Col(0, 2, 2, 1, 3, (4, 0, 0), 8192)),
				"mask_blocked" => (Col(0, 5, 0, 0, 3 | 0x08u, (0, 0, 0), 0), Col(0, 5, 0, 0, 3 | 0x2000u, (1, 0, 0), 0)),
				_ => throw new InvalidOperationException($"Unknown case {cname}"),
			};
			EntityColliderEntry? hit = EntityColliderSet.FindIntersectingEntry(src, dst);
			Assert.Equal(sw.GetProperty("hit").GetBoolean(), hit is not null);
		}

		// 4. EntityColliderSet.ScanEnemyCollisions (0x007B8980)
		FieldEntityRegistry.Reset();
		FieldEntityRegistry.ClearHitBuffer();
		EntityColliderState srcScan = Col(0, 5, 0, 0, 3, (10, 0, 10), 0);
		EntityColliderState enm1Col = Col(0, 2, 0, 0, 3, (12, 0, 10), 0);
		EntityColliderState enm2Col = Col(0, 2, 0, 0, 3, (200, 0, 10), 0);
		FieldEntityEntry enm1 = new(0x1010) { Position = new(12, 0, 10), ColliderState = enm1Col };
		FieldEntityEntry enm2 = new(0x1011) { Position = new(200, 0, 10), ColliderState = enm2Col };
		FieldEntityEntry obj = new(0x4200) { Position = new(10.5f, 0, 10), ColliderState = Col(0, 2, 0, 0, 3, (10.5f, 0, 10), 0) };
		FieldEntityRegistry.Register(enm1);
		FieldEntityRegistry.Register(enm2);
		FieldEntityRegistry.Register(obj);

		EntityColliderSet.ScanEnemyCollisions(srcScan);
		JsonElement scanJson = root.GetProperty("scan");
		Assert.Equal(scanJson.GetProperty("hit0IsEnm1").GetBoolean(), ReferenceEquals(FieldEntityRegistry.HitEntities[0], enm1));
		Assert.Equal(scanJson.GetProperty("hit1IsZero").GetBoolean(), FieldEntityRegistry.HitEntities[1] is null);
		Assert.Equal(scanJson.GetProperty("srcColFlags").GetUInt32(), srcScan.Entries![0].Field18);
		Assert.Equal(scanJson.GetProperty("enm1ColFlags").GetUInt32(), enm1Col.Entries![0].Field18);

		// 5. PhotonBlastInitializers.InitializeGolla (0x006814DC)
		foreach (JsonElement gc in root.GetProperty("gollaCases").EnumerateArray())
		{
			int isBurst = gc.GetProperty("isBurst").GetInt32();
			(Vector3 aim1, Vector3 aim2) = isBurst == 1
				? (new Vector3(2.5f, 0.0f, 29.75f), new Vector3(2.5f, 0.0f, 39.75f))
				: (new Vector3(2.5f, 0.0f, -20.0f), new Vector3(2.5f, 0.0f, -30.0f));

			string? playedBgm = null;
			MusicLibrary.IsAudioReady = true;
			MusicLibrary.PlayTrackHandler = path => playedBgm = path;

			SoundSelection.OperationMode = 2;
			FieldCameraController.ResetGlobals();
			FieldCameraController.Flags = 0x4u;
			FieldCameraController.Modes[5] = new FieldCameraCutsceneMode();
			FieldCameraCutsceneMode.CutsceneMotionBanks[0] = Enumerable.Range(0, 16).Select(k => (object)(0x55000000u + (uint)k)).ToArray();
			TargetMarkerRegistry.ResetGlobals();

			FieldEntityRegistry.Reset();
			FieldEntityRegistry.ObjectIdBase = 0x4000;
			FieldEntityRegistry.NextObjectId = 0x4500;
			FieldEntityRegistry.Register(new FieldEntityEntry(0x0101) { Position = new(2.5f, -1.0f, 9.75f), RotationY = 0 });
			FieldEntityRegistry.Register(new FieldEntityEntry(0x1010) { Position = aim1, AimPoint = aim1, ColliderState = Col(0, 5, 0, 0, 3, (aim1.X, aim1.Y, aim1.Z), 0) });
			FieldEntityRegistry.Register(new FieldEntityEntry(0x1011) { Position = aim2, AimPoint = aim2, ColliderState = Col(0, 5, 0, 0, 3, (aim2.X, aim2.Y, aim2.Z), 0) });

			EffectSpawn.SpriteCount = 600;
			EffectSpawn.StandardTableBase = StandardTableBase;
			EffectSpawn.ExtendedTableBase = ExtendedTableBase;
			EffectSpawn.DefaultListOwner = DefaultListOwner;
			EffectSpawn.AlternateListOwner = AlternateListOwner;
			EffectSpawn.NodeVtableValue = NodeVtableValue;

			BlastAssetBundle bundle = new()
			{
				AuraMeshHandle = 0x55000028u,
				AuraTextureHandle = 0x66000028u,
				AuraCounterHandle = 0x4011ED20u,
				AuraCounterLength = 52,
				MotionBank = Enumerable.Range(0, 16).Select(k => new PlayerMotionSlot { FrameCount = (uint)(50 + k), RuntimeFlags = 1 }).ToArray(),
			};
			bundle.VariantHandles[0x48] = (0x55000048u, 0x66000048u);
			BlastRenderTasks.Assets = bundle;

			PhotonBlastInstance golla = PhotonBlastInitializers.InitializeGolla(
				new PhotonBlastInstance(),
				new PhotonBlastLaunchArgs(new Vector3(2.5f, -1.0f, 9.75f), 0x0101, isBurst, 1, 2, 777));

			Assert.Equal(gc.GetProperty("primaryVtable").GetUInt32(), golla.PrimaryVtable);
			Assert.Equal(gc.GetProperty("secondaryVtable").GetUInt32(), golla.SecondaryVtable);
			Assert.Equal(gc.GetProperty("blastType").GetInt32(), golla.BlastType);
			Assert.Equal(gc.GetProperty("powerLevel").GetInt32(), golla.PowerLevel);
			Assert.Equal((ushort)gc.GetProperty("lockedEnmId").GetInt32(), golla.LockedTarget?.EntityId ?? (ushort)0);
			Assert.Equal(gc.GetProperty("secondaryMarkerCount").GetInt32(), TargetMarkerRegistry.SecondaryCount);
			Assert.Equal(gc.GetProperty("secondaryMarkerLastId").GetUInt32(), TargetMarkerRegistry.LastSecondaryEntityId);
			Assert.Equal(gc.GetProperty("emitterRecords").GetInt32(), (golla.Emitters?.Length ?? 0) + (golla.BurstRecords?.Count ?? 0));
			string? expectedBgm = gc.GetProperty("playedBgm").GetString();
			Assert.Equal(expectedBgm is null ? null : "data/" + expectedBgm.Replace('\\', '/'), playedBgm);
			Assert.Equal(gc.GetProperty("entityCount").GetInt32(), FieldEntityRegistry.EntityCount);
			Assert.Equal(gc.GetProperty("objectCount").GetInt32(), FieldEntityRegistry.ObjectCount);
		}
	}

	private static EntityColliderState Col(float lx, float f0c, float f10, uint f14, uint f18, (float X, float Y, float Z) pos, int rotY) =>
		new()
		{
			Position = new(pos.X, pos.Y, pos.Z),
			RotationY = rotY,
			EntryCount = 1,
			Entries =
			[
				new EntityColliderEntry
				{
					LocalCenter = new(lx, 0, 0),
					Field0C = BitConverter.SingleToUInt32Bits(f0c),
					Field10 = BitConverter.SingleToUInt32Bits(f10),
					Field14 = f14,
					Field18 = f18,
				},
			],
		};
}
