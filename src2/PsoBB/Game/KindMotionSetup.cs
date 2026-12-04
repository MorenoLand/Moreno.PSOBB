using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The per-kind motion setup an object runs when it is given its source record: some kinds get a fixed
/// flag, and four kinds take a motion table from the record and seed their motion state block.
/// </summary>
public static class KindMotionSetup
{
	/// <summary>Offset of the object's kind byte.</summary>
	public const int KindOffset = 0x440;

	/// <summary>Offset of the object's 32-bit state flags.</summary>
	public const int FlagsOffset = 0x484;

	/// <summary>Offset of the motion table pointer taken from the source record.</summary>
	public const int MotionTableOffset = 0x4FC;

	/// <summary>Offset of the 16-bit motion length.</summary>
	public const int MotionLengthOffset = 0x500;

	/// <summary>Offset of the 16-bit motion position.</summary>
	public const int MotionPositionOffset = 0x502;

	/// <summary>Offset of the first motion mode byte.</summary>
	public const int MotionModeOffset = 0x504;

	/// <summary>Offset of the second motion mode byte.</summary>
	public const int MotionStepOffset = 0x505;

	/// <summary>Flag set for the kinds listed in <see cref="HasFixedFlag"/>.</summary>
	public const uint FixedKindFlag = 0x400u;

	/// <summary>Flag set once the motion state block has been seeded.</summary>
	public const uint MotionSeededFlag = 0x1000000u;

	/// <summary>
	/// Returns whether <paramref name="kind"/> is one of the kinds (0x03, 0x08, 0x18, 0x36, 0x38, 0x62, 0x89, 0xA0)
	/// that receive <see cref="FixedKindFlag"/>.
	/// </summary>
	/// <param name="kind">The object's kind byte.</param>
	/// <returns><see langword="true"/> for a flagged kind.</returns>
	public static bool HasFixedFlag(byte kind) => kind is 0x03 or 0x08 or 0x18 or 0x36 or 0x38 or 0x62 or 0x89 or 0xA0;

	/// <summary>
	/// Applies the kind-specific setup at 0x00604EF8. Nothing happens when <paramref name="source"/> is zero.
	/// Otherwise the flagged kinds get <see cref="FixedKindFlag"/>; kinds 0x1A, 0x1B and 0x21 copy the pointer at
	/// <c>+0x2C</c> of the record that <paramref name="source"/> points to into the motion table field, while kind
	/// 0x9D copies the dword at <c>+0x30</c> of that pointer; those four kinds then seed the motion length,
	/// position and mode bytes and set <see cref="MotionSeededFlag"/>.
	/// </summary>
	/// <param name="self">The object (at least 0x506 bytes).</param>
	/// <param name="source">The native address of the source object, or zero.</param>
	/// <param name="memory">The native memory holding the source object and its record.</param>
	[Original(0x00604EF8)]
	public static void Apply(Span<byte> self, uint source, INativeMemory memory)
	{
		if (source == 0)
			return;
		byte kind = self[KindOffset];
		if (HasFixedFlag(kind))
			SetFlags(self, FixedKindFlag);
		switch (kind)
		{
			case 0x1B:
				Seed(self, RecordTable(source, memory), 2, true, 1, 2);
				break;
			case 0x21:
				Seed(self, RecordTable(source, memory), 0x23, false, 0, 0x23);
				break;
			case 0x9D:
				Seed(self, memory.ReadUInt32(unchecked(RecordTable(source, memory) + 0x30)), 0x10, true, 0, 4);
				break;
			case 0x1A:
				Seed(self, RecordTable(source, memory), 2, true, 1, 1);
				break;
		}
	}

	private static uint RecordTable(uint source, INativeMemory memory) => memory.ReadUInt32(unchecked(memory.ReadUInt32(source) + 0x2C));

	private static void Seed(Span<byte> self, uint table, ushort length, bool resetPosition, byte mode, byte step)
	{
		BinaryPrimitives.WriteUInt32LittleEndian(self[MotionTableOffset..], table);
		BinaryPrimitives.WriteUInt16LittleEndian(self[MotionLengthOffset..], length);
		if (resetPosition)
			BinaryPrimitives.WriteUInt16LittleEndian(self[MotionPositionOffset..], 0);
		self[MotionModeOffset] = mode;
		self[MotionStepOffset] = step;
		SetFlags(self, MotionSeededFlag);
	}

	private static void SetFlags(Span<byte> self, uint flags)
	{
		uint current = BinaryPrimitives.ReadUInt32LittleEndian(self[FlagsOffset..]);
		BinaryPrimitives.WriteUInt32LittleEndian(self[FlagsOffset..], current | flags);
	}
}
