using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The partner technique-kind applier (<c>0x007AE924</c>): reads its flag word and level bytes and
/// applies the selected technique pair into the partner technique context through
/// <see cref="PartnerTechniqueLevels.SetLevel"/>.
/// </summary>
public sealed class PartnerTechniqueApplier
{
	/// <summary>Flag bit that applies technique pair 0/1 (<c>+0x34</c> bit 2).</summary>
	public const int FlagsPair01 = 0x4;

	/// <summary>Flag bit that applies technique pair 3/4 (<c>+0x34</c> bit 3).</summary>
	public const int FlagsPair34 = 0x8;

	/// <summary>Flag bit that applies technique pair 6/8 (<c>+0x34</c> bit 4).</summary>
	public const int FlagsPair68 = 0x10;

	/// <summary>Gets or sets the technique flag word at <c>+0x34</c>.</summary>
	public int Flags { get; set; }

	/// <summary>Gets or sets the first level byte at <c>+0x50</c>.</summary>
	public byte LevelA { get; set; }

	/// <summary>Gets or sets the second level byte at <c>+0x51</c>.</summary>
	public byte LevelB { get; set; }

	/// <summary>Gets or sets the partner technique context (the pointer chain
	/// <c>*(*(this + 0x78) + 0x94)</c> resolved by the caller).</summary>
	public byte[] Context { get; set; } = new byte[0x600];

	/// <summary>
	/// Applies the selected technique pair into <see cref="Context"/> and returns
	/// <see cref="LevelB"/> (<c>0x007AE924</c>).
	/// </summary>
	[Original(0x007AE924)]
	public byte Apply()
	{
		ArgumentNullException.ThrowIfNull(Context);
		byte[] context = Context;
		byte levelA = LevelA;
		if ((Flags & FlagsPair01) != 0)
		{
			PartnerTechniqueLevels.SetLevel(context, levelA, 0);
			PartnerTechniqueLevels.SetLevel(context, levelA, 1);
			context[1212] = levelA;
			context[1213] = levelA;
		}
		else if ((Flags & FlagsPair34) != 0)
		{
			PartnerTechniqueLevels.SetLevel(context, levelA, 3);
			PartnerTechniqueLevels.SetLevel(context, levelA, 4);
			context[1215] = levelA;
			context[1216] = levelA;
		}
		else if ((Flags & FlagsPair68) != 0)
		{
			PartnerTechniqueLevels.SetLevel(context, levelA, 6);
			PartnerTechniqueLevels.SetLevel(context, levelA, 8);
			context[1218] = levelA;
			context[1220] = levelA;
		}
		PartnerTechniqueLevels.SetLevel(context, LevelB, 15);
		PartnerTechniqueLevels.SetLevel(context, LevelB, 16);
		context[1227] = LevelB;
		context[1228] = LevelB;
		return LevelB;
	}
}

/// <summary>
/// The partner technique-level table: the clamped level setter and its byte helpers
/// (<c>0x00699FD8</c>, <c>0x006ACF64</c>, <c>0x006AD1CC</c>). The context is the raw partner
/// state: the run mode s16 at <c>+0x32C</c>, the level store at <c>+0x460 + index + 0x48</c>, the
/// clamp thresholds at <c>+0x460 + index + 0x5C</c>.
/// </summary>
public static class PartnerTechniqueLevels
{
	/// <summary>Offset of the level store inside the partner context (<c>+0x460</c>).</summary>
	public const int LevelStoreOffset = 0x460;

	/// <summary>Offset added to the store index when writing a level (<c>+0x48</c>).</summary>
	public const int StoreIndexOffset = 0x48;

	/// <summary>Offset of the clamp threshold byte inside the store (<c>+0x5C</c>).</summary>
	public const int ThresholdIndexOffset = 0x5C;

	/// <summary>Offset of the run mode s16 inside the partner context (<c>+0x32C</c>).</summary>
	public const int ModeOffset = 0x32C;

	/// <summary>The run mode that enables the threshold clamp.</summary>
	public const short ClampMode = 3;

	/// <summary>
	/// Writes <paramref name="level"/> into <paramref name="context"/> at
	/// <c>index + 0x48</c> and returns it (<c>0x006ACF64</c>).
	/// </summary>
	[Original(0x006ACF64)]
	public static byte WriteLevel(byte[] context, short index, byte level)
	{
		ArgumentNullException.ThrowIfNull(context);
		context[index + StoreIndexOffset] = level;
		return level;
	}

	/// <summary>
	/// Returns <see langword="true"/> when <paramref name="level"/> is the unset sentinel 255
	/// (<c>0x006AD1CC</c>).
	/// </summary>
	[Original(0x006AD1CC)]
	public static bool IsUnsetLevel(byte level)
	{
		return level == 255;
	}

	/// <summary>
	/// Clamps <paramref name="level"/> to the stored threshold at <c>index + 0x5C</c> while the run
	/// mode is 3 and the level is not the unset sentinel, then writes the effective level into the
	/// store and returns it (<c>0x00699FD8</c>).
	/// </summary>
	[Original(0x00699FD8)]
	public static byte SetLevel(byte[] context, byte level, short index)
	{
		ArgumentNullException.ThrowIfNull(context);
		byte effective = level;
		if (BinaryPrimitives.ReadInt16LittleEndian(context.AsSpan(ModeOffset)) == ClampMode && !IsUnsetLevel(level))
		{
			byte threshold = context[LevelStoreOffset + index + ThresholdIndexOffset];
			if (level > threshold)
				effective = threshold;
		}
		int storeOffset = LevelStoreOffset + index + StoreIndexOffset;
		context[storeOffset] = effective;
		return effective;
	}
}
