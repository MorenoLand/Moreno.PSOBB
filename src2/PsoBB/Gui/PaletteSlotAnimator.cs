namespace PsoBB.Gui;

/// <summary>
/// Owns page selection indices used by <see cref="PaletteSlotAnimator"/> (<c>0x00A3B050</c>).
/// </summary>
public sealed class PaletteBarOwner
{
	/// <summary>Gets the base page indices indexed by <c>2 * CurrentPage</c> (<c>+0xAC</c>, stride 8 bytes per <see cref="CurrentPage"/>).</summary>
	public uint[] BasePages { get; } = new uint[8];

	/// <summary>Gets or sets the active palette bank index (<c>+0xEC</c>).</summary>
	public int CurrentPage { get; set; }
}

/// <summary>
/// Tracks position and fade progress for one visible HUD shortcut palette slot (<c>0x2C</c> bytes).
/// </summary>
public sealed class PaletteSlotView
{
	/// <summary>Gets or sets icon local X coordinate (<c>+0x00</c>).</summary>
	public float IconX { get; set; }

	/// <summary>Gets or sets icon local Y coordinate (<c>+0x04</c>).</summary>
	public float IconY { get; set; }

	/// <summary>Gets or sets screen anchor X coordinate (<c>+0x08</c>).</summary>
	public float ScreenX { get; set; }

	/// <summary>Gets or sets screen anchor Y coordinate (<c>+0x0C</c>).</summary>
	public float ScreenY { get; set; }

	/// <summary>Gets or sets normalized fade alpha (<c>+0x20</c>, <c>0..1</c>).</summary>
	public float FadeAlpha { get; set; }

	/// <summary>Gets or sets target slot index (<c>+0x24</c>).</summary>
	public uint SlotIndex { get; set; }

	/// <summary>Gets or sets animation flags (<c>+0x28</c>, bit 0 triggers fade-in).</summary>
	public uint Flags { get; set; }
}

/// <summary>
/// Updates screen positions and fade-in opacity for the four visible HUD palette shortcut slots (<c>0x0040F3AC</c>).
/// </summary>
public static class PaletteSlotAnimator
{
	/// <summary>Number of visible palette shortcut slots updated per tick.</summary>
	public const int SlotCount = 4;

	private const float HiddenCoordinate = -300.0f;
	private const float HiddenScreenX = -120.0f;
	private const float HiddenScreenY = -262.0f;
	private const float OriginX = 180.0f;
	private const float OriginY = 38.0f;
	private const float MaxFadeAlpha = 1.0f;
	private const float FadeStep = 1.0f / 15.0f;

	private static readonly (float X, float Y)[] SlotCoords =
	[
		(25.0f, 229.0f),
		(25.0f, 272.0f),
		(25.0f, 315.0f),
	];

	/// <summary>Gets or sets the owning palette bar controller (<c>0x00A3B050</c>).</summary>
	[OriginalGlobal(0x00A3B050)]
	public static PaletteBarOwner? Owner { get; set; }

	/// <summary>Gets the four animated HUD palette slot states (<c>0x00A3AE80</c>).</summary>
	[OriginalGlobal(0x00A3AE80)]
	public static PaletteSlotView[] Slots { get; } = [new(), new(), new(), new()];

	/// <summary>
	/// Resets all palette slot animator globals to clean defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		Owner = null;
		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i].IconX = 0.0f;
			Slots[i].IconY = 0.0f;
			Slots[i].ScreenX = 0.0f;
			Slots[i].ScreenY = 0.0f;
			Slots[i].FadeAlpha = 0.0f;
			Slots[i].SlotIndex = 0;
			Slots[i].Flags = 0;
		}
	}

	/// <summary>
	/// Computes slot visibility, icon/screen coordinates, and fade-in alpha across all four slots (<c>0x0040F3AC</c>).
	/// </summary>
	[Original(0x0040F3AC)]
	public static void Update()
	{
		PaletteBarOwner owner = Owner!;
		uint baseIndex = owner.BasePages[owner.CurrentPage * 2];

		for (int i = 0; i < SlotCount; i++)
		{
			PaletteSlotView slot = Slots[i];
			uint relIndex = unchecked(slot.SlotIndex - baseIndex);
			if (relIndex > 2)
			{
				slot.IconX = HiddenCoordinate;
				slot.IconY = HiddenCoordinate;
				slot.ScreenX = HiddenScreenX;
				slot.ScreenY = HiddenScreenY;
			}
			else
			{
				(float x, float y) = SlotCoords[relIndex];
				slot.IconX = x;
				slot.IconY = y;
				slot.ScreenX = OriginX + x;
				slot.ScreenY = OriginY + y;
			}

			if ((slot.Flags & 1u) != 0)
			{
				float nextAlpha = (float)(FadeStep + slot.FadeAlpha);
				if (MaxFadeAlpha <= nextAlpha)
					nextAlpha = MaxFadeAlpha;
				slot.FadeAlpha = nextAlpha;
			}
		}
	}
}
