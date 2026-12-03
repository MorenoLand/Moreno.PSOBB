using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the rule-flag helpers (<see cref="MenuRuleFlags"/>) and of the four selector panel classes
/// (<see cref="MenuRulePanels"/>, vtables <c>0x00B301E0</c>, <c>0x00B30240</c>, <c>0x00B302A0</c> and <c>0x00B30300</c>) that build text
/// windows, scroll a model and draw it.
/// </summary>
public interface IMenuRulePanelHost : INativeObjectHost
{
	/// <summary>0x006BB254: reads quest flag <paramref name="flag"/> (cdecl, one argument).</summary>
	uint ReadQuestFlag(uint flag);

	/// <summary>0x00694CC8: whether the game mode (0x007A61A4) is 0xB (cdecl); the rule-flag functions call it and ignore the answer.</summary>
	uint IsGameModeEleven();

	/// <summary>0x006DC358: the build mode (cdecl); a constant 0 in the shipped image.</summary>
	uint GetBuildMode();

	/// <summary>0x006BB100: reports a rule change to the quest layer (cdecl, one argument).</summary>
	void NotifyRuleChange(uint rule);

	/// <summary>0x0080C2DC: the primary variant identifier for a room index, or 0xFFFFFFFF (cdecl, one argument).</summary>
	uint GetVariantIdentifier(uint index);

	/// <summary>0x00807DC8: whether the variant identifier maps to category 11 in the table at 0x0097F040 (cdecl, one argument).</summary>
	uint IsVariantCategoryEleven(uint identifier);

	/// <summary>0x00668638: releases the child window the panel holds at +0xB0 (thiscall).</summary>
	void ReleaseHeldWindow(uint instance);

	/// <summary>0x00717D48: clears bit 3 of the flag word of the active cursor record.</summary>
	void ClearActiveCursorFlag();

	/// <summary>0x007365F4: the cursor slot of a text window (thiscall).</summary>
	uint GetCursorSlot(uint window);

	/// <summary>0x00791B48: the active text window (cdecl); zero when none.</summary>
	uint GetActiveWindow();

	/// <summary>0x0078FD68: whether the window passes the check for <paramref name="category"/> (thiscall, one argument, ret 4).</summary>
	uint CheckWindowCategory(uint window, uint category);

	/// <summary>0x0078B1C4: the multiplayer session kind (cdecl); 1 is a local session, 2 an online one.</summary>
	uint GetSessionKind();

	/// <summary>0x00669508: refreshes the panel base (thiscall); returns its verdict.</summary>
	uint RefreshPanelBase(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0066982C: the first panel base constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructPanelBase(uint instance, uint parent, uint argument);

	/// <summary>0x00668AD8: the second panel base constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructPickerBase(uint instance, uint parent, uint argument);

	/// <summary>0x006698E0: the first panel base update (thiscall).</summary>
	void UpdatePanelBase(uint instance);

	/// <summary>0x00669048: the second panel base update (thiscall).</summary>
	void UpdatePickerBase(uint instance);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, int index);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x0073EC50: the window template for <paramref name="kind"/> (cdecl, one argument).</summary>
	uint GetWindowTemplate(uint kind);

	/// <summary>0x007354FC: creates a text window from a template (cdecl, three arguments).</summary>
	uint CreateTextWindow(uint template, uint kind, uint argument);

	/// <summary>0x00792FE8: the unitxt string <paramref name="index"/> of <paramref name="group"/> (cdecl, two arguments).</summary>
	uint GetUnitxtString(uint group, uint index);

	/// <summary>0x00735DB8: sets a window's text (thiscall on the window, four arguments, ret 0x10).</summary>
	void SetWindowText(uint window, uint text, uint group, uint first, uint second);

	/// <summary>0x0073608C: lays out the text of a window (thiscall).</summary>
	void LayoutWindowText(uint window);

	/// <summary>0x00736458: fits a window to its text (thiscall).</summary>
	void FitWindow(uint window);

	/// <summary>0x00791748: selects the cursor mode (cdecl, one argument).</summary>
	void SelectCursorMode(uint mode);

	/// <summary>0x0068CD34: the player record slot of a player object (thiscall).</summary>
	uint FindPlayerRecord(uint player);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> (cdecl, four arguments; the last three are zero here).</summary>
	void PlaySound(uint sound, uint first, uint second, uint third);

	/// <summary>0x0061CDB0: a one-byte nullsub that shows a debug text (cdecl, two arguments).</summary>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x0061CDB0: the same nullsub called with a third argument, a text to insert (cdecl, three arguments).</summary>
	void ShowDebugTextWith(uint id, uint format, uint argument);
}

