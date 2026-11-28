using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using PsoBB.Chat;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 36 (<see cref="CausticWaterGrid"/>,
/// <see cref="RadialShockwaveEffect"/>, and <see cref="ChatBannerText"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch36GoldenTests : IDisposable
{
	public void Dispose()
	{
		CausticWaterGrid.ResetGlobals();
		RadialShockwaveEffect.ResetGlobals();
	}

	[Fact]
	public void CausticWaterGrid_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0050431A.json")[0];

		CausticWaterGrid.ResetGlobals();
		CausticWaterGrid.InitializeSineLut();
		Assert.NotNull(CausticWaterGrid.SineLut);
		Assert.Equal(CausticWaterGrid.SineTableLength, CausticWaterGrid.SineLut!.Length);

		byte[] expectedSinHead = Convert.FromHexString(v.GetProperty("sinLutHex").GetString()!);
		for (int i = 0; i < 16; i++)
			Assert.Equal(BitConverter.ToSingle(expectedSinHead.AsSpan(i * 4, 4)), CausticWaterGrid.SineLut[i]);
		Assert.Equal(CausticWaterGrid.SineLut[45], CausticWaterGrid.LookupSine(-45.7));

		ushort[] idxLut = new ushort[64 * 64];
		for (int i = 0; i < idxLut.Length; i++)
			idxLut[i] = (ushort)i;
		CausticWaterGrid.IndexLut = idxLut;

		ushort[] initialGrid = new ushort[4096];
		for (int i = 0; i < initialGrid.Length; i++)
			initialGrid[i] = unchecked((ushort)(((i * 3) & 0xFF) | (((i * 5) & 0xFF) << 8)));

		ushort[] offGrid = (ushort[])initialGrid.Clone();
		ushort retOff = CausticWaterGrid.StepIndexedUv(offGrid, 80, 40, 15, 42, 3);
		Assert.Equal(v.GetProperty("retOff").GetUInt16(), retOff);
		Assert.Equal(Convert.FromHexString(v.GetProperty("offGridSliceHex").GetString()!), UshortsToBytes(offGrid.AsSpan(0, 128)));
		Assert.Equal(Convert.FromHexString(v.GetProperty("offGridCornerHex").GetString()!), UshortsToBytes(offGrid.AsSpan(4096 - 8, 8)));

		ushort[] linGrid = (ushort[])initialGrid.Clone();
		ushort retLin = CausticWaterGrid.StepLinearUv(linGrid, 60, 30, 10, 25, 5);
		Assert.Equal(v.GetProperty("retLin").GetUInt16(), retLin);
		Assert.Equal(Convert.FromHexString(v.GetProperty("linGridSliceHex").GetString()!), UshortsToBytes(linGrid.AsSpan(0, 128)));
		Assert.Equal(Convert.FromHexString(v.GetProperty("linGridCornerHex").GetString()!), UshortsToBytes(linGrid.AsSpan(4096 - 8, 8)));

		float[]? released = CausticWaterGrid.ReleaseSineLut();
		Assert.NotNull(released);
		Assert.Null(CausticWaterGrid.SineLut);
	}

	[Fact]
	public void RadialShockwaveEffect_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0050431A.json")[0];

		RadialShockwaveEffect.ResetGlobals();
		RadialShockwaveEffect.InitializeTables(static () => 0x4000);

		byte[] expectedDirs = Convert.FromHexString(v.GetProperty("dirsHex").GetString()!);
		for (int i = 0; i < RadialShockwaveEffect.SegmentCount; i++)
		{
			Assert.Equal(BitConverter.ToSingle(expectedDirs.AsSpan(i * 12 + 0, 4)), RadialShockwaveEffect.Directions[i].X);
			Assert.Equal(BitConverter.ToSingle(expectedDirs.AsSpan(i * 12 + 4, 4)), RadialShockwaveEffect.Directions[i].Y);
			Assert.Equal(BitConverter.ToSingle(expectedDirs.AsSpan(i * 12 + 8, 4)), RadialShockwaveEffect.Directions[i].Z);
		}

		byte[] expectedPal = Convert.FromHexString(v.GetProperty("paletteHex").GetString()!);
		for (int i = 0; i < RadialShockwaveEffect.RingVertexCount; i++)
			Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(expectedPal.AsSpan(i * 4, 4)), RadialShockwaveEffect.PaletteColors[i]);

		RadialShockwaveEffect ring = new()
		{
			Flags = 0,
			Stage = 0,
			Alpha = 0.8f,
			ColorPhase = 2,
			SpinAngle = 1024,
			Radius = 5.0f,
			MaxRadius = 10.0f,
		};

		int ret1 = ring.Step();
		Assert.Equal(v.GetProperty("ringRet1").GetInt32(), ret1);
		AssertRingState(Convert.FromHexString(v.GetProperty("ringState1Hex").GetString()!), ring);

		int ret2 = ring.Step();
		Assert.Equal(v.GetProperty("ringRet2").GetInt32(), ret2);
		AssertRingState(Convert.FromHexString(v.GetProperty("ringState2Hex").GetString()!), ring);
	}

	[Fact]
	public void ChatBannerText_SetText_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0050431A.json")[0];

		ChatBannerText banner = new();
		Array.Fill(banner.Buffer, '\xEEEE');
		Assert.True(banner.SetText("Hello PSO\nWorld_12345678901234567890!"));

		byte[] actual = Encoding.Unicode.GetBytes(banner.Buffer);
		Assert.Equal(Convert.FromHexString(v.GetProperty("bannerSliceHex").GetString()!), actual);
		Assert.False(banner.SetText((string?)null));
	}

	private static byte[] UshortsToBytes(ReadOnlySpan<ushort> source)
	{
		byte[] bytes = new byte[source.Length * 2];
		for (int i = 0; i < source.Length; i++)
			BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * 2, 2), source[i]);
		return bytes;
	}

	private static void AssertRingState(byte[] expected, RadialShockwaveEffect ring)
	{
		Assert.Equal(BinaryPrimitives.ReadUInt16LittleEndian(expected.AsSpan(8, 2)), ring.Flags);
		Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expected.AsSpan(28, 4)), ring.Stage);
		Assert.Equal(BitConverter.ToSingle(expected.AsSpan(44, 4)), ring.Alpha);
		Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expected.AsSpan(48, 4)), ring.ColorPhase);
		Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expected.AsSpan(52, 4)), ring.SpinAngle);
		Assert.Equal(BitConverter.ToSingle(expected.AsSpan(56, 4)), ring.Radius);

		for (int i = 0; i < RadialShockwaveEffect.SegmentCount; i++)
		{
			int outerOff = 64 + i * 32;
			int innerOff = 80 + i * 32;
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(outerOff + 0, 4)), ring.OuterPositions[i].X);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(outerOff + 4, 4)), ring.OuterPositions[i].Y);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(outerOff + 8, 4)), ring.OuterPositions[i].Z);
			Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(expected.AsSpan(outerOff + 12, 4)), ring.VertexColors[i * 2]);

			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(innerOff + 0, 4)), ring.InnerPositions[i].X);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(innerOff + 4, 4)), ring.InnerPositions[i].Y);
			Assert.Equal(BitConverter.ToSingle(expected.AsSpan(innerOff + 8, 4)), ring.InnerPositions[i].Z);
			Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(expected.AsSpan(innerOff + 12, 4)), ring.VertexColors[i * 2 + 1]);
		}
	}
}
