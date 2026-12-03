using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the player flag zone objects (vtables <c>0x00B35440</c>, <c>0x00B354A0</c>, <c>0x00B35540</c>, <c>0x00B356E0</c> and <c>0x00B35740</c>), their archive globals and their track objects.</summary>
public interface IPlayerFlagZoneHost : INativeObjectHost
{
	/// <summary>0x00807AC0: the current area index (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetAreaIndex();

	/// <summary>0x00807DE4: tests the current area against a special-area table (cdecl, no arguments); nonzero for a special area.</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetSpecialAreaFlag();

	/// <summary>0x006DC358: the build mode (cdecl, no arguments); 1 asks the zone factories for a visible marker model.</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetBuildMode();

	/// <summary>0x007A61A4: the scene state (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetSceneState();

	/// <summary>0x0080C340: the per-area table value stored at +0xC0 of a new zone (cdecl, no arguments).</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetAreaTableValue();

	/// <summary>0x0061CDB0: the one-byte nullsub that shows a debug text (cdecl); its log line carries a third word, the caller's saved <c>ebx</c>, which is zero in the vectors.</summary>
	/// <param name="id">The first argument.</param>
	/// <param name="text">The second argument.</param>
	void ShowDebugText(uint id, uint text);

	/// <summary>0x0061CDB0: the same nullsub called with three arguments (cdecl).</summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	void ShowDebugValues(uint first, uint second, uint third);

	/// <summary>0x0066982C: the zone base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void ConstructZoneBase(uint instance, uint first, uint second);

	/// <summary>0x0066873C: the zone base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyZoneBase(uint instance);

	/// <summary>0x006698E0: the zone base update (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void UpdateZoneBase(uint instance);

	/// <summary>0x00669BD8: the zone base refresh (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RefreshZoneBase(uint instance);

	/// <summary>0x007B4D98: registers the zone in the sorted object table by the id word at +0x1C (cdecl, one argument).</summary>
	/// <param name="instance">The object.</param>
	void RegisterZoneObject(uint instance);

