using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the advertisement screens at 0x00401000..0x004015CC call.</summary>
public interface IAdvertisementScreenHost : INativeObjectHost
{
	/// <summary>0x8173D0: TObject::defer_render (thiscall); non-zero when the object went to the deferred pass.</summary>
	int DeferRender(uint instance);

	/// <summary>0x7A93D8: switches the view to the screen-space defaults.</summary>
	void UseScreenView();

	/// <summary>0x7A9318: restores the saved view.</summary>
	void RestoreView();

	/// <summary>0x82ACFC: stores a render state (cdecl index, value).</summary>
	void SetRenderState(int index, int value);

	/// <summary>0x829DE0: releases a texture list (thiscall on the list).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x81A934: registers a texture list under its archive name (cdecl name, list).</summary>
	void RegisterTextureList(uint name, uint list);

	/// <summary>0x415BCC: draws a texture list (cdecl list, raw dword argument, 0, -1).</summary>
	void DrawTextureList(uint list, uint argument, int third, int fourth);

	/// <summary>
	/// 0x82B5D8: draws a coloured polygon (cdecl record, count, depth, mode); the record holds the positions, the
	/// colours, a zero dword and the vertex count.
	/// </summary>
	void DrawPolygon(ReadOnlySpan<float> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, float depth, int mode);

	/// <summary>0x82BB30: starts a sprite pass (register argument in ecx).</summary>
	void BeginSprites(int mode);

	/// <summary>0x829CC8: binds a texture list (thiscall on the list).</summary>
	void BindTextureList(uint list);

	/// <summary>0x82BB60: selects a texture of the bound list and a colour (register arguments ecx, edx).</summary>
	void SelectTexture(int index, int color);

	/// <summary>0x82B440: draws a sprite through a rectangle record of eight floats (thiscall on the record, one argument).</summary>
	void DrawSprite(ReadOnlySpan<float> rectangle, uint argument);

	/// <summary>0x4AC444: flushes the sprite pass.</summary>
	void FlushSprites();

	/// <summary>Runs a native step handler (thiscall on the object).</summary>
	void RunStep(uint handler, uint instance);
}

/// <summary>The native services the back-text controller's step handlers (table <c>0x9A2D68</c>) call.</summary>
public interface IControllerStepHost : ISlotWindowHost
{
	/// <summary>0x414D60: creates the panels held at <c>0xA3B1A0..</c> under the parent (cdecl).</summary>
	void CreatePanels(uint parent);

	/// <summary>0x40F008: creates the counter task held at <c>0xA3AE6C</c> under the parent (cdecl parent, argument).</summary>
	void CreateCounter(uint parent, int argument);

	/// <summary>0x40D520: creates the frame windows held at <c>0xA3AE0C</c> under the parent (cdecl).</summary>
	void CreateFrameWindows(uint parent);

	/// <summary>0x40E2F0: creates the summary windows held at <c>0xA3AE40..</c> under the parent (cdecl).</summary>
	void CreateSummaryWindows(uint parent);

	/// <summary>0x40E004: creates the slot list held at <c>0xA3AE24</c> for a layout (cdecl parent, layout).</summary>
	void CreateSlotList(uint parent, int layout);

	/// <summary>0x4088B8: creates a 0x2C-byte child task of the given type under the parent (cdecl parent, type, flags).</summary>
	uint CreateChild(uint parent, int type, int flags);

	/// <summary>0x414C94: moves a panel to the (x, y) float pair at <paramref name="position"/> (thiscall on the panel).</summary>
	void MovePanel(uint panel, uint position);
}

/// <summary>
/// The f256_ad_pic_2 picture screen (vtable <c>0xAF2028</c>), the f256_backtext screen (vtable <c>0xAF2060</c>) and
/// the back-text controller (vtable <c>0xAF20C0</c>, single instance at <c>0xA3A6DC</c>).
/// </summary>
public static class AdvertisementScreens
{
	/// <summary>The picture screen's vtable.</summary>
	public const uint PictureVtable = 0x00AF2028;

	/// <summary>The back-text screen's vtable.</summary>
	public const uint BackTextVtable = 0x00AF2060;

	/// <summary>The back-text controller's vtable.</summary>
	public const uint ControllerVtable = 0x00AF20C0;

	/// <summary>The f256_ad_pic_2 texture list.</summary>
	public const uint PictureTextures = 0x009A2D00;

