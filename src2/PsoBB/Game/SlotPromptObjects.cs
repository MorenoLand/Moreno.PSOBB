using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the slot prompt objects (vtables <c>0x00B34FC0</c>, <c>0x00B35020</c>, <c>0x00B35080</c> and <c>0x00B35140</c>) and their destructors at <c>0x00668918..0x0066982B</c>.</summary>
public interface ISlotPromptHost : INativeObjectHost
{
	/// <summary>0x00668560: the slot prompt object destructor (thiscall).</summary>
	void DestroySlotPromptObject(uint instance);

	/// <summary>0x00829DE0: releases the resource in <paramref name="resource"/> (thiscall).</summary>
	void ReleaseResource(uint resource);

	/// <summary>0x0082E960: frees a native block (cdecl, one argument).</summary>
	void FreeBlock(uint block);

	/// <summary>0x004066A8: the deleting destructor of a resource (thiscall, flags, ret 4).</summary>
	void DeleteResource(uint resource, uint flags);

	/// <summary>0x00694C6C: the controller index of the local player (cdecl).</summary>
	uint GetControllerIndex();

	/// <summary>0x007C1160: whether a button of <paramref name="mask"/> is pressed on a controller record (thiscall, one argument, ret 4).</summary>
	uint IsButtonPressed(uint controller, uint mask);

	/// <summary>0x00791B48: the active keyboard profile, or zero (cdecl).</summary>
	uint GetKeyboardProfile();

	/// <summary>0x0078FD68: whether the keyboard profile has action <paramref name="action"/> pressed (thiscall, one argument, ret 4).</summary>
	uint IsKeyboardActionPressed(uint profile, uint action);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, parent, ret 4).</summary>
	void ConstructFieldEntityBase(uint instance, uint parent);

	/// <summary>0x0066982C: the constructor of the task slot prompt object base (thiscall, parent and set data record, ret 8).</summary>
	void ConstructTaskBase(uint instance, uint parent, uint spawn);

	/// <summary>Calls the function at <paramref name="function"/> (read from a vtable) with the object in <c>ecx</c> and the stack arguments in parameter order; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x008581C5: operator new (cdecl, size); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x006E83B0: constructs the cursor record (thiscall, position, owner and a flag, ret 0xC).</summary>
	void ConstructCursor(uint cursor, uint position, uint owner, uint flag);

	/// <summary>0x005B8610: the first record of table entry <paramref name="index"/> (thiscall on the table, ret 4).</summary>
	uint GetTableEntry(uint table, uint index);

	/// <summary>0x005B8638: the second record of table entry <paramref name="index"/> (thiscall on the table, ret 4).</summary>
	uint GetTableMotion(uint table, uint index);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x00669A58: the player nearest inside the radius, or zero (thiscall on the object, radius bits and slot, ret 8).</summary>
	uint FindPlayerInRange(uint instance, uint radiusBits, uint slot);

	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00689410: whether the player is excluded (target lock suppressed) (thiscall).</summary>
	uint IsPlayerExcluded(uint player);

	/// <summary>0x00689428: a second player exclusion test (thiscall).</summary>
	uint IsPlayerBlocked(uint player);

	/// <summary>0x0068C0B4: whether the player can take part (thiscall).</summary>
	uint IsPlayerActive(uint player);

	/// <summary>0x00694780: the controller index of a player (thiscall).</summary>
	uint GetPlayerController(uint player);

	/// <summary>0x0069B184: applies the choice of a player (cdecl, player id word, destination record, value).</summary>
	void ApplyPlayerChoice(uint playerId, uint destination, uint value);

	/// <summary>0x0078EA50: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007127B0: releases a prompt window (thiscall).</summary>
	void ReleaseWindow(uint window);

	/// <summary>0x00716BA0: tests a player slot (cdecl, one argument).</summary>
	uint TestSlot(uint slot);

	/// <summary>0x00791748: flushes the interface with a value (cdecl, one argument).</summary>
	void FlushInterface(uint value);

	/// <summary>0x0073EC50: the address of record <paramref name="id"/> of the window table (cdecl, one argument).</summary>
	uint GetWindowRecord(uint id);

	/// <summary>0x007354FC: creates a window (cdecl, record, count and a value); zero on failure.</summary>
	uint CreateWindow(uint record, uint count, uint value);

	/// <summary>0x00792FE8: the text of a group and index (cdecl, two arguments).</summary>
	uint GetText(uint group, uint index);

	/// <summary>0x00735DB8: sets the window text (thiscall, four arguments, ret 0x10).</summary>
	void SetWindowText(uint window, uint text, uint first, uint second, uint third);

	/// <summary>0x0073608C: shows the window (thiscall).</summary>
	void ShowWindow(uint window);

	/// <summary>0x00736458: lays out the window (thiscall).</summary>
	void LayoutWindow(uint window);

	/// <summary>0x0078B1C4: the client mode flag (cdecl).</summary>
	uint GetClientMode();

	/// <summary>0x0080C2DC: a text group of the map event registry (cdecl, one argument).</summary>
	uint GetEventGroup(uint value);

	/// <summary>0x0079313C: the text of a group (cdecl, one argument).</summary>
	uint GetGroupText(uint group);

	/// <summary>0x0080C2A4: the event record of an id (cdecl, one argument).</summary>
	uint GetEventRecord(uint id);

	/// <summary>0x00815590: stores an event record in the event table (thiscall, id and record, ret 8).</summary>
	void StoreEventRecord(uint table, uint id, uint record);

	/// <summary>0x007A6114: sets the scene refresh flag (no arguments).</summary>
	void RequestSceneRefresh();

	/// <summary>0x00717F08: notifies the interface about a player slot (cdecl, one argument).</summary>
	void NotifySlot(uint slot);

	/// <summary>0x007B41F4: notifies the scene about an event id (cdecl, one argument).</summary>
	void NotifyEvent(uint id);

	/// <summary>0x00692398: sends an event id to a player (thiscall on the player, one argument, ret 4).</summary>
	void SendPlayerEvent(uint player, uint id);

	/// <summary>0x00814298: plays a sound effect (cdecl, four arguments); returns <c>eax</c>.</summary>
	uint PlaySound(uint kind, uint first, uint second, uint third);

	/// <summary>0x00640FB4: constructs the window cursor object (thiscall, position and a float, ret 8).</summary>
	void ConstructWindowCursor(uint cursor, uint position, uint sizeBits);

	/// <summary>0x0061CDB0: a one-byte no-op taking two cdecl arguments.</summary>
	void Trace(uint first, uint second);

	/// <summary>0x0061CDB0: the same no-op taking two segment endpoints in locals and two colors (cdecl, four arguments).</summary>
	void TraceSegment(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second);

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (source matrix in <c>ecx</c>).</summary>
	void PushMatrixCopy(uint matrix);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix-stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00830AA0: transforms the point at <paramref name="point"/> by the matrix-stack head into <paramref name="destination"/> (<c>ecx</c> 0, point in <c>edx</c>, destination pushed, ret 4).</summary>
	void TransformPoint(uint point, uint destination);

	/// <summary>0x00830AA0: the same transform for a point held in a local, written back to the same local.</summary>
	void TransformLocalPoint(Span<uint> point);

	/// <summary>0x00829CC8: selects the model in <c>ecx</c>.</summary>
	void SelectModel(uint model);

	/// <summary>0x00835068: begins the node draw pass (no arguments).</summary>
	void BeginNodeDraw();

	/// <summary>0x00835090: draws the model node in <c>ecx</c>.</summary>
	void DrawNode(uint node);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x00835574: draws a model with a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame pushed, ret 4).</summary>
	void DrawMotionFrame(uint model, uint motion, uint frameBits);

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void EnableRenderState();

	/// <summary>0x00835078: ends the node draw pass (no arguments).</summary>
	void EndNodeDraw();
}

