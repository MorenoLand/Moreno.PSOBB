using System;

namespace PsoBB.Player;

/// <summary>
/// The native callees of the player gear, frame, status tick and command members at <c>0x0068F7F0..0x00690673</c> (<see cref="PlayerGearNative"/>).
/// Records on the caller's stack are passed as spans; everything else is a native address.
/// </summary>
public interface IPlayerGearNativeHost
{
	/// <summary>0x005C3A80: the live item object for the item record at the given address, or zero (cdecl, one argument).</summary>
	/// <param name="item">The address of the 20-byte item record.</param>
	/// <returns>The item object, or 0.</returns>
	uint FindItemObject(uint item);

	/// <summary>0x005C3A80: the live item object for an item record inside a buffer on the caller's stack, or zero (cdecl, one argument).</summary>
	/// <param name="item">The 20-byte item record.</param>
	/// <param name="offset">The record's byte offset from the start of the caller's buffer.</param>
	/// <returns>The item object, or 0.</returns>
	uint FindStackItemObject(ReadOnlySpan<byte> item, int offset);

	/// <summary>0x00687904: whether the player can equip the item object (thiscall, the item, ret 4).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="item">The item object.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool CanEquipItem(uint player, uint item);

	/// <summary>Calls the function a vtable slot holds with the object in <c>ecx</c> and no arguments.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <returns>The value left in <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function);

	/// <summary>0x0069792C: the equipment table entry at the index, or zero outside 0..12 (thiscall on the table, the index, ret 4).</summary>
	/// <param name="table">The equipment table address.</param>
	/// <param name="index">The sign-extended index.</param>
	/// <returns>The entry, or 0.</returns>
	uint GetEquipmentSlot(uint table, int index);

	/// <summary>0x006A5340: copies the inventory's item entries into the 30-entry buffer at the address and returns their count (thiscall, the buffer, ret 4).</summary>
	/// <param name="inventory">The inventory object.</param>
	/// <param name="entries">The buffer address.</param>
	/// <returns>The entry count.</returns>
	uint ReadInventoryItems(uint inventory, uint entries);

	/// <summary>0x006A5340: copies the inventory's item entries into a 30-entry buffer on the caller's stack and returns their count (thiscall, the buffer, ret 4).</summary>
	/// <param name="inventory">The inventory object.</param>
	/// <param name="entries">The buffer.</param>
	/// <returns>The entry count.</returns>
	uint ReadInventoryItems(uint inventory, Span<byte> entries);

	/// <summary>0x006A4F94: releases the inventory from its owner (thiscall, the owner, ret 4).</summary>
	/// <param name="inventory">The inventory object.</param>
	/// <param name="owner">The player object.</param>
	void ReleaseInventory(uint inventory, uint owner);

	/// <summary>0x0068600C: rebuilds the player's gear after its inventory was released (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void RebuildGearAfterRelease(uint player);

	/// <summary>0x005E3AAC: the next item id of the player id (cdecl, one argument).</summary>
	/// <param name="playerId">The zero-extended player id word.</param>
	/// <returns>The item id.</returns>
	uint NextItemId(uint playerId);

	/// <summary>0x00687D30: applies the player's gear state with the given mode (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="mode">The mode.</param>
	void ApplyGearState(uint player, uint mode);

	/// <summary>0x00807D60: whether the current session id is in none of the listed session kinds (cdecl).</summary>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool IsUnlistedSession();

	/// <summary>0x005D6A3C: clears a 20-byte item record on the caller's stack (thiscall on the record).</summary>
	/// <param name="item">The record.</param>
	void ClearItemRecord(Span<byte> item);

	/// <summary>0x006A4E50: the inventory entry matching the item key on the caller's stack, or zero (thiscall, the key, ret 4).</summary>
	/// <param name="inventory">The inventory object.</param>
	/// <param name="key">The 20-byte key record.</param>
	/// <returns>The entry, or 0.</returns>
	uint FindInventoryEntry(uint inventory, ReadOnlySpan<byte> key);

	/// <summary>0x006A60DC: the item object of an inventory entry, or zero (thiscall).</summary>
	/// <param name="entry">The entry.</param>
	/// <returns>The item object, or 0.</returns>
	uint GetEntryItemObject(uint entry);

	/// <summary>0x006A6A08: applies a pair of values to the inventory (thiscall, two arguments, ret 8).</summary>
	/// <param name="inventory">The inventory object.</param>
	/// <param name="first">The first value.</param>
	/// <param name="second">The second value.</param>
	void SetInventoryPair(uint inventory, uint first, uint second);

	/// <summary>0x006A60F4: refreshes the inventory (thiscall).</summary>
	/// <param name="inventory">The inventory object.</param>
	void RefreshInventory(uint inventory);

