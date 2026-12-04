using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerRangeEffectConstructionTestHost(LowRangeVector machine) : IPlayerRangeEffectConstructionHost
	{
		public void ConstructEntity(uint instance, uint parent) => machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => machine.Call(function).Ecx(instance).Arg(spawn).Add();
	}

	private sealed class UvScrollTestHost(LowRangeVector machine) : IUvScrollHost
	{
		private const uint IdentityMatrix = 0x00A21740;
		private readonly ReplayedValues _values = new(machine);

		public uint NewMemory(int size)
		{
			machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void FreeMemory(uint block) => machine.Call(0x00857E98).Arg(block).Add();
		public void PrepareMeshSet(uint record) => machine.Call(0x0081A55C).Arg(record).Add();
		public void FlushCoordinateRange(uint address, uint byteCount) => machine.Call(0x0061CDB0).Arg(address).Arg(byteCount).Add();

		public void ApplyCoordinateOffset(uint function, uint instance, uint offsetU, uint offsetV)
		{
			Assert.Equal(0x0066F73Cu, function);
			ModelUvScrollObject.ApplyCoordinateOffsets(instance, offsetU, offsetV, machine, this);
		}

		public void SetIdentity(Span<uint> matrix)
		{
			machine.Call(0x00830CD8).Ecx(LowRangeCall.Stack).Add();
			for (int k = 0; k < 16; k++)
				matrix[k] = machine.ReadUInt32(IdentityMatrix + 4u * (uint)k);
		}

		public void SetTextureTransform(uint stage, ReadOnlySpan<uint> matrix) => machine.Call(0x00835CFC).Ecx(stage).Data(matrix).Add();
		public void ClearTextureTransform(uint stage) => machine.Call(0x00835DE8).Ecx(stage).Add();
		public void BeginMotion() => machine.Call(0x00835F78).Ecx(0u).Add();
		public void StoreMotionMatrix(uint slot, ReadOnlySpan<uint> matrix) => machine.Call(0x00835F88).Ecx(slot).Data(matrix).Add();
		public void EndMotion(uint instance) => machine.Call(0x0083603C).Ecx(instance).Add();
	}

	private sealed class HoverDriftLifecycleTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IHoverDriftLifecycleHost
	{
		public void DestroyEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
	}

	[Fact]
	public void PlayerRangeEffectConstruct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066F328_player_range_effect_construct.json", 3, m =>
		{
			Assert.Equal(0x0066F328u, m.Entry);
			PlayerRangeEffectObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, new PlayerRangeEffectConstructionTestHost(m));
		});

	[Fact]
	public void OverlayTuningThirdInitializer_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066F3B4_overlay_tuning_initializer.json", 2, m =>
		{
			Assert.Equal(0x0066F3B4u, m.Entry);
			PlayerRangeEffectTuning.InitializeThird(m);
		});

	[Fact]
	public void UvScrollConstruction_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066F3D4_uv_scroll_construction.json", 27, m =>
		{
			var host = new UvScrollTestHost(m);
			switch (m.Entry)
			{
				case 0x0066F3D4: Assert.Equal(m.Eax, ModelUvScrollObject.Create(m.Arg(0), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0066F58C: ModelUvScrollObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0066F6A8: ModelUvScrollObject.PrepareNodeChain(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066F904: Assert.Equal(m.Eax, TextureUvScrollObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void UvScrollDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066F4A0_uv_scroll_destructors.json", 30, m =>
		{
			var host = new UvScrollTestHost(m);
			switch (m.Entry)
			{
				case 0x0066F4A0: UvScrollBaseObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066F4BC: ModelUvScrollObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066F4E0: ModelUvScrollObject.Destroy(m.Ecx, m, host); break;
				case 0x0066F560: TextureUvScrollObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066F584: UvScrollBaseObject.Destroy(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ModelUvScroll_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066F73C_model_uv_scroll.json", 48, m =>
		{
			var host = new UvScrollTestHost(m);
			switch (m.Entry)
			{
				case 0x0066F73C: ModelUvScrollObject.ApplyCoordinateOffsets(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0066F804: ModelUvScrollObject.AddScroll(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x0066F880: ModelUvScrollObject.EnableTextureTransforms(m.Ecx, m, host); break;
				case 0x0066F8E0: ModelUvScrollObject.ClearTextureTransforms(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TextureUvScroll_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066F9A8_texture_uv_scroll.json", 27, m =>
		{
			var host = new UvScrollTestHost(m);
			switch (m.Entry)
			{
				case 0x0066F9A8: TextureUvScrollObject.SetScroll(m.Ecx, m.Arg(0), m.Arg(1), m); break;
				case 0x0066FA04: TextureUvScrollObject.AddScroll(m.Ecx, m.Arg(0), m.Arg(1), m); break;
				case 0x0066FA74: TextureUvScrollObject.StoreMotion(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066FAB8: TextureUvScrollObject.EndMotionDraw(m.Ecx, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void HoverDriftLifecycle_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0066FAC0_hover_drift_lifecycle.json", 7, m =>
		{
			var host = new HoverDriftLifecycleTestHost(m);
			switch (m.Entry)
			{
				case 0x0066FAC0: HoverDriftLifecycleObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066FAE4: HoverDriftLifecycleObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
