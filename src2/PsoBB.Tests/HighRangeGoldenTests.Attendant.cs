using System;
using System.Collections.Generic;
using System.Linq;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class AttendantTestHost : RecordingObjectHost, IAttendantHost
	{
		private readonly Dictionary<uint, uint[]> _results = [];
		private readonly Dictionary<uint, int> _used = [];

		public AttendantTestHost(LowRangeVector machine) : base(machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out var rets))
				return;
			foreach (var property in rets.EnumerateObject())
				_results[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		private uint Next(uint ident)
		{
			if (!_results.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		private float NextFloat(uint ident) => BitConverter.UInt32BitsToSingle(Next(ident));
		private uint Slot(uint instance, uint offset) => Machine.ReadUInt32(Machine.ReadUInt32(instance) + offset);

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public int IsInView(uint instance, uint rangeBits, uint heightBits)
		{
			uint slot = Slot(instance, 0x24);
			Machine.Call(slot).Ecx(instance).Arg(rangeBits).Arg(heightBits).Add();
			return unchecked((int)Next(slot));
		}

		public int GetPlayerCount(uint player)
		{
			uint slot = Slot(player, 0x38);
			Machine.Call(slot).Ecx(player).Add();
			return unchecked((int)Next(slot));
		}

		public int OfferToTarget(uint target, uint owner)
		{
			uint slot = Slot(target, 0x58);
			Machine.Call(slot).Ecx(target).Arg(owner).Add();
			return unchecked((int)Next(slot));
		}

		public float ApplyStrength(uint target, uint argument, float strength)
		{
			uint slot = Slot(target, 0x5C);
			Machine.Call(slot).Ecx(target).Arg(argument).Arg(strength).Add();
			return NextFloat(slot);
		}

		public float ApplyAction(uint target, uint source, uint action, uint parameter, int third, int fourth, int fifth)
		{
			uint slot = Slot(target, 0x60);
			Machine.Call(slot).Ecx(target).Arg(source).Arg(action).Arg(parameter).Arg(third).Arg(fourth).Arg(fifth).Add();
			return NextFloat(slot);
		}

		public void ApplyScaledResult(uint target, uint source, float scaled) =>
			Machine.Call(Slot(target, 0x68)).Ecx(target).Arg(source).Arg(scaled).Add();

		public void TargetSlotC8(uint target, int argument) => Machine.Call(Slot(target, 0xC8)).Ecx(target).Arg(argument).Add();
		public void TargetSlot130(uint target, int argument) => Machine.Call(Slot(target, 0x130)).Ecx(target).Arg(argument).Add();
		public void UpdateHook(uint instance) => Machine.Call(Slot(instance, 0x144)).Ecx(instance).Add();
		public void Slot148(uint instance) => Machine.Call(Slot(instance, 0x148)).Ecx(instance).Add();
		public void PlaySound(uint instance) => Machine.Call(Slot(instance, 0x14C)).Ecx(instance).Add();
		public void SpawnEffectSlot(uint instance) => Machine.Call(Slot(instance, 0x150)).Ecx(instance).Add();
		public void CreateLink(uint instance) => Machine.Call(Slot(instance, 0x154)).Ecx(instance).Add();
		public void EnterIdle(uint instance) => Machine.Call(Slot(instance, 0x160)).Ecx(instance).Add();

		public int GetSoundIndex()
		{
			Machine.Call(0x00807E78).Add();
			return unchecked((int)Next(0x00807E78));
		}

		public void PlayPositionedSound(uint sound, uint position, int first, int second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public uint SpawnEffect(uint position, int kind)
		{
			Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();
			return Next(0x0050B510);
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void DisableFog() => Machine.Call(0x0082DBAC).Add();
		public void RestoreFog() => Machine.Call(0x0082DAB0).Add();
		public void ApplyRenderBlock(uint block) => Machine.Call(0x0082D710).Arg(block).Add();
		public void BindTextures(uint list) => Machine.Call(0x00829CC8).Ecx(list).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		public float Sine(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx(unchecked((uint)angle)).Add();
			return NextFloat(0x0082DCBC);
		}

		public int GetPauseState()
		{
			Machine.Call(0x004F7C84).Add();
			return unchecked((int)Next(0x004F7C84));
		}

		public uint GetDisplaySlot(int slot)
		{
			Machine.Call(0x004D30CC).Arg(slot).Add();
			return Next(0x004D30CC);
		}

		public void ReportStateRecord(uint instance, ushort state, ushort value)
		{
			byte[] record = new byte[4];
			BitConverter.TryWriteBytes(record.AsSpan(0), state);
			BitConverter.TryWriteBytes(record.AsSpan(2), value);
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(record).Add();
		}

		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void TransformColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UpdateBodyCenter(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void ResolvePushOut(uint instance) => Machine.Call(0x007B7E9C).Ecx(instance).Add();
		public void ClearHitBuffer() => Machine.Call(0x007B51C4).Add();
		public void CollectHits(uint instance) => Machine.Call(0x007B6894).Ecx(instance).Add();
		public void ApplyHits(uint instance) => Machine.Call(0x007B798C).Ecx(instance).Add();

		public uint IsEntityLive(uint entity)
		{
			Machine.Call(0x006EA71C).Arg(entity).Add();
			return Next(0x006EA71C);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next(0x0068D5A8);
		}

		public void BroadcastTargetProbe(uint instance, int argument) => Machine.Call(0x006946A8).Arg(instance).Arg(argument).Add();
		public void PlaceLink(uint owner, uint slot) => Machine.Call(0x006945FC).Arg(owner).Arg(slot).Add();

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return NextFloat(0x007A9180);
		}

		public int GetEntityTeam(uint entity)
		{
			Machine.Call(0x007BA980).Ecx(entity).Add();
			return unchecked((int)Next(0x007BA980));
		}

		public int GetTeamMode()
		{
			Machine.Call(0x00687C48).Add();
			return unchecked((int)Next(0x00687C48));
		}

		public uint GetTarget(uint instance)
		{
			Machine.Call(0x00770738).Ecx(instance).Add();
			return Next(0x00770738);
		}

		public void SetTarget(uint instance, uint target) => Machine.Call(0x007706B0).Ecx(instance).Arg(target).Add();

		public uint FindTargetId(uint instance, uint rangeBits, uint second)
		{
			Machine.Call(0x007714CC).Ecx(instance).Arg(rangeBits).Arg(second).Add();
			return Next(0x007714CC);
		}

		public void MarkTarget(uint target, uint ownerId) => Machine.Call(0x0077327C).Ecx(target).Arg(ownerId).Add();
		public void ConstructAttendantBase(uint instance, uint argument) => Machine.Call(0x00770748).Ecx(instance).Arg(argument).Add();
		public void DestroyAttendantBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void ConstructLinkBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void DestroyLinkBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ApplySetData(uint instance, uint argument) => Machine.Call(0x007BA33C).Ecx(instance).Arg(argument).Add();

		public uint GetUnitxtString(int group, int index)
		{
			Machine.Call(0x00792FE8).Arg(group).Arg(index).Add();
			return Next(0x00792FE8);
		}

		public void ReleaseEntityResources(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();
		public void FinishTask(uint instance) => Machine.Call(0x008172AC).Ecx(instance).Add();

		public int ReadModeFlag(uint address)
		{
			Machine.Call(0x006A8EB0).Ecx(address).Add();
			return unchecked((int)Next(0x006A8EB0));
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)Next(0x00807AC0));
		}

		public int GetOperationModeCheck()
		{
			Machine.Call(0x00807D60).Add();
			return unchecked((int)Next(0x00807D60));
		}

		public int GetOperationModeBlock()
		{
			Machine.Call(0x00807DB8).Add();
			return unchecked((int)Next(0x00807DB8));
		}

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetArchiveTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next(0x005B8624);
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next(0x008581C5);
		}

		public void ConstructArchive(uint archive, int kind, uint descriptor, int first, int second, int third) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(kind).Arg(descriptor).Arg(first).Arg(second).Arg(third).Add();

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void DispatchSubcommand(byte[] record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();

		public uint GetPlayerName(uint player)
		{
			Machine.Call(0x006936B4).Ecx(player).Add();
			return Next(0x006936B4);
		}

		public void BeginMessage() => Machine.Call(0x00816D30).Add();
		public void AppendMessageString(uint text) => Machine.Call(0x00816CB8).Arg(text).Add();
		public void ShowMessage(uint buffer, int size) => Machine.Call(0x00718300).Arg(buffer).Arg(size).Add();

		public float LengthSquared(float[] vector)
		{
			Machine.Call(0x0082DEF4).Ecx(LowRangeCall.Stack).Data<float>(vector).Add();
			return NextFloat(0x0082DEF4);
		}

		public void Normalize(float[] vector) => Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data<float>(vector).Add();

		public void SubtractVector(float[] destination, uint source) =>
			Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Edx(source).Data<float>(destination).Data(source, 12).Add();

		public void AddVector(uint destination, float[] source) =>
			Machine.Calls.Add($"0082ebac ecx={destination:x8} edx={LowRangeCall.Stack} +{Convert.ToHexString(Machine.Bytes(destination, 12)).ToLowerInvariant()}" +
				$" +{Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(source)).ToLowerInvariant()}");
	}

	private static void ReplayAttendant(string name, int count) =>
		LowRangeVector.Replay(name, count, m => DispatchAttendant(m, new AttendantTestHost(m)));

	private static void AssertFloat(LowRangeVector m, float actual) =>
		Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(actual));

	private static void DispatchAttendant(LowRangeVector m, AttendantTestHost host)
	{
		uint o = m.Ecx;
		switch (m.Entry)
		{
			case 0x0062DFCC: AttendantBaseObject.PlayAmbientSound(o, m, host); break;
			case 0x0062DFF0: AttendantBaseObject.SpawnPuffEffect(o, m, host); break;
			case 0x0062E014: AttendantBaseObject.Draw(o, m, host); break;
			case 0x0062E0A8: AttendantBaseObject.DrawBody(o, m, host); break;
			case 0x0062E0C0: AttendantBaseObject.DrawGlow(o, m, host); break;
			case 0x0062E0DC: AttendantBaseObject.Update(o, m, host); break;
			case 0x0062E3E0: AttendantBaseObject.PlaceAtTarget(o, m, host); break;
			case 0x0062E404: AttendantBaseObject.StepHover(o, m, host); break;
			case 0x0062E478: AttendantBaseObject.FollowTarget(o, m, host); break;
			case 0x0062E590: Assert.Equal(m.Eax, AttendantBaseObject.AcquireTarget(o, m, host)); break;
			case 0x0062E5D4: AttendantBaseObject.ReportStateRecord(o, m, host); break;
			case 0x0062E634: AttendantBaseObject.EnterIdle(o, m, host); break;
			case 0x0062E674: Assert.Equal(unchecked((int)m.Eax), AttendantBaseObject.IsValidCandidate(o, m.Arg(0), m, host)); break;
			case 0x0062E7F0: Assert.Equal(unchecked((int)m.Eax), AttendantBaseObject.IsValidCandidateWide(o, m.Arg(0), m, host)); break;
			case 0x0062E6F0: AssertFloat(m, AttendantBaseObject.ReactToAction(o, m.Arg(0), m.IntArg(1), m, host)); break;
			case 0x0062E77C: AssertFloat(m, AttendantBaseObject.ReactToPlayer(o, m.Arg(0), m, host)); break;
			case 0x0062E86C: AssertFloat(m, AttendantBaseObject.ReportHit(o, m, host)); break;
			case 0x0062E8EC: AttendantBaseObject.HandleStateRecord(o, m.Arg(0), m.IntArg(1), m, host); break;
			case 0x0062E9E0: AttendantBaseObject.SpawnDeathEffects(o, m, host); break;
			case 0x0062EA0C: AttendantBaseObject.ReleaseArchive(m, host); break;
			case 0x0062EA2C: Assert.Equal(m.Eax, AttendantBaseObject.GetName(host)); break;
			case 0x0062EA3C: AttendantBaseObject.ApplySpawnData(o, m.Arg(0), m, host); break;
			case 0x0062EBF4: AttendantBaseObject.InitializeConstants(m); break;
			case 0x0062ED74: Assert.Equal(m.Eax, AttendantBaseObject.Construct(o, m.Arg(0), m, host)); break;
			case 0x0062EE7C: AttendantBaseObject.Destroy(o, m, host); break;
			case 0x00630128: AttendantBaseObject.CreateLink(o, m, host); break;
			case 0x0062EA74: AttendantLinkObject.Update(o, m, host); break;
			case 0x0062EB40: AttendantLinkObject.Draw(o, m, host); break;
			case 0x0062EE14: Assert.Equal(m.Eax, AttendantLinkObject.Construct(o, m.Arg(0), unchecked((ushort)m.Arg(1)), m, host)); break;
			case 0x0062EECC: AttendantLinkObject.Destroy(o, m, host); break;
			case 0x0062EF1C: AttendantTrackedLinkObject.Update(o, m, host); break;
			case 0x0062F050: AttendantTrackedLinkObject.Destroy(o, m, host); break;
			case 0x0062F0A0: Assert.Equal(m.Eax, AttendantTrackedLinkObject.Construct(o, m.Arg(0), unchecked((ushort)m.Arg(1)), unchecked((ushort)m.Arg(2)), m, host)); break;
			case 0x0062F0D8: AttendantFollowerObject.CreateLink(o, m, host); break;
			case 0x0062F1A0: Assert.Equal(m.Eax, AttendantFollowerObject.Announce(o, m.Arg(0), m, host)); break;
			case 0x0062F214: Assert.Equal(m.Eax, AttendantFollowerObject.GetOwnerName(o, m, host)); break;
			case 0x0062F238: AssertFloat(m, AttendantFollowerObject.ReactToHit(o, m.Arg(0), m, host)); break;
			case 0x0062F2A4: Assert.Equal(unchecked((int)m.Eax), AttendantFollowerObject.IsNotTargetWide(o, m.Arg(0), host)); break;
			case 0x0062F2BC: Assert.Equal(unchecked((int)m.Eax), AttendantFollowerObject.IsNotTarget(o, m.Arg(0), host)); break;
			case 0x0062F2D4: AttendantFollowerObject.ApplyCommand(m.Arg(0), m, host); break;
			case 0x0062F3B8: AttendantFollowerObject.SendStateCommand(o, unchecked((ushort)m.Arg(0)), m, host); break;
			case 0x0062F400: AttendantFollowerObject.Update(o, m, host); break;
			case 0x0062F7E4: AttendantFollowerObject.ReleaseAll(m); break;
			case 0x0062F830: Assert.Equal(m.Eax, AttendantFollowerObject.Create(m.Arg(0), unchecked((short)m.Arg(1)), unchecked((short)m.Arg(2)), m, host)); break;
			case 0x0062F950: AttendantFollowerObject.Destroy(o, m, host); break;
			case 0x0062F9B8: Assert.Equal(m.Eax, AttendantFollowerObject.Construct(o, m.Arg(0), m.IntArg(1), unchecked((ushort)m.Arg(2)), m, host)); break;
			case 0x0062FDF8: Assert.Equal(m.Eax, AttendantFollowerObject.FindTarget(o, m, host)); break;
			case 0x0062FFD0: AttendantFollowerObject.SpawnEffects(o, m, host); break;
			case 0x00630054: AttendantFollowerObject.EnterActive(o, m, host); break;
			case 0x0063007C: AttendantFollowerObject.EnterIdle(o, m, host); break;
			case 0x006300A4: Assert.Equal(m.Eax, AttendantFollowerObject.LoadArchive(m, host)); break;
			default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
		}
	}

	[Fact]
	public void AttendantBase_MatchesUnicornGolden() => ReplayAttendant("0062DFCC_attendant_base.json", 54);

	[Fact]
	public void AttendantUpdate_MatchesUnicornGolden() => ReplayAttendant("0062E0DC_attendant_update.json", 31);

	[Fact]
	public void AttendantReactions_MatchesUnicornGolden() => ReplayAttendant("0062E6F0_attendant_reactions.json", 46);

	[Fact]
	public void AttendantLinks_MatchesUnicornGolden() => ReplayAttendant("0062EA74_attendant_links.json", 30);

	[Fact]
	public void AttendantFollower_MatchesUnicornGolden() => ReplayAttendant("0062F1A0_attendant_follower.json", 57);

	[Fact]
	public void AttendantFollowerMore_MatchesUnicornGolden() => ReplayAttendant("0062F0D8_attendant_follower_2.json", 39);

	[Fact]
	public void AttendantFollowerUpdate_MatchesUnicornGolden() => ReplayAttendant("0062F400_attendant_follower_update.json", 34);

	[Fact]
	public void AttendantFollowerUpdateMore_MatchesUnicornGolden() => ReplayAttendant("0062F400_attendant_follower_update_2.json", 15);

	[Fact]
	public void AttendantFollowerConstruct_MatchesUnicornGolden() => ReplayAttendant("0062F830_attendant_follower_construct.json", 34);

	[Fact]
	public void AttendantFollowerConstructMore_MatchesUnicornGolden() => ReplayAttendant("0062F830_attendant_follower_construct_2.json", 13);
}
