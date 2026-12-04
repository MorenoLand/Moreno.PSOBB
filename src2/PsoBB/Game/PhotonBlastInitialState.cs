using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// A photon-blast sub-object whose raw state the initializers write at the original dword offsets.
/// </summary>
public sealed class BlastSubObject
{
	/// <summary>Gets the raw object state (little-endian, indexed by byte offset).</summary>
	public byte[] State { get; } = new byte[404];

	/// <summary>Gets the vtable tag written at <c>+0x00</c> by <c>0x0067C674</c> (<c>off_B380C8</c>).</summary>
	public const uint SubObjectVtable = 0x00B380C8u;
}

/// <summary>
/// The shared state helpers of the photon-blast initializers (<c>0x006805C0</c>, <c>0x00680ED0</c>, <c>0x0067C674</c>,
/// <c>0x0068304C</c>, <c>0x00683780</c>, <c>0x006837A0</c>, <c>0x0068384C</c>).
/// </summary>
public static class BlastInitialState
{
	/// <summary>Gets the first scale triplet (<c>0x00A90520</c>): 1.0, 8.0, 1.5.</summary>
	[OriginalGlobal(0x00A90520)]
	public static float[] PrimaryScales { get; } = new float[3];

	/// <summary>Gets the second scale triplet (<c>0x00A90530</c>): 1.0, 8.0, 1.5.</summary>
	[OriginalGlobal(0x00A90530)]
	public static float[] SecondaryScales { get; } = new float[3];

	/// <summary>Gets the third scale triplet (<c>0x00A90540</c>): 1.0, 8.0, 1.5.</summary>
	[OriginalGlobal(0x00A90540)]
	public static float[] TertiaryScales { get; } = new float[3];

	/// <summary>Gets or sets the viewport scale flag (<c>0x00A90558</c>).</summary>
	[OriginalGlobal(0x00A90558)]
	public static int ViewportScale { get; set; }

	/// <summary>
	/// Resets all blast initial-state globals to zero.
	/// </summary>
	public static void ResetGlobals()
	{
		Array.Clear(PrimaryScales);
		Array.Clear(SecondaryScales);
		Array.Clear(TertiaryScales);
		ViewportScale = 0;
	}

	/// <summary>
	/// Writes the 1.0/8.0/1.5 scale triplet at <c>0x00A90520</c> (<c>0x0068304C</c>).
	/// </summary>
	[Original(0x0068304C)]
	public static void ResetPrimaryScales() => WriteScaleTriplet(PrimaryScales);

	/// <summary>
	/// Writes the 1.0/8.0/1.5 scale triplet at <c>0x00A90530</c> (<c>0x00683780</c>).
	/// </summary>
	[Original(0x00683780)]
	public static void ResetSecondaryScales() => WriteScaleTriplet(SecondaryScales);

	/// <summary>
	/// Writes the 1.0/8.0/1.5 scale triplet at <c>0x00A90540</c> (<c>0x006837A0</c>).
	/// </summary>
	[Original(0x006837A0)]
	public static void ResetTertiaryScales() => WriteScaleTriplet(TertiaryScales);

	/// <summary>
	/// Clears the viewport scale flag (<c>0x0068384C</c>).
	/// </summary>
	[Original(0x0068384C)]
	public static void ClearViewportScale()
	{
		ViewportScale = 0;
	}

	/// <summary>
	/// Zeroes the four dwords at <c>+0x180</c> of the sub-object (<c>0x006805C0</c>).
	/// </summary>
	[Original(0x006805C0)]
	public static void ClearViewportState(BlastSubObject subObject) => ClearViewportRange(subObject, 0x180);

	/// <summary>
	/// Zeroes the four dwords at <c>+0x184</c> of the sub-object (<c>0x00680ED0</c>).
	/// </summary>
	[Original(0x00680ED0)]
	public static void ClearSecondaryViewportState(BlastSubObject subObject) => ClearViewportRange(subObject, 0x184);

	private static void WriteScaleTriplet(float[] target)
	{
		target[0] = 1f;
		target[1] = 8f;
		target[2] = 1.5f;
	}

	private static void ClearViewportRange(BlastSubObject subObject, int offset)
	{
		ArgumentNullException.ThrowIfNull(subObject);
		Array.Clear(subObject.State, offset, 16);
	}

	/// <summary>
	/// Initializes a blast sub-object: writes the <c>off_B380C8</c> vtable tag and the field block at
	/// <c>+0xFC</c>..<c>+0x158</c> (<c>0x0067C674</c>). The original first links the global list object
	/// at <c>0x00ACA348</c> through <c>0x007A9E5C</c>, invoked here as <paramref name="linked"/>.
	/// </summary>
	[Original(0x0067C674)]
	public static void InitializeSubObject(BlastSubObject subObject, Action? linked = null)
	{
		ArgumentNullException.ThrowIfNull(subObject);
		linked?.Invoke();
		byte[] state = subObject.State;
		BinaryPrimitives.WriteUInt32LittleEndian(state.AsSpan(0x00), BlastSubObject.SubObjectVtable);
		void WriteDword(int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(state.AsSpan(offset), value);
		void WriteFloat(int offset, float value) => BinaryPrimitives.WriteSingleLittleEndian(state.AsSpan(offset), value);
		WriteDword(252, 0);
		WriteDword(256, 0);
		WriteFloat(336, 1f);
		WriteDword(312, 0);
		WriteDword(340, 0);
		WriteDword(328, 0);
		WriteDword(316, 0);
		BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(332), 0);
		WriteDword(320, 0);
		WriteDword(324, 0);
		for (int offset = 260; offset <= 288; offset += 4)
			WriteDword(offset, 0);
		WriteFloat(292, 1f);
		WriteDword(296, 0);
		WriteDword(300, 0);
		WriteFloat(304, 1f);
		WriteDword(308, 0);
	}
}
