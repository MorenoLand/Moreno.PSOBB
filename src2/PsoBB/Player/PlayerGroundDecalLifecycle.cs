using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player ground decal's lifecycle (<see cref="PlayerGroundDecalLifecycle"/>).</summary>
public interface IPlayerGroundDecalLifecycleHost : INativeObjectHost
{
	/// <summary>0x00696914: the ground decal constructor, given its two arguments (thiscall, ret 8).</summary>
	void ConstructGroundDecal(uint instance, uint first, uint second);

	/// <summary>0x007A9180: the squared distance between two vectors (cdecl, two pointers, float in st0).</summary>
	float MeasureSquaredDistance(uint first, uint second);

	/// <summary>0x007A9044: resets the view render state (cdecl, no arguments).</summary>
	void ResetViewRenderState();

	/// <summary>0x00829CC8: binds the texture list (thiscall).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00829D68: selects texture <paramref name="index"/> of the bound list (index in <c>ecx</c>).</summary>
	void SelectTexture(int index);

	/// <summary>0x007A9380: begins the vertex-colored quad draw state (cdecl, no arguments).</summary>
	void BeginQuadDraw();

	/// <summary>0x0082B2F0: draws <paramref name="count"/> vertices from <paramref name="vertices"/> as a strip (cdecl, three arguments).</summary>
	void DrawVertexStrip(uint vertices, uint count, uint mode);

	/// <summary>0x007A9318: ends the vertex-colored quad draw state (cdecl, no arguments).</summary>
	void EndQuadDraw();

	/// <summary>0x00829DE0: releases the textures of the texture list (thiscall).</summary>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees the texture list (cdecl, one argument).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> (cdecl, one argument).</summary>
	uint LoadTextureArchive(uint name);
}

/// <summary>
/// The player ground decal (vtable <c>0x00B39638</c>, 0xC4 bytes, four vertices of stride 0x18 at +0x1C): its tuning initializers, destructors, the fading
/// frame step, the draw, the factory and its shared texture list (<c>player_footstamp.GVM</c>).
/// </summary>
public static class PlayerGroundDecalLifecycle
{
	/// <summary>The vtable of the decal.</summary>
	public const uint Vtable = 0x00B39638;

	/// <summary>The first tuning global group (three floats).</summary>
	public const uint LeadingTuning = 0x00A942E0;

	/// <summary>The second tuning global group (three floats).</summary>
	public const uint TrailingTuning = 0x00A942EC;

	/// <summary>The global holding the decal texture list.</summary>
	public const uint TexturesGlobal = 0x00A942F8;

	/// <summary>The name string of the decal texture archive.</summary>
	public const uint TextureArchiveName = 0x0093C8E8;

	/// <summary>The global holding the camera object, whose position is at +0x178.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The live render flags.</summary>
	public const uint RenderFlags = 0x00AF034C;

	/// <summary>The saved render flags.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The squared draw distance limit (22500).</summary>
	public const uint DrawRangeConstant = 0x0093C8E4;

