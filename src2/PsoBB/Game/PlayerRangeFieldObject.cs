using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the player-range field object (vtable <c>0x00B303C0</c>): a model-archive-backed object that watches which of the
/// four players stand inside its radius, drives its phase machine from them and shows prompt and listing windows for the local player.
/// </summary>
public interface IPlayerRangeFieldHost : INativeObjectHost
{
	/// <summary>0x0064B38C: refreshes the object's debug fields before they are shown (thiscall).</summary>
	void RefreshDebugFields(uint instance);

	/// <summary>0x0061CDB0: a one-byte nullsub that shows a debug text (cdecl, two arguments).</summary>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x0061CDB0: the same nullsub called with a third argument, the value shown beside the text (cdecl, three arguments).</summary>
	void ShowDebugValue(uint id, uint text, uint value);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x0064A428: the second entry of the flag-state function at 0x0064A424, called with <c>eax</c> zero.</summary>
	void ApplyClearedFlagState();

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x0064CB44: releases the listing, prompt and text windows the object holds (thiscall).</summary>
	void ReleaseHeldObjects(uint instance);

	/// <summary>0x0066873C: the object's base destructor (thiscall).</summary>
	void DestroyRangeBase(uint instance);

	/// <summary>0x0066982C: the object's base constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructRangeBase(uint instance, uint first, uint second);

	/// <summary>0x007B4D98: adds the object to the field entity list (cdecl, one argument).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x00807AC0: the current area mode (cdecl); zero when none.</summary>
	uint GetAreaMode();

	/// <summary>0x004F7C84: whether the frame is suspended (cdecl); 1 skips the step.</summary>
	uint IsFrameSuspended();

	/// <summary>0x0068D5A8: the player in slot <paramref name="index"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint index);

	/// <summary>0x0078EA50: the squared distance on the ground plane between the two position vectors (cdecl, two arguments, float in st0).</summary>
	float GetDistanceSquared(uint first, uint second);

	/// <summary>0x006936B4: the player's name string (thiscall).</summary>
	uint GetPlayerName(uint player);

	/// <summary>0x00857FED: copies a wide string (cdecl, destination then source).</summary>
	void CopyWideString(uint destination, uint source);

	/// <summary>0x007127B0: releases a window object (thiscall).</summary>
	void ReleaseObject(uint window);

	/// <summary>0x0068BFA0: whether the player carries the range flag (thiscall); non-zero when it does.</summary>
	uint IsPlayerRangeFlagged(uint player);

	/// <summary>0x00688BC0: sets the range flag (0x1000) in the player's state word at +0x33C (thiscall).</summary>
	void SetPlayerRangeFlag(uint player);

	/// <summary>0x00688BAC: clears the range flag (0x1000) in the player's state word at +0x33C (thiscall).</summary>
	void ClearPlayerRangeFlag(uint player);

	/// <summary>0x0064C304: runs the object's phase-zero step (thiscall).</summary>
	void RunPhaseZeroStep(uint instance);

	/// <summary>0x0064CBB4: the local player when it stands inside the radius (thiscall, one argument, ret 4); zero otherwise.</summary>
	uint FindPlayerInRange(uint instance, uint radius);

	/// <summary>0x00816EEC: whether the announcement <paramref name="slot"/> has finished (cdecl, one argument); the low byte of <c>eax</c>.</summary>
	uint IsAnnouncementFinished(uint slot);

	/// <summary>0x0066B5E4: the session check of phase two (thiscall); non-zero skips the player search.</summary>
	uint GetSessionBlock(uint instance);

	/// <summary>0x00685514: notifies the player that its hold is released (thiscall).</summary>
	void NotifyPlayerReleased(uint player);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	void PlaySound(int sound, uint position, uint first, uint second);

	/// <summary>0x0073EC50: looks up a text by id (cdecl).</summary>
	uint LookupText(uint id);

	/// <summary>0x0079317C: the interface message for <paramref name="id"/> (cdecl).</summary>
	uint GetMessageText(uint id);

	/// <summary>0x00735708: creates a text control from a text with a record capacity (cdecl, two arguments).</summary>
	uint CreateTextControl(uint text, uint capacity);

	/// <summary>0x00735DB8: sets one record of the control (thiscall, four arguments, ret 0x10).</summary>
	void SetControlRecord(uint control, uint text, uint first, uint second, int third);

	/// <summary>0x0073608C: finishes the control's records (thiscall).</summary>
	void FinishControl(uint control);

