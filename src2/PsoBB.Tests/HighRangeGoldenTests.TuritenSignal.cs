using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class TuritenSignalHost : RecordingObjectHost, ITuritenSignalHost
	{
		private readonly Dictionary<string, int> _next = [];

		public TuritenSignalHost(LowRangeVector machine) : base(machine)
		{
			if (machine.Vector.TryGetProperty("new", out JsonElement list))
				Allocated = list[0].GetUInt32();
		}

		private uint Next(string name)
		{
			uint[] values = Machine.Vector.GetProperty(name).EnumerateArray().Select(e => unchecked((uint)e.GetInt64())).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		private float NextFloat(string name) => BitConverter.UInt32BitsToSingle(Next(name));

		public void ConstructMapObject(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyMapObject(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("view");
				case 0x0061CDB0:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x00627758:
					TuritenSignalTimed.Reset(instance, Machine, this);
					return 0;
				case 0x00627530:
					TuritenSignalTimed.Update(instance, Machine, this);
					return 0;
				case 0x00627A60:
					TuritenSignalSwitched.Reset(instance, Machine, this);
					return 0;
				case 0x006277FC:
					TuritenSignalSwitched.Update(instance, Machine, this);
					return 0;
				case 0x00627DE8:
					TuritenSignalSequenced.Reset(instance, Machine, this);
					return 0;
				case 0x00627B00:
					TuritenSignalSequenced.Update(instance, Machine, this);
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x0063DA1C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return NextFloat("strength");
				case 0x0068A020:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Arg(arguments[2]).Arg(arguments[3]).Arg(arguments[4]).Arg(arguments[5]).Add();
					return 0.0f;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Machine.Vector.TryGetProperty("node", out _) ? Next("node") : 0x40190000;
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next("textures");
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return 0x40132000;
		}

		public void FinalizeArchive(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();
		public void LoadBml(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next("list");
		}

		public void FreeTextureList(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("new");
		}

		public void FreeMemory(uint pointer) => Machine.Call(0x00857E98).Arg(pointer).Add();

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)Next("pause");
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Next("area");
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return NextFloat("dist");
		}

		public void TransformPosition(uint position, Span<byte> result)
		{
			Machine.Call(0x00835C3C).Arg(position).Arg(LowRangeCall.Stack).Data(position, 12).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("point").GetString()!).CopyTo(result);
		}

		public void PlaySoundAt(int sound, uint instance, uint position) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(0u).Arg(0u).Data(position, 12).Add();

		public int HasMotionPassedFrame(uint instance, float frame)
		{
			Machine.Call(0x007AAA30).Ecx(instance).Arg(frame).Add();
			return (int)Next("hold");
		}

		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next("players");
		}

		public int IsEntityWithinRadius(uint instance, uint entity, float radius)
		{
			Machine.Call(0x007B8338).Ecx(instance).Arg(entity).Arg(radius).Add();
			return (int)Next("radius");
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("switch");
		}

		public void ClearSwitchFlag(uint flag) => Machine.Call(0x00816E60).Arg(flag).Add();
		public void BeginRender() => Machine.Call(0x00835068).Add();
		public void EndRender() => Machine.Call(0x00835078).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DrawMesh(uint mesh) => Machine.Call(0x00835120).Ecx(mesh).Add();
		public void DrawMeshTree(uint root) => Machine.Call(0x00835090).Ecx(root).Add();
	}

	[Fact]
	public void TuritenSignalLifecycle_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00626B7C_turiten_signal_lifecycle.json", 98, m =>
		{
			var host = new TuritenSignalHost(m);
			switch (m.Entry)
			{
				case 0x00626B7C: TuritenSignal.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00626BA0: TuritenSignalTimed.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00626C7C: TuritenSignalSwitched.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00626CF0: TuritenSignalSequenced.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00626C14: TuritenSignal.Destroy(m.Ecx, m, host); break;
				case 0x00626BC4: TuritenSignalTimed.Destroy(m.Ecx, m, host); break;
				case 0x00626CA0: TuritenSignalSwitched.Destroy(m.Ecx, m, host); break;
				case 0x00626D14: TuritenSignalSequenced.Destroy(m.Ecx, m, host); break;
				case 0x00626D70: TuritenSignal.Release(m, host); break;
				case 0x00626D64: Assert.Equal(0.0f, TuritenSignal.ZeroSlot23(m)); break;
				case 0x006271C8: Assert.Equal(0.0f, TuritenSignal.ZeroSlot24(m)); break;
				case 0x006271D4: Assert.Equal(0.0f, TuritenSignal.ZeroSlot25(m)); break;
				case 0x00627070: TuritenSignal.ResetMarked(m.Ecx, m); break;
				case 0x00626FA0: Assert.Equal(m.Eax, TuritenSignal.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00627160: Assert.Equal(m.Eax, TuritenSignalTimed.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006270F8: Assert.Equal(m.Eax, TuritenSignalSwitched.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00626F2C: Assert.Equal(m.Eax, TuritenSignalSequenced.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00627090: TuritenSignal.InitializeParameters(m.Ecx, m, host); break;
				case 0x00626DC8: Assert.Equal(m.Eax, TuritenSignal.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void TuritenSignalStep_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("006271E0_turiten_signal_step.json", 132, m =>
		{
			var host = new TuritenSignalHost(m);
			switch (m.Entry)
			{
				case 0x00627234: TuritenSignal.PlayStateSound(m.Ecx, m, host); break;
				case 0x006272B4: Assert.Equal(m.Eax, (uint)TuritenSignal.IsActive(m.Ecx, m, host)); break;
				case 0x006271E0: TuritenSignal.Step(m.Ecx, m, host); break;
				case 0x00627340: TuritenSignal.Render(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void TuritenSignalTimed_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00627530_turiten_signal_timed.json", 101, m =>
		{
			var host = new TuritenSignalHost(m);
			switch (m.Entry)
			{
				case 0x00627A34: TuritenSignal.AdvanceTime(m.Ecx, m); break;
				case 0x00627530: TuritenSignalTimed.Update(m.Ecx, m, host); break;
				case 0x00627758: TuritenSignalTimed.Reset(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void TuritenSignalSwitched_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("006277FC_turiten_signal_switched.json", 99, m =>
		{
			var host = new TuritenSignalHost(m);
			switch (m.Entry)
			{
				case 0x006277FC: TuritenSignalSwitched.Update(m.Ecx, m, host); break;
				case 0x00627A60: TuritenSignalSwitched.Reset(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void TuritenSignalSequenced_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00627B00_turiten_signal_sequenced.json", 133, m =>
		{
			var host = new TuritenSignalHost(m);
			switch (m.Entry)
			{
				case 0x00627B00: TuritenSignalSequenced.Update(m.Ecx, m, host); break;
				case 0x00627DE8: TuritenSignalSequenced.Reset(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void TuritenSignalLoader_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00627E88_turiten_signal_loader.json", 17, m =>
		{
			var host = new TuritenSignalHost(m);
			switch (m.Entry)
			{
				case 0x00627E88: TuritenSignal.InitializeGlobals(m); break;
				case 0x00627EA8: TuritenSignal.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
