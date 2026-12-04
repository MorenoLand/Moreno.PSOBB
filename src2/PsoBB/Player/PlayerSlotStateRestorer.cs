using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Player;

/// <summary>The callees of <see cref="PlayerSlotStateRestorer"/>; every method takes the object it works on first, the way the original passes it in <c>ecx</c> or on the stack.</summary>
public interface IPlayerSlotStateRestoreHost
{
	/// <summary>0x006A91F4: clears the record block at the player's +0x82C (thiscall).</summary>
	/// <param name="block">The record block address.</param>
	void ClearRecordBlock(uint block);

	/// <summary>0x006A8EB0: reads the record's mode byte (+0), zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordMode(uint record);

	/// <summary>0x006A8EBC: reads the record byte at +1, zero when it is 3 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte1(uint record);

	/// <summary>0x006A8ECC: reads the record byte at +2, zero when it is 4 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte2(uint record);

	/// <summary>0x006A8EDC: reads the record byte at +3, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte3(uint record);

	/// <summary>0x006A8EEC: reads the record byte at +4, zero when it is 3 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte4(uint record);

	/// <summary>0x006A92C4: reads the record byte at +5, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte5(uint record);

	/// <summary>0x006A8EFC: reads the record byte at +7, zero when it is 3 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte7(uint record);

	/// <summary>0x006A8F0C: reads the record byte at +8, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte8(uint record);

	/// <summary>0x006A8F1C: reads the record byte at +9, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte9(uint record);

	/// <summary>0x006A8F3C: reads the record byte at +0xB, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByteB(uint record);

	/// <summary>0x006A8F4C: reads the record byte at +0xC, zero when it is 3 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByteC(uint record);

	/// <summary>0x006A8F5C: reads the record byte at +0xD, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByteD(uint record);

	/// <summary>0x006A8F6C: reads the record byte at +0xE, zero when it is 2 or more (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByteE(uint record);

	/// <summary>0x006A8FB0: reads the record byte at +0x10, zero when it is above 99 (thiscall); the port uses the low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte10(uint record);

	/// <summary>0x006A8FE0: reads the record byte at +0x11 checked against a table (thiscall); the port uses its low byte.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte11(uint record);

	/// <summary>0x006A9020: reads the record word at +0x14, zero when it is out of range (thiscall); the port uses the low word as a signed value.</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordWord14(uint record);

	/// <summary>0x006A9068: reads the signed record byte at +0x13, zero when it is outside 0..99 (thiscall).</summary>
	/// <param name="record">The control record.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordByte13(uint record);

	/// <summary>0x006A9284: reads record table byte <paramref name="index"/> (+0x20 on), clearing it when it is outside 0..20 (thiscall, ret 4).</summary>
	/// <param name="record">The control record.</param>
	/// <param name="index">The table index.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint ReadRecordTableByte(uint record, uint index);

	/// <summary>0x0069792C: returns entry <paramref name="index"/> of the 13-entry object table at <paramref name="table"/>, zero outside 0..12 (thiscall, ret 4).</summary>
	/// <param name="table">The player's object table.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The entry.</returns>
	uint GetSlotObject(uint table, uint index);

	/// <summary>0x006A5998: applies effect <paramref name="effect"/> to the player through the object held at +0xDF4 (thiscall, ret 8).</summary>
	/// <param name="holder">The dword at +0xDF4 of the player.</param>
	/// <param name="player">The player.</param>
	/// <param name="effect">The effect number.</param>
	void ApplyHeldEffect(uint holder, uint player, uint effect);

	/// <summary>0x006A5D34: applies the effects of a range through the held object (thiscall, ret 12).</summary>
	/// <param name="holder">The dword at +0xDF4 of the player.</param>
	/// <param name="player">The player.</param>
	/// <param name="first">The first value.</param>
	/// <param name="second">The second value.</param>
	void ApplyHeldEffectRange(uint holder, uint player, uint first, uint second);

