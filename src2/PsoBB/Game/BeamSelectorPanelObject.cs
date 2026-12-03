using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the beam selector panel (vtable <c>0x00B35800</c>).</summary>
public interface IBeamSelectorPanelHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (the callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The slot's function address.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0066982C: the panel base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void ConstructPanelBase(uint instance, uint first, uint second);

	/// <summary>0x0066873C: the panel base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyPanelBase(uint instance);

	/// <summary>0x00669A58 (thiscall, two arguments, ret 8): the panel base check that gates the update.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (the word at +0xAC).</param>
	/// <param name="second">The second argument (a word of the global at 0x00A9C4F4).</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CheckPanelCondition(uint instance, uint first, uint second);

	/// <summary>0x00669BD8: the panel base refresh (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RefreshPanelBase(uint instance);

	/// <summary>0x00668638: releases the child window the panel holds at +0xB0 (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseHeldWindow(uint instance);

	/// <summary>0x00717D48: clears bit 3 of the flag word of the active cursor record.</summary>
	void ClearActiveCursorFlag();

	/// <summary>0x00717D68 (cdecl): sets bit 3 of the word at +0x1E of the record at +0x38 of the object at 0x00A98478, when both exist.</summary>
	void RaiseActiveCursorFlag();

	/// <summary>0x007365F4 (thiscall): the cursor slot of a text window.</summary>
	/// <param name="window">The window (<c>ecx</c>).</param>
	/// <returns>The slot.</returns>
	uint GetCursorSlot(uint window);

	/// <summary>0x00791B48 (cdecl): the active text window; zero when none.</summary>
	/// <returns>The window.</returns>
	uint GetActiveWindow();

	/// <summary>0x0078FD68 (thiscall, one argument, ret 4): whether the window passes the check for <paramref name="category"/>.</summary>
	/// <param name="window">The window.</param>
	/// <param name="category">The category.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CheckWindowCategory(uint window, uint category);

	/// <summary>0x0079F500 (cdecl, one argument): reports the cursor slot of a closed window.</summary>
	/// <param name="slot">The slot.</param>
	void ReportClosedSlot(uint slot);

	/// <summary>0x00791748 (cdecl, one argument): selects the interface layer set by a byte argument.</summary>
	/// <param name="layer">The argument.</param>
	void SelectInterfaceLayer(uint layer);

	/// <summary>0x0073EC50 (cdecl, one argument): the window template for <paramref name="kind"/>.</summary>
	/// <param name="kind">The kind.</param>
	/// <returns>The template.</returns>
	uint GetWindowTemplate(uint kind);

	/// <summary>0x007354FC (cdecl, three arguments): creates a text window from a template.</summary>
	/// <param name="template">The template.</param>
	/// <param name="kind">The kind.</param>
	/// <param name="argument">The argument.</param>
	/// <returns>The window, or zero.</returns>
	uint CreateTextWindow(uint template, uint kind, uint argument);

	/// <summary>0x00792FE8 (cdecl, two arguments): the unitxt string <paramref name="index"/> of <paramref name="group"/>.</summary>
	/// <param name="group">The group.</param>
	/// <param name="index">The string index.</param>
	/// <returns>The string's address.</returns>
	uint GetUnitxtString(uint group, uint index);

	/// <summary>0x00735C90 (thiscall on the window, three arguments, ret 0xC): adds an item with a text, a style word and an index.</summary>
	/// <param name="window">The window.</param>
	/// <param name="text">The text's address.</param>
	/// <param name="style">The style word.</param>
	/// <param name="index">The item index.</param>
	void AddWindowItem(uint window, uint text, uint style, uint index);

	/// <summary>0x00735C90 as the update calls it: the text is the 0x40-byte record at <paramref name="text"/> that the update formatted on its stack.</summary>
	/// <param name="window">The window.</param>
	/// <param name="text">The record's bytes.</param>
	/// <param name="style">The style word.</param>
	/// <param name="index">The item index.</param>
	void AddWindowItemFromRecord(uint window, ReadOnlySpan<byte> text, uint style, uint index);

	/// <summary>0x0073608C (thiscall): lays out the text of a window.</summary>
	/// <param name="window">The window.</param>
	void LayoutWindowText(uint window);

	/// <summary>0x00736458 (thiscall): fits a window to its text.</summary>
	/// <param name="window">The window.</param>
	void FitWindow(uint window);

	/// <summary>0x00735708 (cdecl, two arguments): creates a text control from a record of two floats and a row count.</summary>
	/// <param name="extent">The two float dwords, which the original builds on its stack.</param>
	/// <param name="rows">The row count.</param>
	/// <returns>The control, or zero.</returns>
	uint CreateTextControl(ReadOnlySpan<uint> extent, uint rows);

	/// <summary>0x00793168 (cdecl, one argument): a text pointer for <paramref name="size"/> (0x50 here).</summary>
	/// <param name="size">The argument.</param>
	/// <returns>The pointer.</returns>
	uint GetFormatText(uint size);

	/// <summary>0x00857E29 (cdecl, four arguments): formats <paramref name="text"/> and <paramref name="number"/> into the stack record with the wide format string.</summary>
	/// <param name="buffer">The 0x40-byte record the formatted text lands in.</param>
	/// <param name="format">The format string's address.</param>
	/// <param name="text">The text pointer.</param>
	/// <param name="number">The number.</param>
	void FormatWideText(Span<byte> buffer, uint format, uint text, uint number);

	/// <summary>0x0061CDB0: a one-byte nullsub that shows a debug text (cdecl, two arguments).</summary>
	/// <param name="id">The first argument.</param>
	/// <param name="text">The text's address.</param>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x00829CC8 (thiscall): makes a texture list current.</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838 (thiscall): translates the matrix stack head by the vector at <paramref name="vector"/>.</summary>
	/// <param name="vector">The vector's address.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates around the vertical axis.</summary>
	/// <param name="matrix">The matrix argument (zero here).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x0083BD00 (model in <c>ecx</c>, motion in <c>edx</c>, frame pushed, ret 4): draws a model posed by a motion at a frame.</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The frame's float bits.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x004066A8 (thiscall, one argument, ret 4): deletes a model archive through its deleting destructor.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5 (cdecl): allocates <paramref name="size"/> bytes; zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or zero.</returns>
	uint AllocateModelMemory(int size);

	/// <summary>0x005B7A84 (thiscall, five arguments, ret 0x14): constructs the model archive from a descriptor.</summary>
	/// <param name="archive">The archive allocation.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The descriptor's address.</param>
	/// <param name="argument3">The third argument.</param>
	/// <param name="argument4">The fourth argument.</param>
	/// <param name="argument5">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument3, int argument4, int argument5);
}

