using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the player command relay object (vtable <c>0x00B35998</c>) at <c>0x0066ED80..0x0066EE6F</c>.</summary>
public interface IPlayerCommandRelayHost : INativeObjectHost
{
	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>
	/// Calls the player vtable slot 0x60 function <paramref name="function"/> with the player in <c>ecx</c> and the stack arguments player, command, value, 0, -1 and -1 (ret 0x18); its float result in st0 is discarded.
	/// </summary>
	void InvokePlayerCommand(uint function, uint player, uint command, uint value);
}

/// <summary>The player command relay object (vtable <c>0x00B35998</c>): a task that sends one command to a player slot and then marks itself for release.</summary>
public static class PlayerCommandRelayObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35998;

	/// <summary>The offset of the vtable slot of the player the command goes through.</summary>
	public const uint PlayerCommandSlotOffset = 0x60;

	/// <summary>The command the object sends.</summary>
	public const uint Command = 0x15;

	/// <summary>The 0x0066ED80 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066ED80)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IPlayerCommandRelayHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0066EDA4 destructor: stores the vtable and runs the task object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066EDA4)]
	public static void Destroy(uint instance, INativeMemory memory, IPlayerCommandRelayHost host) => NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x0066EDF4 constructor (thiscall, player slot word, value and parent, ret 0xC): runs the task object base constructor with the parent, stores the vtable, the value (+0x1C) and the slot (+0x20). Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="playerSlot">The player slot (the low word of the first argument).</param>
	/// <param name="value">The value passed with the command.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066EDF4)]
	public static uint Construct(uint instance, ushort playerSlot, uint value, uint parent, INativeMemory memory, IPlayerCommandRelayHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0x1C, value);
		memory.WriteUInt16(instance + 0x20, playerSlot);
		return instance;
	}

	/// <summary>The 0x0066EE20 function (vtable slot 1): sends command 0x15 and the value to the player of the stored slot through its vtable slot 0x60, then sets flag 1 of the flag word (+8). Does nothing when the slot is empty.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066EE20)]
	public static void Relay(uint instance, INativeMemory memory, IPlayerCommandRelayHost host)
	{
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0x20));
		if (player == 0)
			return;
		uint value = memory.ReadUInt32(instance + 0x1C);
		uint function = memory.ReadUInt32(memory.ReadUInt32(player) + PlayerCommandSlotOffset);
		host.InvokePlayerCommand(function, player, Command, value);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}
}
