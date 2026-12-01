using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the screen widgets at 0x0040B130..0x0040BF40 call.</summary>
public interface IScreenWidgetHost : INativeObjectHost
{
	/// <summary>0x829CC8: binds a texture list (thiscall on the list).</summary>
	void BindTextureList(uint list);

	/// <summary>0x82BB30: starts a sprite pass (register argument in ecx).</summary>
	void BeginSprites(int mode);

	/// <summary>0x82BB60: selects a texture of the bound list and a colour (register arguments ecx, edx).</summary>
	void SelectTexture(int index, int color);

	/// <summary>0x82B440: draws the sprite of an eight-float rectangle record (thiscall on the record, one argument).</summary>
	void DrawSprite(uint record, float argument);

	/// <summary>0x4AC444: flushes the sprite pass.</summary>
	void FlushSprites();

	/// <summary>0x7AB534: draws a text at a position (cdecl x, y, text).</summary>
	void DrawText(float x, float y, uint text);

	/// <summary>0x4088B8: creates a 0x2C-byte child task of the given type under the parent (cdecl parent, type, flags).</summary>
	uint CreateChild(uint parent, int type, int flags);

	/// <summary>0x7AC344: the drawn width of a text (cdecl).</summary>
	int MeasureText(uint text);

	/// <summary>0x7AC12C: draws a text at a position in a colour (cdecl x, y, text, colour).</summary>
	void DrawColoredText(float x, float y, uint text, uint color);

	/// <summary>
	/// 0x50A664: spawns an effect record at a position with an angle vector (cdecl position, angles, sprite, owned,
	/// flags); returns the record or zero.
	/// </summary>
	uint SpawnEffect(uint position, uint angles, int sprite, int owned, int flags);

	/// <summary>0x50A3A0: spawns an effect record at a position with a second vector (cdecl position, vector, sprite, owned).</summary>
	uint SpawnOffsetEffect(uint position, uint vector, int sprite, int owned);

	/// <summary>0x40E210: non-zero when a button of <paramref name="mask"/> was pressed on the pad at <c>0xAAE89C</c> (cdecl).</summary>
	int IsPadPressed(uint mask);

	/// <summary>0x508DD0: copies a three-dword angle vector into an effect record (thiscall on the record).</summary>
	void SetEffectAngles(uint effect, uint angles);

	/// <summary>0x508EE4: sets an effect record's colour (thiscall on the record).</summary>
	void SetEffectColor(uint effect, uint color);
}

/// <summary>
/// The icon panel (vtable <c>0xAF27B0</c>, 0x1A8 bytes, single instance at <c>0xA3ADC4</c>): eight 32x32 cells of a
/// 256-pixel texture whose boxes slide in towards a rectangle while their alphas (+0x11C..) fade up.
/// </summary>
public static class ScreenIconPanel
{
	/// <summary>The panel's vtable.</summary>
	public const uint Vtable = 0x00AF27B0;

	/// <summary>The panel's size.</summary>
	public const int Size = 0x1A8;

	/// <summary>The global holding the single panel.</summary>
	public const uint Instance = 0x00A3ADC4;

	/// <summary>The global holding the panel's texture list.</summary>
	public const uint Textures = 0x00A3ADC0;

	/// <summary>The texture list the constructor copies into <see cref="Textures"/>.</summary>
	public const uint SourceTextures = 0x00A3B1D4;

	/// <summary>The cell table: four (x, y) float pairs in texture pixels.</summary>
	public const uint Cells = 0x00A3ADA0;

	/// <summary>The dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A30F0;

	/// <summary>The empty text a fresh descriptor points at.</summary>
	public const uint EmptyText = 0x008F8818;

	/// <summary>The scene mode global; zero skips drawing.</summary>
	public const uint SceneMode = 0x00A16380;

	/// <summary>The cells per panel.</summary>
	public const int CellCount = 8;

