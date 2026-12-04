using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 47 (<see cref="MusicLibrary.PlayTrack"/>,
/// <see cref="PhotonBlastInstance.ResetGollaOrbitState"/>, and per-type initializers in
/// <see cref="PhotonBlastInitializers"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch47GoldenTests : IDisposable
{
	private const uint StandardTableBase = 0x40101200u;
	private const uint ExtendedTableBase = 0x40101400u;
	private const uint DefaultListOwner = 0x40101000u;
	private const uint AlternateListOwner = 0x40101100u;
	private const uint NodeVtableValue = 0x00A72C18u;

	public void Dispose()
	{
		MusicLibrary.IsAudioReady = false;
		MusicLibrary.Current = null;
		MusicLibrary.PlayTrackHandler = null;
		FieldEntityRegistry.Reset();
		FieldEntityRegistry.ObjectIdBase = 0x4000;
		FieldEntityRegistry.NextObjectId = 0x4000;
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
	public void Batch47_PlayTrackAndBlastInitializers_MatchUnicornGolden()
	{
		JsonElement root = GoldenVectors.Load("00680BA0.json")[0];

		// 1. MusicLibrary.PlayTrack (0x00814F0C) + CheckAudioReady (0x00483748)
		foreach (JsonElement bgm in root.GetProperty("bgmCases").EnumerateArray())
		{
			string? opened = null;
			MusicLibrary.IsAudioReady = bgm.GetProperty("ready").GetBoolean();
			MusicLibrary.PlayTrackHandler = path => opened = path;
			MusicLibrary.PlayTrack(bgm.GetProperty("name").GetString()!);

			Assert.Equal(bgm.GetProperty("ready").GetBoolean(), MusicLibrary.CheckAudioReady());
			Assert.Equal(bgm.GetProperty("played").GetBoolean(), opened is not null);
			string? expectedOpened = bgm.GetProperty("openedPath").GetString();
			Assert.Equal(expectedOpened is null ? null : "data/" + expectedOpened.Replace('\\', '/'), opened);
		}

		// 2. PhotonBlastInstance.ResetGollaOrbitState (0x00681A9C)
		PhotonBlastInstance orbitInst = new()
		{
			OrbitState0 = 11,
			OrbitState1 = 22,
			OrbitState2 = 33,
			OrbitState3 = 44,
		};
		orbitInst.ResetGollaOrbitState();
		Assert.Equal<int>(
			root.GetProperty("orbitCleared").EnumerateArray().Select(x => x.GetInt32()).ToArray(),
			new[] { orbitInst.OrbitState0, orbitInst.OrbitState1, orbitInst.OrbitState2, orbitInst.OrbitState3 });

		// 3. Per-type initializers (0x00680BA0, 0x006802C0, 0x0068416C, 0x00682594, 0x00683858, 0x00684D10)
		foreach (JsonElement ic in root.GetProperty("initCases").EnumerateArray())
		{
			string name = ic.GetProperty("name").GetString()!;
			int isBurst = ic.GetProperty("isBurst").GetInt32();
			int opMode = ic.GetProperty("opMode").GetInt32();

			string? playedBgm = null;
			MusicLibrary.IsAudioReady = true;
			MusicLibrary.PlayTrackHandler = path => playedBgm = path;

			SoundSelection.OperationMode = opMode;
			FieldCameraController.ResetGlobals();
			FieldCameraController.Flags = 0x4u;
			FieldCameraCutsceneMode mode5 = new();
			FieldCameraController.Modes[5] = mode5;
			FieldCameraCutsceneMode.CutsceneMotionBanks[0] = Enumerable.Range(0, 16).Select(k => (object)(0x55000000u + (uint)k)).ToArray();

			FieldEntityRegistry.Reset();
			FieldEntityRegistry.ObjectIdBase = 0x4000;
			FieldEntityRegistry.NextObjectId = 0x4500;
			FieldEntityRegistry.Entities[0] = new FieldEntityEntry(0x0101)
			{
				Position = new Vector3(12.5f, -4.0f, 25.25f),
				RotationY = 12345,
			};
			// Seed EntityCount via direct reflection-free Register/Find? Place player slot or Register:
			FieldEntityRegistry.Reset();
			FieldEntityRegistry.Register(new FieldEntityEntry(0x0101)
			{
				Position = new Vector3(12.5f, -4.0f, 25.25f),
				RotationY = 12345,
			});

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
			foreach (int off in new[] { 0x08, 0x18, 0x38, 0x48, 0x98, 0xA8, 0xB8 })
				bundle.VariantHandles[off] = (0x55000000u + (uint)off, 0x66000000u + (uint)off);
			BlastRenderTasks.Assets = bundle;

			PhotonBlastLaunchArgs args = new(new Vector3(2.5f, -1.0f, 9.75f), 0x0101, isBurst, 1, 2, 777);
			PhotonBlastInstance inst = name switch
			{
				"farlla" => PhotonBlastInitializers.InitializeFarlla(new PhotonBlastInstance(), args),
				"estlla" => PhotonBlastInitializers.InitializeEstlla(new PhotonBlastInstance(), args),
				"pilla" => PhotonBlastInitializers.InitializePilla(new PhotonBlastInstance(), args),
				"twins" => PhotonBlastInitializers.InitializeTwins(new PhotonBlastInstance(), args),
				"mylla" => PhotonBlastInitializers.InitializeMyllaAndYoulla(new PhotonBlastInstance(), args),
				"companion" => PhotonBlastInitializers.InitializeCompanion(new PhotonBlastInstance(), args),
				_ => throw new InvalidOperationException($"Unknown case {name}"),
			};

			Assert.Equal(ic.GetProperty("primaryVtable").GetUInt32(), inst.PrimaryVtable);
			Assert.Equal(ic.GetProperty("secondaryVtable").GetUInt32(), inst.SecondaryVtable);
			Assert.Equal(ic.GetProperty("textureHandle").GetUInt32(), inst.TextureHandle);
			Assert.Equal(ic.GetProperty("meshHandle").GetUInt32(), inst.MeshHandle);

			float[] pos = ic.GetProperty("position").EnumerateArray().Select(c => c.GetSingle()).ToArray();
			Assert.Equal(new Vector3(pos[0], pos[1], pos[2]), inst.Position);
			Assert.Equal(ic.GetProperty("rotationY").GetInt32(), inst.RotationY);
			Assert.Equal(ic.GetProperty("subState77").GetInt32(), inst.SubState77);
			Assert.Equal(ic.GetProperty("blastType").GetInt32(), inst.BlastType);
			Assert.Equal(ic.GetProperty("powerLevel").GetInt32(), inst.PowerLevel);
			Assert.Equal(ic.GetProperty("actionFlags").GetUInt32(), inst.ActionFlags);
			Assert.Equal((ushort)ic.GetProperty("ownerEntityId").GetInt32(), inst.OwnerEntityId);
			Assert.Equal(ic.GetProperty("cutsceneTriggered").GetInt32(), inst.CutsceneTriggered);
			int totalRecords = (inst.Emitters?.Length ?? 0)
				+ (inst.Companion?.Emitters?.Length ?? 0)
				+ (inst.BurstRecords?.Count ?? 0)
				+ (inst.Companion?.BurstRecords?.Count ?? 0);
			Assert.Equal(ic.GetProperty("emitterRecords").GetInt32(), totalRecords);
			string? expectedBgm = ic.GetProperty("playedBgm").GetString();
			Assert.Equal(expectedBgm is null ? null : "data/" + expectedBgm.Replace('\\', '/'), playedBgm);
			Assert.Equal(ic.GetProperty("entityCount").GetInt32(), FieldEntityRegistry.EntityCount);
			Assert.Equal(ic.GetProperty("objectCount").GetInt32(), FieldEntityRegistry.ObjectCount);
			Assert.Equal((byte)ic.GetProperty("mode5Clip").GetInt32(), mode5.ClipIndex);
		}
	}
}
