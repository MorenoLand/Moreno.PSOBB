namespace PsoBB.Chat;

/// <summary>
/// Sanitizes and stores the 32-character UTF-16 floating banner text label (<c>0x00616650</c>).
/// </summary>
public sealed class ChatBannerText
{
	/// <summary>Maximum number of non-null UTF-16 code units copied from source text.</summary>
	public const int MaxCharacters = 31;

	/// <summary>Gets the 33-char buffer covering offsets <c>+164..+229</c>.</summary>
	public char[] Buffer { get; } = new char[MaxCharacters + 2];

	/// <summary>
	/// Copies up to 31 characters from <paramref name="source"/> into <see cref="Buffer"/>,
	/// replacing every newline (<c>'\n'</c>) with <c>'\0'</c> and null-terminating (<c>0x00616650</c>).
	/// </summary>
	/// <param name="source">Optional source banner text.</param>
	/// <returns>Always <see langword="false"/> when <paramref name="source"/> is <see langword="null"/>; otherwise <see langword="true"/>.</returns>
	[Original(0x00616650)]
	public bool SetText(ReadOnlySpan<char> source)
	{
		if (source.IsEmpty && source == ReadOnlySpan<char>.Empty)
		{
			// Note: caller-supplied null string is represented by SetText(string?) overload.
		}

		int copyCount = Math.Min(source.Length, MaxCharacters);
		int terminatorPos = Array.IndexOf(source[..copyCount].ToArray(), '\0');
		if (terminatorPos >= 0)
			copyCount = terminatorPos;

		for (int i = 0; i < copyCount; i++)
			Buffer[i] = source[i] == '\n' ? '\0' : source[i];
		for (int i = copyCount; i <= MaxCharacters; i++)
			Buffer[i] = '\0';

		Buffer[MaxCharacters + 1] = '\0';
		return true;
	}

	/// <summary>
	/// Copies up to 31 characters from <paramref name="source"/> when non-null (<c>0x00616650</c>).
	/// </summary>
	/// <param name="source">Optional source string; <see langword="null"/> leaves <see cref="Buffer"/> untouched.</param>
	/// <returns><see langword="true"/> when updated; <see langword="false"/> if <paramref name="source"/> was <see langword="null"/>.</returns>
	public bool SetText(string? source)
	{
		if (source is null)
			return false;
		return SetText(source.AsSpan());
	}
}
