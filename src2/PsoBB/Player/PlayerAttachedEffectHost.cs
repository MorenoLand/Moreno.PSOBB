using System;

namespace PsoBB.Player;

/// <summary>The native callees of the player attached effect logic (<see cref="PlayerAttachedEffectNative"/>); every <c>player</c> is the player object address.</summary>
public interface IPlayerAttachedEffectHost
{
	/// <summary>0x00689B44: tells whether the forced lockout effect bit is set on the player (thiscall); non-zero when it is.</summary>
	uint HasForceLockoutEffect(uint player);

	/// <summary>0x00688E9C: tells whether the player is in a state that suppresses its effects (thiscall); non-zero when it is.</summary>
	uint IsEffectSuppressed(uint player);

	/// <summary>0x006A350C: applies the effect of the kind to the entity id on the effect manager (thiscall, two arguments: the id and the kind, ret 8).</summary>
	void ApplyEffect(uint manager, uint entityId, uint kind);

	/// <summary>0x006A354C: removes the effect of the kind from the entity id on the effect manager (thiscall, two arguments: the id and the kind, ret 8).</summary>
	void RemoveEffect(uint manager, uint entityId, uint kind);

	/// <summary>0x006A34F8: applies the effect of the kind at the position record (thiscall, two arguments: the record address and the kind, ret 8).</summary>
	void ApplyEffectAtPosition(uint manager, uint position, uint kind);

	/// <summary>0x006A35AC: applies the effect to the position record (thiscall, one argument, ret 4).</summary>
	void ApplyEffectToPosition(uint manager, uint position);

	/// <summary>0x006A3658: applies the second effect to the position record (thiscall, one argument, ret 4).</summary>
	void ApplySecondEffectToPosition(uint manager, uint position);

	/// <summary>0x006A39E8: applies the first kind of the effect state to the player (thiscall, one argument, ret 4).</summary>
	void ApplyEffectStateOne(uint manager, uint player);

	/// <summary>0x006A39FC: applies the second kind of the effect state to the player (thiscall, one argument, ret 4).</summary>
	void ApplyEffectStateTwo(uint manager, uint player);

	/// <summary>0x00697428: the effect mode of the mode block (thiscall, no arguments).</summary>
	uint GetEffectMode(uint modeBlock);

	/// <summary>0x00807ED0: the entry of the table at 0x0097EF60 for the current operation mode (cdecl, no arguments); zero when the table gives none.</summary>
	uint GetModeTableEntry();

	/// <summary>0x007AAA30: tests the value (a float bit pattern) against the player's range (thiscall, one argument, ret 4); zero when it is outside.</summary>
	uint IsValueInRange(uint player, uint value);

	/// <summary>0x007806DC: looks up the hit record near the position (cdecl, three arguments: the three-dword position, the area address and the kind); zero when there is none.</summary>
	uint FindHitRecord(ReadOnlySpan<uint> position, uint area, uint kind);
}