	/// <summary>0x005C4214: probes a slot object against the player, storing a word through <paramref name="output"/> when it is not null (thiscall, ret 8).</summary>
	/// <param name="slotObject">The slot object.</param>
	/// <param name="player">The player.</param>
	/// <param name="output">The output pointer; zero here.</param>
	/// <returns>Nonzero when the objects are to be left alone.</returns>
	uint ProbeSlotObject(uint slotObject, uint player, uint output);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00691468: reads the signed word at +0x32E of the player and passes it on (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint GetPlayerMotionIndex(uint player);

	/// <summary>0x007AA4C8: sets the player's motion by index (thiscall, ret 4).</summary>
	/// <param name="player">The player.</param>
	/// <param name="motion">The motion index.</param>
	void SetPlayerMotion(uint player, uint motion);

	/// <summary>0x008173B4: whether all parents of the object are unqueued for destruction (thiscall).</summary>
	/// <param name="slotObject">The slot object.</param>
	/// <returns>The <c>eax</c> value.</returns>
	uint AllParentsUnqueued(uint slotObject);

	/// <summary>0x005C42F4: resets the object's attached player state (thiscall).</summary>
	/// <param name="slotObject">The slot object.</param>
	void ResetSlotObjectAttachment(uint slotObject);

	/// <summary>0x00770B58: sets the entity's state word (thiscall, ret 4).</summary>
	/// <param name="player">The player.</param>
	/// <param name="value">The signed word that was at +0x334.</param>
	void SetPlayerStateWord(uint player, int value);

	/// <summary>0x00775270: updates the player after its state word changed (thiscall).</summary>
	/// <param name="player">The player.</param>
	void UpdatePlayerAfterState(uint player);

	/// <summary>0x007776F8: finishes the player's state update (thiscall).</summary>
	/// <param name="player">The player.</param>
	void FinishPlayerStateUpdate(uint player);

	/// <summary>0x00690D7C: restores the player from the record word at +0x14, as a signed value (thiscall, ret 4).</summary>
	/// <param name="player">The player.</param>
	/// <param name="value">The record word.</param>
	void RestorePlayerFromRecordWord(uint player, int value);

	/// <summary>0x006ACE3C: fills the block's byte table from a table with a selector (thiscall, ret 4).</summary>
	/// <param name="block">The block at +0x460 of the player.</param>
	/// <param name="selector">The selector byte.</param>
	void FillBlockFromTable(uint block, uint selector);

	/// <summary>0x006ACF78: stores one byte to the 19 bytes at +0x48 of the block (thiscall, ret 4).</summary>
	/// <param name="block">The block at +0x460 of the player.</param>
	/// <param name="value">The byte.</param>
	void FillBlockBytes(uint block, uint value);

	/// <summary>0x006AD080: fills the block bytes one slot at a time with a selector (thiscall, ret 4).</summary>
	/// <param name="block">The block at +0x460 of the player.</param>
	/// <param name="selector">The selector byte.</param>
	void FillBlockWithSelector(uint block, uint selector);

	/// <summary>0x00697944: stores a value clamped to 0..99 at the dword (thiscall, ret 4).</summary>
	/// <param name="target">The dword at +0x8A0 of the player.</param>
	/// <param name="value">The value.</param>
	void StoreClampedPercent(uint target, uint value);

	/// <summary>0x006989A0: stores a byte clamped to 0..20 at <paramref name="index"/> of the table (thiscall, ret 8).</summary>
	/// <param name="table">The table at +0x89C of the player.</param>
	/// <param name="value">The value.</param>
	/// <param name="index">The byte index.</param>
	void StoreClampedTableByte(uint table, uint value, uint index);

	/// <summary>0x0068FDA4: copies the signed word at +0x2BC into the state and the word at +0x2BE to +0x336 (thiscall).</summary>
	/// <param name="player">The player.</param>
	void CopyPlayerStateWords(uint player);

	/// <summary>0x006AA0F8: copies the player's position data into a per-slot record (thiscall, ret 4).</summary>
	/// <param name="slotRecord">The slot record.</param>
	/// <param name="player">The player.</param>
	void CopyPlayerToSlotRecord(uint slotRecord, uint player);
}

/// <summary>Applies the control record at <c>0x00A94290</c> to each of the twelve player slots and applies the accumulated movement.</summary>
public static class PlayerSlotStateRestorer
{
	/// <summary>The table of twelve player pointers.</summary>
	public const uint PlayerTable = 0x00A94254;