/// <summary>
/// The beam selector panel (vtable <see cref="Vtable"/>): a text window of three entries that selects the beam display setting, drawn with a posed model of the archive
/// in <see cref="ArchiveGlobal"/>.
/// </summary>
public static class BeamSelectorPanelObject
{
	/// <summary>The vtable of the panel.</summary>
	public const uint Vtable = 0x00B35800;

	/// <summary>The type word stored at +4.</summary>
	public const uint TypeGlobal = 0x009C968C;

	/// <summary>The panel's archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FD68;

	/// <summary>The model list of the archive's entry 0xC, stored by the load.</summary>
	public const uint ModelGlobal = 0x00A8FD6C;

	/// <summary>The archive descriptor of the load.</summary>
	public const uint ArchiveDescriptor = 0x009C967C;

	/// <summary>The table of the three selection results, indexed by the window's cursor slot (read without a range check).</summary>
	public const uint SelectionTable = 0x009C9660;

	/// <summary>The three unitxt string indexes (group 0xA) of the window's items.</summary>
	public const uint ItemTextTable = 0x009C9654;

	/// <summary>The flag that, when non-zero, suppresses creating the numbered window.</summary>
	public const uint NumberedWindowSuppressGlobal = 0x00AAB218;

	/// <summary>The word of this global the panel base check is given.</summary>
	public const uint PanelStateGlobal = 0x00A9C4F4;

