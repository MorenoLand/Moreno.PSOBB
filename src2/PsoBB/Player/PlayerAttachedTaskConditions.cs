using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player-slot task at vtable <c>0x00B398B8</c> (<see cref="PlayerAttachedTaskConditions"/>).</summary>
public interface IPlayerAttachedTaskConditionsHost : INativeObjectHost
{
	/// <summary>0x0069862C: resolves the slot binding at <paramref name="binding"/> (slot word, player pointer at +4); nonzero when a player occupies it (thiscall).</summary>
	uint ResolvePlayerSlot(uint binding);

	/// <summary>0x0068C0B4: whether the player can take part (thiscall).</summary>
	bool CanPlayerTakePart(uint player);

	/// <summary>0x0068C160: whether the player is ready for the notification (thiscall).</summary>
	bool IsPlayerReadyForNotification(uint player);

	/// <summary>0x007B4D18: the field object with the given id, or zero (cdecl, one argument).</summary>
	uint FindFieldObject(uint id);

	/// <summary>The found object's virtual function at vtable +0x2C (read into <paramref name="function"/>), given the player's id word (thiscall, one argument, ret 4).</summary>
	void NotifyFieldObject(uint target, uint function, uint playerId);
}

/// <summary>
/// The 0x24-byte player-slot task at vtable <c>0x00B398B8</c>: the slot binding sits at +0x1C (slot word) and +0x20 (resolved player),
/// and its update notifies the player's locked field object.
/// </summary>
public static class PlayerAttachedTaskConditions
{
	/// <summary>The task vtable.</summary>
	public const uint Vtable = 0x00B398B8;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TaskNameGlobal = 0x009CB9CC;

	/// <summary>The 0x00698588 constructor: runs the base constructor, stores the vtable, clears the binding and stores the slot word.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="slot">The slot (only the low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task (the original's <c>eax</c>).</returns>
	[Original(0x00698588)]
	public static uint Construct(uint instance, uint parent, uint slot, INativeMemory memory, IPlayerAttachedTaskConditionsHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt16(instance + 0x1E, 0xFFFF);
		memory.WriteUInt32(instance + 0x20, 0);
		memory.WriteUInt16(instance + 0x1C, 0xFFFF);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TaskNameGlobal));
		memory.WriteUInt16(instance + 0x1C, unchecked((ushort)slot));
		return instance;
	}

	/// <summary>The 0x006985C8 update: for a live, ready player, notifies the field object its lock bank (+0x45C) targets (word +0x108C) and sets bit 0 of the flag word at +8.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>: zero when a check fails, otherwise the new flag word with the high half set.</returns>
	[Original(0x006985C8)]
	public static uint Update(uint instance, INativeMemory memory, IPlayerAttachedTaskConditionsHost host)
	{
		if (host.ResolvePlayerSlot(instance + 0x1C) == 0)
			return 0;
		uint player = memory.ReadUInt32(instance + 0x20);
		if (!host.CanPlayerTakePart(player) || !host.IsPlayerReadyForNotification(player))
			return 0;
		uint bank = memory.ReadUInt32(player + 0x45C);
		uint target = host.FindFieldObject(memory.ReadUInt16(bank + 0x108C));
		if (target == 0)
			return 0;
		host.NotifyFieldObject(target, memory.ReadUInt32(memory.ReadUInt32(target) + 0x2C), memory.ReadUInt16(player + 0x1C));
		uint flags = memory.ReadUInt16(instance + 8) | 0xFFFF0001u;
		memory.WriteUInt16(instance + 8, unchecked((ushort)flags));
		return flags;
	}
}
