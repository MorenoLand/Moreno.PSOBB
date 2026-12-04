using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FsFieldHost(LowRangeVector machine) : RecordingObjectHost(machine), IFsFieldHost
	{
		private readonly ReplayedValues _values = new(machine);

		public void LoadAllocation() => Allocated = _values.Next("allocation");

		public void DestroyFieldBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();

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

		public int QueryPause()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)_values.Next("paused");
		}

		public void StepFrame(uint instance) => Machine.Call(0x0061345C).Ecx(instance).Add();

		public uint FindPlayer(uint index)
		{
			Machine.Call(0x007B4D18).Arg(index).Add();
			return _values.Next("player");
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void ScaleByVector(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DrawLightSprite(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void SetColor(ReadOnlySpan<float> color) => Machine.Call(0x0082D710).Arg(LowRangeCall.Stack).Data(color).Add();
		public void SetColorAt(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("allocation");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public int GetAreaMode()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)_values.Next("area");
		}

		public void SetQuestFlag(uint index) => Machine.Call(0x006BB100).Arg(index).Add();

		public int GetQuestFlag(uint index)
		{
			Machine.Call(0x006BB254).Arg(index).Add();
			return (int)_values.Next("flags");
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyFieldEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void DestroyVtableB2BC60Class(uint instance) => Machine.Call(0x0063323C).Ecx(instance).Add();
	}

	[Fact]
	public void FsMonument_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00632060_fs_monument.json", 61, m =>
		{
			var host = new FsFieldHost(m);
			switch (m.Entry)
			{
				case 0x00632060: FsMonumentSupport.ApplyProgress(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632114: FsMonumentSupport.SetDefaults(m); break;
				case 0x00632134: FsMonumentSupport.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FsNiji_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00632274_fs_niji.json", 138, m =>
		{
			var host = new FsFieldHost(m);
			switch (m.Entry)
			{
				case 0x00632274: FsNijiObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632298: FsNijiObject.Destroy(m.Ecx, m, host); break;
				case 0x006322E8: FsNijiObject.ReleaseArchive(m, host); break;
				case 0x00632308:
					host.LoadAllocation();
					Assert.Equal(m.Eax, FsNijiObject.Create(m.Arg(0), m, host));
					break;
				case 0x00632384: Assert.Equal(m.Eax, FsNijiObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00632440: FsNijiObject.UpdateScale(m.Ecx, m); break;
				case 0x00632490: FsNijiObject.Update(m.Ecx, m, host); break;
				case 0x00632510: FsNijiObject.Draw(m.Ecx, m, host); break;
				case 0x006325F4: FsNijiObject.Load(m, host); break;
				case 0x00632678: Assert.Equal((int)m.Eax, FsNijiObject.IsPlayerNear(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FsYukaKaiten_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006326B8_fs_yukakaiten.json", 55, m =>
		{
			var host = new FsFieldHost(m);
			switch (m.Entry)
			{
				case 0x006326B8: FsYukaKaitenObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006326DC: FsYukaKaitenObject.Destroy(m.Ecx, m, host); break;
				case 0x0063272C: FsYukaKaitenObject.ReleaseArchive(m, host); break;
				case 0x0063274C:
					host.LoadAllocation();
					Assert.Equal(m.Eax, FsYukaKaitenObject.Create(m.Arg(0), m, host));
					break;
				case 0x006327C8: Assert.Equal(m.Eax, FsYukaKaitenObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006328E0: FsYukaKaitenObject.Update(m.Ecx, m, host); break;
				case 0x006328F8: FsYukaKaitenObject.Draw(m.Ecx, m, host); break;
				case 0x00632990: FsYukaKaitenObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FsFieldDestructorChains_MatchUnicornGolden() =>
		LowRangeVector.Replay("00632A14_fs_destructors.json", 65, m =>
		{
			var host = new FsFieldHost(m);
			switch (m.Entry)
			{
				case 0x00632A14: FsFieldDestructorChains.DeletingDestroyBase(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632A38: FsFieldDestructorChains.DeletingDestroyMiddle(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632A5C: FsFieldDestructorChains.DeletingDestroyVtableB2BC60(m.Ecx, m.Arg(0), host); break;
				case 0x00632A80: FsFieldDestructorChains.DeletingDestroyVtableB2BCC0(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632AA4: FsFieldDestructorChains.DestroyVtableB2BCC0(m.Ecx, m, host); break;
				case 0x00632B0C: FsFieldDestructorChains.DestroyBase(m.Ecx, m, host); break;
				case 0x00632B5C: FsFieldDestructorChains.DeletingDestroyVtableB2BD68(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632B80: FsFieldDestructorChains.DestroyVtableB2BD68(m.Ecx, m, host); break;
				case 0x00632BE8: FsFieldDestructorChains.DeletingDestroyVtableB2BE10(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632C0C: FsFieldDestructorChains.DestroyVtableB2BE10(m.Ecx, m, host); break;
				case 0x00632C74: FsFieldDestructorChains.DestroyMiddle(m.Ecx, m, host); break;
				case 0x00632CC4: FsFieldDestructorChains.DeletingDestroyVtableB2BEB8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632CE8: FsFieldDestructorChains.DestroyVtableB2BEB8(m.Ecx, m, host); break;
				case 0x00632D50: FsFieldDestructorChains.DeletingDestroyVtableB2BCF8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632D74: FsFieldDestructorChains.DestroyVtableB2BCF8(m.Ecx, m, host); break;
				case 0x00632DDC: FsFieldDestructorChains.DeletingDestroyVtableB2BDA0(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632E00: FsFieldDestructorChains.DestroyVtableB2BDA0(m.Ecx, m, host); break;
				case 0x00632E68: FsFieldDestructorChains.DeletingDestroyVtableB2BE48(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632E8C: FsFieldDestructorChains.DestroyVtableB2BE48(m.Ecx, m, host); break;
				case 0x00632EF4: FsFieldDestructorChains.DeletingDestroyVtableB2BEF0(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632F18: FsFieldDestructorChains.DestroyVtableB2BEF0(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
