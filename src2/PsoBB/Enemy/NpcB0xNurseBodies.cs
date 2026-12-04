using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// Steps shared by the NPC bodies derived from the <c>0x00B1EAA0</c> body base (constructor <c>0x00609010</c>,
/// destructor <c>0x00608FC0</c>) whose model and textures come from a data file and a texture list
/// (<see cref="NpcB00"/>, <see cref="NpcB01"/>), plus the destructors shared with <see cref="NurseNpcBody"/>.
/// </summary>
public static class NpcDataBodyCommon
{
	/// <summary>The body field that receives the first dword of the data file (the model).</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The body field that receives the texture list.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>
	/// The constructor shape of <c>0x0060FF70</c> and <c>0x00610208</c>: runs the base constructor (<c>0x00609010</c>) with
	/// <paramref name="baseArg"/>, stores <paramref name="vtable"/> at +0 and the dword at <paramref name="typeWordGlobal"/> at
	/// +4, calls the spawn setup (<c>0x00786848</c>, the vtable's slot <c>0x14C</c>) with <paramref name="setupArg"/>, copies
	/// the triple at +0x38 to +0x2A4, from there to +0x298 and from there to +0x44, stores the first dword of the data file
	/// <paramref name="readData"/> returns at +0x34 and the texture list <paramref name="readTextures"/> returns at +0x24, and
	/// finishes with <c>0x00606BC8</c>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="vtable">The vtable stored at +0.</param>
	/// <param name="typeWordGlobal">The native global whose dword is stored at +4.</param>
	/// <param name="readData">Reads the class's data file global (read after the setup call, as the original does).</param>
	/// <param name="readTextures">Reads the class's texture list global.</param>
	/// <param name="baseArg">The constructor's first argument (passed to the base constructor).</param>
	/// <param name="setupArg">The constructor's second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word and the data file.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	public static void Construct(byte[] instance, uint vtable, uint typeWordGlobal, Func<uint> readData, Func<uint> readTextures, uint baseArg,
		uint setupArg, INativeMemory memory, Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(readData);
		ArgumentNullException.ThrowIfNull(readTextures);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(setup);
		ArgumentNullException.ThrowIfNull(finish);
		constructBase(instance, baseArg);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(4), memory.ReadUInt32(typeWordGlobal));
		setup(instance, setupArg);
		instance.AsSpan(NpcBodyCommon.SourceTripleOffset, 12).CopyTo(instance.AsSpan(NpcBodyCommon.FirstCopyOffset));
		instance.AsSpan(NpcBodyCommon.FirstCopyOffset, 12).CopyTo(instance.AsSpan(NpcBodyCommon.SecondCopyOffset));
		instance.AsSpan(NpcBodyCommon.SecondCopyOffset, 12).CopyTo(instance.AsSpan(NpcBodyCommon.ThirdCopyOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(ModelOffset), memory.ReadUInt32(readData()));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(TexturesOffset), readTextures());
		finish(instance);
	}

	/// <summary>
	/// The destructor shape of <c>0x0060FE14</c>, <c>0x006100AC</c> and <c>0x00610344</c>: restores <paramref name="vtable"/>
	/// and runs the <c>0x00B1EAA0</c> base destructor (<c>0x00608FC0</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="vtable">The class's vtable.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c> (the original's <c>eax</c>).</returns>
	public static uint Destroy(byte[] instance, uint vtable, Func<byte[], uint> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		return destroyBase(instance);
	}

	/// <summary>
	/// The deleting-destructor shape of <c>0x00610088</c> and <c>0x00610320</c>: runs <see cref="Destroy"/> and frees the
	/// object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="vtable">The class's vtable.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/> (the original's <c>eax</c>).</returns>
	public static uint DeletingDestroy(byte[] instance, uint flags, uint vtable, Func<byte[], uint> destroyBase, Func<byte[], uint> free)
	{
		ArgumentNullException.ThrowIfNull(free);
		Destroy(instance, vtable, destroyBase);
		return (flags & 1) != 0 ? free(instance) : flags;
	}
}

