using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The map object whose vtable is <c>0xB1CE60</c> (constructed by 0x00601508 on top of the shared object base
/// 0x005E959C). It spins around its X axis: +0x240 is the angle (16-bit turn units, advanced by the speed and
/// wrapped by 0x005DD6D0), +0x244 the signed speed per frame (0xCCC at rest, 0x3333 at most), +0x248 a frame
/// counter, and +0x24C a flag that 0x006012D8 clears when the fast spin fires its effect and that a 30-frame
/// delayed callback (<see cref="MarkEffectReady"/>) sets again.
/// </summary>
public static class SpinnerObject
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1CE60;

	/// <summary>The offset of the spin angle.</summary>
	public const int AngleOffset = 0x240;

	/// <summary>The offset of the signed spin speed per frame.</summary>
	public const int SpeedOffset = 0x244;

	/// <summary>The offset of the frame counter used to pace the speed-up.</summary>
	public const int FrameCounterOffset = 0x248;

	/// <summary>The offset of the effect-ready flag.</summary>
	public const int EffectReadyOffset = 0x24C;

	/// <summary>The speed below which <see cref="SpinUp"/> keeps accelerating.</summary>
	public const int MaximumSpeed = 0x3333;

	/// <summary>The speed above which <see cref="SpinDown"/> keeps decelerating.</summary>
	public const int RestingSpeed = 0xCCC;

	/// <summary>The speed change per step.</summary>
	public const int SpeedStep = 0xB6;

	/// <summary>
	/// The 0x00601248 delayed callback (cdecl, scheduled by 0x006012D8 for 30 frames later): when the object
	/// pointer is not null it sets the effect-ready flag at +0x24C to 1.
	/// </summary>
	/// <param name="instance">The object's bytes, or null for a null pointer.</param>
	[Original(0x00601248)]
	public static void MarkEffectReady(byte[]? instance)
	{
		if (instance is not null)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(EffectReadyOffset), 1);
		}
	}

	/// <summary>
	/// The 0x00601290 handler (vtable slot 12): increments the frame counter and, on every fourth frame (counter
	/// low two bits zero), adds 0xB6 to the speed while it is (signed) below 0x3333.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x250).</param>
	[Original(0x00601290)]
	public static void SpinUp(Span<byte> instance)
	{
		uint counter = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(instance[FrameCounterOffset..]) + 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance[FrameCounterOffset..], counter);
		if ((counter & 3) != 0)
		{
			return;
		}
		int speed = BinaryPrimitives.ReadInt32LittleEndian(instance[SpeedOffset..]);
		if (speed < MaximumSpeed)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance[SpeedOffset..], unchecked(speed + SpeedStep));
		}
	}

	/// <summary>
	/// The 0x006012BC handler (vtable slot 13): subtracts 0xB6 from the speed while it is (signed) above 0xCCC.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x250).</param>
	[Original(0x006012BC)]
	public static void SpinDown(Span<byte> instance)
	{
		int speed = BinaryPrimitives.ReadInt32LittleEndian(instance[SpeedOffset..]);
		if (speed > RestingSpeed)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance[SpeedOffset..], unchecked(speed - SpeedStep));
		}
	}
}
