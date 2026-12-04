using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the talk range field objects' destructors (vtable <c>0x00B354A0</c> and the destructor part of <c>0x00B35440</c>).</summary>
public interface ITalkRangePlainFieldHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x0066873C: the range object base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyRangeBase(uint instance);
}

/// <summary>The native callees of the talk range field object (vtable <c>0x00B35440</c>).</summary>
public interface ITalkRangeFieldHost : ITalkRangePlainFieldHost
{
	/// <summary>0x0066C2AC: releases the listing, prompt and text windows the object holds (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseHeldObjects(uint instance);

	/// <summary>0x004F7C84: whether the frame is suspended (cdecl); 1 skips the step.</summary>
	/// <returns>The value in <c>eax</c>.</returns>
	uint IsFrameSuspended();

	/// <summary>0x0068D5A8: the player in slot <paramref name="index"/>, or zero (cdecl, one argument).</summary>
	/// <param name="index">The slot.</param>
	/// <returns>The player.</returns>
	uint GetPlayer(uint index);

	/// <summary>0x0078EA50: the squared distance on the ground plane between the two position vectors (cdecl, two arguments, float in st0).</summary>
	/// <param name="first">The first vector.</param>
	/// <param name="second">The second vector.</param>
	/// <returns>The squared distance.</returns>
	float GetDistanceSquared(uint first, uint second);

	/// <summary>0x006936B4: the player's name string (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The name.</returns>
	uint GetPlayerName(uint player);

	/// <summary>0x00857FED: copies a wide string (cdecl, destination then source).</summary>
	/// <param name="destination">The destination.</param>
	/// <param name="source">The source.</param>
	void CopyWideString(uint destination, uint source);

	/// <summary>0x007127B0: releases a window object (thiscall).</summary>
	/// <param name="window">The window.</param>
	void ReleaseObject(uint window);

	/// <summary>0x0068BFA0: whether the player carries the range flag (thiscall); non-zero when it does.</summary>
	/// <param name="player">The player.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	uint IsPlayerRangeFlagged(uint player);

	/// <summary>0x00688BC0: sets the range flag (0x1000) in the player's state word at +0x33C (thiscall).</summary>
	/// <param name="player">The player.</param>
	void SetPlayerRangeFlag(uint player);

	/// <summary>0x00688BAC: clears the range flag (0x1000) in the player's state word at +0x33C (thiscall).</summary>
	/// <param name="player">The player.</param>
	void ClearPlayerRangeFlag(uint player);

	/// <summary>0x0066B9E0: runs the object's phase-zero handler (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RunPhaseZero(uint instance);

	/// <summary>0x0066B5F8: runs the object's phase-one handler (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RunPhaseOne(uint instance);

	/// <summary>0x0064BC3C: runs the phase-four handler of the sister object (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RunPhaseFour(uint instance);

	/// <summary>0x00689410: whether the player's target lock is suppressed (thiscall); non-zero when bit 0x100 of its status is set.</summary>
	/// <param name="player">The player.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	uint IsPlayerLockSuppressed(uint player);

	/// <summary>0x0064CBB4: the local player when it stands inside the radius (thiscall, one argument, ret 4); zero otherwise.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="radius">The radius (a float's bits).</param>
	/// <returns>The player, or zero.</returns>
	uint FindPlayerInRange(uint instance, uint radius);

	/// <summary>0x0064BEF4: releases the hold on the player in the slot (cdecl-style, one argument, ret 4).</summary>
	/// <param name="slot">The player slot.</param>
	void ClearPlayerHold(uint slot);

	/// <summary>0x0066B5E4: the session check of phase two (thiscall); non-zero skips the player search.</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	uint GetSessionBlock(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (or player) the function is called on.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0073EC50: looks up a text by id (cdecl).</summary>
	/// <param name="id">The text id.</param>
	/// <returns>The text.</returns>
	uint LookupText(uint id);

	/// <summary>0x0079317C: the interface message for <paramref name="id"/> (cdecl).</summary>
	/// <param name="id">The message id.</param>
	/// <returns>The message text.</returns>
	uint GetMessageText(uint id);

