using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the ending credits and the ending fade at 0x0040906C..0x00409E88 call.</summary>
public interface IEndingCreditsHost : INativeObjectHost
{
	/// <summary>0x6DC358: the build mode (cdecl, no arguments); non-zero selects the faster scroll.</summary>
	int BuildMode();

	/// <summary>0x82DBAC: switches fog off through the device (render state 0x1C = 0).</summary>
	void DisableFog();

	/// <summary>0x82DAB0: switches fog back on unless <c>0xACBF14</c> holds it off.</summary>
	void RestoreFog();

	/// <summary>0x829CC8: binds a texture list (thiscall on the list).</summary>
	void BindTextureList(uint list);

	/// <summary>0x81A9B8: binds a texture list when it is non-zero (cdecl list).</summary>
	void BindTextureListIfAny(uint list);

	/// <summary>0x829DE0: releases a texture list (thiscall on the list).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x81A7D8: loads a texture archive by name into a texture list (cdecl name, list).</summary>
	void LoadTextureList(uint name, uint list);

	/// <summary>0x5B938C: loads a data file by name and returns it (cdecl name).</summary>
	uint LoadDataFile(uint name);

	/// <summary>0x5B9BAC: releases a data file loaded by <see cref="LoadDataFile"/> (cdecl).</summary>
	void ReleaseDataFile(uint file);

	/// <summary>0x7A9044: stores the default blend render states (0,8) and (1,6).</summary>
	void ResetBlendStates();

	/// <summary>0x82BB30: starts a sprite pass (register argument in ecx).</summary>
	void BeginSprites(int mode);

	/// <summary>0x82BB60: selects a texture of the bound list and a colour (register arguments ecx, edx).</summary>
	void SelectTexture(int index, int color);

	/// <summary>0x82B440: draws a sprite through a rectangle record of eight floats built by the caller (thiscall on the record, one argument).</summary>
	void DrawSprite(ReadOnlySpan<float> rectangle, uint argument);

	/// <summary>0x82B440: draws a sprite through a rectangle record held in native memory (thiscall on the record, one argument).</summary>
	void DrawSpriteRecord(uint record, uint argument);

	/// <summary>0x4AC444: flushes the sprite pass.</summary>
	void FlushSprites();

	/// <summary>0x7087DC: widens a byte string into the static UTF-16 buffer <c>0xA97920</c> and returns it (cdecl).</summary>
	uint WidenText(uint text);

	/// <summary>0x789248: draws a UTF-16 string with the font (cdecl x, y, raw depth, colour, text).</summary>
	void DrawWideText(float x, float y, uint depth, uint color, uint text);

	/// <summary>0x858212: isupper (cdecl).</summary>
	int IsUpper(int character);

	/// <summary>0x85824C: islower (cdecl).</summary>
	int IsLower(int character);

	/// <summary>0x858286: isdigit (cdecl).</summary>
	int IsDigit(int character);

	/// <summary>0x858339: isalnum (cdecl).</summary>
	int IsAlphanumeric(int character);

	/// <summary>0x8173B4: TObject::all_parents_unqueued_for_destruction (thiscall); non-zero when no parent is queued.</summary>
	int AllParentsUnqueued(uint instance);

	/// <summary>0x40A080: sets the fade's level and step for a mode (thiscall, ret 4).</summary>
	void SetFadeMode(uint instance, int mode);

	/// <summary>0x82ACFC: stores a render state (cdecl index, value).</summary>
	void SetRenderState(int index, int value);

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
/// The ending credits (vtable <c>0xAF25E8</c>, 0x197C bytes): the lines of "AdEnding.rel" (pointer table at
/// <c>0xA3AD40</c>) scrolled up the screen, drawn with the font or the "ed128_font.gvm" glyphs, with two pictures.
/// </summary>
public static class EndingCredits
{
	/// <summary>The credits' vtable.</summary>
	public const uint Vtable = 0x00AF25E8;

	/// <summary>The scale globals reset by <see cref="ResetScales"/>.</summary>
	public const uint Scales = 0x00A3AD24;