/// <summary>The offsets, globals and helpers the slot prompt objects share.</summary>
public static class SlotPromptLayout
{
	/// <summary>The matrix the prompt positions are built on.</summary>
	public const uint ViewMatrix = 0x00A21740;

	/// <summary>The four vectors (12 bytes each) transformed into the prompt anchor points.</summary>
	public const uint PointTable = 0x009C955C;

	/// <summary>The offset of the first anchor point (four vectors of 12 bytes) and of the four window slots.</summary>
	public const uint AnchorOffset = 0xC0, WindowOffset = 0xF0;

	/// <summary>The global that holds the local player slot.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The confirm button masks (controller and second controller binding).</summary>
	public const uint ConfirmMaskGlobal = 0x00A0F674, ChoiceMaskGlobal = 0x00A0F678;

	/// <summary>The controller record table: 80 bytes per controller.</summary>
	public const uint ControllerTable = 0x00AAE75C;

	/// <summary>The two flag globals the availability test reads.</summary>
	public const uint EnabledGlobal = 0x009C9558, SuppressedGlobal = 0x00AAB1F4;

	/// <summary>The table object and the shared resource released by <see cref="SlotPromptGlobals.Release"/>.</summary>
	public const uint ResourceGlobal = 0x00A8FCB8, TableGlobal = 0x00A8FCBC;

	/// <summary>Reads the function at vtable offset <paramref name="offset"/> of <paramref name="instance"/>.</summary>
	public static uint Slot(uint instance, uint offset, INativeMemory memory) => memory.ReadUInt32(memory.ReadUInt32(instance) + offset);

	/// <summary>Clears <paramref name="mask"/> from the word at <paramref name="address"/>.</summary>
	public static void ClearWordBits(uint address, ushort mask, INativeMemory memory) => memory.WriteUInt16(address, (ushort)(memory.ReadUInt16(address) & mask));
}

