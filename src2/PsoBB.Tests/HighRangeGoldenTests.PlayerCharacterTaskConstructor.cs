using System;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the player character task constructor.</summary>
	private sealed class PlayerCharacterTaskConstructorHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerCharacterTaskConstructorHost
	{
		private void OnMember(uint ident, uint member) => Machine.Call(ident).Ecx(member).Add();

		private void OnRecord(uint ident, uint instance, uint record) => Machine.Call(ident).Ecx(instance).Arg(record).Add();

		public void ConstructTaskEntity(uint instance, uint parent) => OnRecord(0x00770748, instance, parent);
		public void InitializeMember358(uint member) => OnMember(0x006A8CAC, member);
		public void InitializeMember380(uint member) => OnMember(0x006A6E50, member);
		public void InitializeMember390(uint member) => OnMember(0x006A3754, member);
		public void InitializeMember460(uint member) => OnMember(0x006ACC9C, member);
		public void InitializeMember4E4(uint member) => OnMember(0x006A7D34, member);

		public void ConstructElementArray(uint array, uint elementSize, uint count, uint constructor, uint destructor) =>
			Machine.Call(0x00858736).Arg(array).Arg(elementSize).Arg(count).Arg(constructor).Arg(destructor).Add();

		public void InitializeMember628(uint member) => OnMember(0x006A7BBC, member);
		public void InitializeMember6B8(uint member) => OnMember(0x006989E0, member);
		public void InitializeMember6E0(uint member) => OnMember(0x006982EC, member);
		public void InitializeMember724(uint member) => OnMember(0x007C11C0, member);
		public void InitializeMember784(uint member) => OnMember(0x00697F48, member);
		public void InitializeMember82C(uint member) => OnMember(0x006A90E4, member);
		public void InitializeMember89C(uint member) => OnMember(0x006989D0, member);
		public void InitializeMember8D0(uint member) => OnMember(0x006A2E30, member);
		public void InitializeMember8A4(uint member) => OnMember(0x006A2EBC, member);
		public void ApplyRecordFirstPass(uint instance, uint record) => OnRecord(0x006871F0, instance, record);
		public void InitializeAfterFirstRecordPass(uint instance) => OnMember(0x00695F28, instance);
		public void InitializeAfterSecondStage(uint instance) => OnMember(0x00685F9C, instance);
		public void ApplyRecordPartAtC8(uint instance, uint part) => OnRecord(0x00696370, instance, part);
		public void ApplyRecordSecondPass(uint instance, uint record) => OnRecord(0x00687348, instance, record);
		public void ApplyRecordThirdPass(uint instance, uint record) => OnRecord(0x00687520, instance, record);
		public void ApplyRecordFourthPass(uint instance, uint record) => OnRecord(0x00687560, instance, record);
		public void ApplyRecordFifthPass(uint instance, uint record) => OnRecord(0x006877C8, instance, record);
		public void SetMember460Value(uint member, int value) => Machine.Call(0x006AD264).Ecx(member).Arg(value).Add();
		public void SetMember460Mode(uint member, int mode) => Machine.Call(0x006ACE3C).Ecx(member).Arg(mode).Add();
		public void SetTechniqueLevel(uint instance, uint level, int index) => Machine.Call(0x00699FD8).Ecx(instance).Arg(level).Arg(index).Add();
		public void ApplyRecordSixthPass(uint instance, uint record) => OnRecord(0x006877D8, instance, record);
		public void ApplyRecordSeventhPass(uint instance, uint record) => OnRecord(0x00687E54, instance, record);
		public void CopyBodyColorChannels(uint instance, uint record) => OnRecord(0x00687E80, instance, record);
		public void PackAccessoryFlags(uint instance, uint record) => OnRecord(0x00687EB0, instance, record);
	}

	[Fact]
	public void PlayerCharacterTaskConstructor_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00686AA0_player_character_task_constructor.json", 8, m =>
		{
			var host = new PlayerCharacterTaskConstructorHost(m);
			if (m.Entry != 0x00686AA0)
				throw new InvalidOperationException($"entry {m.Entry:X8}");
			Assert.Equal(m.Eax, PlayerCharacterTaskConstructor.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host));
		});
}
