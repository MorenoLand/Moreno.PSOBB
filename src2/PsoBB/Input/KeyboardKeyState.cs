namespace PsoBB.Input;

/// <summary>
/// The pressed-key list and its block flags used by <c>0x007BFE60</c>.
/// </summary>
/// <remarks>
/// The original list at <c>0x00A9CAA0</c> holds the count at offset two and the codes from offset
/// 133. <c>0x0078F414</c> rejects the list when the flag word at offset 152 carries either menu bit
/// <c>0x100000</c> or <c>0x200000</c>, the global bit at <c>0x00800000</c>, the IME bit
/// <c>0x400000</c>, or <c>0x8000000</c> while <c>0x00A9CAA1</c> is set.
/// </remarks>
public sealed class KeyboardKeyState
{
	/// <summary>The global scan flag at <c>0x00800000</c>.</summary>
	[OriginalGlobal(0x00800000)]
	public static uint GlobalScanFlag { get; set; }

	/// <summary>The IME flag at <c>0x00A9CAA1</c>.</summary>
	[OriginalGlobal(0x00A9CAA1)]
	public static byte ImeFlag { get; set; }

	/// <summary>The global keyboard state singleton anchored at <c>0x00A9CAA0</c>.</summary>
	[OriginalGlobal(0x00A9CAA0)]
	public static KeyboardKeyState Active { get; set; } = new();

	/// <summary>The offset of the first key code in the original structure.</summary>
	public const int KeyOffset = 133;

	/// <summary>Gets or sets the flag word at offset 152 (<c>+0x98</c>, aliased to <see cref="PressedBitmask"/>[2]).</summary>
	public uint Flags
	{
		get => PressedBitmask[2];
		set => PressedBitmask[2] = value;
	}

	/// <summary>Gets or sets the key count at offset two.</summary>
	public byte Count { get; set; }

	/// <summary>Gets the key codes from offset 133.</summary>
	public byte[] Keys { get; } = new byte[256];

	/// <summary>Gets the 256-bit pressed-key bitmask array stored at offset <c>0x90</c> (<c>8</c> 32-bit words).</summary>
	public uint[] PressedBitmask { get; } = new uint[8];

	/// <summary>Restores the two shared flags and resets <see cref="Active"/>.</summary>
	public static void Reset()
	{
		GlobalScanFlag = 0;
		ImeFlag = 0;
		Active = new KeyboardKeyState();
	}

	/// <summary>Returns whether either menu bit is set.</summary>
	/// <returns><see langword="true"/> when the list is blocked by the menu.</returns>
	[Original(0x0078F44C)]
	public bool HasMenuModifier => (Flags & 0x300000) != 0;

	/// <summary>Returns whether the global modifier mask intersects the flag word (<c>0x0078F46C</c> tests bit <c>0x00800000</c>).</summary>
	/// <returns><see langword="true"/> when the modifier bit blocks the list.</returns>
	[Original(0x0078F46C)]
	public bool HasGlobalModifier => ((GlobalScanFlag == 0 ? 0x00800000u : GlobalScanFlag) & Flags) != 0;

	/// <summary>Returns whether the IME bits block the list.</summary>
	/// <returns><see langword="true"/> when the list is blocked by the IME state.</returns>
	[Original(0x0078F484)]
	public bool HasImeModifier => (Flags & 0x400000) != 0 || (ImeFlag != 0 && (Flags & 0x8000000) != 0);

	/// <summary>Returns whether the key list is usable.</summary>
	/// <returns><see langword="true"/> when no block flag is set.</returns>
	[Original(0x0078F414)]
	public bool IsActive => !HasMenuModifier && !HasGlobalModifier && !HasImeModifier;

	/// <summary>Returns the key count.</summary>
	/// <returns>The byte at offset two.</returns>
	[Original(0x0078F3B8)]
	public int KeyCount => Count;

	/// <summary>
	/// Returns the key code at an index, or zero past the count.
	/// </summary>
	/// <param name="index">The zero-based index.</param>
	/// <returns>The stored code or zero.</returns>
	[Original(0x0078F3C0)]
	public byte GetKey(int index) => (uint)index < Count ? Keys[index] : (byte)0;

	/// <summary>
	/// Returns whether bit <paramref name="key"/> is set in <see cref="PressedBitmask"/> (<c>0x0078F380</c>).
	/// </summary>
	/// <param name="key">The scan code byte to test.</param>
	/// <returns><see langword="true"/> when the corresponding bit is set.</returns>
	[Original(0x0078F380)]
	public bool IsKeyBitSet(byte key) => (PressedBitmask[key >> 5] & (1u << (key & 0x1F))) != 0;

	/// <summary>
	/// Returns whether the key code is in the usable list.
	/// </summary>
	/// <param name="key">The key code to find.</param>
	/// <returns><see langword="true"/> when the code is present.</returns>
	[Original(0x007BFE60)]
	public bool IsKeyDown(byte key) => IsActive && ContainsKeyInList(key);

	/// <summary>Returns whether <paramref name="key"/> bit is set on <see cref="Active"/> (<c>0x007BFCE4</c>).</summary>
	[Original(0x007BFCE4)]
	public static bool IsActiveKeyBitSet(byte key) => Active.IsKeyBitSet(key);

	/// <summary>Returns whether <paramref name="key"/> is present in <see cref="Active"/>'s key list without modifier gating (<c>0x007BFFF8</c>).</summary>
	[Original(0x007BFFF8)]
	public static bool IsActiveKeyInList(byte key) => Active.ContainsKeyInList(key);

	/// <summary>Returns whether <see cref="Active"/> has either menu block bit set (<c>0x007C00C4</c>).</summary>
	[Original(0x007C00C4)]
	public static bool ActiveHasMenuModifier() => Active.HasMenuModifier;

	/// <summary>Returns whether <see cref="Active"/> has a global modifier block bit set (<c>0x007C00D0</c>).</summary>
	[Original(0x007C00D0)]
	public static bool ActiveHasGlobalModifier() => Active.HasGlobalModifier;

	/// <summary>Returns whether <see cref="Active"/> has an IME modifier block bit set (<c>0x007C00DC</c>).</summary>
	[Original(0x007C00DC)]
	public static bool ActiveHasImeModifier() => Active.HasImeModifier;

	private bool ContainsKeyInList(byte key)
	{
		int count = KeyCount;
		for (int index = 0; index < count; index++)
		{
			if (GetKey(index) == key)
				return true;
		}
		return false;
	}
}
