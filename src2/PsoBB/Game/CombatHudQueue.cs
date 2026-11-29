namespace PsoBB.Game;

/// <summary>
/// Compact 36-byte HUD combat queue record (<c>0x0077A70C</c>) stored in <see cref="CombatHudQueue.CompactRecords"/>.
/// </summary>
public readonly record struct CompactHudPopupRecord(
	ushort Word0,
	ushort Word2,
	ushort Word4,
	ushort Word6,
	ushort Word8,
	ushort Word10,
	ushort Word12,
	ushort Word14,
	uint Dword16,
	uint Dword20,
	uint Dword24,
	uint Dword28,
	uint Dword32);

/// <summary>
/// Extended 48-byte HUD combat queue record (<c>0x0077A9C4</c>) stored in <see cref="CombatHudQueue.ExtendedRecords"/>.
/// </summary>
public readonly record struct ExtendedHudPopupRecord(
	ushort Word0,
	ushort Word2,
	ushort Word4,
	ushort Word6,
	uint Dword8,
	uint Dword12,
	uint Dword16,
	ushort Word20,
	ushort Word22,
	ushort Word24,
	ushort Word26,
	uint Dword28,
	uint Dword32,
	uint Dword36,
	uint Dword40,
	uint Dword44);

/// <summary>
/// Manages queued floating combat/HUD records bounded at 96 entries (<c>0x0077A6EC</c>, <c>0x0077A70C</c>, <c>0x0077A9C4</c>).
/// </summary>
public static class CombatHudQueue
{
	/// <summary>Maximum queue capacity enforced by <see cref="HasCapacity"/> (<c>0x60</c> = 96).</summary>
	public const int MaxEntries = 0x60;

	/// <summary>Gets or sets the active queue write slot index (<c>0x00A9B1BC</c>).</summary>
	[OriginalGlobal(0x00A9B1BC)]
	public static int QueuedPopupCount { get; set; }

	/// <summary>Gets or sets the pending HUD flush flag set when a record is written (<c>0x00A9B1C0</c>).</summary>
	[OriginalGlobal(0x00A9B1C0)]
	public static int HasPendingPopups { get; set; }

	/// <summary>Gets the 48-byte extended record backing array (<c>0x00A9B1D8</c>).</summary>
	[OriginalGlobal(0x00A9B1D8)]
	public static ExtendedHudPopupRecord[] ExtendedRecords { get; } = new ExtendedHudPopupRecord[MaxEntries];

	/// <summary>Gets the 36-byte compact record backing array (<c>0x00A9B1DC</c>).</summary>
	[OriginalGlobal(0x00A9B1DC)]
	public static CompactHudPopupRecord[] CompactRecords { get; } = new CompactHudPopupRecord[MaxEntries];

	/// <summary>
	/// Resets queued HUD popup counters and backing slots for deterministic tests.
	/// </summary>
	public static void ResetGlobals()
	{
		QueuedPopupCount = 0;
		HasPendingPopups = 0;
		Array.Clear(ExtendedRecords);
		Array.Clear(CompactRecords);
	}

	/// <summary>
	/// Returns whether queue slot <paramref name="index"/> lies within the 96-entry capacity (<c>0x0077A6EC</c>).
	/// </summary>
	/// <param name="index">Zero-based slot index.</param>
	/// <returns><see langword="true"/> when <paramref name="index"/> &lt; 96; otherwise <see langword="false"/>.</returns>
	[Original(0x0077A6EC)]
	public static bool HasCapacity(uint index) => index < MaxEntries;

	/// <summary>
	/// Writes a 36-byte compact record at <see cref="QueuedPopupCount"/> when space remains and flags <see cref="HasPendingPopups"/> (<c>0x0077A70C</c>).
	/// </summary>
	/// <param name="record">The compact HUD record payload.</param>
	/// <returns><see langword="true"/> if queued; otherwise <see langword="false"/>.</returns>
	[Original(0x0077A70C)]
	public static bool EnqueueCompactPopup(in CompactHudPopupRecord record)
	{
		int slot = QueuedPopupCount;
		if (!HasCapacity(unchecked((uint)slot)))
			return false;

		CompactRecords[slot] = record;
		HasPendingPopups = 1;
		return true;
	}

	/// <summary>
	/// Writes a 48-byte extended record at <see cref="QueuedPopupCount"/> when space remains and flags <see cref="HasPendingPopups"/> (<c>0x0077A9C4</c>).
	/// </summary>
	/// <param name="record">The extended HUD record payload.</param>
	/// <returns><see langword="true"/> if queued; otherwise <see langword="false"/>.</returns>
	[Original(0x0077A9C4)]
	public static bool EnqueueExtendedPopup(in ExtendedHudPopupRecord record)
	{
		int slot = QueuedPopupCount;
		if (!HasCapacity(unchecked((uint)slot)))
			return false;

		ExtendedRecords[slot] = record;
		HasPendingPopups = 1;
		return true;
	}
}
