using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// Steps shared by the <see cref="HisyoNpcBody"/>, <see cref="Gunb2NpcBody"/>, <see cref="GunmNpcBody"/> and
/// <see cref="SoutokufuNpcBody"/> NPC bodies: the release of a unit's shared model archive and the constructor of a body
/// whose model and textures come from entry 0 of that archive.
/// </summary>
public static class ArchiveEntryNpcBody
{
	/// <summary>
	/// The model release shape of <c>0x00610678</c>, <c>0x0061095C</c>, <c>0x00610C40</c> and <c>0x00610F24</c>: when
	/// <paramref name="model"/> is set, runs its deleting destructor (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="model">The unit's model global.</param>
	/// <param name="host">The model destructor.</param>
	public static void ReleaseModel(ref uint model, INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (model == 0)
		{
			return;
		}
		host.DestroyModel(model, 1);
		model = 0;
	}

	/// <summary>
	/// The constructor shape of <c>0x00611010</c>: runs the base constructor with <paramref name="baseArg"/>, stores
	/// <paramref name="vtable"/> at +0 and the dword at <paramref name="typeWordGlobal"/> at +4, calls the spawn setup
	/// (<c>0x00786848</c>, the vtable's slot <c>0x14C</c>) with <paramref name="setupArg"/>, copies the triple at +0x38 to
	/// +0x2A4, from there to +0x298 and from there to +0x44, stores the model of entry 0 of the archive
	/// <paramref name="readArchive"/> returns (<c>0x005B8610</c>) at +0x34 and the textures of entry 0 (<c>0x005B8624</c>,
	/// the archive global read again) at +0x24, and finishes with <c>0x00606BC8</c>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="vtable">The vtable stored at +0.</param>
	/// <param name="typeWordGlobal">The native global whose dword is stored at +4.</param>
	/// <param name="readArchive">Reads the unit's model archive global (read after the setup call, as the original does).</param>
	/// <param name="baseArg">The constructor's first argument (passed to the base constructor).</param>
	/// <param name="setupArg">The constructor's second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word.</param>
	/// <param name="constructBase">The base constructor.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="entryModel">The archive entry model routine <c>0x005B8610</c> (archive, index).</param>
	/// <param name="entryTextures">The archive entry textures routine <c>0x005B8624</c> (archive, index).</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	public static void ConstructFromEntry(byte[] instance, uint vtable, uint typeWordGlobal, Func<uint> readArchive, uint baseArg, uint setupArg,
		INativeMemory memory, Action<byte[], uint> constructBase, Action<byte[], uint> setup, Func<uint, int, uint> entryModel,
		Func<uint, int, uint> entryTextures, Action<byte[]> finish)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(readArchive);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(setup);
		ArgumentNullException.ThrowIfNull(entryModel);
		ArgumentNullException.ThrowIfNull(entryTextures);
		ArgumentNullException.ThrowIfNull(finish);
		constructBase(instance, baseArg);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(4), memory.ReadUInt32(typeWordGlobal));
		setup(instance, setupArg);
		instance.AsSpan(NpcBodyCommon.SourceTripleOffset, 12).CopyTo(instance.AsSpan(NpcBodyCommon.FirstCopyOffset));
		instance.AsSpan(NpcBodyCommon.FirstCopyOffset, 12).CopyTo(instance.AsSpan(NpcBodyCommon.SecondCopyOffset));
		instance.AsSpan(NpcBodyCommon.SecondCopyOffset, 12).CopyTo(instance.AsSpan(NpcBodyCommon.ThirdCopyOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(NpcBodyCommon.PartsWordAOffset), entryModel(readArchive(), 0));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(NpcBodyCommon.PartsWordBOffset), entryTextures(readArchive(), 0));
		finish(instance);
	}
}

/// <summary>
/// The <c>n_hisyo</c> NPC body (vtable <c>0x00B240C0</c>, derived from the <c>0x00B1EAA0</c> body base) and its unit's
/// shared body model (<c>bm_n_hisyo_i_body.bml</c>, descriptor <c>0x009C4748</c>) held at <c>0x00A8E9DC</c>.
/// </summary>
public static class HisyoNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B240C0;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E9E0</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4758;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4748;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E9DC</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E9DC)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00610764</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x00610764)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x00610864</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00610864)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x00610678</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00610678)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		uint model = Model;
		ArchiveEntryNpcBody.ReleaseModel(ref model, host);
		Model = model;
	}

	/// <summary>The <c>0x00610628</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00608FC0</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00610628)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// The <c>0x00610604</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00610604)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Func<byte[], uint> destroyBase, Func<byte[], uint> free) =>
		NpcDataBodyCommon.DeletingDestroy(instance, flags, Vtable, destroyBase, free);
}

