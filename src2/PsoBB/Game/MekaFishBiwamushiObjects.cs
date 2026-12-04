using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the swimming and crawling creature map objects: the meka fish (<c>bm_obj_meka_fish_0.bml</c> and
/// <c>bm_obj_meka_fish_1.bml</c>) and the jungle biwamushi (<c>bm_obj_jungle_biwamushi.bml</c>), each a tombo base class object
/// (constructor <c>0x00623690</c>, destructor <c>0x00622F58</c>) with its own model archive.
/// </summary>
public interface IMekaCreatureHost
{
	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x00622F58: the tombo base class destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyTomboBase(uint instance);

	/// <summary>0x00623690: the tombo base class constructor (thiscall, no arguments).</summary>
	/// <param name="instance">The object.</param>
	void ConstructTomboBase(uint instance);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x005B8610 (thiscall on the archive, one argument): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, int index);

	/// <summary>0x005B8624 (thiscall on the archive, one argument): the texture list of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, int index);

	/// <summary>0x005B8638 (thiscall on the archive, one argument): the motion record of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The model archive.</param>
	/// <param name="index">The entry.</param>
	/// <returns>The motion record (frame count dword at +4).</returns>
	uint GetArchiveMotion(uint archive, int index);

	/// <summary>0x008587A5: the next C runtime random number (cdecl).</summary>
	/// <returns>The random number.</returns>
	int Random();

	/// <summary>0x0082DCBC: the sine of a 16-bit angle (angle in <c>ecx</c>, result in <c>st0</c>).</summary>
	/// <param name="angle">The angle.</param>
	/// <returns>The x87 result.</returns>
	double GetSine(uint angle);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x0062EE7C: the destructor of the object class with vtable <c>0x00B2A440</c> (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyObjectB2A440(uint instance);

	/// <summary>0x0062EECC: the destructor of the object class with vtable <c>0x00B2A740</c> (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyObjectB2A740(uint instance);

	/// <summary>0x007A61A4: the current scene mode (cdecl).</summary>
	/// <returns>The scene mode.</returns>
	int GetSceneMode();

	/// <summary>0x00807E78: the index into the sound table at <see cref="FieldObjectSteps.SoundTable"/> (no arguments).</summary>
	/// <returns>The table index.</returns>
	int GetSoundIndex();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position record.</param>
	/// <param name="offset">The offset argument.</param>
	/// <param name="flags">The flags argument.</param>
	void PlaySound(int sound, uint position, uint offset, uint flags);
}

/// <summary>The shared body of the three creature classes: they differ only in vtable, globals and model archive.</summary>
internal static class MekaCreatureObject
{
	private static readonly float SizeStep = BitConverter.UInt32BitsToSingle(0x3DCCCCCD);

	private static readonly float One = BitConverter.UInt32BitsToSingle(0x3F800000);

	internal static void DeletingDestroy(uint instance, uint flags, uint vtable, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, vtable, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	internal static void Destroy(uint instance, uint vtable, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.DestroyTomboBase(instance);
	}

	internal static void ReleaseArchive(uint archiveGlobal, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(archiveGlobal, 0);
	}

	internal static uint LoadArchive(uint archiveGlobal, uint descriptor, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(0x440);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, descriptor, 0, 0, 0);
		}
		memory.WriteUInt32(archiveGlobal, archive);
		return archive;
	}

	internal static uint Construct(uint instance, uint spawn, uint vtable, uint ownerGlobal, uint archiveGlobal, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTomboBase(instance);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ownerGlobal));
		host.ApplySpawn(instance, spawn);
		uint archive = memory.ReadUInt32(archiveGlobal);
		uint model = host.GetArchiveModel(archive, 0);
		memory.WriteUInt32(instance + 0x34, model);
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(archive, 0));
		uint motion = host.GetArchiveMotion(archive, 0);
		memory.WriteUInt32(instance + 0xBC, motion);
		double scale = (double)unchecked((int)memory.ReadUInt32(instance + 0x84)) * SizeStep + One;
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + ((count >> 31) != 0 ? 4294967296.0 : 0.0) + -1.0;
		memory.WriteUInt32(instance + 0xB8, 0x3F8CCCCD);
		TomboBaseObject.WriteSingle(memory, instance + 0xB4, (float)frames);
		memory.WriteUInt32(instance + 0xC0, 0x43FA0000);
		uint drawRange = memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14);
		TomboBaseObject.WriteSingle(memory, instance + TomboBaseObject.SizeScaleOffset, (float)scale);
		double speed = 360.0 / (30.0 / scale) * 65536.0 / 360.0;
		memory.WriteUInt32(instance + TomboBaseObject.StateOffset, 0);
		memory.WriteUInt32(instance + TomboBaseObject.BobSpeedOffset, unchecked((uint)TomboBaseObject.TruncateToInt(speed)));
		memory.WriteUInt32(instance + 0xC4, drawRange);
		int random = host.Random();
		double amplitude = (double)unchecked((int)memory.ReadUInt32(instance + 0x88)) * SizeStep + One;
		TomboBaseObject.WriteSingle(memory, instance + TomboBaseObject.BobAmplitudeOffset, (float)amplitude);
		double phase = (double)random / 32768.0 * 360.0 * 65536.0 / 360.0;
		uint angle = unchecked((uint)TomboBaseObject.TruncateToInt(phase));
		memory.WriteUInt32(instance + TomboBaseObject.BobPhaseOffset, angle);
		double sine = host.GetSine(angle);
		TomboBaseObject.WriteSingle(memory, instance + TomboBaseObject.BobOffset, (float)((double)TomboBaseObject.ReadSingle(memory, instance + TomboBaseObject.BobAmplitudeOffset) * sine));
		return instance;
	}
}

