namespace PsoBB.Input;

/// <summary>
/// The controller button masks and the remap at <c>0x007C0C14</c>.
/// </summary>
/// <remarks>
/// The four clear masks at <c>0x00A0F644</c> through <c>0x00A0F650</c> remove the shoulder bits,
/// and the four source/destination pairs map <c>0x10000</c>, <c>0x20000</c>, <c>0x400</c> and
/// <c>0x800</c> to the low bits one, two, four and eight. <c>0x007C1160</c> tests the mapped
/// mask against the controller word at offset <c>0x4C</c>.
/// </remarks>
public sealed class ControllerButtonState
{
	/// <summary>The first mask <c>0x007C0C14</c> clears.</summary>
	[OriginalGlobal(0x00A0F644)]
	public static uint ClearMask0 { get; set; } = 0x00100000;

	/// <summary>The second mask <c>0x007C0C14</c> clears.</summary>
	[OriginalGlobal(0x00A0F648)]
	public static uint ClearMask1 { get; set; } = 0x00200000;

	/// <summary>The third mask <c>0x007C0C14</c> clears.</summary>
	[OriginalGlobal(0x00A0F64C)]
	public static uint ClearMask2 { get; set; } = 0x00400000;

	/// <summary>The fourth mask <c>0x007C0C14</c> clears.</summary>
	[OriginalGlobal(0x00A0F650)]
	public static uint ClearMask3 { get; set; } = 0x00800000;

	/// <summary>The first destination bit.</summary>
	[OriginalGlobal(0x00A0F654)]
	public static uint MapBit0 { get; set; } = 1;

	/// <summary>The second destination bit.</summary>
	[OriginalGlobal(0x00A0F658)]
	public static uint MapBit1 { get; set; } = 2;

	/// <summary>The third destination bit.</summary>
	[OriginalGlobal(0x00A0F65C)]
	public static uint MapBit2 { get; set; } = 4;

	/// <summary>The fourth destination bit.</summary>
	[OriginalGlobal(0x00A0F660)]
	public static uint MapBit3 { get; set; } = 8;

	/// <summary>The first source bit.</summary>
	[OriginalGlobal(0x00A0F664)]
	public static uint SourceBit0 { get; set; } = 0x00010000;

	/// <summary>The second source bit.</summary>
	[OriginalGlobal(0x00A0F668)]
	public static uint SourceBit1 { get; set; } = 0x00020000;

	/// <summary>The third source bit.</summary>
	[OriginalGlobal(0x00A0F66C)]
	public static uint SourceBit2 { get; set; } = 0x00000400;

	/// <summary>The fourth source bit.</summary>
	[OriginalGlobal(0x00A0F670)]
	public static uint SourceBit3 { get; set; } = 0x00000800;

	/// <summary>Additional mapping mask word 0 copied by <c>0x007C1294</c>.</summary>
	[OriginalGlobal(0x00A0F674)]
	public static uint AuxiliaryMask0 { get; set; } = 0x00000001;

	/// <summary>Additional mapping mask word 1 copied by <c>0x007C1294</c>.</summary>
	[OriginalGlobal(0x00A0F678)]
	public static uint AuxiliaryMask1 { get; set; } = 0x00000004;

	/// <summary>Auxiliary mapping mask word 2 (`0x2`) used by <c>0x00708BD4</c>.</summary>
	[OriginalGlobal(0x00A0F67C)]
	public static uint AuxiliaryMask2 { get; set; } = 0x00000002;

	/// <summary>Auxiliary mapping mask word 3 (`0x8`) used by <c>0x00708BD4</c>.</summary>
	[OriginalGlobal(0x00A0F680)]
	public static uint AuxiliaryMask3 { get; set; } = 0x00000008;

	/// <summary>Repeat-slot mask 12 tested by <c>0x007C09FC</c> and <c>0x007C0EF8</c>.</summary>
	[OriginalGlobal(0x00A0F684)]
	public static uint RepeatMask12 { get; set; } = 0x00000020;

	/// <summary>Repeat-slot mask 13 tested by <c>0x007C09FC</c> and <c>0x007C0EF8</c>.</summary>
	[OriginalGlobal(0x00A0F688)]
	public static uint RepeatMask13 { get; set; } = 0x00000080;

	/// <summary>Auxiliary mapping mask word 4 (`0x200`) used by <c>0x00708BD4</c>.</summary>
	[OriginalGlobal(0x00A0F68C)]
	public static uint AuxiliaryMask4 { get; set; } = 0x00000200;

	/// <summary>Runtime copy of the six active remapping masks written by <c>0x007C1294</c>.</summary>
	[OriginalGlobal(0x00AAE948)]
	public static uint[] CopiedMappingMasks { get; } = new uint[6];

	/// <summary>Gets or sets the active input device slot index (<c>+0x04</c>).</summary>
	public int DeviceIndex { get; set; } = -1;

