using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The 0x2A8-byte map object whose vtable is <c>0xB1C580</c> (constructed by 0x006004D0 on top of the shared object
/// base 0x005E959C). While its linked switch is active, its update step copies up to ten linked target ids from its
/// set data (+0xF8, count at +0x8D0, id pairs at +0x8D4..+0x8FB) into the 8-byte entries at +0x250, reads its
/// position into +0x240 and, when the count is nonzero, spawns the linked effect 0x006E54A8.
/// </summary>
public static class LinkedEffectObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1C580;

	/// <summary>The object size the factory 0x0060043C allocates.</summary>
	public const int ObjectSize = 0x2A8;

	/// <summary>The offset of the position vector filled by 0x005E83C8.</summary>
	public const int PositionOffset = 0x240;

	/// <summary>The offset of the linked target count (0..10).</summary>
	public const int CountOffset = 0x24C;

	/// <summary>The offset of the first of the eleven 8-byte target entries (word id, word sub id, dword).</summary>
	public const int EntriesOffset = 0x250;

	/// <summary>The number of target entries the constructor resets.</summary>
	public const int EntryCount = 11;

	/// <summary>The number of id pairs the update step copies from the set data.</summary>
	public const int CopiedPairs = 10;

	/// <summary>The largest valid target count; any count outside 0..10 is read as zero.</summary>
	public const int MaximumCount = 10;

	/// <summary>The set data offset of the target count.</summary>
	public const int SetDataCountOffset = 0x8D0;

	/// <summary>The set data offset of the first id pair.</summary>
	public const int SetDataPairsOffset = 0x8D4;

	/// <summary>The offset of the flags word the constructor sets bit 0x20 in.</summary>
	public const int ExtraFlagsOffset = 0x190;

	/// <summary>The offset of the timer range the constructor sets to 5.</summary>
	public const int TimerRangeOffset = 0x1E8;

	/// <summary>The offset of the timer value handed to the effect spawn.</summary>
	public const int TimerOffset = 0x1E4;

	/// <summary>
	/// The 0x006001D0 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object
	/// (0x005C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006001D0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMapObjectHost host) =>
		MapObject.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>The 0x006001F4 destructor: stores <see cref="Vtable"/> and runs the object base destructor 0x005E61C8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006001F4)]
	public static void Destroy(uint instance, INativeMemory memory, IMapObjectHost host) => MapObject.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x00600244 handler (vtable slot 56): restarts the timer (0x005E7480) twice.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00600244)]
	public static void RestartTimerTwice(uint instance, IMapObjectHost host)
	{
		host.RestartTimer(instance);
		host.RestartTimer(instance);
	}

	/// <summary>
	/// The 0x00600258 update step (vtable slot 51). While the linked switch is not active it only runs the idle step
	/// 0x005E90E8. Otherwise it reads position 0 into +0x240; when the set data pointer plus 0x8D0 is null it stops
	/// there. It stores the set data's count (anything outside 0..10 becomes 0) at +0x24C, copies each of the ten
	/// id pairs whose address is not null into the next entry at +0x250 (8-byte stride, the dword left alone),
	/// spawns the linked effect (0x006E54A8) when the count is nonzero, and restarts the timer.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00600258)]
	public static void Update(uint instance, INativeMemory memory, IMapObjectHost host)
	{
		if (host.IsActivated(instance) == 0)
		{
			host.IdleStep(instance);
			return;
		}
		uint position = instance + PositionOffset;
		host.ReadPosition(instance, 0, position);
		uint source = memory.ReadUInt32(instance + MapObject.SetDataOffset);
		if (unchecked(source + SetDataCountOffset) == 0)
			return;
		int count = unchecked((int)memory.ReadUInt32(source + SetDataCountOffset));
		if (count < 0 || count > MaximumCount)
			count = 0;
		memory.WriteUInt32(instance + CountOffset, unchecked((uint)count));
		uint destination = instance + EntriesOffset;
		for (int k = 0; k < CopiedPairs; k++)
		{
			uint pair = unchecked(source + SetDataPairsOffset + (uint)(4 * k));
			if (pair == 0)
				continue;
			memory.WriteUInt16(destination, memory.ReadUInt16(pair));
			memory.WriteUInt16(destination + 2, memory.ReadUInt16(unchecked(pair + 2)));
			destination += 8;
		}
		if (memory.ReadUInt32(instance + CountOffset) != 0)
		{
			uint timer = memory.ReadUInt32(instance + TimerOffset);
			host.SpawnEffect(memory.ReadUInt32(instance + MapObject.SetDataOffset), position, instance + CountOffset, timer);
		}
		host.RestartTimer(instance);
	}

	/// <summary>
	/// The 0x0060043C factory (cdecl): returns zero for a zero argument or a failed 0x2A8-byte allocation, otherwise
	/// constructs the object with <see cref="Construct"/> under the task list at 0x00ACA36C and returns it.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The new object's address, or zero.</returns>
	[Original(0x0060043C)]
	public static uint Create(uint argument, INativeMemory memory, IMapObjectHost host) =>
		MapObject.Create(ObjectSize, argument, (instance, parent, value) => Construct(instance, parent, value, memory, host), host);

	/// <summary>
	/// The 0x006004D0 constructor (thiscall, two arguments): runs the object base constructor 0x005E959C, stores
	/// <see cref="Vtable"/>, resets the eleven entries at +0x250 to (0xFFFF, 0, 0), clears the count, sets bit 0x20
	/// at +0x190, the timer range +0x1E8 to 5 and bits 0x22 in the state flags at +0x1DC. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list handed to the base constructor.</param>
	/// <param name="argument">The spawn argument handed to the base constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x006004D0)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IMapObjectHost host)
	{
		host.ConstructBase(instance, parent, argument);
		memory.WriteUInt32(instance, Vtable);
		for (int k = 0; k < EntryCount; k++)
		{
			uint entry = instance + EntriesOffset + (uint)(8 * k);
			memory.WriteUInt16(entry, 0xFFFF);
			memory.WriteUInt16(entry + 2, 0);
			memory.WriteUInt32(entry + 4, 0);
		}
		uint extra = memory.ReadUInt32(instance + ExtraFlagsOffset);
		uint flags = memory.ReadUInt32(instance + MapObject.StateFlagsOffset);
		memory.WriteUInt32(instance + CountOffset, 0);
		memory.WriteUInt32(instance + TimerRangeOffset, 5);
		memory.WriteUInt32(instance + ExtraFlagsOffset, extra | 0x20);
		memory.WriteUInt32(instance + MapObject.StateFlagsOffset, flags | 0x22);
		return instance;
	}
}
