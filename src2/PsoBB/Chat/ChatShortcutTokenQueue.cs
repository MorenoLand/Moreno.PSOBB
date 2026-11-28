using System;
using PsoBB.Player;

namespace PsoBB.Chat;

/// <summary>
/// Receives hotkey macro dispatch calls triggered by <see cref="ChatShortcutTokenQueue.DispatchFrontToken"/> (<c>0x0077CEC0</c>).
/// </summary>
public interface ILobbyActionDispatcher
{
	/// <summary>
	/// Executes the lobby/player hotkey action corresponding to the original native vtable byte offset (<c>76..284</c>).
	/// </summary>
	/// <param name="vtableByteOffset">The original native virtual method table offset.</param>
	/// <returns>The signed 16-bit action dispatch status code.</returns>
	short ExecuteSlot(int vtableByteOffset);
}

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

	private static readonly IReadOnlyDictionary<string, int> TokenVtableOffsets = new Dictionary<string, int>(StringComparer.Ordinal)
	{
		["f1"] = 88, ["f2"] = 96, ["f3"] = 104, ["f4"] = 76,
		["f5"] = 116, ["f6"] = 120, ["f7"] = 124, ["f8"] = 128,
		["f9"] = 132, ["f10"] = 136, ["f11"] = 140, ["f12"] = 144,
		["a"] = 240, ["b"] = 176, ["c"] = 216, ["d"] = 220,
		["e"] = 244, ["f"] = 224, ["g"] = 228, ["h"] = 172,
		["j"] = 192, ["k"] = 200, ["l"] = 260, ["m"] = 100,
		["n"] = 184, ["o"] = 180, ["p"] = 236, ["q"] = 188,
		["r"] = 196, ["s"] = 208, ["t"] = 212, ["v"] = 256,
		["w"] = 204, ["x"] = 252, ["y"] = 232, ["z"] = 248,
		["1"] = 272, ["2"] = 276, ["3"] = 280, ["4"] = 284,
		["5"] = 148, ["6"] = 152, ["7"] = 156, ["8"] = 160,
		["9"] = 164, ["0"] = 168,
	};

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

	/// <summary>
	/// Looks up the active local player and dispatches the front queued token in <see cref="QueuedTokens"/>
	/// through its action dispatcher (<c>0x0077CEC0</c>).
	/// </summary>
	/// <param name="dispatcherOverride">Optional explicit dispatcher overriding <see cref="PlayerCharacter.ActionDispatcher"/>.</param>
	/// <returns>The dispatched action status, or <c>-1</c> if player, dispatcher, or token is missing/unrecognized.</returns>
	[Original(0x0077CEC0)]
	public static int DispatchFrontToken(ILobbyActionDispatcher? dispatcherOverride = null)
	{
		PlayerCharacter? player = PlayerCharacter.GetSlot(0);
		if (player is null)
			return -1;

		ILobbyActionDispatcher? dispatcher = dispatcherOverride ?? (player.ActionDispatcher as ILobbyActionDispatcher);
		if (dispatcher is null)
			return -1;

		return TokenVtableOffsets.TryGetValue(QueuedTokens[0], out int offset)
			? dispatcher.ExecuteSlot(offset)
			: -1;
	}

	private static string[] CreateEmptyQueue()
	{
		string[] queue = new string[MaxQueuedTokens];
		for (int i = 0; i < queue.Length; i++)
			queue[i] = string.Empty;
		return queue;
	}
}
