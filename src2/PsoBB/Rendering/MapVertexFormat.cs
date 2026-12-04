namespace PsoBB.Rendering;

/// <summary>
/// Maps a map vertex-buffer format code to the Direct3D flexible vertex format the original renderer uploads.
/// </summary>
public static class MapVertexFormat
{
	[OriginalGlobal(0x00A218A0)]
	private static readonly uint[] Direct3DFormats = [0x002, 0x102, 0x012, 0x112, 0x042, 0x142, 0x052, 0x152];

	/// <summary>
	/// Converts a map format code to its flexible vertex format.
	/// </summary>
	/// <param name="mapFormat">The stored format code; the low byte selects the layout and the high bits are client flags.</param>
	/// <param name="direct3DFormat">The flexible vertex format passed to the renderer.</param>
	/// <returns><see langword="true"/> when the layout is one of the eight original formats.</returns>
	public static bool TryToDirect3D(uint mapFormat, out uint direct3DFormat)
	{
		int index = (int)(mapFormat & 0xFF);
		if ((uint)index >= (uint)Direct3DFormats.Length)
		{
			direct3DFormat = 0;
			return false;
		}
		direct3DFormat = Direct3DFormats[index];
		return true;
	}
}
