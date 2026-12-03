using System;
using System.Linq;
using System.Runtime.InteropServices;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class RayBounceQuadTestHost : RecordingObjectHost, IRayBounceQuadHost
	{
		private readonly ReplayedValues _values;

		public RayBounceQuadTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Return(0x005CABA4);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		private double ReturnFloat(uint ident) => BitConverter.UInt32BitsToSingle(Return(ident));

		private uint[] Filled(uint ident, int index) => Machine.Vector.GetProperty($"fill{ident:X8}")[index].EnumerateArray().Select(e => e.GetUInt32()).ToArray();

		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructLightEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA33C)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
			return 0;
		}

		public void RemoveFromEntityTable(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9DE0).Ecx(instance).Add();
		public void DestroyFieldEntityBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void ReleaseTaskResources(uint instance) => Machine.Call(0x00717E04).Ecx(instance).Add();
		public void ApplyModelRenderStates() => Machine.Call(0x007A9044).Add();
		public void SelectTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void SelectTextureStage(uint stage) => Machine.Call(0x00829D68).Ecx(stage).Add();
		public void DisableRenderState1C() => Machine.Call(0x0082DBAC).Add();
		public void EnableRenderState1C() => Machine.Call(0x0082DAB0).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void ScaleMatrix(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void DrawVertices(ReadOnlySpan<uint> vertices, uint count, uint mode) => Machine.Call(0x0082B2F0).Arg(LowRangeCall.Stack).Arg(count).Arg(mode).Data(vertices).Add();

		public uint IsAreaKindThirteen()
		{
			Machine.Call(0x00807E10).Add();
			return Return(0x00807E10);
		}

		public int FindSaveHandle(uint name)
		{
			Machine.Call(0x008288E0).Arg(name).Add();
			return unchecked((int)Return(0x008288E0));
		}

		public int QueryFile(uint handle, uint name, Span<uint> info)
		{
			Machine.Call(0x0082C2D8).Arg(handle).Arg(name).Arg(LowRangeCall.Stack).Add();
			Filled(0x0082C2D8, 0).CopyTo(info);
			return unchecked((int)Return(0x0082C2D8));
		}

		public void RunFrameStep() => Machine.Call(0x005B9204).Add();

		public uint QueryBuildMode(uint handle)
		{
			Machine.Call(0x006DC358).Arg(handle).Add();
			return Return(0x006DC358);
		}

		public uint AllocateBuffer(uint size)
		{
			Machine.Call(0x0082E940).Arg(size).Add();
			return Return(0x0082E940);
		}

		public void FreeBuffer(uint buffer) => Machine.Call(0x0082E960).Arg(buffer).Add();
		public void FillBytes(uint destination, uint value, uint size) => Machine.Call(0x0086B688).Arg(destination).Arg(value).Arg(size).Add();
		public void CopyBytes(uint destination, uint source, uint size) => Machine.Call(0x0086B6B8).Arg(destination).Arg(source).Arg(size).Add();

		public uint ClearFileStatus(ReadOnlySpan<uint> buffer, uint destination)
		{
			Machine.Call(0x0082C21C).Arg(LowRangeCall.Stack).Arg(destination).Add();
			return Return(0x0082C21C);
		}

		public void InitTextureData(uint record, uint data, uint first, uint second, uint third) =>
			Machine.Call(0x0082A9DC).Ecx(record).Edx(data).Arg(first).Arg(second).Arg(third).Add();

		public void InitTextureEntry(uint entry, uint record, uint first, uint flags) => Machine.Call(0x0082AA0C).Ecx(entry).Edx(record).Arg(first).Arg(flags).Add();
		public void RegisterTextureList(uint list) => Machine.Call(0x0081A7A8).Arg(list).Add();
		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();

		public int GetBeatTicks()
		{
			Machine.Call(0x0077B950).Add();
			return unchecked((int)Return(0x0077B950));
		}

		public void PlaySoundAt(ReadOnlySpan<uint> position, uint sound, uint flags) => Machine.Call(0x0050B7A4).Arg(LowRangeCall.Stack).Arg(sound).Arg(flags).Data(position).Add();
		public void ShowBubbleText(uint speaker, uint text, uint flags) => Machine.Call(0x007184F8).Arg(speaker).Arg(text).Arg(flags).Add();
		public void ApplySharedRecordedPoint(uint instance) => Machine.Call(0x00665CAC).Ecx(instance).Add();

		public uint TraceSegment(ReadOnlySpan<uint> from, ReadOnlySpan<uint> to, uint flags)
		{
			Machine.Call(0x0077FFFC).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(flags).Data(from).Data(to).Add();
			return Return(0x0077FFFC);
		}

		public double VectorLength(uint vector)
		{
			Machine.Call(0x0083173C).Ecx(vector).Data(vector, 12).Add();
			return ReturnFloat(0x0083173C);
		}

		public double LocalVectorLength(ReadOnlySpan<uint> vector)
		{
			Machine.Call(0x0083173C).Ecx(LowRangeCall.Stack).Data(vector).Add();
			return ReturnFloat(0x0083173C);
		}

		public void NormalizeLocalVector(Span<uint> vector) => Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data(MemoryMarshal.AsBytes(vector)).Add();
		public void AddVectorInPlace(uint target, uint addend) => Machine.Call(0x0082EBAC).Ecx(target).Edx(addend).Data(target, 12).Data(addend, 12).Add();

		public double DotProduct(ReadOnlySpan<uint> vector, uint other)
		{
			Machine.Call(0x0082F9E0).Ecx(LowRangeCall.Stack).Edx(other).Data(vector).Data(other, 12).Add();
			return ReturnFloat(0x0082F9E0);
		}

		public double Distance(uint first, uint second)
		{
			Machine.Call(0x00836208).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return ReturnFloat(0x00836208);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Return(0x0068D5A8);
		}

		public uint GetControllerIndex()
		{
			Machine.Call(0x00694C6C).Add();
			return Return(0x00694C6C);
		}

		public uint PadHasMask(uint pad, uint mask)
		{
			Machine.Call(0x007C1100).Ecx(pad).Arg(mask).Add();
			return Return(0x007C1100);
		}

		public void PlaySoundAtRecord(uint sound, uint position, uint first, uint second) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Add();

		public void SendMessageRecord(ReadOnlySpan<byte> record) =>
			Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record[..2]).Data(record[4..0x10]).Data(record[0x10..0x15]).Add();

		public void ProjectPlayerOffset(uint player, uint angle, out uint first, out uint second)
		{
			Machine.Call(0x0069BB6C).Ecx(player).Arg(angle).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();
			first = Filled(0x0069BB6C, 0)[0];
			second = Filled(0x0069BB6C, 1)[0];
		}
	}

	[Fact]
	public void TexturedQuadLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("00664E20_textured_quad_lifecycle.json", 12, m =>
		{
			var host = new RayBounceQuadTestHost(m);
			switch (m.Entry)
			{
				case 0x00664E20: TexturedQuadFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00664E44: TexturedQuadFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x006650C8: Assert.Equal(m.Eax, TexturedQuadFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x00665144: Assert.Equal(m.Eax, TexturedQuadFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TexturedQuadDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("00664E94_textured_quad_draw.json", 11, m =>
		{
			var host = new RayBounceQuadTestHost(m);
			switch (m.Entry)
			{
				case 0x00664E94: TexturedQuadFieldObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void QuadTextureArchive_MatchUnicornGolden() =>
		LowRangeVector.Replay("006651B4_quad_texture_archive.json", 29, m =>
		{
			var host = new RayBounceQuadTestHost(m);
			switch (m.Entry)
			{
				case 0x006651B4: QuadTextureArchive.LoadFromSave(m, host); break;
				case 0x006652A8: QuadTextureArchive.StoreFromArguments(m.Arg(0), m.Arg(1), m, host); break;
				case 0x006652B0: QuadTextureArchive.Store(m.Vector.GetProperty("inEax").GetUInt32(), m.Edx, m, host); break;
				case 0x00665320: QuadTextureArchive.Release(m, host); break;
				case 0x00665354: QuadTextureArchive.Forget(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BounceCleanupLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("00665360_bounce_cleanup_lifecycle.json", 14, m =>
		{
			var host = new RayBounceQuadTestHost(m);
			switch (m.Entry)
			{
				case 0x00665360: RayBounceFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00665384: RayBounceFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x006653EC: CleanupTaskFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00665410: CleanupTaskFieldObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RayBounceUpdate_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066546C_ray_bounce_update.json", 93, m =>
		{
			var host = new RayBounceQuadTestHost(m);
			switch (m.Entry)
			{
				case 0x0066546C: RayBounceFieldObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void RayBounceProximity_MatchUnicornGolden() =>
		LowRangeVector.Replay("00665864_ray_bounce_proximity.json", 181, m =>
		{
			var host = new RayBounceQuadTestHost(m);
			switch (m.Entry)
			{
				case 0x00665864: RayBounceFieldObject.UpdatePlayerProximity(m.Ecx, m.Arg(0), m, host); break;
				case 0x00665BA4: RayBounceFieldObject.SendHitMessageFromArguments(m.Arg(0), m.Arg(1), m.Arg(2), m, host); break;
				case 0x00665BB0: RayBounceFieldObject.SendHitMessage(m.Vector.GetProperty("inEax").GetUInt32(), m.Ecx, m.Edx, m, host); break;
				case 0x00665C34: RayBounceFieldObject.SendPlayerReleaseMessage(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
