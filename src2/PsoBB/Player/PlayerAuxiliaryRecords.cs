using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the small player records (<see cref="PlayerAuxiliaryRecords"/>).</summary>
public interface IPlayerAuxiliaryRecordsHost
{
	/// <summary>0x007BA980: the entity's current area value (thiscall).</summary>
	/// <param name="entity">The entity.</param>
	/// <returns>The value.</returns>
	uint GetAreaValue(uint entity);

	/// <summary>0x008114B0: whether the timer table holds the value (cdecl, two arguments).</summary>
	/// <param name="table">The table word.</param>
	/// <param name="value">The value.</param>
	/// <returns>Nonzero when held.</returns>
	uint IsTimerActive(uint table, uint value);

	/// <summary>0x00814C5C: switches the status display on or off (cdecl, one argument).</summary>
	/// <param name="enabled">One to switch it on, zero to switch it off.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint SetStatusDisplay(uint enabled);

	/// <summary>0x0082D6F0: sets the render flags (cdecl, one argument).</summary>
	/// <param name="flags">The flags.</param>
	void SetRenderFlags(uint flags);

	/// <summary>0x0082D6FC: sets the depth range (cdecl, two arguments).</summary>
	/// <param name="first">The first word.</param>
	/// <param name="second">The second word.</param>
	void SetDepthRange(uint first, uint second);

	/// <summary>0x0082D710: applies the colour record at <paramref name="color"/> (cdecl, one argument).</summary>
	/// <param name="color">The colour record.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint ApplyColor(uint color);
}

/// <summary>
/// The small player records at <c>0x00697944..0x00698373</c>: the bounded counters, the position trail reset, the combat stat snapshots,
/// the head position, the status timer (player +0x714) and the render state record (player +0x6E0).
/// </summary>
public static class PlayerAuxiliaryRecords
{
	/// <summary>The timer table word passed to <c>0x008114B0</c>.</summary>
	public const uint TimerTableGlobal = 0x00AAFCA0;

	/// <summary>The render flags word.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The two depth range words.</summary>
	public const uint DepthRangeGlobal = 0x00AF0360;

	/// <summary>The four render colour words.</summary>
	public const uint RenderColorGlobal = 0x00AF0370;

	/// <summary>The <c>0x00697944</c> store (thiscall, ret 4): stores the value when it lies in 0..99, else zero.</summary>
	/// <param name="instance">The counter.</param>
	/// <param name="value">The value.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The stored value.</returns>
	[Original(0x00697944)]
	public static uint SetBoundedCount(uint instance, int value, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint stored = value >= 0 && value <= 99 ? unchecked((uint)value) : 0;
		memory.WriteUInt32(instance, stored);
		return stored;
	}

	/// <summary>The <c>0x00697958</c> read (thiscall): the counter when it lies in 0..99, else zero.</summary>
	/// <param name="instance">The counter.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The bounded value.</returns>
	[Original(0x00697958)]
	public static uint GetBoundedCount(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int value = unchecked((int)memory.ReadUInt32(instance));
		return value >= 0 && value <= 99 ? unchecked((uint)value) : 0;
	}

	/// <summary>The <c>0x00697968</c> spend (thiscall, ret 4): subtracts the amount, returning 1, or clamps the counter at zero and returns 0 when the difference is negative.</summary>
	/// <param name="instance">The counter.</param>
	/// <param name="amount">The amount.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>One when the difference is non-negative.</returns>
	[Original(0x00697968)]
	public static uint SpendCount(uint instance, int amount, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return Spend(instance, amount, memory);
	}

	/// <summary>The <c>0x006981F8</c> spend of the counter at +4 (thiscall, ret 4), as <see cref="SpendCount"/>.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="amount">The amount.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>One when the difference is non-negative.</returns>
	[Original(0x006981F8)]
	public static uint SpendSecondCount(uint instance, int amount, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return Spend(instance + 4, amount, memory);
	}

