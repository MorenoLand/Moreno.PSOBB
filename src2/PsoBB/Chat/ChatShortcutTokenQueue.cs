using System;

namespace PsoBB.Chat;

/// <summary>
/// Parses chat shortcut token markup (<c>{f1}</c>, <c>{a}</c>, etc.), checks against the shipped 46-entry token table,
/// and maintains the queued macro token ring/FIFO (<c>0x0077CBC0</c>, <c>0x0077CDEC</c>, <c>0x0077CE20</c>).
/// </summary>
public static class ChatShortcutTokenQueue
{
	/// <summary>Maximum number of queued shortcut tokens in <see cref="QueuedTokens"/>.</summary>
	public const int MaxQueuedTokens = 10;

	/// <summary>Maximum character count of one shortcut token name excluding braces.</summary>
	public const int MaxTokenLength = 15;

	/// <summary>Frames written to <see cref="CooldownFrames"/> whenever characters inside <c>{...}</c> are parsed or popped.</summary>
	public const int DefaultCooldownFrames = 30;

	/// <summary>Shipped 46-entry chat shortcut hotkey token table (<c>0x009F8000</c>).</summary>
	[OriginalGlobal(0x009F8000)]
	public static IReadOnlyList<string> KnownTokens { get; } =
	[
		"f1", "f2", "f3", "f4", "f5", "f6", "f7", "f8", "f9", "f10", "f11", "f12",
		"a", "b", "c", "d", "e", "f", "g", "h", "j", "k", "l", "m", "n",
		"o", "p", "q", "r", "s", "t", "v", "w", "x", "y", "z",
		"1", "2", "3", "4", "5", "6", "7", "8", "9", "0",
	];

	/// <summary>Gets the 10-slot FIFO queue of parsed shortcut tokens (<c>0x00A9B220</c>).</summary>
	[OriginalGlobal(0x00A9B220)]
	public static string[] QueuedTokens { get; } = CreateEmptyQueue();

	/// <summary>Gets or sets the active number of entries in <see cref="QueuedTokens"/> (<c>0x00A9B360</c>).</summary>
	[OriginalGlobal(0x00A9B360)]
	public static ushort QueuedTokenCount { get; set; }

	/// <summary>Gets or sets the active cooldown frame counter (<c>0x00A9B364</c>).</summary>
	[OriginalGlobal(0x00A9B364)]
	public static int CooldownFrames { get; set; }

	/// <summary>
	/// Resets queued shortcut tokens and cooldown state to clean defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		for (int i = 0; i < QueuedTokens.Length; i++)
			QueuedTokens[i] = string.Empty;
		QueuedTokenCount = 0;
		CooldownFrames = 0;
	}

	/// <summary>
	/// Returns whether <paramref name="token"/> matches one of the 46 shipped shortcut token names in <see cref="KnownTokens"/>.
	/// </summary>
	/// <param name="token">The lowercase shortcut token name without braces.</param>
	/// <returns><see langword="true"/> when recognized; otherwise <see langword="false"/>.</returns>
	[Original(0x0077CDEC)]
	public static bool IsKnownToken(string token)
	{
		ArgumentNullException.ThrowIfNull(token);
		for (int i = 0; i < KnownTokens.Count; i++)
		{
			if (string.Equals(token, KnownTokens[i], StringComparison.Ordinal))
				return true;
		}
		return false;
	}

	/// <summary>
	/// Scans <paramref name="text"/> for recognized <c>{token}</c> shortcut markers, enqueues up to 10 recognized tokens into
	/// <see cref="QueuedTokens"/>, updates <see cref="CooldownFrames"/>, and returns <c>text.Length - strippedTagChars - 2</c>.
	/// </summary>
	/// <param name="text">The chat line string to inspect.</param>
	/// <returns>The visible character count minus the 2-char display terminator adjustment (<c>length - removedChars - 2</c>).</returns>
	[Original(0x0077CBC0)]
	public static int ParseVisibleLengthAndQueueTokens(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		int totalLength = text.Length;
		int removedLength = 0;

		Span<char> tokenBuffer = stackalloc char[16];
		for (int index = 0; index < totalLength; index++)
		{
			if (text[index] != '{')
				continue;

			int scan = index + 1;
			int tokenLen = 0;
			while (scan < totalLength)
			{
				char ch = text[scan];
				if (ch == '}')
				{
					string token = new string(tokenBuffer[..tokenLen]);
					if (IsKnownToken(token))
					{
						if (QueuedTokenCount < MaxQueuedTokens)
						{
							QueuedTokens[QueuedTokenCount] = token;
							QueuedTokenCount++;
						}
						removedLength += token.Length + 2;
					}
					break;
				}

				CooldownFrames = DefaultCooldownFrames;
				tokenBuffer[tokenLen++] = char.ToLowerInvariant(ch);
				scan++;
				if (tokenLen >= 16)
					break;
			}
		}

		return totalLength - removedLength - 2;
	}

	/// <summary>
	/// Shifts the front shortcut token out of <see cref="QueuedTokens"/>, decrements <see cref="QueuedTokenCount"/>,
	/// and refreshes <see cref="CooldownFrames"/> to <c>30</c>.
	/// </summary>
	/// <returns>The resulting <see cref="QueuedTokenCount"/>.</returns>
	[Original(0x0077CE20)]
	public static int PopQueuedToken()
	{
		int count = QueuedTokenCount;
		int shiftCount = 0;
		for (int i = 0; i < count - 1; i++)
		{
			QueuedTokens[i] = QueuedTokens[i + 1];
			shiftCount++;
		}

		QueuedTokens[shiftCount] = string.Empty;
		if (count > 0)
			QueuedTokenCount = (ushort)(--count);
		CooldownFrames = DefaultCooldownFrames;
		return count;
	}

	private static string[] CreateEmptyQueue()
	{
		string[] queue = new string[MaxQueuedTokens];
		for (int i = 0; i < queue.Length; i++)
			queue[i] = string.Empty;
		return queue;
	}
}