	/// <summary>0x00735708: creates a text control from a text with a record capacity (cdecl, two arguments).</summary>
	/// <param name="text">The text.</param>
	/// <param name="capacity">The capacity.</param>
	/// <returns>The control, or zero.</returns>
	uint CreateTextControl(uint text, uint capacity);

	/// <summary>0x00735DB8: sets one record of the control (thiscall, four arguments, ret 0x10).</summary>
	/// <param name="control">The control.</param>
	/// <param name="text">The text.</param>
	/// <param name="first">The first value.</param>
	/// <param name="second">The second value.</param>
	/// <param name="third">The third value.</param>
	void SetControlRecord(uint control, uint text, uint first, uint second, int third);

	/// <summary>0x0073608C: finishes the control's records (thiscall).</summary>
	/// <param name="control">The control.</param>
	void FinishControl(uint control);

	/// <summary>0x00736458: places the control's records (thiscall).</summary>
	/// <param name="control">The control.</param>
	void PlaceControl(uint control);

	/// <summary>0x0066C268: makes the player in the slot the talking player for the object (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="slot">The player slot.</param>
	void SelectTalkPlayer(uint instance, uint slot);

	/// <summary>0x00717D68: opens the talk window (cdecl).</summary>
	void OpenTalk();

	/// <summary>0x00717D48: closes the talk window (cdecl).</summary>
	void CloseTalk();

	/// <summary>0x00717F08: shows the talk prompt of a player (cdecl, one argument).</summary>
	/// <param name="id">The player slot.</param>
	void ShowTalkPrompt(uint id);

	/// <summary>0x00717ED8: hides the talk prompt of a player (cdecl, one argument).</summary>
	/// <param name="id">The player slot.</param>
	void HideTalkPrompt(uint id);

	/// <summary>0x00718048: clears the talking player id (cdecl, one argument).</summary>
	/// <param name="id">The player slot.</param>
	void ClearTalkPlayer(uint id);

	/// <summary>0x00688D54: tells the player that its talk was cleared (thiscall).</summary>
	/// <param name="player">The player.</param>
	void NotifyTalkCleared(uint player);
}

/// <summary>
/// The talk range field object on vtable <c>0x00B35440</c> (a sister of <see cref="PlayerRangeFieldObject"/>): its destructors, step and the phase dispatcher with the phase two and three handlers
/// (the requested phase at +0xE0, the current phase at +0xE2, the sub-state at +0xE4).
/// </summary>
public static class TalkRangeFieldObject
{
	/// <summary>The vtable stored by the destructor.</summary>
	public const uint Vtable = 0x00B35440;

	/// <summary>The index of the local player.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The area word players are compared against.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The dword the phase two start copies to +0xD4.</summary>
	public const uint PhaseTwoFirstGlobal = 0x00A8FD08;

	/// <summary>The dword the phase two start copies to +0xD8.</summary>
	public const uint PhaseTwoSecondGlobal = 0x00A8FD00;

	private const uint EnterRadiusBonus = 0x00939C20;
	private const uint HoldStepGlobal = 0x00939C14;
	private const uint HoldSlackGlobal = 0x00939C1C;
	private const uint UnsignedCorrection = 0x00939BC8;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static short ReadShort(INativeMemory memory, uint address) => unchecked((short)memory.ReadUInt16(address));

	/// <summary>The <c>0x0066ADDC</c> deleting destructor (thiscall, one argument, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066ADDC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The <c>0x0066AE00</c> destructor (one SEH frame): stores the vtable, unregisters the entity, releases the held windows and runs the base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066AE00)]
	public static void Destroy(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseHeldObjects(instance);
		host.DestroyRangeBase(instance);
	}

