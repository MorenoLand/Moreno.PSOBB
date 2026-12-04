using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the small player-slot tasks (<see cref="PlayerAttachedTasks"/>).</summary>
public interface IPlayerAttachedTasksHost : INativeObjectHost
{
	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	uint FindPlayer(uint slot);
}

/// <summary>
/// The 0x24-byte tasks that act on a player slot (word +0x1C or +0x1E): the spinning marker (vtable <c>0x00B39878</c>), the linked-effect task holding an
/// effect handle at +0x20 (<c>0x00B39888</c>) and its follower (<c>0x00B398C8</c>), the callback tasks (<c>0x00B39898</c>, <c>0x00B398A8</c>), the condition
/// task (<c>0x00B398B8</c>) and the countdown notify task (<c>0x00B398D8</c>): their destructors, the marker factory and spin step and the handle lookup.
/// </summary>
public static class PlayerAttachedTasks
{
	/// <summary>The vtable of the spinning marker.</summary>
	public const uint SpinMarkerVtable = 0x00B39878;

	/// <summary>The vtable of the linked-effect task.</summary>
	public const uint LinkedEffectVtable = 0x00B39888;

	/// <summary>The vtable of the one-shot callback task.</summary>
	public const uint CallbackVtable = 0x00B39898;

	/// <summary>The vtable of the delayed callback task.</summary>
	public const uint DelayedCallbackVtable = 0x00B398A8;

	/// <summary>The vtable of the condition task.</summary>
	public const uint ConditionVtable = 0x00B398B8;

	/// <summary>The vtable of the linked-effect follower.</summary>
	public const uint LinkedFollowerVtable = 0x00B398C8;

	/// <summary>The vtable of the countdown notify task.</summary>
	public const uint CountdownNotifyVtable = 0x00B398D8;

	/// <summary>The global holding the tag a live effect carries at +4.</summary>
	public const uint EffectTagGlobal = 0x009BA90C;

	/// <summary>The 0x006970FC spinning marker deleting destructor (thiscall, flags, ret 4): stores the vtable, runs the base destructor and frees on bit 0.</summary>
	[Original(0x006970FC)]
	public static void DeleteSpinMarker(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		DeletePlain(instance, flags, SpinMarkerVtable, memory, host);

	/// <summary>The 0x00697160 linked-effect deleting destructor (thiscall, flags, ret 4): runs <see cref="DestroyLinkedEffect"/> and frees on bit 0.</summary>
	[Original(0x00697160)]
	public static void DeleteLinkedEffect(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyLinkedEffect(value, memory, host), host);

	/// <summary>The 0x00697184 linked-effect follower deleting destructor (thiscall, flags, ret 4): runs <see cref="DestroyLinkedFollower"/> and frees on bit 0.</summary>
	[Original(0x00697184)]
	public static void DeleteLinkedFollower(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyLinkedFollower(value, memory, host), host);

	/// <summary>The 0x006971A8 linked-effect follower destructor: stores its vtable, then runs <see cref="DestroyLinkedEffect"/>.</summary>
	[Original(0x006971A8)]
	public static void DestroyLinkedFollower(uint instance, INativeMemory memory, IPlayerAttachedTasksHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance, LinkedFollowerVtable);
		DestroyLinkedEffect(instance, memory, host);
	}

