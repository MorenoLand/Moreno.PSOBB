using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 72 (<see cref="PartnerTechniqueApplier"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch72GoldenTests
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
	public void PartnerTechniqueApplier_MatchesUnicornGolden()
	{
		JsonElement[] vectors = GoldenVectors.Load("007AE924.json");
		foreach (JsonElement vector in vectors)
		{
			int flags = vector.GetProperty("flags").GetInt32();
			byte levelA = (byte)vector.GetProperty("levelA").GetInt32();
			byte levelB = (byte)vector.GetProperty("levelB").GetInt32();
			byte[] context = PartnerState(3, 4, 9, 0);
			PartnerTechniqueApplier applier = new()
			{
				Flags = flags,
				LevelA = levelA,
				LevelB = levelB,
				Context = context,
			};
			byte ret = applier.Apply();

			Assert.Equal(levelB, ret);
			Assert.Equal(Convert.FromHexString(vector.GetProperty("storeHex").GetString()!), Window(context, 0x4A8, 8));
			Assert.Equal(Convert.FromHexString(vector.GetProperty("pairHex").GetString()!), Window(context, 1212, 9));
			Assert.Equal(Convert.FromHexString(vector.GetProperty("tailHex").GetString()!), Window(context, 1227, 2));
		}
	}
}
