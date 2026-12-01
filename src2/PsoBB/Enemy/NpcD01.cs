using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC "D01" object (vtable <c>0x00B20D00</c>, data <c>npc_d01_data.rel</c>, textures <c>n_d01_e_body.gvm</c>):
/// its constructor, destructors and the load/release of the two shared resources at <c>0x00A8E85C</c>/<c>0x00A8E860</c>.
/// </summary>
public static class NpcD01
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B20D00;

	/// <summary>Address of the data file name <c>npc_d01_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092F6D8;

	/// <summary>Address of the texture file name <c>n_d01_e_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092F6EC;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E85C</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E85C)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E860</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E860)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4234</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4234)]
	public static uint TypeName { get; set; } = 0x00A8E864;

	/// <summary>
	/// The <c>0x0060BAD4</c> constructor: like <see cref="NpcA00.Construct"/>, with <see cref="Vtable"/>,
	/// <see cref="TypeName"/>, the first dword of <see cref="Data"/> as the model (+0x34) and <see cref="Textures"/> (+0x24).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060BAD4)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		StandardNpc.ConstructHead(instance, baseArgument, spawnRecord, Vtable, TypeName, host);
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(Data));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, Textures);
		host.FinishConstruct(instance);
	}

	/// <summary>The <c>0x0060B978</c> destructor: restores <see cref="Vtable"/> and runs the NPC base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B978)]
	public static void Destroy(byte[] instance, IStandardNpcHost host) => StandardNpc.Destroy(instance, Vtable, host);

	/// <summary>The <c>0x0060B954</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060B954)]
	public static void DeletingDestroy(byte[] instance, uint flags, IStandardNpcHost host) => StandardNpc.DeletingDestroy(instance, flags, Vtable, host);

	/// <summary>
	/// <c>0x0060BBC8</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x0060BBC8)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}

	/// <summary>
	/// <c>0x0060B9C8</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x0060B9C8)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}
}
