using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The Farlla photon blast object (vtable <c>0x00B38508</c>): its deleting destructor, per-frame step and draw, and the tuning and model globals it shares (<c>0x00A904D4</c>, <c>0x00A904E0</c>). The step builds
/// its position records in stack locals; when the entity of the slot at +0x17C is missing the original passes whatever those locals held, and the port passes zeros.
/// </summary>
public static class FarllaBlastObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38508;

	/// <summary>The tuning triplet written by <see cref="InitializeTuning"/>.</summary>
	public const uint TuningGlobal = 0x00A904D4;

	/// <summary>The global holding the model instance.</summary>
	public const uint ModelGlobal = 0x00A904E0;

	/// <summary>The table of sixteen target pointers the step walks.</summary>
	public const uint TargetTable = 0x00AAD6E0;

	/// <summary>The float 140.0 the frame counter is compared with first (ends the blast).</summary>
	public const uint EndFrameGlobal = 0x0093C110;

	/// <summary>The float 130.0.</summary>
	public const uint BurstFrameGlobal = 0x0093C10C;

	/// <summary>The float 133.0.</summary>
	public const uint FirstEffectFrameGlobal = 0x0093C120;

	/// <summary>The float 135.0.</summary>
	public const uint SecondEffectFrameGlobal = 0x0093C11C;

	/// <summary>The float 138.0 after which the color fades.</summary>
	public const uint FadeFrameGlobal = 0x0093C108;

	/// <summary>The float -0.15 added to the fade value at +0x184 each frame.</summary>
	public const uint FadeStepGlobal = 0x0093C114;

	/// <summary>The float -1.0 below which the fade value stops.</summary>
	public const uint FadeFloorGlobal = 0x0093C118;

	/// <summary>The float 5.0 added to the height for the second burst effect.</summary>
	public const uint SecondHeightGlobal = 0x0093C124;

	/// <summary>The float 10.0 added to the height of the effect positions.</summary>
	public const uint EffectHeightGlobal = 0x0093C128;

	/// <summary>The float 30.0 added to the height of the pulse effect position.</summary>
	public const uint PulseHeightGlobal = 0x0093C12C;

	/// <summary>The 0x00680AE4 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00680AE4)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IPhotonBlastObjectHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00680B08 destructor: stores the vtable, runs the vtable slot 13 function and the second teardown step, removes the object from the entity table, releases its colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00680B08)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastObjectHost host) =>
		PhotonBlastObjectSupport.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x00680B80 function: deletes the model instance at 0x00A904E0 (flags 1) unless it is zero and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00680B80)]
	public static void ReleaseModel(INativeMemory memory, IPhotonBlastObjectHost host) => PhotonBlastObjectSupport.ReleaseModel(ModelGlobal, memory, host);

	/// <summary>The 0x0068137C function: writes 1.0, 8.0 and 1.5 to 0x00A904D4, 0x00A904D8 and 0x00A904DC.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0068137C)]
	public static void InitializeTuning(INativeMemory memory) => PhotonBlastObjectSupport.WriteTuning(TuningGlobal, memory);

	/// <summary>
	/// The 0x0068139C loader: allocates 0x14 bytes and, when that works, constructs a model instance from the model at +8 of the record at +0x42C of the object at 0x00A9049C; stores the instance (or zero)
	/// in 0x00A904E0 and returns it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The model instance, or zero.</returns>
	[Original(0x0068139C)]
	public static uint LoadModel(INativeMemory memory, IPhotonBlastObjectHost host) => PhotonBlastObjectSupport.LoadModel(ModelGlobal, false, memory, host);

	/// <summary>
	/// The 0x00681240 draw (vtable slot 2): with the enable word at +0x1A0 set, draws the object with the model at 0x00A904E0 (texture shift by the signed word at +0x14C) and the color record at +0x184, saving and
	/// restoring the render words at 0x00AF034C..0x00AF037C around the draw.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00681240)]
	public static void Draw(uint instance, INativeMemory memory, IPhotonBlastObjectHost host) =>
		PhotonBlastObjectSupport.Draw(instance, 0x1A0, ModelGlobal, 0x184, memory, host);

	/// <summary>
	/// The 0x00680EFC step (vtable slot 1, thiscall): counts frames at +0x1A4 and acts on frames 50 (pulse effect), 100 (next phase when the word at +0xB8 is 1), 130, 133 and 135 (effects at the entity), 140 (collider
	/// pass and target marks) and after 138 (color fade at +0x184). The frame count is read from memory again after every call, as the original does.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00680EFC)]
	public static void Step(uint instance, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		uint counter = unchecked(memory.ReadUInt32(instance + 0x1A4) + 1);
		memory.WriteUInt32(instance + 0x1A4, counter);
		if (counter == 0x32 && memory.ReadUInt32(instance + 0x1A0) == 0)
		{
			ushort slot = memory.ReadUInt16(instance + 0x17C);
			memory.WriteUInt32(instance + 0x1A0, 1);
			uint entity = host.FindEntity(slot);
			uint[] position = new uint[3];
			if (entity != 0)
			{
				position[0] = memory.ReadUInt32(entity + 0x38);
				position[1] = PhotonBlastObjectSupport.Bits((float)((double)PhotonBlastObjectSupport.ReadSingle(memory, PulseHeightGlobal) + PhotonBlastObjectSupport.ReadSingle(memory, entity + 0x3C)));
				position[2] = memory.ReadUInt32(entity + 0x40);
			}

			uint effect = host.Allocate(0xD0);
			if (effect != 0)
				host.ConstructPulseEffect(effect, instance, 0, position, 0x78);
			counter = memory.ReadUInt32(instance + 0x1A4);
		}

		if (counter == 0x64 && (short)memory.ReadUInt16(instance + 0xB8) == 1)
		{
			host.StartBlastPhase(instance, 1);
			memory.WriteUInt32(instance + 0x1A4, 0);
			memory.WriteUInt16(instance + 0xB8, 0);
			host.RunBlastStep(instance, 0);
		}

		memory.WriteUInt16(instance + 0x194, memory.ReadUInt16(instance + 0xB8));
		host.UpdateBlastState(instance);
		host.AdvanceAnimation(instance);
		host.UpdateBlastTargets(instance);
		double frame = (int)memory.ReadUInt32(instance + 0x1A4);
		memory.WriteUInt16(instance + 0x14C, unchecked((byte)(memory.ReadUInt16(instance + 0x14C) + 0xF)));
		if (PhotonBlastObjectSupport.CompareEqual(frame, PhotonBlastObjectSupport.ReadSingle(memory, EndFrameGlobal)))
		{
			EndBlast(instance, memory, host);
			frame = (int)memory.ReadUInt32(instance + 0x1A4);
		}

		if (PhotonBlastObjectSupport.CompareEqual(frame, PhotonBlastObjectSupport.ReadSingle(memory, BurstFrameGlobal)))
		{
			PlayBurstEffects(instance, memory, host);
			frame = (int)memory.ReadUInt32(instance + 0x1A4);
		}

		if (PhotonBlastObjectSupport.CompareEqual(frame, PhotonBlastObjectSupport.ReadSingle(memory, FirstEffectFrameGlobal))
			|| PhotonBlastObjectSupport.CompareEqual(frame, PhotonBlastObjectSupport.ReadSingle(memory, SecondEffectFrameGlobal)))
		{
			PlayEntityEffect(instance, memory, host);
			frame = (int)memory.ReadUInt32(instance + 0x1A4);
		}

		if (!PhotonBlastObjectSupport.CompareBelowOrEqual(frame, PhotonBlastObjectSupport.ReadSingle(memory, FadeFrameGlobal)))
		{
			float fade = PhotonBlastObjectSupport.ReadSingle(memory, instance + 0x184);
			if (!PhotonBlastObjectSupport.CompareBelowOrEqual(fade, PhotonBlastObjectSupport.ReadSingle(memory, FadeFloorGlobal)))
				memory.WriteUInt32(instance + 0x184, PhotonBlastObjectSupport.Bits((float)((double)fade + PhotonBlastObjectSupport.ReadSingle(memory, FadeStepGlobal))));
		}

		if (memory.ReadUInt32(instance + 0x1A0) != 0)
			host.RaiseEvent(0xB6, instance);
	}

	private static void EndBlast(uint instance, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		host.ClearHitBuffer();
		host.RunColliderPass(instance);
		uint colliders = memory.ReadUInt32(instance + 0xA4);
		if ((memory.ReadUInt32(colliders + 0x18) & 0x100000) == 0)
			return;
		for (uint index = 0; index < 16; index++)
		{
			uint target = memory.ReadUInt32(TargetTable + index * 4);
			if (target != 0)
				host.MarkTarget(memory.ReadUInt16(target + 0x1C), 0, memory.ReadUInt32(instance + 0x150), 0);
		}
	}

	private static void PlayBurstEffects(uint instance, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		uint entity = host.FindEntity(memory.ReadUInt16(instance + 0x17C));
		uint[] position = new uint[3];
		float height = 0;
		if (entity != 0)
		{
			position[0] = memory.ReadUInt32(entity + 0x38);
			height = PhotonBlastObjectSupport.ReadSingle(memory, entity + 0x3C);
			position[2] = memory.ReadUInt32(entity + 0x40);
		}

		position[1] = PhotonBlastObjectSupport.Bits((float)((double)height + PhotonBlastObjectSupport.ReadSingle(memory, EffectHeightGlobal)));
		host.PlayEffectAtLocal(position, 0x151);
		position[1] = PhotonBlastObjectSupport.Bits((float)((double)PhotonBlastObjectSupport.ReadSingle(memory, SecondHeightGlobal) + BitConverter.UInt32BitsToSingle(position[1])));
		host.PlayEffectAtLocal(position, 0x15F);
	}

	private static void PlayEntityEffect(uint instance, INativeMemory memory, IPhotonBlastObjectHost host)
	{
		uint entity = host.FindEntity(memory.ReadUInt16(instance + 0x17C));
		uint[] position = new uint[3];
		if (entity != 0)
		{
			position[0] = memory.ReadUInt32(entity + 0x38);
			position[1] = PhotonBlastObjectSupport.Bits((float)((double)PhotonBlastObjectSupport.ReadSingle(memory, EffectHeightGlobal) + PhotonBlastObjectSupport.ReadSingle(memory, entity + 0x3C)));
			position[2] = memory.ReadUInt32(entity + 0x40);
		}

		host.PlayEffectAtLocal(position, 0x151);
	}
}