/// <summary>
/// The rule flag words: <c>0x00A8F4FC</c> is the active rule flag set and <c>0x00A8F500</c> the variant mask, both rebuilt from the session
/// mode at <c>0x00AAFDB8</c> and the quest flags.
/// </summary>
public static class MenuRuleFlags
{
	/// <summary>The rule flag set.</summary>
	public const uint RuleFlagsGlobal = 0x00A8F4FC;

	/// <summary>The variant mask.</summary>
	public const uint VariantMaskGlobal = 0x00A8F500;

	/// <summary>The session mode (0, 1 or 2).</summary>
	public const uint SessionModeGlobal = 0x00AAFDB8;

	/// <summary>The global that, when non-zero, unlocks every rule.</summary>
	public const uint UnlockAllGlobal = 0x00A9CD68;

	/// <summary>The table of variant bit indexes by room index (47 dwords).</summary>
	public const uint VariantTable = 0x00936160;

	/// <summary>
	/// 0x0064A424: rebuilds the rule flag set from the session mode and the quest flags, for the rule <paramref name="mode"/> (0, 1 or 2 in an
	/// online session). Also entered at 0x0064A428 with the argument already in eax.
	/// </summary>
	/// <param name="mode">The rule mode.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A424)]
	public static void ApplyModeFlags(uint mode, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint value = memory.ReadUInt32(VariantMaskGlobal);
		uint session = memory.ReadUInt32(SessionModeGlobal);
		if (session == 0)
		{
			memory.WriteUInt32(RuleFlagsGlobal, value | 0xA5);
			host.IsGameModeEleven();
			if (IsRuleUnlocked(0x1F9, memory, host) != 0)
				memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 4);
			if (IsRuleUnlocked(0x201, memory, host) != 0)
				memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 0x20);
			uint flags = memory.ReadUInt32(RuleFlagsGlobal);
			if (IsRuleUnlocked(0x207, memory, host) != 0)
				flags = memory.ReadUInt32(RuleFlagsGlobal) | 0x80;
			memory.WriteUInt32(RuleFlagsGlobal, flags & 0xFFFE03FF);
			return;
		}
		if (session == 1)
		{
			value |= 0x215;
			if (mode == 0)
			{
				memory.WriteUInt32(RuleFlagsGlobal, value);
				ApplyOnlineRuleFlags(memory, host);
				value = memory.ReadUInt32(RuleFlagsGlobal);
			}
			else if (mode == 1)
			{
				value |= 1;
				memory.WriteUInt32(RuleFlagsGlobal, value);
				host.IsGameModeEleven();
				value = IsRuleUnlocked(0x21B, memory, host) != 0 ? memory.ReadUInt32(RuleFlagsGlobal) | 4 : memory.ReadUInt32(RuleFlagsGlobal);
				value &= 0xFFFE780F;
			}
			else if (mode == 2)
			{
				memory.WriteUInt32(RuleFlagsGlobal, value);
				host.IsGameModeEleven();
				if (IsRuleUnlocked(0x225, memory, host) != 0)
					memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 0x10);
				value = IsRuleUnlocked(0x22F, memory, host) != 0 ? memory.ReadUInt32(RuleFlagsGlobal) | 0x200 : memory.ReadUInt32(RuleFlagsGlobal);
				value &= 0xFFFE7FF0;
			}
			memory.WriteUInt32(RuleFlagsGlobal, value & 0xFFFF87FF);
			return;
		}
		if (session != 2)
		{
			memory.WriteUInt32(RuleFlagsGlobal, value);
			return;
		}
		memory.WriteUInt32(RuleFlagsGlobal, value | 1);
		if (host.GetBuildMode() != 1)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 0x3E);
		if (host.ReadQuestFlag(0x2BD) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 2);
		if (host.ReadQuestFlag(0x2BE) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 4);
		if (host.ReadQuestFlag(0x2BF) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 8);
		if (host.ReadQuestFlag(0x2C0) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 0x10);
		// The original also tests bits 6 and 7 and clears them when clear, which changes nothing.
		uint result = memory.ReadUInt32(RuleFlagsGlobal);
		if (host.ReadQuestFlag(0x2C1) != 0)
			result = memory.ReadUInt32(RuleFlagsGlobal) | 0x20;
		memory.WriteUInt32(RuleFlagsGlobal, result & 0xFFFFFCFF);
	}

	/// <summary>
	/// 0x0064A650: whether rule <paramref name="rule"/> is unlocked; 1 when <see cref="UnlockAllGlobal"/> is set, else the quest flag. The rule
	/// arrives in eax.
	/// </summary>
	/// <param name="rule">The quest flag number.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A650)]
	public static uint IsRuleUnlocked(uint rule, INativeMemory memory, IMenuRulePanelHost host) =>
		memory.ReadUInt32(UnlockAllGlobal) == 0 ? host.ReadQuestFlag(rule) : 1;

	/// <summary>0x0064A668: sets bit 0 of the rule flags, then bits 2, 4 and 9 for the unlocked rules 0x21B, 0x225 and 0x22F.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A668)]
	public static void ApplyOnlineRuleFlags(INativeMemory memory, IMenuRulePanelHost host)
	{
		memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 1);
		host.IsGameModeEleven();
		if (IsRuleUnlocked(0x21B, memory, host) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 4);
		if (IsRuleUnlocked(0x225, memory, host) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 0x10);
		if (IsRuleUnlocked(0x22F, memory, host) != 0)
			memory.WriteUInt32(RuleFlagsGlobal, memory.ReadUInt32(RuleFlagsGlobal) | 0x200);
	}

	/// <summary>
	/// 0x0064AAB0: the variant bit index of room <paramref name="index"/>, or 0xFFFFFFFF when its variant is in category 11. The original copies
	/// the 47-entry table to its stack, so an index of 47 or more reads stack memory it cannot reproduce; this reads the table.
	/// </summary>
	/// <param name="index">The room index, in eax.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AAB0)]
	public static uint GetVariantBitIndex(uint index, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint result = 0xFFFFFFFF;
		uint variant = host.GetVariantIdentifier(index);
		if (host.IsVariantCategoryEleven(variant) == 0)
			result = memory.ReadUInt32(VariantTable + index * 4);
		return result;
	}

	/// <summary>0x0064AA88: clears the variant mask bit of room <paramref name="index"/> when it has one (cdecl).</summary>
	/// <param name="index">The room index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AA88)]
	public static void ClearVariantBit(uint index, INativeMemory memory, IMenuRulePanelHost host)
	{
		int bit = unchecked((int)GetVariantBitIndex(index, memory, host));
		if (bit >= 0)
			memory.WriteUInt32(VariantMaskGlobal, memory.ReadUInt32(VariantMaskGlobal) & ~(1u << bit));
	}

	/// <summary>0x0064AB74: sets the variant mask bit of room <paramref name="index"/> (in eax) when it has one.</summary>
	/// <param name="index">The room index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AB74)]
	public static void SetVariantBit(uint index, INativeMemory memory, IMenuRulePanelHost host)
	{
		int bit = unchecked((int)GetVariantBitIndex(index, memory, host));
		if (bit >= 0)
			memory.WriteUInt32(VariantMaskGlobal, memory.ReadUInt32(VariantMaskGlobal) | (1u << bit));
	}

	/// <summary>0x0064AB70: loads its stack argument into eax and falls into <see cref="SetVariantBit"/> (cdecl).</summary>
	/// <param name="index">The room index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AB70)]
	public static void SetVariantBitFromStack(uint index, INativeMemory memory, IMenuRulePanelHost host) => SetVariantBit(index, memory, host);

	/// <summary>0x0064AB00: clears the variant mask.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0064AB00)]
	public static void ClearVariantMask(INativeMemory memory) => memory.WriteUInt32(VariantMaskGlobal, 0);

	/// <summary>
	/// 0x0064AB0C: marks room <paramref name="index"/> in the variant mask according to the session mode: always in modes 0 and 2 (mode 0 also
	/// reports rule 0x30 for room 8), in mode 1 for every room but 5 to 9 and 12 to 15, and never in other modes (cdecl).
	/// </summary>
	/// <param name="index">The room index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AB0C)]
	public static void SetVariantBitForMode(uint index, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint session = memory.ReadUInt32(SessionModeGlobal);
		if (session == 0)
		{
			SetVariantBit(index, memory, host);
			if (index == 8)
				host.NotifyRuleChange(0x30);
			return;
		}
		if (session == 1)
		{
			// The original jumps through the table at 0x00936208; entries 10 and 11 reach the call, the rest of 5 to 15 return.
			uint offset = unchecked(index - 5);
			if (offset > 10 || index == 10 || index == 11)
				SetVariantBit(index, memory, host);
			return;
		}
		if (session == 2)
			SetVariantBit(index, memory, host);
	}
}