/// <summary>
/// The npc_b00 NPC body (vtable <c>0x00B23A40</c>, data <c>npc_b00_data.rel</c>, textures <c>n_b00_body.gvm</c>), derived
/// from the <c>0x00B1EAA0</c> body base, and its shared resources at <c>0x00A8E9AC</c>/<c>0x00A8E9B0</c>.
/// </summary>
public static partial class NpcB00
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B23A40;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E9B4</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4700;

	/// <summary>Address of the data file name <c>npc_b00_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092FBC4;

	/// <summary>Address of the texture file name <c>n_b00_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092FBD8;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E9AC</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E9AC)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E9B0</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E9B0)]
	public static uint Data { get; set; }

	/// <summary>
	/// The <c>0x0060FF70</c> constructor: see <see cref="NpcDataBodyCommon.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/>, the first dword of <see cref="Data"/> as the model and <see cref="Textures"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word and the data file.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x0060FF70)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcDataBodyCommon.Construct(instance, Vtable, TypeWordGlobal, () => Data, () => Textures, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>The <c>0x0060FE14</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00608FC0</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x0060FE14)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// <c>0x00610064</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (<c>0x005B938C</c>) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (<c>0x008009DC</c>).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x00610064)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}

	/// <summary>
	/// <c>0x0060FE64</c>: releases (<c>0x00829DE0</c>) and frees (<c>0x0082E960</c>) <see cref="Textures"/> and releases
	/// (<c>0x005B9BAC</c>) <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060FE64)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}
}

/// <summary>
/// The npc_b01 NPC body (vtable <c>0x00B23C40</c>, data <c>npc_b01_data.rel</c>, textures <c>n_b01_e_body.gvm</c>), derived
/// from the <c>0x00B1EAA0</c> body base, and its shared resources at <c>0x00A8E9B8</c>/<c>0x00A8E9BC</c>.
/// </summary>
public static class NpcB01
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B23C40;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E9C0</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4704;

	/// <summary>Address of the data file name <c>npc_b01_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092FBE8;

	/// <summary>Address of the texture file name <c>n_b01_e_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092FBFC;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E9B8</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E9B8)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E9BC</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E9BC)]
	public static uint Data { get; set; }

	/// <summary>
	/// The <c>0x00610208</c> constructor: see <see cref="NpcDataBodyCommon.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/>, the first dword of <see cref="Data"/> as the model and <see cref="Textures"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word and the data file.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x00610208)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcDataBodyCommon.Construct(instance, Vtable, TypeWordGlobal, () => Data, () => Textures, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>The <c>0x006100AC</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00608FC0</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x006100AC)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// The <c>0x00610088</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00610088)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Func<byte[], uint> destroyBase, Func<byte[], uint> free) =>
		NpcDataBodyCommon.DeletingDestroy(instance, flags, Vtable, destroyBase, free);

	/// <summary>
	/// <c>0x006102FC</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (<c>0x005B938C</c>) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (<c>0x008009DC</c>).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x006102FC)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}

	/// <summary>
	/// <c>0x006100FC</c>: releases (<c>0x00829DE0</c>) and frees (<c>0x0082E960</c>) <see cref="Textures"/> and releases
	/// (<c>0x005B9BAC</c>) <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x006100FC)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}
}

/// <summary>
/// The <c>n_nurse</c> NPC body (vtable <c>0x00B23E80</c>, derived from the <c>0x00B1EAA0</c> body base) and its unit's
/// shared body model (<c>bm_n_nurse_i_body.bml</c>, descriptor <c>0x009C4710</c>) held at <c>0x00A8E9C4</c>.
/// </summary>
public static class NurseNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B23E80;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E9C8</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4720;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C4710;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E9C4</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E9C4)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00610480</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x00610480)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x00610580</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00610580)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x00610394</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00610394)]
	public static void ReleaseModel(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint model = Model;
		if (model == 0)
		{
			return;
		}
		host.DestroyModel(model, 1);
		Model = 0;
	}

	/// <summary>The <c>0x00610344</c> destructor: restores <see cref="Vtable"/> and runs the base destructor <c>0x00608FC0</c>.</summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <returns>The base destructor's <c>eax</c>.</returns>
	[Original(0x00610344)]
	public static uint Destroy(byte[] instance, Func<byte[], uint> destroyBase) => NpcDataBodyCommon.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// The <c>0x00610320</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>; returns its <c>eax</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>; returns its <c>eax</c>.</param>
	/// <returns>The deallocator's <c>eax</c> when freed, otherwise <paramref name="flags"/>.</returns>
	[Original(0x00610320)]
	public static uint DeletingDestroy(byte[] instance, uint flags, Func<byte[], uint> destroyBase, Func<byte[], uint> free) =>
		NpcDataBodyCommon.DeletingDestroy(instance, flags, Vtable, destroyBase, free);
}
