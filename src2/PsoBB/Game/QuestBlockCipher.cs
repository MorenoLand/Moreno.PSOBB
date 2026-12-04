using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The quest cipher object at <c>0xA95AC0</c> and the calls the block encoder and decoder make on it.
/// </summary>
public interface IQuestBlockCipherHost
{
	/// <summary>0x00763498: returns a fresh seed for the block's first dword.</summary>
	uint GenerateSeed(uint cipher);

	/// <summary>0x0084C390: keys the cipher.</summary>
	void SetKey(uint cipher, uint key);

	/// <summary>0x00763054: runs the keyed stream over <paramref name="length"/> bytes at <paramref name="address"/>.</summary>
	void StreamWords(uint cipher, uint address, uint length);

	/// <summary>0x00763958: runs the second keyed pass over <paramref name="length"/> bytes at <paramref name="address"/>.</summary>
	void MixWords(uint cipher, uint address, uint length);

	/// <summary>0x00763400: resets the cipher state.</summary>
	void Reset(uint cipher);

	/// <summary>0x007637F0: encrypts <paramref name="size"/> bytes from <paramref name="source"/> into <paramref name="destination"/>.</summary>
	void EncryptBlock(uint cipher, uint source, uint destination, uint size);

	/// <summary>0x007638A4: decrypts <paramref name="size"/> bytes from <paramref name="source"/> into <paramref name="destination"/>.</summary>
	void DecryptBlock(uint cipher, uint source, uint destination, uint size);

	/// <summary>0x0082E940: allocates a buffer.</summary>
	uint Allocate(uint size);

	/// <summary>0x0082E960: frees a buffer.</summary>
	void Free(uint buffer);

	/// <summary>0x0086B6B8: copies <paramref name="size"/> bytes.</summary>
	void Copy(uint destination, uint source, uint size);
}

/// <summary>
/// The quest data block encoder (0x006BDE7C) and decoder (0x006BE204). A block starts with a seed dword and an inverted
/// CRC-32 dword; the rest is passed through the cipher at <c>0xA95AC0</c> keyed by the seed and the two globals.
/// </summary>
public static class QuestBlockCipher
{
	/// <summary>The cipher object both routines pass as <c>this</c>.</summary>
	public const uint CipherObject = 0x00A95AC0;

	/// <summary>The key used for the second pass (<c>0xA95D44</c>).</summary>
	public const uint MixKeyGlobal = 0x00A95D44;

	/// <summary>The key used for the block pass (<c>0xA95D48</c>).</summary>
	public const uint BlockKeyGlobal = 0x00A95D48;

	/// <summary>
	/// 0x006BDE7C: stores a new seed at +0, the inverted CRC-32 of the block (with +4 zeroed) at +4, then streams the
	/// tail under the seed, mixes the whole block under <c>[0xA95D44]</c> and encrypts it through two scratch buffers
	/// under <c>[0xA95D48]</c>. <paramref name="block"/> is the <paramref name="data"/> bytes; its length is the size.
	/// </summary>
	[Original(0x006BDE7C)]
	public static void Encode(uint data, Span<byte> block, INativeMemory memory, IQuestBlockCipherHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint size = (uint)block.Length;
		uint seed = host.GenerateSeed(CipherObject);
		BinaryPrimitives.WriteUInt32LittleEndian(block, seed);
		BinaryPrimitives.WriteUInt32LittleEndian(block[4..], 0);
		uint crc = 0xFFFFFFFF;
		foreach (byte value in block)
		{
			crc ^= value;
			for (int bit = 0; bit < 8; bit++)
			{
				crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
			}
		}
		BinaryPrimitives.WriteUInt32LittleEndian(block[4..], ~crc);
		host.SetKey(CipherObject, seed);
		host.StreamWords(CipherObject, data + 4, ((size - 4) >> 2) << 2);
		host.SetKey(CipherObject, memory.ReadUInt32(MixKeyGlobal));
		host.MixWords(CipherObject, data, (size >> 2) << 2);
		uint first = host.Allocate(size);
		uint second = host.Allocate(size);
		host.Copy(first, data, size);
		host.SetKey(CipherObject, memory.ReadUInt32(BlockKeyGlobal));
		host.Reset(CipherObject);
		host.EncryptBlock(CipherObject, first, second, size);
		host.Copy(data, second, size);
		host.Free(second);
		host.Free(first);
	}

	/// <summary>
	/// 0x006BE204: undoes <see cref="Encode"/>: decrypts through two scratch buffers under <c>[0xA95D48]</c>, unmixes
	/// under <c>[0xA95D44]</c>, then streams the tail under the seed read back from +0. The CRC is not checked here.
	/// </summary>
	[Original(0x006BE204)]
	public static void Decode(uint data, uint size, INativeMemory memory, IQuestBlockCipherHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint first = host.Allocate(size);
		uint second = host.Allocate(size);
		host.Copy(first, data, size);
		host.SetKey(CipherObject, memory.ReadUInt32(BlockKeyGlobal));
		host.Reset(CipherObject);
		host.DecryptBlock(CipherObject, first, second, size);
		host.Copy(data, second, size);
		host.Free(second);
		host.Free(first);
		host.SetKey(CipherObject, memory.ReadUInt32(MixKeyGlobal));
		host.MixWords(CipherObject, data, (size >> 2) << 2);
		host.SetKey(CipherObject, memory.ReadUInt32(data));
		host.StreamWords(CipherObject, data + 4, ((size - 4) >> 2) << 2);
	}
}
