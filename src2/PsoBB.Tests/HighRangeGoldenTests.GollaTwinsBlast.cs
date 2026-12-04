using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class GollaTwinsBlastTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IGollaTwinsBlastHost
	{
		private readonly ReplayedValues _values = new(machine);

		public uint NextAllocation() => _values.Next("allocation");

		private static string Hex(ReadOnlySpan<uint> words) =>
			Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(words)).ToLowerInvariant();

		public uint GetEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("entity");
		}

		public void ConstructDebris(uint instance, ReadOnlySpan<uint> record, uint owner, uint entityId) =>
			Machine.Call(0x0067D8F0).Ecx(instance).Arg(LowRangeCall.Stack).Arg(owner).Arg(entityId).Data(record).Add();

		public void SubtractFromLocal(Span<uint> destination, uint source) =>
			Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Edx(source).Data<uint>(destination).Data(source, 12).Add();

		public void NormalizeLocalVector(Span<uint> vector) => Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data<uint>(vector).Add();

		public void PushMatrixCopy(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();

		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformDirection(uint matrix, ReadOnlySpan<uint> direction, Span<uint> result)
		{
			Machine.Calls.Add($"0082eab8 ecx={matrix:x8} edx={LowRangeCall.Stack} {LowRangeCall.Stack} +{Hex(direction)}");
			for (int index = 0; index < 3; index++)
				result[index] = _values.Next("transformed");
		}

		public void PopMatrices(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();

		public void AddLocalToLocal(Span<uint> destination, ReadOnlySpan<uint> source) =>
			Machine.Calls.Add($"0082ebac ecx={LowRangeCall.Stack} edx={LowRangeCall.Stack} +{Hex(destination)} +{Hex(source)}");

		public void AddLocalToMemory(uint destination, ReadOnlySpan<uint> source) =>
			Machine.Calls.Add($"0082ebac ecx={destination:x8} edx={LowRangeCall.Stack} +{Convert.ToHexString(Machine.Bytes(destination, 12)).ToLowerInvariant()} +{Hex(source)}");

		public void AddMemoryToMemory(uint destination, uint source) =>
			Machine.Call(0x0082EBAC).Ecx(destination).Edx(source).Data(destination, 12).Data(source, 12).Add();

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)_values.Next("rand"));
		}

		public void ShiftModelTexture(uint model, int first, int second) => Machine.Call(0x0052DDAC).Ecx(model).Arg(first).Arg(second).Add();

		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void TranslateByVector(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();

		public void TranslateMatrixBy(uint matrix, uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z).Add();

		public void PrepareBlastDraw(uint instance) => Machine.Call(0x0067D5E0).Ecx(instance).Add();

		public void FinishBlastDraw(uint instance) => Machine.Call(0x0067CCC8).Ecx(instance).Add();

		public void BeginPosedDraw() => Machine.Call(0x0082FA9C).Add();

		public void EndPosedDraw() => Machine.Call(0x0082FAAC).Add();

		public void SetDepthRange(uint first, uint second) => Machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();

		public void ApplyColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();

		public void DrawPosedBlast(uint instance) => Machine.Call(0x007AA668).Ecx(instance).Add();

		public void ConstructModelInstance(uint instance, uint model, uint flag) => Machine.Call(0x0052D584).Ecx(instance).Arg(model).Arg(flag).Add();

		public void DeleteModelInstance(uint instance, int flags) => Machine.Call(0x0044BBAC).Ecx(instance).Arg(flags).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("new");
		}

		public uint StartEffect(uint position, int kind)
		{
			Machine.Call(0x00509590).Arg(position).Arg(kind).Data(position, 12).Add();
			return _values.Next("effect");
		}

		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();

		public void MoveEffect(uint effect, uint position) => Machine.Call(0x00508DB8).Ecx(effect).Arg(position).Data(position, 12).Add();

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();

		public void DestroyEntityBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();

		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();

		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void ConstructAura(uint instance, uint owner, int blastType, ReadOnlySpan<uint> position, int duration) =>
			Machine.Call(0x0068327C).Ecx(instance).Arg(owner).Arg(blastType).Arg(LowRangeCall.Stack).Arg(duration).Data(position).Add();

		public void StartCutscene(uint instance, uint clip) => Machine.Call(0x0067C75C).Ecx(instance).Arg(clip).Add();

		public void SpawnEmitters(uint instance, uint blastType) => Machine.Call(0x0067D660).Ecx(instance).Arg(blastType).Add();

		public void AddSecondaryMarker(uint entityId, uint targetType, uint tag, uint allowDuplicate) =>
			Machine.Call(0x0067D488).Arg(entityId).Arg(targetType).Arg(tag).Arg(allowDuplicate).Add();

		public void StepBlastFirst(uint instance) => Machine.Call(0x0067C7D8).Ecx(instance).Add();

		public void AdvanceAnimation(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();

		public void StepBlastLast(uint instance) => Machine.Call(0x0067CC34).Ecx(instance).Add();

		public void PlayEntitySound(uint sound, uint instance, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(first).Arg(second).Add();

		public void ReleaseBlastTargets(uint instance) => Machine.Call(0x0067CB70).Ecx(instance).Add();

		public void FreeBlastTrack(uint instance) => Machine.Call(0x0067CC20).Ecx(instance).Add();

		public void DestroyBlastBase(uint instance) => Machine.Call(0x0067C61C).Ecx(instance).Add();
	}

	[Fact]
	public void GollaBlastDebrisSpawn_MatchUnicornGolden() =>
		LowRangeVector.Replay("00681D18_golla_blast_debris.json", 13, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x00681D18: GollaBlastBody.SpawnDebris(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GollaBlastBodyDrawAndSetup_MatchUnicornGolden() =>
		LowRangeVector.Replay("00681F70_golla_blast_draw.json", 10, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00681F70: GollaBlastBody.Draw(m.Ecx, m, host); break;
				case 0x006820A4: GollaBlastBody.InitializeTuning(m); break;
				case 0x006824C8: GollaBlastTrail.InitializeTuning(m); break;
				case 0x00682C28: TwinsBlastBody.InitializeTuning(m); break;
				case 0x006820C4: Assert.Equal(m.Eax, GollaBlastBody.LoadModel(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GollaBlastTrailDestroy_MatchUnicornGolden() =>
		LowRangeVector.Replay("00682148_golla_trail_destroy.json", 10, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00682148: GollaBlastTrail.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068216C: GollaBlastTrail.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GollaBlastTrailConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("006821F8_golla_trail_construct.json", 6, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x006821F8: Assert.Equal(m.Eax, GollaBlastTrail.Construct(m.Ecx, m.Arg(0), m.Arg(1), unchecked((ushort)m.Arg(2)), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GollaBlastTrailUpdate_MatchUnicornGolden() =>
		LowRangeVector.Replay("00682320_golla_trail_update.json", 13, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00682320: GollaBlastTrail.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TwinsBlastLifecycle_MatchUnicornGolden() =>
		LowRangeVector.Replay("006824E8_twins_blast_lifecycle.json", 11, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x006824E8: TwinsBlastBody.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0068250C: TwinsBlastBody.Destroy(m.Ecx, m, host); break;
				case 0x00682574: TwinsBlastBody.ReleaseModel(m, host); break;
				case 0x00682C48: Assert.Equal(m.Eax, TwinsBlastBody.LoadModel(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TwinsBlastUpdate_MatchUnicornGolden() =>
		LowRangeVector.Replay("00682894_twins_blast_update.json", 26, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			host.Allocated = host.NextAllocation();
			switch (m.Entry)
			{
				case 0x00682894: TwinsBlastBody.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TwinsBlastDraw_MatchUnicornGolden() =>
		LowRangeVector.Replay("00682AE8_twins_blast_draw.json", 5, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00682AE8: TwinsBlastBody.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TwinsBlastColliderDestroy_MatchUnicornGolden() =>
		LowRangeVector.Replay("00682CD4_twins_collider_destroy.json", 7, m =>
		{
			var host = new GollaTwinsBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x00682CD4: TwinsBlastColliderObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00682CF8: TwinsBlastColliderObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
