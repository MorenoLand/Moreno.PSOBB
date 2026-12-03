using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the proximity panel family: the base class (vtable <c>0x00B350E0</c>) that watches the players near a panel and the
/// model panels derived from it (vtables <c>0x00B35140</c>, <c>0x00B351A0</c>, <c>0x00B35200</c>, <c>0x00B352A0</c> and <c>0x00B352E0</c>).
/// </summary>
public interface IProximityPanelHost : INativeObjectHost
{
	/// <summary>0x00668B74: the panel root constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructPanelRoot(uint instance, uint parent, uint argument);

	/// <summary>0x0068D5A8: the player object in <paramref name="slot"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA50: the squared distance of the two position records, returned in st0 (cdecl, two addresses).</summary>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x00689410: whether bit 0x100 of the player's state word at +0x33C is set (thiscall).</summary>
	uint HasPlayerStateFlag(uint player);

	/// <summary>0x00694780: the controller index held at +0x3DC of a player (thiscall).</summary>
	uint GetPlayerControllerIndex(uint player);

	/// <summary>0x007C1160: whether a button of <paramref name="mask"/> is down on a controller record (thiscall, one argument, ret 4).</summary>
	uint IsControllerButtonDown(uint controller, uint mask);

	/// <summary>0x007127B0: releases a window (thiscall).</summary>
	void ReleaseWindow(uint window);

	/// <summary>0x00716BA0: tests an interface slot (cdecl, one argument).</summary>
	uint TestInterfaceSlot(uint slot);

	/// <summary>0x00791748: selects the cursor mode (cdecl, one argument).</summary>
	void SelectCursorMode(uint mode);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0080C2A4: the secondary variant identifier of a room index (cdecl, one argument).</summary>
	uint GetSecondaryVariant(uint index);

	/// <summary>0x00815590: stores a room index and its variant in the variant record (thiscall on 0x00AC9D4C, two arguments, ret 8).</summary>
	void StoreVariantRecord(uint record, uint index, uint variant);

	/// <summary>0x007A6114: raises the scene change flag (cdecl).</summary>
	void RaiseSceneChange();

	/// <summary>0x007B41F4: refreshes the selection of the player in a slot (cdecl, one argument).</summary>
	void RefreshPlayerSelection(uint slot);

