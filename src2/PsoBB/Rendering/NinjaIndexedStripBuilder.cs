namespace PsoBB.Rendering;

/// <summary>
/// Expands the indexed triangle strips of a Ninja chunk draw list into the shared primitive draw
/// buffer (<see cref="NinjaStripExpander.DrawBuffer"/>), stamping the constant material color into
/// every vertex before the strip is submitted.
/// </summary>
public static class NinjaIndexedStripBuilder
{
	/// <summary>Gets the Ninja texture slot handles read for the strip texture bind at <c>0x00A2193C</c>.</summary>
	[OriginalGlobal(0x00A2193C)]
	public static int[] TextureHandles { get; } = [0, 1, 3, 2, 1, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 0];

	/// <summary>Clears the shared primitive draw buffer the builders write into.</summary>
	public static void ResetGlobals() => NinjaStripExpander.ResetGlobals();

	/// <summary>
	/// Binds the Ninja texture of a chunk record through two render state updates when the texture
	/// strip flag is clear.
	/// </summary>
	/// <param name="textureSlot">The chunk record's texture slot.</param>
	/// <param name="submitRenderState">Receives each device render state update as (state, value).</param>
	[Original(0x00833018)]
	public static void BindStripTexture(int textureSlot, Action<int, int>? submitRenderState = null)
	{
		if ((NinjaColorState.StreamStateFlags & 4u) != 0)
			return;
		int handle = TextureHandles[textureSlot];
		submitRenderState?.Invoke(145, handle);
		submitRenderState?.Invoke(147, handle);
	}

