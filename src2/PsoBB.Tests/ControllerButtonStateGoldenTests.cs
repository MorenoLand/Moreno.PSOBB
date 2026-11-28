using System.Text.Json;
using PsoBB.Input;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 24 (<see cref="ControllerButtonState"/> bitmasks and repeat scheduler).
/// </summary>
[Collection("Game state")]
public sealed class ControllerButtonStateGoldenTests : IDisposable
{
	public ControllerButtonStateGoldenTests() => ControllerButtonState.Reset();

	public void Dispose() => ControllerButtonState.Reset();

	private static void ApplyShippedMasks(JsonElement root)
	{
		uint[] masks = [.. root.GetProperty("masks").EnumerateArray().Select(e => e.GetUInt32())];
		uint[] aux = [.. root.GetProperty("auxMasks").EnumerateArray().Select(e => e.GetUInt32())];
		uint[] repeat = [.. root.GetProperty("repeatMasks").EnumerateArray().Select(e => e.GetUInt32())];
		ControllerButtonState.ClearMask0 = masks[0];
		ControllerButtonState.ClearMask1 = masks[1];
		ControllerButtonState.ClearMask2 = masks[2];
		ControllerButtonState.ClearMask3 = masks[3];
		ControllerButtonState.MapBit0 = masks[4];
		ControllerButtonState.MapBit1 = masks[5];
		ControllerButtonState.MapBit2 = masks[6];
		ControllerButtonState.MapBit3 = masks[7];
		ControllerButtonState.SourceBit0 = masks[8];
		ControllerButtonState.SourceBit1 = masks[9];
		ControllerButtonState.SourceBit2 = masks[10];
		ControllerButtonState.SourceBit3 = masks[11];
		ControllerButtonState.AuxiliaryMask0 = aux[0];
		ControllerButtonState.AuxiliaryMask1 = aux[1];
		ControllerButtonState.RepeatMask12 = repeat[0];
		ControllerButtonState.RepeatMask13 = repeat[1];
	}

	[Fact]
	public void BitmaskRemappersMatchTheMachineCode()
	{
		JsonElement root = GoldenVectors.Load("007C070C.json").Single();
		ApplyShippedMasks(root);

		foreach (JsonElement vector in root.GetProperty("cases").EnumerateArray())
		{
			uint rawMask = vector.GetProperty("rawMask").GetUInt32();
			Assert.Equal(vector.GetProperty("mapToClear").GetUInt32(), ControllerButtonState.MapToClearMasks(rawMask));
			Assert.Equal(vector.GetProperty("remapSourceOnly").GetUInt32(), ControllerButtonState.RemapSourceBitsOnly(rawMask));
			Assert.Equal(vector.GetProperty("expandMapped").GetUInt32(), ControllerButtonState.ExpandMappedBits(rawMask));
		}
	}

	[Fact]
	public void RepeatSchedulersCopyAndClearMatchTheMachineCode()
	{
		JsonElement masksRoot = GoldenVectors.Load("007C070C.json").Single();
		ApplyShippedMasks(masksRoot);

		JsonElement root = GoldenVectors.Load("007C09FC.json").Single();
		ControllerButtonState state = new() { DeviceIndex = 3, PreviousButtons = 0x55u, Buttons = 0x00000010u };
		state.HeldFrameCounters[0] = 13;
		state.HeldFrameCounters[12] = 17;

		foreach (JsonElement vector in root.GetProperty("cases").EnumerateArray())
		{
			uint mask = vector.GetProperty("mask").GetUInt32();
			int delay = vector.GetProperty("delay").GetInt32();
			int interval = vector.GetProperty("interval").GetInt32();

			Assert.Equal(vector.GetProperty("pressedOrRepeating").GetBoolean(), state.IsPressedOrRepeating(mask, delay, interval));
			Assert.Equal(vector.GetProperty("repeatingOnly").GetBoolean(), state.IsRepeating(mask, delay, interval));
		}

		uint copyRet = ControllerButtonState.CopyDefaultMappingMasks();
		Assert.Equal(root.GetProperty("copyReturn").GetUInt32(), copyRet);
		uint[] expectedCopied = [.. root.GetProperty("copiedMasks").EnumerateArray().Select(e => e.GetUInt32())];
		Assert.Equal(expectedCopied, ControllerButtonState.CopiedMappingMasks);

		int clrRet = state.ClearState();
		Assert.Equal(root.GetProperty("clearReturn").GetInt32(), clrRet);
		Assert.Equal(root.GetProperty("clearedDeviceIndex").GetInt32(), state.DeviceIndex);
		Assert.Equal(root.GetProperty("clearedButtons").GetUInt32(), state.Buttons);
		short[] expectedCounters = [.. root.GetProperty("clearedCounters").EnumerateArray().Select(e => (short)e.GetInt32())];
		Assert.Equal(expectedCounters, state.HeldFrameCounters);
	}

	[Fact]
	public void ClearAndExpandedRepeatSchedulersMatchTheMachineCode()
	{
		JsonElement masksRoot = GoldenVectors.Load("007C070C.json").Single();
		ApplyShippedMasks(masksRoot);
		JsonElement root = GoldenVectors.Load("007AAC60.json").Single();

		ControllerButtonState state = new();
		state.HeldFrameCounters[4] = 13;
		state.HeldFrameCounters[8] = 17;
		foreach (JsonElement vector in root.GetProperty("buttonCases").EnumerateArray())
		{
			uint mask = vector.GetProperty("mask").GetUInt32();
			int delay = vector.GetProperty("delay").GetInt32();
			int interval = vector.GetProperty("interval").GetInt32();
			Assert.Equal(vector.GetProperty("clearMatched").GetBoolean(), state.IsClearMappedPressedOrRepeating(mask, delay, interval));
			Assert.Equal(vector.GetProperty("expandedMatched").GetBoolean(), state.IsExpandedPressedOrRepeating(mask, delay, interval));
		}
	}
}
