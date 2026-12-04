using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player's level, equipment and material growth (<see cref="PlayerGrowthEquipment"/>).</summary>
public interface IPlayerGrowthEquipmentHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0069792C: the item in a slot of the 13-slot equipment table at <paramref name="slots"/>, zero outside 0..12 (thiscall, one argument, ret 4).</summary>
	uint GetEquippedItem(uint slots, int slot);

	/// <summary>0x006A55F0: walks the owner's linked item list and re-applies each equipped item to the player (thiscall, one argument, ret 4).</summary>
	void ReapplyOwnerItems(uint owner, uint player);

	/// <summary>0x006AC950: the class's seven base stat words (cdecl, one argument); returns their address.</summary>
	uint GetClassBaseStats(int classId);

	/// <summary>0x006AC570: the class's level growth records of 12 bytes each, starting at a level (cdecl, two arguments); returns their address or zero.</summary>
	uint GetClassGrowthTable(int classId, int level);

	/// <summary>0x006AC470: the class's maximum stat words (cdecl, one argument); returns their address.</summary>
	uint GetClassMaxStats(int classId);

	/// <summary>0x006AC5CC: the experience the class needs for a level (cdecl, two arguments).</summary>
	uint GetClassLevelExperience(int classId, int level);

	/// <summary>0x006AC420: the first body scale of the player's model (cdecl, one argument); returns a float in st(0).</summary>
	float GetBodyScaleX(uint player);

	/// <summary>0x006AC434: the second body scale of the player's model, zero for status bit 4 (cdecl, one argument); returns a float in st(0).</summary>
	float GetBodyScaleY(uint player);

	/// <summary>0x00770DA4: binds the combat window records and scales (thiscall, five arguments, ret 0x14).</summary>
	void ConfigureCombatWindow(uint player, uint template, uint source, uint targetStats, float scaleX, float scaleY);

	/// <summary>0x005C4214: whether the player can equip the item; the third argument points at a reason word on the caller's stack (thiscall, two arguments, ret 8).</summary>
	uint CanEquipItem(uint item, uint player);

	/// <summary>0x007AA4C8: applies a motion preset to the player (thiscall, one argument, ret 4).</summary>
	void ApplyMotionPreset(uint player, uint preset);

	/// <summary>0x008173B4: nonzero while neither the task nor any parent is marked for release (thiscall).</summary>
	uint IsTaskAlive(uint task);

	/// <summary>0x005C42F4: re-applies an equipped item's effect to its owner (thiscall).</summary>
	void ReapplyItemEffect(uint item);

	/// <summary>0x00770B58: sets an actor's hit points (thiscall, one argument, ret 4).</summary>
	void SetHitPoints(uint player, int hitPoints);

	/// <summary>0x00775270: clamps an actor's hit points (thiscall).</summary>
	void ClampHitPoints(uint player);

	/// <summary>0x007776F8: clamps an actor's technique points (thiscall).</summary>
	void ClampTechniquePoints(uint player);

	/// <summary>0x0069D1BC: asks the motion object at +0x38C for its current word through one of two vtable slots (thiscall).</summary>
	uint GetDefaultMotionWord(uint player);

	/// <summary>0x006A20A4: the motion word of the motion kinds 2 and 3 (thiscall).</summary>
	uint GetIdleMotionWord(uint player);

	/// <summary>0x00688B8C: whether lobby mode is active alongside local co-op session kind 1 (cdecl).</summary>
	uint IsLobbyCoopSession();

	/// <summary>0x006AC458: the maximum stat words of the player's class (cdecl, one argument); returns their address.</summary>
	uint GetPlayerClassMaxStats(uint player);

	/// <summary>0x0069320E: adds <paramref name="amount"/> (<c>eax</c>) to the stat word at <paramref name="stat"/> (<c>edx</c>), clamped to 0..<paramref name="cap"/> (<c>ecx</c>).</summary>
	void AddClampedStatWord(int amount, int cap, uint stat);

	/// <summary>0x006A6EF4: adds to a material-use counter when the class limit allows, returning 1, else 0 (thiscall, three arguments, ret 0xC).</summary>
	uint CountMaterialUse(uint counters, int classId, int material, int amount);
}

