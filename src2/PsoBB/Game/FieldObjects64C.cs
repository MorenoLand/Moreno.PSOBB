using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the field objects at 0x0064CB44..0x0064D9AC: a large prop actor (+0x1CC/+0xB0/+0x1C8 held objects), the
/// two-model toggle prop (vtable <c>0x00B304C8</c>) with its shared model set, five sibling classes that embed an ambient fade member
/// at +0x348, and two shared stage resource slot pairs.
/// </summary>
public interface IFieldObjects64CHost : INativeObjectHost
{
	/// <summary>0x0061CDB0: the trace nullsub, called with three cdecl arguments.</summary>
	void TraceThree(uint channel, uint format, uint value);

	/// <summary>0x0061CDB0: the trace nullsub, called with two cdecl arguments.</summary>
	void TraceTwo(uint channel, uint format);

	/// <summary>0x0061CDB0: the trace nullsub, called with the object in <c>ecx</c> and no arguments.</summary>
	void TraceThis(uint instance);

	/// <summary>0x0073D160: releases the object held at +0x1CC (held object in <c>ecx</c>).</summary>
	void ReleaseHeldObject1CC(uint held);

	/// <summary>0x007127B0: releases a held object (held object in <c>ecx</c>).</summary>
	void ReleaseHeldObject(uint held);

	/// <summary>0x00718048: begins a scope for the local player index (cdecl, one argument).</summary>
	void BeginPlayerScope(uint playerIndex);

	/// <summary>0x00717D48: flushes the current player scope (no arguments).</summary>
	void FlushPlayerScope();

	/// <summary>0x00717ED8: ends the scope for the local player index (cdecl, one argument).</summary>
	void EndPlayerScope(uint playerIndex);

	/// <summary>0x0068D5A8: the player character at a slot index, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA50: the squared planar (XZ) distance between two position vectors (cdecl, float in <c>st0</c>).</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0078EA2C: the squared 3D distance between two position vectors (cdecl, float in <c>st0</c>).</summary>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x006854A8: applies a value to a player character (player in <c>ecx</c>, one argument, ret 4).</summary>
	void ApplyPlayerValue(uint player, int value);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextureList(uint list);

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

	/// <summary>0x0082DBAC: begins the overlay pass of a model draw (no arguments).</summary>
	void BeginModelOverlay();

	/// <summary>0x0082DAB0: ends the overlay pass of a model draw (no arguments).</summary>
	void EndModelOverlay();

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x00830DF8: applies draw flags to a model record (record in <c>ecx</c>, flags in <c>edx</c>).</summary>
	void ApplyModelDrawFlags(uint record, uint flags);

	/// <summary>0x00835F78: prepares the held object's draw (called with a zero <c>ecx</c>, no arguments).</summary>
	void PrepareHeldDraw();

	/// <summary>0x0083603C: finishes the held object's draw (no arguments).</summary>
	void FinishHeldDraw();

	/// <summary>0x005B8610: the entry at an index of a model set (set in <c>ecx</c>, one argument, ret 4).</summary>
	uint GetModelSetEntry(uint set, int index);

	/// <summary>0x005B7A84: constructs a model set (set in <c>ecx</c>, five arguments, ret 20).</summary>
	void ConstructModelSet(uint set, uint count, uint source, uint first, uint second, uint third);

	/// <summary>0x0066F3D4: creates the object a model set entry plays through from a kind, a model and a word (cdecl, three arguments).</summary>
	uint CreateEntryPlayer(int kind, uint model, uint word);

	/// <summary>0x008009DC: loads the texture list described by a record (cdecl, one argument).</summary>
	uint LoadTextureList(uint record);

	/// <summary>0x008581C5: the operator new of the original runtime (cdecl, one argument); zero on failure.</summary>
	uint AllocateWithOperatorNew(int size);

	/// <summary>0x00807AC0: the operation mode (cdecl, no arguments).</summary>
	uint GetOperationMode();

	/// <summary>0x00829DE0: releases a texture list entry (entry in <c>ecx</c>).</summary>
	void ReleaseTextureList(uint list);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	void FreeTextureList(uint list);

	/// <summary>0x004066A8: deletes a model set (set in <c>ecx</c>, one argument, ret 4).</summary>
	void DeleteModelSet(uint set, int flags);

	/// <summary>0x0081A2B0: refreshes a resource slot (cdecl, four arguments).</summary>
	void RefreshResourceSlot(uint slot, uint size, uint first, uint mode);

