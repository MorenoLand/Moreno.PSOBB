using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The loaded-file object whose vtable is <c>0xB3B08C</c>: a whole file read into a buffer (+0xC) of the size at +0x10,
/// whose start is a big-endian header (+4); the header's word at +0x14 locates the data (+8). +0x18 is set once the file
/// loads, +0x1C keeps the last error (1 empty, 2 unreadable, 3 no name, 4 no memory, 7 no header) and +0x20 the name
/// (0x20 bytes, at most 31 characters).
/// </summary>
public static class LoadedFile
{
	/// <summary>The vtable at +0.</summary>
	public const uint Vtable = 0x00B3B08C;

	/// <summary>The offset of the header pointer.</summary>
	public const int HeaderOffset = 4;

	/// <summary>The offset of the data pointer.</summary>
	public const int DataOffset = 8;

	/// <summary>The offset of the buffer.</summary>
	public const int BufferOffset = 0xC;

	/// <summary>The offset of the buffer size.</summary>
	public const int SizeOffset = 0x10;

	/// <summary>The offset of the loaded flag.</summary>
	public const int LoadedOffset = 0x18;

	/// <summary>The offset of the last error.</summary>
	public const int ErrorOffset = 0x1C;

	/// <summary>The offset of the name.</summary>
	public const int NameOffset = 0x20;

	/// <summary>The longest name kept.</summary>
	public const int NameLength = 0x1F;

	/// <summary>The error stored when the file is empty or missing.</summary>
	public const int EmptyError = 1;

	/// <summary>The error stored when the file does not read.</summary>
	public const int ReadError = 2;

	/// <summary>The error stored when no name is given.</summary>
	public const int NoNameError = 3;

	/// <summary>The error stored when the buffer is not allocated.</summary>
	public const int NoMemoryError = 4;

	/// <summary>The error stored when there is no header.</summary>
	public const int NoHeaderError = 7;

	/// <summary>The 0x006C1434 constructor: sets <see cref="Vtable"/> and runs <see cref="Clear"/>.</summary>
	[Original(0x006C1434)]
	public static void Construct(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		Write(instance, 0, Vtable);
		Clear(instance);
	}

	/// <summary>The 0x006C142C destructor: restores <see cref="Vtable"/>.</summary>
	[Original(0x006C142C)]
	public static void Destroy(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		Write(instance, 0, Vtable);
	}

	/// <summary>
	/// The 0x006C1408 deleting destructor: runs <see cref="Destroy"/> and frees the object (0x857E98) when bit 0 of
	/// <paramref name="flags"/> is set. The buffer is not released.
	/// </summary>
	[Original(0x006C1408)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> free)
	{
		ArgumentNullException.ThrowIfNull(free);
		Destroy(instance);
		if ((flags & 1) != 0)
		{
			free(instance);
		}
	}

	/// <summary>
	/// 0x006C144C: loads the file named at <paramref name="name"/>: <see cref="Measure"/>, <see cref="AllocateBuffer"/>
	/// and <see cref="ReadBuffer"/>, returning zero at the first that fails, then <see cref="SetHeader"/>,
	/// <see cref="SetData"/>, <see cref="SetName"/> and the loaded flag. A null name stores <see cref="NoNameError"/>.
	/// </summary>
	/// <returns>1 when the file loaded, otherwise zero.</returns>
	[Original(0x006C144C)]
	public static int Load(byte[] instance, uint name, INativeMemory memory, ILoadedFileHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (name == 0)
		{
			Write(instance, ErrorOffset, NoNameError);
			return 0;
		}
		if (Measure(instance, name, host) == 0 || AllocateBuffer(instance, host) == 0 || ReadBuffer(instance, name, host) == 0)
		{
			return 0;
		}
		SetHeader(instance);
		SetData(instance, memory);
		SetName(instance, name, memory);
		Write(instance, LoadedOffset, 1);
		return 1;
	}

	/// <summary>0x006C14C8: stores the file's size (0x5BBE24) at +0x10; zero stores <see cref="EmptyError"/>.</summary>
	/// <returns>1 for a non-empty file, otherwise zero.</returns>
	[Original(0x006C14C8)]
	public static int Measure(byte[] instance, uint name, ILoadedFileHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint size = host.FileSize(name);
		Write(instance, SizeOffset, size);
		if (size != 0)
		{
			return 1;
		}
		Write(instance, ErrorOffset, EmptyError);
		return 0;
	}

	/// <summary>0x006C14F4: allocates (0x8581C5) the buffer of the size at +0x10; none stores <see cref="NoMemoryError"/>.</summary>
	/// <returns>1 when allocated, otherwise zero.</returns>
	[Original(0x006C14F4)]
	public static int AllocateBuffer(byte[] instance, ILoadedFileHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint buffer = host.Allocate(Read(instance, SizeOffset));
		Write(instance, BufferOffset, buffer);
		if (buffer != 0)
		{
			return 1;
		}
		Write(instance, ErrorOffset, NoMemoryError);
		return 0;
	}

	/// <summary>
	/// 0x006C151C: reads the file into the buffer (0x5BB880) and stores the bytes read at +0x10; none stores
	/// <see cref="ReadError"/> and frees the buffer (<see cref="FreeBuffer"/>).
	/// </summary>
	/// <returns>1 when bytes were read, otherwise zero.</returns>
	[Original(0x006C151C)]
	public static int ReadBuffer(byte[] instance, uint name, ILoadedFileHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint read = host.LoadFile(name, Read(instance, BufferOffset));
		Write(instance, SizeOffset, read);
		if (read != 0)
		{
			return 1;
		}
		Write(instance, ErrorOffset, ReadError);
		FreeBuffer(instance, host);
		return 0;
	}

