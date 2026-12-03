using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the destructors of the <c>0x00B252E0</c> task object base and its subclasses.</summary>
public interface ITaskObjectB252E0Host
{
	/// <summary>0x007BA1F0: the task base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyTaskBase(byte[] instance);

	/// <summary>0x00857E98: frees a heap block (cdecl).</summary>
	/// <param name="buffer">The block.</param>
	void FreeBuffer(uint buffer);

	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);
}

/// <summary>
/// The task object base whose vtable is <c>0x00B252E0</c>, built directly on the task base (destructor
/// <c>0x007BA1F0</c>), and the base of the <c>0x00B2530C</c> (<see cref="TaskObjectB2530C"/>), <c>0x00B25338</c>
/// (<see cref="TaskObjectB25338"/>) and <c>0x00B25364</c> objects. The object is modelled as raw bytes.
/// </summary>
public static partial class TaskObjectB252E0
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B252E0;

	/// <summary>The <c>0x00613A28</c> destructor: stores <see cref="Vtable"/> and runs the task base destructor (<c>0x007BA1F0</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613A28)]
	public static void Destroy(byte[] instance, ITaskObjectB252E0Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		host.DestroyTaskBase(instance);
	}

	/// <summary>The <c>0x00613964</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613964)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITaskObjectB252E0Host host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}

/// <summary>
/// The task object whose vtable is <c>0x00B2530C</c>, derived from <see cref="TaskObjectB252E0"/>, which owns two heap
/// blocks at +0xBC and +0xC0.
/// </summary>
public static partial class TaskObjectB2530C
{
	/// <summary>The vtable the destructor stores at +0.</summary>
	public const uint Vtable = 0x00B2530C;

	/// <summary>The offset of the first owned heap block.</summary>
	public const int FirstBufferOffset = 0xBC;

	/// <summary>The offset of the second owned heap block.</summary>
	public const int SecondBufferOffset = 0xC0;

	/// <summary>
	/// The <c>0x006139AC</c> destructor: stores <see cref="Vtable"/>, frees the blocks at +0xBC and +0xC0 that are set
	/// (<c>0x00857E98</c>, the pointers are left as they are) and runs <see cref="TaskObjectB252E0.Destroy"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006139AC)]
	public static void Destroy(byte[] instance, ITaskObjectB252E0Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		FreeIfSet(instance, FirstBufferOffset, host);
		FreeIfSet(instance, SecondBufferOffset, host);
		TaskObjectB252E0.Destroy(instance, host);
	}

	private static void FreeIfSet(byte[] instance, int offset, ITaskObjectB252E0Host host)
	{
		uint buffer = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
		}
	}

	/// <summary>The <c>0x00613988</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613988)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITaskObjectB252E0Host host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}

/// <summary>The task object whose vtable is <c>0x00B25338</c>, derived from <see cref="TaskObjectB252E0"/>.</summary>
public static partial class TaskObjectB25338
{
	/// <summary>
	/// The <c>0x00613A78</c> deleting destructor: runs the class destructor (<c>0x00613A9C</c>) and frees the object
	/// (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="destroy">The class destructor <c>0x00613A9C</c>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00613A78)]
	public static void DeletingDestroy(byte[] instance, uint flags, Action<byte[]> destroy, ITaskObjectB252E0Host host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroy);
		ArgumentNullException.ThrowIfNull(host);
		destroy(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}
