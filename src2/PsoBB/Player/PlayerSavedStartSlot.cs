using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The saved start-position slots at 0x00A94140: five dwords per player id (set flag, word, x, y, z).</summary>
public static class PlayerSavedStartSlot
{
	/// <summary>The saved start-position table.</summary>
	public const uint Table = 0x00A94140;

	/// <summary>The 0x006986AC save from loose coordinates (cdecl); the id is not range-checked, so ids past 11 write beyond the table.</summary>
	/// <param name="id">The player id (only the low word is used).</param>
	/// <param name="word">The dword stored at +4.</param>
	/// <param name="x">The x bits.</param>
	/// <param name="y">The y bits.</param>
	/// <param name="z">The z bits.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The id times five (the original's <c>eax</c>).</returns>
	[Original(0x006986AC)]
	public static uint Save(uint id, uint word, uint x, uint y, uint z, INativeMemory memory)
	{
		uint index = (id & 0xFFFF) * 5;
		uint entry = Table + 4 * index;
		memory.WriteUInt32(entry, 1);
		memory.WriteUInt32(entry + 4, word);
		memory.WriteUInt32(entry + 8, x);
		memory.WriteUInt32(entry + 12, y);
		memory.WriteUInt32(entry + 16, z);
		return index;
	}

	/// <summary>The 0x006986EC save from a three-dword vector (cdecl); the id is not range-checked, so ids past 11 write beyond the table.</summary>
	/// <param name="id">The player id (only the low word is used).</param>
	/// <param name="word">The dword stored at +4.</param>
	/// <param name="vector">The address of the x, y, z dwords.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The id times five (the original's <c>eax</c>).</returns>
	[Original(0x006986EC)]
	public static uint SaveFromVector(uint id, uint word, uint vector, INativeMemory memory)
	{
		uint index = (id & 0xFFFF) * 5;
		uint entry = Table + 4 * index;
		memory.WriteUInt32(entry, 1);
		memory.WriteUInt32(entry + 4, word);
		memory.WriteUInt32(entry + 8, memory.ReadUInt32(vector));
		memory.WriteUInt32(entry + 12, memory.ReadUInt32(vector + 4));
		memory.WriteUInt32(entry + 16, memory.ReadUInt32(vector + 8));
		return index;
	}
}
