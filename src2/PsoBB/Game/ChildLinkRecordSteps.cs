using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The helpers of the object whose linked child record sits at +0x33C: the tuning constant setup and the two resets that zero the object's turn
/// angles and refresh the child's position, scale and mode words.
/// </summary>
public static class ChildLinkRecordSteps
{
	/// <summary>The first tuning float (set to 1).</summary>
	public const uint ParameterOne = 0x00A8F14C;

	/// <summary>The second tuning float (set to 8).</summary>
	public const uint ParameterTwo = 0x00A8F150;

	/// <summary>The third tuning float (set to 1.5).</summary>
	public const uint ParameterThree = 0x00A8F154;

	/// <summary>The offset of the child record pointer.</summary>
	public const uint ChildOffset = 0x33C;

	/// <summary>The 0x006384B8 constant setup: stores the tuning floats 1, 8 and 1.5 in <see cref="ParameterOne"/>, <see cref="ParameterTwo"/> and <see cref="ParameterThree"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006384B8)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(ParameterOne, 0x3F800000);
		memory.WriteUInt32(ParameterTwo, 0x41000000);
		memory.WriteUInt32(ParameterThree, 0x3FC00000);
	}

	/// <summary>
	/// The 0x006384D8 reset: zeroes the three turn angles (+0x5C..+0x64), copies the position (+0x38..) to the child (+0x1C..), sets both child
	/// scale words (+0x10, +0xC) to the scale at +0x6C, the child count (+0x14) to 1 and its mode (+0x18) to 0x18002.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006384D8)]
	public static void ResetUniform(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x60, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		CopyPosition(instance, memory);
		memory.WriteUInt32(memory.ReadUInt32(instance + ChildOffset) + 0x10, memory.ReadUInt32(instance + 0x6C));
		memory.WriteUInt32(memory.ReadUInt32(instance + ChildOffset) + 0x0C, memory.ReadUInt32(instance + 0x6C));
		WriteChildMode(instance, memory);
	}

	/// <summary>
	/// The 0x00638530 reset: zeroes the first and third turn angles (+0x5C, +0x64), copies the position to the child, sets its scale words from
	/// +0x68 (+0x10) and +0x70 (+0xC), the child count to 1 and its mode to 0x18002.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00638530)]
	public static void ResetSplit(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x64, 0);
		CopyPosition(instance, memory);
		memory.WriteUInt32(memory.ReadUInt32(instance + ChildOffset) + 0x10, memory.ReadUInt32(instance + 0x68));
		memory.WriteUInt32(memory.ReadUInt32(instance + ChildOffset) + 0x0C, memory.ReadUInt32(instance + 0x70));
		WriteChildMode(instance, memory);
	}

	private static void CopyPosition(uint instance, INativeMemory memory)
	{
		uint child = memory.ReadUInt32(instance + ChildOffset);
		memory.WriteUInt32(child + 0x1C, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(child + 0x20, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(child + 0x24, memory.ReadUInt32(instance + 0x40));
	}

	private static void WriteChildMode(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(memory.ReadUInt32(instance + ChildOffset) + 0x14, 1);
		memory.WriteUInt32(memory.ReadUInt32(instance + ChildOffset) + 0x18, 0x18002);
	}
}
