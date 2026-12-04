using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class BmMineHost : RecordingObjectHost, IBmMineHost
	{
		private readonly ReplayedValues _values;

		public BmMineHost(LowRangeVector machine) : base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("allocation");
		}

		public void DestroyNeighbourA(uint instance) => Machine.Call(0x0062F050).Ecx(instance).Add();
		public void DestroyNeighbourB(uint instance) => Machine.Call(0x0062F950).Ecx(instance).Add();
		public void ConstructMineBase(uint instance, uint parent) => Machine.Call(0x0062ED74).Ecx(instance).Arg(parent).Add();
		public void DestroyMineBase(uint instance) => Machine.Call(0x0062EE7C).Ecx(instance).Add();
		public void CallVirtual(uint instance, uint function, uint argument) => Machine.Call(function).Ecx(instance).Arg(argument).Add();
		public void FinishBaseConstruct(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return _values.Next("models");
		}

		public uint GetArchiveTextures(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return _values.Next("textures");
		}

		public void DeriveState(uint instance) => Machine.Call(0x0062DF24).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterFieldEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();
	}

	private static void ReplayBmMine(string name, int count) =>
		LowRangeVector.Replay(name, count, m =>
		{
			var host = new BmMineHost(m);
			switch (m.Entry)
			{
				case 0x006301E8: BmMineObjects.DeletingDestroyNeighbourA(m.Ecx, m.Arg(0), host); break;
				case 0x0063020C: BmMineObjects.DeletingDestroyNeighbourB(m.Ecx, m.Arg(0), host); break;
				case 0x00630230: BmMineObjects.DeletingDestroyFirst(m.Ecx, m.Arg(0), m, host); break;
				case 0x00630254: BmMineObjects.DestroyFirst(m.Ecx, m, host); break;
				case 0x006302BC: Assert.Equal(m.Eax, BmMineObjects.CreateFirst(m.Arg(0), m, host)); break;
				case 0x00630338: Assert.Equal(m.Eax, BmMineObjects.ConstructFirst(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00630574: BmMineObjects.DeletingDestroySecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x00630598: BmMineObjects.DestroySecond(m.Ecx, m, host); break;
				case 0x00630600: BmMineObjects.SpawnEffectsSecond(m.Ecx, host); break;
				case 0x00630624: Assert.Equal(m.Eax, BmMineObjects.CreateSecond(m.Arg(0), m, host)); break;
				case 0x006306A0: Assert.Equal(m.Eax, BmMineObjects.ConstructSecond(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006308DC: BmMineObjects.DeletingDestroyThird(m.Ecx, m.Arg(0), m, host); break;
				case 0x00630900: BmMineObjects.DestroyThird(m.Ecx, m, host); break;
				case 0x00630968: BmMineObjects.SpawnEffectsThird(m.Ecx, host); break;
				case 0x0063098C: Assert.Equal(m.Eax, BmMineObjects.CreateThird(m.Arg(0), m, host)); break;
				case 0x00630A08: Assert.Equal(m.Eax, BmMineObjects.ConstructThird(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void BmMineDestroy_MatchesUnicornGolden() => ReplayBmMine("006301E8_bm_mine_destroy.json", 35);

	[Fact]
	public void BmMineFirstFactory_MatchesUnicornGolden() => ReplayBmMine("006302BC_bm_mine_first_factory.json", 6);

	[Fact]
	public void BmMineSecondFactory_MatchesUnicornGolden() => ReplayBmMine("00630624_bm_mine_second_factory.json", 6);

	[Fact]
	public void BmMineThirdFactory_MatchesUnicornGolden() => ReplayBmMine("0063098C_bm_mine_third_factory.json", 6);

	[Fact]
	public void BmMineFirstConstruct_MatchesUnicornGolden() => ReplayBmMine("00630338_bm_mine_first_construct.json", 74);

	[Fact]
	public void BmMineSecondConstruct_MatchesUnicornGolden() => ReplayBmMine("006306A0_bm_mine_second_construct.json", 74);

	[Fact]
	public void BmMineThirdConstruct_MatchesUnicornGolden() => ReplayBmMine("00630A08_bm_mine_third_construct.json", 74);
}
