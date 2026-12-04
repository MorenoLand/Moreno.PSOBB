using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the screen decorations at 0x0040C03C..0x0040CF30 call.</summary>
public interface IScreenDecorationHost : INativeObjectHost
{
	/// <summary>0x508DB8: copies a three-dword vector into an effect record's <c>+0x6C..+0x74</c> (thiscall on the record, ret 4).</summary>
	void SetEffectPrimaryVector(uint effect, uint vector);

	/// <summary>0x508DD0: copies a three-dword vector into an effect record's <c>+0x78..+0x80</c> (thiscall on the record, ret 4).</summary>
	void SetEffectSecondaryVector(uint effect, uint vector);

	/// <summary>0x50A0EC: spawns an effect record at a three-float position (cdecl position, sprite, self-owned); zero on failure.</summary>
	uint SpawnEffect(uint position, int sprite, int selfOwned);

	/// <summary>0x508EFC: ORs <paramref name="flags"/> into an effect record's word <c>+0x2C</c> (thiscall on the record, ret 4).</summary>
	void SetEffectFlags(uint effect, int flags);

	/// <summary>0x508F48: sets bit 0 of an effect record's word <c>+0x2C</c> (thiscall on the record).</summary>
	void MarkEffect(uint effect);

	/// <summary>0x40B990: constructs the decoration set's 0x158-byte child task (vtable <c>0xAF2870</c>) under a parent (thiscall, ret 4).</summary>
	void ConstructDecorationChild(uint instance, uint parent);

	/// <summary>
	/// 0x82B558: draws a line strip (cdecl record, count, raw depth, mode); the record holds the positions, the colours,
	/// a zero dword and the vertex count.
	/// </summary>
	void DrawLines(ReadOnlySpan<uint> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, uint depth, int mode);

	/// <summary>
	/// 0x82B5D8: draws a coloured polygon (cdecl record, count, raw depth, mode); the record holds the positions, the
	/// colours, a zero dword and the vertex count.
	/// </summary>
	void DrawPolygon(ReadOnlySpan<uint> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, uint depth, int mode);
}

/// <summary>
/// The decoration set (vtable <c>0xAF2998</c>): creates the overlay layers, frame panels and effect grids into the slots
/// at <c>0xA3ADDC..0xA3AE04</c> and holds one child task at <c>+0x1C</c>.
/// </summary>
public static class DecorationSet
{
	/// <summary>The decoration set's vtable.</summary>
	public const uint Vtable = 0x00AF2998;

	/// <summary>The dword the set copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3144;

	/// <summary>The size of the child task constructed by 0x40B990.</summary>
	public const int ChildSize = 0x158;

	private const uint Child = 0x1C;

	// The slots the destructor marks, in its order: grids 2..0, panels 1..0, overlays 2..0.
	private static readonly uint[] MarkedSlots =
		[0x00A3AE04, 0x00A3AE00, 0x00A3ADFC, 0x00A3ADF4, 0x00A3ADF0, 0x00A3ADE4, 0x00A3ADE0, 0x00A3ADDC];

	/// <summary>
	/// The set's deleting destructor: releases the child at +0x1C, marks the task in every slot for release (word +8 |= 1,
	/// slots kept), destroys the base and frees the set when bit 0 of the flags is set.
	/// </summary>
	[Original(0x0040C4E8)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IScreenDecorationHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, (int)Child, memory);
		foreach (uint slot in MarkedSlots)
		{
			uint task = memory.ReadUInt32(slot);
			if (task != 0)
				memory.WriteUInt16(task + 8, (ushort)(memory.ReadUInt16(task + 8) | 1));
		}
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// Constructs the set under <paramref name="parent"/>: creates overlay 0, grid 0, overlays 1 and 2, panels 0 and 1 and
	/// grids 1 and 2 under it, then its child task (+0x1C, zero when allocation fails). Returns the instance.
	/// </summary>
	[Original(0x0040C624)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IScreenDecorationHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		DecorationOverlay.Create(instance, 0, memory, host);
		EffectGrid.Create(instance, 0, memory, host);
		DecorationOverlay.Create(instance, 1, memory, host);
		DecorationOverlay.Create(instance, 2, memory, host);
		FramePanels.Create(instance, 0, memory, host);
		FramePanels.Create(instance, 1, memory, host);
		EffectGrid.Create(instance, 1, memory, host);
		EffectGrid.Create(instance, 2, memory, host);
		uint child = host.Allocate(ChildSize);
		if (child != 0)
			host.ConstructDecorationChild(child, instance);
		memory.WriteUInt32(instance + Child, child);
		return instance;
	}
}

