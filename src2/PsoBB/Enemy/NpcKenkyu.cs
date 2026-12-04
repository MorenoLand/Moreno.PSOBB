namespace PsoBB.Enemy;

/// <summary>
/// The "kenkyu" (researcher) NPC object (vtable <c>0x00B20F40</c>, model archive <c>bm_npc_kenkyu.bml</c> with
/// <c>kenkyu_body.nj</c>) whose model and textures come from the shared archive at <c>0x00A8E868</c>.
/// </summary>
public static class NpcKenkyu
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B20F40;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_npc_kenkyu.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C4240;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>Gets or sets the shared model archive (loader) at <c>0x00A8E868</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E868)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4250</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4250)]
	public static uint TypeName { get; set; } = 0x00A8E86C;

	/// <summary>
	/// The <c>0x0060BD4C</c> constructor: like <see cref="NpcHosa.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Loader"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060BD4C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IStandardNpcHost host) =>
		StandardNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, Loader, host);

	/// <summary>The <c>0x0060BC10</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060BC10)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060BBEC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060BBEC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The <c>0x0060BE50</c> loader: allocates the 0x440-byte model archive (0x8581C5), constructs it from
	/// <see cref="ArchiveDescriptor"/> (0x5B7A84 with 1, descriptor, 0, 0, 0) when the allocation worked and stores it
	/// in <see cref="Loader"/> (zero when the allocation fails).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060BE50)]
	public static uint Load(INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		Loader = archive;
		return archive;
	}

	/// <summary>The <c>0x0060BC60</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Loader"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060BC60)]
	public static void Release(INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (Loader == 0)
		{
			return;
		}
		host.DeleteArchive(Loader, 1);
		Loader = 0;
	}
}
