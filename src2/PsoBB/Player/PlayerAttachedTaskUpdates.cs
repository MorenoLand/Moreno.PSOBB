using System;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player-attached task steps (<see cref="PlayerAttachedTaskUpdates"/>).</summary>
public interface IPlayerAttachedTaskUpdatesHost : INativeObjectHost
{
	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when the slot is empty.</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x00509590: spawns the effect of kind <paramref name="kind"/> at the position record and returns it (cdecl, two arguments).</summary>
	/// <param name="position">The position record.</param>
	/// <param name="kind">The effect kind.</param>
	/// <returns>The effect or zero.</returns>
	uint SpawnEffect(uint position, uint kind);

	/// <summary>0x0050B7A4: starts effect <paramref name="effect"/> at the position record (cdecl, three arguments).</summary>
	/// <param name="position">The position record.</param>
	/// <param name="effect">The effect id.</param>
	/// <param name="flags">The third argument.</param>
	/// <returns>The effect record or zero.</returns>
	uint StartEffect(uint position, uint effect, uint flags);

	/// <summary>0x00508F14: writes a slot into an effect record's tag (thiscall, one argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="slot">The slot.</param>
	void TagEffectSlot(uint effect, uint slot);

	/// <summary>0x00807D60: whether the operation mode allows active gameplay (cdecl, no arguments).</summary>
	/// <returns>Nonzero when allowed.</returns>
	uint IsActiveGameplayMode();

	/// <summary>0x006877B0: whether the player's tag at +0x3F0 equals the current tag (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>Nonzero when equal.</returns>
	uint HasCurrentTag(uint player);

	/// <summary>0x00697268: the effect held at +0x20 while it is still alive, clearing the field otherwise (thiscall).</summary>
	/// <param name="task">The task.</param>
	/// <returns>The effect or zero.</returns>
	uint GetLiveEffect(uint task);

	/// <summary>The player's +0x10C virtual function (thiscall, two arguments, ret 8): writes attach point <paramref name="index"/> into <paramref name="point"/>.</summary>
	/// <param name="player">The player.</param>
	/// <param name="function">The function the vtable slot holds.</param>
	/// <param name="index">The attach point index.</param>
	/// <param name="point">The three position words.</param>
	void GetAttachPoint(uint player, uint function, uint index, Span<uint> point);

	/// <summary>0x00508DB8: moves the effect to the position record (thiscall, one argument, ret 4).</summary>
	/// <param name="effect">The effect.</param>
	/// <param name="position">The three position words.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint MoveEffect(uint effect, ReadOnlySpan<uint> position);

	/// <summary>Calls the task's callback at <paramref name="function"/> with the player (cdecl, one argument).</summary>
	/// <param name="function">The callback address.</param>
	/// <param name="player">The player.</param>
	void InvokeCallback(uint function, uint player);


	/// <summary>0x008173B4: nonzero while neither the task nor any parent is marked for release (thiscall).</summary>
	/// <param name="task">The task.</param>
	/// <returns>Nonzero when no release is queued.</returns>
	uint AreParentsUnqueued(uint task);

	/// <summary>0x00689B44: the player's lockout bit 0x2000000 of its effect flags (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>Nonzero when locked out.</returns>
	uint IsLockedOut(uint player);

	/// <summary>0x0082D7B0: pushes the matrix stack (no arguments).</summary>
	void PushMatrix();

	/// <summary>0x0082DBAC: disables the current render state (no arguments).</summary>
	void DisableRenderState();

	/// <summary>0x00829CC8: binds the texture list in <c>ecx</c>.</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x008316B4: translates the stack head by the vector at <paramref name="vector"/> (<c>ecx</c> = 0, <c>edx</c> = vector).</summary>
	/// <param name="vector">The vector address.</param>
	void TranslateStackHead(uint vector);

	/// <summary>0x0082D8BC: rotates the stack head about Y (<c>ecx</c> = 0, <c>edx</c> = angle).</summary>
	/// <param name="angle">The angle.</param>
	void RotateStackHeadY(uint angle);

