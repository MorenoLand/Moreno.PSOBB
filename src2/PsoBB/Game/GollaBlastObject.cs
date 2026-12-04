using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The Golla photon blast object (vtable <c>0x00B38620</c>): its deleting destructor, per-frame step, and the model global it releases (<c>0x00A904F4</c>). The step builds its ring position in a stack local; when the
/// entity of the slot at +0x158 is missing the original passes whatever that local held, and the port passes zeros.
/// </summary>
public static class GollaBlastObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38620;

	/// <summary>The global holding the model instance.</summary>
	public const uint ModelGlobal = 0x00A904F4;

	/// <summary>The float 50.0 the frame counter is compared with (ends the first phase).</summary>
	public const uint PhaseFrameGlobal = 0x0093C214;

	/// <summary>The float 30.0 added to the height of the ring position.</summary>
	public const uint RingHeightGlobal = 0x0093C21C;

	/// <summary>The 0x00681420 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00681420)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IPhotonBlastObjectHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00681444 destructor: stores the vtable, runs the vtable slot 13 function and the second teardown step, removes the object from the entity table, releases its colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00681444)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastObjectHost host) =>
		PhotonBlastObjectSupport.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x006814BC function: deletes the model instance at 0x00A904F4 (flags 1) unless it is zero and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006814BC)]
	public static void ReleaseModel(INativeMemory memory, IPhotonBlastObjectHost host) => PhotonBlastObjectSupport.ReleaseModel(ModelGlobal, memory, host);

	/// <summary>
	/// The 0x00681AC8 step (vtable slot 1, thiscall): counts frames at +0x1C8 and acts on frames 50 (ring effect at the entity of the slot at +0x158 on the first pass, next phase when the word at +0xB8 is 1),
	/// 80 (effect at the target's position, copied to +0x1AC) and every sixth frame from 86 to 116 (periodic action); every frame it copies the word at +0xB8 to +0x1B8, runs the three updates, advances the byte
	/// in the word at +0x14C by 15 and raises the event 0xB6 while +0x1C4 is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00681AC8)]
	public static void Step(uint instance, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		uint counter = unchecked(memory.ReadUInt32(instance + 0x1C8) + 1);
		if (counter == 0x32 && memory.ReadUInt32(instance + 0x1C4) == 0)
		{
			ushort slot = memory.ReadUInt16(instance + 0x158);
			memory.WriteUInt32(instance + 0x1C4, 1);
			memory.WriteUInt32(instance + 0x1C8, 0);
			uint entity = host.FindEntity(slot);
			uint[] position = new uint[3];
			if (entity != 0)
			{
				position[0] = memory.ReadUInt32(entity + 0x38);
				position[1] = memory.ReadUInt32(entity + 0x3C);
				position[2] = memory.ReadUInt32(entity + 0x40);
			}

			position[1] = PhotonBlastObjectSupport.Bits((float)((double)PhotonBlastObjectSupport.ReadSingle(memory, RingHeightGlobal) + BitConverter.UInt32BitsToSingle(position[1])));
			uint effect = host.Allocate(0xD0);
			if (effect != 0)
				host.ConstructRingEffect(effect, instance, 3, position, 0xFA, 0x3F000000);
			counter = memory.ReadUInt32(instance + 0x1C8);
		}
		else
		{
			memory.WriteUInt32(instance + 0x1C8, counter);
		}

		if (PhotonBlastObjectSupport.CompareEqual(unchecked((int)counter), PhotonBlastObjectSupport.ReadSingle(memory, PhaseFrameGlobal))
			&& (short)memory.ReadUInt16(instance + 0xB8) == 1)
		{
			host.StartBlastPhase(instance, 5);
			memory.WriteUInt32(instance + 0x1C8, 0);
			memory.WriteUInt16(instance + 0xB8, 0);
			host.RunBlastStep(instance, 2);
		}

		memory.WriteUInt16(instance + 0x1B8, memory.ReadUInt16(instance + 0xB8));
		host.UpdateBlastState(instance);
		host.AdvanceAnimation(instance);
		host.UpdateBlastTargets(instance);
		memory.WriteUInt16(instance + 0x14C, unchecked((byte)(memory.ReadUInt16(instance + 0x14C) + 0xF)));
		uint phase = memory.ReadUInt32(instance + 0x1C8);
		if (phase == 0x50)
		{
			uint target = memory.ReadUInt32(instance + 0x148);
			memory.WriteUInt32(instance + 0x1AC, memory.ReadUInt32(target + 0x44));
			memory.WriteUInt32(instance + 0x1B0, memory.ReadUInt32(target + 0x48));
			memory.WriteUInt32(instance + 0x1B4, memory.ReadUInt32(target + 0x4C));
			host.PlayEffectAt(instance + 0x1AC, 0x133);
			host.RunPeriodicAction(instance);
			phase = memory.ReadUInt32(instance + 0x1C8);
		}

		if (phase is 0x56 or 0x5C or 0x62 or 0x68 or 0x6E or 0x74)
			host.RunPeriodicAction(instance);
		if (memory.ReadUInt32(instance + 0x1C4) != 0)
			host.RaiseEvent(0xB6, instance);
	}
}