	/// <summary>The <c>0x00697F48</c> position trail reset (thiscall): zeroes the 0x84-byte record.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00697F48)]
	public static void ClearPositionTrail(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		for (uint offset = 0; offset <= 0x80; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
	}

	/// <summary>
	/// The <c>0x00698034</c> snapshot (cdecl, five arguments): the combined stats of the item, weapon and unit blocks (the <c>0x0069807C</c>
	/// body entered at <c>0x00698088</c>) into the output, then the player's +0x2BC and +0x2BE words at +0x16 and +0x18; the blocks are assumed not to overlap the output.
	/// </summary>
	/// <param name="output">The output block.</param>
	/// <param name="player">The player.</param>
	/// <param name="item">The item bonus block.</param>
	/// <param name="weapon">The weapon stat block.</param>
	/// <param name="unit">The unit bonus block.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00698034)]
	public static void SnapshotCombatStats(uint output, uint player, uint item, uint weapon, uint unit, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		CombineCombatStats(output, item, weapon, unit, memory);
		memory.WriteUInt16(output + 0x16, memory.ReadUInt16(player + 0x2BC));
		memory.WriteUInt16(output + 0x18, memory.ReadUInt16(player + 0x2BE));
	}

	/// <summary>The <c>0x00698150</c> difference (cdecl, three arguments): the words +0..+0xA, +0x16 and +0x18 of the second block minus the first, in order.</summary>
	/// <param name="first">The first block.</param>
	/// <param name="second">The second block.</param>
	/// <param name="output">The output block.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The output block.</returns>
	[Original(0x00698150)]
	public static uint SubtractCombatStats(uint first, uint second, uint output, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		foreach (uint offset in (ReadOnlySpan<uint>)[0, 2, 4, 6, 8, 0xA, 0x16, 0x18])
		{
			ushort a = memory.ReadUInt16(first + offset);
			ushort b = memory.ReadUInt16(second + offset);
			memory.WriteUInt16(output + offset, unchecked((ushort)(b - a)));
		}
		return output;
	}

	/// <summary>The <c>0x006981D0</c> head position (thiscall, ret 4): the player's X and Z with Y raised by 1.2 times the +0x10 of its +0x2B4 block.</summary>
	/// <param name="instance">The output vector.</param>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The Z word.</returns>
	[Original(0x006981D0)]
	public static uint ComputeHeadPosition(uint instance, uint player, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double height = (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(memory.ReadUInt32(player + 0x2B4) + 0x10)) * BitConverter.UInt32BitsToSingle(0x3F99999A);
		memory.WriteUInt32(instance, memory.ReadUInt32(player + 0x38));
		memory.WriteUInt32(instance + 4, BitConverter.SingleToUInt32Bits((float)(height + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(player + 0x3C)))));
		uint z = memory.ReadUInt32(player + 0x40);
		memory.WriteUInt32(instance + 8, z);
		return z;
	}

