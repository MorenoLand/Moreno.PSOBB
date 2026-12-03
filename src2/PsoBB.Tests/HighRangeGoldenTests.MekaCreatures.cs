using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class MekaCreatureBatch198Host(LowRangeVector machine) : IMekaCreatureHost
	{
		private readonly Dictionary<string, int> _next = [];

		private uint Next(string name)
		{
			if (!machine.Vector.TryGetProperty(name, out JsonElement list))
				return 0;
			uint[] values = list.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public void Free(uint instance) => machine.Call(0x005C2F74).Arg(instance).Add();
		public void DestroyTomboBase(uint instance) => machine.Call(0x00622F58).Ecx(instance).Add();
		public void ConstructTomboBase(uint instance) => machine.Call(0x00623690).Ecx(instance).Add();
		public void ApplySpawn(uint instance, uint spawn) => machine.Call(0x007BA33C).Ecx(instance).Arg(spawn).Add();
		public uint GetArchiveModel(uint archive, int index) { machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next("models"); }
		public uint GetArchiveTextures(uint archive, int index) { machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next("textures"); }
		public uint GetArchiveMotion(uint archive, int index) { machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return Next("motions"); }
		public int Random() { machine.Call(0x008587A5).Add(); return (int)Next("random"); }
		public double GetSine(uint angle) { machine.Call(0x0082DCBC).Ecx(angle).Add(); return BitConverter.UInt32BitsToSingle(Next("sine")); }
		public uint Allocate(int size) { machine.Call(0x008581C5).Arg(size).Add(); return Next("allocations"); }

		public void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4) =>
			machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(argument2).Arg(argument3).Arg(argument4).Add();

		public void DeleteArchive(uint archive, int flags) => machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void DestroyObjectB2A440(uint instance) => machine.Call(0x0062EE7C).Ecx(instance).Add();
		public void DestroyObjectB2A740(uint instance) => machine.Call(0x0062EECC).Ecx(instance).Add();
		public int GetSceneMode() { machine.Call(0x007A61A4).Add(); return (int)Next("scenes"); }
		public int GetSoundIndex() { machine.Call(0x00807E78).Add(); return (int)Next("indexes"); }

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();
	}

	[Fact]
	public void MekaCreatures_MatchUnicornGolden() =>
		LowRangeVector.Replay("0062D4F8_meka_creatures.json", 108, m =>
		{
			var host = new MekaCreatureBatch198Host(m);
			switch (m.Entry)
			{
				case 0x0062D4F8: MekaFish0Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062D51C: MekaFish0Object.Destroy(m.Ecx, m, host); break;
				case 0x0062D56C: MekaFish1Object.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062D590: MekaFish1Object.Destroy(m.Ecx, m, host); break;
				case 0x0062D5E0: JungleBiwamushiObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0062D604: JungleBiwamushiObject.Destroy(m.Ecx, m, host); break;
				case 0x0062D654: MekaFish0Object.ReleaseArchive(m, host); break;
				case 0x0062D8A8: MekaFish1Object.ReleaseArchive(m, host); break;
				case 0x0062DAFC: JungleBiwamushiObject.ReleaseArchive(m, host); break;
				case 0x0062D6EC: Assert.Equal(m.Eax, MekaFish0Object.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0062D940: Assert.Equal(m.Eax, MekaFish1Object.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0062DB94: Assert.Equal(m.Eax, JungleBiwamushiObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0062DE58: Assert.Equal(m.Eax, MekaFish0Object.LoadArchive(m, host)); break;
				case 0x0062DDD4: Assert.Equal(m.Eax, MekaFish1Object.LoadArchive(m, host)); break;
				case 0x0062DD50: Assert.Equal(m.Eax, JungleBiwamushiObject.LoadArchive(m, host)); break;
				case 0x0062DEDC: FieldObjectSteps.DeletingDestroyB2A440(m.Ecx, m.Arg(0), host); break;
				case 0x0062DF00: FieldObjectSteps.DeletingDestroyB2A740(m.Ecx, m.Arg(0), host); break;
				case 0x0062DF24: FieldObjectSteps.UpdateSwitchState(m.Ecx, m, host); break;
				case 0x0062DFA8: FieldObjectSteps.PlayIndexedSound(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