	/// <summary>0x006C1554: frees the buffer (0x857E98) when there is one and clears +0xC.</summary>
	[Original(0x006C1554)]
	public static void FreeBuffer(byte[] instance, ILoadedFileHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint buffer = Read(instance, BufferOffset);
		if (buffer == 0)
		{
			return;
		}
		host.Free(buffer);
		Write(instance, BufferOffset, 0);
	}

	/// <summary>0x006C1570: the header is the buffer.</summary>
	[Original(0x006C1570)]
	public static void SetHeader(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		Write(instance, HeaderOffset, Read(instance, BufferOffset));
	}

	/// <summary>0x006C1578: the data pointer is the buffer plus the header's <see cref="DataStart"/>.</summary>
	[Original(0x006C1578)]
	public static void SetData(byte[] instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		Write(instance, DataOffset, unchecked(DataStart(memory, Read(instance, HeaderOffset)) + Read(instance, BufferOffset)));
	}

	/// <summary>
	/// 0x006C158C: copies the name at <paramref name="name"/> to +0x20 with its terminator, or, when it is longer than
	/// <see cref="NameLength"/>, its first <see cref="NameLength"/> characters (0x858900) and a terminator at +0x3F.
	/// </summary>
	[Original(0x006C158C)]
	public static void SetName(byte[] instance, uint name, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		int length = 0;
		while (memory.ReadByte(unchecked(name + (uint)length)) != 0)
		{
			length++;
		}
		if (length > NameLength)
		{
			for (int i = 0; i < NameLength; i++)
			{
				instance[NameOffset + i] = memory.ReadByte(unchecked(name + (uint)i));
			}
			instance[NameOffset + NameLength] = 0;
			return;
		}
		for (int i = 0; i <= length; i++)
		{
			instance[NameOffset + i] = memory.ReadByte(unchecked(name + (uint)i));
		}
	}

	/// <summary>0x006C15E0: <see cref="FreeBuffer"/> then <see cref="Clear"/>.</summary>
	[Original(0x006C15E0)]
	public static void Unload(byte[] instance, ILoadedFileHost host)
	{
		FreeBuffer(instance, host);
		Clear(instance);
	}

	/// <summary>0x006C15F4: the header's <see cref="RecordCount"/>, or -1 with <see cref="NoHeaderError"/> when there is no header.</summary>
	[Original(0x006C15F4)]
	public static int Count(byte[] instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		uint header = Read(instance, HeaderOffset);
		if (header != 0)
		{
			return unchecked((int)RecordCount(memory, header));
		}
		Write(instance, ErrorOffset, NoHeaderError);
		return -1;
	}

	/// <summary>0x006C1610: clears +4..+0x1F (keeping +0x14) and the name.</summary>
	[Original(0x006C1610)]
	public static void Clear(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		Write(instance, HeaderOffset, 0);
		Write(instance, DataOffset, 0);
		instance.AsSpan(NameOffset, 0x20).Clear();
		Write(instance, BufferOffset, 0);
		Write(instance, SizeOffset, 0);
		Write(instance, LoadedOffset, 0);
		Write(instance, ErrorOffset, 0);
	}

	/// <summary>0x006C1644: the header's big-endian word at +0x10.</summary>
	[Original(0x006C1644)]
	public static uint RecordCount(INativeMemory memory, uint header) => ReadBigEndian(memory, unchecked(header + 0x10));

	/// <summary>0x006C1650: the header's big-endian word at +0x14, the data's offset in the file.</summary>
	[Original(0x006C1650)]
	public static uint DataStart(INativeMemory memory, uint header) => ReadBigEndian(memory, unchecked(header + 0x14));

	/// <summary>0x006C165C: the header's big-endian word at +0.</summary>
	[Original(0x006C165C)]
	public static uint Signature(INativeMemory memory, uint header) => ReadBigEndian(memory, header);

	/// <summary>0x006C1698: the header's big-endian word at +4.</summary>
	[Original(0x006C1698)]
	public static uint Version(INativeMemory memory, uint header) => ReadBigEndian(memory, unchecked(header + 4));

	/// <summary>0x006C1664: the big-endian word at <paramref name="address"/>.</summary>
	[Original(0x006C1664)]
	public static uint ReadBigEndian(INativeMemory memory, uint address)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return (uint)memory.ReadByte(address) << 24 | (uint)memory.ReadByte(unchecked(address + 1)) << 16
			| (uint)memory.ReadByte(unchecked(address + 2)) << 8 | memory.ReadByte(unchecked(address + 3));
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>The callees of <see cref="LoadedFile"/>.</summary>
public interface ILoadedFileHost
{
	/// <summary>0x005BBE24: the file's size, zero when it is missing.</summary>
	uint FileSize(uint name);

	/// <summary>0x008581C5: allocates memory.</summary>
	uint Allocate(uint size);

	/// <summary>0x005BB880: reads the file into the buffer and returns the bytes read.</summary>
	uint LoadFile(uint name, uint buffer);

	/// <summary>0x00857E98: frees memory.</summary>
	void Free(uint address);
}
