namespace PsoBB.Enemy;

/// <summary>
/// The steps shared by the <c>bm_n_e*m_i_body</c> NPC bodies built on the <c>0xB217A0</c> NPC base
/// (constructor <c>0x60C858</c>, destructor <c>0x60C7E4</c>): each class differs only in its vtable, type tag global,
/// archive descriptor and model archive global.
/// </summary>
public static class ArchiveNpcBody
{
	/// <summary>The size of the model archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The offset of the archive header pointer inside the model archive.</summary>
	public const int ArchiveHeaderOffset = 0x42C;

	/// <summary>
	/// The model loader shape (<c>0x0060D140</c> and siblings): allocates the 0x440-byte model archive (0x8581C5) and,
	/// when that worked, constructs it from <paramref name="descriptor"/> (0x5B7A84 with 1, descriptor, 0, 0, 0).
	/// </summary>
	/// <param name="descriptor">The native address of the archive descriptor.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or <c>0</c> when the allocation failed (the caller stores it in its model global).</returns>
	public static uint LoadModel(uint descriptor, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, descriptor, 0, 0, 0);
		}
		return archive;
	}

	/// <summary>
	/// The model release shape (<c>0x0060D238</c> and siblings): deletes the archive (0x4066A8 with flags 1) when it is set.
	/// </summary>
	/// <param name="model">The model archive global's value.</param>
	/// <param name="host">The callees.</param>
	/// <returns><see langword="true"/> when an archive was deleted (the caller then clears its global).</returns>
	public static bool ReleaseModel(uint model, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (model == 0)
		{
			return false;
		}
		host.DeleteArchive(model, 1);
		return true;
	}

	/// <summary>A destructor: restores <paramref name="vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void Destroy(byte[] instance, uint vtable, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		NpcBody.Write(instance, 0, vtable);
		host.DestroySoutokuBase(instance);
	}

	/// <summary>A deleting destructor: <see cref="Destroy"/>, then frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void DeletingDestroy(byte[] instance, int flags, uint vtable, INpcBodyHost host)
	{
		Destroy(instance, vtable, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The constructor shape (<c>0x0060D324</c> and siblings): runs the NPC base constructor (0x60C858) with
	/// <paramref name="parent"/>, stores <paramref name="vtable"/> and <paramref name="tag"/>, applies the spawn record
	/// (0x786848 through vtable slot 0x14C), copies the spawn position to the home, previous and current positions,
	/// takes +0x34 and +0x24 from the archive header (+8 and +0xC) of <paramref name="model"/> and finishes with 0x606BC8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawn">The second stack argument, the spawn record address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="tag">The type tag stored at +4.</param>
	/// <param name="model">Reads the class's model archive global (read after the spawn call, as the original does).</param>
	/// <param name="host">The callees.</param>
	public static void Construct(byte[] instance, uint parent, uint spawn, uint vtable, uint tag, Func<uint> model, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(model);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructSoutokuBase(instance, parent);
		NpcBody.Begin(instance, vtable, tag, spawn, host);
		NpcBody.CopySpawnPosition(instance);
		byte[] header = host.Resolve(NpcBody.Read(host.Resolve(model()), ArchiveHeaderOffset));
		NpcBody.Write(instance, NpcBody.ModelDataOffset, NpcBody.Read(header, 8));
		NpcBody.Write(instance, NpcBody.TextureOffset, NpcBody.Read(header, 0xC));
		host.FinishSetup(instance);
	}
}

/// <summary>
/// The NPC body whose model archive is <c>bm_n_efsm_i_body_3.bml</c> (global <c>0x00A8E8BC</c>); only its model loader
/// lives here.
/// </summary>
public static class EfsmNpcBody
{
	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_efsm_i_body_3.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C43C4;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8BC</c> (zero when not loaded).</summary>
	public static uint Model { get => NpcEfsm.Archive; set => NpcEfsm.Archive = value; }

	/// <summary>
	/// The <c>0x0060D140</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/> and
	/// stores it in <see cref="Model"/> (zero when the allocation fails).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060D140)]
	public static uint LoadModel(INpcBodyHost host)
	{
		Model = ArchiveNpcBody.LoadModel(ArchiveDescriptor, host);
		return Model;
	}
}

/// <summary>The NPC body (vtable <c>0x00B220A0</c>) whose model archive is <c>bm_n_efm_i_body.bml</c>.</summary>
public static class EfmNpcBody
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B220A0;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_efm_i_body.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C43E0;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8C8</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E8C8)]
	public static uint Model { get; set; }

	/// <summary>Gets or sets the type tag at <c>0x009C43F0</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C43F0)]
	public static uint TypeTag { get; set; } = 0x00A8E8CC;

	/// <summary>The <c>0x0060D1C4</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D1C4)]
	public static void DeletingDestroy(byte[] instance, int flags, INpcBodyHost host) => ArchiveNpcBody.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>The <c>0x0060D1E8</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor 0x60C7E4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D1E8)]
	public static void Destroy(byte[] instance, INpcBodyHost host) => ArchiveNpcBody.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060D238</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Model"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060D238)]
	public static void UnloadModel(INpcBodyHost host)
	{
		if (ArchiveNpcBody.ReleaseModel(Model, host))
		{
			Model = 0;
		}
	}

	/// <summary>The <c>0x0060D324</c> constructor: see <see cref="ArchiveNpcBody.Construct"/>, with <see cref="Vtable"/>, <see cref="TypeTag"/> and <see cref="Model"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawn">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D324)]
	public static void Construct(byte[] instance, uint parent, uint spawn, INpcBodyHost host) =>
		ArchiveNpcBody.Construct(instance, parent, spawn, Vtable, TypeTag, () => Model, host);

	/// <summary>
	/// The <c>0x0060D424</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/> and
	/// stores it in <see cref="Model"/> (zero when the allocation fails).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060D424)]
	public static uint LoadModel(INpcBodyHost host)
	{
		Model = ArchiveNpcBody.LoadModel(ArchiveDescriptor, host);
		return Model;
	}
}

