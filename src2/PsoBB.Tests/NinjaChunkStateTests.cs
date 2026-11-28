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
		NinjaStreamBindState.ResetGlobals();
		NinjaStreamBindState.GetTransform = null;
	}

	public void Dispose()
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		NinjaChunkState.ResetGlobals();
		NinjaStageStreamState.ResetGlobals();
		NinjaStreamBindState.ResetGlobals();
		NinjaStreamBindState.GetTransform = null;
	}

	private static Matrix4x4 ToMatrix(float[] values) => new(
		values[0], values[1], values[2], values[3],
		values[4], values[5], values[6], values[7],
		values[8], values[9], values[10], values[11],
		values[12], values[13], values[14], values[15]);

	private static float[] ToArray(Matrix4x4 m) =>
	[
		m.M11, m.M12, m.M13, m.M14,
		m.M21, m.M22, m.M23, m.M24,
		m.M31, m.M32, m.M33, m.M34,
		m.M41, m.M42, m.M43, m.M44,
	];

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
					(state, matrix) => transformCalls.Add((state, new float[] { matrix.M11, matrix.M12, matrix.M13, matrix.M14, matrix.M21, matrix.M22, matrix.M23, matrix.M24, matrix.M31, matrix.M32, matrix.M33, matrix.M34, matrix.M41, matrix.M42, matrix.M43, matrix.M44 })));
				break;
			case "00835DE8.json":
				NinjaStageStreamState.ClearStageStreamMatrix(
					stage,
					(s, t, v) => stageCalls.Add([s, t, v]),
					(state, matrix) => transformCalls.Add((state, new float[] { matrix.M11, matrix.M12, matrix.M13, matrix.M14, matrix.M21, matrix.M22, matrix.M23, matrix.M24, matrix.M31, matrix.M32, matrix.M33, matrix.M34, matrix.M41, matrix.M42, matrix.M43, matrix.M44 })));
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
			(state, matrix) => transformCalls.Add((state, new float[] { matrix.M11, matrix.M12, matrix.M13, matrix.M14, matrix.M21, matrix.M22, matrix.M23, matrix.M24, matrix.M31, matrix.M32, matrix.M33, matrix.M34, matrix.M41, matrix.M42, matrix.M43, matrix.M44 })));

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

	public static IEnumerable<object[]> SetStageStreamMatrixAlternateVectors() => GoldenVectors.Load("00835CFC.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("stage").GetInt32(),
			vector.GetProperty("matrix").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("transformState").GetInt32(),
			vector.GetProperty("transformMatrix").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
		});

	[Theory]
	[MemberData(nameof(SetStageStreamMatrixAlternateVectors))]
	public void SetStageStreamMatrixAlternateMatchesTheMachineCode(
		int stage,
		float[] matrix,
		int[][] stageStates,
		int transformState,
		float[] transformMatrix)
	{
		List<int[]> stageCalls = new();
		List<(int State, float[] Matrix)> transformCalls = new();

		NinjaStageStreamState.SetStageStreamMatrixAlternate(
			stage,
			ToMatrix(matrix),
			(s, t, v) => stageCalls.Add([s, t, v]),
			(s, m) => transformCalls.Add((s, ToArray(m))));

		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		Assert.Single(transformCalls);
		Assert.Equal(transformState, transformCalls[0].State);
		for (int i = 0; i < transformMatrix.Length; i++)
			Assert.Equal(transformMatrix[i], transformCalls[0].Matrix[i], 4);
	}

	public static IEnumerable<object[]> CombineStageStreamMatrixVectors() => GoldenVectors.Load("00835D6C.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("stage").GetInt32(),
			vector.GetProperty("matrix").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
			vector.GetProperty("currentMatrix").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("transformState").GetInt32(),
			vector.GetProperty("transformMatrix").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
		});

	[Theory]
	[MemberData(nameof(CombineStageStreamMatrixVectors))]
	public void CombineStageStreamMatrixMatchesTheMachineCode(
		int stage,
		float[] matrix,
		float[] currentMatrix,
		int[][] stageStates,
		int transformState,
		float[] transformMatrix)
	{
		List<int> queriedStates = new();
		List<int[]> stageCalls = new();
		List<(int State, float[] Matrix)> transformCalls = new();

		NinjaStageStreamState.CombineStageStreamMatrix(
			stage,
			ToMatrix(matrix),
			state =>
			{
				queriedStates.Add(state);
				return ToMatrix(currentMatrix);
			},
			(s, t, v) => stageCalls.Add([s, t, v]),
			(s, m) => transformCalls.Add((s, ToArray(m))));

		Assert.Equal([transformState], queriedStates);
		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		Assert.Single(transformCalls);
		Assert.Equal(transformState, transformCalls[0].State);
		for (int i = 0; i < transformMatrix.Length; i++)
			Assert.Equal(transformMatrix[i], transformCalls[0].Matrix[i], 4);
	}

	public static IEnumerable<object[]> BindVertexStreamVectors() => GoldenVectors.Load("00839934.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("stage").GetInt32(),
			vector.GetProperty("cached").GetInt32(),
			vector.GetProperty("streamCalls").GetInt32(),
			vector.GetProperty("streamArgs").EnumerateArray().Select(static e => e.GetInt32()).ToArray(),
			vector.GetProperty("indexCalls").GetInt32(),
			vector.GetProperty("indexHandle").GetInt32(),
			vector.GetProperty("bindingsOut").EnumerateArray().Select(static e => e.GetInt32()).ToArray(),
			vector.GetProperty("handleSet").EnumerateArray().Select(static e => e.GetBoolean()).ToArray(),
			vector.GetProperty("indexBufferIdOut").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(BindVertexStreamVectors))]
	public void BindVertexStreamMatchesTheMachineCode(
		int stage,
		int cached,
		int streamCalls,
		int[] streamArgs,
		int indexCalls,
		int indexHandle,
		int[] bindingsOut,
		bool[] handleSet,
		int indexBufferIdOut)
	{
		NinjaColorState.CachedStreamBindings[0] = cached;
		NinjaColorState.CachedStreamBindings[1] = cached;
		NinjaColorState.CachedStreamBindings[2] = 0;
		NinjaColorState.CachedStreamBindings[3] = 0;
		NinjaStreamBindState.IndexBufferTable[0] = 0x456;
		NinjaStreamBindState.IndexBufferTable[1] = 0x789;
		NinjaStreamRecord record = new() { Id = 0x123, IndexBufferId = 0x456, Stride = 32, Width = 128, Height = 64 };
		NinjaStreamBindState.Register(1, record);

		List<int[]> streams = new();
		List<int> indices = new();
		NinjaStreamBindState.BindVertexStream(stage, record, 1, (s, stride) => streams.Add([s, stride]), h => indices.Add(h));

		Assert.Equal(streamCalls, streams.Count);
		if (streamCalls > 0)
			Assert.Equal(streamArgs, streams[0]);
		Assert.Equal(indexCalls, indices.Count);
		if (indexCalls > 0)
			Assert.Equal(indexHandle, indices[0]);
		Assert.Equal(bindingsOut, NinjaColorState.CachedStreamBindings);
		Assert.Equal(handleSet, NinjaColorState.CachedStreamHandles.Select(static h => h != 0).ToArray());
		Assert.Equal(indexBufferIdOut, NinjaStreamBindState.IndexBufferId);
	}

	public static IEnumerable<object[]> SetIndexBufferVectors() => GoldenVectors.Load("0083997C.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("indexBufferId").GetInt32(),
			vector.GetProperty("indexCalls").GetInt32(),
			vector.GetProperty("indexHandle").GetInt32(),
			vector.GetProperty("indexBufferIdOut").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(SetIndexBufferVectors))]
	public void SetIndexBufferMatchesTheMachineCode(int indexBufferId, int indexCalls, int indexHandle, int indexBufferIdOut)
	{
		NinjaStreamBindState.IndexBufferTable[0] = 0x456;
		NinjaStreamBindState.IndexBufferTable[1] = 0x789;
		List<int> indices = new();

		NinjaStreamBindState.SetIndexBuffer(indexBufferId, h => indices.Add(h));

		Assert.Equal(indexCalls, indices.Count);
		if (indexCalls > 0)
			Assert.Equal(indexHandle, indices[0]);
		Assert.Equal(indexBufferIdOut, NinjaStreamBindState.IndexBufferId);
	}

	public static IEnumerable<object[]> BindChunkStreamTextureVectors() => GoldenVectors.Load("00839838.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("stage").GetInt32(),
			vector.GetProperty("bindFlags").GetUInt32(),
			vector.GetProperty("streamFlag").GetUInt32(),
			vector.GetProperty("returnValue").GetBoolean(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("streamArgs").EnumerateArray().Select(static e => e.GetInt32()).ToArray(),
			vector.GetProperty("indexCalls").GetInt32(),
			vector.GetProperty("transformState").GetInt32(),
			vector.GetProperty("transformMatrix").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
			vector.GetProperty("transformCalls").GetInt32(),
			vector.GetProperty("aspectMatrixOut").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
		});

	[Theory]
	[MemberData(nameof(BindChunkStreamTextureVectors))]
	public void BindChunkStreamTextureMatchesTheMachineCode(
		int stage,
		uint bindFlags,
		uint streamFlag,
		bool returnValue,
		int[][] stageStates,
		int[] streamArgs,
		int indexCalls,
		int transformState,
		float[] transformMatrix,
		int transformCalls,
		float[] aspectMatrixOut)
	{
		NinjaStreamRecord rec0 = new() { Id = 0x123, IndexBufferId = 0x456, Stride = 32, Flags = 0, Width = 128, Height = 64 };
		NinjaStreamRecord rec1 = new() { Id = 0x111, IndexBufferId = 0x222, Stride = 32, Flags = 0x10000, Width = 64, Height = 32 };
		NinjaStreamBindState.Register(0x123, rec0);
		NinjaStreamBindState.Register(0x111, rec1);
		NinjaColorState.CachedStreamHandles[0] = 0x123;
		NinjaStreamBindState.TextureRecords[0] = rec0;
		NinjaStreamBindState.TextureRecords[1] = rec1;
		NinjaStreamBindState.BindFlags = bindFlags;
		NinjaStreamBindState.TextureStreamFlags[0] = streamFlag;
		NinjaStreamBindState.TextureStreamFlags[1] = streamFlag;
		float[] texMatrix = [0.5f, 0f, 0f, 0f, 0f, 0.5f, 0f, 0f, 0f, 0f, 1.0f, 0f, 0.25f, 0.25f, 0f, 1.0f];
		Array.Copy(texMatrix, 0, NinjaStreamBindState.TextureMatrices, 0, 16);
		Array.Copy(texMatrix, 0, NinjaStreamBindState.TextureMatrices, 16, 16);
		NinjaStreamBindState.IndexBufferTable[0] = 0x456;
		NinjaStreamBindState.IndexBufferTable[1] = 0x789;
		NinjaStreamBindState.AspectMatrix = new(1.0f, 0f, 0f, 0f, 0f, 1.0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
		float[] current = [1.0f, 0f, 0f, 0f, 0f, 1.0f, 0f, 0f, 0f, 0f, 1.0f, 0f, 0.5f, 0.5f, 0f, 1.0f];
		NinjaStreamBindState.GetTransform = _ => ToMatrix(current);

		List<int[]> streams = new();
		List<int> indices = new();
		List<int[]> stageCalls = new();
		List<(int State, float[] Matrix)> transformList = new();
		bool result = NinjaStreamBindState.BindChunkTexture(
			stage,
			stage,
			(s, stride) => streams.Add([s, stride]),
			h => indices.Add(h),
			(s, t, v) => stageCalls.Add([s, t, v]),
			(s, m) => transformList.Add((s, ToArray(m))));

		Assert.Equal(returnValue, result);
		Assert.Single(streams);
		Assert.Equal(streamArgs, streams[0]);
		Assert.Equal(indexCalls, indices.Count);
		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		Assert.Equal(transformCalls, transformList.Count);
		if (transformCalls > 0)
		{
			Assert.Equal(transformState, transformList[0].State);
			for (int i = 0; i < transformMatrix.Length; i++)
				Assert.Equal(transformMatrix[i], transformList[0].Matrix[i], 4);
		}
		float[] actualAspect = ToArray(NinjaStreamBindState.AspectMatrix);
		for (int i = 0; i < aspectMatrixOut.Length; i++)
			Assert.Equal(aspectMatrixOut[i], actualAspect[i], 4);
	}

	public static IEnumerable<object[]> SetRenderPathModeStateVectors() => GoldenVectors.Load("008363EC.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("mode").GetInt32(),
			vector.GetProperty("renderStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
		});

	[Theory]
	[MemberData(nameof(SetRenderPathModeStateVectors))]
	public void SetRenderPathModeStateMatchesTheMachineCode(int mode, int[][] renderStates, int[][] stageStates)
	{
		NinjaChunkState.StageSelector = 1;
		NinjaChunkState.StateValue = 9;
		List<int[]> stateCalls = new();
		List<int[]> stageCalls = new();

		NinjaChunkState.SetRenderPathModeState(mode, (s, v) => stateCalls.Add([s, v]), (s, t, v) => stageCalls.Add([s, t, v]));

		Assert.Equal(renderStates.Length, stateCalls.Count);
		for (int i = 0; i < renderStates.Length; i++)
			Assert.Equal(renderStates[i], stateCalls[i]);
		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
	}

	public static IEnumerable<object[]> TransitionRenderPathModeVectors() => GoldenVectors.Load("008362F0.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("initial").GetInt32(),
			vector.GetProperty("mode").GetInt32(),
			vector.GetProperty("renderStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("stageStates").EnumerateArray()
				.Select(static row => row.EnumerateArray().Select(static e => e.GetInt32()).ToArray()).ToArray(),
			vector.GetProperty("modeOut").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(TransitionRenderPathModeVectors))]
	public void TransitionRenderPathModeMatchesTheMachineCode(int initial, int mode, int[][] renderStates, int[][] stageStates, int modeOut)
	{
		NinjaChunkState.StageSelector = 1;
		NinjaChunkState.StateValue = 9;
		NinjaChunkState.RenderPathMode = initial;
		List<int[]> stateCalls = new();
		List<int[]> stageCalls = new();

		NinjaChunkState.TransitionRenderPathMode(mode, (s, v) => stateCalls.Add([s, v]), (s, t, v) => stageCalls.Add([s, t, v]));

		Assert.Equal(renderStates.Length, stateCalls.Count);
		for (int i = 0; i < renderStates.Length; i++)
			Assert.Equal(renderStates[i], stateCalls[i]);
		Assert.Equal(stageStates.Length, stageCalls.Count);
		for (int i = 0; i < stageStates.Length; i++)
			Assert.Equal(stageStates[i], stageCalls[i]);
		Assert.Equal(modeOut, NinjaChunkState.RenderPathMode);
	}
}
