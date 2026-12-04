using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The constructor shape of the NPC objects that derive from the <c>0x00B1EAA0</c> body base (constructor
/// <c>0x00609010</c>, destructor <c>0x00608FC0</c>) and take their model from a shared data file and texture list,
/// such as <see cref="NpcI00"/> and <see cref="NpcI01"/>.
/// </summary>
public static class DataBodyNpc
{
	/// <summary>
	/// The constructor: runs the body base constructor (<c>0x00609010</c>) with <paramref name="baseArgument"/>, stores
	/// <paramref name="vtable"/> and <paramref name="typeName"/>, applies the spawn record (<c>0x00786848</c>, called through
	/// the vtable's slot <c>0x14C</c>), copies the position to the home, previous and current positions, stores the first
	/// dword of <paramref name="data"/> as the model (+0x34) and <paramref name="textures"/> (+0x24), then runs the shared
	/// finishing step (<c>0x00606BC8</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="typeName">The word stored at +4.</param>
	/// <param name="data">The class's loaded data file (its first dword is the model).</param>
	/// <param name="textures">The class's loaded texture list.</param>
	/// <param name="memory">Memory that holds the data file.</param>
	/// <param name="constructBase">The body base constructor <c>0x00609010</c>.</param>
	/// <param name="host">The other callees.</param>
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, uint vtable, uint typeName, uint data, uint textures,
		INativeMemory memory, Action<byte[], uint> constructBase, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(constructBase);
		ArgumentNullException.ThrowIfNull(host);
		constructBase(instance, baseArgument);
		StandardNpc.Write(instance, 0, vtable);
		StandardNpc.Write(instance, 4, typeName);
		host.ApplySpawnRecord(instance, spawnRecord);
		instance.AsSpan(StandardNpc.PositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.HomePositionOffset));
		instance.AsSpan(StandardNpc.HomePositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.PreviousPositionOffset));
		instance.AsSpan(StandardNpc.PreviousPositionOffset, 12).CopyTo(instance.AsSpan(StandardNpc.CurrentPositionOffset));
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(data));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, textures);
		host.FinishConstruct(instance);
	}

	/// <summary>A destructor: restores <paramref name="vtable"/> and runs the body base destructor (<c>0x00608FC0</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="destroyBase">The body base destructor <c>0x00608FC0</c>.</param>
	public static void Destroy(byte[] instance, uint vtable, Action<byte[]> destroyBase)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(destroyBase);
		StandardNpc.Write(instance, 0, vtable);
		destroyBase(instance);
	}
}

/// <summary>
/// The NPC "I00" object (vtable <c>0x00B231A0</c>, data <c>npc_i00_data.rel</c>, textures <c>n_i00_body.gvm</c>):
/// its constructor and the load/release of the two shared resources at <c>0x00A8E920</c>/<c>0x00A8E924</c>.
/// </summary>
public static partial class NpcI00
{

	/// <summary>Address of the data file name <c>npc_i00_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092F938;

	/// <summary>Address of the texture file name <c>n_i00_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092F94C;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E920</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E920)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E924</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E924)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C44BC</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C44BC)]
	public static uint TypeName { get; set; } = 0x00A8E928;

	/// <summary>
	/// <c>0x0060E920</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060E920)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}

	/// <summary>
	/// The <c>0x0060EA2C</c> constructor: <see cref="DataBodyNpc.Construct"/> with <see cref="Vtable"/>,
	/// <see cref="TypeName"/>, <see cref="Data"/> and <see cref="Textures"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="constructBase">The body base constructor <c>0x00609010</c>.</param>
	/// <param name="host">The other callees.</param>
	[Original(0x0060EA2C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, Action<byte[], uint> constructBase, IStandardNpcHost host) =>
		DataBodyNpc.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, Data, Textures, memory, constructBase, host);

	/// <summary>
	/// <c>0x0060EB20</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x0060EB20)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}
}

/// <summary>
/// The NPC "I01" object (vtable <c>0x00B233A0</c>, data <c>npc_i01_data.rel</c>, textures <c>n_i01_e_body.gvm</c>):
/// its constructor, destructors and the load/release of the two shared resources at <c>0x00A8E92C</c>/<c>0x00A8E930</c>.
/// </summary>
public static class NpcI01
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B233A0;

	/// <summary>Address of the data file name <c>npc_i01_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092F95C;

	/// <summary>Address of the texture file name <c>n_i01_e_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092F970;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E92C</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E92C)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E930</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E930)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C44C0</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C44C0)]
	public static uint TypeName { get; set; } = 0x00A8E934;

	/// <summary>The <c>0x0060EB44</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="destroyBase">The body base destructor <c>0x00608FC0</c>.</param>
	/// <param name="host">The other callees.</param>
	[Original(0x0060EB44)]
	public static void DeletingDestroy(byte[] instance, uint flags, Action<byte[]> destroyBase, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, destroyBase);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The <c>0x0060EB68</c> destructor: restores <see cref="Vtable"/> and runs the body base destructor (0x608FC0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="destroyBase">The body base destructor <c>0x00608FC0</c>.</param>
	[Original(0x0060EB68)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase) => DataBodyNpc.Destroy(instance, Vtable, destroyBase);

	/// <summary>
	/// <c>0x0060EBB8</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060EBB8)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}

	/// <summary>
	/// The <c>0x0060ECC4</c> constructor: <see cref="DataBodyNpc.Construct"/> with <see cref="Vtable"/>,
	/// <see cref="TypeName"/>, <see cref="Data"/> and <see cref="Textures"/>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="constructBase">The body base constructor <c>0x00609010</c>.</param>
	/// <param name="host">The other callees.</param>
	[Original(0x0060ECC4)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, Action<byte[], uint> constructBase, IStandardNpcHost host) =>
		DataBodyNpc.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, Data, Textures, memory, constructBase, host);

	/// <summary>
	/// <c>0x0060EDB8</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x0060EDB8)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}
}

