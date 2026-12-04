using System;
using System.Collections.Generic;
using System.Linq;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class MotoHost : IMotoObjectHost
	{
		private readonly Dictionary<string, uint[]> _rets = [];
		private readonly Dictionary<string, int> _used = [];

		public MotoHost(LowRangeVector machine)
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
				values = [name switch { "radius" => 0x40800000u, "dist" => 0x3F800000u, _ => 0u }];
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
		public void DestroyObjectBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructObjectBase(uint instance, uint taskList) => Machine.Call(0x006132E4).Ecx(instance).Arg(taskList).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint argument) => Machine.Call(0x007B4B48).Ecx(instance).Arg(argument).Add();
		public void ApplySetData(uint instance, uint argument)
		{
			Machine.Call(0x007BA33C).Ecx(instance).Arg(argument).Add();
			if (Machine.Vector.TryGetProperty("setdata", out var setData))
			{
				uint offset = Machine.Vector.TryGetProperty("setoff", out var setOffset) ? setOffset.GetUInt32() : 0x84;
				Machine.WriteUInt32(instance + offset, setData.GetUInt32());
			}
		}
		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void TransformColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint IsInView(uint instance, uint first, uint second)
		{
			Machine.Call(Slot(instance, 0x24)).Ecx(instance).Arg(first).Arg(second).Add();
			return Next("view");
		}

		public uint CallSlot(uint instance, uint offset)
		{
			Machine.Call(Slot(instance, offset)).Ecx(instance).Add();
			return offset == 0x30 ? Next("cond") : 0;
		}

		public uint IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return Next("pause");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateComponents(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();
		public void RotateX(uint matrix, uint angle) => Machine.Call(0x0082E9E4).Ecx(matrix).Edx(angle).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void RotateZ(uint matrix, uint angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(angle).Add();
		public void RotateEuler(uint matrix, uint first, uint second, uint third) => Machine.Call(0x0083A314).Ecx(matrix).Edx(first).Arg(second).Arg(third).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => Machine.Call(0x0082DAB0).Add();
		public void DrawChunkModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawModelPlain(uint record) => Machine.Call(0x0082E1E8).Arg(record).Add();
		public void DrawModelWord(uint model) => Machine.Call(0x0082E6B0).Arg(model).Add();
		public void DrawPosedModel(uint record, uint motion, uint frame) => Machine.Call(0x0083046C).Arg(record).Arg(motion).Arg(frame).Add();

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

		public void ReleaseEffect(uint effect) => Machine.Call(0x005CDCC0).Arg(effect).Add();

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Next("build");
		}

		public uint GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return Next("area");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next("player");
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next("dist"));
		}

		public float GetColliderRadius(uint instance, uint index)
		{
			Machine.Call(0x007B5264).Ecx(instance).Arg(index).Add();
			return BitConverter.UInt32BitsToSingle(Next("radius"));
		}

		public void AddPlayerHp(uint player, int amount) => Machine.Call(0x007773D4).Ecx(player).Arg(amount).Add();
		public void AddPlayerTp(uint player, int amount) => Machine.Call(0x00777368).Ecx(player).Arg(amount).Add();
		public void SyncPlayerHp(uint first, uint slot, uint hp) => Machine.Call(0x00693348).Arg(first).Arg(slot).Arg(hp).Add();

		public uint GetPlayerRestoreMask(uint player)
		{
			Machine.Call(0x0068BFE0).Ecx(player).Add();
			return Next("mask");
		}

		public uint IsPlayerStatusSet(uint player)
		{
			Machine.Call(0x00695388).Ecx(player).Add();
			return Next("sta");
		}

		public uint IsPlayerEffectActive(uint player)
		{
			Machine.Call(0x006953F0).Ecx(player).Add();
			return Next("stb");
		}

		public void ClearPlayerEffect(uint player) => Machine.Call(0x00695420).Ecx(player).Add();

		public void BroadcastEffect(uint player, uint position, uint radius, uint duration, uint flags) =>
			Machine.Call(0x006937C8).Ecx(player).Arg(position).Arg(radius).Arg(duration).Arg(flags).Add();

		public uint FindEffect(uint set, uint id, uint size)
		{
			Machine.Call(0x0050B7A4).Arg(set).Arg(id).Arg(size).Add();
			return Next("effect");
		}

		public void SetEffectTag(uint effect, uint slot) => Machine.Call(0x00508F14).Ecx(effect).Arg(slot).Add();
		public void PlaySound(uint sound, uint position, uint offset, uint flags) => Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Add();

		public uint IsPlayerNear(uint instance, uint rangeSquared)
		{
			Machine.Call(0x006134C8).Ecx(instance).Arg(rangeSquared).Add();
			return Next("near");
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("flag");
		}

		public void FacePlayer(uint player, int argument) => Machine.Call(0x006854A8).Ecx(player).Arg(argument).Add();
		public void BroadcastPlayerSlot(uint player) => Machine.Call(0x00685514).Ecx(player).Add();
		public void ShowLabel(uint instance, int argument) => Machine.Call(0x006946A8).Arg(instance).Arg(argument).Add();
		public void EnterFirstPerson() => Machine.Call(0x004D83F4).Add();
		public void ExitFirstPerson() => Machine.Call(0x004D7E4C).Add();

		public uint IsTaskLive(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Next("live");
		}

		public void ConstructScriptThread(uint thread, uint holder, uint label) => Machine.Call(0x006BC800).Ecx(thread).Arg(holder).Arg(label).Add();
		public void AttachTask(uint task, uint parent) => Machine.Call(0x008172D4).Ecx(task).Arg(parent).Add();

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
	public void HangerMotoObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00628088_hanger_moto.json", 43, m =>
		{
			var host = new MotoHost(m);
			switch (m.Entry)
			{
				case 0x00628088: HangerMotoObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006280AC: HangerMotoObject.Destroy(m.Ecx, m, host); break;
				case 0x00628114: HangerMotoObject.Draw(m.Ecx, m, host); break;
				case 0x006282A4: HangerMotoObject.Update(m.Ecx, m); break;
				case 0x006282B8: HangerMotoObject.ReleaseArchive(m, host); break;
				case 0x00628350: Assert.Equal(m.Eax, HangerMotoObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00628430: Assert.Equal(m.Eax, HangerMotoObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void KaifukuMotoObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006284B4_kaifuku_moto.json", 256, m =>
		{
			var host = new MotoHost(m);
			switch (m.Entry)
			{
				case 0x006284B4: KaifukuMotoObject.Destroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062855C: Assert.Equal(m.Eax, KaifukuMotoObject.GetViewResultAddress(m.Ecx)); break;
				case 0x00628568: Assert.Equal(m.Eax, KaifukuMotoObject.IsLocalSlot(m.Arg(0), m, host)); break;
				case 0x0062858C: KaifukuMotoObject.Draw(m.Ecx, m, host); break;
				case 0x0062865C: KaifukuMotoObject.Update(m.Ecx, m, host); break;
				case 0x006288B4: KaifukuMotoObject.StepRelease(m.Ecx, m, host); break;
				case 0x00628960: KaifukuMotoObject.HealSelected(m.Ecx, m, host); break;
				case 0x006289C4: KaifukuMotoObject.StepRamp(m.Ecx, m, host); break;
				case 0x00628A2C: KaifukuMotoObject.ReleaseArchive(m, host); break;
				case 0x00628C4C: KaifukuMotoObject.InitializeConstants(m); break;
				case 0x00628C80: Assert.Equal(m.Eax, KaifukuMotoObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void CapsuleObjectBase_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00628D70_capsule_base.json", 334, m =>
		{
			var host = new MotoHost(m);
			switch (m.Entry)
			{
				case 0x00628D70: CapsuleObjectBase.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00628D94: CapsuleObjectBase.Destroy(m.Ecx, m, host); break;
				case 0x00628DE4: Assert.Equal(m.Eax, CapsuleObjectBase.SetupMode(m.Ecx, m)); break;
				case 0x00628E44: CapsuleObjectBase.SetSelector(m.Ecx, m.Arg(0), m); break;
				case 0x00628E5C: CapsuleObjectBase.SetLabel(m.Ecx, m.Arg(0), m); break;
				case 0x00628E74: Assert.Equal(m.Eax, CapsuleObjectBase.EvaluateCondition(m.Ecx, m, host)); break;
				case 0x00628EF4: Assert.Equal(m.Eax, CapsuleObjectBase.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00628F50: CapsuleObjectBase.SetState(m.Ecx, m.Arg(0), m); break;
				case 0x00628F60: CapsuleObjectBase.AcceptPlayer(m.Ecx, m.Arg(0), m, host); break;
				case 0x00628FC4: CapsuleObjectBase.Draw(m.Ecx, m, host); break;
				case 0x00629050: CapsuleObjectBase.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void JungleTreeObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00629370_jungle_tree.json", 63, m =>
		{
			var host = new MotoHost(m);
			switch (m.Entry)
			{
				case 0x00629370: JungleTreeObject.InitializeConstants(m); break;
				case 0x00629390: JungleTreeObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006293B4: JungleTreeObject.Destroy(m.Ecx, m, host); break;
				case 0x0062941C: JungleTreeObject.ReleaseArchive(m, host); break;
				case 0x0062943C: JungleTreeObject.Draw(m.Ecx, m, host); break;
				case 0x00629490: Assert.Equal(m.Eax, JungleTreeObject.SelectVariant(m.Ecx, m, host)); break;
				case 0x006294E8: Assert.Equal(m.Eax, JungleTreeObject.GetVariantModel(m.Vector.GetProperty("index").GetUInt32(), m, host)); break;
				case 0x00629578: Assert.Equal(m.Eax, JungleTreeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00629620: Assert.Equal(m.Eax, JungleTreeObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
