using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC "A00" object (vtable <c>0x00B20480</c>, data <c>npc_a00_data.rel</c>, textures <c>n_a00_w_body.gvm</c>):
/// its constructor, destructors and the load/release of the two shared resources at <c>0x00A8E82C</c>/<c>0x00A8E830</c>.
/// </summary>
public static class NpcA00
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B20480;

	/// <summary>Address of the data file name <c>npc_a00_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092F63C;

	/// <summary>Address of the texture file name <c>n_a00_w_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092F650;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E82C</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E82C)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E830</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E830)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C41F4</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C41F4)]
	public static uint TypeName { get; set; } = 0x00A8E834;

	/// <summary>
	/// The <c>0x0060AFD4</c> constructor: runs the NPC base constructor, stores <see cref="Vtable"/> and
	/// <see cref="TypeName"/>, applies the spawn record, copies the position into the home and current position fields,
	/// sets the model (+0x34) to the first dword of <see cref="Data"/> and the textures (+0x24) to <see cref="Textures"/>,
	/// then runs the shared finishing step.
	/// </summary>
	/// <param name="instance">The 0x3C0-byte object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060AFD4)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		StandardNpc.ConstructHead(instance, baseArgument, spawnRecord, Vtable, TypeName, host);
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(Data));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, Textures);
		host.FinishConstruct(instance);
	}

	/// <summary>The <c>0x0060AE78</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060AE78)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060AE54</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060AE54)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// <c>0x0060B0C8</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x0060B0C8)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}

	/// <summary>
	/// <c>0x0060AEC8</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060AEC8)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}
}

/// <summary>
/// The "hosa" NPC object (vtable <c>0x00B206C0</c>, motion set <c>bm_npc_hosa.bml</c>) whose model and motion come from
/// the shared loader at <c>0x00A8E838</c>.
/// </summary>
public static class NpcHosa
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B206C0;

	/// <summary>Gets or sets the shared model loader at <c>0x00A8E838</c>.</summary>
	[OriginalGlobal(0x00A8E838)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4210</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4210)]
	public static uint TypeName { get; set; } = 0x00A8E83C;

	/// <summary>
	/// The <c>0x0060B24C</c> constructor: like <see cref="NpcA00.Construct"/>, but the model (+0x34) and textures (+0x24)
	/// come from entry 0 of <see cref="Loader"/> (0x5B8610 and 0x5B8624).
	/// </summary>
	/// <param name="instance">The 0x3C0-byte object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B24C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IStandardNpcHost host) =>
		StandardNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, Loader, host);

	/// <summary>The <c>0x0060B110</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B110)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060B0EC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B0EC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);
}

/// <summary>
/// The second "hosa" NPC object (vtable <c>0x00B20900</c>, motion set <c>bm_npc_hosa2.bml</c>) whose model and motion
/// come from the shared loader at <c>0x00A8E844</c>.
/// </summary>
public static class NpcHosa2
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B20900;

	/// <summary>Gets or sets the shared model loader at <c>0x00A8E844</c>.</summary>
	[OriginalGlobal(0x00A8E844)]
	public static uint Loader { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C422C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C422C)]
	public static uint TypeName { get; set; } = 0x00A8E848;

	/// <summary>
	/// The <c>0x0060B534</c> constructor: like <see cref="NpcHosa.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/> and <see cref="Loader"/>.
	/// </summary>
	/// <param name="instance">The 0x3C0-byte object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B534)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, IStandardNpcHost host) =>
		StandardNpc.ConstructFromLoader(instance, baseArgument, spawnRecord, Vtable, TypeName, Loader, host);

	/// <summary>The <c>0x0060B3F8</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B3F8)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060B3D4</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B3D4)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);
}

/// <summary>
/// The NPC "D00" object (vtable <c>0x00B20B00</c>, data <c>npc_d00_data.rel</c>, textures <c>n_d00_w_body.gvm</c>):
/// its destructors and the release of the shared resources at <c>0x00A8E850</c>/<c>0x00A8E854</c>.
/// </summary>
public static class NpcD00
{
	// ===== Paste INSIDE `public static class NpcD00` in src2/PsoBB/Enemy/StandardNpcObjects.cs (helper k, batch 189) =====

	/// <summary>Address of the data file name <c>npc_d00_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092F6B0;

	/// <summary>Address of the texture file name <c>n_d00_w_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092F6C4;

	/// <summary>Gets or sets the type-table word at <c>0x009C4230</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4230)]
	public static uint TypeName { get; set; } = 0x00A8E858;

	/// <summary>
	/// The <c>0x0060B83C</c> constructor: like <see cref="NpcA00.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/>, the first dword of <see cref="Data"/> as the model (+0x34) and <see cref="Textures"/> (+0x24).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B83C)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		StandardNpc.ConstructHead(instance, baseArgument, spawnRecord, Vtable, TypeName, host);
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(Data));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, Textures);
		host.FinishConstruct(instance);
	}

	/// <summary>
	/// <c>0x0060B930</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x0060B930)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}

	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B20B00;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E850</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E850)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E854</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E854)]
	public static uint Data { get; set; }

	/// <summary>The <c>0x0060B6E0</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B6E0)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060B6BC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B6BC)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// <c>0x0060B730</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060B730)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}
}