/// <summary>The task shape the overlay layers and the frame panels share: kind at +0x1C, frame counter at +0x20, one global slot per kind.</summary>
internal static class DecorationLayers
{
	public const int Size = 0x24;
	public const uint Kind = 0x1C;
	public const uint Frame = 0x20;
	public const uint DrawMode = 0x00A16380;

	public static void Destroy(uint instance, uint vtable, uint slots, INativeMemory memory, IScreenDecorationHost host)
	{
		uint kind = memory.ReadUInt32(instance + Kind);
		memory.WriteUInt32(instance, vtable);
		ClearSlot(slots + 4 * kind, memory);
		host.DestroyBase(instance);
	}

	public static uint Construct(uint instance, uint parent, int kind, uint vtable, uint tag, INativeMemory memory, IScreenDecorationHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, vtable);
		uint value = memory.ReadUInt32(tag);
		memory.WriteUInt32(instance + Frame, 0xFFFFFFFF);
		memory.WriteUInt32(instance + 4, value);
		memory.WriteUInt32(instance + Kind, (uint)kind);
		return instance;
	}

	/// <summary>Returns the task in the kind's slot, or allocates, constructs and stores a new one (zero when allocation fails).</summary>
	public static uint Create(uint slots, int kind, int size, Func<uint, uint> construct, IScreenDecorationHost host, INativeMemory memory)
	{
		uint slot = slots + 4 * (uint)kind;
		uint existing = memory.ReadUInt32(slot);
		if (existing != 0)
			return existing;
		uint task = host.Allocate(size);
		if (task != 0)
			task = construct(task);
		memory.WriteUInt32(slot, task);
		return task;
	}

	public static void Step(uint instance, INativeMemory memory, Action<uint> draw)
	{
		if (memory.ReadUInt32(DrawMode) == 1)
			return;
		int frame = unchecked((int)memory.ReadUInt32(instance + Frame) + 1);
		memory.WriteUInt32(instance + Frame, (uint)frame);
		if (frame >= 2)
			draw(instance);
	}

	public static void ClearSlot(uint slot, INativeMemory memory)
	{
		if (memory.ReadUInt32(slot) != 0)
			memory.WriteUInt32(slot, 0);
	}

	public static float Float(uint address, INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static uint Bits(double value) => BitConverter.SingleToUInt32Bits((float)value);

	/// <summary>
	/// Draws <paramref name="count"/> quads of one colour, each from an origin (x, y) and a size (w, h) table entry, with
	/// the corners (x, y), (x, y+h), (x+w, y+h), (x+w, y).
	/// </summary>
	public static void DrawRectangles(uint count, uint color, uint origins, uint sizes, uint depth, int mode, INativeMemory memory,
		IScreenDecorationHost host)
	{
		Span<uint> positions = stackalloc uint[8];
		Span<uint> colors = stackalloc uint[4];
		for (uint index = 0; index < count; index++)
		{
			uint origin = origins + 8 * index, size = sizes + 8 * index;
			positions[0] = memory.ReadUInt32(origin);
			positions[1] = memory.ReadUInt32(origin + 4);
			colors[0] = color;
			positions[2] = memory.ReadUInt32(origin);
			positions[3] = Bits((double)BitConverter.UInt32BitsToSingle(positions[1]) + Float(size + 4, memory));
			colors[1] = color;
			positions[4] = Bits((double)Float(origin, memory) + Float(size, memory));
			positions[5] = Bits((double)Float(origin + 4, memory) + Float(size + 4, memory));
			colors[2] = color;
			positions[6] = Bits((double)Float(origin, memory) + Float(size, memory));
			positions[7] = memory.ReadUInt32(origin + 4);
			colors[3] = color;
			host.DrawPolygon(positions, colors, 0, 4, 4, depth, mode);
		}
	}
}

