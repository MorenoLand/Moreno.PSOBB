using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the player bitmask range field object (vtable <c>0x00B34AA8</c>).</summary>
public interface IPlayerBitmaskRangeHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007BA33C: the set data application the constructor reaches through the static slot at <c>0x00B34ABC</c>, whose target it reads from the image (thiscall, one argument, ret 4).</summary>
	void ApplySetDataThroughSlot(uint instance, uint function, uint setData);

	/// <summary>0x0068D5A8: the player in slot <paramref name="index"/>, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint index);

	/// <summary>0x007A61A4: the scene that is currently running (cdecl).</summary>
	uint GetCurrentScene();

	/// <summary>0x0078EA50: the squared distance on the horizontal plane between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x00825FE0: sets bit <paramref name="index"/> of the player word at <c>0x00ACA908</c> (cdecl, one argument).</summary>
	void SetPlayerBit(uint index);

	/// <summary>0x00825FF4: clears bit <paramref name="index"/> of the player word at <c>0x00ACA908</c> (cdecl, one argument).</summary>
	void ClearPlayerBit(uint index);
}

/// <summary>The player bitmask range field object (vtable <c>0x00B34AA8</c>, 0xB0 bytes): its check keeps the bit of each player in the player word set while that player stands outside the radius at +0xAC.</summary>
public static class PlayerBitmaskRangeFieldObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34AA8;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xB0;

	/// <summary>The global holding the parent task the factory passes.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global whose value the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C93F4;

	/// <summary>The static vtable slot (index 5) the constructor calls with the spawn record.</summary>
	public const uint SetDataSlot = 0x00B34ABC;

	/// <summary>The global that, when 1, keeps the check from setting any bit.</summary>
	public const uint CheckSuppressedGlobal = 0x00A95624;

	/// <summary>The global holding the current area number the players are compared against.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The scene number the check runs in.</summary>
	private const uint ActiveScene = 0x0B;

	/// <summary>The 0x00667A40 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667A40)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPlayerBitmaskRangeHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00667A64 destructor: stores the vtable and runs the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667A64)]
	public static void Destroy(uint instance, INativeMemory memory, IPlayerBitmaskRangeHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x00667AB4 factory (cdecl, one argument): allocates the object and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00667AB4)]
	public static uint Create(uint spawn, INativeMemory memory, IPlayerBitmaskRangeHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>The 0x00667B30 constructor (thiscall, parent and spawn record, ret 8): runs the base constructor, stores the vtable and type word, applies the spawn record through the static slot, copies +0x68 to +0xAC and sets bit 4 of the word at +8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667B30)]
	public static void Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPlayerBitmaskRangeHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeGlobal));
		host.ApplySetDataThroughSlot(instance, memory.ReadUInt32(SetDataSlot), spawn);
		memory.WriteUInt32(instance + 0xAC, memory.ReadUInt32(instance + 0x68));
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 0x10));
	}

	/// <summary>
	/// The 0x00667BB4 check (vtable slot 1): for each of the four players, clears the player's bit unless the player exists, the scene is 0xB, the check is not suppressed,
	/// the player's area matches and the horizontal squared distance to +0x38 reaches the squared radius at +0xAC. When all of that holds, the bit is set if the word at +0x84 is non-zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00667BB4)]
	public static void CheckPlayers(uint instance, INativeMemory memory, IPlayerBitmaskRangeHost host)
	{
		for (uint index = 0; index < 4; index++)
		{
			uint player = host.GetPlayer(index);
			if (player != 0 && host.GetCurrentScene() == ActiveScene && memory.ReadUInt32(CheckSuppressedGlobal) != 1
				&& memory.ReadUInt32(player + 0x3F0) == memory.ReadUInt32(AreaGlobal))
			{
				float radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0xAC));
				float squaredRadius = (float)((double)radius * radius);
				float distance = host.PlanarDistanceSquared(player + 0x38, instance + 0x38);
				if ((double)distance >= squaredRadius)
				{
					if (memory.ReadUInt32(instance + 0x84) != 0)
						host.SetPlayerBit(index);
					continue;
				}
			}
			host.ClearPlayerBit(index);
		}
	}
}
