using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class SakuFenceHost(LowRangeVector machine) : RecordingObjectHost(machine), ISakuFenceHost
	{
		private readonly Dictionary<string, int> _next = [];

		private uint Next(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		// Replays the dwords the generator's stub for ident stored before it returned (the vector's "stores").
		private void Stores(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("stores", out JsonElement stores))
				return;
			foreach (JsonElement store in stores.EnumerateArray())
				if (store[0].GetUInt32() == ident)
					Machine.WriteUInt32(store[1].GetUInt32(), store[2].GetUInt32());
		}

		public void DestroyMotionObject(uint instance) => throw new InvalidOperationException();
		public void ConstructMotionObject(uint instance, uint argument) => throw new InvalidOperationException();
		public int IsInView(uint instance, float margin) => throw new InvalidOperationException();

		public int IsPlayerNear(uint instance, float rangeSquared)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add();
			return (int)Next("near");
		}

		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)Next("paused");
		}

		public int GetAreaId() => throw new InvalidOperationException();
		public void PlaySound(int sound, uint position, uint offset, uint flags) => throw new InvalidOperationException();

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("switch");
		}

		public void AddDebugMarker(uint position, uint color, uint id) => throw new InvalidOperationException();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("draw");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x0061CDB0:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x00625650:
					Machine.Call(function).Ecx(instance).Add();
					return Machine.Vector.GetProperty("debug").GetUInt32();
				case 0x0062595C: return BitConverter.SingleToUInt32Bits(SakuFence4x2Object.DebugValue());
				case 0x00625D48: return BitConverter.SingleToUInt32Bits(SakuFence6x2Object.DebugValue());
				case 0x00625964: SakuFence4x2Object.Open(instance, Machine, this); return 0;
				case 0x00625D50: SakuFence6x2Object.Close(instance, Machine, this); return 0;
				case 0x00626130: SakuFence4x4Object.Open(instance, Machine, this); return 0;
				case 0x00626528: SakuFence6x4Object.Close(instance, Machine, this); return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DrawPosedModel(uint root, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(root).Edx(motion).Arg(frame).Add();
		public void DisableRenderState() => throw new InvalidOperationException();
		public void RestoreRenderState() => throw new InvalidOperationException();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("new");
		}

		public void FreeMemory(uint pointer) => Machine.Call(0x00857E98).Arg(pointer).Add();

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next("list");
		}

		public void FreeTextureList(uint textures)
		{
			Machine.Call(0x00800B5C).Arg(textures).Add();
			Stores(0x00800B5C);
		}

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public void DestroyFenceBase(uint instance) => Machine.Call(0x00625600).Ecx(instance).Add();
		public void ConstructFenceBase(uint instance, uint argument) => Machine.Call(0x00625658).Ecx(instance).Arg(argument).Add();

		public void PlayObjectSound(int sound, uint instance, uint position, uint offset, uint flags) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void RotateMatrixZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void RotateMatrixX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();

		public void DrawDebugMarker(uint position, uint color, ushort angle, float value, ushort first, ushort second) =>
			Machine.Call(0x00805804).Arg(position).Arg(color).Arg((uint)angle).Arg(value).Arg((uint)first).Arg((uint)second).Data(position, 12).Add();
	}

	private sealed class JungleGrassHost(LowRangeVector machine) : RecordingObjectHost(machine), IJungleGrassHost
	{
		private readonly Dictionary<string, int> _next = [];

		private uint Next(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		// Replays the dwords the generator's stub for ident stored before it returned (the vector's "stores").
		private void Stores(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("stores", out JsonElement stores))
				return;
			foreach (JsonElement store in stores.EnumerateArray())
				if (store[0].GetUInt32() == ident)
					Machine.WriteUInt32(store[1].GetUInt32(), store[2].GetUInt32());
		}

		public void ConstructEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void DestroyEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("draw");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return 0x40E00001;
		}

		public void DrawModelAtOrigin(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		public void ReleaseTextureList(uint textures)
		{
			Machine.Call(0x00829DE0).Ecx(textures).Add();
			Stores(0x00829DE0);
		}

		public void FreeTextureListMemory(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("new");
		}

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next("list");
		}

		public void AddChunkModelEntry(uint id, uint model, uint textures, uint recordValue, uint height) =>
			Machine.Call(0x006086E8).Arg(id).Arg(model).Arg(textures).Arg(recordValue).Arg(height).Add();
	}

	[Fact]
	public void SakuFenceRender_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00625698_saku_fence_render.json", 102, m =>
		{
			if (m.Entry != 0x00625698)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			SakuFence.Render(m.Ecx, m, new SakuFenceHost(m));
		});

	[Fact]
	public void SakuFenceChecks_MatchUnicornGolden() =>
		LowRangeVector.Replay("0062581C_saku_fence_checks.json", 80, m =>
		{
			var host = new SakuFenceHost(m);
			switch (m.Entry)
			{
				case 0x0062581C: SakuFence.CheckClose(m.Ecx, m, host); break;
				case 0x00625868: SakuFence.CheckOpen(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SakuFenceUpdate_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00625740_saku_fence_update.json", 300, m =>
		{
			if (m.Entry != 0x00625740)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			SakuFence.Update(m.Ecx, m, new SakuFenceHost(m));
		});

	[Fact]
	public void SakuFence4x2_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006258D0_saku_fence_4x2.json", 51, m =>
		{
			var host = new SakuFenceHost(m);
			switch (m.Entry)
			{
				case 0x006258D0: SakuFence4x2Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006258F4: SakuFence4x2Object.Destroy(m.Ecx, m, host); break;
				case 0x00625964: SakuFence4x2Object.Open(m.Ecx, m, host); break;
				case 0x00625980: SakuFence4x2Object.Release(m, host); break;
				case 0x00625A68: Assert.Equal(m.Eax, SakuFence4x2Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00625BD0: SakuFence4x2Object.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SakuFence6x2_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00625CBC_saku_fence_6x2.json", 51, m =>
		{
			var host = new SakuFenceHost(m);
			switch (m.Entry)
			{
				case 0x00625CBC: SakuFence6x2Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00625CE0: SakuFence6x2Object.Destroy(m.Ecx, m, host); break;
				case 0x00625D50: SakuFence6x2Object.Close(m.Ecx, m, host); break;
				case 0x00625D68: SakuFence6x2Object.Release(m, host); break;
				case 0x00625E50: Assert.Equal(m.Eax, SakuFence6x2Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00625FB8: SakuFence6x2Object.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SakuFence4x4_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006260A4_saku_fence_4x4.json", 51, m =>
		{
			var host = new SakuFenceHost(m);
			switch (m.Entry)
			{
				case 0x006260A4: SakuFence4x4Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006260C8: SakuFence4x4Object.Destroy(m.Ecx, m, host); break;
				case 0x00626130: SakuFence4x4Object.Open(m.Ecx, m, host); break;
				case 0x00626160: SakuFence4x4Object.Release(m, host); break;
				case 0x00626248: Assert.Equal(m.Eax, SakuFence4x4Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006263B0: SakuFence4x4Object.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SakuFence6x4_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062649C_saku_fence_6x4.json", 51, m =>
		{
			var host = new SakuFenceHost(m);
			switch (m.Entry)
			{
				case 0x0062649C: SakuFence6x4Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006264C0: SakuFence6x4Object.Destroy(m.Ecx, m, host); break;
				case 0x00626528: SakuFence6x4Object.Close(m.Ecx, m, host); break;
				case 0x00626554: SakuFence6x4Object.Release(m, host); break;
				case 0x00626638: Assert.Equal(m.Eax, SakuFence6x4Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006267A0: SakuFence6x4Object.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SakuFenceDebugValues_AreTheFloatConstants()
	{
		Assert.Equal(0u, BitConverter.SingleToUInt32Bits(SakuFence4x2Object.DebugValue()));
		Assert.Equal(0x3F800000u, BitConverter.SingleToUInt32Bits(SakuFence6x2Object.DebugValue()));
	}

	[Fact]
	public void JungleGrass_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0062688C_jungle_grass.json", 38, m =>
		{
			var host = new JungleGrassHost(m);
			switch (m.Entry)
			{
				case 0x0062688C: JungleGrassObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006268B0: JungleGrassObject.Destroy(m.Ecx, m, host); break;
				case 0x00626900: JungleGrassObject.Render(m.Ecx, m, host); break;
				case 0x00626960: JungleGrassObject.Release(m, host); break;
				case 0x00626A20: Assert.Equal(m.Eax, JungleGrassObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00626AB4: JungleGrassObject.Load(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