	/// <summary>The control record the callees read.</summary>
	public const uint ControlRecord = 0x00A94290;

	/// <summary>The dword set to 1 for a player of kind 1.</summary>
	public const uint KindOneLatch = 0x00A942C0;

	/// <summary>The pointer to the array of per-slot records.</summary>
	public const uint SlotRecordArray = 0x00A94AF0;

	/// <summary>The size of one per-slot record.</summary>
	public const uint SlotRecordSize = 0x4F8;

	/// <summary>
	/// The <c>0x00690674</c> loop over the twelve player slots. It returns at the first present player when the record mode byte is not 1; the original's tests for the slot index 0xFFFF or outside 0..11 cannot be reached by its counter and are left out.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00690674)]
	public static void RestoreSlots(INativeMemory memory, IPlayerSlotStateRestoreHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint recordOffset = 0;
		for (uint slot = 0; slot < 12; slot++)
		{
			uint player = memory.ReadUInt32(PlayerTable + slot * 4);
			if (player != 0 && !RestoreSlot(player, recordOffset, memory, host))
				return;
			recordOffset += SlotRecordSize;
		}
	}

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void AddWord(INativeMemory memory, uint address, int value) => memory.WriteUInt16(address, unchecked((ushort)(memory.ReadUInt16(address) + value)));

