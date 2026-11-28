namespace PsoBB.Data;

/// <summary>
/// Builds and applies the 256-byte forward and inverse Fisher-Yates block permutation tables used for save/card ciphering
/// (<c>0x00763400</c>, <c>0x007637F0</c>, <c>0x007638A4</c>).
/// </summary>
public static class SavePermutationCipher
{
	/// <summary>Size in bytes of one permutation block and substitution table.</summary>
	public const int BlockSize = 256;

	/// <summary>Gets the 256-byte forward block permutation S-box (<c>0x00A9ADC0</c>).</summary>
	[OriginalGlobal(0x00A9ADC0)]
	public static byte[] ForwardBox { get; } = new byte[BlockSize];

	/// <summary>Gets the 256-byte inverse block permutation S-box (<c>0x00A9AEC0</c>).</summary>
	[OriginalGlobal(0x00A9AEC0)]
	public static byte[] InverseBox { get; } = new byte[BlockSize];

	/// <summary>
	/// Resets both S-box buffers to zero.
	/// </summary>
	public static void ResetGlobals()
	{
		Array.Clear(ForwardBox);
		Array.Clear(InverseBox);
	}

	/// <summary>
	/// Initializes <see cref="ForwardBox"/> and <see cref="InverseBox"/> using <paramref name="cipher"/> (<c>0x00763400</c>).
	/// </summary>
	/// <param name="cipher">Seeded key-stream generator used to shuffle byte indices.</param>
	[Original(0x00763400)]
	public static void InitializeTables(PrcCipher cipher)
	{
		ArgumentNullException.ThrowIfNull(cipher);
		for (int i = 0; i < BlockSize; i++)
			ForwardBox[i] = unchecked((byte)i);

		int remaining = BlockSize;
		for (int i = BlockSize - 1; i >= 0; i--)
		{
			uint pick = (uint)((remaining * (cipher.NextWord() >> 16)) >> 16);
			remaining--;

			byte selected = ForwardBox[pick];
			ForwardBox[pick] = ForwardBox[i];
			ForwardBox[i] = selected;
			InverseBox[selected] = unchecked((byte)i);
		}
	}

	/// <summary>
	/// Applies <see cref="ForwardBox"/> across every full 256-byte block of <paramref name="source"/> into <paramref name="destination"/> (<c>0x007637F0</c>).
	/// </summary>
	/// <param name="source">Source plaintext buffer.</param>
	/// <param name="destination">Destination ciphertext buffer (must be at least <paramref name="source"/> length).</param>
	[Original(0x007637F0)]
	public static void EncryptBlocks(ReadOnlySpan<byte> source, Span<byte> destination) =>
		PermuteBlocks(ForwardBox, source, destination);

	/// <summary>
	/// Applies <see cref="InverseBox"/> across every full 256-byte block of <paramref name="source"/> into <paramref name="destination"/> (<c>0x007638A4</c>).
	/// </summary>
	/// <param name="source">Source ciphertext buffer.</param>
	/// <param name="destination">Destination plaintext buffer (must be at least <paramref name="source"/> length).</param>
	[Original(0x007638A4)]
	public static void DecryptBlocks(ReadOnlySpan<byte> source, Span<byte> destination) =>
		PermuteBlocks(InverseBox, source, destination);

	private static void PermuteBlocks(ReadOnlySpan<byte> table, ReadOnlySpan<byte> source, Span<byte> destination)
	{
		source.CopyTo(destination);
		int blockCount = source.Length >> 8;
		for (int block = 0; block < blockCount; block++)
		{
			int baseOffset = block * BlockSize;
			for (int i = 0; i < BlockSize; i++)
				destination[baseOffset + table[i]] = source[baseOffset + i];
		}
	}
}
