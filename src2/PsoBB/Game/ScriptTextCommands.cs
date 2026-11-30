using System.Buffers.Binary;
using System.Globalization;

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
}
