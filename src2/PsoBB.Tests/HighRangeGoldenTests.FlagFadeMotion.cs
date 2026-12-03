using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FlagFadeMotionTestHost : RecordingObjectHost, IFlagFadeMotionHost
	{
		private readonly ReplayedValues _values;

		public FlagFadeMotionTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Return(0x005CABA4);
		}

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructFieldEntity(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Data(table, 44).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void SetColliderFlags(uint instance, uint index, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(index).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint index, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(index).Arg(bits).Add();

		public byte ReadSwitchState(uint id)
		{
			Machine.Call(0x00816EEC).Arg(id).Add();
			return unchecked((byte)Return(0x00816EEC));
		}

		public uint CheckDraw(uint instance, uint first, uint second)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return Return(0x007BA468);
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0078EA50));
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
				case 0x00700050:
				case 0x00700070:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					if (function == 0x00700050 && Machine.Vector.TryGetProperty("clear_c", out _))
						Machine.WriteUInt32(0x00A8F9DC, 0);
					return 0;
				case 0x00700030:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Return(function);
				case 0x00700040:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					if (Machine.Vector.TryGetProperty("clear4", out _))
						Machine.WriteUInt32(0x00A8F9DC, 0);
					return 0;
				case 0x00700060:
				case 0x00700090:
				case 0x007000A0:
				case 0x007000B0:
					Machine.Call(function).Ecx(instance).Add();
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

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Return(0x005B8638);
		}

		public void SetModelFrame(uint part, uint frame) => Machine.Call(0x0081A588).Arg(part).Arg(frame).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void ResetTextureSlots() => Machine.Call(0x00835F78).Ecx(0u).Add();
		public void ReleaseTextureSlots() => Machine.Call(0x0083603C).Add();

		public void ConstructFade(uint fade) => Machine.Call(0x0061120C).Ecx(fade).Add();
		public void DestroyFade(uint fade) => Machine.Call(0x006111BC).Ecx(fade).Add();
		public void ResetFade(uint fade) => Machine.Call(0x00611408).Ecx(fade).Add();
		public void StepFade(uint fade) => Machine.Call(0x0061132C).Ecx(fade).Add();

		public uint IsFading(uint fade)
		{
			Machine.Call(0x00611374).Ecx(fade).Add();
			return Return(0x00611374);
		}

		public uint UpdateFadeRange(uint fade, uint position)
		{
			Machine.Call(0x006113A0).Ecx(fade).Arg(position).Data(position, 12).Add();
			return Return(0x006113A0);
		}

		public void ConstructKeyBase(uint instance, uint parent) => Machine.Call(0x0062998C).Ecx(instance).Arg(parent).Add();
		public void ApplyKeySpawnData(uint instance, uint spawn) => Machine.Call(0x00629718).Ecx(instance).Arg(spawn).Add();
		public void DestroyKeyBase(uint instance) => Machine.Call(0x006296C8).Ecx(instance).Add();
		public void NormalizeKeyId(uint instance) => Machine.Call(0x00629A64).Ecx(instance).Add();
		public void RunKeySlot20(uint instance) => Machine.Call(0x00629814).Ecx(instance).Add();
		public void RunKeySlot21(uint instance) => Machine.Call(0x0062981C).Ecx(instance).Add();
		public void RunUpdateSlot(uint instance) => Machine.Call(0x006587B8).Ecx(instance).Add();
		public void PrintDebug(uint flags, uint format) => Machine.Call(0x0061CDB0).Arg(flags).Arg(format).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Return(0x008581C5);
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public void DeleteArchive(uint archive) => Machine.Call(0x004066A8).Ecx(archive).Arg(1u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Return(0x008009DC);
		}

		public void ReleaseTextureArchive(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();

		public uint WalkModel(uint model, uint value)
		{
			Machine.Call(0x0078E9B0).Arg(model).Arg(value).Add();
			return Return(0x0078E9B0);
		}

		public uint CreateAnimator(uint mode, uint model, uint count)
		{
			Machine.Call(0x0066F3D4).Arg(mode).Arg(model).Arg(count).Add();
			return Return(0x0066F3D4);
		}

		public uint GetOperationMode()
		{
			Machine.Call(0x00807AC0).Add();
			return Return(0x00807AC0);
		}

		public uint IsOperationModeCategory6()
		{
			Machine.Call(0x00807DE4).Add();
			return Return(0x00807DE4);
		}
	}

	[Fact]
	public void FlagGatedMotionLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065E294_flag_gated_motion_lifecycle.json", 50, m =>
		{
			var host = new FlagFadeMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x0065E294: FlagGatedMotionObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065E2B8: FlagGatedMotionObjects.Destroy(m.Ecx, m, host); break;
				case 0x0065E540: Assert.Equal(m.Eax, FlagGatedMotionObjects.Create(m.Arg(0), m, host)); break;
				case 0x0065E5BC: Assert.Equal(m.Eax, FlagGatedMotionObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FlagGatedMotionBehavior_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065E320_flag_gated_motion_behavior.json", 171, m =>
		{
			var host = new FlagFadeMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x0065E320: Assert.Equal(m.Eax, FlagGatedMotionObjects.CheckDrawRange(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065E388: FlagGatedMotionObjects.Update(m.Ecx, m, host); break;
				case 0x0065E3A4: FlagGatedMotionObjects.WaitForSwitchRelease(m.Ecx, m, host); break;
				case 0x0065E3D4: FlagGatedMotionObjects.AdvanceMotion(m.Ecx, m, host); break;
				case 0x0065E450: FlagGatedMotionObjects.Draw(m.Ecx, m, host); break;
				case 0x0065E508: FlagGatedMotionObjects.DrawStatic(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FadeKeyMotionLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065E7EC_fade_key_motion_lifecycle.json", 41, m =>
		{
			var host = new FlagFadeMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x0065E7EC: FadeKeyMotionObjects.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065E810: FadeKeyMotionObjects.Destroy(m.Ecx, m, host); break;
				case 0x0065E88C: FadeKeyMotionObjects.Update(m.Ecx, m, host); break;
				case 0x0065EC80: Assert.Equal(m.Eax, FadeKeyMotionObjects.Create(m.Arg(0), m, host)); break;
				case 0x0065ECFC: Assert.Equal(m.Eax, FadeKeyMotionObjects.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FadeKeyMotionDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065E8B8_fade_key_motion_draw.json", 49, m =>
		{
			var host = new FlagFadeMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x0065E8B8: FadeKeyMotionObjects.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FadeKeyMotionSteps_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065EBEC_fade_key_motion_steps.json", 186, m =>
		{
			var host = new FlagFadeMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x0065EBEC: FadeKeyMotionObjects.RefreshFrameWord(m.Ecx, m, host); break;
				case 0x0065EC30: FadeKeyMotionObjects.ReleaseResources(m, host); break;
				case 0x0065EE00: FadeKeyMotionObjects.StepWrapping(m.Ecx, m, host); break;
				case 0x0065EE4C: FadeKeyMotionObjects.StepClamping(m.Ecx, m); break;
				case 0x0065EEDC: FadeKeyMotionObjects.RewindAfterSlot21(m.Ecx, m, host); break;
				case 0x0065EEFC: FadeKeyMotionObjects.RewindAfterSlot20(m.Ecx, m, host); break;
				case 0x0065EF1C: FadeKeyMotionObjects.InitializeTuning(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FadeKeyMotionLoader_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065EF3C_fade_key_motion_loader.json", 26, m =>
		{
			var host = new FlagFadeMotionTestHost(m);
			switch (m.Entry)
			{
				case 0x0065EF3C: FadeKeyMotionObjects.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