	/// <summary>0x007B4D18: finds a registered zone by id (cdecl, one argument); zero when there is none.</summary>
	/// <param name="id">The zone id.</param>
	/// <returns>The zone, or zero.</returns>
	uint FindZoneObject(uint id);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x00640FB4: constructs the zone marker model at <paramref name="instance"/> (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The marker model.</param>
	/// <param name="position">The address of the position record.</param>
	/// <param name="scale">The scale (float bits).</param>
	void ConstructZoneModel(uint instance, uint position, uint scale);

	/// <summary>The call through the vtable slot at +0x24 (thiscall, two arguments, ret 8): the range gate.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function the slot holds.</param>
	/// <param name="first">The first argument (float bits).</param>
	/// <param name="second">The second argument (float bits).</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallRangeGate(uint instance, uint function, uint first, uint second);

	/// <summary>0x0078EA50: the planar squared distance between two position records (cdecl, two arguments); the result is in <c>st0</c>.</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0068BFA0: tests that the player is in the state the zone flags and has not been flagged yet (thiscall); nonzero when so.</summary>
	/// <param name="player">The player.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsPlayerFlaggable(uint player);

	/// <summary>0x00688BC0: sets the zone flag of a player (thiscall).</summary>
	/// <param name="player">The player.</param>
	void SetPlayerZoneFlag(uint player);

	/// <summary>0x00688BAC: clears the zone flag of a player (thiscall).</summary>
	/// <param name="player">The player.</param>
	void ClearPlayerZoneFlag(uint player);

	/// <summary>0x00816EEC: tests a zone index word against the local player (cdecl, one argument); only <c>al</c> counts.</summary>
	/// <param name="index">The zone index word.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsZoneIndexActive(uint index);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x00835068: begins a model draw (no arguments).</summary>
	void BeginModelDraw();

	/// <summary>0x00835078: ends a model draw (no arguments).</summary>
	void EndModelDraw();

	/// <summary>0x00835090: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x00835574: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, frame on the stack, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame (float bits).</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns the render state off (no arguments).</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state (no arguments).</summary>
	void RestoreRenderState();

	/// <summary>0x005B7A84: constructs the model archive from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="record">The loader record.</param>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The motion.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x005B90D0: finishes loading the archive (thiscall).</summary>
	/// <param name="archive">The archive.</param>
	void FinishArchiveLoad(uint archive);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deleting destructor flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>The call through vtable slot 0 (thiscall, one argument, ret 4): the deleting destructor of a track object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="function">The function the slot holds.</param>
	/// <param name="flags">The deleting destructor flags.</param>
	void DeleteThroughSlot(uint instance, uint function, uint flags);

	/// <summary>0x0081A588: plays a sound slot at a zone index (cdecl, two arguments).</summary>
	/// <param name="slot">The sound slot value.</param>
	/// <param name="index">The zone index word.</param>
	void PlaySoundSlot(uint slot, uint index);

	/// <summary>0x0066D458: stores the clock word and restarts the track when it changed (cdecl, no arguments); 1 when it restarted.</summary>
	/// <returns>The original's <c>eax</c>.</returns>
	uint RestartTrackOnClockChange();

	/// <summary>0x0066D490: applies the track selection through the track object's vtable (cdecl, no arguments).</summary>
	void ApplyTrackSelection();

	/// <summary>0x0066D4A8: binds the track textures (cdecl, no arguments).</summary>
	void BindTrackTextures();

	/// <summary>0x0066D4B4: releases the track selection through the track object's vtable (cdecl, no arguments).</summary>
	void ReleaseTrackSelection();

	/// <summary>0x00835F78: selects the shared draw tables for the matrix in <c>ecx</c> (thiscall, no stack arguments).</summary>
	/// <param name="matrix">The matrix.</param>
	void SelectDrawTables(uint matrix);

	/// <summary>0x0083603C: restores the shared draw tables (no arguments).</summary>
	void RestoreDrawTables();
}

/// <summary>
/// The player flag zone objects: an indexed zone (vtable <see cref="IndexedZoneVtable"/>, 0x1E8 bytes), a flag zone (<see cref="FlagZoneVtable"/>, 0x104 bytes) that flags the players inside its radius, and the
/// label, track and plain zone variants whose constructors and destructors store the vtables at 0x00B35540, 0x00B35740 and 0x00B356E0.
/// </summary>
public static class PlayerFlagZoneObjects
{
	/// <summary>The vtable of the indexed zone.</summary>
	public const uint IndexedZoneVtable = 0x00B35440;

	/// <summary>The vtable of the flag zone.</summary>
	public const uint FlagZoneVtable = 0x00B354A0;

	/// <summary>The vtable of the label zone.</summary>
	public const uint LabelZoneVtable = 0x00B35540;

	/// <summary>The vtable of the track zone.</summary>
	public const uint TrackZoneVtable = 0x00B35740;

	/// <summary>The vtable of the plain zone.</summary>
	public const uint PlainZoneVtable = 0x00B356E0;

	/// <summary>The size of the indexed zone.</summary>
	public const int IndexedZoneSize = 0x1E8;

	/// <summary>The size of the flag zone.</summary>
	public const int FlagZoneSize = 0x104;

	/// <summary>The size of the zone marker model.</summary>
	public const int ZoneModelSize = 0xE8;

	/// <summary>The task list the zone base constructor receives first.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The dword the indexed zone stores at +4.</summary>
	public const uint IndexedZoneClassGlobal = 0x009C961C;

	/// <summary>The dword the flag zone stores at +4.</summary>
	public const uint FlagZoneClassGlobal = 0x009C9620;

	/// <summary>The dword the label zone stores at +4.</summary>
	public const uint LabelZoneClassGlobal = 0x009C9624;

	/// <summary>The four player pointers the flag zone walks.</summary>
	public const uint PlayerTable = 0x00A94254;

	/// <summary>The dword compared with the area dword at +0x3F0 of a player.</summary>
	public const uint PlayerAreaGlobal = 0x00AAFCA0;

	/// <summary>The camera object whose position at +0x178 the flag zone draw measures from.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The float added to the radius at +0xAC before squaring.</summary>
	public const uint RadiusMarginConstant = 0x00939BF0;

	/// <summary>The unsigned adjustment table (0 and 2^32 as floats) of the frame limit.</summary>
	public const uint FrameLimitTable = 0x00939BC0;

