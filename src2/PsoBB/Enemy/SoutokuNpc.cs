namespace PsoBB.Enemy;

/// <summary>
/// The soutoku ("bm_n_soutoku_i_body.bml") NPC, vtable <c>0xB1FE80</c>, derived from the <c>0xB217A0</c> base.
/// Its model archive is shared by every instance through <see cref="Model"/>.
/// </summary>
public static class SoutokuNpc
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B1FE80;

	/// <summary>The archive descriptor passed to the archive constructor (points at "bm_n_soutoku_i_body.bml").</summary>
	public const uint ArchiveDescriptor = 0x009C41D8;

	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the archive header pointer inside the model archive.</summary>
	public const int ArchiveHeaderOffset = 0x42C;

	/// <summary>The shared model archive (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E808)]
	public static uint Model { get; set; }

	/// <summary>The type tag stored at +4 by the constructor.</summary>
	[OriginalGlobal(0x009C41E8)]
	public static uint TypeTag { get; set; } = 0x00A8E80C;

	/// <summary>The 0x0060A664 destructor: restores the vtable and runs the base destructor 0x60C7E4.</summary>
	[Original(0x0060A664)]
	public static void Destroy(byte[] instance, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		NpcBody.Write(instance, 0, Vtable);
		host.DestroySoutokuBase(instance);
	}

	/// <summary>The 0x0060A6B4 unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Model"/>.</summary>
	[Original(0x0060A6B4)]
	public static void UnloadModel(INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (Model == 0)
		{
			return;
		}
		host.DeleteArchive(Model, 1);
		Model = 0;
	}

	/// <summary>
	/// The 0x0060A7A0 constructor: runs the base constructor with <paramref name="parent"/>, applies the spawn
	/// record, copies the spawn position to the home, previous and current positions, takes +0x34 and +0x24 from
	/// the model archive's header (+8 and +0xC) and finishes with 0x606BC8.
	/// </summary>
	[Original(0x0060A7A0)]
	public static void Construct(byte[] instance, uint parent, uint spawn, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructSoutokuBase(instance, parent);
		NpcBody.Begin(instance, Vtable, TypeTag, spawn, host);
		NpcBody.CopySpawnPosition(instance);
		byte[] header = host.Resolve(NpcBody.Read(host.Resolve(Model), ArchiveHeaderOffset));
		NpcBody.Write(instance, NpcBody.ModelDataOffset, NpcBody.Read(header, 8));
		NpcBody.Write(instance, NpcBody.TextureOffset, NpcBody.Read(header, 0xC));
		host.FinishSetup(instance);
	}

	/// <summary>
	/// The 0x0060A8A0 loader: allocates the 0x440-byte model archive, constructs it from
	/// <see cref="ArchiveDescriptor"/> (0x5B7A84 with 1, descriptor, 0, 0, 0) and stores it in <see cref="Model"/>
	/// (zero when the allocation fails).
	/// </summary>
	[Original(0x0060A8A0)]
	public static void LoadModel(INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		Model = archive;
	}
}