/// <summary>
/// The four selector panel classes (vtables <c>0x00B301E0</c>, <c>0x00B30240</c>, <c>0x00B302A0</c>, <c>0x00B30300</c>): each scrolls a model
/// by the float at +0xC8 or +0x100, draws it posed by an archive motion and, for some, owns text windows at +0xB0 or +0xF0.
/// </summary>
public static class MenuRulePanels
{
	/// <summary>The vtable of the first class.</summary>
	public const uint FirstVtable = 0x00B301E0;

	/// <summary>The vtable of the second class.</summary>
	public const uint SecondVtable = 0x00B30240;

	/// <summary>The vtable of the third class.</summary>
	public const uint ThirdVtable = 0x00B302A0;

	/// <summary>The vtable of the fourth class.</summary>
	public const uint FourthVtable = 0x00B30300;

	/// <summary>The global holding the parent task the panels are built under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the UI archive the first three classes draw from.</summary>
	public const uint InterfaceGlobal = 0x00A8F434;

	/// <summary>The global holding the texture list the first three classes draw with.</summary>
	public const uint TextureListGlobal = 0x00A8F430;

	/// <summary>The global holding the archive of the fourth class.</summary>
	public const uint ArchiveGlobal = 0x00A8F514;

	/// <summary>The global holding the stored cursor mode of the player word.</summary>
	public const uint PlayerWordGlobal = 0x00AAE6D4;

