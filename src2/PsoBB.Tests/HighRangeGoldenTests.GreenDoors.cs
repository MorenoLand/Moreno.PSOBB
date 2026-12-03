using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class GreenDoorHost(LowRangeVector machine) : RecordingObjectHost(machine), IGreenDoorHost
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

		private uint Property(string name) => Machine.Vector.GetProperty(name).GetUInt32();

		public void DestroyMotionObject(uint instance) => throw new InvalidOperationException();
		public void ConstructMotionObject(uint instance, uint argument) => throw new InvalidOperationException();

		public int IsInView(uint instance, float margin)
		{
			Machine.Call(0x00613244).Ecx(instance).Arg(margin).Add();
			return (int)Next("view");
		}

		public int IsPlayerNear(uint instance, float rangeSquared) => throw new InvalidOperationException();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => throw new InvalidOperationException();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => throw new InvalidOperationException();
		public int IsPaused() => throw new InvalidOperationException();

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Property("area");
		}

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
				case 0x0061C84C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x00620074:
					return GreenDoorObject2.SelectMode(instance, Machine, this);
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
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("new");
		}

		public void FreeMemory(uint pointer) => throw new InvalidOperationException();

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next("list");
		}

		public void FreeTextureList(uint textures) => throw new InvalidOperationException();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public void DestroyDoorBase(uint instance) => Machine.Call(0x00619B10).Ecx(instance).Add();
		public void ConstructDoorBase(uint instance, uint argument) => Machine.Call(0x00619DF0).Ecx(instance).Arg(argument).Add();
		public void PlayLatchSound(uint instance) => Machine.Call(0x00619C10).Ecx(instance).Add();
		public uint GetArchiveModel(uint archive, uint index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return 0x40500000; }
		public uint GetArchiveTextures(uint archive, uint index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return 0x40540000; }
		public uint GetArchiveMotion(uint archive, uint index) { Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return 0x40430000; }

		public uint FindNode(uint model, uint index)
		{
			Machine.Call(0x0078E9B0).Arg(model).Arg(index).Add();
			return 0x40A00001u + _nodes++;
		}

		private uint _nodes;

		public void FinishConstruction(uint instance) => Machine.Call(0x0061C84C).Ecx(instance).Add();
		public void DrawModelAtOrigin(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void ReleaseTextureList(uint textures) { Machine.Call(0x00829DE0).Ecx(textures).Add(); Stores(0x00829DE0); }
		public void FreeTextureListMemory(uint textures) => Machine.Call(0x0082E960).Arg(textures).Add();

		public void SendSwitchEvent(uint instance, ushort value, ushort second)
		{
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data<ushort>([value, second]).Add();
			Stores(0x007B5038);
		}

		public uint GetSceneMode()
		{
			Machine.Call(0x007A61A4).Add();
			return Property("scene");
		}

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Property("build");
		}

		public void DebugPrint(uint category, uint format, uint value) => Machine.Call(0x0061CDB0).Arg(category).Arg(format).Arg(value).Add();

		// The original pushes two arguments here, so the stub's third logged word is the category of the previous call (0x130021).
		public void DebugPrint(uint category, uint format) => Machine.Call(0x0061CDB0).Arg(category).Arg(format).Arg(0x130021u).Add();
	}

	[Fact]
	public void GreenDoor2_MatchUnicornGolden() =>
		LowRangeVector.Replay("0061F7F4_green_door2.json", 95, m =>
		{
			var host = new GreenDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061F7F4: GreenDoorObject2.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061F818: GreenDoorObject2.Destroy(m.Ecx, m, host); break;
				case 0x0061FED8: Assert.Equal(m.Eax, GreenDoorObject2.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00620074: Assert.Equal(m.Eax, GreenDoorObject2.SelectMode(m.Ecx, m, host)); break;
				case 0x006200F8: GreenDoorObject2.Render(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GreenDoorResources_MatchUnicornGolden() =>
		LowRangeVector.Replay("0061F880_green_door_resources.json", 25, m =>
		{
			var host = new GreenDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061F880: GreenDoor.ReleaseResources(m, host); break;
				case 0x00620450: GreenDoor.LoadResources(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GreenDoor1_MatchUnicornGolden() =>
		LowRangeVector.Replay("0061F8C4_green_door1.json", 70, m =>
		{
			var host = new GreenDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061F8C4: Assert.Equal(m.Eax, GreenDoorObject1.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061FA60: GreenDoorObject1.Render(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GreenDoorSwitches_MatchUnicornGolden() =>
		LowRangeVector.Replay("0061FCE0_green_door_switches.json", 92, m =>
		{
			var host = new GreenDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061FCE0: GreenDoor.UpdateSwitchLatch(m.Ecx, m, host); break;
				case 0x006203CC: GreenDoor.ClampSwitchRange(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LatchDoors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00620620_latch_doors.json", 35, m =>
		{
			var host = new GreenDoorHost(m);
			switch (m.Entry)
			{
				case 0x006205FC: LatchDoorBase.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006206AC: LatchDoorBase.Destroy(m.Ecx, m, host); break;
				case 0x00620620: LatchDoorVariant1.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00620644: LatchDoorVariant1.Destroy(m.Ecx, m, host); break;
				case 0x006206FC: LatchDoorVariant2.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00620720: LatchDoorVariant2.Destroy(m.Ecx, m, host); break;
				case 0x00620788: LatchDoorVariant3.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006207AC: LatchDoorVariant3.Destroy(m.Ecx, m, host); break;
				case 0x00620814: LatchDoorVariant4.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00620838: LatchDoorVariant4.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
