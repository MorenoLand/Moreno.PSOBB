using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// The effects attached to a player by the effect manager at +0x394 and the hit lookup that feeds them
/// (<c>0x0068C92C</c>..<c>0x0068CA14</c>, <c>0x0068CA4C</c>..<c>0x0068CB90</c>, <c>0x0068CBE4</c>).
/// </summary>
public static class PlayerAttachedEffectNative
{
	/// <summary>The offset of the effect manager inside the player.</summary>
	public const uint EffectManagerOffset = 0x394;

	/// <summary>The 0x0068C92C application: unless the lockout effect or the suppression holds, applies the kind 0x1C effect to the two linked targets (+0x394 and +0x398) of the manager.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C92C)]
	public static void ApplyLinkedTargetEffects(uint player, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.HasForceLockoutEffect(player) != 0 || host.IsEffectSuppressed(player) != 0)
			return;
		uint manager = player + EffectManagerOffset;
		uint first = memory.ReadUInt32(player + 0x394);
		if (first != 0)
			host.ApplyEffect(manager, memory.ReadUInt16(first + 0x1C), 0x1C);
		uint second = memory.ReadUInt32(player + 0x398);
		if (second != 0)
			host.ApplyEffect(manager, memory.ReadUInt16(second + 0x1C), 0x1C);
	}

	/// <summary>The 0x0068C984 removal: the same walk as <see cref="ApplyLinkedTargetEffects"/> with the removal call.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C984)]
	public static void RemoveLinkedTargetEffects(uint player, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.HasForceLockoutEffect(player) != 0 || host.IsEffectSuppressed(player) != 0)
			return;
		uint manager = player + EffectManagerOffset;
		uint first = memory.ReadUInt32(player + 0x394);
		if (first != 0)
			host.RemoveEffect(manager, memory.ReadUInt16(first + 0x1C), 0x1C);
		uint second = memory.ReadUInt32(player + 0x398);
		if (second != 0)
			host.RemoveEffect(manager, memory.ReadUInt16(second + 0x1C), 0x1C);
	}

	/// <summary>The 0x0068C9DC application: unless the lockout effect or the suppression holds, applies the kind 0x1FC effect to the entity id word at +0x390.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068C9DC)]
	public static void ApplyOwnEntityEffect(uint player, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.HasForceLockoutEffect(player) != 0 || host.IsEffectSuppressed(player) != 0)
			return;
		host.ApplyEffect(player + EffectManagerOffset, memory.ReadUInt16(player + 0x390), 0x1FC);
	}

	/// <summary>The 0x0068CA14 removal: the same as <see cref="ApplyOwnEntityEffect"/> with the removal call.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068CA14)]
	public static void RemoveOwnEntityEffect(uint player, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.HasForceLockoutEffect(player) != 0 || host.IsEffectSuppressed(player) != 0)
			return;
		host.RemoveEffect(player + EffectManagerOffset, memory.ReadUInt16(player + 0x390), 0x1FC);
	}

	/// <summary>
	/// The 0x0068CA4C hit effect: unless the lockout effect holds, classifies the two values (<see cref="ClassifyHitValues"/>); a non-zero class picks the effect by the mode of the block at +0x36C
	/// (1 at the +0x3A8 position, 2 and 3 to the +0x3B4 position when the mode table gives an entry, 4 and the unset mode with a recorded +0x370 through <see cref="ApplyEffectState"/>).
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="first">The first value (a float bit pattern).</param>
	/// <param name="second">The second value (a float bit pattern).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068CA4C)]
	public static void ApplyHitEffect(uint player, uint first, uint second, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.HasForceLockoutEffect(player) != 0)
			return;
		uint hitClass = ClassifyHitValues(player, first, second, host);
		if (hitClass == 0)
			return;
		uint manager = player + EffectManagerOffset;
		uint mode = host.GetEffectMode(player + 0x36C);
		switch (mode)
		{
			case 1:
				host.ApplyEffectAtPosition(manager, player + 0x3A8, 0x23A);
				return;
			case 2:
				if (host.GetModeTableEntry() != 0)
					host.ApplyEffectToPosition(manager, player + 0x3B4);
				return;
			case 3:
				if (host.GetModeTableEntry() != 0)
					host.ApplySecondEffectToPosition(manager, player + 0x3B4);
				return;
			case 4:
				ApplyEffectState(player, hitClass, host);
				return;
			case 0:
				if (memory.ReadUInt32(player + 0x370) != 0xFFFFFFFF)
					ApplyEffectState(player, hitClass, host);
				return;
			default:
				return;
		}
	}

	/// <summary>The 0x0068CB24 state: applies the first or second kind of the effect state of the manager at +0x390 to the player for the class 1 or 2; any other class does nothing.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="hitClass">The class from <see cref="ClassifyHitValues"/>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068CB24)]
	public static void ApplyEffectState(uint player, uint hitClass, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (hitClass == 1)
			host.ApplyEffectStateOne(player + 0x390, player);
		else if (hitClass == 2)
			host.ApplyEffectStateTwo(player + 0x390, player);
	}

	/// <summary>The 0x0068CB54 class: 1 when the first value is in the player's range, otherwise 2 when the second is, otherwise 0.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="first">The first value (a float bit pattern).</param>
	/// <param name="second">The second value (a float bit pattern).</param>
	/// <param name="host">The callees.</param>
	/// <returns>0, 1 or 2.</returns>
	[Original(0x0068CB54)]
	public static uint ClassifyHitValues(uint player, uint first, uint second, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsValueInRange(player, first) != 0)
			return 1;
		return host.IsValueInRange(player, second) != 0 ? 2u : 0u;
	}

	/// <summary>The 0x0068CB90 application: unless the lockout effect holds, applies the effects 0x11 and 0x12 to the second linked target (+0x398) when it exists.</summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068CB90)]
	public static void ApplySecondTargetPairEffects(uint player, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.HasForceLockoutEffect(player) != 0)
			return;
		uint manager = player + EffectManagerOffset;
		if (memory.ReadUInt32(player + 0x398) == 0)
			return;
		host.ApplyEffect(manager, memory.ReadUInt16(memory.ReadUInt32(player + 0x398) + 0x1C), 0x11);
		host.ApplyEffect(manager, memory.ReadUInt16(memory.ReadUInt32(player + 0x398) + 0x1C), 0x12);
	}

	/// <summary>
	/// The 0x0068CBE4 lookup: finds the hit record near the position raised by the +0x10 float of the block at +0x2B4, resets the mode block, copies the flagged position and offset triples of its inner record into the
	/// player (+0x3A8, +0x3B4, +0x3C, +0x448) and returns the record when its bit 0 is set.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="position">The address of the three-float position.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The record address, or zero when there is none or its bit 0 is clear.</returns>
	[Original(0x0068CBE4)]
	public static uint LookUpHitRecord(uint player, uint position, INativeMemory memory, IPlayerAttachedEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint block = memory.ReadUInt32(player + 0x2B4);
		uint x = memory.ReadUInt32(position);
		uint y = BitConverter.SingleToUInt32Bits((float)((double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(position + 4))
			+ BitConverter.UInt32BitsToSingle(memory.ReadUInt32(block + 0x10))));
		uint z = memory.ReadUInt32(position + 8);
		uint record = host.FindHitRecord([x, y, z], player + 0x128, 0x5F);
		if (record == 0)
			return 0;
		memory.WriteUInt32(player + 0x36C, 0);
		uint flags = memory.ReadUInt32(record);
		if ((flags & 0x10) != 0)
		{
			memory.WriteUInt32(player + 0x36C, 2);
			uint inner = memory.ReadUInt32(record + 4);
			memory.WriteUInt32(player + 0x3A8, memory.ReadUInt32(inner + 0x1C));
			memory.WriteUInt32(player + 0x3AC, memory.ReadUInt32(inner + 0x20));
			memory.WriteUInt32(player + 0x3B0, memory.ReadUInt32(inner + 0x24));
		}

		if ((flags & 4) != 0)
		{
			memory.WriteUInt32(player + 0x36C, memory.ReadUInt32(player + 0x36C) | 4);
			if (host.GetModeTableEntry() != 0)
				CopyTriple(memory, memory.ReadUInt32(record + 4), 0x38, player + 0x3B4);
		}

		if ((flags & 2) != 0)
		{
			memory.WriteUInt32(player + 0x36C, memory.ReadUInt32(player + 0x36C) | 8);
			if (host.GetModeTableEntry() != 0)
				CopyTriple(memory, memory.ReadUInt32(record + 4), 0x54, player + 0x3B4);
		}

		if ((flags & 8) != 0)
			memory.WriteUInt32(player + 0x36C, memory.ReadUInt32(player + 0x36C) | 0x10);
		if ((flags & 1) == 0)
			return 0;
		uint source = memory.ReadUInt32(record + 4);
		memory.WriteUInt32(player + 0x3C, memory.ReadUInt32(source + 4));
		source = memory.ReadUInt32(record + 4);
		memory.WriteUInt32(player + 0x448, memory.ReadUInt32(source + 0xC));
		memory.WriteUInt32(player + 0x44C, memory.ReadUInt32(source + 0x10));
		memory.WriteUInt32(player + 0x450, memory.ReadUInt32(source + 0x14));
		return record;
	}

	private static void CopyTriple(INativeMemory memory, uint source, uint sourceOffset, uint destination)
	{
		memory.WriteUInt32(destination, memory.ReadUInt32(source + sourceOffset));
		memory.WriteUInt32(destination + 4, memory.ReadUInt32(source + sourceOffset + 4));
		memory.WriteUInt32(destination + 8, memory.ReadUInt32(source + sourceOffset + 8));
	}
}
