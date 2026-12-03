using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the slot-linked trigger (vtable <c>0x00B32970</c>), the linked collider holder (<c>0x00B329A0</c>) and the slot message dispatch.</summary>
public interface ISlotLinkedHost : INativeObjectHost
{
	/// <summary>0x007B4E84: unregisters an entity (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the colliders of an entity (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4AEC: the destructor of the entity base the trigger derives from (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x0068D5A8: the player object of a slot (cdecl, one argument); zero when there is none.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player object, or zero.</returns>
	uint GetPlayerSlotObject(uint slot);

	/// <summary>Calls the virtual function at <paramref name="function"/> with the object in <c>ecx</c> and one stack argument (the deleting destructor of a player object).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="argument">The stack argument.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, uint argument);

	/// <summary>0x007ADBE0: resolves a link key (cdecl, one argument).</summary>
	/// <param name="key">The key.</param>
	/// <returns>The resolved key.</returns>
	uint ResolveLinkedKey(uint key);

	/// <summary>0x00686258: finds the linked entity of a kind (cdecl, three arguments: the word, the kind and the resolved key).</summary>
	/// <param name="word">The word.</param>
	/// <param name="kind">The kind.</param>
	/// <param name="key">The resolved key.</param>
	/// <returns>The entity, or zero.</returns>
	uint FindLinkedEntity(uint word, uint kind, uint key);

	/// <summary>0x0069ADC8: prepares a linked entity (thiscall).</summary>
	/// <param name="entity">The entity.</param>
	void PrepareLinkedEntity(uint entity);

	/// <summary>0x00688EE4: releases a link (cdecl, three arguments: the word, the record at +0x1C and the value at +0x28).</summary>
	/// <param name="word">The word.</param>
	/// <param name="record">The address of the record.</param>
	/// <param name="value">The value.</param>
	void ReleaseLinkedEntity(uint word, uint record, uint value);

	/// <summary>0x007A9180: the squared distance between two position records in the horizontal plane (cdecl, two arguments; the result is the double in <c>st0</c>).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared horizontal distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007B52C4: sets collider flags (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="collider">The collider.</param>
	/// <param name="bits">The flags.</param>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears collider flags (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="collider">The collider.</param>
	/// <param name="bits">The flags.</param>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x0065A2E0: constructs the linked effect object (thiscall, six arguments, ret 0x18).</summary>
	/// <param name="effect">The new block.</param>
	/// <param name="position">The position record of the trigger.</param>
	/// <param name="first">The value at +0x60.</param>
	/// <param name="slot">The slot word at +0xAC.</param>
	/// <param name="second">The value at +0xB0.</param>
	/// <param name="third">The value at +0x88.</param>
	/// <param name="effectGlobal">The dword at <see cref="SlotLinkedFieldObjects.EffectGlobal"/>.</param>
	void ConstructLinkedEffect(uint effect, uint position, uint first, uint slot, uint second, uint third, uint effectGlobal);

	/// <summary>0x0080D274: sends a message to a remote slot (cdecl, three arguments).</summary>
	/// <param name="slot">The target slot.</param>
	/// <param name="value">The message value.</param>
	/// <param name="mode">The mode.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint SendRemoteMessage(uint slot, uint value, uint mode);

	/// <summary>0x0080D188: sends a message to the local slot (cdecl, two arguments).</summary>
	/// <param name="slot">The target slot.</param>
	/// <param name="value">The message value.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint SendLocalMessage(uint slot, uint value);
}

/// <summary>
/// The slot message dispatch, the slot-linked trigger that wakes its player slot object while the local player is inside its radius, and the linked
/// collider holder that hands its entity back when it is destroyed.
/// </summary>
public static class SlotLinkedFieldObjects
{
	/// <summary>The vtable of the trigger.</summary>
	public const uint TriggerVtable = 0x00B32970;

	/// <summary>The vtable of the collider holder.</summary>
	public const uint ColliderVtable = 0x00B329A0;

	/// <summary>The class id the step compares against the object's class at +0x8C.</summary>
	public const uint ClassGlobal = 0x009C7E58;

	/// <summary>The local player's slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The slot messages are compared with.</summary>
	public const uint AreaSlotGlobal = 0x00AAFCA0;

	/// <summary>The dword handed to the linked effect constructor.</summary>
	public const uint EffectGlobal = 0x00ACA344;

	/// <summary>The size of the linked effect.</summary>
	public const int EffectSize = 0x3C;

	/// <summary>The first of the three tuning globals the initializer at <c>0x00659F88</c> writes (1.0, 8.0 and 1.5).</summary>
	public const uint TuningGlobals = 0x00A8F838;

	/// <summary>The slot word value that means no player slot object is linked.</summary>
	public const ushort NoSlot = 0xFFFF;

	/// <summary>The offset of the slot word.</summary>
	public const uint SlotOffset = 0xAC;

	/// <summary>The offset of the trigger state.</summary>
	public const uint StateOffset = 0xB4;

	/// <summary>The offset of the trigger radius.</summary>
	public const uint RadiusOffset = 0x68;

	/// <summary>The offset of a player object's blocking flag.</summary>
	public const uint BlockedOffset = 0xDF0;

	/// <summary>The offset of the word of a linked entity that stores the kind.</summary>
	public const uint EntityKindOffset = 0x32C;

	/// <summary>The offset of the flags of a linked entity.</summary>
	public const uint EntityFlagsOffset = 0x33C;

	/// <summary>The flag a prepared linked entity gets.</summary>
	public const uint EntityPreparedFlag = 0x8000;

	/// <summary>The linked entity kind.</summary>
	public const uint LinkedKind = 6;