	/// <summary>0x0082FA0C: scales the stack head (<c>ecx</c> = 0, three float words, ret 0xC).</summary>
	/// <param name="x">The X scale.</param>
	/// <param name="y">The Y scale.</param>
	/// <param name="z">The Z scale.</param>
	void ScaleStackHead(uint x, uint y, uint z);

	/// <summary>0x0082D710: applies the colour record at <paramref name="color"/> (cdecl, one argument).</summary>
	/// <param name="color">The colour record.</param>
	void ApplyColor(uint color);

	/// <summary>0x0082E1E8: draws the model (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DAB0: restores the render state (no arguments).</summary>
	void RestoreRenderState();

	/// <summary>0x0082DA80: pops the matrix stack (no arguments).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	uint PopMatrix();
}

/// <summary>
/// The steps of the small 0x24-byte tasks bound to a player slot: the spin marker (<c>0x00B39878</c>), the base (vtable <c>0x00B39888</c>), the attached-effect follower
/// (<c>0x00B398C8</c>), the delayed burst (<c>0x00B398D8</c>), the callback tasks (<c>0x00B39898</c>, <c>0x00B398A8</c>) and the
/// <c>0x00B39444</c> member update.
/// </summary>
public static class PlayerAttachedTaskUpdates
{
	/// <summary>The base vtable.</summary>
	public const uint BaseVtable = 0x00B39888;

	/// <summary>The vtable of the attached-effect follower.</summary>
	public const uint EffectFollowerVtable = 0x00B398C8;

	/// <summary>The vtable of the delayed burst.</summary>
	public const uint DelayedBurstVtable = 0x00B398D8;

	/// <summary>The vtable of the callback task.</summary>
	public const uint CallbackVtable = 0x00B39898;

	/// <summary>The vtable of the delayed callback task.</summary>
	public const uint DelayedCallbackVtable = 0x00B398A8;

	/// <summary>The parent of the follower and the callback tasks.</summary>
	public const uint FollowerParentGlobal = 0x00ACA348;

	/// <summary>The parent of the delayed burst.</summary>
	public const uint BurstParentGlobal = 0x00ACA344;

	/// <summary>The word the callback task copies to +4.</summary>
	public const uint CallbackLinkGlobal = 0x009CB9C4;

	/// <summary>The word the delayed callback task copies to +4.</summary>
	public const uint DelayedCallbackLinkGlobal = 0x009CB9C8;

	/// <summary>The size of every slot task.</summary>
	public const int TaskSize = 0x24;

	/// <summary>
	/// The <c>0x00697988</c> follower factory (cdecl): clears bit 0x8000 of the player's +0x33C and returns the player when it is set or the
	/// state word is 3 or 6; otherwise allocates and constructs a follower for the player's slot and returns it (zero when the allocation fails).
	/// </summary>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value.</returns>
	[Original(0x00697988)]
	public static uint CreateEffectFollower(uint player, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint flags = memory.ReadUInt32(player + 0x33C);
		short state = unchecked((short)memory.ReadUInt16(player + 0x32C));
		if ((flags & 0x8000) != 0 || state == 3 || state == 6)
		{
			memory.WriteUInt32(player + 0x33C, flags & 0xFFFF7FFF);
			return player;
		}
		uint task = host.Allocate(TaskSize);
		if (task == 0)
			return 0;
		return ConstructEffectFollower(task, memory.ReadUInt32(FollowerParentGlobal), memory.ReadUInt16(player + 0x1C), memory, host);
	}

	/// <summary>
	/// The <c>0x00697A50</c> follower constructor (thiscall, ret 8): runs the base constructor, stores the slot and spawns effect 0xAF at the
	/// player's +0x300, keeping it at +0x20; a missing effect marks the task for release.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task.</returns>
	[Original(0x00697A50)]
	public static uint ConstructEffectFollower(uint instance, uint parent, uint slot, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ushort word = unchecked((ushort)slot);
		ConstructBase(instance, parent, word, memory, host);
		memory.WriteUInt32(instance, EffectFollowerVtable);
		memory.WriteUInt16(instance + 0x1C, word);
		uint player = GetSlotPlayer(instance, memory, host);
		if (player == 0)
			return instance;
		uint effect = host.SpawnEffect(player + 0x300, 0xAF);
		if (effect != 0)
			memory.WriteUInt32(instance + 0x20, effect);
		else
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		return instance;
	}

