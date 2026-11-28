using System.Text.Json;
using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 46 (<see cref="FieldEntityRegistry"/> auto-ID &amp; hit clear,
/// <see cref="PlayerMotionRig.ApplyMotionPreset"/>, <see cref="FieldCameraCutsceneMode"/> clip loading,
/// and <see cref="PhotonBlastCutsceneTrigger.Activate"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch46GoldenTests : IDisposable
{
	public void Dispose()
	{
		FieldEntityRegistry.Reset();
		FieldEntityRegistry.ClearHitBuffer();
		FieldEntityRegistry.EnemyIdBase = 0x1000;
		FieldEntityRegistry.ObjectIdBase = 0x4000;
		FieldEntityRegistry.NextObjectId = 0x4000;
		FieldEntityRegistry.NextEnemyId = 0x1000;
		FieldEntityRegistry.NextNpcId = 0;
		FieldCameraController.ResetGlobals();
		SoundSelection.OperationMode = 0;
	}

	[Fact]
	public void Batch46_EntityIdsMotionPresetAndCutsceneTrigger_MatchUnicornGolden()
	{
		JsonElement root = GoldenVectors.Load("0067C75C.json")[0];

		// 1. ClearHitBuffer (0x007B51C4)
		for (int i = 0; i < FieldEntityRegistry.HitBufferCapacity; i++)
			FieldEntityRegistry.HitEntities[i] = new FieldEntityEntry((ushort)(i + 1));
		Assert.Equal(0, FieldEntityRegistry.ClearHitBuffer());
		int[] expectedCleared = root.GetProperty("clearedHits").EnumerateArray().Select(e => e.GetInt32()).ToArray();
		Assert.All(expectedCleared, v => Assert.Equal(0, v));
		Assert.All(FieldEntityRegistry.HitEntities, slot => Assert.Null(slot));

		// 2. AssignEntityId (0x007BA834) + allocators (0x007BA89D / 0x007BA8D5 / 0x007BA90D)
		foreach (JsonElement idCase in root.GetProperty("assignIdCases").EnumerateArray())
		{
			string cname = idCase.GetProperty("name").GetString()!;
			FieldEntityRegistry.EnemyIdBase = 0x1000;
			FieldEntityRegistry.ObjectIdBase = 0x4000;
			(ushort initId, uint flags, ushort resCnt, ushort nextNpc, ushort nextEnm, ushort nextObj) = cname switch
			{
				"npc_auto" => ((ushort)0xFFFF, 0x10000000u, (ushort)2, (ushort)42, (ushort)0x1000, (ushort)0x4000),
				"enemy_normal" => ((ushort)0xFFFF, 0x20000000u, (ushort)3, (ushort)0, (ushort)0x1050, (ushort)0x4000),
				"enemy_wrap" => ((ushort)0xFFFF, 0x20000000u, (ushort)2, (ushort)0, (ushort)0x3FFD, (ushort)0x4000),
				"obj_wrap" => ((ushort)0xFFFF, 0x00000000u, (ushort)0, (ushort)0, (ushort)0x1000, (ushort)0xFFFE),
				"already_set" => ((ushort)0x2345, 0x10000000u, (ushort)2, (ushort)10, (ushort)0x1000, (ushort)0x4000),
				_ => throw new InvalidOperationException($"Unknown case {cname}"),
			};

			FieldEntityRegistry.NextNpcId = nextNpc;
			FieldEntityRegistry.NextEnemyId = nextEnm;
			FieldEntityRegistry.NextObjectId = nextObj;

			FieldEntityEntry entry = new(initId, flags: flags);
			ushort ret = FieldEntityRegistry.AssignEntityId(entry, resCnt);

			Assert.Equal((ushort)idCase.GetProperty("returnId").GetInt32(), ret);
			Assert.Equal((ushort)idCase.GetProperty("entryId").GetInt32(), entry.EntityId);
			Assert.Equal((ushort)idCase.GetProperty("nextObjectId").GetInt32(), FieldEntityRegistry.NextObjectId);
			Assert.Equal((ushort)idCase.GetProperty("nextEnemyId").GetInt32(), FieldEntityRegistry.NextEnemyId);
			Assert.Equal((ushort)idCase.GetProperty("nextNpcId").GetInt32(), FieldEntityRegistry.NextNpcId);
		}

		// 3. RegisterWithAutoId (0x007B4F54)
		FieldEntityRegistry.Reset();
		FieldEntityRegistry.ObjectIdBase = 0x4000;
		FieldEntityRegistry.NextObjectId = 0x4200;
		FieldEntityEntry autoEntry = new(0xFFFF);
		ushort regRet = FieldEntityRegistry.RegisterWithAutoId(autoEntry);
		JsonElement regJson = root.GetProperty("registerWithAutoId");
		Assert.Equal((ushort)regJson.GetProperty("returnId").GetInt32(), regRet);
		Assert.Equal((ushort)regJson.GetProperty("entryId").GetInt32(), autoEntry.EntityId);
		Assert.Equal(regJson.GetProperty("entityCount").GetInt32(), FieldEntityRegistry.EntityCount);
		Assert.Equal(regJson.GetProperty("objectCount").GetInt32(), FieldEntityRegistry.ObjectCount);
		Assert.Equal(regJson.GetProperty("slot0Matched").GetBoolean(), ReferenceEquals(FieldEntityRegistry.Entities[0], autoEntry));

		// 4. PlayerMotionRig.ApplyMotionPreset (0x007AA4C8) + GetMappingEntry (0x007A99B4)
		foreach (JsonElement rigCase in root.GetProperty("motionPresetCases").EnumerateArray())
		{
			PlayerMotionSlot slot0 = new() { FrameCount = 45, RuntimeFlags = 0x0002 };
			PlayerMotionSlot slot1 = new() { FrameCount = 0x80000005u, RuntimeFlags = 0x0005 };
			PlayerMotionRig rig = new()
			{
				PoseTimerA = 0x15u,
				Mappings =
				[
					default,
					default,
					new PlayerMotionMapping { Handle = 0x0321, MotionSlotIndex = 1, BlendWeightZ = 2.75f, Flags = 0x20000040u },
					new PlayerMotionMapping { Handle = 0x0456, MotionSlotIndex = 0, BlendWeightZ = -1.5f, Flags = 0x00000010u },
				],
				MotionBank = [slot0, slot1],
			};

			short entryIdx = (short)rigCase.GetProperty("entryIndex").GetInt32();
			uint retFlags = rig.ApplyMotionPreset(entryIdx);

			uint expectedRet = rigCase.GetProperty("returnFlags").GetUInt32();
			if ((rig.PoseTimerB & 0x20000000u) != 0)
				expectedRet &= 0xFFFFu;
			Assert.Equal(expectedRet, retFlags);
			Assert.Equal((ushort)rigCase.GetProperty("poseWordB8").GetInt32(), rig.PoseWordB8);
			Assert.Equal((ushort)rigCase.GetProperty("poseWordBA").GetInt32(), rig.PoseWordBA);
			Assert.Equal((ushort)rigCase.GetProperty("poseWordBC").GetInt32(), rig.PoseWordBC);
			Assert.Equal(rigCase.GetProperty("poseTimerA").GetUInt32(), rig.PoseTimerA);
			Assert.Equal(rigCase.GetProperty("poseTimerB").GetUInt32(), rig.PoseTimerB);
			Assert.Equal(rigCase.GetProperty("blendScalar0").GetSingle(), rig.BlendScalar0);
			Assert.Equal(rigCase.GetProperty("blendScalar1").GetSingle(), rig.BlendScalar1);
			Assert.Equal(rigCase.GetProperty("blendScalar2").GetSingle(), rig.BlendScalar2);
			Assert.Equal(rigCase.GetProperty("blendAlpha").GetSingle(), rig.BlendAlpha);
			Assert.Equal(rigCase.GetProperty("blendSpeed").GetSingle(), rig.BlendSpeed);
			Assert.Equal((ushort)rigCase.GetProperty("activeHandleF4").GetInt32(), rig.ActiveHandleF4);
			Assert.Equal(rigCase.GetProperty("boundIsSlot1").GetBoolean(), ReferenceEquals(rig.BoundMotion, slot1));
			Assert.Equal(rigCase.GetProperty("e4MatchesBound").GetBoolean(), ReferenceEquals(rig.BlendSlotE4, rig.BoundMotion));
			Assert.Equal(rigCase.GetProperty("e8MatchesBound").GetBoolean(), ReferenceEquals(rig.BlendSlotE8, rig.BoundMotion));
			Assert.Equal((ushort)rigCase.GetProperty("slot0Flags").GetInt32(), slot0.RuntimeFlags);
			Assert.Equal((ushort)rigCase.GetProperty("slot1Flags").GetInt32(), slot1.RuntimeFlags);
		}

		// 5. PhotonBlastCutsceneTrigger.Activate (0x0067C75C) + PrepareCutsceneClip (0x004D6770) + LoadCutsceneClip (0x004D67A0)
		foreach (JsonElement camCase in root.GetProperty("cutsceneTriggerCases").EnumerateArray())
		{
			FieldCameraController.ResetGlobals();
			SoundSelection.OperationMode = camCase.GetProperty("opMode").GetInt32();
			FieldCameraController.Flags = camCase.GetProperty("camFlags").GetUInt32();
			FieldCameraController.ActiveModeIndex = 2;
			FieldCameraController controller = new() { FieldOfView = 0x3555 };
			FieldCameraController.Current = controller;
			FieldCameraCutsceneMode mode5 = new();
			FieldCameraController.Modes[5] = mode5;
			FieldCameraCutsceneMode.CutsceneMotionBanks[0] = Enumerable.Range(0, 16).Select(k => (object)(0x55000000u + (uint)k)).ToArray();
			FieldCameraCutsceneMode.CutsceneMotionBanks[1] = Enumerable.Range(0, 16).Select(k => (object)(0x66000000u + (uint)k)).ToArray();

			byte clipIndex = (byte)camCase.GetProperty("clipIndex").GetInt32();
			PhotonBlastCutsceneTrigger.Activate(clipIndex, new Vector3(12.5f, -4.0f, 25.25f), 12345, out int triggered);

			Assert.Equal((byte)camCase.GetProperty("activeModeIndex").GetInt32(), FieldCameraController.ActiveModeIndex);
			Assert.Equal(camCase.GetProperty("overrideFov").GetInt32(), FieldCameraController.CutsceneOverrideFieldOfView);
			Assert.Equal(camCase.GetProperty("storedFov").GetInt32(), FieldCameraController.StoredMode5FieldOfView);
			Assert.Equal((byte)camCase.GetProperty("clipBankIndex").GetInt32(), mode5.ClipBankIndex);
			Assert.Equal((byte)camCase.GetProperty("modeClipIndex").GetInt32(), mode5.ClipIndex);
			Assert.Equal((ushort)camCase.GetProperty("cutsceneFlags").GetInt32(), mode5.CutsceneFlags);
			Assert.Equal(camCase.GetProperty("currentFrame").GetSingle(), mode5.CurrentFrame);
			Assert.Equal(camCase.GetProperty("frameStep").GetSingle(), mode5.FrameStep);

			float[] expectedCamOrig = camCase.GetProperty("cameraOrigin").EnumerateArray().Select(c => c.GetSingle()).ToArray();
			Assert.Equal(new Vector3(expectedCamOrig[0], expectedCamOrig[1], expectedCamOrig[2]), mode5.CameraOrigin);

			float[] expectedMotOrig = camCase.GetProperty("motionOrigin").EnumerateArray().Select(c => c.GetSingle()).ToArray();
			Assert.Equal(new Vector3(expectedMotOrig[0], expectedMotOrig[1], expectedMotOrig[2]), mode5.MotionOrigin);

			Assert.Equal(camCase.GetProperty("motionYawAngle").GetInt32(), mode5.MotionYawAngle);
			Assert.Equal(camCase.GetProperty("motionTag").GetUInt32(), Assert.IsType<uint>(mode5.CameraMotionData));
			Assert.Equal(camCase.GetProperty("triggered").GetInt32(), triggered);
		}
	}
}