/// <summary>The deleting and plain destructors of the slot prompt objects with the vtables <c>0x00B35260</c> and <c>0x00B352C0</c>.</summary>
public static class SlotPromptDestructors
{
	/// <summary>The vtables of the two classes.</summary>
	public const uint FirstVtable = 0x00B35260, SecondVtable = 0x00B352C0;

	/// <summary>The 0x00668918 deleting destructor (thiscall, flags, ret 4): runs <see cref="DestroyFirst"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668918)]
	public static void DeleteFirst(uint instance, uint flags, INativeMemory memory, ISlotPromptHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyFirst(value, memory, host), host);

	/// <summary>The 0x0066893C destructor: stores the vtable and runs the slot prompt object destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066893C)]
	public static void DestroyFirst(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		memory.WriteUInt32(instance, FirstVtable);
		host.DestroySlotPromptObject(instance);
	}

	/// <summary>The 0x0066898C deleting destructor (thiscall, flags, ret 4): runs <see cref="DestroySecond"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066898C)]
	public static void DeleteSecond(uint instance, uint flags, INativeMemory memory, ISlotPromptHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroySecond(value, memory, host), host);

	/// <summary>The 0x006689B0 destructor: stores the vtable and runs the task object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006689B0)]
	public static void DestroySecond(uint instance, INativeMemory memory, ISlotPromptHost host) => NativeObjects.Destroy(instance, SecondVtable, memory, host);
}

/// <summary>The globals the slot prompt objects share and the confirm button test of their vtable slots 0x3C and 0x40.</summary>
public static class SlotPromptGlobals
{
	/// <summary>The 0x00668A00 release: frees the shared resource (releasing it first) and deletes the table object, clearing both globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668A00)]
	public static void Release(INativeMemory memory, ISlotPromptHost host)
	{
		uint resource = memory.ReadUInt32(SlotPromptLayout.ResourceGlobal);
		if (resource != 0)
		{
			host.ReleaseResource(resource);
			host.FreeBlock(memory.ReadUInt32(SlotPromptLayout.ResourceGlobal));
			memory.WriteUInt32(SlotPromptLayout.ResourceGlobal, 0);
		}

		uint table = memory.ReadUInt32(SlotPromptLayout.TableGlobal);
		if (table != 0)
			host.DeleteResource(table, 1);
		memory.WriteUInt32(SlotPromptLayout.TableGlobal, 0);
	}

	/// <summary>The 0x00668A44 vtable slot 0x3C (thiscall): whether the confirm button of the local controller is pressed; returns 1 or 0.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when pressed.</returns>
	[Original(0x00668A44)]
	public static uint IsConfirmPressed(INativeMemory memory, ISlotPromptHost host) => ConfirmPressed(host.GetControllerIndex(), memory, host);

	/// <summary>The 0x00668A8C vtable slot 0x40 (thiscall, controller index, ret 4): whether the confirm button of that controller is pressed; returns 1 or 0.</summary>
	/// <param name="controller">The controller index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when pressed.</returns>
	[Original(0x00668A8C)]
	public static uint IsConfirmPressedFor(uint controller, INativeMemory memory, ISlotPromptHost host) => ConfirmPressed(controller, memory, host);

	private static uint ConfirmPressed(uint controller, INativeMemory memory, ISlotPromptHost host)
	{
		uint record = unchecked(controller * 80 + SlotPromptLayout.ControllerTable);
		if (host.IsButtonPressed(record, memory.ReadUInt32(SlotPromptLayout.ConfirmMaskGlobal)) != 0)
			return 1;
		if (host.GetKeyboardProfile() != 0 && host.IsKeyboardActionPressed(host.GetKeyboardProfile(), 0xF) != 0)
			return 1;
		return 0;
	}
}

