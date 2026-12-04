using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>
/// The native callees of the player's palette input dispatch (<c>0x0068A40C</c>): the input bank at +0x628, the action palette slots, the action
/// precondition checks and the palette action starters.
/// </summary>
public interface IPlayerPaletteInputDispatchHost
{
	/// <summary>0x006A7C24 (thiscall on the input bank, one argument, ret 4): tests the input bank against a key mask or key code.</summary>
	bool TestInputBank(uint bank, uint key);

	/// <summary>0x006A7CEC (thiscall on the input bank, one argument, ret 4): returns the first key mask of the player id.</summary>
	uint GetFirstInputKey(uint bank, uint playerId);

	/// <summary>0x006A7CC4 (thiscall on the input bank, one argument, ret 4): returns the second key mask of the player id.</summary>
	uint GetSecondInputKey(uint bank, uint playerId);

	/// <summary>0x006A7C8C (thiscall on the input bank): returns the held-input strength in st0.</summary>
	float GetInputStrength(uint bank);

	/// <summary>0x006A7CAC (thiscall on the input bank): returns the held-input angle.</summary>
	uint GetInputAngle(uint bank);

	/// <summary>0x0068C160 (thiscall): tests whether the player has an attached target record.</summary>
	bool HasAttachedTargetRecord(uint instance);

	/// <summary>0x007B4D18 (cdecl, one argument): looks up the field entity registered under an id.</summary>
	uint FindFieldEntity(uint id);

	/// <summary>0x0068C190 (thiscall, two arguments, ret 8): validates the player's touch dispatch against a mode flag and an entity.</summary>
	bool ValidateTouchDispatch(uint instance, uint mode, uint entity);

	/// <summary>0x0071825C (cdecl, two arguments): records that the player id used the numbered input path.</summary>
	void RecordInputPath(uint playerId, uint path);

	/// <summary>0x006A9F60 (cdecl, one argument): tests a player id for a pending queued action.</summary>
	bool IsPlayerQueueActive(uint playerId);

	/// <summary>0x0068C10D (register argument <c>eax</c> = player id): tests whether the player id may run the queued action.</summary>
	bool CanRunQueuedAction(uint playerId);

	/// <summary>0x006AA040 (cdecl, one argument): runs the queued action of a player id.</summary>
	void RunQueuedAction(uint playerId);

	/// <summary>0x0068AA04 (thiscall, one argument, ret 4): returns the category value of the numbered palette slot.</summary>
	uint GetPaletteSlotCategory(uint instance, uint slot);

	/// <summary>0x0068AA6C (thiscall, one argument, ret 4): returns the sub-action value of the numbered palette slot.</summary>
	uint GetPaletteSlotSubAction(uint instance, uint slot);

	/// <summary>0x0068AA8C (thiscall): tests whether the target lock bank is attached and active.</summary>
	bool HasUnlockedTargetLockBank(uint instance);

	/// <summary>0x0068AADC (thiscall, one argument, ret 4): uses the hotbar item of the given index.</summary>
	bool UseHotbarItem(uint instance, int index);

	/// <summary>0x0069A8C0 (thiscall, one argument, ret 4): validates an item palette action.</summary>
	bool CanUsePaletteItem(uint instance, int value);

	/// <summary>0x0069A088 (thiscall, one argument, ret 4): validates a technique palette action.</summary>
	bool CanUsePaletteTechnique(uint instance, int value);

	/// <summary>0x006994D4 (thiscall, one argument, ret 4): validates an attack palette action.</summary>
	bool CanExecutePaletteAction(uint instance, int value);

	/// <summary>0x00698A08 (thiscall, two arguments, ret 8): switches the player action to <paramref name="action"/> with the given parameter.</summary>
	void StartPlayerAction(uint instance, uint action, uint parameter);

	/// <summary>0x0068C038 (thiscall, one argument, ret 4): converts an input angle to the player's action heading.</summary>
	uint ConvertInputAngle(uint instance, uint angle);

	/// <summary>0x007C00C4 (no arguments): first blocking state test.</summary>
	bool IsFirstBlockingStateActive();

	/// <summary>0x007C00D0 (no arguments): second blocking state test.</summary>
	bool IsSecondBlockingStateActive();

	/// <summary>0x007C00DC (no arguments): third blocking state test.</summary>
	bool IsThirdBlockingStateActive();

	/// <summary>0x00791B48 (no arguments): returns the hotkey state object that <see cref="TestHotkeyDown"/> queries.</summary>
	uint GetHotkeyState();

	/// <summary>0x0078FD68 (thiscall on the hotkey state, one argument, ret 4): tests whether the hotkey code (one byte) is down.</summary>
	bool TestHotkeyDown(uint hotkeyState, uint key);
}

/// <summary>The player palette input dispatch: starts the action bound to whichever palette input fired.</summary>
public static class PlayerPaletteInputDispatch
{
	/// <summary>The offset of the input bank inside the player (<c>+0x628</c>).</summary>
	public const uint InputBankOffset = 0x628;

	/// <summary>The dword global (<c>0x00A0F674</c>) whose key the first input test uses.</summary>
	public const uint PrimaryInputKeyGlobal = 0x00A0F674;

	/// <summary>The float global (<c>0x0093C754</c>) that the held-input strength is compared with.</summary>
	public const uint InputStrengthThresholdGlobal = 0x0093C754;