	/// <summary>0x0065FDA0: the field object base destructor (thiscall).</summary>
	void DestroyFieldObjectBase(uint instance);

	/// <summary>0x0065FDF0: the field object base step (thiscall).</summary>
	void StepFieldObjectBase(uint instance);

	/// <summary>0x0065FEEC: the field object base reinitialization (thiscall).</summary>
	void ResetFieldObjectBase(uint instance);

	/// <summary>0x0065FE18: the field object base constructor (thiscall, two arguments, ret 8).</summary>
	void ConstructFieldObjectBase(uint instance, uint parent, uint spawn);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's collider buffers (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: initializes the collider set from the record of 11 dwords at <paramref name="record"/> (thiscall, two arguments, ret 8).</summary>
	void InitializeColliderRecord(uint instance, uint record, int count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x006946A8: applies a lock value to an entity (cdecl, two arguments).</summary>
	void ApplyEntityLock(uint instance, int value);

	/// <summary>0x006111BC: destroys the embedded ambient fade member (member in <c>ecx</c>).</summary>
	void DestroyFadeMember(uint member);

	/// <summary>0x0061132C: steps the embedded ambient fade member (member in <c>ecx</c>).</summary>
	void StepFadeMember(uint member);

	/// <summary>0x006113A0: whether the fade member's view contains the point (member in <c>ecx</c>, one argument, ret 4).</summary>
	uint FadeMemberContains(uint member, uint point);

	/// <summary>0x00611374: whether the fade member is still visible (member in <c>ecx</c>).</summary>
	uint FadeMemberVisible(uint member);

	/// <summary>0x0083DDC4: consumes a block of locals whose last three dwords hold a position vector (cdecl, one pointer argument); <paramref name="vector"/> is those three dwords.</summary>
	void ProcessPositionBlock(ReadOnlySpan<uint> vector);

	/// <summary>0x00770660: the destructor of the base the fade holder classes share (thiscall).</summary>
	void DestroyFadeHolderBase(uint instance);
}

/// <summary>
/// The large prop actor helpers: the held objects at +0x1CC, +0xB0 and +0x1C8, the state at +0xC0 (14 is the idle state), the slot id at +0x88
/// and the countdown at +0x1D8.
/// </summary>
public static class PropActorHelpers
{
	/// <summary>The global holding the local player index.</summary>
	public const uint LocalPlayerIndexGlobal = 0x00A9C4F4;

	/// <summary>The global holding the value a player's +0x3F0 must equal for the proximity check.</summary>
	public const uint PlayerLevelGlobal = 0x00AAFCA0;

	/// <summary>The global holding the texture list the prop draws with.</summary>
	public const uint TextureListGlobal = 0x00A8F430;

	/// <summary>The global holding the scene whose model set (+0x42C) and motion set (+0x430) the prop draws.</summary>
	public const uint SceneGlobal = 0x00A8F434;

	/// <summary>The global holding the field camera whose position vector sits at +0x178.</summary>
	public const uint FieldCameraGlobal = 0x00A48A54;

	/// <summary>The squared distance beyond which the idle-state prop is not drawn (160000.0).</summary>
	public const uint DrawRangeGlobal = 0x00936584;

	/// <summary>The first of the three tuning floats the reset at 0x0064CD74 stores.</summary>
	public const uint TuningGlobal = 0x00A8F528;

	/// <summary>
	/// The 0x0064CB44 release (thiscall): releases the held objects at +0x1CC, +0xB0 and +0x1C8, clearing each field, then runs the player scope
	/// begin, flush and end calls with the local player index.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CB44)]
	public static void ReleaseHeldObjects(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint held = memory.ReadUInt32(instance + 0x1CC);
		if (held != 0)
		{
			host.ReleaseHeldObject1CC(held);
			memory.WriteUInt32(instance + 0x1CC, 0);
		}
		held = memory.ReadUInt32(instance + 0xB0);
		if (held != 0)
		{
			host.ReleaseHeldObject(held);
			memory.WriteUInt32(instance + 0xB0, 0);
		}
		held = memory.ReadUInt32(instance + 0x1C8);
		if (held != 0)
		{
			host.ReleaseHeldObject(held);
			memory.WriteUInt32(instance + 0x1C8, 0);
		}
		host.BeginPlayerScope(memory.ReadUInt32(LocalPlayerIndexGlobal));
		host.FlushPlayerScope();
		host.EndPlayerScope(memory.ReadUInt32(LocalPlayerIndexGlobal));
	}

