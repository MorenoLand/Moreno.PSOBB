using System;
using System.Runtime.InteropServices;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PhotonBlastTailTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPhotonBlastTailHost
	{
		private readonly ReplayedValues _values = new(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public uint FindFieldEntity(uint slot)
		{
			Machine.Call(0x007B4D18).Arg(slot).Add();
			return _values.Next("ret007B4D18");
		}

		public void ConstructAuraTask(uint instance, uint owner, uint kind, ReadOnlySpan<uint> position, uint duration, uint fadeStep) =>
			Machine.Call(0x00683398).Ecx(instance).Arg(owner).Arg(kind).Arg(LowRangeCall.Stack).Arg(duration).Arg(fadeStep).Data(MemoryMarshal.AsBytes(position)).Add();

		public void ConstructShockwaveTask(uint instance, ReadOnlySpan<uint> record, uint owner, uint slot) =>
			Machine.Call(0x006821F8).Ecx(instance).Arg(LowRangeCall.Stack).Arg(owner).Arg(slot).Data(MemoryMarshal.AsBytes(record)).Add();

		public void StepBlastSubObject(uint instance) => Machine.Call(0x0067C7D8).Ecx(instance).Add();
		public void AdvanceAnimation(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();
		public void RefreshBlastSubObject(uint instance) => Machine.Call(0x0067CC34).Ecx(instance).Add();
		public void SetCutsceneMode(uint instance, uint mode) => Machine.Call(0x0067C75C).Ecx(instance).Arg(mode).Add();
		public void SpawnEmitters(uint instance, uint kind) => Machine.Call(0x0067D660).Ecx(instance).Arg(kind).Add();
		public void ClearHitBuffer() => Machine.Call(0x007B51C4).Add();
		public void RunColliderPass(uint instance) => Machine.Call(0x007B8980).Ecx(instance).Add();
		public void RegisterTargetMarker(uint first, uint second, uint third, uint fourth) => Machine.Call(0x0067D488).Arg(first).Arg(second).Arg(third).Arg(fourth).Add();
		public void PlaySound(uint sound, uint source, uint first, uint second, uint third) => Machine.Call(0x008144B0).Arg(sound).Arg(source).Arg(first).Arg(second).Arg(third).Add();

		public void AddVector(Span<float> vector, uint addend) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Edx(addend).Data(MemoryMarshal.AsBytes(vector)).Data(addend, 12).Add();

		public void SelectArchiveEntry(uint archive, int entry) => Machine.Call(0x0052DDAC).Ecx(archive).Arg(entry).Arg(0u).Add();
		public void ConstructArchiveObject(uint instance, uint handle) => Machine.Call(0x0052D584).Ecx(instance).Arg(handle).Arg(0u).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrixBy(uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E1E8).Arg(model).Add();
		public void BeginBlendPass() => Machine.Call(0x0082FA9C).Add();
		public void EndBlendPass() => Machine.Call(0x0082FAAC).Add();
		public void SetRenderStage(uint value) => Machine.Call(0x00830B08).Arg(value).Add();
		public void SetBlendFactors(uint first, uint second) => Machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();
		public void SetBlendColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void PrepareBodyDraw(uint instance) => Machine.Call(0x0067D5E0).Ecx(instance).Add();
		public void DrawBody(uint instance) => Machine.Call(0x007AA668).Ecx(instance).Add();
		public void RestoreBodyState(uint instance) => Machine.Call(0x0067CCC8).Ecx(instance).Add();
		public void DestroyFieldEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void FreeTrailBuffer(uint instance) => Machine.Call(0x0067CC20).Ecx(instance).Add();
		public void DestroyBlastSubObject(uint instance) => Machine.Call(0x0067C61C).Ecx(instance).Add();
		public void DestroyTailMember(uint member) => Machine.Call(0x006A91EC).Ecx(member).Add();
		public void DestroyListMember(uint member) => Machine.Call(0x006A37B0).Ecx(member).Add();
		public void DestroyEmptyMember(uint member) => Machine.Call(0x0061CDB0).Ecx(member).Add();
		public void DestroyFieldObjectBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void DestroyElementArray(uint array, uint size, uint count, uint destructor) => Machine.Call(0x008586D6).Arg(array).Arg(size).Arg(count).Arg(destructor).Add();
		public void ReleaseBlastResources(uint instance) => Machine.Call(0x0048C9FC).Arg(instance).Add();
		public void ReleaseBlastRenderResources(uint instance) => Machine.Call(0x004E6F8C).Arg(instance).Add();
		public void ClearColliderWords(uint instance) => Machine.Call(0x007B9DE0).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _values.Next($"ret{function:X8}");
		}

		public uint StepFadeDown(uint member, uint amount)
		{
			Machine.Call(0x006A7EE0).Ecx(member).Arg(amount).Add();
			return _values.Next("ret006A7EE0");
		}

		public uint StepFadeUp(uint member, uint amount)
		{
			Machine.Call(0x006A7F88).Ecx(member).Arg(amount).Add();
			return _values.Next("ret006A7F88");
		}

		public void SendEntityMessage(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
	}

	[Fact]
	public void PillaBlastTaskObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00684494_pilla_blast_task.json", 73, m =>
		{
			var host = new PhotonBlastTailTestHost(m);
			switch (m.Entry)
			{
				case 0x00684494: PillaBlastTaskObject.Update(m.Ecx, m, host); break;
				case 0x00684748: PillaBlastTaskObject.SpawnShockwave(m.Ecx, m, host); break;
				case 0x00684854: PillaBlastTaskObject.Draw(m.Ecx, m, host); break;
				case 0x00684990: PillaBlastTaskObject.InitializeTuning(m); break;
				case 0x006849B0: PillaBlastTaskObject.LoadArchive(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void RingBlastTaskObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00684A3C_ring_blast_task.json", 31, m =>
		{
			var host = new PhotonBlastTailTestHost(m);
			switch (m.Entry)
			{
				case 0x00684A3C: RingBlastTaskObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00684A60: RingBlastTaskObject.Destroy(m.Ecx, m, host); break;
				case 0x00684BA4: RingBlastTaskObject.Spin(m.Ecx, m); break;
				case 0x00684BB0: RingBlastTaskObject.Draw(m.Ecx, m, host); break;
				case 0x00684C64: RingBlastTaskObject.InitializeTuning(m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void CompanionBlastTaskObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00684C84_youlla_companion_task.json", 71, m =>
		{
			var host = new PhotonBlastTailTestHost(m);
			switch (m.Entry)
			{
				case 0x00684C84: CompanionBlastTaskObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00684CA8: CompanionBlastTaskObject.Destroy(m.Ecx, m, host); break;
				case 0x00684D04: CompanionBlastTaskObject.ClearGlobal(m); break;
				case 0x00684EA4: CompanionBlastTaskObject.Update(m.Ecx, m, host); break;
				case 0x00684FB4: CompanionBlastTaskObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void CompositeBlastTaskObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006850E8_composite_blast_task.json", 54, m =>
		{
			var host = new PhotonBlastTailTestHost(m);
			switch (m.Entry)
			{
				case 0x006850E8: CompositeBlastTaskObject.DeletingDestroyEntryArray(m.Ecx, m.Arg(0), host); break;
				case 0x00685150: CompositeBlastTaskObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00685174: CompositeBlastTaskObject.Destroy(m.Ecx, m, host); break;
				case 0x006852F0: CompositeBlastTaskObject.StoreFirstMemberVtable(m.Ecx, m); break;
				case 0x006852F8: CompositeBlastTaskObject.StoreThirdMemberVtable(m.Ecx, m); break;
				case 0x00685300: CompositeBlastTaskObject.DeleteLinkedPart(m.Ecx, m, host); break;
				case 0x00685314: CompositeBlastTaskObject.ReleaseResources(m.Ecx, host); break;
				case 0x00685328: CompositeBlastTaskObject.ReleaseSecondHeldTask(m.Ecx, m); break;
				case 0x0068534C: CompositeBlastTaskObject.ReleaseFirstHeldTask(m.Ecx, m); break;
				case 0x00685370: CompositeBlastTaskObject.UnregisterEntity(m.Ecx, m, host); break;
				case 0x00685394: CompositeBlastTaskObject.StoreFourthMemberVtable(m.Ecx, m); break;
				case 0x0068539C: CompositeBlastTaskObject.DeletingDestroyFirstMember(m.Ecx, m.Arg(0), m, host); break;
				case 0x006853B8: CompositeBlastTaskObject.DeletingDestroySecondMember(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068541C: CompositeBlastTaskObject.DeletingDestroyThirdMember(m.Ecx, m.Arg(0), m, host); break;
				case 0x00685438: CompositeBlastTaskObject.DeletingDestroyFourthMember(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PhotonBlastTailThunks_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00685454_blast_tail_thunks.json", 31, m =>
		{
			var host = new PhotonBlastTailTestHost(m);
			switch (m.Entry)
			{
				case 0x00685454: Assert.Equal(m.Eax, PhotonBlastTailThunks.ForwardThroughSlot(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00685468: Assert.Equal(m.Eax, PhotonBlastTailThunks.StepFadeDownThunk(m.Ecx, m.Arg(0), host)); break;
				case 0x0068547C: Assert.Equal(m.Eax, PhotonBlastTailThunks.StepFadeUpThunk(m.Ecx, m.Arg(0), host)); break;
				case 0x00685490: Assert.Equal(m.Eax, PhotonBlastTailThunks.ClearFlagBit14(m.Arg(0), m)); break;
				case 0x006854A8: PhotonBlastTailThunks.SendPositionMessage(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
