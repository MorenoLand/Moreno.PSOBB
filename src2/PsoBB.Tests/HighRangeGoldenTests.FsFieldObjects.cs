using System;
using System.Collections.Generic;
using System.Linq;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FsHost : IFsFieldObjectHost
	{
		private readonly Dictionary<string, uint[]> _rets = [];
		private readonly Dictionary<string, int> _used = [];

		public FsHost(LowRangeVector machine)
		{
			Machine = machine;
			if (machine.Vector.TryGetProperty("rets", out var rets))
			{
				foreach (var item in rets.EnumerateObject())
				{
					_rets[item.Name] = item.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
				}
			}
			Allocation = machine.Vector.TryGetProperty("allocated", out var allocated) ? allocated.GetUInt32() : 0;
		}

		private LowRangeVector Machine { get; }
		private uint Allocation { get; }

		private uint Next(string name)
		{
			if (!_rets.TryGetValue(name, out uint[]? values))
			{
				return 0;
			}
			int index = _used.GetValueOrDefault(name);
			_used[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		private uint Slot(uint instance, uint offset) => Machine.ReadUInt32(Machine.ReadUInt32(instance) + offset);

		public void Free(uint instance) => Machine.Call(0x005C2F74).Arg(instance).Add();

		public uint AllocateObject(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next("alloc");
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void TransformColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			var call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
			{
				call.Arg(argument);
			}
			call.Add();
			return 0;
		}

		public uint IsInView(uint instance, uint first, uint second)
		{
			Machine.Call(Slot(instance, 0x24)).Ecx(instance).Arg(first).Arg(second).Add();
			return Next("view");
		}

		public uint GetLoaderModel(uint loader, uint index)
		{
			Machine.Call(0x005B8610).Ecx(loader).Arg(index).Add();
			return Next("model");
		}

		public uint GetLoaderTextures(uint loader, uint index)
		{
			Machine.Call(0x005B8624).Ecx(loader).Arg(index).Add();
			return Next("textures");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateComponents(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void Scale(uint matrix, uint x, uint y, uint z) => Machine.Call(0x0082FA0C).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DrawChunkModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => Machine.Call(0x0082DAB0).Add();
		public void BeginMotion() => Machine.Call(0x00835F78).Add();
		public void EndMotion() => Machine.Call(0x0083603C).Add();
		public void SetColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();

		public int Random()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)Next("random"));
		}

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Next("area");
		}

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Next("build");
		}

		public uint GetSessionKind()
		{
			Machine.Call(0x0078B1C4).Add();
			return Next("session");
		}

		public void PlaySound(uint sound, uint position, uint offset, uint flags) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Add();
		public void PlayOwnedSound(uint sound, uint owner, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(owner).Arg(position).Arg(first).Arg(second).Add();
		public void SpawnSprite(uint position, uint sprite) => Machine.Call(0x0050B510).Arg(position).Arg(sprite).Add();

		public uint SpawnTrackedEffect(uint position, uint effect)
		{
			Machine.Call(0x00509590).Arg(position).Arg(effect).Add();
			return Next("tracked");
		}

		public void ReleaseEffect(uint effect) => Machine.Call(0x005CDCC0).Arg(effect).Add();
		public void FinishEffect(uint effect) => Machine.Call(0x00508F48).Ecx(effect).Add();
		public void ShowLabel(uint instance, int argument) => Machine.Call(0x006946A8).Arg(instance).Arg(argument).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next("player");
		}

		public uint AngleBetween(uint from, uint to)
		{
			Machine.Call(0x007A90A8).Arg(from).Arg(to).Data(from, 12).Data(to, 12).Add();
			return Next("angle");
		}

		public void QueuePlayerAction(uint player, uint action, uint angle) => Machine.Call(0x00694430).Ecx(player).Arg(action).Arg(angle).Add();
		public void SendStateRecord(uint instance, ReadOnlySpan<byte> record) => Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();

		public uint CreateMotionPlayer(uint kind, uint node, uint count)
		{
			Machine.Call(0x0066F3D4).Arg(kind).Arg(node).Arg(count).Add();
			return Next("motion");
		}

		public void ConstructObjectBase(uint instance, uint taskList) => Machine.Call(0x006132E4).Ecx(instance).Arg(taskList).Add();
		public void DestroyObjectBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructCapsuleBase(uint instance, uint parent) => Machine.Call(0x00628EF4).Ecx(instance).Arg(parent).Add();
		public void DestroyCapsuleBase(uint instance) => Machine.Call(0x00628D94).Ecx(instance).Add();
		public void SetupCapsuleMode(uint instance) => Machine.Call(0x00628DE4).Ecx(instance).Add();
		public void ConstructMineBase(uint instance, uint parent) => Machine.Call(0x0062ED74).Ecx(instance).Arg(parent).Add();
		public void DestroyMineBase(uint instance) => Machine.Call(0x0062EE7C).Ecx(instance).Add();
		public void InitializeMineAnchor(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void InitializeMineState(uint instance) => Machine.Call(0x0062DF24).Ecx(instance).Add();

		uint PsoBB.Enemy.INpcBodyModelHost.Allocate(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Allocation;
		}

		public void LoadModel(uint model, int mode, uint descriptor, int argument3, int argument4, int argument5) =>
			Machine.Call(0x005B7A84).Ecx(model).Arg(mode).Arg(descriptor).Arg(argument3).Arg(argument4).Arg(argument5).Add();

		public void DestroyModel(uint model, int flags) => Machine.Call(0x004066A8).Ecx(model).Arg(flags).Add();
	}

	[Fact]
	public void ZiraiMine7Object_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00630C44_mine_object7.json", 89, m =>
		{
			var host = new FsHost(m);
			switch (m.Entry)
			{
				case 0x00630C44: ZiraiMine7Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00630C68: ZiraiMine7Object.Destroy(m.Ecx, m, host); break;
				case 0x00630CD0: MineAreaChime.PlayAreaSound(m.Ecx, host); break;
				case 0x00630DA8: MineAreaChime.SpawnLight(m.Ecx, host); break;
				case 0x00630DC0: Assert.Equal(m.Eax, ZiraiMine7Object.Create(m.Arg(0), m, host)); break;
				case 0x00630E3C: Assert.Equal(m.Eax, ZiraiMine7Object.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void FsMonitorObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00631078_fs_monitor.json", 270, m =>
		{
			var host = new FsHost(m);
			switch (m.Entry)
			{
				case 0x00631078: FsMonitorObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063109C: FsMonitorObject.Destroy(m.Ecx, m, host); break;
				case 0x006310EC: FsMonitorObject.Draw(m.Ecx, m, host); break;
				case 0x006312EC: FsMonitorObject.Update(m.Ecx, m, host); break;
				case 0x00631490: FsMonitorObject.Release(m, host); break;
				case 0x006314EC: Assert.Equal(m.Eax, FsMonitorObject.Create(m.Arg(0), m, host)); break;
				case 0x00631564: Assert.Equal(m.Eax, FsMonitorObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00631668: FsMonitorObject.InitializeConstants(m); break;
				case 0x00631680: Assert.Equal(m.Eax, FsMonitorObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void FsSekihiObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063178C_fs_sekihi.json", 23, m =>
		{
			var host = new FsHost(m);
			switch (m.Entry)
			{
				case 0x0063178C: FsSekihiObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006317B0: FsSekihiObject.Destroy(m.Ecx, m, host); break;
				case 0x00631818: FsSekihiObject.Draw(m.Ecx, m, host); break;
				case 0x006318A4: FsSekihiObject.ReleaseArchive(m, host); break;
				case 0x006318C4: Assert.Equal(m.Eax, FsSekihiObject.Create(m.Arg(0), m, host)); break;
				case 0x00631940: Assert.Equal(m.Eax, FsSekihiObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00631A0C: Assert.Equal(m.Eax, FsSekihiObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void FsMonumentObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00631A90_fs_monument.json", 241, m =>
		{
			var host = new FsHost(m);
			switch (m.Entry)
			{
				case 0x00631A90: FsMonumentObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00631AB4: FsMonumentObject.Destroy(m.Ecx, m, host); break;
				case 0x00631B2C: FsMonumentObject.Draw(m.Ecx, m, host); break;
				case 0x00631CDC: FsMonumentObject.Update(m.Ecx, m, host); break;
				case 0x00631D58: FsMonumentObject.AcceptPlayer(m.Ecx, m.Arg(0), m, host); break;
				case 0x00631E18: FsMonumentObject.ReleaseArchive(m, host); break;
				case 0x00631E38: Assert.Equal(m.Eax, FsMonumentObject.Create(m.Arg(0), m, host)); break;
				case 0x00631EB4: Assert.Equal(m.Eax, FsMonumentObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
