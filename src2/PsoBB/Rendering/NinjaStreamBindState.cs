namespace PsoBB.Rendering;

using PsoBB.Mathematics;

/// <summary>
/// A Ninja chunk vertex-stream record: the device stream identity, its index buffer, the per-vertex
/// stride, and the record dimensions the texture aspect corrections sample.
/// </summary>
public sealed class NinjaStreamRecord
{
	/// <summary>Gets or sets the stream identity compared against the cached binding at +0.</summary>
	public int Id { get; set; }

	/// <summary>Gets or sets the index-buffer identifier bound alongside the stream at +4.</summary>
	public int IndexBufferId { get; set; }

	/// <summary>Gets or sets the per-vertex stride passed to the device stream bind at +8.</summary>
	public int Stride { get; set; }

	/// <summary>Gets or sets the record flags word at +16; bit 0x10000 marks an opaque record.</summary>
	public uint Flags { get; set; }

	/// <summary>Gets or sets the first record dimension sampled at +20.</summary>
	public int Width { get; set; }

	/// <summary>Gets or sets the second record dimension sampled at +24.</summary>
	public int Height { get; set; }
}

/// <summary>
/// Binds Ninja chunk vertex streams, index buffers, and chunk textures to the device, tracking the
/// cached bindings so unchanged streams are not re-bound.
/// </summary>
/// <remarks>
/// The original stores stream record pointers in <c>0x00ACD550</c>; the port keeps the record handle
/// there and resolves records through <see cref="Records"/>.
/// </remarks>
public static class NinjaStreamBindState
{
	/// <summary>Gets the index-buffer lookup rows at <c>0x00AD46C0</c>: two hundred fifty-six rows of identifier, device handle, and reserved word.</summary>
	[OriginalGlobal(0x00AD46C0)]
	public static int[] IndexBufferTable { get; } = new int[768];

	/// <summary>Gets or sets the bound index-buffer identifier at <c>0x00ACD560</c>.</summary>
	[OriginalGlobal(0x00ACD560)]
	public static int IndexBufferId { get; set; }

	/// <summary>Gets or sets the stream bind flags at <c>0x00ACD564</c>: bit 4 suppresses stream binds, bit 8 gates the stage-zero matrix path, and bit 0x10 gates the stage-one aspect path.</summary>
	[OriginalGlobal(0x00ACD564)]
	public static uint BindFlags { get; set; }

	/// <summary>Gets the chunk texture stream records at <c>0x00ACD568</c>, indexed by texture slot.</summary>
	[OriginalGlobal(0x00ACD568)]
	public static NinjaStreamRecord?[] TextureRecords { get; } = new NinjaStreamRecord?[16];

	/// <summary>Gets the per-texture-slot stream matrices at <c>0x00ACD578</c>, sixteen floats per slot.</summary>
	[OriginalGlobal(0x00ACD578)]
	public static float[] TextureMatrices { get; } = new float[16 * 16];

	/// <summary>Gets the per-texture-slot stream flags at <c>0x00ACD57C</c>.</summary>
	[OriginalGlobal(0x00ACD57C)]
	public static uint[] TextureStreamFlags { get; } = new uint[16];

	private static readonly Dictionary<int, NinjaStreamRecord> Records = new();

	/// <summary>
	/// Registers a stream record under a handle so the bind helpers can resolve it.
	/// </summary>
	/// <param name="handle">The handle stored in the cached stream handle table.</param>
	/// <param name="record">The stream record the handle resolves to.</param>
	public static void Register(int handle, NinjaStreamRecord record) => Records[handle] = record;

	/// <summary>
	/// Clears the registered stream records.
	/// </summary>
	public static void ResetRecords() => Records.Clear();

	/// <summary>
	/// Resets the stream bind globals to their shipped values.
	/// </summary>
	public static void ResetGlobals()
	{
		Array.Clear(IndexBufferTable);
		IndexBufferId = 0;
		BindFlags = 0;
		Array.Clear(TextureRecords);
		Array.Clear(TextureMatrices);
		Array.Clear(TextureStreamFlags);
		ResetRecords();
	}

	/// <summary>
	/// Binds a chunk vertex stream when its identity differs from the cached binding, then binds the
	/// record's index buffer.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="record">The stream record to bind.</param>
	/// <param name="handle">The handle the record is registered under.</param>
	/// <param name="submitStreamSource">Receives each device stream bind as (stage, stride).</param>
	/// <param name="submitIndexBuffer">Receives the device index-buffer handle.</param>
	[Original(0x00839934)]
	public static void BindVertexStream(
		int stage,
		NinjaStreamRecord record,
		int handle,
		Action<int, int>? submitStreamSource,
		Action<int>? submitIndexBuffer)
	{
		if ((BindFlags & 4u) != 0)
			return;
		if (record.Id == NinjaColorState.CachedStreamBindings[stage])
			return;
		NinjaColorState.CachedStreamHandles[stage] = handle;
		submitStreamSource?.Invoke(stage, record.Stride);
		NinjaColorState.CachedStreamBindings[stage] = record.Id;
		SetIndexBuffer(record.IndexBufferId, submitIndexBuffer);
	}

