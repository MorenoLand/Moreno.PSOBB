using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the slot table gate object (<see cref="SlotTableGateObject"/>), the scaled collider model object (<see cref="ScaledColliderModelObject"/>), the burst collider model object
/// (<see cref="BurstColliderModelObject"/>) and the proximity repel object (<see cref="ProximityRepelObject"/>). Matrix operations act on the matrix stack head unless a matrix is given.
/// </summary>
public interface ISlotGateModelHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x006750E8: the constructor of the gate object's base (thiscall, parent and spawn record, ret 8).</summary>
	void ConstructGateBase(uint instance, uint parent, uint spawn);

	/// <summary>0x00674AB4: sends a gate message with the sign-extended <paramref name="code"/> and the slot (thiscall, ret 8).</summary>
	void SendGateMessage(uint instance, int code, uint slot);

	/// <summary>0x00674D00: tests the bit <paramref name="player"/> of the mask at +0xDC (thiscall, one argument, ret 4); 1 when it is set.</summary>
	uint HasPlayerBit(uint instance, uint player);

	/// <summary>0x007B52C4: ORs <paramref name="flags"/> into the flags of the collider <paramref name="index"/> (thiscall, ret 8).</summary>
	void SetColliderFlags(uint instance, uint index, uint flags);

	/// <summary>0x007B52EC: clears <paramref name="flags"/> in the flags of the collider <paramref name="index"/> (thiscall, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint index, uint flags);

	/// <summary>0x0068D5A8: the player entity of the player slot <paramref name="index"/> (cdecl, one argument); zero when there is none.</summary>
	uint FindPlayer(uint index);

	/// <summary>0x006854A8: sends the player command 0x2C with <paramref name="value"/> unless the player's state word at +0x32C is 2 (thiscall, ret 4).</summary>
	void SendPlayerBeginCommand(uint player, int value);

	/// <summary>0x00685514: sends the player command 0x2D unless the player's state word at +0x32C is 2 (thiscall).</summary>
	void SendPlayerEndCommand(uint player);

	/// <summary>0x00688D54: clears the bit mask at +0x350 of the player (thiscall).</summary>
	void ClearPlayerBitMask(uint player);

	/// <summary>0x00694C24: sets bit <paramref name="bit"/> in the mask at +0x350 of the player (thiscall, ret 4).</summary>
	void SetPlayerBit(uint player, uint bit);

	/// <summary>0x00717D68: sets bit 3 of the word at +0x1E of the object at +0x38 of the object at 0x00A98478 (cdecl), when both exist.</summary>
	void SetHudMarkerBit();

	/// <summary>0x00717D48: clears bit 3 of the word at +0x1E of the object at +0x38 of the object at 0x00A98478 (cdecl), when both exist.</summary>
	void ClearHudMarkerBit();

	/// <summary>0x00718078: runs the 0x00716118 method on the HUD slot <paramref name="slot"/> (cdecl, one argument), when the slot is present.</summary>
	void RunHudSlotActionFirst(uint slot);

	/// <summary>0x00717F08: runs the 0x007160A0 method on the HUD slot <paramref name="slot"/> (cdecl, one argument), when the slot is present.</summary>
	void RunHudSlotActionSecond(uint slot);

	/// <summary>0x00718048: runs the 0x00716108 method on the HUD slot <paramref name="slot"/> (cdecl, one argument), when the slot is present.</summary>
	void RunHudSlotActionThird(uint slot);

	/// <summary>0x00717ED8: runs the 0x007160B4 method on the HUD slot <paramref name="slot"/> (cdecl, one argument), when the slot is present.</summary>
	void RunHudSlotActionFourth(uint slot);

	/// <summary>0x006132E4: the animated map object constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>0x006347A4: the link base constructor (thiscall, no arguments).</summary>
	void ConstructLinkBase(uint instance);

	/// <summary>0x0063323C: the link base destructor (thiscall).</summary>
	void DestroyLinkBase(uint instance);

	/// <summary>0x00770660: the base destructor of the proximity repel object (thiscall).</summary>
	void DestroyProximityBase(uint instance);

	/// <summary>Calls the vtable slot 5 function <paramref name="function"/> with the object in <c>ecx</c> and the spawn record (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x007B9A88: allocates the collider entries of the object from a template (thiscall, template and count, ret 8).</summary>
	void ApplyColliderTemplate(uint instance, uint template, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl, one argument).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the colliders of the object (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x004066A8: deletes an archive object, freeing it when bit 0 of the flags is set (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>Calls the vtable slot 9 function <paramref name="function"/>: the in-view test of the object with two float words (thiscall, ret 8); nonzero when it is in view.</summary>
	uint IsInView(uint function, uint instance, uint first, uint second);

	/// <summary>0x0082D7B0: pushes a copy of the matrix stack head.</summary>
	void PushMatrix();

	/// <summary>0x0082D990: pushes the matrix at <paramref name="matrix"/> (thiscall).</summary>
	void PushMatrixFrom(uint matrix);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082EB80: pops <paramref name="count"/> matrices (count in <c>ecx</c>).</summary>
	void PopMatrices(uint count);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, zero for the stack head; angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082FA0C: scales a matrix by three raw float words (matrix in <c>ecx</c>, zero for the stack head; ret 12).</summary>
	void ScaleMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint list);

	/// <summary>0x0082EAB8: transforms a direction by the matrix stack head in place (<c>ecx</c> zero, vector in <c>edx</c> and pushed, ret 4).</summary>
	void TransformDirection(Span<uint> vector);

	/// <summary>0x0082EBAC: adds the vector <paramref name="addend"/> to the vector <paramref name="destination"/> (destination in <c>ecx</c>, addend in <c>edx</c>).</summary>
	void AddVector(Span<uint> destination, ReadOnlySpan<uint> addend);

	/// <summary>0x0061CDB0: a one-byte ret the original calls with one float word on the stack (cdecl).</summary>
	void ReportDrawScale(uint scale);

	/// <summary>0x0082E760: draws a model tree (cdecl, one argument).</summary>
	void DrawModelTree(uint model);

	/// <summary>0x0082E1E8: draws a model (cdecl, one argument).</summary>
	void DrawModel(uint model);

	/// <summary>0x00520E88: resets the draw state after a model tree draw (cdecl, no arguments).</summary>
	void ResetDrawState();

	/// <summary>0x006441F4: constructs a burst effect from the 0x4C byte record (thiscall, parent and record, ret 8).</summary>
	void ConstructBurstEffect(uint effect, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x007B65B4: tests the object against the player entity within the squared distance given as a float word, without marking the player (thiscall, ret 8).</summary>
	void CollidePlayerWithin(uint instance, uint player, uint distance);

	/// <summary>0x007B8338: tests the object against the player entity within the radius given as a float word and marks the player on a hit (thiscall, ret 8); nonzero on a hit.</summary>
	uint CollidePlayerRadius(uint instance, uint player, uint radius);

	/// <summary>Calls the player vtable slot 24 function <paramref name="function"/> with the player in <c>ecx</c> (thiscall, six arguments, ret 0x18); it returns a float in st0 that the original drops.</summary>
	void ApplyPlayerImpulse(uint function, uint player, uint source, uint amount);
}

/// <summary>Reads shared by the slot gate model objects.</summary>
internal static class SlotGateMemory
{
	/// <summary>The float stored at <paramref name="address"/>.</summary>
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The raw bits of a float.</summary>
	public static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

	/// <summary>The larger of the two floats the way the original compares them (<c>fcom</c> then <c>jb</c>): the second unless it is below the first or either is a NaN.</summary>
	public static float Larger(float first, float second) => second >= first ? second : first;
}