/// <summary>
/// The player's level set, equipment swaps, motion word by kind and power and mind materials (0x00690D7C..0x00691C54).
/// The player is a native record: +0x2B4 points at the stat words, +0x38C at the motion object and +0xDF8 holds the 13 equipment slots.
/// </summary>
public static class PlayerGrowthEquipment
{
	/// <summary>The highest level a level set keeps.</summary>
	public const int MaximumLevel = 199;

	/// <summary>The offset of the 13-slot equipment table.</summary>
	public const uint EquipmentSlots = 0xDF8;

	/// <summary>
	/// Clamps the level to 0..199, resets the stats from the class base and growth records, binds the combat window and re-equips the items (thiscall, ret 4).
	/// More than nine equipped items overflow the original's nine-entry table into its frame (slot table pointer, level, player), which the port keeps as a frame buffer; a thirteenth also overwrites the caller's saved ebx, which it does not model.
	/// </summary>
	[Original(0x00690D7C)]
	public static void SetLevel(uint instance, int level, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		if (level < 0)
			level = 0;
		else if (level > MaximumLevel)
			level = MaximumLevel;
		// The original frame from esp+0x00: nine (slot word, item) entries at +0x0C, the slot table pointer at +0x58,
		// the level at +0x60 and the player at +0x68; extra entries run on into those words and the saved ebx at +0x70.
		Span<byte> frame = stackalloc byte[0x74];
		BinaryPrimitives.WriteInt32LittleEndian(frame[0x60..], level);
		BinaryPrimitives.WriteUInt32LittleEndian(frame[0x68..], instance);
		BinaryPrimitives.WriteUInt32LittleEndian(frame[0x58..], instance + EquipmentSlots);
		int entry = 0x0C;
		for (int slot = 0; slot < 13; slot++)
		{
			uint item = host.GetEquippedItem(BinaryPrimitives.ReadUInt32LittleEndian(frame[0x58..]), slot);
			if (item == 0)
				continue;
			sbyte itemSlot = unchecked((sbyte)CallItem(item, 0x7C, memory, host));
			BinaryPrimitives.WriteInt16LittleEndian(frame[entry..], itemSlot);
			BinaryPrimitives.WriteUInt32LittleEndian(frame[(entry + 4)..], item);
			entry += 8;
		}
		level = BinaryPrimitives.ReadInt32LittleEndian(frame[0x60..]);
		uint self = BinaryPrimitives.ReadUInt32LittleEndian(frame[0x68..]);

		host.ReapplyOwnerItems(memory.ReadUInt32(self + 0xDF4), self);
		int classId = unchecked((sbyte)memory.ReadByte(self + 0x961));
		uint baseStats = host.GetClassBaseStats(classId);
		for (uint word = 0; word < 7; word++)
		{
			uint stats = memory.ReadUInt32(self + 0x2B4);
			memory.WriteUInt16(stats + 2 * word, memory.ReadUInt16(baseStats + 2 * word));
		}
		uint growth = host.GetClassGrowthTable(classId, 0);
		if (growth != 0)
		{
			uint caps = host.GetClassMaxStats(classId);
			for (int step = 0; step < level; step++)
			{
				growth += 0x0C;
				for (uint word = 0; word < 6; word++)
				{
					uint stats = memory.ReadUInt32(self + 0x2B4);
					int cap = unchecked((short)memory.ReadUInt16(caps + 2 * word));
					int value = unchecked((short)(memory.ReadByte(growth + word) + memory.ReadUInt16(stats + 2 * word)));
					ushort result = value < 0 ? (ushort)0 : unchecked((short)(value - cap)) > 0 ? unchecked((ushort)cap) : unchecked((ushort)value);
					memory.WriteUInt16(stats + 2 * word, result);
				}
			}
		}
		memory.WriteUInt32(memory.ReadUInt32(self + 0x2B4) + 0x18, unchecked((uint)level));
		memory.WriteUInt16(memory.ReadUInt32(self + 0x2B4) + 0x0E, 0x28);
		uint experience = host.GetClassLevelExperience(classId, level);
		memory.WriteUInt32(memory.ReadUInt32(self + 0x2B4) + 0x1C, experience);
		memory.WriteUInt32(memory.ReadUInt32(self + 0x2B4) + 0x20, 300);
		float scaleX = host.GetBodyScaleX(self);
		float scaleY = host.GetBodyScaleY(self);
		host.ConfigureCombatWindow(self, 0, 0, 0, scaleX, scaleY);

		ushort hitPoints = memory.ReadUInt16(self + 0x2BC);
		ushort techniquePoints = memory.ReadUInt16(self + 0x2BE);
		uint flags = memory.ReadUInt32(self + 0x33C) | 0x20000;
		memory.WriteUInt16(self + 0x334, hitPoints);
		memory.WriteUInt16(self + 0x336, techniquePoints);
		memory.WriteUInt32(self + 0x33C, flags);
		for (int index = 0; index < 9; index++)
		{
			uint item = BinaryPrimitives.ReadUInt32LittleEndian(frame[(0x10 + 8 * index)..]);
			if (item == 0)
				break;
			if (!IsUnit(item, memory) && host.CanEquipItem(item, self) != 0)
				EquipItem(self, item, BinaryPrimitives.ReadInt16LittleEndian(frame[(0x0C + 8 * index)..]), memory, host);
		}
		for (int index = 0; index < 9; index++)
		{
			uint item = BinaryPrimitives.ReadUInt32LittleEndian(frame[(0x10 + 8 * index)..]);
			if (item == 0)
				break;
			if (IsUnit(item, memory) && host.CanEquipItem(item, self) != 0
				&& host.GetEquippedItem(BinaryPrimitives.ReadUInt32LittleEndian(frame[0x58..]), 2) != 0)
			{
				EquipItem(self, item, BinaryPrimitives.ReadInt16LittleEndian(frame[(0x0C + 8 * index)..]), memory, host);
			}
		}
		memory.WriteUInt32(self + 0x33C, memory.ReadUInt32(self + 0x33C) & 0xFFFDFFFFu);
	}

