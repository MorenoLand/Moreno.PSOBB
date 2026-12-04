using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the player ground decal lifecycle; the stub results come from the vector's "rets", the stub stores from "stores".</summary>
	private sealed class PlayerGroundDecalLifecycleTestHost : RecordingObjectHost, IPlayerGroundDecalLifecycleHost
	{
		private readonly Dictionary<uint, int> _used = [];

		public PlayerGroundDecalLifecycleTestHost(LowRangeVector machine) : base(machine) => Allocated = Ret(0x005CABA4);

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public void ConstructGroundDecal(uint instance, uint first, uint second) => Machine.Call(0x00696914).Ecx(instance).Arg(first).Arg(second).Add();

		public float MeasureSquaredDistance(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x007A9180));
		}

		public void ResetViewRenderState() => Machine.Call(0x007A9044).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void SelectTexture(int index) => Machine.Call(0x00829D68).Ecx(unchecked((uint)index)).Add();
		public void BeginQuadDraw() => Machine.Call(0x007A9380).Add();
		public void DrawVertexStrip(uint vertices, uint count, uint mode) => Machine.Call(0x0082B2F0).Arg(vertices).Arg(count).Arg(mode).Add();

		public void EndQuadDraw()
		{
			Machine.Call(0x007A9318).Add();
			if (Machine.Vector.TryGetProperty("stores", out JsonElement stores) && stores.TryGetProperty("007A9318", out JsonElement element))
				foreach (JsonElement pair in element.EnumerateArray())
					Machine.WriteUInt32(pair[0].GetUInt32(), pair[1].GetUInt32());
		}

		public void ReleaseTextureList(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Ret(0x008009DC);
		}
	}

	[Fact]
	public void PlayerGroundDecalLifecycle_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0069666C_player_ground_decal_lifecycle.json", 41, m =>
		{
			var host = new PlayerGroundDecalLifecycleTestHost(m);
			switch (m.Entry)
			{
				case 0x0069666C: PlayerGroundDecalLifecycle.InitializeLeadingTuning(m); break;
				case 0x006970C8: PlayerGroundDecalLifecycle.InitializeTrailingTuning(m); break;
				case 0x0069668C: PlayerGroundDecalLifecycle.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006966B0: PlayerGroundDecalLifecycle.Destroy(m.Ecx, m, host); break;
				case 0x00696700: Assert.Equal(m.Eax, PlayerGroundDecalLifecycle.Step(m.Ecx, m)); break;
				case 0x00696828: PlayerGroundDecalLifecycle.Draw(m.Ecx, m, host); break;
				case 0x0069689C: Assert.Equal(m.Eax, PlayerGroundDecalLifecycle.Create(m.Arg(0), m.Arg(1), host)); break;
				case 0x006970A0: PlayerGroundDecalLifecycle.ReleaseTextures(m, host); break;
				case 0x006970E8: Assert.Equal(m.Eax, PlayerGroundDecalLifecycle.LoadTextures(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
