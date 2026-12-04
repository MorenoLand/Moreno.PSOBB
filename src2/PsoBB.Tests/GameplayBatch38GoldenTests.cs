using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 38 (<see cref="GroundCollisionTracer.TraceSegment"/>,
/// <see cref="GroundCollisionTracer.TraceWallSegment"/>, <see cref="CausticWaterGrid.ScrollAndStepUv"/>,
/// <see cref="PrcCipher.TransformSubtractive"/>, and <see cref="SavePermutationCipher"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch38GoldenTests : IDisposable
{
	public void Dispose()
	{
		GroundCollisionTracer.ResetGlobals();
		CausticWaterGrid.ResetGlobals();
		SavePermutationCipher.ResetGlobals();
	}

	[Fact]
	public void GroundCollisionTracer_SegmentAndWall_MatchUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0077FFFC.json")[0];

		GroundCollisionTracer.ResetGlobals();
		CollisionSector sector = new()
		{
			Center = new Vector3(0.0f, 5.0f, 0.0f),
			Radius = 25.0f,
			Flags = 0x8026u,
			Vertices =
			[
				new Vector3(0.0f, 5.0f, 10.0f),
				new Vector3(10.0f, 5.0f, -10.0f),
				new Vector3(-10.0f, 5.0f, -10.0f),
				new Vector3(0.0f, 12.0f, 10.0f),
				new Vector3(10.0f, 12.0f, -10.0f),
				new Vector3(-10.0f, 12.0f, -10.0f),
				new Vector3(0.0f, 10.0f, 0.0f),
				new Vector3(10.0f, 0.0f, 0.0f),
				new Vector3(-10.0f, 0.0f, 0.0f),
			],
			Triangles =
			[
				new CollisionTriangle(0, 1, 2, 0x0024, new Vector3(0.0f, 1.0f, 0.0f), new Vector3(0.0f, 5.0f, 0.0f), 20.0f),
				new CollisionTriangle(3, 4, 5, 0x0002, new Vector3(0.0f, 1.0f, 0.0f), new Vector3(0.0f, 12.0f, 0.0f), 20.0f),
				new CollisionTriangle(6, 7, 8, 0x8000, new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, 5.0f, 0.0f), 20.0f),
			],
		};
		GroundCollisionTracer.StageSectors = [sector, null];

		GroundHitSlot[]? segHit = GroundCollisionTracer.TraceSegment(new Vector3(1.0f, 20.0f, 1.0f), new Vector3(1.0f, 0.0f, 1.0f), 0x0026u);
		Assert.Equal(v.GetProperty("segHitFound").GetBoolean(), segHit is not null);
		Assert.Equal(v.GetProperty("segHitMask").GetUInt32(), GroundCollisionTracer.HitMask);
		Assert.Equal(Convert.FromHexString(v.GetProperty("segHitSlotHex").GetString()!), PackHitSlot(segHit![0]));

		GroundHitSlot[]? segMiss = GroundCollisionTracer.TraceSegment(new Vector3(500.0f, 20.0f, 500.0f), new Vector3(500.0f, 0.0f, 500.0f), 0x0026u);
		Assert.Equal(v.GetProperty("segMissFound").GetBoolean(), segMiss is not null);

		GroundHitSlot[]? wallHit = GroundCollisionTracer.TraceWallSegment(new Vector3(1.0f, 5.0f, -5.0f), new Vector3(1.0f, 5.0f, 5.0f));
		Assert.Equal(v.GetProperty("wallHitFound").GetBoolean(), wallHit is not null);
		Assert.Equal(v.GetProperty("wallHitMask").GetUInt32(), GroundCollisionTracer.HitMask);
		Assert.Equal(Convert.FromHexString(v.GetProperty("wallHitSlotHex").GetString()!), PackHitSlot(wallHit![0]));

		GroundHitSlot[]? wallMiss = GroundCollisionTracer.TraceWallSegment(new Vector3(1.0f, 5.0f, -5.0f), new Vector3(1.0f, 5.0f, -1.0f));
		Assert.Equal(v.GetProperty("wallMissFound").GetBoolean(), wallMiss is not null);
	}

	[Fact]
	public void CausticWaterGrid_ScrollAndStepUv_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0077FFFC.json")[0];

		CausticWaterGrid.ResetGlobals();
		CausticWaterGrid.InitializeSineLut();
		ushort[] idxLut = new ushort[64 * 64];
		for (int r = 0; r < 64; r++)
		{
			for (int c = 0; c < 64; c++)
				idxLut[r * 64 + c] = (ushort)(r * 64 + c);
		}
		CausticWaterGrid.IndexLut = idxLut;

		ushort[] grid1 = BuildInitialGrid();
		int ret1 = CausticWaterGrid.ScrollAndStepUv(grid1, 5, 3, 90, 75);
		Assert.Equal(v.GetProperty("scrollRet1").GetInt32(), ret1);
		Assert.Equal(Convert.FromHexString(v.GetProperty("scrollGrid1Hex").GetString()!), PackUshorts(grid1));

		ushort[] grid2 = BuildInitialGrid();
		int ret2 = CausticWaterGrid.ScrollAndStepUv(grid2, 0, 0, 120, 45);
		Assert.Equal(v.GetProperty("scrollRet2").GetInt32(), ret2);
		Assert.Equal(Convert.FromHexString(v.GetProperty("scrollGrid2Hex").GetString()!), PackUshorts(grid2));
	}

	[Fact]
	public void PrcAndSavePermutationCipher_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0077FFFC.json")[0];

		byte[] plain = Convert.FromHexString(v.GetProperty("permPlainHex").GetString()!);
		byte[] expectedSub = Convert.FromHexString(v.GetProperty("subCipherHex").GetString()!);

		PrcCipher cipher = new();
		cipher.Initialize(0x13572468u);
		byte[] actualSub = plain.AsSpan(0, 64).ToArray();
		cipher.TransformSubtractive(actualSub);
		Assert.Equal(expectedSub, actualSub);

		// Subtractive transform with a reseeded stream is self-inverse.
		cipher.Initialize(0x13572468u);
		cipher.TransformSubtractive(actualSub);
		Assert.Equal(plain.AsSpan(0, 64).ToArray(), actualSub);

		SavePermutationCipher.ResetGlobals();
		PrcCipher sboxCipher = new();
		sboxCipher.Initialize(0x9ABCDEF0u);
		SavePermutationCipher.InitializeTables(sboxCipher);
		Assert.Equal(Convert.FromHexString(v.GetProperty("fwdBoxHex").GetString()!), SavePermutationCipher.ForwardBox);
		Assert.Equal(Convert.FromHexString(v.GetProperty("invBoxHex").GetString()!), SavePermutationCipher.InverseBox);

		byte[] encrypted = new byte[plain.Length];
		SavePermutationCipher.EncryptBlocks(plain, encrypted);
		Assert.Equal(Convert.FromHexString(v.GetProperty("permEncHex").GetString()!), encrypted);

		byte[] decrypted = new byte[plain.Length];
		SavePermutationCipher.DecryptBlocks(encrypted, decrypted);
		Assert.Equal(Convert.FromHexString(v.GetProperty("permDecHex").GetString()!), decrypted);
		Assert.Equal(plain, decrypted);
	}

	private static ushort[] BuildInitialGrid()
	{
		ushort[] grid = new ushort[4096];
		for (int i = 0; i < grid.Length; i++)
			grid[i] = (ushort)(((i * 7 + 11) & 0xFF) | (((i * 13 + 3) & 0xFF) << 8));
		return grid;
	}

	private static byte[] PackHitSlot(GroundHitSlot slot)
	{
		byte[] buf = new byte[28];
		WriteSingle(buf.AsSpan(0, 4), slot.Position.X);
		WriteSingle(buf.AsSpan(4, 4), slot.Position.Y);
		WriteSingle(buf.AsSpan(8, 4), slot.Position.Z);
		WriteSingle(buf.AsSpan(12, 4), slot.Normal.X);
		WriteSingle(buf.AsSpan(16, 4), slot.Normal.Y);
		WriteSingle(buf.AsSpan(20, 4), slot.Normal.Z);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(24, 4), slot.Flags);
		return buf;
	}

	private static byte[] PackUshorts(ushort[] values)
	{
		byte[] buf = new byte[values.Length * 2];
		for (int i = 0; i < values.Length; i++)
			BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(i * 2, 2), values[i]);
		return buf;
	}

	private static void WriteSingle(Span<byte> dest, float value) =>
		BinaryPrimitives.WriteInt32LittleEndian(dest, BitConverter.SingleToInt32Bits(value));
}
