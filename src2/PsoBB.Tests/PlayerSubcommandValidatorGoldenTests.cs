using System.Text.Json;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 22 (<see cref="FieldEntityRegistry"/>,
/// <see cref="PlayerSubcommandValidator"/>, <see cref="PlayerActionStateTable"/>, and <see cref="FloatingPointMath.HasNonFiniteComponent(float, float)"/>).
/// </summary>
[Collection("Game state")]
public sealed class PlayerSubcommandValidatorGoldenTests : IDisposable
{
	private readonly PlayerAnimationSet _animations = new();

	public PlayerSubcommandValidatorGoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private void ResetAll()
	{
		PlayerCharacter.ResetGlobals();
		FieldEntityRegistry.Reset();
		PlayerSubcommandValidator.ResetGlobals();
		PlayerActionStateTable.Reset();
		Scene2TransitionOverlay.DisplayId = 0;
	}

	private static PlayerCharacter CreateDummyPlayer(int slot, short actionId = 0)
	{
		PlayerCharacter player = PlayerCharacter.Create(slot, default, 0, new PlayerAnimationSet());
		player.ActionId = actionId;
		return player;
	}

	[Fact]
	public void FieldEntityLookupMatchesTheMachineCode()
	{
		PlayerCharacter slot2 = CreateDummyPlayer(2);
		FieldEntityEntry entryA = new(12);
		FieldEntityEntry entryB = new(0x1005);
		FieldEntityEntry entryC = new(0x5200);
		FieldEntityRegistry.Entities[0] = entryA;
		FieldEntityRegistry.Entities[1] = entryB;
		FieldEntityRegistry.Entities[2] = entryC;

		foreach (JsonElement vector in GoldenVectors.Load("007B4D18.json"))
		{
			PlayerCharacter.ResetGlobals();
			PlayerCharacter.Slots[2] = slot2;
			FieldEntityRegistry.EntityCount = vector.GetProperty("entityCount").GetInt32();
			ushort entityId = (ushort)vector.GetProperty("entityId").GetInt32();
			uint expectedAddress = vector.GetProperty("foundAddress").GetUInt32();

			object? actual = FieldEntityRegistry.FindById(entityId);
			object? expected = expectedAddress switch
			{
				0 => null,
				0x40010000 => slot2,
				0x40020000 => entryA,
				0x40021000 => entryB,
				0x40022000 => entryC,
				_ => throw new InvalidOperationException($"Unexpected oracle entity address 0x{expectedAddress:X8}"),
			};
			Assert.Same(expected, actual);
		}
	}

	[Fact]
	public void ClassifyEntityKindMatchesTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("007BA9EC.json"))
		{
			ushort entityId = (ushort)vector.GetProperty("entityId").GetInt32();
			ushort expected = (ushort)vector.GetProperty("kind").GetInt32();
			Assert.Equal(expected, FieldEntityRegistry.ClassifyEntityKind(entityId));
		}
	}

	[Fact]
	public void Vector2NonFiniteCheckMatchesTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("0078B26C.json"))
		{
			float x = BitConverter.UInt32BitsToSingle(vector.GetProperty("xBits").GetUInt32());
			float y = BitConverter.UInt32BitsToSingle(vector.GetProperty("yBits").GetUInt32());
			bool expected = vector.GetProperty("nonFinite").GetBoolean();
			Assert.Equal(expected, FloatingPointMath.HasNonFiniteComponent(x, y));
		}
	}

	[Fact]
	public void TechniqueTableLimitMatchesTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("006A70EC.json"))
		{
			PlayerSubcommandValidator.ChallengeStageMode = vector.GetProperty("mode").GetInt32();
			Assert.Equal(vector.GetProperty("limit").GetInt32(), PlayerSubcommandValidator.GetTechniqueTableLimit());
		}
	}

	[Fact]
	public void ActionSlotAndSubSlotValidatorsMatchTheMachineCode()
	{
		foreach (JsonElement vector in GoldenVectors.Load("006ACF4D.json"))
		{
			short value = (short)vector.GetProperty("value").GetInt32();
			Assert.Equal(vector.GetProperty("valid").GetBoolean(), PlayerSubcommandValidator.IsValidActionSlot(value));
		}

		foreach (JsonElement vector in GoldenVectors.Load("006AD144.json"))
		{
			byte value = (byte)vector.GetProperty("value").GetInt32();
			Assert.Equal(vector.GetProperty("valid").GetBoolean(), PlayerSubcommandValidator.IsValidSubSlot(value));
		}
	}

	[Fact]
	public void SubcommandValidatorsMatchTheMachineCode()
	{
		Dictionary<string, Func<byte[], bool>> dispatch = new()
		{
			["0x006A979C"] = p => PlayerSubcommandValidator.ValidateByteRange29(p),
			["0x006A97C0"] = p => PlayerSubcommandValidator.CanApplyToTarget(p),
			["0x006A9800"] = p => PlayerSubcommandValidator.ValidateEntityAt4AndNonNegative6(p),
			["0x006A9828"] = p => PlayerSubcommandValidator.ValidateInt32Below13(p),
			["0x006A9850"] = p => PlayerSubcommandValidator.ValidateLocalGuardAndInt32UpTo18(p),
			["0x006A9888"] = p => PlayerSubcommandValidator.ValidateInt32UpTo18AndVector3(p),
			["0x006A98C0"] = p => PlayerSubcommandValidator.ValidateInt32UpTo18(p),
			["0x006A996C"] = p => PlayerSubcommandValidator.ValidateInt32At8Below13(p),
			["0x006A9994"] = p => PlayerSubcommandValidator.ValidateInt32UpTo30(p),
			["0x006A99BC"] = p => PlayerSubcommandValidator.ValidateActionVector3(p),
			["0x006A99FC"] = p => PlayerSubcommandValidator.ValidateVector2AndNonNegativeFloat(p),
			["0x006A9A34"] = p => PlayerSubcommandValidator.ValidateSubTargetAction(p),
			["0x006A9A78"] = p => PlayerSubcommandValidator.ValidateTargetAndSlotArray(p),
			["0x006A9ADC"] = p => PlayerSubcommandValidator.ValidateZeroKindSecondaryEntity(p),
			["0x006A9B0C"] = p => PlayerSubcommandValidator.ValidateNonNegativeInt16(p),
			["0x006A9B30"] = p => PlayerSubcommandValidator.ValidateScalar0To10(p),
			["0x006A9B68"] = p => PlayerSubcommandValidator.ValidateModeAndVector3(p),
			["0x006A9BAC"] = p => PlayerSubcommandValidator.ValidateVector2(p),
			["0x006A9BD8"] = p => PlayerSubcommandValidator.ValidateMode3At6(p),
			["0x006A9C00"] = p => PlayerSubcommandValidator.ValidateInt32ListHeader(p),
			["0x006A9C48"] = p => PlayerSubcommandValidator.ValidateCompactList(p),
			["0x006A9C8C"] = p => PlayerSubcommandValidator.ValidateCompactHeader(p),
			["0x006A9CC0"] = p => PlayerSubcommandValidator.ValidateSubSlot(p),
			["0x006A9CEC"] = p => PlayerSubcommandValidator.ValidateActionSlot(p),
			["0x006A9D18"] = p => PlayerSubcommandValidator.ValidateExtendedList(p),
			["0x006A9D5C"] = p => PlayerSubcommandValidator.ValidateExtendedHeader(p),
			["0x006A9D9C"] = p => PlayerSubcommandValidator.ValidateNonNegative6AndVector2(p),
			["0x006A9DCC"] = p => PlayerSubcommandValidator.ValidateTechniqueIndex(p),
			["0x006A9E04"] = p => PlayerSubcommandValidator.ValidateTwoVector3s(p),
			["0x006A9E44"] = p => PlayerSubcommandValidator.ValidateVector3(p),
			["0x006A9E70"] = p => PlayerSubcommandValidator.ValidateTargetOnly(p),
			["0x006A9EA4"] = p => PlayerSubcommandValidator.ValidateMode4AndNonNegative6(p),
		};

		PlayerCharacter.Slots[0] = CreateDummyPlayer(0);
		PlayerCharacter.Slots[2] = CreateDummyPlayer(2);
		FieldEntityRegistry.Entities[0] = new FieldEntityEntry(0x0200);
		FieldEntityRegistry.Entities[1] = new FieldEntityEntry(0x1005);
		FieldEntityRegistry.EntityCount = 2;

		int caseIndex = 0;
		foreach (JsonElement vector in GoldenVectors.Load("006A979C.json"))
		{
			string address = vector.GetProperty("address").GetString()!;
			PlayerSubcommandValidator.AllowLocalPlayerSubcommands = vector.GetProperty("allowLocal").GetInt32();
			Scene2TransitionOverlay.DisplayId = vector.GetProperty("displayId").GetUInt32();
			PlayerSubcommandValidator.ChallengeStageMode = vector.GetProperty("challengeMode").GetInt32();
			byte[] payload = Convert.FromHexString(vector.GetProperty("payloadHex").GetString()!);
			bool expected = vector.GetProperty("expected").GetBoolean();

			bool actual = dispatch[address](payload);
			Assert.True(expected == actual, $"Mismatch at case {caseIndex} ({address})");
			caseIndex++;
		}
	}

	[Fact]
	public void ResetActionScalarsAndClearHeaderMatchTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("006A9E84.json").Single();
		float[] expectedScalars = [.. vector.GetProperty("scalars").EnumerateArray().Select(e => e.GetSingle())];
		byte[] expectedCleared = Convert.FromHexString(vector.GetProperty("clearedHex").GetString()!);

		PlayerSubcommandValidator.DefaultActionScalarA = 9.0f;
		PlayerSubcommandValidator.DefaultActionScalarB = 9.0f;
		PlayerSubcommandValidator.DefaultActionScalarC = 9.0f;
		PlayerSubcommandValidator.ResetActionScalars();

		Assert.Equal(expectedScalars[0], PlayerSubcommandValidator.DefaultActionScalarA);
		Assert.Equal(expectedScalars[1], PlayerSubcommandValidator.DefaultActionScalarB);
		Assert.Equal(expectedScalars[2], PlayerSubcommandValidator.DefaultActionScalarC);

		byte[] buffer = [0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77, 0x88, 0x99, 0xAA, 0xBB, 0xCC];
		PlayerSubcommandValidator.ClearCommandHeader(buffer);
		Assert.Equal(expectedCleared, buffer);
	}

	[Fact]
	public void ActionStateTableMatchesTheMachineCode()
	{
		PlayerCharacter.Slots[0] = PlayerCharacter.Create(0, default, 0, _animations);
		PlayerCharacter.Slots[0]!.ActionId = 1;
		PlayerCharacter.Slots[1] = PlayerCharacter.Create(1, default, 0, _animations);
		PlayerCharacter.Slots[1]!.ActionId = 2;

		foreach (JsonElement vector in GoldenVectors.Load("006A9EE0.json"))
		{
			PlayerActionStateTable.Reset();
			ushort slot = (ushort)vector.GetProperty("slot").GetInt32();

			Assert.Equal(vector.GetProperty("ready").GetBoolean(), PlayerActionStateTable.IsStandingActionReady(slot));

			PlayerActionStateTable.SetPendingFlag(slot);
			Assert.Equal(vector.GetProperty("flagsAfterSet").GetUInt32(), PlayerActionStateTable.Entries[slot].Flags);
			Assert.Equal(vector.GetProperty("hasPendingAfterSet").GetBoolean(), PlayerActionStateTable.HasPendingFlag(slot));
			Assert.Equal(vector.GetProperty("hasBothAfterSet").GetBoolean(), PlayerActionStateTable.HasBothFlags(slot));

			PlayerActionStateTable.SetActiveFlags(slot);
			Assert.Equal(vector.GetProperty("flagsAfterBoth").GetUInt32(), PlayerActionStateTable.Entries[slot].Flags);
			Assert.Equal(vector.GetProperty("hasBothAfterBoth").GetBoolean(), PlayerActionStateTable.HasBothFlags(slot));

			PlayerActionStateTable.ClearConfirmedFlag(slot);
			Assert.Equal(vector.GetProperty("flagsAfterClear1").GetUInt32(), PlayerActionStateTable.Entries[slot].Flags);
			Assert.Equal(vector.GetProperty("hasBothAfterClear1").GetBoolean(), PlayerActionStateTable.HasBothFlags(slot));
			Assert.Equal(vector.GetProperty("hasPendingAfterClear1").GetBoolean(), PlayerActionStateTable.HasPendingFlag(slot));

			PlayerActionStateTable.SetActiveFlags(slot);
			PlayerActionStateTable.ClearAllFlags(slot);
			Assert.Equal(vector.GetProperty("flagsAfterClearAll").GetUInt32(), PlayerActionStateTable.Entries[slot].Flags);

			PlayerActionStateTable.SetParameter(slot, 0x12345678);
			Assert.Equal(vector.GetProperty("parameterAfterSet").GetInt32(), PlayerActionStateTable.Entries[slot].Parameter);
		}
	}
}