	/// <summary>
	/// The 0x0064CBB4 proximity check (thiscall, one float argument, ret 4): the local player when its +0x3F0 equals the global at 0x00AAFCA0 and
	/// the squared planar distance to it is below the radius squared in double precision, else zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="radius">The radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The player, or zero.</returns>
	[Original(0x0064CBB4)]
	public static uint FindPlayerWithin(uint instance, float radius, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt32(LocalPlayerIndexGlobal));
		if (player == 0 || memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(PlayerLevelGlobal))
			return 0;
		float distance = host.PlanarDistanceSquared(instance + 0x38, player + 0x38);
		return (double)radius * radius > distance ? player : 0;
	}

	/// <summary>
	/// The 0x0064CC10 mark (thiscall, one argument, ret 4): applies -1 to the player at the slot index, sets bit 0x20000 of its flags (+0x30) and
	/// starts the countdown at +0x1D8 at 300.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The player slot index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CC10)]
	public static void MarkPlayer(uint instance, uint slot, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(slot);
		if (player == 0)
			return;
		host.ApplyPlayerValue(player, -1);
		memory.WriteUInt32(player + 0x30, memory.ReadUInt32(player + 0x30) | 0x20000);
		memory.WriteUInt32(instance + 0x1D8, 0x12C);
	}

	/// <summary>
	/// The 0x0064CC4C draw (thiscall): in state 14 it is skipped when the squared planar distance from the field camera exceeds the range at
	/// 0x00936584, otherwise when vtable slot 9 refuses (200.0, 40.0); it then draws the scene's model +0xC8 of its model set and a posed overlay model
	/// at the object position and heading.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CC4C)]
	public static void Draw(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0xC0) == 0xE)
		{
			float distance = host.PlanarDistanceSquared(memory.ReadUInt32(FieldCameraGlobal) + 0x178, instance + 0x38);
			if (distance > FieldObjectMath.ReadSingle(memory, DrawRangeGlobal))
				return;
		}
		else if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43C80000, 0x42200000]) == 0)
		{
			return;
		}
		host.BindTextureList(memory.ReadUInt32(TextureListGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(SceneGlobal) + 0x42C) + 0xC8));
		host.BeginModelOverlay();
		uint scene = memory.ReadUInt32(SceneGlobal);
		uint models = memory.ReadUInt32(scene + 0x42C);
		uint motions = memory.ReadUInt32(scene + 0x430);
		host.DrawPosedModel(memory.ReadUInt32(models + 8), memory.ReadUInt32(motions + 0x2C), memory.ReadUInt32(instance + 0xC8));
		host.EndModelOverlay();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0064CD10 slot selection (thiscall): stores the id at +0x88 into +0x1D0 when it is in 0..255 (otherwise -1), traces the original id
	/// at +0x84 unless the operation mode is non-zero, then traces the stored slot.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CD10)]
	public static void SelectSlot(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int id = unchecked((int)memory.ReadUInt32(instance + 0x88));
		memory.WriteUInt32(instance + 0x1D0, id >= 0 && id <= 0xFF ? unchecked((uint)id) : 0xFFFFFFFF);
		if (host.GetOperationMode() == 0)
			host.TraceThree(0x130020, 0x009365B8, memory.ReadUInt32(instance + 0x84));
		host.TraceThree(0x130021, 0x00931930, memory.ReadUInt32(instance + 0x1D0));
	}

	/// <summary>The 0x0064CD74 reset: stores the tuning floats 1.0, 8.0 and 1.5 at 0x00A8F528, 0x00A8F52C and 0x00A8F530.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0064CD74)]
	public static void ResetTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}
}

/// <summary>Float and word access the field object ports share.</summary>
internal static class FieldObjectMath
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The truncating <c>fistp</c> of the original: an indefinite result (0x80000000) for NaN and values outside the int range.</summary>
	public static int TruncateToInt32(float value) =>
		float.IsNaN(value) || value >= 2147483648f || value < -2147483648f ? int.MinValue : (int)value;
}