	/// <summary>0x008076D4: resolves a value (cdecl, one argument).</summary>
	/// <param name="value">The value.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint ResolveValue(uint value);

	/// <summary>0x006A4B74: the inventory entry matching the item key on the caller's stack and an argument (thiscall, two arguments, ret 8).</summary>
	/// <param name="inventory">The inventory object.</param>
	/// <param name="key">The 20-byte key record.</param>
	/// <param name="argument">The second argument.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint FindInventoryEntryWithArgument(uint inventory, ReadOnlySpan<byte> key, uint argument);

	/// <summary>0x008173B4: whether no object up the parent chain is queued for destruction (thiscall).</summary>
	/// <param name="node">The object.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool AllParentsLive(uint node);

	/// <summary>0x008003E0: sends a packet built on the caller's stack (thiscall on the packet).</summary>
	/// <param name="packet">The packet bytes.</param>
	void SendPacket(ReadOnlySpan<byte> packet);

	/// <summary>0x006A350C: sets one status entry of the player's status table (thiscall, the slot and the entry, ret 8).</summary>
	/// <param name="table">The status table.</param>
	/// <param name="slot">The zero-extended slot word.</param>
	/// <param name="entry">The entry.</param>
	void SetStatusEntry(uint table, uint slot, uint entry);

	/// <summary>0x006877B0: whether the player is the local client's player (thiscall).</summary>
	/// <param name="player">The player object.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool IsLocalPlayer(uint player);

	/// <summary>0x00814298: plays a sound at a position (cdecl, the sound, the position and two zero words).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position address.</param>
	void PlaySound(uint sound, uint position);

	/// <summary>0x00770B58: sets the player's frame word and applies it (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="frame">The sign-extended frame.</param>
	void SetFrame(uint player, int frame);

	/// <summary>0x0068A3FC: whether the player's action mode allows actions (thiscall).</summary>
	/// <param name="player">The player object.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool CanUseActionMode(uint player);

	/// <summary>0x00689B44: whether the player's force-lockout effect is set (thiscall).</summary>
	/// <param name="player">The player object.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool HasForceLockout(uint player);

	/// <summary>0x00687C48: whether battle mode stat scaling is active (cdecl).</summary>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool IsBattleModeActive();

	/// <summary>0x00777BC8: the poison status tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickPoison(uint actor);

	/// <summary>0x00777D10: the paralysis or shock status tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickParalysisOrShock(uint actor);

	/// <summary>0x00777F00: the freeze status tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickFreeze(uint actor);

	/// <summary>0x00777FD4: the confuse status tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickConfuse(uint actor);

	/// <summary>0x007780A8: the slow status tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickSlow(uint actor);

	/// <summary>0x0077818C: the bind or shock status tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickBindOrShock(uint actor);

	/// <summary>0x007782B4: the attack power buff or debuff tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickAtpBuff(uint actor);

	/// <summary>0x00778580: the defense power buff or debuff tick (thiscall).</summary>
	/// <param name="actor">The actor.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint TickDfpBuff(uint actor);

	/// <summary>0x006A9E70: whether a received subcommand record on the caller's stack may be applied (thiscall on the record).</summary>
	/// <param name="record">The record.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool ValidateSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5AC: the player object in the given slot of the player table, or zero (the slot in <c>eax</c>).</summary>
	/// <param name="slot">The zero-extended slot word.</param>
	/// <returns>The player object, or 0.</returns>
	uint GetPlayerBySlot(uint slot);

	/// <summary>0x0068749C: applies a received pair of values to the player (thiscall, two arguments, ret 8).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void ApplyReceivedPair(uint player, uint first, uint second);

	/// <summary>0x0068CB54: checks a player command pair (thiscall, two arguments, ret 8).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <returns>Whether <c>eax</c> was non-zero.</returns>
	bool CheckCommandPair(uint player, uint first, uint second);

	/// <summary>0x006AC6F8: the sound id of the player's command (cdecl, one argument).</summary>
	/// <param name="player">The player object.</param>
	/// <returns>The sound id.</returns>
	uint GetCommandSound(uint player);

	/// <summary>0x006982B0: sets bit 0 of the flag dword and notifies with 1 (thiscall on the flag dword).</summary>
	/// <param name="flags">The flag dword address.</param>
	void RaiseFlagBlock(uint flags);

	/// <summary>0x006982D8: clears bit 0 of the flag dword, sets the next dword to -1 and notifies with 0 (thiscall on the flag dword).</summary>
	/// <param name="flags">The flag dword address.</param>
	void LowerFlagBlock(uint flags);
}