	private const float TextureSize = 256f;
	private const float CellSize = 32f;
	private const float SlideFrames = 400f;
	private const float CaptionX = 32f;
	private const float CaptionY = 8f;
	private const float SpriteArgument = 0.5f;

	/// <summary>Stores the four default cell positions (122, 210), (162, 210), (202, 210), (190, 100).</summary>
	[Original(0x0040B65C)]
	public static void ResetCells(INativeMemory memory)
	{
		memory.WriteUInt32(Cells + 0x00, 0x42F40000);
		memory.WriteUInt32(Cells + 0x04, 0x43520000);
		memory.WriteUInt32(Cells + 0x08, 0x43220000);
		memory.WriteUInt32(Cells + 0x0C, 0x43520000);
		memory.WriteUInt32(Cells + 0x10, 0x434A0000);
		memory.WriteUInt32(Cells + 0x14, 0x43520000);
		memory.WriteUInt32(Cells + 0x18, 0x433E0000);
		memory.WriteUInt32(Cells + 0x1C, 0x42C80000);
	}

	/// <summary>Fills a panel descriptor with its defaults (zero cell and rectangle, alpha and step 0xFF, the empty text) and returns it.</summary>
	[Original(0x0040B1B4)]
	public static uint InitDescriptor(uint descriptor, INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x14; offset += 4)
			memory.WriteUInt32(descriptor + offset, 0);
		memory.WriteUInt32(descriptor + 0x14, 0xFF);
		memory.WriteUInt32(descriptor + 0x18, 0xFF);
		memory.WriteUInt32(descriptor + 0x1C, 0);
		memory.WriteUInt32(descriptor + 0x20, EmptyText);
		return descriptor;
	}

	/// <summary>The destructor: clears <c>0xA3ADC4</c> when it is set, then runs the base destructor.</summary>
	[Original(0x0040B154)]
	public static void Destroy(uint instance, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		if (memory.ReadUInt32(Instance) != 0)
			memory.WriteUInt32(Instance, 0);
		host.DestroyBase(instance);
	}

	/// <summary>The deleting destructor.</summary>
	[Original(0x0040B130)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Delete(instance, flags, target => Destroy(target, memory, host), host);

	/// <summary>
	/// The constructor: copies the texture list <c>0xA3B1D4</c> into <c>0xA3ADC0</c>, sets the frame counter (+0x13C)
	/// to -1 and clears the revealed count (+0x140) and the active flag (+0x1A4). Returns the instance.
	/// </summary>
	[Original(0x0040B378)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, INativeObjectHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Textures, memory.ReadUInt32(SourceTextures));
		memory.WriteUInt32(instance + 0x13C, 0xFFFFFFFF);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + 0x140, 0);
		memory.WriteUInt32(instance + 0x1A4, 0);
		return instance;
	}

	/// <summary>
	/// Creates the single panel under <paramref name="parent"/> unless one is held, holds it at <c>0xA3ADC4</c> and
	/// configures it from the descriptor (cdecl).
	/// </summary>
	[Original(0x0040B1EC)]
	public static void Create(uint parent, uint descriptor, INativeMemory memory, INativeObjectHost host)
	{
		if (memory.ReadUInt32(Instance) != 0)
			return;
		uint allocated = host.Allocate(Size);
		uint instance = allocated != 0 ? Construct(allocated, parent, memory, host) : 0;
		memory.WriteUInt32(Instance, instance);
		if (instance != 0)
			Fill(instance, descriptor, memory);
	}

	/// <summary>
	/// Configures the panel from a descriptor: the cell index, the rectangle, the step, the frames and the text, the
	/// texture coordinates of the indexed cell for all eight boxes and every alpha to the descriptor's; marks it active.
	/// </summary>
	[Original(0x0040B3C0)]
	public static void Configure(uint instance, uint descriptor, INativeMemory memory) => Fill(instance, descriptor, memory);

	/// <summary>
	/// The step of an active panel: counts the frame (+0x13C) up to the frames (+0x19C), fades every alpha up by the
	/// step and clamps it to 0xFF, reveals one more box once the frames are reached, and places the eight boxes.
	/// </summary>
	[Original(0x0040B49C)]
	public static void Step(uint instance, INativeMemory memory)
	{
		if (memory.ReadUInt32(instance + 0x1A4) == 0)
			return;
		int counter = (int)memory.ReadUInt32(instance + 0x13C);
		if (counter < (int)memory.ReadUInt32(instance + 0x19C))
			memory.WriteUInt32(instance + 0x13C, (uint)(counter + 1));
		for (uint index = 0; index < CellCount; index++)
		{
			uint alpha = memory.ReadUInt32(instance + 0x11C + 4 * index);
			if (alpha < 0xFF)
				alpha += memory.ReadUInt32(instance + 0x198);
			memory.WriteUInt32(instance + 0x11C + 4 * index, alpha >= 0xFF ? 0xFF : alpha);
		}
		if (memory.ReadUInt32(instance + 0x19C) == memory.ReadUInt32(instance + 0x13C))
		{
			int revealed = (int)memory.ReadUInt32(instance + 0x140);
			if (revealed < CellCount)
				memory.WriteUInt32(instance + 0x140, (uint)(revealed + 1));
		}
		for (uint index = 0; index < CellCount; index++)
		{
			uint frame = memory.ReadUInt32(instance + 0x13C);
			uint frames = memory.ReadUInt32(instance + 0x19C);
			uint lag = 0;
			if (frames != frame)
			{
				if (frame < index)
					lag = index;
			}
			else if (index > memory.ReadUInt32(instance + 0x140))
			{
				lag = CellCount - index;
			}
			int remaining = unchecked((int)(frames - (frame - lag)));
			double weight = unchecked(remaining * remaining);
			float left = Float(memory, instance + 0x148);
			float top = Float(memory, instance + 0x14C);
			double slideX = ((double)Float(memory, instance + 0x150) - left) * weight / SlideFrames;
			double slideY = ((double)Float(memory, instance + 0x154) - top) * weight / SlideFrames;
			uint box = instance + 0x1C + 0x20 * index;
			double x = left + slideX;
			double y = slideY + top;
			WriteFloat(memory, box, (float)x);
			WriteFloat(memory, box + 8, (float)(x + CellSize));
			WriteFloat(memory, box + 4, (float)y);
			WriteFloat(memory, box + 0xC, (float)(y + CellSize));
		}
	}

	/// <summary>
	/// Draws the first box's sprite when the texture list is held, then the text (+0x1A0) at the first box plus
	/// (32, 8); nothing in scene mode 0.
	/// </summary>
	[Original(0x0040B5E0)]
	public static void Draw(uint instance, INativeMemory memory, IScreenWidgetHost host)
	{
		if (memory.ReadUInt32(SceneMode) == 0)
			return;
		uint list = memory.ReadUInt32(Textures);
		if (list != 0)
		{
			host.BindTextureList(list);
			host.BeginSprites(1);
			host.SelectTexture(0, -1);
			host.DrawSprite(instance + 0x1C, SpriteArgument);
			host.FlushSprites();
		}
		float x = (float)((double)CaptionX + Float(memory, instance + 0x1C));
		float y = (float)((double)CaptionY + Float(memory, instance + 0x20));
		host.DrawText(x, y, memory.ReadUInt32(instance + 0x1A0));
	}

	private static void Fill(uint instance, uint descriptor, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0x144, memory.ReadUInt32(descriptor));
		for (uint offset = 4; offset <= 0x10; offset += 4)
			memory.WriteUInt32(instance + 0x144 + offset, memory.ReadUInt32(descriptor + offset));
		memory.WriteUInt32(instance + 0x198, memory.ReadUInt32(descriptor + 0x18));
		memory.WriteUInt32(instance + 0x19C, memory.ReadUInt32(descriptor + 0x1C));
		memory.WriteUInt32(instance + 0x1A0, memory.ReadUInt32(descriptor + 0x20));
		memory.WriteUInt32(instance + 0x1A4, 1);
		for (uint index = 0; index < CellCount; index++)
		{
			uint cell = Cells + 8 * memory.ReadUInt32(instance + 0x144);
			uint box = instance + 0x2C + 0x20 * index;
			WriteFloat(memory, box, (float)(Float(memory, cell) / (double)TextureSize));
			WriteFloat(memory, box + 4, (float)(Float(memory, cell + 4) / (double)TextureSize));
			WriteFloat(memory, box + 8, (float)(((double)Float(memory, cell) + CellSize) / TextureSize));
			WriteFloat(memory, box + 0xC, (float)(((double)Float(memory, cell + 4) + CellSize) / TextureSize));
			memory.WriteUInt32(instance + 0x11C + 4 * index, memory.ReadUInt32(descriptor + 0x14));
		}
	}

	internal static float Float(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	internal static void WriteFloat(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}

/// <summary>
/// The caption pair (vtable <c>0xAF2810</c>, 0x44 bytes, instance cleared from <c>0xA3ADCC</c>): two centred text
/// lines (+0x1C, +0x20) whose alphas (+0x3C, +0x40) restart when their text changes.
/// </summary>
public static class ScreenCaptions
{
	/// <summary>The caption pair's vtable.</summary>
	public const uint Vtable = 0x00AF2810;

	/// <summary>The global the destructor clears.</summary>
	public const uint Instance = 0x00A3ADCC;

	/// <summary>The dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A30F4;

	/// <summary>The empty text the lines start with.</summary>
	public const uint EmptyText = 0x008F8818;

	/// <summary>The table that turns a signed dword into its unsigned value (0 or 2^32 by the sign bit).</summary>
	public const uint UnsignedBias = 0x008F9E78;

	/// <summary>The scene mode global; zero skips drawing.</summary>
	public const uint SceneMode = 0x00A16380;

	private const float ScreenWidth = 640f;
	private const float Half = 2f;
	private const float FirstLineY = 370f;
	private const float LineSpacing = 20f;

	/// <summary>The destructor: clears <c>0xA3ADCC</c>, then runs the base destructor.</summary>
	[Original(0x0040B6D4)]
	public static void Destroy(uint instance, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Instance, 0);
		host.DestroyBase(instance);
	}

	/// <summary>The deleting destructor.</summary>
	[Original(0x0040B6B0)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host) =>
		NativeObjects.Delete(instance, flags, target => Destroy(target, memory, host), host);

	/// <summary>The constructor: both lines and their last texts start empty with alpha 0; creates child type 9. Returns the instance.</summary>
	[Original(0x0040B72C)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IScreenWidgetHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + 0x1C, EmptyText);
		memory.WriteUInt32(instance + 0x24, EmptyText);
		memory.WriteUInt32(instance + 0x3C, 0);
		memory.WriteUInt32(instance + 0x20, EmptyText);
		memory.WriteUInt32(instance + 0x28, EmptyText);
		memory.WriteUInt32(instance + 0x40, 0);
		host.CreateChild(instance, 9, 0);
		return instance;
	}

	/// <summary>Sets line <paramref name="index"/>'s text; a text other than the last one set shows it from alpha 0.</summary>
	[Original(0x0040B7B4)]
	public static void SetText(uint instance, int index, uint text, INativeMemory memory)
	{
		uint line = unchecked(instance + 4 * (uint)index);
		if (text != memory.ReadUInt32(line + 0x24))
		{
			memory.WriteUInt32(line + 0x3C, 0);
			memory.WriteUInt32(line + 0x1C, text);
		}
		memory.WriteUInt32(line + 0x24, text);
	}

	/// <summary>Fades both lines up by 25 (clamped to 0xFF) and centres them by their width at y 370 and 390.</summary>
	[Original(0x0040B7D8)]
	public static void Step(uint instance, INativeMemory memory, IScreenWidgetHost host)
	{
		for (uint index = 0; index < 2; index++)
		{
			uint text = memory.ReadUInt32(instance + 0x1C + 4 * index);
			uint alpha = memory.ReadUInt32(instance + 0x3C + 4 * index) + 0x19;
			memory.WriteUInt32(instance + 0x3C + 4 * index, alpha >= 0xFF ? 0xFF : alpha);
			int width = host.MeasureText(text);
			double unsignedWidth = width + (double)ScreenIconPanel.Float(memory, UnsignedBias + 4 * ((uint)width >> 31));
			double row = index + (double)ScreenIconPanel.Float(memory, UnsignedBias + 4 * (index >> 31));
			ScreenIconPanel.WriteFloat(memory, instance + 0x2C + 8 * index, (float)((ScreenWidth - unsignedWidth) / Half));
			ScreenIconPanel.WriteFloat(memory, instance + 0x30 + 8 * index, (float)(row * LineSpacing + FirstLineY));
		}
	}

	/// <summary>Draws both lines at their positions in white with their alpha; nothing in scene mode 0.</summary>
	[Original(0x0040B85C)]
	public static void Draw(uint instance, INativeMemory memory, IScreenWidgetHost host)
	{
		if (memory.ReadUInt32(SceneMode) == 0)
			return;
		for (uint index = 0; index < 2; index++)
		{
			uint color = (memory.ReadUInt32(instance + 0x3C + 4 * index) << 24) | 0x00FFFFFF;
			host.DrawColoredText(ScreenIconPanel.Float(memory, instance + 0x2C + 8 * index),
				ScreenIconPanel.Float(memory, instance + 0x30 + 8 * index), memory.ReadUInt32(instance + 0x1C + 4 * index), color);
		}
	}
}