/// <summary>
/// The two-model toggle prop (vtable <c>0x00B304C8</c>): +0x88 is its model choice (0 or 1), +0xBC its model from the shared model set, +0xC4
/// the player object of the same choice and +0xC0 the player's frame counter. The shared model set, texture list and player objects live at
/// 0x00A8F568..0x00A8F57C.
/// </summary>
public static class ToggleModelProp
{
	/// <summary>The vtable of the prop.</summary>
	public const uint Vtable = 0x00B304C8;

	/// <summary>The table of signed model indices (words) the choice at +0x88 selects from.</summary>
	public const uint ChoiceTable = 0x00936610;

	/// <summary>The table of the two player objects (0x00A8F568, 0x00A8F56C) and a spare slot.</summary>
	public const uint PlayerTable = 0x00A8F568;

	/// <summary>The word the player draw call passes (low 16 bits of the dword at 0x00A8F574).</summary>
	public const uint PlayerWordGlobal = 0x00A8F574;

	/// <summary>The shared texture list.</summary>
	public const uint TextureListGlobal = 0x00A8F578;

	/// <summary>The shared model set.</summary>
	public const uint ModelSetGlobal = 0x00A8F57C;

	/// <summary>The global holding the parent task the factory constructs under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global the constructor copies into +4.</summary>
	public const uint TypeGlobal = 0x009C7358;

	/// <summary>The collider record the constructor registers (11 dwords).</summary>
	public const uint ColliderRecord = 0x009C735C;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0xC8;

	/// <summary>The first of the three tuning floats the reset at 0x0064D210 stores.</summary>
	public const uint TuningGlobal = 0x00A8F55C;

	private const uint ColliderRecordA = 0x009C7348;
	private const uint ColliderRecordB = 0x009C732C;
	private const uint TextureRecordA = 0x00936678;
	private const uint TextureRecordB = 0x00936690;

	/// <summary>
	/// The 0x0064CD94 deleting destructor (thiscall, one argument, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CD94)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFieldObjects64CHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0064CDB8 destructor: stores <see cref="Vtable"/>, unregisters the entity, releases the colliders and runs the field object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CDB8)]
	public static void Destroy(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldObjectBase(instance);
	}

	/// <summary>
	/// The 0x0064CE20 step (vtable slot): traces, applies -1 to the entity lock when the player object at +0xB4 exists, then adds the step float at
	/// 0x0093661C to the frame counter at +0xC0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CE20)]
	public static void StepTraced(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.TraceThis(instance);
		if (memory.ReadUInt32(instance + 0xB4) != 0)
			host.ApplyEntityLock(instance, -1);
		AdvanceCounter(instance, memory);
	}

	/// <summary>The 0x0064CE54 step (vtable slot): runs the field object base step, then adds the step float at 0x0093661C to the frame counter at +0xC0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CE54)]
	public static void StepBase(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.StepFieldObjectBase(instance);
		AdvanceCounter(instance, memory);
	}

	private static void AdvanceCounter(uint instance, INativeMemory memory) =>
		FieldObjectMath.WriteSingle(memory, instance + 0xC0,
			(float)((double)FieldObjectMath.ReadSingle(memory, 0x0093661C) + FieldObjectMath.ReadSingle(memory, instance + 0xC0)));

