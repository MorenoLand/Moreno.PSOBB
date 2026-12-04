using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player ground decal constructor (<see cref="PlayerGroundDecal"/>).</summary>
public interface IPlayerGroundDecalHost : INativeObjectHost
{
	/// <summary>0x00807AC0: the current operation mode (no arguments).</summary>
	int GetOperationMode();

	/// <summary>0x0068C454: the player's class identifier, sign-extended from the low byte by the caller (thiscall on the player).</summary>
	int GetClassId(uint player);

	/// <summary>0x00780630: traces the ground below a position; the hit list, or zero when nothing was hit (cdecl position, layer mask).</summary>
	uint QueryGround(uint position, int layerMask);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Random();

	/// <summary>0x0082DDD8: the cosine of a 16-bit turn angle, returned in st0 (angle in ecx).</summary>
	double Cosine(int angle);

	/// <summary>0x0082DCBC: the sine of a 16-bit turn angle, returned in st0 (angle in ecx).</summary>
	double Sine(int angle);

	/// <summary>0x007A8E2C: converts the direction at <paramref name="direction"/> to two turn angles stored through two pointers (cdecl, three arguments).</summary>
	void DirectionToAngles(uint direction, out int first, out int second);

	/// <summary>0x0082D7B0: pushes a copy of the current transformation matrix.</summary>
	void PushMatrixCopy();

	/// <summary>0x00830CD8: loads the identity into a matrix (ecx, zero for the current one).</summary>
	void LoadIdentity(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix (ecx, zero for the current one) about the vertical axis by edx turn units.</summary>
	void RotateY(uint matrix, int angle);

	/// <summary>0x00830C04: rotates a matrix (ecx, zero for the current one) about the depth axis by edx turn units.</summary>
	void RotateZ(uint matrix, int angle);

	/// <summary>0x0083C128: rotates <paramref name="count"/> directions read from edx into the stack destination by a matrix (ecx, zero for the current one; ret 8).</summary>
	void TransformDirections(uint matrix, Span<float> directions, int count);

	/// <summary>0x0082DA80: pops the transformation matrix.</summary>
	void PopMatrix();
}

/// <summary>
/// The 0xC4-byte ground decal (vtable <c>0x00B39638</c>) a player leaves: a tinted quad sized by class and height, placed on
/// the ground ahead of or behind the player and tilted to the ground's slope.
/// </summary>
public static class PlayerGroundDecal
{
	/// <summary>The decal's vtable.</summary>
	public const uint Vtable = 0x00B39638;

	/// <summary>The global holding the parent task the decal is created under.</summary>
	public const uint ParentGlobal = 0x00ACA344;

	/// <summary>The global whose dword the decal copies to +4.</summary>
	public const uint TagGlobal = 0x009CB9C0;

	/// <summary>The ground trace layer mask.</summary>
	public const int GroundLayerMask = 0x16EF;

	/// <summary>The lifetime in frames stored at +0xC0.</summary>
	public const uint Lifetime = 0x96;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static uint MarkFinished(uint instance, INativeMemory memory)
	{
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		return instance;
	}

	/// <summary>
	/// Builds the decal for <paramref name="player"/>; <paramref name="facing"/> 0 places it ahead, 1 behind, anything else
	/// finishes it after the ground trace, as do a player state of 4 or more, no ground hit or a ground pitch outside 0x2000..0x6000.
	/// </summary>
	/// <returns>The instance (thiscall, two arguments, ret 8).</returns>
	[Original(0x00696914)]
	public static uint Construct(uint instance, uint player, uint facing, INativeMemory memory, IPlayerGroundDecalHost host)
	{
		host.ConstructBase(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TagGlobal));
		int mode = host.GetOperationMode();
		uint tint = mode switch
		{
			0x1B => 0xFF402A20,
			0x1C => 0xFF001923,
			0x1D => 0xFF050300,
			_ => 0xFF282828,
		};
		memory.WriteUInt32(instance + 0xB8, tint);
		memory.WriteUInt16(instance + 0xBC, (ushort)facing);
		if (memory.ReadUInt16(player + 0x1C) >= 4)
			return MarkFinished(instance, memory);

		(uint baseBits, uint slopeBits, uint widthBits, uint lengthBits, ushort variant) = (sbyte)host.GetClassId(player) switch
		{
			1 => (0x41800000u, 0x3D4CCCCDu, 0x3F4CCCCDu, 0x3F666666u, (ushort)0),
			2 => (0x419E0000u, 0x3D6978D5u, 0x3F8CCCCDu, 0x3F8CCCCDu, (ushort)1),
			3 => (0x41900000u, 0x3D4CCCCDu, 0x3F800000u, 0x3F800000u, (ushort)0),
			4 => (0x41980000u, 0x3D4CCCCDu, 0x3FD9999Au, 0x3FD9999Au, (ushort)1),
			5 => (0x41860000u, 0x3D3851ECu, 0x3F666666u, 0x3F19999Au, (ushort)1),
			6 => (0x41800000u, 0x3D89374Cu, 0x3F4CCCCDu, 0x3F666666u, (ushort)0),
			7 => (0x41920000u, 0x3D6978D5u, 0x3F4CCCCDu, 0x3F666666u, (ushort)0),
			8 => (0x417C0000u, 0x3D6978D5u, 0x3F666666u, 0x3F666666u, (ushort)0),
			9 => (0x41780000u, 0x3D23D70Au, 0x3F4CCCCDu, 0x3F19999Au, (ushort)1),
			10 => (0x418D3333u, 0x3D0F5C29u, 0x3F800000u, 0x3F800000u, (ushort)0),
			11 => (0x41820000u, 0x3D48B439u, 0x3F4CCCCDu, 0x3F666666u, (ushort)0),
			_ => (0x418C0000u, 0x3D23D70Au, 0x3F800000u, 0x3F800000u, (ushort)0),
		};
		memory.WriteUInt16(instance + 0xBE, variant);
		double scale = ((double)ReadSingle(memory, player + 0xE3C) - F(baseBits)) * F(slopeBits) + 1.0;
		float width = (float)(F(widthBits) * scale);
		float length = (float)(F(lengthBits) * scale);
		float reach = (float)scale;

