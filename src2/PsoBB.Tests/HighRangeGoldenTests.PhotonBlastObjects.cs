using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PhotonBlastObjectTestHost : RecordingObjectHost, IPhotonBlastObjectHost
	{
		private readonly ReplayedValues _values;

		public PhotonBlastObjectTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
		}

		public new uint Allocate(int size)
		{
			Log(Machine.Call(0x005CABA4).Arg(size), 0x005CABA4);
			return _values.Next("ret005CABA4");
		}

		public uint New(int size)
		{
			Log(Machine.Call(0x008581C5).Arg(size), 0x008581C5);
			return _values.Next("ret008581C5");
		}

		public uint FindEntity(uint index)
		{
			Log(Machine.Call(0x007B4D18).Arg(index), 0x007B4D18);
			return _values.Next("ret007B4D18");
		}

		public void UnregisterEntity(uint instance) => Log(Machine.Call(0x007B4E84).Arg(instance), 0x007B4E84);
		public void ReleaseColliders(uint instance) => Log(Machine.Call(0x007B9C8C).Ecx(instance), 0x007B9C8C);
		public void RunTeardownSlot(uint function, uint instance) => Log(Machine.Call(function).Ecx(instance), function);
		public void ReleaseLinkedEffects(uint instance) => Log(Machine.Call(0x0067CC20).Ecx(instance), 0x0067CC20);
		public void DestroyBlastBase(uint instance) => Log(Machine.Call(0x0067C61C).Ecx(instance), 0x0067C61C);
		public void DeleteModelInstance(uint instance, uint flags) => Log(Machine.Call(0x0044BBAC).Ecx(instance).Arg(flags), 0x0044BBAC);
		public void ConstructModelInstance(uint instance, uint model, uint mode) => Log(Machine.Call(0x0052D584).Ecx(instance).Arg(model).Arg(mode), 0x0052D584);
		public void ShiftTextureOffsets(uint model, int first, int second) => Log(Machine.Call(0x0052DDAC).Ecx(model).Arg(first).Arg(second), 0x0052DDAC);
		public void PushMatrixFrom(uint matrix) => Log(Machine.Call(0x0082D990).Ecx(matrix), 0x0082D990);
		public void RotateMatrixY(uint matrix, uint angle) => Log(Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle), 0x0082D8BC);

		public void TransformDirection(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination)
		{
			Log(Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source), 0x0082EAB8);
			uint[] transformed = Machine.Vector.GetProperty("transformed").EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			transformed.CopyTo(destination);
		}

		public void PopMatrices(uint count) => Log(Machine.Call(0x0082EB80).Ecx(count), 0x0082EB80);

		public void ConstructTrailEffect(uint effect, ReadOnlySpan<uint> record, uint owner, uint slot) =>
			Log(Machine.Call(0x00682D60).Ecx(effect).Arg(LowRangeCall.Stack).Arg(owner).Arg(slot).Data(record), 0x00682D60);

		public void BeginOverlay() => Log(Machine.Call(0x0082DBAC), 0x0082DBAC);
		public void BindTextures(uint list) => Log(Machine.Call(0x00829CC8).Ecx(list), 0x00829CC8);
		public void PushMatrix() => Log(Machine.Call(0x0082D7B0), 0x0082D7B0);
		public void PopMatrix() => Log(Machine.Call(0x0082DA80), 0x0082DA80);
		public void TranslateMatrix(uint matrix, uint x, uint y, uint z) => Log(Machine.Call(0x00830B74).Ecx(matrix).Arg(x).Arg(y).Arg(z), 0x00830B74);
		public void PrepareDrawState(uint instance) => Log(Machine.Call(0x0067D5E0).Ecx(instance), 0x0067D5E0);
		public void SetDrawOptionBit() => Log(Machine.Call(0x0082FA9C), 0x0082FA9C);
		public void SetDepthRange(int first, int second) => Log(Machine.Call(0x0082D6FC).Arg(first).Arg(second), 0x0082D6FC);
		public void SetColorFromRecord(uint color) => Log(Machine.Call(0x0082D710).Arg(color).Data(color, 16), 0x0082D710);
		public void DrawBody(uint instance) => Log(Machine.Call(0x007AA668).Ecx(instance), 0x007AA668);
		public void ClearDrawOptionBit() => Log(Machine.Call(0x0082FAAC), 0x0082FAAC);
		public void FinishDraw(uint instance) => Log(Machine.Call(0x0067CCC8).Ecx(instance), 0x0067CCC8);
		public void EndOverlay() => Log(Machine.Call(0x0082DAB0), 0x0082DAB0);
		public void UpdateBlastState(uint instance) => Log(Machine.Call(0x0067C7D8).Ecx(instance), 0x0067C7D8);
		public void AdvanceAnimation(uint instance) => Log(Machine.Call(0x007AA094).Ecx(instance), 0x007AA094);
		public void UpdateBlastTargets(uint instance) => Log(Machine.Call(0x0067CC34).Ecx(instance), 0x0067CC34);
		public void StartBlastPhase(uint instance, int phase) => Log(Machine.Call(0x0067C75C).Ecx(instance).Arg(phase), 0x0067C75C);
		public void RunBlastStep(uint instance, int step) => Log(Machine.Call(0x0067D660).Ecx(instance).Arg(step), 0x0067D660);
		public void ClearHitBuffer() => Log(Machine.Call(0x007B51C4), 0x007B51C4);
		public void RunColliderPass(uint instance) => Log(Machine.Call(0x007B8980).Ecx(instance), 0x007B8980);
		public void MarkTarget(uint targetId, uint second, uint value, uint fourth) => Log(Machine.Call(0x0067D488).Arg(targetId).Arg(second).Arg(value).Arg(fourth), 0x0067D488);
		public void RaiseEvent(uint code, uint instance) => Log(Machine.Call(0x008144B0).Arg(code).Arg(instance).Arg(0u).Arg(0u).Arg(0u), 0x008144B0);
		public void PlayEffectAtLocal(ReadOnlySpan<uint> position, uint effect) => Log(Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(effect).Data(position), 0x0050B510);
		public void PlayEffectAt(uint position, uint effect) => Log(Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12), 0x0050B510);

		public void ConstructPulseEffect(uint effect, uint owner, uint mode, ReadOnlySpan<uint> position, uint lifetime) =>
			Log(Machine.Call(0x0068327C).Ecx(effect).Arg(owner).Arg(mode).Arg(LowRangeCall.Stack).Arg(lifetime).Data(position), 0x0068327C);

		public void ConstructRingEffect(uint effect, uint owner, uint mode, ReadOnlySpan<uint> position, uint lifetime, uint scale) =>
			Log(Machine.Call(0x00683398).Ecx(effect).Arg(owner).Arg(mode).Arg(LowRangeCall.Stack).Arg(lifetime).Arg(scale).Data(position), 0x00683398);

		public void RunPeriodicAction(uint instance) => Log(Machine.Call(0x00681D18).Ecx(instance), 0x00681D18);

		/// <summary>Adds the call, then replays the dwords the stub wrote into the object before it returned.</summary>
		private void Log(LowRangeCall call, uint ident)
		{
			call.Add();
			if (!Machine.Vector.TryGetProperty("stores", out JsonElement stores) || !stores.TryGetProperty($"{ident:X8}", out JsonElement writes))
				return;
			foreach (JsonElement write in writes.EnumerateArray())
				Machine.WriteUInt32(write[0].GetUInt32(), write[1].GetUInt32());
		}
	}

	[Fact]
	public void EstllaBlastTrail_MatchUnicornGolden() =>
		LowRangeVector.Replay("006807E0_estlla_blast.json", 12, m =>
		{
			var host = new PhotonBlastObjectTestHost(m);
			switch (m.Entry)
			{
				case 0x006807E0: EstllaBlastTrailObject.SpawnTrailEffect(m.Ecx, m, host); break;
				case 0x006808F8: EstllaBlastTrailObject.Draw(m.Ecx, m, host); break;
				case 0x00680A34: EstllaBlastTrailObject.InitializeTuning(m); break;
				case 0x00680A54: Assert.Equal(m.Eax, EstllaBlastTrailObject.LoadModel(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FarllaBlast_MatchUnicornGolden() =>
		LowRangeVector.Replay("00680AE4_farlla_blast.json", 68, m =>
		{
			var host = new PhotonBlastObjectTestHost(m);
			switch (m.Entry)
			{
				case 0x00680AE4: FarllaBlastObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00680B08: FarllaBlastObject.Destroy(m.Ecx, m, host); break;
				case 0x00680B80: FarllaBlastObject.ReleaseModel(m, host); break;
				case 0x00680EFC: FarllaBlastObject.Step(m.Ecx, m, host); break;
				case 0x00681240: FarllaBlastObject.Draw(m.Ecx, m, host); break;
				case 0x0068137C: FarllaBlastObject.InitializeTuning(m); break;
				case 0x0068139C: Assert.Equal(m.Eax, FarllaBlastObject.LoadModel(m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void GollaBlast_MatchUnicornGolden() =>
		LowRangeVector.Replay("00681420_golla_blast.json", 48, m =>
		{
			var host = new PhotonBlastObjectTestHost(m);
			switch (m.Entry)
			{
				case 0x00681420: GollaBlastObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00681444: GollaBlastObject.Destroy(m.Ecx, m, host); break;
				case 0x006814BC: GollaBlastObject.ReleaseModel(m, host); break;
				case 0x00681AC8: GollaBlastObject.Step(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