	/// <summary>The global holding the loaded line pointer table.</summary>
	public const uint LineTable = 0x00A3AD40;

	/// <summary>The global set once the last line has scrolled above y 250.</summary>
	public const uint Finished = 0x00A3AD44;

	/// <summary>The global holding the glyph texture list.</summary>
	public const uint FontTexturesHeld = 0x00A3AD48;

	/// <summary>The glyph texture list.</summary>
	public const uint FontTextures = 0x009A3070;

	/// <summary>The dword the credits copy to +4 on construction.</summary>
	public const uint Tag = 0x009A3078;

	/// <summary>The archive name "ed128_font.gvm".</summary>
	public const uint FontArchiveName = 0x008F9A48;

	/// <summary>The data file name "AdEnding.rel".</summary>
	public const uint LinesFileName = 0x008F9A58;

	/// <summary>The global selecting the screen height entry of <see cref="ScreenHeights"/>.</summary>
	public const uint WideScreen = 0x00A72CE4;

	/// <summary>The two screen height factors (281.992 and 322.958) indexed by +0x1974.</summary>
	public const uint ScreenHeights = 0x008F99AC;

	/// <summary>The glyph widths: three textures of 36 cells.</summary>
	public const uint GlyphWidths = 0x008F97C0;

	/// <summary>The sprite depth argument (0.99999).</summary>
	public const uint TextDepth = 0x3F7FFF58;

	/// <summary>The glyph index drawn as a blank 10 units wide.</summary>
	public const int BlankGlyph = 0x52;

	private const uint Distance = 0x24;
	private const uint Lines = 0x28;
	private const uint LineCount = 0x1928;
	private const uint FirstPicture = 0x192C;
	private const uint SecondPicture = 0x194C;
	private const uint ScrollStep = 0x196C;
	private const uint TotalHeight = 0x1970;
	private const uint HeightIndex = 0x1974;
	private const uint Speed = 0x1978;
	private const uint PictureLeft = 0x42340000;
	private const uint PictureRight = 0x43968000;
	private const uint TextLeft = 0x42480000;
	private const uint Opaque = 0xFFFFFFFF;
	private const uint Transparent = 0x00FFFFFF;

	/// <summary>Stores the scales 1, 8 and 1.5 at <c>0xA3AD24..2C</c>.</summary>
	[Original(0x0040906C)]
	public static void ResetScales(INativeMemory memory)
	{
		memory.WriteUInt32(Scales, 0x3F800000);
		memory.WriteUInt32(Scales + 4, 0x41000000);
		memory.WriteUInt32(Scales + 8, 0x3FC00000);
	}

	/// <summary>The credits' deleting destructor.</summary>
	[Original(0x0040908C)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IEndingCreditsHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The credits' destructor.</summary>
	[Original(0x004090B0)]
	public static void Destroy(uint instance, INativeMemory memory, IEndingCreditsHost host) =>
		NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// Constructs the credits under <paramref name="parent"/>: counts the lines before the '*' line (+0x1928) and sums
	/// their heights (+0x1970), clears the pictures and picks the speed by build mode (+0x1978, step +0x196C). Returns the instance.
	/// </summary>
	[Original(0x00409100)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IEndingCreditsHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + Distance, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + 0x1C, 0);
		memory.WriteUInt32(instance + TotalHeight, 0);
		memory.WriteUInt32(Finished, 0);
		memory.WriteUInt32(instance + LineCount, 0);
		ClearPicture(instance + FirstPicture, memory);
		ClearPicture(instance + SecondPicture, memory);
		uint table = memory.ReadUInt32(LineTable);
		double total = 0f;
		for (uint index = 0; ; index++)
		{
			int first = (sbyte)memory.ReadByte(memory.ReadUInt32(table + 4 * index));
			if (first == '*')
				break;
			total += first is 0 or '#' ? 20f : first is '!' or '@' ? 256f : 15f;
			memory.WriteUInt32(instance + TotalHeight, BitConverter.SingleToUInt32Bits((float)total));
			memory.WriteUInt32(instance + LineCount, index + 1);
		}
		double speed = host.BuildMode() == 0 ? 1f : BitConverter.UInt32BitsToSingle(0x3F99999A);
		memory.WriteUInt32(instance + Speed, BitConverter.SingleToUInt32Bits((float)speed));
		memory.WriteUInt32(instance + ScrollStep, BitConverter.SingleToUInt32Bits((float)(speed * 2f)));
		memory.WriteUInt32(instance + HeightIndex, memory.ReadUInt32(WideScreen) != 0 ? 1u : 0u);
		return instance;
	}

