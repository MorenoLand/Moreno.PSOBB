using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the Estlla blast object (<see cref="EstllaBlastObject"/>).</summary>
public interface IEstllaBlastHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	void LoadArchive(uint archive, uint mode, uint record);

	/// <summary>0x0078B184: runs the block routine over the <paramref name="size"/>-byte block at <paramref name="block"/> (cdecl, two arguments).</summary>
	void RunBlockRoutine(uint block, int size);

	/// <summary>Calls the function stored in the vtable slot 13 with the object in <c>ecx</c> (thiscall, no arguments).</summary>
	void RunVtableSlot(uint function, uint instance);

	/// <summary>0x0067CC20: runs the blast base teardown (thiscall).</summary>
	void DestroyBlastBase(uint instance);

	/// <summary>0x0067C61C: releases the blast resources of the object (thiscall).</summary>
	void ReleaseBlastResources(uint instance);

	/// <summary>0x0044BBAC: deletes a resource object, freeing it when bit 0 of the flags is set (thiscall, one argument, ret 4).</summary>
	void DeleteResourceObject(uint resource, uint flags);

	/// <summary>0x0067C75C: applies the mode <paramref name="mode"/> to the blast object (thiscall, one argument, ret 4).</summary>
	void ApplyBlastMode(uint instance, uint mode);

	/// <summary>0x0067D660: starts the blast emitters of the kind <paramref name="kind"/> (thiscall, one argument, ret 4).</summary>
	void StartBlastEmitters(uint instance, uint kind);

	/// <summary>0x0067C7D8: updates the blast motion (thiscall).</summary>
	void UpdateBlastMotion(uint instance);

	/// <summary>0x007AA094: updates the entity part of the blast (thiscall).</summary>
	void UpdateBlastEntity(uint instance);

	/// <summary>0x0067CC34: updates the blast lights (thiscall).</summary>
	void UpdateBlastLights(uint instance);

	/// <summary>0x006807E0: runs the end flash of the blast (thiscall).</summary>
	void RunBlastEndFlash(uint instance);

	/// <summary>0x007B4D18: the field entity with the 16-bit id <paramref name="id"/> (cdecl, one argument); zero when there is none.</summary>
	uint FindEntity(uint id);

	/// <summary>0x0068327C: constructs the blast aura at <paramref name="aura"/> for <paramref name="owner"/> with the position record and the duration (thiscall, four arguments, ret 0x10).</summary>
	void ConstructBlastAura(uint aura, uint owner, uint kind, ReadOnlySpan<uint> position, uint duration);

	/// <summary>0x008144B0: plays the sound <paramref name="soundId"/> for the source <paramref name="source"/> (cdecl, five arguments, the last three zero).</summary>
	void PlaySoundForSource(int soundId, uint source);
}
