using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The callees of the <c>cap_moto</c> map object's constructor <c>0x00615B14</c>, loader <c>0x00615BEC</c> and release <c>0x00615A54</c>.</summary>
public interface ICapMotoSetupHost
{
	/// <summary>0x006132E4 (thiscall, one argument): the base constructor, given the task list.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list (<c>[0x00ACA350]</c>).</param>
	void ConstructBase(uint instance, uint parent);

	/// <summary>0x007BA33C (thiscall, one argument, called through the vtable entry at <c>0x00B256B4</c>): copies the spawn record into the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x007B9A88 (thiscall, two arguments): builds the object's colliders from a template table.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The collider template table.</param>
	/// <param name="count">The template count.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C (cdecl): places the object's colliders in world space.</summary>
	/// <param name="instance">The object.</param>
	void PlaceColliders(uint instance);

	/// <summary>0x007B4F54 (thiscall): registers the object as a field entity.</summary>
	/// <param name="instance">The object.</param>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x008581C5 (operator new): allocates <paramref name="size"/> bytes; zero on failure.</summary>
	/// <param name="size">The byte count.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x005B7A84 (thiscall, five arguments): constructs the model archive.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="kind">The archive kind (1).</param>
	/// <param name="descriptor">The BML descriptor address.</param>
	/// <param name="arg2">The third argument (0).</param>
	/// <param name="arg3">The fourth argument (0).</param>
	/// <param name="arg4">The fifth argument (0).</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4);

	/// <summary>0x004066A8 (thiscall, one argument): the model archive's deleting destructor.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x0066F3D4 (cdecl, three arguments): creates the motion player for a model node.</summary>
	/// <param name="kind">The first argument (1).</param>
	/// <param name="node">The model node.</param>
	/// <param name="mode">The third argument (4).</param>
	/// <returns>The motion player, or zero.</returns>
	uint CreateMotion(int kind, uint node, int mode);

	/// <summary>Vtable slot 0 of the motion player (thiscall, one argument): its deleting destructor.</summary>
	/// <param name="motion">The motion player.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteMotion(uint motion, int flags);
}

/// <summary>
/// The setup half of the <c>cap_moto</c> map object (model archive <c>bm_fs_obj_cap_moto.bml</c>): its constructor, the
/// loader of the shared archive and motion player, and their release. <see cref="Vtable"/>, <see cref="Motion"/> and
/// <see cref="LastClock"/> are declared with the draw and destructor steps in <c>CapMotoObject.cs</c>.
/// </summary>
public static partial class CapMotoObject
{
	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_fs_obj_cap_moto.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C4A48;

	/// <summary>The collider template table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C4A5C;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The global holding the task list the constructor passes to the base constructor.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The offset, in the model archive, of the pointer to its parts record.</summary>
	public const int PartsRecordOffset = 0x42C;

	/// <summary>The offset of the textures word.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the flags word (bit 30 set by the constructor).</summary>
	public const int FlagsOffset = 0x30;

	/// <summary>The offset of the model word.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the first float the vtable slot +0x24 check receives (500).</summary>
	public const int ViewDistanceOffset = 0xC0;

	/// <summary>The offset of the second float the vtable slot +0x24 check receives (50).</summary>
	public const int ViewRadiusOffset = 0xC4;

	/// <summary>Gets or sets the word read from +4 of the animated model node at <c>0x00A8EAC4</c>.</summary>
	[OriginalGlobal(0x00A8EAC4)]
	public static uint MotionSource { get; set; }

	/// <summary>Gets or sets the motion state word at <c>0x00A8EAC8</c> (cleared by the release).</summary>
	[OriginalGlobal(0x00A8EAC8)]
	public static uint MotionState { get; set; }

	/// <summary>Gets or sets the shared model archive at <c>0x00A8EAD0</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8EAD0)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4A58</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4A58)]
	public static uint TypeName { get; set; } = 0x00A8EAD4;

	/// <summary>
	/// The <c>0x00615A54</c> release: deletes the motion player through its vtable slot 0 (flags 1) when set and clears it,
	/// clears <see cref="LastClock"/> and <see cref="MotionState"/>, then deletes the model archive (0x4066A8 with
	/// flags 1) when set and clears it.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x00615A54)]
	public static void Release(ICapMotoSetupHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint motion = Motion;
		if (motion != 0)
		{
			host.DeleteMotion(motion, 1);
			Motion = 0;
		}
		LastClock = 0;
		MotionState = 0;
		uint archive = Archive;
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			Archive = 0;
		}
	}

	/// <summary>
	/// The <c>0x00615B14</c> constructor: base constructor under the task list <c>[0x00ACA350]</c> (0x6132E4), the vtable and
	/// type word, the spawn record (0x7BA33C), the model and textures from words +8 and +0xC of the archive's parts record,
	/// bit 30 of the flags, the view floats 500 and 50, then the colliders (0x7B9A88 with <see cref="ColliderTable"/>, 1),
	/// their placement (0x7B999C) and the field entity registration (0x7B4F54).
	/// </summary>
	/// <param name="memory">Memory holding the object, the archive and its parts record and the task list global.</param>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00615B14)]
	public static uint Construct(INativeMemory memory, uint instance, uint spawn, ICapMotoSetupHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, memory.ReadUInt32(TaskListGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, TypeName);
		host.ApplySpawn(instance, spawn);
		uint parts = memory.ReadUInt32(unchecked(Archive + PartsRecordOffset));
		uint flags = memory.ReadUInt32(instance + FlagsOffset);
		memory.WriteUInt32(instance + ModelOffset, memory.ReadUInt32(unchecked(parts + 8)));
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(unchecked(parts + 0xC)));
		memory.WriteUInt32(instance + FlagsOffset, flags | 0x40000000u);
		memory.WriteUInt32(instance + ViewDistanceOffset, 0x43FA0000u);
		memory.WriteUInt32(instance + ViewRadiusOffset, 0x42480000u);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.PlaceColliders(instance);
		host.RegisterFieldEntity(instance);
		return instance;
	}

	/// <summary>
	/// The <c>0x00615BEC</c> loader: allocates the 0x440-byte model archive (0x8581C5) and constructs it from
	/// <see cref="ArchiveDescriptor"/> (0x5B7A84 with 1, descriptor, 0, 0, 0), stores it in <see cref="Archive"/>, then
	/// follows the model tree (parts +8, then +0x2C, +0x30, +0x2C, +0x30) to the animated node, stores its word +4 in
	/// <see cref="MotionSource"/> and creates the motion player for it (0x66F3D4 with 1, node, 4) into
	/// <see cref="Motion"/>, clearing <see cref="LastClock"/>. (The original dereferences a failed allocation.)
	/// </summary>
	/// <param name="memory">Memory holding the archive and its model tree.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The motion player (the original's <c>eax</c>).</returns>
	[Original(0x00615BEC)]
	public static uint Load(INativeMemory memory, ICapMotoSetupHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		Archive = archive;
		uint parts = memory.ReadUInt32(unchecked(archive + PartsRecordOffset));
		uint node = memory.ReadUInt32(unchecked(parts + 8));
		node = memory.ReadUInt32(unchecked(node + 0x2C));
		node = memory.ReadUInt32(unchecked(node + 0x30));
		node = memory.ReadUInt32(unchecked(node + 0x2C));
		node = memory.ReadUInt32(unchecked(node + 0x30));
		Motion = 0;
		MotionSource = memory.ReadUInt32(unchecked(node + 4));
		uint motion = host.CreateMotion(1, node, 4);
		Motion = motion;
		LastClock = 0;
		return motion;
	}
}
