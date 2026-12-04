namespace PsoBB.Enemy;

/// <summary>
/// The callees of the NPC objects built on the body base (vtable <c>0x00B1EAA0</c>, constructor <c>0x00609010</c>,
/// destructor <c>0x00608FC0</c>), such as <see cref="NpcMomoka"/> and <see cref="NpcI00"/>.
/// </summary>
public interface IBodyNpcHost
{
	/// <summary>0x00609010: the body base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>0x00786848 (called through the vtable's slot 0x14C): applies the spawn record to the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	void ApplySpawnRecord(byte[] instance, uint spawnRecord);

	/// <summary>0x00606BC8: the shared finishing step of the constructors.</summary>
	/// <param name="instance">The object.</param>
	void FinishConstruct(byte[] instance);

	/// <summary>0x005B8610: the model of a loader entry (thiscall on the loader).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetLoaderModel(uint loader, int index);

	/// <summary>0x005B8624: the textures of a loader entry (thiscall on the loader).</summary>
	/// <param name="loader">The loader.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetLoaderTextures(uint loader, int index);

	/// <summary>0x00608FC0: the body base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees the object's memory.</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes and returns the address, or <c>0</c>.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The allocation, or <c>0</c> when it failed.</returns>
	uint Allocate(int size);

	/// <summary>0x005B7A84: constructs the model loader at <paramref name="loader"/> from a BML descriptor (thiscall, five arguments).</summary>
	/// <param name="loader">The loader allocation (<c>ecx</c>).</param>
	/// <param name="mode">The first argument (always <c>1</c> here).</param>
	/// <param name="descriptor">The address of the BML descriptor.</param>
	/// <param name="argument3">The third argument (always <c>0</c> here).</param>
	/// <param name="argument4">The fourth argument (always <c>0</c> here).</param>
	/// <param name="argument5">The fifth argument (always <c>0</c> here).</param>
	void LoadArchive(uint loader, int mode, uint descriptor, int argument3, int argument4, int argument5);
}

/// <summary>The steps the body-base NPC objects (base vtable <c>0x00B1EAA0</c>) share.</summary>
public static class BodyNpc
{
	/// <summary>Bytes a model loader allocation takes.</summary>
	public const int LoaderSize = 0x440;

