using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class KiDoaDoorHost(LowRangeVector machine) : RecordingObjectHost(machine), IKiDoaDoorHost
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

		public void DestroyFieldDoor(uint instance) => Machine.Call(0x00619B10).Ecx(instance).Add();
		public void ConstructFieldDoor(uint instance, uint argument) => Machine.Call(0x00619DF0).Ecx(instance).Arg(argument).Add();
		public void PlayLatchSound(uint instance) => Machine.Call(0x00619C10).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public int IsPlayerNear(uint instance, float rangeSquared)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add();
			return (int)Next("near");
		}

		public int IsInView(uint instance, float margin)
		{
			Machine.Call(0x00613244).Ecx(instance).Arg(margin).Add();
			return (int)Next("view");
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("switch");
		}

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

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
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrixScalar(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DrawPosedModel(uint root, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(root).Edx(motion).Arg(frame).Add();
		public void SetRenderColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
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

		public int IsLobbyVariantActive()
		{
			Machine.Call(0x0078B220).Add();
			return (int)Next("variant");
		}
	}

	[Fact]
	public void KiDoaDoorObject_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061E7C4_ki_doa_door.json", 1067, m =>
		{
			var host = new KiDoaDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061E7C4: KiDoaDoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061E7E8: KiDoaDoorObject.Destroy(m.Ecx, m, host); break;
				case 0x0061E850: KiDoaDoorObject.UpdateLatch(m.Ecx, m, host); break;
				case 0x0061EAD8: KiDoaDoorObject.StepClosed(m.Ecx, m, host); break;
				case 0x0061EB94: KiDoaDoorObject.Render(m.Ecx, m, host); break;
				case 0x0061ED5C: KiDoaDoorObject.DrawPanelPair(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0061EDFC: KiDoaDoorObject.Release(m, host); break;
				case 0x0061EEC4: Assert.Equal(m.Eax, KiDoaDoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061F014: KiDoaDoorObject.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void KiDoa2DoorObject_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061F160_ki_doa2_door.json", 220, m =>
		{
			var host = new KiDoaDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061F160: KiDoa2DoorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061F184: KiDoa2DoorObject.Destroy(m.Ecx, m, host); break;
				case 0x0061F1EC: KiDoa2DoorObject.StepClosed(m.Ecx, m, host); break;
				case 0x0061F2A8: KiDoaDoorObject.StepOpen(m.Ecx, m, host); break;
				case 0x0061F2F4: KiDoa2DoorObject.Render(m.Ecx, m, host); break;
				case 0x0061F438: KiDoa2DoorObject.Release(m, host); break;
				case 0x0061F500: Assert.Equal(m.Eax, KiDoa2DoorObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0061F61C: KiDoa2DoorObject.Load(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void FsExDoorDestructors_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0061F768_fs_ex_door_destroy.json", 6, m =>
		{
			var host = new KiDoaDoorHost(m);
			switch (m.Entry)
			{
				case 0x0061F768: FsExDoorDestructors.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061F78C: FsExDoorDestructors.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
