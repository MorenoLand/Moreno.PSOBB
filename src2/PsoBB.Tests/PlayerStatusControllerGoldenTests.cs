using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Save;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 23 (<see cref="PlayerStatusController"/>).
/// </summary>
[Collection("Game state")]
public sealed class PlayerStatusControllerGoldenTests : IDisposable
{
	public PlayerStatusControllerGoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		PlayerCharacter.ResetGlobals();
		PlayerCharacter.ActiveMapId = 0;
		FieldEntityRegistry.Reset();
		PlayerSubcommandValidator.ResetGlobals();
		Scene2TransitionOverlay.DisplayId = 0;
	}

	private static PlayerCharacter CreatePlayer(int slot = 0, short actionId = 0)
	{
		PlayerCharacter player = PlayerCharacter.Create(slot, default, 0, new PlayerAnimationSet());
		player.ActionId = actionId;
		return player;
	}

	[Fact]
	public void CappedStatDeltaMatchesTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("0068C574.json"))
		{
			short current = (short)vector.GetProperty("current").GetInt32();
			short delta = (short)vector.GetProperty("delta").GetInt32();
			short maximum = (short)vector.GetProperty("maximum").GetInt32();

			PlayerStatusController.ApplyCappedStatDelta(ref current, ref delta, maximum);

			Assert.Equal((short)vector.GetProperty("outCurrent").GetInt32(), current);
			Assert.Equal((short)vector.GetProperty("outDelta").GetInt32(), delta);
		}
	}

	[Fact]
	public void StatBlockDeltasMatchTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("0068C5C0.json"))
		{
			PlayerStatBlock stats = new() { Experience = vector.GetProperty("inExp").GetInt32() };
			PlayerStatBlock deltas = new() { Experience = vector.GetProperty("inDeltaExp").GetInt32() };
			short[] inShorts = [.. vector.GetProperty("inShorts").EnumerateArray().Select(e => (short)e.GetInt32())];
			short[] inDeltaShorts = [.. vector.GetProperty("inDeltaShorts").EnumerateArray().Select(e => (short)e.GetInt32())];
			Array.Copy(inShorts, stats.ShortStats, 6);
			Array.Copy(inDeltaShorts, deltas.ShortStats, 6);

			PlayerStatusController.ApplyStatDeltas(stats, deltas);

			short[] expectedShorts = [.. vector.GetProperty("outShorts").EnumerateArray().Select(e => (short)e.GetInt32())];
			short[] expectedDeltas = [.. vector.GetProperty("outDeltaShorts").EnumerateArray().Select(e => (short)e.GetInt32())];
			Assert.Equal(expectedShorts, stats.ShortStats);
			Assert.Equal(vector.GetProperty("outExp").GetInt32(), stats.Experience);
			Assert.Equal(expectedDeltas, deltas.ShortStats);
			Assert.Equal(vector.GetProperty("outDeltaExp").GetInt32(), deltas.Experience);
		}
	}

	[Fact]
	public void BuffExpirationMatchesTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("006900C0.json"))
		{
			PlayerCharacter player = CreatePlayer();
			player.EffectFlags = 0x7Fu;
			player.BuffState.BaseStatC4 = 150;
			player.BuffState.BaseStatC6 = 210;
			player.BuffState.BaseStatC8 = 300;
			player.BuffState.BaseStatCA = 120;
			player.BuffState.EffectiveStatCC = 500;
			player.BuffState.EffectiveStatCE = 600;
			player.BuffState.EffectiveStatD0 = 700;
			player.BuffState.EffectiveStatD2 = 800;
			player.BuffState.Slots[0] = new PlayerBuffSlot { EffectId = 1, Scalar = 0.25f, Timer = 100 };
			player.BuffState.Slots[1] = new PlayerBuffSlot { EffectId = 2, Scalar = 0.33f, Timer = 200 };
			player.BuffState.Slots[2] = new PlayerBuffSlot { EffectId = 11, Scalar = -0.25f, Timer = 300 };
			player.BuffState.Slots[3] = new PlayerBuffSlot { EffectId = 12, Scalar = 0.15f, Timer = 400 };

			int category = vector.GetProperty("category").GetInt32();
			int result = PlayerStatusController.ExpireBuffOrDebuff(player, category);

			Assert.Equal(vector.GetProperty("returnValue").GetInt32(), result);
			Assert.Equal(vector.GetProperty("effectFlags").GetUInt32(), player.EffectFlags);
			short[] expectedEff = [.. vector.GetProperty("statsEffective").EnumerateArray().Select(e => (short)e.GetInt32())];
			Assert.Equal(expectedEff, new short[]
			{
				player.BuffState.EffectiveStatCC,
				player.BuffState.EffectiveStatCE,
				player.BuffState.EffectiveStatD0,
				player.BuffState.EffectiveStatD2,
			});

			JsonElement slots = vector.GetProperty("slots");
			for (int i = 0; i < 4; i++)
			{
				Assert.Equal(slots[i][0].GetUInt32(), unchecked((uint)player.BuffState.Slots[i].EffectId));
				Assert.Equal(slots[i][1].GetSingle(), player.BuffState.Slots[i].Scalar);
				Assert.Equal(slots[i][2].GetUInt32(), unchecked((uint)player.BuffState.Slots[i].Timer));
			}
		}
	}

	[Fact]
	public void PlayerStatusQueriesMatchTheMachineCode()
	{
		PlayerCharacter.ActiveMapId = 7;
		foreach (JsonElement vector in GoldenVectors.Load("0068BFE0.json"))
		{
			PlayerCharacter player = CreatePlayer();
			player.CurrentHp = (short)vector.GetProperty("hp").GetInt32();
			player.MaxHp = (short)vector.GetProperty("maxHp").GetInt32();
			player.CurrentTp = (short)vector.GetProperty("tp").GetInt32();
			player.MaxTp = (short)vector.GetProperty("maxTp").GetInt32();
			player.EffectFlags = vector.GetProperty("effectFlags").GetUInt32();
			player.BuffState.Slots[2].EffectId = vector.GetProperty("slot2Id").GetInt32();
			player.BuffState.Slots[3].EffectId = vector.GetProperty("slot3Id").GetInt32();
			player.StatusFlags = vector.GetProperty("statusFlags").GetUInt32();
			player.CombatStateFlags = vector.GetProperty("combatFlags").GetUInt32();
			player.MapId = vector.GetProperty("mapId").GetInt32();

			Assert.Equal(vector.GetProperty("cureMask").GetInt32(), PlayerStatusController.GetCureNeedMask(player));
			Assert.Equal(vector.GetProperty("canSupport").GetBoolean(), PlayerStatusController.CanReceiveSupportEffect(player));
			Assert.Equal(vector.GetProperty("isActiveMap").GetBoolean(), PlayerStatusController.IsActiveOnCurrentMap(player));
		}
	}

	[Fact]
	public void PositionHistoryAndAppearanceHelpersMatchTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("00689714.json").Single();
		PlayerCharacter player = PlayerCharacter.Create(0, new Vector3(10.5f, 2.0f, -4.25f), 0x4321, new PlayerAnimationSet());
		player.PositionHistoryIndex = 15;
		player.ClassId = -3;
		player.SectionId = 9;
		player.CapturePreviousPosition();
		// Force delta on X/Z relative to 0,2,0 before recording.
		PlayerCharacter prevTest = PlayerCharacter.Create(1, new Vector3(0.0f, 2.0f, 0.0f), 0x4321, new PlayerAnimationSet());
		prevTest.PositionHistoryIndex = 15;
		prevTest.MoveTo(new Vector3(10.5f, 2.0f, -4.25f));
		PlayerStatusController.RecordPositionHistory(prevTest);

		byte[] record = new byte[0x320];
		record[0x2CF] = 0xAA;
		record[0x2EB] = 0xBB;
		record[0x307] = 0xCC;
		record[0x1D3] = 0x11;
		record[0x1EF] = 0x22;
		record[0x20B] = 0x33;
		record[0x227] = 0x44;
		PlayerStatusController.SetBodyColorChannels(player, record);
		uint packed = PlayerStatusController.PackAccessoryFlags(player, record);

		Assert.Equal(vector.GetProperty("historyIndex").GetInt32(), prevTest.PositionHistoryIndex);
		float[] expectedXZ = [.. vector.GetProperty("slot0XZ").EnumerateArray().Select(e => e.GetSingle())];
		Assert.Equal((expectedXZ[0], expectedXZ[1]), prevTest.PositionHistory[0]);
		float[] expectedPrev = [.. vector.GetProperty("prevPos").EnumerateArray().Select(e => e.GetSingle())];
		Assert.Equal(new Vector3(expectedPrev[0], expectedPrev[1], expectedPrev[2]), prevTest.PreviousPosition);
		Assert.Equal(vector.GetProperty("prevHeading").GetInt32(), prevTest.PreviousHeading);

		byte[] expectedColors = [.. vector.GetProperty("colors").EnumerateArray().Select(e => (byte)e.GetInt32())];
		Assert.Equal(expectedColors, player.BodyColorChannels);
		Assert.Equal(vector.GetProperty("packedFlags").GetUInt32(), packed);
		Assert.Equal(vector.GetProperty("classId").GetInt32(), PlayerStatusController.GetClassId(player));
		Assert.Equal(vector.GetProperty("sectionId").GetInt32(), PlayerStatusController.GetSectionId(player));

		sbyte[] inputs = [-1, 0, 11, 12];
		int[] expectedClamped = [.. vector.GetProperty("clampedSlots").EnumerateArray().Select(e => e.GetInt32())];
		for (int i = 0; i < inputs.Length; i++)
			Assert.Equal(expectedClamped[i], PsoBB.Core.IndexValidation.ValidateSmallIndex(inputs[i]));
	}

	[Fact]
	public void StatusSubcommandsMatchTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("0068D830.json").Single();
		PlayerCharacter player = CreatePlayer();
		PlayerCharacter.Slots[0] = player;
		PlayerCharacter.ActiveMapId = 7;
		PlayerSubcommandValidator.AllowLocalPlayerSubcommands = 1;

		player.StatusFlags = 0x201u;
		player.EffectFlags = 0xF0u;
		player.MapId = 7;

		byte[] clearBit0 = new byte[4];
		PlayerStatusController.HandleClearStatusBit0(clearBit0);
		Assert.Equal(vector.GetProperty("statusAfterClearBit0").GetUInt32(), player.StatusFlags);

		byte[] updateEff = new byte[12];
		BinaryPrimitives.WriteUInt32LittleEndian(updateEff.AsSpan(4), 0x0Fu);
		BinaryPrimitives.WriteUInt32LittleEndian(updateEff.AsSpan(8), 0x0Au);
		PlayerStatusController.HandleUpdateEffectFlags(updateEff);
		Assert.Equal(vector.GetProperty("effectAfterUpdate").GetUInt32(), player.EffectFlags);

		byte[] setExt = new byte[8];
		BinaryPrimitives.WriteInt32LittleEndian(setExt.AsSpan(4), 42);
		PlayerStatusController.HandleSetExternalEffect(setExt);
		Assert.Equal(vector.GetProperty("externalEffectAfterSet").GetInt32(), player.ExternalEffectId);

		player.StatusFlags = 0x201u;
		PlayerStatusController.ClearLockedTargetFlags([0, 5, 0xFFFF]);
		Assert.Equal(vector.GetProperty("statusAfterClearLock").GetUInt32(), player.StatusFlags);

		byte[] expireCmd = new byte[12];
		BinaryPrimitives.WriteInt32LittleEndian(expireCmd.AsSpan(4), 0);
		player.EffectFlags = 0x0Fu;
		player.BuffState.BaseStatC8 = 200;
		player.BuffState.EffectiveStatD0 = 500;
		player.BuffState.Slots[0] = new PlayerBuffSlot { EffectId = 1, Scalar = 0.5f, Timer = 10 };
		PlayerStatusController.HandleExpireBuffSubcommand(expireCmd);
		Assert.Equal(0x0Cu, player.EffectFlags);
		Assert.Equal((short)400, player.BuffState.EffectiveStatD0);

		JsonElement b29 = GoldenVectors.Load("007AAC60.json").Single();
		byte[] srcStats = new byte[36];
		short[] inShorts = [-5, 5000, 100, 100, 100, 100, 100, -1];
		for (int i = 0; i < inShorts.Length; i++)
			BinaryPrimitives.WriteInt16LittleEndian(srcStats.AsSpan(i * 2, 2), inShorts[i]);
		BinaryPrimitives.WriteInt32LittleEndian(srcStats.AsSpan(16, 4), 11);
		BinaryPrimitives.WriteInt32LittleEndian(srcStats.AsSpan(20, 4), 22);
		BinaryPrimitives.WriteInt32LittleEndian(srcStats.AsSpan(24, 4), 250);
		BinaryPrimitives.WriteInt32LittleEndian(srcStats.AsSpan(28, 4), 99999999);
		BinaryPrimitives.WriteInt32LittleEndian(srcStats.AsSpan(32, 4), 2000000);
		byte[] dstStats = new byte[36];
		player.ClassId = 0;
		player.PackedAccessoryFlags = 0;
		uint flags = PlayerStatusController.ClampAndValidateSaveStats(player, srcStats, dstStats);
		Assert.Equal(b29.GetProperty("clampedFlags").GetUInt32(), flags);
		Assert.Equal(Convert.FromHexString(b29.GetProperty("clampedOutHex").GetString()!), dstStats);

		// Batch 33: 0x0069807C, 0x0069792C, 0x006AC458, 0x007A8F0C
		JsonElement b33 = GoldenVectors.Load("00780284.json").Single();
		foreach (JsonElement cl in b33.GetProperty("clampCases").EnumerateArray())
			Assert.Equal(cl.GetProperty("expected").GetInt32(), FloatingPointMath.Clamp(cl.GetProperty("v").GetInt32(), cl.GetProperty("min").GetInt32(), cl.GetProperty("max").GetInt32()));

		string?[] eqSlots = new string?[13];
		eqSlots[5] = "arm";
		Assert.Equal("arm", PlayerStatusController.GetEquipmentSlot(eqSlots, 5));
		Assert.Null(PlayerStatusController.GetEquipmentSlot(eqSlots, 13));

		player.ClassId = 2;
		Assert.Equal(Convert.FromHexString(b33.GetProperty("growth2Hex").GetString()!), CharacterClassStats.PlayerGrowthRecord(player).ToArray());

		byte[] combItem = new byte[16];
		short[] ciWords = [200, 150, 80, 100, 40, 120, 15, 0];
		for (int i = 0; i < ciWords.Length; i++)
			BinaryPrimitives.WriteInt16LittleEndian(combItem.AsSpan(i * 2, 2), ciWords[i]);
		byte[] combWep = new byte[6];
		BinaryPrimitives.WriteInt16LittleEndian(combWep.AsSpan(2, 2), 95);
		BinaryPrimitives.WriteInt16LittleEndian(combWep.AsSpan(4, 2), 37);
		byte[] combUnit = new byte[32];
		short[] cuWords = [-100, 12, 22, 33, 44, 55];
		for (int i = 0; i < cuWords.Length; i++)
			BinaryPrimitives.WriteInt16LittleEndian(combUnit.AsSpan(i * 2, 2), cuWords[i]);
		BinaryPrimitives.WriteInt16LittleEndian(combUnit.AsSpan(28, 2), 25);
		byte[] combOut = new byte[22];
		PlayerStatusController.CombineCombatStats(combOut, combItem, combWep, combUnit);
		Assert.Equal(Convert.FromHexString(b33.GetProperty("combinedStatsHex").GetString()!), combOut);
	}
}
