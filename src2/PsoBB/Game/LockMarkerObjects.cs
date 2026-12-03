using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the lock-marker objects: the marker owner (vtable <c>0x00B38328</c>), its slot pair list, the marker record table at
/// <c>0x00A90400</c> and the cue spawner that starts the per-kind player cues.
/// </summary>
public interface ILockMarkerHost : INativeObjectHost
{
	/// <summary>0x00814EF8 (cdecl, no arguments): runs the shared lock teardown step (checks the state at 0x00483748 and acts on it).</summary>
	void RunLockTeardown();

	/// <summary>0x0069B640 (cdecl, one argument): clears the locked-target flag of each slot in the 16-bit slot list.</summary>
	void ClearLockedTargetFlags(uint slots);

	/// <summary>0x0068D5A8 (cdecl, one argument): returns the player object of a slot, or zero.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00718108 (cdecl, one argument): releases the effect held for a slot.</summary>
	void ReleaseSlotEffect(uint slot);

	/// <summary>0x004D31DC (cdecl, no arguments): releases the temporary camera mode.</summary>
	void ReleaseTemporaryCameraMode();

	/// <summary>0x004D3250 (cdecl, no arguments): restores the camera's default target and mode.</summary>
	void RestoreCameraTarget();

	/// <summary>0x004D2FB4 (cdecl, two arguments): binds a player as the camera target.</summary>
	void BindCameraTarget(uint player, int mode);

	/// <summary>0x005BCECC (cdecl, two arguments): releases the window state kept for a slot.</summary>
	void ReleaseSlotWindow(uint slot, int mode);

	/// <summary>0x00858736 (stdcall, five arguments, ret 20): runs <paramref name="constructor"/> over an array of <paramref name="count"/> elements of <paramref name="elementSize"/> bytes, destroying with <paramref name="destructor"/> if one throws.</summary>
	void ConstructArray(uint array, int elementSize, int count, uint constructor, uint destructor);

	/// <summary>0x008586D6 (stdcall, four arguments, ret 16): runs <paramref name="destructor"/> over an array of <paramref name="count"/> elements of <paramref name="elementSize"/> bytes.</summary>
	void DestroyArray(uint array, int elementSize, int count, uint destructor);

	/// <summary>0x006A85F0 (thiscall): the constructor of the slot pair list base.</summary>
	void ConstructPairListBase(uint instance);

	/// <summary>0x0078B0A0 (cdecl, two arguments): runs the cleanup callbacks registered in the table.</summary>
	void RunCleanupTable(uint table, int size);

	/// <summary>0x004066A8 (thiscall, one argument, ret 4): destroys the resource and frees it when bit 0 of the flags is set.</summary>
	void DeleteResource(uint instance, int flags);

	/// <summary>0x006854A8 (thiscall, one argument, ret 4): applies a marker value to a player.</summary>
	void ApplyPlayerMarker(uint player, int value);

	/// <summary>0x0050B510 (cdecl, two arguments): spawns an effect of the given kind at the position record.</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x004D4288 (cdecl, one argument): resets the camera state.</summary>
	void ResetCameraState(int mode);

	/// <summary>0x006830E0 (thiscall, three arguments, ret 12): constructs a cue object from the cue global, the cue kind and a player slot.</summary>
	void ConstructCue(uint cue, uint cueGlobal, int kind, uint slot);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();
}

/// <summary>The lock marker owner (vtable <see cref="Vtable"/>): keeps a slot at +0x3C, four marker slots at +0x60 and a slot list at +0x90.</summary>
public static class LockMarkerOwnerObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38328;

	/// <summary>The dword global (<c>0x00A9C4F4</c>) holding the local player slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>
	/// The <c>0x0067DD74</c> deleting destructor (thiscall, one argument, ret 4): stores the vtable, tears the lock down (through the camera when the object
	/// holds a window handle at +0x4C, otherwise releasing the window state of the slot at +0x3C), resets the four marker records its slots name, runs the
	/// base destructor and frees the object when bit 0 of the flags is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067DD74)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILockMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint held = memory.ReadUInt32(instance + 0x4C);
		memory.WriteUInt32(instance, Vtable);
		if (held != 0)
		{
			host.RunLockTeardown();
			host.ClearLockedTargetFlags(instance + 0x90);
			if (host.GetPlayer(memory.ReadUInt32(LocalSlotGlobal)) != 0)
			{
				host.ReleaseSlotEffect(memory.ReadUInt32(LocalSlotGlobal));
				host.ReleaseTemporaryCameraMode();
				host.RestoreCameraTarget();
				uint player = host.GetPlayer(memory.ReadUInt32(LocalSlotGlobal));
				host.BindCameraTarget(player, 0);
			}
		}
		else
		{
			host.ReleaseSlotWindow(memory.ReadUInt16(instance + 0x3C), 0);
		}

		uint slot = memory.ReadUInt16(instance + 0x3C);
		if (slot != 0xFFFF && (int)slot < 4)
		{
			for (uint index = 0; index < 4; index++)
			{
				uint record = memory.ReadUInt32(instance + 0x60 + 4 * index);
				if (record < 4)
					LockMarkerRecordTable.ClearRecord(record, memory);
			}
		}

		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}

