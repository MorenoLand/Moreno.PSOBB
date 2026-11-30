using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native services the <see cref="ResourceHolders"/> destructors call.</summary>
public interface IResourceHolderHost
{
	/// <summary>0x7127B0: releases a handle (thiscall on the handle).</summary>
	void ReleaseHandle(uint handle);

	/// <summary>0x8171E8: the shared base destructor.</summary>
	void DestroyBase(byte[] instance);

	/// <summary>0x5C2F74: frees the object.</summary>
	void Free(byte[] instance);

	/// <summary>0x791748: called with 1 after a handle of the 0xB3AF08/0xB3AF18/0xB3AF28 objects goes.</summary>
	void Flush(int value);

	/// <summary>0x6B0BA4: releases the shared handles at <c>0xA95480..</c>.</summary>
	void ReleaseSharedHandles();

	/// <summary>0x6BD7D8: called by the 0xB3AED8 destructor when +0x1A4 is zero.</summary>
	void ResetIdleState();

	/// <summary>0x82E960: frees the buffer at +0x19C of the 0xB3AED8 object.</summary>
	void FreeBuffer(uint buffer);

	/// <summary>Resolves a native pointer to the record it points at.</summary>
	byte[] Resolve(uint address);

	/// <summary>Stores a dword global.</summary>
	void StoreGlobal(uint address, uint value);
}

/// <summary>The native services the 0x006BE070 render object constructor and its 0x006BDFF4 factory call.</summary>
public interface IRenderObjectHost
{
	/// <summary>0x8193CC: the base constructor, given the parent.</summary>
	void ConstructBase(byte[] instance, uint parent);

	/// <summary>0x5CABA4: allocates the object; zero on failure.</summary>
	uint AllocateObject(int size);

	/// <summary>Resolves an allocated object to its bytes.</summary>
	byte[] Resolve(uint address);
}

/// <summary>The native services the 0x006BBC24 quest script holder constructor calls.</summary>
public interface IQuestScriptHolderLoader
{
	/// <summary>0x8193CC: the base constructor, given the parent.</summary>
	void ConstructBase(byte[] instance, uint parent);

	/// <summary>0x5BA214: changes the current directory (the "QUEST" text at <c>0x938E4C</c>, then ".." at <c>0x92B688</c>).</summary>
	void ChangeDirectory(uint text);

	/// <summary>0x5B9328: the size of a plain file, negative when missing.</summary>
	int MeasureFile(uint name);

	/// <summary>0x5B9910: reads a plain file into the buffer; negative on failure.</summary>
	int ReadFile(uint name, uint buffer);

	/// <summary>0x5B9FE4: the size of a compressed file, negative when missing.</summary>
	int MeasureCompressedFile(uint name);

	/// <summary>0x5B9EC4: reads a compressed file into the buffer; negative on failure.</summary>
	int ReadCompressedFile(uint name, uint buffer);

	/// <summary>0x82E940: allocates a buffer.</summary>
	uint Allocate(int size);

	/// <summary>0x6B9980: parses the quest script in the buffer into the holder at <paramref name="target"/>.</summary>
	void ParseScript(uint buffer, uint target);

	/// <summary>0x6BD7D8: called after a local (mode 0) load.</summary>
	void ResetIdleState();

	/// <summary>Stores a dword global.</summary>
	void StoreGlobal(uint address, uint value);

	/// <summary>0x86B6B8: copies <paramref name="count"/> bytes (memcpy).</summary>
	void Copy(uint destination, uint source, int count);
}

/// <summary>The extra native services the 0x006BBE4C quest script holder factory calls.</summary>
public interface IQuestScriptHolderFactory : IQuestScriptHolderLoader
{
	/// <summary>0x5CABA4: allocates the holder; zero on failure.</summary>
	uint AllocateObject(int size);

	/// <summary>Resolves the holder address to its bytes.</summary>
	byte[] Resolve(uint address);

	/// <summary>0x6CF5B0: the received quest script buffer.</summary>
	uint ReceivedBuffer();

	/// <summary>0x6CF5B8: the received quest script size.</summary>
	int ReceivedSize();
}

