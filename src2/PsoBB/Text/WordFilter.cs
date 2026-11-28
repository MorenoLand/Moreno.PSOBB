namespace PsoBB.Text;

/// <summary>
/// Normalizes chat, mail, and menu text and masks configured profanity patterns with the shipped
/// symbol cycle, keeping original casing and whitespace outside masked words.
/// </summary>
public static class WordFilter
{
	private const int MaximumNormalizedLength = 253;

	/// <summary>Gets or sets the number of configured pattern groups at <c>0x00A97F60</c>.</summary>
	[OriginalGlobal(0x00A97F60)]
	public static int GroupCount { get; set; }

	/// <summary>Gets or sets whether the pattern group table at <c>0x00A97F68</c> is enabled.</summary>
	[OriginalGlobal(0x00A97F68)]
	public static bool Enabled { get; set; }

	/// <summary>Gets the configured pattern groups backing <c>0x00A97F64</c>.</summary>
	[OriginalGlobal(0x00A97F64)]
	public static IReadOnlyList<string>[]? PatternGroups { get; set; }

	/// <summary>
	/// Gets the halfwidth-to-fullwidth katakana table indexed at <c>0x00960B34</c> for code units
	/// <c>0xFF66</c> through <c>0xFF9D</c>.
	/// </summary>
	[OriginalGlobal(0x00960B34)]
	public static char[] HalfwidthKatakanaMap { get; } =
	[
		'\u30F2', '\u30A1', '\u30A3', '\u30A5', '\u30A7', '\u30A9', '\u30E3', '\u30E5',
		'\u30E7', '\u30C3', '\u30FC', '\u30A2', '\u30A4', '\u30A6', '\u30A8', '\u30AA',
		'\u30AB', '\u30AD', '\u30AF', '\u30B1', '\u30B3', '\u30B5', '\u30B7', '\u30B9',
		'\u30BB', '\u30BD', '\u30BF', '\u30C1', '\u30C4', '\u30C6', '\u30C8', '\u30CA',
		'\u30CB', '\u30CC', '\u30CD', '\u30CE', '\u30CF', '\u30D2', '\u30D5', '\u30D8',
		'\u30DB', '\u30DE', '\u30DF', '\u30E0', '\u30E1', '\u30E2', '\u30E4', '\u30E6',
		'\u30E8', '\u30E9', '\u30EA', '\u30EB', '\u30EC', '\u30ED', '\u30EF', '\u30F3',
	];

	/// <summary>
	/// Gets the sixty-four ASCII and fullwidth symbol characters flattened to spaces during pattern
	/// matching at <c>0x00980980</c>.
	/// </summary>
	[OriginalGlobal(0x00980980)]
	public static char[] StrippedSymbols { get; } =
	[
		'!', '@', '#', '$', '%', '^', '&', '*', '(', ')', '-', '_', '=', '+', '|', '\\',
		'[', ']', '{', '}', ';', ':', '\'', '"', '?', '/', '<', ',', '>', '.', '\uFF01', '\uFF20',
		'\uFF03', '\uFF04', '\uFF05', '\uFF3E', '\uFF06', '\uFF0A', '\uFF08', '\uFF09', '\u30FC', '\uFF3F', '\uFF1D', '\uFF0B', '\uFFE5', '\uFF5C', '\u300C', '\u300D',
		'\uFF5B', '\uFF5D', '\uFF1B', '\uFF1A', '\u2019', '\u201D', '\uFF1F', '\u30FB', '\u3002', '\uFF1E', '\uFF1C', '\u3001', '\uFF5E', '\u2018', '~', '`',
	];

	/// <summary>Gets the repeating replacement mask sequence at <c>0x00980A80</c>.</summary>
	[OriginalGlobal(0x00980A80)]
	public static string MaskCharacters { get; } = "#!@%#!@%#!@%#!@%#!@%#!@%#!@%#!@%#!@%";

	/// <summary>
	/// Resets the word-filter globals to their shipped values.
	/// </summary>
	public static void ResetGlobals()
	{
		GroupCount = 0;
		Enabled = false;
		PatternGroups = null;
	}

	/// <summary>
	/// Returns the number of configured filter pattern groups.
	/// </summary>
	/// <returns>The group count stored at <c>0x00A97F60</c>.</returns>
	[Original(0x0070AC58)]
	public static int PatternCount() => GroupCount;

	/// <summary>
	/// Returns the pattern group at an index when the filter table is enabled.
	/// </summary>
	/// <param name="index">The zero-based group index.</param>
	/// <returns>The group's pattern list, or <see langword="null"/> when disabled or out of range.</returns>
	[Original(0x0070AC60)]
	public static IReadOnlyList<string>? GetPatternGroup(int index)
	{
		if (Enabled && PatternGroups is not null && index >= 0 && index < GroupCount)
			return PatternGroups[index];
		return null;
	}

