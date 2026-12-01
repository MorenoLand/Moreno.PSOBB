using System;
using PsoBB.Core;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class LowRangeGoldenTests
{
	private sealed class EndingCreditsHost(LowRangeVector machine) : RecordingObjectHost(machine), IEndingCreditsHost
	{
		public int Build { get; set; }
		public uint Loaded { get; set; }
		public int Unqueued { get; set; }

		// The generator's ctype stubs answer from C-locale tables: upper 1, lower 2, digit 4, alnum their union.
		private static int Upper(int c) => c is >= 'A' and <= 'Z' ? 1 : 0;
		private static int Lower(int c) => c is >= 'a' and <= 'z' ? 2 : 0;
		private static int Digit(int c) => c is >= '0' and <= '9' ? 4 : 0;

		public int BuildMode() { Machine.Call(0x006DC358).Add(); return Build; }
		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => Machine.Call(0x0082DAB0).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void BindTextureListIfAny(uint list) => Machine.Call(0x0081A9B8).Arg(list).Add();
		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void LoadTextureList(uint name, uint list) => Machine.Call(0x0081A7D8).Arg(name).Arg(list).Data(name, 16).Add();
		public uint LoadDataFile(uint name) { Machine.Call(0x005B938C).Arg(name).Data(name, 16).Add(); return Loaded; }
		public void ReleaseDataFile(uint file) => Machine.Call(0x005B9BAC).Arg(file).Add();
		public void ResetBlendStates() => Machine.Call(0x007A9044).Add();
		public void BeginSprites(int mode) => Machine.Call(0x0082BB30).Ecx((uint)mode).Add();
		public void SelectTexture(int index, int color) => Machine.Call(0x0082BB60).Ecx((uint)index).Edx((uint)color).Add();
		public void DrawSprite(ReadOnlySpan<float> rectangle, uint argument) =>
			Machine.Call(0x0082B440).Ecx(LowRangeCall.Stack).Arg(argument).Data(rectangle).Add();
		public void DrawSpriteRecord(uint record, uint argument) =>
			Machine.Call(0x0082B440).Ecx(record).Arg(argument).Data(record, 32).Add();
		public void FlushSprites() => Machine.Call(0x004AC444).Add();
		public uint WidenText(uint text) { Machine.Call(0x007087DC).Arg(text).Data(text, 16).Add(); return 0x00A97920; }
		public void DrawWideText(float x, float y, uint depth, uint color, uint text) =>
			Machine.Call(0x00789248).Arg(x).Arg(y).Arg(depth).Arg(color).Arg(text).Add();
		public int IsUpper(int character) { Machine.Call(0x00858212).Arg(character).Add(); return Upper(character); }
		public int IsLower(int character) { Machine.Call(0x0085824C).Arg(character).Add(); return Lower(character); }
		public int IsDigit(int character) { Machine.Call(0x00858286).Arg(character).Add(); return Digit(character); }
		public int IsAlphanumeric(int character)
		{
			Machine.Call(0x00858339).Arg(character).Add();
			return Upper(character) | Lower(character) | Digit(character);
		}
		public int AllParentsUnqueued(uint instance) { Machine.Call(0x008173B4).Ecx(instance).Add(); return Unqueued; }
		public void SetFadeMode(uint instance, int mode) => Machine.Call(0x0040A080).Ecx(instance).Arg(mode).Add();
		public void SetRenderState(int index, int value) => Machine.Call(0x0082ACFC).Arg(index).Arg(value).Add();
		public void DrawLines(ReadOnlySpan<uint> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, uint depth, int mode) =>
			Machine.Call(0x0082B558).Arg(LowRangeCall.Stack).Arg(count).Arg(depth).Arg(mode)
				.Data([recordField8, (uint)recordCount]).Data(positions).Data(colors).Add();
		public void DrawPolygon(ReadOnlySpan<uint> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, uint depth, int mode) =>
			Machine.Call(0x0082B5D8).Arg(LowRangeCall.Stack).Arg(count).Arg(depth).Arg(mode)
				.Data([recordField8, (uint)recordCount]).Data(positions).Data(colors).Add();
	}

	[Fact]
	public void EndingCredits_MatchUnicornGolden()
	{
		LowRangeVector.Replay("0040906C_family.json", 75, m =>
		{
			var host = new EndingCreditsHost(m);
			uint Extra(string name) => m.Vector.GetProperty(name).GetUInt32();
			float Float(int index) => BitConverter.UInt32BitsToSingle(m.Arg(index));
			switch (m.Entry)
			{
				case 0x0040906C: EndingCredits.ResetScales(m); break;
				case 0x0040908C: EndingCredits.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x004090B0: EndingCredits.Destroy(m.Ecx, m, host); break;
				case 0x00409100:
					host.Build = (int)Extra("build");
					Assert.Equal(m.Eax, EndingCredits.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00409298: EndingCredits.Scroll(m.Ecx, m); break;
				case 0x00409404: EndingCredits.Draw(m.Ecx, m, host); break;
				case 0x00409938: EndingCredits.ReleaseResources(m, host); break;
				case 0x0040996C: EndingCredits.DrawGlyphText(Float(0), Float(1), m.Arg(2), m.Arg(3), m.Arg(4), m, host); break;
				case 0x00409C78: Assert.Equal(m.Eax, EndingCredits.IsFinished(m)); break;
				case 0x00409C80:
					host.Loaded = Extra("loaded");
					EndingCredits.LoadResources(m, host); break;
				case 0x00409CB4: EndingFade.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00409CD8: EndingFade.Destroy(m.Ecx, m, host); break;
				case 0x00409D28: Assert.Equal(m.Eax, EndingFade.Construct(m.Ecx, m.Arg(0), m.IntArg(1), m, host)); break;
				case 0x00409D68:
					host.Unqueued = (int)Extra("unqueued");
					EndingFade.Step(m.Ecx, m, host); break;
				case 0x00409E88:
					host.Unqueued = (int)Extra("unqueued");
					EndingFade.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
