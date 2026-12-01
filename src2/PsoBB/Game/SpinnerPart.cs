using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The 0x6C-byte model part whose vtable is <c>0xB1CF60</c> (constructed by 0x006015F8 on top of 0x005E43E8,
/// and registered by <see cref="SpinnerObject"/>'s constructor through the factory 0x00601570). Its render step
/// 0x00601628 rotates around the X axis by the angle at +0x28.
/// </summary>
public static class SpinnerPart
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1CF60;

	/// <summary>The offset of the X-axis roll angle in 16-bit turn units.</summary>
	public const int RollOffset = 0x28;

	/// <summary>The roll added per update.</summary>
	public const int RollStep = 0xCCC;

	/// <summary>
	/// The 0x00601564 update (vtable slot 4): adds 0xCCC to the 32-bit roll angle at +0x28 (wrapping, no mask).
	/// </summary>
	/// <param name="instance">The part's bytes (at least 0x2C).</param>
	[Original(0x00601564)]
	public static void AdvanceRoll(Span<byte> instance)
	{
		int roll = BinaryPrimitives.ReadInt32LittleEndian(instance[RollOffset..]);
		BinaryPrimitives.WriteInt32LittleEndian(instance[RollOffset..], unchecked(roll + RollStep));
	}
}
