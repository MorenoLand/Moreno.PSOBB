using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The 0x24C-byte map object whose vtable is <c>0xB1C9A0</c> (constructed by 0x00600B58 on top of the shared object base
/// 0x005E959C). It keeps a scale vector at +0x240..+0x248 that its render step (0x00600A8C) applies in render passes 2
/// and 4. Its vtable +0xD0 handler squashes the vector toward (0.3, 1.2, 0.3) and its +0xD4 handler grows it back to
/// (1.0, 1.0, 1.0), playing sound 0x47 at the owner's position when the X component reaches 1.0.
/// </summary>
public static class SquashScaleObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1C9A0;

	/// <summary>The bytes the factory allocates.</summary>
	public const int Size = 0x24C;

	/// <summary>The offset of the scale vector's X component (float).</summary>
	public const int ScaleXOffset = 0x240;

	/// <summary>The offset of the scale vector's Y component (float).</summary>
	public const int ScaleYOffset = 0x244;

	/// <summary>The offset of the scale vector's Z component (float).</summary>
	public const int ScaleZOffset = 0x248;

	/// <summary>The offset of the owner pointer; the sound plays at the owner's +0x38.</summary>
	public const int OwnerOffset = 0xF8;

	/// <summary>The raw bits of 1.0f, the neutral scale.</summary>
	public const int NeutralScaleBits = 0x3F800000;

	/// <summary>The sound played when the X component is back at 1.0.</summary>
	public const int RestoredSound = 0x47;

	/// <summary>The X and Z step of the squash and restore handlers (0.14f).</summary>
	public const float SideStep = 0.14f;

	/// <summary>The raw bits of the Y step of the squash and restore handlers (0x3D23D70D, about 0.04, three ulps above 0.04f).</summary>
	public const int HeightStepBits = 0x3D23D70D;

	/// <summary>The X and Z limit of the squash handler (0.3f).</summary>
	public const float SquashedSide = 0.3f;

	/// <summary>The Y limit of the squash handler (1.2f).</summary>
	public const float SquashedHeight = 1.2f;

	/// <summary>
	/// The 0x00600988 deleting destructor: restores <see cref="Vtable"/>, runs the shared base destructor (0x5E61C8) and
	/// frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600988)]
	public static void DeletingDestroy(byte[] instance, uint address, uint flags, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, address, Vtable, host);
		if ((flags & 1) != 0)
		{
			host.Free(address);
		}
	}

	/// <summary>
	/// The 0x006009EC handler (vtable +0xD4): grows the X component by 0.14 while it is below 1.0, clamping it to 1.0
	/// (an unordered NaN also clamps); steps Y by -<see cref="HeightStepBits"/> (about 0.04) and Z by +0.14 toward 1.0 (0x5DD728); then, when X was clamped
	/// to 1.0 this time, plays sound 0x47 at the owner's position (owner at +0xF8, plus 0x38).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x24C).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006009EC)]
	public static void Restore(byte[] instance, uint address, IScaleObjectHost host) => RestoreStep(instance, address, host);

	/// <summary>
	/// The 0x00600A8C render step (vtable +0xF4): scales the current transform-stack matrix by the vector at +0x240
	/// (0x831290) in render pass 2, and again in render pass 4 (the pass is read again after the first scale).
	/// </summary>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600A8C)]
	public static void Render(uint address, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (MapObjectContext.RenderPass == 2)
		{
			host.ScaleCurrentMatrix(unchecked(address + ScaleXOffset));
		}
		if (MapObjectContext.RenderPass == 4)
		{
			host.ScaleCurrentMatrix(unchecked(address + ScaleXOffset));
		}
	}

	/// <summary>
	/// The 0x00600AC4 factory: returns 0 for a null <paramref name="argument"/>; otherwise allocates
	/// <see cref="Size"/> bytes (0x5CABA4) and, when that succeeds, constructs the object under
	/// <see cref="MapObjectContext.TaskRoot"/> (<see cref="Construct"/>) and returns it.
	/// </summary>
	/// <param name="argument">The placement record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00600AC4)]
	public static uint Create(uint argument, IScaleObjectHost host) => CreateObject(argument, Size, host, Construct);

	/// <summary>
	/// The 0x00600B58 constructor: runs the shared base constructor (0x5E959C) with <paramref name="parent"/> and
	/// <paramref name="argument"/>, stores <see cref="Vtable"/> and sets the scale vector to (1.0, 1.0, 1.0).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x24C).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The placement record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00600B58)]
	public static uint Construct(byte[] instance, uint address, uint parent, uint argument, IScaleObjectHost host) =>
		ConstructNeutral(instance, address, parent, argument, Vtable, host);

	/// <summary>
	/// The 0x00600C2C handler (vtable +0xD0, shared with <see cref="SquashScaleEmitterObject"/> and the 0xB1BD40 object):
	/// steps X by -0.14 down to 0.3, Y by +0.04 up to 1.2 and Z by -0.14 down to 0.3 (0x5DD728).
	/// </summary>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600C2C)]
	public static void Squash(uint address, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.StepClamped(unchecked(address + ScaleXOffset), -SideStep, SquashedSide);
		host.StepClamped(unchecked(address + ScaleYOffset), BitConverter.Int32BitsToSingle(HeightStepBits), SquashedHeight);
		host.StepClamped(unchecked(address + ScaleZOffset), -SideStep, SquashedSide);
	}

	/// <summary>The restore step shared by 0x006009EC and 0x00600C78 (which reads the same 1.0 and 0.14 constants from another copy).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	internal static void RestoreStep(byte[] instance, uint address, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		bool restored = false;
		float current = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(ScaleXOffset)));
		if (!(current >= 1.0f))
		{
			// The x87 sum keeps extended precision for the comparison; the float sum fits in a double exactly near 1.0.
			double sum = (double)current + SideStep;
			if (1.0 > sum)
			{
				BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleXOffset), BitConverter.SingleToInt32Bits((float)sum));
			}
			else
			{
				BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleXOffset), NeutralScaleBits);
				restored = true;
			}
		}
		host.StepClamped(unchecked(address + ScaleYOffset), -BitConverter.Int32BitsToSingle(HeightStepBits), 1.0f);
		host.StepClamped(unchecked(address + ScaleZOffset), SideStep, 1.0f);
		if (restored)
		{
			uint owner = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(OwnerOffset));
			host.PlaySound(RestoredSound, unchecked(owner + 0x38), 0, 0);
		}
	}

	/// <summary>The destructor shape: stores <paramref name="vtable"/>, then runs the shared base destructor (0x5E61C8).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	internal static void Destroy(byte[] instance, uint address, uint vtable, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		host.DestroyBase(address);
	}

	/// <summary>The constructor shape: the shared base constructor, <paramref name="vtable"/>, then a (1.0, 1.0, 1.0) scale.</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The placement record.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	internal static uint ConstructNeutral(byte[] instance, uint address, uint parent, uint argument, uint vtable, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(address, parent, argument);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleZOffset), NeutralScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleYOffset), NeutralScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleXOffset), NeutralScaleBits);
		return address;
	}

	/// <summary>The factory shape: null argument or failed allocation gives 0, otherwise the constructed object.</summary>
	/// <param name="argument">The placement record.</param>
	/// <param name="size">The bytes to allocate.</param>
	/// <param name="host">The callees.</param>
	/// <param name="construct">The class constructor.</param>
	/// <returns>The new object's address, or 0.</returns>
	internal static uint CreateObject(uint argument, int size, IScaleObjectHost host, Func<byte[], uint, uint, uint, IScaleObjectHost, uint> construct)
	{
		ArgumentNullException.ThrowIfNull(host);
		ArgumentNullException.ThrowIfNull(construct);
		if (argument == 0)
		{
			return 0;
		}
		uint instance = host.Allocate(size);
		if (instance == 0)
		{
			return 0;
		}
		return construct(host.Resolve(instance), instance, MapObjectContext.TaskRoot, argument, host);
	}
}