	/// <summary>0x00692398: sends a selection message for a player (thiscall on the player, one argument, ret 4).</summary>
	void SendPlayerSelection(uint player, uint value);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, int index);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes with operator new (cdecl); zero on failure.</summary>
	uint NewObject(int size);

	/// <summary>0x00640FB4: constructs the radius object at <paramref name="instance"/> from a position address and a radius (thiscall, two arguments, ret 8).</summary>
	void ConstructRadiusObject(uint instance, uint position, uint radius);

	/// <summary>0x006698E0: the panel base update (thiscall).</summary>
	void UpdatePanelBase(uint instance);

	/// <summary>0x00669048: the picker base update (thiscall).</summary>
	void UpdatePickerBase(uint instance);

	/// <summary>0x0081A588: sets the texture frame of the model part at <paramref name="part"/> (cdecl, two arguments).</summary>
	void SetPartTextureFrame(uint part, uint frame);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00835068: starts a mesh draw (no arguments).</summary>
	void BeginMeshDraw();

	/// <summary>0x00835078: ends a mesh draw (no arguments).</summary>
	void EndMeshDraw();

	/// <summary>0x00835120: draws the mesh of one node (mesh in <c>ecx</c>).</summary>
	void DrawMesh(uint mesh);

	/// <summary>0x00835574: draws a model posed by a motion at a raw float frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D990: pushes a copy of the matrix at <paramref name="matrix"/> on the matrix stack (matrix in <c>ecx</c>).</summary>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the X axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x0082DF5C: rotates the matrix stack head by three angles (<c>ecx</c> 0, first angle in <c>edx</c>, two stack arguments, ret 8).</summary>
	void RotateMatrixEuler(uint x, uint y, uint z);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00830AA0: transforms the table point at <paramref name="point"/> by the matrix stack head into <paramref name="destination"/> (<c>ecx</c> 0, point in <c>edx</c>, destination pushed, ret 4).</summary>
	void TransformTablePoint(uint point, uint destination);

	/// <summary>0x00830AA0: transforms a point held by the caller by the matrix stack head and stores it back in place (<c>ecx</c> 0, the same address in <c>edx</c> and pushed, ret 4).</summary>
	void TransformLocalPoint(Span<uint> point);

	/// <summary>0x0073EC50: the window template for <paramref name="kind"/> (cdecl, one argument).</summary>
	uint GetWindowTemplate(uint kind);

	/// <summary>0x007354FC: creates a text window from a template (cdecl, three arguments).</summary>
	uint CreateTextWindow(uint template, uint kind, uint argument);

	/// <summary>0x007A61A4: the scene mode (cdecl).</summary>
	uint GetSceneMode();

	/// <summary>0x00792FE8: the unitxt string <paramref name="index"/> of <paramref name="group"/> (cdecl, two arguments).</summary>
	uint GetUnitxtString(uint group, uint index);

	/// <summary>0x00735DB8: sets a window's text with a mode (thiscall on the window, four arguments, ret 0x10).</summary>
	void SetWindowText(uint window, uint text, uint mode, uint first, uint second);

	/// <summary>0x0073608C: lays out the text of a window (thiscall).</summary>
	void LayoutWindowText(uint window);

	/// <summary>0x00736458: fits a window to its text (thiscall).</summary>
	void FitWindow(uint window);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> (cdecl, four arguments; the last three are zero here).</summary>
	void PlaySound(uint sound, uint first, uint second, uint third);

	/// <summary>0x00788938: constructs a callback task from an owner and a callback address (thiscall, two arguments, ret 8); returns the task.</summary>
	uint ConstructCallbackTask(uint instance, uint owner, uint callback);

	/// <summary>0x006D2DEC: whether the quest flag set that gates the session callback is complete (cdecl).</summary>
	uint AreSessionFlagsComplete();

	/// <summary>0x006BB100: reports a rule change to the quest layer (cdecl, one argument).</summary>
	void NotifyRuleChange(uint rule);

	/// <summary>0x007A60DC: stores a pending scene request (cdecl, one argument).</summary>
	void RequestScene(uint scene);

	/// <summary>0x006C2F54: runs the scene request handler (cdecl); its result is the callback's result.</summary>
	uint RunSceneRequests();

	/// <summary>0x0066D274: the motion length of the panel model at 0x00A8FD58 as a float, returned in st0 (cdecl).</summary>
	float GetPanelMotionLength();

	/// <summary>0x0066D458: whether the local slot changed since the last call (cdecl).</summary>
	uint PollLocalSlotChange();

	/// <summary>0x0066D184: sets the part states of the panel model for <paramref name="kind"/> 0 or 1 (cdecl, one argument).</summary>
	void ApplyPanelPartStates(uint kind);

	/// <summary>0x0066D4A8: makes the panel texture list current (cdecl).</summary>
	void BindPanelTextures();

	/// <summary>0x0066D210: draws model <paramref name="index"/> of the panel archive (cdecl, one argument).</summary>
	void DrawPanelModel(uint index);

	/// <summary>0x0066D234: draws model 1 of the panel archive posed at the integer frame (cdecl, two arguments).</summary>
	void DrawPanelModelPosed(uint index, uint frame);

	/// <summary>0x0061CDB0: a one-byte nullsub called with no arguments.</summary>
	void ShowDebugMarker();

	/// <summary>0x0061CDB0: the same nullsub called with an id and a text (cdecl, two arguments).</summary>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x0061CDB0: the same nullsub called with an id, a format and one value (cdecl, three arguments).</summary>
	void ShowDebugTextWith(uint id, uint format, uint argument);

	/// <summary>0x0061CDB0: the same nullsub called with two vector addresses and two colours (cdecl, four arguments).</summary>
	void ShowDebugSegment(ReadOnlySpan<uint> from, ReadOnlySpan<uint> to, uint fromColor, uint toColor);

	/// <summary>0x0061CDB0: the same nullsub called with a position record and a radius (cdecl, two arguments).</summary>
	void ShowDebugSphere(uint position, uint radius);
}

/// <summary>
/// The proximity panel base (vtable <c>0x00B350E0</c>): it follows the local player, opens a window when the player stands in its radius and
/// reacts to the confirm button.
/// </summary>
public static class ProximityPanelBase
{
	/// <summary>The vtable of the base class.</summary>
	public const uint Vtable = 0x00B350E0;

	/// <summary>The global holding the local player slot (a word is used as the slot, the dword as the interface slot).</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The global holding the confirm button mask.</summary>
	public const uint ConfirmMaskGlobal = 0x00A0F678;

	/// <summary>The global holding the flag bits or-ed into a released player's word at +0x630.</summary>
	public const uint ReleaseFlagsGlobal = 0x00A0F674;

	/// <summary>The controller record table indexed by the player's controller index (80 bytes each).</summary>
	public const uint ControllerTable = 0x00AAE75C;

	private const uint TypeGlobal = 0x009C953C;
	private const uint ModeGlobal = 0x00A8FCB4;
	private const uint AreaGlobal = 0x00AAFCA0;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static uint Call(uint instance, uint slot, ReadOnlySpan<uint> arguments, INativeMemory memory, IProximityPanelHost host) =>
		host.CallVirtual(instance, Read(memory, Read(memory, instance) + slot), arguments);