		uint white = 0x3F800000;
		memory.WriteUInt32(instance + 0x28, 0);
		memory.WriteUInt32(instance + 0x2C, 0);
		memory.WriteUInt32(instance + 0x44, white);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0xB8));
		memory.WriteUInt32(instance + 0x40, 0);
		memory.WriteUInt32(instance + 0x58, white);
		memory.WriteUInt32(instance + 0x5C, 0);
		memory.WriteUInt32(instance + 0x48, memory.ReadUInt32(instance + 0xB8));
		memory.WriteUInt32(instance + 0x70, white);
		memory.WriteUInt32(instance + 0x74, white);
		memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(instance + 0xB8));
		memory.WriteUInt32(instance + 0x78, memory.ReadUInt32(instance + 0xB8));
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(player + 0x38));
		memory.WriteUInt32(instance + 0x80, memory.ReadUInt32(player + 0x3C));
		memory.WriteUInt32(instance + 0x84, memory.ReadUInt32(player + 0x40));
		WriteSingle(memory, instance + 0x80, (float)(5.0 + ReadSingle(memory, instance + 0x80)));
		uint hits = host.QueryGround(instance + 0x7C, GroundLayerMask);
		if (hits == 0)
			return MarkFinished(instance, memory);

		int angle = (short)memory.ReadUInt16(player + 0x60);
		uint hit = memory.ReadUInt32(hits + 4);
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(hit));
		memory.WriteUInt32(instance + 0x80, memory.ReadUInt32(hit + 4));
		memory.WriteUInt32(instance + 0x84, memory.ReadUInt32(hit + 8));
		int random = host.Random();
		WriteSingle(memory, instance + 0x80,
			(float)(((double)ReadSingle(memory, instance + 0x80) + 0.5) + (double)random / 32768.0 * 0.5));
		switch ((short)memory.ReadUInt16(instance + 0xBC))
		{
			case 0:
				break;
			case 1:
				angle = (short)(angle + 0x8000);
				break;
			default:
				return MarkFinished(instance, memory);
		}

		WriteSingle(memory, instance + 0x7C, (float)(host.Cosine(angle) * reach + ReadSingle(memory, instance + 0x7C)));
		WriteSingle(memory, instance + 0x84, (float)(host.Sine(angle) * -(double)reach + ReadSingle(memory, instance + 0x84)));
		host.DirectionToAngles(memory.ReadUInt32(hits + 4) + 0xC, out _, out int pitch);
		if (pitch < 0x2000 || pitch > 0x6000)
			return MarkFinished(instance, memory);

		host.PushMatrixCopy();
		host.LoadIdentity(0);
		host.RotateY(0, (int)memory.ReadUInt32(player + 0x60));
		host.RotateZ(0, pitch);
		Span<float> axes = [0f, 0f, 1f, 0f, 1f, 0f];
		host.TransformDirections(0, axes, 2);
		host.PopMatrix();

		double across = (double)width + width;
		double along = (double)length + length;
		double x0 = axes[0] * across, y0 = axes[1] * across, z0 = axes[2] * across;
		double x1 = axes[3] * along, y1 = axes[4] * along, z1 = axes[5] * along;
		double x0Stored = (float)x0;
		WriteSingle(memory, instance + 0x88, (float)(x0 + x1));
		WriteSingle(memory, instance + 0x8C, (float)(y0 + y1));
		WriteSingle(memory, instance + 0x98, (float)(y1 - y0));
		WriteSingle(memory, instance + 0x90, (float)(z0 + z1));
		WriteSingle(memory, instance + 0x9C, (float)(z1 - z0));
		WriteSingle(memory, instance + 0x94, (float)(x1 - x0Stored));
		double x1Negated = -(double)axes[3] * along;
		double y1Negated = -(double)axes[4] * along;
		double z1Negated = along * -(double)axes[5];
		WriteSingle(memory, instance + 0xA0, (float)(x0Stored + x1Negated));
		WriteSingle(memory, instance + 0xAC, (float)(x1Negated - x0Stored));
		WriteSingle(memory, instance + 0xA4, (float)(y0 + y1Negated));
		WriteSingle(memory, instance + 0xB0, (float)(y1Negated - y0));
		WriteSingle(memory, instance + 0xA8, (float)(z0 + z1Negated));
		WriteSingle(memory, instance + 0xB4, (float)(z1Negated - z0));
		memory.WriteUInt32(instance + 0xC0, Lifetime);
		return instance;
	}
}