	/// <summary>
	/// The 0x0064CE74 gated draw (thiscall): draws through <see cref="Draw"/> when vtable slot 9 accepts (200.0, 20.0).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CE74)]
	public static void DrawGated(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43C80000, 0x41A00000]) != 0)
			Draw(instance, memory, host);
	}

	/// <summary>
	/// The 0x0064CE98 draw: with the model at +0xBC, binds the shared texture list and places the matrix at the object position and heading; a choice
	/// whose table word is 1 also drives the player object at +0xC4 (frame from the counter at +0xC0 truncated to 16 bits) and draws the model's
	/// second record and overlay, otherwise only the model. Reads the choice table out of bounds for a choice outside its words.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CE98)]
	public static void Draw(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0xBC) == 0)
			return;
		host.BindTextureList(memory.ReadUInt32(TextureListGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint choice = memory.ReadUInt32(instance + 0x88);
		if (ReadChoiceWord(choice, memory) == 1)
		{
			uint player = memory.ReadUInt32(instance + 0xC4);
			if (player != 0)
			{
				uint vtable = memory.ReadUInt32(player);
				int frame = FieldObjectMath.TruncateToInt32(FieldObjectMath.ReadSingle(memory, instance + 0xC0));
				host.CallVirtual(player, memory.ReadUInt32(vtable + 4), [0, unchecked((uint)(int)(short)frame)]);
				player = memory.ReadUInt32(instance + 0xC4);
			}
			if (player != 0)
			{
				host.PrepareHeldDraw();
				ushort word = memory.ReadUInt16(PlayerWordGlobal);
				player = memory.ReadUInt32(instance + 0xC4);
				host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0xC), [word]);
			}
			host.TranslateMatrix(memory.ReadUInt32(instance + 0xBC) + 8);
			uint model = memory.ReadUInt32(instance + 0xBC);
			host.ApplyModelDrawFlags(model + 0x14, memory.ReadUInt32(model) & 0x20);
			host.DrawModel(memory.ReadUInt32(instance + 0xBC));
			model = memory.ReadUInt32(instance + 0xBC);
			if (memory.ReadUInt32(model + 0x2C) != 0)
			{
				host.BeginModelOverlay();
				host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(instance + 0xBC) + 0x2C));
				host.EndModelOverlay();
			}
			player = memory.ReadUInt32(instance + 0xC4);
			if (player != 0)
			{
				host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0x10), []);
				host.FinishHeldDraw();
			}
		}
		else
		{
			host.DrawModel(memory.ReadUInt32(instance + 0xBC));
		}
		host.PopMatrix();
	}

	private static short ReadChoiceWord(uint choice, INativeMemory memory) => unchecked((short)memory.ReadUInt16(ChoiceTable + choice * 2));

	/// <summary>
	/// The 0x0064CFC0 reinitialization: runs the field object base reset, reduces the choice at +0x88 to 0, 1 or -1 (its parity with the sign kept),
	/// and fetches the model of the shared model set at the choice's table word into +0xBC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064CFC0)]
	public static void Reinitialize(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ResetFieldObjectBase(instance);
		int choice = unchecked((int)memory.ReadUInt32(instance + 0x88));
		int sign = choice >> 31;
		choice = unchecked((((choice ^ sign) - sign) & 1) ^ sign) - sign;
		memory.WriteUInt32(instance + 0x88, unchecked((uint)choice));
		short index = ReadChoiceWord(unchecked((uint)choice), memory);
		memory.WriteUInt32(instance + 0xBC, host.GetModelSetEntry(memory.ReadUInt32(ModelSetGlobal), index));
		host.TraceTwo(0x130021, 0x009314C8);
	}

	/// <summary>
	/// The 0x0064D010 release of the shared resources: deletes the two player objects (0x00A8F56C, then 0x00A8F568) that exist, then releases and
	/// clears the texture list and the model set.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D010)]
	public static void ReleaseSharedResources(INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint slot = PlayerTable + 4; ; slot -= 4)
		{
			uint player = memory.ReadUInt32(slot);
			if (player != 0)
			{
				host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player)), [1]);
				memory.WriteUInt32(slot, 0);
			}
			if (slot == PlayerTable)
				break;
		}
		uint list = memory.ReadUInt32(TextureListGlobal);
		if (list != 0)
		{
			host.ReleaseTextureList(list);
			host.FreeTextureList(memory.ReadUInt32(TextureListGlobal));
			memory.WriteUInt32(TextureListGlobal, 0);
		}
		uint set = memory.ReadUInt32(ModelSetGlobal);
		if (set != 0)
		{
			host.DeleteModelSet(set, 1);
			memory.WriteUInt32(ModelSetGlobal, 0);
		}
	}

	/// <summary>The 0x0064D080 factory (cdecl, one argument): allocates the object, runs <see cref="Construct"/> under the parent at 0x00ACA350 and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation fails.</returns>
	[Original(0x0064D080)]
	public static uint Create(uint spawn, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0064D0FC constructor (thiscall, two arguments, ret 8): clamps the choice at +0x88 to 0 or 1; with the shared model set it fetches the
	/// model and player object of the choice, registers the collider record and sets the counter state, otherwise only marks the task word at +8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0064D0FC)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldObjectBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobal));
		int choice = unchecked((int)memory.ReadUInt32(instance + 0x88));
		choice = choice > 0 ? 1 : 0;
		memory.WriteUInt32(instance + 0x88, unchecked((uint)choice));
		uint set = memory.ReadUInt32(ModelSetGlobal);
		if (set == 0)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return instance;
		}
		memory.WriteUInt32(instance + 0xBC, host.GetModelSetEntry(set, ReadChoiceWord(unchecked((uint)choice), memory)));
		uint slot = memory.ReadUInt16(ChoiceTable + memory.ReadUInt32(instance + 0x88) * 2);
		memory.WriteUInt32(instance + 0xC4, memory.ReadUInt32(PlayerTable + slot * 4));
		host.InitializeColliderRecord(instance, ColliderRecord, 1);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0x98, 3);
		memory.WriteUInt32(instance + 0xC0, 0);
		return instance;
	}

	/// <summary>The 0x0064D210 reset: stores the tuning floats 1.0, 8.0 and 1.5 at 0x00A8F55C, 0x00A8F560 and 0x00A8F564.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0064D210)]
	public static void ResetTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>
	/// The 0x0064D230 loader of the shared resources: operation modes 0x17..0x1D, 0x22 and 0x23 build the model set and texture list of the first
	/// record pair (word 0), every other mode those of the second (word 1); it then creates the two player objects from the entries 1 and 0 of the set.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D230)]
	public static void LoadSharedResources(INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint offset = unchecked(host.GetOperationMode() - 0x17);
		bool first = offset <= 0xC && (offset <= 6 || offset >= 11);
		uint set = host.AllocateWithOperatorNew(0x440);
		if (set != 0)
			host.ConstructModelSet(set, 5, first ? ColliderRecordA : ColliderRecordB, 0, 0, 0);
		memory.WriteUInt32(ModelSetGlobal, set);
		memory.WriteUInt32(TextureListGlobal, host.LoadTextureList(first ? TextureRecordA : TextureRecordB));
		memory.WriteUInt16(PlayerWordGlobal, first ? (ushort)0 : (ushort)1);
		memory.WriteUInt32(PlayerTable, 0);
		memory.WriteUInt32(PlayerTable + 4, 0);
		memory.WriteUInt32(PlayerTable + 8, 0);
		uint entry = host.GetModelSetEntry(memory.ReadUInt32(ModelSetGlobal), 1);
		memory.WriteUInt32(PlayerTable, host.CreateEntryPlayer(1, memory.ReadUInt32(entry + 0x2C), memory.ReadUInt16(PlayerWordGlobal)));
		entry = host.GetModelSetEntry(memory.ReadUInt32(ModelSetGlobal), 0);
		memory.WriteUInt32(PlayerTable + 4, host.CreateEntryPlayer(1, memory.ReadUInt32(entry + 0x2C), memory.ReadUInt16(PlayerWordGlobal)));
	}
}

