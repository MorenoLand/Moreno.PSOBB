using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The slot table gate object (vtable <c>0x00B36760</c>): a map object that registers itself in the table of sixteen slot records at <c>0x00A8FE80</c> by the group in +0xCC and the slot in +0xE4,
/// sends gate messages to players and switches its colliders. The record of a group holds a single entry at +0 and four slot entries at +4.
/// </summary>
public static class SlotTableGateObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B36760;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9928;

	/// <summary>The table of sixteen pointers to slot records.</summary>
	public const uint SlotTable = 0x00A8FE80;

	/// <summary>The number of groups in the slot table.</summary>
	public const int GroupCount = 16;

	/// <summary>The number of slot entries of a group.</summary>
	public const int SlotCount = 4;

	/// <summary>The size of a slot record.</summary>
	public const int RecordSize = 0x18;

	/// <summary>The global holding the index of the player the gate acts on.</summary>
	public const uint PlayerIndexGlobal = 0x00A9C4F4;

	/// <summary>The three tuning floats <see cref="InitializeTuning"/> stores (1.0, 8.0 and 1.5).</summary>
	public const uint TuningFirst = 0x00A8FEC0, TuningSecond = 0x00A8FEC4, TuningThird = 0x00A8FEC8;

	/// <summary>The fields of the object: the first and second keys from the spawn record, the collider count, the state word, the flag word, the player mask, the group and the slot.</summary>
	public const uint KeyOne = 0x84, KeyTwo = 0x88, ColliderCount = 0xA8, StateWord = 0xC8, Flags = 0xD0, PlayerMask = 0xDC, Group = 0xCC, Slot = 0xE4;

	/// <summary>The flag bit that <see cref="ClearFlagBitEight"/> and <see cref="ApplyPlayerExitAndClearFlag"/> clear.</summary>
	public const uint FlagBitEight = 8;

	/// <summary>The collider flags the gate sets and clears.</summary>
	public const uint ColliderFlags = 0x300;

	/// <summary>
	/// The 0x006751A8 function (cdecl, one argument): registers the object as the single entry of the group in +0xCC, allocating the group's record when it does not exist. Returns 1 when it is registered,
	/// and 0 for a null object, a group outside 0..15 or a taken entry. When the allocation fails the original goes on to read the entry through a null record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the object was registered, else 0.</returns>
	[Original(0x006751A8)]
	public static uint RegisterByGroup(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		if (instance == 0)
			return 0;
		int group = unchecked((int)memory.ReadUInt32(instance + Group));
		if (group < 0 || group >= GroupCount)
			return 0;
		uint record = EnsureRecord(group, memory, host);
		if (memory.ReadUInt32(record) != 0)
			return 0;
		memory.WriteUInt32(record, instance);
		return 1;
	}

	/// <summary>
	/// The 0x00675354 function (cdecl, one argument): registers the object in the slot (+0xE4, 0..3) of the group (+0xCC, 0..15), allocating the group's record when it does not exist. Returns 1 when it is
	/// registered, and 0 for a null object, a group or slot out of range or a taken slot. When the allocation fails the original goes on to read the slot through a null record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the object was registered, else 0.</returns>
	[Original(0x00675354)]
	public static uint RegisterBySlot(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		if (instance == 0)
			return 0;
		int group = unchecked((int)memory.ReadUInt32(instance + Group));
		int slot = unchecked((int)memory.ReadUInt32(instance + Slot));
		if (group < 0 || group >= GroupCount)
			return 0;
		if (slot < 0 || slot >= SlotCount)
			return 0;
		uint record = EnsureRecord(group, memory, host);
		uint entry = unchecked(record + (uint)slot * 4);
		if (memory.ReadUInt32(entry + 4) != 0)
			return 0;
		memory.WriteUInt32(entry + 4, instance);
		return 1;
	}

	private static uint EnsureRecord(int group, INativeMemory memory, ISlotGateModelHost host)
	{
		uint table = SlotTable + (uint)group * 4;
		uint record = memory.ReadUInt32(table);
		if (record == 0)
		{
			record = host.New(RecordSize);
			if (record != 0)
			{
				memory.WriteUInt32(record, 0);
				memory.WriteUInt32(record + 4, 0);
				memory.WriteUInt32(record + 8, 0);
				memory.WriteUInt32(record + 0xC, 0);
				memory.WriteUInt32(record + 0x10, 0);
				memory.WriteUInt32(record + 0x14, 0);
			}
			memory.WriteUInt32(table, record);
		}
		return record;
	}

	/// <summary>The 0x00675248 function (thiscall, one argument, ret 4): sends the gate message with the sign-extended low word of the argument and the slot in +0xE4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="code">The message code.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675248)]
	public static void SendGateCode(uint instance, short code, INativeMemory memory, ISlotGateModelHost host) =>
		host.SendGateMessage(instance, code, memory.ReadUInt32(instance + Slot));

	/// <summary>The 0x0067525C function (thiscall, ret 4; the argument is ignored): sends the gate message 4 with the slot in +0xE4 when the player mask at +0xDC is not zero.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067525C)]
	public static void SendGateCodeFour(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		if (memory.ReadUInt32(instance + PlayerMask) != 0)
			host.SendGateMessage(instance, 4, memory.ReadUInt32(instance + Slot));
	}

	/// <summary>The 0x00675278 function: sets the flags 0x300 on the colliders 1 up to the collider count (+0xA8) and returns 1.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1.</returns>
	[Original(0x00675278)]
	public static uint EnableColliders(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		for (int index = 1; index < unchecked((int)memory.ReadUInt32(instance + ColliderCount)); index++)
			host.SetColliderFlags(instance, (uint)index, ColliderFlags);
		return 1;
	}

	/// <summary>The 0x00675544 function (vtable slot 14): clears the flags 0x300 on the colliders 1 up to the collider count (+0xA8) when the player mask (+0xDC) is zero.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00675544)]
	public static void DisableColliders(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		if (memory.ReadUInt32(instance + PlayerMask) != 0)
			return;
		for (int index = 1; index < unchecked((int)memory.ReadUInt32(instance + ColliderCount)); index++)
			host.ClearColliderFlags(instance, (uint)index, ColliderFlags);
	}

	/// <summary>
	/// The 0x006752C0 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and descriptor, sets the state word (+0xC8) to 1, copies the keys +0x84 and +0x88
	/// to the group (+0xCC) and slot (+0xE4) and registers the object by slot. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006752C0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotGateModelHost host)
	{
		host.ConstructGateBase(instance, parent, spawn);
		uint group = memory.ReadUInt32(instance + KeyOne);
		uint slot = memory.ReadUInt32(instance + KeyTwo);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		memory.WriteUInt16(instance + StateWord, 1);
		memory.WriteUInt32(instance + Group, group);
		memory.WriteUInt32(instance + Slot, slot);
		RegisterBySlot(instance, memory, host);
		return instance;
	}

	/// <summary>The 0x0067541C function: stores the tuning floats 1.0, 8.0 and 1.5 at 0x00A8FEC0, 0x00A8FEC4 and 0x00A8FEC8.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067541C)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirst, 0x3F800000);
		memory.WriteUInt32(TuningSecond, 0x41000000);
		memory.WriteUInt32(TuningThird, 0x3FC00000);
	}

	/// <summary>
	/// The 0x0067543C function: when the player of the index in 0x00A9C4F4 exists and its bit is set in the object's player mask, it sends the player the begin command (-1) unless the player's flag word
	/// at +0x33C has bit 0, sets the player bits 0 to 3, sets the HUD marker bit and runs the first and second HUD slot actions for the index.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067543C)]
	public static void ApplyPlayerEntry(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		uint player = host.FindPlayer(memory.ReadUInt32(PlayerIndexGlobal));
		if (player == 0)
			return;
		if (host.HasPlayerBit(instance, memory.ReadUInt16(PlayerIndexGlobal)) == 0)
			return;
		if ((memory.ReadUInt32(player + 0x33C) & 1) == 0)
			host.SendPlayerBeginCommand(player, -1);
		host.SetPlayerBit(player, 0);
		host.SetPlayerBit(player, 1);
		host.SetPlayerBit(player, 2);
		host.SetPlayerBit(player, 3);
		host.SetHudMarkerBit();
		host.RunHudSlotActionFirst(memory.ReadUInt32(PlayerIndexGlobal));
		host.RunHudSlotActionSecond(memory.ReadUInt32(PlayerIndexGlobal));
	}

	/// <summary>
	/// The 0x006754D0 function: when the player of the index in 0x00A9C4F4 exists and its bit is set in the object's player mask, it sends the player the end command and clears its bit mask when the player's
	/// flag word at +0x33C has bit 0, clears the HUD marker bit and runs the third and fourth HUD slot actions for the index.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006754D0)]
	public static void ApplyPlayerExit(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		uint player = host.FindPlayer(memory.ReadUInt32(PlayerIndexGlobal));
		if (player == 0)
			return;
		if (host.HasPlayerBit(instance, memory.ReadUInt16(PlayerIndexGlobal)) == 0)
			return;
		if ((memory.ReadUInt32(player + 0x33C) & 1) != 0)
		{
			host.SendPlayerEndCommand(player);
			host.ClearPlayerBitMask(player);
		}
		host.ClearHudMarkerBit();
		host.RunHudSlotActionThird(memory.ReadUInt32(PlayerIndexGlobal));
		host.RunHudSlotActionFourth(memory.ReadUInt32(PlayerIndexGlobal));
	}

	/// <summary>The 0x00675594 function (vtable slot 12): clears bit 3 of the flag word at +0xD0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00675594)]
	public static void ClearFlagBitEight(uint instance, INativeMemory memory) =>
		memory.WriteUInt32(instance + Flags, memory.ReadUInt32(instance + Flags) & ~FlagBitEight);

	/// <summary>The 0x006755A4 function: runs <see cref="ApplyPlayerEntry"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006755A4)]
	public static void ApplyPlayerEntryThunk(uint instance, INativeMemory memory, ISlotGateModelHost host) => ApplyPlayerEntry(instance, memory, host);

	/// <summary>The 0x006755AC function: runs <see cref="ApplyPlayerExit"/>, then clears bit 3 of the flag word at +0xD0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006755AC)]
	public static void ApplyPlayerExitAndClearFlag(uint instance, INativeMemory memory, ISlotGateModelHost host)
	{
		ApplyPlayerExit(instance, memory, host);
		ClearFlagBitEight(instance, memory);
	}

	/// <summary>The 0x006755C8 function: clears the sixteen pointers of the slot table.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006755C8)]
	public static void ClearSlotTable(INativeMemory memory)
	{
		for (uint index = 0; index < GroupCount; index++)
			memory.WriteUInt32(SlotTable + index * 4, 0);
	}
}
