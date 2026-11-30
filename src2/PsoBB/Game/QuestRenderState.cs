using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Crt;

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

	/// <summary>The download mode byte (<c>0xA95D50</c>): 0 waits for blocks 0 and 1, 1 for blocks 0 to 2, 2 for block 3.</summary>
	public const uint ModeGlobal = 0x00A95D50;

	/// <summary>The running byte total (<c>0xA95D64</c>), followed by the expected total at <c>0xA95D68</c>.</summary>
	public const uint ReceivedGlobal = 0x00A95D64;

	/// <summary>The expected byte total (<c>0xA95D68</c>).</summary>
	public const uint ExpectedGlobal = 0x00A95D68;

	/// <summary>The "block complete" flag for each of <see cref="RecordBlocks"/>, in the same order.</summary>
	public static ReadOnlySpan<uint> CompleteFlags => [0x00A95D60, 0x00A95D5C, 0x00A95D58, 0x00A95D54];

	/// <summary>
	/// 0x006BDCEC: stores one received chunk. The chunk's 16-byte name at +8 picks the record block (an unknown name
	/// returns at once); its <c>+0x418</c> bytes from +0x18 are copied to the block's buffer at chunk index (+4) times
	/// 0x400, the running total grows and is reported, and a short chunk marks the block complete. With no chunk, or
	/// after storing one, the mode byte decides whether enough blocks are complete to release the handle and create
	/// the render object (modes 0 and 1) or only to release the handle (mode 2).
	/// </summary>
	[Original(0x006BDCEC)]
	public static void ReceiveChunk(uint packet, INativeMemory memory, IQuestDataReceiveHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (packet != 0)
		{
			byte[] name = Read16(memory, packet + 8);
			int block = 0;
			while (block < RecordBlocks.Length && CrtString.CompareCount(Read16(memory, RecordBlocks[block]), name, 0x10) != 0)
			{
				block++;
			}
			if (block == RecordBlocks.Length)
			{
				return;
			}
			uint size = memory.ReadUInt32(packet + 0x418);
			uint buffer = memory.ReadUInt32(RecordBlocks[block] + 0x48);
			host.Copy(buffer + (memory.ReadUInt32(packet + 4) << 10), packet + 0x18, size);
			uint total = memory.ReadUInt32(ReceivedGlobal) + size;
			memory.WriteUInt32(ReceivedGlobal, total);
			host.ReportProgress(total, memory.ReadUInt32(ExpectedGlobal));
			if (memory.ReadUInt32(packet + 0x418) < 0x400)
			{
				memory.WriteUInt32(CompleteFlags[block], 1);
			}
		}
		sbyte mode = (sbyte)(memory.ReadUInt32(ModeGlobal) & 0xFF);
		bool Complete(int block) => memory.ReadUInt32(CompleteFlags[block]) != 0;
		if (mode == 2)
		{
			uint handle = memory.ReadUInt32(HandleGlobal);
			if (Complete(3) && handle != 0)
			{
				host.ReleaseHandle(handle);
				memory.WriteUInt32(HandleGlobal, 0);
			}
			return;
		}
		if ((mode != 0 && mode != 1) || !Complete(0) || !Complete(1) || (mode == 1 && !Complete(2)))
		{
			return;
		}
		uint current = memory.ReadUInt32(HandleGlobal);
		if (current != 0)
		{
			host.ReleaseHandle(current);
			memory.WriteUInt32(HandleGlobal, 0);
		}
		host.CreateRenderObject();
	}

	/// <summary>The text id of the download notice (0x31).</summary>
	public const int NoticeTextId = 0x31;

	/// <summary>The message id on the download notice's button (0x3E).</summary>
	public const int NoticeMessageId = 0x3E;

	/// <summary>The event code posted with each file header (<c>0x5345000C</c>).</summary>
	public const uint FileEventCode = 0x5345000C;

	/// <summary>
	/// 0x006BD9C8: opens the download notice at (444, 84) when the handle at <c>0xA95D4C</c> is empty (zeroing both
	/// totals), then, given a header, posts its +0x50 dword, stores its mode byte (+0x2A) and starts the record block
	/// its file name's extension picks: <c>.dat</c> block 0, <c>.bin</c> block 1, <c>.pvr</c> block 2 and <c>.gba</c>
	/// block 3. The block gets the 16-byte name (+0x2C), the 0x22-byte title (+8), the size (+0x3C) and a new buffer;
	/// blocks 0 and 1 also take the 16-byte tag at +0x40, and blocks 0 to 2 clear their buffer. The block's complete
	/// flag is cleared and the expected total grows by the size; progress is reported for block 1 in mode 0, block 2
	/// in mode 1 and always for block 3. The extension is what <c>strtok</c> leaves after the first run of dots in
	/// the 16-byte name; a name with no extension faults in the original and is treated as unknown here, and a name
	/// filling all 16 bytes reads past the original's stack buffer and is not modelled.
	/// </summary>
	[Original(0x006BD9C8)]
	public static void BeginFile(uint header, INativeMemory memory, IQuestFileHeaderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(HandleGlobal) == 0)
		{
			uint notice = host.CreateNotice(host.GetText(NoticeTextId), 444f, 84f, 1);
			memory.WriteUInt32(HandleGlobal, notice);
			host.SetNoticeText(notice, host.GetMessageText(NoticeMessageId), 0x81);
			host.ShowNotice(memory.ReadUInt32(HandleGlobal));
			memory.WriteUInt32(ExpectedGlobal, 0);
			memory.WriteUInt32(ReceivedGlobal, 0);
		}
		if (header == 0)
		{
			return;
		}
		byte[] name = new byte[0x11];
		for (int index = 0; index < 0x10; index++)
		{
			name[index] = memory.ReadByte(header + 0x2C + (uint)index);
		}
		byte mode = memory.ReadByte(header + 0x2A);
		memory.WriteByte(ModeGlobal, mode);
		host.PostFileEvent(0, memory.ReadUInt32(header + 0x50), FileEventCode);
		int block = Extension(name) switch
		{
			"dat" => 0,
			"bin" => 1,
			"pvr" => 2,
			"gba" => 3,
			_ => -1,
		};
		if (block < 0)
		{
			return;
		}
		uint record = RecordBlocks[block];
		uint size = memory.ReadUInt32(header + 0x3C);
		CopyCount(memory, record, header + 0x2C, 0x10);
		CopyCount(memory, record + 0x20, header + 8, 0x22);
		memory.WriteUInt32(record + 0x44, size);
		uint buffer = host.Allocate(size);
		memory.WriteUInt32(record + 0x48, buffer);
		if (block <= 1)
		{
			CopyCount(memory, record + 0x10, header + 0x40, 0x10);
		}
		if (block <= 2)
		{
			host.Fill(buffer, 0, size);
		}
		memory.WriteUInt32(CompleteFlags[block], 0);
		uint expected = memory.ReadUInt32(ExpectedGlobal) + size;
		memory.WriteUInt32(ExpectedGlobal, expected);
		if ((block == 1 && (sbyte)mode == 0) || (block == 2 && (sbyte)mode == 1) || block == 3)
		{
			host.ReportProgress(memory.ReadUInt32(ReceivedGlobal), expected);
		}
	}

	private static string? Extension(byte[] name)
	{
		int start = 0;
		while (name[start] == (byte)'.')
		{
			start++;
		}
		if (name[start] == 0)
		{
			return null;
		}
		int end = start;
		while (name[end] != 0 && name[end] != (byte)'.')
		{
			end++;
		}
		if (name[end] == 0)
		{
			return null;
		}
		int tail = end + 1;
		int length = Array.IndexOf(name, (byte)0, tail) - tail;
		return length == 0 ? null : System.Text.Encoding.ASCII.GetString(name, tail, length);
	}

	private static void CopyCount(INativeMemory memory, uint destination, uint source, int count)
	{
		bool ended = false;
		for (int index = 0; index < count; index++)
		{
			byte value = ended ? (byte)0 : memory.ReadByte(source + (uint)index);
			ended |= value == 0;
			memory.WriteByte(destination + (uint)index, value);
		}
	}

	private static byte[] Read16(INativeMemory memory, uint address)
	{
		byte[] bytes = new byte[0x10];
		for (int index = 0; index < 4; index++)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(index * 4), memory.ReadUInt32(address + (uint)(index * 4)));
		}
		return bytes;
	}
}

