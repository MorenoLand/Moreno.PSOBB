using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the quest flag gate object (the refresh, the flag write and the vtable forwarder at <c>0x006591C0</c>).</summary>
public interface IQuestFlagGateHost
{
	/// <summary>0x006BB450: reads quest flag <paramref name="flag"/> of <paramref name="player"/> (cdecl, two arguments); 1, 0, or -1 when out of range.</summary>
	/// <param name="player">The player argument (the dword at <see cref="QuestFlagGateObjects.PlayerGlobal"/>).</param>
	/// <param name="flag">The flag id.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint ReadQuestFlag(uint player, uint flag);

	/// <summary>0x006BB2DC: sets quest flag <paramref name="flag"/> of <paramref name="player"/> (cdecl, two arguments).</summary>
	/// <param name="player">The player argument.</param>
	/// <param name="flag">The flag id.</param>
	void SetQuestFlag(uint player, uint flag);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and no stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function);
}

/// <summary>
/// The quest flag gate: an object that follows a quest flag chosen by the index at +0xC8 through the table at <see cref="FlagTable"/> and notifies itself
/// through its vtable when the flag changes.
/// </summary>
public static class QuestFlagGateObjects
{
	/// <summary>The dword passed as the player argument of the quest flag calls.</summary>
	public const uint PlayerGlobal = 0x00A9CD68;

	/// <summary>The table of quest flag ids, indexed by the gate index.</summary>
	public const uint FlagTable = 0x00937B60;

	/// <summary>The offset of the gate index.</summary>
	public const uint IndexOffset = 0xC8;

	/// <summary>The offset of the gate mode; mode 2 gates are never refreshed.</summary>
	public const uint ModeOffset = 0xD0;

	/// <summary>The offset of the cached flag state (0 or 1).</summary>
	public const uint StateOffset = 0xD4;

	/// <summary>The vtable offset of the function the refresh calls when the state changed.</summary>
	public const uint ChangedSlotOffset = 0x50;

	/// <summary>The vtable offset of the function the forwarder at <c>0x006591C0</c> calls.</summary>
	public const uint ForwardedSlotOffset = 0x48;

	private static uint FlagId(uint instance, INativeMemory memory) =>
		memory.ReadUInt32(unchecked(FlagTable + memory.ReadUInt32(instance + IndexOffset) * 4));

	/// <summary>
	/// The 0x00659144 refresh: unless the mode at +0xD0 is 2, reads the gate's quest flag, stores 1 or 0 at +0xD4 (any non-zero result counts as set) and calls
	/// the vtable function at +0x50 when the stored state differs from the previous one.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659144)]
	public static void RefreshState(uint instance, INativeMemory memory, IQuestFlagGateHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + ModeOffset) == 2)
			return;
		uint previous = memory.ReadUInt32(instance + StateOffset);
		uint state = host.ReadQuestFlag(memory.ReadUInt32(PlayerGlobal), FlagId(instance, memory)) != 0 ? 1u : 0u;
		memory.WriteUInt32(instance + StateOffset, state);
		if (previous != state)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + ChangedSlotOffset));
	}

	/// <summary>The 0x006591A4 flag write: sets the gate's quest flag.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006591A4)]
	public static void SetGateFlag(uint instance, INativeMemory memory, IQuestFlagGateHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SetQuestFlag(memory.ReadUInt32(PlayerGlobal), FlagId(instance, memory));
	}

	/// <summary>The 0x006591C0 forwarder: calls the vtable function at +0x48 with no arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the virtual function.</returns>
	[Original(0x006591C0)]
	public static uint CallForwardedSlot(uint instance, INativeMemory memory, IQuestFlagGateHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + ForwardedSlotOffset));
	}
}
