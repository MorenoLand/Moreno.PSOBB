using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The map object whose vtable is <c>0xB1D2A0</c> (constructed by 0x00602080 on top of the shared object base
/// 0x005E959C). +0x240 is an on/off state and +0x244..+0x24C a scale vector (its render step 0x00601FC4
/// translates by +0x254 and scales by +0x244). Switched off, the scale is 1e-5 (practically invisible);
/// switched on, it is 1.0.
/// </summary>
public static class ToggleScaleObject
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1D2A0;

	/// <summary>The offset of the on/off state (0 off, 1 on).</summary>
	public const int StateOffset = 0x240;

	/// <summary>The offset of the scale vector's X component (float).</summary>
	public const int ScaleXOffset = 0x244;

	/// <summary>The offset of the scale vector's Y component (float).</summary>
	public const int ScaleYOffset = 0x248;

	/// <summary>The offset of the scale vector's Z component (float).</summary>
	public const int ScaleZOffset = 0x24C;

	/// <summary>The raw bits of 1.0f, the switched-on scale.</summary>
	public const int ShownScaleBits = 0x3F800000;

	/// <summary>The raw bits of 1e-5f, the switched-off scale.</summary>
	public const int HiddenScaleBits = 0x3727C5AC;

	/// <summary>
	/// The 0x00601F28 handler (vtable slot 12): when the state is 0, sets it to 1 and all three scale
	/// components to 1.0f; any other state is left untouched.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x260).</param>
	[Original(0x00601F28)]
	public static void Activate(Span<byte> instance)
	{
		if (BinaryPrimitives.ReadInt32LittleEndian(instance[StateOffset..]) != 0)
		{
			return;
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleZOffset..], ShownScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[StateOffset..], 1);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleYOffset..], ShownScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleXOffset..], ShownScaleBits);
	}

	/// <summary>
	/// The 0x00601F60 handler (vtable slot 13): when the state is 1, sets it to 0 and all three scale
	/// components to 1e-5f; any other state is left untouched.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x260).</param>
	[Original(0x00601F60)]
	public static void Deactivate(Span<byte> instance)
	{
		if (BinaryPrimitives.ReadInt32LittleEndian(instance[StateOffset..]) != 1)
		{
			return;
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleZOffset..], HiddenScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[StateOffset..], 0);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleYOffset..], HiddenScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleXOffset..], HiddenScaleBits);
	}
}
