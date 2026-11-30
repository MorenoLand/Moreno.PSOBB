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

	/// <summary>The flag indexes 0x006BB518 resets, from the -1 terminated table at <c>0x96A0CC</c>.</summary>
	public static readonly int[] ResetIndexes = [44, 45, 46, 70, 71, 72, 151, 152, 153, 154];

	/// <summary>The 0x006BB320 local flag set with the player in eax and the index in edx.</summary>
	[Original(0x006BB320)]
	public static void SetLocalForPlayer(int player, int index, byte[] flags) => SetLocal(index, player, flags);

	/// <summary>The 0x006BB318 entry that loads the player and index from the stack and falls into 0x006BB320.</summary>
	[Original(0x006BB318)]
	public static void SetLocalForPlayerFromStack(int player, int index, byte[] flags) => SetLocalForPlayer(player, index, flags);

	/// <summary>The 0x006BB3D8 local flag clear with the player in eax and the index in edx.</summary>
	[Original(0x006BB3D8)]
	public static void ClearLocalForPlayer(int player, int index, byte[] flags) => ClearLocal(index, player, flags);

	/// <summary>The 0x006BB3D0 entry that loads the player and index from the stack and falls into 0x006BB3D8.</summary>
	[Original(0x006BB3D0)]
	public static void ClearLocalForPlayerFromStack(int player, int index, byte[] flags) => ClearLocalForPlayer(player, index, flags);

	/// <summary>The 0x006BB450 flag read for an explicit player: 1, 0 or -1 when out of range.</summary>
	[Original(0x006BB450)]
	public static int GetForPlayer(int player, int index, byte[] flags) => Get(index, player, flags);

	/// <summary>
	/// The 0x006BB2DC flag set for an explicit player: in <see cref="NetworkSceneMode"/> sends (0x6B9B84) the low
	/// word of <paramref name="index"/>, 0 and <paramref name="player"/>; otherwise sets the flag locally.
	/// </summary>
	[Original(0x006BB2DC)]
	public static void SetForPlayer(int player, int index, byte[] flags, Func<int> getSceneMode, Action<int, int, int> send)
	{
		ArgumentNullException.ThrowIfNull(getSceneMode);
		ArgumentNullException.ThrowIfNull(send);
		if (getSceneMode() == NetworkSceneMode)
		{
			send((ushort)index, 0, player);
			return;
		}
		SetLocalForPlayer(player, index, flags);
	}

	/// <summary>
	/// The 0x006BB394 flag clear for an explicit player: in <see cref="NetworkSceneMode"/> sends (0x6B9B84) the low
	/// word of <paramref name="index"/>, 1 and <paramref name="player"/>; otherwise clears the flag locally.
	/// </summary>
	[Original(0x006BB394)]
	public static void ClearForPlayer(int player, int index, byte[] flags, Func<int> getSceneMode, Action<int, int, int> send)
	{
		ArgumentNullException.ThrowIfNull(getSceneMode);
		ArgumentNullException.ThrowIfNull(send);
		if (getSceneMode() == NetworkSceneMode)
		{
			send((ushort)index, 1, player);
			return;
		}
		ClearLocalForPlayer(player, index, flags);
	}

	/// <summary>
	/// The 0x006BB518 reset: for each of <see cref="ResetIndexes"/>, sends (0x6B9B44) the index with 1 in
	/// <see cref="NetworkSceneMode"/> (asked again per index) or clears it locally for <paramref name="player"/>.
	/// </summary>
	[Original(0x006BB518)]
	public static void ResetListedFlags(int player, byte[] flags, Func<int> getSceneMode, Action<int, int> send)
	{
		ArgumentNullException.ThrowIfNull(getSceneMode);
		ArgumentNullException.ThrowIfNull(send);
		foreach (int index in ResetIndexes)
		{
			if (getSceneMode() == NetworkSceneMode)
			{
				send((ushort)index, 1);
			}
			else
			{
				ClearLocal(index, player, flags);
			}
		}
	}

	/// <summary>
	/// The 0x006BB4D8 save: does nothing when 0x6DC358 returns 1; otherwise runs 0x6CC6CC when <c>0xA95624</c> is
	/// set and copies the bitsets into system record 0 (0x6C1BD4) at +0x18.
	/// </summary>
	[Original(0x006BB4D8)]
	public static void SaveToDefaultSystemRecord(byte[] flags, Func<int> getOnlineState, int pendingFile, Action refresh, Func<int, byte[]?> getSystemRecord)
	{
		ArgumentNullException.ThrowIfNull(getOnlineState);
		ArgumentNullException.ThrowIfNull(refresh);
		if (getOnlineState() == 1)
		{
			return;
		}
		if (pendingFile != 0)
		{
			refresh();
		}
		SaveToSystemRecord(0, flags, getSystemRecord);
	}

	/// <summary>The 0x006BB7E4 clear: zeroes all four bitsets (0x86B688).</summary>
	[Original(0x006BB7E4)]
	public static void ClearAll(byte[] flags)
	{
		ArgumentNullException.ThrowIfNull(flags);
		flags.AsSpan(0, PlayerCount * BytesPerPlayer).Clear();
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
