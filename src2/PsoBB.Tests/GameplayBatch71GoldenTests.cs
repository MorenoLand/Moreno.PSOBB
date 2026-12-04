using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 71 (<see cref="PartnerTechniqueLevels"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch71GoldenTests
{
	private const int ContextSize = 0x600;

	private static byte[] PartnerState(short mode, params byte[] thresholds)
	{
		byte[] context = new byte[ContextSize];
		BinaryPrimitives.WriteInt16LittleEndian(context.AsSpan(0x32C), mode);
		for (int i = 0; i < 20; i++)
			context[0x4A8 + i] = 0x77;
		for (int i = 0; i < thresholds.Length; i++)
			context[0x4BC + i] = thresholds[i];
		return context;
	}

	private static byte[] Window(byte[] context, int offset, int length)
	{
		byte[] window = new byte[length];
		Array.Copy(context, offset, window, 0, length);
		return window;
	}

	[Fact]
	public void PartnerTechniqueLevels_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("00699FD8.json");
		foreach (JsonElement vector in vectors)
		{
			int entry = vector.GetProperty("entry").GetInt32();
			short mode = (short)vector.GetProperty("mode").GetInt32();
			byte level = (byte)vector.GetProperty("level").GetInt32();
			short index = (short)vector.GetProperty("index").GetInt32();
			byte[] context = PartnerState(mode, 4, 9, 0);
			byte[] expectedStore = Convert.FromHexString(vector.GetProperty("storeHex").GetString()!);

			if (entry == 0x00699FD8)
			{
				byte effective = PartnerTechniqueLevels.SetLevel(context, level, index);
				Assert.Equal(expectedStore, Window(context, 0x4A8, 8));
				Assert.Equal(expectedStore[index], effective);
			}
			else if (entry == 0x006ACF64)
			{
				byte written = PartnerTechniqueLevels.WriteLevel(context, index, level);
				Assert.Equal(level, written);
				Assert.Equal(expectedStore, Window(context, 0x48, 56));
			}
			else
			{
				Assert.Equal(level == 255, PartnerTechniqueLevels.IsUnsetLevel(level));
			}
		}
	}
}
