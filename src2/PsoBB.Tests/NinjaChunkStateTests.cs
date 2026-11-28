using System.Text.Json;
using PsoBB.Mathematics;
using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden fixtures for the Ninja chunk state helpers and per-stage stream binds, generated from the
/// machine code.
/// </summary>
[Collection("Game state")]
public sealed class NinjaChunkStateTests : IDisposable
{
	public NinjaChunkStateTests()
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		NinjaChunkState.ResetGlobals();
		NinjaStageStreamState.ResetGlobals();
	}

	public void Dispose()
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		NinjaChunkState.ResetGlobals();
		NinjaStageStreamState.ResetGlobals();
	}

	public static IEnumerable<object[]> BuilderVectors()
	{
		(string Fixture, Action<ushort[], uint[], Action<int, int, int>> Invoke)[] specs =
		[
			("00834044.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildAmbientPosNormColorStrips(idx, src, cb)),
			("008340FC.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildAmbientPosNormColorUvStrips(idx, src, cb)),
		];

		foreach ((string fixture, var invoke) in specs)
		{
			foreach (var vector in GoldenVectors.Load(fixture))
			{
				yield return
				[
					fixture,
					invoke,
					vector.GetProperty("indices").EnumerateArray().Select(static e => e.GetUInt32()).Select(static e => (ushort)e).ToArray(),
					vector.GetProperty("sourceWords").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
					vector.GetProperty("streamFlags").GetUInt32(),
					vector.GetProperty("expectedWords").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
					vector.GetProperty("expectedTriangleCount").GetInt32(),
					vector.GetProperty("expectedStride").GetInt32(),
				];
			}
		}
	}

	[Theory]
	[MemberData(nameof(BuilderVectors))]
	public void BuilderStripMatchesTheMachineCode(
		string fixture,
		Action<ushort[], uint[], Action<int, int, int>> invoke,
		ushort[] indices,
		uint[] sourceWords,
		uint streamFlags,
		uint[] expectedWords,
		int expectedTriangleCount,
		int expectedStride)
	{
		_ = fixture;
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		NinjaIndexedStripBuilder.ResetGlobals();
		try
		{
			NinjaColorState.StreamStateFlags = streamFlags;
			NinjaMaterialState.AmbientMaterialColor = 0x55667788;

			int lastPrimType = 0;
			int lastTriCount = 0;
			int lastStride = 0;
			invoke(indices, sourceWords, (primType, triCount, stride) =>
			{
				lastPrimType = primType;
				lastTriCount = triCount;
				lastStride = stride;
			});

			Assert.Equal(5, lastPrimType);
			Assert.Equal(expectedTriangleCount, lastTriCount);
			Assert.Equal(expectedStride, lastStride);
			for (int i = 0; i < expectedWords.Length; i++)
				Assert.Equal(expectedWords[i], NinjaStripExpander.DrawBuffer[i]);
		}
		finally
		{
			NinjaColorState.ResetGlobals();
			NinjaMaterialState.ResetGlobals();
			NinjaIndexedStripBuilder.ResetGlobals();
		}
	}

	public static IEnumerable<object[]> StreamBindVectors() => GoldenVectors.Load("00835DB4.json")
		.Select(vector => new object[] { "00835DB4.json", vector })
		.Concat(GoldenVectors.Load("00835DE8.json").Select(vector => new object[] { "00835DE8.json", vector }))
		.Concat(GoldenVectors.Load("00835E1C.json").Select(vector => new object[] { "00835E1C.json", vector }));

	[Theory]
	[MemberData(nameof(StreamBindVectors))]
	public void StreamBindMatchesTheMachineCode(string fixture, JsonElement vector)
	{
		_ = fixture;
		int stage = vector.TryGetProperty("stage", out JsonElement stageElement) ? stageElement.GetInt32() : 0;
		int transformState = vector.TryGetProperty("transformState", out JsonElement transformElement) ? transformElement.GetInt32() : 16;
		string matrixSource = vector.TryGetProperty("matrixSource", out JsonElement matrixElement) ? matrixElement.GetString()! : "none";
		var stageStates = vector.GetProperty("stageStates").EnumerateArray()
			.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray();

		List<int[]> stageCalls = new();
		List<(int State, float[] Matrix)> transformCalls = new();
		switch (fixture)
		{
			case "00835DB4.json":
				NinjaStageStreamState.SetStageStreamMatrix(
					stage,
					(s, t, v) => stageCalls.Add([s, t, v]),
					(state, matrix) => transformCalls.Add((state, matrix.ToArray())));
				break;
			case "00835DE8.json":
				NinjaStageStreamState.ClearStageStreamMatrix(
					stage,
					(s, t, v) => stageCalls.Add([s, t, v]),
					(state, matrix) => transformCalls.Add((state, matrix.ToArray())));
				break;
			default:
				int index = vector.GetProperty("index").GetInt32();
				int value = vector.GetProperty("value").GetInt32();
				NinjaStageStreamState.SetStageStreamFlags(stage, index, value, (s, t, v) => stageCalls.Add([s, t, v]));
				break;
		}

		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		if (matrixSource == "none")
		{
			Assert.Empty(transformCalls);
			return;
		}
		Assert.Single(transformCalls);
		Assert.Equal(transformState, transformCalls[0].State);
		float[] expectedMatrix = matrixSource == "A21800" ? NinjaStageStreamState.StreamMatrix : NinjaStageStreamState.ClearMatrix;
		Assert.Equal(expectedMatrix.Length, transformCalls[0].Matrix.Length);
		for (int i = 0; i < expectedMatrix.Length; i++)
			Assert.Equal(expectedMatrix[i], transformCalls[0].Matrix[i]);
	}

	public static IEnumerable<object[]> BeginChunkStateVectors() => GoldenVectors.Load("0083205C.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("colors").EnumerateArray().Select(static e => BitConverter.UInt32BitsToSingle(e.GetUInt32())).ToArray(),
			vector.GetProperty("renderStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("stateValueOut").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(BeginChunkStateVectors))]
	public void BeginChunkStatesMatchesTheMachineCode(
		float[] colors,
		int[][] renderStates,
		int[][] stageStates,
		int stateValueOut)
	{
		for (int i = 0; i < colors.Length; i++)
			NinjaChunkState.ConstantColorFloats[i] = colors[i];
		NinjaChunkState.StateValue = 7;

		List<int[]> stateCalls = new();
		List<int[]> stageCalls = new();
		NinjaChunkState.BeginChunkStates(
			(state, value) => stateCalls.Add([state, value]),
			(stage, type, value) => stageCalls.Add([stage, type, value]));

		Assert.Equal(renderStates.Length, stateCalls.Count);
		for (int i = 0; i < renderStates.Length; i++)
			Assert.Equal(renderStates[i], stateCalls[i]);
		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		Assert.Equal(stateValueOut, NinjaChunkState.StateValue);
	}

	public static IEnumerable<object[]> SetStateValueVectors() => GoldenVectors.Load("00830B08.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("value").GetInt32(),
			vector.GetProperty("renderStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("stateValueOut").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(SetStateValueVectors))]
	public void SetStateValueMatchesTheMachineCode(int value, int[][] renderStates, int stateValueOut)
	{
		NinjaChunkState.StateValue = 2;

		List<int[]> stateCalls = new();
		NinjaChunkState.SetStateValue(value, (state, v) => stateCalls.Add([state, v]));

		Assert.Equal(renderStates.Length, stateCalls.Count);
		for (int i = 0; i < renderStates.Length; i++)
			Assert.Equal(renderStates[i], stateCalls[i]);
		Assert.Equal(stateValueOut, NinjaChunkState.StateValue);
	}

	[Fact]
	public void SetRenderPathModeThreeMatchesTheMachineCode()
	{
		int expected = GoldenVectors.Load("008362E4.json").First().GetProperty("modeOut").GetInt32();
		NinjaChunkState.SetRenderPathModeThree();
		Assert.Equal(expected, NinjaChunkState.RenderPathMode);
	}

	public static IEnumerable<object[]> BindChunkTextureVectors() => GoldenVectors.Load("00832B68.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("record").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("streamFlags").GetUInt32(),
			vector.GetProperty("renderStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("drawPhaseOut").GetUInt32(),
		});

	[Theory]
	[MemberData(nameof(BindChunkTextureVectors))]
	public void BindChunkTexturesMatchesTheMachineCode(uint[] record, uint streamFlags, int[][] renderStates, uint drawPhaseOut)
	{
		NinjaColorState.StreamStateFlags = streamFlags;
		NinjaMaterialState.DrawPhase = 5;

		List<int[]> stateCalls = new();
		uint result = NinjaChunkState.BindChunkTextures(record, (state, v) => stateCalls.Add([state, v]));

		Assert.Equal(renderStates.Length, stateCalls.Count);
		for (int i = 0; i < renderStates.Length; i++)
			Assert.Equal(renderStates[i], stateCalls[i]);
		Assert.Equal(drawPhaseOut, result);
		Assert.Equal(drawPhaseOut, NinjaMaterialState.DrawPhase);
	}

	public static IEnumerable<object[]> SetDrawPhaseVectors() => GoldenVectors.Load("00832BE8.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("record").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("drawPhaseOut").GetUInt32(),
		});

	[Theory]
	[MemberData(nameof(SetDrawPhaseVectors))]
	public void SetDrawPhaseMatchesTheMachineCode(uint[] record, uint drawPhaseOut)
	{
		NinjaMaterialState.DrawPhase = 5;

		uint result = NinjaChunkState.SetDrawPhase(record);

		Assert.Equal(drawPhaseOut, result);
		Assert.Equal(drawPhaseOut, NinjaMaterialState.DrawPhase);
	}

	public static IEnumerable<object[]> BindStageAddressModeVectors() => GoldenVectors.Load("00832C4C.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("record").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("stageSelector").GetInt32(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
		});

	[Theory]
	[MemberData(nameof(BindStageAddressModeVectors))]
	public void BindStageAddressModesMatchesTheMachineCode(uint[] record, int stageSelector, int[][] stageStates)
	{
		NinjaChunkState.StageSelector = stageSelector;

		List<int[]> stageCalls = new();
		NinjaChunkState.BindStageAddressModes(record, (stage, type, value) => stageCalls.Add([stage, type, value]));

		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
	}

	public static IEnumerable<object[]> SetRecordStateVectors() => GoldenVectors.Load("00832F98.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("record").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("renderStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
		});

	[Theory]
	[MemberData(nameof(SetRecordStateVectors))]
	public void SetRecordStateMatchesTheMachineCode(uint[] record, int[][] renderStates)
	{
		List<int[]> stateCalls = new();
		NinjaChunkState.SetRecordState(record, (state, v) => stateCalls.Add([state, v]));

		Assert.Equal(renderStates.Length, stateCalls.Count);
		for (int i = 0; i < renderStates.Length; i++)
			Assert.Equal(renderStates[i], stateCalls[i]);
	}

	public static IEnumerable<object[]> BindChunkStreamVectors() => GoldenVectors.Load("00832FB4.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("record").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("streamFlagsIn").GetUInt32(),
			vector.GetProperty("streamFlagsOut").GetUInt32(),
			vector.GetProperty("drawPhaseOut").GetUInt32(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("transformState").GetInt32(),
			vector.GetProperty("matrixSource").GetString()!,
		});

	[Theory]
	[MemberData(nameof(BindChunkStreamVectors))]
	public void BindChunkStreamsMatchesTheMachineCode(
		uint[] record,
		uint streamFlagsIn,
		uint streamFlagsOut,
		uint drawPhaseOut,
		int[][] stageStates,
		int transformState,
		string matrixSource)
	{
		NinjaColorState.StreamStateFlags = streamFlagsIn;
		NinjaMaterialState.DrawPhase = 5;

		List<int[]> stageCalls = new();
		List<(int State, float[] Matrix)> transformCalls = new();
		NinjaChunkState.BindChunkStreams(
			record,
			(stage, type, value) => stageCalls.Add([stage, type, value]),
			(state, matrix) => transformCalls.Add((state, matrix.ToArray())));

		Assert.Equal(streamFlagsOut, NinjaColorState.StreamStateFlags);
		Assert.Equal(drawPhaseOut, NinjaMaterialState.DrawPhase);
		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		if (matrixSource == "none")
		{
			Assert.Empty(transformCalls);
			return;
		}
		Assert.Single(transformCalls);
		Assert.Equal(transformState, transformCalls[0].State);
		float[] expectedMatrix = matrixSource == "A21800" ? NinjaStageStreamState.StreamMatrix : NinjaStageStreamState.ClearMatrix;
		for (int i = 0; i < expectedMatrix.Length; i++)
			Assert.Equal(expectedMatrix[i], transformCalls[0].Matrix[i]);
	}
}
