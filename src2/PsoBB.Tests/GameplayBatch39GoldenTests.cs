using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Data;
using PsoBB.Game;
using PsoBB.Graphics;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 39 (<see cref="StageLightTable.RegisterPrimaryLight"/>,
/// <see cref="TargetMarkerRegistry"/>, <see cref="LzssCodec"/>, and <see cref="AmbientTurnController"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch39GoldenTests : IDisposable
{
	public void Dispose()
	{
		StageLightTable.ResetGlobals();
		TargetMarkerRegistry.ResetGlobals();
		AmbientTurnController.ResetGlobals();
	}

	[Fact]
	public void StageLightTable_RegisterPrimaryLight_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794388.json")[0];

		StageLightTable.ResetGlobals();
		StageLightTable.PrimaryCount = 3;
		bool ok1 = StageLightTable.RegisterPrimaryLight(
			0x1234,
			new Vector3(-0.5f, 0.75f, 0.25f),
			0x11223344u,
			0x22334455u,
			0x33445566u,
			0x44556677u);
		Assert.True(ok1);
		Assert.Equal(v.GetProperty("lightPriCount1").GetInt32(), StageLightTable.PrimaryCount);
		Assert.Equal(Convert.FromHexString(v.GetProperty("lightEntryHex1").GetString()!), PackLightEntry(StageLightTable.PrimaryLights[3]));

		StageLightTable.PrimaryCount = StageLightTable.PrimaryCapacity;
		bool ok2 = StageLightTable.RegisterPrimaryLight(
			0x9999,
			new Vector3(-0.5f, 0.75f, 0.25f),
			0x11223344u,
			0x22334455u,
			0x33445566u,
			0x44556677u);
		Assert.False(ok2);
		Assert.Equal(v.GetProperty("lightPriCount2").GetInt32(), StageLightTable.PrimaryCount);
	}

	[Fact]
	public void TargetMarkerRegistry_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794388.json")[0];

		JsonElement rules = v.GetProperty("rulesHex");
		for (int i = 0; i < TargetMarkerRegistry.Rules.Count; i++)
		{
			Assert.Equal(Convert.FromHexString(rules[i].GetString()!), PackRule(TargetMarkerRegistry.GetRule(i)));
		}

		TargetMarkerRegistry.ResetGlobals();
		TargetMarkerRegistry.PrimaryCount = 7;
		TargetMarkerRegistry.SecondaryCount = 9;
		Assert.Equal(TargetMarkerRegistry.EmptyEntityId, TargetMarkerRegistry.ResetPrimaryMarkers());
		Assert.Equal(TargetMarkerRegistry.EmptyEntityId, TargetMarkerRegistry.ResetSecondaryMarkers());

		Assert.True(TargetMarkerRegistry.AddPrimaryMarker(101u, 2, allowDuplicate: false));
		Assert.False(TargetMarkerRegistry.AddPrimaryMarker(101u, 1, allowDuplicate: false));
		Assert.True(TargetMarkerRegistry.AddPrimaryMarker(101u, 1, allowDuplicate: true));

		Assert.True(TargetMarkerRegistry.AddSecondaryMarker(202u, 4, allowDuplicate: false));
		Assert.False(TargetMarkerRegistry.AddSecondaryMarker(202u, 0, 999, allowDuplicate: false));
		Assert.True(TargetMarkerRegistry.AddSecondaryMarker(203u, 0, 999, allowDuplicate: false));

		Assert.Equal(v.GetProperty("priCount").GetInt32(), TargetMarkerRegistry.PrimaryCount);
		Assert.Equal(v.GetProperty("priLast").GetUInt32(), TargetMarkerRegistry.LastPrimaryEntityId);
		Assert.Equal(Convert.FromHexString(v.GetProperty("priSlotsHex").GetString()!), PackSlots(TargetMarkerRegistry.PrimaryMarkers));

		Assert.Equal(v.GetProperty("secCount").GetInt32(), TargetMarkerRegistry.SecondaryCount);
		Assert.Equal(v.GetProperty("secLast").GetUInt32(), TargetMarkerRegistry.LastSecondaryEntityId);
		Assert.Equal(Convert.FromHexString(v.GetProperty("secSlotsHex").GetString()!), PackSlots(TargetMarkerRegistry.SecondaryMarkers));
	}

	[Fact]
	public void LzssCodec_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794388.json")[0];
		byte[] packet = Convert.FromHexString(v.GetProperty("lzssPacketHex").GetString()!);
		byte[] output = new byte[64];

		LzssCodec codec = new();
		int written = codec.Decompress(packet, output);

		Assert.Equal(v.GetProperty("lzssRet").GetInt32(), written);
		Assert.Equal(Convert.FromHexString(v.GetProperty("lzssOutHex").GetString()!), output[..written]);
	}

	[Fact]
	public void AmbientTurnController_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794388.json")[0];
		JsonElement cases = v.GetProperty("turnCases");
		(short state, short cycles, int accum, int delta, int roll)[] inputs =
		[
			(0, 0, 0, 5000, 0x0800),
			(0, 0, 0, 5000, 0x1800),
			(0, 0, 0, 5000, 0x2800),
			(0, 0, 0, 5000, 0x3800),
			(0, 0, 0, 5000, 0x5000),
			(1, 0, 2000, 5000, 0),
			(1, 2, 6000, 5000, 0),
			(1, 3, 6000, 5000, 0),
			(2, 1, -6000, 5000, 0),
			(2, 3, -6000, 5000, 0),
			(3, 0, 62000, 5000, 0),
			(4, 0, -62000, 5000, 0),
			(5, 4, 9102, 5000, 0),
		];

		for (int i = 0; i < inputs.Length; i++)
		{
			AmbientTurnController.ResetGlobals();
			AmbientTurnController.FrameStepDelta = inputs[i].delta;
			AmbientTurnController ctrl = new()
			{
				State = inputs[i].state,
				CycleCount = inputs[i].cycles,
				AngleAccumulator = inputs[i].accum,
			};
			int ret = ctrl.Step(() => inputs[i].roll);

			JsonElement expected = cases[i];
			Assert.Equal(expected.GetProperty("ret").GetInt32(), ret);
			Assert.Equal(expected.GetProperty("state").GetInt16(), ctrl.State);
			Assert.Equal(expected.GetProperty("cycles").GetInt16(), ctrl.CycleCount);
			Assert.Equal(expected.GetProperty("accum").GetInt32(), ctrl.AngleAccumulator);
		}
	}

	private static byte[] PackLightEntry(in StageLightEntry e)
	{
		byte[] buf = new byte[44];
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(0, 4), BitConverter.SingleToInt32Bits(e.Direction.X));
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(4, 4), BitConverter.SingleToInt32Bits(e.Direction.Y));
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(8, 4), BitConverter.SingleToInt32Bits(e.Direction.Z));
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(12, 4), e.Color0);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(16, 4), e.Color1);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(20, 4), e.Color2);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(24, 4), e.Color3);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(28, 4), e.State1C);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(32, 4), e.Flags20);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(36, 4), e.Reserved24);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(40, 4), e.EntityId);
		return buf;
	}

	private static byte[] PackRule(TargetMarkerRule r)
	{
		byte[] buf = new byte[44];
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(0, 4), BitConverter.SingleToInt32Bits(r.Range));
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(4, 4), BitConverter.SingleToInt32Bits(r.Param04));
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(8, 4), BitConverter.SingleToInt32Bits(r.Param08));
		BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(12, 4), BitConverter.SingleToInt32Bits(r.Param0C));
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(16, 4), r.Packed10);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(20, 4), r.Packed14);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(24, 4), r.AngleLimit18);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(28, 4), r.AngleLimit1C);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(32, 4), r.Flags20);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(36, 4), r.Reserved24);
		BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(40, 4), r.Reserved28);
		return buf;
	}

	private static byte[] PackSlots(TargetMarkerSlot[] slots)
	{
		byte[] buf = new byte[slots.Length * 12];
		for (int i = 0; i < slots.Length; i++)
		{
			Span<byte> s = buf.AsSpan(i * 12, 12);
			BinaryPrimitives.WriteUInt32LittleEndian(s[0..4], slots[i].EntityId);
			BinaryPrimitives.WriteInt32LittleEndian(s[4..8], BitConverter.SingleToInt32Bits(slots[i].Range));
			BinaryPrimitives.WriteInt32LittleEndian(s[8..12], slots[i].TargetType);
		}
		return buf;
	}
}