/// <summary>The calls <see cref="QuestRenderState.ReceiveChunk"/> makes.</summary>
public interface IQuestDataReceiveHost
{
	/// <summary>0x0086B6B8: copies <paramref name="size"/> bytes.</summary>
	void Copy(uint destination, uint source, uint size);

	/// <summary>0x007836B0: reports the bytes received so far against the expected total.</summary>
	void ReportProgress(uint received, uint expected);

	/// <summary>0x007127B0: releases the handle at <c>0xA95D4C</c>.</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x006BDFF4: creates the buffered render object.</summary>
	void CreateRenderObject();
}

/// <summary>The calls <see cref="QuestRenderState.BeginFile"/> makes.</summary>
public interface IQuestFileHeaderHost
{
	/// <summary>0x0073EC50: looks up a text by id.</summary>
	uint GetText(int id);

	/// <summary>0x0073C7E8: creates the notice window with its text at a point.</summary>
	uint CreateNotice(uint text, float x, float y, int flags);

	/// <summary>0x007930DC: looks up a message text by id.</summary>
	uint GetMessageText(int id);

	/// <summary>0x0073AE38: sets the notice's button text.</summary>
	void SetNoticeText(uint notice, uint text, int flags);

	/// <summary>0x0073B0F0: shows the notice.</summary>
	void ShowNotice(uint notice);

	/// <summary>0x007827C4: posts an event whose payload is <c>{value, code}</c>.</summary>
	void PostFileEvent(int target, uint value, uint code);

	/// <summary>0x0082E940: allocates a buffer.</summary>
	uint Allocate(uint size);

	/// <summary>0x0086B688: fills <paramref name="size"/> bytes with <paramref name="value"/>.</summary>
	void Fill(uint destination, int value, uint size);

	/// <summary>0x007836B0: reports the bytes received so far against the expected total.</summary>
	void ReportProgress(uint received, uint expected);
}
