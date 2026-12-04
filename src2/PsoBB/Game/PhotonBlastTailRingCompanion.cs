using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The blast ring task at <c>0x00684A3C..0x00684C83</c> (vtable <c>0x00B38D50</c>; the constructor <c>0x00684AB0</c> is <see cref="BlastRenderTasks"/>).
/// </summary>
public static class RingBlastTaskObject
{
	/// <summary>The vtable of the task.</summary>
	public const uint Vtable = 0x00B38D50;

	/// <summary>The global holding the owning blast task whose position the draw follows.</summary>
	public const uint FollowedTaskGlobal = 0x00A48A54;

	/// <summary>The three tuning floats (1.0, 8.0 and 1.5) the initializer stores.</summary>
	public const uint TuningGlobals = 0x00A90574;

	/// <summary>The <c>0x00684A3C</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the task when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684A3C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x00684A60</c> destructor: stores <see cref="Vtable"/> and runs the field entity base destructor (<c>0x007BA1F0</c>).</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684A60)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldEntity(instance);
	}

	/// <summary>The <c>0x00684BA4</c> spin step (vtable slot 1): adds 0xB6 to the angle at +0x60.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00684BA4)]
	public static void Spin(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + 0x60, unchecked(memory.ReadUInt32(instance + 0x60) + 0xB6));
	}

	/// <summary>
	/// The <c>0x00684BB0</c> draw (vtable slot 2): follows the position of the task at <see cref="FollowedTaskGlobal"/> when there is one, then draws the two ring models at the task's position, the first turned by half the
	/// angle and the second by 0x10000 minus the angle.
	/// </summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684BB0)]
	public static void Draw(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint followed = memory.ReadUInt32(FollowedTaskGlobal);
		if (followed != 0)
		{
			memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(followed + 0x178));
			memory.WriteUInt32(instance + 0x40, memory.ReadUInt32(followed + 0x180));
		}

		host.DisableRenderState();
		host.PushMatrix();
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(instance + 0x90));
		host.TranslateMatrix(instance + 0x38);
		int angle = unchecked((int)memory.ReadUInt32(instance + 0x60));
		host.RotateMatrixY(unchecked((uint)((angle + (int)((uint)angle >> 31)) >> 1)));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x98));
		host.PopMatrix();
		host.PushMatrix();
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(instance + 0x94));
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(unchecked((uint)(0x10000 - (int)memory.ReadUInt32(instance + 0x60))));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(instance + 0x9C));
		host.PopMatrix();
		host.RestoreRenderState();
	}

	/// <summary>The <c>0x00684C64</c> tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00684C64)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
	}
}

/// <summary>
/// The Youlla companion blast task at <c>0x00684C84..0x00685123</c> (vtable <c>0x00B38DD0</c>; the constructor <c>0x00684D10</c> is <see cref="PhotonBlastInitializers.InitializeCompanion"/>).
/// </summary>
public static class CompanionBlastTaskObject
{
	/// <summary>The vtable of the task.</summary>
	public const uint Vtable = 0x00B38DD0;

	/// <summary>The global the initializer clears.</summary>
	public const uint ClearedGlobal = 0x00A90584;

	/// <summary>The float 100.0 at which the sub-state resets.</summary>
	public const uint ResetFrame = 0x0093C520;

	/// <summary>The float 116.0 after which the fade value drifts down.</summary>
	public const uint DriftStartFrame = 0x0093C514;

	/// <summary>The float -1.0 under which the fade value stops drifting.</summary>
	public const uint DriftFloor = 0x0093C51C;

	/// <summary>The float -0.15 added to the fade value each frame.</summary>
	public const uint DriftStep = 0x0093C518;

	/// <summary>The float 123.0 at which the task retires.</summary>
	public const uint RetireFrame = 0x0093C510;

	/// <summary>The <c>0x00684C84</c> deleting destructor (thiscall, ret 4): runs the destructor and frees the task when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684C84)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x00684CA8</c> destructor: stores <see cref="Vtable"/>, frees the trail buffer (<c>0x0067CC20</c>) and runs the blast sub-object destructor (<c>0x0067C61C</c>).</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684CA8)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.FreeTrailBuffer(instance);
		host.DestroyBlastSubObject(instance);
	}

	/// <summary>The <c>0x00684D04</c> initializer: clears <see cref="ClearedGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00684D04)]
	public static void ClearGlobal(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(ClearedGlobal, 0);
	}

	/// <summary>
	/// The <c>0x00684EA4</c> update (vtable slot 1): starts the task (+0x1A0) the first time the counter at +0x1A4 is 50, resets the sub-state when the counter is 100 and the sub-state is 1, copies the sub-state word, advances the
	/// animation, steps the frame word, counts the counter up, drifts the fade value at +0x184 down after 116 and retires the task (sets bit 0 of the word at +8) at 123.
	/// </summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684EA4)]
	public static void Update(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint counter = memory.ReadUInt32(instance + 0x1A4);
		if (counter == 0x32 && memory.ReadUInt32(instance + 0x1A0) == 0)
			memory.WriteUInt32(instance + 0x1A0, 1);
		int state = (short)memory.ReadUInt16(instance + 0xB8);
		if ((double)unchecked((int)counter) == PillaBlastTaskObject.ReadFloat(memory, ResetFrame) && state == 1)
		{
			host.SpawnEmitters(instance, 6);
			memory.WriteUInt32(instance + 0x1A4, 0);
			memory.WriteUInt16(instance + 0xB8, 0);
			state = 0;
		}

		memory.WriteUInt16(instance + 0x194, unchecked((ushort)state));
		host.AdvanceAnimation(instance);
		host.RefreshBlastSubObject(instance);
		memory.WriteUInt16(instance + 0x14C, (byte)(memory.ReadUInt16(instance + 0x14C) + 0xF));
		uint next = unchecked(memory.ReadUInt32(instance + 0x1A4) + 1);
		double frame = unchecked((int)next);
		memory.WriteUInt32(instance + 0x1A4, next);
		if (frame > PillaBlastTaskObject.ReadFloat(memory, DriftStartFrame))
		{
			float fade = PillaBlastTaskObject.ReadFloat(memory, instance + 0x184);
			if (fade > PillaBlastTaskObject.ReadFloat(memory, DriftFloor))
				memory.WriteUInt32(instance + 0x184, BitConverter.SingleToUInt32Bits((float)((double)fade + PillaBlastTaskObject.ReadFloat(memory, DriftStep))));
		}

		if (frame == PillaBlastTaskObject.ReadFloat(memory, RetireFrame))
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The <c>0x00684FB4</c> draw (vtable slot 2): while started (+0x1A0), draws the blast body at the task's position and angle with the additive blend state and the fade color at +0x184, and restores the blend globals.
	/// </summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00684FB4)]
	public static void Draw(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x1A0) == 0)
			return;
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(memory.ReadUInt32(instance + 0x60));
		BlastBlendState.Save(memory);
		host.BeginBlendPass();
		host.SetRenderStage(0);
		host.SetBlendFactors(0xFFFFFFFF, 0x800);
		host.SetBlendColor(instance + 0x184);
		host.PrepareBodyDraw(instance);
		host.DrawBody(instance);
		host.EndBlendPass();
		host.SetRenderStage(0xBF);
		host.RestoreBodyState(instance);
		BlastBlendState.Restore(memory);
		host.PopMatrix();
		host.RestoreRenderState();
	}
}