	/// <summary>The cdecl entry of <see cref="EquipItem"/>: loads the player, item and slot from the stack into eax, edx and ecx and falls through.</summary>
	[Original(0x00691204)]
	public static void EquipItemCdecl(uint player, uint item, uint slot, INativeMemory memory, IPlayerGrowthEquipmentHost host) =>
		EquipItem(player, item, unchecked((int)slot), memory, host);

	/// <summary>
	/// Puts an item in its equipment slot (units clamp to 9..12), swapping out the item there and re-equipping the units with hit and technique points restored.
	/// Takes the player in eax, the item in edx and the slot in ecx (cdecl).
	/// </summary>
	[Original(0x00691210)]
	public static void EquipItem(uint player, uint item, int slot, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		if (IsUnit(item, memory))
		{
			if (slot < 9 || slot > 12)
				slot = 9;
			CallItem(item, 0x44, memory, host, unchecked((uint)(sbyte)slot));
		}
		else
		{
			slot = unchecked((sbyte)CallItem(item, 0x7C, memory, host));
		}
		uint slots = player + EquipmentSlots;
		uint current = host.GetEquippedItem(slots, slot);
		if (current == 0)
		{
			memory.WriteUInt32(SlotAddress(player, slot), item);
			CallItem(item, 0x48, memory, host);
		}
		else if (current != item)
		{
			int hitPoints = unchecked((short)memory.ReadUInt16(player + 0x334));
			ushort techniquePoints = memory.ReadUInt16(player + 0x336);
			int oldSlot = unchecked((sbyte)CallItem(current, 0x7C, memory, host));
			memory.WriteUInt32(SlotAddress(player, oldSlot), 0);
			CallItem(current, 0x4C, memory, host);
			if (memory.ReadByte(current + 0xF2) == 1 && memory.ReadByte(current + 0xF3) == 1)
			{
				for (int unit = 9; unit <= 12; unit++)
				{
					uint equipped = host.GetEquippedItem(slots, unit);
					if (equipped == 0)
						continue;
					memory.WriteUInt32(SlotAddress(player, unit), 0);
					CallItem(equipped, 0x4C, memory, host);
				}
			}
			for (int unit = 9; unit <= 12; unit++)
			{
				uint equipped = host.GetEquippedItem(slots, unit);
				if (equipped == 0)
					continue;
				memory.WriteUInt32(SlotAddress(player, unit), 0);
				CallItem(equipped, 0x4C, memory, host);
				CallItem(equipped, 0x44, memory, host, unchecked((uint)unit));
				memory.WriteUInt32(SlotAddress(player, unit), equipped);
				CallItem(equipped, 0x48, memory, host);
			}
			if ((memory.ReadUInt32(player + 0x328) & 2) != 0)
				host.ApplyMotionPreset(player, GetCurrentMotionWord(player, memory, host));
			for (int index = 0; index < 13; index++)
			{
				uint equipped = host.GetEquippedItem(slots, index);
				if (equipped == 0 || host.IsTaskAlive(equipped) == 0)
					continue;
				uint itemFlags = memory.ReadUInt32(equipped + 0xDC);
				if ((itemFlags & 4) != 0 && (itemFlags & 8) != 0)
					host.ReapplyItemEffect(equipped);
			}
			host.SetHitPoints(player, hitPoints);
			memory.WriteUInt16(player + 0x336, techniquePoints);
			host.ClampHitPoints(player);
			host.ClampTechniquePoints(player);
			memory.WriteUInt32(SlotAddress(player, slot), item);
			CallItem(item, 0x48, memory, host);
		}
		if ((memory.ReadUInt32(player + 0x328) & 2) != 0)
			host.ApplyMotionPreset(player, GetCurrentMotionWord(player, memory, host));
	}

