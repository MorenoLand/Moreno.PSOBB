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

	/// <summary>Floors the 0x006BA080 parse walks (one chunk flag word each at <c>0xA95628</c>).</summary>
	public const int FloorCount = 0x12;

	/// <summary>Bytes per object record in a type-1 chunk.</summary>
	public const int ObjectRecordSize = 0x44;

	/// <summary>Bytes per enemy record in a type-2 chunk.</summary>
	public const int EnemyRecordSize = 0x48;

	/// <summary>
	/// The 0x006BA080 .bin parse: reserves 0x8000 (0x80F780); for each floor, a chunk flag of 1 or 2 reads the
	/// floor's set archive (0x80BF28) and on success with a non-negative first word loads its objects, enemies
	/// and events (0x80F304, 0x80F52C, 0x80CF78); a flag of 0 takes the floor's first object (type 1), enemy
	/// (type 2) and event (type 3) chunk from <paramref name="buffer"/> (<c>0xA9564C</c>), zeroing the word at +2
	/// of every object and enemy record before handing them on. Ends with 0x80ED90, 0x80ED98 and 0x80FA98.
	/// </summary>
	[Original(0x006BA080)]
	public static void ParseBin(byte[]? buffer, short[] chunkFlags, IQuestBinSink sink)
	{
		ArgumentNullException.ThrowIfNull(chunkFlags);
		ArgumentNullException.ThrowIfNull(sink);
		sink.Reserve(0x8000);
		int[] info = new int[4];
		for (int floor = 0; floor < FloorCount; floor++)
		{
			int flag = chunkFlags[floor];
			if (flag == 0)
			{
				if (buffer is null)
				{
					continue;
				}
				if (FindChunk(buffer, 1, floor) is int objects)
				{
					int size = ReadInt(buffer, objects + 12);
					int count = (int)((uint)size / ObjectRecordSize);
					ClearRecordWords(buffer, objects + 16, count, ObjectRecordSize);
					int context = sink.FloorContext(floor);
					sink.SetObjects(objects + 16, count, context);
					sink.PlaceObjects(floor, objects + 16, size);
				}
				if (FindChunk(buffer, 2, floor) is int enemies)
				{
					int size = ReadInt(buffer, enemies + 12);
					int count = (int)((uint)size / EnemyRecordSize);
					ClearRecordWords(buffer, enemies + 16, count, EnemyRecordSize);
					int context = sink.FloorContext(floor);
					sink.SetEnemies(enemies + 16, count, context);
					sink.PlaceEnemies(floor, enemies + 16, size);
				}
				if (FindChunk(buffer, 3, floor) is int events)
				{
					sink.LoadEvents(floor, events + 16, ReadInt(buffer, events + 12));
				}
			}
			else if (flag is > 0 and <= 2 && sink.ReadArchive(floor, info) == 1 && info[0] >= 0)
			{
				sink.LoadArchiveObjects(floor, info[0], info[1], info[2]);
				sink.LoadArchiveEnemies(floor, info[0], info[1], info[2]);
				sink.LoadArchiveEvents(floor, info[0], info[1], info[2]);
			}
		}
		sink.FinishFirst();
		sink.FinishSecond();
		sink.FinishThird();
	}

	/// <summary>
	/// The 0x006BA40C chunk flag set: for floors up to 17 stores the low word of <paramref name="kind"/> to the
	/// floor's flag at <c>0xA95628</c> when it is 0..3; kinds 0 and 2 first call 0x80C248(floor, floor,
	/// <paramref name="arg"/>, 0).
	/// </summary>
	[Original(0x006BA40C)]
	public static void SetChunkFlag(int kind, int floor, int arg, short[] chunkFlags, Action<int, int, int, int> prepare)
	{
		ArgumentNullException.ThrowIfNull(chunkFlags);
		ArgumentNullException.ThrowIfNull(prepare);
		short value = (short)kind;
		if (floor > FloorCount - 1 || value is < 0 or > 3)
		{
			return;
		}
		if (value is 0 or 2)
		{
			prepare(floor, floor, arg, 0);
		}
		chunkFlags[floor] = value;
	}

	private static int? FindChunk(byte[] buffer, int type, int floor)
	{
		int offset = 0;
		while (true)
		{
			int chunkType = ReadInt(buffer, offset);
			if (chunkType == 0)
			{
				return null;
			}
			if (chunkType == type && ReadInt(buffer, offset + 8) == floor)
			{
				return offset;
			}
			offset += ReadInt(buffer, offset + 4);
		}
	}

	private static void ClearRecordWords(byte[] buffer, int offset, int count, int stride)
	{
		for (int i = 0; i < count; i++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(offset + i * stride + 2), 0);
		}
	}

	private static int ReadInt(byte[] buffer, int offset) => BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(offset));
}

/// <summary>The engine calls <see cref="QuestFileLoader.ParseBin"/> hands chunk data to; offsets are into the .bin buffer.</summary>
public interface IQuestBinSink
{
	/// <summary>0x80F780: reserves working space.</summary>
	void Reserve(int bytes);

	/// <summary>0x80BF28: reads the floor's set archive into four info words; returns 1 on success.</summary>
	int ReadArchive(int floor, int[] info);

	/// <summary>0x80F304: loads the archive's objects.</summary>
	void LoadArchiveObjects(int floor, int first, int second, int third);

	/// <summary>0x80F52C: loads the archive's enemies.</summary>
	void LoadArchiveEnemies(int floor, int first, int second, int third);

	/// <summary>0x80CF78: loads the archive's events.</summary>
	void LoadArchiveEvents(int floor, int first, int second, int third);

	/// <summary>0x80C2DC: the floor's placement context.</summary>
	int FloorContext(int floor);

	/// <summary>0x80EDA0: registers the object records.</summary>
	void SetObjects(int dataOffset, int count, int context);

	/// <summary>0x80FEF8: places the object records.</summary>
	void PlaceObjects(int floor, int dataOffset, int size);

	/// <summary>0x80EE4C: registers the enemy records.</summary>
	void SetEnemies(int dataOffset, int count, int context);

	/// <summary>0x810030: places the enemy records.</summary>
	void PlaceEnemies(int floor, int dataOffset, int size);

	/// <summary>0x80D1E8: loads the event chunk.</summary>
	void LoadEvents(int floor, int dataOffset, int size);

	/// <summary>0x80ED90.</summary>
	void FinishFirst();

	/// <summary>0x80ED98.</summary>
	void FinishSecond();

	/// <summary>0x80FA98.</summary>
	void FinishThird();
}
