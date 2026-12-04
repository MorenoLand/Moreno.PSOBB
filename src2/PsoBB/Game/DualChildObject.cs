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

	/// <summary>Bytes each child allocation takes.</summary>
	public const int ChildSize = 0x20;

	/// <summary>
	/// The 0x006BA5B4 constructor: runs the base constructor 0x4F7330 with <c>[0xACA37C]</c>, sets
	/// <see cref="Vtable"/> and +4 from <c>[0x9CE4C0]</c>, clears +0x38..+0x43, allocates (0x8581C5) and constructs
	/// the first child (0x4FF798) into +0x44 and initialises the list at +0x38 (0x4FF7BC, 8), then the second
	/// child (0x4FF8E8) into +0x48 and the list at +0x40 (0x4FF90C, 8); a failed allocation leaves a null child.
	/// Ends with +0x88 = 1 and +0x64..+0x97 except +0x88 cleared.
	/// </summary>
	[Original(0x006BA5B4)]
	public static void Construct(byte[] instance, uint baseArg, uint defaultWord, Action<byte[], uint> constructBase, Func<int, uint> allocate,
		Action<uint> constructFirstChild, Action<int, int> initFirstList, Action<uint> constructSecondChild, Action<int, int> initSecondList)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(allocate);
		ArgumentNullException.ThrowIfNull(constructFirstChild);
		ArgumentNullException.ThrowIfNull(initFirstList);
		ArgumentNullException.ThrowIfNull(constructSecondChild);
		ArgumentNullException.ThrowIfNull(initSecondList);
		constructBase(instance, baseArg);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(4), defaultWord);
		instance.AsSpan(0x38, 12).Clear();
		uint first = allocate(ChildSize);
		if (first != 0)
		{
			constructFirstChild(first);
		}
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(SecondChildOffset), first);
		initFirstList(0x38, 8);
		uint second = allocate(ChildSize);
		if (second != 0)
		{
			constructSecondChild(second);
		}
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(FirstChildOffset), second);
		initSecondList(0x40, 8);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(0x88), 1);
		instance.AsSpan(0x8C, 12).Clear();
		instance.AsSpan(0x64, 0x20).Clear();
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(0x84), 0);
	}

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