/// <summary>The slot pair list: an owner word, a count and four two-word slot entries at +8.</summary>
public static class LockMarkerPairList
{
	/// <summary>The constructor of one entry, the destructor (a nullsub, <c>0x0061CDB0</c>) the array iterators are given, the entry size and the entry count.</summary>
	public const uint EntryConstructor = 0x0067DF28, EntryDestructor = 0x0061CDB0;

	/// <summary>The size of an entry in bytes.</summary>
	public const int EntrySize = 4;

	/// <summary>The number of entries.</summary>
	public const int EntryCount = 4;

	/// <summary>The <c>0x0067DF28</c> entry constructor (thiscall): sets the slot word to 0xFFFF and the flag word to zero.</summary>
	/// <param name="entry">The entry.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The entry.</returns>
	[Original(0x0067DF28)]
	public static uint ConstructEntry(uint entry, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt16(entry, 0xFFFF);
		memory.WriteUInt16(entry + 2, 0);
		return entry;
	}

	/// <summary>The <c>0x0067DF3C</c> constructor (thiscall): clears +4, constructs the four entries at +8 and runs the base constructor.</summary>
	/// <param name="instance">The list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The list.</returns>
	[Original(0x0067DF3C)]
	public static uint Construct(uint instance, INativeMemory memory, ILockMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance + 4, 0);
		host.ConstructArray(instance + 8, EntrySize, EntryCount, EntryConstructor, EntryDestructor);
		host.ConstructPairListBase(instance);
		return instance;
	}

	/// <summary>The <c>0x0067DFA8</c> destructor (thiscall): destroys the four entries at +8.</summary>
	/// <param name="instance">The list.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067DFA8)]
	public static void Destroy(uint instance, ILockMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DestroyArray(instance + 8, EntrySize, EntryCount, EntryDestructor);
	}
}

/// <summary>The four-entry marker record table at <see cref="Table"/> (36 bytes per entry) and its helpers.</summary>
public static class LockMarkerRecordTable
{
	/// <summary>The table, the stride of its entries, the cleanup table the initializer runs and the object pointer global it deletes.</summary>
	public const uint Table = 0x00A90400, Stride = 0x24, CleanupTable = 0x009CB600, HeldObjectGlobal = 0x00A9049C;

	/// <summary>The four dwords the initializer zeroes at 0x00A904A0.</summary>
	public const uint HeldBlock = 0x00A904A0;

	/// <summary>The cue marker word table (44 bytes per cue kind) and the cue creation global.</summary>
	public const uint CueMarkerTable = 0x009CB500, CueGlobal = 0x00ACA344;

	/// <summary>The effect kind the cue spawner shows at the player's position.</summary>
	public const int CueEffectKind = 0x13D;

	/// <summary>The size of a cue object.</summary>
	public const int CueSize = 0xD0;

	/// <summary>Resets one record: the four id dwords to -1, the four word-valued dwords to 0xFFFF and the state to zero (the order the destructor writes them).</summary>
	/// <param name="record">The record index.</param>
	/// <param name="memory">The native memory.</param>
	internal static void ClearRecord(uint record, INativeMemory memory)
	{
		uint address = Table + Stride * record;
		memory.WriteUInt32(address, 0xFFFFFFFF);
		memory.WriteUInt32(address + 0x10, 0xFFFF);
		memory.WriteUInt32(address + 4, 0xFFFFFFFF);
		memory.WriteUInt32(address + 0x14, 0xFFFF);
		memory.WriteUInt32(address + 8, 0xFFFFFFFF);
		memory.WriteUInt32(address + 0x18, 0xFFFF);
		memory.WriteUInt32(address + 0xC, 0xFFFFFFFF);
		memory.WriteUInt32(address + 0x1C, 0xFFFF);
		memory.WriteUInt32(address + 0x20, 0);
	}

