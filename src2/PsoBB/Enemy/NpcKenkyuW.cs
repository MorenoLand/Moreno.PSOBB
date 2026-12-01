namespace PsoBB.Enemy;

/// <summary>
/// The "kenkyu_w" researcher NPC object (vtable <c>0x00B213C0</c>, model archive <c>bm_npc_kenkyu_w.bml</c> with
/// <c>kenkyu_w_hone_body.nj</c>) whose model and textures come from the shared archive at <c>0x00A8E880</c>.
/// </summary>
public static class NpcKenkyuW
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B213C0;

	/// <summary>Gets or sets the shared model archive (loader) at <c>0x00A8E880</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E880)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4288</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4288)]
	public static uint TypeName { get; set; } = 0x00A8E884;

	/// <summary>
	/// The <c>0x0060C31C</c> constructor: like <see cref="NpcHosa.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Loader"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C31C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IStandardNpcHost host) =>
		StandardNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, Loader, host);

	/// <summary>The <c>0x0060C1E0</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C1E0)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060C1BC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C1BC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);
}
