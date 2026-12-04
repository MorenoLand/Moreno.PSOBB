using PsoBB.Player;

namespace PsoBB.Gui;

/// <summary>
/// Represents a HUD child control referenced by <see cref="ChatHudState"/>.
/// </summary>
public sealed class HudChildWidget
{
	/// <summary>Gets or sets the control title/text (<c>+32</c>).</summary>
	public string Title { get; set; } = string.Empty;

	/// <summary>Gets or sets the control visibility/state flags (<c>+4</c>).</summary>
	public ushort Flags { get; set; }

	/// <summary>Gets or sets the X offset updated by <c>0x0072897C</c> (<c>+328</c>).</summary>
	public float X { get; set; }

	/// <summary>Gets or sets the Y offset updated by <c>0x0072897C</c> (<c>+332</c>).</summary>
	public float Y { get; set; }
}

/// <summary>
/// Chat log history, party nameplate colors, HUD child widget actions, badge alignment, and list step controls (<c>0x00720C00..0x007292D0</c>).
/// </summary>
public sealed class ChatHudState
{
	private const float BadgeOffset = 8.0f;

	/// <summary>Shipped 12-entry party nameplate ARGB color table (<c>0x009702A0</c>).</summary>
	[OriginalGlobal(0x009702A0)]
	public static IReadOnlyList<uint> PartyNameplateColors { get; } =
	[
		0xFFFFC8C8u, 0xFFA2FF9Du, 0xFFFBFFB5u, 0xFFB0F8FFu,
		0xFFD1ADFFu, 0xFFFFBF7Cu, 0xFFA5B6FBu, 0xFFFFB99Cu,
		0xFF90D29Bu, 0xFF8BB5EEu, 0xFFFFB5DAu, 0xFFFFFF8Cu,
	];

	/// <summary>Gets the 30-entry global chat log string buffer (<c>0x00A98600</c>).</summary>
	[OriginalGlobal(0x00A98600)]
	public static string[] ChatLogHistory { get; } = CreateEmptyChatLog();

	/// <summary>Gets or sets the global chat log write cursor byte (<c>0x00A9A7CC</c>).</summary>
	[OriginalGlobal(0x00A9A7CC)]
	public static byte ChatLogHeadIndex { get; set; }

	/// <summary>Gets or sets the local circular index (<c>+0xB0</c>).</summary>
	public int ChatHistoryCursor { get; set; }

	/// <summary>Gets or sets whether primary window queries are suppressed (<c>+134</c>).</summary>
	public bool IsWindowHidden { get; set; }

	/// <summary>Gets or sets the active child window references checked by <c>0x007264C4</c>.</summary>
	public HudChildWidget?[] VisibilityWidgets { get; } = new HudChildWidget?[4];

	/// <summary>Gets or sets the five child action target slots used by <c>0x00726CF0</c>.</summary>
	public HudChildWidget?[] ActionWidgets { get; } = new HudChildWidget?[5];

	/// <summary>Gets or sets the nameplate ARGB color computed by <c>0x00720D94</c> (<c>+0x98</c>).</summary>
	public uint NameplateColor { get; set; }

	/// <summary>Gets or sets the dialog mode state updated by <c>0x00723E8C</c> (<c>+0x1C</c>).</summary>
	public byte DialogMode { get; set; }

	/// <summary>Gets or sets the dialog flags byte updated by <c>0x00723E8C</c> (<c>+0x1D</c>).</summary>
	public byte DialogFlags { get; set; }

	/// <summary>Gets or sets selection banner flags (<c>+0x60</c>).</summary>
	public byte BannerFlags { get; set; }

	/// <summary>Gets or sets active banner text value (<c>+0x68</c>).</summary>
	public int ActiveBannerValue { get; set; }

	/// <summary>Gets or sets secondary banner text value (<c>+0x6C</c>).</summary>
	public int SecondaryBannerValue { get; set; }

	/// <summary>Gets or sets primary banner text value (<c>+0x70</c>).</summary>
	public int PrimaryBannerValue { get; set; }

