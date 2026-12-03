using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FieldDoorHost(LowRangeVector machine) : RecordingObjectHost(machine), IFieldDoorHost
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

		public void DestroyMotionObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionObject(uint instance, uint argument) => Machine.Call(0x006132E4).Ecx(instance).Arg(argument).Add();

		public int IsInView(uint instance, float margin)
		{
			Machine.Call(0x00613244).Ecx(instance).Arg(margin).Add();
			return (int)Next("view");
		}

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

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Next("areas");
		}

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("switch");
		}

		public void AddDebugMarker(uint position, uint color, uint id) =>
			Machine.Call(0x008056B0).Arg(position).Arg(color).Arg(id).Arg(0u).Arg(0u).Data(position, 12).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x00619B60: FieldDoor.UpdateLatch(instance, Machine, this); return 0;
				case 0x00619C48: FieldDoor.StepClosed(instance, Machine, this); return 0;
				case 0x00619CC0: FieldDoor.StepOpening(instance, Machine, this); return 0;
				case 0x00619D20: FieldDoor.StepOpen(instance, Machine, this); return 0;
				case 0x00619D94: FieldDoor.StepClosing(instance, Machine, this); return 0;
				case 0x0061A394: FieldDoor.StepOpenFixedSound(instance, Machine, this); return 0;
				case 0x0061A7F4: FieldDoor.StepClosedFixedSound(instance, Machine, this); return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("draw");
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x0061C84C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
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

		public void FreeMemory(uint pointer) => Machine.Call(0x00857E98).Arg(pointer).Add();

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next("list");
		}

		public void FreeTextureList(uint textures) => Machine.Call(0x00800B5C).Arg(textures).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
	}

	[Fact]
	public void FieldDoor_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00619AEC_field_door.json", 336, m =>
		{
			var host = new FieldDoorHost(m);
			switch (m.Entry)
			{
				case 0x00619AEC: FieldDoor.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00619B10: FieldDoor.Destroy(m.Ecx, m, host); break;
				case 0x00619B60: FieldDoor.UpdateLatch(m.Ecx, m, host); break;
				case 0x00619C10: FieldDoor.PlayUnlatchedSound(m.Ecx, m, host); break;
				case 0x00619C48: FieldDoor.StepClosed(m.Ecx, m, host); break;
				case 0x00619CC0: FieldDoor.StepOpening(m.Ecx, m, host); break;
				case 0x00619D20: FieldDoor.StepOpen(m.Ecx, m, host); break;
				case 0x00619D94: FieldDoor.StepClosing(m.Ecx, m, host); break;
				case 0x00619DF0: Assert.Equal(m.Eax, FieldDoor.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00619E34: FieldDoor.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void Door01Object_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00619EF4_door01.json", 47, m =>
		{
			var host = new FieldDoorHost(m);
			switch (m.Entry)
			{
				case 0x00619EF4: Door01Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00619F18: Door01Object.Destroy(m.Ecx, m, host); break;
				case 0x00619F80: Door01Object.Render(m.Ecx, m, host); break;
				case 0x0061A088: Door01Object.Release(m, host); break;
				case 0x0061A150: Assert.Equal(m.Eax, Door01Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061A248: Door01Object.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void Door03Object_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061A308_door03.json", 55, m =>
		{
			var host = new FieldDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061A308: Door03Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061A32C: Door03Object.Destroy(m.Ecx, m, host); break;
				case 0x0061A394: FieldDoor.StepOpenFixedSound(m.Ecx, m, host); break;
				case 0x0061A3E0: Door03Object.Render(m.Ecx, m, host); break;
				case 0x0061A4E8: Door03Object.Release(m, host); break;
				case 0x0061A5B0: Assert.Equal(m.Eax, Door03Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061A6A8: Door03Object.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void Door04Object_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061A768_door04.json", 55, m =>
		{
			var host = new FieldDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061A768: Door04Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061A78C: Door04Object.Destroy(m.Ecx, m, host); break;
				case 0x0061A7F4: FieldDoor.StepClosedFixedSound(m.Ecx, m, host); break;
				case 0x0061A840: Door04Object.Render(m.Ecx, m, host); break;
				case 0x0061A948: Door04Object.Release(m, host); break;
				case 0x0061AA10: Assert.Equal(m.Eax, Door04Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061AB08: Door04Object.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
