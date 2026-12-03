using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private static readonly float[] NokogiriTransformedVector = [1.0f, -0.5f, 3.0f];

	private sealed class JungleNokogiriSawTestHost : RecordingObjectHost, IJungleNokogiriSawHost
	{
		private readonly Dictionary<uint, uint[]> _results = [];
		private readonly Dictionary<uint, int> _used = [];
		private int? _stackBase;

		public JungleNokogiriSawTestHost(LowRangeVector machine) : base(machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement rets))
				return;
			foreach (JsonProperty property in rets.EnumerateObject())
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

		// A pointer to a local of the original's frame, printed relative to the first one logged in the vector.
		private string Local(int frameOffset)
		{
			_stackBase ??= frameOffset;
			return LowRangeCall.StackAt(frameOffset - _stackBase.Value);
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void DestroyMotionBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructMotionBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();

		private LowRangeCall VirtualCall(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return call;
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			VirtualCall(instance, function, arguments);
			return Next(function);
		}

		public float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			VirtualCall(instance, function, arguments);
			return NextFloat(function);
		}

		public void ClearSawBlock(uint instance) => Machine.Call(0x0063DC68).Ecx(instance).Add();
		public uint GetSwitchFlag(uint flag) { Machine.Call(0x00816EEC).Arg(flag).Add(); return Next(0x00816EEC); }
		public void DestroyFirstSibling(uint instance) => Machine.Call(0x0063CFCC).Ecx(instance).Add();
		public void DestroySecondSibling(uint instance) => Machine.Call(0x0063D400).Ecx(instance).Add();
		public void DestroyThirdSibling(uint instance) => Machine.Call(0x0063D8DC).Ecx(instance).Add();
		public uint GetModel(uint archive, uint index) { Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add(); return Next(0x005B8610); }
		public uint GetTextures(uint archive, uint index) { Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add(); return Next(0x005B8624); }
		public uint GetMotion(uint archive, uint index) { Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add(); return Next(0x005B8638); }
		public uint FindNode(uint model, uint id) { Machine.Call(0x0078E9B0).Arg(model).Arg(id).Add(); return Next(0x0078E9B0); }
		public uint New(int size) { Machine.Call(0x008581C5).Arg(size).Add(); return Next(0x008581C5); }
		public void LoadBml(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void RegisterArchiveTextures(uint archive) => Machine.Call(0x005B90D0).Ecx(archive).Add();
		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public uint GetAreaId() { Machine.Call(0x00807AC0).Add(); return Next(0x00807AC0); }

		public uint PlayOwnedSound(uint sound, uint owner, uint position, uint first, uint second)
		{
			Machine.Call(0x008144B0).Arg(sound).Arg(owner).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();
			return Next(0x008144B0);
		}

		public uint PlaySound(uint sound, uint position, uint offset, uint flags)
		{
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();
			return Next(0x00814298);
		}

		public uint GetBuildMode() { Machine.Call(0x006DC358).Add(); return Next(0x006DC358); }
		public uint GetTargetEntity(uint instance) { Machine.Call(0x00770738).Ecx(instance).Add(); return Next(0x00770738); }
		public void SetTargetEntity(uint instance, uint entity) => Machine.Call(0x007706B0).Ecx(instance).Arg(entity).Add();
		public uint GetPlayer(uint id) { Machine.Call(0x0068D5A8).Arg(id).Add(); return Next(0x0068D5A8); }
		public void ReleasePlayer(uint player) => Machine.Call(0x00685514).Ecx(player).Add();
		public uint FindPlayerId(uint instance, uint radius, uint position) { Machine.Call(0x007714CC).Ecx(instance).Arg(radius).Arg(position).Add(); return Next(0x007714CC); }

		public float GroundDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return NextFloat(0x007A9180);
		}

		public void HitPlayer(uint player, uint position, uint force, uint first, uint second) =>
			Machine.Call(0x006937C8).Ecx(player).Arg(position).Arg(force).Arg(first).Arg(second).Data(position, 12).Add();

		public uint IsLiveEntity(uint entity) { Machine.Call(0x006EA71C).Arg(entity).Add(); return Next(0x006EA71C); }
		public void SetColliderFlags(uint instance, uint collider, uint flags) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(flags).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint flags) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(flags).Add();
		public void ClearHitBuffer() => Machine.Call(0x007B51C4).Add();
		public void SweepColliders(uint instance) => Machine.Call(0x007B6894).Ecx(instance).Add();
		public void CopyColliderCenter(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void UpdateLockLabel(uint instance, int argument) => Machine.Call(0x006946A8).Arg(instance).Arg(argument).Add();

		public void ConstructChild(uint child, uint parent, ReadOnlySpan<byte> record) =>
			Machine.Call(0x006649BC).Ecx(child).Arg(parent).Arg(Local(-0x98)).Data(record).Add();

		public void SetIdentity(Span<float> matrix) => Machine.Call(0x00830CD8).Ecx(Local(-0xD8)).Add();
		public void AddTranslation(Span<float> matrix, uint position) => Machine.Call(0x008316B4).Ecx(Local(-0xD8)).Edx(position).Data(position, 12).Add();
		public void RotateLocalMatrixY(Span<float> matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(Local(-0xD8)).Edx(angle).Add();

		public void TransformPoint(Span<float> matrix, Span<float> vector)
		{
			Machine.Call(0x00830AA0).Ecx(Local(-0xD8)).Arg("edx=" + Local(-0x38)).Arg(Local(-0x38)).Data<float>(vector).Add();
			NokogiriTransformedVector.CopyTo(vector);
		}

		public uint SpawnSprite(ReadOnlySpan<float> position, uint sprite)
		{
			Machine.Call(0x0050B510).Arg(Local(-0x38)).Arg(sprite).Data(position).Add();
			return Next(0x0050B510);
		}

		public void RestoreRenderState() => Machine.Call(0x0082DAB0).Add();
		public void DisableRenderState() => Machine.Call(0x0082DBAC).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void BeginMotion() => Machine.Call(0x00835F78).Ecx(0u).Add();
		public void EndMotion() => Machine.Call(0x0083603C).Add();
		public void SetDrawCallback(uint callback) => Machine.Call(0x0083A308).Arg(callback).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ApplyNodeRotation(uint rotation, uint flag) => Machine.Call(0x00830DF8).Ecx(rotation).Edx(flag).Data(rotation, 12).Add();
		public void ApplyNodeScale(uint scale) => Machine.Call(0x00831290).Ecx(scale).Data(scale, 12).Add();
		public void DrawModel(uint model) => Machine.Call(0x008321D8).Arg(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void ApplyBlendStateOne() => Machine.Call(0x007A9350).Add();
		public void ApplyBlendStateTwo() => Machine.Call(0x007A9380).Add();
		public void RestoreBlendState() => Machine.Call(0x007A9318).Add();
		public void SetRenderPass(uint pass) => Machine.Call(0x007A94A0).Arg(pass).Add();
		public void RestoreRenderPass() => Machine.Call(0x007A94B0).Add();
		public void BeginDebugScope(uint argument) => Machine.Call(0x00501FB8).Arg(argument).Add();
		public void SetDebugScopeColor(uint color) => Machine.Call(0x005022DC).Arg(color).Add();
		public void EndDebugScope() => Machine.Call(0x005022A0).Add();
		public uint GetDebugDrawFlag() { Machine.Call(0x00482A10).Add(); return Next(0x00482A10); }
	}

	[Fact]
	public void JungleNokogiriSawSawVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063DDC0_nokogiri_saw.json", 53, m => ReplayNokogiri(m));

	[Fact]
	public void JungleNokogiriSawBladeVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063E270_nokogiri_blade.json", 36, m => ReplayNokogiri(m));

	[Fact]
	public void JungleNokogiriSawTargetVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063E444_nokogiri_target.json", 16, m => ReplayNokogiri(m));

	[Fact]
	public void JungleNokogiriSawSpawnVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063E594_nokogiri_spawn.json", 3, m => ReplayNokogiri(m));

	[Fact]
	public void JungleNokogiriSawStepVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063E72C_nokogiri_step.json", 16, m => ReplayNokogiri(m));

	[Fact]
	public void JungleNokogiriSawDrawVectors_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063E834_nokogiri_draw.json", 22, m => ReplayNokogiri(m));

	private static void ReplayNokogiri(LowRangeVector m)
	{
		var host = new JungleNokogiriSawTestHost(m);
		switch (m.Entry)
		{
			case 0x0063DE5C: JungleNokogiriSawObjects.DestroySaw(m.Ecx, m, host); break;
			case 0x0063E22C: JungleNokogiriSawObjects.DeletingDestroySaw(m.Ecx, m.Arg(0), m, host); break;
			case 0x0063E1C0: JungleNokogiriSawObjects.DeletingDestroyFirstSibling(m.Ecx, m.Arg(0), host); break;
			case 0x0063E1E4: JungleNokogiriSawObjects.DeletingDestroySecondSibling(m.Ecx, m.Arg(0), host); break;
			case 0x0063E208: JungleNokogiriSawObjects.DeletingDestroyThirdSibling(m.Ecx, m.Arg(0), host); break;
			case 0x0063DEAC: Assert.Equal(m.Eax, JungleNokogiriSawObjects.ConstructSaw(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
			case 0x0063DDC0: JungleNokogiriSawObjects.RefreshSwitch(m.Ecx, m, host); break;
			case 0x0063DF50: JungleNokogiriSawObjects.RunSwitchCheck(m.Ecx, m, host); break;
			case 0x0063DF90: JungleNokogiriSawObjects.CheckRange(m.Ecx, m, host); break;
			case 0x0063DFB4: Assert.Equal(m.Eax, JungleNokogiriSawObjects.GetArchiveTextures(m.Arg(0), m, host)); break;
			case 0x0063DFCC: Assert.Equal(m.Eax, JungleNokogiriSawObjects.GetArchiveMotion(m.Arg(0), m, host)); break;
			case 0x0063DFE4: Assert.Equal(m.Eax, JungleNokogiriSawObjects.GetArchiveModel(m.Arg(0), m, host)); break;
			case 0x0063DFFC: JungleNokogiriSawObjects.ReleaseArchive(m, host); break;
			case 0x0063E050: JungleNokogiriSawObjects.LoadArchive(m, host); break;
			case 0x0063E250: JungleNokogiriSawObjects.ResetParameters(m); break;
			case 0x0063E270: JungleNokogiriSawObjects.SelectPassState(m.Arg(0), m, host); break;
			case 0x0063E288: JungleNokogiriSawObjects.PlayAreaOwnedSound(m.Ecx, m, host); break;
			case 0x0063E320: JungleNokogiriSawObjects.PlayAreaSound(m.Ecx, m, host); break;
			case 0x0063E3B0: JungleNokogiriSawObjects.ReleaseTargetPlayer(m.Ecx, m, host); break;
			case 0x0063E444: JungleNokogiriSawObjects.FindTarget(m.Ecx, m, host); break;
			case 0x0063E524: Assert.Equal(m.Eax, JungleNokogiriSawObjects.NotifyEntities(m.Ecx, m, host)); break;
			case 0x0063E594: JungleNokogiriSawObjects.SpawnChildren(m.Ecx, m, host); break;
			case 0x0063E72C: JungleNokogiriSawObjects.Step(m.Ecx, m, host); break;
			case 0x0063E7A4: JungleNokogiriSawObjects.Advance(m.Ecx, m, host); break;
			case 0x0063E834: JungleNokogiriSawObjects.Draw(m.Ecx, m, host); break;
			case 0x0063E970: JungleNokogiriSawObjects.DrawNodeTree(m.Ecx, m.Arg(0), m, host); break;
			case 0x0063EA2C: JungleNokogiriSawObjects.DrawTree(m.Ecx, m, host); break;
			case 0x0063EA98: JungleNokogiriSawObjects.ApplySpawnParameters(m.Ecx, m, host); break;
			default: throw new InvalidOperationException($"entry {m.Entry:X8}");
		}
	}
}
