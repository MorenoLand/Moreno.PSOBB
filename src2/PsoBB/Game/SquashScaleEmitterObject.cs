using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The 0x24C-byte map object whose vtable is <c>0xB1CB20</c> (constructed by 0x00600E44 on top of the shared object base
/// 0x005E959C). It squashes and restores its scale vector at +0x240..+0x248 like <see cref="SquashScaleObject"/> (whose
/// 0x00600C2C squash handler it shares) and its vtable +0xE0 handler (0x00600D18) attaches a 0x2C-byte task to its
/// model at +0x18C.
/// </summary>
public static class SquashScaleEmitterObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1CB20;

	/// <summary>The bytes the factory allocates.</summary>
	public const int Size = 0x24C;

	/// <summary>The offset of the model the attached task follows.</summary>
	public const int ModelOffset = 0x18C;

	/// <summary>The offset of the 16-bit value passed to the attached task.</summary>
	public const int TaskWordOffset = 0xE4;

	/// <summary>The bytes of the attached task.</summary>
	public const int TaskSize = 0x2C;

	/// <summary>The value the attached task stores at +0x20.</summary>
	public const int TaskValue = 0x5A;

	/// <summary>The vtable written over the attached task after its constructor runs.</summary>
	public const uint TaskVtable = 0x00B0F2F0;

	/// <summary>
	/// The 0x00600BB8 deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600BB8)]
	public static void DeletingDestroy(byte[] instance, uint address, uint flags, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, address, host);
		if ((flags & 1) != 0)
		{
			host.Free(address);
		}
	}

	/// <summary>The 0x00600BDC destructor: restores <see cref="Vtable"/> and runs the shared base destructor (0x5E61C8).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600BDC)]
	public static void Destroy(byte[] instance, uint address, IScaleObjectHost host) => SquashScaleObject.Destroy(instance, address, Vtable, host);

	/// <summary>
	/// The 0x00600C78 handler (vtable +0xD4): the same restore step as <see cref="SquashScaleObject.Restore"/> (X grows
	/// by 0.14 to 1.0, Y and Z step toward 1.0, sound 0x47 at the owner when X is clamped to 1.0).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x24C).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600C78)]
	public static void Restore(byte[] instance, uint address, IScaleObjectHost host) => SquashScaleObject.RestoreStep(instance, address, host);

	/// <summary>
	/// The 0x00600D18 handler (vtable +0xE0): when the model at +0x18C is set, allocates a 0x2C-byte task (0x5CABA4) and,
	/// when that succeeds, constructs it (0x5E5CAC) with the model, the word at +0xE4 and 0x5A, then stores
	/// <see cref="TaskVtable"/> at its +0. The task is not kept.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x190).</param>
	/// <param name="host">The callees.</param>
	[Original(0x00600D18)]
	public static void AttachTask(byte[] instance, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		uint model = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(ModelOffset));
		if (model == 0)
		{
			return;
		}
		uint task = host.Allocate(TaskSize);
		if (task == 0)
		{
			return;
		}
		host.ConstructAttachedTask(task, model, BinaryPrimitives.ReadUInt16LittleEndian(instance.AsSpan(TaskWordOffset)), TaskValue);
		BinaryPrimitives.WriteUInt32LittleEndian(host.Resolve(task), TaskVtable);
	}

	/// <summary>
	/// The 0x00600DB0 factory: returns 0 for a null <paramref name="argument"/>; otherwise allocates <see cref="Size"/>
	/// bytes (0x5CABA4) and, when that succeeds, constructs the object under <see cref="MapObjectContext.TaskRoot"/>
	/// (<see cref="Construct"/>) and returns it.
	/// </summary>
	/// <param name="argument">The placement record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00600DB0)]
	public static uint Create(uint argument, IScaleObjectHost host) => SquashScaleObject.CreateObject(argument, Size, host, Construct);

	/// <summary>
	/// The 0x00600E44 constructor: runs the shared base constructor (0x5E959C) with <paramref name="parent"/> and
	/// <paramref name="argument"/>, stores <see cref="Vtable"/> and sets the scale vector to (1.0, 1.0, 1.0).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x24C).</param>
	/// <param name="address">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="argument">The placement record.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00600E44)]
	public static uint Construct(byte[] instance, uint address, uint parent, uint argument, IScaleObjectHost host) =>
		SquashScaleObject.ConstructNeutral(instance, address, parent, argument, Vtable, host);
}
