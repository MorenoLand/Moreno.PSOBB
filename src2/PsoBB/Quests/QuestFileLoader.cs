using System.Buffers.Binary;

namespace PsoBB.Quests;

/// <summary>
/// The quest data load steps that run after a quest's file names are built: the source dispatch, the
/// <c>.dat</c> and <c>.bin</c> file loads and the numbering of the object and enemy tables.
/// </summary>
/// <remarks>
/// Buffers are native addresses modelled as <see cref="uint"/>; the file system, allocator and parsers are
/// delegates so each step keeps the original call order.
/// </remarks>
public static class QuestFileLoader
{
	/// <summary>Entries in the object table at <c>[0xAB02BC]</c> (4 bytes each, a word id at +2).</summary>
	public const int ObjectEntryCount = 0xBA0;

	/// <summary>Bytes of the enemy table at <c>[0xAB02B8]</c> that hold numbered entries (12 bytes each, a word id at +4).</summary>
	public const int EnemyTableSpan = 0x87C4;

	/// <summary>The first id the numbering hands out.</summary>
	public const int FirstEntityId = 0x100;

	/// <summary>
	/// The 0x006B9C0C quest data dispatch: clears the four counters at <c>0xAAFEDC</c>, loads by
	/// <paramref name="mode"/> (<c>0xA955E0</c>: 1 the .bin file, 2 the stored buffer <c>0xA96174</c> as .bin,
	/// 3 a prepared buffer from 0x6CF5C0 as .bin, 4 the stored buffer as .dat, 5 the .dat file), then passes the
	/// low words of counters 1 and 0 to 0x7BA3CC and 0x7BA3EC, copies counters 3 and 2 to <c>0xAB02B4</c> and
	/// <c>0xAB02B0</c> and runs 0x810238 and 0x8102A4.
	/// </summary>
	[Original(0x006B9C0C)]
	public static void LoadQuestData(int mode, uint storedBuffer, uint[] counters, uint[] stageCounts, Action loadBinFile, Action<uint> loadBinBuffer,
		Func<uint> prepareBuffer, Action<uint> parseDatBuffer, Action loadDatFile, Action<int> applyFirst, Action<int> applySecond, Action finishFirst, Action finishSecond)
	{
		ArgumentNullException.ThrowIfNull(counters);
		ArgumentNullException.ThrowIfNull(stageCounts);
		ArgumentNullException.ThrowIfNull(loadBinFile);
		ArgumentNullException.ThrowIfNull(loadBinBuffer);
		ArgumentNullException.ThrowIfNull(prepareBuffer);
		ArgumentNullException.ThrowIfNull(parseDatBuffer);
		ArgumentNullException.ThrowIfNull(loadDatFile);
		ArgumentNullException.ThrowIfNull(applyFirst);
		ArgumentNullException.ThrowIfNull(applySecond);
		ArgumentNullException.ThrowIfNull(finishFirst);
		ArgumentNullException.ThrowIfNull(finishSecond);
		Array.Clear(counters, 0, 4);
		switch (mode)
		{
			case 1:
				loadBinFile();
				break;
			case 2:
				loadBinBuffer(storedBuffer);
				break;
			case 3:
				loadBinBuffer(prepareBuffer());
				break;
			case 4:
				parseDatBuffer(storedBuffer);
				break;
			case 5:
				loadDatFile();
				break;
		}
		applyFirst((ushort)counters[1]);
		applySecond((ushort)counters[0]);
		stageCounts[1] = counters[3];
		stageCounts[0] = counters[2];
		finishFirst();
		finishSecond();
	}

	/// <summary>
	/// The 0x006B9CC4 .dat file load: sizes the file (0x5B9328; stops below zero), allocates (0x82E940; stops on
	/// null), reads (0x5B9910), parses (0x6B9D04) and frees (0x82E960) the buffer.
	/// </summary>
	[Original(0x006B9CC4)]
	public static void LoadDatFile(string name, Func<string, int> fileSize, Func<int, uint> allocate, Action<string, uint> read, Action<uint> parse, Action<uint> free)
	{
		ArgumentNullException.ThrowIfNull(fileSize);
		ArgumentNullException.ThrowIfNull(allocate);
		ArgumentNullException.ThrowIfNull(read);
		ArgumentNullException.ThrowIfNull(parse);
		ArgumentNullException.ThrowIfNull(free);
		int size = fileSize(name);
		if (size < 0)
		{
			return;
		}
		uint buffer = allocate(size);
		if (buffer == 0)
		{
			return;
		}
		read(name, buffer);
		parse(buffer);
		free(buffer);
	}

