using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC "C01" object (vtable <c>0x00B1D580</c>, data <c>npc_c01_data.rel</c>, textures <c>n_c01_e_body.gvm</c>), built on
/// the standard NPC base (<c>0x0060C858</c>/<c>0x0060C7E4</c>): its constructor, destructors and the load/release of the
/// two shared resources at <c>0x00A8E32C</c>/<c>0x00A8E330</c>.
/// </summary>
public static class NpcC01
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1D580;

	/// <summary>Address of the data file name <c>npc_c01_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092E290;

	/// <summary>Address of the texture file name <c>n_c01_e_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092E2A4;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E32C</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E32C)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E330</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E330)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C2974</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C2974)]
	public static uint TypeName { get; set; } = 0x00A8E334;

	/// <summary>
	/// The <c>0x00602580</c> constructor: runs the NPC base constructor, stores <see cref="Vtable"/> and
	/// <see cref="TypeName"/>, applies the spawn record, copies the position into the home, previous and current position
	/// fields, sets the model (+0x34) to the first dword of <see cref="Data"/> and the textures (+0x24) to
	/// <see cref="Textures"/>, then runs the shared finishing step (0x606BC8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602580)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		StandardNpc.ConstructHead(instance, baseArgument, spawnRecord, Vtable, TypeName, host);
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(Data));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, Textures);
		host.FinishConstruct(instance);
	}

	/// <summary>The <c>0x00602424</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor (0x60C7E4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602424)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x00602400</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602400)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// <c>0x00602674</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x00602674)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}

	/// <summary>
	/// <c>0x00602474</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x00602474)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}
}