/// <summary>
/// The five classes (vtables <c>0x00B30A60</c>, <c>0x00B30BC0</c>, <c>0x00B30D20</c>, <c>0x00B30E80</c>, <c>0x00B30900</c>) that embed an ambient fade
/// member at +0x348: +0x33C/+0x340 are the arguments of the placement test (vtable slot 9), +0x36C its verdict and +0x344 the radius.
/// </summary>
public static class AmbientFadeHolder
{
	/// <summary>The vtable the destructors store before the fade member is destroyed.</summary>
	public const uint BaseVtable = 0x00B25C20;

	private static void Destroy(uint instance, uint vtable, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		memory.WriteUInt32(instance, BaseVtable);
		host.DestroyFadeMember(instance + 0x348);
		host.DestroyFadeHolderBase(instance);
	}

	/// <summary>The 0x0064D3C8 deleting destructor of the class on vtable 0x00B30A60 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D3C8)]
	public static void DeletingDestroyB30A60(uint instance, uint flags, INativeMemory memory, IFieldObjects64CHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB30A60(value, memory, host), host);

	/// <summary>The 0x0064D3EC destructor of the class on vtable 0x00B30A60: unregisters the entity, releases the colliders, then destroys the fade member and the base.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D3EC)]
	public static void DestroyB30A60(uint instance, INativeMemory memory, IFieldObjects64CHost host) => Destroy(instance, 0x00B30A60, memory, host);

	/// <summary>The 0x0064D474 deleting destructor of the class on vtable 0x00B30BC0 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D474)]
	public static void DeletingDestroyB30BC0(uint instance, uint flags, INativeMemory memory, IFieldObjects64CHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB30BC0(value, memory, host), host);

	/// <summary>The 0x0064D498 destructor of the class on vtable 0x00B30BC0: unregisters the entity, releases the colliders, then destroys the fade member and the base.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D498)]
	public static void DestroyB30BC0(uint instance, INativeMemory memory, IFieldObjects64CHost host) => Destroy(instance, 0x00B30BC0, memory, host);