	/// <summary>
	/// Places the lines: the first at 431 less the scroll scaled by the total height and screen height, each next one
	/// below by its kind ('#' 20, '!'/'@' 256 with its picture, else 15); then advances the scroll and sets the finished
	/// flag once the line after the last is above y 250. Once finished the last nine lines stay where they are.
	/// </summary>
	[Original(0x00409298)]
	public static void Scroll(uint instance, INativeMemory memory)
	{
		uint limit = memory.ReadUInt32(instance + LineCount);
		if (memory.ReadUInt32(Finished) == 1)
			limit += unchecked((uint)-9);
		double heights = (double)Float(instance + TotalHeight, memory) / 9917f;
		uint index = memory.ReadUInt32(instance + HeightIndex);
		double scrolled = (double)Float(instance + Distance, memory) / BitConverter.UInt32BitsToSingle(0x3FECCCCD);
		double product = heights * scrolled;
		double screen = (double)Float(ScreenHeights + 4 * index, memory) / BitConverter.UInt32BitsToSingle(0x438CFEFA);
		double top = product * -(1.0 / screen) + 431f;
		memory.WriteUInt32(instance + Lines + 4, BitConverter.SingleToUInt32Bits((float)top));
		for (uint line = 0; line < limit; line++)
		{
			uint record = instance + Lines + 8 * line;
			int first = (sbyte)memory.ReadByte(memory.ReadUInt32(memory.ReadUInt32(LineTable) + 4 * line));
			if (first == '!')
				PlacePicture(record, instance + FirstPicture, memory);
			else if (first == '@')
				PlacePicture(record, instance + SecondPicture, memory);
			else
			{
				double below = (first == '#' ? 20f : 15f) + (double)Float(record + 4, memory);
				memory.WriteUInt32(record + 0xC, BitConverter.SingleToUInt32Bits((float)below));
				memory.WriteUInt32(record, TextLeft);
			}
		}
		double scroll = (double)Float(instance + Distance, memory) + Float(instance + ScrollStep, memory);
		uint count = memory.ReadUInt32(instance + LineCount);
		memory.WriteUInt32(instance + Distance, BitConverter.SingleToUInt32Bits((float)scroll));
		if (!(Float(instance + Lines + 4 + 8 * count, memory) >= 250f))
			memory.WriteUInt32(Finished, 1);
	}

	/// <summary>
	/// Draws the lines with fog off: the pictures always; font lines and '#' glyph lines opaque between y 80 and 382,
	/// faded over 40 units outside that and skipped at or above 40 units beyond.
	/// </summary>
	[Original(0x00409404)]
	public static void Draw(uint instance, INativeMemory memory, IEndingCreditsHost host)
	{
		host.DisableFog();
		for (uint line = 0; line < memory.ReadUInt32(instance + LineCount); line++)
		{
			uint record = instance + Lines + 8 * line;
			float y = Float(record + 4, memory);
			uint color = y > 40f && !(y >= 422f) ? Opaque : Transparent;
			if (!(40f >= y) && !(y >= 80f))
				color = Faded(((-40f + (double)y) * 255f) / 40f);
			if (y > 382f && !(y >= 422f))
				color = Faded(((422f - (double)y) * 255f) / 40f);
			uint text = memory.ReadUInt32(memory.ReadUInt32(LineTable) + 4 * line);
			switch ((sbyte)memory.ReadByte(text))
			{
				case (sbyte)'#':
					if (color != Transparent)
						DrawGlyphText(Float(record, memory), y, TextDepth, color, text, memory, host);
					break;
				case (sbyte)'!':
					DrawPicture(instance + FirstPicture, 3, memory, host);
					break;
				case (sbyte)'@':
					DrawPicture(instance + SecondPicture, 4, memory, host);
					break;
				default:
					if (color != Transparent)
					{
						uint wide = host.WidenText(text);
						host.DrawWideText(Float(record, memory), y, TextDepth, color, wide);
					}
					break;
			}
		}
		host.RestoreFog();
	}