	/// <summary>The wide format string of the numbered items.</summary>
	public const uint NumberedFormat = 0x00939EE0;

	/// <summary>The debug text 0x66E158 shows.</summary>
	public const uint DebugText = 0x00939EF0;

	/// <summary>The float step the update adds to the frame at +0xCC.</summary>
	public const uint FrameStepGlobal = 0x00939EB0;

	/// <summary>The float step the update adds to the value at +0xC8.</summary>
	public const uint TurnStepGlobal = 0x00939EB4;

	/// <summary>The two-entry table (0.0 and 4294967296.0) that turns a signed count into an unsigned one.</summary>
	public const uint UnsignedBiasTable = 0x00939EA0;

	/// <summary>
	/// The <c>0x0066DA28</c> choice read (thiscall, one ignored argument, ret 4): when the held window (+0xB0) has flag 2, or the active window is the held one in state 1 and
	/// passes category 0xF, stores the table value of its cursor slot at +0xC0 and returns 1; otherwise 0. The slot indexes the table without a range check.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0066DA28)]
	public static uint ReadChoice(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint window = memory.ReadUInt32(instance + 0xB0);
		if (window != 0)
		{
			if ((memory.ReadUInt16(window + 0x84) & 2) != 0)
			{
				StoreChoice(instance, window, memory, host);
				return 1;
			}
		}
		if (window == 0)
			return 0;
		if (host.GetActiveWindow() == 0)
			return 0;
		window = memory.ReadUInt32(instance + 0xB0);
		if (unchecked((short)memory.ReadUInt16(window + 0x86)) != 1)
			return 0;
		if (host.CheckWindowCategory(host.GetActiveWindow(), 0xF) == 0)
			return 0;
		StoreChoice(instance, memory.ReadUInt32(instance + 0xB0), memory, host);
		return 1;
	}

