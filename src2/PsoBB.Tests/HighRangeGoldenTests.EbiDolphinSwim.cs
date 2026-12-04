using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The results the generator's stubs returned, per callee, in call order (the last one repeats).</summary>
	private sealed class EbiDolphinSwimResults
	{
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];

		public EbiDolphinSwimResults(LowRangeVector machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement element))
				return;
			foreach (JsonProperty property in element.EnumerateObject())
				_values[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		public uint Next(uint ident)
		{
			if (!_values.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		public float NextFloat(uint ident) => BitConverter.UInt32BitsToSingle(Next(ident));
	}

	private sealed class EbiDolphinSwimHost(LowRangeVector machine) : RecordingObjectHost(machine), IEbiDolphinSwimHost
	{
		private readonly EbiDolphinSwimResults _results = new(machine);

		private void StoreVector(string name, Span<float> destination)
		{
			JsonElement row = Machine.Vector.GetProperty(name);
			for (int k = 0; k < 3; k++)
				destination[k] = BitConverter.UInt32BitsToSingle(row[k].GetUInt32());
		}

		public uint AllocateBlock(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _results.Next(0x008581C5);
		}

		public void LoadArchive(uint archive, int mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return _results.Next(0x008009DC);
		}

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _results.Next(0x005B8610);
		}

		public void InsertMotionEntry(int kind, uint model, uint textures, uint width, uint height, ReadOnlySpan<byte> record) =>
			Machine.Call(0x00608470).Arg(kind).Arg(model).Arg(textures).Arg(width).Arg(height).Arg(LowRangeCall.Stack).Data(record).Add();

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void SetSampleTime(uint motion, float time) => Machine.Call(0x008304C8).Ecx(motion).Arg(time).Add();

		public void SampleAnimationPosition(uint animation, Span<float> position)
		{
			Machine.Call(0x0082FACC).Ecx(animation).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Add();
			StoreVector("pose", position);
		}

		public uint SampleSwimTarget(uint instance, uint animation, uint record, uint parameter, Span<float> target)
		{
			Machine.Call(0x00653FC4).Ecx(instance).Arg(animation).Arg(record).Arg(parameter).Arg(LowRangeCall.Stack).Add();
			StoreVector("target", target);
			return _results.Next(0x00653FC4);
		}

		public void SubtractVector(Span<float> vector, ReadOnlySpan<float> subtrahend) => Machine.Call(0x0082F9C4).Data<float>(vector).Data(subtrahend).Add();

		public void DirectionToAngles(ReadOnlySpan<float> direction, uint angles) =>
			Machine.Call(0x007A8D98).Arg(LowRangeCall.Stack).Arg(angles).Arg(LowRangeCall.Stack).Data(direction).Add();

		public float Sine(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return _results.NextFloat(0x0082DCBC);
		}

		public void BeginModelDraw() => Machine.Call(0x00835068).Add();
		public void EndModelDraw() => Machine.Call(0x00835078).Add();
		public void BindTextureList(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawTree(uint root) => Machine.Call(0x00835090).Ecx(root).Add();
		public void DrawPosedTree(uint root, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(root).Edx(motion).Arg(frame).Add();
		public void RenderStateOff() => Machine.Call(0x0082DBAC).Add();
		public void RenderStateOn() => Machine.Call(0x0082DAB0).Add();
		public void SetColor(ReadOnlySpan<byte> color) => Machine.Call(0x0082D710).Arg(LowRangeCall.Stack).Data(color).Add();
		public void SetNodeParameter(uint table, uint value) => Machine.Call(0x0081A588).Arg(table).Arg(value).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void QueueMarker(uint position, uint color, uint angle) => Machine.Call(0x008056B0).Arg(position).Arg(color).Arg(angle).Arg(0u).Arg(0u).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public void PlaySound(uint sound, uint source, uint position) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(source).Arg(position).Arg(0u).Arg(0u).Data(position, 12).Add();

		public uint GetPlayer(int slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return _results.Next(0x0068D5A8);
		}

		public float Distance(uint first, uint second)
		{
			Machine.Call(0x00836208).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return _results.NextFloat(0x00836208);
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return _results.Next(0x00816EEC);
		}

		public uint RequestMode(uint mode)
		{
			Machine.Call(0x004D31F4).Arg(mode).Add();
			return _results.Next(0x004D31F4);
		}

		public void LeaveRequestedMode() => Machine.Call(0x004D3250).Add();

		public void SetModeVectors(ReadOnlySpan<float> first, ReadOnlySpan<float> second) =>
			Machine.Call(0x004D33C0).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(first).Data(second).Add();

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return _results.NextFloat(0x0078EA2C);
		}

		public float ProjectToScreen(uint position)
		{
			Machine.Call(0x0082F09C).Ecx(0u).Edx(position).Arg(LowRangeCall.Stack).Add();
			return BitConverter.UInt32BitsToSingle(Machine.Vector.GetProperty("projected").GetUInt32());
		}

		public uint CallVirtual(uint instance, uint function, uint first, uint second)
		{
			Machine.Call(function).Ecx(instance).Arg(first).Arg(second).Add();
			return _results.Next(function);
		}

		public void CallSlotFunction(uint function, uint instance) => Machine.Call(function).Ecx(instance).Add();
	}

	[Fact]
	public void EbiDolphinSwim_SwimYaw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00656460_ebi_dolphin_swim_yaw.json", 20, m =>
		{
			var host = new EbiDolphinSwimHost(m);
			uint result = m.Entry switch
			{
				0x00656460 => EbiDolphinSwimObjects.SampleSwimYaw(m.Ecx, m, host),
				0x00656644 => EbiDolphinSwimObjects.SampleSwimYawCompact(m.Ecx, m, host),
				_ => throw new InvalidOperationException($"entry {m.Entry:X8}"),
			};
			Assert.Equal(m.Eax, result);
		});

	[Fact]
	public void EbiDolphinSwim_Loaders_MatchUnicornGolden() =>
		LowRangeVector.Replay("006565A8_ebi_dolphin_load.json", 7, m =>
		{
			var host = new EbiDolphinSwimHost(m);
			switch (m.Entry)
			{
				case 0x006565A8: EbiDolphinSwimObjects.LoadEbiArchive(m, host); break;
				case 0x00656788: EbiDolphinSwimObjects.LoadDolphinArchive(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EbiDolphinSwim_Destroy_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00656890_ebi_dolphin_destroy.json", 6, m =>
		{
			var host = new EbiDolphinSwimHost(m);
			switch (m.Entry)
			{
				case 0x00656890: EbiDolphinSwimObjects.DeletingDestroy(m.Ecx, m.IntArg(0), m, host); break;
				case 0x006568B4: EbiDolphinSwimObjects.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EbiDolphinSwim_Steps_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065691C_ebi_dolphin_steps.json", 27, m =>
		{
			var host = new EbiDolphinSwimHost(m);
			switch (m.Entry)
			{
				case 0x0065691C: EbiDolphinSwimObjects.StepSwimFrame(m.Ecx, m, host); break;
				case 0x00656990: EbiDolphinSwimObjects.StepPhase(m.Ecx, m, host); break;
				case 0x006569C0: EbiDolphinSwimObjects.StepFirstFrame(m.Ecx, m); break;
				case 0x00656A2C: EbiDolphinSwimObjects.FadeAlpha(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EbiDolphinSwim_Draws_MatchUnicornGolden() =>
		LowRangeVector.Replay("00656A50_ebi_dolphin_draws.json", 27, m =>
		{
			var host = new EbiDolphinSwimHost(m);
			switch (m.Entry)
			{
				case 0x00656A50: EbiDolphinSwimObjects.DrawByCounter(m.Ecx, m, host); break;
				case 0x00656A68: EbiDolphinSwimObjects.DrawSwimColored(m.Ecx, m, host); break;
				case 0x00656B84: EbiDolphinSwimObjects.DrawSwimColoredPlain(m.Ecx, m, host); break;
				case 0x00656C88: EbiDolphinSwimObjects.DrawFirstPosed(m.Ecx, m, host); break;
				case 0x00656D18: EbiDolphinSwimObjects.DrawFirstPosedColored(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void EbiDolphinSwim_StateMachine_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00656EB4_ebi_dolphin_machine.json", 44, m =>
			EbiDolphinSwimObjects.StepStateMachine(m.Ecx, m, new EbiDolphinSwimHost(m)));

	[Fact]
	public void EbiDolphinSwim_UpdateAndVisibility_MatchUnicornGolden() =>
		LowRangeVector.Replay("00656E28_ebi_dolphin_update.json", 36, m =>
		{
			var host = new EbiDolphinSwimHost(m);
			switch (m.Entry)
			{
				case 0x00656E28: EbiDolphinSwimObjects.Update(m.Ecx, m, host); break;
				case 0x006571F4: EbiDolphinSwimObjects.DrawWhenVisible(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
