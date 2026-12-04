using System.Buffers.Binary;

namespace PsoBB.Enemy;

/// <summary>
/// Small virtual methods shared by the enemy class family whose vtables live at <c>0x00B1D580..0x00B24900</c>.
/// The enemy object is modelled as raw bytes; <c>this</c> is the first parameter.
/// </summary>
public static class EnemyModeSlots
{
	/// <summary>Byte offset of the signed 16-bit behaviour mode word.</summary>
	public const int ModeOffset = 0x32E;

	/// <summary>Byte offset of the 16-bit word cleared whenever the mode changes (mode step/timer).</summary>
	public const int ModeStepOffset = 0x330;

	/// <summary>Byte offset of the 32-bit variant flag; a value of <c>1</c> picks mode <c>2</c> in <see cref="EnsureActiveMode"/>.</summary>
	public const int VariantOffset = 0x370;

	/// <summary>Byte offset of the 16-bit motion selector written by the slot <c>0x168</c> overrides.</summary>
	public const int MotionSelectorOffset = 0xB8;

	/// <summary>Vtable byte offset of the "mode changed" virtual invoked with argument <c>0</c>.</summary>
	public const int ModeChangedSlot = 0x168;

	/// <summary>The constant read by <see cref="ZeroValue"/> from <c>0x0092F1E8</c> (<c>0.0f</c>).</summary>
	public const float ZeroConstant = 0.0f;

	/// <summary>
	/// Returns the object to mode <c>0</c> (<c>0x0060725C</c>): when the mode word is non-zero, clears the mode and
	/// mode-step words and calls the slot <c>0x168</c> virtual with argument <c>0</c>; otherwise does nothing.
	/// </summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="modeChanged">The slot <c>0x168</c> virtual, called as <c>this-&gt;slot168(argument)</c>.</param>
	[Original(0x0060725C)]
	public static void ResetMode(Span<byte> enemy, Action<int> modeChanged)
	{
		ArgumentNullException.ThrowIfNull(modeChanged);
		if (BinaryPrimitives.ReadInt16LittleEndian(enemy[ModeOffset..]) == 0)
			return;
		BinaryPrimitives.WriteInt16LittleEndian(enemy[ModeOffset..], 0);
		BinaryPrimitives.WriteInt16LittleEndian(enemy[ModeStepOffset..], 0);
		modeChanged(0);
	}

	/// <summary>
	/// Makes sure the object is in one of the active modes <c>1..3</c> (<c>0x00607284</c>): when the signed mode word
	/// is outside that range it becomes <c>2</c> if the variant flag at <c>+0x370</c> equals <c>1</c>, else <c>1</c>;
	/// the mode-step word is cleared and the slot <c>0x168</c> virtual is called with argument <c>0</c>.
	/// </summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <param name="modeChanged">The slot <c>0x168</c> virtual, called as <c>this-&gt;slot168(argument)</c>.</param>
	[Original(0x00607284)]
	public static void EnsureActiveMode(Span<byte> enemy, Action<int> modeChanged)
	{
		ArgumentNullException.ThrowIfNull(modeChanged);
		int mode = BinaryPrimitives.ReadInt16LittleEndian(enemy[ModeOffset..]);
		if (mode > 0 && mode <= 3)
			return;
		short next = BinaryPrimitives.ReadInt32LittleEndian(enemy[VariantOffset..]) == 1 ? (short)2 : (short)1;
		BinaryPrimitives.WriteInt16LittleEndian(enemy[ModeOffset..], next);
		BinaryPrimitives.WriteInt16LittleEndian(enemy[ModeStepOffset..], 0);
		modeChanged(0);
	}

	/// <summary>
	/// Slot <c>0x168</c> override (<c>0x006074A0</c>): sets the motion selector word at <c>+0xB8</c> to <c>1</c> when the
	/// mode is <c>2</c> and to <c>0</c> otherwise. The stack argument is ignored.
	/// </summary>
	/// <param name="enemy">The enemy object bytes.</param>
	/// <returns>The value written (the original's <c>eax</c>).</returns>
	[Original(0x006074A0)]
	public static int SelectMotionForMode(Span<byte> enemy)
	{
		int value = BinaryPrimitives.ReadInt16LittleEndian(enemy[ModeOffset..]) == 2 ? 1 : 0;
		BinaryPrimitives.WriteUInt16LittleEndian(enemy[MotionSelectorOffset..], (ushort)value);
		return value;
	}

	/// <summary>
	/// Virtual stub (<c>0x00607788</c>) that ignores its six stack arguments and returns the float constant at
	/// <c>0x0092F1E8</c>, which is <c>0.0f</c>.
	/// </summary>
	/// <returns>Always <see cref="ZeroConstant"/>.</returns>
	[Original(0x00607788)]
	public static float ZeroValue() => ZeroConstant;
}