	/// <summary>Gets or sets active choice identifier (<c>+0x9C</c>).</summary>
	public int ActiveChoiceId { get; set; } = -1;

	/// <summary>Gets or sets secondary choice identifier (<c>+0xA0</c>).</summary>
	public int SecondaryChoiceId { get; set; } = -1;

	/// <summary>Gets or sets primary choice identifier (<c>+0xA4</c>).</summary>
	public int PrimaryChoiceId { get; set; } = -1;

	/// <summary>Gets or sets badge bounds (<c>+0x54..+0x57</c> dwords) stored by <c>0x00728938</c>.</summary>
	public int BadgeX { get; set; }

	/// <summary>Gets or sets badge Y position (<c>+0x154</c>).</summary>
	public int BadgeY { get; set; }

	/// <summary>Gets or sets badge width (<c>+0x158</c>).</summary>
	public int BadgeWidth { get; set; }

	/// <summary>Gets or sets badge height (<c>+0x15C</c>).</summary>
	public int BadgeHeight { get; set; }

	/// <summary>Gets or sets badge origin X (<c>+0x148</c>).</summary>
	public int BadgeOriginX { get; set; }

	/// <summary>Gets or sets badge origin Y (<c>+0x14C</c>).</summary>
	public int BadgeOriginY { get; set; }

	/// <summary>Gets or sets the floating anchor X coordinate read by <c>0x0072897C</c> (<c>+64</c>).</summary>
	public float AnchorX { get; set; }

	/// <summary>Gets or sets the floating anchor Y coordinate read by <c>0x0072897C</c> (<c>+68</c>).</summary>
	public float AnchorY { get; set; }

	/// <summary>Gets the alignment badge widget array (<c>+100</c>).</summary>
	public IList<HudChildWidget> BadgeWidgets { get; } = [];

	/// <summary>Gets the three badge slot indices (<c>+104..+106</c>; <c>-1</c> disables alignment).</summary>
	public sbyte[] BadgeIndices { get; } = [-1, -1, -1];

	/// <summary>Gets or sets carousel selection behavior flags (<c>+96</c>; bit 0 disables wraparound).</summary>
	public ushort SelectionFlags { get; set; }

	/// <summary>Gets or sets exclusive upper bound for carousel stepping (<c>+98</c>).</summary>
	public sbyte SelectionUpperExclusive { get; set; }

	/// <summary>Gets or sets inclusive lower bound for carousel stepping (<c>+99</c>).</summary>
	public sbyte SelectionLowerInclusive { get; set; }

	/// <summary>Gets or sets current carousel selection byte (<c>+100</c>).</summary>
	public byte SelectionIndex { get; set; }

	/// <summary>Resets static chat history globals.</summary>
	public static void ResetGlobals()
	{
		for (int i = 0; i < ChatLogHistory.Length; i++)
			ChatLogHistory[i] = string.Empty;
		ChatLogHeadIndex = 0;
	}

	/// <summary>
	/// Clears all 30 global chat history entries and resets <see cref="ChatLogHeadIndex"/> to zero.
	/// </summary>
	[Original(0x00721524)]
	public static void ClearChatLogHistory() => ResetGlobals();

	/// <summary>
	/// Returns the HUD row height in pixels for the given layout mode.
	/// </summary>
	/// <param name="mode">The layout mode index.</param>
	/// <returns><c>32</c> for modes 21 and 22; otherwise <c>16</c>.</returns>
	[Original(0x007277C8)]
	public static int GetSelectionRowHeight(int mode) => mode is 21 or 22 ? 32 : 16;

	/// <summary>
	/// Checks whether the HUD window is visible and its primary child widget title matches <paramref name="title"/>.
	/// </summary>
	/// <param name="title">The expected title string.</param>
	/// <returns><see langword="true"/> when visible and matched.</returns>
	[Original(0x00720C00)]
	public bool MatchesActiveWindowTitle(string title) =>
		!IsWindowHidden
		&& ActionWidgets[0] is { } primary
		&& string.Equals(primary.Title, title, StringComparison.Ordinal);

