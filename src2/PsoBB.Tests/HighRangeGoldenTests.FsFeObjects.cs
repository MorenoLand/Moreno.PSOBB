using System;
using System.Linq;
using System.Runtime.InteropServices;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FsDokanbanHost : RecordingObjectHost, IFsDokanbanHost
	{
		private readonly ReplayedValues _values;

		public FsDokanbanHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("alloc");
		}

		public void DestroyParent(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructParent(uint instance, uint argument) => Machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
	}

	[Fact]
	public void FsDokanban_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006372D4_fs_dokanban.json", 48, m =>
		{
			var host = new FsDokanbanHost(m);
			switch (m.Entry)
			{
				case 0x006372D4: FsDokanbanObjects.DrawSmallSign(m.Ecx, m, host); break;
				case 0x00637494: FsDokanbanObjects.LoadDokanban01(m, host); break;
				case 0x00637518: FsDokanbanObjects.DeletingDestroyDokanban02(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063753C: FsDokanbanObjects.DestroyDokanban02(m.Ecx, m, host); break;
				case 0x0063758C: FsDokanbanObjects.ReleaseDokanban02(m, host); break;
				case 0x006375AC: Assert.Equal(m.Eax, FsDokanbanObjects.CreateDokanban02(m.Arg(0), m, host)); break;
				case 0x00637628: Assert.Equal(m.Eax, FsDokanbanObjects.ConstructDokanban02(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006376D4: FsDokanbanObjects.LoadDokanban02(m, host); break;
				case 0x00637758: FsDokanbanObjects.DeletingDestroyDokanban03(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063777C: FsDokanbanObjects.DestroyDokanban03(m.Ecx, m, host); break;
				case 0x006377CC: FsDokanbanObjects.ReleaseDokanban03(m, host); break;
				case 0x006377EC: Assert.Equal(m.Eax, FsDokanbanObjects.CreateDokanban03(m.Arg(0), m, host)); break;
				case 0x00637868: Assert.Equal(m.Eax, FsDokanbanObjects.ConstructDokanban03(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00637914: FsDokanbanObjects.DrawLargeSign(m.Ecx, m, host); break;
				case 0x00637B5C: FsDokanbanObjects.LoadDokanban03(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class FeTankHikariHost : RecordingObjectHost, IFeTankHikariHost
	{
		private readonly ReplayedValues _values;

		public FeTankHikariHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("alloc");
		}

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return (int)_values.Next("rands");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
	}

	[Fact]
	public void FeTankHikari_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00637BE0_fe_tank_hikari.json", 106, m =>
		{
			var host = new FeTankHikariHost(m);
			switch (m.Entry)
			{
				case 0x00637BE0: FeTankHikariObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00637C04: FeTankHikariObject.Destroy(m.Ecx, m, host); break;
				case 0x00637C54: FeTankHikariObject.Draw(m.Ecx, m, host); break;
				case 0x00637CE8: FeTankHikariObject.Update(m.Ecx, m, host); break;
				case 0x00637E8C: FeTankHikariObject.ReleaseArchive(m, host); break;
				case 0x00637EAC: Assert.Equal(m.Eax, FeTankHikariObject.Create(m.Arg(0), m, host)); break;
				case 0x00637FEC: FeTankHikariObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class FeCollisionZoneHost : RecordingObjectHost, IFeCollisionZoneHost
	{
		private static readonly byte[] HexahedronFill = Enumerable.Range(0, 0x60).Select(k => (byte)(0x40 + k)).ToArray();
		private static readonly byte[] SphereFill = Enumerable.Range(0, 0x10).Select(k => (byte)(0xA0 + k)).ToArray();

		private readonly ReplayedValues _values;

		public FeCollisionZoneHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("alloc");
		}

		public void DestroyCollisionBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void ConstructCollisionBase(uint instance, uint argument) => Machine.Call(0x00770748).Ecx(instance).Arg(argument).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA33C)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
			return 0;
		}

		public void UnregisterFieldEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void Delete(uint memory) => Machine.Call(0x00857E98).Arg(memory).Add();
		public void ResetCollisionState(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void AttachColliders(uint instance, uint colliders, uint flag) => Machine.Call(0x007B9A88).Ecx(instance).Arg(colliders).Arg(flag).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void ConfigureBoxCollider(uint instance) => Machine.Call(0x00638530).Ecx(instance).Add();
		public void ConfigureSphereCollider(uint instance) => Machine.Call(0x006384D8).Ecx(instance).Add();

		public void BuildHexahedron(uint x, uint y, uint z, uint angle, uint collider, Span<uint> corners)
		{
			Machine.Call(0x007B97D0).Arg(x).Arg(y).Arg(z).Arg(angle).Arg(collider).Arg(LowRangeCall.Stack).Add();
			HexahedronFill.CopyTo(MemoryMarshal.AsBytes(corners));
		}

		public void BuildSphere(uint x, uint y, uint z, uint collider, Span<uint> sphere)
		{
			Machine.Call(0x007B97A0).Arg(x).Arg(y).Arg(z).Arg(collider).Arg(LowRangeCall.Stack).Add();
			SphereFill.CopyTo(MemoryMarshal.AsBytes(sphere));
		}

		public int HexahedronIntersectsSphere(ReadOnlySpan<uint> corners, ReadOnlySpan<uint> sphere)
		{
			Machine.Call(0x0083D2FC).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(corners).Data(sphere).Add();
			return (int)_values.Next("hexes");
		}

		public int SpheresIntersect(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second)
		{
			Machine.Call(0x0083DBD4).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(first).Data(second).Add();
			return (int)_values.Next("spheres");
		}
	}

	[Fact]
	public void FeCollisionZone_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00638070_fe_collision_zone.json", 16, m =>
		{
			var host = new FeCollisionZoneHost(m);
			switch (m.Entry)
			{
				case 0x00638070: FeCollisionZoneObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00638094: FeCollisionZoneObject.Destroy(m.Ecx, m, host); break;
				case 0x0063810C: Assert.Equal(m.Eax, FeCollisionZoneObject.Create(m.Arg(0), m, host)); break;
				case 0x00638188: Assert.Equal(m.Eax, FeCollisionZoneObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FeCollisionZoneUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006382DC_fe_collision_zone_update.json", 84, m =>
			FeCollisionZoneObject.Update(m.Ecx, m, new FeCollisionZoneHost(m)));
}