/// <summary>
/// The cursor effects (vtable <c>0xAF2870</c>): four effect records (+0x1C..+0x28) around the camera whose angle
/// vectors (+0x5C..) the analog stick turns and whose colour (+0xBC) a button cycles.
/// </summary>
public static class ScreenCursorEffects
{
	/// <summary>The cursor effects' vtable.</summary>
	public const uint Vtable = 0x00AF2870;

	/// <summary>The dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A30FC;

	/// <summary>The camera globals: position (x, y, z) then direction (x, y, z) floats.</summary>
	public const uint Camera = 0x00A48780;

	/// <summary>The pad masks whose union cycles the colour.</summary>
	public const uint CycleMasks = 0x00A0F674;

	/// <summary>The second pad mask.</summary>
	public const uint CycleMasksSecond = 0x00A0F698;

	/// <summary>The analog stick (x, y) signed words.</summary>
	public const uint Stick = 0x00AAE8B0;

	/// <summary>The float scale from stick units to degrees.</summary>
	public const uint StickScale = 0x009A30F8;

	/// <summary>The six effect colours.</summary>
	public const uint Colors = 0x008F9EA0;

	/// <summary>The effects' sprite id.</summary>
	public const int Sprite = 0x1B;

	/// <summary>The effects' spawn flags.</summary>
	public const int SpawnFlags = 0x800;

