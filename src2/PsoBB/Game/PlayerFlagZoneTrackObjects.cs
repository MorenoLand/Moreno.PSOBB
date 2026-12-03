using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The track globals of the player flag zones (0x00A8FD24..0x00A8FD5C): a track object, two zone index words, six sound slots, a texture list, a motion and a model archive; and the functions that release, play and draw them.</summary>
public static class PlayerFlagZoneTrackObjects
{
	/// <summary>The track object (deleted through its vtable slot 0).</summary>
	public const uint TrackObjectGlobal = 0x00A8FD24;

	/// <summary>The zone index word used while the draw mode at +0x8C is 1.</summary>
	public const uint SecondIndexGlobal = 0x00A8FD2C;

	/// <summary>The zone index word used while the draw mode at +0x8C is 0.</summary>
	public const uint FirstIndexGlobal = 0x00A8FD30;

	/// <summary>The first of the six sound slot dwords.</summary>
	public const uint SoundSlotTable = 0x00A8FD3C;

	/// <summary>The number of sound slots.</summary>
	public const int SoundSlotCount = 6;

	/// <summary>The track texture list.</summary>
	public const uint TexturesGlobal = 0x00A8FD54;

	/// <summary>The track motion.</summary>
	public const uint MotionGlobal = 0x00A8FD58;

	/// <summary>The track model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FD5C;

	/// <summary>The unsigned adjustment table (0 and 2^32 as floats) of the track frame count at 0x00939DC0.</summary>
	public const uint FrameLimitTable = 0x00939DC0;

	/// <summary>The unsigned adjustment table (0 and 2^32 as floats) of the track frame count result at 0x00939DC8.</summary>
	public const uint FrameCountTable = 0x00939DC8;

	/// <summary>The float step added to the frame at +0xC8 each update.</summary>
	public const uint FrameStepConstant = 0x00939DF8;

	private const uint FrameOffset = 0xC8;
	private const uint ModeOffset = 0x8C;
	private const uint PositionOffset = 0x38;

