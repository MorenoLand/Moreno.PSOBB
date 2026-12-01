using System.Buffers.Binary;

namespace PsoBB.Save;

/// <summary>
/// The save object with vtable <c>0x00B3B708</c> that owns one buffer: its pointer at <see cref="BufferOffset"/> and its
/// length at <see cref="LengthOffset"/>.
/// </summary>
public static class SaveBufferObject
{
	/// <summary>The vtable the destructor restores.</summary>
	public const uint Vtable = 0x00B3B708;

	/// <summary>The offset of the buffer's length word.</summary>
	public const int LengthOffset = 0x1C;

	/// <summary>The offset of the buffer's pointer word.</summary>
	public const int BufferOffset = 0x20;

	/// <summary>
	/// 0x006C7ADC: when the buffer word is set, frees it (0x82E960, absorbed by the runtime) and clears the buffer and
	/// length words.
	/// </summary>
	[Original(0x006C7ADC)]
	public static void ReleaseBuffer(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		if (BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(BufferOffset)) == 0)
		{
			return;
		}
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(BufferOffset), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(LengthOffset), 0);
	}

	/// <summary>The buffer length 0x006C82BC allocates.</summary>
	public const int LargeBufferLength = 0x14000;

	/// <summary>
	/// 0x006C82BC: when the buffer word is clear, stores <see cref="LargeBufferLength"/> in the length word and the address
	/// <paramref name="allocate"/> returns for that length (0x82E940) in the buffer word.
	/// </summary>
	[Original(0x006C82BC)]
	public static void AllocateLargeBuffer(byte[] instance, Func<int, uint> allocate)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(allocate);
		if (BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(BufferOffset)) != 0)
		{
			return;
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(LengthOffset), LargeBufferLength);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(BufferOffset), allocate(LargeBufferLength));
	}

	/// <summary>
	/// 0x006C82DC: when the buffer word is set, zeroes as many bytes of the buffer <paramref name="resolve"/> maps it to as
	/// the length word gives (0x86B688, absorbed by the runtime).
	/// </summary>
	[Original(0x006C82DC)]
	public static void ClearBuffer(byte[] instance, Func<uint, Memory<byte>> resolve)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(resolve);
		uint buffer = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(BufferOffset));
		if (buffer == 0)
		{
			return;
		}
		resolve(buffer).Span[..BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(LengthOffset))].Clear();
	}

	/// <summary>
	/// The 0x006C7A80 destructor: restores <see cref="Vtable"/>, releases the buffer (<see cref="ReleaseBuffer"/>) and runs
	/// the base destructor 0x8171E8.
	/// </summary>
	[Original(0x006C7A80)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		ReleaseBuffer(instance);
		destroyBase(instance);
	}

	/// <summary>
	/// The 0x006C7A5C deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	[Original(0x006C7A5C)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free)
	{
		ArgumentNullException.ThrowIfNull(free);
		Destroy(instance, destroyBase);
		if ((flags & 1) != 0)
		{
			free(instance);
		}
	}
}
