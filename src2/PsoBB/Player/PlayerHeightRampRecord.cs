using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callee of the player height ramp record (<see cref="PlayerHeightRampRecord"/>).</summary>
public interface IPlayerHeightRampRecordHost
{
	/// <summary>
	/// The entity's virtual function at vtable +0x10C (read into <paramref name="function"/>), called with <paramref name="mode"/>
	/// and a three-float output vector (thiscall, two arguments, ret 8).
	/// </summary>
	void ReadEntityVector(uint entity, uint function, uint mode, Span<float> result);
}

/// <summary>
/// The height ramp record at player +0x6D4: the product (+0) of the height offset (+4) and the ramp factor (+8).
/// </summary>
public static class PlayerHeightRampRecord
{
	/// <summary>The lower clamp of the height offset (<c>0x0093C9E0</c>, -4.0).</summary>
	public const uint OffsetFloorConstant = 0x0093C9E0;

	/// <summary>The upper clamp of the height offset (<c>0x0093C9E4</c>, 3.0).</summary>
	public const uint OffsetCeilingConstant = 0x0093C9E4;

	/// <summary>The base of the height offset (<c>0x0093C9E8</c>, 1.0).</summary>
	public const uint OffsetBaseConstant = 0x0093C9E8;

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The 0x00698524 update: stores the height offset times the ramp factor at +0.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00698524)]
	public static void RecomputeProduct(uint instance, INativeMemory memory)
	{
		float product = (float)((double)ReadFloat(memory, instance + 4) * ReadFloat(memory, instance + 8));
		memory.WriteUInt32(instance, BitConverter.SingleToUInt32Bits(product));
	}

	/// <summary>The 0x00698530 capture: the offset is 1 minus the vector's y from the entity's mode-1 virtual plus the entity's y (+0x3C), clamped to -4..3.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="entity">The entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00698530)]
	public static void CaptureHeightOffset(uint instance, uint entity, INativeMemory memory, IPlayerHeightRampRecordHost host)
	{
		Span<float> vector = stackalloc float[3];
		host.ReadEntityVector(entity, memory.ReadUInt32(memory.ReadUInt32(entity) + 0x10C), 1, vector);
		double offset = (double)ReadFloat(memory, OffsetBaseConstant) - vector[1] + ReadFloat(memory, entity + 0x3C);
		double ceiling = ReadFloat(memory, OffsetCeilingConstant);
		double floor = ReadFloat(memory, OffsetFloorConstant);
		if (!(ceiling > offset))
			offset = ceiling;
		if (floor >= offset)
			offset = floor;
		memory.WriteUInt32(instance + 4, BitConverter.SingleToUInt32Bits((float)offset));
	}
}
