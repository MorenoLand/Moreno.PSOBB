using PsoBB.Game;

namespace PsoBB.Input;

/// <summary>
/// 8-byte keyboard action entry binding a guard/modifier byte and scan code (<c>0x0097B8E0</c>).
/// </summary>
/// <param name="Modifier">Non-zero guard byte that disables the action when present (<c>+0x00</c>).</param>
/// <param name="ScanKey">Scan code tested against <see cref="KeyboardKeyState"/> (<c>+0x04</c>).</param>
public readonly record struct KeyboardActionBinding(uint Modifier, uint ScanKey);

/// <summary>
/// Active user keyboard configuration referenced via <c>0x00A9CCCC</c>.
/// </summary>
public sealed class KeyboardActionProfile
{
	/// <summary>Optional table of custom action bindings indexed by action ID (<c>[+0x00]</c>).</summary>
	public KeyboardActionBinding[]? CustomBindings { get; set; }
}

/// <summary>
/// Translates active keyboard bitmasks and key-press lists into gameplay action masks
/// (<c>0x00708BD4</c>, <c>0x007917B8</c>, <c>0x00791B34</c>, <c>0x00791B48</c>).
/// </summary>
public static class KeyboardActionMapper
{
	private const uint OptionUseDefaultKeyboardLayout = 0x01000000u;
	private const uint OptionMenuModifierInvert = 0x02000000u;
	private const uint OptionSwapAction16And17 = 0x00800000u;

	private readonly record struct LocaleTableEntry(byte FixedKey, Func<uint> MaskSelector);

	private static readonly int[] PrimaryActionIds = [6, 7, 8, 31];
	private static readonly int[] Locale0ActionIds = [10, 11, 12, 13];
	private static readonly int[] Locale1ActionIds = [15, 16, 17, 19];

	private static readonly KeyboardActionBinding[] InitialDefaultBindings = BuildInitialDefaultBindings();

