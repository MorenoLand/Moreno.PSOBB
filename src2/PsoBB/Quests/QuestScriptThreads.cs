using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Quests;

/// <summary>The native services the quest script thread constructors call.</summary>
public interface IQuestScriptThreadHost
{
	/// <summary>0x8193CC: the base constructor, given the parent (the quest script holder).</summary>
	void ConstructBase(byte[] instance, uint parent);

	/// <summary>0x5CABA4: allocates a thread object; zero on failure.</summary>
	uint AllocateObject(int size);

	/// <summary>Resolves an allocated thread to its bytes.</summary>
	byte[] Resolve(uint address);

	/// <summary>0x8172D4: attaches the thread to another parent (thiscall on the thread).</summary>
	void Attach(uint thread, uint parent);
}

/// <summary>
/// The quest script thread (vtable <c>0xB3AEE8</c>, 0x198 bytes): a copy of the local holder's parsed script header
/// at +0x1C, started at the label whose entry point it stores at +0x3C.
/// </summary>
public static class QuestScriptThreads
{
	/// <summary>The size of a script thread.</summary>
	public const int ThreadSize = 0x198;

	/// <summary>The vtable a script thread gets.</summary>
	public const uint Vtable = 0x00B3AEE8;

	/// <summary>The bytes of the holder's parsed script (+0x24) a thread copies to +0x1C.</summary>
	public const int ScriptCopyLength = 0x178;

	/// <summary>
	/// The 0x006BC800 constructor: base constructor under <paramref name="holder"/>, the vtable, the kind
	/// (<c>[0x9CEA28]</c>) at +4, a copy of the holder's script at +0x1C, the entry of <paramref name="label"/> from the
	/// label table (copied pointer at +0x20) at +0x3C and +0x194 cleared; an entry of -1 sets bit 0 of word +8.
	/// </summary>
	[Original(0x006BC800)]
	public static void Construct(byte[] instance, uint holder, int label, int kind, INativeMemory memory, IQuestScriptThreadHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, holder);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		for (int offset = 0; offset < ScriptCopyLength; offset += 4)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C + offset), memory.ReadUInt32((uint)(holder + 0x24 + offset)));
		}
		uint labelTable = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(0x20));
		int entry = (int)memory.ReadUInt32((uint)(labelTable + label * 4));
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(0x3C), entry);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x194), 0);
		if (entry == -1)
		{
			ushort word = BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(8));
			BinaryPrimitives.WriteUInt16LittleEndian(instance.AsSpan(8), (ushort)(word | 1));
		}
	}

	/// <summary>The 0x006BC76C factory: a thread at <paramref name="label"/> under the local holder, or 0 without one.</summary>
	[Original(0x006BC76C)]
	public static uint Create(int label, uint localHolder, int kind, INativeMemory memory, IQuestScriptThreadHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return localHolder == 0 ? 0 : Allocate(label, localHolder, kind, memory, host);
	}

	/// <summary>
	/// The 0x006BC86C factory: <see cref="Create"/>, then attaches (0x8172D4) the new thread to
	/// <paramref name="attachParent"/> (<c>[0xACA384]</c>).
	/// </summary>
	[Original(0x006BC86C)]
	public static uint CreateAttached(int label, uint localHolder, uint attachParent, int kind, INativeMemory memory, IQuestScriptThreadHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint thread = Create(label, localHolder, kind, memory, host);
		if (thread != 0)
		{
			host.Attach(thread, attachParent);
		}
		return thread;
	}

	/// <summary>
	/// The 0x006BC920 factory: a thread at the label stored for <paramref name="floor"/> (<c>[0xAAFCA0]</c>) in the floor
	/// slots, or 0 when that slot is -1 or there is no local holder.
	/// </summary>
	[Original(0x006BC920)]
	public static uint CreateForFloor(int floor, int[] floorSlots, uint localHolder, int kind, INativeMemory memory, IQuestScriptThreadHost host)
	{
		ArgumentNullException.ThrowIfNull(floorSlots);
		ArgumentNullException.ThrowIfNull(host);
		if (floorSlots[floor] == -1 || localHolder == 0)
		{
			return 0;
		}
		return Allocate(floorSlots[floor], localHolder, kind, memory, host);
	}

	/// <summary>The vtable the shared script thread gets.</summary>
	public const uint SharedVtable = 0x00B3AEF8;

	/// <summary>
	/// The 0x006BCE9C constructor of the shared script thread: base constructor with no parent, vtable
	/// <see cref="SharedVtable"/>, the kind (<c>[0x9CEA2C]</c>) at +4, a copy of the holder's script at +0x1C, the entry
	/// of <paramref name="label"/> at +0x3C (an entry of -1 is kept as is) and +0x194 cleared; the thread becomes
	/// <paramref name="sharedThread"/> (<c>[0xA95AA0]</c>).
	/// </summary>
	[Original(0x006BCE9C)]
	public static void ConstructShared(byte[] instance, uint address, uint holder, int label, int kind, INativeMemory memory,
		IQuestScriptThreadHost host, ref uint sharedThread)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, 0);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, SharedVtable);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(4), kind);
		for (int offset = 0; offset < ScriptCopyLength; offset += 4)
		{
			BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x1C + offset), memory.ReadUInt32((uint)(holder + 0x24 + offset)));
		}
		uint labelTable = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(0x20));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x3C), memory.ReadUInt32((uint)(labelTable + label * 4)));
		sharedThread = address;
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x194), 0);
	}

	/// <summary>
	/// The 0x006BCDEC factory of the shared script thread: 0 without a local holder; otherwise allocates and builds it
	/// (<see cref="ConstructShared"/>) and attaches it to <paramref name="attachParent"/> (<c>[0xACA384]</c>), which the
	/// original does even when the allocation failed (with a null thread).
	/// </summary>
	[Original(0x006BCDEC)]
	public static uint CreateShared(int label, uint localHolder, uint attachParent, int kind, INativeMemory memory,
		IQuestScriptThreadHost host, ref uint sharedThread)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (localHolder == 0)
		{
			return 0;
		}
		uint thread = host.AllocateObject(ThreadSize);
		if (thread != 0)
		{
			ConstructShared(host.Resolve(thread), thread, localHolder, label, kind, memory, host, ref sharedThread);
		}
		host.Attach(thread, attachParent);
		return thread;
	}

	private static uint Allocate(int label, uint holder, int kind, INativeMemory memory, IQuestScriptThreadHost host)
	{
		uint thread = host.AllocateObject(ThreadSize);
		if (thread != 0)
		{
			Construct(host.Resolve(thread), holder, label, kind, memory, host);
		}
		return thread;
	}
}
