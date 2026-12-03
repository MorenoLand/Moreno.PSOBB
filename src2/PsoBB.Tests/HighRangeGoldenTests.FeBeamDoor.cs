using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FeBeamDoorTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IFeBeamDoorHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint NextAllocation() => _values.Next("allocation");

		public void ConstructFieldEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void ConstructDoorBase(uint instance, uint parent) => Machine.Call(0x00619DF0).Ecx(instance).Arg(parent).Add();
		public void DestroyDoorBase(uint instance) => Machine.Call(0x00619B10).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x00657B20:
					BeamDoorSwitchObjects.RefreshOpenFlag(instance, Machine, this);
					return 0;
				case 0x0061C84C:
				case 0x00658410:
				case 0x00700130:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x007BA33C:
				case 0x00700100:
				case 0x00700120:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700110:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return 0;
				case 0x007BA468:
				case 0x00658578:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Data(table, 44).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("new");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void PrepareArchive(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("motions");
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return _values.Next("tex_archive");
		}

		public void FreeTextureList(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();
		public void PrepareModel(uint model) => Machine.Call(0x00834C58).Ecx(model).Add();
		public void ReleaseModel(uint model) => Machine.Call(0x00834F64).Ecx(model).Add();

		public uint FindTextureIndex(uint textures, uint name)
		{
			Machine.Call(0x0081A630).Arg(textures).Arg(name).Add();
			return _values.Next("find");
		}

		public void ApplyMaterialTexture(uint material, uint index) => Machine.Call(0x0081A588).Arg(material).Arg(index).Add();

		public uint CreateModelPlayer(uint kind, uint model, uint texture)
		{
			Machine.Call(0x0066F3D4).Arg(kind).Arg(model).Arg(texture).Add();
			return _values.Next("player");
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("flags");
		}

		public void DebugPrint(uint id, uint text, uint value) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Arg(value).Add();
		public void DebugNoOp() => Machine.Call(0x0061CDB0).Add();

		public void AddDebugMarker(uint position, uint color, uint id) =>
			Machine.Call(0x008056B0).Arg(position).Arg(color).Arg(id).Arg(0u).Arg(0u).Data(position, 12).Add();

		public void PlayEntitySound(uint sound, uint instance, uint position) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(0u).Arg(0u).Data(position, 12).Add();

		public void StartEffectAt(ReadOnlySpan<float> position, uint effect, uint flags) =>
			Machine.Call(0x0050B7A4).Arg(LowRangeCall.Stack).Arg(effect).Arg(flags).Data(position).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateLocalMatrixY(Span<float> matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(LowRangeCall.Stack).Edx(angle).Add();
		public void SetIdentity(Span<float> matrix) => Machine.Call(0x00830CD8).Ecx(LowRangeCall.Stack).Add();
		public void AddTranslation(Span<float> matrix, uint position) => Machine.Call(0x008316B4).Ecx(LowRangeCall.Stack).Edx(position).Data(position, 12).Add();

		public void TransformPoint(Span<float> matrix, Span<float> vector)
		{
			Machine.Calls.Add($"00830aa0 ecx={LowRangeCall.Stack} edx={LowRangeCall.Stack} {LowRangeCall.Stack} +{Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(vector)).ToLowerInvariant()}");
			for (int index = 0; index < 3; index++)
				vector[index] = BitConverter.UInt32BitsToSingle(_values.Next("transformed"));
		}

		public void BeginModelDraw() => Machine.Call(0x00835068).Add();
		public void EndModelDraw() => Machine.Call(0x00835078).Add();
		public void DrawModelTree(uint model) => Machine.Call(0x00835090).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void BeginMotion() => Machine.Call(0x00835F78).Add();
		public void EndMotion() => Machine.Call(0x0083603C).Add();
	}

	[Fact]
	public void FeObjDoor_MatchUnicornGolden() =>
		LowRangeVector.Replay("006572EC_fe_obj_door.json", 37, m =>
		{
			var host = new FeBeamDoorTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x006572EC: FeObjDoorObjects.ReleaseResources(m, host); break;
				case 0x00657358: Assert.Equal(m.Eax, FeObjDoorObjects.Create(m.Arg(0), m, host)); break;
				case 0x006573D4: Assert.Equal(m.Eax, FeObjDoorObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065751C: FeObjDoorObjects.InitializeTuning(m); break;
				case 0x0065753C: FeObjDoorObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BeamDoorSwitch_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065768C_beam_door_switch.json", 268, m =>
		{
			var host = new FeBeamDoorTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x0065768C: BeamDoorSwitchObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006576B0: BeamDoorSwitchObjects.Destroy(m.Ecx, m, host); break;
				case 0x00657718: BeamDoorSwitchObjects.Update(m.Ecx, m, host); break;
				case 0x00657788: BeamDoorSwitchObjects.Draw(m.Ecx, m, host); break;
				case 0x00657964: BeamDoorSwitchObjects.RefreshSwitchSetup(m.Ecx, m, host); break;
				case 0x006579A4: BeamDoorSwitchObjects.ClampSwitchCount(m.Ecx, m); break;
				case 0x006579C8: BeamDoorSwitchObjects.ReleaseResources(m, host); break;
				case 0x00657A04: Assert.Equal(m.Eax, BeamDoorSwitchObjects.Create(m.Arg(0), m, host)); break;
				case 0x00657A80: Assert.Equal(m.Eax, BeamDoorSwitchObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00657B20: BeamDoorSwitchObjects.RefreshOpenFlag(m.Ecx, m, host); break;
				case 0x00657BAC: BeamDoorSwitchObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BeamDoorPanel_MatchUnicornGolden() =>
		LowRangeVector.Replay("00657D50_beam_door_panel.json", 165, m =>
		{
			var host = new FeBeamDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x00657D50: BeamDoorPanelObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00657D74: BeamDoorPanelObjects.Destroy(m.Ecx, m, host); break;
				case 0x00657E00: BeamDoorPanelObjects.Update(m.Ecx, m, host); break;
				case 0x00658054: BeamDoorPanelObjects.Draw(m.Ecx, m, host); break;
				case 0x00658148: BeamDoorPanelObjects.HandleEvent(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
