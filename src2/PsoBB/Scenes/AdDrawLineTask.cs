using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the AdDrawLine task at 0x00408280..0x00408C20 calls.</summary>
public interface IAdDrawLineHost : INativeObjectHost
{
	/// <summary>Calls the deleting destructor read from an object's vtable slot 0 (thiscall flags, ret 4).</summary>
	void DeleteVirtual(uint function, uint instance, int flags);

	/// <summary>Calls the table getter read from the archive's vtable slot 1 (thiscall) and returns its result.</summary>
	uint GetArchiveData(uint function, uint archive);

	/// <summary>0x8581C5: operator new (cdecl size); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x5D7150: loads a PRS archive by name into an archive object (thiscall name, size; ret 8).</summary>
	void LoadArchive(uint archive, uint name, int size);

	/// <summary>0x817574: runs a task and its children (thiscall).</summary>
	void RunTasks(uint task);

	/// <summary>0x818F50: draws the visible children of a task (thiscall).</summary>
	void RenderTasks(uint task);

	/// <summary>0x8173D0: returns non-zero when the task's draw is deferred (thiscall).</summary>
	int DeferRender(uint instance);

	/// <summary>0x7A61A4: returns the current scene mode.</summary>
	int GetSceneMode();

	/// <summary>0x7A93D8: switches to the screen view.</summary>
	void UseScreenView();

	/// <summary>0x7A9318: restores the view.</summary>
	void RestoreView();

	/// <summary>0x7A9044: sets render states 0 to 8 and 1 to 6.</summary>
	void ApplyBaseRenderStates();

	/// <summary>0x82B1A0: draws a strip of vertices (cdecl vertices, count, mode).</summary>
	void DrawStrip(uint vertices, int count, int mode);
}

/// <summary>
/// The AdDrawLine task: line groups (vtable <c>0xAF2540</c>, 0x2C bytes) that spawn line segments (vtable
/// <c>0xAF2550</c>, 0xB0 bytes) from the table loaded out of "AdDrawLineTask.prs"; each segment grows a quad from its
/// start towards its end and, once grown, spawns the segments keyed by its id.
/// </summary>
public static class AdDrawLineTask
{
	/// <summary>The line group's vtable.</summary>
	public const uint GroupVtable = 0x00AF2540;

	/// <summary>The line segment's vtable.</summary>
	public const uint SegmentVtable = 0x00AF2550;

	/// <summary>The dword a segment copies to +4.</summary>
	public const uint SegmentTag = 0x009A3028;

	/// <summary>The dword a group copies to +4.</summary>
	public const uint GroupTag = 0x009A302C;

	/// <summary>The global holding the line table (12-byte entries: count, key pairs, records).</summary>
	public const uint LineTable = 0x00A3AD14;

	/// <summary>The global holding the archive object.</summary>
	public const uint ArchiveHeld = 0x00A3AD18;

	/// <summary>The archive name "AdDrawLineTask.prs".</summary>
	public const uint ArchiveName = 0x008F8F64;

	/// <summary>The view mode global the group's draw checks in scene mode 2.</summary>
	public const uint ViewMode = 0x00A16380;

	/// <summary>The key marking a table pair the group itself spawns.</summary>
	public const uint GroupKey = 0xFFFFFFFF;

	private const uint Owner = 0x1C;
	private const uint Id = 0x20;
	private const uint Time = 0x4C;
	private const uint Length = 0x50;

	/// <summary>The line group's destructor: deletes the child task (+0x20) through its vtable, then the base destructor.</summary>
	[Original(0x00408280)]
	public static void DestroyGroup(uint instance, INativeMemory memory, IAdDrawLineHost host)
	{
		uint child = memory.ReadUInt32(instance + 0x20);
		memory.WriteUInt32(instance, GroupVtable);
		if (child != 0)
			host.DeleteVirtual(memory.ReadUInt32(memory.ReadUInt32(child)), child, 1);
		host.DestroyBase(instance);
	}

	/// <summary>The line group's deleting destructor (thiscall flags, ret 4).</summary>
	[Original(0x0040825C)]
	public static void DeleteGroup(uint instance, int flags, INativeMemory memory, IAdDrawLineHost host) =>
		NativeObjects.Delete(instance, flags, i => DestroyGroup(i, memory, host), host);

	/// <summary>The line segment's destructor.</summary>
	[Original(0x0040830C)]
	public static void DestroySegment(uint instance, INativeMemory memory, IAdDrawLineHost host) =>
		NativeObjects.Destroy(instance, SegmentVtable, memory, host);