	/// <summary>The f256_backtext texture list.</summary>
	public const uint BackTextTextures = 0x009A2D5C;

	/// <summary>The archive name "f256_ad_pic_2".</summary>
	public const uint PictureArchiveName = 0x008F8524;

	/// <summary>The archive name "f256_backtext".</summary>
	public const uint BackTextArchiveName = 0x008F85A8;

	/// <summary>The global holding the registered picture texture list.</summary>
	public const uint PictureTexturesHeld = 0x00A3A6C0;

	/// <summary>The global holding the registered back-text texture list.</summary>
	public const uint BackTextTexturesHeld = 0x00A3A6C8;

	/// <summary>The global holding the single back-text controller.</summary>
	public const uint ControllerInstance = 0x00A3A6DC;

	/// <summary>The scale globals reset by <see cref="ResetScales"/>.</summary>
	public const uint Scales = 0x00A3A6B0;

	/// <summary>The scene mode global; 1 skips the screens' drawing.</summary>
	public const uint SceneMode = 0x00A16380;

	/// <summary>The controller's step handler table (four thiscall handlers).</summary>
	public const uint ControllerSteps = 0x009A2D68;

	/// <summary>The dword the controller copies to +4 on creation.</summary>
	public const uint ControllerTag = 0x009A2D78;

	/// <summary>The second scale globals reset by <see cref="ResetSecondScales"/>.</summary>
	public const uint SecondScales = 0x00A3A6D0;

	/// <summary>The counter task step 1 waits on (its +0x20 reaching 12).</summary>
	public const uint Counter = 0x00A3AE6C;

	/// <summary>The panels the layout positions move: <c>0xA3B1A0</c>, <c>0xA3B1AC</c>, <c>0xA3B1B4</c>, <c>0xA3B1B8</c>.</summary>
	public const uint Panels = 0x00A3B1A0;

	/// <summary>The panel position pairs at <c>0x8F85B8..0x8F85F0</c>.</summary>
	public const uint PanelPositions = 0x008F85B8;

	/// <summary>The counter value step 1 waits for.</summary>
	public const int CounterReady = 12;

	/// <summary>The curtain depth bias at <c>0x8F8490</c> (-0.01).</summary>
	public static readonly float CurtainDepthBias = BitConverter.Int32BitsToSingle(unchecked((int)0xBC23D70A));

	/// <summary>Stores the scales 1, 8 and 1.5 at <c>0xA3A6B0..B8</c>.</summary>
	[Original(0x00401000)]
	public static void ResetScales(INativeMemory memory)
	{
		memory.WriteUInt32(Scales, 0x3F800000);
		memory.WriteUInt32(Scales + 4, 0x41000000);
		memory.WriteUInt32(Scales + 8, 0x3FC00000);
	}

	/// <summary>The picture screen's destructor.</summary>
	[Original(0x00401044)]
	public static void DestroyPicture(uint instance, INativeMemory memory, IAdvertisementScreenHost host) =>
		NativeObjects.Destroy(instance, PictureVtable, memory, host);

	/// <summary>The picture screen's deleting destructor.</summary>
	[Original(0x00401020)]
	public static void DeletePicture(uint instance, int flags, INativeMemory memory, IAdvertisementScreenHost host) =>
		NativeObjects.Delete(instance, flags, self => DestroyPicture(self, memory, host), host);

	/// <summary>Releases the picture texture list held at <c>0xA3A6C0</c> and clears the global.</summary>
	[Original(0x00401094)]
	public static void ReleasePictureTextures(INativeMemory memory, IAdvertisementScreenHost host) =>
		ReleaseHeldList(PictureTexturesHeld, memory, host);

	/// <summary>
	/// The picture screen's draw: until loaded (+0x20) it defers once, then draws in screen view; otherwise scene mode
	/// 1 skips it. Draws the black curtain and the picture list between render states (0,8)/(1,10) and (0,8)/(1,6).
	/// </summary>
	[Original(0x004010E4)]
	public static void DrawPicture(uint instance, INativeMemory memory, IAdvertisementScreenHost host)
	{
		if (!BeginDraw(instance, 0x20, memory, host))
			return;
		DrawCurtain(instance, memory, host);
		host.SetRenderState(0, 8);
		host.SetRenderState(1, 10);
		host.DrawTextureList(PictureTextures, memory.ReadUInt32(instance + 0x1C), 0, -1);
		host.SetRenderState(0, 8);
		host.SetRenderState(1, 6);
		if (memory.ReadUInt32(instance + 0x20) == 0)
			host.RestoreView();
	}