/// <summary>The slot prompt base object (vtable <c>0x00B34FC0</c>): the field entity with the prompt radius (+0xAC) and the cursor record (+0xB4).</summary>
public static class SlotPromptBaseObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34FC0;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9530;

	/// <summary>The vtable slot 5 the constructor calls with the set data record.</summary>
	public const uint SpawnSlotAddress = 0x00B34FD4;

	/// <summary>
	/// The 0x00668B74 constructor (thiscall, parent and set data record, ret 8): runs the field entity constructor, stores the vtable and descriptor, applies the record through vtable slot 5, sets the radius (+0xAC) to 10.0
	/// and creates the cursor record (+0xB4) from a 0xB4 byte allocation. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00668B74)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotPromptHost host)
	{
		host.ConstructFieldEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [spawn]);
		memory.WriteUInt32(instance + 0xAC, 0x41200000);
		memory.WriteUInt32(instance + 0xB0, 0);
		uint cursor = host.Allocate(0xB4);
		if (cursor != 0)
			host.ConstructCursor(cursor, instance + 0x38, instance, 1);
		memory.WriteUInt32(instance + 0xB4, cursor);
		memory.WriteUInt32(instance + 0xBC, 0);
		memory.WriteUInt16(instance + 0xB8, 0xFFFF);
		return instance;
	}

	/// <summary>
	/// The 0x00669550 vtable slot 0x38 (thiscall): whether the prompt may show. It fails when the tracked player (word +0xB8) is gone or excluded, when the enabled global is clear or the suppression global is set, when the player
	/// has a non-zero vtable slot 0x8C result or fails the second exclusion test; without a tracked player it succeeds unless the state (+0xBC) is 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the prompt may show, otherwise 0.</returns>
	[Original(0x00669550)]
	public static uint IsPromptAvailable(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		uint tracked = memory.ReadUInt16(instance + 0xB8);
		uint player = 0;
		if (tracked != 0xFFFF)
		{
			player = host.GetPlayer(tracked);
			if (player == 0 || host.IsPlayerExcluded(player) != 0)
				return 0;
		}

		if (memory.ReadUInt32(SlotPromptLayout.EnabledGlobal) == 0 || memory.ReadUInt32(SlotPromptLayout.SuppressedGlobal) != 0)
			return 0;
		if (player != 0)
		{
			if (host.CallVirtual(player, SlotPromptLayout.Slot(player, 0x8C, memory), []) != 0)
				return 0;
			return host.IsPlayerBlocked(player) == 0 ? 1u : 0u;
		}

		return memory.ReadUInt32(instance + 0xBC) != 1 ? 1u : 0u;
	}
}

/// <summary>The slot prompt object (vtable <c>0x00B35020</c>): one prompt window per player slot (+0xF0), each with an anchor point (+0xC0, 12 bytes apiece).</summary>
public static class SlotPromptObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35020;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9534;

	/// <summary>The debug trace records the draw makes and the lift added to the debug segment.</summary>
	public const uint LiftGlobal = 0x00939A54;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>
	/// The 0x00668AD8 constructor (thiscall, parent and set data record, ret 8): runs the base constructor, stores the vtable and descriptor and for each of the four slots transforms the anchor vector of the point table
	/// into the anchor point (+0xC0) and clears the window slot (+0xF0). Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00668AD8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotPromptHost host)
	{
		SlotPromptBaseObject.Construct(instance, parent, spawn, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		for (uint slot = 0; slot < 4; slot++)
		{
			host.PushMatrixCopy(SlotPromptLayout.ViewMatrix);
			host.TranslateMatrix(instance + 0x68);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformPoint(SlotPromptLayout.PointTable + slot * 12, instance + SlotPromptLayout.AnchorOffset + slot * 12);
			host.PopMatrix();
			memory.WriteUInt32(instance + SlotPromptLayout.WindowOffset + slot * 4, 0);
		}

		return instance;
	}

	/// <summary>
	/// The 0x00668C58 vtable slot 0x44 (thiscall): makes four trace calls, then for each slot rebuilds the anchor point and transforms a local point (0, 0, -3.0) through the anchor, raising it and the anchor by the lift
	/// float before tracing the segment between them and the anchor.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668C58)]
	public static void Draw(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		host.Trace(0x0013001C, 0x00936508);
		host.Trace(0x0013001D, 0x00936518);
		host.Trace(0x0013001E, 0x00936528);
		host.Trace(0x00130020, 0x00936538);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint anchor = instance + SlotPromptLayout.AnchorOffset + slot * 12;
			Span<uint> local = [0, 0, 0xC0400000];
			host.PushMatrixCopy(SlotPromptLayout.ViewMatrix);
			host.TranslateMatrix(instance + 0x68);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformPoint(SlotPromptLayout.PointTable + slot * 12, anchor);
			host.PopMatrix();
			host.PushMatrixCopy(SlotPromptLayout.ViewMatrix);
			host.TranslateMatrix(anchor);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x84));
			host.TransformLocalPoint(local);
			host.PopMatrix();
			double lift = F(memory.ReadUInt32(LiftGlobal));
			local[1] = BitConverter.SingleToUInt32Bits((float)((double)F(local[1]) + lift));
			Span<uint> top =
			[
				memory.ReadUInt32(anchor),
				BitConverter.SingleToUInt32Bits((float)(lift + F(memory.ReadUInt32(anchor + 4)))),
				memory.ReadUInt32(anchor + 8),
			];
			host.TraceSegment(top, local);
			host.Trace(anchor, 0x41700000);
		}
	}

	/// <summary>The 0x00668D9C vtable slot 0x0C (thiscall): releases the prompt window of each of the four slots through vtable slot 0x48.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668D9C)]
	public static void ReleaseAllSlots(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		for (uint slot = 0; slot < 4; slot++)
			host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x48, memory), [slot]);
	}

	/// <summary>
	/// The 0x00668DB8 vtable slot 0x12 (thiscall, slot, ret 4): releases the prompt window of the slot (the low word of the argument), flags the player's busy bit (+0x630 |= the confirm mask) and flushes the interface
	/// with 0 when the slot test passes for the local player, otherwise with 1. Nothing happens when the slot has no window.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The slot (low word used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668DB8)]
	public static void ReleaseSlot(uint instance, uint slot, INativeMemory memory, ISlotPromptHost host)
	{
		slot &= 0xFFFF;
		uint window = memory.ReadUInt32(instance + SlotPromptLayout.WindowOffset + slot * 4);
		if (window == 0)
			return;
		host.ReleaseWindow(window);
		memory.WriteUInt32(instance + SlotPromptLayout.WindowOffset + slot * 4, 0);
		uint player = host.GetPlayer(slot);
		if (player != 0)
			memory.WriteUInt32(player + 0x630, memory.ReadUInt32(player + 0x630) | memory.ReadUInt32(SlotPromptLayout.ConfirmMaskGlobal));
		host.FlushInterface(host.TestSlot(memory.ReadUInt32(SlotPromptLayout.PlayerSlotGlobal)) != 0 ? 0u : 1u);
	}

	/// <summary>
	/// The 0x00668E20 vtable slot 0x0D (thiscall, slot, ret 4): when the slot has no window, creates one from window record 0x35, sets its text (group 0xA, index 0x30), shows and lays it out, sets bits 0x10 and 0x40
	/// of its flag word (+0x84) and flushes the interface with 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The slot.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668E20)]
	public static void CreateSlot(uint instance, uint slot, INativeMemory memory, ISlotPromptHost host)
	{
		uint address = instance + SlotPromptLayout.WindowOffset + slot * 4;
		if (memory.ReadUInt32(address) != 0)
			return;
		memory.WriteUInt32(address, host.CreateWindow(host.GetWindowRecord(0x35), 1, slot));
		uint text = host.GetText(0xA, 0x30);
		host.SetWindowText(memory.ReadUInt32(address), text, 2, 0, 0xFFFFFFFF);
		host.ShowWindow(memory.ReadUInt32(address));
		host.LayoutWindow(memory.ReadUInt32(address));
		uint window = memory.ReadUInt32(address);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x10));
		window = memory.ReadUInt32(address);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x40));
		host.FlushInterface(0);
	}
}

