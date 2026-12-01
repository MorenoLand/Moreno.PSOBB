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
}
