using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the slot list and its entries at 0x0040DCB0..0x0040E004 call.</summary>
public interface ISlotListHost : INativeObjectHost
{
	/// <summary>0x40E1F8: copies <c>0xA3B1D4</c> into the list texture global <c>0xA3AE2C</c> when that is zero (cdecl).</summary>
	void HoldListTextures();

	/// <summary>Runs an entry state handler from the table at <c>0x9A317C</c> that is not ported here (thiscall on the entry).</summary>
	void RunStep(uint handler, uint instance);

	/// <summary>0x82BB30: starts a sprite pass (register argument in ecx).</summary>
	void BeginSprites(int mode);

	/// <summary>0x829CC8: binds a texture list (thiscall on the list).</summary>
	void BindTextureList(uint list);

	/// <summary>0x82BB60: selects a texture of the bound list and a colour (register arguments ecx, edx).</summary>
	void SelectTexture(int index, uint color);

	/// <summary>0x82B440: draws a sprite through the rectangle record of eight floats at ecx (thiscall, one argument).</summary>
	void DrawSprite(uint rectangle, uint argument);

	/// <summary>0x4AC444: flushes the sprite pass.</summary>
	void FlushSprites();
}

/// <summary>
/// The slot list (vtable <c>0xAF2C38</c>, 0x38 bytes, held at <c>0xA3AE24</c>): a layout at +0x1C and one entry per row
/// (counts 4, 6, 3, 3, 1, 0 for layouts 0..5 from <c>0x8FA268</c>) at +0x20.
/// </summary>
public static class SlotList
{
	/// <summary>The list's vtable.</summary>
	public const uint Vtable = 0x00AF2C38;

	/// <summary>The global that holds the list.</summary>
	public const uint Held = 0x00A3AE24;

	/// <summary>The global a layout-4 list clears instead of <see cref="Held"/>.</summary>
	public const uint HeldSingle = 0x00A3AE28;

	/// <summary>The texture list global the entries draw with.</summary>
	public const uint Textures = 0x00A3AE2C;

	/// <summary>The row counts per layout (dwords).</summary>
	public const uint RowCounts = 0x008FA268;

	/// <summary>The list size.</summary>
	public const int Size = 0x38;

	/// <summary>The layout (+0x1C).</summary>
	public const uint Layout = 0x1C;

	/// <summary>The entry pointers (+0x20).</summary>
	public const uint Entries = 0x20;

	/// <summary>The layout whose list is held in <see cref="HeldSingle"/>.</summary>
	public const int SingleLayout = 4;

	/// <summary>
	/// The deleting destructor: releases every entry (word +8 |= 1) and clears its field, clears the texture global and
	/// the holding global for the layout, runs the base destructor and frees the list when bit 0 of the flags is set.
	/// </summary>
	[Original(0x0040DD24)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		int layout = (int)memory.ReadUInt32(instance + Layout);
		for (int index = 0; index < RowCount(layout, memory); index++)
		{
			if (memory.ReadUInt32(instance + Entries + 4 * (uint)index) == 0)
				continue;
			NativeObjects.ReleaseChild(instance, (int)Entries + 4 * index, memory);
			layout = (int)memory.ReadUInt32(instance + Layout);
		}

		memory.WriteUInt32(Textures, 0);
		memory.WriteUInt32(layout == SingleLayout ? HeldSingle : Held, 0);
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// Creates the list for a layout under the parent (cdecl parent, layout) unless one is held: builds one entry per
	/// row, stores the list in <c>0xA3AE24</c> and returns it (zero when held or when the allocation fails).
	/// </summary>
	[Original(0x0040E004)]
	public static uint Create(uint parent, int layout, INativeMemory memory, ISlotListHost host)
	{
		if (memory.ReadUInt32(Held) != 0)
			return 0;
		uint instance = host.Allocate(Size);
		if (instance != 0)
		{
			host.ConstructBase(instance, parent);
			memory.WriteUInt32(instance, Vtable);
			host.HoldListTextures();
			memory.WriteUInt32(instance + Layout, (uint)layout);
			for (int index = 0; index < RowCount(layout, memory); index++)
			{
				uint entry = host.Allocate(SlotListEntry.Size);
				if (entry != 0)
					SlotListEntry.Construct(entry, instance, memory, host);
				memory.WriteUInt32(instance + Entries + 4 * (uint)index, entry);
				layout = (int)memory.ReadUInt32(instance + Layout);
			}
		}

		memory.WriteUInt32(Held, instance);
		return instance;
	}

	private static int RowCount(int layout, INativeMemory memory) => (int)memory.ReadUInt32(RowCounts + 4 * (uint)layout);
}

/// <summary>
/// A slot list entry (vtable <c>0xAF2C48</c>, 0x6C bytes): a state machine (+0x1C, previous +0x20, age +0x24) over the
/// handlers at <c>0x9A317C</c>, a 0x20-byte record at +0x28, a shown flag at +0x44 and a sprite rectangle at +0x48.
/// </summary>
/// <remarks>
/// The record holds the current (x, y) at +0x28, the start at +0x30, the target at +0x38 and the alpha at +0x40; the
/// rectangle's eight floats run to +0x68, which holds the drawn alpha.
/// </remarks>
public static class SlotListEntry
{
	/// <summary>The entry's vtable.</summary>
	public const uint Vtable = 0x00AF2C48;

