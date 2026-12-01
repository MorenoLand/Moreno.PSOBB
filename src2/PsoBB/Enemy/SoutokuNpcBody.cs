namespace PsoBB.Enemy;

/// <summary>
/// The <c>n_soutoku</c> NPC body (vtable <c>0x00B1FE80</c>; model <c>bm_n_soutoku_i_body.bml</c>, descriptor
/// <c>0x009C41D8</c>, held at <c>0x00A8E808</c>).
/// </summary>
public static class SoutokuNpcBody
{
	/// <summary>The vtable its destructor (<c>0x0060A664</c>) stores at +0.</summary>
	public const uint Vtable = 0x00B1FE80;

	/// <summary>
	/// The <c>0x0060A640</c> deleting destructor: runs the destructor <c>0x0060A664</c> and frees the object
	/// (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroy">The destructor <c>0x0060A664</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x0060A640)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroy, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, destroy, free);
}
