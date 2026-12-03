using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the actor item storage records (<see cref="ActorItemStorage"/>).</summary>
public interface IActorItemStorageHost
{
	/// <summary>0x00858736: the C runtime vector constructor (stdcall, five arguments, ret 0x14).</summary>
	void ConstructVector(uint array, uint size, uint count, uint constructor, uint destructor);

	/// <summary>0x008586D6: the C runtime vector destructor (stdcall, four arguments, ret 0x10).</summary>
	void DestructVector(uint array, uint size, uint count, uint destructor);

	/// <summary>0x005D6A3C: clears an item's 0x14 bytes to the empty item (thiscall).</summary>
	void ClearItem(uint item);
}

/// <summary>
/// The two records of 30 item slots the actor code builds: the storage block (constructor and destructor) and the character
/// item record with its slots at +0x160.
/// </summary>
public static class ActorItemStorage
{
	/// <summary>The number of item slots in either record.</summary>
	public const int SlotCount = 30;

	private const uint ElementConstructor = 0x004DA288;
	private const uint ElementDestructor = 0x0061CDB0;

	/// <summary>
	/// 0x006855DC: clears the header, constructs the four 14-element vectors at +0x3F0, +0x428, +0x464 and +0x49C, clears the 30 slots
	/// (28 bytes each from +0x0C, their items at +0x0C of the slot) and the words at +0x3EC, +0x460, +0x4E8 and +0.
	/// </summary>
	/// <param name="instance">The record (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The record.</returns>
	[Original(0x006855DC)]
	public static uint Construct(uint instance, INativeMemory memory, IActorItemStorageHost host)
	{
		memory.WriteByte(instance + 4, 0);
		memory.WriteByte(instance + 5, 0);
		memory.WriteUInt16(instance + 6, 0);
		memory.WriteUInt32(instance + 8, 0);
		host.ConstructVector(instance + 0x3F0, 4, 0xE, ElementConstructor, ElementDestructor);
		host.ConstructVector(instance + 0x428, 4, 0xE, ElementConstructor, ElementDestructor);
		memory.WriteUInt32(instance + 0x3EC, 0);
		host.ConstructVector(instance + 0x464, 4, 0xE, ElementConstructor, ElementDestructor);
		host.ConstructVector(instance + 0x49C, 4, 0xE, ElementConstructor, ElementDestructor);
		memory.WriteUInt32(instance + 0x460, 0);
		for (uint index = 0; index < SlotCount; index++)
		{
			uint slot = instance + 0xC + 28 * index;
			memory.WriteByte(slot + 5, 0xFF);
			memory.WriteByte(slot + 4, 0);
			memory.WriteUInt32(slot + 8, 0);
			memory.WriteByte(slot + 7, 0);
			memory.WriteByte(slot + 6, 0);
			host.ClearItem(slot + 0xC);
		}

		memory.WriteUInt32(instance + 0x4E8, 0);
		memory.WriteUInt32(instance, 0);
		return instance;
	}

	/// <summary>0x00685724: destroys the four 14-element vectors of <see cref="Construct"/> (at +0x49C, +0x464, +0x428 and +0x3F0); the slots need no destructor.</summary>
	/// <param name="instance">The record (thiscall <c>ecx</c>).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685724)]
	public static void Destruct(uint instance, IActorItemStorageHost host)
	{
		host.DestructVector(instance + 0x49C, 4, 0xE, ElementDestructor);
		host.DestructVector(instance + 0x464, 4, 0xE, ElementDestructor);
		host.DestructVector(instance + 0x428, 4, 0xE, ElementDestructor);
		host.DestructVector(instance + 0x3F0, 4, 0xE, ElementDestructor);
	}

	/// <summary>
	/// 0x006857F0: resets the character item record: clears the fields at +0x00..+0xAC and +0x15C, clears the 30 slots (28 bytes each from
	/// +0x160, their items at +0x08 of the slot), sets the word and id fields to 0xFFFF and the 19 bytes at +0xB4 to 0xFF.
	/// </summary>
	/// <param name="instance">The record (thiscall <c>ecx</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The record.</returns>
	[Original(0x006857F0)]
	public static uint ResetCharacterItems(uint instance, INativeMemory memory, IActorItemStorageHost host)
	{
		for (uint offset = 0x28; offset != 0x64; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		memory.WriteByte(instance + 0x68, 0);
		memory.WriteByte(instance + 0x69, 0);
		memory.WriteUInt16(instance + 0x6A, 0);
		memory.WriteUInt32(instance + 0x6C, 0);
		memory.WriteUInt32(instance + 0x70, 0);
		memory.WriteUInt32(instance + 0x74, 0);
		memory.WriteUInt16(instance + 0x78, 0xFFFF);
		memory.WriteUInt32(instance + 0x7C, 0);
		memory.WriteUInt32(instance + 0x80, 0);
		memory.WriteUInt32(instance + 0x84, 0);
		memory.WriteUInt32(instance + 0x88, 0);
		memory.WriteUInt32(instance + 0x8C, 0);
		memory.WriteUInt16(instance + 0x7A, 0);
		memory.WriteUInt32(instance + 0x90, 0xFFFF);
		memory.WriteUInt32(instance + 0x94, 0);
		memory.WriteUInt16(instance + 0x98, 0);
		memory.WriteUInt16(instance + 0x9A, 0);
		memory.WriteUInt32(instance + 0xA0, 0);
		memory.WriteUInt32(instance + 0xA8, 0);
		memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + 0x15C, 0);
		for (uint index = 0; index < SlotCount; index++)
		{
			uint slot = instance + 0x160 + 0x1C * index;
			memory.WriteByte(slot + 1, 0xFF);
			memory.WriteByte(slot, 0);
			memory.WriteUInt32(slot + 4, 0);
			memory.WriteByte(slot + 3, 0);
			memory.WriteByte(slot + 2, 0);
			host.ClearItem(slot + 8);
		}

		memory.WriteUInt32(instance + 0x10, 0);
		memory.WriteUInt16(instance + 2, 0);
		memory.WriteUInt32(instance + 0xC, 0);
		memory.WriteUInt16(instance, 0xFFFF);
		memory.WriteUInt32(instance + 4, 0);
		memory.WriteUInt32(instance + 8, 0);
		memory.WriteUInt32(instance + 0x1C, 0);
		memory.WriteUInt32(instance + 0x18, 0);
		memory.WriteUInt32(instance + 0x14, 0);
		memory.WriteUInt16(instance + 0x20, 0);
		memory.WriteUInt16(instance + 0x22, 0);
		memory.WriteUInt16(instance + 0x24, 0);
		memory.WriteUInt16(instance + 0x26, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0x4A8, 0);
		memory.WriteUInt32(instance + 0xB0, 0);
		for (uint offset = 0xB4; offset <= 0xC6; offset++)
			memory.WriteByte(instance + offset, 0xFF);
		return instance;
	}
}
