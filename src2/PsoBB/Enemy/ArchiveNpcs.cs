using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The steps shared by the standard NPC objects (base vtable <c>0x00B217A0</c>) whose model and textures come straight
/// from the parts record of a shared BML model archive: <see cref="NpcEbm"/>, <see cref="NpcEcm"/> and <see cref="NpcEfsm"/>.
/// </summary>
public static class ArchiveNpc
{
	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset, in the model archive, of the pointer to its parts record.</summary>
	public const int PartsRecordOffset = 0x42C;

	/// <summary>The offset, in the parts record, of the word stored as the model (+0x34).</summary>
	public const int PartsModelOffset = 0x8;

	/// <summary>The offset, in the parts record, of the word stored as the textures (+0x24).</summary>
	public const int PartsTexturesOffset = 0xC;

	/// <summary>
	/// The constructor shape: <see cref="StandardNpc.ConstructHead"/> (base constructor 0x60C858, vtable, type word, spawn
	/// record 0x786848 through the vtable slot +0x14C, position copies), then the model (+0x34) and textures (+0x24) from
	/// words +8 and +0xC of the parts record that <paramref name="archive"/>'s +0x42C points at, then the finishing step
	/// (0x606BC8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="typeName">The word stored at +4.</param>
	/// <param name="archive">Reads the class's shared model archive global (read after the spawn call, as the original does).</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, uint vtable, uint typeName, Func<uint> archive,
		INativeMemory memory, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(archive);
		ArgumentNullException.ThrowIfNull(memory);
		StandardNpc.ConstructHead(instance, baseArgument, spawnRecord, vtable, typeName, host);
		uint parts = memory.ReadUInt32(unchecked(archive() + PartsRecordOffset));
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(unchecked(parts + PartsModelOffset)));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, memory.ReadUInt32(unchecked(parts + PartsTexturesOffset)));
		host.FinishConstruct(instance);
	}

	/// <summary>
	/// The archive loader shape: allocates the 0x440-byte model archive (0x8581C5) and, when that worked, constructs it
	/// from <paramref name="descriptor"/> (0x5B7A84 with 1, descriptor, 0, 0, 0).
	/// </summary>
	/// <param name="descriptor">The BML descriptor address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or 0 when the allocation failed (the caller stores it in its global).</returns>
	public static uint Load(uint descriptor, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, descriptor, 0, 0, 0);
		}
		return archive;
	}

	/// <summary>The archive release shape: when <paramref name="archive"/> is set, deletes it (0x4066A8 with flags 1) and clears it.</summary>
	/// <param name="archive">The class's archive global.</param>
	/// <param name="host">The callees.</param>
	public static void Release(ref uint archive, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		archive = 0;
	}
}

/// <summary>
/// The <c>n_ebm</c> NPC object (vtable <c>0x00B219E0</c>, model archive <c>bm_n_ebm_i_body.bml</c>, descriptor
/// <c>0x009C438C</c>) whose model and textures come from the shared archive at <c>0x00A8E8A4</c>.
/// </summary>
public static class NpcEbm
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B219E0;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_ebm_i_body.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C438C;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8A4</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E8A4)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C439C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C439C)]
	public static uint TypeName { get; set; } = 0x00A8E8A8;

	/// <summary>
	/// The <c>0x0060CA78</c> constructor: see <see cref="ArchiveNpc.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Archive"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060CA78)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host) =>
		ArchiveNpc.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, () => Archive, memory, host);

	/// <summary>The <c>0x0060C93C</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C93C)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060C918</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C918)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The <c>0x0060CB78</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/>
	/// (<see cref="ArchiveNpc.Load"/>) and stores it, or 0, in <see cref="Archive"/>.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060CB78)]
	public static uint Load(INpcBodyHost host)
	{
		uint archive = ArchiveNpc.Load(ArchiveDescriptor, host);
		Archive = archive;
		return archive;
	}

	/// <summary>The <c>0x0060C98C</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Archive"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060C98C)]
	public static void Release(INpcBodyHost host)
	{
		uint archive = Archive;
		ArchiveNpc.Release(ref archive, host);
		Archive = archive;
	}
}

/// <summary>
/// The <c>n_ecm</c> NPC object (vtable <c>0x00B21C20</c>, model archive <c>bm_n_ecm_i_body.bml</c>, descriptor
/// <c>0x009C43A8</c>) whose model and textures come from the shared archive at <c>0x00A8E8B0</c>.
/// </summary>
public static class NpcEcm
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B21C20;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_ecm_i_body.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C43A8;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8B0</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E8B0)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C43B8</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C43B8)]
	public static uint TypeName { get; set; } = 0x00A8E8B4;

	/// <summary>
	/// The <c>0x0060CD5C</c> constructor: see <see cref="ArchiveNpc.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Archive"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060CD5C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host) =>
		ArchiveNpc.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, () => Archive, memory, host);

	/// <summary>The <c>0x0060CC20</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060CC20)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060CBFC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060CBFC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The <c>0x0060CE5C</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/>
	/// (<see cref="ArchiveNpc.Load"/>) and stores it, or 0, in <see cref="Archive"/>.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060CE5C)]
	public static uint Load(INpcBodyHost host)
	{
		uint archive = ArchiveNpc.Load(ArchiveDescriptor, host);
		Archive = archive;
		return archive;
	}

	/// <summary>The <c>0x0060CC70</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Archive"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060CC70)]
	public static void Release(INpcBodyHost host)
	{
		uint archive = Archive;
		ArchiveNpc.Release(ref archive, host);
		Archive = archive;
	}
}

/// <summary>
/// The <c>n_efsm</c> NPC object (vtable <c>0x00B21E60</c>, model archive <c>bm_n_efsm_i_body_3.bml</c>, descriptor
/// <c>0x009C43C4</c>) whose model and textures come from the shared archive at <c>0x00A8E8BC</c>.
/// </summary>
public static class NpcEfsm
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B21E60;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_efsm_i_body_3.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C43C4;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8BC</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E8BC)]
	public static uint Archive { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C43D4</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C43D4)]
	public static uint TypeName { get; set; } = 0x00A8E8C0;

	/// <summary>
	/// The <c>0x0060D040</c> constructor: see <see cref="ArchiveNpc.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Archive"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory holding the archive and its parts record.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D040)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host) =>
		ArchiveNpc.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, () => Archive, memory, host);

	/// <summary>The <c>0x0060CF04</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060CF04)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060CEE0</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060CEE0)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>The <c>0x0060CF54</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Archive"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060CF54)]
	public static void Release(INpcBodyHost host)
	{
		uint archive = Archive;
		ArchiveNpc.Release(ref archive, host);
		Archive = archive;
	}
}