	/// <summary>
	/// The constructor of a loader-backed body NPC: base constructor (0x609010), vtable and type word, spawn record
	/// (0x786848), the position copied to the home, previous and current positions, the model (+0x34) from entry 0 of
	/// the loader (0x5B8610), the textures (+0x24) from entry 0 (0x5B8624), then the finishing step (0x606BC8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The argument of the base constructor.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="typeName">The word stored at +4.</param>
	/// <param name="readLoader">Reads the class's loader global (read once before each loader call, as the original does).</param>
	/// <param name="host">The callees.</param>
	public static void ConstructFromLoader(byte[] instance, uint baseArgument, uint spawnRecord, uint vtable, uint typeName, Func<uint> readLoader, IBodyNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(readLoader);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArgument);
		StandardNpc.Write(instance, 0, vtable);
		StandardNpc.Write(instance, 4, typeName);
		host.ApplySpawnRecord(instance, spawnRecord);
		instance.AsSpan(StandardNpc.PositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.HomePositionOffset));
		instance.AsSpan(StandardNpc.HomePositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.PreviousPositionOffset));
		instance.AsSpan(StandardNpc.PreviousPositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.CurrentPositionOffset));
		StandardNpc.Write(instance, StandardNpc.ModelOffset, host.GetLoaderModel(readLoader(), 0));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, host.GetLoaderTextures(readLoader(), 0));
		host.FinishConstruct(instance);
	}

	/// <summary>
	/// The model loader factory: allocates <see cref="LoaderSize"/> bytes (0x8581C5) and, when that succeeds, constructs
	/// the loader from <paramref name="descriptor"/> (0x5B7A84 with <c>1, descriptor, 0, 0, 0</c>).
	/// </summary>
	/// <param name="descriptor">The address of the BML descriptor.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The loader, or <c>0</c> when the allocation failed (the caller stores it in its loader global).</returns>
	public static uint CreateLoader(uint descriptor, IBodyNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint loader = host.Allocate(LoaderSize);
		if (loader == 0)
			return 0;
		host.LoadArchive(loader, 1, descriptor, 0, 0, 0);
		return loader;
	}

	/// <summary>A destructor: restores <paramref name="vtable"/> and runs the body base destructor (0x608FC0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void Destroy(byte[] instance, uint vtable, IBodyNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		StandardNpc.Write(instance, 0, vtable);
		host.DestroyBase(instance);
	}

	/// <summary>A deleting destructor: <see cref="Destroy"/>, then frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void DeletingDestroy(byte[] instance, uint flags, uint vtable, IBodyNpcHost host)
	{
		Destroy(instance, vtable, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}

/// <summary>
/// The "momoka" NPC object (vtable <c>0x00B22BA0</c>, motion set <c>bm_npc_momoka.bml</c>, descriptor <c>0x009C44A0</c>)
/// built on the body base, whose model and textures come from the shared loader at <c>0x00A8E8FC</c>: its constructor
/// and loader factory.
/// </summary>
public static class NpcMomoka
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B22BA0;

	/// <summary>Address of the BML descriptor of <c>bm_npc_momoka.bml</c>.</summary>
	public const uint Descriptor = 0x009C44A0;

	/// <summary>Gets or sets the shared model loader at <c>0x00A8E8FC</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E8FC)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C44B0</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C44B0)]
	public static uint TypeName { get; set; } = 0x00A8E900;

	/// <summary>
	/// The <c>0x0060E1F4</c> constructor: see <see cref="BodyNpc.ConstructFromLoader"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Loader"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060E1F4)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IBodyNpcHost host) =>
		BodyNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, () => Loader, host);

	/// <summary>
	/// The <c>0x0060E2F8</c> loader factory: allocates and constructs the loader from <see cref="Descriptor"/>
	/// (<see cref="BodyNpc.CreateLoader"/>) and stores the result, or <c>0</c>, in <see cref="Loader"/>.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The stored loader (the original's <c>eax</c>).</returns>
	[Original(0x0060E2F8)]
	public static uint CreateLoader(IBodyNpcHost host)
	{
		uint loader = BodyNpc.CreateLoader(Descriptor, host);
		Loader = loader;
		return loader;
	}

	/// <summary>The <c>0x0060E0B8</c> destructor: restores <see cref="Vtable"/> and runs the body base destructor (0x608FC0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060E0B8)]
	public static void Destroy(byte[] instance, IBodyNpcHost host) => BodyNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060E094</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060E094)]
	public static void DeletingDestroy(byte[] instance, uint flags, IBodyNpcHost host) => BodyNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// The <c>0x0060E108</c> loader release: when <see cref="Loader"/> is set, runs its deleting destructor (<c>0x004066A8</c>)
	/// with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The loader's deleting destructor.</param>
	[Original(0x0060E108)]
	public static void ReleaseLoader(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint loader = Loader;
		if (loader == 0)
		{
			return;
		}
		host.DestroyModel(loader, 1);
		Loader = 0;
	}
}

/// <summary>
/// The NPC "I00" object (vtable <c>0x00B231A0</c>, data <c>npc_i00_data.rel</c>, textures <c>n_i00_body.gvm</c>) built on
/// the body base: its destructors.
/// </summary>
public static partial class NpcI00
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B231A0;

	/// <summary>The <c>0x0060E8D0</c> destructor: restores <see cref="Vtable"/> and runs the body base destructor (0x608FC0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060E8D0)]
	public static void Destroy(byte[] instance, IBodyNpcHost host) => BodyNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060E8AC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060E8AC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IBodyNpcHost host) => BodyNpc.DeletingDestroy(instance, flags, Vtable, host);
}
