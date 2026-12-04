using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player entity block setup (<see cref="PlayerEntityBlockApplication"/>).</summary>
public interface IPlayerEntityBlockApplicationHost : INativeObjectHost
{
	/// <summary>0x00695058: the first refresh after the appearance block is applied (thiscall).</summary>
	void RefreshAfterAppearanceFirst(uint instance);

	/// <summary>0x00695088: the second refresh after the appearance block is applied (thiscall).</summary>
	void RefreshAfterAppearanceSecond(uint instance);

	/// <summary>0x006951A0: the third refresh after the appearance block is applied (thiscall).</summary>
	void RefreshAfterAppearanceThird(uint instance);

	/// <summary>0x006ACC5C: the 0x30-byte base stat record of the entity (cdecl, one argument).</summary>
	uint GetBaseStatRecord(uint instance);

	/// <summary>0x006ACC80: the 0x20-byte growth stat record of the entity (cdecl, one argument).</summary>
	uint GetGrowthStatRecord(uint instance);

	/// <summary>0x006AC420: the first stat factor of the entity (cdecl, one argument, float in st0).</summary>
	float GetFirstStatFactor(uint instance);

	/// <summary>0x006AC434: the second stat factor of the entity (cdecl, one argument, float in st0).</summary>
	float GetSecondStatFactor(uint instance);

	/// <summary>0x00770DA4: computes the combat stats from the three records and the two factors (thiscall, five arguments, ret 0x14).</summary>
	void ComputeCombatStats(uint instance, uint appearance, uint baseStats, uint growthStats, float first, float second);

	/// <summary>0x006A7BE8: initializes the slot record at <paramref name="record"/> with the entity id and the slot word (thiscall, two arguments, ret 8).</summary>
	uint InitializeSlotRecord(uint record, uint id, int slot);

	/// <summary>0x004E660C: the first pass over the entity after the header block (cdecl, one argument).</summary>
	void ApplyHeaderFirstPass(uint instance);

	/// <summary>0x0078C418: the second pass over the entity after the header block (cdecl, one argument).</summary>
	void ApplyHeaderSecondPass(uint instance);

	/// <summary>0x00857FED: <c>wcscpy</c> (cdecl, two arguments); returns the destination.</summary>
	uint CopyWideString(uint destination, uint source);

	/// <summary>0x006A7730: constructs the 0xC-byte record (thiscall).</summary>
	void ConstructSmallRecord(uint record);

	/// <summary>0x006A726C: constructs the 0x24C-byte record (thiscall).</summary>
	void ConstructLargeRecord(uint record);

	/// <summary>0x0068839C: resets the player state (thiscall).</summary>
	void ResetPlayerState(uint instance);

	/// <summary>0x007087D0: clears three dwords at <paramref name="triple"/> (thiscall); returns zero in the original.</summary>
	uint ClearTriple(uint triple);
}

/// <summary>
/// The player entity (vtable <c>0x00B39460</c>) block setup at <c>0x006960E4..0x0069666C</c>: the appearance block, the slot record step, the header block and
/// the runtime reset, and the flag classifier <c>0x00697428</c> on its record at +0x36C.
/// </summary>
public static class PlayerEntityBlockApplication
{
	/// <summary>The global holding the slot word stored at +0x3DC.</summary>
	public const uint SlotWordGlobal = 0x00A94244;

	/// <summary>The global selecting which record the runtime reset allocates (0: 0xC bytes, 1: 0x24C bytes, other: none).</summary>
	public const uint RecordModeGlobal = 0x00A943CC;

	/// <summary>The global that sets +0x8FC when it is 1.</summary>
	public const uint NetworkModeGlobal = 0x00A942C0;

	/// <summary>The float constant 0.5 that scales the appearance height.</summary>
	public const uint HalfConstant = 0x0093C680;

