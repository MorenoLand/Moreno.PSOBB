using System.Buffers.Binary;

namespace PsoBB.Enemy;

/// <summary>
/// The native services the soutoku NPC (vtable <c>0xB1FE80</c>) and the npc_g00/npc_g01 NPCs
/// (vtables <c>0xB20080</c>/<c>0xB20280</c>) call from their constructors, destructors and resource loaders.
/// </summary>
public interface INpcBodyHost
{
	/// <summary>0x60C858: the constructor of the soutoku NPC's base (vtable <c>0xB217A0</c>), given the parent (thiscall, ret 4).</summary>
	void ConstructSoutokuBase(byte[] instance, uint parent);

	/// <summary>0x60C7E4: the destructor of the soutoku NPC's base (vtable <c>0xB217A0</c>).</summary>
	void DestroySoutokuBase(byte[] instance);

	/// <summary>0x60A580: the constructor of the npc_g0x base (vtable <c>0xB1FC40</c>), given the parent (thiscall, ret 4).</summary>
	void ConstructNpcBase(byte[] instance, uint parent);

	/// <summary>0x60A530: the destructor of the npc_g0x base (vtable <c>0xB1FC40</c>).</summary>
	void DestroyNpcBase(byte[] instance);

	/// <summary>0x786848 (called through the vtable slot at +0x14C): copies the spawn record into the object.</summary>
	void ApplySpawn(byte[] instance, uint spawn);

	/// <summary>0x606BC8: finishes the object setup after the constructor body.</summary>
	void FinishSetup(byte[] instance);

	/// <summary>0x5C2F74: frees the object.</summary>
	void Free(byte[] instance);

	/// <summary>0x8581C5: allocates <paramref name="size"/> bytes; zero on failure.</summary>
	uint Allocate(int size);

	/// <summary>0x5B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments).</summary>
	void ConstructArchive(uint archive, int kind, uint descriptor, int arg2, int arg3, int arg4);

	/// <summary>0x4066A8: the deleting destructor of the model archive, given its flags.</summary>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x5B938C: loads the named data file and returns its handle.</summary>
	uint LoadFile(uint name);

	/// <summary>0x5B9BAC: releases a data file loaded by <see cref="LoadFile"/>.</summary>
	void FreeFile(uint file);

	/// <summary>0x8009DC: loads the named texture archive and returns its handle.</summary>
	uint LoadTexture(uint name);

	/// <summary>0x829DE0: releases the textures of a texture archive (thiscall on the archive).</summary>
	void ReleaseTexture(uint texture);

	/// <summary>0x82E960: frees a buffer.</summary>
	void FreeBuffer(uint buffer);

	/// <summary>Resolves a native pointer to the bytes it points at.</summary>
	byte[] Resolve(uint address);
}

/// <summary>The object layout shared by the soutoku and npc_g0x NPC constructors.</summary>
internal static class NpcBody
{
	/// <summary>The type tag pointer at +4.</summary>
	internal const int TypeTagOffset = 0x04;

	/// <summary>The texture handle at +0x24.</summary>
	internal const int TextureOffset = 0x24;

	/// <summary>The model data dword at +0x34.</summary>
	internal const int ModelDataOffset = 0x34;

	/// <summary>The spawn position (three dwords) at +0x38.</summary>
	internal const int SpawnPositionOffset = 0x38;

	/// <summary>The current position (three dwords) at +0x44.</summary>
	internal const int PositionOffset = 0x44;

	/// <summary>The previous position (three dwords) at +0x298.</summary>
	internal const int PreviousPositionOffset = 0x298;

	/// <summary>The home position (three dwords) at +0x2A4.</summary>
	internal const int HomePositionOffset = 0x2A4;

	/// <summary>
	/// Runs the constructor prologue: the base constructor, the vtable and type tag stores and the spawn copy (0x786848).
	/// </summary>
	internal static void Begin(byte[] instance, uint vtable, uint tag, uint spawn, INpcBodyHost host)
	{
		Write(instance, 0, vtable);
		Write(instance, TypeTagOffset, tag);
		host.ApplySpawn(instance, spawn);
	}

	/// <summary>Copies the spawn position to the home, previous and current positions (bit-exact dwords).</summary>
	internal static void CopySpawnPosition(byte[] instance)
	{
		for (int k = 0; k < 12; k += 4)
		{
			uint value = Read(instance, SpawnPositionOffset + k);
			Write(instance, HomePositionOffset + k, value);
			Write(instance, PreviousPositionOffset + k, value);
			Write(instance, PositionOffset + k, value);
		}
	}

	/// <summary>Reads a dword at <paramref name="offset"/>.</summary>
	internal static uint Read(byte[] data, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));

	/// <summary>Writes a dword at <paramref name="offset"/>.</summary>
	internal static void Write(byte[] data, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), value);
}