	/// <summary>
	/// Returns flag bit <c>0x10</c> of the primary child widget when visible, or <c>0</c> when hidden.
	/// </summary>
	/// <returns>Bit <c>0x10</c> when active; otherwise <c>0</c>.</returns>
	[Original(0x00720CD4)]
	public int GetPrimaryWindowFlagBit4() =>
		!IsWindowHidden && ActionWidgets[0] is { } primary ? primary.Flags & 0x10 : 0;

	/// <summary>
	/// Updates <see cref="NameplateColor"/> from <see cref="PartyNameplateColors"/> when the party slot is occupied and not in action 3.
	/// </summary>
	/// <param name="slot">The party slot index.</param>
	/// <returns>The updated <see cref="NameplateColor"/>.</returns>
	[Original(0x00720D94)]
	public uint UpdatePartyNameplateColor(ushort slot)
	{
		NameplateColor = 0xFFF8F8F8u;
		if (slot < PlayerCharacter.MaximumSlots && PlayerCharacter.GetSlot(slot) is { } player && player.ActionId != 3)
			NameplateColor = PartyNameplateColors[slot];
		return NameplateColor;
	}

	/// <summary>
	/// Advances the circular 30-entry chat history write cursor, updates <see cref="ChatLogHeadIndex"/>, and returns the previous cursor.
	/// </summary>
	/// <returns>The previous circular index.</returns>
	[Original(0x0072193C)]
	public int AdvanceChatLogWriteIndex()
	{
		int previous = ChatHistoryCursor;
		int next = previous + 1;
		if (next >= 30)
			next = 0;
		ChatHistoryCursor = next;
		ChatLogHeadIndex = unchecked((byte)next);
		return previous;
	}

	/// <summary>
	/// Applies dialog display state transition modes 1 or 2.
	/// </summary>
	/// <param name="mode">The dialog transition mode.</param>
	[Original(0x00723E8C)]
	public void ApplyDialogModeTransition(uint mode)
	{
		if (mode == 1)
		{
			DialogMode = 3;
		}
		else if (mode == 2)
		{
			DialogMode = 5;
			DialogFlags |= 1;
		}
	}

	/// <summary>
	/// Returns whether all four visibility widgets have flag bit <c>0x04</c> set.
	/// </summary>
	/// <returns><see langword="true"/> when all four widgets are visible.</returns>
	[Original(0x007264C4)]
	public bool AreAllChildWidgetsVisible()
	{
		for (int i = 0; i < VisibilityWidgets.Length; i++)
		{
			if (VisibilityWidgets[i] is not { } widget || (widget.Flags & 4) == 0)
				return false;
		}
		return true;
	}

	/// <summary>
	/// Resets the first four action widgets with argument <c>0</c>, then dispatches up to three <c>(target 1..5, signed arg)</c> pairs.
	/// </summary>
	/// <param name="opPairs">Six-byte pair stream <c>(targetId, sbyteArg) * 3</c>, or empty.</param>
	/// <param name="callback">Callback receiving the resolved widget and integer argument.</param>
	[Original(0x00726CF0)]
	public void DispatchChildWidgetActions(ReadOnlySpan<byte> opPairs, Action<HudChildWidget?, int> callback)
	{
		ArgumentNullException.ThrowIfNull(callback);
		for (int i = 0; i < 4; i++)
			callback(ActionWidgets[i], 0);
		if (opPairs.IsEmpty)
			return;
		for (int i = 0; i < 3; i++)
		{
			byte target = opPairs[i * 2];
			int arg = unchecked((sbyte)opPairs[i * 2 + 1]);
			if (target is >= 1 and <= 5)
				callback(ActionWidgets[target - 1], arg);
		}
	}

	/// <summary>
	/// Selects the active selection banner from primary or secondary choices, or disables the banner when both are <c>-1</c>.
	/// </summary>
	/// <returns>The active choice ID, banner value, or cleared <see cref="BannerFlags"/>.</returns>
	[Original(0x007275C0)]
	public int RefreshSelectionBanner()
	{
		if (PrimaryChoiceId != -1)
		{
			BannerFlags |= 1;
			ActiveBannerValue = PrimaryBannerValue;
			ActiveChoiceId = PrimaryChoiceId;
			return PrimaryChoiceId;
		}
		if (SecondaryChoiceId != -1)
		{
			BannerFlags |= 1;
			ActiveBannerValue = SecondaryBannerValue;
			ActiveChoiceId = SecondaryChoiceId;
			return SecondaryChoiceId;
		}
		ActiveBannerValue = 0;
		BannerFlags = (byte)((BannerFlags | 1) & 0xFE);
		ActiveChoiceId = -1;
		return BannerFlags;
	}