	/// <summary>The first hotkey code scanned by the fallback loop, which pairs hotkeys <c>0x23..0x2C</c> with palette slots 4..13.</summary>
	public const int FirstHotkey = 0x23;

	/// <summary>The last hotkey code scanned by the fallback loop.</summary>
	public const int LastHotkey = 0x2C;

	/// <summary>
	/// The <c>0x0068A40C</c> dispatch (thiscall): starts the touch dispatch, palette slot 2, palette slot 3 or, when no input bank test fires and no blocking state is
	/// active, the first of palette slots 4 to 13 whose hotkey is down. Returns one when an action was started and zero otherwise.
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>One when an action was started, otherwise zero.</returns>
	[Original(0x0068A40C)]
	public static uint Dispatch(uint instance, INativeMemory memory, IPlayerPaletteInputDispatchHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint bank = instance + InputBankOffset;
		if (host.TestInputBank(bank, memory.ReadUInt32(PrimaryInputKeyGlobal)))
		{
			if ((memory.ReadUInt32(instance + 0x350) & 2) != 0)
				return 0;
			uint entity, mode;
			if (!host.HasAttachedTargetRecord(instance))
			{
				entity = 0;
				mode = 1;
			}
			else
			{
				entity = host.FindFieldEntity(memory.ReadUInt16(memory.ReadUInt32(instance + 0x45C) + 0x108C));
				mode = 0;
			}

			if (!host.ValidateTouchDispatch(instance, mode, entity))
				return 0;
			host.RecordInputPath(memory.ReadUInt16(instance + 0x1C), 1);
			return 1;
		}

		if (host.TestInputBank(bank, host.GetFirstInputKey(bank, memory.ReadUInt16(instance + 0x1C))))
		{
			if ((memory.ReadUInt32(instance + 0x350) & 4) != 0)
				return 0;
			if (host.IsPlayerQueueActive(memory.ReadUInt16(instance + 0x1C)) && memory.ReadUInt32(instance + 0x538) == 0)
			{
				if (host.CanRunQueuedAction(memory.ReadUInt16(instance + 0x1C)))
					host.RunQueuedAction(memory.ReadUInt16(instance + 0x1C));
				return 0;
			}

			return StartSlot(instance, 2, memory, host) ? 1u : 0u;
		}

		if (host.TestInputBank(bank, host.GetSecondInputKey(bank, memory.ReadUInt16(instance + 0x1C))))
		{
			if ((memory.ReadUInt32(instance + 0x350) & 8) != 0)
				return 0;
			return StartSlot(instance, 3, memory, host) ? 1u : 0u;
		}

		if (host.IsFirstBlockingStateActive() || host.IsSecondBlockingStateActive() || host.IsThirdBlockingStateActive())
			return 0;

		uint slot = 4;
		for (int hotkey = FirstHotkey; hotkey <= LastHotkey; hotkey++, slot++)
		{
			if (!host.TestHotkeyDown(host.GetHotkeyState(), (uint)hotkey & 0xFF))
				continue;
			if ((memory.ReadUInt32(instance + 0x350) & (1u << (int)(slot & 31))) != 0)
				continue;
			if (ActivateSlot(instance, slot, memory, host))
				return 1;
		}

		return 0;
	}

	private static bool StartSlot(uint instance, uint slot, INativeMemory memory, IPlayerPaletteInputDispatchHost host)
	{
		if (!ActivateSlot(instance, slot, memory, host))
			return false;
		host.RecordInputPath(memory.ReadUInt16(instance + 0x1C), slot);
		return true;
	}

	/// <summary>Reads palette slot <paramref name="slot"/>, stores its category and sub-action bytes at +0x354/+0x355 and starts the matching action; returns whether one started.</summary>
	private static bool ActivateSlot(uint instance, uint slot, INativeMemory memory, IPlayerPaletteInputDispatchHost host)
	{
		uint bank = instance + InputBankOffset;
		int category = (short)host.GetPaletteSlotCategory(instance, slot);
		int value = (short)host.GetPaletteSlotSubAction(instance, slot);
		memory.WriteByte(instance + 0x354, (byte)category);
		memory.WriteByte(instance + 0x355, (byte)value);
		switch (category)
		{
			case 2:
				memory.WriteUInt16(instance + 0x8A4, (ushort)value);
				if (!host.CanExecutePaletteAction(instance, value))
					return false;
				if (host.GetInputStrength(bank) >= BitConverter.UInt32BitsToSingle(memory.ReadUInt32(InputStrengthThresholdGlobal)))
					memory.WriteUInt32(instance + 0x60, host.ConvertInputAngle(instance, host.GetInputAngle(bank)));
				host.StartPlayerAction(instance, 5, 5);
				return true;
			case 3:
				if (!host.CanUsePaletteTechnique(instance, value))
					return false;
				memory.WriteUInt16(instance + 0x464, (ushort)value);
				host.StartPlayerAction(instance, 8, 5);
				return true;
			case 4:
				return host.HasUnlockedTargetLockBank(instance) && host.UseHotbarItem(instance, value);
			case 5:
				if (!host.CanUsePaletteItem(instance, value))
					return false;
				memory.WriteUInt16(instance + 0x4E6, (ushort)value);
				host.StartPlayerAction(instance, 9, 5);
				return true;
			case 6:
				if (host.CanRunQueuedAction(memory.ReadUInt16(instance + 0x1C)))
					host.RunQueuedAction(memory.ReadUInt16(instance + 0x1C));
				return false;
			default:
				return false;
		}
	}
}
