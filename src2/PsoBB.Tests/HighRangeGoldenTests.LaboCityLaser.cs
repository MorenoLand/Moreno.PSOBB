using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ProximityCueThirdTestHost : RecordingObjectHost, IProximityCueThirdHost
	{
		private readonly ReplayedValues _values;

		public ProximityCueThirdTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		public void ConstructEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
				case 0x00700030:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Return(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Return(0x005B8624);
		}

		public void DeleteArchive(uint archive) => Machine.Call(0x004066A8).Ecx(archive).Arg(1u).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint CreateAnimator(uint mode, uint model, uint count)
		{
			Machine.Call(0x0066F3D4).Arg(mode).Arg(model).Arg(count).Add();
			return Return(0x0066F3D4);
		}
	}

	private sealed class LaboCityPropTestHost : RecordingObjectHost, ILaboCityPropHost
	{
		private readonly ReplayedValues _values;

		public LaboCityPropTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Return(0x005CABA4);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Data(table, 44).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x0065D4F0:
					LaboCityPropObjects.DrawModelTree(instance, Machine, this);
					return 0;
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700030:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Return(function);
				case 0x00700040:
				case 0x00700050:
				case 0x00700060:
				case 0x00700070:
				case 0x00700080:
				case 0x00700090:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void DeleteArchive(uint archive) => Machine.Call(0x004066A8).Ecx(archive).Arg(1u).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint CreatePose(ReadOnlySpan<byte> record)
		{
			Machine.Call(0x0065F960).Arg(LowRangeCall.Stack).Data(record).Add();
			return Return(0x0065F960);
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Return(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Return(0x005B8624);
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateNode(uint rotation, uint flag) => Machine.Call(0x00830DF8).Ecx(rotation).Edx(flag).Data(rotation, 12).Add();
		public void ScaleNode(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();
		public void DrawModelNode(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
	}

	private sealed class FeLaserTestHost : RecordingObjectHost, IFeLaserHost
	{
		private readonly ReplayedValues _values;

		public FeLaserTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Return(0x005CABA4);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Data(table, 44).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700030:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Return(function);
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void DeleteArchive(uint archive) => Machine.Call(0x004066A8).Ecx(archive).Arg(1u).Add();
		public void ReleaseTextureList(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Return(0x008009DC);
		}

		public uint GetAreaMode()
		{
			Machine.Call(0x00807AC0).Add();
			return Return(0x00807AC0);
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

		public uint ReadSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Return(0x00816EEC);
		}

		public void SetModelFrame(uint part, uint frame) => Machine.Call(0x0081A588).Arg(part).Arg(frame).Add();

		public void DrawMarker(uint position, uint color, ushort angle, float scale, ushort kind, ushort flags) =>
			Machine.Call(0x00805804).Arg(position).Arg(color).Arg((uint)angle).Arg(scale).Arg((uint)kind).Arg((uint)flags).Data(position, 12).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
	}

	[Fact]
	public void ProximityCueThird_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065C844_proximity_cue_third.json", 10, m =>
		{
			var host = new ProximityCueThirdTestHost(m);
			switch (m.Entry)
			{
				case 0x0065C844: Assert.Equal(m.Eax, ProximityCueThirdObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065C8E0: ProximityCueThirdObject.ReleaseResources(m, host); break;
				case 0x0065C924: ProximityCueThirdObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LaboCityPropLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065C9D8_labo_prop_lifecycle.json", 41, m =>
		{
			var host = new LaboCityPropTestHost(m);
			switch (m.Entry)
			{
				case 0x0065C9D8: LaboCityPropObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065C9FC: LaboCityPropObjects.Destroy(m.Ecx, m, host); break;
				case 0x0065CA88: LaboCityPropObjects.ReleaseArchives(m, host); break;
				case 0x0065CAB8: LaboCityPropObjects.Draw(m.Ecx, m, host); break;
				case 0x0065D664: LaboCityPropObjects.LoadArchives(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LaboCityPropFactories_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065CAE8_labo_prop_factories.json", 9, m =>
		{
			var host = new LaboCityPropTestHost(m);
			switch (m.Entry)
			{
				case 0x0065CAE8: Assert.Equal(m.Eax, LaboCityPropObjects.CreateComputerArmy(m.Arg(0), m, host)); break;
				case 0x0065CC94: Assert.Equal(m.Eax, LaboCityPropObjects.CreateComputerNormal(m.Arg(0), m, host)); break;
				case 0x0065CE40: Assert.Equal(m.Eax, LaboCityPropObjects.CreateDesk(m.Arg(0), m, host)); break;
				case 0x0065CFEC: Assert.Equal(m.Eax, LaboCityPropObjects.CreatePartitionArmy(m.Arg(0), m, host)); break;
				case 0x0065D198: Assert.Equal(m.Eax, LaboCityPropObjects.CreatePartitionNormal(m.Arg(0), m, host)); break;
				case 0x0065D344: Assert.Equal(m.Eax, LaboCityPropObjects.CreateTable(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LaboCityPropDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065D4F0_labo_prop_draw.json", 14, m =>
		{
			var host = new LaboCityPropTestHost(m);
			switch (m.Entry)
			{
				case 0x0065D4F0: LaboCityPropObjects.DrawModelTree(m.Ecx, m, host); break;
				case 0x0065D5C8: LaboCityPropObjects.DrawModelSubtree(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065CAB8: LaboCityPropObjects.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FeLaserLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065D740_fe_laser_lifecycle.json", 30, m =>
		{
			var host = new FeLaserTestHost(m);
			switch (m.Entry)
			{
				case 0x0065D740: FeLaserObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065D764: FeLaserObjects.Destroy(m.Ecx, m, host); break;
				case 0x0065D7CC: FeLaserObjects.DeletingDestroySecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065D7F0: FeLaserObjects.DestroySecond(m.Ecx, m, host); break;
				case 0x0065D858: FeLaserObjects.ReleaseResources(m, host); break;
				case 0x0065E174: FeLaserObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FeLaserStep_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065D89C_fe_laser_step.json", 102, m =>
		{
			var host = new FeLaserTestHost(m);
			switch (m.Entry)
			{
				case 0x0065D89C: FeLaserObjects.Step(m.Ecx, m, host); break;
				case 0x0065D924: FeLaserObjects.ReactivateBeam(m.Ecx, m, host); break;
				case 0x0065D954: FeLaserObjects.AdvanceBeam(m.Ecx, m, host); break;
				case 0x0065DD34: FeLaserObjects.AdvanceBeamSecond(m.Ecx, m, host); break;
				case 0x0065DD18: FeLaserObjects.StepSecond(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FeLaserDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065D9D0_fe_laser_draw.json", 26, m =>
		{
			var host = new FeLaserTestHost(m);
			switch (m.Entry)
			{
				case 0x0065D9D0: FeLaserObjects.Draw(m.Ecx, m, host); break;
				case 0x0065DDB0: FeLaserObjects.DrawSecond(m.Ecx, m, host); break;
				case 0x0065DE80: FeLaserObjects.DrawStatic(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FeLaserConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065DA94_fe_laser_construct.json", 58, m =>
		{
			var host = new FeLaserTestHost(m);
			switch (m.Entry)
			{
				case 0x0065DA94: Assert.Equal(m.Eax, FeLaserObjects.Create(m.Arg(0), m, host)); break;
				case 0x0065DB10: Assert.Equal(m.Eax, FeLaserObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065DEB8: Assert.Equal(m.Eax, FeLaserObjects.CreateSecond(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