	/// <summary>The <c>0x0067DD54</c> tuning initializer: stores 1.0, 8.0 and 1.5 in the floats at 0x00A903E8, 0x00A903EC and 0x00A903F0.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067DD54)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A903E8, 0x3F800000);
		memory.WriteUInt32(0x00A903EC, 0x41000000);
		memory.WriteUInt32(0x00A903F0, 0x3FC00000);
	}

	/// <summary>The <c>0x0067DD48</c> render pass: turns render state 0x1C off, then back on unless it is locked.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0067DD48)]
	public static void ToggleRenderState(ILockMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DisableRenderState();
		host.RestoreRenderState();
	}

	/// <summary>
	/// The <c>0x0067E01C</c> initializer (cdecl): runs the cleanup table, deletes the held object (when there is one), clears the four dwords at 0x00A904A0 and
	/// resets the four records.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067E01C)]
	public static void Initialize(INativeMemory memory, ILockMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RunCleanupTable(CleanupTable, 0x50);
		uint held = memory.ReadUInt32(HeldObjectGlobal);
		if (held != 0)
		{
			host.DeleteResource(held, 1);
			memory.WriteUInt32(HeldObjectGlobal, 0);
		}

		for (uint offset = 0; offset < 0x10; offset += 4)
			memory.WriteUInt32(HeldBlock + offset, 0);
		for (uint offset = 0; offset < 0x90; offset += Stride)
		{
			memory.WriteUInt32(Table + 0x20 + offset, 0);
			memory.WriteUInt32(Table + offset, 0xFFFFFFFF);
			memory.WriteUInt32(Table + 0x10 + offset, 0xFFFF);
			memory.WriteUInt32(Table + 4 + offset, 0xFFFFFFFF);
			memory.WriteUInt32(Table + 0x14 + offset, 0xFFFF);
			memory.WriteUInt32(Table + 8 + offset, 0xFFFFFFFF);
			memory.WriteUInt32(Table + 0x18 + offset, 0xFFFF);
			memory.WriteUInt32(Table + 0xC + offset, 0xFFFFFFFF);
			memory.WriteUInt32(Table + 0x1C + offset, 0xFFFF);
		}
	}

	/// <summary>
	/// The <c>0x0067E334</c> getter (cdecl, two arguments): copies the 32-byte body of the record for a slot to <paramref name="destination"/> when its state is
	/// 1 or 2 and returns the state, otherwise returns zero. The slot is not range checked, so a slot of four or more reads past the table.
	/// </summary>
	/// <param name="destination">The 32-byte destination.</param>
	/// <param name="slot">The record index.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The record state (1 or 2), or zero.</returns>
	[Original(0x0067E334)]
	public static uint GetRecord(uint destination, uint slot, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint address = unchecked(Table + Stride * slot);
		uint state = memory.ReadUInt32(address + 0x20);
		if (state != 1 && state != 2)
			return 0;
		for (uint offset = 0; offset < 0x20; offset += 4)
			memory.WriteUInt32(destination + offset, memory.ReadUInt32(address + offset));
		return state;
	}

	/// <summary>
	/// The <c>0x0067E0B0</c> cue spawner (cdecl, two arguments): for the player of the slot, applies the cue kind's marker word when the player is in mode 1,
	/// spawns effect 0x13D at the player's position, resets the camera and starts the cue object of kind 0..5 (any other kind starts none). The marker word
	/// is read at 44 bytes per kind without a range check.
	/// </summary>
	/// <param name="kind">The cue kind.</param>
	/// <param name="slot">The player slot (the cue object receives its low word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067E0B0)]
	public static void StartPlayerCue(int kind, uint slot, INativeMemory memory, ILockMarkerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(slot);
		if (player == 0)
			return;
		if ((short)memory.ReadUInt16(player + 0x32C) == 1)
			host.ApplyPlayerMarker(player, (short)memory.ReadUInt16(unchecked(CueMarkerTable + 44 * (uint)kind)));
		host.SpawnEffect(player + 0x38, CueEffectKind);
		host.ResetCameraState(0);
		if (kind < 0 || kind > 5)
			return;
		uint cue = host.Allocate(CueSize);
		if (cue == 0)
			return;
		host.ConstructCue(cue, memory.ReadUInt32(CueGlobal), kind, slot & 0xFFFF);
	}
}
