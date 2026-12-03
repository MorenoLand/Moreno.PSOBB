using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerEntityConstructionTestHost(LowRangeVector machine) : IPlayerEntityConstructionHost
	{
		public void ConstructCollisionBase(uint instance, uint parent) => machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void ConstructMember358(uint member) => machine.Call(0x006A8CAC).Ecx(member).Add();
		public void ConstructMember380(uint member) => machine.Call(0x006A6E50).Ecx(member).Add();
		public void ConstructMember390(uint member) => machine.Call(0x006A3754).Ecx(member).Add();
		public void ConstructMember460(uint member) => machine.Call(0x006ACC9C).Ecx(member).Add();
		public void ConstructMember4E4(uint member) => machine.Call(0x006A7D34).Ecx(member).Add();
		public void ConstructArray(uint array, uint elementSize, uint count, uint table, uint constructor) =>
			machine.Call(0x00858736).Arg(array).Arg(elementSize).Arg(count).Arg(table).Arg(constructor).Add();
		public void ConstructMember628(uint member) => machine.Call(0x006A7BBC).Ecx(member).Add();
		public void ConstructMember6B8(uint member) => machine.Call(0x006989E0).Ecx(member).Add();
		public void ConstructMember6E0(uint member) => machine.Call(0x006982EC).Ecx(member).Add();
		public void ConstructMember724(uint member) => machine.Call(0x007C11C0).Ecx(member).Add();
		public void ConstructMember784(uint member) => machine.Call(0x00697F48).Ecx(member).Add();
		public void ConstructMember82C(uint member) => machine.Call(0x006A90E4).Ecx(member).Add();
		public void ConstructMember89C(uint member) => machine.Call(0x006989D0).Ecx(member).Add();
		public void ResetComboSlots(uint member) => machine.Call(0x006A2E30).Ecx(member).Add();
		public void ResetActionBuffer(uint member) => machine.Call(0x006A2EBC).Ecx(member).Add();
		public void InitializeEntity(uint instance) => machine.Call(0x00696454).Ecx(instance).Add();
		public void ApplySetupArgument(uint instance, uint argument) => machine.Call(0x00686984).Ecx(instance).Arg(argument).Add();
		public void ApplyBaseDataBlock(uint instance, uint block) => machine.Call(0x00696370).Ecx(instance).Arg(block).Add();
		public void ApplyBaseDataStats(uint instance, uint block) => machine.Call(0x006960E4).Ecx(instance).Arg(block).Add();
		public void RunSetupStepA(uint instance) => machine.Call(0x00695E00).Ecx(instance).Add();
		public void RunSetupStepB(uint instance) => machine.Call(0x00695FFC).Ecx(instance).Add();
		public void RunSetupStepWithArgument(uint instance, uint argument) => machine.Call(0x00696334).Ecx(instance).Arg(argument).Add();
		public void ApplyBaseDataA(uint instance, uint baseData) => machine.Call(0x00696060).Ecx(instance).Arg(baseData).Add();
		public void ApplyBaseDataAppearance(uint instance, uint block) => machine.Call(0x00695DAC).Ecx(instance).Arg(block).Add();
		public void ApplyBaseDataB(uint instance, uint baseData) => machine.Call(0x00695C10).Ecx(instance).Arg(baseData).Add();
		public void RunSetupStepC(uint instance) => machine.Call(0x00695D8C).Ecx(instance).Add();
		public void RunSetupStepD(uint instance) => machine.Call(0x00696038).Ecx(instance).Add();
		public void ApplyBaseDataC(uint instance, uint baseData) => machine.Call(0x00695B48).Ecx(instance).Arg(baseData).Add();
		public void ApplyBaseDataD(uint instance, uint baseData) => machine.Call(0x00695AD4).Ecx(instance).Arg(baseData).Add();
		public void NotifyPlayerIndex(uint index) => machine.Call(0x0078168C).Arg(index).Add();
	}

	[Fact]
	public void PlayerEntityConstruction_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006862E8_player_entity_constructor.json", 20, m =>
		{
			Assert.Equal(0x006862E8u, m.Entry);
			Assert.Equal(m.Eax, PlayerEntityConstruction.Construct(m.Ecx, m.Arg(0), m.Arg(1), m.Arg(2), m.Arg(3), m, new PlayerEntityConstructionTestHost(m)));
		});
}