	/// <summary>The angle step between the four effects.</summary>
	public const uint AngleStep = 2730;

	private const float Distance = 100f;
	private const float Offset = -11f;
	private const float FullTurn = 65536f;
	private const float Degrees = 360f;

	/// <summary>The deleting destructor: marks the held effect records for release and clears them.</summary>
	[Original(0x0040B8B0)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		for (int offset = 0x1C; offset <= 0x28; offset += 4)
			NativeObjects.ReleaseChild(instance, offset, memory);
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The constructor: places four effects 100 units along the camera direction from the camera (x offset by -11),
	/// at angles 0, 2730, 5460 and 8190, with their tints, and sets the turn defaults. Returns the instance.
	/// </summary>
	[Original(0x0040B990)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IScreenWidgetHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + 0xBC, 0);
		memory.WriteUInt32(instance + 0xC0, 0);
		memory.WriteUInt32(instance + 0xC4, 0);
		for (uint index = 0; index < 4; index++)
		{
			uint tint = instance + 0xC8 + 36 * index;
			ScreenIconPanel.WriteFloat(memory, tint, 255f);
			ScreenIconPanel.WriteFloat(memory, tint + 4, 119f);
			ScreenIconPanel.WriteFloat(memory, tint + 8, 255f);
			ScreenIconPanel.WriteFloat(memory, tint + 0xC, 63f);
			uint position = instance + 0x2C + 12 * index;
			ScreenIconPanel.WriteFloat(memory, position,
				(float)(((double)Offset + CameraValue(memory, 0)) + (double)CameraValue(memory, 3) * Distance));
			ScreenIconPanel.WriteFloat(memory, position + 4, (float)((double)CameraValue(memory, 4) * Distance + CameraValue(memory, 1)));
			ScreenIconPanel.WriteFloat(memory, position + 8, (float)((double)CameraValue(memory, 5) * Distance + CameraValue(memory, 2)));
			uint angles = instance + 0x5C + 12 * index;
			memory.WriteUInt32(angles + 4, 0);
			memory.WriteUInt32(angles, AngleStep * index);
			memory.WriteUInt32(angles + 8, AngleStep * index);
			memory.WriteUInt32(instance + 0x1C + 4 * index, host.SpawnEffect(position, angles, Sprite, 1, SpawnFlags));
		}
		memory.WriteUInt32(instance + 0x8C, 0);
		memory.WriteUInt32(instance + 0x98, 0);
		memory.WriteUInt32(instance + 0x94, 0x5B);
		memory.WriteUInt32(instance + 0xA0, 0xFFFFFFA5);
		memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + 0xAC, 0xB6);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xB8, 0xFFFFFFA5);
		return instance;
	}

	/// <summary>
	/// The step: a cycle button moves the colour (+0xBC) on (0..5) and clears the counter (+0xC0); a moved stick sets
	/// the turn steps from its angles; the turn steps advance the angle vectors, which go to the held effects with the
	/// colour; the counter runs up to 12 and +0xC4 counts the steps.
	/// </summary>
	[Original(0x0040BB70)]
	public static void Step(uint instance, INativeMemory memory, IScreenWidgetHost host)
	{
		if (host.IsPadPressed(memory.ReadUInt32(CycleMasks) | memory.ReadUInt32(CycleMasksSecond)) != 0)
		{
			uint color = memory.ReadUInt32(instance + 0xBC);
			memory.WriteUInt32(instance + 0xC0, 0);
			color++;
			memory.WriteUInt32(instance + 0xBC, color < 6 ? color : 0);
		}
		int stickX = (short)memory.ReadUInt16(Stick);
		int stickY = (short)memory.ReadUInt16(Stick + 2);
		if (stickX != 0 || stickY != 0)
		{
			float scale = ScreenIconPanel.Float(memory, StickScale);
			int angleX = FloatingPointMath.TruncateToInt32((double)stickX * scale);
			int angleY = FloatingPointMath.TruncateToInt32((double)stickY * scale);
			int turnX = Turn(-angleX);
			int turnY = Turn(-angleY);
			memory.WriteUInt32(instance + 0x8C, (uint)(turnX / 5));
			Add(memory, instance + 0x5C, turnX / 5);
			memory.WriteUInt32(instance + 0x94, (uint)(turnY / 5));
			memory.WriteUInt32(instance + 0x98, (uint)(Turn(-2 * angleX) / 4));
			memory.WriteUInt32(instance + 0xA0, (uint)(Turn(-2 * angleY) / 3));
			memory.WriteUInt32(instance + 0xA4, (uint)(turnY / 2));
			Add(memory, instance + 0x74, turnY / 2);
			memory.WriteUInt32(instance + 0xAC, (uint)(Turn(angleX) / 6));
			Add(memory, instance + 0x68, (int)memory.ReadUInt32(instance + 0x98));
			Add(memory, instance + 0x80, (int)memory.ReadUInt32(instance + 0xB0));
		}
		Add(memory, instance + 0x64, (int)memory.ReadUInt32(instance + 0x94));
		Add(memory, instance + 0x70, (int)memory.ReadUInt32(instance + 0xA0));
		Add(memory, instance + 0x7C, (int)memory.ReadUInt32(instance + 0xAC));
		Add(memory, instance + 0x88, (int)memory.ReadUInt32(instance + 0xB8));
		for (uint index = 0; index < 4; index++)
		{
			uint effect = memory.ReadUInt32(instance + 0x1C + 4 * index);
			if (effect == 0)
				continue;
			host.SetEffectAngles(effect, instance + 0x5C + 12 * index);
			host.SetEffectColor(effect, memory.ReadUInt32(Colors + 4 * memory.ReadUInt32(instance + 0xBC)));
		}
		Add(memory, instance + 0xC4, 1);
		uint counter = memory.ReadUInt32(instance + 0xC0) + 1;
		memory.WriteUInt32(instance + 0xC0, counter >= 12 ? 12 : counter);
	}

	private static int Turn(int angle) => FloatingPointMath.TruncateToInt32((double)angle * FullTurn / Degrees);

	private static float CameraValue(INativeMemory memory, uint index) => ScreenIconPanel.Float(memory, Camera + 4 * index);

	private static void Add(INativeMemory memory, uint address, int value) =>
		memory.WriteUInt32(address, unchecked(memory.ReadUInt32(address) + (uint)value));
}

