using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the proximity entry flag object (vtable <c>0x00B35940</c>): its factory and the entry flag functions at <c>0x0066EAD8..0x0066ED5F</c>.</summary>
public interface IProximityEntryFlagHost : INativeObjectHost
{
	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x007A9180: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x00689410: whether the player has flag 0x100 set in its dword at +0x33C (thiscall).</summary>
	uint IsPlayerExcluded(uint player);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> (cdecl, four arguments; the last three are zero).</summary>
	void PlaySound(uint sound, uint first, uint second, uint third);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>Calls the vtable slot 5 function <paramref name="function"/> (read from <c>0x00B35954</c>) with the object in <c>ecx</c> and the spawn record (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);
}

/// <summary>
/// The proximity entry flag object (vtable <c>0x00B35940</c>, 0xBC bytes): four entry objects at +0x90..+0x9C whose flag word (+8) it sets or clears while the target player is near.
/// </summary>
public static class ProximityEntryFlagObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35940;

	/// <summary>The vtable slot 5 the factory calls directly with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B35954;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xBC;

	/// <summary>The global holding the slot of the target player.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The global the factory passes to the base constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global the factory stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9690;

	/// <summary>The offset of the first of the four entry pointers.</summary>
	public const uint EntriesOffset = 0x90;

	/// <summary>The sound played when an entry is switched on, and when it is switched off.</summary>
	public const uint EnableSound = 0x573, DisableSound = 0x572;

	/// <summary>
	/// The 0x0066EC3C factory (cdecl, one argument): allocates the object and, when that works, runs the base constructor with the parent global, stores the vtable and descriptor, passes the spawn record
	/// to the function at 0x00B35954 and initializes the entry fields (+0xA8 takes the word at +0x84, or 0xFFFF when that is above 4). Returns the object or zero.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0066EC3C)]
	public static uint Create(uint spawn, INativeMemory memory, IProximityEntryFlagHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		host.ConstructEntity(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SpawnSlotAddress), instance, spawn);
		memory.WriteUInt16(instance + 0xB0, 0);
		ushort selection = memory.ReadUInt16(instance + 0x84);
		memory.WriteUInt16(instance + 0xAA, 0xFFFF);
		memory.WriteUInt16(instance + 0xA8, selection > 4 ? (ushort)0xFFFF : selection);
		memory.WriteUInt32(instance + 0xB4, 1);
		memory.WriteUInt32(instance + 0x90, 0);
		memory.WriteUInt32(instance + 0xA0, 0xFFFFFFFF);
		memory.WriteUInt32(instance + 0x94, 0);
		memory.WriteUInt32(instance + 0x98, 0);
		memory.WriteUInt32(instance + 0x9C, 0);
		memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt16(instance + 0xAC, 0);
		memory.WriteUInt32(instance + 0xB8, 0);
		return instance;
	}

	/// <summary>
	/// The 0x0066EAD8 function (thiscall, radius, ret 4): when the target player is nearer than the radius it clears the flags of the entry of the player's id (+0x1C), or sets them when the player is excluded, and
	/// returns 1. Otherwise it sets the flags of every entry (playing the enable sound for each one that was off) and returns 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="radius">The radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the player is inside the radius, otherwise 0.</returns>
	[Original(0x0066EAD8)]
	public static uint ApplyPlayerProximity(uint instance, float radius, INativeMemory memory, IProximityEntryFlagHost host)
	{
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player != 0)
		{
			float distance = host.PlanarDistanceSquared(player + 0x38, instance + 0x38);
			if ((double)radius * radius > distance)
			{
				ushort id = memory.ReadUInt16(player + 0x1C);
				if (host.IsPlayerExcluded(player) == 0)
					ClearEntryFlags(instance, id, memory, host);
				else
					SetEntryFlags(instance, id, memory);
				return 1;
			}
		}
		for (uint slot = instance + EntriesOffset; slot < instance + EntriesOffset + 0x10; slot += 4)
		{
			uint entry = memory.ReadUInt32(slot);
			if (entry == 0)
				continue;
			ushort flags = memory.ReadUInt16(entry + 8);
			if ((flags & 4) == 0)
			{
				host.PlaySound(EnableSound, 0, 0, 0);
				entry = memory.ReadUInt32(slot);
				flags = memory.ReadUInt16(entry + 8);
			}
			memory.WriteUInt16(entry + 8, (ushort)(flags | 4));
			uint again = memory.ReadUInt32(slot);
			memory.WriteUInt16(again + 8, (ushort)(memory.ReadUInt16(again + 8) | 0x10));
		}
		return 0;
	}

	/// <summary>The 0x0066EBA0 function (thiscall, entry index, ret 4): sets flags 0x04 and 0x10 of the entry's flag word (+8) when the entry exists. The index is not range checked.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="index">The entry index (the low word of the argument).</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066EBA0)]
	public static void SetEntryFlags(uint instance, ushort index, INativeMemory memory)
	{
		uint slot = instance + EntriesOffset + (uint)index * 4;
		uint entry = memory.ReadUInt32(slot);
		if (entry == 0)
			return;
		memory.WriteUInt16(entry + 8, (ushort)(memory.ReadUInt16(entry + 8) | 4));
		uint again = memory.ReadUInt32(slot);
		memory.WriteUInt16(again + 8, (ushort)(memory.ReadUInt16(again + 8) | 0x10));
	}

	/// <summary>
	/// The 0x0066EBDC function (thiscall, entry index, ret 4): clears flags 0x04 and 0x10 of the entry's flag word (+8) when the entry exists, playing the disable sound first when flag 0x04 was set.
	/// The index is not range checked.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="index">The entry index (the low word of the argument).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066EBDC)]
	public static void ClearEntryFlags(uint instance, ushort index, INativeMemory memory, IProximityEntryFlagHost host)
	{
		uint slot = instance + EntriesOffset + (uint)index * 4;
		uint entry = memory.ReadUInt32(slot);
		if (entry == 0)
			return;
		ushort flags = memory.ReadUInt16(entry + 8);
		if ((flags & 4) != 0)
		{
			host.PlaySound(DisableSound, 0, 0, 0);
			entry = memory.ReadUInt32(slot);
			flags = memory.ReadUInt16(entry + 8);
		}
		memory.WriteUInt16(entry + 8, (ushort)(flags & 0xFFFB));
		uint again = memory.ReadUInt32(slot);
		memory.WriteUInt16(again + 8, (ushort)(memory.ReadUInt16(again + 8) & 0xFFEF));
	}
}