	/// <summary>0x0066982C: the base constructor (thiscall, two arguments, ret 8): root constructor, vtable, +0xC0 from +0x84 or the area plus one, +0xC4 cleared.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x0066982C)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IProximityPanelHost host)
	{
		host.ConstructPanelRoot(instance, parent, argument);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, Read(memory, TypeGlobal));
		uint value = Read(memory, instance + 0x84);
		if (Read(memory, ModeGlobal) == 0)
			memory.WriteUInt32(instance + 0xC0, value);
		else
			memory.WriteUInt32(instance + 0xC0, Read(memory, AreaGlobal) + 1);
		memory.WriteUInt32(instance + 0xC4, 0);
		return instance;
	}

	/// <summary>
	/// 0x00669A58: returns the player of <paramref name="slot"/> when it stands strictly inside the squared radius <paramref name="radius"/>
	/// (a float) of the panel and does not have state bit 0x100 set, else zero (thiscall, two arguments, ret 8; only the low word of the slot is used).
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="radius">The radius as float bits.</param>
	/// <param name="slot">The player slot.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The player, or zero.</returns>
	[Original(0x00669A58)]
	public static uint FindPlayerInRange(uint instance, uint radius, uint slot, IProximityPanelHost host)
	{
		float range = BitConverter.UInt32BitsToSingle(radius);
		uint player = host.GetPlayer(slot & 0xFFFF);
		if (player == 0)
			return 0;
		float distance = host.DistanceSquared(instance + 0x38, player + 0x38);
		if (!((double)range * range > distance))
			return 0;
		if (host.HasPlayerStateFlag(player) == 1)
			return 0;
		return player;
	}

	/// <summary>0x00669BD8: copies +0x84 to +0xC0 and shows the debug text 0x130020 with it.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669BD8)]
	public static void CopyAreaToSelection(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		uint value = Read(memory, instance + 0x84);
		memory.WriteUInt32(instance + 0xC0, value);
		host.ShowDebugTextWith(0x130020, 0x00939B48, value);
	}

	/// <summary>
	/// 0x006698E0: the base update. Keeps +0xBC (the confirm latch) and the window at +0xB0 in step with the local player: without a player in range the
	/// window is released and its player marked; with one the confirm button decides between the virtual calls at +0x30, +0x40 and +0x44.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006698E0)]
	public static void Update(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		if (FindPlayerInRange(instance, Read(memory, instance + 0xAC), memory.ReadUInt16(LocalSlotGlobal), host) == 0)
			memory.WriteUInt32(instance + 0xBC, 0);
		if (Call(instance, 0x38, [], memory, host) == 0)
		{
			ReleaseHeldWindow(instance, memory, host);
			return;
		}
		uint window = Read(memory, instance + 0xB0);
		if (window != 0)
		{
			memory.WriteUInt16(window + 8, (ushort)(memory.ReadUInt16(window + 8) & 0xFFFB));
			window = Read(memory, instance + 0xB0);
			memory.WriteUInt16(window + 8, (ushort)(memory.ReadUInt16(window + 8) & 0xFFEF));
		}
		uint player = FindPlayerInRange(instance, Read(memory, instance + 0xAC), memory.ReadUInt16(LocalSlotGlobal), host);
		if (player == 0 || (Read(memory, player + 0x30) & 0x800) != 0)
		{
			memory.WriteUInt32(instance + 0xBC, 0);
			Call(instance, 0x30, [], memory, host);
			return;
		}
		Call(instance, 0x34, [Read(memory, LocalSlotGlobal)], memory, host);
		uint controller = host.GetPlayerControllerIndex(player);
		uint mask = Read(memory, ConfirmMaskGlobal);
		if (host.IsControllerButtonDown(controller * 80 + ControllerTable, mask) != 0)
		{
			memory.WriteUInt32(instance + 0xBC, 1);
			Call(instance, 0x30, [], memory, host);
			return;
		}
		uint result = Call(instance, 0x40, [host.GetPlayerControllerIndex(player)], memory, host);
		if (result == 0)
			return;
		Call(instance, 0x30, [], memory, host);
		Call(instance, 0x44, [player], memory, host);
	}

	private static void ReleaseHeldWindow(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		uint window = Read(memory, instance + 0xB0);
		if (window == 0)
			return;
		host.ReleaseWindow(window);
		uint slot = memory.ReadUInt16(instance + 0xB8);
		memory.WriteUInt32(instance + 0xB0, 0);
		uint player = host.GetPlayer(slot);
		if (player != 0)
			memory.WriteUInt32(player + 0x630, Read(memory, player + 0x630) | Read(memory, ReleaseFlagsGlobal));
		uint local = Read(memory, LocalSlotGlobal);
		memory.WriteUInt16(instance + 0xB8, 0xFFFF);
		host.SelectCursorMode(host.TestInterfaceSlot(local) != 0 ? 0u : 1u);
	}
}