/// <summary>The NPC body (vtable <c>0x00B222E0</c>) whose model archive is <c>bm_n_emm_i_body.bml</c>.</summary>
public static class EmmNpcBody
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B222E0;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_emm_i_body.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C43FC;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8D4</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E8D4)]
	public static uint Model { get; set; }

	/// <summary>Gets or sets the type tag at <c>0x009C440C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C440C)]
	public static uint TypeTag { get; set; } = 0x00A8E8D8;

	/// <summary>The <c>0x0060D4A8</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D4A8)]
	public static void DeletingDestroy(byte[] instance, int flags, INpcBodyHost host) => ArchiveNpcBody.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>The <c>0x0060D4CC</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor 0x60C7E4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D4CC)]
	public static void Destroy(byte[] instance, INpcBodyHost host) => ArchiveNpcBody.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060D51C</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Model"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060D51C)]
	public static void UnloadModel(INpcBodyHost host)
	{
		if (ArchiveNpcBody.ReleaseModel(Model, host))
		{
			Model = 0;
		}
	}

	/// <summary>The <c>0x0060D608</c> constructor: see <see cref="ArchiveNpcBody.Construct"/>, with <see cref="Vtable"/>, <see cref="TypeTag"/> and <see cref="Model"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawn">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D608)]
	public static void Construct(byte[] instance, uint parent, uint spawn, INpcBodyHost host) =>
		ArchiveNpcBody.Construct(instance, parent, spawn, Vtable, TypeTag, () => Model, host);

	/// <summary>
	/// The <c>0x0060D708</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/> and
	/// stores it in <see cref="Model"/> (zero when the allocation fails).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060D708)]
	public static uint LoadModel(INpcBodyHost host)
	{
		Model = ArchiveNpcBody.LoadModel(ArchiveDescriptor, host);
		return Model;
	}
}