	/// <summary>
	/// The <c>0x0066AEEC</c> step (vtable slot 1): unless the frame is suspended, switches the phase when the requested one differs, collects the players (within the radius, name copies, in-area
	/// flag), recreates the listing when the count changes, updates the local player's range flag and advances the hold counter at +0xC8. Unused name slots are filled with the character 0x30.
	/// The unrolled clear the original has for a negative count is unreachable and not ported.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066AEEC)]
	public static void Step(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsFrameSuspended() == 1)
			return;
		if ((memory.ReadUInt16(instance + 0xE6) & 1) == 0)
		{
			short requested = ReadShort(memory, instance + 0xE0);
			if (requested != ReadShort(memory, instance + 0xE2))
			{
				if (ReadShort(memory, instance + 0xE4) != -1)
				{
					memory.WriteUInt16(instance + 0xE4, 0xFFFF);
					DispatchPhase(instance, memory, host);
					requested = ReadShort(memory, instance + 0xE0);
				}

				memory.WriteUInt16(instance + 0xE2, unchecked((ushort)requested));
				memory.WriteUInt16(instance + 0xE4, 0);
			}
		}

		uint previousCount = memory.ReadUInt32(instance + 0x1B8);
		memory.WriteUInt32(instance + 0x1B8, 0);
		memory.WriteUInt32(instance + 0x1BC, 0);
		memory.WriteUInt32(instance + 0x1C0, 0);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			uint area = memory.ReadUInt32(player + 0x3F0);
			if (area == memory.ReadUInt32(instance + 0xC0))
				memory.WriteUInt32(instance + 0x1C0, 1);
			uint inside = 0;
			if (area == memory.ReadUInt32(AreaGlobal))
			{
				float distance = host.GetDistanceSquared(player + 0x38, instance + 0x38);
				double radius = ReadSingle(memory, instance + 0xAC);
				if (radius * radius >= distance)
				{
					memory.WriteUInt32(instance + 0x1BC, memory.ReadUInt32(instance + 0x1BC) + 1);
					inside = 1;
				}
			}