	/// <summary>The line segment's deleting destructor (thiscall flags, ret 4).</summary>
	[Original(0x004082E8)]
	public static void DeleteSegment(uint instance, int flags, INativeMemory memory, IAdDrawLineHost host) =>
		NativeObjects.Delete(instance, flags, i => DestroySegment(i, memory, host), host);

	/// <summary>Creates a segment from <paramref name="record"/> unless it is absent or its speed (+0x24) is zero or NaN (cdecl).</summary>
	[Original(0x00408368)]
	public static uint CreateSegment(uint parent, uint record, uint owner, INativeMemory memory, IAdDrawLineHost host)
	{
		if (record == 0 || IsZeroOrNaN(Single(memory, record + 0x24)))
			return 0;
		uint segment = host.Allocate(0xB0);
		if (segment == 0)
			return 0;
		ConstructSegment(segment, parent, record, owner, memory, host);
		return segment;
	}

	/// <summary>
	/// The segment constructor (thiscall parent, record, owner; ret 0xC): copies the 0x2C-byte record to +0x20, derives the
	/// step per frame from the length over the speed, and starts the quad (+0x64, four vertices) collapsed at the start point.
	/// </summary>
	[Original(0x0040840C)]
	public static uint ConstructSegment(uint instance, uint parent, uint record, uint owner, INativeMemory memory, IAdDrawLineHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, SegmentVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SegmentTag));
		memory.WriteUInt32(instance + Owner, owner);
		for (uint offset = 0; offset < 0x2C; offset += 4)
			memory.WriteUInt32(instance + Id + offset, memory.ReadUInt32(record + offset));
		double startX = Single(memory, record + 4), startY = Single(memory, record + 8);
		float startDepth = (float)(-1.0 / Single(memory, record + 0xC));
		float endDepth = (float)(-1.0 / Single(memory, record + 0x1C));
		memory.WriteUInt32(instance + 0x2C, BitConverter.SingleToUInt32Bits(startDepth));
		memory.WriteUInt32(instance + 0x3C, BitConverter.SingleToUInt32Bits(endDepth));
		double dx = Single(memory, record + 0x14) - startX, dy = Single(memory, record + 0x18) - startY;
		double dxRounded = (float)dx, dyRounded = (float)dy;
		double length = SignedSquareRoot((float)(dx * dx + dy * dy));
		double frames = length / Single(memory, record + 0x24);
		Store(memory, instance + Length, frames);
		Store(memory, instance + 0x54, dxRounded / frames);
		Store(memory, instance + 0x58, dyRounded / frames);
		Store(memory, instance + 0x5C, ((double)endDepth - startDepth) / frames);
		memory.WriteUInt32(instance + Time, 0);
		uint startColor = memory.ReadUInt32(record + 0x10), endColor = memory.ReadUInt32(record + 0x20);
		for (int channel = 0; channel < 4; channel++)
		{
			int delta = (int)((endColor >> (8 * channel)) & 0xFF) - (int)((startColor >> (8 * channel)) & 0xFF);
			memory.WriteByte(instance + 0x60 + (uint)channel, (byte)FloatingPointMath.TruncateToInt64(delta / frames));
		}
		double halfWidth = Single(memory, record + 0x28) / 2.0;
		double offsetY = dxRounded * halfWidth / length;
		double offsetX = -dyRounded * halfWidth / length;
		Store(memory, instance + 0xAC, offsetY);
		Store(memory, instance + 0xA8, offsetX);
		for (uint vertex = 0x64; vertex < 0xA4; vertex += 0x10)
		{
			bool plus = vertex is 0x64 or 0x84;
			Store(memory, instance + vertex, plus ? startX + offsetX : startX - offsetX);
			Store(memory, instance + vertex + 4, plus ? startY + offsetY : startY - offsetY);
			memory.WriteUInt32(instance + vertex + 8, BitConverter.SingleToUInt32Bits(startDepth));
			memory.WriteUInt32(instance + vertex + 0xC, startColor);
		}
		memory.WriteUInt32(instance + 0xA4, startColor);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 0x10));
		return instance;
	}

	/// <summary>
	/// The line group constructor (thiscall parent, table entry, scale; ret 0xC): creates the child task (+0x20) and the
	/// segments of the entry's pairs keyed -1, applying the scale to them and to the child's existing segments.
	/// </summary>
	[Original(0x004086AC)]
	public static uint ConstructGroup(uint instance, uint parent, uint entry, float scale, INativeMemory memory, IAdDrawLineHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, GroupVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(GroupTag));
		memory.WriteUInt32(instance + 0x1C, entry);
		uint child = host.Allocate(0x1C);
		if (child != 0)
			host.ConstructBase(child, 0);
		memory.WriteUInt32(instance + 0x20, child);
		memory.WriteUInt32(instance + 0x24, BitConverter.SingleToUInt32Bits(scale));
		memory.WriteUInt32(instance + 0x28, 1);
		for (uint segment = memory.ReadUInt32(child + 0x18); segment != 0; segment = memory.ReadUInt32(segment + 0x10))
			ApplyScale(segment, scale, memory);
		SpawnSegments(instance, GroupKey, memory, host);
		return instance;
	}

	/// <summary>Creates the line group of entry <paramref name="index"/> of the table at <c>0xA3AD14</c>; zero without a table (cdecl).</summary>
	[Original(0x004088B8)]
	public static uint CreateGroup(uint parent, int index, float scale, INativeMemory memory, IAdDrawLineHost host)
	{
		if (memory.ReadUInt32(LineTable) == 0)
			return 0;
		uint group = host.Allocate(0x2C);
		if (group == 0)
			return 0;
		ConstructGroup(group, parent, memory.ReadUInt32(LineTable) + 12 * (uint)index, scale, memory, host);
		return group;
	}

	/// <summary>Deletes the archive held at <c>0xA3AD18</c> through its vtable and clears <c>0xA3AD18</c> and <c>0xA3AD14</c>.</summary>
	[Original(0x00408960)]
	public static void ReleaseArchive(INativeMemory memory, IAdDrawLineHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveHeld);
		if (archive == 0)
			return;
		host.DeleteVirtual(memory.ReadUInt32(memory.ReadUInt32(archive)), archive, 1);
		memory.WriteUInt32(ArchiveHeld, 0);
		memory.WriteUInt32(LineTable, 0);
	}

	/// <summary>The line group's step: runs the child task, or marks the group for release (word +8 bit 0) without one.</summary>
	[Original(0x00408980)]
	public static void StepGroup(uint instance, INativeMemory memory, IAdDrawLineHost host)
	{
		uint child = memory.ReadUInt32(instance + 0x20);
		if (child != 0)
			host.RunTasks(child);
		else
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The line group's draw: without the flag at +0x28 it may defer and draws in the screen view; with it, it skips
	/// scene mode 2 while <c>0xA16380</c> is 1.
	/// </summary>
	[Original(0x004089A0)]
	public static void DrawGroup(uint instance, INativeMemory memory, IAdDrawLineHost host)
	{
		if (memory.ReadUInt32(instance + 0x28) == 0)
		{
			if (host.DeferRender(instance) != 0)
				return;
			host.UseScreenView();
		}
		else if (host.GetSceneMode() == 2 && memory.ReadUInt32(ViewMode) == 1)
			return;
		host.ApplyBaseRenderStates();
		uint child = memory.ReadUInt32(instance + 0x20);
		if (child != 0)
			host.RenderTasks(child);
		if (memory.ReadUInt32(instance + 0x28) == 0)
			host.RestoreView();
	}

	/// <summary>
	/// The segment's step: shows it (clears word +8 bit 4) and moves the head vertices one step until the time (+0x4C)
	/// reaches the length; then pins the head to the end point, spawns the owner's segments keyed by its id and sets bit 2.
	/// </summary>
	[Original(0x004089F8)]
	public static void StepSegment(uint instance, INativeMemory memory, IAdDrawLineHost host)
	{
		double time = 1.0 + Single(memory, instance + Time);
		ushort word = (ushort)(memory.ReadUInt16(instance + 8) & 0xFFEF);
		if (!(time >= Single(memory, instance + Length)))
		{
			Store(memory, instance + Time, time);
			for (uint vertex = 0x84; vertex < 0xA4; vertex += 0x10)
				for (uint axis = 0; axis < 0xC; axis += 4)
					Store(memory, instance + vertex + axis, (double)Single(memory, instance + vertex + axis) + Single(memory, instance + 0x54 + axis));
			memory.WriteUInt16(instance + 8, word);
			for (uint channel = 0; channel < 4; channel++)
				memory.WriteByte(instance + 0xA4 + channel, (byte)(memory.ReadByte(instance + 0xA4 + channel) + memory.ReadByte(instance + 0x60 + channel)));
			uint color = memory.ReadUInt32(instance + 0xA4);
			memory.WriteUInt32(instance + 0x90, color);
			memory.WriteUInt32(instance + 0xA0, color);
			return;
		}
		double endX = Single(memory, instance + 0x34), endY = Single(memory, instance + 0x38);
		double offsetX = Single(memory, instance + 0xA8), offsetY = Single(memory, instance + 0xAC);
		Store(memory, instance + 0x84, endX + offsetX);
		Store(memory, instance + 0x88, endY + offsetY);
		Store(memory, instance + 0x94, endX - offsetX);
		Store(memory, instance + 0x98, endY - offsetY);
		uint depth = memory.ReadUInt32(instance + 0x3C), endColor = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x8C, depth);
		memory.WriteUInt32(instance + 0x90, endColor);
		memory.WriteUInt32(instance + 0x9C, depth);
		memory.WriteUInt32(instance + 0xA0, endColor);
		uint owner = memory.ReadUInt32(instance + Owner);
		if (owner != 0)
		{
			memory.WriteUInt16(instance + 8, word);
			if (SpawnSegments(owner, memory.ReadUInt32(instance + Id), memory, host))
				word = memory.ReadUInt16(instance + 8);
		}
		memory.WriteUInt16(instance + 8, (ushort)(word | 4));
	}

	/// <summary>The segment's draw: the quad at +0x64 as a four-vertex strip.</summary>
	[Original(0x00408C04)]
	public static void DrawSegment(uint instance, IAdDrawLineHost host)
	{
		host.ApplyBaseRenderStates();
		host.DrawStrip(instance + 0x64, 4, 1);
	}

	/// <summary>Loads "AdDrawLineTask.prs" into a 0xC-byte archive held at <c>0xA3AD18</c> and stores its table at <c>0xA3AD14</c>; returns the table.</summary>
	[Original(0x00408C20)]
	public static uint LoadArchive(INativeMemory memory, IAdDrawLineHost host)
	{
		uint archive = host.NewMemory(0xC);
		if (archive != 0)
			host.LoadArchive(archive, ArchiveName, 0x6000);
		memory.WriteUInt32(ArchiveHeld, archive);
		if (archive == 0)
			return 0;
		uint table = host.GetArchiveData(memory.ReadUInt32(memory.ReadUInt32(archive) + 4), archive);
		memory.WriteUInt32(LineTable, table);
		return table;
	}

	/// <summary>
	/// Creates the segments of the group's table entry (+0x1C) whose pair key is <paramref name="key"/>, under the group's
	/// child task, and applies the group's scale (+0x24); returns whether the entry had pairs.
	/// </summary>
	private static bool SpawnSegments(uint group, uint key, INativeMemory memory, IAdDrawLineHost host)
	{
		uint entry = memory.ReadUInt32(group + 0x1C);
		if (memory.ReadUInt32(entry) == 0)
			return false;
		uint index = 0;
		do
		{
			uint pair = memory.ReadUInt32(entry + 4) + 8 * index;
			if (memory.ReadUInt32(pair) == key)
			{
				uint record = memory.ReadUInt32(entry + 8) + 0x2C * memory.ReadUInt32(pair + 4);
				uint segment = CreateSegment(memory.ReadUInt32(group + 0x20), record, group, memory, host);
				if (segment != 0)
					ApplyScale(segment, Single(memory, group + 0x24), memory);
			}
			index++;
			entry = memory.ReadUInt32(group + 0x1C);
		}
		while (index != memory.ReadUInt32(entry));
		return true;
	}

	/// <summary>Stores -1 / <paramref name="scale"/> as the depth of the segment's ends and vertices and clears its depth step, unless the scale is zero or NaN.</summary>
	private static void ApplyScale(uint segment, float scale, INativeMemory memory)
	{
		if (IsZeroOrNaN(scale))
			return;
		uint depth = BitConverter.SingleToUInt32Bits((float)(-1.0 / scale));
		foreach (uint offset in (ReadOnlySpan<uint>)[0x2C, 0x3C, 0x6C, 0x7C, 0x8C, 0x9C])
			memory.WriteUInt32(segment + offset, depth);
		memory.WriteUInt32(segment + 0x5C, 0);
	}

	/// <summary>0x82DC9C's signed square root, kept at register (double) precision as the x87 returns it.</summary>
	private static double SignedSquareRoot(float value) => value >= 0f ? Math.Sqrt(value) : -Math.Sqrt(-(double)value);

	private static bool IsZeroOrNaN(float value) => value == 0f || float.IsNaN(value);

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void Store(INativeMemory memory, uint address, double value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits((float)value));
}