/// <summary>
/// The <c>n_gunb2</c> NPC body (vtable <c>0x00B24300</c>, derived from the NPC base <c>0x00B217A0</c>, constructor
/// <c>0x0060C858</c>, destructor <c>0x0060C7E4</c>) and its unit's shared body model (<c>bm_n_gunb2_i_body.bml</c>,
/// descriptor <c>0x009C4764</c>) held at <c>0x00A8E9E8</c>.
/// </summary>
public static class Gunb2NpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24300;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E9EC</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4774;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4764;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E9E8</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E9E8)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00610A48</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/> (its base constructor is the NPC base's
	/// <c>0x0060C858</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x0060C858</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x0060C858</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x00610A48)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x00610B48</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00610B48)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x0061095C</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x0061095C)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		uint model = Model;
		ArchiveEntryNpcBody.ReleaseModel(ref model, host);
		Model = model;
	}

	/// <summary>The <c>0x0061090C</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor <c>0x0060C7E4</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x0061090C)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// The <c>0x006108E8</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x006108E8)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Func<byte[], uint> destroyBase, Func<byte[], uint> free) =>
		NpcDataBodyCommon.DeletingDestroy(instance, flags, Vtable, destroyBase, free);
}

/// <summary>
/// The <c>n_gunm</c> NPC body (vtable <c>0x00B24540</c>, derived from the NPC base <c>0x00B217A0</c>, constructor
/// <c>0x0060C858</c>, destructor <c>0x0060C7E4</c>) and its unit's shared body model (<c>bm_n_gunm_i_body.bml</c>,
/// descriptor <c>0x009C4780</c>) held at <c>0x00A8E9F4</c>.
/// </summary>
public static class GunmNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24540;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E9F8</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4790;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4780;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E9F4</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E9F4)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00610D2C</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/> (its base constructor is the NPC base's
	/// <c>0x0060C858</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x0060C858</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x0060C858</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x00610D2C)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x00610E2C</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00610E2C)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x00610C40</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00610C40)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		uint model = Model;
		ArchiveEntryNpcBody.ReleaseModel(ref model, host);
		Model = model;
	}

	/// <summary>The <c>0x00610BF0</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor <c>0x0060C7E4</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00610BF0)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// The <c>0x00610BCC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00610BCC)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Func<byte[], uint> destroyBase, Func<byte[], uint> free) =>
		NpcDataBodyCommon.DeletingDestroy(instance, flags, Vtable, destroyBase, free);
}

/// <summary>
/// The <c>soutokufu</c> NPC body (vtable <c>0x00B24780</c>, derived from the NPC base <c>0x00B217A0</c>, constructor
/// <c>0x0060C858</c>, destructor <c>0x0060C7E4</c>) whose model and textures come from entry 0 of its unit's shared model
/// archive (<c>bm_npc_soutokufu.bml</c>, descriptor <c>0x009C479C</c>) held at <c>0x00A8EA00</c>.
/// </summary>
public static class SoutokufuNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B24780;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8EA04</c>).</summary>
	public const uint TypeWordGlobal = 0x009C47AC;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C479C;

	/// <summary>Gets or sets the unit's loaded model archive at <c>0x00A8EA00</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8EA00)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00611010</c> constructor: see <see cref="ArchiveEntryNpcBody.ConstructFromEntry"/>, with
	/// <see cref="Vtable"/>, <see cref="TypeWordGlobal"/> and the archive in <see cref="Model"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x0060C858</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word.</param>
	/// <param name="constructBase">The base constructor <c>0x0060C858</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="entryModel">The archive entry model routine <c>0x005B8610</c> (archive, index).</param>
	/// <param name="entryTextures">The archive entry textures routine <c>0x005B8624</c> (archive, index).</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x00611010)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory, Action<byte[], uint> constructBase,
		Action<byte[], uint> setup, Func<uint, int, uint> entryModel, Func<uint, int, uint> entryTextures, Action<byte[]> finish) =>
		ArchiveEntryNpcBody.ConstructFromEntry(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup,
			entryModel, entryTextures, finish);

	/// <summary>
	/// The <c>0x00611114</c> model factory: allocates and loads the archive from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored archive (the original's <c>eax</c>).</returns>
	[Original(0x00611114)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x00610F24</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00610F24)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		uint model = Model;
		ArchiveEntryNpcBody.ReleaseModel(ref model, host);
		Model = model;
	}

	/// <summary>The <c>0x00610ED4</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor <c>0x0060C7E4</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00610ED4)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// The <c>0x00610EB0</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00610EB0)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Func<byte[], uint> destroyBase, Func<byte[], uint> free) =>
		NpcDataBodyCommon.DeletingDestroy(instance, flags, Vtable, destroyBase, free);
}
