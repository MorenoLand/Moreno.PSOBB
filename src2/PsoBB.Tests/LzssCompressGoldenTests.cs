using System.Text.Json;
using PsoBB.Data;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for <see cref="LzssCodec.Compress"/> (<c>0x007A47DC</c>) and
/// <see cref="LzssCodec.InitTree"/> (<c>0x007A5E30</c>).
/// </summary>
public sealed class LzssCompressGoldenTests
{
	[Fact]
	public void LzssCompress_AndRoundTrip_MatchUnicornGolden()
	{
		LzssCodec codec = new();
		byte[] output = new byte[1024];
		byte[] roundTrip = new byte[1024];

		foreach (JsonElement item in GoldenVectors.Load("007A47DC.json"))
		{
			byte[] input = Convert.FromHexString(item.GetProperty("inputHex").GetString()!);
			int expectedLen = item.GetProperty("outputLen").GetInt32();
			byte[] expectedBytes = Convert.FromHexString(item.GetProperty("outputHex").GetString()!);

			int actualLen = codec.Compress(input, output);
			Assert.Equal(expectedLen, actualLen);
			Assert.Equal(expectedBytes, output.AsSpan(0, actualLen).ToArray());

			if (input.Length > 0)
			{
				int decLen = codec.Decompress(output.AsSpan(0, actualLen), roundTrip);
				Assert.Equal(input.Length, decLen);
				Assert.Equal(input, roundTrip.AsSpan(0, decLen).ToArray());
			}
		}
	}
}
