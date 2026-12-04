using System.Text.Json;
using PsoBB.Game;
using PsoBB.Input;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Unicorn golden verification for Batch 63 <see cref="KeyboardActionMapper"/> and
/// <see cref="KeyboardKeyState"/> active input action evaluation
/// (<c>0x00708BD4</c>, <c>0x0078F380</c>, <c>0x007917B8</c>, <c>0x00791B34</c>, <c>0x00791B48</c>, <c>0x007BFCE4</c>..<c>0x007C00DC</c>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch63GoldenTests : IDisposable
{
	public GameplayBatch63GoldenTests() => ResetAll();

	public void Dispose() => ResetAll();

	private static void ResetAll()
	{
		KeyboardActionMapper.ResetGlobals();
		KeyboardKeyState.Reset();
		ControllerButtonState.Reset();
	}

	[Fact]
	public void Batch63_KeyboardActionMapper_MatchesUnicornGolden()
	{
		foreach (JsonElement vc in GoldenVectors.Load("00708BD4.json"))
		{
			ResetAll();
			// Match native psobb.exe 0x00A0F66C/0x00A0F670 globals used by Unicorn (ControllerButtonState.Reset retains legacy test defaults).
			ControllerButtonState.SourceBit2 = 0x00040000u;
			ControllerButtonState.SourceBit3 = 0x00080000u;
			string label = vc.GetProperty("label").GetString()!;

			KeyboardActionMapper.Locale = vc.GetProperty("locale").GetByte();
			KeyboardKeyState.GlobalScanFlag = vc.GetProperty("globalScanFlag").GetUInt32();
			KeyboardKeyState.ImeFlag = vc.GetProperty("imeFlag").GetByte();
			KeyboardKeyState.Active.Flags = vc.GetProperty("keyboardFlags").GetUInt32();

			foreach (JsonElement k in vc.GetProperty("bitKeys").EnumerateArray())
			{
				byte code = k.GetByte();
				KeyboardKeyState.Active.PressedBitmask[code >> 5] |= 1u << (code & 0x1F);
			}

			JsonElement lk = vc.GetProperty("listKeys");
			KeyboardKeyState.Active.Count = (byte)lk.GetArrayLength();
			for (int i = 0; i < KeyboardKeyState.Active.Count; i++)
				KeyboardKeyState.Active.Keys[i] = lk[i].GetByte();

			if (vc.GetProperty("hasProfile").GetBoolean())
			{
				KeyboardActionProfile profile = new();
				if (vc.GetProperty("hasCustomArray").GetBoolean())
				{
					KeyboardActionBinding[] custom = new KeyboardActionBinding[40];
					foreach (JsonElement b in vc.GetProperty("customBindings").EnumerateArray())
						custom[b[0].GetInt32()] = new(b[1].GetUInt32(), b[2].GetUInt32());
					profile.CustomBindings = custom;
				}
				KeyboardActionMapper.ActiveProfile = profile;
			}

			PauseOptionState opts = new() { Flags = vc.GetProperty("optionFlags").GetInt32() };
			uint outBit = 0;
			uint outLst = 0;
			KeyboardActionMapper.EvaluateGameplayActions(ref outBit, ref outLst, opts);

			Assert.True(vc.GetProperty("outBitmask").GetUInt32() == outBit, $"{label}.outBitmask expected 0x{vc.GetProperty("outBitmask").GetUInt32():X}, got 0x{outBit:X}");
			Assert.True(vc.GetProperty("outList").GetUInt32() == outLst, $"{label}.outList expected 0x{vc.GetProperty("outList").GetUInt32():X}, got 0x{outLst:X}");
			Assert.True(vc.GetProperty("cacheFlags").GetByte() == KeyboardActionMapper.LocaleCacheInitFlags, $"{label}.cacheFlags");
		}
	}
}