	/// <summary>Releases the glyph texture list (<c>0xA3AD48</c>) and the line file (<c>0xA3AD40</c>), clearing each held one.</summary>
	[Original(0x00409938)]
	public static void ReleaseResources(INativeMemory memory, IEndingCreditsHost host)
	{
		uint list = memory.ReadUInt32(FontTexturesHeld);
		if (list != 0)
		{
			host.ReleaseTextureList(list);
			memory.WriteUInt32(FontTexturesHeld, 0);
		}
		uint file = memory.ReadUInt32(LineTable);
		if (file != 0)
		{
			host.ReleaseDataFile(file);
			memory.WriteUInt32(LineTable, 0);
		}
	}

	/// <summary>
	/// Draws a byte string with the glyph textures (cdecl x, y, raw depth, colour, text), skipping '#': letters, digits
	/// and a few punctuation marks by their cell, lower case 2 lower, anything else as a 10-unit blank.
	/// </summary>
	[Original(0x0040996C)]
	public static void DrawGlyphText(float x, float y, uint depth, uint color, uint text, INativeMemory memory, IEndingCreditsHost host)
	{
		host.ResetBlendStates();
		host.BeginSprites(1);
		host.BindTextureListIfAny(memory.ReadUInt32(FontTexturesHeld));
		Span<float> rectangle = stackalloc float[8];
		float cursor = x;
		int selected = 0xFE;
		for (; ; )
		{
			int character = (sbyte)memory.ReadByte(text);
			if (character == 0)
				break;
			character &= 0xFF;
			text++;
			if (character == '#')
				continue;
			rectangle[0] = cursor;
			rectangle[1] = host.IsLower(character) != 0 ? (float)(2f + (double)y) : y;
			int glyph = GlyphOf(character, host);
			double left = rectangle[0];
			rectangle[3] = (float)(rectangle[1] + 20.0);
			if (glyph == BlankGlyph)
			{
				rectangle[2] = (float)(left + 10f);
				cursor = (float)(cursor + 10.0);
				rectangle[4] = rectangle[5] = rectangle[6] = rectangle[7] = 0f;
			}
			else
			{
				int cell = glyph % 36;
				byte u = (byte)FloatingPointMath.TruncateToInt64((double)(cell % 6) * 20f);
				byte v = (byte)FloatingPointMath.TruncateToInt64((double)(cell / 6) * 20f);
				double width = Float(GlyphWidths + 4 * (uint)(glyph / 36 * 36 + cell), memory);
				rectangle[2] = (float)(left + width);
				rectangle[4] = (float)(u / 128.0);
				rectangle[5] = (float)(v / 128.0);
				rectangle[6] = (float)((u + width) / 128.0);
				rectangle[7] = (float)((v + 20.0) / 128.0);
				cursor = (float)(width + cursor);
			}
			int texture = (byte)(glyph / 36);
			if (texture != selected)
			{
				host.SelectTexture(texture, (int)color);
				selected = texture;
			}
			host.DrawSprite(rectangle, depth);
		}
		host.FlushSprites();
	}

	/// <summary>Returns the finished flag at <c>0xA3AD44</c>.</summary>
	[Original(0x00409C78)]
	public static uint IsFinished(INativeMemory memory) => memory.ReadUInt32(Finished);

	/// <summary>Loads the glyph texture list "ed128_font.gvm" and the line file "AdEnding.rel", and clears the finished flag.</summary>
	[Original(0x00409C80)]
	public static void LoadResources(INativeMemory memory, IEndingCreditsHost host)
	{
		memory.WriteUInt32(FontTexturesHeld, FontTextures);
		host.LoadTextureList(FontArchiveName, FontTextures);
		uint file = host.LoadDataFile(LinesFileName);
		memory.WriteUInt32(Finished, 0);
		memory.WriteUInt32(LineTable, file);
	}