/// <summary>The steps the standard NPC objects (base vtable <c>0x00B217A0</c>) share.</summary>
public static class StandardNpc
{
	/// <summary>The offset of the textures field.</summary>
	public const int TexturesOffset = 0x24;

	/// <summary>The offset of the model field.</summary>
	public const int ModelOffset = 0x34;

	/// <summary>The offset of the position the spawn record sets.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the current position copy.</summary>
	public const int CurrentPositionOffset = 0x44;

	/// <summary>The offset of the previous position copy.</summary>
	public const int PreviousPositionOffset = 0x298;

	/// <summary>The offset of the home position copy.</summary>
	public const int HomePositionOffset = 0x2A4;

	/// <summary>
	/// The constructor head: base constructor (0x60C858), vtable and type word, spawn record (0x786848, called directly
	/// through the vtable's slot 0x14C), then the position copied to the home, previous and current positions.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The argument of the base constructor.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="typeName">The word stored at +4.</param>
	/// <param name="host">The callees.</param>
	public static void ConstructHead(byte[] instance, uint baseArgument, uint spawnRecord, uint vtable, uint typeName, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, baseArgument);
		Write(instance, 0, vtable);
		Write(instance, 4, typeName);
		host.ApplySpawnRecord(instance, spawnRecord);
		instance.AsSpan(PositionOffset, 12).CopyTo(instance.AsSpan(HomePositionOffset));
		instance.AsSpan(HomePositionOffset, 12).CopyTo(instance.AsSpan(PreviousPositionOffset));
		instance.AsSpan(PreviousPositionOffset, 12).CopyTo(instance.AsSpan(CurrentPositionOffset));
	}

	/// <summary>
	/// The constructor of a loader-backed NPC: <see cref="ConstructHead"/>, the model (+0x34) from entry 0 of the loader
	/// (0x5B8610), the textures (+0x24) from entry 0 (0x5B8624), then the finishing step (0x606BC8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The argument of the base constructor.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="typeName">The word stored at +4.</param>
	/// <param name="loader">The shared loader.</param>
	/// <param name="host">The callees.</param>
	public static void ConstructFromLoader(byte[] instance, uint baseArgument, uint spawnRecord, uint vtable, uint typeName, uint loader, IStandardNpcHost host)
	{
		ConstructHead(instance, baseArgument, spawnRecord, vtable, typeName, host);
		Write(instance, ModelOffset, host.GetLoaderModel(loader, 0));
		Write(instance, TexturesOffset, host.GetLoaderTextures(loader, 0));
		host.FinishConstruct(instance);
	}

	/// <summary>A destructor: restores <paramref name="vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void Destroy(byte[] instance, uint vtable, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		Write(instance, 0, vtable);
		host.DestroyBase(instance);
	}

	/// <summary>A deleting destructor: <see cref="Destroy"/>, then frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void DeletingDestroy(byte[] instance, uint flags, uint vtable, IStandardNpcHost host)
	{
		Destroy(instance, vtable, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// Releases a texture list (0x829DE0 then 0x82E960) and a data file (0x5B9BAC), clearing each one that was set.
	/// </summary>
	/// <param name="textures">The texture list global.</param>
	/// <param name="data">The data file global.</param>
	/// <param name="host">The callees.</param>
	public static void Release(ref uint textures, ref uint data, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (textures != 0)
		{
			host.ReleaseTextures(textures);
			host.FreeTextures(textures);
			textures = 0;
		}
		if (data != 0)
		{
			host.ReleaseData(data);
			data = 0;
		}
	}

	/// <summary>Writes a little-endian dword.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="offset">The byte offset.</param>
	/// <param name="value">The value.</param>
	public static void Write(byte[] instance, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(offset), value);
}

/// <summary>The callees of the standard NPC objects.</summary>
public interface IStandardNpcHost
{
	/// <summary>0x0060C858: the NPC base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The constructor argument.</param>
	void ConstructBase(byte[] instance, uint argument);

	/// <summary>0x00786848: applies the spawn record (position, rotation and parameters) to the object.</summary>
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

	/// <summary>0x0060C7E4: the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees the object's memory.</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>0x00829DE0: releases a texture list (thiscall on the list).</summary>
	/// <param name="textures">The texture list.</param>
	void ReleaseTextures(uint textures);

	/// <summary>0x0082E960: frees a texture list's memory.</summary>
	/// <param name="textures">The texture list.</param>
	void FreeTextures(uint textures);

	/// <summary>0x005B9BAC: releases a loaded data file.</summary>
	/// <param name="data">The data file.</param>
	void ReleaseData(uint data);

	/// <summary>0x005B938C: loads a data file by name.</summary>
	/// <param name="name">The file name address.</param>
	/// <returns>The data file.</returns>
	uint LoadData(uint name);

	/// <summary>0x008009DC: loads a texture list by name.</summary>
	/// <param name="name">The file name address.</param>
	/// <returns>The texture list.</returns>
	uint LoadTextures(uint name);
}