/// <summary>The timed slot prompt object (vtable <c>0x00B35080</c>): the slot prompt object with a timer (+0x100) that counts through a table record, a model and its motion.</summary>
public static class SlotPromptTimedObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35080;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9538;

	/// <summary>The timer step float, and the two floats (0.0 and 2^32) that fix up a negative last frame index.</summary>
	public const uint StepGlobal = 0x00939A44, FrameFixupTable = 0x009399B0;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>
	/// The 0x00668EC8 constructor (thiscall, parent and set data record, ret 8): runs the base constructor, builds the four anchor points like <see cref="SlotPromptObject.Construct"/>,
	/// stores the vtable and descriptor, and loads the model (+0x104), motion (+0x108 and +0x10C) and resource (+0x110) from the table global; the timer (+0x100) starts at 0. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00668EC8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotPromptHost host)
	{
		SlotPromptBaseObject.Construct(instance, parent, spawn, memory, host);
		memory.WriteUInt32(instance, SlotPromptObject.Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SlotPromptObject.DescriptorGlobal));
		for (uint slot = 0; slot < 4; slot++)
		{
			host.PushMatrixCopy(SlotPromptLayout.ViewMatrix);
			host.TranslateMatrix(instance + 0x68);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.TransformPoint(SlotPromptLayout.PointTable + slot * 12, instance + SlotPromptLayout.AnchorOffset + slot * 12);
			host.PopMatrix();
			memory.WriteUInt32(instance + SlotPromptLayout.WindowOffset + slot * 4, 0);
		}

		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		uint model = host.GetTableEntry(memory.ReadUInt32(SlotPromptLayout.TableGlobal), 4);
		memory.WriteUInt32(instance + 0x104, model);
		uint motion = host.GetTableEntry(memory.ReadUInt32(SlotPromptLayout.TableGlobal), 5);
		memory.WriteUInt32(instance + 0x108, motion);
		uint track = host.GetTableMotion(memory.ReadUInt32(SlotPromptLayout.TableGlobal), 2);
		memory.WriteUInt32(instance + 0x100, 0);
		memory.WriteUInt32(instance + 0x10C, track);
		memory.WriteUInt32(instance + 0x110, memory.ReadUInt32(SlotPromptLayout.ResourceGlobal));
		return instance;
	}

	/// <summary>
	/// The 0x00668FFC vtable slot 1 (thiscall): advances the timer (+0x100) by the step float, wraps it to 0 when it passes the last frame index of the track record (+0x10C; its dword +4 minus one, with 2^32 added when
	/// negative), then runs <see cref="UpdateSelection"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00668FFC)]
	public static void Update(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		double timer = (double)F(memory.ReadUInt32(StepGlobal)) + F(memory.ReadUInt32(instance + 0x100));
		uint track = memory.ReadUInt32(instance + 0x10C);
		memory.WriteUInt32(instance + 0x100, BitConverter.SingleToUInt32Bits((float)timer));
		uint last = unchecked(memory.ReadUInt32(track + 4) - 1);
		double limit = (double)unchecked((int)last) + F(memory.ReadUInt32(FrameFixupTable + (last >> 31) * 4));
		if (!(limit >= timer))
			memory.WriteUInt32(instance + 0x100, 0);
		UpdateSelection(instance, memory, host);
	}

	/// <summary>
	/// The 0x00669394 vtable slot 2 (thiscall): when vtable slot 9 accepts (400.0, 20.0), draws the model (+0x110 as the model, +0x104 as the node, +0x108 and +0x10C as the motion at the timer frame +0x100) at the object
	/// position and heading inside a matrix push, with render state 0x1C off while the motion draws.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00669394)]
	public static void Draw(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		if (host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x24, memory), [0x43C80000, 0x41A00000]) == 0)
			return;
		host.SelectModel(memory.ReadUInt32(instance + 0x110));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BeginNodeDraw();
		host.DrawNode(memory.ReadUInt32(instance + 0x104));
		host.DisableRenderState();
		host.DrawMotionFrame(memory.ReadUInt32(instance + 0x108), memory.ReadUInt32(instance + 0x10C), memory.ReadUInt32(instance + 0x100));
		host.EnableRenderState();
		host.EndNodeDraw();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00669048 selection update. Outside the build mode 1 it follows the nearest player inside the radius (+0xAC) of the local player slot; in the build mode 1 it walks the four slots, keeping the window of each
	/// player inside the radius and releasing the others. The slot index is never 0xFFFF, so the original's test for that value never matches.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00669048)]
	public static void UpdateSelection(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		if (host.GetBuildMode() == 1)
		{
			UpdateEverySlot(instance, memory, host);
			return;
		}

		uint player = host.FindPlayerInRange(instance, memory.ReadUInt32(instance + 0xAC), memory.ReadUInt16(SlotPromptLayout.PlayerSlotGlobal));
		if (player == 0)
			memory.WriteUInt32(instance + 0xBC, 0);
		if (host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x38, memory), []) == 0)
		{
			uint held = memory.ReadUInt32(instance + 0xB0);
			if (held != 0)
			{
				host.ReleaseWindow(held);
				memory.WriteUInt32(instance + 0xB0, 0);
			}

			return;
		}

		uint cursor = memory.ReadUInt32(instance + 0xB0);
		if (cursor != 0)
		{
			SlotPromptLayout.ClearWordBits(cursor + 8, 0xFFFB, memory);
			cursor = memory.ReadUInt32(instance + 0xB0);
			SlotPromptLayout.ClearWordBits(cursor + 8, 0xFFEF, memory);
		}

		if (player == 0)
		{
			memory.WriteUInt32(instance + 0xBC, 0);
			host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x30, memory), []);
			return;
		}

		uint local = memory.ReadUInt32(SlotPromptLayout.PlayerSlotGlobal);
		host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x34, memory), [local]);
		if (host.IsPlayerActive(player) == 0)
			return;
		if (host.IsButtonPressed(ControllerRecord(host.GetPlayerController(player)), memory.ReadUInt32(SlotPromptLayout.ChoiceMaskGlobal)) != 0)
		{
			memory.WriteUInt32(instance + 0xBC, 1);
			host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x30, memory), []);
			return;
		}

		uint second = host.GetPlayerController(player);
		if (host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x40, memory), [second]) != 0)
			host.ApplyPlayerChoice(memory.ReadUInt16(player + 0x1C), instance + SlotPromptLayout.AnchorOffset, memory.ReadUInt32(instance + 0x84));
	}

	private static uint ControllerRecord(uint controller) => unchecked(controller * 80 + SlotPromptLayout.ControllerTable);

	private static void UpdateEverySlot(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		for (uint slot = 0; slot < 4; slot++)
		{
			float radius = F(memory.ReadUInt32(instance + 0xAC));
			uint candidate = host.GetPlayer(slot);
			if (candidate != 0)
			{
				double distance = host.PlanarDistanceSquared(instance + 0x38, candidate + 0x38);
				if (!((double)radius * radius > distance) || host.IsPlayerExcluded(candidate) == 1)
					candidate = 0;
			}

			if (candidate == 0)
				memory.WriteUInt32(instance + 0xBC, 0);
			uint tracked = host.GetPlayer(slot);
			uint windowAddress = instance + SlotPromptLayout.WindowOffset + slot * 4;
			if (tracked != 0 && host.IsPlayerExcluded(tracked) == 0 && memory.ReadUInt32(SlotPromptLayout.EnabledGlobal) != 0
				&& memory.ReadUInt32(SlotPromptLayout.SuppressedGlobal) == 0
				&& host.CallVirtual(tracked, SlotPromptLayout.Slot(tracked, 0x8C, memory), []) == 0 && host.IsPlayerBlocked(tracked) == 0)
			{
				uint window = memory.ReadUInt32(windowAddress);
				if (window != 0)
				{
					SlotPromptLayout.ClearWordBits(window + 8, 0xFFFB, memory);
					SlotPromptLayout.ClearWordBits(memory.ReadUInt32(windowAddress) + 8, 0xFFEF, memory);
				}

				if (candidate == 0)
				{
					memory.WriteUInt32(instance + 0xBC, 0);
					host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x48, memory), [slot]);
					continue;
				}

				host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x34, memory), [memory.ReadUInt16(candidate + 0x1C)]);
				if (host.IsPlayerActive(candidate) == 0)
					continue;
				if (host.IsButtonPressed(ControllerRecord(host.GetPlayerController(candidate)), memory.ReadUInt32(SlotPromptLayout.ChoiceMaskGlobal)) != 0)
				{
					memory.WriteUInt32(instance + 0xBC, 1);
					host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x48, memory), [slot]);
					return;
				}

				uint second = host.GetPlayerController(candidate);
				if (host.CallVirtual(instance, SlotPromptLayout.Slot(instance, 0x40, memory), [second]) != 0)
					host.ApplyPlayerChoice(memory.ReadUInt16(candidate + 0x1C), instance + SlotPromptLayout.AnchorOffset, memory.ReadUInt32(instance + 0x84));
				continue;
			}

			uint stale = memory.ReadUInt32(windowAddress);
			if (stale != 0)
			{
				host.ReleaseWindow(stale);
				memory.WriteUInt32(windowAddress, 0);
			}
		}
	}
}

