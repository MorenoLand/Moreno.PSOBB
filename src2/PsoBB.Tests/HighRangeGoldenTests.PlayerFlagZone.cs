using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private const uint PlayerFlagZoneTrackResult = 0x40800000;

	private sealed class PlayerFlagZoneTestHost : RecordingObjectHost, IPlayerFlagZoneHost
	{
		private readonly ReplayedValues _values;

		public PlayerFlagZoneTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Next(0x005CABA4);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public uint GetAreaIndex()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public uint GetSpecialAreaFlag()
		{
			Machine.Call(0x00807DE4).Add();
			return Next(0x00807DE4);
		}

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Next(0x006DC358);
		}

		public uint GetSceneState()
		{
			Machine.Call(0x007A61A4).Add();
			return Next(0x007A61A4);
		}

		public uint GetAreaTableValue()
		{
			Machine.Call(0x0080C340).Add();
			return Next(0x0080C340);
		}

		public void ShowDebugText(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(0u).Add();

		public void ShowDebugValues(uint first, uint second, uint third) => Machine.Call(0x0061CDB0).Arg(first).Arg(second).Arg(third).Add();

		public void ConstructZoneBase(uint instance, uint first, uint second) => Machine.Call(0x0066982C).Ecx(instance).Arg(first).Arg(second).Add();

		public void DestroyZoneBase(uint instance) => Machine.Call(0x0066873C).Ecx(instance).Add();

		public void UpdateZoneBase(uint instance) => Machine.Call(0x006698E0).Ecx(instance).Add();

		public void RefreshZoneBase(uint instance) => Machine.Call(0x00669BD8).Ecx(instance).Add();

		public void RegisterZoneObject(uint instance) => Machine.Call(0x007B4D98).Arg(instance).Add();

		public uint FindZoneObject(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return Next(0x007B4D18);
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructZoneModel(uint instance, uint position, uint scale) =>
			Machine.Call(0x00640FB4).Ecx(instance).Arg(position).Arg(scale).Data(position, 12).Add();

		public uint CallRangeGate(uint instance, uint function, uint first, uint second)
		{
			Machine.Call(function).Ecx(instance).Arg(first).Arg(second).Add();
			return Next(function);
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		public uint IsPlayerFlaggable(uint player)
		{
			Machine.Call(0x0068BFA0).Ecx(player).Add();
			return Next(0x0068BFA0);
		}

		public void SetPlayerZoneFlag(uint player) => Machine.Call(0x00688BC0).Ecx(player).Add();

		public void ClearPlayerZoneFlag(uint player) => Machine.Call(0x00688BAC).Ecx(player).Add();

		public uint IsZoneIndexActive(uint index)
		{
			Machine.Call(0x00816EEC).Arg(index).Add();
			return Next(0x00816EEC);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void BeginModelDraw() => Machine.Call(0x00835068).Add();

		public void EndModelDraw() => Machine.Call(0x00835078).Add();

		public void DrawModel(uint model) => Machine.Call(0x00835090).Ecx(model).Add();

		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public void FinishArchiveLoad(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public void DeleteThroughSlot(uint instance, uint function, uint flags) => Machine.Call(function).Ecx(instance).Arg(flags).Add();

		public void PlaySoundSlot(uint slot, uint index) => Machine.Call(0x0081A588).Arg(slot).Arg(index).Add();

		public uint RestartTrackOnClockChange()
		{
			Machine.Call(0x0066D458).Add();
			return Next(0x0066D458);
		}

		public void ApplyTrackSelection() => Machine.Call(0x0066D490).Add();

		public void BindTrackTextures() => Machine.Call(0x0066D4A8).Add();

		public void ReleaseTrackSelection() => Machine.Call(0x0066D4B4).Add();

		public void SelectDrawTables(uint matrix) => Machine.Call(0x00835F78).Ecx(matrix).Add();

		public void RestoreDrawTables() => Machine.Call(0x0083603C).Add();
	}

	[Fact]
	public void PlayerFlagZoneObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066C458_player_flag_zone_objects.json", 188, m =>
		{
			var host = new PlayerFlagZoneTestHost(m);
			switch (m.Entry)
			{
				case 0x0066C458: PlayerFlagZoneObjects.ShowIndexedZoneIndex(m.Ecx, m, host); break;
				case 0x0066C4B4: Assert.Equal(m.Eax, PlayerFlagZoneObjects.CreateIndexedZone(m.Arg(0), m, host)); break;
				case 0x0066C6CC: Assert.Equal(m.Eax, PlayerFlagZoneObjects.CreateFlagZone(m.Arg(0), m, host)); break;
				case 0x0066C838: PlayerFlagZoneObjects.SelectZoneIndex(m.Ecx, m, host); break;
				case 0x0066C89C: PlayerFlagZoneObjects.CopyZoneResources(m.Ecx, m); break;
				case 0x0066C920: PlayerFlagZoneObjects.ApplyZoneRecord(m.Arg(0), m, host); break;
				case 0x0066C944: PlayerFlagZoneObjects.UpdateFlagZone(m.Ecx, m, host); break;
				case 0x0066CADC: PlayerFlagZoneObjects.DrawFlagZone(m.Ecx, m, host); break;
				case 0x0066CBC8: PlayerFlagZoneObjects.RefreshFlagZone(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerFlagZoneArchive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066C900_player_flag_zone_archive.json", 17, m =>
		{
			var host = new PlayerFlagZoneTestHost(m);
			switch (m.Entry)
			{
				case 0x0066C900: PlayerFlagZoneArchive.ReleaseArchive(m, host); break;
				case 0x0066CC08: PlayerFlagZoneArchive.InitializeTuningGlobals(m); break;
				case 0x0066CC28: PlayerFlagZoneArchive.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerFlagZoneVariants_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066CF30_player_flag_zone_variants.json", 41, m =>
		{
			var host = new PlayerFlagZoneTestHost(m);
			switch (m.Entry)
			{
				case 0x0066CF30: PlayerFlagZoneObjects.DeletingDestroyLabelZone(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066CF54: PlayerFlagZoneObjects.DestroyLabelZone(m.Ecx, m, host); break;
				case 0x0066CFA4: Assert.Equal(m.Eax, PlayerFlagZoneObjects.ConstructLabelZone(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066CFD8: PlayerFlagZoneObjects.UpdateLabelZone(m.Ecx, host); break;
				case 0x0066CFE0: PlayerFlagZoneObjects.ShowLabelZoneRange(m.Ecx, m, host); break;
				case 0x0066D024: PlayerFlagZoneObjects.RefreshLabelZone(m.Ecx, m, host); break;
				case 0x0066D038: PlayerFlagZoneObjects.DeletingDestroyTrackZone(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066D05C: PlayerFlagZoneObjects.DestroyTrackZone(m.Ecx, m, host); break;
				case 0x0066D0AC: PlayerFlagZoneObjects.DeletingDestroyPlainZone(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066D0D0: PlayerFlagZoneObjects.DestroyPlainZone(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerFlagZoneTracks_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066D120_player_flag_zone_tracks.json", 106, m =>
		{
			var host = new PlayerFlagZoneTestHost(m);
			switch (m.Entry)
			{
				case 0x0066D120: PlayerFlagZoneTrackObjects.Release(m, host); break;
				case 0x0066D184: Assert.Equal(m.Eax, PlayerFlagZoneTrackObjects.PlaySoundSlots(m.Arg(0), m, host)); break;
				case 0x0066D210: PlayerFlagZoneTrackObjects.DrawTrackModel(m.Arg(0), m, host); break;
				case 0x0066D234: PlayerFlagZoneTrackObjects.DrawPosedTrackModel(m.Arg(0), m.IntArg(1), m, host); break;
				case 0x0066D274:
					long bits = BitConverter.DoubleToInt64Bits(PlayerFlagZoneTrackObjects.GetTrackFrameCount(m));
					m.WriteUInt32(PlayerFlagZoneTrackResult, unchecked((uint)bits));
					m.WriteUInt32(PlayerFlagZoneTrackResult + 4, unchecked((uint)(bits >> 32)));
					break;
				case 0x0066D28C: PlayerFlagZoneTrackObjects.StepTrackFrame(m.Ecx, m, host); break;
				case 0x0066D2D8: PlayerFlagZoneTrackObjects.DrawTrackZone(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