	/// <summary>The float the draw compares the camera distance with in the build mode area.</summary>
	public const uint DrawDistanceConstant = 0x00939BE0;

	/// <summary>The float the label zone multiplies its radius by.</summary>
	public const uint LabelScaleConstant = 0x00939DA4;

	/// <summary>The offset of the vtable slot that holds the range gate.</summary>
	public const uint RangeGateSlot = 0x24;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	private const uint RadiusOffset = 0xAC;
	private const uint IdOffset = 0x88;
	private const uint KindOffset = 0xC0;
	private const uint ModelOffset = 0xC4;
	private const uint FrameOffset = 0xFC;
	private const uint FlagIndexOffset = 0xF8;
	private const uint FlagStateOffset = 0xF4;
	private const uint IndexedIndexOffset = 0x1D0;
	private const uint ChildOffset = 0xB4;

	/// <summary>
	/// The <c>0x0066C458</c> indexed zone debug print: stores the id at +0x88 as the index at +0x1D0 when it is 0..255 (otherwise -1), prints a text when the area index is zero and prints the index.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C458)]
	public static void ShowIndexedZoneIndex(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int id = unchecked((int)memory.ReadUInt32(instance + IdOffset));
		memory.WriteUInt32(instance + IndexedIndexOffset, id >= 0 && id <= 0xFF ? unchecked((uint)id) : 0xFFFFFFFF);
		if (host.GetAreaIndex() == 0)
			host.ShowDebugText(0x00130020, 0x00939D90);
		host.ShowDebugValues(0x00130021, 0x00931930, memory.ReadUInt32(instance + IndexedIndexOffset));
	}

