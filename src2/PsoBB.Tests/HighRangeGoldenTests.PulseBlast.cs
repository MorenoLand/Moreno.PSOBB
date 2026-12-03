using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PulseBlastTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPulseBlastHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint NextAllocation() => _values.Next("allocation");

		public void AdvanceAnimation(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();

		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();

		public void SpawnEffectAt(ReadOnlySpan<float> position, int kind) => Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(kind).Data(position).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _values.Next("players");
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x00650D24:
					PulseBlastObjects.CountHit(instance, Machine, this);
					return 0;
				case 0x007BA468:
				case 0x00651934:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("check");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00700010:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Arg(arguments[2]).Arg(arguments[3]).Arg(arguments[4]).Arg(arguments[5]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public int GetAreaIndex()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)_values.Next("area"));
		}

		public uint IsOperationModeCategory6()
		{
			Machine.Call(0x00807DE4).Add();
			return _values.Next("mode");
		}

		public uint GetPauseCheck()
		{
			Machine.Call(0x004F7C84).Add();
			return _values.Next("paused");
		}

		public void PlaySound(uint sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void ScaleByVector(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void SendEffectEvent(uint instance, uint position, uint value) => Machine.Call(0x005C9874).Arg(instance).Arg(position).Arg(value).Data(position, 12).Add();

		public uint MarkLinkedObject(uint instance)
		{
			Machine.Call(0x008113BC).Arg(instance).Add();
			return 0;
		}

		public void ReportHitRecord(uint instance, uint record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(BitConverter.GetBytes(record)).Add();

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();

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

		public void ApplyMotionPreset(uint instance, uint entry) => Machine.Call(0x007AA4C8).Ecx(instance).Arg(entry).Add();

		public void InitializeColliders(uint instance, uint table, uint count) =>
			Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Data(table, 44).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("new");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void AddMotionEntry(uint id, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion) =>
			Machine.Call(0x0060895C).Arg(id).Arg(model).Arg(textures).Arg(recordValue).Arg(height).Arg(LowRangeCall.Stack).Data(motion).Add();

		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyMember(uint member) => Machine.Call(0x005770EC).Ecx(member).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x0066E298).Ecx(instance).Add();
		public void StepMember(uint member) => Machine.Call(0x005771A4).Ecx(member).Add();

		public uint TestPlayerFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _values.Next("flags");
		}

		public double Distance(uint first, uint second)
		{
			Machine.Call(0x00836208).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("distances"));
		}

		public void PlayEntitySound(uint sound, uint instance, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();

		public void TransformVectorInPlace(uint matrix, Span<float> vector)
		{
			Machine.Calls.Add($"0082eab8 ecx={matrix:x8} edx={LowRangeCall.Stack} {LowRangeCall.Stack} +{Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(vector)).ToLowerInvariant()}");
			for (int index = 0; index < 3; index++)
				vector[index] = BitConverter.UInt32BitsToSingle(_values.Next("transformed"));
		}

		public void TransformPoint(uint matrix, ReadOnlySpan<float> point, Span<float> result)
		{
			Machine.Calls.Add($"00830aa0 ecx={matrix:x8} edx={LowRangeCall.Stack} {LowRangeCall.Stack} +{Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(point)).ToLowerInvariant()}");
			for (int index = 0; index < 3; index++)
				result[index] = BitConverter.UInt32BitsToSingle(_values.Next("transformed"));
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)_values.Next("rands"));
		}
	}

	[Fact]
	public void PulseBlastUpdates_MatchUnicornGolden() =>
		LowRangeVector.Replay("00650790_pulse_blast_update.json", 125, m =>
		{
			var host = new PulseBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00650790: PulseBlastObjects.UpdateSchedule(m.Ecx, m, host); break;
				case 0x00650A40: PulseBlastObjects.UpdateRepeater(m.Ecx, m, host); break;
				case 0x00650ADC: PulseBlastObjects.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PulseBlastState_MatchUnicornGolden() =>
		LowRangeVector.Replay("00650B58_pulse_blast_state.json", 76, m =>
		{
			var host = new PulseBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00650B58: PulseBlastObjects.InitializePath(m.Ecx, m); break;
				case 0x00650C24: PulseBlastObjects.SetStage(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00650C84: PulseBlastObjects.Start(m.Ecx, m, host); break;
				case 0x00650CE4: Assert.Equal(m.Eax, PulseBlastObjects.ReturnOne()); break;
				case 0x00650CEC:
					Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(PulseBlastObjects.RelayEvent(m.Ecx, m.Arg(1), m, host)));
					break;
				case 0x00650D24:
					Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(PulseBlastObjects.CountHit(m.Ecx, m, host)));
					break;
				case 0x00650DE4: PulseBlastObjects.ClearCurrentArchive(m); break;
				case 0x00650FB8: PulseBlastObjects.InitializeTuning(m); break;
				case 0x00650FD8: PulseBlastObjects.SelectLoadedArchive(m); break;
				case 0x00651190: PulseBlastObjects.ResetTimer(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PulseBlastConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("00650DF0_pulse_blast_construct.json", 17, m =>
		{
			var host = new PulseBlastTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x00650DF0: Assert.Equal(m.Eax, PulseBlastObjects.Create(m.Arg(0), m, host)); break;
				case 0x00650E6C: Assert.Equal(m.Eax, PulseBlastObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00650FFC: PulseBlastObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EmberDrift_MatchUnicornGolden() =>
		LowRangeVector.Replay("006511AC_ember_drift.json", 153, m =>
		{
			var host = new PulseBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x006511AC: EmberDriftObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006511D0: EmberDriftObjects.Destroy(m.Ecx, m, host); break;
				case 0x0065124C: EmberDriftObjects.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
