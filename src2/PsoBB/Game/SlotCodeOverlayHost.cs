using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the slot code overlay object (<see cref="SlotCodeOverlayObject"/>). The arrays the original builds on its own stack are passed as spans; the host fills them where a callee would.
/// </summary>
public interface ISlotCodeOverlayHost : INativeObjectHost
{
	/// <summary>0x0068D5A8: the player entity of the player slot <paramref name="index"/> (cdecl, one argument); zero when there is none.</summary>
	uint FindPlayer(uint index);

	/// <summary>0x007BA980: the team affiliation of an entity (thiscall); the low word is sign-extended in the result.</summary>
	int GetTeamAffiliation(uint entity);

	/// <summary>0x006A8354: the slot code of the 0x18-byte record at <paramref name="record"/> in native memory (thiscall); the word at +2 when it is in 0..5, otherwise -1 or 0.</summary>
	int ReadSlotCode(uint record);

	/// <summary>0x006A8354 on the record <paramref name="index"/> of a record array the original keeps on its stack (thiscall); see <see cref="ReadSlotCode(uint)"/>.</summary>
	int ReadSlotCode(ReadOnlySpan<byte> records, int index);

	/// <summary>0x00858736: the C runtime vector constructor over the local array (stdcall, five arguments, ret 0x14).</summary>
	void ConstructRecordArray(Span<byte> array, uint size, uint count, uint constructor, uint destructor);

	/// <summary>0x008586D6: the C runtime vector destructor over the local array (stdcall, four arguments, ret 0x10).</summary>
	void DestructRecordArray(Span<byte> array, uint size, uint count, uint destructor);

	/// <summary>0x007B4D18: the field entity with the 16-bit id <paramref name="id"/> (cdecl, one argument); zero when there is none.</summary>
	uint FindEntity(uint id);

	/// <summary>Calls the vtable slot 24 function <paramref name="function"/> of <paramref name="target"/>: a notice with the source entity, the kind, a float amount and three words (thiscall, ret 0x18); its float result is dropped.</summary>
	void SendEntityNotice(uint function, uint target, uint source, int kind, float amount, int first, int second, int third);

	/// <summary>0x00814EE4: when the flag word at 0x00A46C90 is nonzero, runs 0x00814888 with -0x1E (cdecl, no arguments).</summary>
	void RunEnabledSoundCommand();

	/// <summary>0x007181B8: runs the 0x007160C8 method on the HUD slot <paramref name="slot"/> (cdecl, one argument), when the slot is present.</summary>
	void RunHudSlotAction(uint slot);

	/// <summary>0x00814298: plays the sound <paramref name="soundId"/> at the 12-byte position at <paramref name="position"/> (cdecl, four arguments).</summary>
	void PlaySoundAt(int soundId, uint position, int offset, int flags);

	/// <summary>0x0067CE7C: resets the first marker block of globals (cdecl, no arguments).</summary>
	void ResetOverlayMarkers();

	/// <summary>0x0067D134: resets the second marker block of globals (cdecl, no arguments).</summary>
	void ResetOverlayMarkersAlternate();

	/// <summary>0x005BCEE4: sends the notice (<paramref name="slot"/>, <paramref name="code"/>, <paramref name="value"/>) through the object at 0x00A8D774 (cdecl, three arguments).</summary>
	void SendSlotNotice(uint slot, int code, int value);

	/// <summary>0x0069B6C0: the link record of the player record with the 16-bit id <paramref name="id"/> (cdecl, one argument); zero when there is none.</summary>
	uint FindSlotLinks(uint id);

	/// <summary>0x0069B5AC: applies the team affiliation <paramref name="team"/> to the marker at <paramref name="target"/> (cdecl, two arguments).</summary>
	void ApplyTeamAffiliation(int team, uint target);
}