	private static void ClearPicture(uint picture, INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x18; offset += 4)
			memory.WriteUInt32(picture + offset, 0);
		memory.WriteUInt32(picture + 0x18, 0x3F800000);
		memory.WriteUInt32(picture + 0x1C, 0x3F800000);
	}

	private static void PlacePicture(uint record, uint picture, INativeMemory memory)
	{
		double below = (double)Float(record + 4, memory) + 256f;
		memory.WriteUInt32(record + 0xC, BitConverter.SingleToUInt32Bits((float)below));
		memory.WriteUInt32(record, PictureLeft);
		memory.WriteUInt32(picture, PictureLeft);
		double bottom = 256f + (double)Float(record + 4, memory);
		uint top = memory.ReadUInt32(record + 4);
		memory.WriteUInt32(picture + 0xC, BitConverter.SingleToUInt32Bits((float)bottom));
		memory.WriteUInt32(picture + 4, top);
		memory.WriteUInt32(picture + 8, PictureRight);
	}

	private static void DrawPicture(uint picture, int texture, INativeMemory memory, IEndingCreditsHost host)
	{
		host.BindTextureList(memory.ReadUInt32(FontTexturesHeld));
		host.BeginSprites(1);
		host.SelectTexture(texture, -1);
		host.DrawSpriteRecord(picture, TextDepth);
		host.FlushSprites();
	}

	private static uint Faded(double alpha) => ((uint)FloatingPointMath.TruncateToInt64(alpha) << 24) | Transparent;

	private static int GlyphOf(int character, IEndingCreditsHost host)
	{
		if (host.IsAlphanumeric(character) == 0)
		{
			return character switch
			{
				'&' => 0x1F,
				'(' => 0x1A,
				')' => 0x1B,
				',' => 0x23,
				'-' => 0x22,
				'.' => 0x1D,
				'/' => 0x1C,
				':' => 0x1E,
				'<' => 0x48,
				'>' => 0x49,
				'^' => 0x21,
				'~' => 0x20,
				_ => BlankGlyph,
			};
		}
		if (host.IsUpper(character) != 0)
			return (character - 0x41) & 0xFF;
		if (host.IsLower(character) != 0)
			return (character - 0x3D) & 0xFF;
		if (host.IsDigit(character) != 0)
			return (character + 0xE) & 0xFF;
		return character;
	}

	private static float Float(uint address, INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}

/// <summary>
/// The ending fade (vtable <c>0xAF2620</c>): mode 0 widens 160 pairs of white bars across the screen, modes 1 and 2
/// raise or lower the alpha of a full-screen quad and end the task at the limit.
/// </summary>
public static class EndingFade
{
	/// <summary>The fade's vtable.</summary>
	public const uint Vtable = 0x00AF2620;

	/// <summary>The dword the fade copies to +4 on construction.</summary>
	public const uint Tag = 0x009A307C;

	/// <summary>The global holding the bars' depth (-1).</summary>
	public const uint BarDepth = 0x009A3080;

	private const uint Frame = 0x1C;
	private const uint Width = 0x20;
	private const uint Mode = 0x28;
	private const uint Level = 0x2C;
	private const uint Color = 0x30;
	private const uint LevelStep = 0x34;
	private const uint ScreenRight = 0x44200000;
	private const uint ScreenBottom = 0x43F00000;

	/// <summary>The fade's deleting destructor.</summary>
	[Original(0x00409CB4)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IEndingCreditsHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The fade's destructor.</summary>
	[Original(0x00409CD8)]
	public static void Destroy(uint instance, INativeMemory memory, IEndingCreditsHost host) =>
		NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>Constructs the fade under <paramref name="parent"/> for <paramref name="mode"/> (frame -1, width 0) and sets the mode's level; returns the instance.</summary>
	[Original(0x00409D28)]
	public static uint Construct(uint instance, uint parent, int mode, INativeMemory memory, IEndingCreditsHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + Frame, 0xFFFFFFFF);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + Width, 0);
		memory.WriteUInt32(instance + Mode, (uint)mode);
		host.SetFadeMode(instance, mode);
		return instance;
	}