	private static readonly LocaleTableEntry[] Locale2Entries =
	[
		new(0x00, static () => ControllerButtonState.SourceBit0),
		new(0x00, static () => ControllerButtonState.SourceBit1),
		new(0x00, static () => ControllerButtonState.SourceBit3),
		new(0x00, static () => ControllerButtonState.SourceBit2),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask0),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask1),
	];

	private static readonly LocaleTableEntry[] Locale3Entries =
	[
		new(0x00, static () => ControllerButtonState.SourceBit0),
		new(0x00, static () => ControllerButtonState.SourceBit1),
		new(0x00, static () => ControllerButtonState.SourceBit3),
		new(0x00, static () => ControllerButtonState.SourceBit2),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask0),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask1),
		new(0x1F, static () => ControllerButtonState.AuxiliaryMask2),
		new(0x12, static () => ControllerButtonState.AuxiliaryMask3),
		new(0x51, static () => ControllerButtonState.RepeatMask12),
		new(0x56, static () => ControllerButtonState.RepeatMask13),
	];

	private static readonly LocaleTableEntry[] Locale4Entries =
	[
		new(0x00, static () => ControllerButtonState.SourceBit0),
		new(0x00, static () => ControllerButtonState.SourceBit1),
		new(0x00, static () => ControllerButtonState.SourceBit3),
		new(0x00, static () => ControllerButtonState.SourceBit2),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask0),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask1),
		new(0x55, static () => ControllerButtonState.RepeatMask12),
		new(0x54, static () => ControllerButtonState.RepeatMask12),
		new(0x56, static () => ControllerButtonState.RepeatMask13),
	];

	private static readonly LocaleTableEntry[] Locale5And6Entries =
	[
		new(0x00, static () => ControllerButtonState.SourceBit0),
		new(0x00, static () => ControllerButtonState.SourceBit1),
		new(0x00, static () => ControllerButtonState.SourceBit3),
		new(0x00, static () => ControllerButtonState.SourceBit2),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask0),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask1),
	];

	private static readonly LocaleTableEntry[] Locale7Entries =
	[
		new(0x00, static () => ControllerButtonState.SourceBit0),
		new(0x00, static () => ControllerButtonState.SourceBit1),
		new(0x00, static () => ControllerButtonState.SourceBit3),
		new(0x00, static () => ControllerButtonState.SourceBit2),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask0),
		new(0x00, static () => ControllerButtonState.AuxiliaryMask1),
		new(0x08, static () => ControllerButtonState.RepeatMask12),
		new(0x09, static () => ControllerButtonState.RepeatMask13),
		new(0x51, static () => ControllerButtonState.AuxiliaryMask2),
	];

	private static readonly byte[] Locale2Keys = new byte[6];
	private static readonly byte[] Locale3Keys = new byte[10];
	private static readonly byte[] Locale4Keys = new byte[9];
	private static readonly byte[] Locale5And6Keys = new byte[6];
	private static readonly byte[] Locale7Keys = new byte[9];

	/// <summary>Gets or sets the active keyboard layout locale byte (<c>0x009FF3D4</c>).</summary>
	[OriginalGlobal(0x009FF3D4)]
	public static byte Locale { get; set; }

	/// <summary>Gets or sets the active keyboard binding profile pointer (<c>0x00A9CCCC</c>).</summary>
	[OriginalGlobal(0x00A9CCCC)]
	public static KeyboardActionProfile? ActiveProfile { get; set; }

	/// <summary>Gets or sets the per-locale table initialization bitmask (<c>0x00A97F20</c>).</summary>
	[OriginalGlobal(0x00A97F20)]
	public static byte LocaleCacheInitFlags { get; set; }

	/// <summary>Gets the shipped default 40-entry keyboard action binding table (<c>0x0097B8E0</c>).</summary>
	[OriginalGlobal(0x0097B8E0)]
	public static KeyboardActionBinding[] DefaultBindings { get; } = InitialDefaultBindings;

	/// <summary>Restores global keyboard mapper state to defaults.</summary>
	public static void ResetGlobals()
	{
		Locale = 0;
		ActiveProfile = null;
		LocaleCacheInitFlags = 0;
		ResetLocaleKeys(Locale2Keys, Locale2Entries);
		ResetLocaleKeys(Locale3Keys, Locale3Entries);
		ResetLocaleKeys(Locale4Keys, Locale4Entries);
		ResetLocaleKeys(Locale5And6Keys, Locale5And6Entries);
		ResetLocaleKeys(Locale7Keys, Locale7Entries);
	}

	static KeyboardActionMapper() => ResetGlobals();

	/// <summary>Returns the current keyboard layout locale byte (<c>0x007917B8</c>).</summary>
	[Original(0x007917B8)]
	public static byte GetLocale() => Locale;

	/// <summary>Returns the active <see cref="KeyboardActionProfile"/> instance (<c>0x00791B48</c>).</summary>
	[Original(0x00791B48)]
	public static KeyboardActionProfile? GetActiveProfile() => ActiveProfile;

	/// <summary>Returns the default binding entry at <paramref name="actionId"/> (<c>0x00791B34</c>).</summary>
	[Original(0x00791B34)]
	public static KeyboardActionBinding GetDefaultBinding(int actionId) => DefaultBindings[actionId];

	/// <summary>
	/// Maps active keyboard bitmask &amp; key-list presses into <paramref name="bitmaskButtons"/> and
	/// <paramref name="listButtons"/> using custom or locale default bindings (<c>0x00708BD4</c>).
	/// </summary>
	[Original(0x00708BD4)]
	public static void EvaluateGameplayActions(
		ref uint bitmaskButtons,
		ref uint listButtons,
		PauseOptionState? options = null)
	{
		KeyboardActionProfile? profile = GetActiveProfile();
		if (profile is null)
			return;

		PauseOptionState opts = options ?? new PauseOptionState();

		foreach (int actionId in PrimaryActionIds)
		{
			if (!TryResolveBinding(profile, actionId, opts, out byte scanKey))
				continue;

			if (actionId == 31)
			{
				bool optInv = opts.HasFlagBits(unchecked((int)OptionMenuModifierInvert));
				bool menuOk = optInv ? KeyboardKeyState.ActiveHasMenuModifier() : !KeyboardKeyState.ActiveHasMenuModifier();
				if (!menuOk || KeyboardKeyState.ActiveHasImeModifier() || KeyboardKeyState.ActiveHasGlobalModifier())
					continue;
			}
			else if (actionId == 7 && KeyboardKeyState.ActiveHasGlobalModifier())
			{
				continue;
			}

			AccumulateActionKey(scanKey, ResolveActionMask(actionId), ref bitmaskButtons, ref listButtons);
		}

		switch (GetLocale())
		{
			case 0:
				foreach (int actionId in Locale0ActionIds)
				{
					if (TryResolveBinding(profile, actionId, opts, out byte scanKey))
						AccumulateActionKey(scanKey, ResolveActionMask(actionId), ref bitmaskButtons, ref listButtons);
				}
				AccumulateActionKey(0x51, ControllerButtonState.AuxiliaryMask2, ref bitmaskButtons, ref listButtons);
				break;

			case 1:
				foreach (int actionId in Locale1ActionIds)
				{
					if (!TryResolveBinding(profile, actionId, opts, out byte scanKey))
						continue;

					int effectiveAction = actionId;
					if (opts.HasFlagBits(unchecked((int)OptionSwapAction16And17)))
					{
						effectiveAction = actionId switch
						{
							16 => 17,
							17 => 16,
							_ => actionId,
						};
					}
					AccumulateActionKey(scanKey, ResolveActionMask(effectiveAction), ref bitmaskButtons, ref listButtons);
				}
				break;

			case 2:
				EvaluateLocaleTable(Locale2Keys, Locale2Entries, 0x01, ref bitmaskButtons, ref listButtons);
				break;

			case 3:
				EvaluateLocaleTable(Locale3Keys, Locale3Entries, 0x02, ref bitmaskButtons, ref listButtons);
				break;

			case 4:
				EvaluateLocaleTable(Locale4Keys, Locale4Entries, 0x04, ref bitmaskButtons, ref listButtons);
				break;

			case 5:
			case 6:
				EvaluateLocaleTable(Locale5And6Keys, Locale5And6Entries, 0x08, ref bitmaskButtons, ref listButtons);
				break;

			case 7:
				EvaluateLocaleTable(Locale7Keys, Locale7Entries, 0x10, ref bitmaskButtons, ref listButtons);
				break;
		}
	}

	private static readonly int[] LocalizedCustomActionSlots = [10, 11, 13, 12, 6, 7];

	private static bool TryResolveBinding(
		KeyboardActionProfile profile,
		int actionId,
		PauseOptionState opts,
		out byte scanKey)
	{
		int index = actionId & 0xFF;
		KeyboardActionBinding binding = profile.CustomBindings is { } custom && (uint)index < (uint)custom.Length
			? custom[index]
			: default;
		if (opts.HasFlagBits(unchecked((int)OptionUseDefaultKeyboardLayout)))
			binding = GetDefaultBinding(actionId);

		if ((binding.Modifier & 0xFFu) != 0)
		{
			scanKey = 0;
			return false;
		}

		scanKey = (byte)(binding.ScanKey & 0xFFu);
		return true;
	}

	private static void AccumulateActionKey(byte scanKey, uint mask, ref uint bitmaskButtons, ref uint listButtons)
	{
		if (KeyboardKeyState.IsActiveKeyBitSet(scanKey))
			bitmaskButtons |= mask;
		if (KeyboardKeyState.IsActiveKeyInList(scanKey))
			listButtons |= mask;
	}

	private static void EvaluateLocaleTable(
		byte[] cachedKeys,
		LocaleTableEntry[] entries,
		byte initBit,
		ref uint bitmaskButtons,
		ref uint listButtons)
	{
		if ((LocaleCacheInitFlags & initBit) == 0)
		{
			KeyboardActionBinding[]? custom = GetActiveProfile()?.CustomBindings;
			for (int i = 0; i < LocalizedCustomActionSlots.Length; i++)
			{
				int slot = LocalizedCustomActionSlots[i];
				cachedKeys[i] = custom is not null && (uint)slot < (uint)custom.Length
					? (byte)(custom[slot].ScanKey & 0xFFu)
					: (byte)0;
			}
			LocaleCacheInitFlags |= initBit;
		}

		for (int i = 0; i < entries.Length; i++)
			AccumulateActionKey(cachedKeys[i], entries[i].MaskSelector(), ref bitmaskButtons, ref listButtons);
	}

	private static uint ResolveActionMask(int actionId) => actionId switch
	{
		6 => ControllerButtonState.AuxiliaryMask0,
		7 => ControllerButtonState.AuxiliaryMask1,
		8 => ControllerButtonState.AuxiliaryMask4,
		10 => ControllerButtonState.SourceBit0,
		11 => ControllerButtonState.SourceBit1,
		12 => ControllerButtonState.RepeatMask12,
		13 => ControllerButtonState.RepeatMask13,
		15 => ControllerButtonState.AuxiliaryMask0,
		16 => ControllerButtonState.AuxiliaryMask2,
		17 => ControllerButtonState.AuxiliaryMask1,
		19 => ControllerButtonState.RepeatMask12,
		31 => ControllerButtonState.AuxiliaryMask4,
		_ => 0u,
	};

	private static void ResetLocaleKeys(byte[] keys, LocaleTableEntry[] entries)
	{
		for (int i = 0; i < keys.Length; i++)
			keys[i] = entries[i].FixedKey;
	}

	private static KeyboardActionBinding[] BuildInitialDefaultBindings()
	{
		KeyboardActionBinding[] table = new KeyboardActionBinding[40];
		table[6] = new(0, 0x61);
		table[7] = new(0, 0x50);
		table[8] = new(0, 0x06);
		table[10] = new(0, 0x5E);
		table[11] = new(0, 0x5D);
		table[12] = new(0, 0x5C);
		table[13] = new(0, 0x5F);
		for (int i = 20; i <= 31; i++)
			table[i] = new(0, (uint)(0x40 + (i - 20)));
		table[35] = new(0, 0x68);
		table[36] = new(0, 0x69);
		table[37] = new(0, 0x70);
		table[38] = new(0, 0x71);
		table[39] = new(0, 0x72);
		return table;
	}
}