			uint index = memory.ReadUInt32(instance + 0x1B8);
			memory.WriteUInt32(instance + index * 4 + 0x1A8, inside);
			uint name = host.GetPlayerName(player);
			host.CopyWideString(instance + index * 0x30 + 0xE8, name);
			memory.WriteUInt32(instance + 0x1B8, memory.ReadUInt32(instance + 0x1B8) + 1);
		}

		int count = unchecked((int)memory.ReadUInt32(instance + 0x1B8));
		for (int index = count; index < 4; index++)
			memory.WriteUInt16(unchecked(instance + (uint)(index * 0x30) + 0xE8), 0x30);
		if (previousCount != memory.ReadUInt32(instance + 0x1B8))
		{
			uint listing = memory.ReadUInt32(instance + 0x1C8);
			if (listing != 0)
			{
				host.ReleaseObject(listing);
				memory.WriteUInt32(instance + 0x1C8, 0);
			}
		}

		uint local = host.GetPlayer(memory.ReadUInt32(LocalPlayerGlobal));
		if (local != 0 && memory.ReadUInt32(local + 0x3F0) == memory.ReadUInt32(AreaGlobal))
		{
			float distance = host.GetDistanceSquared(local + 0x38, instance + 0x38);
			double reach = (double)ReadSingle(memory, EnterRadiusBonus) + ReadSingle(memory, instance + 0xAC);
			if (reach * reach >= distance)
			{
				if (host.IsPlayerRangeFlagged(local) != 0)
				{
					memory.WriteUInt32(instance + 0x1E4, 1);
					host.SetPlayerRangeFlag(local);
				}
			}
			else if (host.IsPlayerRangeFlagged(local) == 0 && memory.ReadUInt32(instance + 0x1E4) != 0)
			{
				memory.WriteUInt32(instance + 0x1E4, 0);
				host.ClearPlayerRangeFlag(local);
			}
		}

		DispatchPhase(instance, memory, host);
		uint motion = memory.ReadUInt32(instance + 0xD8);
		if (motion == 0)
			return;
		double sum = (double)ReadSingle(memory, HoldStepGlobal) + ReadSingle(memory, instance + 0xC8);
		WriteSingle(memory, instance + 0xC8, (float)sum);
		double limit = (double)ReadSingle(memory, HoldSlackGlobal) + sum;
		uint frames = memory.ReadUInt32(motion + 4);
		double total = (double)unchecked((int)frames) + ReadSingle(memory, UnsignedCorrection + (frames >> 31) * 4);
		if (total > limit)
			return;
		memory.WriteUInt32(instance + 0xC8, 0);
	}

	/// <summary>The <c>0x0066B1C4</c> phase dispatcher: updates the held windows' flags, then runs the handler of the current phase (+0xE2) 0 to 4; any other phase does nothing.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B1C4)]
	public static void DispatchPhase(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		UpdateHeldWindowFlags(instance, memory, host);
		switch (ReadShort(memory, instance + 0xE2))
		{
			case 0:
				host.RunPhaseZero(instance);
				break;
			case 1:
				host.RunPhaseOne(instance);
				break;
			case 2:
				StepPhaseTwo(instance, memory, host);
				break;
			case 3:
				StepPhaseThree(instance, memory, host);
				break;
			case 4:
				host.RunPhaseFour(instance);
				break;
		}
	}

	/// <summary>
	/// The <c>0x0066B21C</c> held window flags: when the local player exists, its vtable function at +0x8C returns zero and its target lock is not suppressed, or when there is no local player, bits 4 and
	/// 0x10 of the flag words at +8 of the three held windows (+0x1CC, +0xB0, +0x1C8) are cleared; otherwise they are set. A window that is not held is skipped.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B21C)]
	public static void UpdateHeldWindowFlags(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt32(LocalPlayerGlobal));
		bool clear = true;
		if (player != 0)
		{
			uint function = memory.ReadUInt32(memory.ReadUInt32(player) + 0x8C);
			bool allowed = host.CallVirtual(player, function, []) == 0;
			clear = host.IsPlayerLockSuppressed(player) == 0 && allowed;
		}

		foreach (uint offset in (ReadOnlySpan<uint>)[0x1CC, 0xB0, 0x1C8])
		{
			uint window = memory.ReadUInt32(instance + offset);
			if (window == 0)
				continue;
			ushort flags = memory.ReadUInt16(window + 8);
			memory.WriteUInt16(window + 8, clear ? (ushort)(flags & 0xFFEB) : (ushort)(flags | 0x14));
		}
	}

	/// <summary>
	/// The <c>0x0066B370</c> phase-three handler: sub-state 0 clears +0xD4 and starts sub-state 1; sub-state 1 creates the text control at +0xB0 and opens the talk window while the local player is in
	/// range, otherwise it releases both, then requests phase 0 once no player holds the object (+0x1C0); sub-state -1 releases them for good.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B370)]
	public static void StepPhaseThree(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short state = ReadShort(memory, instance + 0xE4);
		if (state == 0)
		{
			memory.WriteUInt32(instance + 0xD4, 0);
			memory.WriteUInt16(instance + 0xE4, 1);
			return;
		}

		if (state == 1)
		{
			if (host.FindPlayerInRange(instance, memory.ReadUInt32(instance + 0xAC)) == 0)
			{
				ReleaseTalk(instance, memory, host);
			}
			else if (memory.ReadUInt32(instance + 0xB0) == 0)
			{
				uint control = host.CreateTextControl(host.LookupText(0x37), 7);
				memory.WriteUInt32(instance + 0xB0, control);
				if (control != 0)
				{
					host.SetControlRecord(control, host.GetMessageText(0x53), 0, 0, -1);
					memory.WriteUInt16(control + 0x84, (ushort)(memory.ReadUInt16(control + 0x84) | 0x40));
					host.FinishControl(control);
					host.PlaceControl(control);
				}

				host.SelectTalkPlayer(instance, memory.ReadUInt16(LocalPlayerGlobal));
				host.OpenTalk();
				host.ShowTalkPrompt(memory.ReadUInt32(LocalPlayerGlobal));
			}

			if (memory.ReadUInt32(instance + 0x1C0) == 0)
				memory.WriteUInt16(instance + 0xE0, 0);
			return;
		}

		if (state == -1)
			ReleaseTalk(instance, memory, host);
	}

	private static void ReleaseTalk(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		uint control = memory.ReadUInt32(instance + 0xB0);
		if (control != 0)
		{
			host.ReleaseObject(control);
			memory.WriteUInt32(instance + 0xB0, 0);
		}

		ReleaseTalkPlayer(memory.ReadUInt16(LocalPlayerGlobal), memory, host);
		host.CloseTalk();
		host.HideTalkPrompt(memory.ReadUInt32(LocalPlayerGlobal));
	}

	/// <summary>The <c>0x0066B4D8</c> talk release (ret 4): clears the talking player id of the slot (a word) and tells the player in the slot, when there is one, that its talk was cleared (the caller's <c>ecx</c> is not used).</summary>
	/// <param name="slot">The player slot (a word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B4D8)]
	public static void ReleaseTalkPlayer(uint slot, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		slot &= 0xFFFF;
		host.ClearTalkPlayer(slot);
		uint player = host.GetPlayer(slot);
		if (player != 0)
			host.NotifyTalkCleared(player);
	}

	/// <summary>
	/// The <c>0x0066B4FC</c> phase-two handler: sub-state 0 starts a 150-frame countdown and copies the two globals to +0xD4 and +0xD8; sub-state 1, while the session allows and the local player is in
	/// range, clears that player's hold and calls vtable slot 0x44 with it, then counts down and moves to sub-state 2; sub-state 2 requests phase 3.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B4FC)]
	public static void StepPhaseTwo(uint instance, INativeMemory memory, ITalkRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short state = ReadShort(memory, instance + 0xE4);
		if (state == 0)
		{
			uint first = memory.ReadUInt32(PhaseTwoFirstGlobal);
			ushort flags = memory.ReadUInt16(instance + 0xE6);
			memory.WriteUInt32(instance + 0x1E0, 0x96);
			memory.WriteUInt16(instance + 0xE4, 1);
			uint second = memory.ReadUInt32(PhaseTwoSecondGlobal);
			memory.WriteUInt16(instance + 0xE6, (ushort)(flags | 1));
			memory.WriteUInt32(instance + 0xD4, first);
			memory.WriteUInt32(instance + 0xD8, second);
		}
		else if (state == 1)
		{
			if (host.GetSessionBlock(instance) == 0)
			{
				uint player = host.FindPlayerInRange(instance, memory.ReadUInt32(instance + 0xAC));
				if (player != 0)
				{
					host.ClearPlayerHold(memory.ReadUInt32(LocalPlayerGlobal));
					uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x44);
					host.CallVirtual(instance, function, [player]);
					memory.WriteUInt16(instance + 0xE4, 2);
				}
			}

			int remaining = unchecked((int)memory.ReadUInt32(instance + 0x1E0)) - 1;
			memory.WriteUInt32(instance + 0x1E0, unchecked((uint)remaining));
			if (remaining <= 0)
				memory.WriteUInt16(instance + 0xE4, 2);
		}
		else if (state == 2)
		{
			memory.WriteUInt16(instance + 0xE6, (ushort)(memory.ReadUInt16(instance + 0xE6) & 0xFFFE));
			memory.WriteUInt16(instance + 0xE0, 3);
		}
	}
}

/// <summary>The talk range field object on vtable <c>0x00B354A0</c>, a sister of <see cref="TalkRangeFieldObject"/> that holds no windows: its destructors.</summary>
public static class TalkRangePlainFieldObject
{
	/// <summary>The vtable stored by the destructor.</summary>
	public const uint Vtable = 0x00B354A0;

	/// <summary>The <c>0x0066AE68</c> deleting destructor (thiscall, one argument, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066AE68)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ITalkRangePlainFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The <c>0x0066AE8C</c> destructor (one SEH frame): stores the vtable, unregisters the entity and runs the base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066AE8C)]
	public static void Destroy(uint instance, INativeMemory memory, ITalkRangePlainFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.DestroyRangeBase(instance);
	}
}
