using System.Buffers.Binary;

namespace PsoBB.Data;

/// <summary>
/// Decompresses length-prefixed 4096-byte ring-buffer LZSS packets used by game network and asset blobs (<c>0x007A59D4</c>).
/// </summary>
public sealed class LzssCodec
{
	/// <summary>Ring buffer capacity in bytes.</summary>
	public const int RingBufferSize = 4096;

	/// <summary>Initial write cursor within the zeroed ring buffer (<c>4096 - 18</c>).</summary>
	public const int InitialRingOffset = 4078;

	private const int HeaderSize = 8;
	private const int RingMask = RingBufferSize - 1;
	private const int MinMatchLength = 3;

	private readonly byte[] _ring = new byte[RingBufferSize];

	/// <summary>
	/// Decompresses a length-prefixed LZSS packet (<c>[int uncompressedSize, int compressedSize, payload...]</c>) into
	/// <paramref name="destination"/> (<c>0x007A59D4</c>).
	/// </summary>
	/// <param name="source">Packet starting with 8-byte uncompressed/compressed size header.</param>
	/// <param name="destination">Output buffer receiving decompressed bytes.</param>
	/// <returns>The number of decompressed bytes written (matching the header uncompressed length).</returns>
	[Original(0x007A59D4)]
	public int Decompress(ReadOnlySpan<byte> source, Span<byte> destination)
	{
		if (source.Length < HeaderSize)
			throw new InvalidDataException("LZSS packet is shorter than 8-byte header.");

		int expectedLength = BinaryPrimitives.ReadInt32LittleEndian(source);
		int compressedLength = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(4));
		int srcPos = HeaderSize;
		int srcEnd = HeaderSize + compressedLength;
		if (compressedLength < 0 || srcEnd > source.Length)
			throw new InvalidDataException($"Invalid LZSS compressed size {compressedLength}.");

		Array.Clear(_ring, 0, InitialRingOffset);
		int ringPos = InitialRingOffset;
		int dstPos = 0;
		uint flags = 0;

		while (true)
		{
			flags >>= 1;
			if ((flags & 0x100u) == 0)
			{
				if (srcPos >= srcEnd)
					break;
				flags = source[srcPos++] | 0xFF00u;
			}

			if ((flags & 1u) != 0)
			{
				if (srcPos >= srcEnd)
					break;
				byte literal = source[srcPos++];
				destination[dstPos++] = literal;
				_ring[ringPos] = literal;
				ringPos = (ringPos + 1) & RingMask;
			}
			else
			{
				if (srcPos + 1 >= srcEnd)
					break;
				byte b0 = source[srcPos++];
				byte b1 = source[srcPos++];

				int offset = ((b1 & 0xF0) << 4) | b0;
				int matchCount = (b1 & 0x0F) + MinMatchLength;
				for (int i = 0; i < matchCount; i++)
				{
					byte value = _ring[(offset + i) & RingMask];
					destination[dstPos++] = value;
					_ring[ringPos] = value;
					ringPos = (ringPos + 1) & RingMask;
				}
			}
		}

		if (dstPos != expectedLength)
			throw new InvalidDataException($"LZSS decompressed length {dstPos} did not match expected header size {expectedLength}.");

		return dstPos;
	}
}
