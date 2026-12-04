namespace PsoBB.Enemy;

/// <summary>
/// The npc_g01 NPC ("npc_g01_data.rel" / "n_g01_e_body.gvm"), vtable <c>0x00B20280</c>, derived from the <c>0xB1FC40</c> NPC base.
/// Its data file and texture archive are shared by every instance through <see cref="Data"/> and <see cref="Texture"/>.
/// </summary>
public static class NpcG01
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B20280;

	/// <summary>The "npc_g01_data.rel" name at <c>0x0092F614</c>.</summary>
	public const uint DataFileName = 0x0092F614;

	/// <summary>The "n_g01_e_body.gvm" name at <c>0x0092F628</c>.</summary>
	public const uint TextureFileName = 0x0092F628;

	/// <summary>The shared texture archive (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E820)]
	public static uint Texture { get; set; }

	/// <summary>The shared data file (zero when not loaded).</summary>
	[OriginalGlobal(0x00A8E824)]
	public static uint Data { get; set; }

	/// <summary>The type tag stored at +4 by the constructor.</summary>
	[OriginalGlobal(0x009C41F0)]
	public static uint TypeTag { get; set; } = 0x00A8E828;

	/// <summary>The 0x0060ABBC deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	[Original(0x0060ABBC)]
	public static void DeletingDestroy(byte[] instance, int flags, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x0060ABE0 destructor: restores the vtable and runs the NPC base destructor 0x60A530.</summary>
	[Original(0x0060ABE0)]
	public static void Destroy(byte[] instance, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		NpcBody.Write(instance, 0, Vtable);
		host.DestroyNpcBase(instance);
	}

	/// <summary>
	/// The 0x0060AC30 unloader: releases and frees the texture archive (0x829DE0, 0x82E960) and the data file (0x5B9BAC),
	/// clearing each global that was set.
	/// </summary>
	[Original(0x0060AC30)]
	public static void Unload(INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (Texture != 0)
		{
			host.ReleaseTexture(Texture);
			host.FreeBuffer(Texture);
			Texture = 0;
		}
		if (Data != 0)
		{
			host.FreeFile(Data);
			Data = 0;
		}
	}

	/// <summary>
	/// The 0x0060AD3C constructor: runs the NPC base constructor with <paramref name="parent"/>, applies the spawn record,
	/// copies the spawn position to the home, previous and current positions, stores the first dword of the data file
	/// at +0x34 and the texture archive at +0x24, and finishes with 0x606BC8.
	/// </summary>
	[Original(0x0060AD3C)]
	public static void Construct(byte[] instance, uint parent, uint spawn, INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructNpcBase(instance, parent);
		NpcBody.Begin(instance, Vtable, TypeTag, spawn, host);
		NpcBody.CopySpawnPosition(instance);
		NpcBody.Write(instance, NpcBody.ModelDataOffset, NpcBody.Read(host.Resolve(Data), 0));
		NpcBody.Write(instance, NpcBody.TextureOffset, Texture);
		host.FinishSetup(instance);
	}

	/// <summary>The 0x0060AE30 loader: loads "npc_g01_data.rel" into <see cref="Data"/> (0x5B938C), then "n_g01_e_body.gvm" into <see cref="Texture"/> (0x8009DC).</summary>
	[Original(0x0060AE30)]
	public static void Load(INpcBodyHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Data = host.LoadFile(DataFileName);
		Texture = host.LoadTexture(TextureFileName);
	}
}