	/// <summary>
	/// The <c>0x0069821C</c> status timer step (thiscall, ret 4): unless bit 2 is set, while the timer table holds the owner's area value
	/// it restarts an armed timer at 90 or counts it down and stops it at zero; otherwise it arms the timer.
	/// </summary>
	/// <param name="instance">The timer.</param>
	/// <param name="owner">The owner.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value.</returns>
	[Original(0x0069821C)]
	public static uint StepStatusTimer(uint instance, uint owner, INativeMemory memory, IPlayerAuxiliaryRecordsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance) & 2) != 0)
			return 1;
		uint table = memory.ReadUInt32(TimerTableGlobal);
		if (host.IsTimerActive(table, host.GetAreaValue(owner)) != 0)
		{
			uint flags = memory.ReadUInt32(instance);
			if ((flags & 1) != 0)
			{
				memory.WriteUInt32(instance + 4, 0x5A);
				memory.WriteUInt32(instance, flags & 0xFFFFFFFE);
				return 1;
			}
			uint running = CountDownStatusTimer(instance, memory);
			if (running != 0)
				return running;
			return StopStatusTimer(instance, memory, host);
		}
		if ((memory.ReadUInt32(instance) & 1) != 0)
			return 1;
		return ArmStatusTimer(instance, memory, host);
	}

	/// <summary>The <c>0x006982B0</c> arm (thiscall): sets bit 0 and switches the status display on.</summary>
	/// <param name="instance">The timer.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The display call's result.</returns>
	[Original(0x006982B0)]
	public static uint ArmStatusTimer(uint instance, INativeMemory memory, IPlayerAuxiliaryRecordsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, memory.ReadUInt32(instance) | 1);
		return host.SetStatusDisplay(1);
	}

	/// <summary>The <c>0x006982BC</c> countdown (thiscall): 1 for a negative counter; otherwise decrements it and returns whether it is still non-negative.</summary>
	/// <param name="instance">The timer.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>One or zero.</returns>
	[Original(0x006982BC)]
	public static uint CountDownStatusTimer(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int counter = unchecked((int)memory.ReadUInt32(instance + 4));
		if (counter < 0)
			return 1;
		counter--;
		memory.WriteUInt32(instance + 4, unchecked((uint)counter));
		return counter < 0 ? 0u : 1u;
	}

	/// <summary>The <c>0x006982D8</c> stop (thiscall): clears bit 0, sets the counter to -1 and switches the status display off.</summary>
	/// <param name="instance">The timer.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The display call's result.</returns>
	[Original(0x006982D8)]
	public static uint StopStatusTimer(uint instance, INativeMemory memory, IPlayerAuxiliaryRecordsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, memory.ReadUInt32(instance) & 0xFFFFFFFE);
		memory.WriteUInt32(instance + 4, 0xFFFFFFFF);
		return host.SetStatusDisplay(0);
	}

	/// <summary>The <c>0x006982EC</c> reset (thiscall): sets the four floats at +0x1C..+0x28 to 1.0.</summary>
	/// <param name="instance">The render state record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006982EC)]
	public static void ResetRenderScales(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		for (uint offset = 0x1C; offset <= 0x28; offset += 4)
			memory.WriteUInt32(instance + offset, 0x3F800000);
	}

	/// <summary>The <c>0x0069830C</c> capture (thiscall): copies the render flags, the depth range and the colour words into the record.</summary>
	/// <param name="instance">The render state record.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The last colour word.</returns>
	[Original(0x0069830C)]
	public static uint CaptureRenderState(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, memory.ReadUInt32(RenderFlagsGlobal));
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DepthRangeGlobal));
		memory.WriteUInt32(instance + 8, memory.ReadUInt32(DepthRangeGlobal + 4));
		for (uint i = 0; i < 16; i += 4)
			memory.WriteUInt32(instance + 0xC + i, memory.ReadUInt32(RenderColorGlobal + i));
		return memory.ReadUInt32(RenderColorGlobal + 12);
	}

	/// <summary>The <c>0x00698348</c> apply (thiscall): sets the render flags, the depth range and the colour from the record.</summary>
	/// <param name="instance">The render state record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The colour call's result.</returns>
	[Original(0x00698348)]
	public static uint ApplyRenderState(uint instance, INativeMemory memory, IPlayerAuxiliaryRecordsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SetRenderFlags(memory.ReadUInt32(instance));
		host.SetDepthRange(memory.ReadUInt32(instance + 4), memory.ReadUInt32(instance + 8));
		return host.ApplyColor(instance + 0xC);
	}

	/// <summary>The <c>0x0069836C</c> reset (thiscall): sets the float at +0x1C to 1.0.</summary>
	/// <param name="instance">The render state record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0069836C)]
	public static void ResetFirstRenderScale(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + 0x1C, 0x3F800000);
	}

	private static uint Spend(uint address, int amount, INativeMemory memory)
	{
		int value = unchecked((int)memory.ReadUInt32(address) - amount);
		if (value < 0)
		{
			memory.WriteUInt32(address, 0);
			return 0;
		}
		memory.WriteUInt32(address, unchecked((uint)value));
		return 1;
	}

	private static void CombineCombatStats(uint output, uint item, uint weapon, uint unit, INativeMemory memory)
	{
		Span<byte> stats = stackalloc byte[22];
		PlayerStatusController.CombineCombatStats(stats, ReadBytes(memory, item, 14), ReadBytes(memory, weapon, 6), ReadBytes(memory, unit, 30));
		for (int i = 0; i < stats.Length; i++)
			memory.WriteByte(output + (uint)i, stats[i]);
	}

	private static byte[] ReadBytes(INativeMemory memory, uint address, int length)
	{
		byte[] bytes = new byte[length];
		for (int i = 0; i < length; i++)
			bytes[i] = memory.ReadByte(address + (uint)i);
		return bytes;
	}
}
