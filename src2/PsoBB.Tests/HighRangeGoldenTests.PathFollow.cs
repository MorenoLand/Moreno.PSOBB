using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the path-following objects; the stub results and the sampled records come from the vector.</summary>
	private sealed class PathFollowHost : IPathFollowHost
	{
		private readonly LowRangeVector _machine;
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];
		private readonly uint[][] _samples = [[], []];
		private readonly uint[] _angles = [0, 0];
		private int _sampled;

		public PathFollowHost(LowRangeVector machine)
		{
			_machine = machine;
			if (machine.Vector.TryGetProperty("rets", out JsonElement element))
				foreach (JsonProperty property in element.EnumerateObject())
					_values[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
			if (machine.Vector.TryGetProperty("first", out JsonElement first))
			{
				_samples[0] = first.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
				_samples[1] = machine.Vector.GetProperty("second").EnumerateArray().Select(v => v.GetUInt32()).ToArray();
				_angles = machine.Vector.GetProperty("angles").EnumerateArray().Select(v => v.GetUInt32()).ToArray();
			}
		}

		private LowRangeCall Call(uint ident) => _machine.Call(ident);

		private uint Next(uint ident)
		{
			if (!_values.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		public uint AllocateObject(int size)
		{
			Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void ConstructPathBase(uint instance, uint first, uint second) => Call(0x00653C74).Ecx(instance).Arg(first).Arg(second).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Next(0x005B8638);
		}

		public void InitializePose(uint instance) => Call(0x00656280).Ecx(instance).Add();
		public void InitializePoseSecond(uint instance) => Call(0x006560A0).Ecx(instance).Add();

		public int NextRandom()
		{
			Call(0x008587A5).Add();
			return unchecked((int)Next(0x008587A5));
		}

		public uint IsDebugViewActive()
		{
			Call(0x004F7C84).Add();
			return Next(0x004F7C84);
		}

		public void BindTextures(uint textures) => Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Call(0x0082D7B0).Add();
		public void PopMatrix() => Call(0x0082DA80).Add();
		public void Translate(uint vector) => Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateZ(uint matrix, uint angle) => Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void DrawMotionModel(uint model, uint motion, uint frame) => Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();
		public void SetMotionFrame(uint motion, float frame) => Call(0x008304C8).Ecx(motion).Arg(frame).Add();

		public void QueryModelFrame(uint model) =>
			Call(0x0082FACC).Ecx($"{model:x8} edx={LowRangeCall.Stack}").Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();

		public void DrawDebugSegment(uint first, uint second) => Call(0x0061CDB0).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(first).Arg(second).Add();
		public void ReleaseTextureList(uint textures) => Call(0x00829DE0).Ecx(textures).Add();
		public void FreeMemory(uint pointer) => Call(0x0082E960).Arg(pointer).Add();
		public void DeleteArchive(uint archive, uint flags) => Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint SamplePath(uint instance, uint model, uint path, uint time, Span<uint> position)
		{
			Call(0x00653FC4).Ecx(instance).Arg(model).Arg(path).Arg(time).Arg(LowRangeCall.Stack).Add();
			_samples[Math.Min(_sampled++, 1)].CopyTo(position);
			return Next(0x00653FC4);
		}

		public void SubtractVector(Span<uint> vector, ReadOnlySpan<uint> other) =>
			Call(0x0082F9C4).Ecx($"{LowRangeCall.Stack} edx={LowRangeCall.Stack}").Data<uint>(vector).Data(other).Add();

		public void VectorToAngles(ReadOnlySpan<uint> vector, out uint second, out uint first)
		{
			Call(0x007A8D98).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(vector).Add();
			first = _angles[0];
			second = _angles[1];
		}

		public uint StepAngle(uint current, uint target, uint step)
		{
			Call(0x007A8C74).Arg(current).Arg(target).Arg(step).Add();
			return Next(0x007A8C74);
		}

		public int AngleDifference(uint first, uint second)
		{
			Call(0x007A900C).Arg(first).Arg(second).Add();
			return unchecked((int)Next(0x007A900C));
		}

		public void LoadScratchIdentity() => Call(0x00830CD8).Ecx(LowRangeCall.Stack).Add();
		public void TranslateScratch(uint vector) => Call(0x008316B4).Ecx($"{LowRangeCall.Stack} edx={vector:x8}").Add();
		public void RotateScratchY(uint angle) => Call(0x0082D8BC).Ecx($"{LowRangeCall.Stack} edx={angle:x8}").Add();
		public void TransformScratchOrigin() => Call(0x00830AA0).Ecx($"{LowRangeCall.Stack} edx={LowRangeCall.Stack}").Arg(LowRangeCall.Stack).Add();
		public void PlaySound(int sound, uint position, uint first, uint second) => Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Add();
	}

	[Fact]
	public void PathFollowObjects_Construct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00654960_pathfollow_construct.json", 17, m =>
		{
			var host = new PathFollowHost(m);
			switch (m.Entry)
			{
				case 0x00654960: Assert.Equal(m.Eax, PathFollowObjects.ConstructFirst(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00654F80: Assert.Equal(m.Eax, PathFollowObjects.ConstructSecond(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PathFollowObjects_Create_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006548E4_pathfollow_create.json", 6, m =>
		{
			var host = new PathFollowHost(m);
			switch (m.Entry)
			{
				case 0x006548E4: Assert.Equal(m.Eax, PathFollowObjects.CreateFirst(m.Arg(0), m, host)); break;
				case 0x00654F04: Assert.Equal(m.Eax, PathFollowObjects.CreateSecond(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PathFollowObjects_Release_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006548A0_pathfollow_release.json", 8, m =>
		{
			var host = new PathFollowHost(m);
			switch (m.Entry)
			{
				case 0x006548A0: PathFollowObjects.ReleaseFirst(m, host); break;
				case 0x00654EC0: PathFollowObjects.ReleaseSecond(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PathFollowObjects_Draw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006546F4_pathfollow_draw.json", 33, m =>
		{
			var host = new PathFollowHost(m);
			switch (m.Entry)
			{
				case 0x006546F4: PathFollowObjects.DrawBase(m.Ecx, m, host); break;
				case 0x00654D14: PathFollowObjects.DrawFirst(m.Ecx, m, host); break;
				case 0x00655458: PathFollowObjects.DrawSecond(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PathFollowObjects_Aim_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00654AD0_pathfollow_aim.json", 128, m =>
		{
			var host = new PathFollowHost(m);
			switch (m.Entry)
			{
				case 0x00654AD0: Assert.Equal(m.Eax, PathFollowObjects.AimFirst(m.Ecx, m, host)); break;
				case 0x00655214: Assert.Equal(m.Eax, PathFollowObjects.AimSecond(m.Ecx, m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PathFollowObjects_Step_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00654A48_pathfollow_step.json", 48, m =>
		{
			var host = new PathFollowHost(m);
			switch (m.Entry)
			{
				case 0x00654A48: PathFollowObjects.StepFirst(m.Ecx, m, host); break;
				case 0x006550B4: PathFollowObjects.StepSecond(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