	/// <summary>
	/// Normalizes <paramref name="source"/> into a space-padded lowercase scan buffer and masks
	/// every match of each pattern in <paramref name="patterns"/> into <paramref name="destination"/>.
	/// </summary>
	/// <param name="source">The UTF-16 input text.</param>
	/// <param name="destination">The buffer receiving the filtered UTF-16 text (including terminator).</param>
	/// <param name="patterns">The normalized patterns to mask.</param>
	[Original(0x00813B18)]
	public static void ApplyPatternGroup(ReadOnlySpan<char> source, Span<char> destination, IReadOnlyList<string> patterns)
	{
		ArgumentNullException.ThrowIfNull(patterns);
		Span<char> normalized = stackalloc char[MaximumNormalizedLength + 3];
		normalized[0] = ' ';
		int length = 0;
		bool skipNext = false;
		while (length < source.Length && length < MaximumNormalizedLength)
		{
			char original = source[length];
			if (original == '\0')
				break;
			char candidate;
			if (original == '\t')
			{
				candidate = ' ';
				skipNext = true;
			}
			else
			{
				candidate = skipNext ? ' ' : original;
				skipNext = false;
			}
			normalized[length + 1] = NormalizeCharacter(candidate);
			destination[length] = original;
			length++;
		}
		normalized[length + 1] = ' ';
		normalized[length + 2] = '\0';
		if (length < destination.Length)
			destination[length] = '\0';

		Span<char> scan = normalized[..(length + 2)];
		foreach (string pattern in patterns)
		{
			if (string.IsNullOrEmpty(pattern))
				break;
			while (true)
			{
				int matchIndex = FindLastMatch(scan, pattern);
				if (matchIndex < 0)
					break;
				for (int i = 0; i < pattern.Length; i++)
				{
					if (pattern[i] == ' ')
						continue;
					char mask = MaskCharacters[i];
					scan[matchIndex + i] = mask;
					int destPos = matchIndex + i;
					if (destPos >= 2 && destination[destPos - 2] != '\0')
						destination[destPos - 1] = mask;
				}
			}
		}
	}

	/// <summary>
	/// Filters a null-terminated string across every active pattern group.
	/// </summary>
	/// <param name="source">The source string.</param>
	/// <returns>The masked string.</returns>
	[Original(0x00813A78)]
	public static string Filter(string source)
	{
		ArgumentNullException.ThrowIfNull(source);
		int count = PatternCount();
		if (count <= 0)
			return source;
		int length = source.IndexOf('\0');
		if (length < 0)
			length = source.Length;
		int bufferLength = Math.Max(length + 1, MaximumNormalizedLength + 1);
		char[] scratch = source[..length].ToCharArray();
		char[] output = new char[bufferLength];
		for (int index = 0; index < count; index++)
		{
			IReadOnlyList<string>? group = GetPatternGroup(index);
			if (group is null)
				break;
			ApplyPatternGroup(scratch, output, group);
			int outLen = Array.IndexOf(output, '\0');
			if (outLen < 0)
				outLen = output.Length;
			scratch = output[..outLen];
		}
		return new string(scratch);
	}

	/// <summary>
	/// Filters up to <paramref name="maxLength"/> characters across every active pattern group.
	/// </summary>
	/// <param name="source">The source characters.</param>
	/// <param name="maxLength">The maximum number of characters to inspect and return.</param>
	/// <returns>The masked string truncated to at most <paramref name="maxLength"/> characters.</returns>
	[Original(0x00813E08)]
	public static string FilterBounded(ReadOnlySpan<char> source, int maxLength)
	{
		if (maxLength <= 0)
			return string.Empty;
		int limit = Math.Min(source.Length, maxLength);
		int nul = source[..limit].IndexOf('\0');
		ReadOnlySpan<char> bounded = nul >= 0 ? source[..nul] : source[..limit];
		string filtered = Filter(bounded.ToString());
		return filtered.Length > maxLength ? filtered[..maxLength] : filtered;
	}

	private static char NormalizeCharacter(char ch)
	{
		char result = ch == '\u3000' ? ' ' : ch;
		if (result is >= 'A' and <= 'Z')
			result = (char)(result + 0x20);
		else if (result is >= '\uFF21' and <= '\uFF3A')
			result = (char)(result - 0xFEC0);
		else if (result is >= '\uFF41' and <= '\uFF5A')
			result = (char)(result - 0xFEE0);
		else if (result == ch && ch is >= '\uFF66' and <= '\uFF9D')
			result = HalfwidthKatakanaMap[ch - '\uFF66'];

		for (int i = 0; i < StrippedSymbols.Length; i++)
		{
			if (result == StrippedSymbols[i])
			{
				result = ' ';
				break;
			}
		}
		return result;
	}

	private static int FindLastMatch(ReadOnlySpan<char> text, string pattern)
	{
		int found = -1;
		for (int pos = 0; pos <= text.Length - pattern.Length; pos++)
		{
			if (text.Slice(pos, pattern.Length).SequenceEqual(pattern))
				found = pos;
		}
		return found;
	}
}
