using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class Ep4TailObjectsTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IEp4TailObjectsHost
	{
		private readonly ReplayedValues _values = new(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyFadeMember(uint fade) => Machine.Call(0x006111BC).Ecx(fade).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void DestroyDoorBase(uint instance) => Machine.Call(0x00619B10).Ecx(instance).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructPartModelBase(uint instance, uint parent, uint argument) => Machine.Call(0x0064DF84).Ecx(instance).Arg(parent).Arg(argument).Add();
		public void ConstructDoorBase(uint instance, uint parent) => Machine.Call(0x00619DF0).Ecx(instance).Arg(parent).Add();
		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();
		public void ApplyColliderTemplate(uint instance, uint template, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8610");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8624");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return _values.Next("ret005B8638");
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"ret{function:X8}");
		}

		public uint IsInView(uint instance, uint margin)
		{
			Machine.Call(0x00613244).Ecx(instance).Arg(margin).Add();
			return _values.Next("ret00613244");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrixBy(uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E760).Arg(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00830A28).Arg(model).Arg(motion).Arg(frame).Add();

		public uint SwapDrawCallback(uint callback)
		{
			Machine.Call(0x0082E8E4).Arg(callback).Add();
			return _values.Next("ret0082E8E4");
		}

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void SpawnSpriteEffect(uint position, uint sprite) => Machine.Call(0x0050B510).Arg(position).Arg(sprite).Data(position, 12).Add();
		public void PlaySound(uint sound, uint position) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(0u).Arg(0u).Data(position, 12).Add();

		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void ApplyPosition(uint instance, uint position, uint flag) => Machine.Call(0x005C9874).Arg(instance).Arg(position).Arg(flag).Data(position, 12).Add();
		public void SendRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void UpdateColliderState(uint instance, uint first, uint second) => Machine.Call(0x007B52EC).Ecx(instance).Arg(first).Arg(second).Add();
		public void FreeEntityResources(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
	}

	[Fact]
	public void Ep4BeeMotionTail_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00677034_ep4_bee_motion.json", 51, m =>
		{
			var host = new Ep4TailObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00677034: Ep4BeeMotionObjects.RestartMotionAtEnd(m.Ecx, m, host); break;
				case 0x006770A0: Ep4BeeMotionObjects.Draw(m.Ecx, m, host); break;
				case 0x006770E0: Ep4BeeMotionObjects.ReleaseBeeArchives(m, host); break;
				case 0x0067710C: Ep4BeeMotionObjects.InitializeTuning(m); break;
				case 0x0067712C: Ep4BeeMotionObjects.LoadBeeArchives(m, host); break;
				case 0x006771DC: Ep4BeeMotionObjects.LoadNestArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void Ep4CrystalFieldObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00677260_ep4_crystal_object.json", 79, m =>
		{
			var host = new Ep4TailObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00677260: Ep4CrystalFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00677284: Ep4CrystalFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x0067730C: Ep4CrystalFieldObject.Draw(m.Ecx, m, host); break;
				case 0x00677354: Ep4CrystalFieldObject.HandleMessage(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00677424: Ep4CrystalFieldObject.SpawnBreakEffects(m.Ecx, m, host); break;
				case 0x006775F0: Ep4CrystalFieldObject.ReleaseArchive(m, host); break;
				case 0x00677610: Assert.Equal(m.Eax, Ep4CrystalFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x0067768C: Assert.Equal(m.Eax, Ep4CrystalFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00677748: Ep4CrystalFieldObject.BindModel(m.Ecx, m, host); break;
				case 0x00677770: Ep4CrystalFieldObject.SelectLevel(m.Ecx, m); break;
				case 0x006777F8: Ep4CrystalFieldObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void Ep4DoorFieldObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0067787C_ep4_door_object.json", 64, m =>
		{
			var host = new Ep4TailObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x0067787C: Ep4DoorFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006778A0: Ep4DoorFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x00677908: Ep4DoorFieldObject.DrawCallback(m.Arg(1), m, host); break;
				case 0x00677944: Ep4DoorFieldObject.Draw(m.Ecx, m, host); break;
				case 0x00677A60: Ep4DoorFieldObject.ReleaseArchive(m, host); break;
				case 0x00677A80: Assert.Equal(m.Eax, Ep4DoorFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x00677AFC: Assert.Equal(m.Eax, Ep4DoorFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00677C1C: Ep4DoorFieldObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void Ep4DesertRockFieldObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00677CD0_ep4_desert_rock_object.json", 29, m =>
		{
			var host = new Ep4TailObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00677CD0: Ep4DesertRockFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00677CF4: Ep4DesertRockFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x00677D5C: Ep4DesertRockFieldObject.Draw(m.Ecx, m, host); break;
				case 0x00677DC4: Ep4DesertRockFieldObject.ReleaseArchive(m, host); break;
				case 0x00677DE4: Assert.Equal(m.Eax, Ep4DesertRockFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x00677E60: Assert.Equal(m.Eax, Ep4DesertRockFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00677F08: Ep4DesertRockFieldObject.BindModel(m.Ecx, m, host); break;
				case 0x00677F38: Ep4DesertRockFieldObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