	/// <summary>The 0x0064D520 deleting destructor of the class on vtable 0x00B30D20 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D520)]
	public static void DeletingDestroyB30D20(uint instance, uint flags, INativeMemory memory, IFieldObjects64CHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB30D20(value, memory, host), host);

	/// <summary>The 0x0064D544 destructor of the class on vtable 0x00B30D20: unregisters the entity, releases the colliders, then destroys the fade member and the base.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D544)]
	public static void DestroyB30D20(uint instance, INativeMemory memory, IFieldObjects64CHost host) => Destroy(instance, 0x00B30D20, memory, host);

	/// <summary>The 0x0064D5CC deleting destructor of the class on vtable 0x00B30E80 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D5CC)]
	public static void DeletingDestroyB30E80(uint instance, uint flags, INativeMemory memory, IFieldObjects64CHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB30E80(value, memory, host), host);

	/// <summary>The 0x0064D5F0 destructor of the class on vtable 0x00B30E80: unregisters the entity, releases the colliders, then destroys the fade member and the base.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D5F0)]
	public static void DestroyB30E80(uint instance, INativeMemory memory, IFieldObjects64CHost host) => Destroy(instance, 0x00B30E80, memory, host);

	/// <summary>The 0x0064D678 deleting destructor of the class on vtable 0x00B30900 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D678)]
	public static void DeletingDestroyB30900(uint instance, uint flags, INativeMemory memory, IFieldObjects64CHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyB30900(value, memory, host), host);

	/// <summary>The 0x0064D69C destructor of the class on vtable 0x00B30900: unregisters the entity, releases the colliders, then destroys the fade member and the base.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D69C)]
	public static void DestroyB30900(uint instance, INativeMemory memory, IFieldObjects64CHost host) => Destroy(instance, 0x00B30900, memory, host);

	/// <summary>The 0x0064D824 step: steps the fade member at +0x348, then calls vtable slot 82 (+0x148).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D824)]
	public static void Step(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.StepFadeMember(instance + 0x348);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x148), []);
	}

	/// <summary>
	/// The 0x0064D840 placement update: clears the verdict at +0x36C, asks vtable slot 9 with (+0x33C, +0x340), and only when it answers 1 sets the
	/// verdict and tests the object position against the fade member. A visible member is stepped through its slots 6 and 7 around the object's
	/// slot 83 (+0x14C), otherwise slot 83 runs alone.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D840)]
	public static void Update(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint first = memory.ReadUInt32(instance + 0x33C);
		uint second = memory.ReadUInt32(instance + 0x340);
		memory.WriteUInt32(instance + 0x36C, 0);
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [first, second]) != 1)
			return;
		memory.WriteUInt32(instance + 0x36C, 1);
		uint member = instance + 0x348;
		if (host.FadeMemberContains(member, instance + 0x38) != 1)
			return;
		if (host.FadeMemberVisible(member) != 1)
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x14C), []);
			return;
		}
		host.CallVirtual(member, memory.ReadUInt32(memory.ReadUInt32(instance + 0x348) + 0x18), []);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x14C), []);
		host.CallVirtual(member, memory.ReadUInt32(memory.ReadUInt32(instance + 0x348) + 0x1C), []);
	}

	/// <summary>The 0x0064D8C8 lock request (thiscall): applies -1 to the entity lock when the word at +0x32E is zero and the verdict at +0x36C is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D8C8)]
	public static void RequestLock(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (unchecked((short)memory.ReadUInt16(instance + 0x32E)) == 0 && memory.ReadUInt32(instance + 0x36C) != 0)
			host.ApplyEntityLock(instance, -1);
	}

	/// <summary>
	/// The 0x0064D8EC range flag (thiscall): sets +0x368 to 1 when the float at +0x68 is above 0.0 (the global at 0x0093680C; a NaN counts as not above) and traces;
	/// otherwise clears it, traces and hands the vector at +0x84..+0x8C to the position block callee.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D8EC)]
	public static void UpdateRangeFlag(uint instance, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (FieldObjectMath.ReadSingle(memory, instance + 0x68) > FieldObjectMath.ReadSingle(memory, 0x0093680C))
		{
			memory.WriteUInt32(instance + 0x368, 1);
			host.TraceTwo(0x13001C, 0x00936B40);
			return;
		}
		memory.WriteUInt32(instance + 0x368, 0);
		host.TraceTwo(0x13001C, 0x00936B50);
		host.ProcessPositionBlock([memory.ReadUInt32(instance + 0x84), memory.ReadUInt32(instance + 0x88), memory.ReadUInt32(instance + 0x8C)]);
	}

	/// <summary>
	/// The 0x0064D978 range test (thiscall, two arguments, ret 8): 1 unless the squared 3D distance to the other object is at or above the radius at
	/// +0x344 (a NaN distance counts as inside); the second argument is not read.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="other">The other object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0064D978)]
	public static uint IsWithinRadius(uint instance, uint other, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float distance = host.DistanceSquared(other + 0x38, instance + 0x38);
		return !(distance >= FieldObjectMath.ReadSingle(memory, instance + 0x344)) ? 1u : 0u;
	}
}