	/// <summary>0x00736458: places the control's records (thiscall).</summary>
	void PlaceControl(uint control);

	/// <summary>0x00718048: clears the talking player id (cdecl, one argument).</summary>
	void ClearTalkPlayer(uint id);

	/// <summary>0x00717D48: closes the talk window (cdecl).</summary>
	void CloseTalk();

	/// <summary>0x00717ED8: hides the talk prompt of a player (cdecl, one argument).</summary>
	void HideTalkPrompt(uint id);

	/// <summary>0x00718078: sets the talking player id (cdecl, one argument).</summary>
	void SetTalkPlayer(uint id);

	/// <summary>0x00717D68: opens the talk window (cdecl).</summary>
	void OpenTalk();

	/// <summary>0x00717F08: shows the talk prompt of a player (cdecl, one argument).</summary>
	void ShowTalkPrompt(uint id);

	/// <summary>0x0073CD8C: creates the prompt window for a player on the object (cdecl, two arguments).</summary>
	uint CreatePromptWindow(uint instance, uint player);

	/// <summary>0x0073CE70: lays out the first prompt window (thiscall, three arguments, ret 0xC).</summary>
	void LayoutPromptWindow(uint window, uint message, uint text, uint width);

	/// <summary>0x0073D0B0: lays out the second prompt window (thiscall, three arguments, ret 0xC).</summary>
	void LayoutSecondPromptWindow(uint window, uint message, uint text, uint width);

	/// <summary>0x0073D148: shows the first prompt window's child (thiscall, one argument, ret 4).</summary>
	void ShowPromptChild(uint window, int value);

	/// <summary>0x0073D170: finishes the first prompt window (thiscall).</summary>
	void FinishPromptWindow(uint window);

	/// <summary>0x00714AB0: creates the listing window from a text at a screen position (cdecl, two arguments); the record holds two floats.</summary>
	uint CreateListingWindow(uint text, ReadOnlySpan<uint> position);

	/// <summary>0x00714D34: adds a name entry to the listing window (thiscall, two arguments, ret 8).</summary>
	void AddListingEntry(uint window, uint name, uint index);

	/// <summary>0x00714D7C: enables or disables a listing entry (thiscall, two arguments, ret 8).</summary>
	void SetListingEntryEnabled(uint window, uint enabled, uint index);

	/// <summary>0x00714DF8: colors a listing entry (thiscall, two arguments, ret 8).</summary>
	void SetListingEntryColor(uint window, uint color, uint index);

	/// <summary>0x00791748: a cdecl one-argument call made after the listing is refreshed.</summary>
	void PrepareListing(uint value);

	/// <summary>0x0064CC10: shows the prompt for the local player (thiscall, one argument, ret 4).</summary>
	void ShowRangePrompt(uint instance, uint player);

	/// <summary>0x0052CF54: whether the network session is active (cdecl); non-zero when it is.</summary>
	uint IsSessionActive();

	/// <summary>0x008003E0: broadcasts a six-byte record the object builds (thiscall, record in <c>ecx</c>).</summary>
	void SendRecord(ReadOnlySpan<byte> record);
}

/// <summary>
/// The player-range field object on vtable <c>0x00B303C0</c>: its tuning globals, archive, constructor, destructors, step and the five phase
/// handlers of its state machine (the requested phase at +0xE0, the current phase at +0xE2, the sub-state at +0xE4).
/// </summary>
public static class PlayerRangeFieldObject
{
	/// <summary>The vtable stored at +0.</summary>
	public const uint Vtable = 0x00B303C0;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C72FC;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The global holding the archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F514;

	/// <summary>The global holding the flag state cleared by <see cref="ResetFlagState"/>.</summary>
	public const uint FlagStateGlobal = 0x00A8F500;

	/// <summary>The first of the four tuning globals set by <see cref="InitializeTuningGlobals"/>.</summary>
	public const uint TuningGlobals = 0x00A8F504;

	/// <summary>The global receiving the object's id word.</summary>
	public const uint IdGlobal = 0x00A8F534;

	/// <summary>The global pointing at the player records table.</summary>
	public const uint PlayerTableGlobal = 0x00A8F434;

	/// <summary>The global holding the area the object belongs to; the constructor reads +4 from it.</summary>
	public const uint ParentGlobal = 0x009C731C;

