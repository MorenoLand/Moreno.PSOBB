using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LobbySceneryTestHost : RecordingObjectHost, ILobbySceneryHost
	{
		private readonly ReplayedValues _values;

		public LobbySceneryTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();

		public uint CreateSprite(uint position, uint mode)
		{
			Machine.Call(0x00509590).Arg(position).Arg(mode).Add();
			return _values.Next("ret00509590");
		}

		public void SetSpriteFlags(uint sprite, uint flags) => Machine.Call(0x00508EFC).Ecx(sprite).Arg(flags).Add();
		public void RefreshSprite(uint sprite) => Machine.Call(0x00508F48).Ecx(sprite).Add();
		public void SetSpriteFrame(uint sprite, uint frame) => Machine.Call(0x00508D4C).Ecx(sprite).Arg(frame).Add();
		public void PlaceSprite(uint sprite, uint position) => Machine.Call(0x00508DB8).Ecx(sprite).Arg(position).Add();
		public void SelectStageWord(uint instance) => Machine.Call(0x00671E1C).Ecx(instance).Add();
		public void PlaceStageSprites(uint instance) => Machine.Call(0x00671ED4).Ecx(instance).Add();
		public void ApplyColliderTemplate(uint instance, uint template, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint GetLobbyEvent() => Replayed(0x00670FB8);
		public uint GetLobbyStage() => Replayed(0x00671D78);
		public uint HasLobbyEvent() => Replayed(0x00671040);
		public uint IsLobbyFlagTwoSet() => Replayed(0x00671008);
		public uint IsLobbyFlagFourSet() => Replayed(0x00671024);
		public uint GetLobbyTextures() => Replayed(0x00671000);
		public uint IsDebugDisplayEnabled() => Replayed(0x004F7C84);

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8610");
		}

		public uint CreateSceneObject(uint first, uint node, uint mode)
		{
			Machine.Call(0x0066F3D4).Arg(first).Arg(node).Arg(mode).Add();
			return _values.Next("ret0066F3D4");
		}

		public void DeleteVirtual(uint function, uint instance, uint flags) => Machine.Call(function).Ecx(instance).Arg(flags).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		private uint Replayed(uint address)
		{
			Machine.Call(address).Add();
			return _values.Next($"ret{address:X8}");
		}
	}

	[Fact]
	public void LobbyMainScene_MatchUnicornGolden() =>
		LowRangeVector.Replay("00672208_lobby_main_scene.json", 37, m =>
		{
			var host = new LobbySceneryTestHost(m);
			switch (m.Entry)
			{
				case 0x00672208: LobbyMainSceneObject.ReleaseResources(m, host); break;
				case 0x00672254: Assert.Equal(m.Eax, LobbyMainSceneObject.Create(m.Arg(0), m, host)); break;
				case 0x006722D0: Assert.Equal(m.Eax, LobbyMainSceneObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00672410: LobbyMainSceneObject.SetStageWord(m.Ecx, m); break;
				case 0x006724B4: LobbyMainSceneObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyNijiSprite_MatchUnicornGolden() =>
		LowRangeVector.Replay("00672618_lobby_niji_sprite.json", 216, m =>
		{
			var host = new LobbySceneryTestHost(m);
			switch (m.Entry)
			{
				case 0x00672618: LobbyNijiSpriteObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067263C: LobbyNijiSpriteObject.Destroy(m.Ecx, m, host); break;
				case 0x006726B0: Assert.Equal(m.Eax, LobbyNijiSpriteObject.Create(m.Arg(0), m, host)); break;
				case 0x0067272C: Assert.Equal(m.Eax, LobbyNijiSpriteObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006727C4: LobbyNijiSpriteObject.ApplyStageState(m.Ecx, m, host); break;
				case 0x006729D0: LobbyNijiSpriteObject.Step(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyRainbowModel_MatchUnicornGolden() =>
		LowRangeVector.Replay("00672AE8_lobby_rainbow_model.json", 65, m =>
		{
			var host = new LobbySceneryTestHost(m);
			switch (m.Entry)
			{
				case 0x00672AE8: LobbyRainbowModelObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00672B0C: LobbyRainbowModelObject.Destroy(m.Ecx, m, host); break;
				case 0x00672B5C: LobbyRainbowModelObject.ReleaseResources(m, host); break;
				case 0x00672B7C: Assert.Equal(m.Eax, LobbyRainbowModelObject.Create(m.Arg(0), m, host)); break;
				case 0x00672BF8: Assert.Equal(m.Eax, LobbyRainbowModelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00672CB8: LobbyRainbowModelObject.Step(m.Ecx, m, host); break;
				case 0x00672D6C: LobbyRainbowModelObject.Draw(m.Ecx, m, host); break;
				case 0x00672DD4: LobbyRainbowModelObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyStendGlassModel_MatchUnicornGolden() =>
		LowRangeVector.Replay("00672E58_lobby_stendglass_model.json", 73, m =>
		{
			var host = new LobbySceneryTestHost(m);
			switch (m.Entry)
			{
				case 0x00672E58: LobbyStendGlassModelObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00672E7C: LobbyStendGlassModelObject.Destroy(m.Ecx, m, host); break;
				case 0x00672ECC: LobbyStendGlassModelObject.ReleaseResources(m, host); break;
				case 0x00672EEC: Assert.Equal(m.Eax, LobbyStendGlassModelObject.Create(m.Arg(0), m, host)); break;
				case 0x00672F68: Assert.Equal(m.Eax, LobbyStendGlassModelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0067300C: LobbyStendGlassModelObject.SelectStage(m.Ecx, m, host); break;
				case 0x00673054: LobbyStendGlassModelObject.Step(m.Ecx, m, host); break;
				case 0x00673114: LobbyStendGlassModelObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyTwinSprite_MatchUnicornGolden() =>
		LowRangeVector.Replay("006731A8_lobby_twin_sprite.json", 24, m =>
		{
			var host = new LobbySceneryTestHost(m);
			switch (m.Entry)
			{
				case 0x006731A8: LobbyTwinSpriteObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006731CC: LobbyTwinSpriteObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
