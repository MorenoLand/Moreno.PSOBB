using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Gui;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 34 (<see cref="GroundCollisionTracer.TraceSphereSweep"/>,
/// <see cref="FieldItemPool"/>, <see cref="CombatActionState"/>, and <see cref="HexOverlayWalker"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch34GoldenTests : IDisposable
{
	public void Dispose()
	{
		GroundCollisionTracer.ResetGlobals();
		FieldItemPool.ResetGlobals();
	}

	[Fact]
	public void TraceSphereSweep_MatchesUnicornGolden()
	{
		GroundCollisionTracer.ResetGlobals();
		CollisionSector sec0 = new()
		{
			Center = new Vector3(0.0f, 0.0f, 0.0f),
			Radius = 20.0f,
			Flags = 0x01u,
			Vertices =
			[
				new Vector3(3.0f, -5.0f, -5.0f),
				new Vector3(3.0f, 5.0f, 5.0f),
				new Vector3(3.0f, -5.0f, 5.0f),
				new Vector3(-5.0f, -5.0f, 6.0f),
				new Vector3(5.0f, 5.0f, 6.0f),
				new Vector3(5.0f, -5.0f, 6.0f),
			],
			Triangles =
			[
				new CollisionTriangle(0, 1, 2, 0x01, new Vector3(-1.0f, 0.0f, 0.0f), new Vector3(3.0f, 0.0f, 0.0f), 10.0f),
				new CollisionTriangle(3, 4, 5, 0x01, new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, 0.0f, 6.0f), 10.0f),
			],
		};
		CollisionSector sec1 = new()
		{
			Center = new Vector3(500.0f, 0.0f, 0.0f),
			Radius = 5.0f,
			Flags = 0x01u,
		};
		GroundCollisionTracer.StageSectors = [sec0, sec1];

		JsonElement v = GoldenVectors.Load("00780FC0.json")[0];
		SphereSweepResult? hitResult = GroundCollisionTracer.TraceSphereSweep(new SphereSweepQuery
		{
			Center = new Vector3(0.0f, 0.0f, 0.0f),
			Radius = 2.0f,
			LayerMask = 0x01u,
			Offsets = [new Vector3(0.0f, 0.0f, 8.0f), new Vector3(5.0f, 0.0f, 0.0f)],
		});

		Assert.Equal(v.GetProperty("sweepNonNull").GetBoolean(), hitResult is not null);
		Assert.Equal(v.GetProperty("hitFlag").GetBoolean(), hitResult!.Hit);
		Assert.Equal(v.GetProperty("bestIndex").GetInt32(), hitResult.BestIndex);
		Assert.Equal(
			BitConverter.SingleToInt32Bits(v.GetProperty("bestNormalProjection").GetSingle()),
			BitConverter.SingleToInt32Bits(hitResult.BestNormalProjection));

		byte[] expectedHits = Convert.FromHexString(v.GetProperty("hitsHex").GetString()!);
		for (int i = 0; i < 2; i++)
		{
			GroundHitSlot actual = hitResult.Hits[i];
			int b = i * 28;
			Assert.Equal(BitConverter.ToSingle(expectedHits.AsSpan(b + 0, 4)), actual.Position.X);
			Assert.Equal(BitConverter.ToSingle(expectedHits.AsSpan(b + 4, 4)), actual.Position.Y);
			Assert.Equal(BitConverter.ToSingle(expectedHits.AsSpan(b + 8, 4)), actual.Position.Z);
			Assert.Equal(BitConverter.ToSingle(expectedHits.AsSpan(b + 12, 4)), actual.Normal.X);
			Assert.Equal(BitConverter.ToSingle(expectedHits.AsSpan(b + 16, 4)), actual.Normal.Y);
			Assert.Equal(BitConverter.ToSingle(expectedHits.AsSpan(b + 20, 4)), actual.Normal.Z);
			Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(expectedHits.AsSpan(b + 24, 4)), actual.Flags);
		}

		SphereSweepResult? missResult = GroundCollisionTracer.TraceSphereSweep(new SphereSweepQuery
		{
			Center = new Vector3(0.0f, 0.0f, 0.0f),
			Radius = 2.0f,
			LayerMask = 0x80u,
			Offsets = [new Vector3(0.0f, 0.0f, 8.0f), new Vector3(5.0f, 0.0f, 0.0f)],
		});
		Assert.Equal(v.GetProperty("sweepMissNull").GetBoolean(), missResult is null);
	}

	[Fact]
	public void FieldItemPool_ResetAndInitialize_MatchUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00780FC0.json")[0];
		FieldItemPool.ResetGlobals();
		FieldItemPool.Initialize();
		Assert.NotNull(FieldItemPool.PoolBuffer);
		Assert.Equal(FieldItemPool.TotalBufferBytes, FieldItemPool.PoolBuffer!.Length);

		Array.Fill(FieldItemPool.PoolBuffer, (byte)0xAA);
		Array.Fill(FieldItemPool.RoomWriteCursors!, 11);
		Array.Fill(FieldItemPool.RoomItemCounts!, (short)22);
		FieldItemPool.ActiveState = 99;

		int[]? cursors = FieldItemPool.Reset();
		Assert.NotNull(cursors);

		byte[] expectedSlot0 = Convert.FromHexString(v.GetProperty("poolSlot0Hex").GetString()!);
		byte[] expectedSlotLast = Convert.FromHexString(v.GetProperty("poolSlotLastHex").GetString()!);
		Assert.Equal(expectedSlot0, FieldItemPool.PoolBuffer.AsSpan(0, 36).ToArray());
		Assert.Equal(expectedSlotLast, FieldItemPool.PoolBuffer.AsSpan(3455 * 36, 36).ToArray());

		int[] expectedOffsets = v.GetProperty("poolRoomOffsets").EnumerateArray().Select(e => e.GetInt32()).ToArray();
		Assert.Equal(expectedOffsets, FieldItemPool.RoomSlices!.Select(s => s.Offset).ToArray());
		Assert.Equal(v.GetProperty("poolCursors").EnumerateArray().Select(e => e.GetInt32()).ToArray(), FieldItemPool.RoomWriteCursors!);
		Assert.Equal(v.GetProperty("poolCounts").EnumerateArray().Select(e => e.GetInt16()).ToArray(), FieldItemPool.RoomItemCounts!);
		Assert.Equal(v.GetProperty("poolActiveAfter").GetInt32(), FieldItemPool.ActiveState);
	}

	[Fact]
	public void CombatActionState_ConfigureWindow_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00780FC0.json")[0];

		CombatActionState state = new()
		{
			PrimaryScale = 0.5f,
			SecondaryScale = 0.25f,
			HorizontalBias = 12,
			VerticalBias = -8,
		};
		CombatActionTemplate tmpl = new()
		{
			Short0 = 100,
			Short1 = 20,
			Short2 = -15,
			Short3 = 35,
			Short4 = 10,
			Short5 = 45,
			Short6 = 7,
			BaseOffset = 200,
		};
		CombatSourceSpan span = new() { Min = 30, Max = 85, Bonus = 15 };
		short[] targetStats = [50, 11, 12, 13, 14, 15, 0, 0, 0, 0, 0, 0, 0, 0, -5];

		bool ok1 = state.ConfigureWindow(tmpl, span, targetStats, 0.5f, 1.5f);
		Assert.Equal(v.GetProperty("actionOk1").GetBoolean(), ok1);

		byte[] actual1Slice1 = new byte[28];
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(0), state.HorizontalValue);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(2), state.VerticalValue);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(4), state.HorizontalBias);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(6), state.VerticalBias);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(8), state.BaseValue0);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(10), state.BaseSpan);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(12), state.BaseStatA);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(14), state.BaseStatC);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(16), state.ScaledValue0);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(18), state.ScaledSpan);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(20), state.MirroredStatA);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(22), state.ScaledStatC);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(24), state.ScaledAngle);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice1.AsSpan(26), state.ActionKind);
		Assert.Equal(Convert.FromHexString(v.GetProperty("action1Slice1Hex").GetString()!), actual1Slice1);

		byte[] actual1Slice2 = new byte[14];
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(0), state.TargetWord1);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(2), state.TargetWord3);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(4), state.TargetWord2);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(6), state.TargetWord5);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(8), state.TargetWord4);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(10), state.InitialHorizontalValue);
		BinaryPrimitives.WriteInt16LittleEndian(actual1Slice2.AsSpan(12), state.InitialVerticalValue);
		Assert.Equal(Convert.FromHexString(v.GetProperty("action1Slice2Hex").GetString()!), actual1Slice2);

		state.Flags |= CombatActionState.SuppressVerticalBit;
		bool ok2 = state.ConfigureWindow(null, null, null, 0.75f, 2.0f);
		Assert.Equal(v.GetProperty("actionOk2").GetBoolean(), ok2);

		byte[] actual2 = new byte[32];
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(0), state.HorizontalValue);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(2), state.VerticalValue);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(4), state.HorizontalBias);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(6), state.VerticalBias);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(8), state.BaseValue0);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(10), state.BaseSpan);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(12), state.BaseStatA);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(14), state.BaseStatC);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(16), state.ScaledValue0);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(18), state.ScaledSpan);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(20), state.MirroredStatA);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(22), state.ScaledStatC);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(24), state.ScaledAngle);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(26), state.ActionKind);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(28), state.InitialHorizontalValue);
		BinaryPrimitives.WriteInt16LittleEndian(actual2.AsSpan(30), state.InitialVerticalValue);
		Assert.Equal(Convert.FromHexString(v.GetProperty("action2SliceHex").GetString()!), actual2);
	}

	[Fact]
	public void HexOverlayWalker_Step_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00780FC0.json")[0];

		HexOverlayWalker w1 = new() { StepAccumulator = 0.25f };
		w1.Trail[0] = new HexGridCoord { X = 3, Y = 2 };
		w1.Trail[1] = new HexGridCoord { X = 2, Y = 2 };

		w1.Step(0.5f, static () => 0);
		Assert.Equal(v.GetProperty("walkAAccum").GetSingle(), w1.StepAccumulator);

		w1.Step(0.9f, static () => 0);
		Assert.Equal(v.GetProperty("walkBAccum").GetSingle(), w1.StepAccumulator);
		byte[] actualB = new byte[16];
		for (int i = 0; i < 4; i++)
		{
			BinaryPrimitives.WriteInt16LittleEndian(actualB.AsSpan(i * 4), w1.Trail[i].X);
			BinaryPrimitives.WriteInt16LittleEndian(actualB.AsSpan(i * 4 + 2), w1.Trail[i].Y);
		}
		Assert.Equal(Convert.FromHexString(v.GetProperty("walkBTrailHeadHex").GetString()!), actualB);

		HexOverlayWalker wC = new() { StepAccumulator = 1.0f };
		wC.Trail[0] = new HexGridCoord { X = 0, Y = 0 };
		wC.Trail[1] = new HexGridCoord { X = 1, Y = 0 };
		wC.Step(0.2f, static () => 0);
		byte[] actualC = new byte[12];
		for (int i = 0; i < 3; i++)
		{
			BinaryPrimitives.WriteInt16LittleEndian(actualC.AsSpan(i * 4), wC.Trail[i].X);
			BinaryPrimitives.WriteInt16LittleEndian(actualC.AsSpan(i * 4 + 2), wC.Trail[i].Y);
		}
		Assert.Equal(Convert.FromHexString(v.GetProperty("walkCTrailHeadHex").GetString()!), actualC);
	}
}