	/// <summary>The global whose dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A3198;

	/// <summary>The state handler table.</summary>
	public const uint Steps = 0x009A317C;

	/// <summary>The non-zero global that enables drawing.</summary>
	public const uint SceneMode = 0x00A16380;

	/// <summary>The entry size.</summary>
	public const int Size = 0x6C;

	/// <summary>The state (+0x1C).</summary>
	public const uint State = 0x1C;

	/// <summary>The previous state (+0x20).</summary>
	public const uint PreviousState = 0x20;

	/// <summary>The number of steps spent in the state (+0x24).</summary>
	public const uint Age = 0x24;

	/// <summary>The shown flag (+0x44).</summary>
	public const uint Shown = 0x44;

	/// <summary>The sprite rectangle (eight floats at +0x48).</summary>
	public const uint Rectangle = 0x48;

	/// <summary>The drawn alpha (+0x68).</summary>
	public const uint DrawnAlpha = 0x68;

	/// <summary>The step count after which the slide ends.</summary>
	public const int SlideSteps = 14;

	/// <summary>The raw dword the sprite draw passes (0.52).</summary>
	public const uint SpriteArgument = 0x3F051EB8;

	private static readonly float Opaque = BitConverter.UInt32BitsToSingle(0x3F800000);
	private static readonly float SlideDivisor = BitConverter.UInt32BitsToSingle(0x41700000);
	private static readonly float FadeIn = BitConverter.UInt32BitsToSingle(0x3D888889);
	private static readonly float FadeOut = BitConverter.UInt32BitsToSingle(0xBD888889);
	private static readonly float Transparent = BitConverter.UInt32BitsToSingle(0x00000000);
	private static readonly float Width = BitConverter.UInt32BitsToSingle(0x43340000);
	private static readonly float Height = BitConverter.UInt32BitsToSingle(0x42180000);
	private static readonly float AlphaScale = BitConverter.UInt32BitsToSingle(0x437F0000);

