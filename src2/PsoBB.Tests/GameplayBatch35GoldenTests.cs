using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Gui;
using PsoBB.Input;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 35 (<see cref="CombatActionState.ClearEffectsByStage"/>,
/// <see cref="MenuNavigationInput"/>, <see cref="PaletteSlotAnimator"/>, and <see cref="AmbientFlockController"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch35GoldenTests : IDisposable
{
	public void Dispose()
	{
		MenuNavigationInput.ResetGlobals();
		PaletteSlotAnimator.ResetGlobals();
		PlayerCharacter.ResetGlobals();
		FieldEntityRegistry.Reset();
		Scene2TransitionOverlay.Reset();
		AmbientFlockController.StageWingPreset = 0;
	}

	[Fact]
	public void CombatActionState_ClearEffectsByStage_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0065A5F0.json")[0];

		CombatActionState s1 = new()
		{
			Flags48 = 0x403F,
			EffectKindA = 15,
			EffectValueA = 1.5f,
			EffectTimerA = 9,
			EffectKindB = 3,
			EffectValueB = 0.25f,
			EffectTimerB = 8,
			EffectKindC = 11,
			PrimaryScale = 0.5f,
			EffectTimerC = 7,
			EffectKindD = 12,
			SecondaryScale = 0.2f,
			EffectTimerD = 6,
			Auxiliary652 = 5,
			Auxiliary656 = 3.0f,
			Auxiliary660 = 4,
			BaseValue0 = 100,
			BaseSpan = 40,
			BaseStatA = 80,
			BaseStatC = 50,
			ScaledValue0 = 150,
			ScaledSpan = 60,
			MirroredStatA = 100,
			ScaledStatC = 60,
		};

		int ret1 = s1.ClearEffectsByStage(6);
		Assert.Equal(v.GetProperty("clearRet1").GetInt32(), ret1);
		Assert.Equal(v.GetProperty("clear1Flags48").GetInt32(), s1.Flags48);
		Assert.Equal(v.GetProperty("clear1Mask824").GetInt32(), s1.ActiveMask824);
		Assert.Equal(Convert.FromHexString(v.GetProperty("clear1ShortsHex").GetString()!), PackCombatShorts(s1));

		CombatActionState s2 = new()
		{
			Flags48 = 0x403F,
			EffectKindA = 16,
			EffectValueA = 0.25f,
			EffectTimerA = 5,
			EffectKindB = 18,
			EffectValueB = 1.0f,
			EffectTimerB = 4,
			BaseValue0 = 10,
			BaseSpan = 20,
			BaseStatA = 80,
			BaseStatC = 30,
			ScaledValue0 = 10,
			ScaledSpan = 20,
			MirroredStatA = 100,
			ScaledStatC = 30,
		};

		int ret2 = s2.ClearEffectsByStage(2);
		Assert.Equal(v.GetProperty("clearRet2").GetInt32(), ret2);
		Assert.Equal(v.GetProperty("clear2Flags48").GetInt32(), s2.Flags48);
		Assert.Equal(v.GetProperty("clear2KindB").GetInt32(), s2.EffectKindB);
		Assert.Equal(Convert.FromHexString(v.GetProperty("clear2ShortsHex").GetString()!), PackCombatShorts(s2));
	}

	[Fact]
	public void MenuNavigationInput_Poll_MatchesUnicornGolden()
	{
		MenuNavigationInput.ResetGlobals();
		MenuNavigationInput.Ports[0].AnalogX = -200;

		JsonElement v = GoldenVectors.Load("0065A5F0.json")[0];
		JsonElement[] frames = v.GetProperty("navFrames").EnumerateArray().ToArray();

		for (int i = 0; i < frames.Length; i++)
		{
			if (i == 8)
				MenuNavigationInput.Ports[0].AnalogX = 0;

			int ret = MenuNavigationInput.Poll();
			JsonElement expected = frames[i];
			Assert.Equal(expected.GetProperty("ret").GetInt32(), ret);
			Assert.Equal(expected.GetProperty("repeatDir").GetUInt32(), MenuNavigationInput.RepeatDirection);
			Assert.Equal(expected.GetProperty("repeatTimer").GetInt32(), MenuNavigationInput.RepeatTimer);
			Assert.Equal(expected.GetProperty("held").GetUInt32(), MenuNavigationInput.HeldButtons);
			Assert.Equal(expected.GetProperty("pressed").GetUInt32(), MenuNavigationInput.PressedButtons);
			Assert.Equal(expected.GetProperty("repeatButtons").GetUInt32(), MenuNavigationInput.RepeatButtons);
		}
	}

	[Fact]
	public void PaletteSlotAnimator_Update_MatchesUnicornGolden()
	{
		PaletteSlotAnimator.ResetGlobals();
		PaletteBarOwner owner = new() { CurrentPage = 1 };
		owner.BasePages[2] = 10;
		PaletteSlotAnimator.Owner = owner;

		(uint tpage, float alpha, uint fl)[] setup =
		[
			(10u, 0.5f, 1u),
			(11u, 0.98f, 1u),
			(12u, 0.25f, 0u),
			(13u, 0.4f, 1u),
		];
		for (int i = 0; i < PaletteSlotAnimator.SlotCount; i++)
		{
			PaletteSlotAnimator.Slots[i].SlotIndex = setup[i].tpage;
			PaletteSlotAnimator.Slots[i].FadeAlpha = setup[i].alpha;
			PaletteSlotAnimator.Slots[i].Flags = setup[i].fl;
		}

		PaletteSlotAnimator.Update();

		byte[] expected = Convert.FromHexString(GoldenVectors.Load("0065A5F0.json")[0].GetProperty("paletteSlotsHex").GetString()!);
		for (int i = 0; i < PaletteSlotAnimator.SlotCount; i++)
		{
			int off = i * 44;
			PaletteSlotView actual = PaletteSlotAnimator.Slots[i];
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(off + 0x00, 4)), actual.IconX);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(off + 0x04, 4)), actual.IconY);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(off + 0x08, 4)), actual.ScreenX);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(off + 0x0C, 4)), actual.ScreenY);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(off + 0x20, 4)), actual.FadeAlpha);
		}
	}

	[Fact]
	public void AmbientFlockController_Step_MatchesUnicornGolden()
	{
		FieldEntityRegistry.Reset();
		PlayerCharacter.ResetGlobals();
		Scene2TransitionOverlay.Reset();
		Scene2TransitionOverlay.DisplayId = 0;
		PlayerCharacter.Slots[0] = PlayerCharacter.Create(0, new Vector3(5.0f, 0.0f, 5.0f), 0, PlayerAnimationSet.Empty);
		AmbientFlockController.StageWingPreset = 1;

		AmbientFlockBoid boid = new()
		{
			Position = new Vector3(0.0f, 0.0f, 0.0f),
			HomePosition = new Vector3(0.0f, 0.0f, 0.0f),
			Velocity = new Vector3(0.1f, 0.0f, 0.2f),
			HomeYawDelta = 100,
			WingPhase = 19.8f,
			Heading = 256,
			TargetHeading = 512,
			Variant = 1,
			Cooldown = 0,
			Reserved34 = 77,
			ReturningHome = 0,
		};

		AmbientFlockController controller = new()
		{
			FlockOrigin = new Vector3(0.0f, 0.0f, 0.0f),
			FlockHeading = 128,
			BoundsHalfExtent = new Vector3(20.0f, 20.0f, 20.0f),
			FrameIndex = 0,
			Boids = [boid],
		};

		controller.Step(static () => 0x4000);

		JsonElement v = GoldenVectors.Load("0065A5F0.json")[0];
		Assert.Equal(v.GetProperty("flockFrameAfter").GetInt32(), controller.FrameIndex);

		byte[] expectedBoid = Convert.FromHexString(v.GetProperty("flockBoid0Hex").GetString()!);
		byte[] actualBoid = new byte[68];
		WriteVector3(actualBoid.AsSpan(0, 12), boid.Position);
		WriteVector3(actualBoid.AsSpan(12, 12), boid.HomePosition);
		WriteVector3(actualBoid.AsSpan(24, 12), boid.Velocity);
		BinaryPrimitives.WriteInt32LittleEndian(actualBoid.AsSpan(36, 4), boid.HomeYawDelta);
		BinaryPrimitives.WriteInt32LittleEndian(actualBoid.AsSpan(40, 4), BitConverter.SingleToInt32Bits(boid.WingPhase));
		BinaryPrimitives.WriteInt16LittleEndian(actualBoid.AsSpan(44, 2), boid.Heading);
		BinaryPrimitives.WriteInt16LittleEndian(actualBoid.AsSpan(46, 2), boid.TargetHeading);
		BinaryPrimitives.WriteInt16LittleEndian(actualBoid.AsSpan(48, 2), boid.Variant);
		BinaryPrimitives.WriteInt16LittleEndian(actualBoid.AsSpan(50, 2), boid.Cooldown);
		BinaryPrimitives.WriteInt32LittleEndian(actualBoid.AsSpan(52, 4), boid.Reserved34);
		BinaryPrimitives.WriteInt32LittleEndian(actualBoid.AsSpan(56, 4), boid.ReturningHome);
		Assert.Equal(expectedBoid[..60], actualBoid[..60]);
	}

	private static byte[] PackCombatShorts(CombatActionState state)
	{
		byte[] bytes = new byte[16];
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0), state.BaseValue0);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(2), state.BaseSpan);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(4), state.BaseStatA);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(6), state.BaseStatC);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(8), state.ScaledValue0);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(10), state.ScaledSpan);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(12), state.MirroredStatA);
		BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(14), state.ScaledStatC);
		return bytes;
	}

	private static void WriteVector3(Span<byte> dest, Vector3 value)
	{
		BinaryPrimitives.WriteInt32LittleEndian(dest[..4], BitConverter.SingleToInt32Bits(value.X));
		BinaryPrimitives.WriteInt32LittleEndian(dest.Slice(4, 4), BitConverter.SingleToInt32Bits(value.Y));
		BinaryPrimitives.WriteInt32LittleEndian(dest.Slice(8, 4), BitConverter.SingleToInt32Bits(value.Z));
	}
}