	/// <summary>
	/// The <c>0x0066C4B4</c> indexed zone factory (cdecl, one argument; not in functions.tsv, it includes the tails at 0x0066C610 and 0x0066C6A8): builds a flag zone instead when the build mode is 1 or is zero in scene state 10,
	/// otherwise allocates <see cref="IndexedZoneSize"/> bytes, constructs the zone, sets the index from the id and releases the child at +0xB4. Zero when the allocation failed.
	/// </summary>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new zone, or zero.</returns>
	[Original(0x0066C4B4)]
	public static uint CreateIndexedZone(uint parent, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetBuildMode() == 0 && host.GetSceneState() == 0x0A)
			return CreateFlagZone(parent, memory, host);
		if (host.GetBuildMode() == 1)
			return CreateFlagZone(parent, memory, host);
		uint instance = host.Allocate(IndexedZoneSize);
		if (instance == 0)
			return 0;
		host.ConstructZoneBase(instance, memory.ReadUInt32(ParentGlobal), parent);
		memory.WriteUInt32(instance, IndexedZoneVtable);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(IndexedZoneClassGlobal));
		memory.WriteUInt32(instance + RadiusOffset, 0x41980000);
		uint kind = host.GetAreaTableValue();
		memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + KindOffset, kind);
		host.RegisterZoneObject(instance);
		memory.WriteUInt32(instance + 0x1C8, 0);
		memory.WriteUInt32(instance + 0x1CC, 0);
		memory.WriteUInt32(instance + 0x1E4, 0);
		int selected = -1;
		if (host.GetAreaIndex() != 0)
		{
			int id = unchecked((int)memory.ReadUInt32(instance + IdOffset));
			if (id >= 0 && id <= 0xFF)
				selected = id;
		}

		memory.WriteUInt32(instance + IndexedIndexOffset, unchecked((uint)selected));
		ushort cells = selected >= 0 ? (ushort)4 : (ushort)0;
		memory.WriteUInt16(instance + 0xE0, cells);
		memory.WriteUInt16(instance + 0xE2, cells);
		memory.WriteUInt16(instance + 0xE4, 0);
		memory.WriteUInt16(instance + 0xE6, 0);
		memory.WriteUInt32(instance + 0xD4, 0);
		memory.WriteUInt32(instance + 0xD8, 0);
		NativeObjects.ReleaseChild(instance, (int)ChildOffset, memory);
		memory.WriteUInt32(instance + 0x1A8, 0);
		memory.WriteUInt32(instance + 0x1AC, 0);
		memory.WriteUInt32(instance + 0x1B0, 0);
		memory.WriteUInt32(instance + 0x1B4, 0);
		return instance;
	}

	/// <summary>
	/// The <c>0x0066C6CC</c> flag zone factory (cdecl, one argument): allocates <see cref="FlagZoneSize"/> bytes, constructs the zone, selects its index and copies the archive resources, and in build mode 1 builds the
	/// marker model at +0xC4. Zero when the allocation failed.
	/// </summary>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new zone, or zero.</returns>
	[Original(0x0066C6CC)]
	public static uint CreateFlagZone(uint parent, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(FlagZoneSize);
		if (instance == 0)
			return 0;
		host.ConstructZoneBase(instance, memory.ReadUInt32(ParentGlobal), parent);
		memory.WriteUInt32(instance, FlagZoneVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(FlagZoneClassGlobal));
		uint kind = host.GetAreaTableValue();
		memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + KindOffset, kind);
		host.RegisterZoneObject(instance);
		SelectZoneIndex(instance, memory, host);
		CopyZoneResources(instance, memory);
		if (host.GetBuildMode() == 1)
		{
			uint model = host.New(ZoneModelSize);
			if (model != 0)
				host.ConstructZoneModel(model, instance + PositionOffset, 0x41980000);
			memory.WriteUInt32(instance + ModelOffset, model);
		}
		else
		{
			memory.WriteUInt32(instance + ModelOffset, 0);
		}

		memory.WriteUInt32(instance + RadiusOffset, 0x41980000);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 0xCC, 0);
		memory.WriteUInt32(instance + 0xD0, 0);
		memory.WriteUInt32(instance + 0xD4, 0);
		return instance;
	}

	/// <summary>The <c>0x0066C838</c> index selection: the id at +0x88 becomes the index at +0xF8 when the area index is not zero and the id is 0..255 (otherwise -1), and +0xF4 becomes 1 for a negative index and 0 otherwise.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C838)]
	public static void SelectZoneIndex(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int selected = -1;
		if (host.GetAreaIndex() != 0)
		{
			int id = unchecked((int)memory.ReadUInt32(instance + IdOffset));
			if (id >= 0 && id <= 0xFF)
				selected = id;
		}

		memory.WriteUInt32(instance + FlagIndexOffset, unchecked((uint)selected));
		memory.WriteUInt32(instance + FlagStateOffset, selected >= 0 ? 0u : 1u);
	}

	/// <summary>The <c>0x0066C89C</c> resource copy (thiscall): copies the model, motion and texture globals at 0x00A8FCF8..0x00A8FD10 to +0xD8..+0xF0, clears the frame at +0xFC and stores 4.0 at +0x100.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066C89C)]
	public static void CopyZoneResources(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(PlayerFlagZoneArchive.FirstModelGlobal));
		memory.WriteUInt32(instance + 0xFC, 0);
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(PlayerFlagZoneArchive.SecondModelGlobal));
		memory.WriteUInt32(instance + 0x100, 0x40800000);
		memory.WriteUInt32(instance + 0xE0, memory.ReadUInt32(PlayerFlagZoneArchive.ThirdModelGlobal));
		memory.WriteUInt32(instance + 0xE4, memory.ReadUInt32(PlayerFlagZoneArchive.FirstMotionGlobal));
		memory.WriteUInt32(instance + 0xE8, memory.ReadUInt32(PlayerFlagZoneArchive.SecondMotionGlobal));
		memory.WriteUInt32(instance + 0xEC, memory.ReadUInt32(PlayerFlagZoneArchive.FirstTexturesGlobal));
		memory.WriteUInt32(instance + 0xF0, memory.ReadUInt32(PlayerFlagZoneArchive.SecondTexturesGlobal));
	}

	/// <summary>The <c>0x0066C920</c> zone record handler (cdecl, one argument): finds the zone by the id word at +2 of the record and, when it exists, stores the word at +4 into the word at +0xE0 of the zone.</summary>
	/// <param name="record">The record's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C920)]
	public static void ApplyZoneRecord(uint record, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint zone = host.FindZoneObject(memory.ReadUInt16(record + 2));
		if (zone != 0)
			memory.WriteUInt16(zone + 0xE0, memory.ReadUInt16(record + 4));
	}

	/// <summary>
	/// The <c>0x0066C944</c> flag zone update: for each of the four players that is active (word +0x32C is 1) and in the area at +0x3F0, flags the player (and records it at +0xC8..+0xD4) when it is within the radius
	/// at +0xAC plus a margin, and unflags a player it flagged once the player is outside; then refreshes the state at +0xF4 from the index at +0xF8 and advances the frame at +0xFC (state 1 also updates the base).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C944)]
	public static void UpdateFlagZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint index = 0; index < 4; index++)
		{
			uint player = memory.ReadUInt32(PlayerTable + index * 4);
			if (player == 0 || unchecked((short)memory.ReadUInt16(player + 0x32C)) != 1 || memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(PlayerAreaGlobal))
				continue;
			double distance = host.PlanarDistanceSquared(player + PositionOffset, instance + PositionOffset);
			double reach = (double)ReadSingle(memory, RadiusMarginConstant) + ReadSingle(memory, instance + RadiusOffset);
			uint slot = instance + 0xC8 + index * 4;
			if (reach * reach >= distance)
			{
				if (host.IsPlayerFlaggable(player) == 0)
					continue;
				memory.WriteUInt32(slot, 1);
				host.SetPlayerZoneFlag(player);
			}
			else
			{
				if (host.IsPlayerFlaggable(player) != 0 || memory.ReadUInt32(slot) == 0)
					continue;
				memory.WriteUInt32(slot, 0);
				host.ClearPlayerZoneFlag(player);
			}
		}

		uint state;
		int flagIndex = unchecked((int)memory.ReadUInt32(instance + FlagIndexOffset));
		if (flagIndex >= 0)
		{
			state = (byte)host.IsZoneIndexActive((ushort)flagIndex) == 1 ? 1u : 0u;
			memory.WriteUInt32(instance + FlagStateOffset, state);
		}
		else
		{
			state = memory.ReadUInt32(instance + FlagStateOffset);
		}

		if (state == 0)
		{
			AdvanceFrame(instance, memory.ReadUInt32(instance + 0xE4), memory);
		}
		else if (state == 1)
		{
			AdvanceFrame(instance, memory.ReadUInt32(instance + 0xE8), memory);
			host.UpdateZoneBase(instance);
		}
	}

	/// <summary>
	/// The <c>0x0066CADC</c> flag zone draw: in kind 14 draws when the camera distance is not above the limit, otherwise when the range gate (vtable slot +0x24, called with 400.0 and 40.0) accepts; pushes a matrix, translates
	/// to +0x38, turns by the angle at +0x60, draws the model at +0xD8 and the posed model of the state at +0xF4 at the frame at +0xFC.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CADC)]
	public static void DrawFlagZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + KindOffset) == 0x0E)
		{
			double distance = host.PlanarDistanceSquared(memory.ReadUInt32(CameraGlobal) + 0x178, instance + PositionOffset);
			if (distance > ReadSingle(memory, DrawDistanceConstant))
				return;
		}
		else if (host.CallRangeGate(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeGateSlot), 0x43C80000, 0x42200000) == 0)
		{
			return;
		}

		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0xEC));
		host.BeginModelDraw();
		host.DrawModel(memory.ReadUInt32(instance + 0xD8));
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0xF0));
		uint state = memory.ReadUInt32(instance + FlagStateOffset);
		if (state == 0)
			host.DrawPosedModel(memory.ReadUInt32(instance + 0xDC), memory.ReadUInt32(instance + 0xE4), memory.ReadUInt32(instance + FrameOffset));
		else if (state == 1)
			host.DrawPosedModel(memory.ReadUInt32(instance + 0xE0), memory.ReadUInt32(instance + 0xE8), memory.ReadUInt32(instance + FrameOffset));
		host.EndModelDraw();
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>The <c>0x0066CBC8</c> flag zone refresh: selects the index again, prints a text when the area index is zero and prints the index at +0xF8.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CBC8)]
	public static void RefreshFlagZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		SelectZoneIndex(instance, memory, host);
		if (host.GetAreaIndex() == 0)
			host.ShowDebugText(0x00130020, 0x00939D90);
		host.ShowDebugValues(0x00130021, 0x00931930, memory.ReadUInt32(instance + FlagIndexOffset));
	}

	/// <summary>The <c>0x0066CF30</c> label zone deleting destructor (vtable slot 0, ret 4): runs <see cref="DestroyLabelZone"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CF30)]
	public static void DeletingDestroyLabelZone(uint instance, uint flags, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), self => DestroyLabelZone(self, memory, host), host);
	}

	/// <summary>The <c>0x0066CF54</c> label zone destructor: stores the vtable, then runs the zone base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CF54)]
	public static void DestroyLabelZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, LabelZoneVtable);
		host.DestroyZoneBase(instance);
	}

	/// <summary>The <c>0x0066CFA4</c> label zone constructor (ret 8): runs the zone base constructor with its two arguments, stores the vtable and the class dword, and sets the radius at +0xAC to 20.0.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first constructor argument.</param>
	/// <param name="second">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066CFA4)]
	public static uint ConstructLabelZone(uint instance, uint first, uint second, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructZoneBase(instance, first, second);
		memory.WriteUInt32(instance, LabelZoneVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(LabelZoneClassGlobal));
		memory.WriteUInt32(instance + RadiusOffset, 0x41A00000);
		return instance;
	}

	/// <summary>The <c>0x0066CFD8</c> label zone update: runs the zone base update.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CFD8)]
	public static void UpdateLabelZone(uint instance, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.UpdateZoneBase(instance);
	}

	/// <summary>The <c>0x0066CFE0</c> label zone range print: when the range gate (vtable slot +0x24, called with 400.0 and 20.0) accepts, prints the position record, the radius at +0xAC times a constant and a text.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066CFE0)]
	public static void ShowLabelZoneRange(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallRangeGate(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RangeGateSlot), 0x43C80000, 0x41A00000) == 0)
			return;
		float scaled = (float)((double)ReadSingle(memory, instance + RadiusOffset) * ReadSingle(memory, LabelScaleConstant));
		host.ShowDebugValues(instance + PositionOffset, BitConverter.SingleToUInt32Bits(scaled), 0x009FF9E0);
	}

	/// <summary>The <c>0x0066D024</c> label zone refresh: runs the zone base refresh, then <see cref="ShowLabelZoneRange"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D024)]
	public static void RefreshLabelZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.RefreshZoneBase(instance);
		ShowLabelZoneRange(instance, memory, host);
	}

	/// <summary>The <c>0x0066D038</c> track zone deleting destructor (vtable slot 0, ret 4): runs <see cref="DestroyTrackZone"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D038)]
	public static void DeletingDestroyTrackZone(uint instance, uint flags, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), self => DestroyTrackZone(self, memory, host), host);
	}

	/// <summary>The <c>0x0066D05C</c> track zone destructor: stores the vtable, then runs the zone base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D05C)]
	public static void DestroyTrackZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, TrackZoneVtable);
		host.DestroyZoneBase(instance);
	}

	/// <summary>The <c>0x0066D0AC</c> plain zone deleting destructor (vtable slot 0, ret 4): runs <see cref="DestroyPlainZone"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D0AC)]
	public static void DeletingDestroyPlainZone(uint instance, uint flags, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), self => DestroyPlainZone(self, memory, host), host);
	}

	/// <summary>The <c>0x0066D0D0</c> plain zone destructor: stores the vtable, then runs the zone base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D0D0)]
	public static void DestroyPlainZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, PlainZoneVtable);
		host.DestroyZoneBase(instance);
	}

	/// <summary>
	/// The frame step of the flag zone update: stores the frame at +0xFC plus the step at +0x100 as a single and resets the frame to zero when the double sum exceeds the last frame of the motion
	/// (its count at +4, minus one, adjusted by the table when negative) or is unordered. The motion is read without a null check.
	/// </summary>
	private static void AdvanceFrame(uint instance, uint motion, INativeMemory memory)
	{
		double sum = (double)ReadSingle(memory, instance + FrameOffset) + ReadSingle(memory, instance + 0x100);
		memory.WriteUInt32(instance + FrameOffset, BitConverter.SingleToUInt32Bits((float)sum));
		uint last = unchecked(memory.ReadUInt32(motion + 4) - 1);
		double limit = (double)unchecked((int)last) + ReadSingle(memory, FrameLimitTable + (last >> 31) * 4);
		if (!(limit >= sum))
			memory.WriteUInt32(instance + FrameOffset, 0);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
