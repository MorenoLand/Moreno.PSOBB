using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// The android trap stock at player +0x89C: four signed trap counts, of which indices 0, 1 and 3 are used; the cap of each
/// grows with the level for the android classes 2, 4, 5 and 9 and never exceeds 20.
/// </summary>
public static class AndroidTrapStock
{
	/// <summary>The largest count a trap slot holds.</summary>
	public const int CountLimit = 20;

	/// <summary>The 0x00698790 cap of one trap slot (cdecl): (level + 1) / divisor + 2 by class and slot, truncated to a signed byte and clamped to 0..20.</summary>
	/// <param name="level">The player level.</param>
	/// <param name="playerClass">The class (only the low byte is used).</param>
	/// <param name="index">The trap slot.</param>
	/// <returns>The cap (0 for non-android classes and unused slots, which then clamps to 0).</returns>
	[Original(0x00698790)]
	public static int MaxCount(int level, uint playerClass, int index)
	{
		int divisor = unchecked((sbyte)playerClass) switch
		{
			2 => index switch { 0 => 11, 1 or 3 => 7, _ => 0 },
			4 => index switch { 0 => 7, 1 => 9, 3 => 11, _ => 0 },
			5 => index switch { 0 => 7, 1 => 11, 3 => 9, _ => 0 },
			9 => index switch { 0 => 9, 1 or 3 => 10, _ => 0 },
			_ => 0,
		};
		int count = 0;
		if (divisor != 0)
			count = unchecked((sbyte)(unchecked(level + 1) / divisor + 2));
		return count < 0 || count > CountLimit ? CountLimit : count;
	}

	/// <summary>The 0x0069872C check: whether the slot's signed count is zero or less (thiscall, ret 4).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="index">The trap slot (not range-checked).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the slot is empty, otherwise 0.</returns>
	[Original(0x0069872C)]
	public static uint IsEmpty(uint instance, uint index, INativeMemory memory) =>
		unchecked((sbyte)memory.ReadByte(index + instance)) > 0 ? 0u : 1u;

	/// <summary>The 0x00698748 check: whether slots 0, 1 and 3 each hold at least their cap (thiscall, ret 8).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="level">The player level.</param>
	/// <param name="playerClass">The class (only the low byte is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when every used slot is full, otherwise 0.</returns>
	[Original(0x00698748)]
	public static uint IsFull(uint instance, int level, uint playerClass, INativeMemory memory)
	{
		int kind = unchecked((sbyte)playerClass);
		for (int index = 0; index < 4; index++)
		{
			if (index == 2)
				continue;
			if (unchecked((sbyte)MaxCount(level, unchecked((uint)kind), index)) > unchecked((sbyte)memory.ReadByte(unchecked((uint)index) + instance)))
				return 0;
		}
		return 1;
	}

	/// <summary>The 0x0069891C refill: sets each of the four slots to its cap (thiscall, ret 8).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="level">The player level.</param>
	/// <param name="playerClass">The class (only the low byte is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The last stored count (the original's <c>eax</c>).</returns>
	[Original(0x0069891C)]
	public static uint Refill(uint instance, int level, uint playerClass, INativeMemory memory)
	{
		int kind = unchecked((sbyte)playerClass);
		uint result = 0;
		for (int index = 0; index < 4; index++)
			result = SetCount(instance, unchecked((uint)MaxCount(level, unchecked((uint)kind), index)), unchecked((uint)index), memory);
		return result;
	}

	/// <summary>The 0x00698954 use: subtracts the amount from the slot; a negative result stores 0 (thiscall, ret 8).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="amount">The amount (only the low byte is used, unsigned).</param>
	/// <param name="index">The trap slot (not range-checked).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the slot covered the amount, otherwise 0.</returns>
	[Original(0x00698954)]
	public static uint Consume(uint instance, uint amount, uint index, INativeMemory memory)
	{
		uint address = index + instance;
		sbyte left = unchecked((sbyte)(memory.ReadByte(address) - (byte)amount));
		if (left < 0)
		{
			memory.WriteByte(address, 0);
			return 0;
		}
		memory.WriteByte(address, unchecked((byte)left));
		return 1;
	}

	/// <summary>The 0x006989A0 store: writes the signed count clamped to 0..20, out-of-range values becoming 20 (thiscall, ret 8).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="value">The count (only the low byte is used, signed).</param>
	/// <param name="index">The trap slot (not range-checked).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The stored count (the original's <c>eax</c>).</returns>
	[Original(0x006989A0)]
	public static uint SetCount(uint instance, uint value, uint index, INativeMemory memory)
	{
		int count = unchecked((sbyte)value);
		if (count < 0 || count > CountLimit)
			count = CountLimit;
		memory.WriteByte(index + instance, unchecked((byte)count));
		return unchecked((uint)count);
	}

	/// <summary>The 0x006989C0 clear of the four counts (thiscall).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>Zero (the original's <c>eax</c>).</returns>
	[Original(0x006989C0)]
	public static uint Clear(uint instance, INativeMemory memory)
	{
		for (uint index = 0; index < 4; index++)
			memory.WriteByte(instance + index, 0);
		return 0;
	}

	/// <summary>The 0x006989D0 constructor: clears the counts (thiscall).</summary>
	/// <param name="instance">The stock.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The stock (the original's <c>eax</c>).</returns>
	[Original(0x006989D0)]
	public static uint Construct(uint instance, INativeMemory memory)
	{
		Clear(instance, memory);
		return instance;
	}
}