	/// <summary>The deleting destructor.</summary>
	[Original(0x0040DCB0)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The destructor.</summary>
	[Original(0x0040DCD4)]
	public static void Destroy(uint instance, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>The constructor (thiscall, ret 4): state 0, previous state 5, zeroed age, record and rectangle.</summary>
	[Original(0x0040DE04)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, INativeObjectHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + PreviousState, 5);
		memory.WriteUInt32(instance + State, 0);
		memory.WriteUInt32(instance + Age, 0);
		for (uint offset = 0x28; offset < 0x6C; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		return instance;
	}

	/// <summary>
	/// The step: runs the handler of the current state, then counts the steps spent in an unchanged state (zero after a
	/// change) and remembers the state; returns that count.
	/// </summary>
	[Original(0x0040DE70)]
	public static uint Step(uint instance, INativeMemory memory, ISlotListHost host)
	{
		uint state = memory.ReadUInt32(instance + State);
		uint handler = memory.ReadUInt32(Steps + 4 * state);
		switch (handler)
		{
			case 0x0040DF24: Slide(instance, memory); break;
			case 0x0040DFCC: Fade(instance, memory); break;
			default: host.RunStep(handler, instance); break;
		}

		uint current = memory.ReadUInt32(instance + State);
		uint age = current == memory.ReadUInt32(instance + PreviousState) ? memory.ReadUInt32(instance + Age) + 1 : 0;
		memory.WriteUInt32(instance + Age, age);
		memory.WriteUInt32(instance + PreviousState, current);
		return age;
	}

	/// <summary>
	/// The draw step: when shown and <c>0xA16380</c> is set, draws the rectangle with the list textures in white at
	/// alpha * 255.
	/// </summary>
	[Original(0x0040DE9C)]
	public static void Draw(uint instance, INativeMemory memory, ISlotListHost host)
	{
		if (memory.ReadUInt32(instance + Shown) == 0 || memory.ReadUInt32(SceneMode) == 0)
			return;
		host.BeginSprites(1);
		host.BindTextureList(memory.ReadUInt32(SlotList.Textures));
		uint alpha = (uint)FloatingPointMath.TruncateToInt64(ReadSingle(memory, instance + DrawnAlpha) * (double)AlphaScale);
		host.SelectTexture(0, (alpha << 24) | 0x00FFFFFF);
		host.DrawSprite(instance + Rectangle, SpriteArgument);
		host.FlushSprites();
	}

	/// <summary>
	/// State 1: slides a fifteenth of the start-to-target distance and fades in by 1/15 up to 1; from step 14 it snaps
	/// to the target at full alpha and goes to state 2. The rectangle is 180 x 38 at the position.
	/// </summary>
	[Original(0x0040DF24)]
	public static void Slide(uint instance, INativeMemory memory)
	{
		double x, y, alpha;
		if ((int)memory.ReadUInt32(instance + Age) >= SlideSteps)
		{
			x = ReadSingle(memory, instance + 0x38);
			y = ReadSingle(memory, instance + 0x3C);
			alpha = Opaque;
			memory.WriteUInt32(instance + 0x28, memory.ReadUInt32(instance + 0x38));
			memory.WriteUInt32(instance + 0x2C, memory.ReadUInt32(instance + 0x3C));
			memory.WriteUInt32(instance + 0x40, 0x3F800000);
			memory.WriteUInt32(instance + State, 2);
		}
		else
		{
			x = (ReadSingle(memory, instance + 0x38) - (double)ReadSingle(memory, instance + 0x30)) / SlideDivisor
				+ ReadSingle(memory, instance + 0x28);
			double faded = (double)FadeIn + ReadSingle(memory, instance + 0x40);
			y = (ReadSingle(memory, instance + 0x3C) - (double)ReadSingle(memory, instance + 0x34)) / SlideDivisor
				+ ReadSingle(memory, instance + 0x2C);
			WriteSingle(memory, instance + 0x28, (float)x);
			WriteSingle(memory, instance + 0x2C, (float)y);
			alpha = faded >= Opaque ? Opaque : faded;
			WriteSingle(memory, instance + 0x40, (float)alpha);
		}

		WriteSingle(memory, instance + DrawnAlpha, (float)alpha);
		WriteSingle(memory, instance + Rectangle, (float)x);
		WriteSingle(memory, instance + Rectangle + 4, (float)y);
		WriteSingle(memory, instance + Rectangle + 8, (float)(x + Width));
		WriteSingle(memory, instance + Rectangle + 12, (float)(y + Height));
	}

	/// <summary>
	/// State 3: fades out by 1/15; below zero it clears the alpha and the shown flag and goes to state 4. The drawn
	/// alpha follows.
	/// </summary>
	[Original(0x0040DFCC)]
	public static void Fade(uint instance, INativeMemory memory)
	{
		double alpha = (double)FadeOut + ReadSingle(memory, instance + 0x40);
		if (alpha >= Transparent)
		{
			WriteSingle(memory, instance + 0x40, (float)alpha);
		}
		else
		{
			alpha = Transparent;
			memory.WriteUInt32(instance + Shown, 0);
			memory.WriteUInt32(instance + 0x40, 0);
			memory.WriteUInt32(instance + State, 4);
		}

		WriteSingle(memory, instance + DrawnAlpha, (float)alpha);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
