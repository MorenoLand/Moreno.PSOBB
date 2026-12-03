using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of <see cref="KenkyuComObject.IsInView"/>.</summary>
public interface IKenkyuComViewHost
{
	/// <summary>0x0078EA50 (cdecl, two arguments): the squared planar (XZ) distance between two points, returned in <c>st(0)</c>.</summary>
	/// <param name="first">The first point's address.</param>
	/// <param name="second">The second point's address.</param>
	/// <returns>The squared distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007BA468 (thiscall, two arguments, ret 8): the field entity's own in-view check.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint DefaultIsInView(uint instance, uint first, uint second);
}

/// <summary>
/// The kenkyu computer capsule object (vtable <c>0x00B258E8</c>, on the <c>0x00628EF4</c> capsule base): a research lab
/// computer from <c>bm_fs_obj_kenkyu_com.bml</c> whose model tree (+0x34 and the +0x2C/+0x30 chain) is animated by four
/// motion players kept at <c>0x00A8EB00</c>; the players restart whenever the clock at <c>0x00A9C4EC</c> changes.
/// </summary>
public static class KenkyuComObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B258E8;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeWordGlobal = 0x009C4AAC;

	/// <summary>The collider template table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C4AB0;

	/// <summary>The BML descriptor the loader constructs the archive from.</summary>
	public const uint ModelDescriptor = 0x009C4A9C;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The global holding the task list the constructor passes to the capsule base constructor.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The global holding the shared model archive (0 when not loaded).</summary>
	public const uint ArchiveGlobal = 0x00A8EB24;

	/// <summary>The first of the four motion player globals (consecutive dwords).</summary>
	public const uint MotionsGlobal = 0x00A8EB00;

	/// <summary>The number of motion players.</summary>
	public const int MotionCount = 4;

	/// <summary>The first of the four globals receiving the model words (+4 of the animated model records), consecutive dwords.</summary>
	public const uint ModelWordsGlobal = 0x00A8EB10;

	/// <summary>The global holding the clock value the draw step last saw.</summary>
	public const uint LastClockGlobal = 0x00A8EB20;

	/// <summary>The global holding the field camera object (its position vector is at +0x178).</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The offset of the camera's position vector.</summary>
	public const uint CameraPositionOffset = 0x178;

	/// <summary>The offset of the word the in-view override sets to 1 when the camera is in range.</summary>
	public const uint InRangeOffset = 0x1E;

	/// <summary>The bit set in the flags dword at +0x30 by the constructor.</summary>
	public const uint FlagsBit = 0x40000000;

	/// <summary>The offset of the flags dword.</summary>
	public const uint FlagsOffset = 0x30;

	/// <summary>The bits of <c>50.0f</c>, stored at +0xC4.</summary>
	public const uint RangeB = 0x42480000;

	/// <summary>The argument the motion players' slot 3 receives while drawing.</summary>
	public const int DrawMotionArgument = 7;

	/// <summary>
	/// The <c>0x00616F6C</c> deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00616F6C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ICapsuleMapObjectHost host) =>
		CapsuleMapObjectCommon.DeletingDestroy(instance, flags, value => Destroy(value, memory, host), host);

	/// <summary>
	/// The <c>0x00616F90</c> destructor: stores <see cref="Vtable"/>, releases the colliders (<c>0x007B9C8C</c>),
	/// unregisters the entity (<c>0x007B4E84</c>) and runs the capsule base destructor (<c>0x00628D94</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00616F90)]
	public static void Destroy(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.ReleaseColliders(instance);
		host.UnregisterEntity(instance);
		host.DestroyCapsuleBase(instance);
	}

	/// <summary>
	/// The <c>0x00616FF8</c> in-view check (vtable slot 9, thiscall, two arguments): when the squared second argument,
	/// read as a float, exceeds the squared planar distance from the position (+0x38) to the camera
	/// (<c>[0x00A48A54] + 0x178</c>), sets the word at +0x1E to 1 and returns 1; otherwise returns the field entity's check
	/// (<c>0x007BA468</c>) of both arguments.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument (the draw range dword).</param>
	/// <param name="second">The second argument (the float bits of the radius).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00616FF8)]
	public static uint IsInView(uint instance, uint first, uint second, INativeMemory memory, IKenkyuComViewHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float radius = BitConverter.UInt32BitsToSingle(second);
		double distance = host.PlanarDistanceSquared(unchecked(instance + CapsuleMapObjectCommon.PositionOffset),
			unchecked(memory.ReadUInt32(CameraGlobal) + CameraPositionOffset));
		if ((double)radius * radius > distance)
		{
			memory.WriteUInt16(unchecked(instance + InRangeOffset), 1);
			return 1;
		}
		return host.DefaultIsInView(instance, first, second);
	}

	/// <summary>
	/// The <c>0x00617050</c> draw step (vtable slot 2): stores the in-view result (slot 9) at +0xE0 and draws only when it
	/// is 1. When the clock (<see cref="CapMotoObject.ClockAddress"/>) differs from <see cref="LastClockGlobal"/> it stores
	/// it and calls slot 2 of the four motion players with <c>(0, 2)</c>, <c>(0, -2)</c>, <c>(0, 1)</c> and <c>(0, -1)</c>.
	/// It then starts the motion draw, pushes the matrix, translates to the position (+0x38), rotates by the yaw (+0x60),
	/// binds the textures (+0x24) and draws the model of the record at +0x34, turns render state 0x1C off and draws the
	/// models of the chain (+0x2C, then +0x30 three times), calling slot 3 of the players 3, 2, 1 and 0 with 7 before each
	/// of the last four; it finally restores the state, pops the matrix and ends the motion draw.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00617050)]
	public static void Draw(uint instance, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint ReadAt(uint address) => memory.ReadUInt32(address);
		int view = host.IsInView(instance, ReadAt(unchecked(instance + CapsuleMapObjectCommon.RangeAOffset)),
			ReadAt(unchecked(instance + CapsuleMapObjectCommon.RangeBOffset)));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.ViewResultOffset), unchecked((uint)view));
		if (view != 1)
		{
			return;
		}
		uint clock = ReadAt(CapMotoObject.ClockAddress);
		if (clock != ReadAt(LastClockGlobal))
		{
			memory.WriteUInt32(LastClockGlobal, clock);
			RestartMotion(0, 2, memory, host);
			RestartMotion(1, -2, memory, host);
			RestartMotion(2, 1, memory, host);
			RestartMotion(3, -1, memory, host);
		}
		host.BeginMotion();
		host.PushMatrix();
		host.Translate(unchecked(instance + CapsuleMapObjectCommon.PositionOffset));
		host.RotateY(0, ReadAt(unchecked(instance + CapsuleMapObjectCommon.YawOffset)));
		host.BindTextures(ReadAt(unchecked(instance + CapsuleMapObjectCommon.TexturesOffset)));
		uint record = ReadAt(unchecked(instance + CapsuleMapObjectCommon.RecordOffset));
		host.DrawModel(ReadAt(unchecked(record + 4)));
		host.DisableFog();
		DrawMotionNode(3, memory, host);
		record = ReadAt(unchecked(record + 0x2C));
		host.DrawModel(ReadAt(unchecked(record + 4)));
		DrawMotionNode(2, memory, host);
		record = ReadAt(unchecked(record + 0x30));
		host.DrawModel(ReadAt(unchecked(record + 4)));
		DrawMotionNode(1, memory, host);
		record = ReadAt(unchecked(record + 0x30));
		host.DrawModel(ReadAt(unchecked(record + 4)));
		DrawMotionNode(0, memory, host);
		record = ReadAt(unchecked(record + 0x30));
		host.DrawModel(ReadAt(unchecked(record + 4)));
		host.RestoreFog();
		host.PopMatrix();
		host.EndMotion();
	}

	private static void RestartMotion(uint index, int second, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		uint motion = memory.ReadUInt32(MotionsGlobal + 4 * index);
		if (motion != 0)
		{
			host.MotionSlot2(motion, 0, second);
		}
	}

	private static void DrawMotionNode(uint index, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		uint motion = memory.ReadUInt32(MotionsGlobal + 4 * index);
		if (motion != 0)
		{
			host.MotionSlot3(motion, DrawMotionArgument);
		}
	}

	/// <summary>
	/// The <c>0x006171A0</c> release: deletes each motion player that is set through its vtable slot 0 (flags 1) and clears
	/// it, clears the four model words and <see cref="LastClockGlobal"/>, then deletes the model archive (<c>0x004066A8</c>
	/// with flags 1) when set and clears it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006171A0)]
	public static void Release(INativeMemory memory, ICapMotoSetupHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint index = 0; index < MotionCount; index++)
		{
			uint motion = memory.ReadUInt32(MotionsGlobal + 4 * index);
			if (motion != 0)
			{
				host.DeleteMotion(motion, 1);
				memory.WriteUInt32(MotionsGlobal + 4 * index, 0);
			}
		}
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(LastClockGlobal, 0);
		for (uint index = 0; index < MotionCount; index++)
		{
			memory.WriteUInt32(ModelWordsGlobal + 4 * index, 0);
		}
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>
	/// The <c>0x0061727C</c> constructor (thiscall, one argument): runs the capsule base constructor under the task list
	/// (<c>[0x00ACA350]</c>), stores <see cref="Vtable"/> and the dword at <see cref="TypeWordGlobal"/> at +4, applies the
	/// set data (slot 5, <c>0x007BA33C</c>), takes +0x34 and +0x24 from words +8 and +0xC of the archive's parts record
	/// (+0x42C), sets bit 30 of the flags, stores the view ranges 500 and 50 at +0xC0 and +0xC4, initializes the colliders
	/// (<see cref="ColliderTable"/>, 1), transforms them, registers the entity and runs the capsule construction tail.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="setData">The set data argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address (the original's <c>eax</c>).</returns>
	[Original(0x0061727C)]
	public static uint Construct(uint instance, uint setData, INativeMemory memory, ICapsuleMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructCapsuleBase(instance, memory.ReadUInt32(TaskListGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeWordGlobal));
		host.ApplySetData(instance, setData);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint parts = memory.ReadUInt32(unchecked(archive + CapMotoObject.PartsRecordOffset));
		uint flags = memory.ReadUInt32(unchecked(instance + FlagsOffset));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.RecordOffset), memory.ReadUInt32(unchecked(parts + 8)));
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.TexturesOffset), memory.ReadUInt32(unchecked(parts + 0xC)));
		memory.WriteUInt32(unchecked(instance + FlagsOffset), flags | FlagsBit);
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.RangeAOffset), CapsuleMapObjectCommon.RangeA);
		memory.WriteUInt32(unchecked(instance + CapsuleMapObjectCommon.RangeBOffset), RangeB);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.TransformColliders(instance);
		host.RegisterEntity(instance);
		host.FinishCapsuleConstruction(instance);
		return instance;
	}

	/// <summary>
	/// The <c>0x0061735C</c> loader: allocates the 0x440-byte model archive (<c>0x008581C5</c>) and constructs it from
	/// <see cref="ModelDescriptor"/> (<c>0x005B7A84</c> with 1, descriptor, 0, 0, 0), stores it in
	/// <see cref="ArchiveGlobal"/>, follows the parts record to the model chain (+8, +0x2C, then +0x30 three times), keeps
	/// the four chain records' words +4 in <see cref="ModelWordsGlobal"/> (last record first), clears the motion players
	/// and creates one for each chain record (<c>0x0066F3D4</c> with 1, record, 7), the last record's into the first
	/// global, and clears <see cref="LastClockGlobal"/>. (The original dereferences a failed allocation.)
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The first global's motion player (the original's <c>eax</c>).</returns>
	[Original(0x0061735C)]
	public static uint Load(INativeMemory memory, ICapMotoSetupHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ModelDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint parts = memory.ReadUInt32(unchecked(memory.ReadUInt32(ArchiveGlobal) + CapMotoObject.PartsRecordOffset));
		uint first = memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(parts + 8)) + 0x2C));
		uint second = memory.ReadUInt32(unchecked(first + 0x30));
		uint third = memory.ReadUInt32(unchecked(second + 0x30));
		memory.WriteUInt32(ModelWordsGlobal + 0xC, memory.ReadUInt32(unchecked(first + 4)));
		memory.WriteUInt32(ModelWordsGlobal + 8, memory.ReadUInt32(unchecked(second + 4)));
		memory.WriteUInt32(ModelWordsGlobal + 4, memory.ReadUInt32(unchecked(third + 4)));
		memory.WriteUInt32(ModelWordsGlobal, memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(third + 0x30)) + 4)));
		for (uint index = 0; index < MotionCount; index++)
		{
			memory.WriteUInt32(MotionsGlobal + 4 * index, 0);
		}
		uint record = first;
		uint motion = 0;
		for (int index = MotionCount - 1; index >= 0; index--)
		{
			motion = host.CreateMotion(1, record, DrawMotionArgument);
			record = memory.ReadUInt32(unchecked(record + 0x30));
			memory.WriteUInt32(MotionsGlobal + 4u * (uint)index, motion);
		}
		memory.WriteUInt32(LastClockGlobal, 0);
		return motion;
	}
}
