using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The aura task (vtable <c>0x00B38B10</c>) as a native object: its destructors, the constructor that places it at an entity, the per-frame update and the draw.</summary>
public static partial class BlastRenderTasks
{
	/// <summary>The global the constructor stores at +4 (the aura node).</summary>
	public const uint AuraNodeGlobal = 0x009CB880;

	/// <summary>The table of colour quartets (16 bytes each) selected by the aura kind.</summary>
	public const uint AuraColorTable = 0x009CB820;

	/// <summary>The global holding the blast asset root.</summary>
	public const uint AssetRootGlobal = 0x00A9049C;

	/// <summary>The render flags word the draw raises.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>Where the draw saves the render flags word.</summary>
	public const uint SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The default draw colour the draw sets last.</summary>
	public const uint DefaultColor = 0x009FF9B0;

	/// <summary>The <c>0x0068306C</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068306C)]
	public static void DeleteAuraTask(uint instance, uint flags, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		DestroyAuraTask(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x00683090</c> destructor: stores the aura vtable and runs the blast task base destructor (<c>0x007BA1F0</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00683090)]
	public static void DestroyAuraTask(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, BlastTaskObject.AuraVtable);
		host.DestroyBlastTaskBase(instance);
	}

	/// <summary>
	/// The <c>0x006830E0</c> constructor (thiscall, parent, aura kind and a word entity id, ret 12): sets up the task from the blast assets, takes the colour quartet of the kind, follows the entity's position (raised by 2.0) when it exists,
	/// plays sound 0xB5 and returns the object. The kind indexes the colour table without a range check.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task list.</param>
	/// <param name="kind">The aura kind.</param>
	/// <param name="entityId">The followed entity's id (a word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x006830E0)]
	public static uint ConstructAuraTaskAtEntity(uint instance, uint parent, uint kind, ushort entityId, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBlastTaskBase(instance, parent);
		memory.WriteUInt32(instance, BlastTaskObject.AuraVtable);
		uint assets = memory.ReadUInt32(AssetRootGlobal);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(AuraNodeGlobal));
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(assets + 0x42C) + 0x28));
		uint counter = memory.ReadUInt32(memory.ReadUInt32(assets + 0x430) + 0x14);
		memory.WriteUInt32(instance + 0x9C, 0);
		memory.WriteUInt32(instance + 0x90, counter);
		uint count = memory.ReadUInt32(counter + 4);
		double limit = (double)unchecked((int)count) + PhotonBlastNativeFloats.Read(memory, 0x0093C318 + (count >> 31) * 4);
		PhotonBlastNativeFloats.Write(memory, instance + 0x94, (float)(limit + PhotonBlastNativeFloats.Read(memory, 0x0093C388)));
		memory.WriteUInt32(instance + 0x98, 0x3DCCCCCD);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(memory.ReadUInt32(assets + 0x42C) + 0x2C));
		memory.WriteUInt32(instance + 0x68, 0);
		uint row = AuraColorTable + kind * 16;
		memory.WriteUInt32(instance + 0x6C, 0x3F800000);
		memory.WriteUInt32(instance + 0xA0, memory.ReadUInt32(row));
		memory.WriteUInt32(instance + 0x70, 0);
		memory.WriteUInt32(instance + 0xA4, memory.ReadUInt32(row + 4));
		memory.WriteUInt32(instance + 0xA8, memory.ReadUInt32(row + 8));
		memory.WriteUInt32(instance + 0xAC, memory.ReadUInt32(row + 12));
		uint entity = host.FindEntity(entityId);
		if (entity != 0)
		{
			memory.WriteUInt32(instance + 0xB8, memory.ReadUInt32(entity + 0x38));
			memory.WriteUInt32(instance + 0xBC, memory.ReadUInt32(entity + 0x3C));
			memory.WriteUInt32(instance + 0xC0, memory.ReadUInt32(entity + 0x40));
		}

		PhotonBlastNativeFloats.Write(memory, instance + 0xBC, (float)(PhotonBlastNativeFloats.Read(memory, 0x0093C37C) + (double)PhotonBlastNativeFloats.Read(memory, instance + 0xBC)));
		memory.WriteUInt32(instance + 0xC4, 0x37);
		memory.WriteUInt32(instance + 0xB0, 0);
		memory.WriteUInt32(instance + 0xC8, 0x3DCCCCCD);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xCC, 2);
		host.PlaySound(0xB5);
		return instance;
	}

	/// <summary>
	/// The <c>0x006834B4</c> update (vtable slot): once the frame (+0xB0) passes the duration (+0xC4) the phase (+0xB4) becomes 1. Phase 0 raises the alpha (+0xA0) and the scales (+0x68, +0x70) by twice the step (+0xC8) until they reach 1.0;
	/// phase 1 lowers them again and sets bit 0 of the word at +8 (ending the task, without advancing the frame) once the frame passes the duration plus 1 / step. Otherwise the frame advances and the blend time at +0x9C grows by +0x98 until
	/// it reaches +0x94, where it wraps to 0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006834B4)]
	public static void StepAuraTask(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint frame = memory.ReadUInt32(instance + 0xB0);
		uint duration = memory.ReadUInt32(instance + 0xC4);
		uint phase;
		if (frame > duration)
		{
			memory.WriteUInt32(instance + 0xB4, 1);
			phase = 1;
		}
		else
		{
			phase = memory.ReadUInt32(instance + 0xB4);
		}

		if (phase == 0)
		{
			double one = PhotonBlastNativeFloats.Read(memory, 0x0093C33C);
			double alpha = PhotonBlastNativeFloats.Read(memory, instance + 0xA0);
			double boost = (double)PhotonBlastNativeFloats.Read(memory, instance + 0xC8) * PhotonBlastNativeFloats.Read(memory, 0x0093C338);
			if (!(alpha >= one))
				PhotonBlastNativeFloats.Write(memory, instance + 0xA0, (float)(alpha + boost));
			double scale = PhotonBlastNativeFloats.Read(memory, instance + 0x68);
			if (scale >= one)
			{
				memory.WriteUInt32(instance + 0x68, 0x3F800000);
				memory.WriteUInt32(instance + 0x70, 0x3F800000);
			}
			else
			{
				PhotonBlastNativeFloats.Write(memory, instance + 0x68, (float)(scale + boost));
				PhotonBlastNativeFloats.Write(memory, instance + 0x70, (float)(boost + PhotonBlastNativeFloats.Read(memory, instance + 0x70)));
			}
		}
		else if (phase == 1)
		{
			double floor = PhotonBlastNativeFloats.Read(memory, 0x0093C340);
			double step = PhotonBlastNativeFloats.Read(memory, instance + 0xC8);
			double alpha = PhotonBlastNativeFloats.Read(memory, instance + 0xA0);
			if (alpha > floor)
				PhotonBlastNativeFloats.Write(memory, instance + 0xA0, (float)(alpha - step));
			double scale = PhotonBlastNativeFloats.Read(memory, instance + 0x68);
			if (scale > floor)
			{
				PhotonBlastNativeFloats.Write(memory, instance + 0x68, (float)(scale - step));
				PhotonBlastNativeFloats.Write(memory, instance + 0x70, (float)((double)PhotonBlastNativeFloats.Read(memory, instance + 0x70) - step));
			}
			else
			{
				memory.WriteUInt32(instance + 0x68, 0);
				memory.WriteUInt32(instance + 0x70, 0);
			}

			double fadeFrames = PhotonBlastNativeFloats.Read(memory, 0x0093C33C) / step;
			double now = (double)unchecked((int)frame) + PhotonBlastNativeFloats.Read(memory, 0x0093C2F8 + (frame >> 31) * 4);
			double end = (double)unchecked((int)duration) + PhotonBlastNativeFloats.Read(memory, 0x0093C2F8 + (duration >> 31) * 4);
			if (now > fadeFrames + end)
			{
				memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
				return;
			}
		}

		memory.WriteUInt32(instance + 0xB0, frame + 1);
		double blend = PhotonBlastNativeFloats.Read(memory, instance + 0x9C);
		if (blend >= PhotonBlastNativeFloats.Read(memory, instance + 0x94))
			memory.WriteUInt32(instance + 0x9C, 0);
		else
			PhotonBlastNativeFloats.Write(memory, instance + 0x9C, (float)(blend + PhotonBlastNativeFloats.Read(memory, instance + 0x98)));
	}

	/// <summary>
	/// The <c>0x0068363C</c> draw (vtable slot): unless the scale at +0x68 or +0x70 equals 0.0 (or is NaN), draws the aura model at +0x34 at the position (+0xB8), turned by +0x60 and scaled, with the alpha capped at 1.0 and, on frames that
	/// are a multiple of the period (+0xCC), the colour channels set to 0.5; the colour channels and the render flags are restored afterwards. A period of zero divides by zero, as in the original.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068363C)]
	public static void DrawAuraTask(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.DisableRenderState();
		host.PushMatrix();
		host.TranslateMatrix(instance + 0xB8);
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.ScaleMatrix(instance + 0x68);
		double zero = PhotonBlastNativeFloats.Read(memory, 0x0093C334);
		if (!IsEqualOrUnordered(zero, PhotonBlastNativeFloats.Read(memory, instance + 0x68)) && !IsEqualOrUnordered(zero, PhotonBlastNativeFloats.Read(memory, instance + 0x70)))
			DrawModelBlended(instance, memory, host);

		host.PopMatrix();
		host.RestoreRenderState();
	}

	private static bool IsEqualOrUnordered(double left, double right) => !(left < right) && !(left > right);

	private static void DrawModelBlended(uint instance, INativeMemory memory, IPhotonBlastNativeHost host)
	{
		uint alphaBits = memory.ReadUInt32(instance + 0xA0);
		uint greenBits = memory.ReadUInt32(instance + 0xA4);
		uint blueBits = memory.ReadUInt32(instance + 0xA8);
		uint extraBits = memory.ReadUInt32(instance + 0xAC);
		double alpha = BitConverter.UInt32BitsToSingle(alphaBits);
		uint period = memory.ReadUInt32(instance + 0xCC);
		if (memory.ReadUInt32(instance + 0xB0) % period == 0)
		{
			memory.WriteUInt32(instance + 0xA4, 0x3F000000);
			memory.WriteUInt32(instance + 0xA8, 0x3F000000);
			memory.WriteUInt32(instance + 0xAC, 0x3F000000);
		}

		uint flags = memory.ReadUInt32(RenderFlagsGlobal);
		double cap = PhotonBlastNativeFloats.Read(memory, 0x0093C32C);
		memory.WriteUInt32(SavedRenderFlagsGlobal, flags);
		memory.WriteUInt32(RenderFlagsGlobal, flags | 0x10);
		if (!(cap > alpha))
			alpha = cap;
		PhotonBlastNativeFloats.Write(memory, instance + 0xA0, (float)alpha);
		host.BeginBlendPass();
		host.SetColor(instance + 0xA0);
		host.DrawBlendedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0x90), memory.ReadUInt32(instance + 0x9C));
		host.EndBlendPass();
		host.SetColor(DefaultColor);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		memory.WriteUInt32(instance + 0xA0, alphaBits);
		memory.WriteUInt32(instance + 0xA4, greenBits);
		memory.WriteUInt32(instance + 0xA8, blueBits);
		memory.WriteUInt32(instance + 0xAC, extraBits);
	}
}
