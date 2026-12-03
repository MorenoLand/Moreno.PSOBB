using System;
using System.Runtime.InteropServices;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class EffectObjectsTestHost(LowRangeVector machine) : RecordingObjectHost(machine),
		ICameraFrontEffectHost, IAlternatingModelHost, IDistanceCulledEffectHost, IPairedBufferHolderHost
	{
		private readonly ReplayedValues _values = new(machine);

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		/// <summary>Takes the allocation result the vector recorded for 0x005CABA4.</summary>
		public void PrepareAllocation() => Allocated = Next(0x005CABA4);

		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructFieldEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySetDataThroughSlot(uint instance, uint function, uint setData) => Machine.Call(function).Ecx(instance).Arg(setData).Add();

		public uint CreateEffectHandle(uint position, uint kind, uint flags)
		{
			Machine.Call(0x0050981C).Arg(position).Arg(kind).Arg(flags).Data(position, 12).Add();
			return Next(0x0050981C);
		}

		public void PushTransformMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateEuler(int x, int y, int z) => Machine.Call(0x0082DF5C).Ecx(0u).Edx(unchecked((uint)x)).Arg(y).Arg(z).Add();

		public void TransformDirection(Span<float> direction)
		{
			Machine.Call(0x0082EAB8).Ecx(0u).Arg(LowRangeCall.Stack).Data(MemoryMarshal.AsBytes(direction)).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("transformed").GetString()!).CopyTo(MemoryMarshal.AsBytes(direction));
		}

		public void PopTransformMatrix() => Machine.Call(0x0082DA80).Add();

		public double NormalizeVector(Span<float> vector)
		{
			Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data(MemoryMarshal.AsBytes(vector)).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082DF08));
		}

		public void AddVector(Span<float> vector, uint addend) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Edx(addend).Data(MemoryMarshal.AsBytes(vector)).Data(addend, 12).Add();

		public void SetEffectPosition(uint effect, uint position) => Machine.Call(0x00508DB8).Ecx(effect).Arg(position).Data(position, 12).Add();

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyModelBase(uint instance) => Machine.Call(0x0065FDA0).Ecx(instance).Add();
		public void ConstructModelBase(uint instance, uint parent, uint setData) => Machine.Call(0x0065FE18).Ecx(instance).Arg(parent).Arg(setData).Add();
		public void RefreshModelBase(uint instance) => Machine.Call(0x0065FEEC).Ecx(instance).Add();

		public float AbsoluteValue(uint valueBits)
		{
			Machine.Call(0x0082E900).Arg(valueBits).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0082E900));
		}

		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		public uint ProbeRange(uint instance, uint first, uint second)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return Next(0x007BA468);
		}

		public uint CallRangeGate(uint instance, uint function, uint first, uint second)
		{
			Machine.Call(function).Ecx(instance).Arg(first).Arg(second).Add();
			return Next(function);
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrixCopy() => Machine.Call(0x0082D7B0).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateEuler(uint x, uint y, uint z) => Machine.Call(0x0083A314).Ecx(0u).Edx(x).Arg(y).Arg(z).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void DebugPrint(uint first, uint second) => Machine.Call(0x0061CDB0).Arg(first).Arg(second).Add();

		public uint OperatorNew(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next(0x008009DC);
		}

		public void RegisterModelSlot(uint slot, uint model, uint textures, uint sizeBits, uint flags) =>
			Machine.Call(0x006086E8).Arg(slot).Arg(model).Arg(textures).Arg(sizeBits).Arg(flags).Add();

		public void ReleaseTextureList(uint textures) => Machine.Call(0x00829DE0).Ecx(textures).Add();
		public void FreeTextureList(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public double DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA2C));
		}

		public void SetEffectTarget(uint effect, uint target) => Machine.Call(0x00508DD0).Ecx(effect).Arg(target).Data(target, 12).Add();
		public void SetEffectLevel(uint effect, uint valueBits) => Machine.Call(0x00508DAC).Ecx(effect).Arg(valueBits).Add();
		public void SetEffectColor(uint effect, uint color) => Machine.Call(0x00508EE4).Ecx(effect).Arg(color).Add();
		public void SetEffectHighBits(uint effect, uint bits) => Machine.Call(0x00508F08).Ecx(effect).Arg(bits).Add();
		public void ClearEffectLowBits(uint effect, uint bits) => Machine.Call(0x00508F28).Ecx(effect).Arg(bits).Add();
		public void ClearEffectHighBits(uint effect, uint bits) => Machine.Call(0x00508F38).Ecx(effect).Arg(bits).Add();

		public uint CreateEffectWithFlags(uint position, uint record, uint kind, uint flags)
		{
			Machine.Call(0x00509DC4).Arg(position).Arg(record).Arg(kind).Arg(flags).Data(position, 12).Data(record, 12).Add();
			return Next(0x00509DC4);
		}

		public uint CreateEffect(uint position, uint record, uint kind)
		{
			Machine.Call(0x00509B24).Arg(position).Arg(record).Arg(kind).Data(position, 12).Data(record, 12).Add();
			return Next(0x00509B24);
		}

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public uint AllParentsUnqueued(uint instance)
		{
			Machine.Call(0x008173B4).Ecx(instance).Add();
			return Next(0x008173B4);
		}

		public void DebugPrint(uint first, uint second, uint third, uint fourth) =>
			Machine.Call(0x0061CDB0).Arg(first).Arg(second).Arg(third).Arg(fourth).Add();

		public void FreeBlock(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
	}

	[Fact]
	public void CameraFrontEffect_MatchUnicornGolden() =>
		LowRangeVector.Replay("00660064_camera_front_effect.json", 54, m =>
		{
			var host = new EffectObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00660064: CameraFrontEffectObjects.DeletingDestroy(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00660088: CameraFrontEffectObjects.Destroy(m.Ecx, m, host); break;
				case 0x006600FC:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, CameraFrontEffectObjects.Create(m.Arg(0), m.Arg(1), m, host));
					break;
				case 0x00660174: Assert.Equal(m.Eax, CameraFrontEffectObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00660208: CameraFrontEffectObjects.Step(m.Ecx, m, host); break;
				case 0x00660210: CameraFrontEffectObjects.MoveToCameraFront(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void AlternatingModel_MatchUnicornGolden() =>
		LowRangeVector.Replay("006602E0_alternating_model.json", 133, m =>
		{
			var host = new EffectObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x006602E0: AlternatingModelObjects.DeletingDestroy(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00660304: AlternatingModelObjects.Destroy(m.Ecx, m, host); break;
				case 0x0066036C: Assert.Equal(m.Eax, AlternatingModelObjects.CheckRange(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006603BC: AlternatingModelObjects.Draw(m.Ecx, m, host); break;
				case 0x00660420: AlternatingModelObjects.Refresh(m.Ecx, m, host); break;
				case 0x00660478: AlternatingModelObjects.ReleaseResources(m, host); break;
				case 0x006604BC:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, AlternatingModelObjects.Create(m.Arg(0), m, host));
					break;
				case 0x00660538: Assert.Equal(m.Eax, AlternatingModelObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006605F0: AlternatingModelObjects.InitializeTuningGlobals(m); break;
				case 0x00660610: AlternatingModelObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void DistanceCulledEffect_MatchUnicornGolden() =>
		LowRangeVector.Replay("006606F8_distance_culled_effect.json", 327, m =>
		{
			var host = new EffectObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x006606F8: DistanceCulledEffectObjects.DeletingDestroyBase(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0066071C: DistanceCulledEffectObjects.DeletingDestroyLeaf(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00660740: DistanceCulledEffectObjects.DestroyLeaf(m.Ecx, m, host); break;
				case 0x00660790: DistanceCulledEffectObjects.DestroyBase(m.Ecx, m, host); break;
				case 0x00660804: DistanceCulledEffectObjects.DeletingDestroyMiddle(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00660828: DistanceCulledEffectObjects.DestroyMiddle(m.Ecx, m, host); break;
				case 0x006608D4: DistanceCulledEffectObjects.Step(m.Ecx, m, host); break;
				case 0x0066092C: Assert.Equal(m.Eax, DistanceCulledEffectObjects.CheckTaskState(m.Ecx, host)); break;
				case 0x00660938:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, DistanceCulledEffectObjects.CreateLeaf(m.Arg(0), m, host));
					break;
				case 0x006609B4: Assert.Equal(m.Eax, DistanceCulledEffectObjects.ConstructLeaf(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00660A1C: Assert.Equal(m.Eax, DistanceCulledEffectObjects.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00660AAC: DistanceCulledEffectObjects.CreateHeldEffect(m.Ecx, m, host); break;
				case 0x00660CE4: Assert.Equal(m.Eax, DistanceCulledEffectObjects.IsKindInRange(m.IntArg(0)) ? 1u : 0u); break;
				case 0x00660D00: DistanceCulledEffectObjects.RefreshEffect(m.Ecx, m, host); break;
				case 0x00660EC4: DistanceCulledEffectObjects.SetCullingLimit(m.Ecx, m.Arg(0), m); break;
				case 0x00660F20: Assert.Equal(m.Eax, DistanceCulledEffectObjects.IsFlagged(m.Ecx, m) ? 1u : 0u); break;
				case 0x00660F38: DistanceCulledEffectObjects.StoreFlagWords(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PairedBufferHolder_MatchUnicornGolden() =>
		LowRangeVector.Replay("00660878_paired_buffer_holder.json", 9, m =>
		{
			var host = new EffectObjectsTestHost(m);
			switch (m.Entry)
			{
				case 0x00660878: PairedBufferHolderObjects.DeletingDestroy(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0066089C: PairedBufferHolderObjects.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