	/// <summary>The 0x0069666C tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="LeadingTuning"/>.</summary>
	[Original(0x0069666C)]
	public static void InitializeLeadingTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(LeadingTuning, 0x3F800000);
		memory.WriteUInt32(LeadingTuning + 4, 0x41000000);
		memory.WriteUInt32(LeadingTuning + 8, 0x3FC00000);
	}

	/// <summary>The 0x006970C8 tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="TrailingTuning"/>.</summary>
	[Original(0x006970C8)]
	public static void InitializeTrailingTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TrailingTuning, 0x3F800000);
		memory.WriteUInt32(TrailingTuning + 4, 0x41000000);
		memory.WriteUInt32(TrailingTuning + 8, 0x3FC00000);
	}

	/// <summary>The 0x0069668C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the decal when bit 0 of the flags is set.</summary>
	[Original(0x0069668C)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IPlayerGroundDecalLifecycleHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006966B0 destructor: stores the vtable and runs the base destructor.</summary>
	[Original(0x006966B0)]
	public static void Destroy(uint instance, INativeMemory memory, IPlayerGroundDecalLifecycleHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Destroy(instance, Vtable, memory, host);
	}

	/// <summary>
	/// The 0x00696700 frame step (thiscall): counts +0xC0 down and marks the decal for release (word +8 |= 1) once it is not positive; otherwise moves the four
	/// vertices to the base position +0x7C plus their offsets at +0x88 and, below 0x40, fades each vertex color to +0xB8 plus the count shifted left by 26.
	/// </summary>
	/// <returns>The <c>eax</c> of the original: the marked word with 0xFFFF0000, or the count or color written last.</returns>
	[Original(0x00696700)]
	public static uint Step(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint count = memory.ReadUInt32(instance + 0xC0) - 1;
		memory.WriteUInt32(instance + 0xC0, count);
		if ((int)count <= 0)
		{
			uint marked = memory.ReadUInt16(instance + 8) | 0xFFFF0001u;
			memory.WriteUInt16(instance + 8, (ushort)marked);
			return marked;
		}

		float x = ReadFloat(memory, instance + 0x7C);
		float y = ReadFloat(memory, instance + 0x80);
		float z = ReadFloat(memory, instance + 0x84);
		uint result = 0;
		for (uint vertex = 0; vertex < 4; vertex++)
		{
			uint offset = vertex * 0x18;
			result = memory.ReadUInt32(instance + 0xC0);
			if ((int)result < 0x40)
			{
				result = (result << 26) + memory.ReadUInt32(instance + 0xB8);
				memory.WriteUInt32(instance + 0x30 + offset, result);
			}

			uint delta = instance + 0x88 + vertex * 0xC;
			WriteFloat(memory, instance + 0x1C + offset, (float)((double)ReadFloat(memory, delta) + x));
			WriteFloat(memory, instance + 0x20 + offset, (float)((double)ReadFloat(memory, delta + 4) + y));
			WriteFloat(memory, instance + 0x24 + offset, (float)((double)ReadFloat(memory, delta + 8) + z));
		}

		return result;
	}

	/// <summary>
	/// The 0x00696828 draw (thiscall): when the squared distance from the decal to the camera is below 22500 (or unordered) it saves the render flags, binds
	/// the decal texture list and texture +0xBE, draws the four vertices and restores the flags.
	/// </summary>
	[Original(0x00696828)]
	public static void Draw(uint instance, INativeMemory memory, IPlayerGroundDecalLifecycleHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float distance = host.MeasureSquaredDistance(instance + 0x7C, memory.ReadUInt32(CameraGlobal) + 0x178);
		if (distance >= ReadFloat(memory, DrawRangeConstant))
			return;
		memory.WriteUInt32(SavedRenderFlags, memory.ReadUInt32(RenderFlags));
		host.ResetViewRenderState();
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.SelectTexture((short)memory.ReadUInt16(instance + 0xBE));
		host.BeginQuadDraw();
		host.DrawVertexStrip(instance + 0x1C, 4, 1);
		host.EndQuadDraw();
		memory.WriteUInt32(RenderFlags, memory.ReadUInt32(SavedRenderFlags));
	}

	/// <summary>The 0x0069689C factory (cdecl, two arguments): allocates the 0xC4-byte decal and constructs it with both arguments.</summary>
	/// <returns>The decal, or zero when the allocation fails.</returns>
	[Original(0x0069689C)]
	public static uint Create(uint first, uint second, IPlayerGroundDecalLifecycleHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xC4);
		if (instance == 0)
			return 0;
		host.ConstructGroundDecal(instance, first, second);
		return instance;
	}

	/// <summary>The 0x006970A0 release (cdecl): releases and frees the decal texture list when there is one and clears its global.</summary>
	[Original(0x006970A0)]
	public static void ReleaseTextures(INativeMemory memory, IPlayerGroundDecalLifecycleHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures == 0)
			return;
		host.ReleaseTextureList(textures);
		host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
		memory.WriteUInt32(TexturesGlobal, 0);
	}

	/// <summary>The 0x006970E8 loader (cdecl): loads <c>player_footstamp.GVM</c> into the texture list global.</summary>
	/// <returns>The loaded texture list.</returns>
	[Original(0x006970E8)]
	public static uint LoadTextures(INativeMemory memory, IPlayerGroundDecalLifecycleHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint textures = host.LoadTextureArchive(TextureArchiveName);
		memory.WriteUInt32(TexturesGlobal, textures);
		return textures;
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
