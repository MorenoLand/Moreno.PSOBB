using PsoBB.Rendering;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden fixtures for the indexed Ninja strip builders and the constant-color pipeline state,
/// generated from the machine code.
/// </summary>
[Collection("Game state")]
public class NinjaIndexedStripBuilderGoldenTests
{
	private static readonly (string Fixture, Action<ushort[], uint[], Action<int, int, int>> Invoke)[] BuilderSpecs =
	[
		("00833064.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosStrips(idx, src, cb)),
		("00833168.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosUvStrips(idx, src, cb)),
		("00833284.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosNormStrips(idx, src, cb)),
		("008333CC.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosNormUvStrips(idx, src, cb)),
		("00833528.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildVertexPosColorStrips(idx, src, cb)),
		("00833610.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildVertexPosNormStrips(idx, src, cb)),
		("0083372C.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildVertexPosNormColorStrips(idx, src, cb)),
		("00833880.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildVertexPosNormColorUvStrips(idx, src, cb)),
		("008339D8.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosStripsAlternate(idx, src, cb)),
		("00833A70.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosUvStripsAlternate(idx, src, cb)),
		("00833B0C.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosNormStripsAlternate(idx, src, cb)),
		("00833BC4.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosNormUvStripsAlternate(idx, src, cb)),
		("00833C70.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosStripsWide(idx, src, cb)),
		("00833D00.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosTrailingStrips(idx, src, cb)),
		("00833DA0.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosNormColorStrips(idx, src, cb)),
		("00833E60.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildDiffusePosNormColorUvStrips(idx, src, cb)),
		("00833F10.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildAmbientPosStrips(idx, src, cb)),
		("00833FA8.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildAmbientPosUvStrips(idx, src, cb)),
		("00834044.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildAmbientPosNormColorStrips(idx, src, cb)),
		("008340FC.json", (idx, src, cb) => NinjaIndexedStripBuilder.BuildAmbientPosNormColorUvStrips(idx, src, cb)),
	];

	public static IEnumerable<object[]> BuilderStripVectors()
	{
		foreach ((string fixture, var invoke) in BuilderSpecs)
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
					vector.GetProperty("constantColor").GetUInt32(),
					vector.GetProperty("expectedWords").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
					vector.GetProperty("expectedTriangleCount").GetInt32(),
					vector.GetProperty("expectedStride").GetInt32(),
				];
			}
		}
	}

	[Theory]
	[MemberData(nameof(BuilderStripVectors))]
	public void BuilderStripMatchesTheMachineCode(
		string fixture,
		Action<ushort[], uint[], Action<int, int, int>> invoke,
		ushort[] indices,
		uint[] sourceWords,
		uint streamFlags,
		uint constantColor,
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
			NinjaMaterialState.ConstantDiffuseColor = 0x11AA33CC;
			NinjaMaterialState.AmbientMaterialColor = 0x55667788;
			_ = constantColor;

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

	public static IEnumerable<object[]> TextureBindVectors() => GoldenVectors.Load("00833018.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("streamFlags").GetUInt32(),
			vector.GetProperty("textureSlot").GetInt32(),
			vector.GetProperty("expectedState").GetInt32(),
			vector.GetProperty("expectedValue").GetInt32(),
			vector.GetProperty("expectedCalls").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(TextureBindVectors))]
	public void TextureBindMatchesTheMachineCode(uint streamFlags, int textureSlot, int expectedState, int expectedValue, int expectedCalls)
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		NinjaIndexedStripBuilder.ResetGlobals();
		try
		{
			NinjaColorState.StreamStateFlags = streamFlags;
			int callCount = 0;
			int lastState = 0;
			int lastValue = 0;
			NinjaIndexedStripBuilder.BindStripTexture(textureSlot, (state, value) =>
			{
				callCount++;
				lastState = state;
				lastValue = value;
			});
			Assert.Equal(expectedCalls, callCount);
			Assert.Equal(expectedState, lastState);
			Assert.Equal(expectedValue, lastValue);
		}
		finally
		{
			NinjaColorState.ResetGlobals();
			NinjaMaterialState.ResetGlobals();
		}
	}

	public static IEnumerable<object[]> MaterialColorVectors() => GoldenVectors.Load("00832C94.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("streamFlags").GetUInt32(),
			vector.GetProperty("lightingFlags").GetUInt32(),
			vector.GetProperty("ambientColor").GetUInt32(),
			vector.GetProperty("diffuseColor").GetUInt32(),
			vector.GetProperty("ambient").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("constantColorOut").GetUInt32(),
			vector.GetProperty("ambientColorOut").GetUInt32(),
			vector.GetProperty("materialFloats").EnumerateArray().Select(static e => e.GetSingle()).ToArray(),
			vector.GetProperty("materialPointer").GetUInt32(),
		});

	[Theory]
	[MemberData(nameof(MaterialColorVectors))]
	public void MaterialColorMatchesTheMachineCode(
		uint streamFlags,
		uint lightingFlags,
		uint ambientColor,
		uint diffuseColor,
		uint[] ambient,
		uint constantColorOut,
		uint ambientColorOut,
		float[] materialFloats,
		uint materialPointer)
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		try
		{
			NinjaColorState.StreamStateFlags = streamFlags;
			NinjaColorState.AmbientAlpha = BitConverter.UInt32BitsToSingle(ambient[0]);
			NinjaColorState.AmbientRed = BitConverter.UInt32BitsToSingle(ambient[1]);
			NinjaColorState.AmbientGreen = BitConverter.UInt32BitsToSingle(ambient[2]);
			NinjaColorState.AmbientBlue = BitConverter.UInt32BitsToSingle(ambient[3]);
			NinjaMaterialState.LightingModeFlags = lightingFlags;

			float[]? submitted = null;
			_ = NinjaMaterialState.ApplyMaterialColor(ambientColor, diffuseColor, floats => submitted = floats.ToArray());

			Assert.Equal(constantColorOut, NinjaMaterialState.ConstantDiffuseColor);
			Assert.Equal(ambientColorOut, NinjaMaterialState.AmbientMaterialColor);
			if (materialPointer != 0)
			{
				Assert.NotNull(submitted);
				Assert.Equal(materialFloats.Length, submitted!.Length);
				for (int i = 0; i < materialFloats.Length; i++)
					Assert.Equal(materialFloats[i], submitted[i]);
			}
			else
			{
				Assert.Null(submitted);
			}
		}
		finally
		{
			NinjaColorState.ResetGlobals();
			NinjaMaterialState.ResetGlobals();
		}
	}

	public static IEnumerable<object[]> BeginConstantColorVectors() => GoldenVectors.Load("00831E2C.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("lightingFlags").GetUInt32(),
			vector.GetProperty("ambient").EnumerateArray().Select(static e => e.GetUInt32()).ToArray(),
			vector.GetProperty("constantColorOut").GetUInt32(),
			vector.GetProperty("streamFlagsOut").GetUInt32(),
			vector.GetProperty("vertexColorModeOut").GetUInt32(),
			vector.GetProperty("expectedState").GetInt32(),
			vector.GetProperty("expectedValue").GetInt32(),
			vector.GetProperty("firstState").GetInt32(),
			vector.GetProperty("firstValue").GetInt32(),
		});

	[Theory]
	[MemberData(nameof(BeginConstantColorVectors))]
	public void BeginConstantColorStripsMatchesTheMachineCode(
		uint lightingFlags,
		uint[] ambient,
		uint constantColorOut,
		uint streamFlagsOut,
		uint vertexColorModeOut,
		int expectedState,
		int expectedValue,
		int firstState,
		int firstValue)
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		try
		{
			NinjaColorState.AmbientAlpha = BitConverter.UInt32BitsToSingle(ambient[0]);
			NinjaColorState.AmbientRed = BitConverter.UInt32BitsToSingle(ambient[1]);
			NinjaColorState.AmbientGreen = BitConverter.UInt32BitsToSingle(ambient[2]);
			NinjaColorState.AmbientBlue = BitConverter.UInt32BitsToSingle(ambient[3]);
			NinjaMaterialState.LightingModeFlags = lightingFlags;
			NinjaMaterialState.ConstantDiffuseColor = 0xDEADBEEF;

			int callCount = 0;
			int lastState = 0;
			int lastValue = 0;
			int observedFirstState = 0;
			int observedFirstValue = 0;
			NinjaMaterialState.BeginConstantColorStrips((state, value) =>
			{
				callCount++;
				if (callCount == 1)
				{
					observedFirstState = state;
					observedFirstValue = value;
				}
				lastState = state;
				lastValue = value;
			});

			Assert.Equal(2, callCount);
			Assert.Equal(firstState, observedFirstState);
			Assert.Equal(firstValue, observedFirstValue);
			Assert.Equal(expectedState, lastState);
			Assert.Equal(expectedValue, lastValue);
			Assert.Equal(constantColorOut, NinjaMaterialState.ConstantDiffuseColor);
			Assert.Equal(streamFlagsOut, NinjaColorState.StreamStateFlags);
			Assert.Equal(vertexColorModeOut, NinjaMaterialState.VertexColorMode);
		}
		finally
		{
			NinjaColorState.ResetGlobals();
			NinjaMaterialState.ResetGlobals();
		}
	}

	public static IEnumerable<object[]> ResetConstantColorVectors() => GoldenVectors.Load("00831DF4.json")
		.Select(vector => new object[]
		{
			vector.GetProperty("lightingFlags").GetUInt32(),
			vector.GetProperty("streamFlagsOut").GetUInt32(),
			vector.GetProperty("shadeIndexOut").GetInt32(),
			vector.GetProperty("drawPhaseOut").GetUInt32(),
			vector.GetProperty("vertexColorModeOut").GetUInt32(),
		});

	[Theory]
	[MemberData(nameof(ResetConstantColorVectors))]
	public void ResetConstantColorStateMatchesTheMachineCode(uint lightingFlags, uint streamFlagsOut, int shadeIndexOut, uint drawPhaseOut, uint vertexColorModeOut)
	{
		NinjaColorState.ResetGlobals();
		NinjaMaterialState.ResetGlobals();
		try
		{
			NinjaMaterialState.LightingModeFlags = lightingFlags;
			uint result = NinjaMaterialState.ResetConstantColorState();
			Assert.Equal(streamFlagsOut, result);
			Assert.Equal(streamFlagsOut, NinjaColorState.StreamStateFlags);
			Assert.Equal(shadeIndexOut, NinjaMaterialState.ActiveShadeIndex);
			Assert.Equal(drawPhaseOut, NinjaMaterialState.DrawPhase);
			Assert.Equal(vertexColorModeOut, NinjaMaterialState.VertexColorMode);
		}
		finally
		{
			NinjaColorState.ResetGlobals();
			NinjaMaterialState.ResetGlobals();
		}
	}
}