	/// <summary>
	/// The 0x006960E4 appearance step (thiscall, block, ret 4): copies the 0x24-byte block to +0xE2C (keeping the old +0xE3C), points +0x2B4 and +0x324 at it and
	/// at a cleared record, copies the two stat records, computes the combat stats and stores half of +0x10 of the +0x2B4 record at +4 of the +0xA4 frame.
	/// </summary>
	/// <returns>The <c>eax</c> of the original: the +0x2B4 pointer read last.</returns>
	[Original(0x006960E4)]
	public static uint ApplyAppearanceBlock(uint instance, uint block, INativeMemory memory, IPlayerEntityBlockApplicationHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint kept = memory.ReadUInt32(instance + 0xE3C);
		for (uint offset = 0; offset < 0x10; offset += 2)
			memory.WriteUInt16(instance + 0xE2C + offset, memory.ReadUInt16(block + offset));
		for (uint offset = 0x10; offset < 0x24; offset += 4)
			memory.WriteUInt32(instance + 0xE2C + offset, memory.ReadUInt32(block + offset));
		memory.WriteUInt32(instance + 0xE3C, kept);
		memory.WriteUInt32(instance + 0x2B4, instance + 0xE2C);
		uint cleared = instance + 0xEA0;
		memory.WriteUInt32(instance + 0x324, cleared);
		for (uint offset = 0; offset < 0x10; offset += 4)
			memory.WriteUInt32(cleared + offset, 0);
		host.RefreshAfterAppearanceFirst(instance);
		host.RefreshAfterAppearanceSecond(instance);
		host.RefreshAfterAppearanceThird(instance);

		uint baseStats = host.GetBaseStatRecord(instance);
		for (uint offset = 0; offset < 8; offset += 2)
			memory.WriteUInt16(instance + 0xE50 + offset, memory.ReadUInt16(baseStats + offset));
		for (uint offset = 8; offset < 0x14; offset += 4)
			memory.WriteUInt32(instance + 0xE50 + offset, memory.ReadUInt32(baseStats + offset));
		for (uint offset = 0x14; offset < 0x1C; offset += 2)
			memory.WriteUInt16(instance + 0xE50 + offset, memory.ReadUInt16(baseStats + offset));
		for (uint offset = 0x1C; offset < 0x30; offset += 4)
			memory.WriteUInt32(instance + 0xE50 + offset, memory.ReadUInt32(baseStats + offset));

		uint growthStats = host.GetGrowthStatRecord(instance);
		for (uint offset = 0; offset < 0xC; offset += 2)
			memory.WriteUInt16(instance + 0xE80 + offset, memory.ReadUInt16(growthStats + offset));
		for (uint offset = 0xC; offset < 0x20; offset += 4)
			memory.WriteUInt32(instance + 0xE80 + offset, memory.ReadUInt32(growthStats + offset));

		float first = host.GetFirstStatFactor(instance);
		float second = host.GetSecondStatFactor(instance);
		host.ComputeCombatStats(instance, memory.ReadUInt32(instance + 0x2B4), instance + 0xE50, instance + 0xE80, first, second);
		uint appearance = memory.ReadUInt32(instance + 0x2B4);
		float height = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(appearance + 0x10)) * BitConverter.UInt32BitsToSingle(memory.ReadUInt32(HalfConstant));
		memory.WriteUInt32(memory.ReadUInt32(instance + 0xA4) + 4, BitConverter.SingleToUInt32Bits(height));
		return appearance;
	}

	/// <summary>
	/// The 0x00696334 slot record step (thiscall, one unused argument, ret 4): for kind 1 (+0x32C) it stores the slot word global at +0x3DC and initializes the
	/// record at +0x628 with the id at +0x1C and the low word of that global; for other kinds it clears +0x634.
	/// </summary>
	/// <returns>The slot record's result for kind 1, otherwise the sign-extended kind.</returns>
	[Original(0x00696334)]
	public static uint ApplySlotRecord(uint instance, uint argument, INativeMemory memory, IPlayerEntityBlockApplicationHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		_ = argument;
		int kind = (short)memory.ReadUInt16(instance + 0x32C);
		if (kind == 1)
		{
			uint slot = memory.ReadUInt32(SlotWordGlobal);
			uint id = memory.ReadUInt16(instance + 0x1C);
			memory.WriteUInt32(instance + 0x3DC, slot);
			return host.InitializeSlotRecord(instance + 0x628, id, (short)slot);
		}

		memory.WriteUInt32(instance + 0x634, 0);
		return unchecked((uint)kind);
	}

	/// <summary>
	/// The 0x00696370 header step (thiscall, block, ret 4): copies the 0x70-byte block to +0x930, stores 0xFF at +0xDF0, runs the two header passes and copies
	/// the wide name at +0x980 to +0x428.
	/// </summary>
	/// <returns>The <c>wcscpy</c> result.</returns>
	[Original(0x00696370)]
	public static uint ApplyHeaderBlock(uint instance, uint block, INativeMemory memory, IPlayerEntityBlockApplicationHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint target = instance + 0x930;
		for (uint offset = 0; offset < 0x68; offset += 4)
			memory.WriteUInt32(target + offset, memory.ReadUInt32(block + offset));
		uint penultimate = memory.ReadUInt32(block + 0x68);
		uint last = memory.ReadUInt32(block + 0x6C);
		memory.WriteUInt32(target + 0x68, penultimate);
		memory.WriteUInt32(target + 0x6C, last);
		memory.WriteUInt32(instance + 0xDF0, 0xFF);
		host.ApplyHeaderFirstPass(instance);
		host.ApplyHeaderSecondPass(instance);
		return host.CopyWideString(instance + 0x428, instance + 0x980);
	}

	/// <summary>
	/// The 0x00696454 runtime reset (thiscall): allocates and constructs the record of the record mode into +0x38C, resets the runtime fields, resets the player
	/// state, sets bit 22 of +0x33C, sets +0x8FC when the network mode is 1 and clears the three dwords at +0x41C.
	/// </summary>
	/// <returns>The result of the clear at +0x41C.</returns>
	[Original(0x00696454)]
	public static uint ResetRuntimeState(uint instance, INativeMemory memory, IPlayerEntityBlockApplicationHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint mode = memory.ReadUInt32(RecordModeGlobal);
		if (mode == 1)
		{
			uint record = host.Allocate(0x24C);
			if (record != 0)
				host.ConstructLargeRecord(record);
			memory.WriteUInt32(instance + 0x38C, record);
		}
		else if (mode == 0)
		{
			uint record = host.Allocate(0xC);
			if (record != 0)
				host.ConstructSmallRecord(record);
			memory.WriteUInt32(instance + 0x38C, record);
		}

		memory.WriteUInt32(instance + 0x744, 0x3F800000);
		memory.WriteByte(instance + 0x347, 0);
		memory.WriteUInt32(instance + 0x748, 0x3F800000);
		memory.WriteByte(instance + 0x346, 0);
		memory.WriteByte(instance + 0x345, 0);
		memory.WriteByte(instance + 0x344, 0);
		memory.WriteUInt32(instance + 0x74C, 0x3F800000);
		memory.WriteUInt32(instance + 0x348, 0);
		memory.WriteUInt32(instance + 0x378, 0);
		memory.WriteUInt32(instance + 0x37C, 0);
		memory.WriteUInt32(instance + 0x2B8, 0);
		memory.WriteUInt32(instance + 0x3D4, 0xFFFFFFFF);
		memory.WriteUInt32(instance + 0x33C, 0);
		memory.WriteUInt32(instance + 0x3D0, 0);
		memory.WriteUInt32(instance + 0x340, 0);
		memory.WriteUInt32(instance + 0x3E4, 0);
		memory.WriteUInt32(instance + 0x3E8, 0);
		memory.WriteUInt16(instance + 0x3CC, 0xFFFF);
		memory.WriteUInt32(instance + 0x3C0, 0);
		memory.WriteUInt32(instance + 0x318, 0);
		memory.WriteUInt32(instance + 0xDF4, 0);
		memory.WriteUInt32(instance + 0x45C, 0);
		memory.WriteUInt32(instance + 0xE0, 0);
		memory.WriteUInt32(instance + 0xEBC, 0);
		memory.WriteUInt32(instance + 0x3EC, 0xF);
		memory.WriteUInt32(instance + 0x3F0, 0xF);
		memory.WriteUInt32(instance + 0x624, 0);
		memory.WriteUInt32(instance + 0x3C4, 0);
		memory.WriteUInt32(instance + 0x458, 0);
		memory.WriteUInt32(instance + 0x3DC, 0);
		host.ResetPlayerState(instance);
		uint network = memory.ReadUInt32(NetworkModeGlobal);
		memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 0x400000);
		if (network == 1)
			memory.WriteUInt32(instance + 0x8FC, 1);
		return host.ClearTriple(instance + 0x41C);
	}

	/// <summary>The 0x00697428 flag classifier (thiscall on the record at +0x36C): 1, 2, 3 or 4 for the lowest of bits 1..4 that is set, otherwise 0.</summary>
	[Original(0x00697428)]
	public static uint ClassifyFlagBits(uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint flags = memory.ReadUInt32(record);
		if ((flags & 2) != 0)
			return 1;
		if ((flags & 4) != 0)
			return 2;
		if ((flags & 8) != 0)
			return 3;
		return (flags & 0x10) != 0 ? 4u : 0u;
	}
}