	/// <summary>Expands indexed position-only strips with the constant diffuse color (<c>stride = 16</c>).</summary>
	[Original(0x00833064)]
	public static void BuildDiffusePosStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 3, [0, 1, 2, -1], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: true, indices.Length - 2, 16, submitStrip);

	/// <summary>Expands indexed position+UV strips with the constant diffuse color (<c>stride = 24</c> drawn at stride 20).</summary>
	[Original(0x00833168)]
	public static void BuildDiffusePosUvStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 5, [0, 1, 2, -1, 3, 4], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: false, 4 * ((24 * indices.Length) >> 2) / 20 - 2, 20, submitStrip);

	/// <summary>Expands indexed position+normal strips with the constant diffuse color (<c>stride = 28</c>).</summary>
	[Original(0x00833284)]
	public static void BuildDiffusePosNormStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 6, [0, 1, 2, 3, 4, 5, -1], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: true, indices.Length - 2, 28, submitStrip);

	/// <summary>Expands indexed position+normal+UV strips with the constant diffuse color (<c>stride = 36</c>).</summary>
	[Original(0x008333CC)]
	public static void BuildDiffusePosNormUvStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 8, [0, 1, 2, 3, 4, 5, -1, 6, 7], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: false, indices.Length - 2, 36, submitStrip);

	/// <summary>Expands indexed position+color strips, copying the source color (<c>stride = 16</c>).</summary>
	[Original(0x00833528)]
	public static void BuildVertexPosColorStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 4, [0, 1, 2, 3], 0, checkStreamCache: true, indices.Length - 2, 16, submitStrip);

	/// <summary>Expands indexed position+normal strips, copying the source words (<c>stride = 24</c>).</summary>
	[Original(0x00833610)]
	public static void BuildVertexPosNormStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 6, [0, 1, 2, 3, 4, 5], 0, checkStreamCache: false, indices.Length - 2, 24, submitStrip);

	/// <summary>Expands indexed position+normal+color strips, copying the source words (<c>stride = 28</c>).</summary>
	[Original(0x0083372C)]
	public static void BuildVertexPosNormColorStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 7, [0, 1, 2, 3, 4, 5, 6], 0, checkStreamCache: true, indices.Length - 2, 28, submitStrip);

	/// <summary>Expands indexed position+normal+color+UV strips, copying the source words (<c>stride = 36</c>).</summary>
	[Original(0x00833880)]
	public static void BuildVertexPosNormColorUvStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 9, [0, 1, 2, 3, 4, 5, 6, 7, 8], 0, checkStreamCache: false, indices.Length - 2, 36, submitStrip);

	/// <summary>Expands indexed position-only strips with the constant diffuse color, walking one index at a time (<c>stride = 16</c>).</summary>
	[Original(0x008339D8)]
	public static void BuildDiffusePosStripsAlternate(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 3, [0, 1, 2, -1], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: true, indices.Length - 2, 16, submitStrip);

	/// <summary>Expands indexed position+UV strips with the constant diffuse color, walking one index at a time (<c>stride = 24</c>).</summary>
	[Original(0x00833A70)]
	public static void BuildDiffusePosUvStripsAlternate(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 5, [0, 1, 2, -1, 3, 4], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: false, indices.Length - 2, 24, submitStrip);

	/// <summary>Expands indexed position+normal strips with the constant diffuse color, walking one index at a time (<c>stride = 28</c>).</summary>
	[Original(0x00833B0C)]
	public static void BuildDiffusePosNormStripsAlternate(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 6, [0, 1, 2, 3, 4, 5, -1], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: true, indices.Length - 2, 28, submitStrip);

	/// <summary>Expands indexed position+normal+UV strips with the constant diffuse color, walking one index at a time (<c>stride = 36</c>).</summary>
	[Original(0x00833BC4)]
	public static void BuildDiffusePosNormUvStripsAlternate(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 8, [0, 1, 2, 3, 4, 5, -1, 6, 7], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: false, indices.Length - 2, 36, submitStrip);

	/// <summary>Expands indexed strips from a sixteen-byte source that reads only the position, with the constant diffuse color (<c>stride = 16</c>).</summary>
	[Original(0x00833C70)]
	public static void BuildDiffusePosStripsWide(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 4, [0, 1, 2, -1], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: true, indices.Length - 2, 16, submitStrip);

	/// <summary>Expands indexed strips that keep the source position and two of the four trailing words, with the constant diffuse color (<c>stride = 24</c>).</summary>
	[Original(0x00833D00)]
	public static void BuildDiffusePosTrailingStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 6, [0, 1, 2, -1, 4, 5], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: false, indices.Length - 2, 24, submitStrip);

	/// <summary>Expands indexed position+normal strips whose source color is replaced by the constant diffuse color (<c>stride = 28</c>).</summary>
	[Original(0x00833DA0)]
	public static void BuildDiffusePosNormColorStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 7, [0, 1, 2, 3, 4, 5, -1], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: true, indices.Length - 2, 28, submitStrip);

	/// <summary>Expands indexed position+normal strips with the ambient-lit material color (<c>stride = 28</c>).</summary>
	[Original(0x00834044)]
	public static void BuildAmbientPosNormColorStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 6, [0, 1, 2, 3, 4, 5, -1], NinjaMaterialState.AmbientMaterialColor, checkStreamCache: true, indices.Length - 2, 28, submitStrip);

	/// <summary>Expands indexed position+normal+color+UV strips with the ambient-lit material color (<c>stride = 36</c>).</summary>
	[Original(0x008340FC)]
	public static void BuildAmbientPosNormColorUvStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 8, [0, 1, 2, 3, 4, 5, -1, 6, 7], NinjaMaterialState.AmbientMaterialColor, checkStreamCache: false, indices.Length - 2, 36, submitStrip);

	/// <summary>Expands indexed position+normal+color+UV strips whose source color is replaced by the constant diffuse color (<c>stride = 36</c>).</summary>
	[Original(0x00833E60)]
	public static void BuildDiffusePosNormColorUvStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 9, [0, 1, 2, 3, 4, 5, -1, 7, 8], NinjaMaterialState.ConstantDiffuseColor, checkStreamCache: false, indices.Length - 2, 36, submitStrip);

	/// <summary>Expands indexed position-only strips with the ambient-lit material color (<c>stride = 16</c>).</summary>
	[Original(0x00833F10)]
	public static void BuildAmbientPosStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 3, [0, 1, 2, -1], NinjaMaterialState.AmbientMaterialColor, checkStreamCache: true, indices.Length - 2, 16, submitStrip);

	/// <summary>Expands indexed position+UV strips with the ambient-lit material color (<c>stride = 24</c>).</summary>
	[Original(0x00833FA8)]
	public static void BuildAmbientPosUvStrips(ReadOnlySpan<ushort> indices, ReadOnlySpan<uint> sourceWords, Action<int, int, int>? submitStrip = null) =>
		BuildStrips(indices, sourceWords, 5, [0, 1, 2, -1, 3, 4], NinjaMaterialState.AmbientMaterialColor, checkStreamCache: false, indices.Length - 2, 24, submitStrip);

	private static void BuildStrips(
		ReadOnlySpan<ushort> indices,
		ReadOnlySpan<uint> sourceWords,
		int sourceStrideWords,
		ReadOnlySpan<int> outputMap,
		uint constantColor,
		bool checkStreamCache,
		int triangleCount,
		int strideBytes,
		Action<int, int, int>? submitStrip)
	{
		if (checkStreamCache && (NinjaColorState.StreamStateFlags & 2u) == 0)
			NinjaColorState.ClearStreamBinding(0);
		int dst = 0;
		for (int i = 0; i < indices.Length; i++)
		{
			int src = indices[i] * sourceStrideWords;
			for (int slot = 0; slot < outputMap.Length; slot++)
			{
				int word = outputMap[slot];
				NinjaStripExpander.DrawBuffer[dst + slot] = word < 0 ? constantColor : sourceWords[src + word];
			}
			dst += outputMap.Length;
		}
		submitStrip?.Invoke(5, triangleCount, strideBytes);
	}
}