/// <summary>The task slot prompt object (vtable <c>0x00B35140</c>): a prompt that shows one window (+0xB0) for the local player and tracks an event.</summary>
public static class SlotPromptTaskObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35140;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C9540;

	/// <summary>The globals the event handlers use: the last event id, the event table, and the scene event slot.</summary>
	public const uint LastEventGlobal = 0x00AAFCA0, EventTable = 0x00AC9D4C, SceneEventGlobal = 0x00AC9D58;

	/// <summary>The text record the window shows when the client mode flag is 1.</summary>
	public const uint FallbackText = 0x00A48BA0;

	/// <summary>
	/// The 0x006696A4 constructor (thiscall, parent and set data record, ret 8): runs the base constructor at 0x0066982C, stores the vtable and descriptor, clears the cursor words (+0xC8 and +0xCC) and folds the mode
	/// word (+0x8C) to 0 or 1 keeping its sign. In the client mode 1 with a zero mode it sets bit 0 of the flag word and returns. Otherwise it loads the table words (+0xD0..+0xDC) and, in the build mode 1, creates the
	/// 0xE8 byte window cursor at +0xC4 (0 in other modes). Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="spawn">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006696A4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISlotPromptHost host)
	{
		host.ConstructTaskBase(instance, parent, spawn);
		int mode = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		memory.WriteUInt32(instance + 0xCC, 0);
		int sign = mode >> 31;
		int folded = ((((mode ^ sign) - sign) & 1) ^ sign) - sign;
		memory.WriteUInt32(instance + 0x8C, unchecked((uint)folded));
		if (host.GetClientMode() == 1 && memory.ReadUInt32(instance + 0x8C) == 0)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return instance;
		}

		memory.WriteUInt32(instance + 0xD0, host.GetTableEntry(memory.ReadUInt32(SlotPromptLayout.TableGlobal), 0));
		memory.WriteUInt32(instance + 0xD4, host.GetTableEntry(memory.ReadUInt32(SlotPromptLayout.TableGlobal), 1));
		memory.WriteUInt32(instance + 0xD8, host.GetTableMotion(memory.ReadUInt32(SlotPromptLayout.TableGlobal), 0));
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(SlotPromptLayout.ResourceGlobal));
		if (host.GetBuildMode() != 1)
		{
			memory.WriteUInt32(instance + 0xC4, 0);
			return instance;
		}

		uint cursor = host.New(0xE8);
		if (cursor != 0)
			host.ConstructWindowCursor(cursor, instance + 0x38, 0x41A00000);
		memory.WriteUInt32(instance + 0xC4, cursor);
		return instance;
	}

	/// <summary>
	/// The 0x00669410 vtable slot 0x0D (thiscall, slot, ret 4): when no window exists (+0xB0), creates one from window record 0x35 with the slot, sets its text (the fallback record in the client mode 1, otherwise the text of the
	/// event group of +0xC0), shows and lays it out, sets bits 0x10 and 0x40 of its flag word, stores the slot word (+0xB8), clears the busy mask (+0x630) of that player and flushes the interface with 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The slot.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00669410)]
	public static void CreateWindow(uint instance, uint slot, INativeMemory memory, ISlotPromptHost host)
	{
		if (memory.ReadUInt32(instance + 0xB0) != 0)
			return;
		memory.WriteUInt32(instance + 0xB0, host.CreateWindow(host.GetWindowRecord(0x35), 1, slot));
		uint text = host.GetClientMode() == 1 ? FallbackText : host.GetGroupText(host.GetEventGroup(memory.ReadUInt32(instance + 0xC0)));
		host.SetWindowText(memory.ReadUInt32(instance + 0xB0), text, 2, 0, 0xFFFFFFFF);
		host.ShowWindow(memory.ReadUInt32(instance + 0xB0));
		host.LayoutWindow(memory.ReadUInt32(instance + 0xB0));
		uint window = memory.ReadUInt32(instance + 0xB0);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x10));
		window = memory.ReadUInt32(instance + 0xB0);
		memory.WriteUInt16(window + 0x84, (ushort)(memory.ReadUInt16(window + 0x84) | 0x40));
		uint word = (ushort)slot;
		memory.WriteUInt16(instance + 0xB8, (ushort)word);
		uint player = host.GetPlayer(word);
		if (player != 0)
			memory.WriteUInt32(player + 0x630, memory.ReadUInt32(player + 0x630) & ~memory.ReadUInt32(SlotPromptLayout.ConfirmMaskGlobal));
		host.FlushInterface(0);
	}

	/// <summary>
	/// The 0x00669508 vtable slot 0x38 (thiscall): in the build mode 1 it fails (returns 0) as soon as one of the four player slots holds an excluded player; otherwise it returns the result of
	/// <see cref="SlotPromptBaseObject.IsPromptAvailable"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The availability.</returns>
	[Original(0x00669508)]
	public static uint IsPromptAvailable(uint instance, INativeMemory memory, ISlotPromptHost host)
	{
		if (host.GetBuildMode() == 1)
		{
			for (uint slot = 0; slot < 4; slot++)
			{
				uint player = host.GetPlayer(slot);
				if (player != 0 && host.IsPlayerExcluded(player) != 0)
					return 0;
			}
		}

		return SlotPromptBaseObject.IsPromptAvailable(instance, memory, host);
	}

	/// <summary>
	/// The 0x006695DC event handler (cdecl, record): does nothing when the record's signed word +4 equals the last event id; otherwise stores the record in the event table, requests a scene refresh, notifies the interface and
	/// the scene and sends the scene event to the local player when that player exists.
	/// </summary>
	/// <param name="record">The event record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006695DC)]
	public static void HandleEvent(uint record, INativeMemory memory, ISlotPromptHost host)
	{
		uint id = unchecked((uint)(short)memory.ReadUInt16(record + 4));
		if (id == memory.ReadUInt32(LastEventGlobal))
			return;
		uint eventRecord = host.GetEventRecord(id);
		host.StoreEventRecord(EventTable, unchecked((uint)(short)memory.ReadUInt16(record + 4)), eventRecord);
		SendSceneEvent(memory, host);
	}

	/// <summary>The 0x00669644 vtable slot 0x44 (thiscall, argument, ret 4): runs <see cref="ShowEvent"/> with the same argument.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>eax</c> of <see cref="ShowEvent"/>.</returns>
	[Original(0x00669644)]
	public static uint ForwardShowEvent(uint instance, uint argument, INativeMemory memory, ISlotPromptHost host) => ShowEvent(instance, argument, memory, host);

	/// <summary>
	/// The 0x00669650 event display (thiscall, argument, ret 4): stores the object's event id (+0xC0) in the event table, requests a scene refresh, notifies the scene, sends the scene event to the object in the argument and
	/// plays sound kind 6. Returns the sound call's <c>eax</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The object that receives the scene event.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns><c>eax</c> of the sound call.</returns>
	[Original(0x00669650)]
	public static uint ShowEvent(uint instance, uint argument, INativeMemory memory, ISlotPromptHost host)
	{
		uint id = memory.ReadUInt32(instance + 0xC0);
		host.StoreEventRecord(EventTable, id, host.GetEventRecord(id));
		host.RequestSceneRefresh();
		host.NotifyEvent(memory.ReadUInt32(SceneEventGlobal));
		host.SendPlayerEvent(argument, memory.ReadUInt32(SceneEventGlobal));
		return host.PlaySound(6, 0, 0, 0);
	}

	private static void SendSceneEvent(INativeMemory memory, ISlotPromptHost host)
	{
		host.RequestSceneRefresh();
		host.NotifySlot(memory.ReadUInt32(SlotPromptLayout.PlayerSlotGlobal));
		host.NotifyEvent(memory.ReadUInt32(SceneEventGlobal));
		uint player = host.GetPlayer(memory.ReadUInt32(SlotPromptLayout.PlayerSlotGlobal));
		if (player != 0)
			host.SendPlayerEvent(player, memory.ReadUInt32(SceneEventGlobal));
	}
}