	/// <summary>The <c>0x00697B00</c> base constructor (thiscall, ret 8): constructs the task under the parent, then sets slot 0xFFFF and clears +0x20; the second argument is unused.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="unused">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task.</returns>
	[Original(0x00697B00)]
	public static uint ConstructBase(uint instance, uint parent, uint unused, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		_ = unused;
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, BaseVtable);
		memory.WriteUInt16(instance + 0x1C, 0xFFFF);
		memory.WriteUInt32(instance + 0x20, 0);
		return instance;
	}

	/// <summary>The <c>0x00697B2C</c> lookup (thiscall): the player in the task's slot word at +0x1C.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The player or zero.</returns>
	[Original(0x00697B2C)]
	public static uint GetSlotPlayer(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.GetPlayer(memory.ReadUInt16(instance + 0x1C));
	}

	/// <summary>
	/// The <c>0x00697B38</c> follower update (thiscall): while the player carries bit 0x8000 of +0x328, gameplay is active and the tag matches,
	/// moves the live effect to attach point 1 raised by 10; otherwise marks the task for release.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: the move result, zero without a live effect, or the release word with 0xFFFF0000.</returns>
	[Original(0x00697B38)]
	public static uint UpdateEffectFollower(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = GetSlotPlayer(instance, memory, host);
		if (player != 0 && (memory.ReadUInt32(player + 0x328) & 0x8000) != 0 && host.IsActiveGameplayMode() != 0 && host.HasCurrentTag(player) != 0)
		{
			uint effect = host.GetLiveEffect(instance);
			if (effect == 0)
				return 0;
			Span<uint> point = stackalloc uint[3];
			host.GetAttachPoint(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0x10C), 1, point);
			float raised = (float)((double)BitConverter.UInt32BitsToSingle(0x41200000) + BitConverter.UInt32BitsToSingle(point[1]));
			point[1] = BitConverter.SingleToUInt32Bits(raised);
			return host.MoveEffect(effect, point);
		}
		return MarkForRelease(instance, memory);
	}

	/// <summary>
	/// The <c>0x00697BC0</c> delayed burst update (thiscall): counts +0x20 down and returns it while it stays non-negative; then starts effect
	/// 0x20 at the player, tags it with the slot and marks the task for release.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: the counter, or the release word with 0xFFFF0000.</returns>
	[Original(0x00697BC0)]
	public static uint UpdateDelayedBurst(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int counter = unchecked((int)memory.ReadUInt32(instance + 0x20) - 1);
		memory.WriteUInt32(instance + 0x20, unchecked((uint)counter));
		if (counter >= 0)
			return unchecked((uint)counter);
		StartSlotEffect(instance, 0x20, memory, host);
		return MarkForRelease(instance, memory);
	}

	/// <summary>The <c>0x00697C14</c> delayed burst factory (cdecl): allocates and constructs a burst for the slot; zero when the allocation fails.</summary>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task or zero.</returns>
	[Original(0x00697C14)]
	public static uint CreateDelayedBurst(uint slot, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint task = host.Allocate(TaskSize);
		if (task == 0)
			return 0;
		return ConstructDelayedBurst(task, memory.ReadUInt32(BurstParentGlobal), slot & 0xFFFF, memory, host);
	}

	/// <summary>
	/// The <c>0x00697C88</c> delayed burst constructor (thiscall, ret 8): constructs the task, stores the slot and a countdown of 10, then starts
	/// effect 0x23 at the player and tags it with the slot.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task.</returns>
	[Original(0x00697C88)]
	public static uint ConstructDelayedBurst(uint instance, uint parent, uint slot, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ushort word = unchecked((ushort)slot);
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, DelayedBurstVtable);
		memory.WriteUInt16(instance + 0x1C, word);
		memory.WriteUInt32(instance + 0x20, 10);
		StartSlotEffect(instance, 0x23, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x00697D28</c> update of the <c>0x00B39444</c> member (thiscall): once the player exists with a zero +0xDF0, calls the callback at
	/// +0x20 (when set) with the player and marks the task for release.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: zero without a player, the player while +0xDF0 is set, else the release word with 0xFFFF0000.</returns>
	[Original(0x00697D28)]
	public static uint UpdateGatedCallback(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0x1C));
		if (player == 0)
			return 0;
		if (memory.ReadUInt32(player + 0xDF0) != 0)
			return player;
		return CallBackAndRelease(instance, player, memory, host);
	}

	/// <summary>The <c>0x00697D60</c> callback task factory (cdecl): allocates and constructs a callback task; zero when the allocation fails.</summary>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="callback">The callback address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task or zero.</returns>
	[Original(0x00697D60)]
	public static uint CreateCallbackTask(uint slot, uint callback, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint task = host.Allocate(TaskSize);
		if (task == 0)
			return 0;
		ConstructCallbackTask(task, slot & 0xFFFF, callback, memory, host);
		return task;
	}

	/// <summary>The <c>0x00697DD8</c> callback task constructor (thiscall, ret 8): constructs the task under the follower parent and stores the link word, the slot and the callback.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="callback">The callback address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task.</returns>
	[Original(0x00697DD8)]
	public static uint ConstructCallbackTask(uint instance, uint slot, uint callback, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, memory.ReadUInt32(FollowerParentGlobal));
		memory.WriteUInt32(instance, CallbackVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(CallbackLinkGlobal));
		memory.WriteUInt16(instance + 0x1C, unchecked((ushort)slot));
		memory.WriteUInt32(instance + 0x20, callback);
		return instance;
	}

	/// <summary>The <c>0x00697E10</c> callback task update (thiscall): once the player exists, calls the callback (when set) with it and marks the task for release.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: zero without a player, else the release word with 0xFFFF0000.</returns>
	[Original(0x00697E10)]
	public static uint UpdateCallbackTask(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0x1C));
		if (player == 0)
			return 0;
		return CallBackAndRelease(instance, player, memory, host);
	}

	/// <summary>The <c>0x00697E3C</c> delayed callback factory (cdecl): allocates and constructs a delayed callback task; zero when the allocation fails.</summary>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="delay">The delay argument (its low word is sign-extended).</param>
	/// <param name="callback">The callback address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task or zero.</returns>
	[Original(0x00697E3C)]
	public static uint CreateDelayedCallbackTask(uint slot, uint delay, uint callback, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint task = host.Allocate(TaskSize);
		if (task == 0)
			return 0;
		ConstructDelayedCallbackTask(task, slot & 0xFFFF, unchecked((uint)(short)delay), callback, memory, host);
		return task;
	}

	/// <summary>The <c>0x00697EB8</c> delayed callback constructor (thiscall, ret 0xC): constructs the task under the follower parent and stores the link word, the slot, the delay word and the callback.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="slot">The slot argument (its low word is used).</param>
	/// <param name="delay">The delay argument (its low word is used).</param>
	/// <param name="callback">The callback address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The task.</returns>
	[Original(0x00697EB8)]
	public static uint ConstructDelayedCallbackTask(uint instance, uint slot, uint delay, uint callback, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, memory.ReadUInt32(FollowerParentGlobal));
		memory.WriteUInt32(instance, DelayedCallbackVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DelayedCallbackLinkGlobal));
		memory.WriteUInt16(instance + 0x1C, unchecked((ushort)slot));
		memory.WriteUInt16(instance + 0x1E, unchecked((ushort)delay));
		memory.WriteUInt32(instance + 0x20, callback);
		return instance;
	}

	/// <summary>
	/// The <c>0x00697EF8</c> delayed callback update (thiscall): without a player marks the task for release; otherwise counts the +0x1E word
	/// down and, once it is negative, calls the callback (when set) with the player and marks the task for release.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: the player while counting, else the release word with 0xFFFF0000.</returns>
	[Original(0x00697EF8)]
	public static uint UpdateDelayedCallbackTask(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0x1C));
		if (player == 0)
			return MarkForRelease(instance, memory);
		short delay = unchecked((short)(memory.ReadUInt16(instance + 0x1E) - 1));
		memory.WriteUInt16(instance + 0x1E, unchecked((ushort)delay));
		if (delay >= 0)
			return player;
		return CallBackAndRelease(instance, player, memory, host);
	}

	private static void StartSlotEffect(uint instance, uint effectId, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0x1C));
		if (player == 0)
			return;
		uint effect = host.StartEffect(player + 0x300, effectId, 0x10);
		if (effect != 0)
			host.TagEffectSlot(effect, memory.ReadUInt16(instance + 0x1C));
	}

	private static uint CallBackAndRelease(uint instance, uint player, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		uint callback = memory.ReadUInt32(instance + 0x20);
		if (callback != 0)
			host.InvokeCallback(callback, player);
		return MarkForRelease(instance, memory);
	}

	private static uint MarkForRelease(uint instance, INativeMemory memory)
	{
		uint word = memory.ReadUInt16(instance + 8) | 0xFFFF0001u;
		memory.WriteUInt16(instance + 8, unchecked((ushort)word));
		return word;
	}

	/// <summary>The vtable of the spin marker.</summary>
	public const uint MarkerVtable = 0x00B39878;

	/// <summary>The render flags word.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The four render colour words.</summary>
	public const uint RenderColorGlobal = 0x00AF0370;

	/// <summary>The four saved colour words, followed by the saved flags word.</summary>
	public const uint SavedColorGlobal = 0x00AAB508;

	/// <summary>The saved render flags word.</summary>
	public const uint SavedFlagsGlobal = 0x00AAB518;

	/// <summary>The pointer to the view whose +0x194 holds the yaw.</summary>
	public const uint ViewGlobal = 0x00A48A54;

	/// <summary>The marker model.</summary>
	public const uint ModelGlobal = 0x00AAB330;

	/// <summary>The texture list bound for the draw.</summary>
	public const uint TextureList = 0x009B97A8;

	/// <summary>The thirteen 16-byte colours indexed by the level.</summary>
	public const uint LevelColorTable = 0x0093C900;

	/// <summary>The <c>0x006976A8</c> level read (thiscall): the byte at +0x1C, cleared to zero (and zero returned) once it reaches 13.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The level or zero.</returns>
	[Original(0x006976A8)]
	public static uint GetLevel(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint level = memory.ReadByte(instance + 0x1C);
		if ((int)level < 13)
			return level;
		memory.WriteByte(instance + 0x1C, 0);
		return 0;
	}

	/// <summary>
	/// The <c>0x0069755C</c> draw (thiscall): for a live, not locked-out player with a nonzero level, draws the marker model at the player's
	/// +0x920 turned by the view yaw plus +0x20, scaled by 1.3 and tinted by the level colour, saving and restoring the render colour and flags.
	/// </summary>
	/// <param name="instance">The task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: zero on the first three exits, the lockout result, or the matrix pop's result.</returns>
	[Original(0x0069755C)]
	public static uint Draw(uint instance, INativeMemory memory, IPlayerAttachedTaskUpdatesHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0x1E));
		if (player == 0 || host.AreParentsUnqueued(player) == 0 || GetLevel(instance, memory) == 0)
			return 0;
		uint locked = host.IsLockedOut(player);
		if (locked != 0)
			return locked;
		host.PushMatrix();
		host.DisableRenderState();
		memory.WriteUInt32(SavedFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal));
		for (uint i = 0; i < 16; i += 4)
			memory.WriteUInt32(SavedColorGlobal + i, memory.ReadUInt32(RenderColorGlobal + i));
		host.BindTextures(TextureList);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) | 0x11);
		host.TranslateStackHead(player + 0x920);
		host.RotateStackHeadY(memory.ReadUInt32(memory.ReadUInt32(ViewGlobal) + 0x194) + memory.ReadUInt32(instance + 0x20));
		host.ScaleStackHead(0x3FA66666, 0x3FA66666, 0x3FA66666);
		host.ApplyColor(LevelColorTable + 16 * GetLevel(instance, memory));
		host.DrawModel(memory.ReadUInt32(ModelGlobal));
		for (uint i = 0; i < 16; i += 4)
			memory.WriteUInt32(RenderColorGlobal + i, memory.ReadUInt32(SavedColorGlobal + i));
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedFlagsGlobal));
		host.RestoreRenderState();
		return host.PopMatrix();
	}
}
