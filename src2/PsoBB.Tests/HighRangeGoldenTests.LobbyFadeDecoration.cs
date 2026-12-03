using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LobbyFadeDecorationTestHost : RecordingObjectHost, ILobbyFadeDecorationHost
	{
		private readonly ReplayedValues _values;

		public LobbyFadeDecorationTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public void DeleteArchive(uint archive) => Machine.Call(0x004066A8).Ecx(archive).Arg(1u).Add();
		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ApplySpawnRecord(uint instance, uint spawn) => Machine.Call(0x007BA33C).Ecx(instance).Arg(spawn).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void LoadIdentity(uint matrix) => Machine.Call(0x00830CD8).Ecx(matrix).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();

		public void TransformPointInPlace(Span<uint> point)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(LowRangeCall.Stack).Data<uint>(point).Add();
			for (int k = 0; k < 3; k++)
				point[k] = Machine.Vector.GetProperty("xform")[k].GetUInt32();
		}

		public uint SpawnEffect(ReadOnlySpan<uint> position, uint effectId)
		{
			Machine.Call(0x00509590).Arg(LowRangeCall.Stack).Arg(effectId).Data(position).Add();
			return _values.Next("ret00509590");
		}

		public void SetEffectFlag(uint effect) => Machine.Call(0x00508F48).Ecx(effect).Add();
		public void ClearEffectFlag(uint effect) => Machine.Call(0x00509580).Ecx(effect).Add();

		public uint IsDebugDisplayEnabled()
		{
			Machine.Call(0x004F7C84).Add();
			return _values.Next("ret004F7C84");
		}

		public uint IsLobbyEventBit1Set()
		{
			Machine.Call(0x00671008).Add();
			return _values.Next("ret00671008");
		}

		public uint IsLobbyEventBit2Set()
		{
			Machine.Call(0x00671024).Add();
			return _values.Next("ret00671024");
		}

		public uint IsLobbyModeActive()
		{
			Machine.Call(0x00671040).Add();
			return _values.Next("ret00671040");
		}

		public uint GetLobbyMode()
		{
			Machine.Call(0x00670FB8).Add();
			return _values.Next("ret00670FB8");
		}

		public uint GetLobbyTextureList()
		{
			Machine.Call(0x00671000).Add();
			return _values.Next("ret00671000");
		}

		public uint AllocateRaw(uint size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void ConstructArchive(uint archive, uint mode, uint table) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(table).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8610");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8638");
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DisableRenderLayer() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderLayer() => Machine.Call(0x0082DAB0).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawAnimatedModel(uint model, uint motion, uint frameBits) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frameBits).Add();
	}

	[Fact]
	public void LobbyAquariumFade_MatchUnicornGolden() =>
		LowRangeVector.Replay("00673264_lobby_aquarium_fade.json", 115, m =>
		{
			var host = new LobbyFadeDecorationTestHost(m);
			switch (m.Entry)
			{
				case 0x00673264: LobbyAquariumFadeObject.ReleaseArchive(m, host); break;
				case 0x00673284: Assert.Equal(m.Eax, LobbyAquariumFadeObject.Create(m.Arg(0), m, host)); break;
				case 0x00673300: Assert.Equal(m.Eax, LobbyAquariumFadeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006734AC: LobbyAquariumFadeObject.Update(m.Ecx, m, host); break;
				case 0x0067356C: LobbyAquariumFadeObject.UpdateEffects(m.Ecx, m, host); break;
				case 0x006735BC: LobbyAquariumFadeObject.Draw(m.Ecx, m, host); break;
				case 0x00673628: Assert.Equal(m.Eax, LobbyAquariumFadeObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyTreeFade_MatchUnicornGolden() =>
		LowRangeVector.Replay("006736BC_lobby_tree_fade.json", 85, m =>
		{
			var host = new LobbyFadeDecorationTestHost(m);
			switch (m.Entry)
			{
				case 0x006736BC: LobbyTreeFadeObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006736E0: LobbyTreeFadeObject.Destroy(m.Ecx, m, host); break;
				case 0x00673730: LobbyTreeFadeObject.ReleaseArchive(m, host); break;
				case 0x00673750: Assert.Equal(m.Eax, LobbyTreeFadeObject.Create(m.Arg(0), m, host)); break;
				case 0x006737CC: Assert.Equal(m.Eax, LobbyTreeFadeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00673888: LobbyTreeFadeObject.Update(m.Ecx, m, host); break;
				case 0x0067393C: Assert.Equal(m.Eax, LobbyTreeFadeObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyBellFade_MatchUnicornGolden() =>
		LowRangeVector.Replay("006739D0_lobby_bell_fade.json", 141, m =>
		{
			var host = new LobbyFadeDecorationTestHost(m);
			switch (m.Entry)
			{
				case 0x006739D0: LobbyBellFadeObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006739F4: LobbyBellFadeObject.Destroy(m.Ecx, m, host); break;
				case 0x00673A44: LobbyBellFadeObject.ReleaseArchive(m, host); break;
				case 0x00673A64: Assert.Equal(m.Eax, LobbyBellFadeObject.Create(m.Arg(0), m, host)); break;
				case 0x00673AE0: Assert.Equal(m.Eax, LobbyBellFadeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00673B84: LobbyBellFadeObject.Update(m.Ecx, m, host); break;
				case 0x00673C88: LobbyBellFadeObject.Draw(m.Ecx, m, host); break;
				case 0x00673D3C: Assert.Equal(m.Eax, LobbyBellFadeObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
