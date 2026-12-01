namespace PsoBB.Enemy;

/// <summary>
/// The "kenkyu2" (second researcher) NPC object (vtable <c>0x00B21180</c>, model archive <c>bm_npc_kenkyu2.bml</c>):
/// its destructors.
/// </summary>
public static class NpcKenkyu2
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B21180;

	/// <summary>The <c>0x0060BEF8</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060BEF8)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060BED4</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060BED4)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>Gets or sets the shared model archive (loader) at <c>0x00A8E874</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E874)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C426C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C426C)]
	public static uint TypeName { get; set; } = 0x00A8E878;

	/// <summary>
	/// The <c>0x0060C034</c> constructor: like <see cref="NpcHosa.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Loader"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060C034)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IStandardNpcHost host) =>
		StandardNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, Loader, host);
}
