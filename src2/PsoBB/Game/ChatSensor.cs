using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the chat sensor keyword code: the keyword file load and the keyword matcher.</summary>
public interface IChatSensorHost
{
	/// <summary>0x00814028 (cdecl, three arguments): matches a chat text against a keyword text; negative when it does not match.</summary>
	/// <param name="keyword">The keyword text address.</param>
	/// <param name="text">The text, 32 characters and a terminator.</param>
	/// <param name="version">The player-record version dword at <c>0x00A9CD44</c>.</param>
	/// <returns>The match result.</returns>
	int MatchKeyword(uint keyword, ReadOnlySpan<ushort> text, uint version);

	/// <summary>0x005B9568 (cdecl, one argument): loads a data file by name; zero on failure.</summary>
	/// <param name="name">The file name address.</param>
	/// <returns>The loaded file.</returns>
	uint LoadFile(uint name);
}

/// <summary>The chat sensor setup shared by the player message board and the chat trigger objects: defaults, keyword file and keyword match.</summary>
public static class ChatSensor
{
	/// <summary>The global holding the player message board (<see cref="PlayerMessageBoard"/>).</summary>
	public const uint BoardGlobal = 0x00A8EADC;

	/// <summary>The global holding the player-record version dword the matcher is given.</summary>
	public const uint VersionGlobal = 0x00A9CD44;

	/// <summary>The offset of the first slot's keyword text pointer in the board.</summary>
	public const uint KeywordOffset = 0x2C;

	/// <summary>The number of board slots a match accepts.</summary>
	public const int SlotCount = 4;

	/// <summary>The most characters of the chat text the matcher sees.</summary>
	public const int MatchLength = 0x20;

	/// <summary>The first default float global (<c>1.0f</c>).</summary>
	public const uint FirstDefaultGlobal = 0x00A8EAE0;

	/// <summary>The second default float global (<c>8.0f</c>).</summary>
	public const uint SecondDefaultGlobal = 0x00A8EAE4;

	/// <summary>The third default float global (<c>1.5f</c>).</summary>
	public const uint ThirdDefaultGlobal = 0x00A8EAE8;

	/// <summary>The global receiving the loaded keyword file (<see cref="ChatTriggerObject.KeywordTable"/>).</summary>
	public const uint KeywordFileGlobal = 0x00A8EAF0;

	/// <summary>The address of the keyword file name (<c>ChatSensor.prs</c>).</summary>
	public const uint KeywordFileName = 0x00930370;

	/// <summary>
	/// The <c>0x00616A64</c> keyword match (cdecl, two arguments): with a board and a slot below 4, copies up to 32
	/// characters of <paramref name="text"/> (wcsncpy, zero padded), terminates the copy, cuts it at the first line feed
	/// or vertical tab and returns 1 unless the keyword matcher (<c>0x00814028</c>) returns a negative value for the
	/// slot's keyword; otherwise 0.
	/// </summary>
	/// <param name="memory">Memory holding the board, the text and the globals.</param>
	/// <param name="slot">The board slot (the low word of the first argument).</param>
	/// <param name="text">The UTF-16 text address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00616A64)]
	public static int MatchSlotKeyword(INativeMemory memory, ushort slot, uint text, IChatSensorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(BoardGlobal) == 0 || slot >= SlotCount)
		{
			return 0;
		}
		Span<ushort> copy = stackalloc ushort[MatchLength + 1];
		copy.Clear();
		for (int index = 0; index < MatchLength; index++)
		{
			ushort value = memory.ReadUInt16(unchecked(text + (uint)(2 * index)));
			copy[index] = value;
			if (value == 0)
			{
				break;
			}
		}
		copy[MatchLength] = 0;
		for (int index = 0; index < MatchLength; index++)
		{
			ushort value = copy[index];
			if (value == 0)
			{
				break;
			}
			if (value == 0x0A || value == 0x0B)
			{
				copy[index] = 0;
				break;
			}
		}
		uint keyword = memory.ReadUInt32(unchecked(memory.ReadUInt32(BoardGlobal) + KeywordOffset + 4u * slot));
		return host.MatchKeyword(keyword, copy, memory.ReadUInt32(VersionGlobal)) < 0 ? 0 : 1;
	}

	/// <summary>The <c>0x00616F38</c> defaults: stores <c>1.0f</c>, <c>8.0f</c> and <c>1.5f</c> in three consecutive float globals.</summary>
	/// <param name="memory">Memory holding the globals.</param>
	[Original(0x00616F38)]
	public static void ResetDefaults(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(FirstDefaultGlobal, BitConverter.SingleToUInt32Bits(1.0f));
		memory.WriteUInt32(SecondDefaultGlobal, BitConverter.SingleToUInt32Bits(8.0f));
		memory.WriteUInt32(ThirdDefaultGlobal, BitConverter.SingleToUInt32Bits(1.5f));
	}

	/// <summary>The <c>0x00616F58</c> keyword file load: loads <c>ChatSensor.prs</c> (<c>0x005B9568</c>) into <see cref="KeywordFileGlobal"/>.</summary>
	/// <param name="memory">Memory holding the global.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The loaded file (the original's <c>eax</c>).</returns>
	[Original(0x00616F58)]
	public static uint LoadKeywordFile(INativeMemory memory, IChatSensorHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint file = host.LoadFile(KeywordFileName);
		memory.WriteUInt32(KeywordFileGlobal, file);
		return file;
	}
}