	/// <summary>The motion word of the player's motion kind (+0x32E, sign-extended) (thiscall).</summary>
	[Original(0x00691468)]
	public static uint GetCurrentMotionWord(uint instance, INativeMemory memory, IPlayerGrowthEquipmentHost host) =>
		GetMotionWordForKind(instance, unchecked((short)memory.ReadUInt16(instance + 0x32E)), memory, host);

	/// <summary>
	/// The motion word of a motion kind: kinds 4..15 ask the motion object at +0x38C through one vtable slot each (sign-extended low word), 2 and 3 and the rest call native helpers (thiscall, ret 4).
	/// </summary>
	[Original(0x00691478)]
	public static uint GetMotionWordForKind(uint instance, int kind, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		uint offset;
		switch (kind)
		{
			case 2:
			case 3:
				return host.GetIdleMotionWord(instance);
			case 4: offset = 0x70; break;
			case 5: offset = 0x3C; break;
			case 6: offset = 0x40; break;
			case 7: offset = 0x44; break;
			case 8: offset = 0x38; break;
			case 9: offset = 0x6C; break;
			case 10: offset = 0x4C; break;
			case 11: offset = 0x68; break;
			case 12: offset = 0x68; break;
			case 13: offset = 0x60; break;
			case 14: offset = 0x58; break;
			case 15: offset = 0x64; break;
			default:
				return host.GetDefaultMotionWord(instance);
		}
		uint motion = memory.ReadUInt32(instance + 0x38C);
		uint word = host.CallVirtual(motion, memory.ReadUInt32(memory.ReadUInt32(motion) + offset), []);
		return unchecked((uint)(short)word);
	}