/// <summary>
/// The model panels derived from <see cref="ProximityPanelBase"/>. The classes differ in their step (a scroll that wraps against a motion length), the
/// draw of their node trees and the way they pick their models; the ordinal words name the vtables <c>0x00B35140</c> (Alpha), <c>0x00B351A0</c> (Bravo),
/// <c>0x00B35200</c> (Charlie), <c>0x00B352E0</c> (Delta) and <c>0x00B352A0</c> (Echo).
/// </summary>
public static class ProximityPanelModels
{
	/// <summary>The vtable of the Bravo class.</summary>
	public const uint BravoVtable = 0x00B351A0;

	/// <summary>The vtable of the Charlie class.</summary>
	public const uint CharlieVtable = 0x00B35200;

	/// <summary>The vtable of the Delta class.</summary>
	public const uint DeltaVtable = 0x00B352E0;

	/// <summary>The global holding the parent task the Delta class is built under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	private const uint StepGlobal = 0x00939A2C;
	private const uint AlphaTable = 0x009399A8;
	private const uint BravoTable = 0x009399A0;
	private const uint CharlieTable = 0x00939998;
	private const uint DeltaStepGlobal = 0x009399FC;
	private const uint DeltaLimitGlobal = 0x009399F8;
	private const uint ClampFloorGlobal = 0x00939A0C;
	private const uint ArchiveGlobal = 0x00A8FCBC;
	private const uint TexturesGlobal = 0x00A8FCB8;
	private const uint BravoTypeGlobal = 0x009C9544;
	private const uint CharlieTypeGlobal = 0x009C9548;
	private const uint DeltaTypeGlobal = 0x009C9554;
	private const uint ProbeLineOffsetGlobal = 0x009399E0;
	private const uint ProbePointTable = 0x009C955C;
	private const uint IdentityMatrix = 0x00A21740;
	private const uint WideLimit = 0x43C80000;
	private const uint NearLimit = 0x41A00000;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static uint Gate(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		Span<uint> arguments = [WideLimit, NearLimit];
		return host.CallVirtual(instance, Read(memory, Read(memory, instance) + 0x24), arguments);
	}

	/// <summary>The selector the constructors keep: the magnitude's low bit with the sign of the input (so -1 is possible).</summary>
	private static uint SignedSelector(uint selector)
	{
		int value = unchecked((int)selector);
		int sign = value >> 31;
		return unchecked((uint)((((((value ^ sign) - sign) & 1) ^ sign) - sign)));
	}

	/// <summary>The selector the clamps keep: zero for a value that is not positive, else its low bit.</summary>
	private static uint ClampedSelector(uint selector) => unchecked((int)selector) > 0 ? selector & 1 : 0;

	/// <summary>
	/// The step the classes share: adds the step constant to the float at <paramref name="scroll"/>, resets it to zero unless the motion's last frame
	/// (its count at +4 minus one, plus a correction when negative) is at least the double sum, advances the angle at <paramref name="angle"/> by 0x150
	/// and runs the base update.
	/// </summary>
	private static void StepScroll(uint instance, uint scroll, uint motion, uint angle, uint table, INativeMemory memory, IProximityPanelHost host)
	{
		double sum = (double)Single(memory, StepGlobal) + Single(memory, instance + scroll);
		uint motionRecord = Read(memory, instance + motion);
		WriteSingle(memory, instance + scroll, (float)sum);
		int last = unchecked((int)Read(memory, motionRecord + 4) - 1);
		double limit = (double)last + Single(memory, table + (uint)(last < 0 ? 4 : 0));
		if (!(limit >= sum))
			memory.WriteUInt32(instance + scroll, 0);
		memory.WriteUInt32(instance + angle, Read(memory, instance + angle) + 0x150);
		host.UpdatePanelBase(instance);
	}

	/// <summary>0x00669884: the Alpha step: scroll +0xC8 against the motion at +0xD8, angle +0xCC.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669884)]
	public static void StepAlpha(uint instance, INativeMemory memory, IProximityPanelHost host) =>
		StepScroll(instance, 0xC8, 0xD8, 0xCC, AlphaTable, memory, host);

	/// <summary>0x00669E24: the Bravo step: scroll +0xCC against the motion at +0xDC, angle +0xD0.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669E24)]
	public static void StepBravo(uint instance, INativeMemory memory, IProximityPanelHost host) =>
		StepScroll(instance, 0xCC, 0xDC, 0xD0, BravoTable, memory, host);