/// <summary>The meka fish object with model archive <c>bm_obj_meka_fish_0.bml</c> (vtable <c>0x00B2A220</c>, archive global <c>0x00A8EEA0</c>).</summary>
public static class MekaFish0Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A220;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EEA0;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C6018;

	/// <summary>The BML descriptor of the archive.</summary>
	public const uint ArchiveDescriptor = 0x009C5FC8;

	/// <summary>The 0x0062D4F8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D4F8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.DeletingDestroy(instance, flags, Vtable, memory, host);

	/// <summary>The 0x0062D51C destructor: stores <see cref="Vtable"/> and runs the tombo base class destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D51C)]
	public static void Destroy(uint instance, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x0062D654 release: deletes the model archive when there is one and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D654)]
	public static void ReleaseArchive(INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.ReleaseArchive(ArchiveGlobal, memory, host);

	/// <summary>
	/// The 0x0062D6EC constructor (thiscall, one argument, ret 4): runs the tombo base constructor, stores <see cref="Vtable"/>,
	/// applies the spawn record, takes model, textures and motion from entry 0 of the archive and sets the frame count, draw range,
	/// size scale, bobbing speed and the rolled bobbing phase. The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062D6EC)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.Construct(instance, spawn, Vtable, OwnerSlotGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x0062DE58 loader: allocates and constructs the model archive and publishes it in <see cref="ArchiveGlobal"/>; returns the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or <c>0</c> when the allocation failed.</returns>
	[Original(0x0062DE58)]
	public static uint LoadArchive(INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.LoadArchive(ArchiveGlobal, ArchiveDescriptor, memory, host);
}

/// <summary>The meka fish object with model archive <c>bm_obj_meka_fish_1.bml</c> (vtable <c>0x00B2A254</c>, archive global <c>0x00A8EE9C</c>).</summary>
public static class MekaFish1Object
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A254;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE9C;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C601C;

	/// <summary>The BML descriptor of the archive.</summary>
	public const uint ArchiveDescriptor = 0x009C5FE8;

	/// <summary>The 0x0062D56C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D56C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.DeletingDestroy(instance, flags, Vtable, memory, host);

	/// <summary>The 0x0062D590 destructor: stores <see cref="Vtable"/> and runs the tombo base class destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D590)]
	public static void Destroy(uint instance, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x0062D8A8 release: deletes the model archive when there is one and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D8A8)]
	public static void ReleaseArchive(INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.ReleaseArchive(ArchiveGlobal, memory, host);

	/// <summary>The 0x0062D940 constructor (thiscall, one argument, ret 4); see <see cref="MekaFish0Object.Construct"/>. The original returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062D940)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.Construct(instance, spawn, Vtable, OwnerSlotGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x0062DDD4 loader: allocates and constructs the model archive and publishes it in <see cref="ArchiveGlobal"/>; returns the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or <c>0</c> when the allocation failed.</returns>
	[Original(0x0062DDD4)]
	public static uint LoadArchive(INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.LoadArchive(ArchiveGlobal, ArchiveDescriptor, memory, host);
}

/// <summary>The jungle biwamushi object with model archive <c>bm_obj_jungle_biwamushi.bml</c> (vtable <c>0x00B2A288</c>, archive global <c>0x00A8EE98</c>).</summary>
public static class JungleBiwamushiObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A288;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE98;

	/// <summary>The global dword stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C6020;

	/// <summary>The BML descriptor of the archive.</summary>
	public const uint ArchiveDescriptor = 0x009C6008;

	/// <summary>The 0x0062D5E0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D5E0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.DeletingDestroy(instance, flags, Vtable, memory, host);

	/// <summary>The 0x0062D604 destructor: stores <see cref="Vtable"/> and runs the tombo base class destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D604)]
	public static void Destroy(uint instance, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.Destroy(instance, Vtable, memory, host);

	/// <summary>The 0x0062DAFC release: deletes the model archive when there is one and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DAFC)]
	public static void ReleaseArchive(INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.ReleaseArchive(ArchiveGlobal, memory, host);

	/// <summary>The 0x0062DB94 constructor (thiscall, one argument, ret 4); see <see cref="MekaFish0Object.Construct"/>. The original returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062DB94)]
	public static uint Construct(uint instance, uint spawn, INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.Construct(instance, spawn, Vtable, OwnerSlotGlobal, ArchiveGlobal, memory, host);

	/// <summary>The 0x0062DD50 loader: allocates and constructs the model archive and publishes it in <see cref="ArchiveGlobal"/>; returns the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or <c>0</c> when the allocation failed.</returns>
	[Original(0x0062DD50)]
	public static uint LoadArchive(INativeMemory memory, IMekaCreatureHost host) =>
		MekaCreatureObject.LoadArchive(ArchiveGlobal, ArchiveDescriptor, memory, host);
}

/// <summary>The deleting destructors of the object classes with vtables <c>0x00B2A440</c> and <c>0x00B2A740</c>, and two steps shared by objects with a switch state.</summary>
public static class FieldObjectSteps
{
	/// <summary>The table of sound ids <see cref="PlayIndexedSound"/> indexes.</summary>
	public const uint SoundTable = 0x00932B00;

	/// <summary>The 0x0062DEDC deleting destructor of the <c>0x00B2A440</c> class: runs its destructor, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DEDC)]
	public static void DeletingDestroyB2A440(uint instance, uint flags, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DestroyObjectB2A440(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x0062DF00 deleting destructor of the <c>0x00B2A740</c> class: runs its destructor, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DF00)]
	public static void DeletingDestroyB2A740(uint instance, uint flags, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DestroyObjectB2A740(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The 0x0062DF24 switch state step (thiscall): stores the truncated float at +0x70 in +0x350 and sets +0x34C to 0 when it is
	/// negative, 1 when positive and, when it is zero, 2 unless the scene mode is 10, where it is 0 and +0x8C becomes 30.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DF24)]
	public static void UpdateSwitchState(uint instance, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int value = TomboBaseObject.TruncateToInt(TomboBaseObject.ReadSingle(memory, instance + 0x70));
		memory.WriteUInt32(instance + 0x350, unchecked((uint)value));
		if (value < 0)
		{
			memory.WriteUInt32(instance + 0x34C, 0);
		}
		else if (value > 0)
		{
			memory.WriteUInt32(instance + 0x34C, 1);
		}
		else if (host.GetSceneMode() != 0xA)
		{
			memory.WriteUInt32(instance + 0x34C, 2);
		}
		else
		{
			memory.WriteUInt32(instance + 0x34C, 0);
			memory.WriteUInt32(instance + 0x8C, 0x1E);
		}
	}

	/// <summary>The 0x0062DFA8 sound step (thiscall): plays the sound the sound table holds at the current index at the object's position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062DFA8)]
	public static void PlayIndexedSound(uint instance, INativeMemory memory, IMekaCreatureHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int index = host.GetSoundIndex();
		host.PlaySound(unchecked((int)memory.ReadUInt32(unchecked(SoundTable + (uint)(index * 4)))), instance + 0x38, 0, 0);
	}
}