	/// <summary>Stores in +0xDC the motion object's slot-0x12C answer for whether its slot-0x24 query holds (1) or not (0), and returns it (thiscall).</summary>
	[Original(0x00691B30)]
	public static uint RefreshMotionStateWord(uint instance, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		uint motion = memory.ReadUInt32(instance + 0x38C);
		uint ready = host.CallVirtual(motion, memory.ReadUInt32(memory.ReadUInt32(motion) + 0x24), []);
		motion = memory.ReadUInt32(instance + 0x38C);
		uint value = host.CallVirtual(motion, memory.ReadUInt32(memory.ReadUInt32(motion) + 0x12C), [ready != 0 ? 1u : 0u]);
		memory.WriteUInt32(instance + 0xDC, value);
		return value;
	}

	/// <summary>Applies a power material: the low byte of the amount (times five, kept to a byte, in a lobby co-op session) goes to the first stat word, then counts material 0 (thiscall, ret 4).</summary>
	[Original(0x00691B74)]
	public static uint ApplyPowerMaterial(uint instance, uint amount, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		int value = (int)(amount & 0xFF);
		if (host.IsLobbyCoopSession() != 0)
			value = (byte)(value * 5);
		AddCappedFirstStat(instance, value, memory, host);
		return host.CountMaterialUse(instance + 0x380, unchecked((sbyte)memory.ReadByte(instance + 0x961)), 0, 1);
	}

	/// <summary>Adds the sign-extended low word of the amount to the first stat word, capped by the class's first maximum (thiscall, ret 4).</summary>
	[Original(0x00691BB8)]
	public static void AddCappedFirstStat(uint instance, int amount, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		uint caps = host.GetPlayerClassMaxStats(instance);
		host.AddClampedStatWord(unchecked((short)amount), unchecked((short)memory.ReadUInt16(caps)), memory.ReadUInt32(instance + 0x2B4));
	}

	/// <summary>Applies a mind material: the low byte of the amount (times five, kept to a byte, in a lobby co-op session) goes to the second stat word, then counts material 1 (thiscall, ret 4).</summary>
	[Original(0x00691BE0)]
	public static uint ApplyMindMaterial(uint instance, uint amount, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		int value = (int)(amount & 0xFF);
		if (host.IsLobbyCoopSession() != 0)
			value = (byte)(value * 5);
		AddCappedSecondStat(instance, value, memory, host);
		return host.CountMaterialUse(instance + 0x380, unchecked((sbyte)memory.ReadByte(instance + 0x961)), 1, 1);
	}

	/// <summary>Adds the sign-extended low word of the amount to the second stat word, capped by the class's second maximum (thiscall, ret 4).</summary>
	[Original(0x00691C28)]
	public static void AddCappedSecondStat(uint instance, int amount, INativeMemory memory, IPlayerGrowthEquipmentHost host)
	{
		uint caps = host.GetPlayerClassMaxStats(instance);
		host.AddClampedStatWord(unchecked((short)amount), unchecked((short)memory.ReadUInt16(caps + 2)), memory.ReadUInt32(instance + 0x2B4) + 2);
	}

	/// <summary>Whether an item is a unit: kind (+0xF2) 1 and subkind (+0xF3) 3.</summary>
	private static bool IsUnit(uint item, INativeMemory memory) => memory.ReadByte(item + 0xF2) == 1 && memory.ReadByte(item + 0xF3) == 3;

	private static uint SlotAddress(uint player, int slot) => unchecked(player + EquipmentSlots + (uint)(slot * 4));

	private static uint CallItem(uint item, uint offset, INativeMemory memory, IPlayerGrowthEquipmentHost host, params ReadOnlySpan<uint> arguments) =>
		host.CallVirtual(item, memory.ReadUInt32(memory.ReadUInt32(item) + offset), arguments);
}
