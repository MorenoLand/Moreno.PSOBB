using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>The native services the <see cref="ResourceHolders"/> destructors call.</summary>
public interface IResourceHolderHost
{
	/// <summary>0x7127B0: releases a handle (thiscall on the handle).</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x8171E8: the shared base destructor.</summary>
	void DestroyBase(byte[] instance);

	/// <summary>0x5C2F74: frees the object.</summary>
	void Free(byte[] instance);

	/// <summary>0x791748: called with 1 after a handle of the 0xB3AF08/0xB3AF18/0xB3AF28 objects goes.</summary>
	void Flush(int value);

	/// <summary>0x6B0BA4: releases the shared handles at <c>0xA95480..</c>.</summary>
	void ReleaseSharedHandles();

	/// <summary>0x6BD7D8: called by the 0xB3AED8 destructor when +0x1A4 is zero.</summary>
	void ResetIdleState();

	/// <summary>0x82E960: frees the buffer at +0x19C of the 0xB3AED8 object.</summary>
	void FreeBuffer(uint buffer);

	/// <summary>Resolves a native pointer to the record it points at.</summary>
	byte[] Resolve(uint address);

	/// <summary>Stores a dword global.</summary>
	void StoreGlobal(uint address, uint value);
}

/// <summary>
/// Six small objects (vtables <c>0xB3AED8</c>..<c>0xB3AF28</c>) whose destructors release the handles they hold before
/// the shared base destructor 0x8171E8 runs, each with a deleting form that frees the object when bit 0 of the flags is set.
/// </summary>
public static class ResourceHolders
{
	/// <summary>The global the 0xB3AEF8 destructor clears.</summary>
	public const uint SharedHolderGlobal = 0x00A95AA0;

	/// <summary>The global the 0xB3AED8 destructor clears when +0x1A4 is set.</summary>
	public const uint ActiveHolderGlobal = 0x00A95AA4;

	/// <summary>The global the 0xB3AED8 destructor clears when +0x1A4 is zero.</summary>
	public const uint IdleHolderGlobal = 0x00A95AA8;

	/// <summary>
	/// The 0x006BB820 destructor (vtable <c>0xB3AED8</c>): when +0x1A4 is zero clears <see cref="IdleHolderGlobal"/>
	/// and runs 0x6BD7D8, otherwise clears <see cref="ActiveHolderGlobal"/>; then frees the buffer at +0x19C.
	/// </summary>
	[Original(0x006BB820)]
	public static void DestroyBufferHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AED8);
		if (Read(instance, 0x1A4) == 0)
		{
			host.StoreGlobal(IdleHolderGlobal, 0);
			host.ResetIdleState();
		}
		else
		{
			host.StoreGlobal(ActiveHolderGlobal, 0);
		}
		host.FreeBuffer(Read(instance, 0x19C));
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB7FC deleting destructor of <see cref="DestroyBufferHolder"/>.</summary>
	[Original(0x006BB7FC)]
	public static void DeleteBufferHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyBufferHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The 0x006BB8D0 destructor (vtable <c>0xB3AEE8</c>): only the base destructor.</summary>
	[Original(0x006BB8D0)]
	public static void DestroyEmptyHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AEE8);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB8AC deleting destructor of <see cref="DestroyEmptyHolder"/>.</summary>
	[Original(0x006BB8AC)]
	public static void DeleteEmptyHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyEmptyHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BB944 destructor (vtable <c>0xB3AEF8</c>): releases +0x28 and +0x2C, runs 0x6B0BA4 and clears
	/// <see cref="SharedHolderGlobal"/>.
	/// </summary>
	[Original(0x006BB944)]
	public static void DestroySharedHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AEF8);
		Release(instance, 0x28, host);
		Release(instance, 0x2C, host);
		host.ReleaseSharedHandles();
		host.StoreGlobal(SharedHolderGlobal, 0);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB920 deleting destructor of <see cref="DestroySharedHolder"/>.</summary>
	[Original(0x006BB920)]
	public static void DeleteSharedHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroySharedHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BB9FC destructor (vtable <c>0xB3AF08</c>): releases +0x20; when +0x1C points at a record, sets bit 0
	/// of its word +8, clears +0x1C and runs 0x791748(1).
	/// </summary>
	[Original(0x006BB9FC)]
	public static void DestroyMarkedHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AF08);
		Release(instance, 0x20, host);
		uint record = Read(instance, 0x1C);
		if (record != 0)
		{
			Span<byte> word = host.Resolve(record).AsSpan(8, 2);
			BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(word) | 1));
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C), 0);
			host.Flush(1);
		}
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB9D8 deleting destructor of <see cref="DestroyMarkedHolder"/>.</summary>
	[Original(0x006BB9D8)]
	public static void DeleteMarkedHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyMarkedHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BBAB8 destructor (vtable <c>0xB3AF18</c>): releases +0x20 then runs 0x791748(1), then releases +0x1C.
	/// </summary>
	[Original(0x006BBAB8)]
	public static void DestroyPairHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AF18);
		if (Release(instance, 0x20, host))
		{
			host.Flush(1);
		}
		Release(instance, 0x1C, host);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BBA94 deleting destructor of <see cref="DestroyPairHolder"/>.</summary>
	[Original(0x006BBA94)]
	public static void DeletePairHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyPairHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BBB6C destructor (vtable <c>0xB3AF28</c>): releases +0xA4 and +0x9C, then +0xA0 followed by 0x791748(1).
	/// </summary>
	[Original(0x006BBB6C)]
	public static void DestroyTripleHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AF28);
		Release(instance, 0xA4, host);
		Release(instance, 0x9C, host);
		if (Release(instance, 0xA0, host))
		{
			host.Flush(1);
		}
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BBB48 deleting destructor of <see cref="DestroyTripleHolder"/>.</summary>
	[Original(0x006BBB48)]
	public static void DeleteTripleHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyTripleHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	private static void Begin(byte[] instance, IResourceHolderHost host, uint vtable)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static bool Release(byte[] instance, int offset, IResourceHolderHost host)
	{
		uint handle = Read(instance, offset);
		if (handle == 0)
		{
			return false;
		}
		host.ReleaseHandle(handle);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), 0);
		return true;
	}

	private static void FreeIfFlagged(byte[] instance, int flags, IResourceHolderHost host)
	{
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}
