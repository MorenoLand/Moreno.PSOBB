using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the Estlla, Farlla and Golla photon blast objects (<see cref="EstllaBlastTrailObject"/>, <see cref="FarllaBlastObject"/>, <see cref="GollaBlastObject"/>). Matrix operations act on
/// the matrix stack head unless a matrix is given.
/// </summary>
public interface IPhotonBlastObjectHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x007B4D18: the entity with the slot number <paramref name="index"/> (cdecl, one argument); zero when there is none.</summary>
	uint FindEntity(uint index);

	/// <summary>0x007B4E84: removes <paramref name="instance"/> from the field entity table (cdecl, one argument).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the colliders of <paramref name="instance"/> (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>Calls the vtable slot 13 function <paramref name="function"/> (0x0067CB70 in the image) with the object in <c>ecx</c> (thiscall, no arguments).</summary>
	void RunTeardownSlot(uint function, uint instance);

	/// <summary>0x0067CC20: the second teardown step of the blast object (thiscall, no arguments).</summary>
	void ReleaseLinkedEffects(uint instance);

	/// <summary>0x0067C61C: the base destructor of the blast objects (thiscall).</summary>
	void DestroyBlastBase(uint instance);

	/// <summary>0x0044BBAC: deletes the model instance with the deletion <paramref name="flags"/> (thiscall, one argument, ret 4).</summary>
	void DeleteModelInstance(uint instance, uint flags);

	/// <summary>0x0052D584: constructs the 0x14 byte model instance at <paramref name="instance"/> from a model and a mode (thiscall, two arguments, ret 8).</summary>
	void ConstructModelInstance(uint instance, uint model, uint mode);

	/// <summary>0x0052DDAC: shifts the texture coordinates of the model by two offsets (thiscall, two arguments, ret 8).</summary>
	void ShiftTextureOffsets(uint model, int first, int second);

	/// <summary>0x0082D990: pushes the matrix stack and loads the matrix <paramref name="matrix"/> (thiscall).</summary>
	void PushMatrixFrom(uint matrix);

	/// <summary>0x0082D8BC: rotates the matrix (<c>ecx</c>, zero for the head) about Y by the angle word in <c>edx</c> (thiscall).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms the three-dword direction in <c>edx</c> by the matrix in <c>ecx</c> and writes the result to the vector given as the stack argument (ret 4).</summary>
	void TransformDirection(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination);

	/// <summary>0x0082EB80: pops <paramref name="count"/> matrices (thiscall).</summary>
	void PopMatrices(uint count);

	/// <summary>0x00682D60: constructs the 0x380 byte effect at <paramref name="effect"/> from an eight-dword record, the owner object and the entity slot (thiscall, three arguments, ret 12).</summary>
	void ConstructTrailEffect(uint effect, ReadOnlySpan<uint> record, uint owner, uint slot);

	/// <summary>0x0082DBAC: switches fog off (cdecl).</summary>
	void BeginOverlay();

	/// <summary>0x00829CC8: makes the texture list <paramref name="list"/> current (thiscall).</summary>
	void BindTextures(uint list);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00830B74: translates the matrix (<c>ecx</c>, zero for the head) by three float words (thiscall, three arguments, ret 12).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0067D5E0: prepares the draw state of the blast object (thiscall).</summary>
	void PrepareDrawState(uint instance);

	/// <summary>0x0082FA9C: sets bit 0 of the draw option word at 0x00AE6DC8 (cdecl).</summary>
	void SetDrawOptionBit();

	/// <summary>0x0082D6FC: sets the depth range from two values (cdecl, two arguments).</summary>
	void SetDepthRange(int first, int second);

	/// <summary>0x0082D710: makes the four-dword color record at <paramref name="color"/> current (cdecl, one argument).</summary>
	void SetColorFromRecord(uint color);

	/// <summary>0x007AA668: draws the object's model (thiscall).</summary>
	void DrawBody(uint instance);

	/// <summary>0x0082FAAC: clears bit 0 of the draw option word at 0x00AE6DC8 (cdecl).</summary>
	void ClearDrawOptionBit();

	/// <summary>0x0067CCC8: the blast object's step after drawing its body (thiscall).</summary>
	void FinishDraw(uint instance);

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked (cdecl).</summary>
	void EndOverlay();

	/// <summary>0x0067C7D8: the blast object's first per-frame update (thiscall).</summary>
	void UpdateBlastState(uint instance);

	/// <summary>0x007AA094: advances the object's animation (thiscall).</summary>
	void AdvanceAnimation(uint instance);

	/// <summary>0x0067CC34: the blast object's second per-frame update (thiscall).</summary>
	void UpdateBlastTargets(uint instance);

	/// <summary>0x0067C75C: starts the blast phase <paramref name="phase"/> (thiscall, one argument, ret 4).</summary>
	void StartBlastPhase(uint instance, int phase);

	/// <summary>0x0067D660: runs the blast sequence step <paramref name="step"/> (thiscall, one argument, ret 4).</summary>
	void RunBlastStep(uint instance, int step);

	/// <summary>0x007B51C4: clears the transient entity hit buffer (cdecl).</summary>
	void ClearHitBuffer();

	/// <summary>0x007B8980: runs the collider pass of the object (thiscall).</summary>
	void RunColliderPass(uint instance);

	/// <summary>0x0067D488: marks a target (cdecl, four arguments): the word at +0x1C of the table entry, zero, the blast's value at +0x150 and zero.</summary>
	void MarkTarget(uint targetId, uint second, uint value, uint fourth);

	/// <summary>0x008144B0: raises the event <paramref name="code"/> for the object (cdecl, five arguments: the code, the object and three zeros).</summary>
	void RaiseEvent(uint code, uint instance);

	/// <summary>0x0050B510: plays the effect <paramref name="effect"/> at the three-dword position built on the stack (cdecl, two arguments, the position is read).</summary>
	void PlayEffectAtLocal(ReadOnlySpan<uint> position, uint effect);

	/// <summary>0x0050B510: plays the effect <paramref name="effect"/> at the three-dword position stored in memory at <paramref name="position"/> (cdecl, two arguments).</summary>
	void PlayEffectAt(uint position, uint effect);

	/// <summary>0x0068327C: constructs the 0xD0 byte effect at <paramref name="effect"/> from the owner, a mode, a three-dword position and a lifetime (thiscall, four arguments, ret 16).</summary>
	void ConstructPulseEffect(uint effect, uint owner, uint mode, ReadOnlySpan<uint> position, uint lifetime);

	/// <summary>0x00683398: constructs the 0xD0 byte effect at <paramref name="effect"/> from the owner, a mode, a three-dword position, a lifetime and a scale (thiscall, five arguments, ret 20).</summary>
	void ConstructRingEffect(uint effect, uint owner, uint mode, ReadOnlySpan<uint> position, uint lifetime, uint scale);

	/// <summary>0x00681D18: the periodic action of the Golla step (thiscall).</summary>
	void RunPeriodicAction(uint instance);
}