	private static void SetFlagWord(INativeMemory memory, uint instance, ushort bits) =>
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | bits));

	/// <summary>The 0x00659F5C slot message dispatch (cdecl, one argument): sends the record's value to the local slot when its target is the area slot and otherwise to the remote target with mode 4.</summary>
	/// <param name="message">The message record: the target at +4 and the value at +8.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The result of the send.</returns>
	[Original(0x00659F5C)]
	public static uint DispatchSlotMessage(uint message, INativeMemory memory, ISlotLinkedHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint target = memory.ReadUInt32(message + 4);
		uint value = memory.ReadUInt32(message + 8);
		if (target == memory.ReadUInt32(AreaSlotGlobal))
			return host.SendLocalMessage(target, value);
		return host.SendRemoteMessage(target, value, 4);
	}

	/// <summary>The 0x00659F88 tuning globals initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00659F88)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobals, 0x3F800000);
		memory.WriteUInt32(TuningGlobals + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobals + 8, 0x3FC00000);
	}

	/// <summary>The 0x00659FA8 deleting destructor of the trigger (thiscall, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659FA8)]
	public static void DeletingDestroyTrigger(uint instance, int flags, INativeMemory memory, ISlotLinkedHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyTrigger(address, memory, host), host);
	}

	/// <summary>
	/// The 0x00659FCC trigger destructor: unregisters the entity and releases its colliders, deletes the player slot object of the slot word at +0xAC (unless it
	/// is 0xFFFF) through its vtable and runs the entity base destructor.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659FCC)]
	public static void DestroyTrigger(uint instance, INativeMemory memory, ISlotLinkedHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, TriggerVtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		ushort slot = memory.ReadUInt16(instance + SlotOffset);
		if (slot != NoSlot)
		{
			uint player = host.GetPlayerSlotObject(slot);
			if (player != 0)
				host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player)), 1);
		}

		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x0065A064 deleting destructor of the collider holder (thiscall, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065A064)]
	public static void DeletingDestroyCollider(uint instance, int flags, INativeMemory memory, ISlotLinkedHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyCollider(address, memory, host), host);
	}

	/// <summary>
	/// The 0x0065A088 collider holder destructor: finds the linked entity of the key at +0x34 and, when there is one, marks it as kind 6 (preparing it first when the
	/// mode at +0x38 is 1) and releases the link; the shared base destructor always runs.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065A088)]
	public static void DestroyCollider(uint instance, INativeMemory memory, ISlotLinkedHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, ColliderVtable);
		uint key = host.ResolveLinkedKey(memory.ReadUInt32(instance + 0x34));
		uint entity = host.FindLinkedEntity(memory.ReadUInt16(instance + 0x30), LinkedKind, key);
		if (entity != 0)
		{
			memory.WriteUInt16(entity + EntityKindOffset, (ushort)LinkedKind);
			if (memory.ReadUInt32(instance + 0x38) == 1)
			{
				host.PrepareLinkedEntity(entity);
				memory.WriteUInt32(entity + EntityFlagsOffset, memory.ReadUInt32(entity + EntityFlagsOffset) | EntityPreparedFlag);
			}

			host.ReleaseLinkedEntity(memory.ReadUInt16(instance + 0x30), instance + 0x1C, memory.ReadUInt32(instance + 0x28));
		}

		host.DestroyBase(instance);
	}

	/// <summary>
	/// The 0x0065A154 step of the trigger: objects of the class at <see cref="ClassGlobal"/> only get bit 0 of the flag word. Otherwise, with the local player inside the
	/// squared radius at +0x68 (horizontal distance, NaN counts as outside) it sets collider flags and, from state 0, enters state 1 and creates the linked effect;
	/// outside it leaves state 1 (when the slot object exists and is not blocked) by clearing the flags, resetting the state and waking the slot object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065A154)]
	public static void StepTrigger(uint instance, INativeMemory memory, ISlotLinkedHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(ClassGlobal) == memory.ReadUInt32(instance + 0x8C))
		{
			SetFlagWord(memory, instance, 1);
			return;
		}

		uint local = host.GetPlayerSlotObject(memory.ReadUInt32(LocalSlotGlobal));
		if (local == 0)
			return;
		uint position = instance + 0x38;
		double distance = host.PlanarDistanceSquared(position, local + 0x38);
		double radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + RadiusOffset));
		if (radius * radius >= distance)
		{
			host.SetColliderFlags(instance, 0, 1);
			if (memory.ReadUInt32(instance + StateOffset) != 0)
				return;
			memory.WriteUInt32(instance + StateOffset, 1);
			uint effect = host.Allocate(EffectSize);
			if (effect != 0)
				host.ConstructLinkedEffect(effect, position, memory.ReadUInt32(instance + 0x60), memory.ReadUInt16(instance + SlotOffset),
					memory.ReadUInt32(instance + 0xB0), memory.ReadUInt32(instance + 0x88), memory.ReadUInt32(EffectGlobal));
			return;
		}

		uint slotObject = host.GetPlayerSlotObject(memory.ReadUInt16(instance + SlotOffset));
		if (slotObject == 0)
			return;
		if (memory.ReadUInt32(instance + StateOffset) != 1)
			return;
		if (memory.ReadUInt32(slotObject + BlockedOffset) != 0)
			return;
		host.ClearColliderFlags(instance, 0, 1);
		memory.WriteUInt32(instance + StateOffset, 0);
		uint woken = host.GetPlayerSlotObject(memory.ReadUInt16(instance + SlotOffset));
		if (woken != 0)
			SetFlagWord(memory, woken, 1);
	}
}
