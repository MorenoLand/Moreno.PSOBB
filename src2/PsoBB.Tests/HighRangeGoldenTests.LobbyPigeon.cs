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
	private sealed class LobbyPigeonHost(LowRangeVector machine) : RecordingObjectHost(machine), IBirdFlightHost
	{
		private readonly Dictionary<uint, int> _used = [];
		private int _poses;
		private int _points;

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		private uint[] Table(string name) => Machine.Vector.GetProperty(name).EnumerateArray().Select(e => e.GetUInt32()).ToArray();

		private static float Single(uint bits) => BitConverter.UInt32BitsToSingle(bits);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Ret(0x005CABA4);
		}

		public void ConstructParent(uint instance, uint parent, uint argument) => Machine.Call(0x00653C74).Ecx(instance).Arg(parent).Arg(argument).Add();

		public int GetLobbyEvent()
		{
			Machine.Call(0x00670FB8).Add();
			return unchecked((int)Ret(0x00670FB8));
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8610);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8638);
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)Ret(0x008587A5));
		}

		public uint StepAngle(uint current, uint target, uint step)
		{
			Machine.Call(0x007A8C74).Arg(current).Arg(target).Arg(step).Add();
			return Ret(0x007A8C74);
		}

		public int AngleDifference(uint first, uint second)
		{
			Machine.Call(0x007A900C).Arg(first).Arg(second).Add();
			return unchecked((int)Ret(0x007A900C));
		}

		public void DirectionToAngles(ReadOnlySpan<uint> direction, uint destination, out int first, out int second)
		{
			Machine.Call(0x007A8D98).Arg(LowRangeCall.Stack).Arg(destination == 0 ? LowRangeCall.Stack : $"{destination:x8}").Arg(LowRangeCall.Stack).Data<uint>(direction).Add();
			uint[] angles = Table("angles");
			first = unchecked((int)angles[0]);
			second = unchecked((int)angles[1]);
		}

		public void SetMotionFrame(uint motion, uint frame) => Machine.Call(0x008304C8).Ecx(motion).Arg(frame).Add();

		public void GetPosedPoint(uint model, Span<uint> point)
		{
			Machine.Call(0x0082FACC).Ecx(model).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();
			uint[] poses = Table("poses");
			for (int k = 0; k < 3; k++)
				point[k] = poses[_poses * 3 + k];
			_poses++;
		}

		public uint SampleMotionPoint(uint model, uint motion, uint frame, Span<uint> point)
		{
			Machine.Call(0x00653FC4).Arg(model).Arg(motion).Arg(frame).Arg(LowRangeCall.Stack).Add();
			uint[] points = Table("points");
			for (int k = 0; k < 3; k++)
				point[k] = points[_points * 3 + k];
			_points++;
			return Ret(0x00653FC4);
		}

		public void SubtractVector(Span<uint> vector, ReadOnlySpan<uint> other)
		{
			Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Arg("edx=" + LowRangeCall.Stack).Data<uint>(vector).Data<uint>(other).Add();
			for (int k = 0; k < 3; k++)
				vector[k] = BitConverter.SingleToUInt32Bits((float)((double)Single(vector[k]) - Single(other[k])));
		}

		public void SetIdentity(Span<uint> matrix) => Machine.Call(0x00830CD8).Ecx(LowRangeCall.Stack).Add();

		public void AddTranslation(Span<uint> matrix, uint position) =>
			Machine.Call(0x008316B4).Ecx(LowRangeCall.Stack).Edx(position).Data(position, 12).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateLocalMatrixY(Span<uint> matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(LowRangeCall.Stack).Edx(angle).Add();

		public void TransformPoint(Span<uint> matrix, Span<uint> point) =>
			Machine.Call(0x00830AA0).Ecx(LowRangeCall.Stack).Arg("edx=" + LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data<uint>(point).Add();

		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return unchecked((int)Ret(0x004F7C84));
		}

		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void ScaleMatrix(uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();

		public void DrawDebugLine(ReadOnlySpan<uint> start, ReadOnlySpan<uint> end, uint color) =>
			Machine.Call(0x0061CDB0).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(color).Arg(color).Data<uint>(start).Data<uint>(end).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Ret(0x008581C5);
		}

		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint GetLobbyTextures()
		{
			Machine.Call(0x00671000).Add();
			return Ret(0x00671000);
		}

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Ret(0x008009DC);
		}
	}

	[Fact]
	public void LobbyPigeon_Lifecycle_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00655604_pigeon_lifecycle.json", 20, m =>
		{
			var host = new LobbyPigeonHost(m);
			switch (m.Entry)
			{
				case 0x00655604: LobbyPigeonObject.ReleaseArchive(m, host); break;
				case 0x00655624: Assert.Equal(m.Eax, LobbyPigeonObject.Create(m.Arg(0), m, host)); break;
				case 0x006556A0: Assert.Equal(m.Eax, LobbyPigeonObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065600C: LobbyPigeonObject.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyPigeon_State_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006557EC_pigeon_state.json", 73, m =>
		{
			var host = new LobbyPigeonHost(m);
			switch (m.Entry)
			{
				case 0x006557EC: LobbyPigeonObject.InitializeState(m.Ecx, m, host); break;
				case 0x00655A90: Assert.Equal(m.Eax, unchecked((uint)LobbyPigeonObject.GetLobbyEvent(host))); break;
				case 0x006559D0: LobbyPigeonObject.UpdateFade(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyPigeon_Update_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00655880_pigeon_update.json", 55, m =>
		{
			var host = new LobbyPigeonHost(m);
			switch (m.Entry)
			{
				case 0x00655AA8: Assert.Equal(m.Eax, LobbyPigeonObject.FollowPath(m.Ecx, m, host)); break;
				case 0x00655880: LobbyPigeonObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LobbyPigeon_Draw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00655CEC_pigeon_draw.json", 13, m => LobbyPigeonObject.Draw(m.Ecx, m, new LobbyPigeonHost(m)));

	[Fact]
	public void LobbyPigeon_Pose_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00655EC8_pigeon_pose.json", 12, m => Assert.Equal(m.Eax, LobbyPigeonObject.InitializePose(m.Ecx, m, new LobbyPigeonHost(m))));

	[Fact]
	public void JungleBirdFlightSetup_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006560A0_flight_setup.json", 16, m =>
		{
			var host = new LobbyPigeonHost(m);
			switch (m.Entry)
			{
				case 0x006560A0: Assert.Equal(m.Eax, JungleKamomeSetup.InitializePose(m.Ecx, m, host)); break;
				case 0x00656280: Assert.Equal(m.Eax, JungleBirdSetup.InitializePose(m.Ecx, m, host)); break;
				case 0x006561E4: JungleKamomeSetup.LoadResources(m, host); break;
				case 0x006563C4: JungleBirdSetup.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
