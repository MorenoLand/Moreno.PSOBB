using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The 0x248-byte map object whose vtable is <c>0xB1CC80</c> (constructed by 0x00601118 on top of the shared object base
/// 0x005E959C). +0x240 is a uniform scale (1.0 at rest) and +0x244 an activation latch. In mode 10 / sub-mode 5 (bytes
/// +0xF3 and +0xF4) its vtable +0xD0 handler grows the scale toward 1.0 and its +0xD4 handler shrinks it toward 0.6;
/// the render step (0x00600F38) applies it in render pass 1. In sub-modes 4 and 6 the first activation spawns a linked
/// task instead.
/// </summary>
public static class UniformScaleObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1CC80;

	/// <summary>The bytes the factory allocates.</summary>
	public const int Size = 0x248;

	/// <summary>The offset of the mode byte.</summary>
	public const int ModeOffset = 0xF3;

	/// <summary>The offset of the sub-mode byte.</summary>
	public const int SubModeOffset = 0xF4;

	/// <summary>The offset of the uniform scale (float).</summary>
	public const int ScaleOffset = 0x240;

	/// <summary>The offset of the activation latch (1 once activated, cleared by the deactivate handler).</summary>
	public const int LatchOffset = 0x244;

	/// <summary>The raw bits of 1.0f, the resting scale.</summary>
	public const int RestingScaleBits = 0x3F800000;

	/// <summary>The mode in which the object reacts.</summary>
	public const int ScalingMode = 10;

	/// <summary>The sub-mode in which the scale animates and renders.</summary>
	public const int ScalingSubMode = 5;

	/// <summary>
	/// The 0x00600EC4 deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600EC4)]
	public static void DeletingDestroy(byte[] instance, uint address, uint flags, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, address, host);
		if ((flags & 1) != 0)
		{
			host.Free(address);
		}
	}

	/// <summary>The 0x00600EE8 destructor: restores <see cref="Vtable"/> and runs the shared base destructor (0x5E61C8).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600EE8)]
	public static void Destroy(byte[] instance, uint address, IScaleObjectHost host) => SquashScaleObject.Destroy(instance, address, Vtable, host);

	/// <summary>
	/// The 0x00600F38 render step (vtable +0xF4): in mode 10 / sub-mode 5 and render pass 1, scales the first three rows
	/// of the current transform-stack matrix by the uniform scale (0x82FA0C with a null matrix).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x244).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600F38)]
	public static void Render(byte[] instance, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (!IsScaling(instance) || MapObjectContext.RenderPass != 1)
		{
			return;
		}
		float scale = BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(ScaleOffset)));
		host.ScaleMatrixRows(0, scale, scale, scale);
	}

	/// <summary>
	/// The 0x00600F6C handler (vtable +0xD0): on the first call (latch 0) in mode 10, sub-mode 4 spawns a linked task
	/// (0x5CC64C: root, object, 1, 0x1AE) and sub-mode 6 one with (2, 0x101), each only when the interaction state
	/// (0x5E7F6C) is 0; any first call then sets the latch to 1. In mode 10 / sub-mode 5 it then steps the scale by
	/// +0.1 up to 1.0 (0x5DD728).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x248).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600F6C)]
	public static void Activate(byte[] instance, uint address, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(LatchOffset)) == 0)
		{
			if (instance[ModeOffset] == ScalingMode)
			{
				int subMode = instance[SubModeOffset];
				if (subMode == 4)
				{
					if (host.ReadInteractionState(address) == 0)
					{
						host.SpawnLinkedTask(MapObjectContext.TaskRoot, address, 1, 0x1AE);
					}
				}
				else if (subMode == 6)
				{
					if (host.ReadInteractionState(address) == 0)
					{
						host.SpawnLinkedTask(MapObjectContext.TaskRoot, address, 2, 0x101);
					}
				}
			}
			BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(LatchOffset), 1);
		}
		if (IsScaling(instance))
		{
			host.StepClamped(unchecked(address + ScaleOffset), 0.1f, 1.0f);
		}
	}

	/// <summary>
	/// The 0x0060103C handler (vtable +0xD4): clears the latch when it is exactly 1, then in mode 10 / sub-mode 5 steps
	/// the scale by -0.2 down to 0.6 (0x5DD728).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x248).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060103C)]
	public static void Deactivate(byte[] instance, uint address, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(LatchOffset)) == 1)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(LatchOffset), 0);
		}
		if (IsScaling(instance))
		{
			host.StepClamped(unchecked(address + ScaleOffset), -0.2f, 0.6f);
		}
	}

	/// <summary>
	/// The 0x00601084 factory: returns 0 for a null <paramref name="argument"/>; otherwise allocates <see cref="Size"/>
	/// bytes (0x5CABA4) and, when that succeeds, constructs the object under <see cref="MapObjectContext.TaskRoot"/>
	/// (<see cref="Construct"/>) and returns it.
	/// </summary>
	/// <param name="argument">The placement record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00601084)]
	public static uint Create(uint argument, IScaleObjectHost host) => SquashScaleObject.CreateObject(argument, Size, host, Construct);

	/// <summary>
	/// The 0x00601118 constructor: runs the shared base constructor (0x5E959C) with <paramref name="parent"/> and
	/// <paramref name="argument"/>, stores <see cref="Vtable"/>, sets the scale to 1.0 and clears the latch.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x248).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The placement record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00601118)]
	public static uint Construct(byte[] instance, uint address, uint parent, uint argument, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(address, parent, argument);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleOffset), RestingScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(LatchOffset), 0);
		return address;
	}

	private static bool IsScaling(byte[] instance) => instance[ModeOffset] == ScalingMode && instance[SubModeOffset] == ScalingSubMode;
}