/// <summary>
/// Six small objects (vtables <c>0xB3AED8</c>..<c>0xB3AF28</c>) whose destructors release the handles they hold before
/// the shared base destructor 0x8171E8 runs, each with a deleting form that frees the object when bit 0 of the flags is set.
/// </summary>
public static class ResourceHolders
{
	/// <summary>The global the 0xB3AEF8 destructor clears.</summary>
	public const uint SharedHolderGlobal = 0x00A95AA0;

	/// <summary>The global the 0xB3AED8 destructor clears when +0x1A4 is set.</summary>
	public const uint ActiveHolderGlobal = 0x00A95AA4;

	/// <summary>The global the 0xB3AED8 destructor clears when +0x1A4 is zero.</summary>
	public const uint IdleHolderGlobal = 0x00A95AA8;

	/// <summary>
	/// The 0x006BB820 destructor (vtable <c>0xB3AED8</c>): when +0x1A4 is zero clears <see cref="IdleHolderGlobal"/>
	/// and runs 0x6BD7D8, otherwise clears <see cref="ActiveHolderGlobal"/>; then frees the buffer at +0x19C.
	/// </summary>
	[Original(0x006BB820)]
	public static void DestroyBufferHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AED8);
		if (Read(instance, 0x1A4) == 0)
		{
			host.StoreGlobal(IdleHolderGlobal, 0);
			host.ResetIdleState();
		}
		else
		{
			host.StoreGlobal(ActiveHolderGlobal, 0);
		}
		host.FreeBuffer(Read(instance, 0x19C));
		host.DestroyBase(instance);
	}

	/// <summary>The "QUEST" directory text at <c>0x938E4C</c>.</summary>
	public const uint QuestDirectoryText = 0x00938E4C;

	/// <summary>The ".." directory text at <c>0x92B688</c>.</summary>
	public const uint ParentDirectoryText = 0x0092B688;

	/// <summary>
	/// The 0x006BBC24 constructor of the quest script holder (vtable <c>0xB3AED8</c>): runs the base constructor,
	/// stores <paramref name="mode"/> at +0x1A4 and clears the buffer at +0x19C. Mode 0 (local) loads from the
	/// QUEST directory and records the holder in <see cref="IdleHolderGlobal"/>; mode 1 loads from the current
	/// directory and records it in <see cref="ActiveHolderGlobal"/>. Kind 0 reads a plain file, kind 1 a compressed
	/// one; the buffer is the file size plus 0x400 and the script is parsed into +0x24. A missing file, a failed
	/// read or another mode sets bit 0 of word +8. Any other kind skips the load and tests
	/// <paramref name="staleResult"/>, the value the native code finds left in a register (the caller's ebx in
	/// mode 0, the ecx the base constructor leaves in mode 1). Mode 0 always ends with 0x6BD7D8.
	/// </summary>
	[Original(0x006BBC24)]
	public static void ConstructQuestScriptHolder(byte[] instance, uint address, uint parent, uint name, int mode, int kind, int staleResult,
		IQuestScriptHolderLoader loader)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(loader);
		loader.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AED8);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(0x1A4), mode);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x19C), 0);
		if (mode != 0 && mode != 1)
		{
			MarkDead(instance);
			return;
		}
		bool local = mode == 0;
		int result = staleResult;
		bool loaded = true;
		if (kind == 0)
		{
			if (local)
			{
				loader.ChangeDirectory(QuestDirectoryText);
			}
			int size = loader.MeasureFile(name);
			if (size < 0)
			{
				loaded = false;
			}
			else
			{
				uint buffer = AllocateBuffer(instance, size, loader);
				result = loader.ReadFile(name, buffer);
				if (local)
				{
					loader.ChangeDirectory(ParentDirectoryText);
				}
			}
		}
		else if (kind == 1)
		{
			int size = loader.MeasureCompressedFile(name);
			if (size < 0)
			{
				loaded = false;
			}
			else
			{
				uint buffer = AllocateBuffer(instance, size, loader);
				result = loader.ReadCompressedFile(name, buffer);
			}
		}
		if (loaded && result >= 0)
		{
			loader.StoreGlobal(local ? IdleHolderGlobal : ActiveHolderGlobal, address);
			loader.ParseScript(Read(instance, 0x19C), address + 0x24);
		}
		else
		{
			MarkDead(instance);
		}
		if (local)
		{
			loader.ResetIdleState();
		}
	}

	/// <summary>The size of a quest script holder.</summary>
	public const int QuestScriptHolderSize = 0x1A8;

	/// <summary>The quest file name buffer at <c>0xA95604</c>.</summary>
	public const uint QuestNameBuffer = 0x00A95604;

	/// <summary>
	/// The 0x006BC08C constructor that copies a script already in memory: runs the base constructor and sets the
	/// vtable; for a non-negative <paramref name="size"/> allocates size + 0x400 bytes into +0x19C, copies that many
	/// bytes from <paramref name="source"/>, records the holder in <see cref="IdleHolderGlobal"/>, parses the script
	/// into +0x24 and clears +0x1A4; otherwise sets bit 0 of word +8. Ends with 0x6BD7D8.
	/// </summary>
	[Original(0x006BC08C)]
	public static void ConstructQuestScriptHolderFromMemory(byte[] instance, uint address, uint parent, uint source, int size, IQuestScriptHolderLoader loader)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(loader);
		loader.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AED8);
		if (size < 0)
		{
			MarkDead(instance);
		}
		else
		{
			int length = size + 0x400;
			uint buffer = AllocateBuffer(instance, size, loader);
			loader.Copy(buffer, source, length);
			FinishLocalLoad(instance, address, loader);
		}
		loader.ResetIdleState();
	}

	/// <summary>
	/// The 0x006BC160 constructor that reads the named file from the QUEST directory: runs the base constructor,
	/// sets the vtable and changes to the QUEST directory; when the file exists allocates size + 0x400 bytes into
	/// +0x19C, reads the file (ignoring the result), changes back to "..", records the holder in
	/// <see cref="IdleHolderGlobal"/>, parses the script into +0x24 and clears +0x1A4; a missing file sets bit 0 of
	/// word +8. Ends with 0x6BD7D8.
	/// </summary>
	[Original(0x006BC160)]
	public static void ConstructQuestScriptHolderFromFile(byte[] instance, uint address, uint parent, uint name, IQuestScriptHolderLoader loader)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(loader);
		loader.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AED8);
		loader.ChangeDirectory(QuestDirectoryText);
		int size = loader.MeasureFile(name);
		if (size < 0)
		{
			MarkDead(instance);
		}
		else
		{
			uint buffer = AllocateBuffer(instance, size, loader);
			loader.ReadFile(name, buffer);
			loader.ChangeDirectory(ParentDirectoryText);
			FinishLocalLoad(instance, address, loader);
		}
		loader.ResetIdleState();
	}

	/// <summary>
	/// The 0x006BBE4C factory: by the quest source mode (<c>0xA955E0</c>) allocates a <see cref="QuestScriptHolderSize"/>
	/// holder and builds it from the QUEST file named at <see cref="QuestNameBuffer"/> (modes 1 and 5), from the stored
	/// script (modes 2 and 4) or from the received one (mode 3); other modes or a failed allocation return 0.
	/// </summary>
	[Original(0x006BBE4C)]
	public static uint CreateQuestScriptHolder(int sourceMode, uint parent, uint storedSource, int storedSize, IQuestScriptHolderFactory factory)
	{
		ArgumentNullException.ThrowIfNull(factory);
		if (sourceMode is < 1 or > 5)
		{
			return 0;
		}
		uint address = factory.AllocateObject(QuestScriptHolderSize);
		if (address == 0)
		{
			return 0;
		}
		byte[] instance = factory.Resolve(address);
		switch (sourceMode)
		{
			case 1:
			case 5:
				ConstructQuestScriptHolderFromFile(instance, address, parent, QuestNameBuffer, factory);
				break;
			case 3:
				uint received = factory.ReceivedBuffer();
				ConstructQuestScriptHolderFromMemory(instance, address, parent, received, factory.ReceivedSize(), factory);
				break;
			default:
				ConstructQuestScriptHolderFromMemory(instance, address, parent, storedSource, storedSize, factory);
				break;
		}
		return address;
	}

	/// <summary>
	/// The 0x006BC23C release: when <paramref name="activeHolder"/> (<see cref="ActiveHolderGlobal"/>) is set, clears it
	/// and sets bit 0 of word +8 of that holder.
	/// </summary>
	[Original(0x006BC23C)]
	public static void ReleaseActiveHolder(ref uint activeHolder, Func<uint, byte[]> resolve)
	{
		ArgumentNullException.ThrowIfNull(resolve);
		if (activeHolder == 0)
		{
			return;
		}
		uint holder = activeHolder;
		activeHolder = 0;
		MarkDead(resolve(holder));
	}

	private static void FinishLocalLoad(byte[] instance, uint address, IQuestScriptHolderLoader loader)
	{
		loader.StoreGlobal(IdleHolderGlobal, address);
		loader.ParseScript(Read(instance, 0x19C), address + 0x24);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(0x1A4), 0);
	}

	/// <summary>The 0x006BC630 test: whether the control at +0xA0 of a 0xB3AF28 holder has bit 1 of its word +0x84.</summary>
	[Original(0x006BC630)]
	public static bool IsTripleHolderControlActive(uint holder, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint control = memory.ReadUInt32(holder + 0xA0);
		return control != 0 && (memory.ReadUInt16(control + 0x84) & 2) != 0;
	}

	/// <summary>The 0x006BC654 query: the selected value (0x7365F4) of the control at +0xA0, or -1 without one.</summary>
	[Original(0x006BC654)]
	public static int GetTripleHolderSelection(uint holder, INativeMemory memory, Func<uint, int> selectedValue)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(selectedValue);
		uint control = memory.ReadUInt32(holder + 0xA0);
		return control != 0 ? selectedValue(control) : -1;
	}

	/// <summary>
	/// The 0x006BC66C query: the selected value (0x7365F4) of the control at +0x1C when bit 1 of its word +0x84 is set,
	/// otherwise -1.
	/// </summary>
	[Original(0x006BC66C)]
	public static int GetActiveControlSelection(uint holder, INativeMemory memory, Func<uint, int> selectedValue)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(selectedValue);
		uint control = memory.ReadUInt32(holder + 0x1C);
		return control != 0 && (memory.ReadUInt16(control + 0x84) & 2) != 0 ? selectedValue(control) : -1;
	}

	private static uint AllocateBuffer(byte[] instance, int size, IQuestScriptHolderLoader loader)
	{
		uint buffer = loader.Allocate(size + 0x400);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x19C), buffer);
		return buffer;
	}

	private static void MarkDead(byte[] instance)
	{
		ushort word = BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(8));
		BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(8), (ushort)(word | 1));
	}

	/// <summary>The 0x006BB7FC deleting destructor of <see cref="DestroyBufferHolder"/>.</summary>
	[Original(0x006BB7FC)]
	public static void DeleteBufferHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyBufferHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The 0x006BB8D0 destructor (vtable <c>0xB3AEE8</c>): only the base destructor.</summary>
	[Original(0x006BB8D0)]
	public static void DestroyEmptyHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AEE8);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB8AC deleting destructor of <see cref="DestroyEmptyHolder"/>.</summary>
	[Original(0x006BB8AC)]
	public static void DeleteEmptyHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyEmptyHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BB944 destructor (vtable <c>0xB3AEF8</c>): releases +0x28 and +0x2C, runs 0x6B0BA4 and clears
	/// <see cref="SharedHolderGlobal"/>.
	/// </summary>
	[Original(0x006BB944)]
	public static void DestroySharedHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AEF8);
		Release(instance, 0x28, host);
		Release(instance, 0x2C, host);
		host.ReleaseSharedHandles();
		host.StoreGlobal(SharedHolderGlobal, 0);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB920 deleting destructor of <see cref="DestroySharedHolder"/>.</summary>
	[Original(0x006BB920)]
	public static void DeleteSharedHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroySharedHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BB9FC destructor (vtable <c>0xB3AF08</c>): releases +0x20; when +0x1C points at a record, sets bit 0
	/// of its word +8, clears +0x1C and runs 0x791748(1).
	/// </summary>
	[Original(0x006BB9FC)]
	public static void DestroyMarkedHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AF08);
		Release(instance, 0x20, host);
		uint record = Read(instance, 0x1C);
		if (record != 0)
		{
			Span<byte> word = host.Resolve(record).AsSpan(8, 2);
			BinaryPrimitives.WriteUInt16LittleEndian(word, (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(word) | 1));
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C), 0);
			host.Flush(1);
		}
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BB9D8 deleting destructor of <see cref="DestroyMarkedHolder"/>.</summary>
	[Original(0x006BB9D8)]
	public static void DeleteMarkedHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyMarkedHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BBAB8 destructor (vtable <c>0xB3AF18</c>): releases +0x20 then runs 0x791748(1), then releases +0x1C.
	/// </summary>
	[Original(0x006BBAB8)]
	public static void DestroyPairHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AF18);
		if (Release(instance, 0x20, host))
		{
			host.Flush(1);
		}
		Release(instance, 0x1C, host);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BBA94 deleting destructor of <see cref="DestroyPairHolder"/>.</summary>
	[Original(0x006BBA94)]
	public static void DeletePairHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyPairHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BBB6C destructor (vtable <c>0xB3AF28</c>): releases +0xA4 and +0x9C, then +0xA0 followed by 0x791748(1).
	/// </summary>
	[Original(0x006BBB6C)]
	public static void DestroyTripleHolder(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3AF28);
		Release(instance, 0xA4, host);
		Release(instance, 0x9C, host);
		if (Release(instance, 0xA0, host))
		{
			host.Flush(1);
		}
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BBB48 deleting destructor of <see cref="DestroyTripleHolder"/>.</summary>
	[Original(0x006BBB48)]
	public static void DeleteTripleHolder(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyTripleHolder(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>The two-column table of language script entries per index (<c>0x96A180</c>).</summary>
	public const uint LanguageScriptIndexTable = 0x0096A180;

	/// <summary>The language script names, 0x44 bytes per language (<c>0x9CE700</c>).</summary>
	public const uint LanguageScriptNames = 0x009CE700;

	/// <summary>The language script names used online in session state 3 (<c>0x9CE4E0</c>).</summary>
	public const uint OnlineLanguageScriptNames = 0x009CE4E0;

	/// <summary>
	/// 0x006BD574: loads the language-specific quest script into a new active holder (0xB3AED8 constructor inlined).
	/// The column of <see cref="LanguageScriptIndexTable"/> is 0 when <paramref name="sceneMode"/> (0x7A61A4) is 10 and 1
	/// otherwise; nothing happens for an entry of -1. The name table is <see cref="OnlineLanguageScriptNames"/> when
	/// <paramref name="sessionFlag"/> (<c>[0x9F9860]</c>) is 1 and <paramref name="sessionState"/> (<c>[0xA9CD68]</c>)
	/// is 3. The holder is built under <paramref name="parent"/> (<c>[0xACA360]</c>) with +0x1A4 = 1; a missing file
	/// marks it dead, otherwise the file is read into a buffer 0x400 bytes larger, the holder becomes the active holder
	/// and its script is parsed.
	/// </summary>
	[Original(0x006BD574)]
	public static void LoadLanguageScriptHolder(int sceneMode, int index, int sessionFlag, int sessionState, int language, uint parent,
		INativeMemory memory, IQuestScriptHolderFactory factory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(factory);
		int column = sceneMode == 10 ? 0 : 1;
		int entry = (int)memory.ReadUInt32((uint)(LanguageScriptIndexTable + index * 8 + column * 4));
		if (entry == -1)
		{
			return;
		}
		uint names = sessionFlag == 1 && sessionState == 3 ? OnlineLanguageScriptNames : LanguageScriptNames;
		uint address = factory.AllocateObject(QuestScriptHolderSize);
		if (address == 0)
		{
			return;
		}
		uint name = memory.ReadUInt32((uint)(names + language * 0x44 + entry * 4));
		byte[] instance = factory.Resolve(address);
		factory.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3AED8);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1A4), 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x19C), 0);
		int size = factory.MeasureFile(name);
		if (size < 0)
		{
			MarkDead(instance);
			return;
		}
		uint buffer = factory.Allocate(size + 0x400);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x19C), buffer);
		factory.ReadFile(name, buffer);
		factory.StoreGlobal(ActiveHolderGlobal, address);
		factory.ParseScript(buffer, address + 0x24);
	}

	/// <summary>The global 0x006BD8D0 clears (<c>0xA95D3C</c>).</summary>
	public const uint RenderObjectGlobal = 0x00A95D3C;

	/// <summary>The size of the render object 0x006BDFF4 allocates.</summary>
	public const int RenderObjectSize = 0x480;

	/// <summary>The name 0x006BE070 copies to +0x434 (<c>0x96B75C</c>).</summary>
	public static ReadOnlySpan<byte> RenderObjectName => "dummy.dat"u8;

	/// <summary>
	/// 0x006DAEFC: the sub-object constructor: vtable <c>0xB3CB28</c>, +0x40C cleared, the 0x400 bytes at +4 cleared
	/// and +0x404/+0x408 cleared.
	/// </summary>
	[Original(0x006DAEFC)]
	public static void ConstructSubobject(Span<byte> subobject)
	{
		BinaryPrimitives.WriteUInt32LittleEndian(subobject, 0x00B3CB28);
		BinaryPrimitives.WriteUInt32LittleEndian(subobject[0x40C..], 0);
		subobject.Slice(4, 0x400).Clear();
		BinaryPrimitives.WriteUInt32LittleEndian(subobject[0x404..], 0);
		BinaryPrimitives.WriteUInt32LittleEndian(subobject[0x408..], 0);
	}

	/// <summary>
	/// The 0x006BE070 constructor of the render object <see cref="DestroyBufferedRenderObject"/> tears down: base
	/// constructor under <paramref name="parent"/>, the sub-object at +0x1C, vtables <c>0xB3B020</c>/<c>0xB3B030</c>, the
	/// kind (<c>[0x9CEAB0]</c>) at +4, <see cref="RenderObjectName"/> at +0x434, +0x454 = 1, +0x474 = 0x78, the other
	/// fields from +0x42C to +0x47C cleared, and the object becomes <paramref name="renderObject"/> (<c>[0xA95D3C]</c>).
	/// </summary>
	[Original(0x006BE070)]
	public static void ConstructBufferedRenderObject(byte[] instance, uint address, uint parent, int kind, IRenderObjectHost host, ref uint renderObject)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		ConstructSubobject(instance.AsSpan(0x1C));
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3B020);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C), 0x00B3B030);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x42C), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x430), 0);
		RenderObjectName.CopyTo(instance.AsSpan(0x434));
		instance[0x434 + RenderObjectName.Length] = 0;
		foreach (int offset in (ReadOnlySpan<int>)[0x458, 0x45C, 0x460, 0x464, 0x468, 0x46C, 0x470, 0x478, 0x47C])
		{
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), 0);
		}
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x454), 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x474), 0x78);
		renderObject = address;
	}

	/// <summary>
	/// The 0x006BDFF4 factory: returns <paramref name="renderObject"/> (<c>[0xA95D3C]</c>) when one exists; otherwise
	/// allocates and builds one under <paramref name="parent"/> (<c>[0xACA384]</c>), or returns 0 when allocation fails.
	/// </summary>
	[Original(0x006BDFF4)]
	public static uint CreateBufferedRenderObject(uint parent, int kind, IRenderObjectHost host, ref uint renderObject)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (renderObject != 0)
		{
			return renderObject;
		}
		uint address = host.AllocateObject(RenderObjectSize);
		if (address != 0)
		{
			ConstructBufferedRenderObject(host.Resolve(address), address, parent, kind, host, ref renderObject);
		}
		return address;
	}

	/// <summary>0x006C0084: releases and clears the handle at +0x34.</summary>
	[Original(0x006C0084)]
	public static void ReleaseAttachedHandle(Span<byte> instance, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		ReleaseAt(instance, 0x34, host);
	}

	/// <summary>0x006DAF34: releases and clears the handle at +0x40C of the sub-object.</summary>
	[Original(0x006DAF34)]
	public static void ReleaseSubobjectHandle(Span<byte> subobject, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		ReleaseAt(subobject, 0x40C, host);
	}

	/// <summary>0x006DAED4: the sub-object destructor: vtable <c>0xB3CB28</c>, then releases and clears +0x40C.</summary>
	[Original(0x006DAED4)]
	public static void DestroySubobject(Span<byte> subobject, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(subobject, 0x00B3CB28);
		ReleaseAt(subobject, 0x40C, host);
	}

	/// <summary>0x006BD7F0: when +0x494 is set, releases the handle of the sub-object at +0x1C and clears +0x494.</summary>
	[Original(0x006BD7F0)]
	public static void ReleasePendingSubobject(byte[] instance, IResourceHolderHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (Read(instance, 0x494) != 0)
		{
			ReleaseSubobjectHandle(instance.AsSpan(0x1C), host);
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x494), 0);
		}
	}

	/// <summary>
	/// 0x006BFA44: the constructor of the object <see cref="DestroyAttachedHandleObject"/> tears down: base constructor
	/// under <paramref name="parent"/>, vtable <c>0xB3B010</c>, the kind (<c>[0x9CEAAC]</c>) at +4, <paramref name="value"/>
	/// at +0x28, +0x2C = 0xC, +0x30 = 0x65 and +0x1C, +0x20, +0x24, +0x34 and +0x38 cleared.
	/// </summary>
	[Original(0x006BFA44)]
	public static void ConstructAttachedHandleObject(byte[] instance, uint parent, uint value, int kind, IRenderObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, 0x00B3B010);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x2C), 0xC);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x30), 0x65);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x28), value);
		foreach (int offset in (ReadOnlySpan<int>)[0x1C, 0x20, 0x24, 0x34, 0x38])
		{
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), 0);
		}
	}

	/// <summary>The 0x006BD838 destructor (vtable <c>0xB3B010</c>): releases +0x38, then +0x34 (0x6C0084).</summary>
	[Original(0x006BD838)]
	public static void DestroyAttachedHandleObject(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3B010);
		Release(instance, 0x38, host);
		ReleaseAttachedHandle(instance, host);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BD814 deleting destructor of <see cref="DestroyAttachedHandleObject"/>.</summary>
	[Original(0x006BD814)]
	public static void DeleteAttachedHandleObject(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyAttachedHandleObject(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BD8D0 destructor (vtables <c>0xB3B020</c>, <c>0xB3B030</c> at +0x1C): frees the buffers at +0x468 and
	/// +0x46C (0x82E960), releases +0x478 and +0x47C, clears <see cref="RenderObjectGlobal"/> and destroys the sub-object
	/// at +0x1C (<see cref="DestroySubobject"/>).
	/// </summary>
	[Original(0x006BD8D0)]
	public static void DestroyBufferedRenderObject(byte[] instance, IResourceHolderHost host)
	{
		Begin(instance, host, 0x00B3B020);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C), 0x00B3B030);
		FreeBufferAt(instance, 0x468, host);
		FreeBufferAt(instance, 0x46C, host);
		Release(instance, 0x478, host);
		Release(instance, 0x47C, host);
		host.StoreGlobal(RenderObjectGlobal, 0);
		DestroySubobject(instance.AsSpan(0x1C), host);
		host.DestroyBase(instance);
	}

	/// <summary>The 0x006BD8AC deleting destructor of <see cref="DestroyBufferedRenderObject"/>.</summary>
	[Original(0x006BD8AC)]
	public static void DeleteBufferedRenderObject(byte[] instance, int flags, IResourceHolderHost host)
	{
		DestroyBufferedRenderObject(instance, host);
		FreeIfFlagged(instance, flags, host);
	}

	/// <summary>
	/// The 0x006BD9C0 adjustor thunk the +0x1C vtable uses: moves the pointer back to the object and runs
	/// <see cref="DeleteBufferedRenderObject"/>; <paramref name="instance"/> is the whole object.
	/// </summary>
	[Original(0x006BD9C0)]
	public static void DeleteBufferedRenderObjectFromSubobject(byte[] instance, int flags, IResourceHolderHost host) =>
		DeleteBufferedRenderObject(instance, flags, host);

	private static void FreeBufferAt(byte[] instance, int offset, IResourceHolderHost host)
	{
		uint buffer = Read(instance, offset);
		if (buffer != 0)
		{
			host.FreeBuffer(buffer);
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), 0);
		}
	}

	private static void ReleaseAt(Span<byte> instance, int offset, IResourceHolderHost host)
	{
		uint handle = BinaryPrimitives.ReadUInt32LittleEndian(instance[offset..]);
		if (handle != 0)
		{
			host.ReleaseHandle(handle);
			BinaryPrimitives.WriteUInt32LittleEndian(instance[offset..], 0);
		}
	}

	private static void Begin(byte[] instance, IResourceHolderHost host, uint vtable)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
	}

	private static uint Read(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static bool Release(byte[] instance, int offset, IResourceHolderHost host)
	{
		uint handle = Read(instance, offset);
		if (handle == 0)
		{
			return false;
		}
		host.ReleaseHandle(handle);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), 0);
		return true;
	}

	private static void FreeIfFlagged(byte[] instance, int flags, IResourceHolderHost host)
	{
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}
