using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 42 (<see cref="BlastInitialState"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch42GoldenTests : IDisposable
{
	public void Dispose() => BlastInitialState.ResetGlobals();

	[Fact]
	public void BlastInitialState_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("0068304C.json")[0];
		BlastInitialState.ResetGlobals();

		BlastInitialState.ResetPrimaryScales();
		BlastInitialState.ResetSecondaryScales();
		BlastInitialState.ResetTertiaryScales();

		JsonElement scales = v.GetProperty("scales");
		Assert.Equal(scales[0].EnumerateArray().Select(static x => x.GetSingle()).ToArray(), BlastInitialState.PrimaryScales);
		Assert.Equal(scales[1].EnumerateArray().Select(static x => x.GetSingle()).ToArray(), BlastInitialState.SecondaryScales);
		Assert.Equal(scales[2].EnumerateArray().Select(static x => x.GetSingle()).ToArray(), BlastInitialState.TertiaryScales);

		BlastInitialState.ViewportScale = 0x7A;
		BlastInitialState.ClearViewportScale();
		Assert.Equal(v.GetProperty("viewportScale").GetInt32(), BlastInitialState.ViewportScale);

		BlastSubObject sub1 = new();
		Array.Fill(sub1.State, (byte)0xCD);
		BlastInitialState.ClearViewportState(sub1);
		Assert.Equal(Convert.FromHexString(v.GetProperty("clearViewportHex").GetString()!), sub1.State.AsSpan(0x180, 16).ToArray());

		BlastSubObject sub2 = new();
		Array.Fill(sub2.State, (byte)0xCD);
		BlastInitialState.ClearSecondaryViewportState(sub2);
		Assert.Equal(Convert.FromHexString(v.GetProperty("clearSecondaryViewportHex").GetString()!), sub2.State.AsSpan(0x184, 16).ToArray());

		BlastSubObject subInit = new();
		Array.Fill(subInit.State, (byte)0xCD);
		int linkedCalls = 0;
		BlastInitialState.InitializeSubObject(subInit, () => linkedCalls++);
		Assert.Equal(1, linkedCalls);
		Assert.Equal(Convert.FromHexString(v.GetProperty("initStateHex").GetString()!), subInit.State.AsSpan(0, 0x180).ToArray());
	}
}
