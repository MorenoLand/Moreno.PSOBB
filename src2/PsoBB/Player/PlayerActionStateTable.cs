namespace PsoBB.Player;

/// <summary>
/// Represents one per-player slot entry in the original 8-byte flag/parameter table at <c>0x00A94800</c>.
/// </summary>
public struct PlayerActionStateEntry
{
	/// <summary>Bit flags stored at offset +0 (<c>0x00A94800</c>).</summary>
	[OriginalGlobal(0x00A94800)]
	public uint Flags;

	/// <summary>Associated 32-bit parameter stored at offset +4 (<c>0x00A94804</c>).</summary>
	[OriginalGlobal(0x00A94804)]
	public int Parameter;
}

/// <summary>
/// Manages per-player standing-action state flags and parameter values in <c>0x00A94800</c>.
/// </summary>
public static class PlayerActionStateTable
{
	/// <summary>Gets the per-player flag/parameter entries indexed by player slot.</summary>
	public static PlayerActionStateEntry[] Entries { get; } = new PlayerActionStateEntry[PlayerCharacter.MaximumSlots];

	/// <summary>
	/// Clears all per-player flag and parameter entries.
	/// </summary>
	public static void Reset() => Array.Clear(Entries);

	/// <summary>
	/// Returns whether the specified player slot is occupied and in action state <c>1</c>.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	/// <returns><see langword="true"/> when the player exists and <c>ActionId == 1</c>.</returns>
	[Original(0x006A9F11)]
	public static bool IsStandingActionReady(ushort slot) => PlayerCharacter.GetSlot(slot) is { ActionId: 1 };

	/// <summary>
	/// Sets bit 0 of the player's action flags when ready.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	[Original(0x006A9EE0)]
	public static void SetPendingFlag(ushort slot)
	{
		if (IsStandingActionReady(slot))
			Entries[slot].Flags |= 1u;
	}

	/// <summary>
	/// Clears bits 0 and 1 of the player's action flags when ready.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	[Original(0x006A9F34)]
	public static void ClearAllFlags(ushort slot)
	{
		if (IsStandingActionReady(slot))
			Entries[slot].Flags &= ~3u;
	}

	/// <summary>
	/// Returns whether the player is ready and has bit 0 set.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	/// <returns><see langword="true"/> when bit 0 is set on a ready slot.</returns>
	[Original(0x006A9F60)]
	public static bool HasPendingFlag(ushort slot) =>
		IsStandingActionReady(slot) && (Entries[slot].Flags & 1u) != 0;

	/// <summary>
	/// Sets bits 0 and 1 of the player's action flags when ready.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	[Original(0x006A9F90)]
	public static void SetActiveFlags(ushort slot)
	{
		if (IsStandingActionReady(slot))
			Entries[slot].Flags |= 3u;
	}

	/// <summary>
	/// Clears bit 1 of the player's action flags when ready.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	[Original(0x006A9FBC)]
	public static void ClearConfirmedFlag(ushort slot)
	{
		if (IsStandingActionReady(slot))
			Entries[slot].Flags &= ~2u;
	}

	/// <summary>
	/// Returns whether the player is ready and has both bits 0 and 1 set.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	/// <returns><see langword="true"/> when both bits 0 and 1 are set on a ready slot.</returns>
	[Original(0x006A9FE8)]
	public static bool HasBothFlags(ushort slot) =>
		IsStandingActionReady(slot) && (Entries[slot].Flags & 3u) == 3u;

	/// <summary>
	/// Stores the 32-bit action parameter for the player slot when ready.
	/// </summary>
	/// <param name="slot">The player slot index.</param>
	/// <param name="value">The parameter value to record.</param>
	[Original(0x006AA01C)]
	public static void SetParameter(ushort slot, int value)
	{
		if (IsStandingActionReady(slot))
			Entries[slot].Parameter = value;
	}
}
