using System.Buffers.Binary;
using System.Text.Json;
using PsoBB.Game;
using PsoBB.Graphics;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 37 (<see cref="StageLightTable"/>,
/// <see cref="RadialShockwaveEffect.Create"/>, and <see cref="ChallengeModeManager.FormatStageSummary(ChallengeStageSummary, Func{int, string})"/>).
/// </summary>
[Collection("Game state")]
public sealed class GameplayBatch37GoldenTests : IDisposable
{
	public void Dispose()
	{
		StageLightTable.ResetGlobals();
		RadialShockwaveEffect.ResetGlobals();
		ChallengeModeManager.ResetGlobals();
	}

	[Fact]
	public void StageLightTable_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794AC8.json")[0];

		StageLightTable.ResetGlobals();
		StageLightTable.SecondaryCount = 5;
		StageLightTable.PrimaryCount = 9;
		StageLightTable.ResetSecondaryAndEntries();
		Assert.Equal(v.GetProperty("secCount59C8").GetInt32(), StageLightTable.SecondaryCount);
		Assert.Equal(v.GetProperty("priCount59C8").GetInt32(), StageLightTable.PrimaryCount);
		Assert.Equal(Convert.FromHexString(v.GetProperty("priTailHex59C8").GetString()!), PackLightEntry(StageLightTable.PrimaryLights[31]));

		StageLightTable.SecondaryCount = 5;
		StageLightTable.PrimaryCount = 9;
		StageLightTable.ResetAll();
		Assert.Equal(v.GetProperty("secCount4AC8").GetInt32(), StageLightTable.SecondaryCount);
		Assert.Equal(v.GetProperty("priCount4AC8").GetInt32(), StageLightTable.PrimaryCount);
		Assert.Equal(Convert.FromHexString(v.GetProperty("secTailHex4AC8").GetString()!), PackLightEntry(StageLightTable.SecondaryLights[7]));

		StageLightTable.PrimaryCount = 7;
		StageLightTable.PrimaryLights[6] = new StageLightEntry
		{
			Direction = new Vector3(0.25f, -0.5f, 0.75f),
			Color0 = 0x11223344u,
			Color1 = 0x22334455u,
			Color2 = 0x33445566u,
			Color3 = 0x44556677u,
			EntityId = 4242u,
		};
		StageLightTable.FallbackDirection = new Vector3(-1.0f, 2.0f, -3.0f);
		StageLightTable.FallbackColor0 = 0xAABBCCDDu;
		StageLightTable.FallbackColors[0] = 0x01020304u;
		StageLightTable.FallbackColors[1] = 0x05060708u;
		StageLightTable.FallbackColors[2] = 0x090A0B0Cu;

		Span<uint> hitColors = stackalloc uint[4];
		uint hitRet = StageLightTable.ResolveLight(4242, out Vector3 hitDir, hitColors);
		Assert.Equal(v.GetProperty("resolveHitRet").GetUInt32(), hitRet);
		Assert.Equal(Convert.FromHexString(v.GetProperty("resolveHitDirHex").GetString()!), PackVector3(hitDir));
		Assert.Equal(Convert.FromHexString(v.GetProperty("resolveHitColHex").GetString()!), PackUints(hitColors));

		Span<uint> missColors = stackalloc uint[4];
		uint missRet = StageLightTable.ResolveLight(9999, out Vector3 missDir, missColors);
		Assert.Equal(v.GetProperty("resolveMissRet").GetUInt32(), missRet);
		Assert.Equal(Convert.FromHexString(v.GetProperty("resolveMissDirHex").GetString()!), PackVector3(missDir));
		Assert.Equal(Convert.FromHexString(v.GetProperty("resolveMissColHex").GetString()!), PackUints(missColors));
	}

	[Fact]
	public void RadialShockwaveEffect_Create_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794AC8.json")[0];

		RadialShockwaveEffect.ResetGlobals();
		RadialShockwaveEffect.InitializeTables(static () => 0x4000);
		RadialShockwaveEffect effect = RadialShockwaveEffect.Create(new Vector3(12.5f, 3.0f, -7.25f), 45.0f);

		byte[] expected = Convert.FromHexString(v.GetProperty("ringCreateHex").GetString()!);
		Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expected.AsSpan(28, 4)), effect.Stage);
		Assert.Equal(PackVector3(effect.Position), expected.AsSpan(32, 12).ToArray());
		Assert.Equal(BitConverter.ToSingle(expected.AsSpan(44, 4)), effect.Alpha);
		Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expected.AsSpan(48, 4)), effect.ColorPhase);
		Assert.Equal(BinaryPrimitives.ReadInt32LittleEndian(expected.AsSpan(52, 4)), effect.SpinAngle);
		Assert.Equal(BitConverter.ToSingle(expected.AsSpan(56, 4)), effect.Radius);
		Assert.Equal(BitConverter.ToSingle(expected.AsSpan(60, 4)), effect.MaxRadius);

		for (int i = 0; i < RadialShockwaveEffect.SegmentCount; i++)
		{
			int outerOff = 64 + i * 32;
			int innerOff = 80 + i * 32;
			Assert.Equal(expected.AsSpan(outerOff, 12).ToArray(), PackVector3(effect.OuterPositions[i]));
			Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(expected.AsSpan(outerOff + 12, 4)), effect.VertexColors[i * 2]);
			Assert.Equal(expected.AsSpan(innerOff, 12).ToArray(), PackVector3(effect.InnerPositions[i]));
			Assert.Equal(BinaryPrimitives.ReadUInt32LittleEndian(expected.AsSpan(innerOff + 12, 4)), effect.VertexColors[i * 2 + 1]);
		}
	}

	[Fact]
	public void ChallengeModeManager_FormatStageSummary_MatchesUnicornGolden()
	{
		JsonElement v = GoldenVectors.Load("00794AC8.json")[0];
		ChallengeModeManager.ResetGlobals();
		ChallengeModeManager.EpisodeModeFlag = 0;

		static string Lookup(int id) => id switch
		{
			83 => "STAGE ",
			84 => "TIME",
			85 => "BEST",
			86 => "NEW RECORD!",
			87 => "TITLE",
			88 => "RANK",
			_ => "",
		};

		ChallengeStageSummary s1 = new()
		{
			StageIndex = 2,
			BestTime = 1250,
			PreviousTime = 1500,
			PreviousTitle = "Rookie",
			PreviousRank = 1,
			CurrentTime = 1325,
			CurrentTitle = "Veteran",
			CurrentRank = 3,
		};
		Assert.Equal(v.GetProperty("summary1").GetString(), ChallengeModeManager.FormatStageSummary(s1, Lookup));

		ChallengeStageSummary s2 = new()
		{
			StageIndex = 0,
			BestTime = 0,
			PreviousTime = 0,
			PreviousTitle = "SameTitle",
			PreviousRank = 2,
			CurrentTime = 1200,
			CurrentTitle = "SameTitle",
			CurrentRank = 2,
		};
		Assert.Equal(v.GetProperty("summary2").GetString(), ChallengeModeManager.FormatStageSummary(s2, Lookup));
	}

	private static byte[] PackVector3(Vector3 value)
	{
		byte[] bytes = new byte[12];
		BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(0, 4), BitConverter.SingleToInt32Bits(value.X));
		BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4, 4), BitConverter.SingleToInt32Bits(value.Y));
		BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(8, 4), BitConverter.SingleToInt32Bits(value.Z));
		return bytes;
	}

	private static byte[] PackUints(ReadOnlySpan<uint> source)
	{
		byte[] bytes = new byte[source.Length * 4];
		for (int i = 0; i < source.Length; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4, 4), source[i]);
		return bytes;
	}

	private static byte[] PackLightEntry(StageLightEntry entry)
	{
		byte[] bytes = new byte[44];
		PackVector3(entry.Direction).CopyTo(bytes, 0);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(12, 4), entry.Color0);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16, 4), entry.Color1);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(20, 4), entry.Color2);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(24, 4), entry.Color3);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(28, 4), entry.State1C);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(32, 4), entry.Flags20);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(36, 4), entry.Reserved24);
		BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40, 4), entry.EntityId);
		return bytes;
	}
}
