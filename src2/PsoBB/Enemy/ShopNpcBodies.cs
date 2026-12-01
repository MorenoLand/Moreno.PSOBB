using System.Buffers.Binary;
using PsoBB.Audio;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The <c>n_trunk</c> NPC body (vtable <c>0x00B1E240</c>, derived from the <see cref="NpcBodyB1EAA0"/> base) and its
/// unit's shared body model (<c>bm_n_trunk_i_body.bml</c>, descriptor <c>0x009C3F88</c>) held at <c>0x00A8E4D0</c>.
/// </summary>
public static class TrunkNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1E240;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E4D4</c>).</summary>
	public const uint TypeWordGlobal = 0x009C3F98;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C3F88;

	/// <summary>The offset of the position whose address <see cref="PlayVoice"/> passes to the sound routine.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E4D0</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E4D0)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x006078B4</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeWordGlobal"/> and the model in <see cref="Model"/>.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="baseArg">The first argument (passed to the base constructor <c>0x00609010</c>).</param>
	/// <param name="setupArg">The second argument (passed to <c>0x00786848</c>).</param>
	/// <param name="memory">Native memory holding the type word, the model and its parts record.</param>
	/// <param name="constructBase">The base constructor <c>0x00609010</c>.</param>
	/// <param name="setup">The setup routine <c>0x00786848</c>.</param>
	/// <param name="finish">The finishing routine <c>0x00606BC8</c>.</param>
	[Original(0x006078B4)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x006079B4</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x006079B4)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x006077C8</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x006077C8)]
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

	/// <summary>
	/// The <c>0x00607738</c> destructor: restores <see cref="Vtable"/> and runs the body base destructor
	/// (<see cref="NpcBodyB1EAA0.Destroy"/>, <c>0x00608FC0</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>.</param>
	[Original(0x00607738)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00607714</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x00608FC0</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x00607714)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, o => Destroy(o, destroyBase), free);

	/// <summary>
	/// Vtable slot <c>0x170</c> of the trunk body (<c>0x00607794</c>): plays sound 3 when
	/// <see cref="SoundSelection.CurrentMode"/> is 5 and sound 5 otherwise, at the position +0x38 of the object
	/// (<c>0x00814298</c> with offset and flags <c>0</c>).
	/// </summary>
	/// <param name="instanceAddress">The native address of the object.</param>
	/// <param name="playSound">The sound routine <c>0x00814298</c> (sound, position address, offset, flags).</param>
	/// <returns>The sound routine's result (the original's <c>eax</c>).</returns>
	[Original(0x00607794)]
	public static int PlayVoice(uint instanceAddress, Func<int, uint, int, int, int> playSound)
	{
		ArgumentNullException.ThrowIfNull(playSound);
		int sound = SoundSelection.CurrentMode() == 5 ? 3 : 5;
		return playSound(sound, unchecked(instanceAddress + PositionOffset), 0, 0);
	}
}

/// <summary>
/// The <c>n_kantei*</c> NPC body (vtable <c>0x00B1E480</c>, derived from the <see cref="NpcBase"/> class) whose unit
/// loads one of ten body models (<c>bm_n_kantei*_i_body.bml</c>, descriptor table <c>0x009C408C</c>) chosen by the dword
/// at +4 of the object at <c>0x00A9C4D4</c>, held at <c>0x00A8E4DC</c>.
/// </summary>
public static class KanteiNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1E480;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E4E4</c>).</summary>
	public const uint TypeWordGlobal = 0x009C40B4;

	/// <summary>The table of ten BML descriptor addresses the model factory indexes with <see cref="Variant"/>.</summary>
	public const uint DescriptorTable = 0x009C408C;

	/// <summary>The object whose dword at <see cref="VariantSourceOffset"/> selects the variant (read through <c>0x00827374</c>).</summary>
	public const uint VariantSourceObject = 0x00A9C4D4;

	/// <summary>The offset, in <see cref="VariantSourceObject"/>, of the variant dword.</summary>
	public const int VariantSourceOffset = 4;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E4DC</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E4DC)]
	public static uint Model { get; set; }

	/// <summary>Gets or sets the variant index chosen by the last <see cref="CreateModel"/> (<c>0x00A8E4E0</c>).</summary>
	[OriginalGlobal(0x00A8E4E0)]
	public static uint Variant { get; set; }

	/// <summary>
	/// The <c>0x00607B98</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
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
	[Original(0x00607B98)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x00607C98</c> model factory: stores the dword at +4 of <see cref="VariantSourceObject"/> in
	/// <see cref="Variant"/>, then allocates and loads the model whose descriptor is entry <see cref="Variant"/> of
	/// <see cref="DescriptorTable"/> (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in
	/// <see cref="Model"/>. The descriptor is read only when the allocation succeeds.
	/// </summary>
	/// <param name="memory">Native memory holding the variant source object and the descriptor table.</param>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00607C98)]
	public static uint CreateModel(INativeMemory memory, INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Variant = memory.ReadUInt32(unchecked(VariantSourceObject + VariantSourceOffset));
		uint model = host.Allocate(NpcBodyCommon.ModelSize);
		if (model != 0)
		{
			host.LoadModel(model, 1, memory.ReadUInt32(unchecked(DescriptorTable + Variant * 4)), 0, 0, 0);
		}
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x00607AAC</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00607AAC)]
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

	/// <summary>
	/// The <c>0x00607A5C</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor
	/// (<see cref="NpcBase.Destroy"/>, <c>0x0060C7E4</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>.</param>
	[Original(0x00607A5C)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00607A38</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x00607A38)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, o => Destroy(o, destroyBase), free);
}

