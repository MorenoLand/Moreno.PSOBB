using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PhotonBlastNativeTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPhotonBlastNativeHost
	{
		private readonly ReplayedValues _values = new(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public void ConstructFieldEntityBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void ConstructBlastTaskBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void DestroyBlastTaskBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();

		public uint FindEntity(uint entityId)
		{
			Machine.Call(0x007B4D18).Arg(entityId).Add();
			return _values.Next("ret007B4D18");
		}

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliderCenters(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void AddVector(Span<float> target, uint addend) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Edx(addend).Data((ReadOnlySpan<float>)target).Data(addend, 12).Add();

		public uint TestMovement(uint instance, ReadOnlySpan<float> position)
		{
			Machine.Call(0x00771E14).Ecx(instance).Arg(LowRangeCall.Stack).Data(position).Add();
			return _values.Next("ret00771E14");
		}

		public void ClearHitBuffer() => Machine.Call(0x007B51C4).Add();
		public void ResolveCollisions(uint instance) => Machine.Call(0x007B8980).Ecx(instance).Add();
		public void MarkTarget(uint entityId, uint kind, uint value) => Machine.Call(0x0067D488).Arg(entityId).Arg(kind).Arg(value).Arg(0u).Add();
		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();
		public void SpawnEffectAt(ReadOnlySpan<float> position, int kind) => Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(kind).Data(position).Add();
		public void PlaySound(uint sound) => Machine.Call(0x00814298).Arg(sound).Arg(0u).Arg(0u).Arg(0u).Add();
		public void PlayEntitySound(uint sound, uint instance) => Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(0u).Arg(0u).Arg(0u).Add();

		public void ConstructAuraTask(uint task, uint parent, uint kind, ReadOnlySpan<float> position, uint duration, uint fadeStep) =>
			Machine.Call(0x00683398).Ecx(task).Arg(parent).Arg(kind).Arg(LowRangeCall.Stack).Arg(duration).Arg(fadeStep).Data(position).Add();

		public void RestartBlast(uint instance, uint phase) => Machine.Call(0x0067C75C).Ecx(instance).Arg(phase).Add();
		public void StartBlastSequence(uint instance, uint sequence) => Machine.Call(0x0067D660).Ecx(instance).Arg(sequence).Add();
		public void StepBlastState(uint instance) => Machine.Call(0x0067C7D8).Ecx(instance).Add();
		public void AdvanceAnimation(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();
		public void StepBlastEmitters(uint instance) => Machine.Call(0x0067CC34).Ecx(instance).Add();
		public void ReleaseBlastEmitters(uint instance) => Machine.Call(0x0067CC20).Ecx(instance).Add();
		public void DestroyBlastSubObject(uint instance) => Machine.Call(0x0067C61C).Ecx(instance).Add();
		public void CallVirtualSlot(uint instance, uint function) => Machine.Call(function).Ecx(instance).Add();
		public void DeleteAsset(uint asset, uint flags) => Machine.Call(0x0044BBAC).Ecx(asset).Arg(flags).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void TranslateMatrixBy(uint x, uint y, uint z) => Machine.Call(0x00830B74).Ecx(0u).Arg(x).Arg(y).Arg(z).Add();
		public void RotateMatrixY(uint angle) => Machine.Call(0x0082D8BC).Ecx(0u).Edx(angle).Add();
		public void ScaleMatrix(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void BeginBlendPass() => Machine.Call(0x0082FA9C).Add();
		public void EndBlendPass() => Machine.Call(0x0082FAAC).Add();
		public void SetColor(uint color) => Machine.Call(0x0082D710).Arg(color).Data(color, 16).Add();
		public void DrawBlendedModel(uint model, uint textureBlock, uint time) => Machine.Call(0x0083046C).Arg(model).Arg(textureBlock).Arg(time).Add();
		public void SelectRenderMode(uint mode) => Machine.Call(0x00830B08).Arg(mode).Add();
		public void SetRenderStatePair(uint first, uint second) => Machine.Call(0x0082D6FC).Arg(first).Arg(second).Add();
		public void DrawBlastEffects(uint instance) => Machine.Call(0x0067D5E0).Ecx(instance).Add();
		public void DrawBody(uint instance) => Machine.Call(0x007AA668).Ecx(instance).Add();
		public void FinishBlastDraw(uint instance) => Machine.Call(0x0067CCC8).Ecx(instance).Add();
	}

	[Fact]
	public void PhotonBlastTwinsShot_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00682D60_photon_blast_twins_shot.json", 80, m =>
		{
			var host = new PhotonBlastNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x00682D60: Assert.Equal(m.Eax, PhotonBlastTwinsShotObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), unchecked((ushort)m.Arg(2)), m, host)); break;
				case 0x00682EC0: PhotonBlastTwinsShotObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PhotonBlastAuraTask_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0068306C_photon_blast_aura_task.json", 182, m =>
		{
			var host = new PhotonBlastNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x0068306C: BlastRenderTasks.DeleteAuraTask(m.Ecx, m.Arg(0), m, host); break;
				case 0x00683090: BlastRenderTasks.DestroyAuraTask(m.Ecx, m, host); break;
				case 0x006830E0: Assert.Equal(m.Eax, BlastRenderTasks.ConstructAuraTaskAtEntity(m.Ecx, m.Arg(0), m.Arg(1), unchecked((ushort)m.Arg(2)), m, host)); break;
				case 0x006834B4: BlastRenderTasks.StepAuraTask(m.Ecx, m); break;
				case 0x0068363C: BlastRenderTasks.DrawAuraTask(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PhotonBlastMyllaObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006837C0_photon_blast_mylla_object.json", 146, m =>
		{
			var host = new PhotonBlastNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x006837C0: PhotonBlastMyllaObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006837E4: PhotonBlastMyllaObject.Destroy(m.Ecx, m, host); break;
				case 0x00683BFC: PhotonBlastMyllaObject.Update(m.Ecx, m, host); break;
				case 0x00683F58: PhotonBlastMyllaObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});

	[Fact]
	public void PhotonBlastPillaObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00684090_photon_blast_pilla_object.json", 10, m =>
		{
			var host = new PhotonBlastNativeTestHost(m);
			switch (m.Entry)
			{
				case 0x00684090: PhotonBlastPillaObject.InitializeTuning(m); break;
				case 0x006840B0: PhotonBlastPillaObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006840D4: PhotonBlastPillaObject.Destroy(m.Ecx, m, host); break;
				case 0x0068414C: PhotonBlastPillaObject.ReleaseAsset(m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
