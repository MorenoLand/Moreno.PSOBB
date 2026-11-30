using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The quest render globals at <c>0xA95BC0..0xA95D70</c>: four 0x4C-byte records (each with a buffer at +0x48), a
/// handle at <c>0xA95D4C</c> and the counters after it.
/// </summary>
public static class QuestRenderState
{
	/// <summary>The handle released first (<c>0xA95D4C</c>).</summary>
	public const uint HandleGlobal = 0x00A95D4C;

	/// <summary>The size of each record block.</summary>
	public const int RecordSize = 0x4C;

	/// <summary>The byte 0x006BE720 sets (<c>0xAAFC88</c>).</summary>
	public const uint FinishedFlag = 0x00AAFC88;

	/// <summary>The object whose bit 4 of word +8 0x006BE720 clears (<c>0xAAB26C</c>).</summary>
	public const uint LinkedObjectGlobal = 0x00AAB26C;

	/// <summary>The record blocks, in the order their buffers are freed.</summary>
	public static ReadOnlySpan<uint> RecordBlocks => [0x00A95CE0, 0x00A95C80, 0x00A95C20, 0x00A95BC0];

	/// <summary>
	/// 0x006BE160: releases the handle, frees each record's buffer (0x82E960), clears the three counters at
	/// <c>0xA95D64..0xA95D6C</c> and runs 0x7836B0(1, 1).
	/// </summary>
	[Original(0x006BE160)]
	public static void ReleaseResources(INativeMemory memory, IResourceHolderHost host, Action<int, int> refresh)
	{
		ArgumentNullException.ThrowIfNull(refresh);
		Release(memory, host);
		ClearCounters(memory);
		refresh(1, 1);
	}

	/// <summary>
	/// 0x006BE758: <see cref="ReleaseResources"/> that also clears <c>0xA95D54..0xA95D60</c> and every record block.
	/// </summary>
	[Original(0x006BE758)]
	public static void ResetResources(INativeMemory memory, IResourceHolderHost host, Action<int, int> refresh)
	{
		ArgumentNullException.ThrowIfNull(refresh);
		Release(memory, host);
		for (uint address = 0x00A95D54; address <= 0x00A95D60; address += 4)
		{
			memory.WriteUInt32(address, 0);
		}
		foreach (uint block in RecordBlocks)
		{
			for (int offset = 0; offset < RecordSize; offset += 4)
			{
				memory.WriteUInt32((uint)(block + offset), 0);
			}
		}
		ClearCounters(memory);
		refresh(1, 1);
	}

	/// <summary>
	/// 0x006BE720 (thiscall on <paramref name="instance"/>): sets <see cref="FinishedFlag"/>, clears bit 4 of word +8 of
	/// the linked object when there is one, runs <see cref="ResetResources"/> and marks the instance dead (bit 0 of word +8).
	/// </summary>
	[Original(0x006BE720)]
	public static void Finish(uint instance, INativeMemory memory, IResourceHolderHost host, Action<int, int> refresh)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteByte(FinishedFlag, 1);
		uint linked = memory.ReadUInt32(LinkedObjectGlobal);
		if (linked != 0)
		{
			memory.WriteUInt16(linked + 8, (ushort)(memory.ReadUInt16(linked + 8) & 0xFFEF));
		}
		ResetResources(memory, host, refresh);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// 0x006BE2BC: copies <paramref name="data"/> to a new buffer (0x82E940), takes the CRC-32 stored at +4, zeroes it,
	/// computes the reflected CRC-32 of the copy, frees it and returns 1 when the two match; 0 when the buffer can't be
	/// allocated. <paramref name="data"/> must hold at least 8 bytes.
	/// </summary>
	[Original(0x006BE2BC)]
	public static int VerifyBlockChecksum(ReadOnlySpan<byte> data, Func<int, uint> allocateBuffer, Action<uint> freeBuffer)
	{
		ArgumentNullException.ThrowIfNull(allocateBuffer);
		ArgumentNullException.ThrowIfNull(freeBuffer);
		uint buffer = allocateBuffer(data.Length);
		if (buffer == 0)
		{
			return 0;
		}
		byte[] copy = data.ToArray();
		uint stored = BinaryPrimitives.ReadUInt32LittleEndian(copy.AsSpan(4));
		BinaryPrimitives.WriteUInt32LittleEndian(copy.AsSpan(4), 0);
		uint crc = 0xFFFFFFFF;
		foreach (byte value in copy)
		{
			crc ^= value;
			for (int bit = 0; bit < 8; bit++)
			{
				crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
			}
		}
		freeBuffer(buffer);
		return stored == ~crc ? 1 : 0;
	}

	private static void Release(INativeMemory memory, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint handle = memory.ReadUInt32(HandleGlobal);
		if (handle != 0)
		{
			host.ReleaseHandle(handle);
			memory.WriteUInt32(HandleGlobal, 0);
		}
		foreach (uint block in RecordBlocks)
		{
			uint buffer = memory.ReadUInt32(block + 0x48);
			if (buffer != 0)
			{
				host.FreeBuffer(buffer);
				memory.WriteUInt32(block + 0x48, 0);
			}
		}
	}

	private static void ClearCounters(INativeMemory memory)
	{
		memory.WriteUInt32(0x00A95D6C, 0);
		memory.WriteUInt32(0x00A95D68, 0);
		memory.WriteUInt32(0x00A95D64, 0);
	}
}
