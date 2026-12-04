using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The Estlla blast object (vtable <c>0x00B38418</c>): its tuning globals, the resource loader and release, the deleting destructor and the per-frame step with the aura at tick 0x32, the reset at 0x64 and the end flash at 0x5A.
/// </summary>
public static class EstllaBlastObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B38418;

	/// <summary>The address of the vtable slot 13 the destructor calls directly.</summary>
	public const uint DestroySlotAddress = 0x00B3844C;

	/// <summary>The global holding the blast archive.</summary>
	public const uint ArchiveGlobal = 0x00A9049C;

	/// <summary>The loader record of the blast archive.</summary>
	public const uint LoaderRecord = 0x009CB684;

	/// <summary>The block 0x006800F0 hands to the block routine.</summary>
	public const uint Block = 0x009CB600;

	/// <summary>The four-dword cell group cleared by the loader.</summary>
	public const uint ClearedCells = 0x00A904A0;

	/// <summary>The overlay table the loader resets (0x24 bytes for each of four rows).</summary>
	public const uint OverlayTable = 0x00A90400;

	/// <summary>The global holding the resource object released by <see cref="ReleaseResource"/>.</summary>
	public const uint ResourceGlobal = 0x00A904CC;

	/// <summary>The first tuning global (float 1.0).</summary>
	public const uint TuningFirst = 0x00A90490;

	/// <summary>The second tuning global (float 8.0).</summary>
	public const uint TuningSecond = 0x00A90494;

	/// <summary>The third tuning global (float 1.5).</summary>
	public const uint TuningThird = 0x00A90498;

	/// <summary>The 0x006800D0 tuning initializer: stores 1.0, 8.0 and 1.5 in the three tuning globals.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006800D0)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningFirst, 0x3F800000);
		memory.WriteUInt32(TuningSecond, 0x41000000);
		memory.WriteUInt32(TuningThird, 0x3FC00000);
	}

	/// <summary>
	/// The 0x006800F0 loader: allocates the 0x440-byte archive, loads it from the loader record, stores it in the archive global, runs the block routine, clears the four cells and resets the four rows of the overlay table
	/// to ids of -1, words of 0xFFFF and state 0.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006800F0)]
	public static void LoadResources(INativeMemory memory, IEstllaBlastHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadArchive(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		host.RunBlockRoutine(Block, 0x50);
		for (uint cell = 0; cell < 4; cell++)
			memory.WriteUInt32(ClearedCells + 4 * cell, 0);
		for (uint row = 0; row < 4; row++)
		{
			uint address = OverlayTable + row * 0x24;
			for (uint index = 0; index < 4; index++)
			{
				memory.WriteUInt32(address + 4 * index, 0xFFFFFFFF);
				memory.WriteUInt32(address + 0x10 + 4 * index, 0xFFFF);
			}

			memory.WriteUInt32(address + 0x20, 0);
		}
	}

	/// <summary>The 0x00680214 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00680214)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IEstllaBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00680238 destructor: stores the vtable, calls the function in vtable slot 13 directly, then runs the blast base teardown and releases the blast resources.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00680238)]
	public static void Destroy(uint instance, INativeMemory memory, IEstllaBlastHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.RunVtableSlot(memory.ReadUInt32(DestroySlotAddress), instance);
		host.DestroyBlastBase(instance);
		host.ReleaseBlastResources(instance);
	}

	/// <summary>The 0x006802A0 release: deletes the resource object in its global (freeing it) when there is one and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006802A0)]
	public static void ReleaseResource(INativeMemory memory, IEstllaBlastHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint resource = memory.ReadUInt32(ResourceGlobal);
		if (resource != 0)
			host.DeleteResourceObject(resource, 1);
		memory.WriteUInt32(ResourceGlobal, 0);
	}

	/// <summary>
	/// The 0x006805EC step (thiscall): advances the tick at +0x1A0. At tick 0x32 it spawns the aura once (+0x19C), at 0x64 it restarts the emitters when the mode word at +0xB8 is 1. It then updates the blast, advances the
	/// byte at +0x14C, runs the end flash at tick 90, fades the float at +0x180 after tick 105 and plays the sound while +0x19C is set. When the entity of +0x17C does not exist, the aura position is read
	/// from uninitialized stack in the original; the port passes zeros.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006805EC)]
	public static void Step(uint instance, INativeMemory memory, IEstllaBlastHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint tick = unchecked(memory.ReadUInt32(instance + 0x1A0) + 1);
		memory.WriteUInt32(instance + 0x1A0, tick);
		if (tick == 0x32 && memory.ReadUInt32(instance + 0x19C) == 0)
		{
			ushort id = memory.ReadUInt16(instance + 0x17C);
			memory.WriteUInt32(instance + 0x19C, 1);
			uint entity = host.FindEntity(id);
			Span<uint> position = stackalloc uint[3];
			if (entity != 0)
			{
				position[0] = memory.ReadUInt32(entity + 0x38);
				position[1] = BitConverter.SingleToUInt32Bits((float)(30.0 + (double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(entity + 0x3C))));
				position[2] = memory.ReadUInt32(entity + 0x40);
			}

			uint aura = host.Allocate(0xD0);
			if (aura != 0)
				host.ConstructBlastAura(aura, instance, 1, position, 0x78);
			tick = memory.ReadUInt32(instance + 0x1A0);
		}

		if (tick == 0x64 && unchecked((short)memory.ReadUInt16(instance + 0xB8)) == 1)
		{
			host.ApplyBlastMode(instance, 0);
			memory.WriteUInt32(instance + 0x1A0, 0);
			memory.WriteUInt16(instance + 0xB8, 0);
			host.StartBlastEmitters(instance, 1);
		}

		memory.WriteUInt16(instance + 0x190, memory.ReadUInt16(instance + 0xB8));
		host.UpdateBlastMotion(instance);
		host.UpdateBlastEntity(instance);
		host.UpdateBlastLights(instance);
		int counter = unchecked((int)memory.ReadUInt32(instance + 0x1A0));
		memory.WriteUInt16(instance + 0x14C, unchecked((byte)(memory.ReadUInt16(instance + 0x14C) + 0xF)));
		if ((double)counter == 90.0)
		{
			host.RunBlastEndFlash(instance);
			counter = unchecked((int)memory.ReadUInt32(instance + 0x1A0));
		}

		if ((double)counter > 105.0)
		{
			double fade = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x180));
			if (fade > -1.0)
				memory.WriteUInt32(instance + 0x180, BitConverter.SingleToUInt32Bits((float)(fade + (double)-0.15f)));
		}

		if (memory.ReadUInt32(instance + 0x19C) != 0)
			host.PlaySoundForSource(0xB6, instance);
	}
}