/// <summary>
/// The burst effects (vtable <c>0xAF28D0</c>): five effect records (+0x20..+0x30) spawned at a point 100 units
/// along the camera direction.
/// </summary>
public static class ScreenBurstEffects
{
	/// <summary>The burst effects' vtable.</summary>
	public const uint Vtable = 0x00AF28D0;

	/// <summary>The dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A3100;

	/// <summary>The five three-dword vectors the effects are spawned with.</summary>
	public const uint Vectors = 0x009A3104;

	/// <summary>The five sprite ids.</summary>
	public const uint Sprites = 0x008F9EC8;

	private const float Distance = 100f;

	/// <summary>The deleting destructor: marks all five effect records for release (none may be null) and clears them.</summary>
	[Original(0x0040BE68)]
	public static void Delete(uint instance, int flags, INativeMemory memory, INativeObjectHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		for (uint offset = 0x20; offset <= 0x30; offset += 4)
		{
			uint effect = memory.ReadUInt32(instance + offset);
			memory.WriteUInt16(effect + 8, (ushort)(memory.ReadUInt16(effect + 8) | 1));
			memory.WriteUInt32(instance + offset, 0);
		}
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The constructor: copies the point (+0x34), then moves it to 100 units along the camera direction from the
	/// camera and spawns the five effects there. Returns the instance.
	/// </summary>
	[Original(0x0040BF40)]
	public static uint Construct(uint instance, uint parent, uint point, INativeMemory memory, IScreenWidgetHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		for (uint offset = 0; offset < 12; offset += 4)
			memory.WriteUInt32(instance + 0x34 + offset, memory.ReadUInt32(point + offset));
		for (uint axis = 0; axis < 3; axis++)
		{
			double direction = ScreenIconPanel.Float(memory, ScreenCursorEffects.Camera + 12 + 4 * axis);
			float origin = ScreenIconPanel.Float(memory, ScreenCursorEffects.Camera + 4 * axis);
			ScreenIconPanel.WriteFloat(memory, instance + 0x34 + 4 * axis, (float)(direction * Distance + origin));
		}
		for (uint index = 0; index < 5; index++)
		{
			memory.WriteUInt32(instance + 0x20 + 4 * index, 0);
			uint effect = host.SpawnOffsetEffect(instance + 0x34, Vectors + 12 * index, (int)memory.ReadUInt32(Sprites + 4 * index), 1);
			memory.WriteUInt32(instance + 0x20 + 4 * index, effect);
		}
		return instance;
	}
}