	/// <summary>
	/// Binds the index buffer whose identifier appears in the lookup table and records it as active.
	/// </summary>
	/// <param name="indexBufferId">The index-buffer identifier to search for.</param>
	/// <param name="submitIndexBuffer">Receives the device index-buffer handle.</param>
	[Original(0x0083997C)]
	public static void SetIndexBuffer(int indexBufferId, Action<int>? submitIndexBuffer)
	{
		if (indexBufferId == -1)
			return;
		for (int row = 0; row < 256; row++)
		{
			int baseIndex = row * 3;
			if (IndexBufferTable[baseIndex] == indexBufferId)
			{
				submitIndexBuffer?.Invoke(IndexBufferTable[baseIndex + 1]);
				IndexBufferId = indexBufferId;
				return;
			}
		}
	}

	/// <summary>
	/// Binds a chunk texture's stream and applies the stage-specific matrix corrections: stage one
	/// samples the surface aspect when the aspect flag is set, and stage zero binds the texture's
	/// stream matrix when the texture stream flag is set.
	/// </summary>
	/// <param name="stage">The stream stage index.</param>
	/// <param name="textureId">The chunk texture slot.</param>
	/// <param name="submitStreamSource">Receives each device stream bind as (stage, stride).</param>
	/// <param name="submitIndexBuffer">Receives the device index-buffer handle.</param>
	/// <param name="submitStageState">Receives each texture stage state update as (stage, type, value).</param>
	/// <param name="submitTransform">Receives each transform update as (state, matrix).</param>
	/// <returns><see langword="true"/> when the texture record's flag bit 0x10000 is clear.</returns>
	[Original(0x00839838)]
	public static bool BindChunkTexture(
		int stage,
		int textureId,
		Action<int, int>? submitStreamSource,
		Action<int>? submitIndexBuffer,
		Action<int, int, int>? submitStageState,
		Action<int, Matrix4x4>? submitTransform)
	{
		NinjaStreamRecord record = TextureRecords[textureId] ?? new NinjaStreamRecord();
		int handle = record.Id != 0 ? record.Id : textureId + 1;
		Records[handle] = record;
		BindVertexStream(stage, record, handle, submitStreamSource, submitIndexBuffer);
		if (stage != 0)
		{
			if (stage == 1
				&& (BindFlags & 0x10u) != 0
				&& Records.TryGetValue(NinjaColorState.CachedStreamHandles[1], out NinjaStreamRecord? surface)
				&& Records.TryGetValue(NinjaColorState.CachedStreamHandles[0], out NinjaStreamRecord? stream))
			{
				float aspectX = (float)(((double)surface.Width + AspectCorrections[surface.Width < 0 ? 1 : 0]) / ((double)stream.Width + AspectCorrections[stream.Width < 0 ? 1 : 0]));
				float aspectY = (float)(((double)surface.Height + AspectCorrections[surface.Height < 0 ? 1 : 0]) / ((double)stream.Height + AspectCorrections[stream.Height < 0 ? 1 : 0]));
				Matrix4x4 aspect = new(aspectX, 0f, 0f, 0f, 0f, aspectY, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
				AspectMatrix = aspect;
				NinjaStageStreamState.CombineStageStreamMatrix(
					0,
					aspect,
					state => GetTransform?.Invoke(state) ?? default,
					submitStageState,
					submitTransform);
			}
		}
		else if ((BindFlags & 8u) != 0)
		{
			int baseIndex = textureId * 16;
			if (TextureStreamFlags[textureId] != 0)
			{
				Matrix4x4 textureMatrix = new(
					TextureMatrices[baseIndex],
					TextureMatrices[baseIndex + 1],
					TextureMatrices[baseIndex + 2],
					TextureMatrices[baseIndex + 3],
					TextureMatrices[baseIndex + 4],
					TextureMatrices[baseIndex + 5],
					TextureMatrices[baseIndex + 6],
					TextureMatrices[baseIndex + 7],
					TextureMatrices[baseIndex + 8],
					TextureMatrices[baseIndex + 9],
					TextureMatrices[baseIndex + 10],
					TextureMatrices[baseIndex + 11],
					TextureMatrices[baseIndex + 12],
					TextureMatrices[baseIndex + 13],
					TextureMatrices[baseIndex + 14],
					TextureMatrices[baseIndex + 15]);
				NinjaStageStreamState.SetStageStreamMatrixAlternate(0, textureMatrix, submitStageState, submitTransform);
			}
			else
			{
				NinjaStageStreamState.ClearStageStreamMatrix(0, submitStageState, submitTransform);
			}
		}

		return (record.Flags & 0x10000u) == 0;
	}

	/// <summary>Gets or sets the aspect-ratio matrix sampled at <c>0x00A21AA0</c>.</summary>
	[OriginalGlobal(0x00A21AA0)]
	public static Matrix4x4 AspectMatrix { get; set; }

	/// <summary>Gets the signed integer correction table at <c>0x0098AAA8</c>.</summary>
	[OriginalGlobal(0x0098AAA8)]
	public static double[] AspectCorrections { get; } = [0.0, 4294967296.0];

	/// <summary>Gets or sets the delegate that returns the current transform for a state; the machine reads it through device vtable slot 152.</summary>
	public static Func<int, Matrix4x4>? GetTransform { get; set; }
}
