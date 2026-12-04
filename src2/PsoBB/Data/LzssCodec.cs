using System.Buffers.Binary;

namespace PsoBB.Data;

/// <summary>
/// Compresses and decompresses length-prefixed 4096-byte ring-buffer LZSS packets used by game network and asset blobs
/// (<c>0x007A47DC</c>, <c>0x007A59D4</c>).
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
	private const int MaxMatchLength = 18;
	private const int Nil = RingBufferSize;

	private readonly byte[] _ring = new byte[RingBufferSize + MaxMatchLength - 1];
	private readonly short[] _dad = new short[RingBufferSize + 1];
	private readonly short[] _lson = new short[RingBufferSize + 1];
	private readonly short[] _rson = new short[RingBufferSize + 257];
	private int _matchPosition;
	private int _matchLength;

	/// <summary>
	/// Initializes the binary search tree roots and parent sentinel links to <c>4096</c> (<c>0x007A5E30</c>).
	/// </summary>
	[Original(0x007A5E30)]
	public void InitTree()
	{
		for (int i = RingBufferSize + 1; i <= RingBufferSize + 256; i++)
			_rson[i] = Nil;
		for (int i = 0; i < RingBufferSize; i++)
			_dad[i] = Nil;
	}

	/// <summary>
	/// Compresses <paramref name="source"/> into <paramref name="destination"/> with an 8-byte header
	/// (<c>[int uncompressedSize, int compressedSize, payload...]</c>) (<c>0x007A47DC</c>).
	/// </summary>
	/// <param name="source">Uncompressed payload bytes.</param>
	/// <param name="destination">Output buffer large enough for the 8-byte header and worst-case encoded payload.</param>
	/// <returns>Total packet length written to <paramref name="destination"/> (including the 8-byte header, or <c>0</c> if <paramref name="source"/> is empty).</returns>
	[Original(0x007A47DC)]
	public int Compress(ReadOnlySpan<byte> source, Span<byte> destination)
	{
		InitTree();
		Array.Clear(_ring, 0, InitialRingOffset);

		int srcPos = 0;
		int len = 0;
		while (len < MaxMatchLength && srcPos < source.Length)
			_ring[InitialRingOffset + len++] = source[srcPos++];

		if (len == 0)
			return 0;

		int s = 0;
		int r = InitialRingOffset;
		for (int i = 1; i <= MaxMatchLength; i++)
			InsertNode(r - i);
		InsertNode(r);

		Span<byte> codeBuf = stackalloc byte[17];
		codeBuf.Clear();
		int codeBufPtr = 1;
		byte mask = 1;
		int dstPos = HeaderSize;
		int compressedLength = 0;

		while (len > 0)
		{
			if (_matchLength > len)
				_matchLength = len;

			int lastMatchLength = _matchLength;
			if (lastMatchLength < MinMatchLength)
			{
				_matchLength = 1;
				lastMatchLength = 1;
				codeBuf[0] |= mask;
				codeBuf[codeBufPtr++] = _ring[r];
			}
			else
			{
				codeBuf[codeBufPtr++] = (byte)_matchPosition;
				codeBuf[codeBufPtr++] = (byte)(((_matchPosition >> 4) & 0xF0) | (lastMatchLength - MinMatchLength));
			}

			mask = (byte)(mask << 1);
			if (mask == 0)
			{
				codeBuf.Slice(0, codeBufPtr).CopyTo(destination.Slice(dstPos));
				dstPos += codeBufPtr;
				compressedLength += codeBufPtr;
				codeBuf[0] = 0;
				codeBufPtr = 1;
				mask = 1;
			}

			int consumed = 0;
			while (consumed < lastMatchLength && srcPos < source.Length)
			{
				byte next = source[srcPos++];
				DeleteNode(s);
				_ring[s] = next;
				if (s < MaxMatchLength - 1)
					_ring[s + RingBufferSize] = next;
				s = (s + 1) & RingMask;
				r = (r + 1) & RingMask;
				InsertNode(r);
				consumed++;
			}

			while (consumed < lastMatchLength)
			{
				DeleteNode(s);
				s = (s + 1) & RingMask;
				r = (r + 1) & RingMask;
				len--;
				if (len > 0)
					InsertNode(r);
				consumed++;
			}
		}

		if (codeBufPtr > 1)
		{
			codeBuf.Slice(0, codeBufPtr).CopyTo(destination.Slice(dstPos));
			compressedLength += codeBufPtr;
		}

		BinaryPrimitives.WriteInt32LittleEndian(destination, source.Length);
		BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(4), compressedLength);
		return compressedLength + HeaderSize;
	}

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

	private void InsertNode(int r)
	{
		int cmp = 1;
		int p = RingBufferSize + 1 + _ring[r];
		_rson[r] = Nil;
		_lson[r] = Nil;
		_matchLength = 0;

		while (true)
		{
			if (cmp >= 0)
			{
				if (_rson[p] != Nil)
				{
					p = _rson[p];
				}
				else
				{
					_rson[p] = (short)r;
					_dad[r] = (short)p;
					return;
				}
			}
			else
			{
				if (_lson[p] != Nil)
				{
					p = _lson[p];
				}
				else
				{
					_lson[p] = (short)r;
					_dad[r] = (short)p;
					return;
				}
			}

			int matchLen = 1;
			while (matchLen < MaxMatchLength)
			{
				cmp = _ring[r + matchLen] - _ring[p + matchLen];
				if (cmp != 0)
					break;
				matchLen++;
			}

			if (matchLen > _matchLength)
			{
				_matchPosition = p;
				_matchLength = matchLen;
				if (matchLen >= MaxMatchLength)
					break;
			}
		}

		_dad[r] = _dad[p];
		_lson[r] = _lson[p];
		_rson[r] = _rson[p];
		_dad[_lson[p]] = (short)r;
		_dad[_rson[p]] = (short)r;
		if (_rson[_dad[p]] == p)
			_rson[_dad[p]] = (short)r;
		else
			_lson[_dad[p]] = (short)r;
		_dad[p] = Nil;
	}

	private void DeleteNode(int p)
	{
		if (_dad[p] == Nil)
			return;

		int q;
		if (_rson[p] == Nil)
		{
			q = _lson[p];
		}
		else if (_lson[p] == Nil)
		{
			q = _rson[p];
		}
		else
		{
			q = _lson[p];
			if (_rson[q] != Nil)
			{
				do
				{
					q = _rson[q];
				}
				while (_rson[q] != Nil);

				_rson[_dad[q]] = _lson[q];
				_dad[_lson[q]] = _dad[q];
				_lson[q] = _lson[p];
				_dad[_lson[p]] = (short)q;
			}

			_rson[q] = _rson[p];
			_dad[_rson[p]] = (short)q;
		}

		_dad[q] = _dad[p];
		if (_rson[_dad[p]] == p)
			_rson[_dad[p]] = (short)q;
		else
			_lson[_dad[p]] = (short)q;
		_dad[p] = Nil;
	}
}
