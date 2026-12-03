using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>
	/// The recording host of the blast cutscene fixtures. The generator patches the four point transforms of 0x0067C93C and the two point moves of 0x0067C7D8 to separate stubs, so those calls log
	/// the idents 0x00700A10, 0x00700A20, 0x00700A30, 0x00700A40 and 0x00700B10, 0x00700B20 by call order.
	/// </summary>
	private sealed class BlastCutsceneHost(LowRangeVector machine) : RecordingObjectHost(machine), IBlastCutsceneHost
	{
		private static readonly uint[] TransformIdents = [0x00700A10, 0x00700A20, 0x00700A30, 0x00700A40];
		private static readonly uint[] MoveIdents = [0x00700B10, 0x00700B20];
		private readonly Dictionary<uint, int> _used = [];
		private int _transforms;
		private int _moves;

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint GetPlayerBySlot(int index)
		{
			Machine.Call(0x0068D5A8).Arg(index).Add();
			return Ret(0x0068D5A8);
		}

		public int SignedAngleDifference(uint first, uint second)
		{
			Machine.Call(0x007A900C).Arg(first).Arg(second).Add();
			return unchecked((int)Ret(0x007A900C));
		}

		public float Sine(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x0082DCBC));
		}

		public float Cosine(uint angle)
		{
			Machine.Call(0x0082DDD8).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x0082DDD8));
		}

		public void DrawStrip(ReadOnlySpan<uint> vertices, ReadOnlySpan<uint> colors, int count, uint width, uint style) =>
			Machine.Call(0x0082B558).Arg(LowRangeCall.Stack).Arg(count).Arg(width).Arg(style).Data<uint>(vertices).Data<uint>(colors).Data<uint>([0u, unchecked((uint)count)]).Add();

		public void MovePointToward(uint origin, uint target, uint distance, uint destination)
		{
			Machine.Call(MoveIdents[_moves]).Arg(origin).Arg(target).Arg(distance).Arg(destination).Add();
			byte[] bytes = Convert.FromHexString(Machine.Vector.GetProperty("moves")[_moves].GetString()!);
			for (uint k = 0; k < 12; k += 4)
				Machine.WriteUInt32(destination + k, BitConverter.ToUInt32(bytes, (int)k));
			_moves++;
		}

		public void ApplyCameraOverride(uint fieldOfView, ReadOnlySpan<uint> eyeAndTarget) =>
			Machine.Call(0x004D3374).Arg(LowRangeCall.Stack).Data<uint>([fieldOfView]).Data<uint>(eyeAndTarget).Add();

		public uint GetCameraFlagRecord()
		{
			Machine.Call(0x004D6864).Add();
			return Ret(0x004D6864);
		}

		public uint GetCameraMode()
		{
			Machine.Call(0x004D30F4).Add();
			return Ret(0x004D30F4);
		}

		public void RequestCameraMode(uint mode) => Machine.Call(0x004D31F4).Arg(mode).Add();
		public void RestoreDefaultCamera() => Machine.Call(0x004D3250).Add();
		public void ReleaseTemporaryCamera() => Machine.Call(0x004D31DC).Add();
		public void StartLayerTransition(uint state, uint flag) => Machine.Call(0x005BD1A8).Arg(state).Arg(flag).Add();
		public void StartLayerTransitionAll(uint flag) => Machine.Call(0x005BD010).Arg(flag).Add();
		public void NotifyCutsceneEnded() => Machine.Call(0x00578B20).Add();
		public void NotifyCutsceneStarted() => Machine.Call(0x00578B2C).Add();
		public void PushMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();

		public void TransformPoint(Span<uint> point)
		{
			Machine.Call(TransformIdents[_transforms]).Ecx(0u).Arg(LowRangeCall.Stack).Data<uint>(point).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("xforms")[_transforms].GetString()!).CopyTo(System.Runtime.InteropServices.MemoryMarshal.AsBytes(point));
			_transforms++;
		}

		public void PopMatrix(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();
		public void DestroyCutsceneBase(uint instance) => Machine.Call(0x007A9F38).Ecx(instance).Add();
		public void DestroyAttachedEffectObject(uint instance) => Machine.Call(0x0067D87C).Ecx(instance).Add();
		public void TeardownCutsceneState() => Machine.Call(0x007A9318).Add();
		public void SetPerFrameCallback(uint callback) => Machine.Call(0x0082FAC4).Ecx(callback).Add();

		public uint GetDisplayMode()
		{
			Machine.Call(0x0083DC24).Add();
			return Ret(0x0083DC24);
		}

		public void ApplyLayoutRecord(ReadOnlySpan<uint> record) => Machine.Call(0x00836500).Ecx(LowRangeCall.Stack).Data<uint>(record).Add();

		public uint AreParentsUnqueued(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Ret(0x008173B4);
		}

		public void MoveEffect(uint effect, uint position) => Machine.Call(0x00508DB8).Ecx(effect).Arg(position).Data(position, 12).Add();

		public void QueryEffectPosition(ReadOnlySpan<uint> output, uint position) =>
			Machine.Call(0x00520C5C).Arg(LowRangeCall.Stack).Arg(position).Data<uint>(output).Data(position, 12).Add();

		public void ReleaseBlock(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
	}

	[Fact]
	public void BlastCutsceneTuning_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067B85C_blast_tuning.json", 93, m =>
		{
			var host = new BlastCutsceneHost(m);
			switch (m.Entry)
			{
				case 0x0067B85C: BlastCutsceneTuning.ApplyChannelEdit(m.Arg(0), m, host); break;
				case 0x0067C4FC: BlastCutsceneTuning.InitializeDefaults(m); break;
				case 0x0067C5B0: BlastCutsceneTuning.ResetToDefaults(m); break;
				case 0x0067D5C0: BlastCutsceneTuning.InitializeScaleTriplet(m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void BlastScreenStrip_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067BFD0_blast_screen_strip.json", 42, m =>
		{
			var host = new BlastCutsceneHost(m);
			switch (m.Entry)
			{
				case 0x0067BFD0: BlastScreenStrip.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void BlastCutsceneLifecycle_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067C5F8_blast_cutscene_lifecycle.json", 110, m =>
		{
			var host = new BlastCutsceneHost(m);
			switch (m.Entry)
			{
				case 0x0067C5F8: BlastCutsceneBaseObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0067C61C: BlastCutsceneBaseObject.Destroy(m.Ecx, m, host); break;
				case 0x0067D858: BlastCutsceneBaseObject.DeletingDestroyAttachedEffectObject(m.Ecx, m.Arg(0), host); break;
				case 0x0067C7D8: BlastCutsceneBaseObject.StepCameraRig(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void BlastCutsceneRig_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067C8AC_blast_cutscene_rig.json", 126, m =>
		{
			var host = new BlastCutsceneHost(m);
			switch (m.Entry)
			{
				case 0x0067C8AC: BlastCutsceneBaseObject.BeginCutscene(m.Ecx, m, host); break;
				case 0x0067C93C: BlastCutsceneBaseObject.PlaceCameraAnchors(m.Ecx, m, host); break;
				case 0x0067CB60: BlastCutsceneBaseObject.StartLayerTransitionToDefault(host); break;
				case 0x0067CB70: BlastCutsceneBaseObject.EndCutscene(m.Ecx, m, host); break;
				case 0x0067CC08: BlastCutsceneBaseObject.ReleaseCamera(host); break;
				case 0x0067CC14: BlastCutsceneBaseObject.StartLayerTransitionForFlag(host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void BlastCutsceneRecords_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067CC20_blast_cutscene_records.json", 97, m =>
		{
			var host = new BlastCutsceneHost(m);
			switch (m.Entry)
			{
				case 0x0067CC20: BlastCutsceneBaseObject.ReleaseRecords(m.Ecx, m, host); break;
				case 0x0067CC34: BlastCutsceneBaseObject.UpdateRecordEffects(m.Ecx, m, host); break;
				case 0x0067CCC8: BlastCutsceneBaseObject.RemovePerFrameCallback(host); break;
				case 0x0067CCD8: BlastCutsceneBaseObject.RunPerFrameCallback(m, host); break;
				case 0x0067D5E0: BlastCutsceneBaseObject.InstallPerFrameCallback(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
