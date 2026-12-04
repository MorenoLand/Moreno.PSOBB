using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The slot code overlay object (vtable <c>0x00B38328</c>, 0x98 bytes): built from four 0x18-byte slot records, it keeps up to four distinct codes with the run length of each, notifies the entities of its team
/// and writes the code rows of the global overlay table at <c>0x00A90400</c> (0x24 bytes for each of the four player slots, the state dword at +0x20).
/// </summary>
public static class SlotCodeOverlayObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38328;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x98;

	/// <summary>The size of a slot record.</summary>
	public const int RecordSize = 0x18;

	/// <summary>The overlay table: for each player slot four code dwords, four id dwords and a state dword.</summary>
	public const uint OverlayTable = 0x00A90400;

	/// <summary>The size of one row of <see cref="OverlayTable"/>.</summary>
	public const uint OverlayRowSize = 0x24;

	/// <summary>The global holding the local player slot.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The global the constructor hands to the base constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA344;

	/// <summary>The first index of the entity list.</summary>
	public const uint EntityListStart = 0x00AAE168;

	/// <summary>The length of the entity list.</summary>
	public const uint EntityListCount = 0x00AAE164;

	/// <summary>The entity list.</summary>
	public const uint EntityList = 0x00AAD720;

	/// <summary>
	/// The 0x0067E4C4 spawner (cdecl, two arguments): groups the codes of the records whose player is on the team of <paramref name="entity"/>, then, unless a teammate already has an overlay running, builds the object
	/// from the groups. It is built larger when the local player is not on the team.
	/// </summary>
	/// <param name="records">The address of the four slot records.</param>
	/// <param name="entity">The entity whose team and slot (word +0x1C) are used.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067E4C4)]
	public static void SpawnForTeam(uint records, uint entity, INativeMemory memory, ISlotCodeOverlayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> compact = stackalloc byte[RecordSize * 4];
		Span<byte> grouped = stackalloc byte[RecordSize * 4];
		Span<uint> counts = stackalloc uint[4];
		host.ConstructRecordArray(compact, RecordSize, 4, 0x0067DF3C, 0x0067DFA8);
		host.ConstructRecordArray(grouped, RecordSize, 4, 0x0067DF3C, 0x0067DFA8);
		for (int index = 0; index < 4; index++)
		{
			WriteWord(grouped, index * RecordSize, 0xFFFF);
			WriteWord(grouped, index * RecordSize + 2, 0xFFFF);
		}

		int found = 0;
		uint record = records;
		for (int index = 0; index < 4; index++, record = unchecked(record + RecordSize))
		{
			uint player = host.FindPlayer(memory.ReadUInt16(record));
			if (player == 0)
				continue;
			short team = unchecked((short)host.GetTeamAffiliation(player));
			if (team != unchecked((short)host.GetTeamAffiliation(entity)))
				continue;
			if (unchecked((short)host.ReadSlotCode(record)) == -1)
				continue;
			WriteWord(compact, found * RecordSize, memory.ReadUInt16(record));
			WriteWord(compact, found * RecordSize + 2, unchecked((ushort)host.ReadSlotCode(record)));
			found++;
		}

		for (; found < 4; found++)
		{
			WriteWord(compact, found * RecordSize, 0xFFFF);
			WriteWord(compact, found * RecordSize + 2, 0xFFFF);
		}

		compact[..RecordSize].CopyTo(grouped);
		int group = 0;
		for (int index = 1; index < 4; index++)
		{
			if (unchecked((short)host.ReadSlotCode(compact, index)) == -1)
			{
				group++;
			}
			else
			{
				int groupCode = host.ReadSlotCode(grouped, group);
				int sourceCode = host.ReadSlotCode(compact, index);
				if (unchecked((short)groupCode) == unchecked((short)sourceCode))
					counts[group]++;
				else
					group++;
			}

			compact.Slice(index * RecordSize, RecordSize).CopyTo(grouped.Slice(group * RecordSize, RecordSize));
		}

		bool teammateActive = false;
		for (uint slot = 0; slot < 4; slot++)
		{
			if (slot == memory.ReadUInt16(entity + 0x1C))
				continue;
			uint player = host.FindPlayer(slot);
			if (player == 0)
				continue;
			short team = unchecked((short)host.GetTeamAffiliation(player));
			if (team != unchecked((short)host.GetTeamAffiliation(entity)))
				continue;
			uint row = memory.ReadUInt16(player + 0x1C);
			if (memory.ReadUInt32(unchecked(OverlayTable + 0x20 + row * OverlayRowSize)) == 0)
				continue;
			teammateActive = true;
		}

		if (!teammateActive)
		{
			if (IsLocalTeamPeer(memory.ReadUInt16(entity + 0x1C), grouped, memory, host))
			{
				uint overlay = host.Allocate(Size);
				if (overlay != 0)
					Construct(overlay, memory.ReadUInt16(entity + 0x1C), grouped, counts, 1, 0, memory, host);
			}
			else
			{
				int first = 0;
				for (int index = 0; index < 4; index++)
				{
					if (unchecked((short)host.ReadSlotCode(grouped, index)) == -1)
					{
						first = index;
						break;
					}
				}

				uint size = unchecked((uint)(first * 150 + 100));
				uint overlay = host.Allocate(Size);
				if (overlay != 0)
					Construct(overlay, memory.ReadUInt16(entity + 0x1C), grouped, counts, 0, size, memory, host);
			}
		}

		host.DestructRecordArray(grouped, RecordSize, 4, 0x0067DFA8);
		host.DestructRecordArray(compact, RecordSize, 4, 0x0067DFA8);
	}

	/// <summary>
	/// The 0x0067E97C test (register call: <c>eax</c> the slot, <c>edx</c> the records): true when the local player slot is the id of the first record, or when the local player and the player of
	/// <paramref name="slot"/> exist with the same dword at +0x3F0 and the same team affiliation.
	/// </summary>
	/// <param name="slot">The player slot to compare with the local player.</param>
	/// <param name="records">The records; only the id word of the first is read.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the player is the local player's peer.</returns>
	[Original(0x0067E97C)]
	public static bool IsLocalTeamPeer(uint slot, ReadOnlySpan<byte> records, INativeMemory memory, ISlotCodeOverlayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint local = memory.ReadUInt32(LocalPlayerGlobal);
		if (local == BinaryPrimitives.ReadUInt16LittleEndian(records))
			return true;
		uint localPlayer = host.FindPlayer(local);
		if (localPlayer == 0)
			return false;
		short team = unchecked((short)host.GetTeamAffiliation(localPlayer));
		uint player = host.FindPlayer(slot);
		if (player == 0)
			return false;
		if (memory.ReadUInt32(localPlayer + 0x3F0) != memory.ReadUInt32(player + 0x3F0))
			return false;
		return team == unchecked((short)host.GetTeamAffiliation(player));
	}

	/// <summary>
	/// The 0x0067E9E0 constructor (thiscall, five arguments, ret 0x14): stores the slot, the flag and the size, takes the codes and ids of the records up to the first code of -1, scans the entity list to notify the entities
	/// of the team, plays the start sound or sends the notice, writes the overlay table rows and collects the link ids of the player. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The player slot.</param>
	/// <param name="records">The four grouped records.</param>
	/// <param name="counts">The run length of each group.</param>
	/// <param name="flag">The flag stored at +0x4C.</param>
	/// <param name="size">The size stored at +0x48.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067E9E0)]
	public static uint Construct(uint instance, uint slot, ReadOnlySpan<byte> records, ReadOnlySpan<uint> counts, uint flag, uint size, INativeMemory memory, ISlotCodeOverlayHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, memory.ReadUInt32(ParentGlobal));
		ushort slotWord = unchecked((ushort)slot);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt16(instance + 0x3C, slotWord);
		memory.WriteUInt32(instance + 0x48, size);
		memory.WriteUInt32(instance + 0x44, 0);
		memory.WriteUInt32(instance + 0x4C, flag);
		for (uint group = 0; group < 4; group++)
		{
			memory.WriteUInt32(instance + 0x70 + 4 * group, unchecked(counts[(int)group] + 1));
			memory.WriteUInt32(instance + 0x50 + 4 * group, 0xFFFFFFFF);
			memory.WriteUInt16(instance + 0x90 + 2 * group, 0xFFFF);
		}

		memory.WriteUInt32(instance + 0x40, 0);
		uint slotPlayer = host.FindPlayer(slot);
		if (slotPlayer != 0)
			memory.WriteUInt32(instance + 0x40, TruncateToInt32(BitConverter.UInt32BitsToSingle(memory.ReadUInt32(slotPlayer + 0x520))));
		memory.WriteUInt32(instance + 0x28, 4);
		for (uint group = 0; group < 4; group++)
			memory.WriteUInt32(instance + 0x60 + 4 * group, 0xFFFF);
		for (int index = 0; index < 4; index++)
		{
			if (unchecked((short)host.ReadSlotCode(records, index)) == -1)
			{
				memory.WriteUInt32(instance + 0x28, (uint)index);
				break;
			}

			uint code = unchecked((uint)(int)unchecked((short)host.ReadSlotCode(records, index)));
			memory.WriteUInt32(instance + 0x50 + 4 * (uint)index, code);
			memory.WriteUInt32(instance + 0x60 + 4 * (uint)index, BinaryPrimitives.ReadUInt16LittleEndian(records[(index * RecordSize)..]));
		}

		memory.WriteUInt32(instance + 0x38, host.FindPlayer(slot));
		uint codes = memory.ReadUInt32(instance + 0x28);
		int amount = unchecked((int)(codes * 150 + 100));
		uint entity = host.FindEntity(slotWord);
		int cursor = unchecked((int)memory.ReadUInt32(EntityListStart));
		int limit = unchecked((int)(memory.ReadUInt32(EntityListCount) + (uint)cursor));
		while (cursor < limit)
		{
			uint listed = memory.ReadUInt32(unchecked(EntityList + (uint)cursor * 4));
			if (listed != 0 && (memory.ReadUInt32(listed + 0x30) & 0x40000000) == 0)
			{
				short team = unchecked((short)host.GetTeamAffiliation(entity));
				if (unchecked((ushort)team) == memory.ReadUInt16(listed + 0x28))
				{
					uint function = memory.ReadUInt32(memory.ReadUInt32(listed) + 0x60);
					host.SendEntityNotice(function, listed, entity, 0x14, (float)amount, 0, -1, -1);
				}

				limit = unchecked((int)(memory.ReadUInt32(EntityListStart) + memory.ReadUInt32(EntityListCount)));
			}

			cursor++;
		}

		if (memory.ReadUInt32(instance + 0x4C) != 0)
		{
			host.RunEnabledSoundCommand();
			host.RunHudSlotAction(memory.ReadUInt32(LocalPlayerGlobal));
			uint owner = memory.ReadUInt32(instance + 0x38);
			if (owner != 0)
			{
				memory.WriteUInt32(instance + 0x2C, memory.ReadUInt32(owner + 0x38));
				memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(owner + 0x3C));
				memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(owner + 0x40));
				host.PlaySoundAt(0xAE, instance + 0x2C, 0, 0);
			}

			host.ResetOverlayMarkers();
		}
		else
		{
			host.ResetOverlayMarkersAlternate();
			host.SendSlotNotice(memory.ReadUInt16(instance + 0x3C), 0x3E, 0);
		}

		for (uint group = 0; group < 4; group++)
		{
			uint row = memory.ReadUInt32(instance + 0x60 + 4 * group);
			if (row >= 4)
				continue;
			uint address = unchecked(OverlayTable + row * OverlayRowSize);
			if (memory.ReadUInt32(address + 0x20) != 2)
			{
				memory.WriteUInt32(address, memory.ReadUInt32(instance + 0x50));
				memory.WriteUInt32(address + 0x10, memory.ReadUInt32(instance + 0x60));
				memory.WriteUInt32(address + 4, memory.ReadUInt32(instance + 0x54));
				memory.WriteUInt32(address + 0x14, memory.ReadUInt32(instance + 0x64));
				memory.WriteUInt32(address + 8, memory.ReadUInt32(instance + 0x58));
				memory.WriteUInt32(address + 0x18, memory.ReadUInt32(instance + 0x68));
				memory.WriteUInt32(address + 0xC, memory.ReadUInt32(instance + 0x5C));
				memory.WriteUInt32(address + 0x1C, memory.ReadUInt32(instance + 0x6C));
			}

			memory.WriteUInt32(address + 0x20, 2);
		}

		uint holder = memory.ReadUInt32(instance + 0x38);
		memory.WriteUInt32(instance + 0x24, 0);
		memory.WriteUInt32(instance + 0x1C, 0);
		memory.WriteUInt32(instance + 0x20, 0);
		for (uint link = 0; link < 4; link++)
			memory.WriteUInt32(instance + 0x80 + 4 * link, 0xFFFF);
		if (holder != 0)
		{
			uint localPlayer = host.FindPlayer(memory.ReadUInt32(LocalPlayerGlobal));
			if (localPlayer != 0)
			{
				uint links = host.FindSlotLinks(memory.ReadUInt16(memory.ReadUInt32(instance + 0x38) + 0x1C));
				if (links != 0)
				{
					for (uint link = 0; link < 4; link++)
					{
						uint id = memory.ReadUInt16(links + 4 * link);
						if (id != 0xFFFF && id != memory.ReadUInt16(instance + 0x3C))
							memory.WriteUInt32(instance + 0x80 + 4 * link, id);
					}
				}
			}
		}

		if (memory.ReadUInt32(instance + 0x4C) != 0)
		{
			uint player = host.FindPlayer(memory.ReadUInt16(instance + 0x3C));
			if (player != 0)
				host.ApplyTeamAffiliation(host.GetTeamAffiliation(player), instance + 0x90);
		}

		return instance;
	}

	private static void WriteWord(Span<byte> bytes, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(bytes[offset..], value);

	/// <summary>The truncating x87 store: an out-of-range or NaN float gives the integer indefinite 0x80000000.</summary>
	private static uint TruncateToInt32(float value) =>
		value >= -2147483648f && value < 2147483648f ? unchecked((uint)(int)value) : 0x80000000u;
}
