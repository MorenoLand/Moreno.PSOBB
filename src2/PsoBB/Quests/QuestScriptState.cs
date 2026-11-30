using PsoBB.Core;

namespace PsoBB.Quests;

/// <summary>
/// Small helpers around the quest script holder and the quest globals: the holder's register array (+0x2C, 0x100
/// dwords), the script data pointer, the per-floor slot table at <c>0xA95880</c> and the short name at <c>0xA95A8C</c>.
/// </summary>
public static class QuestScriptState
{
	/// <summary>The offset of the register array pointer in a quest script holder.</summary>
	public const int RegisterArrayOffset = 0x2C;

	/// <summary>The bytes <see cref="ClearHolderRegisters"/> clears.</summary>
	public const int RegisterArrayBytes = 0x400;

	/// <summary>The script data address used when no local holder exists.</summary>
	public const uint DefaultScriptData = 0x0096A348;

	/// <summary>The number of floor slots at <c>0xA95880</c>.</summary>
	public const int FloorSlotCount = 0x12;

	/// <summary>The characters <see cref="StoreShortName"/> copies into the name at <c>0xA95A8C</c>.</summary>
	public const int ShortNameLength = 8;

	/// <summary>The 0x006BC260 read: register <paramref name="index"/> of <paramref name="holder"/>, or 0 without a holder.</summary>
	[Original(0x006BC260)]
	public static uint GetHolderRegister(uint holder, int index, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return holder == 0 ? 0 : memory.ReadUInt32((uint)(memory.ReadUInt32(holder + RegisterArrayOffset) + index * 4));
	}

	/// <summary>The 0x006BC278 write: stores <paramref name="value"/> in register <paramref name="index"/> of <paramref name="holder"/>.</summary>
	[Original(0x006BC278)]
	public static void SetHolderRegister(uint holder, int index, uint value, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if (holder != 0)
		{
			memory.WriteUInt32((uint)(memory.ReadUInt32(holder + RegisterArrayOffset) + index * 4), value);
		}
	}

	/// <summary>
	/// The 0x006BC290 lookup: the script data (+0x18 into the buffer at +0x19C) of the local holder
	/// (<c>0xA95AA8</c>), or <see cref="DefaultScriptData"/> without one.
	/// </summary>
	[Original(0x006BC290)]
	public static uint GetScriptDataAddress(uint localHolder, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return localHolder == 0 ? DefaultScriptData : memory.ReadUInt32(localHolder + 0x19C) + 0x18;
	}

	/// <summary>The 0x006BC2D4 clear: memset (0x86B688) of the register array when the holder has one.</summary>
	[Original(0x006BC2D4)]
	public static void ClearHolderRegisters(uint holder, INativeMemory memory, Action<uint, int, int> memset)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(memset);
		uint registers = memory.ReadUInt32(holder + RegisterArrayOffset);
		if (registers != 0)
		{
			memset(registers, 0, RegisterArrayBytes);
		}
	}

	/// <summary>
	/// The 0x006BC710 store: wcsncpy of up to <see cref="ShortNameLength"/> characters into
	/// <paramref name="name"/> (padding with zeros), then a zero terminator at index 8.
	/// </summary>
	[Original(0x006BC710)]
	public static void StoreShortName(ReadOnlySpan<char> source, Span<char> name)
	{
		int length = source.IndexOf('\0');
		if (length < 0)
		{
			length = source.Length;
		}
		length = Math.Min(length, ShortNameLength);
		source[..length].CopyTo(name);
		name[length..ShortNameLength].Clear();
		name[ShortNameLength] = '\0';
	}

	/// <summary>The 0x006BD514 reset: every floor slot becomes -1.</summary>
	[Original(0x006BD514)]
	public static void ResetFloorSlots(int[] slots)
	{
		ArgumentNullException.ThrowIfNull(slots);
		slots.AsSpan(0, FloorSlotCount).Fill(-1);
	}

	/// <summary>The 0x006BC72C wrapper of <see cref="ResetFloorSlots"/>.</summary>
	[Original(0x006BC72C)]
	public static void ResetFloorSlotsWrapper(int[] slots) => ResetFloorSlots(slots);

	/// <summary>The 0x006BC734 store: sets slot <paramref name="floor"/> (0..17) to <paramref name="value"/>.</summary>
	[Original(0x006BC734)]
	public static void SetFloorSlot(int floor, int value, int[] slots)
	{
		ArgumentNullException.ThrowIfNull(slots);
		if (floor is >= 0 and < FloorSlotCount)
		{
			slots[floor] = value;
		}
	}

	/// <summary>The 0x006BC750 clear: sets slot <paramref name="floor"/> (0..17) to -1.</summary>
	[Original(0x006BC750)]
	public static void ClearFloorSlot(int floor, int[] slots) => SetFloorSlot(floor, -1, slots);

	/// <summary>The text 0x006BD4D4 returns when no record is selected.</summary>
	public const uint NoRecordText = 0x008F8818;

	/// <summary>The bytes 0x006BD7D8 clears at <c>0xA958E0</c>.</summary>
	public const int IdleStateSize = 0x198;

	/// <summary>
	/// 0x006BD288: the value (dword +4) of the selected 8-byte record (<c>[0xA95A84]</c> into <c>[0xA95A88]</c>), or -1
	/// when none is selected.
	/// </summary>
	[Original(0x006BD288)]
	public static int GetSelectedRecordValue(int selected, uint records, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return selected < 0 ? -1 : (int)memory.ReadUInt32((uint)(records + selected * 8 + 4));
	}

	/// <summary>
	/// 0x006BD4D4: the text 0x793050 gives for the id (dword +0) of the selected record, or <see cref="NoRecordText"/>
	/// when none is selected.
	/// </summary>
	[Original(0x006BD4D4)]
	public static uint GetSelectedRecordText(int selected, uint records, INativeMemory memory, Func<uint, uint> lookupText)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(lookupText);
		return selected < 0 ? NoRecordText : lookupText(memory.ReadUInt32((uint)(records + selected * 8)));
	}

	/// <summary>0x006BD4F4: stores 1.0, 8.0 and 1.5 to the script scales at <c>0xA95A78..0xA95A80</c>.</summary>
	[Original(0x006BD4F4)]
	public static void ResetScriptScales(Span<float> scales)
	{
		scales[0] = 1.0f;
		scales[1] = 8.0f;
		scales[2] = 1.5f;
	}

	/// <summary>0x006BD7D8: clears the 0x198-byte idle script state at <c>0xA958E0</c>.</summary>
	[Original(0x006BD7D8)]
	public static void ResetIdleState(Span<byte> state) => state[..IdleStateSize].Clear();
}
