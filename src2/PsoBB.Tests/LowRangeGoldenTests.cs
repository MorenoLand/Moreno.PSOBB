using System;
using System.Linq;
using PsoBB.Core;
using PsoBB.Scenes;
using Xunit;

namespace PsoBB.Tests;

/// <summary>Golden Unicorn verification of the ports below 0x00600000 (batches L1 and up).</summary>
public sealed class LowRangeGoldenTests
{
	/// <summary>Records every native call the ports make, in the generator's line format.</summary>
	private class RecordingObjectHost(LowRangeVector machine) : INativeObjectHost
	{
		protected LowRangeVector Machine { get; } = machine;
		public uint Allocated { get; set; }
		public void DestroyBase(uint instance) => Machine.Call(0x008171E8).Ecx(instance).Add();
		public void Free(uint instance) => Machine.Call(0x005C2F74).Arg(instance).Add();
		public uint Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Allocated; }
		public void ConstructBase(uint instance, uint parent) => Machine.Call(0x008193CC).Ecx(instance).Arg(parent).Add();
	}

	private sealed class AdvertisementHost(LowRangeVector machine) : RecordingObjectHost(machine), IAdvertisementScreenHost
	{
		public int Deferred { get; set; }
		public uint NextStep { get; set; }
		public int DeferRender(uint instance) { Machine.Call(0x008173D0).Ecx(instance).Add(); return Deferred; }
		public void UseScreenView() => Machine.Call(0x007A93D8).Add();
		public void RestoreView() => Machine.Call(0x007A9318).Add();
		public void SetRenderState(int index, int value) => Machine.Call(0x0082ACFC).Arg(index).Arg(value).Add();
		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void RegisterTextureList(uint name, uint list) => Machine.Call(0x0081A934).Arg(name).Arg(list).Data(name, 16).Add();
		public void DrawTextureList(uint list, uint argument, int third, int fourth) =>
			Machine.Call(0x00415BCC).Arg(list).Arg(argument).Arg(third).Arg(fourth).Add();
		public void DrawPolygon(ReadOnlySpan<float> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, float depth, int mode) =>
			Machine.Call(0x0082B5D8).Arg(LowRangeCall.Stack).Arg(count).Arg(depth).Arg(mode)
				.Data([recordField8, (uint)recordCount]).Data(positions).Data(colors).Add();
		public void BeginSprites(int mode) => Machine.Call(0x0082BB30).Ecx((uint)mode).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void SelectTexture(int index, int color) => Machine.Call(0x0082BB60).Ecx((uint)index).Edx((uint)color).Add();
		public void DrawSprite(ReadOnlySpan<float> rectangle, uint argument) =>
			Machine.Call(0x0082B440).Ecx(LowRangeCall.Stack).Arg(argument).Data(rectangle).Add();
		public void FlushSprites() => Machine.Call(0x004AC444).Add();
		public void RunStep(uint handler, uint instance)
		{
			Machine.Call(handler).Ecx(instance).Add();
			Machine.WriteUInt32(instance + 0x1C, NextStep);
		}
	}

	[Fact]
	public void AdvertisementScreens_MatchUnicornGolden()
	{
		LowRangeVector.Replay("00401000_family.json", 46, m =>
		{
			var host = new AdvertisementHost(m);
			switch (m.Entry)
			{
				case 0x00401000: AdvertisementScreens.ResetScales(m); break;
				case 0x00401044: AdvertisementScreens.DestroyPicture(m.Ecx, m, host); break;
				case 0x00401020:
					AdvertisementScreens.DeletePicture(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00401260: AdvertisementScreens.DestroyBackText(m.Ecx, m, host); break;
				case 0x0040123C:
					AdvertisementScreens.DeleteBackText(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00401094: AdvertisementScreens.ReleasePictureTextures(m, host); break;
				case 0x004012B0: AdvertisementScreens.ReleaseBackTextTextures(m, host); break;
				case 0x00401220: AdvertisementScreens.RegisterPictureTextures(m, host); break;
				case 0x0040141C: AdvertisementScreens.RegisterBackTextTextures(m, host); break;
				case 0x0040115C: AdvertisementScreens.DrawCurtain(m.Ecx, m, host); break;
				case 0x004010E4:
					host.Deferred = m.Vector.GetProperty("deferred").GetInt32();
					AdvertisementScreens.DrawPicture(m.Ecx, m, host); break;
				case 0x0040131C:
					host.Deferred = m.Vector.GetProperty("deferred").GetInt32();
					AdvertisementScreens.DrawBackText(m.Ecx, m, host); break;
				case 0x00401438: AdvertisementScreens.DeleteController(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00401504:
					host.Allocated = m.Vector.GetProperty("allocated").GetUInt32();
					Assert.Equal(m.Eax, AdvertisementScreens.CreateController(m.Arg(0), m.Arg(1), m, host)); break;
				case 0x004015CC:
					host.NextStep = m.Vector.GetProperty("nextState").GetUInt32();
					Assert.Equal(m.Eax, AdvertisementScreens.StepController(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
