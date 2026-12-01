using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native service the online scene's texture release calls.</summary>
public interface IOnlineSceneGlobalsHost
{
	/// <summary>0x829DE0: releases a texture list (thiscall on the list).</summary>
	void ReleaseTextureList(uint list);
}

/// <summary>The online scene's static globals at <c>0xA3AC00..0xA3ACE8</c> (0x004073A8..0x0040743C).</summary>
public static class OnlineSceneGlobals
{
	/// <summary>The table of six 0x14-byte entries copied from <see cref="DefaultTable"/>.</summary>
	public const uint Table = 0x00A3AC00;

	/// <summary>The rodata defaults of <see cref="Table"/>.</summary>
	public const uint DefaultTable = 0x008F8C40;

	/// <summary>The float set to 16 by <see cref="ResetScale"/>.</summary>
	public const uint Scale = 0x00A3AC78;

	/// <summary>The eight dwords reset to -1 by <see cref="Reset"/>.</summary>
	public const uint Indices = 0x00A3AC90;

	/// <summary>The dword cleared by <see cref="Reset"/>.</summary>
	public const uint ClearedDword = 0x00A3ACB0;

	/// <summary>The global holding the progress texture list registered by 0x407458.</summary>
	public const uint ProgressTexturesHeld = 0x00A3ACE8;

	/// <summary>Sets the eight dwords at <c>0xA3AC90</c> to -1, restores the table and clears <c>0xA3ACB0</c>.</summary>
	[Original(0x004073A8)]
	public static void Reset(INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x20; offset += 4)
			memory.WriteUInt32(Indices + offset, 0xFFFFFFFF);
		ResetTable(memory);
		memory.WriteUInt32(ClearedDword, 0);
	}

	/// <summary>Stores 16.0 at <c>0xA3AC78</c>.</summary>
	[Original(0x004073E8)]
	public static void ResetScale(INativeMemory memory) => memory.WriteUInt32(Scale, 0x41800000);

	/// <summary>Copies the 0x78-byte defaults at <c>0x8F8C40</c> to <c>0xA3AC00</c>.</summary>
	[Original(0x004073F4)]
	public static void ResetTable(INativeMemory memory)
	{
		for (uint offset = 0; offset < 0x78; offset += 4)
			memory.WriteUInt32(Table + offset, memory.ReadUInt32(DefaultTable + offset));
	}

	/// <summary>Releases the progress texture list held at <c>0xA3ACE8</c> and clears the global.</summary>
	[Original(0x0040743C)]
	public static void ReleaseProgressTextures(INativeMemory memory, IOnlineSceneGlobalsHost host)
	{
		uint list = memory.ReadUInt32(ProgressTexturesHeld);
		if (list == 0)
			return;
		host.ReleaseTextureList(list);
		memory.WriteUInt32(ProgressTexturesHeld, 0);
	}
}