/// <summary>
/// The <c>n_hakase</c> NPC body (vtable <c>0x00B1E8C0</c>, derived from the <see cref="NpcBase"/> class) and its unit's
/// shared body model (<c>bm_n_hakase_i_body.bml</c>, descriptor <c>0x009C40F0</c>) held at <c>0x00A8E780</c>.
/// </summary>
public static class HakaseNpcBody
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1E8C0;

	/// <summary>The global whose dword the constructor stores at +4 (image value <c>0x00A8E784</c>).</summary>
	public const uint TypeWordGlobal = 0x009C4100;

	/// <summary>The BML descriptor the model factory loads.</summary>
	public const uint ModelDescriptor = 0x009C40F0;

	/// <summary>Gets or sets the unit's loaded body model at <c>0x00A8E780</c> (native address, <c>0</c> when none).</summary>
	[OriginalGlobal(0x00A8E780)]
	public static uint Model { get; set; }

	/// <summary>
	/// The <c>0x00608E18</c> constructor: see <see cref="NpcBodyCommon.ConstructBody"/>, with <see cref="Vtable"/>,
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
	[Original(0x00608E18)]
	public static void Construct(byte[] instance, uint baseArg, uint setupArg, INativeMemory memory,
		Action<byte[], uint> constructBase, Action<byte[], uint> setup, Action<byte[]> finish) =>
		NpcBodyCommon.ConstructBody(instance, Vtable, TypeWordGlobal, () => Model, baseArg, setupArg, memory, constructBase, setup, finish);

	/// <summary>
	/// The <c>0x00608F18</c> model factory: allocates and loads the model from <see cref="ModelDescriptor"/>
	/// (<see cref="NpcBodyCommon.CreateModel"/>) and stores the result, or <c>0</c>, in <see cref="Model"/>.
	/// </summary>
	/// <param name="host">The allocator and loader.</param>
	/// <returns>The stored model (the original's <c>eax</c>).</returns>
	[Original(0x00608F18)]
	public static uint CreateModel(INpcBodyModelHost host)
	{
		uint model = NpcBodyCommon.CreateModel(ModelDescriptor, host);
		Model = model;
		return model;
	}

	/// <summary>
	/// The <c>0x00608D2C</c> model release: when <see cref="Model"/> is set, runs its deleting destructor
	/// (<c>0x004066A8</c>) with flag <c>1</c> and clears it.
	/// </summary>
	/// <param name="host">The model destructor.</param>
	[Original(0x00608D2C)]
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

	/// <summary>
	/// The <c>0x00608CDC</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor
	/// (<see cref="NpcBase.Destroy"/>, <c>0x0060C7E4</c>).
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>.</param>
	[Original(0x00608CDC)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		destroyBase(instance);
	}

	/// <summary>
	/// The <c>0x00608CB8</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when
	/// bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The body object bytes.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="destroyBase">The base destructor <c>0x0060C7E4</c>.</param>
	/// <param name="free">The deallocator <c>0x005C2F74</c>.</param>
	[Original(0x00608CB8)]
	public static void DeletingDestroy(byte[] instance, int flags, Action<byte[]> destroyBase, Action<byte[]> free) =>
		NpcBodyCommon.DeletingDestroy(instance, flags, o => Destroy(o, destroyBase), free);
}