/// <summary>
/// The NPC body (vtable <c>0x00B22520</c>) whose model archive is <c>bm_n_eom_i_body.bml</c>: its destructors and model
/// release and its constructor and loader.
/// </summary>
public static class EomNpcBody
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B22520;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8E0</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E8E0)]
	public static uint Model { get; set; }

	/// <summary>The <c>0x0060D78C</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D78C)]
	public static void DeletingDestroy(byte[] instance, int flags, INpcBodyHost host) => ArchiveNpcBody.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>The <c>0x0060D7B0</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor 0x60C7E4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D7B0)]
	public static void Destroy(byte[] instance, INpcBodyHost host) => ArchiveNpcBody.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060D800</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Model"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060D800)]
	public static void UnloadModel(INpcBodyHost host)
	{
		if (ArchiveNpcBody.ReleaseModel(Model, host))
		{
			Model = 0;
		}
	}

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_eom_i_body.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C4418;

	/// <summary>Gets or sets the type tag at <c>0x009C4428</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4428)]
	public static uint TypeTag { get; set; } = 0x00A8E8E4;

	/// <summary>The <c>0x0060D8EC</c> constructor: see <see cref="ArchiveNpcBody.Construct"/>, with <see cref="Vtable"/>, <see cref="TypeTag"/> and <see cref="Model"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawn">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060D8EC)]
	public static void Construct(byte[] instance, uint parent, uint spawn, INpcBodyHost host) =>
		ArchiveNpcBody.Construct(instance, parent, spawn, Vtable, TypeTag, () => Model, host);

	/// <summary>
	/// The <c>0x0060D9EC</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/> and
	/// stores it in <see cref="Model"/> (zero when the allocation fails).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060D9EC)]
	public static uint LoadModel(INpcBodyHost host)
	{
		Model = ArchiveNpcBody.LoadModel(ArchiveDescriptor, host);
		return Model;
	}
}

/// <summary>The NPC body (vtable <c>0x00B22760</c>) whose model archive is <c>bm_n_etm_i_body.bml</c>.</summary>
public static class EtmNpcBody
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B22760;

	/// <summary>The archive descriptor passed to the archive constructor (points at <c>bm_n_etm_i_body.bml</c>).</summary>
	public const uint ArchiveDescriptor = 0x009C4434;

	/// <summary>Gets or sets the shared model archive at <c>0x00A8E8EC</c> (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E8EC)]
	public static uint Model { get; set; }

	/// <summary>Gets or sets the type tag at <c>0x009C4444</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4444)]
	public static uint TypeTag { get; set; } = 0x00A8E8F0;

	/// <summary>The <c>0x0060DA70</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DA70)]
	public static void DeletingDestroy(byte[] instance, int flags, INpcBodyHost host) => ArchiveNpcBody.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>The <c>0x0060DA94</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor 0x60C7E4.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DA94)]
	public static void Destroy(byte[] instance, INpcBodyHost host) => ArchiveNpcBody.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060DAE4</c> unloader: deletes the shared model archive (0x4066A8 with flags 1) and clears <see cref="Model"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060DAE4)]
	public static void UnloadModel(INpcBodyHost host)
	{
		if (ArchiveNpcBody.ReleaseModel(Model, host))
		{
			Model = 0;
		}
	}

	/// <summary>The <c>0x0060DBD0</c> constructor: see <see cref="ArchiveNpcBody.Construct"/>, with <see cref="Vtable"/>, <see cref="TypeTag"/> and <see cref="Model"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawn">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060DBD0)]
	public static void Construct(byte[] instance, uint parent, uint spawn, INpcBodyHost host) =>
		ArchiveNpcBody.Construct(instance, parent, spawn, Vtable, TypeTag, () => Model, host);

	/// <summary>
	/// The <c>0x0060DCD0</c> loader: allocates and constructs the model archive from <see cref="ArchiveDescriptor"/> and
	/// stores it in <see cref="Model"/> (zero when the allocation fails).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The archive (the original's <c>eax</c>).</returns>
	[Original(0x0060DCD0)]
	public static uint LoadModel(INpcBodyHost host)
	{
		Model = ArchiveNpcBody.LoadModel(ArchiveDescriptor, host);
		return Model;
	}
}
