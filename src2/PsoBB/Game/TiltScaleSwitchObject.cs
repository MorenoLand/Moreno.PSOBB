using PsoBB.Core;
using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The 0x250-byte map object whose vtable is <c>0xB1C420</c> (constructed by 0x00600158 on top of the shared
/// object base 0x005E959C). It keeps a scale vector at +0x240..+0x248 and an X-axis tilt angle (16-bit turn units)
/// at +0x24C; its render step (0x00600080) rotates by the tilt, scales by the vector and rotates back.
/// Vtable slots 12 and 13 switch it between a ten-times enlarged, tilted pose and its neutral pose.
/// </summary>
public static class TiltScaleSwitchObject
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1C420;

	/// <summary>The offset of the scale vector's X component (float).</summary>
	public const int ScaleXOffset = 0x240;

	/// <summary>The offset of the scale vector's Y component (float).</summary>
	public const int ScaleYOffset = 0x244;

	/// <summary>The offset of the scale vector's Z component (float).</summary>
	public const int ScaleZOffset = 0x248;

	/// <summary>The offset of the X-axis tilt angle in 16-bit turn units.</summary>
	public const int TiltOffset = 0x24C;

	/// <summary>The raw bits of 10.0f, the switched-on scale.</summary>
	public const int EnlargedScaleBits = 0x41200000;

	/// <summary>The raw bits of 1.0f, the neutral scale.</summary>
	public const int NeutralScaleBits = 0x3F800000;

	/// <summary>The switched-on tilt, 0x2AAA (one sixth of a turn).</summary>
	public const int EnlargedTilt = 0x2AAA;

	/// <summary>
	/// The 0x00600028 handler (vtable slot 12): sets the tilt to 0x2AAA and all three scale components to 10.0f.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x250).</param>
	[Original(0x00600028)]
	public static void Activate(Span<byte> instance)
	{
		BinaryPrimitives.WriteInt32LittleEndian(instance[TiltOffset..], EnlargedTilt);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleZOffset..], EnlargedScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleYOffset..], EnlargedScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleXOffset..], EnlargedScaleBits);
	}

	/// <summary>
	/// The 0x00600054 handler (vtable slot 13): clears the tilt and resets all three scale components to 1.0f,
	/// the same state the constructor 0x00600158 leaves.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x250).</param>
	[Original(0x00600054)]
	public static void Deactivate(Span<byte> instance)
	{
		BinaryPrimitives.WriteInt32LittleEndian(instance[TiltOffset..], 0);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleZOffset..], NeutralScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleYOffset..], NeutralScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleXOffset..], NeutralScaleBits);
	}

	/// <summary>The object size the factory 0x006000C4 allocates.</summary>
	public const int ObjectSize = 0x250;

	/// <summary>The state flag the constructor sets in the word at <see cref="MapObject.StateFlagsOffset"/>.</summary>
	public const uint ConstructFlags = 0x2;

	/// <summary>
	/// The 0x00600080 render hook (vtable slot 61): on render pass 1 rotates the transform stack head around X by
	/// the tilt (+0x24C), on pass 2 scales it by the scale vector at +0x240, on pass 3 rotates it back by the
	/// negated tilt; any other pass does nothing.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	[Original(0x00600080)]
	public static void Render(uint instance, INativeMemory memory, IMapObjectHost host)
	{
		switch (MapObject.RenderPass)
		{
			case 1:
				host.RotateX((int)memory.ReadUInt32(instance + TiltOffset));
				break;
			case 2:
				host.Scale(instance + ScaleXOffset);
				break;
			case 3:
				host.RotateX(unchecked(-(int)memory.ReadUInt32(instance + TiltOffset)));
				break;
		}
	}

	/// <summary>
	/// The 0x006000C4 factory (cdecl): returns zero for a zero argument or a failed 0x250-byte allocation, otherwise
	/// constructs the object with <see cref="Construct"/> under the task list at 0x00ACA36C and returns it.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The new object's address, or zero.</returns>
	[Original(0x006000C4)]
	public static uint Create(uint argument, INativeMemory memory, IMapObjectHost host) =>
		MapObject.Create(ObjectSize, argument, (instance, parent, value) => Construct(instance, parent, value, memory, host), host);

	/// <summary>
	/// The 0x00600158 constructor (thiscall, two arguments): runs the object base constructor 0x005E959C, stores
	/// <see cref="Vtable"/>, sets flag 0x2 in the state flags at +0x1DC, clears the tilt and sets the scale vector to
	/// 1.0f. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list handed to the base constructor.</param>
	/// <param name="argument">The spawn argument handed to the base constructor.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The engine services.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00600158)]
	public static uint Construct(uint instance, uint parent, uint argument, INativeMemory memory, IMapObjectHost host)
	{
		host.ConstructBase(instance, parent, argument);
		uint flags = memory.ReadUInt32(instance + MapObject.StateFlagsOffset);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + MapObject.StateFlagsOffset, flags | ConstructFlags);
		memory.WriteUInt32(instance + TiltOffset, 0);
		memory.WriteUInt32(instance + ScaleZOffset, NeutralScaleBits);
		memory.WriteUInt32(instance + ScaleYOffset, NeutralScaleBits);
		memory.WriteUInt32(instance + ScaleXOffset, NeutralScaleBits);
		return instance;
	}
}