	/// <summary>The 0x006971F8 linked-effect destructor: stores its vtable, marks the live linked effect for release (word +8 |= 1) and runs the base destructor.</summary>
	[Original(0x006971F8)]
	public static void DestroyLinkedEffect(uint instance, INativeMemory memory, IPlayerAttachedTasksHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, LinkedEffectVtable);
		uint effect = GetLinkedEffect(instance, memory);
		if (effect != 0)
			memory.WriteUInt16(effect + 8, (ushort)(memory.ReadUInt16(effect + 8) | 1));
		host.DestroyBase(instance);
	}

	/// <summary>The 0x00697268 handle lookup (thiscall): the effect at +0x20 when its tag at +4 is the live tag; a stale handle is cleared and zero returned.</summary>
	[Original(0x00697268)]
	public static uint GetLinkedEffect(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint effect = memory.ReadUInt32(instance + 0x20);
		if (effect != 0 && memory.ReadUInt32(effect + 4) != memory.ReadUInt32(EffectTagGlobal))
		{
			memory.WriteUInt32(instance + 0x20, 0);
			effect = 0;
		}

		return effect;
	}

	/// <summary>The 0x00697288 countdown notify deleting destructor (thiscall, flags, ret 4): runs <see cref="DestroyCountdownNotify"/> and frees on bit 0.</summary>
	[Original(0x00697288)]
	public static void DeleteCountdownNotify(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => DestroyCountdownNotify(value, memory, host), host);

	/// <summary>The 0x006972AC countdown notify destructor: stores its vtable and runs the base destructor.</summary>
	[Original(0x006972AC)]
	public static void DestroyCountdownNotify(uint instance, INativeMemory memory, IPlayerAttachedTasksHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Destroy(instance, CountdownNotifyVtable, memory, host);
	}

	/// <summary>The 0x006972FC one-shot callback deleting destructor (thiscall, flags, ret 4): stores the vtable, runs the base destructor and frees on bit 0.</summary>
	[Original(0x006972FC)]
	public static void DeleteCallback(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		DeletePlain(instance, flags, CallbackVtable, memory, host);

	/// <summary>The 0x00697360 delayed callback deleting destructor (thiscall, flags, ret 4): stores the vtable, runs the base destructor and frees on bit 0.</summary>
	[Original(0x00697360)]
	public static void DeleteDelayedCallback(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		DeletePlain(instance, flags, DelayedCallbackVtable, memory, host);

	/// <summary>The 0x006973C4 condition task deleting destructor (thiscall, flags, ret 4): stores the vtable, runs the base destructor and frees on bit 0.</summary>
	[Original(0x006973C4)]
	public static void DeleteCondition(uint instance, uint flags, INativeMemory memory, IPlayerAttachedTasksHost host) =>
		DeletePlain(instance, flags, ConditionVtable, memory, host);

	/// <summary>
	/// The 0x0069748C spinning marker factory (cdecl, slot word, kind byte): when slot <paramref name="slot"/> holds a player it allocates the 0x24-byte marker
	/// under that player and sets the kind at +0x1C, the slot at +0x1E and the angle at +0x20 to zero.
	/// </summary>
	/// <returns>The marker, or zero when the slot is empty or the allocation fails.</returns>
	[Original(0x0069748C)]
	public static uint CreateSpinMarker(uint slot, uint kind, INativeMemory memory, IPlayerAttachedTasksHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.FindPlayer(slot & 0xFFFF);
		if (player == 0)
			return 0;
		uint instance = host.Allocate(0x24);
		if (instance == 0)
			return 0;
		host.ConstructBase(instance, player);
		memory.WriteByte(instance + 0x1C, (byte)kind);
		memory.WriteByte(instance + 0x1D, 0);
		memory.WriteUInt32(instance, SpinMarkerVtable);
		memory.WriteUInt16(instance + 0x1E, (ushort)slot);
		memory.WriteUInt32(instance + 0x20, 0);
		return instance;
	}

	/// <summary>The 0x00697550 spinning marker step (thiscall): advances the angle at +0x20 by 0x800.</summary>
	/// <returns>The new angle.</returns>
	[Original(0x00697550)]
	public static uint SpinMarker(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint angle = memory.ReadUInt32(instance + 0x20) + 0x800;
		memory.WriteUInt32(instance + 0x20, angle);
		return angle;
	}

	private static void DeletePlain(uint instance, uint flags, uint vtable, INativeMemory memory, IPlayerAttachedTasksHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => NativeObjects.Destroy(value, vtable, memory, host), host);
	}
}
