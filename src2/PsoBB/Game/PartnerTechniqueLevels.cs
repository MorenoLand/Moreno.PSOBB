using System.Buffers.Binary;

namespace PsoBB.Game;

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