	private static uint CallSlot(uint instance, uint slot, ReadOnlySpan<uint> arguments, INativeMemory memory, IPlayerSlotStateRestoreHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot)), arguments);

	private static bool RestoreSlot(uint player, uint recordOffset, INativeMemory memory, IPlayerSlotStateRestoreHost host)
	{
		uint scratch = player + 0x82C;
		host.ClearRecordBlock(scratch);
		if ((host.ReadRecordMode(ControlRecord) & 0xFF) != 1)
			return false;
		int kind = unchecked((short)memory.ReadUInt16(player + 0x32C));
		memory.WriteUInt32(player + 0x770, kind == 3 ? 0x6043u : 0x2003u);
		kind = unchecked((short)memory.ReadUInt16(player + 0x32C));
		memory.WriteUInt32(player + 0x8FC, 1);
		if (kind == 1)
			memory.WriteUInt32(KindOneLatch, 1);
		uint effectCount = host.ReadRecordByte2(ControlRecord) & 0xFF;
		if (effectCount > 0 && effectCount <= 3)
		{
			host.ApplyHeldEffect(memory.ReadUInt32(player + 0xDF4), player, 0);
			host.ApplyHeldEffect(memory.ReadUInt32(player + 0xDF4), player, 1);
		}
		if ((host.ReadRecordByte3(ControlRecord) & 0xFF) == 1)
			host.ApplyHeldEffect(memory.ReadUInt32(player + 0xDF4), player, 2);
		uint table = player + 0xDF8;
		uint probed = host.GetSlotObject(table, 6);
		if (probed != 0 && host.ProbeSlotObject(probed, player, 0) == 0)
			ReplaceSlotObjects(player, table, probed, memory, host);
		uint spentCount = host.ReadRecordByte4(ControlRecord) & 0xFF;
		if (spentCount > 0 && spentCount <= 2)
			host.ApplyHeldEffect(memory.ReadUInt32(player + 0xDF4), player, 3);
		if ((host.ReadRecordByte5(ControlRecord) & 0xFF) == 1)
		{
			for (uint index = 0; index < 4; index++)
				host.StoreClampedTableByte(player + 0x89C, host.ReadRecordTableByte(ControlRecord, index), index);
		}
		if ((host.ReadRecordByte7(ControlRecord) & 0xFF) == 2)
			memory.WriteUInt32(scratch, host.ReadRecordByte10(ControlRecord) & 0xFF);
		if ((host.ReadRecordByte8(ControlRecord) & 0xFF) == 1)
		{
			memory.WriteUInt16(player + 0x2C0, 0);
			memory.WriteUInt16(player + 0x2C2, 0);
			memory.WriteByte(player + 0x384, 0);
			memory.WriteByte(player + 0x385, 0);
			memory.WriteByte(player + 0x386, 0);
			memory.WriteByte(player + 0x387, 0);
			memory.WriteByte(player + 0x388, 0);
			host.RestorePlayerFromRecordWord(player, unchecked((short)host.ReadRecordWord14(ControlRecord)));
		}
		uint recordId = host.ReadRecordByte11(ControlRecord);
		uint block = player + 0x460;
		uint blockMode = host.ReadRecordByte1(ControlRecord) & 0xFF;
		if (blockMode == 1)
		{
			host.FillBlockFromTable(block, 0xFF);
			host.FillBlockBytes(block, 0xFF);
		}
		else if (blockMode == 2)
		{
			host.FillBlockFromTable(block, 0x1D);
			host.FillBlockWithSelector(block, recordId & 0xFF);
		}
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) & 0xFEFFFFFF);
		if ((host.ReadRecordByte9(ControlRecord) & 0xFF) == 1)
			memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 0x1000000);
		if ((host.ReadRecordByteB(ControlRecord) & 0xFF) == 1 && unchecked((short)memory.ReadUInt16(player + 0x32C)) == 1)
		{
			uint target = memory.ReadUInt32(player + 0x45C);
			memory.WriteUInt32(target + 0x1C, memory.ReadUInt32(target + 0x1C) | 2);
		}
		if ((host.ReadRecordByteC(ControlRecord) & 0xFF) != 0)
			memory.WriteUInt32(memory.ReadUInt32(player + 0x2B4) + 0x20, 0);
		if ((host.ReadRecordByteD(ControlRecord) & 0xFF) == 1)
			host.StoreClampedPercent(player + 0x8A0, host.ReadRecordByte13(ControlRecord));
		if ((host.ReadRecordByteE(ControlRecord) & 0xFF) == 1)
			host.ApplyHeldEffectRange(memory.ReadUInt32(player + 0xDF4), player, 3, 9);
		memory.WriteUInt32(player + 0x33C, memory.ReadUInt32(player + 0x33C) | 0x1000);
		host.CopyPlayerStateWords(player);
		CallSlot(player, 0xE4, [], memory, host);
		ApplyHeldMovement(player, memory);
		host.CopyPlayerToSlotRecord(recordOffset + memory.ReadUInt32(SlotRecordArray), player);
		return true;
	}

	private static void ReplaceSlotObjects(uint player, uint table, uint probed, INativeMemory memory, IPlayerSlotStateRestoreHost host)
	{
		int stateWord = unchecked((short)memory.ReadUInt16(player + 0x334));
		ushort stateSecond = memory.ReadUInt16(player + 0x336);
		uint index = CallSlot(probed, 0x7C, [], memory, host);
		memory.WriteUInt32(unchecked(table + (uint)((sbyte)(byte)index * 4)), 0);
		CallSlot(probed, 0x4C, [], memory, host);
		if (memory.ReadByte(probed + 0xF2) == 1 && memory.ReadByte(probed + 0xF3) == 1)
		{
			for (uint k = 9; k <= 12; k++)
			{
				uint entry = host.GetSlotObject(table, k);
				if (entry != 0)
				{
					memory.WriteUInt32(table + k * 4, 0);
					CallSlot(entry, 0x4C, [], memory, host);
				}
			}
		}
		for (uint k = 9; k <= 12; k++)
		{
			uint entry = host.GetSlotObject(table, k);
			if (entry != 0)
			{
				memory.WriteUInt32(table + k * 4, 0);
				CallSlot(entry, 0x4C, [], memory, host);
				CallSlot(entry, 0x44, [k], memory, host);
				memory.WriteUInt32(table + k * 4, entry);
				CallSlot(entry, 0x48, [], memory, host);
			}
		}
		if ((memory.ReadUInt32(player + 0x328) & 2) != 0)
			host.SetPlayerMotion(player, host.GetPlayerMotionIndex(player));
		for (uint k = 0; k < 13; k++)
		{
			uint entry = host.GetSlotObject(table, k);
			if (entry != 0 && host.AllParentsUnqueued(entry) != 0)
			{
				uint flags = memory.ReadUInt32(entry + 0xDC);
				if ((flags & 4) != 0 && (flags & 8) != 0)
					host.ResetSlotObjectAttachment(entry);
			}
		}
		host.SetPlayerStateWord(player, stateWord);
		memory.WriteUInt16(player + 0x336, stateSecond);
		host.UpdatePlayerAfterState(player);
		host.FinishPlayerStateUpdate(player);
	}

	/// <summary>Adds the four held movement amounts (as truncating <c>fistp</c> conversions of the products with the word scales) to the angle words and clears the amounts.</summary>
	private static void ApplyHeldMovement(uint player, INativeMemory memory)
	{
		uint orientation = memory.ReadUInt32(player + 0x30);
		uint flags = memory.ReadUInt32(player + 0x33C);
		double first = Single(memory, player + 0x260);
		int angle = memory.ReadUInt16(player + 0x2D0);
		double second = Single(memory, player + 0x26C);
		double third = Single(memory, player + 0x278);
		double fourth = Single(memory, player + 0x284);
		memory.WriteUInt32(player + 0x260, 0);
		memory.WriteUInt32(player + 0x26C, 0);
		memory.WriteUInt32(player + 0x33C, flags & 0xFFFFFFFE);
		int scaleA = unchecked((short)memory.ReadUInt16(player + 0x2C8));
		angle += FloatingPointMath.TruncateToInt32(-first * scaleA);
		memory.WriteUInt32(player + 0x278, 0);
		memory.WriteUInt32(player + 0x25C, 0);
		memory.WriteUInt32(player + 0x284, 0);
		memory.WriteUInt32(player + 0x264, 0);
		memory.WriteUInt32(player + 0x30, orientation & 0xFFFFF1C0);
		int scaleB = unchecked((short)memory.ReadUInt16(player + 0x2C4));
		angle += FloatingPointMath.TruncateToInt32(-second * scaleA);
		memory.WriteUInt16(player + 0x2D0, unchecked((ushort)angle));
		memory.WriteUInt32(player + 0x268, 0);
		memory.WriteUInt32(player + 0x270, 0);
		AddWord(memory, player + 0x2CC, FloatingPointMath.TruncateToInt32(-third * scaleB));
		int scaleC = unchecked((short)memory.ReadUInt16(player + 0x2C6));
		memory.WriteUInt32(player + 0x274, 0);
		AddWord(memory, player + 0x2CE, FloatingPointMath.TruncateToInt32(-third * scaleC));
		int scaleD = unchecked((short)memory.ReadUInt16(player + 0x2CA));
		memory.WriteUInt32(player + 0x27C, 0);
		AddWord(memory, player + 0x2D2, FloatingPointMath.TruncateToInt32(-fourth * scaleD));
		memory.WriteUInt32(player + 0x280, 0);
		memory.WriteUInt32(player + 0x288, 0);
	}
}