	/// <summary>
	/// The 0x006B9FC8 .bin buffer load: stores the buffer to <c>0xA9564C</c>, parses (0x6BA080), numbers the
	/// object and enemy tables, clears the buffer cell and sets the ready word <c>0xAB02C0</c> to 1.
	/// </summary>
	[Original(0x006B9FC8)]
	public static void LoadBinBuffer(uint buffer, uint[] bufferCell, Action parse, byte[] objectTable, byte[] enemyTable, ushort[] readyCell)
	{
		ArgumentNullException.ThrowIfNull(bufferCell);
		ArgumentNullException.ThrowIfNull(parse);
		ArgumentNullException.ThrowIfNull(readyCell);
		bufferCell[0] = buffer;
		parse();
		NumberEntities(objectTable, enemyTable);
		bufferCell[0] = 0;
		readyCell[0] = 1;
	}

	/// <summary>
	/// The 0x006BA2F8 .bin file load: sizes the file (stops below zero), allocates into <c>0xA9564C</c> (stops on
	/// null), reads, parses (0x6BA080), numbers the tables, sets the ready word, frees the buffer and clears the cell.
	/// </summary>
	[Original(0x006BA2F8)]
	public static void LoadBinFile(string name, Func<string, int> fileSize, Func<int, uint> allocate, Action<string, uint> read, uint[] bufferCell, Action parse,
		byte[] objectTable, byte[] enemyTable, ushort[] readyCell, Action<uint> free)
	{
		ArgumentNullException.ThrowIfNull(fileSize);
		ArgumentNullException.ThrowIfNull(allocate);
		ArgumentNullException.ThrowIfNull(read);
		ArgumentNullException.ThrowIfNull(bufferCell);
		ArgumentNullException.ThrowIfNull(parse);
		ArgumentNullException.ThrowIfNull(readyCell);
		ArgumentNullException.ThrowIfNull(free);
		int size = fileSize(name);
		if (size < 0)
		{
			return;
		}
		uint buffer = allocate(size);
		bufferCell[0] = buffer;
		if (buffer == 0)
		{
			return;
		}
		read(name, buffer);
		parse();
		NumberEntities(objectTable, enemyTable);
		readyCell[0] = 1;
		free(bufferCell[0]);
		bufferCell[0] = 0;
	}

	/// <summary>
	/// Gives every object entry (word at +2 of each 4-byte entry) and then every enemy entry (word at +4 of each
	/// 12-byte entry, in groups of four up to <see cref="EnemyTableSpan"/>) consecutive ids from
	/// <see cref="FirstEntityId"/>.
	/// </summary>
	public static void NumberEntities(byte[] objectTable, byte[] enemyTable)
	{
		ArgumentNullException.ThrowIfNull(objectTable);
		ArgumentNullException.ThrowIfNull(enemyTable);
		int id = 0;
		for (; id < ObjectEntryCount; id++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(objectTable.AsSpan(id * 4 + 2), (ushort)(FirstEntityId + id));
		}
		int offset = 4;
		do
		{
			for (int k = 0; k < 4; k++)
			{
				BinaryPrimitives.WriteUInt16LittleEndian(enemyTable.AsSpan(offset + k * 12), (ushort)(FirstEntityId + id++));
			}
			offset += 0x30;
		}
		while ((uint)EnemyTableSpan > (uint)offset);
	}

	/// <summary>The 0x006BA3E8 flag clear: zeroes the nine dwords at <c>0xA95628</c>.</summary>
	[Original(0x006BA3E8)]
	public static void ClearChunkFlags(uint[] flags)
	{
		ArgumentNullException.ThrowIfNull(flags);
		Array.Clear(flags, 0, 9);
	}
}