/// <summary>
/// An overlay layer (vtable <c>0xAF2930</c>, 0x24 bytes, slots <c>0xA3ADDC + 4 * kind</c>): from its second frame on,
/// kind 0 draws 120 dark blue scan lines, kind 1 two black boxes and kind 2 two shaded boxes.
/// </summary>
public static class DecorationOverlay
{
	/// <summary>The overlay's vtable.</summary>
	public const uint Vtable = 0x00AF2930;

	/// <summary>The slot of kind 0; kind k uses the dword at 4 * k past it.</summary>
	public const uint Slots = 0x00A3ADDC;

	/// <summary>The dword the overlay copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3140;

	/// <summary>The two-entry table added to a scan line's index (0 and 2^32, by its sign bit).</summary>
	public const uint UnsignedBias = 0x008F9EE0;

	/// <summary>The scan line thickness (4).</summary>
	public const uint LineThickness = 0x008F9EF4;

	/// <summary>The scan line spacing (8).</summary>
	public const uint LineSpacing = 0x008F9EFC;

	/// <summary>The shaded boxes' sizes (w, h) and origins (x, y), two entries each.</summary>
	public const uint ShadedSizes = 0x008F9F08, ShadedOrigins = 0x008F9F18;

	/// <summary>The black boxes' sizes (w, h) and origins (x, y), two entries each.</summary>
	public const uint BlackSizes = 0x008F9F2C, BlackOrigins = 0x008F9F3C;

	private const uint BoxDepth = 0xC3F50000;
	private const uint LineDepth = 0xC3FA0000;
	private const uint ScreenRight = 0x44200000;