	/// <summary>
	/// Stores the four badge bounds integers (<c>x, y, width, height</c>).
	/// </summary>
	/// <param name="x">Badge X coordinate.</param>
	/// <param name="y">Badge Y coordinate.</param>
	/// <param name="width">Badge width.</param>
	/// <param name="height">Badge height.</param>
	[Original(0x00728938)]
	public void SetBadgeBounds(int x, int y, int width, int height)
	{
		BadgeX = x;
		BadgeY = y;
		BadgeWidth = width;
		BadgeHeight = height;
	}

	/// <summary>
	/// Stores the two badge origin coordinates (<c>x, y</c>).
	/// </summary>
	/// <param name="x">Badge origin X.</param>
	/// <param name="y">Badge origin Y.</param>
	[Original(0x00728964)]
	public void SetBadgeOrigin(int x, int y)
	{
		BadgeOriginX = x;
		BadgeOriginY = y;
	}

	/// <summary>
	/// Aligns up to three referenced badge widgets to <c>(AnchorX + 8, AnchorY + 8)</c>.
	/// </summary>
	[Original(0x0072897C)]
	public void AlignBadgeWidgets()
	{
		float targetX = AnchorX + BadgeOffset;
		float targetY = AnchorY + BadgeOffset;
		for (int i = 0; i < BadgeIndices.Length; i++)
		{
			sbyte widgetIndex = BadgeIndices[i];
			if (widgetIndex != -1)
			{
				HudChildWidget widget = BadgeWidgets[widgetIndex];
				widget.X = targetX;
				widget.Y = targetY;
			}
		}
	}

	/// <summary>
	/// Advances the selection index forward within <c>[SelectionLowerInclusive, SelectionUpperExclusive)</c>.
	/// </summary>
	/// <param name="playSound">Optional sound callback invoked with <see cref="UiSounds.Select"/>.</param>
	/// <returns>The selected/bound byte value.</returns>
	[Original(0x00729288)]
	public int StepSelectionNext(Action<int>? playSound = null)
	{
		playSound?.Invoke(UiSounds.Select);
		sbyte next = unchecked((sbyte)(SelectionIndex + 1));
		int upper = SelectionUpperExclusive;
		if (next < upper)
		{
			SelectionIndex = unchecked((byte)next);
			return upper;
		}
		byte bound = (SelectionFlags & 1) != 0
			? unchecked((byte)(upper - 1))
			: unchecked((byte)SelectionLowerInclusive);
		SelectionIndex = bound;
		return bound;
	}

	/// <summary>
	/// Steps the selection index backward within <c>[SelectionLowerInclusive, SelectionUpperExclusive)</c>.
	/// </summary>
	/// <param name="playSound">Optional sound callback invoked with <see cref="UiSounds.Select"/>.</param>
	/// <returns>The selected/bound byte value.</returns>
	[Original(0x007292D0)]
	public int StepSelectionPrevious(Action<int>? playSound = null)
	{
		playSound?.Invoke(UiSounds.Select);
		sbyte prev = unchecked((sbyte)(SelectionIndex - 1));
		int lower = SelectionLowerInclusive;
		if (prev >= lower)
		{
			SelectionIndex = unchecked((byte)prev);
			return lower;
		}
		byte bound = (SelectionFlags & 1) != 0
			? unchecked((byte)lower)
			: unchecked((byte)(SelectionUpperExclusive - 1));
		SelectionIndex = bound;
		return bound;
	}

	private static string[] CreateEmptyChatLog()
	{
		string[] rows = new string[30];
		Array.Fill(rows, string.Empty);
		return rows;
	}
}
