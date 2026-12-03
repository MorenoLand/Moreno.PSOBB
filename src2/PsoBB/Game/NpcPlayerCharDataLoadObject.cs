using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the player-character data load object (vtable <c>0x00B329A0</c>).</summary>
public interface INpcPlayerCharDataLoadHost : INativeObjectHost
{
	/// <summary>0x007B34C0: allocates the shared 0x1C00-byte file buffer at <c>0x00AACAC0</c> when it is still null (no arguments).</summary>
	void EnsureFileBuffer();

	/// <summary>0x005BA3F4: loads a data file by name into a buffer (cdecl, four arguments, caller cleans up).</summary>
	/// <param name="name">The file name pointer.</param>
	/// <param name="buffer">The destination buffer pointer.</param>
	/// <param name="size">Receives the load size (zeroed first by the loader).</param>
	/// <param name="options">The fourth argument.</param>
	void LoadDataFile(uint name, uint buffer, uint size, uint options);
}

/// <summary>
/// The player-character data load object (vtable <c>0x00B329A0</c>): a task that records a position, a spawn word and three settings,
/// then loads <c>npcplayerchar.dat</c> into the shared file buffer, leaving the load size at +0x2C.
/// </summary>
public static class NpcPlayerCharDataLoadObject
{
	/// <summary>The vtable the constructor stores.</summary>
	public const uint Vtable = 0x00B329A0;

	/// <summary>The data file name (<c>npcplayerchar.dat</c>) the constructor loads.</summary>
	public const uint DataFileName = 0x0092ED58;

	/// <summary>The global that holds the shared file buffer.</summary>
	public const uint FileBufferGlobal = 0x00AACAC0;

	/// <summary>The offset of the copied position record (three dwords).</summary>
	public const uint PositionOffset = 0x1C;

	/// <summary>The offset of the first constructor value.</summary>
	public const uint ValueOffset = 0x28;

	/// <summary>The offset of the load size the loader writes.</summary>
	public const uint LoadSizeOffset = 0x2C;

	/// <summary>The offset of the constructor's 16-bit value.</summary>
	public const uint WordOffset = 0x30;

	/// <summary>The offset of the second constructor value.</summary>
	public const uint SecondValueOffset = 0x34;

	/// <summary>The offset of the third constructor value.</summary>
	public const uint ThirdValueOffset = 0x38;

	/// <summary>
	/// The <c>0x0065A2E0</c> constructor (ret 0x18): runs the task base constructor with the parent, stores the vtable, copies the three position dwords and the
	/// settings, makes sure the file buffer exists and loads the data file with the load size going to +0x2C.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The address of the position record to copy.</param>
	/// <param name="value">The first setting.</param>
	/// <param name="word">The 16-bit setting.</param>
	/// <param name="second">The second setting.</param>
	/// <param name="third">The third setting.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065A2E0)]
	public static uint Construct(uint instance, uint position, uint value, ushort word, uint second, uint third, uint parent, INativeMemory memory, INpcPlayerCharDataLoadHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + PositionOffset, memory.ReadUInt32(position));
		memory.WriteUInt32(instance + PositionOffset + 4, memory.ReadUInt32(position + 4));
		uint last = memory.ReadUInt32(position + 8);
		memory.WriteUInt32(instance + LoadSizeOffset, 0);
		memory.WriteUInt32(instance + PositionOffset + 8, last);
		memory.WriteUInt32(instance + ValueOffset, value);
		memory.WriteUInt16(instance + WordOffset, word);
		memory.WriteUInt32(instance + SecondValueOffset, second);
		memory.WriteUInt32(instance + ThirdValueOffset, third);
		host.EnsureFileBuffer();
		host.LoadDataFile(DataFileName, memory.ReadUInt32(FileBufferGlobal), instance + LoadSizeOffset, 0);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065A4E8</c> vtable slot 1: when the load size at +0x2C is exactly 1 it sets bit 0 of the task flag word at +8, which marks the task for release.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A4E8)]
	public static void ReleaseWhenLoadSizeIsOne(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if (memory.ReadUInt32(instance + LoadSizeOffset) == 1)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		}
	}
}
