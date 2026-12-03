using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SparkRingTestHost : RecordingObjectHost, ISparkRingHost, ISpawnRecordTaskHost
	{
		private readonly Dictionary<uint, uint[]> _results = [];
		private readonly Dictionary<uint, uint[]> _fills = [];
		private readonly Dictionary<uint, int> _used = [];

		public SparkRingTestHost(LowRangeVector machine) : base(machine)
		{
			Load(machine, "rets", _results);
			Load(machine, "fills", _fills);
		}

		private static void Load(LowRangeVector machine, string name, Dictionary<uint, uint[]> target)
		{
			if (!machine.Vector.TryGetProperty(name, out JsonElement element))
				return;
			foreach (JsonProperty property in element.EnumerateObject())
				target[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		private uint Next(uint ident)
		{
			if (!_results.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		private float NextFloat(uint ident) => BitConverter.UInt32BitsToSingle(Next(ident));

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void DestroyMotionBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public uint CallVirtual(uint instance, uint function)
		{
			Machine.Call(function).Ecx(instance).Add();
			return Next(function);
		}

		public int NextRandom() { Machine.Call(0x008587A5).Add(); return unchecked((int)Next(0x008587A5)); }

		public void TransformToLocal(uint source, Span<float> destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Edx(source).Arg(LowRangeCall.Stack).Data(source, 12).Add();
			for (int index = 0; index < 3; index++)
				destination[index] = BitConverter.UInt32BitsToSingle(_fills[0x00830AA0][index]);
		}

		public void TransformInPlace(uint vector)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Edx(vector).Arg(vector).Data(vector, 12).Add();
			for (uint index = 0; index < 3; index++)
				Machine.WriteUInt32(vector + 4 * index, _fills[0x00830AA0][index]);
		}

		public void ProjectToScreen(ReadOnlySpan<float> vector, Span<float> output)
		{
			Machine.Call(0x0082F09C).Ecx(0u).Arg("edx=" + LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data<float>(vector).Add();
			for (int index = 0; index < 3; index++)
				output[index] = BitConverter.UInt32BitsToSingle(_fills[0x0082F09C][index]);
		}

		public float MeasureVector(ReadOnlySpan<float> vector)
		{
			Machine.Call(0x0082DEF4).Ecx(LowRangeCall.Stack).Data<float>(vector).Add();
			return NextFloat(0x0082DEF4);
		}

		public void PlaySound(uint sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public uint GetPlayer(uint slot) { Machine.Call(0x0068D5A8).Arg(slot).Add(); return Next(0x0068D5A8); }
		public void ActivateEffect(uint effect) => Machine.Call(0x005073A8).Ecx(effect).Add();
		public void DrawEffect(uint effect, uint position) => Machine.Call(0x005073D0).Ecx(effect).Arg(position).Add();

		public void ConstructEffect(uint effect, uint position, ReadOnlySpan<uint> parameters, uint type, uint flags) =>
			Machine.Call(0x00506D18).Ecx(effect).Arg(position).Arg(LowRangeCall.Stack).Arg(type).Arg(flags).Data<uint>(parameters).Add();

		public void ResolveSlotPosition(ReadOnlySpan<float> zero, uint slotVector) =>
			Machine.Call(0x00520C5C).Arg(LowRangeCall.Stack).Arg(slotVector).Data<float>(zero).Data(slotVector, 12).Add();

		public uint GetModel(uint archive, uint index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(0x005B8610); }
		public uint GetTextures(uint archive, uint index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next(0x005B8624); }
		public uint GetMotion(uint archive, uint index) { Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return Next(0x005B8638); }
		public uint New(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return Next(0x008581C5); }
		public void LoadBml(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void RegisterArchiveTextures(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PushTransformationMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void AddVector(uint vector, uint addend) => Machine.Call(0x0082EBAC).Ecx(vector).Edx(addend).Data(vector, 12).Data(addend, 12).Add();
		public void SetDrawCallback(uint callback) => Machine.Call(0x0083A308).Arg(callback).Add();
		public void BeginModel() => Machine.Call(0x00835068).Add();
		public void EndModel() => Machine.Call(0x00835078).Add();
		public void DrawMotionModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();

		public uint InitializeFromSpawn(uint instance) { Machine.Call(0x00644CD0).Ecx(instance).Add(); return Next(0x00644CD0); }
		public uint InitializeFromExtra(uint instance, uint extra) { Machine.Call(0x00644B3C).Ecx(instance).Arg(extra).Add(); return Next(0x00644B3C); }
	}

	[Fact]
	public void SparkRingDriftVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643720_spark_drift.json", 11, ReplaySparkRing);

	[Fact]
	public void SparkRingDestroyVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006437AC_spark_destroy.json", 10, ReplaySparkRing);

	[Fact]
	public void SparkRingViewVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643938_spark_view.json", 31, ReplaySparkRing);

	[Fact]
	public void SparkRingStepVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643A4C_spark_step.json", 68, ReplaySparkRing);

	[Fact]
	public void SparkRingDrawVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643C84_spark_draw.json", 8, ReplaySparkRing);

	[Fact]
	public void SparkRingCreateVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643D60_spark_create.json", 11, ReplaySparkRing);

	[Fact]
	public void SparkRingArchiveVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643F0C_spark_archive.json", 8, ReplaySparkRing);

	[Fact]
	public void SparkRingCallbackVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643F2C_spark_callback.json", 15, ReplaySparkRing);

	[Fact]
	public void SparkRingRecordVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00643FB0_spark_records.json", 3, ReplaySparkRing);

	[Fact]
	public void SpawnRecordTaskDestroyVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006440FC_task_destroy.json", 10, ReplaySparkRing);

	[Fact]
	public void SpawnRecordTaskConstructVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006441F4_task_construct.json", 10, ReplaySparkRing);

	[Fact]
	public void SpawnRecordTaskStepVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00644390_task_step.json", 22, ReplaySparkRing);

	private static void ReplaySparkRing(LowRangeVector m)
	{
		var host = new SparkRingTestHost(m);
		switch (m.Entry)
		{
			case 0x00643720: SparkRingObjects.InitializeDrift(m.Ecx, m, host); break;
			case 0x006437AC: SparkRingObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
			case 0x00643938:
				Assert.Equal(m.Eax, SparkRingObjects.IsInView(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), BitConverter.UInt32BitsToSingle(m.Arg(1)), m, host));
				break;
			case 0x00643A4C: SparkRingObjects.Step(m.Ecx, m, host); break;
			case 0x00643C84: SparkRingObjects.Draw(m.Ecx, m, host); break;
			case 0x00643D60: Assert.Equal(m.Eax, SparkRingObjects.Create(m.Arg(0), m, host)); break;
			case 0x00643F0C: SparkRingObjects.ReleaseArchive(m, host); break;
			case 0x00643F2C: SparkRingObjects.ResolveFrameSlots(m, host); break;
			case 0x00643F90: SparkRingObjects.InitializeParameters(m); break;
			case 0x00643FB0: SparkRingObjects.PlaceRecords(m.Ecx, m, host); break;
			case 0x00644064: SparkRingObjects.LoadArchive(m, host); break;
			case 0x006440FC: SpawnRecordTaskObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
			case 0x00644120: SpawnRecordTaskObjects.Destroy(m.Ecx, m, host); break;
			case 0x00644170: Assert.Equal(m.Eax, SpawnRecordTaskObjects.CopyRecord(m.Ecx, m.Arg(0), m)); break;
			case 0x006441F4: Assert.Equal(m.Eax, SpawnRecordTaskObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x006442C0: Assert.Equal(m.Eax, SpawnRecordTaskObjects.ConstructWithExtra(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x00644390: SpawnRecordTaskObjects.Step(m.Ecx, m, host); break;
			case 0x006443BC: Assert.Equal(m.Eax, SpawnRecordTaskObjects.IsInactive(m.Ecx, m)); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}
}
