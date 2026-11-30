using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The teardown of the object whose vtable is <c>0xB3AB38</c>: it owns two child objects at +0x44 and +0x48
/// (native addresses, released through their virtual destructor with flag 1) before its base destructor runs.
/// </summary>
public static class DualChildObject
{
	/// <summary>The vtable the destructor restores at +0.</summary>
	public const uint Vtable = 0x00B3AB38;

	/// <summary>The offset of the child released second.</summary>
	public const int SecondChildOffset = 0x44;

	/// <summary>The offset of the child released first.</summary>
	public const int FirstChildOffset = 0x48;

	/// <summary>
	/// The 0x006BA514 destructor: restores <see cref="Vtable"/>, releases and clears the child at +0x48 and then
	/// the one at +0x44 (each with its virtual destructor and flag 1), then runs the base destructor 0x4F7078.
	/// </summary>
	[Original(0x006BA514)]
	public static void Destroy(byte[] instance, Action<uint, int> destroyChild, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyChild);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		ReleaseChild(instance, FirstChildOffset, destroyChild);
		ReleaseChild(instance, SecondChildOffset, destroyChild);
		destroyBase(instance);
	}

	/// <summary>
	/// The 0x006BA4F0 deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0
	/// of <paramref name="flags"/> is set.
	/// </summary>
	[Original(0x006BA4F0)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<uint, int> destroyChild, Action<byte[]> destroyBase, Action<byte[]> free)
	{
		ArgumentNullException.ThrowIfNull(free);
		Destroy(instance, destroyChild, destroyBase);
		if ((flags & 1) != 0)
		{
			free(instance);
		}
	}

	private static void ReleaseChild(byte[] instance, int offset, Action<uint, int> destroyChild)
	{
		uint child = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));
		if (child == 0)
		{
			return;
		}
		destroyChild(child, 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), 0);
	}
}
