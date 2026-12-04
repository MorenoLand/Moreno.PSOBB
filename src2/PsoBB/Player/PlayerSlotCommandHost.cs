using System;

namespace PsoBB.Player;

/// <summary>The native callees of the player slot command logic (<see cref="PlayerSlotCommandNative"/>); every <c>player</c> is the player object address.</summary>
public interface IPlayerSlotCommandHost
{
	/// <summary>0x00689410: reads the target-lock suppression bit of the player (thiscall); non-zero when suppressed.</summary>
	uint IsTargetLockSuppressed(uint player);

	/// <summary>0x0068AABC: tells whether the player has an unlocked target-lock bank (thiscall); zero when it has none.</summary>
	uint HasUnlockedTargetLockBank(uint player);

	/// <summary>0x00807D60: tells whether the current operation mode is not one of the blocked modes (cdecl, no arguments); zero when blocked.</summary>
	uint IsOperationModeAllowed();

	/// <summary>0x008587A5: the C runtime random number (cdecl, no arguments).</summary>
	int NextRandom();

	/// <summary>0x0068A3FC: tells whether the action mode of the player permits palette execution (thiscall); zero when it does not.</summary>
	uint CanUseActionMode(uint player);

	/// <summary>0x0068D5AC: the object of the slot id passed in <c>eax</c> (register argument, only the id is read); zero for an id outside 0..11.</summary>
	uint GetSlotObject(uint slotId);

	/// <summary>0x006A9F0C: tells whether the slot id is a valid slot (cdecl, one argument); zero when it is not.</summary>
	uint IsSlotIdValid(uint slotId);

	/// <summary>0x006A9FE8: tells whether the slot table row of the id has both low flags set (cdecl, one argument); zero when it does not.</summary>
	uint IsSlotIdReady(uint slotId);

	/// <summary>0x0068AA24: the active action palette bank of the player (thiscall).</summary>
	uint GetActivePaletteBank(uint player);

	/// <summary>0x0068AA04: the category of the active palette slot (thiscall, one argument, ret 4); only the low word is used.</summary>
	uint GetPaletteSlotCategory(uint player, uint slot);

	/// <summary>0x0068AA6C: the sub action of the active palette slot (thiscall, one argument, ret 4); only the low word is used.</summary>
	uint GetPaletteSlotSubAction(uint player, uint slot);

	/// <summary>0x00698A08: starts the player action of the given kind and step (thiscall, two arguments, ret 8).</summary>
	void StartAction(uint player, uint kind, uint step);

	/// <summary>0x006994D4: tries to select the palette technique (thiscall, one argument, ret 4); zero when it fails.</summary>
	uint TrySelectTechnique(uint player, uint subAction);

	/// <summary>0x0069A088: tries to select the palette weapon action (thiscall, one argument, ret 4); zero when it fails.</summary>
	uint TrySelectWeaponAction(uint player, uint subAction);

	/// <summary>0x0069A8C0: tries to select the palette item action (thiscall, one argument, ret 4); zero when it fails.</summary>
	uint TrySelectItemAction(uint player, uint subAction);

	/// <summary>0x0068AADC: uses the hotbar item (thiscall, one argument, ret 4); zero when it fails.</summary>
	uint UseHotbarItem(uint player, uint subAction);

	/// <summary>0x006A7C8C: the charge value of the charge object (thiscall, no arguments); returned in st0.</summary>
	float GetChargeValue(uint chargeObject);

	/// <summary>0x006A7CAC: the charge step of the charge object (thiscall, no arguments).</summary>
	uint GetChargeStep(uint chargeObject);

	/// <summary>0x006AA040: activates the slot id (cdecl, one argument).</summary>
	void ActivateSlot(uint slotId);

	/// <summary>Calls the function read from a vtable slot with the object in <c>ecx</c> and the arguments in call order (thiscall; the callee pops the arguments).</summary>
	void CallVirtual(uint function, uint instance, ReadOnlySpan<uint> arguments);

	/// <summary>0x007732B8: the float of the two stack arguments (stdcall, ret 8); returned in st0.</summary>
	float GetArgumentFloat(uint first, uint second);

	/// <summary>0x006AC778: the record of the player (cdecl, one argument); the dword at +0x10 is the first argument of the virtual slot 0x10C call.</summary>
	uint GetPlayerRecord(uint player);

	/// <summary>0x006AC420: the first float of the player (cdecl, one argument); returned in st0.</summary>
	float GetFirstFloat(uint player);

	/// <summary>0x006AC434: the second float of the player (cdecl, one argument); returned in st0.</summary>
	float GetSecondFloat(uint player);

	/// <summary>0x00770DA4: applies three zero words and two floats to the player (thiscall, five arguments, ret 0x14).</summary>
	void ApplyFloatPair(uint player, uint first, uint second, uint third, float firstFloat, float secondFloat);

	/// <summary>0x00775270: thiscall, no arguments.</summary>
	void RefreshPlayerPrimary(uint player);

	/// <summary>0x007776F8: thiscall, no arguments.</summary>
	void RefreshPlayerSecondary(uint player);

	/// <summary>0x0067E408: cdecl, no arguments; non-zero blocks the player check.</summary>
	uint IsPlayerCheckBlocked();

	/// <summary>0x0077A23C: thiscall, no arguments; its result is the result of the caller.</summary>
	uint RunPlayerCheck(uint player);

	/// <summary>0x007A31BC: tests the palette bank entry against the category byte and the sub action byte (thiscall, two arguments, ret 8); zero when it does not match.</summary>
	uint MatchBankEntry(uint entry, uint category, uint subAction);

	/// <summary>0x006A979C: looks up the eight-byte record copied to the stack (thiscall with the record address in <c>ecx</c>); zero when it is not found.</summary>
	uint LookUpRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006ACFBC: stores the byte in the object (thiscall, one argument).</summary>
	void StoreSlotByte(uint slotObject, uint value);

	/// <summary>0x006AC458: the limit row of the player (cdecl, one argument): seven signed words.</summary>
	uint GetStatLimits(uint player);

	/// <summary>0x0069792C: the entry of the given kind of the table object (thiscall, one argument, ret 4); zero when there is none.</summary>
	uint GetTableEntry(uint table, uint kind);

	/// <summary>Calls the virtual slot 0x10C with the id and the address of a twelve-byte record it fills (thiscall, two arguments, ret 8).</summary>
	void FillRecord(uint function, uint instance, uint id, Span<uint> record);

	/// <summary>0x005030BC: consumes the twelve-byte record (cdecl, one argument: the record address).</summary>
	void ConsumeRecord(ReadOnlySpan<uint> record);

	/// <summary>0x006893F0: the palette bank of the given kind of the player (thiscall, one argument, ret 4).</summary>
	uint GetPaletteBankByKind(uint player, uint kind);

	/// <summary>0x00689428: thiscall, no arguments; non-zero when it holds.</summary>
	uint IsPaletteOverrideOn(uint player);
}