	/// <summary>Draws a full-screen black quad (640x480) at depth -0.01 plus the float at +0x1C.</summary>
	[Original(0x0040115C)]
	public static void DrawCurtain(uint instance, INativeMemory memory, IAdvertisementScreenHost host)
	{
		float offset = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x1C));
		float depth = (float)((double)CurtainDepthBias + offset);
		ReadOnlySpan<float> positions = [0f, 0f, 0f, 479f, 639f, 479f, 639f, 0f];
		ReadOnlySpan<uint> colors = [0xFF000000, 0xFF000000, 0xFF000000, 0xFF000000];
		host.DrawPolygon(positions, colors, 0, 4, 4, depth, 0x20);
	}

	/// <summary>Holds the picture texture list in <c>0xA3A6C0</c> and registers it as "f256_ad_pic_2".</summary>
	[Original(0x00401220)]
	public static void RegisterPictureTextures(INativeMemory memory, IAdvertisementScreenHost host)
	{
		memory.WriteUInt32(PictureTexturesHeld, PictureTextures);
		host.RegisterTextureList(PictureArchiveName, PictureTextures);
	}

	/// <summary>The back-text screen's destructor.</summary>
	[Original(0x00401260)]
	public static void DestroyBackText(uint instance, INativeMemory memory, IAdvertisementScreenHost host) =>
		NativeObjects.Destroy(instance, BackTextVtable, memory, host);

	/// <summary>The back-text screen's deleting destructor.</summary>
	[Original(0x0040123C)]
	public static void DeleteBackText(uint instance, int flags, INativeMemory memory, IAdvertisementScreenHost host) =>
		NativeObjects.Delete(instance, flags, self => DestroyBackText(self, memory, host), host);

	/// <summary>Releases the back-text texture list held at <c>0xA3A6C8</c> and clears the global.</summary>
	[Original(0x004012B0)]
	public static void ReleaseBackTextTextures(INativeMemory memory, IAdvertisementScreenHost host) =>
		ReleaseHeldList(BackTextTexturesHeld, memory, host);

	/// <summary>
	/// The back-text screen's draw (loaded flag +0x24): one 640x480 sprite of the back-text list, texture frame
	/// +0x1C / 3, sprite argument +0x20.
	/// </summary>
	[Original(0x0040131C)]
	public static void DrawBackText(uint instance, INativeMemory memory, IAdvertisementScreenHost host)
	{
		if (!BeginDraw(instance, 0x24, memory, host))
			return;
		host.SetRenderState(0, 8);
		host.SetRenderState(1, 10);
		int frame = (int)memory.ReadUInt32(instance + 0x1C) / 3;
		host.BeginSprites(1);
		host.BindTextureList(memory.ReadUInt32(BackTextTexturesHeld));
		host.SelectTexture(frame, -1);
		ReadOnlySpan<float> rectangle = [0f, 0f, 639f, 479f, 0f, 0f, 1f, 1f];
		host.DrawSprite(rectangle, memory.ReadUInt32(instance + 0x20));
		host.FlushSprites();
		host.SetRenderState(0, 8);
		host.SetRenderState(1, 6);
		if (memory.ReadUInt32(instance + 0x24) == 0)
			host.RestoreView();
	}

	/// <summary>Holds the back-text texture list in <c>0xA3A6C8</c> and registers it as "f256_backtext".</summary>
	[Original(0x0040141C)]
	public static void RegisterBackTextTextures(INativeMemory memory, IAdvertisementScreenHost host)
	{
		memory.WriteUInt32(BackTextTexturesHeld, BackTextTextures);
		host.RegisterTextureList(BackTextArchiveName, BackTextTextures);
	}

	/// <summary>
	/// The controller's deleting destructor: clears <c>0xA3A6DC</c>, releases the children at +0x2C/+0x30/+0x34,
	/// runs the base destructor and frees the object when bit 0 of the flags is set.
	/// </summary>
	[Original(0x00401438)]
	public static void DeleteController(uint instance, int flags, INativeMemory memory, IAdvertisementScreenHost host)
	{
		memory.WriteUInt32(instance, ControllerVtable);
		memory.WriteUInt32(ControllerInstance, 0);
		NativeObjects.ReleaseChild(instance, 0x2C, memory);
		NativeObjects.ReleaseChild(instance, 0x30, memory);
		NativeObjects.ReleaseChild(instance, 0x34, memory);
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// Creates the single controller (0x38 bytes) under <paramref name="parent"/>, step 3, with <paramref name="value"/>
	/// at +0x28; returns zero when one already exists or the allocation fails.
	/// </summary>
	[Original(0x00401504)]
	public static uint CreateController(uint parent, uint value, INativeMemory memory, IAdvertisementScreenHost host)
	{
		if (memory.ReadUInt32(ControllerInstance) != 0)
			return 0;
		uint instance = host.Allocate(0x38);
		if (instance != 0)
		{
			host.ConstructBase(instance, parent);
			memory.WriteUInt32(instance, ControllerVtable);
			memory.WriteUInt32(instance + 0x20, 3);
			memory.WriteUInt32(instance + 4, memory.ReadUInt32(ControllerTag));
			memory.WriteUInt32(instance + 0x1C, 0);
			memory.WriteUInt32(instance + 0x24, 0);
			memory.WriteUInt32(instance + 0x28, value);
			memory.WriteUInt32(instance + 0x2C, 0);
			memory.WriteUInt32(instance + 0x30, 0);
			memory.WriteUInt32(instance + 0x34, 0);
		}
		memory.WriteUInt32(ControllerInstance, instance);
		return instance;
	}

	/// <summary>
	/// Runs the handler of the current step (+0x1C) from <c>0x9A2D68</c>; then counts the frames spent in the same step
	/// (+0x24, reset on a change) and stores the step as the previous one (+0x20). Returns the count.
	/// </summary>
	[Original(0x004015CC)]
	public static uint StepController(uint instance, INativeMemory memory, IAdvertisementScreenHost host)
	{
		uint step = memory.ReadUInt32(instance + 0x1C);
		host.RunStep(memory.ReadUInt32(ControllerSteps + 4 * step), instance);
		uint current = memory.ReadUInt32(instance + 0x1C);
		uint count = current == memory.ReadUInt32(instance + 0x20) ? memory.ReadUInt32(instance + 0x24) + 1 : 0;
		memory.WriteUInt32(instance + 0x24, count);
		memory.WriteUInt32(instance + 0x20, current);
		return count;
	}

	/// <summary>Step 0 (table <c>0x9A2D68</c>): creates and places the panels for the layout (+0x28), creates the counter, then step 1.</summary>
	[Original(0x004027A0)]
	public static void StepOpen(uint instance, INativeMemory memory, IControllerStepHost host)
	{
		host.CreatePanels(instance);
		PlaceMainPanels(Layout(instance, memory), memory, host);
		host.CreateCounter(instance, 0);
		memory.WriteUInt32(instance + 0x1C, 1);
	}

	/// <summary>
	/// Step 1: once the counter's +0x20 reaches 12 (signed), creates and fills the frame, summary and list windows,
	/// creates the layout's children, places the side panels, then step 2.
	/// </summary>
	[Original(0x004015F8)]
	public static void StepBuild(uint instance, INativeMemory memory, IControllerStepHost host)
	{
		if ((int)memory.ReadUInt32(memory.ReadUInt32(Counter) + 0x20) < CounterReady)
			return;
		host.CreateFrameWindows(instance);
		SlotWindows.Fill(0, Layout(instance, memory), memory, host);
		host.CreateSummaryWindows(instance);
		SlotWindows.Fill(1, Layout(instance, memory), memory, host);
		host.CreateSlotList(instance, Layout(instance, memory));
		SlotWindows.Fill(3, Layout(instance, memory), memory, host);
		CreateLayoutChildren(instance, Layout(instance, memory), memory, host);
		PlaceSidePanels(Layout(instance, memory), memory, host);
		memory.WriteUInt32(instance + 0x1C, 2);
	}

	/// <summary>Step 2: refreshes the summary texts (kind 2) and the list values (kind 4) for the layout.</summary>
	[Original(0x00402710)]
	public static void StepRefresh(uint instance, INativeMemory memory, IControllerStepHost host)
	{
		SlotWindows.Fill(2, Layout(instance, memory), memory, host);
		SlotWindows.Fill(4, Layout(instance, memory), memory, host);
	}

	/// <summary>
	/// Creates the layout's child tasks: layout 0 types 0x1C/0x0B at +0x2C/+0x34, layout 1 types 0x1F/0x20/0x1E at
	/// +0x2C/+0x30/+0x34, layouts 2 and 3 types 0x22/0x21 at +0x2C/+0x34.
	/// </summary>
	[Original(0x00402624)]
	public static void CreateLayoutChildren(uint instance, int layout, INativeMemory memory, IControllerStepHost host)
	{
		switch (layout)
		{
			case 0:
				memory.WriteUInt32(instance + 0x2C, host.CreateChild(instance, 0x1C, 0));
				memory.WriteUInt32(instance + 0x34, host.CreateChild(instance, 0x0B, 0));
				break;
			case 1:
				memory.WriteUInt32(instance + 0x2C, host.CreateChild(instance, 0x1F, 0));
				memory.WriteUInt32(instance + 0x30, host.CreateChild(instance, 0x20, 0));
				memory.WriteUInt32(instance + 0x34, host.CreateChild(instance, 0x1E, 0));
				break;
			case 2 or 3:
				memory.WriteUInt32(instance + 0x2C, host.CreateChild(instance, 0x22, 0));
				memory.WriteUInt32(instance + 0x34, host.CreateChild(instance, 0x21, 0));
				break;
		}
	}

	/// <summary>
	/// Moves the side panels <c>0xA3B1B4</c>/<c>0xA3B1B8</c>: layout 1 both (to <c>0x8F85E4</c>, <c>0x8F85DC</c>),
	/// layout 2 the first (to <c>0x8F85E4</c>), layout 3 the second (to <c>0x8F85EC</c>).
	/// </summary>
	[Original(0x004026B0)]
	public static void PlaceSidePanels(int layout, INativeMemory memory, IControllerStepHost host)
	{
		switch (layout)
		{
			case 1:
				host.MovePanel(memory.ReadUInt32(Panels + 0x14), PanelPositions + 0x2C);
				host.MovePanel(memory.ReadUInt32(Panels + 0x18), PanelPositions + 0x24);
				break;
			case 2:
				host.MovePanel(memory.ReadUInt32(Panels + 0x14), PanelPositions + 0x2C);
				break;
			case 3:
				host.MovePanel(memory.ReadUInt32(Panels + 0x18), PanelPositions + 0x34);
				break;
		}
	}

	/// <summary>Stores the scales 1, 8 and 1.5 at <c>0xA3A6D0..D8</c>.</summary>
	[Original(0x00402730)]
	public static void ResetSecondScales(INativeMemory memory)
	{
		memory.WriteUInt32(SecondScales, 0x3F800000);
		memory.WriteUInt32(SecondScales + 4, 0x41000000);
		memory.WriteUInt32(SecondScales + 8, 0x3FC00000);
	}

	/// <summary>
	/// Moves the main panel for the layout: layout 0 <c>0xA3B1A0</c> to <c>0x8F85B8</c>, layout 1 <c>0xA3B1AC</c> to
	/// <c>0x8F85C0</c>, layouts 2 and 3 <c>0xA3B1AC</c> to <c>0x8F85C8</c>.
	/// </summary>
	[Original(0x00402750)]
	public static void PlaceMainPanels(int layout, INativeMemory memory, IControllerStepHost host)
	{
		switch (layout)
		{
			case 0:
				host.MovePanel(memory.ReadUInt32(Panels), PanelPositions);
				break;
			case 1:
				host.MovePanel(memory.ReadUInt32(Panels + 0x0C), PanelPositions + 0x08);
				break;
			case 2 or 3:
				host.MovePanel(memory.ReadUInt32(Panels + 0x0C), PanelPositions + 0x10);
				break;
		}
	}

	private static int Layout(uint instance, INativeMemory memory) => (int)memory.ReadUInt32(instance + 0x28);

	private static void ReleaseHeldList(uint held, INativeMemory memory, IAdvertisementScreenHost host)
	{
		uint list = memory.ReadUInt32(held);
		if (list == 0)
			return;
		host.ReleaseTextureList(list);
		memory.WriteUInt32(held, 0);
	}

	private static bool BeginDraw(uint instance, int loadedOffset, INativeMemory memory, IAdvertisementScreenHost host)
	{
		if (memory.ReadUInt32(instance + (uint)loadedOffset) == 0)
		{
			if (host.DeferRender(instance) != 0)
				return false;
			host.UseScreenView();
			return true;
		}
		return memory.ReadUInt32(SceneMode) != 1;
	}
}
