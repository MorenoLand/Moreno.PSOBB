using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;

namespace PsoBB.Game;

/// <summary>
/// The script text commands (<c>0x006B94A0</c>..<c>0x006B9550</c>): each appends UTF-16 text at the text cursor
/// global (<c>0xA95510</c>), modelled as a byte offset into <c>buffer</c>. The absorbed CRT <c>wcslen</c>,
/// <c>wcscpy</c> and <c>swprintf</c> are replaced by .NET string handling.
/// </summary>
public static class ScriptTextCommands
{
	/// <summary>The fallback name at <c>0x9699BC</c>.</summary>
	public const string ErrorName = "Error Name";

	/// <summary>The fallback job at <c>0x9699D4</c>.</summary>
	public const string ErrorJob = "Error Job";

	/// <summary>
	/// The 0x006B94CC append: copies <paramref name="text"/> and its terminator to the cursor and advances the
	/// cursor by the text's length in bytes (the terminator stays in place for the next append to overwrite).
	/// </summary>
	[Original(0x006B94CC)]
	public static void AppendText(string text, byte[] buffer, int[] cursor)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(buffer);
		ArgumentNullException.ThrowIfNull(cursor);
		int length = text.IndexOf('\0', StringComparison.Ordinal) is int end and >= 0 ? end : text.Length;
		int offset = cursor[0];
		for (int k = 0; k < length; k++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(offset + k * 2), text[k]);
		}
		BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(offset + length * 2), 0);
		cursor[0] = offset + length * 2;
	}

	/// <summary>
	/// The 0x006B94A0 name append: appends the name the thiscall 0x6936B4 gives for the target slot (0x68D5A8 on
	/// <c>0xA9C4F4</c>), or <see cref="ErrorName"/> without a slot.
	/// </summary>
	[Original(0x006B94A0)]
	public static void AppendTargetName(byte[] targetIdCell, byte[] buffer, int[] cursor, Func<int, byte[]?> findSlot, Func<byte[], string> getName)
	{
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(getName);
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		AppendText(slot is null ? ErrorName : getName(slot), buffer, cursor);
	}

	/// <summary>
	/// The 0x006B94F4 job append: appends the class-type name 0x7930FC gives for the target slot's (0x68D5A8 on
	/// <c>0xA9C4F4</c>) flags at +0x964, or <see cref="ErrorJob"/> without a slot.
	/// </summary>
	[Original(0x006B94F4)]
	public static void AppendTargetJob(byte[] targetIdCell, byte[] buffer, int[] cursor, Func<int, byte[]?> findSlot, Func<int, string> getClassTypeName)
	{
		ArgumentNullException.ThrowIfNull(targetIdCell);
		ArgumentNullException.ThrowIfNull(findSlot);
		ArgumentNullException.ThrowIfNull(getClassTypeName);
		byte[]? slot = findSlot(BinaryPrimitives.ReadInt32LittleEndian(targetIdCell.AsSpan(0)));
		AppendText(slot is null ? ErrorJob : getClassTypeName(BinaryPrimitives.ReadInt32LittleEndian(slot.AsSpan(0x964))), buffer, cursor);
	}

	/// <summary>
	/// The 0x006B9524 clock append: appends <c>swprintf("%02d:%02d", 1, 12)</c>.
	/// </summary>
	[Original(0x006B9524)]
	public static void AppendFixedClock(byte[] buffer, int[] cursor) =>
		AppendText(string.Create(CultureInfo.InvariantCulture, $"{1:D2}:{12:D2}"), buffer, cursor);

	/// <summary>
	/// The 0x006B9550 prefixed append: appends <c>swprintf("%s %s", prefix, suffix)</c> with the prefix string
	/// at <c>0xA95A8C</c> and the suffix from 0x6BD4D4, cut to 63 characters (the machine zeroes character 63 of
	/// its 64-character buffer).
	/// </summary>
	[Original(0x006B9550)]
	public static void AppendPrefixedText(string prefix, byte[] buffer, int[] cursor, Func<string> getSuffix)
	{
		ArgumentNullException.ThrowIfNull(prefix);
		ArgumentNullException.ThrowIfNull(getSuffix);
		string suffix = getSuffix();
		string text = prefix + " " + suffix;
		AppendText(text.Length > 63 ? text[..63] : text, buffer, cursor);
	}

	/// <summary>The fallback system name at <c>0x969A3C</c>.</summary>
	public const string ErrorText = "Error";

	/// <summary>The fallback for an empty string at <c>0x969A48</c>.</summary>
	public const string ErrorUpperText = "ERROR";

	/// <summary>Characters kept by the commands that format into a 64-character stack buffer and zero character 63.</summary>
	public const int FormattedLimit = 63;

	private static string CutFormatted(string text) => text.Length > FormattedLimit ? text[..FormattedLimit] : text;

	/// <summary>
	/// The 0x006B9590 title append: appends <c>swprintf("%s", title)</c> with the challenge title from 0x4DA868,
	/// cut to 63 characters.
	/// </summary>
	[Original(0x006B9590)]
	public static void AppendChallengeTitle(byte[] buffer, int[] cursor, Func<string> getTitle)
	{
		ArgumentNullException.ThrowIfNull(getTitle);
		AppendText(CutFormatted(getTitle()), buffer, cursor);
	}

	/// <summary>
	/// The 0x006B95C8 item-name append: appends the name the thiscall 0x5D2AAC writes for the pending item at
	/// <c>0xA95598</c>, cut to 63 characters.
	/// </summary>
	[Original(0x006B95C8)]
	public static void AppendPendingItemName(byte[] pendingItem, byte[] buffer, int[] cursor, Func<byte[], string> describe)
	{
		ArgumentNullException.ThrowIfNull(pendingItem);
		ArgumentNullException.ThrowIfNull(describe);
		AppendText(CutFormatted(describe(pendingItem)), buffer, cursor);
	}

	/// <summary>The 0x006B95F8 append of the stored string at <c>0xA95540</c>.</summary>
	[Original(0x006B95F8)]
	public static void AppendStoredText(string storedText, byte[] buffer, int[] cursor) => AppendText(storedText, buffer, cursor);

	/// <summary>The 0x006B9608 append of the stored string at <c>0xA95560</c>.</summary>
	[Original(0x006B9608)]
	public static void AppendStoredAltText(string storedText, byte[] buffer, int[] cursor) => AppendText(storedText, buffer, cursor);

	/// <summary>
	/// The 0x006B9618 system-name append: appends the string at +0x2880 of the 0x6C1BD4(0xFFFF) system record,
	/// or <see cref="ErrorText"/> without one.
	/// </summary>
	[Original(0x006B9618)]
	public static void AppendSystemName(byte[] buffer, int[] cursor, Func<int, byte[]?> getSystemRecord)
	{
		ArgumentNullException.ThrowIfNull(getSystemRecord);
		byte[]? record = getSystemRecord(0xFFFF);
		AppendText(record is null ? ErrorText : ReadWideString(record, 0x2880), buffer, cursor);
	}

	/// <summary>
	/// The 0x006B9640 append of the string at <c>0xA49870</c>, or <see cref="ErrorUpperText"/> when it is empty.
	/// </summary>
	[Original(0x006B9640)]
	public static void AppendTextOrError(string text, byte[] buffer, int[] cursor)
	{
		ArgumentNullException.ThrowIfNull(text);
		AppendText(text.Length == 0 || text[0] == '\0' ? ErrorUpperText : text, buffer, cursor);
	}

	/// <summary>
	/// The 0x006B9670 append of the string pointed to by <c>0xA9A9A4</c>, or <see cref="ErrorUpperText"/> when it
	/// is empty.
	/// </summary>
	[Original(0x006B9670)]
	public static void AppendPointedTextOrError(string text, byte[] buffer, int[] cursor) => AppendTextOrError(text, buffer, cursor);

	/// <summary>Reads a terminated UTF-16 string from <paramref name="source"/> at <paramref name="offset"/>.</summary>
	public static string ReadWideString(byte[] source, int offset)
	{
		ArgumentNullException.ThrowIfNull(source);
		ReadOnlySpan<char> chars = MemoryMarshal.Cast<byte, char>(source.AsSpan(offset, (source.Length - offset) & ~1));
		int end = chars.IndexOf('\0');
		return new string(end >= 0 ? chars[..end] : chars);
	}
}