	/// <summary>
	/// The fade's step while no parent is queued: counts the frame; mode 0 widens the bars by 60 up to 640; mode 1 adds the
	/// step to the level and mode 2 too, setting the colour's alpha, until the level passes 1 or 0, where it ends the task.
	/// </summary>
	[Original(0x00409D68)]
	public static void Step(uint instance, INativeMemory memory, IEndingCreditsHost host)
	{
		if (host.AllParentsUnqueued(instance) == 0)
			return;
		int mode = (int)memory.ReadUInt32(instance + Mode);
		memory.WriteUInt32(instance + Frame, memory.ReadUInt32(instance + Frame) + 1);
		if (mode == 0)
		{
			double width = 60f + (double)Float(instance + Width, memory);
			memory.WriteUInt32(instance + Width, BitConverter.SingleToUInt32Bits(640f > width ? (float)width : 640f));
			return;
		}
		if (mode != 1 && mode != 2)
			return;
		double level = (double)Float(instance + Level, memory) + Float(instance + LevelStep, memory);
		bool ended = mode == 1 ? level > 1f : !(level >= 0f);
		if (ended)
		{
			memory.WriteUInt32(instance + Level, mode == 1 ? 0x3F800000u : 0u);
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return;
		}
		memory.WriteUInt32(instance + Level, BitConverter.SingleToUInt32Bits((float)level));
		uint alpha = (uint)FloatingPointMath.TruncateToInt64(level * 255f) << 24;
		memory.WriteUInt32(instance + Color, mode == 1 ? alpha | 0x00FFFFFF : alpha);
	}

	/// <summary>
	/// The fade's draw while no parent is queued: mode 0 draws 160 line strips 6 apart from both screen edges to the
	/// width (+0x20); modes 1 and 2 draw a 640x480 quad of the colour (+0x30) at depth -1.
	/// </summary>
	[Original(0x00409E88)]
	public static void Draw(uint instance, INativeMemory memory, IEndingCreditsHost host)
	{
		if (host.AllParentsUnqueued(instance) == 0)
			return;
		int mode = (int)memory.ReadUInt32(instance + Mode);
		Span<uint> positions = stackalloc uint[8];
		Span<uint> colors = stackalloc uint[4];
		if (mode == 0)
		{
			host.SetRenderState(0, 0xB);
			host.SetRenderState(1, 4);
			for (int bar = 0; bar < 0xA0; bar++)
			{
				double top = ((double)bar + 0f) * 6f;
				double bottom = 3f + top;
				uint width = memory.ReadUInt32(instance + Width);
				positions[0] = 0;
				positions[1] = Bits(top);
				positions[2] = width;
				positions[3] = Bits(top);
				positions[4] = ScreenRight;
				positions[5] = Bits(bottom);
				positions[6] = Bits(640f - (double)BitConverter.UInt32BitsToSingle(width));
				positions[7] = Bits(bottom);
				colors[0] = 0x0FFFFFFF;
				colors[1] = colors[2] = colors[3] = 0xFFFFFFFF;
				host.DrawLines(positions, colors, 0, 4, 4, memory.ReadUInt32(BarDepth), 0x60);
			}
			host.SetRenderState(0, 8);
			host.SetRenderState(1, 6);
			return;
		}
		if (mode is <= 0 or > 2)
			return;
		uint color = memory.ReadUInt32(instance + Color);
		positions[0] = 0;
		positions[1] = 0;
		positions[2] = 0;
		positions[3] = ScreenBottom;
		positions[4] = ScreenRight;
		positions[5] = ScreenBottom;
		positions[6] = ScreenRight;
		positions[7] = 0;
		colors[0] = colors[1] = colors[2] = colors[3] = color;
		host.DrawPolygon(positions, colors, 0, 4, 4, 0xBF800000, 0x60);
	}

	private static uint Bits(double value) => BitConverter.SingleToUInt32Bits((float)value);

	private static float Float(uint address, INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