	/// <summary>The overlay's deleting destructor.</summary>
	[Original(0x0040C078)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IScreenDecorationHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The overlay's destructor: clears its kind's slot, then destroys the base.</summary>
	[Original(0x0040C09C)]
	public static void Destroy(uint instance, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Destroy(instance, Vtable, Slots, memory, host);

	/// <summary>Returns the overlay in the kind's slot, or creates one under <paramref name="parent"/> into it (cdecl parent, kind).</summary>
	[Original(0x0040C104)]
	public static uint Create(uint parent, int kind, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Create(Slots, kind, DecorationLayers.Size, task => Construct(task, parent, kind, memory, host), host, memory);

	/// <summary>Constructs the overlay under <paramref name="parent"/> for <paramref name="kind"/> (frame -1); returns the instance.</summary>
	[Original(0x0040C194)]
	public static uint Construct(uint instance, uint parent, int kind, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Construct(instance, parent, kind, Vtable, Tag, memory, host);

	/// <summary>The overlay's step: unless <c>0xA16380</c> is 1, counts the frame (+0x20) and draws once it reaches 2.</summary>
	[Original(0x0040C1C8)]
	public static void Step(uint instance, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Step(instance, memory, self => Draw(self, memory, host));

	/// <summary>
	/// Draws the overlay by kind: 0 the 120 scan lines 640 wide at depth -500, 1 the black boxes and 2 the shaded
	/// (0x77000000) boxes at depth -490.
	/// </summary>
	[Original(0x0040C1E8)]
	public static void Draw(uint instance, INativeMemory memory, IScreenDecorationHost host)
	{
		int kind = (int)memory.ReadUInt32(instance + DecorationLayers.Kind);
		if (kind == 0)
			DrawScanLines(memory, host);
		else if (kind == 1)
			DrawBoxes(BlackSizes, BlackOrigins, 0xFF000000, 0x20, memory, host);
		else if (kind == 2)
			DrawBoxes(ShadedSizes, ShadedOrigins, 0x77000000, 0x60, memory, host);
	}

	private static void DrawScanLines(INativeMemory memory, IScreenDecorationHost host)
	{
		Span<uint> positions = stackalloc uint[8];
		Span<uint> colors = stackalloc uint[4];
		colors.Fill(0xFF001A36);
		for (uint index = 0; index < 120; index++)
		{
			float thickness = DecorationLayers.Float(LineThickness, memory);
			double top = ((double)index + DecorationLayers.Float(UnsignedBias + 4 * (index >> 31), memory))
				* DecorationLayers.Float(LineSpacing, memory);
			uint bottom = DecorationLayers.Bits(thickness + top);
			positions[0] = 0;
			positions[1] = DecorationLayers.Bits(top);
			positions[2] = ScreenRight;
			positions[3] = DecorationLayers.Bits(top);
			positions[4] = ScreenRight;
			positions[5] = bottom;
			positions[6] = ScreenRight;
			positions[7] = bottom;
			host.DrawLines(positions, colors, 0, 4, 4, LineDepth, 0x20);
		}
	}

	private static void DrawBoxes(uint sizes, uint origins, uint color, int mode, INativeMemory memory, IScreenDecorationHost host)
	{
		Span<uint> positions = stackalloc uint[8];
		Span<uint> colors = stackalloc uint[4];
		for (uint offset = 0; offset < 16; offset += 8)
		{
			float width = DecorationLayers.Float(sizes + offset, memory);
			float height = DecorationLayers.Float(sizes + offset + 4, memory);
			uint x = memory.ReadUInt32(origins + offset), y = memory.ReadUInt32(origins + offset + 4);
			positions[0] = x;
			positions[1] = y;
			colors[0] = color;
			positions[2] = x;
			positions[3] = DecorationLayers.Bits((double)BitConverter.UInt32BitsToSingle(positions[1]) + height);
			colors[1] = color;
			positions[4] = DecorationLayers.Bits((double)BitConverter.UInt32BitsToSingle(positions[0]) + width);
			positions[5] = DecorationLayers.Bits((double)BitConverter.UInt32BitsToSingle(positions[1]) + height);
			colors[2] = color;
			positions[6] = DecorationLayers.Bits((double)BitConverter.UInt32BitsToSingle(positions[0]) + width);
			positions[7] = positions[1];
			colors[3] = color;
			host.DrawPolygon(positions, colors, 0, 4, 4, BoxDepth, mode);
		}
	}
}

/// <summary>
/// A frame panel layer (vtable <c>0xAF29F8</c>, 0x24 bytes, slots <c>0xA3ADF0 + 4 * kind</c>): from its second frame on,
/// kind 0 draws the six panel groups and kind 1 the grey frame quads.
/// </summary>
public static class FramePanels
{
	/// <summary>The panel layer's vtable.</summary>
	public const uint Vtable = 0x00AF29F8;

	/// <summary>The slot of kind 0; kind k uses the dword at 4 * k past it.</summary>
	public const uint Slots = 0x00A3ADF0;

	/// <summary>The dword the panel layer copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3148;

	/// <summary>The six panel groups (count, colour, two unused dwords) of <see cref="DrawPanelGroups"/>.</summary>
	public const uint Groups = 0x008F9F80;

	private const uint Depth = 0xBF800000;
	private const uint Grey = 0xFF777777;

	// The origin and size tables of the six panel groups.
	private static readonly (uint Origins, uint Sizes)[] GroupTables =
		[(0x008FA108, 0x008FA0F0), (0x008FA0D8, 0x008FA0C0), (0x008FA0A8, 0x008FA090), (0x008FA078, 0x008FA060),
		 (0x008FA050, 0x008FA040), (0x008FA030, 0x008FA020)];

	/// <summary>The panel layer's deleting destructor.</summary>
	[Original(0x0040C714)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IScreenDecorationHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The panel layer's destructor: clears its kind's slot, then destroys the base.</summary>
	[Original(0x0040C738)]
	public static void Destroy(uint instance, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Destroy(instance, Vtable, Slots, memory, host);

	/// <summary>Returns the panel layer in the kind's slot, or creates one under <paramref name="parent"/> into it (cdecl parent, kind).</summary>
	[Original(0x0040C7A0)]
	public static uint Create(uint parent, int kind, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Create(Slots, kind, DecorationLayers.Size, task => Construct(task, parent, kind, memory, host), host, memory);

	/// <summary>Constructs the panel layer under <paramref name="parent"/> for <paramref name="kind"/> (frame -1); returns the instance.</summary>
	[Original(0x0040C830)]
	public static uint Construct(uint instance, uint parent, int kind, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Construct(instance, parent, kind, Vtable, Tag, memory, host);

	/// <summary>The panel layer's step: unless <c>0xA16380</c> is 1, counts the frame (+0x20) and draws once it reaches 2.</summary>
	[Original(0x0040C864)]
	public static void Step(uint instance, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Step(instance, memory, self => Draw(self, memory, host));

	/// <summary>Draws the panel layer by kind: 0 the panel groups, 1 the frame quads, others nothing.</summary>
	[Original(0x0040C884)]
	public static void Draw(uint instance, INativeMemory memory, IScreenDecorationHost host)
	{
		uint kind = memory.ReadUInt32(instance + DecorationLayers.Kind);
		if (kind == 0)
			DrawPanelGroups(memory, host);
		else if (kind == 1)
			DrawFrameQuads(memory, host);
	}

	/// <summary>
	/// Draws two grey groups of two rectangles (origins <c>0x8FA154</c>/<c>0x8FA134</c>, sizes <c>0x8FA144</c>/<c>0x8FA124</c>)
	/// and two fixed grey quads at depth -1.
	/// </summary>
	[Original(0x0040C89C)]
	public static void DrawFrameQuads(INativeMemory memory, IScreenDecorationHost host)
	{
		DecorationLayers.DrawRectangles(2, Grey, 0x008FA154, 0x008FA144, Depth, 0x20, memory, host);
		DecorationLayers.DrawRectangles(2, Grey, 0x008FA134, 0x008FA124, Depth, 0x20, memory, host);
		Span<uint> colors = [Grey, Grey, Grey, Grey];
		host.DrawPolygon([0x43540000, 0x425C0000, 0x43540000, 0x42600000, 0x43650000, 0x41C80000, 0x43650000, 0x41C00000],
			colors, 0, 4, 4, Depth, 0x20);
		host.DrawPolygon([0x43CC8000, 0x43E40000, 0x43CC8000, 0x43E48000, 0x43D50000, 0x43D50000, 0x43D50000, 0x43D48000],
			colors, 0, 4, 4, Depth, 0x20);
	}

	/// <summary>Draws the six panel groups: each group's count and colour from <see cref="Groups"/>, its rectangles from fixed tables, at depth -1.</summary>
	[Original(0x0040CBA8)]
	public static void DrawPanelGroups(INativeMemory memory, IScreenDecorationHost host)
	{
		Span<uint> counts = stackalloc uint[GroupTables.Length];
		Span<uint> colors = stackalloc uint[GroupTables.Length];
		for (int group = 0; group < GroupTables.Length; group++)
		{
			counts[group] = memory.ReadUInt32(Groups + 16 * (uint)group);
			colors[group] = memory.ReadUInt32(Groups + 16 * (uint)group + 4);
		}
		for (int group = 0; group < GroupTables.Length; group++)
			DecorationLayers.DrawRectangles(counts[group], colors[group], GroupTables[group].Origins, GroupTables[group].Sizes, Depth,
				0x20, memory, host);
	}
}

/// <summary>
/// An effect grid (vtable <c>0xAF2A80</c>, 0x228 bytes, slots <c>0xA3ADFC + 4 * kind</c>): up to 32 spawned effects at
/// +0x20 (count +0x1C) placed at 12-byte positions from +0xA0; kind at +0x220.
/// </summary>
public static class EffectGrid
{
	/// <summary>The grid's vtable.</summary>
	public const uint Vtable = 0x00AF2A80;

	/// <summary>The slot of kind 0; kind k uses the dword at 4 * k past it.</summary>
	public const uint Slots = 0x00A3ADFC;

	/// <summary>The dword the grid copies to +4 on construction.</summary>
	public const uint Tag = 0x009A314C;

	/// <summary>The grid's size.</summary>
	public const int Size = 0x228;

	/// <summary>
	/// The layout floats: kind 0's first y (+0), kind 1's second and first column x (+0x14, +0x18), kind 2's row step and
	/// first row (+0x20, +0x24), the shared spacing (+0x28) and kind 2's first column (+0x2C).
	/// </summary>
	public const uint Layout = 0x008FA1AC;

	private const uint Count = 0x1C;
	private const uint Effects = 0x20;
	private const uint Positions = 0xA0;
	private const uint Kind = 0x220;
	private const uint Reserved = 0x224;
	private const int EffectSlots = 32;
	private const int SpawnFlags = 0xC0;

	/// <summary>
	/// The grid's deleting destructor: clears its kind's slot, releases each held effect (word +8 |= 1, field cleared),
	/// destroys the base and frees the grid when bit 0 of the flags is set.
	/// </summary>
	[Original(0x0040CDD4)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IScreenDecorationHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		DecorationLayers.ClearSlot(Slots + 4 * memory.ReadUInt32(instance + Kind), memory);
		int count = (int)memory.ReadUInt32(instance + Count);
		for (int index = 0; index < count; index++)
		{
			uint effect = memory.ReadUInt32(instance + Effects + 4 * (uint)index);
			if (effect == 0)
				continue;
			memory.WriteUInt16(effect + 8, (ushort)(memory.ReadUInt16(effect + 8) | 1));
			memory.WriteUInt32(instance + Effects + 4 * (uint)index, 0);
			count = (int)memory.ReadUInt32(instance + Count);
		}
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>Returns the grid in the kind's slot, or creates one under <paramref name="parent"/> into it (cdecl parent, kind).</summary>
	[Original(0x0040CE9C)]
	public static uint Create(uint parent, int kind, INativeMemory memory, IScreenDecorationHost host) =>
		DecorationLayers.Create(Slots, kind, Size, task => Construct(task, parent, kind, memory, host), host, memory);

	/// <summary>
	/// Constructs the grid under <paramref name="parent"/> and spawns its effects: kind 0 a column of 22 (sprite 15, each
	/// also marked), kind 1 two columns of 10 and 9 and kind 2 eight rows of four (sprite 8). Returns the instance.
	/// </summary>
	[Original(0x0040CF30)]
	public static uint Construct(uint instance, uint parent, int kind, INativeMemory memory, IScreenDecorationHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + Kind, (uint)kind);
		memory.WriteUInt32(instance + Reserved, 0);
		for (uint index = 0; index < EffectSlots; index++)
			memory.WriteUInt32(instance + Effects + 4 * index, 0);
		if (kind == 0)
			SpawnColumn(instance, memory, host);
		else if (kind == 1)
			SpawnTwoColumns(instance, memory, host);
		else if (kind == 2)
			SpawnRows(instance, memory, host);
		return instance;
	}

	private static uint Position(uint instance, int index) => instance + Positions + 12 * (uint)index;

	private static uint EffectSlot(uint instance, int index) => instance + Effects + 4 * (uint)index;

	private static void SpawnColumn(uint instance, INativeMemory memory, IScreenDecorationHost host)
	{
		memory.WriteUInt32(instance + Count, 0x16);
		for (int index = 0; ;)
		{
			uint position = Position(instance, index);
			memory.WriteUInt32(position + 4,
				DecorationLayers.Bits((double)index * DecorationLayers.Float(Layout + 0x28, memory) + DecorationLayers.Float(Layout, memory)));
			memory.WriteUInt32(position, 0x41000000);
			memory.WriteUInt32(position + 8, 0x3B04655E);
			uint effect = host.SpawnEffect(position, 0xF, 1);
			memory.WriteUInt32(EffectSlot(instance, index), effect);
			if (effect != 0)
			{
				host.SetEffectFlags(effect, SpawnFlags);
				host.MarkEffect(memory.ReadUInt32(EffectSlot(instance, index)));
			}
			index++;
			if (index >= (int)memory.ReadUInt32(instance + Count))
				return;
		}
	}

	private static void SpawnTwoColumns(uint instance, INativeMemory memory, IScreenDecorationHost host)
	{
		memory.WriteUInt32(instance + Count, 0x13);
		for (int index = 0; ;)
		{
			float left = DecorationLayers.Float(index <= 9 ? Layout + 0x18 : Layout + 0x14, memory);
			uint y = index > 9 ? 0x43DE8000u : 0x420C0000u;
			int row = index <= 9 ? index : index - 9;
			uint position = Position(instance, index);
			memory.WriteUInt32(position, DecorationLayers.Bits(left + (double)row * DecorationLayers.Float(Layout + 0x28, memory)));
			memory.WriteUInt32(position + 8, 0x3B11A2B4);
			memory.WriteUInt32(position + 4, y);
			uint effect = host.SpawnEffect(position, 8, 1);
			memory.WriteUInt32(EffectSlot(instance, index), effect);
			if (effect != 0)
				host.SetEffectFlags(effect, SpawnFlags);
			index++;
			if (index >= (int)memory.ReadUInt32(instance + Count))
				return;
		}
	}

	// The flags go to the effect held in slot `row`, not the one just spawned, as the original indexes it.
	private static void SpawnRows(uint instance, INativeMemory memory, IScreenDecorationHost host)
	{
		memory.WriteUInt32(instance + Count, 0x20);
		for (int row = 0; row < 8; row++)
		{
			float rowValue = row;
			for (int column = 0; column < 4; column++)
			{
				double y = (double)DecorationLayers.Float(Layout + 0x20, memory) * rowValue + DecorationLayers.Float(Layout + 0x24, memory);
				double x = (double)column * DecorationLayers.Float(Layout + 0x28, memory) + DecorationLayers.Float(Layout + 0x2C, memory);
				int index = column + 4 * row;
				uint position = Position(instance, index);
				memory.WriteUInt32(position, DecorationLayers.Bits(x));
				memory.WriteUInt32(position + 4, DecorationLayers.Bits(y));
				memory.WriteUInt32(position + 8, 0x3DCCCCCD);
				memory.WriteUInt32(EffectSlot(instance, index), host.SpawnEffect(position, 8, 1));
				uint held = memory.ReadUInt32(EffectSlot(instance, row));
				if (held != 0)
					host.SetEffectFlags(held, SpawnFlags);
			}
		}
	}
}

/// <summary>The effect row helper at 0x0040C03C: five effect records at +0x20..+0x30 and a shared vector at +0x34.</summary>
public static class DecorationEffectRow
{
	/// <summary>The five secondary vectors (three dwords each).</summary>
	public const uint SecondaryVectors = 0x009A3104;

	/// <summary>Gives each of the five effect records at +0x20..+0x30 the vector at +0x34 as its primary vector and its <c>0x9A3104</c> entry as its secondary vector.</summary>
	[Original(0x0040C03C)]
	public static void ApplyVectors(uint instance, INativeMemory memory, IScreenDecorationHost host)
	{
		uint vector = instance + 0x34;
		uint secondary = SecondaryVectors;
		for (uint slot = instance + 0x20; vector > slot; slot += 4, secondary += 12)
		{
			host.SetEffectPrimaryVector(memory.ReadUInt32(slot), vector);
			host.SetEffectSecondaryVector(memory.ReadUInt32(slot), secondary);
		}
	}
}
