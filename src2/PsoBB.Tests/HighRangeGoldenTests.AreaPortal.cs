using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class AreaPortalTestHost : RecordingObjectHost, IAreaPortalHost
	{
		private readonly ReplayedValues _values;

		public AreaPortalTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Return(0x005CABA4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Return(function);
				case 0x007BA33C:
				case 0x00700000:
				case 0x007000C0:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700080:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return 0;
				case 0x00700100:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x006648B4:
					AreaPortalSpawnerObject.PlaySound(instance, Machine, this);
					return 0;
				case 0x00664978:
					AreaPortalSpawnerObject.StopSound(instance, Machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void DestroySpawnRecordTask(uint instance) => Machine.Call(0x00644120).Ecx(instance).Add();

		public void ConstructSpawnRecordTask(uint instance, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void ConstructSpawnRecordTaskWithExtra(uint instance, uint parent, uint record) =>
			Machine.Call(0x006442C0).Ecx(instance).Arg(parent).Arg(record).Data(record, 0x60).Add();

		public uint IsSphereInView(uint point, uint maxDepth, uint radius)
		{
			Machine.Call(0x006445C4).Arg(point).Arg(maxDepth).Arg(radius).Data(point, 12).Add();
			return Return(0x006445C4);
		}

		public uint IsSpawnRecordTaskInactive(uint instance)
		{
			Machine.Call(0x006443BC).Ecx(instance).Add();
			return Return(0x006443BC);
		}

		public void PushMatrixCopy() => Machine.Call(0x0082D7B0).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void ApplyPartTransform(uint selector, uint first, uint second) => Machine.Call(0x0083A314).Ecx(0u).Edx(selector).Arg(first).Arg(second).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DrawModelPlain(uint model) => Machine.Call(0x00805CC4).Arg(model).Add();
		public void EnableFog() => Machine.Call(0x0082DAB0).Add();
		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void ReleaseTextures(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void SetDrawCallback(uint callback) => Machine.Call(0x0083A308).Arg(callback).Add();
		public void ResetDrawState() => Machine.Call(0x00835F78).Add();
		public void ReleaseDrawState() => Machine.Call(0x0083603C).Add();

		public uint TestFlag(uint index)
		{
			Machine.Call(0x00816EEC).Arg(index).Add();
			return Return(0x00816EEC);
		}

		public void AdvanceAnimationFrame(uint instance) => Machine.Call(0x0061347C).Ecx(instance).Add();

		public float AbsoluteValue(uint valueBits)
		{
			Machine.Call(0x0082E900).Arg(valueBits).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0082E900));
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Return(0x005B8610);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Return(0x005B8638);
		}

		public void ConstructArchive(uint archive, uint kind, uint descriptor, uint argument2, uint argument3, uint argument4) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument2).Arg(argument3).Arg(argument4).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint AllocateArchiveObject(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void FreeBlock(uint block) => Machine.Call(0x0082E960).Arg(block).Add();

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Return(0x00807AC0);
		}

		public uint LoadTextureList(uint descriptor)
		{
			Machine.Call(0x008009DC).Arg(descriptor).Add();
			return Return(0x008009DC);
		}

		public void ConstructFieldTaskBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ConstructLinkBase(uint instance) => Machine.Call(0x006347A4).Ecx(instance).Add();
		public void ApplySetupRow(uint instance, uint row, uint flag) => Machine.Call(0x007B9A88).Ecx(instance).Arg(row).Arg(flag).Data(row, 44).Add();
		public void FinishObjectSetup(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CreateEffect(uint position, uint effectId)
		{
			Machine.Call(0x00509590).Arg(position).Arg(effectId).Data(position, 12).Add();
			return Return(0x00509590);
		}

		public void DrawObjectBase(uint instance) => Machine.Call(0x006333A4).Ecx(instance).Add();

		public uint GetModelPart(uint record, uint index)
		{
			Machine.Call(0x0078E9B0).Arg(record).Arg(index).Add();
			return Return(0x0078E9B0);
		}

		public uint CreatePartEffect(uint mode, uint part, uint soundId)
		{
			Machine.Call(0x0066F3D4).Arg(mode).Arg(part).Arg(soundId).Add();
			return Return(0x0066F3D4);
		}
	}

	[Fact]
	public void AreaPortalEmitter_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00663E0C_area_portal_emitter.json", 35, m =>
		{
			var host = new AreaPortalTestHost(m);
			switch (m.Entry)
			{
				case 0x00663E0C: AreaPortalEmitterObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00663E30: AreaPortalEmitterObject.Destroy(m.Ecx, m, host); break;
				case 0x006649BC: Assert.Equal(m.Eax, AreaPortalEmitterObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00664A48: Assert.Equal(m.Eax, AreaPortalEmitterObject.IsVisible(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), host)); break;
				case 0x00664A60: Assert.Equal(m.Eax, AreaPortalEmitterObject.IsInactive(m.Ecx, host)); break;
				case 0x00664A68: AreaPortalEmitterObject.DrawParts(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaPortalResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("00663E80_area_portal_resources.json", 40, m =>
		{
			var host = new AreaPortalTestHost(m);
			switch (m.Entry)
			{
				case 0x00663E80: AreaPortalResources.Release(m, host); break;
				case 0x006644C4: AreaPortalResources.SelectFogState(m.Arg(0), m, host); break;
				case 0x00664AEC: AreaPortalResources.CreateSpawnerHandles(m, host); break;
				case 0x00664B64: AreaPortalResources.CreateModelHandles(m, host); break;
				case 0x00664BDC: AreaPortalResources.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaPortalModelEffects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00663F1C_area_portal_model_effects.json", 72, m =>
		{
			var host = new AreaPortalTestHost(m);
			switch (m.Entry)
			{
				case 0x00663F1C: AreaPortalModelObject.Draw(m.Ecx, m, host); break;
				case 0x00663FA4: AreaPortalModelObject.UpdateEffects(m.Ecx, m, host); break;
				case 0x006640C4: AreaPortalModelObject.UpdateKindTwoEffect(m, host); break;
				case 0x00664124: AreaPortalModelObject.EndEffects(m.Ecx, m, host); break;
				case 0x00664144: AreaPortalModelObject.EndKindThreeEffects(m, host); break;
				case 0x00664168: AreaPortalModelObject.EndKindTwoEffect(m, host); break;
				case 0x00664180: AreaPortalModelObject.Step(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaPortalModelKind_MatchUnicornGolden() =>
		LowRangeVector.Replay("00664190_area_portal_model_kind.json", 80, m =>
		{
			var host = new AreaPortalTestHost(m);
			switch (m.Entry)
			{
				case 0x00664190: AreaPortalModelObject.LoadKind(m.Ecx, m, host); break;
				case 0x006642FC: Assert.Equal(m.Eax, AreaPortalResources.LookupArchiveModel(m.Vector.GetProperty("key").GetUInt32(), m, host)); break;
				case 0x00664314: Assert.Equal(m.Eax, AreaPortalResources.LookupArchiveMotion(m.Vector.GetProperty("key").GetUInt32(), m, host)); break;
				case 0x00664328: Assert.Equal(m.Eax, AreaPortalModelObject.Create(m.Arg(0), m, host)); break;
				case 0x006643A4: Assert.Equal(m.Eax, AreaPortalModelObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaPortalSpawner_MatchUnicornGolden() =>
		LowRangeVector.Replay("006644EC_area_portal_spawner.json", 57, m =>
		{
			var host = new AreaPortalTestHost(m);
			switch (m.Entry)
			{
				case 0x006644EC: Assert.Equal(m.Eax, AreaPortalSpawnerObject.Create(m.Arg(0), m, host)); break;
				case 0x00664564: Assert.Equal(m.Eax, AreaPortalSpawnerObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0066466C: AreaPortalSpawnerObject.SelectKind(m.Ecx, m, host); break;
				case 0x006646C0: AreaPortalSpawnerObject.SpawnEmitters(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AreaPortalSpawnerSound_MatchUnicornGolden() =>
		LowRangeVector.Replay("006646A4_area_portal_spawner_sound.json", 86, m =>
		{
			var host = new AreaPortalTestHost(m);
			switch (m.Entry)
			{
				case 0x006646A4: AreaPortalSpawnerObject.Draw(m.Ecx, m, host); break;
				case 0x006648B4: AreaPortalSpawnerObject.PlaySound(m.Ecx, m, host); break;
				case 0x00664978: AreaPortalSpawnerObject.StopSound(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