	/// <summary>The index of the local player.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The area word players are compared against.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>Non-zero while a network session is up.</summary>
	public const uint SessionGlobal = 0x009C9558;

	/// <summary>The debug text table indexed by the object's kind at +0x8C.</summary>
	public const uint DebugTextTable = 0x009C72DC;

	private const uint EnterRadiusBonus = 0x009365AC;
	private const uint HoldStepGlobal = 0x009365A0;
	private const uint HoldSlackGlobal = 0x009365A8;
	private const uint UnsignedCorrection = 0x00936568;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static short ReadShort(INativeMemory memory, uint address) => unchecked((short)memory.ReadUInt16(address));

	private static bool Inside(double radiusSquared, float distance) => radiusSquared >= distance;

	/// <summary>The 0x0064B5E4 debug readout: refreshes the debug fields, then shows five fixed texts and the kind text of the object's +0x8C.</summary>
	[Original(0x0064B5E4)]
	public static void ShowDebugReadout(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RefreshDebugFields(instance);
		host.ShowDebugText(0x0013001C, 0x00936508);
		host.ShowDebugText(0x0013001D, 0x00936518);
		host.ShowDebugText(0x0013001E, 0x00936528);
		host.ShowDebugText(0x00130020, 0x00936538);
		host.ShowDebugText(0x00130021, 0x00936548);
		host.ShowDebugValue(0x00130022, 0x00936558, memory.ReadUInt32(DebugTextTable + memory.ReadUInt32(instance + 0x8C) * 4));
	}

	/// <summary>The 0x0064B65C initializer of the four tuning globals: 1.0, 8.0, 1.5 and 62500.0.</summary>
	[Original(0x0064B65C)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
		memory.WriteUInt32(TuningGlobals + 12, 0x47742400);
	}

	/// <summary>The 0x0064B688 archive creation: allocates the 0x440-byte archive, constructs it from <see cref="LoaderRecord"/> and stores it (or zero) in <see cref="ArchiveGlobal"/>.</summary>
	[Original(0x0064B688)]
	public static uint CreateArchive(INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 5, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>The 0x0064B70C flag reset: clears <see cref="FlagStateGlobal"/> and re-applies the cleared state.</summary>
	[Original(0x0064B70C)]
	public static void ResetFlagState(INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(FlagStateGlobal, 0);
		host.ApplyClearedFlagState();
	}

	/// <summary>The 0x0064B720 deleting destructor (thiscall, one argument, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	[Original(0x0064B720)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPlayerRangeFieldHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0064B744 destructor: stores the vtable, unregisters the entity, releases the held windows and runs the base destructor.</summary>
	[Original(0x0064B744)]
	public static void Destroy(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseHeldObjects(instance);
		host.DestroyRangeBase(instance);
	}

	/// <summary>
	/// The 0x0064B7AC constructor (thiscall, two arguments, ret 8): runs the base constructor, sets the radius to 19.0, picks the slot from the area mode
	/// and +0x88 (-1 outside 0..255), starts the phases at 4 for a valid slot and 0 otherwise, and releases a held child at +0xB4.
	/// </summary>
	[Original(0x0064B7AC)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructRangeBase(instance, first, second);
		uint source = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance + 0xC0, source);
		memory.WriteUInt32(instance + 0xAC, 0x41980000);
		memory.WriteUInt32(IdGlobal, source);
		memory.WriteUInt32(instance + 0xA4, 0);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0x1C8, 0);
		memory.WriteUInt32(instance + 0x1CC, 0);
		int slot;
		if (host.GetAreaMode() == 0)
			slot = -1;
		else
		{
			slot = unchecked((int)memory.ReadUInt32(instance + 0x88));
			if (slot < 0 || slot > 0xFF)
				slot = -1;
		}

