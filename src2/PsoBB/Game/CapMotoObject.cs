using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The cap_moto map object (vtable <c>0x00B256A0</c>, constructed by <c>0x00615B14</c> on the <c>0x006132E4</c> base)
/// whose unit loads <c>bm_fs_obj_cap_moto.bml</c> (descriptor <c>0x009C4A48</c>) into <c>0x00A8EAD0</c> and keeps a motion
/// object at <c>0x00A8EAC0</c> that is told to advance whenever the clock at <c>0x00A9C4EC</c> changes.
/// </summary>
public static partial class CapMotoObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B256A0;

	/// <summary>The native address of the clock dword the update compares with <see cref="LastClock"/>.</summary>
	public const uint ClockAddress = 0x00A9C4EC;

	/// <summary>Gets or sets the motion object at <c>0x00A8EAC0</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EAC0)]
	public static uint Motion { get; set; }

	/// <summary>Gets or sets the clock value the update last saw at <c>0x00A8EACC</c>.</summary>
	[OriginalGlobal(0x00A8EACC)]
	public static uint LastClock { get; set; }

	/// <summary>
	/// The <c>0x00615924</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00615924)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>
	/// The <c>0x00615948</c> destructor: stores <see cref="Vtable"/>, releases the colliders, unregisters the entity and
	/// runs the base destructor <c>0x006131F4</c> (<see cref="CapsuleMapObjectCommon.DestroyPlain"/>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00615948)]
	public static void Destroy(uint instance, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DestroyPlain(instance, Vtable, memory, host);

	/// <summary>
	/// The <c>0x006159B0</c> draw step (vtable slot 2): when the in-view check (slot 9) passes, starts the motion draw
	/// (<c>0x00835F78</c>, then slot 3 of <see cref="Motion"/> with 4) when a motion object exists, pushes the matrix,
	/// translates to the position (+0x38), rotates by the yaw (+0x60), binds the textures (+0x24), draws the chunk model
	/// at +0x34 (<c>0x00831758</c>) and pops the matrix; with a motion object it then calls its slot 4 and ends the
	/// motion draw (<c>0x0083603C</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x006159B0)]
	public static void Draw(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint ReadAt(int offset) => memory.ReadUInt32(unchecked(instance + (uint)offset));
		if (host.IsInView(instance, ReadAt(CapsuleMapObjectCommon.RangeAOffset), ReadAt(CapsuleMapObjectCommon.RangeBOffset)) == 0)
		{
			return;
		}
		if (Motion != 0)
		{
			host.BeginMotion();
			host.MotionSlot3(Motion, 4);
		}
		host.PushMatrix();
		host.Translate(unchecked(instance + CapsuleMapObjectCommon.PositionOffset));
		host.RotateY(0, ReadAt(CapsuleMapObjectCommon.YawOffset));
		host.BindTextures(ReadAt(CapsuleMapObjectCommon.TexturesOffset));
		host.DrawChunkModel(ReadAt(CapsuleMapObjectCommon.RecordOffset));
		host.PopMatrix();
		uint motion = Motion;
		if (motion != 0)
		{
			host.MotionSlot4(motion);
			host.EndMotion();
		}
	}

	/// <summary>
	/// The <c>0x00615A2C</c> frame sync (vtable slot 1): when the clock at <see cref="ClockAddress"/> differs from
	/// <see cref="LastClock"/>, stores it there and, when a motion object exists, calls its slot 2 with <c>(0, 5)</c>.
	/// </summary>
	/// <param name="memory">The native memory holding the clock.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00615A2C)]
	public static void SyncMotion(INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint clock = memory.ReadUInt32(ClockAddress);
		if (clock == LastClock)
		{
			return;
		}
		uint motion = Motion;
		LastClock = clock;
		if (motion != 0)
		{
			host.MotionSlot2(motion, 0, 5);
		}
	}
}