/// <summary>The two shared stage resource slot pairs: texture list and model set globals released together, and the slots refreshed when the display mode changes.</summary>
public static class StageResourceSlots
{
	/// <summary>The global holding the display mode the refreshes compare against.</summary>
	public const uint DisplayModeGlobal = 0x00A9C4EC;

	private static void Release(uint list, uint listFlag, uint set, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint held = memory.ReadUInt32(list);
		if (held != 0)
		{
			if (memory.ReadUInt32(listFlag) != 0)
			{
				host.ReleaseTextureList(held);
				host.FreeTextureList(memory.ReadUInt32(list));
			}
			memory.WriteUInt32(list, 0);
		}
		uint modelSet = memory.ReadUInt32(set);
		if (modelSet != 0)
		{
			host.DeleteModelSet(modelSet, 1);
			memory.WriteUInt32(set, 0);
		}
	}

	private static void Refresh(uint flag, uint slotGlobal, uint lastGlobal, uint mode, INativeMemory memory, IFieldObjects64CHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (flag != 0)
			return;
		uint slot = memory.ReadUInt32(slotGlobal);
		if (slot == 0)
			return;
		uint current = memory.ReadUInt32(DisplayModeGlobal);
		if (current == memory.ReadUInt32(lastGlobal))
			return;
		memory.WriteUInt32(lastGlobal, current);
		host.RefreshResourceSlot(slot, 0xC, 0, mode);
	}

	/// <summary>
	/// The 0x0064D724 release of the first pair: when the texture list at 0x00A8F600 exists, frees it only if the flag at 0x00A8F5FC is set and clears
	/// the global, then deletes and clears the model set at 0x00A8F604.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D724)]
	public static void ReleaseFirstPair(INativeMemory memory, IFieldObjects64CHost host) => Release(0x00A8F600, 0x00A8F5FC, 0x00A8F604, memory, host);

	/// <summary>
	/// The 0x0064D7A4 release of the second pair: when the texture list at 0x00A8F5D8 exists, frees it only if the flag at 0x00A8F5D4 is set and clears
	/// the global, then deletes and clears the model set at 0x00A8F5DC.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D7A4)]
	public static void ReleaseSecondPair(INativeMemory memory, IFieldObjects64CHost host) => Release(0x00A8F5D8, 0x00A8F5D4, 0x00A8F5DC, memory, host);

	/// <summary>
	/// The 0x0064D770 refresh of the first slot (cdecl, two arguments; only the second is read): when it is zero and the slot at 0x00A8F5F4 exists,
	/// refreshes it in mode 3 if the display mode changed from the one at 0x00A8F5F0.
	/// </summary>
	/// <param name="first">The first argument (unused).</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D770)]
	public static void RefreshFirstSlot(uint first, uint flag, INativeMemory memory, IFieldObjects64CHost host) =>
		Refresh(flag, 0x00A8F5F4, 0x00A8F5F0, 3, memory, host);

	/// <summary>
	/// The 0x0064D7F0 refresh of the second slot (cdecl, two arguments; only the second is read): when it is zero and the slot at 0x00A8F5CC exists,
	/// refreshes it in mode 2 if the display mode changed from the one at 0x00A8F5C8.
	/// </summary>
	/// <param name="first">The first argument (unused).</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064D7F0)]
	public static void RefreshSecondSlot(uint first, uint flag, INativeMemory memory, IFieldObjects64CHost host) =>
		Refresh(flag, 0x00A8F5CC, 0x00A8F5C8, 2, memory, host);
}
