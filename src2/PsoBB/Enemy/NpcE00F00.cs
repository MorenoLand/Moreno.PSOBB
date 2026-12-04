using PsoBB.Core;

namespace PsoBB.Enemy;

/// <summary>
/// The NPC "E00" object (vtable <c>0x00B1DA00</c>, data <c>npc_e00_data.rel</c>, textures <c>n_e00_w_body.gvm</c>,
/// derived from the <see cref="NpcBase"/> class): its constructor and the load of the two shared resources at
/// <c>0x00A8E4A0</c>/<c>0x00A8E4A4</c>.
/// </summary>
public static partial class NpcE00
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1DA00;

	/// <summary>Address of the data file name <c>npc_e00_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092ED6C;

	/// <summary>Address of the texture file name <c>n_e00_w_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092ED80;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E4A0</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E4A0)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E4A4</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E4A4)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C3E80</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C3E80)]
	public static uint TypeName { get; set; } = 0x00A8E4A8;

	/// <summary>
	/// The <c>0x00605DA8</c> constructor: runs the NPC base constructor (<c>0x0060C858</c>), stores <see cref="Vtable"/> and
	/// <see cref="TypeName"/>, applies the spawn record (<c>0x00786848</c> through vtable slot <c>0x14C</c>), copies the
	/// position into the home, previous and current positions, sets the model (+0x34) to the first dword of
	/// <see cref="Data"/> and the textures (+0x24) to <see cref="Textures"/>, then runs the shared finishing step
	/// (<c>0x00606BC8</c>). The original returns the object.
	/// </summary>
	/// <param name="instance">The 0x3C0-byte object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00605DA8)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		StandardNpc.ConstructHead(instance, baseArgument, spawnRecord, Vtable, TypeName, host);
		StandardNpc.Write(instance, StandardNpc.ModelOffset, memory.ReadUInt32(Data));
		StandardNpc.Write(instance, StandardNpc.TexturesOffset, Textures);
		host.FinishConstruct(instance);
	}

	/// <summary>
	/// <c>0x00605E9C</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x00605E9C)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}
}

/// <summary>
/// The NPC "F00" object (vtable <c>0x00B1DC00</c>, data <c>npc_f00_data.rel</c>, textures <c>n_f00_w_body.gvm</c>,
/// derived from the <c>0x00B1EAA0</c> body base): its constructor, destructors, entry sound and the load/release of the
/// two shared resources at <c>0x00A8E4AC</c>/<c>0x00A8E4B0</c>.
/// </summary>
public static class NpcF00
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B1DC00;

	/// <summary>Address of the data file name <c>npc_f00_data.rel</c>.</summary>
	public const uint DataFileName = 0x0092ED94;

	/// <summary>Address of the texture file name <c>n_f00_w_body.gvm</c>.</summary>
	public const uint TextureFileName = 0x0092EDA8;

	/// <summary>The sound id <see cref="PlaySound"/> plays.</summary>
	public const int SoundId = 0x16;

	/// <summary>The offset of the position <see cref="PlaySound"/> passes as the sound source.</summary>
	public const int SoundPositionOffset = 0x38;

	/// <summary>Gets or sets the loaded texture list at <c>0x00A8E4AC</c> (0 when not loaded).</summary>
	[OriginalGlobal(0x00A8E4AC)]
	public static uint Textures { get; set; }

	/// <summary>Gets or sets the loaded data file at <c>0x00A8E4B0</c> (0 when not loaded); its first dword is the model.</summary>
	[OriginalGlobal(0x00A8E4B0)]
	public static uint Data { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C3E84</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C3E84)]
	public static uint TypeName { get; set; } = 0x00A8E4B4;

	/// <summary>
	/// The <c>0x00606054</c> constructor: <see cref="DataBodyNpc.Construct"/> with <see cref="Vtable"/>,
	/// <see cref="TypeName"/>, <see cref="Data"/> and <see cref="Textures"/>. The original returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="baseArgument">The first stack argument, passed to the base constructor.</param>
	/// <param name="spawnRecord">The second stack argument, the spawn record address.</param>
	/// <param name="memory">Memory that holds <see cref="Data"/>.</param>
	/// <param name="constructBase">The body base constructor <c>0x00609010</c>.</param>
	/// <param name="host">The other callees.</param>
	[Original(0x00606054)]
	public static void Construct(byte[] instance, uint baseArgument, uint spawnRecord, INativeMemory memory, Action<byte[], uint> constructBase, IStandardNpcHost host) =>
		DataBodyNpc.Construct(instance, baseArgument, spawnRecord, Vtable, TypeName, Data, Textures, memory, constructBase, host);

	/// <summary>The <c>0x00605EE4</c> destructor: restores <see cref="Vtable"/> and runs the body base destructor (0x608FC0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="destroyBase">The body base destructor <c>0x00608FC0</c>.</param>
	[Original(0x00605EE4)]
	public static void Destroy(byte[] instance, Action<byte[]> destroyBase) => DataBodyNpc.Destroy(instance, Vtable, destroyBase);

	/// <summary>The <c>0x00605EC0</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="destroyBase">The body base destructor <c>0x00608FC0</c>.</param>
	/// <param name="host">The other callees.</param>
	[Original(0x00605EC0)]
	public static void DeletingDestroy(byte[] instance, uint flags, Action<byte[]> destroyBase, IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, destroyBase);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// <c>0x00605F34</c>: plays sound <see cref="SoundId"/> (<c>0x00814298</c>, cdecl) at the object's position
	/// (+0x38) with a zero volume offset and zero flags, returning the player's result.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="play">The routine <c>0x00814298</c>: (sound id, object, position offset, volume offset, flags) to result.</param>
	/// <returns>The result of <paramref name="play"/> (the original's <c>eax</c>).</returns>
	[Original(0x00605F34)]
	public static int PlaySound(byte[] instance, Func<int, byte[], int, int, int, int> play)
	{
		ArgumentNullException.ThrowIfNull(play);
		return play(SoundId, instance, SoundPositionOffset, 0, 0);
	}

	/// <summary>
	/// <c>0x00605F48</c>: releases (0x829DE0) and frees (0x82E960) <see cref="Textures"/> and releases (0x5B9BAC)
	/// <see cref="Data"/>, clearing each one that was set.
	/// </summary>
	/// <param name="host">The callees.</param>
	[Original(0x00605F48)]
	public static void Release(IStandardNpcHost host)
	{
		uint textures = Textures, data = Data;
		StandardNpc.Release(ref textures, ref data, host);
		Textures = textures;
		Data = data;
	}

	/// <summary>
	/// <c>0x00606148</c>: loads <see cref="DataFileName"/> into <see cref="Data"/> (0x5B938C) and
	/// <see cref="TextureFileName"/> into <see cref="Textures"/> (0x8009DC).
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>The texture list (the original's <c>eax</c>).</returns>
	[Original(0x00606148)]
	public static uint Load(IStandardNpcHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadData(DataFileName);
		Textures = host.LoadTextures(TextureFileName);
		return Textures;
	}
}
