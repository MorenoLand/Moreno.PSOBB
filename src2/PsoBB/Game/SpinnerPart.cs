using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The 0x6C-byte model part whose vtable is <c>0xB1CF60</c> (constructed by 0x006015F8 on top of 0x005E43E8,
/// and registered by <see cref="SpinnerObject"/>'s constructor through the factory 0x00601570). Its render step
/// 0x00601628 rotates around the X axis by the angle at +0x28.
/// </summary>
public static class SpinnerPart
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1CF60;

	/// <summary>The offset of the X-axis roll angle in 16-bit turn units.</summary>
	public const int RollOffset = 0x28;

	/// <summary>The roll added per update.</summary>
	public const int RollStep = 0xCCC;

	/// <summary>
	/// The 0x00601564 update (vtable slot 4): adds 0xCCC to the 32-bit roll angle at +0x28 (wrapping, no mask).
	/// </summary>
	/// <param name="instance">The part's bytes (at least 0x2C).</param>
	[Original(0x00601564)]
	public static void AdvanceRoll(Span<byte> instance)
	{
		int roll = BinaryPrimitives.ReadInt32LittleEndian(instance[RollOffset..]);
		BinaryPrimitives.WriteInt32LittleEndian(instance[RollOffset..], unchecked(roll + RollStep));
	}

	/// <summary>The base vtable the deleting destructor stores at +0 before the part base destructor runs.</summary>
	public const uint BaseVtable = 0x00B0CD38;

	/// <summary>
	/// The 0x006011E0 deleting destructor (vtable slot 0): stores <see cref="BaseVtable"/>, runs the part base destructor
	/// (0x5E3E40) and frees the part (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The part's bytes.</param>
	/// <param name="address">The part's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006011E0)]
	public static void DeletingDestroy(byte[] instance, uint address, uint flags, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, BaseVtable);
		host.DestroyPartBase(address);
		if ((flags & 1) != 0)
		{
			host.Free(address);
		}
	}

	/// <summary>The part size the factory 0x00601570 allocates.</summary>
	public const int Size = 0x6C;

	/// <summary>The offset of the vertical-axis angle in 16-bit turn units.</summary>
	public const int YawOffset = 0x2C;

	/// <summary>The offset of the translation vector the render step applies.</summary>
	public const int TranslationOffset = 0x1C;

	/// <summary>The offset of the model the render step draws.</summary>
	public const int ModelOffset = 0x58;

	/// <summary>The offset of the texture list the render step binds.</summary>
	public const int TexturesOffset = 0x5C;

	/// <summary>
	/// The 0x00601570 factory (cdecl, four arguments): returns 0 when <paramref name="first"/> is 0; otherwise allocates
	/// <see cref="Size"/> bytes (0x005CABA4) and, when that succeeds, runs <see cref="Construct"/> with the four arguments.
	/// </summary>
	/// <param name="first">The first argument (0 returns 0).</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new part's address, or 0.</returns>
	[Original(0x00601570)]
	public static uint Create(uint first, uint second, uint third, uint fourth, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (first == 0)
		{
			return 0;
		}
		uint address = host.Allocate(Size);
		if (address != 0)
		{
			Construct(host.Resolve(address), first, second, third, fourth, host);
		}
		return address;
	}

	/// <summary>
	/// The 0x006015F8 constructor: runs the part base constructor (0x005E43E8) with the four arguments, stores
	/// <see cref="Vtable"/> and clears the roll at +0x28.
	/// </summary>
	/// <param name="part">The part.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	/// <param name="fourth">The fourth argument.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006015F8)]
	public static void Construct(byte[] part, uint first, uint second, uint third, uint fourth, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(part);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructPartBase(part, first, second, third, fourth);
		BinaryPrimitives.WriteUInt32LittleEndian(part, Vtable);
		BinaryPrimitives.WriteInt32LittleEndian(part.AsSpan(RollOffset), 0);
	}

	/// <summary>
	/// The 0x00601628 render step (vtable slot 2): when the part is visible (0x005E45C0) and both the model (+0x58) and the
	/// texture list (+0x5C) are set, pushes the matrix (0x0082D7B0), binds the textures (0x0081A9B8), translates by +0x1C
	/// (0x0082D838), rotates by the yaw at +0x2C (0x0082D8BC) and the roll at +0x28 (0x0082E9E4), draws the model
	/// (0x00831758) and pops the matrix (0x0082DA80).
	/// </summary>
	/// <param name="part">The part.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601628)]
	public static void Render(byte[] part, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(part);
		ArgumentNullException.ThrowIfNull(host);
		if (!host.IsPartVisible(part))
		{
			return;
		}
		uint model = BinaryPrimitives.ReadUInt32LittleEndian(part.AsSpan(ModelOffset));
		uint textures = BinaryPrimitives.ReadUInt32LittleEndian(part.AsSpan(TexturesOffset));
		if (model == 0 || textures == 0)
		{
			return;
		}
		host.PushMatrix();
		host.BindTextures(textures);
		host.Translate(part.AsSpan(TranslationOffset, 12));
		host.RotateY(BinaryPrimitives.ReadInt32LittleEndian(part.AsSpan(YawOffset)));
		host.RotateX(BinaryPrimitives.ReadInt32LittleEndian(part.AsSpan(RollOffset)));
		host.DrawModel(BinaryPrimitives.ReadUInt32LittleEndian(part.AsSpan(ModelOffset)));
		host.PopMatrix();
	}
}
