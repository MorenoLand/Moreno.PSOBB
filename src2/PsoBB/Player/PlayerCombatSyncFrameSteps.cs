using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player's motion step (<c>0x00699384</c>) and combo window tick (<c>0x0069941C</c>).</summary>
public interface IPlayerCombatSyncFrameStepHost
{
	/// <summary>0x00687670 (thiscall): returns the player's body pose in ax.</summary>
	uint GetBodyPose(uint instance);

	/// <summary>0x007AAC60 (thiscall, two pointer arguments, ret 8): advances the motion track into the two displacement cells and returns the track scalar in st0.</summary>
	float AdvanceMotionTrack(uint instance, uint deltaX, uint deltaZ);

	/// <summary>0x0077774C (thiscall): clears the pending velocity at +0x30C..+0x314.</summary>
	void ClearPendingVelocity(uint instance);

	/// <summary>0x00694198 (thiscall): probes the ground under the pending step; nonzero when the step must be dropped.</summary>
	uint ProbePendingStepGround(uint instance);

	/// <summary>0x00693844 (thiscall): evaluates the pending step; zero when it is clear.</summary>
	uint EvaluatePendingStep(uint instance);

	/// <summary>0x00777724 (thiscall): adds the pending velocity to the position; the eax it leaves is returned.</summary>
	uint ApplyPendingVelocity(uint instance);

	/// <summary>0x006A3180 (thiscall on the combo window at +0x8A4): ticks the window timer when the window is armed.</summary>
	uint TickArmedComboTimer(uint window);

	/// <summary>0x006A3190 (thiscall on the combo window at +0x8A4): decrements the window timer, closing the window when it runs out.</summary>
	uint TickComboTimer(uint window);

	/// <summary>0x0069792C (thiscall on the equipment table at +0xDF8, one argument, ret 4): returns the item in an equipment slot, or zero.</summary>
	uint GetEquipmentSlot(uint table, int slot);
}

/// <summary>Two per-frame steps of the player (called by <c>0x00698FA8</c>): the motion track step and the combo window tick.</summary>
public static class PlayerCombatSyncFrameSteps
{
	/// <summary>The float global (<c>0x0093DAEC</c>, 0.0) below which the motion track scalar drops the pending velocity.</summary>
	public const uint MotionTrackLimitGlobal = 0x0093DAEC;

	/// <summary>The offset of the combo window inside the player (<c>+0x8A4</c>).</summary>
	public const uint ComboWindowOffset = 0x8A4;

	/// <summary>
	/// The <c>0x00699384</c> motion step (thiscall): unless the pose is 6..9 or 0x11, flag 4 is set, the +0xB8/+0xBA words differ, state bit 0x20000000
	/// is clear or flag 0x40 is set, advances the motion track into the pending velocity, drops it when the scalar is below the limit or the ground probe
	/// fails, and applies it when the step is clear. Returns the eax the original leaves (the pose, the word, the state or the last callee's result).
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The eax at return.</returns>
	[Original(0x00699384)]
	public static uint StepMotionTrack(uint instance, INativeMemory memory, IPlayerCombatSyncFrameStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int pose = (short)host.GetBodyPose(instance);
		if (pose >= 6 && (pose <= 9 || pose == 0x11))
			return unchecked((uint)pose);
		uint flags = memory.ReadUInt32(instance + 0xB0);
		if ((flags & 4) != 0)
			return unchecked((uint)pose);
		short word = unchecked((short)memory.ReadUInt16(instance + 0xB8));
		if (word != unchecked((short)memory.ReadUInt16(instance + 0xBA)))
			return unchecked((uint)(int)word);
		uint state = memory.ReadUInt32(instance + 0xB4);
		if ((state & 0x20000000) == 0 || (flags & 0x40) != 0)
			return state;
		float track = host.AdvanceMotionTrack(instance, instance + 0x30C, instance + 0x314);
		if (!(track >= BitConverter.UInt32BitsToSingle(memory.ReadUInt32(MotionTrackLimitGlobal))))
			host.ClearPendingVelocity(instance);
		if (host.ProbePendingStepGround(instance) != 0)
			host.ClearPendingVelocity(instance);
		uint blocked = host.EvaluatePendingStep(instance);
		if (blocked != 0)
			return blocked;
		return host.ApplyPendingVelocity(instance);
	}

	/// <summary>
	/// The <c>0x0069941C</c> combo window tick (thiscall): in pose 0 with flag 0x10 sets bit 0 of the window flags (+0x8AC); in pose 8, or with a slot 6
	/// weapon of kind 0x14 grade 2 or kind 0x42/0x43 grade 1, ticks the armed timer; otherwise ticks the timer while flag 0x10 is set. Returns the eax left.
	/// </summary>
	/// <param name="instance">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new window flags, the flags at +0xB0 or the timer callee's result.</returns>
	[Original(0x0069941C)]
	public static uint TickComboWindow(uint instance, INativeMemory memory, IPlayerCombatSyncFrameStepHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint window = instance + ComboWindowOffset;
		int pose = (short)host.GetBodyPose(instance);
		if (pose == 0)
		{
			uint flags = memory.ReadUInt32(instance + 0xB0);
			if ((flags & 0x10) == 0)
				return flags;
			uint value = memory.ReadUInt32(instance + 0x8AC) | 1;
			memory.WriteUInt32(instance + 0x8AC, value);
			return value;
		}
		if (pose == 8)
			return host.TickArmedComboTimer(window);
		uint item = host.GetEquipmentSlot(instance + 0xDF8, 6);
		if (item != 0)
		{
			byte kind = memory.ReadByte(item + 0xF3);
			if (kind == 0x14 && memory.ReadByte(item + 0xF4) == 2)
				return host.TickArmedComboTimer(window);
			if ((kind == 0x42 || kind == 0x43) && memory.ReadByte(item + 0xF4) == 1)
				return host.TickArmedComboTimer(window);
		}
		uint state = memory.ReadUInt32(instance + 0xB0);
		if ((state & 0x10) == 0)
			return state;
		return host.TickComboTimer(window);
	}
}
