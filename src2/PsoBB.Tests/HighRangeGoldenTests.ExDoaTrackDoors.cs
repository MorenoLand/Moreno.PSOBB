using System;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ExDoaTrackDoorTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IExDoaTrackDoorHost
	{
		private readonly ReplayedValues _values = new(machine);
		private int _samples;

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		/// <summary>Takes the allocation result the vector recorded for 0x005CABA4.</summary>
		public void PrepareAllocation() => Allocated = Next(0x005CABA4);

		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructFieldEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySetData(uint instance, uint setData) => Machine.Call(0x007BA33C).Ecx(instance).Arg(setData).Add();

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Next(0x00807AC0);
		}

		public void PlaySound(uint sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public uint IsPlayerNear(uint instance, float rangeSquared)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add();
			return Next(0x006134C8);
		}

		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public uint OperatorNew(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public void ReleaseTextureList(uint list) => Machine.Call(0x00829DE0).Ecx(list).Add();
		public void FreeTextureList(uint list) => Machine.Call(0x0082E960).Arg(list).Add();
		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void PoseFirstVariant(uint instance) => Machine.Call(0x00656644).Ecx(instance).Add();
		public void PoseSecondVariant(uint instance) => Machine.Call(0x00656460).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void SetMotionTime(float time) => Machine.Call(0x008304C8).Arg(time).Add();

		public void SampleModel(uint model, Span<float> position)
		{
			Machine.Call(0x0082FACC).Ecx(model).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();
			JsonElement rows = Machine.Vector.GetProperty("positions");
			JsonElement row = rows[Math.Min(_samples++, rows.GetArrayLength() - 1)];
			for (int k = 0; k < 3; k++)
				position[k] = BitConverter.UInt32BitsToSingle(row[k].GetUInt32());
		}

		public void SubtractVector(Span<float> target, ReadOnlySpan<float> source)
		{
			Machine.Call(0x0082F9C4).Ecx($"{LowRangeCall.Stack} edx={LowRangeCall.Stack}").Data<float>(target).Data(source).Add();
			for (int k = 0; k < 3; k++)
				target[k] = (float)((double)target[k] - source[k]);
		}

		public void AddVector(Span<float> target, uint addend)
		{
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Edx(addend).Data<float>(target).Data(addend, 12).Add();
			for (int k = 0; k < 3; k++)
				target[k] = (float)((double)target[k] + BitConverter.UInt32BitsToSingle(Machine.ReadUInt32(addend + 4 * (uint)k)));
		}

		public void DirectionToAngles(ReadOnlySpan<float> direction, out int angleX, out int angleZ)
		{
			Machine.Call(0x007A8D98).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(direction).Add();
			angleX = unchecked((int)_values.Next("angle_x"));
			angleZ = unchecked((int)_values.Next("angle_z"));
		}

		public uint TurnToward(uint current, int target, int step)
		{
			Machine.Call(0x007A8C74).Arg(current).Arg(target).Arg(step).Add();
			return Next(0x007A8C74);
		}

		public int AngleDifference(int from, int to)
		{
			Machine.Call(0x007A900C).Arg(from).Arg(to).Add();
			return unchecked((int)Next(0x007A900C));
		}

		public uint FindFloorRecord(ReadOnlySpan<float> position, uint kind)
		{
			Machine.Call(0x00780630).Arg(LowRangeCall.Stack).Arg(kind).Data(position).Add();
			return Next(0x00780630);
		}

		public void DrawDebugLine(ReadOnlySpan<float> from, ReadOnlySpan<float> to, uint color, uint secondColor) =>
			Machine.Call(0x0061CDB0).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(color).Arg(secondColor).Data(from).Data(to).Add();

		public uint IsFrameSuspended()
		{
			Machine.Call(0x004F7C84).Add();
			return Next(0x004F7C84);
		}

		public void SetTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrix(uint axis, uint angle) => Machine.Call(0x0082D8BC).Ecx(axis).Edx(angle).Add();
		public void RotateDepthAxis(uint axis, uint angle) => Machine.Call(0x00830C04).Ecx(axis).Edx(angle).Add();
		public void BeginPosedDraw() => Machine.Call(0x0082FA9C).Add();
		public void EndPosedDraw() => Machine.Call(0x0082FAAC).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();
	}

	[Fact]
	public void ExDoaTrackDoorSwitch_MatchUnicornGolden() =>
		LowRangeVector.Replay("006535F8_ex_doa_track_door_switch.json", 45, m =>
		{
			var host = new ExDoaTrackDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x006535F8: ExDoaTrackDoorObjects.BeginActivation(m.Ecx, m, host); break;
				case 0x006536E8: ExDoaTrackDoorObjects.StepReleaseTimer(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExDoaTrackDoorArchives_MatchUnicornGolden() =>
		LowRangeVector.Replay("00653724_ex_doa_track_door_archives.json", 20, m =>
		{
			var host = new ExDoaTrackDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x00653724: ExDoaTrackDoorObjects.LoadArchive(m, host); break;
				case 0x00653ACC: ExDoaTrackDoorObjects.ReleaseFirstVariantResources(m, host); break;
				case 0x006541E4: ExDoaTrackDoorObjects.ReleaseSecondVariantResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExDoaTrackDoorDestroy_MatchUnicornGolden() =>
		LowRangeVector.Replay("006537DC_ex_doa_track_door_destroy.json", 42, m =>
		{
			var host = new ExDoaTrackDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x006537DC: ExDoaTrackDoorObjects.DeletingDestroyBase(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00653800: ExDoaTrackDoorObjects.DeletingDestroyFirstVariant(m.Ecx, m.IntArg(0), m, host); break;
				case 0x006538C4: ExDoaTrackDoorObjects.DeletingDestroySecondVariant(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00653938: ExDoaTrackDoorObjects.DeletingDestroyThirdVariant(m.Ecx, m.IntArg(0), m, host); break;
				case 0x006539AC: ExDoaTrackDoorObjects.DeletingDestroyFourthVariant(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00653A20: ExDoaTrackDoorObjects.DeletingDestroyFifthVariant(m.Ecx, m.IntArg(0), m, host); break;
				case 0x00653824: ExDoaTrackDoorObjects.DestroyFirstVariant(m.Ecx, m, host); break;
				case 0x00653874: ExDoaTrackDoorObjects.DestroyBase(m.Ecx, m, host); break;
				case 0x006538E8: ExDoaTrackDoorObjects.DestroySecondVariant(m.Ecx, m, host); break;
				case 0x0065395C: ExDoaTrackDoorObjects.DestroyThirdVariant(m.Ecx, m, host); break;
				case 0x006539D0: ExDoaTrackDoorObjects.DestroyFourthVariant(m.Ecx, m, host); break;
				case 0x00653A44: ExDoaTrackDoorObjects.DestroyFifthVariant(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExDoaTrackDoorVirtuals_MatchUnicornGolden() =>
		LowRangeVector.Replay("00653A94_ex_doa_track_door_virtuals.json", 15, m =>
		{
			var host = new ExDoaTrackDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x00653A94: ExDoaTrackDoorObjects.RunStepSlot(m.Ecx, m, host); break;
				case 0x00653A9C: ExDoaTrackDoorObjects.UpdateWhenInRange(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExDoaTrackDoorConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("00653B10_ex_doa_track_door_construct.json", 29, m =>
		{
			var host = new ExDoaTrackDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x00653B10:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, ExDoaTrackDoorObjects.CreateFirstVariant(m.Arg(0), m, host));
					break;
				case 0x00654228:
					host.PrepareAllocation();
					Assert.Equal(m.Eax, ExDoaTrackDoorObjects.CreateSecondVariant(m.Arg(0), m, host));
					break;
				case 0x00653B8C: Assert.Equal(m.Eax, ExDoaTrackDoorObjects.ConstructFirstVariant(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006542A4: Assert.Equal(m.Eax, ExDoaTrackDoorObjects.ConstructSecondVariant(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00653C74: ExDoaTrackDoorObjects.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExDoaTrackDoorFirstSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("00653CF8_ex_doa_track_door_first_steps.json", 103, m =>
		{
			var host = new ExDoaTrackDoorTestHost(m);
			switch (m.Entry)
			{
				case 0x00653CF8: ExDoaTrackDoorObjects.StepFirstVariant(m.Ecx, m, host); break;
				case 0x00653FC4:
				{
					float[] position = new float[3];
					bool inside = ExDoaTrackDoorObjects.SampleMotion(m.Arg(0), m.Arg(1), BitConverter.UInt32BitsToSingle(m.Arg(2)), position, m, host);
					for (int k = 0; k < 3; k++)
						m.WriteUInt32(m.Arg(3) + 4 * (uint)k, BitConverter.SingleToUInt32Bits(position[k]));
					Assert.Equal(inside ? 1u : 0u, m.Eax);
					break;
				}
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ExDoaTrackDoorFirstFollow_MatchUnicornGolden() =>
		LowRangeVector.Replay("00653D80_ex_doa_track_door_first_follow.json", 110, m =>
			Assert.Equal(m.Eax, ExDoaTrackDoorObjects.FollowFirstVariantTrack(m.Ecx, m, new ExDoaTrackDoorTestHost(m)) ? 1u : 0u));

	[Fact]
	public void ExDoaTrackDoorSecondSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("00654390_ex_doa_track_door_second_steps.json", 86, m =>
			ExDoaTrackDoorObjects.StepSecondVariant(m.Ecx, m, new ExDoaTrackDoorTestHost(m)));

	[Fact]
	public void ExDoaTrackDoorSecondFollow_MatchUnicornGolden() =>
		LowRangeVector.Replay("00654420_ex_doa_track_door_second_follow.json", 114, m =>
			Assert.Equal(m.Eax, ExDoaTrackDoorObjects.FollowSecondVariantTrack(m.Ecx, m, new ExDoaTrackDoorTestHost(m)) ? 1u : 0u));

	[Fact]
	public void ExDoaTrackDoorDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("00654028_ex_doa_track_door_draw.json", 31, m =>
			ExDoaTrackDoorObjects.DrawFirstVariant(m.Ecx, m, new ExDoaTrackDoorTestHost(m)));
}