	/// <summary>
	/// The <c>0x0066DAB4</c> window creation (thiscall, one argument, ret 4): unless the panel already holds a window, creates a text window of three items (group 0xA, styles 0xE),
	/// lays it out, raises flags 0x10 and 0x200, stores the low word of <paramref name="argument"/> at +0xB8 and selects interface layer 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066DAB4)]
	public static void CreateWindow(uint instance, uint argument, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0xB0) != 0)
			return;
		uint template = host.GetWindowTemplate(0x34);
		memory.WriteUInt32(instance + 0xB0, host.CreateTextWindow(template, 3, argument));
		for (uint index = 0; index < 3; index++)
		{
			uint text = host.GetUnitxtString(0xA, memory.ReadUInt32(ItemTextTable + index * 4));
			host.AddWindowItem(memory.ReadUInt32(instance + 0xB0), text, 0xE, index);
		}
		host.LayoutWindowText(memory.ReadUInt32(instance + 0xB0));
		host.FitWindow(memory.ReadUInt32(instance + 0xB0));
		uint window = memory.ReadUInt32(instance + 0xB0);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x10));
		window = memory.ReadUInt32(instance + 0xB0);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x200));
		host.RaiseActiveCursorFlag();
		memory.WriteUInt16(instance + 0xB8, (ushort)argument);
		host.SelectInterfaceLayer(0);
	}

	/// <summary>The <c>0x0066DB7C</c> release: releases the held window, then clears the active cursor flag.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066DB7C)]
	public static void ReleaseWindow(uint instance, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ReleaseHeldWindow(instance);
		host.ClearActiveCursorFlag();
	}

	/// <summary>The <c>0x0066DD28</c> deleting destructor (thiscall, one argument, ret 4): destroys the panel and frees it when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066DD28)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x0066DD4C</c> destructor: stores the vtable, then runs the panel base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066DD4C)]
	public static void Destroy(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyPanelBase(instance);
	}

	/// <summary>
	/// The <c>0x0066DD9C</c> constructor (thiscall, two arguments, ret 8): builds the panel base, stores the vtable and type, clears the window and counters, takes the entry count
	/// of the archive's second table into +0xDC, clamps the word at +0x88 to 0 or 1 and stores the opposite flag at +0xD0 (1 when it is 0 or not 1).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first base argument.</param>
	/// <param name="second">The second base argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066DD9C)]
	public static uint Construct(uint instance, uint first, uint second, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPanelBase(instance, first, second);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobal));
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0xCC, 0);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 0xD4, 0);
		memory.WriteUInt32(instance + 0xD8, 0);
		uint table = memory.ReadUInt32(archive + 0x430);
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(table + 4));
		memory.WriteUInt32(instance + 0xE0, 0);
		ClampSelection(instance, memory);
		return instance;
	}

	/// <summary>
	/// The <c>0x0066DE54</c> update (thiscall): steps the frames at +0xCC (wrapping to 0 past the table's entry count minus one) and +0xC8, asks the base check
	/// and, while it passes, creates the numbered window when none exists, then closes it on its flags (flag 4 raises +0xBC and runs the virtual at +0x30; flag 2 or the
	/// active window in state 1 reports the cursor slot and releases the window) or, when the check fails or the virtual at +0x38 refuses, runs the virtual at +0x30 and clears the cursor flag.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066DE54)]
	public static void Update(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double frame = (double)ReadSingle(memory, FrameStepGlobal) + ReadSingle(memory, instance + 0xCC);
		uint table = memory.ReadUInt32(instance + 0xDC);
		memory.WriteUInt32(instance + 0xCC, BitConverter.SingleToUInt32Bits((float)frame));
		uint last = unchecked(memory.ReadUInt32(table + 4) - 1);
		double limit = (double)unchecked((int)last) + ReadSingle(memory, UnsignedBiasTable + (last >> 31) * 4);
		if (!(limit >= frame))
			memory.WriteUInt32(instance + 0xCC, 0);
		float turn = (float)((double)ReadSingle(memory, TurnStepGlobal) + ReadSingle(memory, instance + 0xC8));
		uint state = memory.ReadUInt16(PanelStateGlobal);
		memory.WriteUInt32(instance + 0xC8, BitConverter.SingleToUInt32Bits(turn));
		bool passed = host.CheckPanelCondition(instance, memory.ReadUInt32(instance + 0xAC), state) != 0;
		if (!passed)
			memory.WriteUInt32(instance + 0xBC, 0);
		else if (host.CallVirtual(instance, ReadSlot(memory, instance, 0x38), []) != 0)
		{
			UpdateShown(instance, memory, host);
			return;
		}
		if (memory.ReadUInt32(instance + 0xB0) != 0)
		{
			host.CallVirtual(instance, ReadSlot(memory, instance, 0x30), []);
			host.ClearActiveCursorFlag();
		}
	}

	/// <summary>
	/// The <c>0x0066E0DC</c> draw (thiscall): when the flag at +0xD0 is set and the virtual at +0x24 (arguments 0x43C80000 and 0x41A00000) accepts, draws the archive's model at the
	/// position (+0x38) turned by the angle at +0x60, posed by the motion at the frame +0xCC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E0DC)]
	public static void Draw(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0xD0) == 0)
			return;
		if (host.CallVirtual(instance, ReadSlot(memory, instance, 0x24), [0x43C80000, 0x41A00000]) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(ModelGlobal));
		host.PushMatrix();
		host.TranslateMatrix(unchecked(instance + 0x38));
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DisableRenderState();
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint frame = memory.ReadUInt32(instance + 0xCC);
		uint model = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8);
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		host.DrawPosedModel(model, motion, frame);
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0066E158</c> refresh (thiscall): runs the panel base refresh, clamps the word at +0x88 to 0 or 1, stores the opposite flag at +0xD0 and shows the debug text
	/// 0x00130021.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E158)]
	public static void Refresh(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RefreshPanelBase(instance);
		ClampSelection(instance, memory);
		host.ShowDebugText(0x130021, DebugText);
	}

	/// <summary>The <c>0x0066E1C4</c> archive release: deletes the archive in <see cref="ArchiveGlobal"/> (flags 1) when there is one and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E1C4)]
	public static void ReleaseArchive(INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The <c>0x0066E1E0</c> archive load: constructs the archive (0x440 bytes, descriptor <see cref="ArchiveDescriptor"/>) into <see cref="ArchiveGlobal"/> and stores the dword at +0xC of the
	/// record at +0x42C into <see cref="ModelGlobal"/>. When the allocation fails the original still reads the record through a null archive, which this reproduces.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E1E0)]
	public static void LoadArchive(INativeMemory memory, IBeamSelectorPanelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateModelMemory(0x440);
		if (archive != 0)
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(ModelGlobal, memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0xC));
	}

	private static void StoreChoice(uint instance, uint window, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		uint slot = host.GetCursorSlot(window);
		memory.WriteUInt32(instance + 0xC0, memory.ReadUInt32(SelectionTable + slot * 4));
	}

	private static void ClampSelection(uint instance, INativeMemory memory)
	{
		int value = unchecked((int)memory.ReadUInt32(instance + 0x88));
		value = value > 0 ? value : 0;
		value = value < 1 ? value : 1;
		memory.WriteUInt32(instance + 0x88, unchecked((uint)value));
		memory.WriteUInt32(instance + 0xD0, value == 0 ? 1u : value == 1 ? 0u : 1u);
	}

	private static void UpdateShown(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		uint window = memory.ReadUInt32(instance + 0xB0);
		if (window == 0 && memory.ReadUInt32(NumberedWindowSuppressGlobal) == 0)
		{
			CreateNumberedWindow(instance, memory, host);
			window = memory.ReadUInt32(instance + 0xB0);
		}
		if (window == 0)
			return;
		ushort flags = memory.ReadUInt16(window + 0x84);
		if ((flags & 4) != 0)
		{
			uint slot0x30 = ReadSlot(memory, instance, 0x30);
			memory.WriteUInt32(instance + 0xBC, 1);
			host.CallVirtual(instance, slot0x30, []);
			return;
		}
		if ((flags & 2) == 0)
		{
			if (host.GetActiveWindow() == 0)
				return;
			if (unchecked((short)memory.ReadUInt16(memory.ReadUInt32(instance + 0xB0) + 0x86)) != 1)
				return;
			if (host.CheckWindowCategory(host.GetActiveWindow(), 0xF) == 0)
				return;
			window = memory.ReadUInt32(instance + 0xB0);
		}
		uint slot = host.GetCursorSlot(window);
		uint held = memory.ReadUInt32(instance + 0xB0);
		if (held != 0)
		{
			memory.WriteUInt16(held + 8, (ushort)(memory.ReadUInt16(held + 8) | 1));
			memory.WriteUInt32(instance + 0xB0, 0);
			host.ClearActiveCursorFlag();
		}
		host.ReportClosedSlot(slot);
	}

	private static void CreateNumberedWindow(uint instance, INativeMemory memory, IBeamSelectorPanelHost host)
	{
		memory.WriteUInt32(instance + 0xB0, host.CreateTextControl([0x43E10000, 0x42C80000], 0xF));
		Span<byte> record = stackalloc byte[0x40];
		for (uint index = 0; index < 0xF; index++)
		{
			record.Clear();
			uint text = host.GetFormatText(0x50);
			host.FormatWideText(record, NumberedFormat, text, index + 1);
			host.AddWindowItemFromRecord(memory.ReadUInt32(instance + 0xB0), record, 7, index);
		}
		host.LayoutWindowText(memory.ReadUInt32(instance + 0xB0));
		host.FitWindow(memory.ReadUInt32(instance + 0xB0));
		uint window = memory.ReadUInt32(instance + 0xB0);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x10));
		host.RaiseActiveCursorFlag();
		host.SelectInterfaceLayer(0);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);
}
