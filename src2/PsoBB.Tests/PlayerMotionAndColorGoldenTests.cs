using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Graphics;
using PsoBB.Player;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 27 (<see cref="ColorMath"/>, <see cref="PlayerMotionRig"/>,
/// <see cref="PlayerSubcommandValidator.ValidateAnimationSeek"/>, and <see cref="PlayerActionCommand"/>).
/// </summary>
[Collection("Game state")]
public sealed class PlayerMotionAndColorGoldenTests : IDisposable
{
	public PlayerMotionAndColorGoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		PlayerCharacter.ResetGlobals();
		PlayerSubcommandValidator.ResetGlobals();
		Scene2TransitionOverlay.DisplayId = 0;
	}

	[Fact]
	public void ColorPulseToWhiteMatchesTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("007A919C.json"))
		{
			uint actual = ColorMath.PulseToWhite(
				(byte)vector.GetProperty("r").GetInt32(),
				(byte)vector.GetProperty("g").GetInt32(),
				(byte)vector.GetProperty("b").GetInt32(),
				vector.GetProperty("frame").GetInt32(),
				vector.GetProperty("period").GetInt32(),
				vector.GetProperty("start").GetInt32(),
				vector.GetProperty("peak").GetInt32(),
				vector.GetProperty("end").GetInt32());
			Assert.Equal(vector.GetProperty("argb").GetUInt32(), actual);
		}
		Assert.Equal(ColorMath.PulseToWhite(0, 88, 115, 165, 300, 150, 165, 180), Scene2TitleArt.GetEmblemColor(165));
	}

	[Fact]
	public void MotionRigSeekAndActionCommandsMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("007A9FC4.json").Single();

		PlayerCharacter player = PlayerCharacter.Create(2, default, 0, new PlayerAnimationSet());
		PlayerCharacter.Slots[2] = player;
		PlayerCharacter.Slots[0] = PlayerCharacter.Create(0, default, 0, new PlayerAnimationSet());

		PlayerMotionSlot slotB = new() { FrameCount = 120, RuntimeFlags = 0x0003 };
		PlayerMotionRig rig = player.MotionRig;
		rig.Mappings = new PlayerMotionMapping[4];
		rig.Mappings[3] = new PlayerMotionMapping { MotionSlotIndex = 1 };
		rig.MotionBank = [new PlayerMotionSlot(), slotB];
		rig.PoseTimerA = 99;
		rig.BlendScalar0 = 1.0f;

		rig.ResetPoseState();
		Assert.Equal(root.GetProperty("resetPoseStep").GetSingle(), rig.BlendStep);
		Assert.Equal(root.GetProperty("resetPoseTimerA").GetUInt32(), rig.PoseTimerA);

		Assert.Equal(root.GetProperty("boundMatchedPtr").GetBoolean(), ReferenceEquals(rig.BindMotionByEntry(3), slotB));
		ushort flags = rig.EnableBoundMotionFlag();
		Assert.Equal((ushort)root.GetProperty("enabledFlags").GetInt32(), flags);
		Assert.Equal(root.GetProperty("slotPosFound").GetBoolean(), ReferenceEquals(rig.GetMotionSlot(3), slotB));
		Assert.Equal(root.GetProperty("slotNegNull").GetBoolean(), rig.GetMotionSlot(-1) is null);
		Assert.Equal(root.GetProperty("motionDuration").GetSingle(), rig.GetMotionDuration(3));

		foreach (JsonElement vector in root.GetProperty("seekCases").EnumerateArray())
		{
			byte[] pkt = new byte[20];
			BinaryPrimitives.WriteUInt16LittleEndian(pkt.AsSpan(2, 2), (ushort)vector.GetProperty("entityId").GetInt32());
			BinaryPrimitives.WriteInt16LittleEndian(pkt.AsSpan(4, 2), (short)vector.GetProperty("entryIndex").GetInt32());
			BinaryPrimitives.WriteSingleLittleEndian(pkt.AsSpan(12, 4), vector.GetProperty("time").GetSingle());
			Assert.Equal(vector.GetProperty("valid").GetBoolean(), PlayerSubcommandValidator.ValidateAnimationSeek(pkt));
		}

		PlayerActionCommand cmd = new();
		Assert.Equal(root.GetProperty("comboResetReturn").GetInt32(), cmd.ResetComboSlots());
		Assert.Equal((short)root.GetProperty("comboSlot9Id").GetInt32(), cmd.QueueSlots[9].SlotId);

		cmd.ResetFullBuffer();
		Assert.Equal(root.GetProperty("fullResetTimerLimit").GetSingle(), cmd.TimerLimit);
		Assert.Equal(root.GetProperty("fullResetWeightA").GetSingle(), cmd.WeightA);

		player.ActionDurationBonus = 0.75f;
		cmd.PrimaryAction = 1;
		cmd.CommandFlags = 0xFFu;
		cmd.ConfigureAction(player, 17, 0x1234);
		Assert.Equal(root.GetProperty("configuredScalar").GetSingle(), cmd.DurationScalar);
		Assert.Equal(root.GetProperty("configuredFlags").GetUInt32(), cmd.CommandFlags);
		Assert.Equal(root.GetProperty("configuredType").GetInt32(), cmd.CommandType);

		player.EffectFlags = 0x200u | 0x400000u | 1u;
		player.SecondaryPoseFlags = 0x40u | 1u;
		player.StatusFlags = 0x80u | 2u;
		player.CombatActionTargetId = 5;
		uint clearRet = PlayerActionCommand.ClearCombatInteractionFlags(player);
		Assert.Equal(root.GetProperty("clearCombatReturn").GetUInt32(), clearRet);
		Assert.Equal(root.GetProperty("clearCombatStatus").GetUInt32(), player.StatusFlags);
		Assert.Equal(root.GetProperty("clearCombatEffect").GetUInt32(), player.EffectFlags);

		player.EffectFlags = 0x200u | 0x400000u | 1u;
		player.SecondaryPoseFlags = 0x40u | 1u;
		PlayerActionCommand.ClearInteractionFlags(player);
		Assert.Equal(root.GetProperty("clearInteractionEffect").GetUInt32(), player.EffectFlags);
		Assert.Equal(root.GetProperty("clearInteractionPoseB0").GetUInt32(), player.SecondaryPoseFlags);

		byte[] rawHeader = new byte[12];
		Array.Fill(rawHeader, (byte)0x55);
		cmd.ResetHeaderedCommand(rawHeader);
		Assert.Equal((short)root.GetProperty("resetHeaderedPrimary").GetInt32(), cmd.PrimaryAction);
		Assert.Equal((short)root.GetProperty("resetHeaderedSecondary").GetInt32(), cmd.SecondaryWord);
		Assert.Equal(0ul, BinaryPrimitives.ReadUInt64LittleEndian(rawHeader));

		JsonElement b29 = GoldenVectors.Load("007AAC60.json").Single();
		slotB.RootMotionTrack =
		[
			new RootMotionKeyframe { Frame = 0, Value = 0.0f },
			new RootMotionKeyframe { Frame = 10, Value = 10.0f },
			new RootMotionKeyframe { Frame = 20, Value = 30.0f },
		];
		rig.BoundMotion = slotB;
		rig.BlendScalar0 = 5.0f;
		rig.BlendScalar2 = 10.0f;
		float ret = rig.ExtractRootMotionDelta(0x2000, out float dx, out float dz);
		Assert.Equal(b29.GetProperty("rootMotionRet").GetSingle(), ret, 4);
		Assert.Equal(b29.GetProperty("rootMotionDx").GetSingle(), dx, 4);
		Assert.Equal(b29.GetProperty("rootMotionDz").GetSingle(), dz, 4);
	}
}