	/// <summary>0x0066A1BC: the Charlie step: scroll +0xC8 against the motion at +0xD8, angle +0xCC.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A1BC)]
	public static void StepCharlie(uint instance, INativeMemory memory, IProximityPanelHost host) =>
		StepScroll(instance, 0xC8, 0xD8, 0xCC, CharlieTable, memory, host);

	/// <summary>
	/// The draw of the Alpha and Charlie layout (<paramref name="shift"/> 0) and the Bravo layout (4): after the gate (vtable +0x24) it sets the texture frame of
	/// every part of the second model to 3 (selector 0) or 2, then draws the first model's node tree and the second model posed by the motion. The original
	/// indexes a two-word array on its stack by the selector; only 0 and 1 are defined, other values read the stack and the port treats them as 1.
	/// </summary>
	private static void DrawNodeTree(uint instance, uint shift, INativeMemory memory, IProximityPanelHost host)
	{
		if (Gate(instance, memory, host) == 0)
			return;
		uint frame = Read(memory, instance + 0x8C) == 0 ? 3u : 2u;
		uint part = Read(memory, Read(memory, instance + 0xD4 + shift) + 0x2C);
		while (part != 0)
		{
			uint model = Read(memory, part + 4);
			if (model != 0)
				host.SetPartTextureFrame(model, frame);
			part = Read(memory, part + 0x2C);
		}
		uint root = Read(memory, instance + 0xD0 + shift);
		host.BindTextures(Read(memory, instance + 0xDC + shift));
		host.BeginMeshDraw();
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, Read(memory, instance + 0x60));
		host.PushMatrix();
		host.TranslateMatrix(root + 8);
		host.DrawMesh(Read(memory, root + 4));
		host.DisableRenderState();
		uint child = Read(memory, root + 0x2C);
		while (child != 0)
		{
			host.PushMatrix();
			host.TranslateMatrix(child + 8);
			host.RotateMatrixEuler(Read(memory, child + 0x14), Read(memory, child + 0x18), Read(memory, child + 0x1C));
			host.RotateMatrixX(0, Read(memory, instance + 0xCC + shift));
			host.DrawMesh(Read(memory, child + 4));
			host.PopMatrix();
			child = Read(memory, child + 0x30);
		}
		host.RestoreRenderState();
		host.PopMatrix();
		host.DisableRenderState();
		host.DrawPosedModel(Read(memory, instance + 0xD4 + shift), Read(memory, instance + 0xD8 + shift), Read(memory, instance + 0xC8 + shift));
		host.RestoreRenderState();
		host.PopMatrix();
		host.EndMeshDraw();
	}

	/// <summary>0x00669AB0: draws the Alpha and Charlie classes (node tree layout at +0xD0..+0xDC, frame +0xC8, angle +0xCC).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669AB0)]
	public static void DrawCharlie(uint instance, INativeMemory memory, IProximityPanelHost host) => DrawNodeTree(instance, 0, memory, host);

	/// <summary>0x00669E80: draws the Bravo class (the same layout shifted by four: node trees at +0xD4..+0xE0, frame +0xCC, angle +0xD0).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669E80)]
	public static void DrawBravo(uint instance, INativeMemory memory, IProximityPanelHost host) => DrawNodeTree(instance, 4, memory, host);

	private static void LoadModels(uint instance, uint modelOffset, INativeMemory memory, IProximityPanelHost host)
	{
		uint archive = Read(memory, ArchiveGlobal);
		memory.WriteUInt32(instance + modelOffset, host.GetArchiveModel(archive, 0));
		archive = Read(memory, ArchiveGlobal);
		memory.WriteUInt32(instance + modelOffset + 4, host.GetArchiveModel(archive, 1));
		archive = Read(memory, ArchiveGlobal);
		memory.WriteUInt32(instance + modelOffset + 8, host.GetArchiveMotion(archive, 0));
		memory.WriteUInt32(instance + modelOffset + 0xC, Read(memory, TexturesGlobal));
	}

	private static void BuildRadiusObject(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		if (host.GetBuildMode() != 1)
		{
			memory.WriteUInt32(instance + 0xC4, 0);
			return;
		}
		uint radius = host.NewObject(0xE8);
		if (radius != 0)
			host.ConstructRadiusObject(radius, instance + 0x38, NearLimit);
		memory.WriteUInt32(instance + 0xC4, radius);
	}

	/// <summary>
	/// 0x00669CB4: the Bravo constructor (thiscall, two arguments, ret 8): base constructor, vtable, the selector at +0x8C kept as its signed low bit, the
	/// truncated float at +0x68 as the frame at +0xC8, the archive's two models and motion at +0xD4..+0xDC and the textures at +0xE0, and a radius
	/// object at +0xC4 when the build mode is 1.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x00669CB4)]
	public static uint ConstructBravo(uint instance, uint parent, uint argument, INativeMemory memory, IProximityPanelHost host)
	{
		ProximityPanelBase.Construct(instance, parent, argument, memory, host);
		uint selector = Read(memory, instance + 0x8C);
		float height = Single(memory, instance + 0x68);
		memory.WriteUInt32(instance + 0xD0, 0);
		memory.WriteUInt32(instance, BravoVtable);
		memory.WriteUInt32(instance + 0xCC, 0);
		memory.WriteUInt32(instance + 4, Read(memory, BravoTypeGlobal));
		memory.WriteUInt32(instance + 0x8C, SignedSelector(selector));
		memory.WriteUInt32(instance + 0xC8, unchecked((uint)FloatingPointMath.TruncateToInt32(height)));
		LoadModels(instance, 0xD4, memory, host);
		BuildRadiusObject(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// 0x0066A4C0: the Charlie constructor (thiscall, two arguments, ret 8): like <see cref="ConstructBravo"/> with the frame and angle cleared and the
	/// models, motion and textures at +0xD0..+0xDC.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x0066A4C0)]
	public static uint ConstructCharlie(uint instance, uint parent, uint argument, INativeMemory memory, IProximityPanelHost host)
	{
		ProximityPanelBase.Construct(instance, parent, argument, memory, host);
		uint selector = Read(memory, instance + 0x8C);
		memory.WriteUInt32(instance, CharlieVtable);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 4, Read(memory, CharlieTypeGlobal));
		memory.WriteUInt32(instance + 0xCC, 0);
		memory.WriteUInt32(instance + 0x8C, SignedSelector(selector));
		LoadModels(instance, 0xD0, memory, host);
		BuildRadiusObject(instance, memory, host);
		return instance;
	}

	/// <summary>0x0066A478: the Delta constructor (thiscall, two arguments, ret 8): the Charlie constructor, then the Delta vtable and type and the selector kept as its low bit when positive.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel.</returns>
	[Original(0x0066A478)]
	public static uint ConstructDelta(uint instance, uint parent, uint argument, INativeMemory memory, IProximityPanelHost host)
	{
		ConstructCharlie(instance, parent, argument, memory, host);
		memory.WriteUInt32(instance, DeltaVtable);
		memory.WriteUInt32(instance + 4, Read(memory, DeltaTypeGlobal));
		memory.WriteUInt32(instance + 0x8C, ClampedSelector(Read(memory, instance + 0x8C)));
		return instance;
	}

	/// <summary>0x0066A3FC: allocates and constructs a Delta panel (0xE0 bytes) under <see cref="ParentGlobal"/>; zero on failure. A factory no function table lists.</summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The panel, or zero.</returns>
	[Original(0x0066A3FC)]
	public static uint CreateDelta(uint argument, INativeMemory memory, IProximityPanelHost host)
	{
		uint instance = host.Allocate(0xE0);
		if (instance == 0)
			return 0;
		ConstructDelta(instance, Read(memory, ParentGlobal), argument, memory, host);
		return instance;
	}

	/// <summary>0x0066A2B8: the Delta step: adds a constant to the scroll at +0xC8, resets it when the panel motion length plus a constant is below it, and runs the base update.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A2B8)]
	public static void StepDelta(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		WriteSingle(memory, instance + 0xC8, (float)((double)Single(memory, DeltaStepGlobal) + Single(memory, instance + 0xC8)));
		double limit = (double)host.GetPanelMotionLength() + Single(memory, DeltaLimitGlobal);
		if (!(limit >= Single(memory, instance + 0xC8)))
			memory.WriteUInt32(instance + 0xC8, 0);
		host.UpdatePanelBase(instance);
	}

	/// <summary>0x0066A2F8: draws the Delta class: gate (vtable +0x24), the panel model for the selector, then the panel model posed at the truncated scroll.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A2F8)]
	public static void DrawDelta(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		if (Gate(instance, memory, host) == 0)
			return;
		if (host.PollLocalSlotChange() != 0)
			host.ShowDebugMarker();
		uint selector = Read(memory, instance + 0x8C);
		if (selector == 0)
			host.ApplyPanelPartStates(0);
		else if (selector == 1)
			host.ApplyPanelPartStates(1);
		host.BindPanelTextures();
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, Read(memory, instance + 0x60));
		host.DrawPanelModel(0);
		host.DisableRenderState();
		host.DrawPanelModelPosed(1, unchecked((uint)FloatingPointMath.TruncateToInt32(Single(memory, instance + 0xC8))));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// 0x00669BF8: commits the selection (thiscall, one argument, ret 4): stores the secondary variant of +0xC0 in the variant record, raises the scene change flag, copies a frame above
	/// one to the player in <paramref name="player"/> and to every player of kind 3 with a handle, and refreshes the selection of the slot at 0x00AC9D58.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="player">The player object the confirm came from, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669BF8)]
	public static void CommitSelection(uint instance, uint player, INativeMemory memory, IProximityPanelHost host)
	{
		uint variant = host.GetSecondaryVariant(Read(memory, instance + 0xC0));
		host.StoreVariantRecord(0x00AC9D4C, Read(memory, instance + 0xC0), variant);
		host.RaiseSceneChange();
		if (player != 0 && unchecked((int)Read(memory, instance + 0xC8)) > 1)
			memory.WriteUInt32(player + 0x3D4, Read(memory, instance + 0xC8));
		if (unchecked((int)Read(memory, instance + 0xC8)) > 1)
		{
			for (uint slot = 0; slot < 4; slot++)
			{
				uint other = host.GetPlayer(slot);
				if (other != 0 && unchecked((short)memory.ReadUInt16(other + 0x32C)) == 3 && memory.ReadUInt16(other + 0x750) != 0xFFFF)
					memory.WriteUInt32(other + 0x3D4, Read(memory, instance + 0xC8));
			}
		}
		host.RefreshPlayerSelection(Read(memory, 0x00AC9D58));
		host.SendPlayerSelection(player, Read(memory, 0x00AC9D58));
	}

	private static void ShowSelectorText(uint selector, uint zeroText, uint oneText, IProximityPanelHost host) =>
		host.ShowDebugText(0x130022, selector == 0 ? zeroText : oneText);

	/// <summary>
	/// 0x00669FA8: raises the float at +0x68 to the floor constant when it is not above it, stores its truncation at +0xC8, keeps the selector as its low bit when
	/// positive and shows the debug texts for the base selection, the frame and the selector.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00669FA8)]
	public static void ClampHeightAndSelector(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		ProximityPanelBase.CopyAreaToSelection(instance, memory, host);
		float floor = Single(memory, ClampFloorGlobal);
		float height = Single(memory, instance + 0x68);
		float value = height > floor ? height : floor;
		WriteSingle(memory, instance + 0x68, value);
		int frame = FloatingPointMath.TruncateToInt32(value);
		uint selector = ClampedSelector(Read(memory, instance + 0x8C));
		memory.WriteUInt32(instance + 0xC8, unchecked((uint)frame));
		memory.WriteUInt32(instance + 0x8C, selector);
		host.ShowDebugTextWith(0x13001C, 0x00938FEC, unchecked((uint)frame));
		ShowSelectorText(Read(memory, instance + 0x8C), 0x00939B5C, 0x00939B6C, host);
	}

	/// <summary>0x0066A218: runs the base copy, keeps the selector as its low bit when positive and shows the debug text for it.</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A218)]
	public static void ClampSelectorAfterCopy(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		ProximityPanelBase.CopyAreaToSelection(instance, memory, host);
		uint selector = ClampedSelector(Read(memory, instance + 0x8C));
		memory.WriteUInt32(instance + 0x8C, selector);
		ShowSelectorText(selector, 0x00939B5C, 0x00939B6C, host);
	}

	/// <summary>0x0066A3B0: keeps the selector as its low bit when positive and shows the debug text for it (the texts are swapped against <see cref="ClampSelectorAfterCopy"/>).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A3B0)]
	public static void ClampSelector(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		uint selector = ClampedSelector(Read(memory, instance + 0x8C));
		memory.WriteUInt32(instance + 0x8C, selector);
		ShowSelectorText(selector, 0x00939B6C, 0x00939B5C, host);
	}

	/// <summary>
	/// 0x0066A060: builds the panel's text window at +0xB0 once (thiscall, one argument, ret 4): unitxt string 0x2D of group 0xA with mode 2, or string 0x31 with
	/// mode 3 in scene mode 0xA, flagged 0x10 and 0x40; the low word of the argument goes to +0xB8.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="argument">The window argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A060)]
	public static void CreateTextWindow(uint instance, uint argument, INativeMemory memory, IProximityPanelHost host)
	{
		if (Read(memory, instance + 0xB0) != 0)
			return;
		uint template = host.GetWindowTemplate(0x35);
		memory.WriteUInt32(instance + 0xB0, host.CreateTextWindow(template, 1, argument));
		if (host.GetSceneMode() != 0xA)
		{
			uint text = host.GetUnitxtString(0xA, 0x2D);
			host.SetWindowText(Read(memory, instance + 0xB0), text, 2, 0, 0xFFFFFFFF);
		}
		else
		{
			uint text = host.GetUnitxtString(0xA, 0x31);
			host.SetWindowText(Read(memory, instance + 0xB0), text, 3, 0, 0xFFFFFFFF);
		}
		host.LayoutWindowText(Read(memory, instance + 0xB0));
		host.FitWindow(Read(memory, instance + 0xB0));
		OrWindowFlags(Read(memory, instance + 0xB0), 0x10, memory);
		OrWindowFlags(Read(memory, instance + 0xB0), 0x40, memory);
		memory.WriteUInt16(instance + 0xB8, (ushort)argument);
		host.SelectCursorMode(0);
	}

	private static void OrWindowFlags(uint window, ushort bits, INativeMemory memory) =>
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | bits));

	/// <summary>0x0066A138: plays sound 6 and builds a callback task (0x28 bytes) around <see cref="RunSessionCallback"/> owned by the global at 0x00ACA384 (thiscall slot, one ignored argument, ret 4); zero when the allocation fails.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The task, or zero.</returns>
	[Original(0x0066A138)]
	public static uint CreateSessionCallbackTask(INativeMemory memory, IProximityPanelHost host)
	{
		host.PlaySound(6, 0, 0, 0);
		uint task = host.Allocate(0x28);
		if (task == 0)
			return 0;
		return host.ConstructCallbackTask(task, Read(memory, 0x00ACA384), 0x0066A270);
	}

	/// <summary>
	/// 0x0066A270: the session callback: requests scene 8 (after reporting rule 0x3FE when the session flags are complete) or 0xC while the mode at 0x00A3B0E8 is
	/// zero, scene 7 while it is 1, then runs the scene request handler and returns its result.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The handler's result.</returns>
	[Original(0x0066A270)]
	public static uint RunSessionCallback(INativeMemory memory, IProximityPanelHost host)
	{
		uint mode = Read(memory, 0x00A3B0E8);
		if (mode == 0)
		{
			if (host.AreSessionFlagsComplete() != 0)
			{
				host.NotifyRuleChange(0x3FE);
				host.RequestScene(8);
			}
			else
			{
				host.RequestScene(0xC);
			}
		}
		else if (mode == 1)
		{
			host.RequestScene(7);
		}
		return host.RunSceneRequests();
	}

	/// <summary>0x0066A610: runs the picker base update (a thunk).</summary>
	/// <param name="instance">The panel.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A610)]
	public static void UpdatePicker(uint instance, IProximityPanelHost host) => host.UpdatePickerBase(instance);

	/// <summary>
	/// 0x0066A618: the Echo step: shows four debug texts, transforms the four points of the table at 0x009C955C by the matrix of the panel position and
	/// angle (+0x68, +0x60) into +0xC0..+0xEF, draws a debug segment and sphere for each (a local point 0,0,-3 turned by the angle at +0x84 about the
	/// stored point, both lifted by a constant) and sets the flag at +0x100 when the selector at +0x8C is not positive.
	/// </summary>
	/// <param name="instance">The panel.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0066A618)]
	public static void ProbeFramePoints(uint instance, INativeMemory memory, IProximityPanelHost host)
	{
		host.ShowDebugText(0x13001C, 0x00936508);
		host.ShowDebugText(0x13001D, 0x00936518);
		host.ShowDebugText(0x13001E, 0x00936528);
		host.ShowDebugText(0x130020, 0x00936538);
		for (uint offset = 0; offset < 0x30; offset += 0xC)
		{
			uint stored = instance + 0xC0 + offset;
			Span<uint> local = [0, 0, 0xC0400000];
			host.PushMatrixCopy(IdentityMatrix);
			host.TranslateMatrix(instance + 0x68);
			host.RotateMatrixY(0, Read(memory, instance + 0x60));
			host.TransformTablePoint(ProbePointTable + offset, stored);
			host.PopMatrix();
			host.PushMatrixCopy(IdentityMatrix);
			host.TranslateMatrix(stored);
			host.RotateMatrixY(0, Read(memory, instance + 0x84));
			host.TransformLocalPoint(local);
			host.PopMatrix();
			float lift = Single(memory, ProbeLineOffsetGlobal);
			float localHeight = (float)((double)BitConverter.UInt32BitsToSingle(local[1]) + lift);
			local[1] = BitConverter.SingleToUInt32Bits(localHeight);
			Span<uint> marker = [Read(memory, stored), BitConverter.SingleToUInt32Bits((float)((double)Single(memory, stored + 4) + lift)), Read(memory, stored + 8)];
			host.ShowDebugSegment(marker, local, 0xFFFF0000, 0xFFFF0000);
			host.ShowDebugSphere(stored, 0x41700000);
		}
		memory.WriteUInt32(instance + 0x100, unchecked((int)Read(memory, instance + 0x8C)) > 0 ? 0u : 1u);
		host.ShowDebugText(0x130021, 0x00939B7C);
		if (Read(memory, instance + 0x100) != 0)
			host.ShowDebugText(0x130022, 0x00939B8C);
		else
			host.ShowDebugText(0x130022, 0x00939B9C);
	}
}