	/// <summary>
	/// The <c>0x0066D120</c> release: deletes the track object through its vtable slot 0 (flags 1) and clears its global when there is one, deletes the archive (<c>0x004066A8</c> with 1) and clears its global
	/// when there is one, then clears the motion, the textures and the six sound slots.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D120)]
	public static void Release(INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint track = memory.ReadUInt32(TrackObjectGlobal);
		if (track != 0)
		{
			host.DeleteThroughSlot(track, memory.ReadUInt32(memory.ReadUInt32(track)), 1);
			memory.WriteUInt32(TrackObjectGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}

		memory.WriteUInt32(MotionGlobal, 0);
		memory.WriteUInt32(TexturesGlobal, 0);
		for (uint slot = 0; slot < SoundSlotCount; slot++)
			memory.WriteUInt32(SoundSlotTable + slot * 4, 0);
	}

	/// <summary>
	/// The <c>0x0066D184</c> sound slot player (cdecl, one argument): for mode 0 (index word <see cref="FirstIndexGlobal"/>) or mode 1 (<see cref="SecondIndexGlobal"/>), when that word is not negative, plays each of the six
	/// sound slots at the low word of it, reading it again after every call. Always returns 1.
	/// </summary>
	/// <param name="mode">The mode.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1.</returns>
	[Original(0x0066D184)]
	public static uint PlaySoundSlots(uint mode, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (mode == 0)
			PlaySlotsAt(FirstIndexGlobal, memory, host);
		else if (mode == 1)
			PlaySlotsAt(SecondIndexGlobal, memory, host);
		return 1;
	}

	/// <summary>The <c>0x0066D210</c> track model draw (cdecl, one argument): draws the archive model at the index between the begin and end of a model draw.</summary>
	/// <param name="index">The archive entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D210)]
	public static void DrawTrackModel(uint index, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BeginModelDraw();
		host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index));
		host.EndModelDraw();
	}

	/// <summary>The <c>0x0066D234</c> posed track model draw (cdecl, two arguments): draws the archive model at the index posed by the track motion at the frame given as an integer, between the begin and end of a model draw.</summary>
	/// <param name="index">The archive entry index.</param>
	/// <param name="frame">The frame as a signed integer.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D234)]
	public static void DrawPosedTrackModel(uint index, int frame, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.BeginModelDraw();
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index);
		host.DrawPosedModel(model, memory.ReadUInt32(MotionGlobal), BitConverter.SingleToUInt32Bits(frame));
		host.EndModelDraw();
	}

	/// <summary>The <c>0x0066D274</c> track frame count (returns in <c>st0</c>): the count at +4 of the track motion as a signed integer, plus the table entry its sign bit selects. The motion is read without a null check.</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The count.</returns>
	[Original(0x0066D274)]
	public static double GetTrackFrameCount(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint count = memory.ReadUInt32(memory.ReadUInt32(MotionGlobal) + 4);
		return (double)unchecked((int)count) + ReadSingle(memory, FrameCountTable + (count >> 31) * 4);
	}

	/// <summary>
	/// The <c>0x0066D28C</c> track frame step: stores the frame at +0xC8 plus the step as a single, resets it to zero when the double sum exceeds the last frame of the track motion (count at +4 minus one, adjusted
	/// by the table when negative) or is unordered, then runs the zone base update.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D28C)]
	public static void StepTrackFrame(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double sum = (double)ReadSingle(memory, FrameStepConstant) + ReadSingle(memory, instance + FrameOffset);
		memory.WriteUInt32(instance + FrameOffset, BitConverter.SingleToUInt32Bits((float)sum));
		uint last = unchecked(memory.ReadUInt32(memory.ReadUInt32(MotionGlobal) + 4) - 1);
		double limit = (double)unchecked((int)last) + ReadSingle(memory, FrameLimitTable + (last >> 31) * 4);
		if (!(limit >= sum))
			memory.WriteUInt32(instance + FrameOffset, 0);
		host.UpdateZoneBase(instance);
	}

	/// <summary>
	/// The <c>0x0066D2D8</c> track zone draw: when the range gate (vtable slot +0x24, called with 550.0 and 40.0) accepts, plays the sound slots of the index word the mode at +0x8C selects, restarts the track when the clock
	/// changed, then draws model 0 and model 1 of the track archive posed at the truncated frame at +0xC8 under a pushed matrix, and releases the track selection when it restarted.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066D2D8)]
	public static void DrawTrackZone(uint instance, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CallRangeGate(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + PlayerFlagZoneObjects.RangeGateSlot), 0x44098000, 0x42200000) == 0)
			return;
		uint restarted = host.RestartTrackOnClockChange();
		uint mode = memory.ReadUInt32(instance + ModeOffset);
		if (mode == 0)
			PlaySlotsAt(FirstIndexGlobal, memory, host);
		else if (mode == 1)
			PlaySlotsAt(SecondIndexGlobal, memory, host);
		if (restarted != 0)
		{
			host.SelectDrawTables(0);
			host.ApplyTrackSelection();
		}

		host.BindTrackTextures();
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BeginModelDraw();
		host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		host.EndModelDraw();
		host.DisableRenderState();
		int frame = Truncate(ReadSingle(memory, instance + FrameOffset));
		host.BeginModelDraw();
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		host.DrawPosedModel(model, memory.ReadUInt32(MotionGlobal), BitConverter.SingleToUInt32Bits(frame));
		host.EndModelDraw();
		host.RestoreRenderState();
		host.PopMatrix();
		if (restarted != 0)
		{
			host.ReleaseTrackSelection();
			host.RestoreDrawTables();
		}
	}

	/// <summary>Plays the six sound slots at the low word of the index word at <paramref name="indexWord"/> when it is not negative, reading it again after each call.</summary>
	private static void PlaySlotsAt(uint indexWord, INativeMemory memory, IPlayerFlagZoneHost host)
	{
		uint value = memory.ReadUInt32(indexWord);
		if (unchecked((int)value) < 0)
			return;
		for (uint slot = 0; slot < SoundSlotCount; slot++)
		{
			host.PlaySoundSlot(memory.ReadUInt32(SoundSlotTable + slot * 4), (ushort)value);
			value = memory.ReadUInt32(indexWord);
		}
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The x87 truncating store: NaN and values outside the 32-bit range give the integer indefinite 0x80000000.</summary>
	private static int Truncate(double value)
	{
		double truncated = Math.Truncate(value);
		return double.IsNaN(truncated) || truncated < -2147483648.0 || truncated > 2147483647.0 ? int.MinValue : (int)truncated;
	}
}