	/// <summary>Gets the 14 per-button hold counters (<c>+0x2C..+0x46</c>) used for repeat detection.</summary>
	public short[] HeldFrameCounters { get; } = new short[14];

	/// <summary>Gets or sets the raw/previous button state word at offset <c>0x48</c>.</summary>
	public uint PreviousButtons { get; set; }

	/// <summary>Gets or sets the controller button word at offset <c>0x4C</c>.</summary>
	public uint Buttons { get; set; }

	/// <summary>Restores the shipped mapping values.</summary>
	public static void Reset()
	{
		ClearMask0 = 0x00100000;
		ClearMask1 = 0x00200000;
		ClearMask2 = 0x00400000;
		ClearMask3 = 0x00800000;
		MapBit0 = 1;
		MapBit1 = 2;
		MapBit2 = 4;
		MapBit3 = 8;
		SourceBit0 = 0x00010000;
		SourceBit1 = 0x00020000;
		SourceBit2 = 0x00000400;
		SourceBit3 = 0x00000800;
		AuxiliaryMask0 = 0x00000001;
		AuxiliaryMask1 = 0x00000004;
		AuxiliaryMask2 = 0x00000002;
		AuxiliaryMask3 = 0x00000008;
		RepeatMask12 = 0x00000020;
		RepeatMask13 = 0x00000080;
		AuxiliaryMask4 = 0x00000200;
		Array.Clear(CopiedMappingMasks);
	}

	/// <summary>
	/// Copies the six remapping source/auxiliary masks into <see cref="CopiedMappingMasks"/>.
	/// </summary>
	/// <returns>The final copied mask value.</returns>
	[Original(0x007C1294)]
	public static uint CopyDefaultMappingMasks()
	{
		CopiedMappingMasks[0] = SourceBit0;
		CopiedMappingMasks[1] = SourceBit1;
		CopiedMappingMasks[2] = SourceBit2;
		CopiedMappingMasks[3] = SourceBit3;
		CopiedMappingMasks[4] = AuxiliaryMask0;
		CopiedMappingMasks[5] = AuxiliaryMask1;
		return CopiedMappingMasks[5];
	}

	/// <summary>
	/// Resets all held counters, device index, and button words on this controller state instance.
	/// </summary>
	/// <returns>Always returns <c>0</c>.</returns>
	[Original(0x007C12F8)]
	public int ClearState()
	{
		DeviceIndex = -1;
		PreviousButtons = 0;
		Buttons = 0;
		Array.Clear(HeldFrameCounters);
		return 0;
	}

	/// <summary>
	/// Removes the clear masks and maps the four source bits to their destination bits.
	/// </summary>
	/// <param name="value">The raw button mask.</param>
	/// <returns>The mapped mask.</returns>
	[Original(0x007C0C14)]
	public static uint Map(uint value)
	{
		uint result = value & ~(ClearMask0 | ClearMask1 | ClearMask2 | ClearMask3);
		if ((result & SourceBit0) != 0)
			result |= MapBit0;
		if ((result & SourceBit1) != 0)
			result |= MapBit1;
		if ((result & SourceBit2) != 0)
			result |= MapBit2;
		if ((result & SourceBit3) != 0)
			result |= MapBit3;
		return result;
	}

	/// <summary>
	/// Expands source bits to their corresponding clear masks while stripping destination map bits.
	/// </summary>
	/// <param name="value">The raw button mask.</param>
	/// <returns>The mask with clear bits expanded and destination map bits removed.</returns>
	[Original(0x007C070C)]
	public static uint MapToClearMasks(uint value)
	{
		uint result = value;
		if ((result & SourceBit0) != 0)
			result |= ClearMask0;
		if ((result & SourceBit1) != 0)
			result |= ClearMask1;
		if ((result & SourceBit2) != 0)
			result |= ClearMask2;
		if ((result & SourceBit3) != 0)
			result |= ClearMask3;
		return result & ~(MapBit0 | MapBit1 | MapBit2 | MapBit3);
	}

	/// <summary>
	/// Replaces the four source bits with their destination map bits, discarding the source bits themselves.
	/// </summary>
	/// <param name="value">The raw button mask.</param>
	/// <returns>The remapped button mask.</returns>
	[Original(0x007C09A0)]
	public static uint RemapSourceBitsOnly(uint value)
	{
		uint mapped = 0;
		if ((value & SourceBit0) != 0)
			mapped = MapBit0;
		if ((value & SourceBit1) != 0)
			mapped |= MapBit1;
		if ((value & SourceBit2) != 0)
			mapped |= MapBit2;
		if ((value & SourceBit3) != 0)
			mapped |= MapBit3;
		return mapped | (value & ~(SourceBit0 | SourceBit1 | SourceBit2 | SourceBit3));
	}

