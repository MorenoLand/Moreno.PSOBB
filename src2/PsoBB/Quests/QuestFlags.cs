using System.Buffers.Binary;

namespace PsoBB.Quests;

/// <summary>
/// The quest flag bitsets at <c>0xA95680</c>: 0x400 flags per player for four players (0x80 bytes each, the
/// player picked by <c>0xA9CD68</c>), stored most significant bit first.
/// </summary>
public static class QuestFlags
{
	/// <summary>Flags per player.</summary>
	public const int FlagCount = 0x400;

	/// <summary>Players with a bitset.</summary>
	public const int PlayerCount = 4;

	/// <summary>Bytes per player bitset.</summary>
	public const int BytesPerPlayer = FlagCount / 8;

	/// <summary>The scene mode (0x7A61A4) in which flag changes are sent instead of applied.</summary>
	public const int NetworkSceneMode = 11;

	/// <summary>Offset of the bitset copy in the system record.</summary>
	public const int SystemRecordOffset = 0x18;

	/// <summary>
	/// The 0x006BB0D8 save: copies (0x86B6B8) all four bitsets into the system record (0x6C1BD4 on the low word
	/// of <paramref name="id"/>) at +0x18, when there is one.
	/// </summary>
	[Original(0x006BB0D8)]
	public static void SaveToSystemRecord(int id, byte[] flags, Func<int, byte[]?> getSystemRecord)
	{
		ArgumentNullException.ThrowIfNull(flags);
		ArgumentNullException.ThrowIfNull(getSystemRecord);
		byte[]? record = getSystemRecord((ushort)id);
		if (record is null)
		{
			return;
		}
		flags.AsSpan(0, PlayerCount * BytesPerPlayer).CopyTo(record.AsSpan(SystemRecordOffset));
	}

	/// <summary>
	/// The 0x006BB100 flag set: in <see cref="NetworkSceneMode"/> sends (0x6B9B44) the low word of
	/// <paramref name="index"/> with 0; otherwise sets the flag locally.
	/// </summary>
	[Original(0x006BB100)]
	public static void Set(int index, int player, byte[] flags, Func<int> getSceneMode, Action<int, int> send)
	{
		ArgumentNullException.ThrowIfNull(getSceneMode);
		ArgumentNullException.ThrowIfNull(send);
		if (getSceneMode() == NetworkSceneMode)
		{
			send((ushort)index, 0);
			return;
		}
		SetLocal(index, player, flags);
	}

	/// <summary>The 0x006BB130 local flag set: ignores an index outside 0..0x3FF or a player outside 0..3.</summary>
	[Original(0x006BB130)]
	public static void SetLocal(int index, int player, byte[] flags)
	{
		ArgumentNullException.ThrowIfNull(flags);
		if (Locate(index, player) is (int offset, byte mask))
		{
			flags[offset] |= mask;
		}
	}

	/// <summary>
	/// The 0x006BB1A8 flag clear: in <see cref="NetworkSceneMode"/> sends (0x6B9B44) the low word of
	/// <paramref name="index"/> with 1; otherwise clears the flag locally.
	/// </summary>
	[Original(0x006BB1A8)]
	public static void Clear(int index, int player, byte[] flags, Func<int> getSceneMode, Action<int, int> send)
	{
		ArgumentNullException.ThrowIfNull(getSceneMode);
		ArgumentNullException.ThrowIfNull(send);
		if (getSceneMode() == NetworkSceneMode)
		{
			send((ushort)index, 1);
			return;
		}
		ClearLocal(index, player, flags);
	}

	/// <summary>The 0x006BB1D8 local flag clear: ignores an index outside 0..0x3FF or a player outside 0..3.</summary>
	[Original(0x006BB1D8)]
	public static void ClearLocal(int index, int player, byte[] flags)
	{
		ArgumentNullException.ThrowIfNull(flags);
		if (Locate(index, player) is (int offset, byte mask))
		{
			flags[offset] &= (byte)~mask;
		}
	}

	/// <summary>The 0x006BB254 flag read: 1 or 0, or -1 for an index outside 0..0x3FF or a player outside 0..3.</summary>
	[Original(0x006BB254)]
	public static int Get(int index, int player, byte[] flags)
	{
		ArgumentNullException.ThrowIfNull(flags);
		return Locate(index, player) is (int offset, byte mask) ? ((flags[offset] & mask) != 0 ? 1 : 0) : -1;
	}

	private static (int Offset, byte Mask)? Locate(int index, int player)
	{
		if (index is < 0 or >= FlagCount || player is < 0 or >= PlayerCount)
		{
			return null;
		}
		return (player * BytesPerPlayer + index / 8, (byte)(0x80 >> (index % 8)));
	}
}