/// <summary>
/// The town NPC object (vtable <c>0x00B23840</c>, standard NPC base <c>0x00B217A0</c>) whose model and textures come from
/// a body-model archive passed to its constructor, and the 14 shared body-model archives at <c>0x00A8E938</c>
/// (<c>bm_n_michel_t_body.bml</c>, <c>bm_n_karen_t_body.bml</c>, ...) that the mode's loader fills.
/// </summary>
public static class TownNpc
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B23840;

	/// <summary>The number of body-model slots in <see cref="Models"/>.</summary>
	public const int ModelCount = 14;

	/// <summary>The descriptor table (14 entries) loaded for mode category 13.</summary>
	public const uint Category13Table = 0x009C44E0;

	/// <summary>The descriptor table (delta and nctrunk bodies) loaded for mode category 6.</summary>
	public const uint Category6Table = 0x009C46AC;

	/// <summary>The descriptor table (leo body) loaded for mode category 7.</summary>
	public const uint Category7Table = 0x009C46C4;

	/// <summary>The descriptor table (karen, leo and gunsinei bodies) loaded for mode categories 8 to 10.</summary>
	public const uint Category8To10Table = 0x009C46D4;

	/// <summary>Bytes of one table entry: the slot index (int, -1 ends the table) and the BML descriptor address.</summary>
	public const int TableEntrySize = 8;

	/// <summary>Gets the 14 shared body-model archives at <c>0x00A8E938</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E938)]
	public static uint[] Models { get; } = new uint[ModelCount];

	/// <summary>Gets or sets the type-table word at <c>0x009C46A8</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C46A8)]
	public static uint TypeName { get; set; } = 0x00A8E970;

	/// <summary>The <c>0x0060EDDC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060EDDC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>The <c>0x0060EE00</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060EE00)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>
	/// <c>0x0060EE50</c>: walks <see cref="Models"/> from the last slot to the first and, for each loaded archive, runs its
	/// deleting destructor (<c>0x004066A8</c>) with flag <c>1</c> and clears the slot.
	/// </summary>
	/// <param name="host">The archive destructor.</param>
	[Original(0x0060EE50)]
	public static void ReleaseModels(INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		for (int index = ModelCount - 1; index >= 0; index--)
		{
			uint model = Models[index];
			if (model == 0)
				continue;
			host.DestroyModel(model, 1);
			Models[index] = 0;
		}
	}

	/// <summary>
	/// The <c>0x0060EF70</c> constructor: like <see cref="NpcHosa.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and the body-model archive given as the third argument (0x5B8610 and 0x5B8624 on entry 0).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="loader">The third stack argument, the body-model archive.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060EF70)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, uint loader, IStandardNpcHost host) =>
		StandardNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, loader, host);

	/// <summary>
	/// <c>0x0060FCA4</c>: clears <see cref="Models"/>, asks for the current mode category (<c>0x00807E68</c>) and picks a
	/// descriptor table for it (13: <see cref="Category13Table"/>, 6: <see cref="Category6Table"/>, 7:
	/// <see cref="Category7Table"/>, 8 to 10: <see cref="Category8To10Table"/>; any other category loads nothing). For
	/// each entry up to the -1 index it allocates and loads a body-model archive (<see cref="NpcBodyCommon.CreateModel"/>)
	/// and stores it, or 0 when the allocation failed, in the entry's slot.
	/// </summary>
	/// <param name="memory">Memory that holds the descriptor tables.</param>
	/// <param name="modeCategory">The mode category query <c>0x00807E68</c>.</param>
	/// <param name="host">The allocator and archive loader.</param>
	/// <returns>The original's <c>eax</c>: the category when no table matches, else the address of the table's -1 entry.</returns>
	[Original(0x0060FCA4)]
	public static uint LoadModels(INativeMemory memory, Func<int> modeCategory, INpcBodyModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(modeCategory);
		ArgumentNullException.ThrowIfNull(host);
		Array.Clear(Models);
		int category = modeCategory();
		uint entry;
		if (category == 13)
			entry = Category13Table;
		else if (category == 6)
			entry = Category6Table;
		else if (category == 7)
			entry = Category7Table;
		else if (category >= 8 && category <= 10)
			entry = Category8To10Table;
		else
			return unchecked((uint)category);
		while (unchecked((int)memory.ReadUInt32(entry)) != -1)
		{
			uint model = NpcBodyCommon.CreateModel(memory.ReadUInt32(unchecked(entry + 4)), host);
			Models[unchecked((int)memory.ReadUInt32(entry))] = model;
			entry = unchecked(entry + TableEntrySize);
		}
		return entry;
	}
}

/// <summary>The NPC "B00" object (vtable <c>0x00B23A40</c>, data <c>npc_b00_data.rel</c>, textures <c>n_b00_body.gvm</c>).</summary>
public static partial class NpcB00
{

	/// <summary>
	/// The <c>0x0060FDF0</c> deleting destructor: runs the class destructor (<c>0x0060FE14</c>) and frees the object
	/// (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="destroy">The class destructor <c>0x0060FE14</c>.</param>
	/// <param name="host">The other callees.</param>
	[Original(0x0060FDF0)]
	public static void DeletingDestroy(byte[] instance, uint flags, Action<byte[]> destroy, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(destroy);
		ArgumentNullException.ThrowIfNull(host);
		destroy(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}