	/// <summary>
	/// Expands any matching source bits to include both their clear masks and destination map bits.
	/// </summary>
	/// <param name="value">The raw button mask.</param>
	/// <returns>The expanded button mask.</returns>
	[Original(0x007C0E84)]
	public static uint ExpandMappedBits(uint value)
	{
		uint result = value;
		if ((result & SourceBit0) != 0)
			result |= ClearMask0;
		if ((result & SourceBit1) != 0)
			result |= ClearMask1;
		if ((result & SourceBit2) != 0)
			result |= ClearMask2;
		if ((result & SourceBit3) != 0)
			result |= ClearMask3;
		if ((result & SourceBit0) != 0)
			result |= MapBit0;
		if ((result & SourceBit1) != 0)
			result |= MapBit1;
		if ((result & SourceBit2) != 0)
			result |= MapBit2;
		if ((result & SourceBit3) != 0)
			result |= MapBit3;
		return result;
	}

	/// <summary>
	/// Returns whether the mapped mask intersects <see cref="Buttons"/> or matches any active hold-repeat interval.
	/// </summary>
	/// <param name="mask">The raw button mask.</param>
	/// <param name="initialDelay">The initial hold frame threshold before repeating begins.</param>
	/// <param name="repeatInterval">The repeat cadence divisor in frames.</param>
	/// <returns><see langword="true"/> when triggered either on press or repeat.</returns>
	[Original(0x007C09FC)]
	public bool IsPressedOrRepeating(uint mask, int initialDelay, int repeatInterval) =>
		IsMappedPressedOrRepeating(Map(mask), initialDelay, repeatInterval);

	/// <summary>
	/// Maps shoulder source bits to their clear masks (via <see cref="MapToClearMasks"/>) and checks press or repeat timing.
	/// </summary>
	/// <param name="mask">The raw button mask.</param>
	/// <param name="initialDelay">The initial hold frame threshold before repeating begins.</param>
	/// <param name="repeatInterval">The repeat cadence divisor in frames.</param>
	/// <returns><see langword="true"/> when triggered either on press or repeat.</returns>
	[Original(0x007C04F4)]
	public bool IsClearMappedPressedOrRepeating(uint mask, int initialDelay, int repeatInterval) =>
		IsMappedPressedOrRepeating(MapToClearMasks(mask), initialDelay, repeatInterval);

	/// <summary>
	/// Expands mapped bits (via <see cref="ExpandMappedBits"/>) and checks press or repeat timing.
	/// </summary>
	/// <param name="mask">The raw button mask.</param>
	/// <param name="initialDelay">The initial hold frame threshold before repeating begins.</param>
	/// <param name="repeatInterval">The repeat cadence divisor in frames.</param>
	/// <returns><see langword="true"/> when triggered either on press or repeat.</returns>
	[Original(0x007C0C6C)]
	public bool IsExpandedPressedOrRepeating(uint mask, int initialDelay, int repeatInterval) =>
		IsMappedPressedOrRepeating(ExpandMappedBits(mask), initialDelay, repeatInterval);

	private bool IsMappedPressedOrRepeating(uint mapped, int initialDelay, int repeatInterval)
	{
		if (mapped == 0)
			return false;
		if ((mapped & Buttons) != 0)
			return true;
		return MatchesRepeatSchedule(mapped, initialDelay, repeatInterval);
	}

	/// <summary>
	/// Returns whether any button in the mapped mask matches an active hold-repeat interval.
	/// </summary>
	/// <param name="mask">The raw button mask.</param>
	/// <param name="initialDelay">The initial hold frame threshold before repeating begins.</param>
	/// <param name="repeatInterval">The repeat cadence divisor in frames.</param>
	/// <returns><see langword="true"/> when triggered by repeat timing.</returns>
	[Original(0x007C0EF8)]
	public bool IsRepeating(uint mask, int initialDelay, int repeatInterval)
	{
		uint mapped = Map(mask);
		return mapped != 0 && MatchesRepeatSchedule(mapped, initialDelay, repeatInterval);
	}

	/// <summary>
	/// Returns whether the mapped mask intersects the controller word.
	/// </summary>
	/// <param name="mask">The raw button mask.</param>
	/// <returns><see langword="true"/> when a mapped bit is held.</returns>
	[Original(0x007C1160)]
	public bool IsPressed(uint mask) => (Map(mask) & Buttons) != 0;

	private bool MatchesRepeatSchedule(uint mappedMask, int initialDelay, int repeatInterval)
	{
		Span<uint> channelMasks =
		[
			SourceBit0, SourceBit1, SourceBit2, SourceBit3,
			ClearMask0, ClearMask1, ClearMask2, ClearMask3,
			MapBit0, MapBit1, MapBit2, MapBit3,
			RepeatMask12, RepeatMask13,
		];

		bool matched = false;
		for (int i = 0; i < channelMasks.Length; i++)
		{
			if ((mappedMask & channelMasks[i]) == 0)
				continue;
			int elapsed = HeldFrameCounters[i] - initialDelay - 1;
			if (elapsed >= 0 && elapsed % repeatInterval == 0)
				matched = true;
		}
		return matched;
	}
}