	private const uint ScrollStepGlobal = 0x009363F4;
	private const uint LabelTable = 0x009364B0;
	private const uint SlotTextTable = 0x009363D0;
	private const uint DebugPointerTable = 0x009C72D0;
	private const uint GateSlot = 0x24;
	private const uint WideLimit = 0x43C80000;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	/// <summary>
	/// The scroll wrap the steps share: adds 4.0 to the float at <paramref name="address"/>, then subtracts the motion's last frame (its count at
	/// +4, minus one, as an unsigned value) unless that exceeds the sum; the double sum is stored as a single.
	/// </summary>
	private static void WrapScroll(INativeMemory memory, uint address, uint motionCount, uint correctionTable)
	{
		double scroll = (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(ScrollStepGlobal)) + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
		int last = unchecked((int)motionCount - 1);
		double limit = (double)last + BitConverter.UInt32BitsToSingle(memory.ReadUInt32(correctionTable + (uint)(last < 0 ? 4 : 0)));
		float result = (float)(limit > scroll ? scroll : scroll - limit);
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(result));
	}

	private static uint InterfaceMotionCount(INativeMemory memory)
	{
		uint archive = Read(memory, InterfaceGlobal);
		return Read(memory, Read(memory, Read(memory, archive + 0x430) + 0x3C) + 4);
	}

	private static uint Gate(uint instance, uint secondArgument, INativeMemory memory, IMenuRulePanelHost host)
	{
		Span<uint> arguments = [WideLimit, secondArgument];
		return host.CallVirtual(instance, Read(memory, Read(memory, instance) + GateSlot), arguments);
	}

	private static void OrWindowFlags(uint window, ushort bits, INativeMemory memory) =>
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | bits));

	/// <summary>0x0064A6D0: releases the held window and clears the cursor flag when the panel holds a window at +0xB0.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A6D0)]
	public static void ReleaseWindow(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Read(memory, instance + 0xB0) == 0)
			return;
		host.ReleaseHeldWindow(instance);
		host.ClearActiveCursorFlag();
	}

	/// <summary>
	/// 0x0064A6E8: copies the table value of the held window's cursor slot into +0xC0 and returns 1, or returns 0; the window must be flagged
	/// (word +0x84 bit 1) or be the active window of kind 1 that passes check 0xF. The slot list and table depend on the session mode.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A6E8)]
	public static uint SelectCursorValue(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint session = Read(memory, MenuRuleFlags.SessionModeGlobal);
		uint slotBase = session == 0 ? 0xCCu : 0x110u;
		uint table = session == 0 ? 0x00936260u : session == 1 ? 0x009362A0u : 0x00936404u;
		uint window = Read(memory, instance + 0xB0);
		if (window != 0 && (memory.ReadUInt16(window + 0x84) & 2) != 0)
			return StoreCursorValue(instance, window, slotBase, table, memory, host);
		if (window == 0 || host.GetActiveWindow() == 0)
			return 0;
		window = Read(memory, instance + 0xB0);
		if ((short)memory.ReadUInt16(window + 0x86) != 1)
			return 0;
		if (host.CheckWindowCategory(host.GetActiveWindow(), 0xF) == 0)
			return 0;
		return StoreCursorValue(instance, Read(memory, instance + 0xB0), slotBase, table, memory, host);
	}

	private static uint StoreCursorValue(uint instance, uint window, uint slotBase, uint table, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint slot = host.GetCursorSlot(window);
		uint index = Read(memory, instance + slotBase + slot * 4);
		memory.WriteUInt32(instance + 0xC0, Read(memory, index * 4 + table));
		return 1;
	}

	/// <summary>0x0064A8B0: calls virtual slot 0x3C of the object and returns its result (thiscall, one ignored argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A8B0)]
	public static uint CallSlotThreeC(uint instance, INativeMemory memory, IMenuRulePanelHost host) =>
		host.CallVirtual(instance, Read(memory, Read(memory, instance) + 0x3C), []);

	/// <summary>0x0064A8B8: returns 0 in a local session while 0x00A95624 is zero, else the panel base refresh.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A8B8)]
	public static uint RefreshUnlessLocal(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (host.GetSessionKind() == 1 && Read(memory, 0x00A95624) == 0)
			return 0;
		return host.RefreshPanelBase(instance);
	}

	/// <summary>
	/// 0x0064A8DC: allocates and constructs a first-class panel (0x158 bytes) under <see cref="ParentGlobal"/>; zero on failure. A factory no
	/// function table lists, with its constructor inlined: it clears the +0xCC..+0x150 slots and stores the selector at +0x88 clamped to 0..2 at +0x154.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064A8DC)]
	public static uint CreateFirst(uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint instance = host.Allocate(0x158);
		if (instance == 0)
			return 0;
		host.ConstructPanelBase(instance, Read(memory, ParentGlobal), argument);
		int selector = unchecked((int)Read(memory, instance + 0x88));
		memory.WriteUInt32(instance, FirstVtable);
		memory.WriteUInt32(instance + 0xAC, 0x41C80000);
		memory.WriteUInt32(instance + 4, Read(memory, 0x009C730C));
		memory.WriteUInt32(instance + 0xC8, 0);
		for (uint offset = 0xCC; offset <= 0x150; offset += 4)
			memory.WriteUInt32(instance + offset, 0);
		memory.WriteUInt32(instance + 0xC4, 0);
		if (selector <= 0)
			selector = 0;
		if (selector >= 2)
			selector = 2;
		memory.WriteUInt32(instance + 0x154, (uint)selector);
		return instance;
	}

	/// <summary>0x0064AB90: wraps the scroll at +0xC8 against the UI archive's motion length, then runs the first panel base update.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AB90)]
	public static void StepFirst(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		WrapScroll(memory, instance + 0xC8, InterfaceMotionCount(memory), 0x009363A0);
		host.UpdatePanelBase(instance);
	}

	/// <summary>0x0064ABE8: draws the first class: gate (vtable +0x24), then its model posed by the motion at the scroll frame.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064ABE8)]
	public static void DrawFirst(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Gate(instance, 0x420C0000, memory, host) == 0)
			return;
		host.BindTextures(Read(memory, TextureListGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, Read(memory, instance + 0x60));
		host.DrawModel(Read(memory, Read(memory, Read(memory, InterfaceGlobal) + 0x42C) + 0xC8));
		host.DisableRenderState();
		uint archive = Read(memory, InterfaceGlobal);
		uint models = Read(memory, archive + 0x42C);
		uint motions = Read(memory, archive + 0x430);
		host.DrawPosedModel(Read(memory, models + 8), Read(memory, motions + 0x2C), Read(memory, instance + 0xC8));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// 0x0064AC70: stores the selector at +0x88 clamped to 0..2 at +0x154 and shows the debug text for that selector (cdecl-style nullsub with
	/// id 0x130021 and the label from the table at 0x009364B0).
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AC70)]
	public static void ShowSelectorDebugText(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		int selector = unchecked((int)Read(memory, instance + 0x88));
		if (selector <= 0)
			selector = 0;
		if (selector >= 2)
			selector = 2;
		memory.WriteUInt32(instance + 0x154, (uint)selector);
		uint[] labels = [LabelTable, 0x009364C4, 0x009364D4];
		host.ShowDebugTextWith(0x130021, 0x0091EB38, labels[selector]);
	}

	/// <summary>
	/// 0x0064ACC0: builds the first class's text window at +0xB0 (once), fills it with unitxt string 0x2F of group 0xA, marks it and selects cursor
	/// mode 0 (thiscall, one argument, ret 4); the low word of the argument goes to +0xB8.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="argument">The window argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064ACC0)]
	public static void CreateFirstWindow(uint instance, uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Read(memory, instance + 0xB0) != 0)
			return;
		uint template = host.GetWindowTemplate(0x35);
		memory.WriteUInt32(instance + 0xB0, host.CreateTextWindow(template, 1, argument));
		uint text = host.GetUnitxtString(0xA, 0x2F);
		host.SetWindowText(Read(memory, instance + 0xB0), text, 0xA, 0, 0xFFFFFFFF);
		OrWindowFlags(Read(memory, instance + 0xB0), 0x10, memory);
		OrWindowFlags(Read(memory, instance + 0xB0), 0x40, memory);
		host.LayoutWindowText(Read(memory, instance + 0xB0));
		host.FitWindow(Read(memory, instance + 0xB0));
		memory.WriteUInt16(instance + 0xB8, (ushort)argument);
		host.SelectCursorMode(0);
	}

	/// <summary>0x0064AD68: allocates and constructs a second-class panel (0xCC bytes) under <see cref="ParentGlobal"/>; zero on failure.</summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AD68)]
	public static uint CreateSecond(uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint instance = host.Allocate(0xCC);
		if (instance == 0)
			return 0;
		return ConstructSecond(instance, Read(memory, ParentGlobal), argument, memory, host);
	}

	/// <summary>0x0064ADE4: the second class's constructor (thiscall, two arguments, ret 8): panel base, vtable, +0xAC = 23.0, scroll 0, +0xC0 = 15.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x0064ADE4)]
	public static uint ConstructSecond(uint instance, uint parent, uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		host.ConstructPanelBase(instance, parent, argument);
		memory.WriteUInt32(instance, SecondVtable);
		memory.WriteUInt32(instance + 4, Read(memory, 0x009C7310));
		memory.WriteUInt32(instance + 0xAC, 0x41B80000);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 0xC0, 0xF);
		return instance;
	}

	/// <summary>0x0064AE2C: when the game mode is 0xB, wraps the scroll at +0xC8 against the UI archive's motion length and runs the first panel base update.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AE2C)]
	public static void StepSecond(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (host.IsGameModeEleven() == 0)
			return;
		WrapScroll(memory, instance + 0xC8, InterfaceMotionCount(memory), 0x00936398);
		host.UpdatePanelBase(instance);
	}

	/// <summary>0x0064AE94: draws the second class (<see cref="DrawSecond"/>) when the game mode is 0xB.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AE94)]
	public static void DrawSecondInModeEleven(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (host.IsGameModeEleven() != 0)
			DrawSecond(instance, memory, host);
	}

	/// <summary>0x0064AEAC: draws the second class: gate (vtable +0x24), then the UI archive's second model posed by its motion at the scroll frame.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AEAC)]
	public static void DrawSecond(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Gate(instance, 0x42000000, memory, host) == 0)
			return;
		host.BindTextures(Read(memory, TextureListGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, Read(memory, instance + 0x60));
		host.DisableRenderState();
		uint archive = Read(memory, InterfaceGlobal);
		uint models = Read(memory, archive + 0x42C);
		uint motions = Read(memory, archive + 0x430);
		host.DrawPosedModel(Read(memory, models + 0x18), Read(memory, motions + 0x34), Read(memory, instance + 0xC8));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>0x0064AF1C: a second entry that runs <see cref="DrawSecond"/> unchanged.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AF1C)]
	public static void DrawSecondAlias(uint instance, INativeMemory memory, IMenuRulePanelHost host) => DrawSecond(instance, memory, host);

	/// <summary>
	/// 0x0064AF24: plays sound 6 and sets the word at 0x00AAE6D4 to 1 (stdcall, one argument) unless the player object has a record without bit 1
	/// in +0xA8 and a pointer at +0x45C. Returns 1 when it played and 0 when it did nothing.
	/// </summary>
	/// <param name="player">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AF24)]
	public static uint PlayCursorSound(uint player, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (player != 0)
		{
			uint record = host.FindPlayerRecord(player);
			if (record != 0 && Read(memory, player + 0x45C) != 0 && (Read(memory, record + 0xA8) & 2) == 0)
				return 0;
		}
		host.PlaySound(6, 0, 0, 0);
		memory.WriteUInt16(PlayerWordGlobal, 1);
		return 1;
	}

	/// <summary>0x0064B038: clamps the selector at +0x8C: a negative value becomes 0 and 3 or more becomes 1 (thiscall).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0064B038)]
	public static void ClampThirdSelector(uint instance, INativeMemory memory)
	{
		int value = unchecked((int)Read(memory, instance + 0x8C));
		if (value < 0)
			value = 0;
		else if (value >= 3)
			value = 1;
		memory.WriteUInt32(instance + 0x8C, (uint)value);
	}

	/// <summary>0x0064B38C: clamps the selector at +0x8C: a negative value becomes 0 and 3 or more becomes 2 (thiscall).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0064B38C)]
	public static void ClampFourthSelector(uint instance, INativeMemory memory)
	{
		int value = unchecked((int)Read(memory, instance + 0x8C));
		if (value < 0)
			value = 0;
		else if (value >= 3)
			value = 2;
		memory.WriteUInt32(instance + 0x8C, (uint)value);
	}

	/// <summary>
	/// 0x0064AF7C: builds the third class's text window number <paramref name="index"/> (at +0xF0 + index * 4, once) with the unitxt string the
	/// selector at +0x8C picks (thiscall, one argument, ret 4).
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="index">The window slot.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064AF7C)]
	public static void CreateThirdWindow(uint instance, uint index, INativeMemory memory, IMenuRulePanelHost host) =>
		CreateSlotWindow(instance, index, memory, host, ClampThirdSelector);

	/// <summary>0x0064B2D0: the fourth class's text window builder (thiscall, one argument, ret 4); like <see cref="CreateThirdWindow"/> with the other clamp.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="index">The window slot.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B2D0)]
	public static void CreateFourthWindow(uint instance, uint index, INativeMemory memory, IMenuRulePanelHost host) =>
		CreateSlotWindow(instance, index, memory, host, ClampFourthSelector);

	private static void CreateSlotWindow(uint instance, uint index, INativeMemory memory, IMenuRulePanelHost host, Action<uint, INativeMemory> clamp)
	{
		uint slot = instance + index * 4 + 0xF0;
		if (Read(memory, slot) != 0)
			return;
		uint template = host.GetWindowTemplate(0x35);
		memory.WriteUInt32(slot, host.CreateTextWindow(template, 1, index));
		clamp(instance, memory);
		uint text = host.GetUnitxtString(0xA, Read(memory, SlotTextTable + Read(memory, instance + 0x8C) * 4));
		host.SetWindowText(Read(memory, slot), text, 0xA, 0, 0xFFFFFFFF);
		OrWindowFlags(Read(memory, slot), 0x10, memory);
		OrWindowFlags(Read(memory, slot), 0x40, memory);
		host.LayoutWindowText(Read(memory, slot));
		host.FitWindow(Read(memory, slot));
		host.SelectCursorMode(0);
	}

	/// <summary>0x0064B058: allocates and constructs a third-class panel (0x104 bytes) under <see cref="ParentGlobal"/>; zero on failure.</summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B058)]
	public static uint CreateThird(uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint instance = host.Allocate(0x104);
		if (instance == 0)
			return 0;
		return ConstructThird(instance, Read(memory, ParentGlobal), argument, memory, host);
	}

	/// <summary>0x0064B0D4: the third class's constructor (thiscall, two arguments, ret 8): second panel base, vtable, selector clamp, +0xAC = 23.0, scroll 0.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x0064B0D4)]
	public static uint ConstructThird(uint instance, uint parent, uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		host.ConstructPickerBase(instance, parent, argument);
		memory.WriteUInt32(instance, ThirdVtable);
		memory.WriteUInt32(instance + 4, Read(memory, 0x009C7314));
		ClampThirdSelector(instance, memory);
		memory.WriteUInt32(instance + 0xAC, 0x41B80000);
		memory.WriteUInt32(instance + 0x100, 0);
		return instance;
	}

	/// <summary>0x0064B3AC: allocates and constructs a fourth-class panel (0x104 bytes) under <see cref="ParentGlobal"/>; zero on failure.</summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B3AC)]
	public static uint CreateFourth(uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint instance = host.Allocate(0x104);
		if (instance == 0)
			return 0;
		return ConstructFourth(instance, Read(memory, ParentGlobal), argument, memory, host);
	}

	/// <summary>0x0064B428: the fourth class's constructor (thiscall, two arguments, ret 8): like <see cref="ConstructThird"/> with the other vtable, global and clamp.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x0064B428)]
	public static uint ConstructFourth(uint instance, uint parent, uint argument, INativeMemory memory, IMenuRulePanelHost host)
	{
		host.ConstructPickerBase(instance, parent, argument);
		memory.WriteUInt32(instance, FourthVtable);
		memory.WriteUInt32(instance + 4, Read(memory, 0x009C7318));
		ClampFourthSelector(instance, memory);
		memory.WriteUInt32(instance + 0xAC, 0x41B80000);
		memory.WriteUInt32(instance + 0x100, 0);
		return instance;
	}

	/// <summary>0x0064B118: wraps the scroll at +0x100 against the UI archive's motion length, then runs the second panel base update unless an offline local session (kind 1 or 2 at session mode 0) is active.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B118)]
	public static void StepThird(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		WrapScroll(memory, instance + 0x100, InterfaceMotionCount(memory), 0x00936390);
		UpdateUnlessLocal(instance, memory, host);
	}

	/// <summary>0x0064B48C: like <see cref="StepThird"/> against the motion of the fourth class's archive entry 0.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B48C)]
	public static void StepFourth(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		uint motion = host.GetArchiveMotion(Read(memory, ArchiveGlobal), 0);
		WrapScroll(memory, instance + 0x100, Read(memory, motion + 4), 0x00936388);
		UpdateUnlessLocal(instance, memory, host);
	}

	private static void UpdateUnlessLocal(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Read(memory, MenuRuleFlags.SessionModeGlobal) == 0 && (host.GetSessionKind() == 1 || host.GetSessionKind() == 2))
			return;
		host.UpdatePickerBase(instance);
	}

	/// <summary>
	/// 0x0064B198: draws the third class: gate (vtable +0x24), then the UI archive's model for the selector in +0x88 (0: third model, else
	/// second) posed at the scroll frame in +0x100.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B198)]
	public static void DrawThird(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Gate(instance, 0x42000000, memory, host) == 0)
			return;
		host.BindTextures(Read(memory, TextureListGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, Read(memory, instance + 0x60));
		if (Read(memory, instance + 0x88) == 0)
		{
			host.DrawModel(Read(memory, Read(memory, Read(memory, InterfaceGlobal) + 0x42C) + 0xD8));
			host.DisableRenderState();
			uint archive = Read(memory, InterfaceGlobal);
			uint models = Read(memory, archive + 0x42C);
			uint motions = Read(memory, archive + 0x430);
			host.DrawPosedModel(Read(memory, models + 0x38), Read(memory, motions + 0x3C), Read(memory, instance + 0x100));
			host.RestoreRenderState();
		}
		else
		{
			host.DisableRenderState();
			uint archive = Read(memory, InterfaceGlobal);
			uint models = Read(memory, archive + 0x42C);
			uint motions = Read(memory, archive + 0x430);
			host.DrawPosedModel(Read(memory, models + 0x18), Read(memory, motions + 0x34), Read(memory, instance + 0x100));
			host.RestoreRenderState();
		}
		host.PopMatrix();
	}

	/// <summary>0x0064B508: draws the fourth class like <see cref="DrawThird"/> from entries 0 and 1 of the archive in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B508)]
	public static void DrawFourth(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		if (Gate(instance, 0x42000000, memory, host) == 0)
			return;
		host.BindTextures(host.GetArchiveTextures(Read(memory, ArchiveGlobal), 1));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, Read(memory, instance + 0x60));
		if (Read(memory, instance + 0x88) == 0)
		{
			host.DrawModel(host.GetArchiveModel(Read(memory, ArchiveGlobal), 1));
			host.DisableRenderState();
		}
		else
		{
			host.DisableRenderState();
		}
		uint model = host.GetArchiveModel(Read(memory, ArchiveGlobal), 0);
		uint motion = host.GetArchiveMotion(Read(memory, ArchiveGlobal), 0);
		host.DrawPosedModel(model, motion, Read(memory, instance + 0x100));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>0x0064B258: clamps the selector at +0x8C (<see cref="ClampThirdSelector"/>), then shows six debug texts (ids 0x13001C to 0x130022, the last with the label for the selector).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B258)]
	public static void ShowThirdDebugText(uint instance, INativeMemory memory, IMenuRulePanelHost host)
	{
		ClampThirdSelector(instance, memory);
		host.ShowDebugText(0x13001C, 0x00936508);
		host.ShowDebugText(0x13001D, 0x00936518);
		host.ShowDebugText(0x13001E, 0x00936528);
		host.ShowDebugText(0x130020, 0x00936538);
		host.ShowDebugText(0x130021, 0x00936548);
		host.ShowDebugTextWith(0x130022, 0x00936558, Read(memory, DebugPointerTable + Read(memory, instance + 0x8C) * 4));
	}

	/// <summary>0x0064B46C: deletes the fourth class's archive (deleting-destructor flag 1) and clears <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0064B46C)]
	public static void ReleaseArchive(INativeMemory memory, IMenuRulePanelHost host)
	{
		uint archive = Read(memory, ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}
}