		memory.WriteUInt32(instance + 0x1D0, unchecked((uint)slot));
		ushort phase = slot >= 0 ? (ushort)4 : (ushort)0;
		memory.WriteUInt16(instance + 0xE0, phase);
		memory.WriteUInt16(instance + 0xE2, phase);
		memory.WriteUInt16(instance + 0xE4, 0);
		memory.WriteUInt16(instance + 0xE6, 0);
		uint table = memory.ReadUInt32(PlayerTableGlobal);
		memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(memory.ReadUInt32(table + 0x42C) + 8));
		memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(memory.ReadUInt32(table + 0x430) + 0x2C));
		uint held = memory.ReadUInt32(instance + 0xB4);
		if (held != 0)
		{
			memory.WriteUInt16(held + 8, (ushort)(memory.ReadUInt16(held + 8) | 1));
			memory.WriteUInt32(instance + 0xB4, 0);
		}

		memory.WriteUInt32(instance + 0x1A8, 0);
		memory.WriteUInt32(instance + 0x1AC, 0);
		memory.WriteUInt32(instance + 0x1B0, 0);
		memory.WriteUInt32(instance + 0x1B4, 0);
		return instance;
	}

	/// <summary>
	/// The 0x0064B948 step (vtable slot 1): unless the frame is suspended, switches the phase when the requested one differs, collects the players
	/// (within the radius, name copies, in-area flag), recreates the listing when the count changes, updates the local player's range flag and
	/// advances the hold counter at +0xC8. The unrolled clear the original has for a negative count is unreachable and not ported.
	/// </summary>
	[Original(0x0064B948)]
	public static void Step(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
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
		double radius = ReadSingle(memory, instance + 0xAC);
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
				if (Inside(ReadSingle(memory, instance + 0xAC) * radius, distance))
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
			memory.WriteUInt16(unchecked(instance + (uint)(index * 0x30) + 0xE8), 0);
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
			if (Inside(reach * reach, distance))
			{
				if (host.IsPlayerRangeFlagged(local) != 0)
					host.SetPlayerRangeFlag(local);
			}
			else if (host.IsPlayerRangeFlagged(local) == 0)
				host.ClearPlayerRangeFlag(local);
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

	/// <summary>The 0x0064BBFC phase dispatcher: runs the handler of the current phase (+0xE2) 0 to 4; any other phase does nothing.</summary>
	[Original(0x0064BBFC)]
	public static void DispatchPhase(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		switch (ReadShort(memory, instance + 0xE2))
		{
			case 0:
				host.RunPhaseZeroStep(instance);
				break;
			case 1:
				StepPhaseOne(instance, memory, host);
				break;
			case 2:
				StepPhaseTwo(instance, memory, host);
				break;
			case 3:
				StepPhaseThree(instance, memory, host);
				break;
			case 4:
				StepPhaseFour(instance, memory, host);
				break;
		}
	}

	/// <summary>The 0x0064BC3C phase-four handler: starts the sub-state, then waits for the announcement of the slot at +0x1D0 to finish and requests phase 0.</summary>
	[Original(0x0064BC3C)]
	public static void StepPhaseFour(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short state = ReadShort(memory, instance + 0xE4);
		if (state == 0)
		{
			memory.WriteUInt32(instance + 0xD4, 0);
			memory.WriteUInt16(instance + 0xE4, 1);
		}
		else if (state == 1)
		{
			int slot = unchecked((int)memory.ReadUInt32(instance + 0x1D0));
			if (slot >= 0 && (host.IsAnnouncementFinished((ushort)slot) & 0xFF) == 1)
				memory.WriteUInt16(instance + 0xE0, 0);
		}
	}

	/// <summary>
	/// The 0x0064BC90 phase-three handler: while the local player is in range it creates the text control at +0xB0 and opens the talk window, otherwise
	/// it releases both; sub-state -1 releases them for good. Requests phase 0 once no player holds the object (+0x1C0).
	/// </summary>
	[Original(0x0064BC90)]
	public static void StepPhaseThree(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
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
				ReleaseControlAndTalk(instance, memory, host);
			else if (memory.ReadUInt32(instance + 0xB0) == 0)
			{
				uint control = host.CreateTextControl(host.LookupText(0x37), 7);
				memory.WriteUInt32(instance + 0xB0, control);
				if (control != 0)
				{
					uint message = host.GetMessageText(0x53);
					host.SetControlRecord(memory.ReadUInt32(instance + 0xB0), message, 0, 0, -1);
					uint flagged = memory.ReadUInt32(instance + 0xB0);
					memory.WriteUInt16(flagged + 0x84, (ushort)(memory.ReadUInt16(flagged + 0x84) | 0x40));
					host.FinishControl(memory.ReadUInt32(instance + 0xB0));
					host.PlaceControl(memory.ReadUInt32(instance + 0xB0));
				}

				uint local = memory.ReadUInt32(LocalPlayerGlobal);
				host.SetTalkPlayer(local);
				host.OpenTalk();
				host.ShowTalkPrompt(local);
			}

			if (memory.ReadUInt32(instance + 0x1C0) == 0)
				memory.WriteUInt16(instance + 0xE0, 0);
		}
		else if (state == -1)
			ReleaseControlAndTalk(instance, memory, host);
	}

	private static void ReleaseControlAndTalk(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		uint control = memory.ReadUInt32(instance + 0xB0);
		if (control != 0)
		{
			host.ReleaseObject(control);
			memory.WriteUInt32(instance + 0xB0, 0);
		}

		uint local = memory.ReadUInt32(LocalPlayerGlobal);
		host.ClearTalkPlayer(local);
		host.CloseTalk();
		host.HideTalkPrompt(local);
	}

	/// <summary>
	/// The 0x0064BDF0 phase-two handler: starts a 150-frame countdown, then while the session allows and the local player is in range it clears that
	/// player's hold, calls vtable slot 0x44 with the player and moves to sub-state 2; the countdown (or sub-state 2) hands over to phase 3.
	/// </summary>
	[Original(0x0064BDF0)]
	public static void StepPhaseTwo(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short state = ReadShort(memory, instance + 0xE4);
		if (state == 0)
		{
			ushort flags = memory.ReadUInt16(instance + 0xE6);
			memory.WriteUInt32(instance + 0x1E0, 0x96);
			memory.WriteUInt16(instance + 0xE4, 1);
			memory.WriteUInt16(instance + 0xE6, (ushort)(flags | 1));
			uint table = memory.ReadUInt32(PlayerTableGlobal);
			memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(memory.ReadUInt32(table + 0x42C) + 8));
			memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(memory.ReadUInt32(table + 0x430) + 0x2C));
		}
		else if (state == 1)
		{
			if (host.GetSessionBlock(instance) == 0)
			{
				uint player = host.FindPlayerInRange(instance, memory.ReadUInt32(instance + 0xAC));
				if (player != 0)
				{
					ClearPlayerHold(memory.ReadUInt32(LocalPlayerGlobal), memory, host);
					memory.WriteUInt32(instance + 0xC0, memory.ReadUInt32(IdGlobal));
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

	/// <summary>The 0x0064BEF4 hold release (cdecl-style, one argument, ret 4): notifies the player in the slot and clears bit 0x20000 of its flags at +0x30.</summary>
	[Original(0x0064BEF4)]
	public static void ClearPlayerHold(uint slot, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(slot);
		if (player == 0)
			return;
		host.NotifyPlayerReleased(player);
		memory.WriteUInt32(player + 0x30, memory.ReadUInt32(player + 0x30) & 0xFFFDFFFF);
	}

	/// <summary>
	/// The 0x0064BF20 phase-one handler: sub-state 0 plays sound 6 and sets the 300-frame countdown; sub-state 1 creates the prompt and listing
	/// windows when the local player is in range, refreshes the listing colors, then counts the countdown down and broadcasts the record when it ends
	/// or when every player stands in range; sub-state -1 releases the held windows.
	/// </summary>
	[Original(0x0064BF20)]
	public static void StepPhaseOne(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short state = ReadShort(memory, instance + 0xE4);
		if (state == 0)
		{
			memory.WriteUInt32(instance + 0x1C4, 0x12C);
			host.PlaySound(6, instance + 0x38, 0, 0);
			memory.WriteUInt16(instance + 0xE4, 1);
			uint table = memory.ReadUInt32(PlayerTableGlobal);
			memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(memory.ReadUInt32(table + 0x42C) + 8));
			memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(memory.ReadUInt32(table + 0x430) + 0x2C));
			return;
		}

		if (state == -1)
		{
			host.ReleaseHeldObjects(instance);
			return;
		}

		if (state != 1)
			return;
		if (host.FindPlayerInRange(instance, memory.ReadUInt32(instance + 0xAC)) != 0)
		{
			short phase = ReadShort(memory, instance + 0xE2);
			if (phase == 0)
			{
				if (memory.ReadUInt32(instance + 0x1CC) == 0)
					CreatePromptWindow(instance, 0x54, true, memory, host);
			}
			else if (phase == 1 && memory.ReadUInt32(instance + 0x1CC) == 0)
				CreatePromptWindow(instance, 0x55, false, memory, host);
			RefreshListing(instance, memory, host);
		}

		if (memory.ReadUInt32(SessionGlobal) == 0)
			return;
		memory.WriteUInt32(instance + 0x1C4, memory.ReadUInt32(instance + 0x1C4) - 1);
		if (host.IsSessionActive() == 0)
			return;
		if (unchecked((int)memory.ReadUInt32(instance + 0x1C4)) <= 0)
		{
			BroadcastRecord(instance, memory, host);
			return;
		}

		bool all = true;
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			if (memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(AreaGlobal))
			{
				all = false;
				continue;
			}

			float distance = host.GetDistanceSquared(player + 0x38, instance + 0x38);
			double radius = ReadSingle(memory, instance + 0xAC);
			if (!Inside(radius * radius, distance))
				all = false;
		}

		if (all)
			BroadcastRecord(instance, memory, host);
	}

	private static void CreatePromptWindow(uint instance, uint messageId, bool first, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		uint window = host.CreatePromptWindow(instance, memory.ReadUInt32(LocalPlayerGlobal));
		memory.WriteUInt32(instance + 0x1CC, window);
		if (window == 0)
			return;
		uint message = host.GetMessageText(messageId);
		uint text = host.LookupText(0x38);
		if (first)
		{
			host.LayoutPromptWindow(memory.ReadUInt32(instance + 0x1CC), message, text, 0x43B80000);
			host.ShowPromptChild(memory.ReadUInt32(instance + 0x1CC), 1);
			host.FinishPromptWindow(memory.ReadUInt32(instance + 0x1CC));
			uint local = memory.ReadUInt32(LocalPlayerGlobal);
			host.SetTalkPlayer(local);
			host.OpenTalk();
			host.ShowTalkPrompt(local);
		}
		else
			host.LayoutSecondPromptWindow(memory.ReadUInt32(instance + 0x1CC), message, text, 0x43B80000);
	}

	private static void RefreshListing(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		if (memory.ReadUInt32(instance + 0x1C8) == 0)
		{
			uint created = host.CreateListingWindow(host.LookupText(0x36), [0x43650000, 0x42D00000]);
			memory.WriteUInt32(instance + 0x1C8, created);
			if (created != 0)
			{
				memory.WriteUInt16(created + 0x84, (ushort)(memory.ReadUInt16(created + 0x84) | 0x40));
				uint listing = memory.ReadUInt32(instance + 0x1C8);
				memory.WriteUInt16(listing + 0x84, (ushort)(memory.ReadUInt16(listing + 0x84) | 0x80));
				if (unchecked((int)memory.ReadUInt32(instance + 0x1B8)) > 0)
				{
					uint entry = 0;
					do
					{
						host.AddListingEntry(memory.ReadUInt32(instance + 0x1C8), instance + 0xE8 + entry * 0x30, entry);
						entry++;
					}
					while (unchecked((int)entry) < unchecked((int)memory.ReadUInt32(instance + 0x1B8)));
				}
			}

			host.OpenTalk();
		}

		if (memory.ReadUInt32(instance + 0x1C8) != 0 && unchecked((int)memory.ReadUInt32(instance + 0x1B8)) > 0)
		{
			uint slot = 0;
			do
			{
				uint window = memory.ReadUInt32(instance + 0x1C8);
				uint inside = memory.ReadUInt32(instance + slot * 4 + 0x1A8);
				host.SetListingEntryEnabled(window, inside != 0 ? 1u : 0u, slot);
				uint color = 0xFFF0F0F0;
				if (ReadShort(memory, instance + 0xE2) == 1)
				{
					uint player = host.GetPlayer(slot);
					if (player != 0 && (memory.ReadUInt32(player + 0x33C) & 1) != 0)
						color = 0xFFFFFF00;
				}

				host.SetListingEntryColor(memory.ReadUInt32(instance + 0x1C8), color, slot);
				slot++;
			}
			while (unchecked((int)slot) < unchecked((int)memory.ReadUInt32(instance + 0x1B8)));
		}

		host.PrepareListing(0);
		if (memory.ReadUInt32(instance + 0x1D4) == 0)
		{
			host.ShowRangePrompt(instance, memory.ReadUInt32(LocalPlayerGlobal));
			memory.WriteUInt32(instance + 0x1D4, 1);
		}
	}

	private static void BroadcastRecord(uint instance, INativeMemory memory, IPlayerRangeFieldHost host)
	{
		ushort id = memory.ReadUInt16(instance + 0x1C);
		Span<byte> record =
		[
			0x6A,
			2,
			(byte)id,
			(byte)(id >> 8),
			2,
			0,
		];
		host.SendRecord(record);
		memory.WriteUInt16(instance + 0xE4, 2);
	}
}
