using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the hazard pulse zone (vtable <c>0x00B37900</c>), the hazard motion prop (<c>0x00B37B00</c>) and the hazard falling mine (<c>0x00B37C00</c>).</summary>
public interface IHazardPulseHost : INativeObjectHost
{
	/// <summary>0x007B4E84: removes the object from the field entity registry (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x00770660: the actor base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyActorBase(uint instance);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyMotionObjectBase(uint instance);

	/// <summary>0x00770748: the actor base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent.</param>
	void ConstructActorBase(uint instance, uint parent);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent.</param>
	void ConstructMotionObjectBase(uint instance, uint parent);

	/// <summary>The spawn record loader the constructors call through the object's vtable (slot 5, thiscall, one argument, ret 4); the target is the slot's content.</summary>
	/// <param name="function">The target address.</param>
	/// <param name="instance">The object's address.</param>
	/// <param name="spawn">The spawn record.</param>
	void ApplySpawnRecord(uint function, uint instance, uint spawn);

	/// <summary>0x007B9A88: initializes the collider set from a template in the image (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="template">The template's address.</param>
	/// <param name="flag">The second argument.</param>
	void InitializeColliders(uint instance, uint template, uint flag);

	/// <summary>0x007B52C4: sets bits in the flags of a collider (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void SetColliderFlagBits(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears bits in the flags of a collider (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void ClearColliderFlagBits(uint instance, uint collider, uint bits);

	/// <summary>0x007B4F54: inserts the object into the field entity registry (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x007B5038: applies a two-word table record to the object (thiscall, one pointer argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The record: the first word in the low half, the second in the high half.</param>
	void ApplyTableRecord(uint instance, uint record);

	/// <summary>0x007AA4C8: sets up the object's motion rig (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="mode">The argument.</param>
	void InitializeMotionRig(uint instance, uint mode);

	/// <summary>0x007AA094: steps the object's motion rig (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void UpdateMotionRig(uint instance);

	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when empty.</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player's address or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x007A9180: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	/// <param name="first">The first position's address.</param>
	/// <param name="second">The second position's address.</param>
	/// <returns>The squared distance.</returns>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0078EA2C: the squared distance of two positions (cdecl, two addresses), returned in st0.</summary>
	/// <param name="first">The first position's address.</param>
	/// <param name="second">The second position's address.</param>
	/// <returns>The squared distance.</returns>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x007B8338: whether the player is within the given range of the object's colliders (thiscall, player and raw float range, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="player">The player's address.</param>
	/// <param name="range">The raw float range.</param>
	/// <returns>Nonzero when in range.</returns>
	uint IsPlayerInRange(uint instance, uint player, uint range);

	/// <summary>Calls the vtable slot target <paramref name="function"/> with <paramref name="instance"/> in <c>ecx</c> and the given stack arguments (the callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object (<c>ecx</c>).</param>
	/// <param name="function">The slot's function address.</param>
	/// <param name="arguments">The stack arguments, first argument first.</param>
	/// <returns>The returned <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004F7C84: the pause check (cdecl); nonzero while paused.</summary>
	/// <returns>The check result.</returns>
	uint IsPaused();

	/// <summary>0x00772B44: probes the floor below the object (thiscall, a mode and a pointer to three floats the callee writes, ret 8); it may also change the object's state flags.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="position">Receives the three raw float dwords of the floor position.</param>
	void ProbeGround(uint instance, uint mode, Span<uint> position);

	/// <summary>0x00779D4C: draws the object's model scaled by a vector (thiscall, a pointer to three floats and a flag, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="scale">The three raw float dwords of the scale.</param>
	/// <param name="flag">The second argument.</param>
	void DrawScaledModel(uint instance, ReadOnlySpan<uint> scale, uint flag);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The address of the vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x008304E0: draws a model animated by a motion rig (cdecl, four arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="rig">The motion rig.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	void DrawAnimatedModel(uint model, uint rig, uint motion, uint frame);

	/// <summary>0x0083046C: draws a model posed by a motion at a frame (cdecl, three arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion record.</param>
	/// <param name="frame">The raw float frame.</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082E760: draws a model (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x008581C5: operator new (cdecl, one argument); zero on failure.</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The block or zero.</returns>
	uint AllocateBlock(uint size);

	/// <summary>0x005B7A84: constructs a model archive (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive's address.</param>
	/// <param name="mode">The first argument.</param>
	/// <param name="descriptor">The descriptor's address.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	/// <param name="third">The fifth argument.</param>
	void ConstructModelArchive(uint archive, uint mode, uint descriptor, uint first, uint second, uint third);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, flags, ret 4).</summary>
	/// <param name="archive">The archive's address.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x005B8610 (thiscall on the archive, one argument, ret 4): the model of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624 (thiscall on the archive, one argument, ret 4): the texture list of archive entry <paramref name="index"/>.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextureList(uint archive, uint index);

	/// <summary>0x005B8638 (thiscall on the archive, one argument, ret 4): the motion record <paramref name="index"/> of the archive.</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The motion index.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00509B24: creates an effect record from two position addresses and a kind (cdecl, three arguments); zero on failure.</summary>
	/// <param name="position">The position's address.</param>
	/// <param name="attachment">The second address.</param>
	/// <param name="kind">The effect kind.</param>
	/// <returns>The effect record or zero.</returns>
	uint CreateEffect(uint position, uint attachment, uint kind);

	/// <summary>0x00508F08: sets bits in the word at +0x2E of an effect record (thiscall, one argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="bits">The bits.</param>
	void SetEffectBits(uint effect, uint bits);

	/// <summary>0x00508EE4: sets the color of an effect record (thiscall, one argument, ret 4).</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="color">The color.</param>
	void SetEffectColor(uint effect, uint color);

	/// <summary>0x00508DAC: stores a value in the effect record (thiscall, one argument, ret 4); zero hides the effect.</summary>
	/// <param name="effect">The effect record.</param>
	/// <param name="value">The raw value.</param>
	void SetEffectValue(uint effect, uint value);

	/// <summary>0x008113BC: sets bit 3 of the word at +2 of the record the object links to (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void MarkLinkedRecord(uint instance);

	/// <summary>0x006441F4: constructs a spawn record task in an allocated block (thiscall, parent and a pointer to a 0x4C byte record, ret 8).</summary>
	/// <param name="task">The allocated block.</param>
	/// <param name="parent">The parent.</param>
	/// <param name="record">The 19 dwords of the record.</param>
	void ConstructSpawnRecordTask(uint task, uint parent, ReadOnlySpan<uint> record);

	/// <summary>0x0050B510: spawns an effect at a position (cdecl, the position's address and the effect number).</summary>
	/// <param name="position">The position's address.</param>
	/// <param name="effect">The effect number.</param>
	void SpawnEffectAt(uint position, uint effect);

	/// <summary>0x00814298: plays a sound at a position (cdecl, four arguments).</summary>
	/// <param name="sound">The sound number.</param>
	/// <param name="position">The position's address.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	void PlaySoundAt(uint sound, uint position, uint first, uint second);
}

/// <summary>Shared pieces of the three hazard objects.</summary>
internal static class HazardShared
{
	/// <summary>The global holding the scene the players must be in (+0x3F0).</summary>
	public const uint PlayerSceneGlobal = 0x00AAFCA0;

	/// <summary>The difficulty global that indexes the damage scale.</summary>
	public const uint DifficultyGlobal = 0x00A9CD68;

	/// <summary>The player's scene dword.</summary>
	public const uint PlayerSceneOffset = 0x3F0;

	/// <summary>The player's flag dword.</summary>
	public const uint PlayerFlagsOffset = 0x30;

	/// <summary>The player's position vector.</summary>
	public const uint PlayerPositionOffset = 0x38;

	/// <summary>The flags of a player that the hit loops skip.</summary>
	public const uint PlayerSkipFlags = 0x04000E00;

	/// <summary>The offset of the player's vtable slot that applies a hit.</summary>
	public const uint PlayerHitSlot = 0x60;

	/// <summary>The offset of the object's vtable slot that tells whether the object is in view.</summary>
	public const uint InViewSlot = 0x24;

	/// <summary>The offset of the object's position.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the model.</summary>
	public const uint ModelOffset = 0x34;

	/// <summary>The offset of the texture list.</summary>
	public const uint TexturesOffset = 0x24;

	/// <summary>The offset of the zone state word.</summary>
	public const uint StateOffset = 0x32E;

	/// <summary>The number of player slots.</summary>
	public const uint PlayerSlots = 4;

	/// <summary>The raw float 400.0 and 20.0 the in-view virtual gets.</summary>
	public const uint ViewFar = 0x43C80000, ViewNear = 0x41A00000;

	/// <summary>The raw float 100.0 the range check gets.</summary>
	public const uint HitRange = 0x42C80000;

	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static uint At(uint instance, uint offset) => unchecked(instance + offset);

	/// <summary>The in-view virtual call both draws start with.</summary>
	public static bool IsInView(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		uint function = memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + InViewSlot));
		return host.CallVirtual(instance, function, [ViewFar, ViewNear]) != 0;
	}

	/// <summary>The player test the hit loops share: a player is present and in the scene the global names.</summary>
	public static bool IsPlayerInScene(uint player, INativeMemory memory) =>
		player != 0 && memory.ReadUInt32(unchecked(player + PlayerSceneOffset)) == memory.ReadUInt32(PlayerSceneGlobal);

	/// <summary>Whether the players loop of the zone and the mine finds the player close: not at least the limit (a NaN counts as close).</summary>
	public static bool IsPlayerClose(uint instance, uint player, uint limit, INativeMemory memory, IHazardPulseHost host) =>
		!(host.PlanarDistanceSquared(unchecked(instance + PositionOffset), unchecked(player + PlayerPositionOffset)) >= ReadSingle(memory, limit));

	/// <summary>The difficulty multiplier the damage scales use: 1, 2, 3 or 6 by the difficulty global; the original reads the stack above its table for any other difficulty.</summary>
	public static float DifficultyFactor(INativeMemory memory)
	{
		ReadOnlySpan<float> factors = [1f, 2f, 3f, 6f];
		return factors[unchecked((int)memory.ReadUInt32(DifficultyGlobal))];
	}
}

/// <summary>
/// The hazard pulse zone (vtable <c>0x00B37900</c>, 0x34C bytes): waits until a player gets close, then for 160 frames hits every player in range once, scaled by the difficulty.
/// </summary>
public static class HazardPulseZoneObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B37900;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x34C;

	/// <summary>The vtable slot 5 the constructor calls.</summary>
	public const uint SetupSlot = 0x00B37914;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FFB4;

	/// <summary>The descriptor the archive is constructed from.</summary>
	public const uint ArchiveDescriptor = 0x009C9F04;

	/// <summary>The global the constructor copies to +4.</summary>
	public const uint ConstructionGlobal = 0x009C9F14;

	/// <summary>The collider template.</summary>
	public const uint ColliderTemplate = 0x009C9F18;

	/// <summary>The effect parameter record the constructor stores at +0xD8.</summary>
	public const uint EffectParameters = 0x009C9F44;

	/// <summary>The three tuning globals (1.0, 8.0, 1.5).</summary>
	public const uint TuningGlobal = 0x00A8FFA8;

	/// <summary>The float 900.0 the trigger distance is compared with, and the float 10.0 the damage scale starts from.</summary>
	public const uint TriggerLimitGlobal = 0x0093B2A0, BaseDamageGlobal = 0x0093B2A4;

	/// <summary>The offset of the motion rig.</summary>
	public const uint RigOffset = 0xF8;

	/// <summary>The offset of the model frame float.</summary>
	public const uint FrameOffset = 0xC0;

	/// <summary>The offset of the pulse phase word (0 starting, 1 pulsing, 2 ending).</summary>
	public const uint PhaseOffset = 0x330;

	/// <summary>The offset of the motion record.</summary>
	public const uint MotionOffset = 0x33C;

	/// <summary>The offset of the effect record.</summary>
	public const uint EffectOffset = 0x340;

	/// <summary>The offset of the pulse timer.</summary>
	public const uint TimerOffset = 0x344;

	/// <summary>The offset of the mask of the players already hit.</summary>
	public const uint HitMaskOffset = 0x348;

	/// <summary>The 0x00678F34 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00678F34)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The 0x00678F58 destructor: stores the vtable, sets bit 0 of the word at +8 of the effect record when there is one (the pointer stays), unregisters the entity,
	/// releases the colliders and runs the actor base destructor.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00678F58)]
	public static void Destroy(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(HazardShared.At(instance, EffectOffset));
		memory.WriteUInt32(instance, Vtable);
		if (effect != 0)
		{
			memory.WriteUInt16(HazardShared.At(effect, 8), (ushort)(memory.ReadUInt16(HazardShared.At(effect, 8)) | 1));
		}
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyActorBase(instance);
	}

	/// <summary>The 0x00678FD8 damage scale (the float returned in st0): the float at <see cref="BaseDamageGlobal"/> times 1, 2, 3 or 6 by the difficulty (the original reads out of its table for another difficulty).</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The scale.</returns>
	[Original(0x00678FD8)]
	public static float GetDamageScale(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float baseDamage = HazardShared.ReadSingle(memory, BaseDamageGlobal);
		return (float)((double)baseDamage * HazardShared.DifficultyFactor(memory));
	}

	/// <summary>The 0x00679010 hit marker (thiscall, one argument, ret 4): sets the bit numbered by the low five bits of <paramref name="player"/> in the hit mask.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="player">The player number (the player's word at +0x1C).</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00679010)]
	public static void MarkPlayerHit(uint instance, uint player, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint address = HazardShared.At(instance, HitMaskOffset);
		memory.WriteUInt32(address, memory.ReadUInt32(address) | (1u << unchecked((int)player)));
	}

	/// <summary>
	/// The 0x00679028 update (vtable slot 1): steps the motion rig when there is one, then while the state word is 0 looks for a player in the scene closer than the trigger distance
	/// (which starts the pulse: state 1, phase 0) and while it is 1 runs the pulse.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679028)]
	public static void Update(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(HazardShared.At(instance, RigOffset)) != 0)
		{
			host.UpdateMotionRig(instance);
		}
		short state = unchecked((short)memory.ReadUInt16(HazardShared.At(instance, HazardShared.StateOffset)));
		if (state == 0)
		{
			for (uint slot = 0; slot < HazardShared.PlayerSlots; slot++)
			{
				uint player = host.GetPlayer(slot);
				if (HazardShared.IsPlayerInScene(player, memory) && HazardShared.IsPlayerClose(instance, player, TriggerLimitGlobal, memory, host))
				{
					memory.WriteUInt16(HazardShared.At(instance, HazardShared.StateOffset), 1);
					memory.WriteUInt16(HazardShared.At(instance, PhaseOffset), 0);
				}
			}
		}
		else if (state == 1)
		{
			RunPulse(instance, memory, host);
		}
	}

	/// <summary>
	/// The 0x006790B8 pulse step: phase 0 starts the pulse, phase 1 hits each player in the scene who is not skipped by the flags 0x04000E00, not yet hit and in range of the colliders
	/// (through the player's vtable slot 0x60 and the hit mask) while the timer is below 0x99, then counts the timer down and moves to phase 2 below zero, and phase 2 ends the pulse.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006790B8)]
	public static void RunPulse(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		short phase = unchecked((short)memory.ReadUInt16(HazardShared.At(instance, PhaseOffset)));
		if (phase == 0)
		{
			StartPulse(instance, memory, host);
		}
		else if (phase == 1)
		{
			if (unchecked((int)memory.ReadUInt32(HazardShared.At(instance, TimerOffset))) < 0x99)
			{
				for (uint slot = 0; slot < HazardShared.PlayerSlots; slot++)
				{
					HitPlayer(instance, slot, memory, host);
				}
			}
			uint timer = unchecked(memory.ReadUInt32(HazardShared.At(instance, TimerOffset)) - 1);
			memory.WriteUInt32(HazardShared.At(instance, TimerOffset), timer);
			if (unchecked((int)timer) < 0)
			{
				memory.WriteUInt16(HazardShared.At(instance, PhaseOffset), 2);
			}
		}
		else if (phase == 2)
		{
			EndPulse(instance, memory, host);
		}
	}

	private static void HitPlayer(uint instance, uint slot, INativeMemory memory, IHazardPulseHost host)
	{
		uint player = host.GetPlayer(slot);
		if (!HazardShared.IsPlayerInScene(player, memory)
			|| (memory.ReadUInt32(HazardShared.At(player, HazardShared.PlayerFlagsOffset)) & HazardShared.PlayerSkipFlags) != 0
			|| (memory.ReadUInt32(HazardShared.At(instance, HitMaskOffset)) & (1u << (int)slot)) != 0
			|| host.IsPlayerInRange(instance, player, HazardShared.HitRange) == 0)
		{
			return;
		}
		float damage = GetDamageScale(memory);
		uint function = memory.ReadUInt32(HazardShared.At(memory.ReadUInt32(player), HazardShared.PlayerHitSlot));
		host.CallVirtual(player, function, [instance, 0xF, BitConverter.SingleToUInt32Bits(damage), 0, 0xFFFFFFFF, 0xFFFFFFFF]);
		MarkPlayerHit(instance, memory.ReadUInt16(HazardShared.At(player, 0x1C)), memory);
	}

	/// <summary>The 0x006791DC pulse end (thiscall): sets the effect value to 0 when there is an effect, then clears the hit mask, the state word and the phase word.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006791DC)]
	public static void EndPulse(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(HazardShared.At(instance, EffectOffset));
		if (effect != 0)
		{
			host.SetEffectValue(effect, 0);
		}
		memory.WriteUInt32(HazardShared.At(instance, HitMaskOffset), 0);
		memory.WriteUInt16(HazardShared.At(instance, HazardShared.StateOffset), 0);
		memory.WriteUInt16(HazardShared.At(instance, PhaseOffset), 0);
	}

	/// <summary>The 0x00679208 draw (vtable slot 2): when the in-view virtual (slot 0x24, 400.0 and 20.0) says yes, draws the animated model at the object's position with its textures.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679208)]
	public static void Draw(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!HazardShared.IsInView(instance, memory, host))
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(HazardShared.At(instance, HazardShared.PositionOffset));
		host.BindTextures(memory.ReadUInt32(HazardShared.At(instance, HazardShared.TexturesOffset)));
		host.DrawAnimatedModel(
			memory.ReadUInt32(HazardShared.At(instance, HazardShared.ModelOffset)),
			memory.ReadUInt32(HazardShared.At(instance, RigOffset)),
			memory.ReadUInt32(HazardShared.At(instance, MotionOffset)),
			memory.ReadUInt32(HazardShared.At(instance, FrameOffset)));
		host.PopMatrix();
	}

	/// <summary>The 0x0067925C archive release: deletes the model archive and clears its global when there is one.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067925C)]
	public static void ReleaseArchive(INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x0067927C factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object or zero.</returns>
	[Original(0x0067927C)]
	public static uint Create(uint spawn, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
		{
			return 0;
		}
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006792F8 constructor (thiscall, parent and spawn record, ret 8): builds the actor, loads the spawn record, sets up the colliders (flags 0x1F00 on collider 0), registers the entity,
	/// loads the model, texture list and motion, creates the effect record with its parameters and clears the timer and hit mask. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006792F8)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructActorBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(HazardShared.At(instance, 4), memory.ReadUInt32(ConstructionGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SetupSlot), instance, spawn);
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.SetColliderFlagBits(instance, 0, 0x1F00);
		host.RegisterEntity(instance);
		LoadModels(instance, memory, host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(HazardShared.At(instance, 0xD8), EffectParameters);
		memory.WriteUInt32(HazardShared.At(instance, 0xDC), memory.ReadUInt32(HazardShared.At(archive, 0x430)));
		host.InitializeMotionRig(instance, 0);
		memory.WriteUInt32(HazardShared.At(instance, MotionOffset), host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1));
		uint effect = host.CreateEffect(HazardShared.At(instance, HazardShared.PositionOffset), HazardShared.At(instance, 0x5C), 0xF3);
		memory.WriteUInt32(HazardShared.At(instance, EffectOffset), effect);
		if (effect != 0)
		{
			host.SetEffectBits(effect, 7);
			host.SetEffectColor(effect, 0xFF001A15);
			uint record = memory.ReadUInt32(HazardShared.At(instance, EffectOffset));
			memory.WriteUInt32(HazardShared.At(record, 0x44), 0x3F400000);
			memory.WriteUInt32(HazardShared.At(record, 0x48), 0x3F400000);
			record = memory.ReadUInt32(HazardShared.At(instance, EffectOffset));
			ushort bits = memory.ReadUInt16(HazardShared.At(record, 0x2E));
			memory.WriteUInt32(HazardShared.At(record, 0x68), 0x3F400000);
			memory.WriteUInt16(HazardShared.At(record, 0x2E), (ushort)(bits | 0x10));
			record = memory.ReadUInt32(HazardShared.At(instance, EffectOffset));
			memory.WriteUInt16(HazardShared.At(record, 0x2E), (ushort)(memory.ReadUInt16(HazardShared.At(record, 0x2E)) | 8));
			memory.WriteUInt32(HazardShared.At(record, 0x64), 0x40000000);
			host.SetEffectValue(memory.ReadUInt32(HazardShared.At(instance, EffectOffset)), 0);
		}
		memory.WriteUInt32(HazardShared.At(instance, TimerOffset), 0);
		memory.WriteUInt32(HazardShared.At(instance, HitMaskOffset), 0);
		return instance;
	}

	/// <summary>The 0x0067948C model loader (thiscall): stores entry 0's model at +0x34 and its texture list at +0x24 from the archive global.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067948C)]
	public static void LoadModels(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(HazardShared.At(instance, HazardShared.ModelOffset), host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(HazardShared.At(instance, HazardShared.TexturesOffset), host.GetArchiveTextureList(memory.ReadUInt32(ArchiveGlobal), 0));
	}

	/// <summary>The 0x006794B4 tuning initializer: stores 1.0, 8.0 and 1.5 at <see cref="TuningGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006794B4)]
	public static void InitializeTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	/// <summary>The 0x006794D4 archive loader: allocates the 0x440 byte archive, constructs it from <see cref="ArchiveDescriptor"/> when the allocation worked and stores the result (zero on failure) in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive or zero.</returns>
	[Original(0x006794D4)]
	public static uint LoadArchive(INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateBlock(0x440);
		if (archive != 0)
		{
			host.ConstructModelArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>The 0x00679558 pulse start (thiscall): sets the effect value to 0.75 when there is an effect, then sets the timer to 0xA0 and the phase to 1.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679558)]
	public static void StartPulse(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(HazardShared.At(instance, EffectOffset));
		if (effect != 0)
		{
			host.SetEffectValue(effect, 0x3F400000);
		}
		memory.WriteUInt32(HazardShared.At(instance, TimerOffset), 0xA0);
		memory.WriteUInt16(HazardShared.At(instance, PhaseOffset), 1);
	}
}

/// <summary>The hazard motion prop (vtable <c>0x00B37B00</c>, 0xC8 bytes): a motion map object that draws one archive model at a fixed frame while the camera is within 400 units.</summary>
public static class HazardMotionPropObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B37B00;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xC8;

	/// <summary>The vtable slot 5 the constructor calls.</summary>
	public const uint SetupSlot = 0x00B37B14;

	/// <summary>The global the factory passes to the constructor as the parent.</summary>
	public const uint ParentGlobal = 0x00ACA34C;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FFBC;

	/// <summary>The descriptor the archive is constructed from.</summary>
	public const uint ArchiveDescriptor = 0x009C9F7C;

	/// <summary>The global the constructor copies to +4.</summary>
	public const uint ConstructionGlobal = 0x009C9F8C;

	/// <summary>The global holding the camera record whose position at +0x178 the draw measures from.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The offset of the camera position in the camera record.</summary>
	public const uint CameraPositionOffset = 0x178;

	/// <summary>The float 160000.0 the squared camera distance is compared with.</summary>
	public const uint CullLimitGlobal = 0x0093B330;

	/// <summary>The two floats 0.0 and 4294967296.0 added to an unsigned-corrected frame count.</summary>
	public const uint UnsignedFixTable = 0x0093B320;

	/// <summary>The float -1.0 added to the frame count to get the last frame.</summary>
	public const uint LastFrameOffsetGlobal = 0x0093B328;

	/// <summary>The offset of the model index word.</summary>
	public const uint IndexOffset = 0x84;

	/// <summary>The offset of the motion record frame float.</summary>
	public const uint FrameOffset = 0xB0;

	/// <summary>The offset of the last frame float.</summary>
	public const uint LastFrameOffset = 0xB4;

	/// <summary>The offset of the motion record.</summary>
	public const uint MotionOffset = 0xBC;

	/// <summary>The 0x00679588 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679588)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x006795AC destructor: stores the vtable and runs the animated map object destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006795AC)]
	public static void Destroy(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionObjectBase(instance);
	}

	/// <summary>The 0x006795FC draw (vtable slot 2): unless the object's squared distance to the camera is above the limit (a NaN draws), draws the model posed by the motion at the frame.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006795FC)]
	public static void Draw(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint position = HazardShared.At(instance, HazardShared.PositionOffset);
		float distance = host.DistanceSquared(position, HazardShared.At(memory.ReadUInt32(CameraGlobal), CameraPositionOffset));
		if (distance > HazardShared.ReadSingle(memory, CullLimitGlobal))
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(position);
		host.BindTextures(memory.ReadUInt32(HazardShared.At(instance, HazardShared.TexturesOffset)));
		host.DrawPosedModel(
			memory.ReadUInt32(HazardShared.At(instance, HazardShared.ModelOffset)),
			memory.ReadUInt32(HazardShared.At(instance, MotionOffset)),
			memory.ReadUInt32(HazardShared.At(instance, FrameOffset)));
		host.PopMatrix();
	}

	/// <summary>The 0x00679658 archive release: deletes the model archive and clears its global when there is one.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679658)]
	public static void ReleaseArchive(INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x00679678 factory (cdecl, one argument): allocates the object and, when that works, runs the constructor with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object or zero.</returns>
	[Original(0x00679678)]
	public static uint Create(uint spawn, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
		{
			return 0;
		}
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006796F4 constructor (thiscall, parent and spawn record, ret 8): builds the animated map object, loads the spawn record, loads the model by the clamped index, sets the frame
	/// at +0xB8 to 1.0 and the last frame at +0xB4 to the motion's frame count minus one. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006796F4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMotionObjectBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(HazardShared.At(instance, 4), memory.ReadUInt32(ConstructionGlobal));
		host.ApplySpawnRecord(memory.ReadUInt32(SetupSlot), instance, spawn);
		ClampModelIndex(instance, memory);
		LoadModels(instance, memory, host);
		uint motion = memory.ReadUInt32(HazardShared.At(instance, MotionOffset));
		memory.WriteUInt32(HazardShared.At(instance, 0xB8), 0x3F800000);
		uint count = memory.ReadUInt32(HazardShared.At(motion, 4));
		double last = (double)unchecked((int)count) + HazardShared.ReadSingle(memory, UnsignedFixTable + 4 * (memory.ReadUInt32(HazardShared.At(motion, 4)) >> 31))
			+ HazardShared.ReadSingle(memory, LastFrameOffsetGlobal);
		memory.WriteUInt32(HazardShared.At(instance, LastFrameOffset), BitConverter.SingleToUInt32Bits((float)last));
		return instance;
	}

	/// <summary>The 0x006797A0 index clamp (thiscall): a negative model index (+0x84) becomes 0, a positive one 1.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006797A0)]
	public static void ClampModelIndex(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int index = unchecked((int)memory.ReadUInt32(HazardShared.At(instance, IndexOffset)));
		memory.WriteUInt32(HazardShared.At(instance, IndexOffset), index < 0 ? 0u : index > 0 ? 1u : 0u);
	}

	/// <summary>The 0x006797BC model loader (thiscall): stores the model, texture list and motion record of the archive entry at +0x84 at +0x34, +0x24 and +0xBC.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006797BC)]
	public static void LoadModels(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(HazardShared.At(instance, HazardShared.ModelOffset), host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(HazardShared.At(instance, IndexOffset))));
		memory.WriteUInt32(HazardShared.At(instance, HazardShared.TexturesOffset), host.GetArchiveTextureList(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(HazardShared.At(instance, IndexOffset))));
		memory.WriteUInt32(HazardShared.At(instance, MotionOffset), host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), memory.ReadUInt32(HazardShared.At(instance, IndexOffset))));
	}

	/// <summary>The 0x00679800 archive loader: allocates the 0x440 byte archive, constructs it from <see cref="ArchiveDescriptor"/> when the allocation worked and stores the result (zero on failure) in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive or zero.</returns>
	[Original(0x00679800)]
	public static uint LoadArchive(INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.AllocateBlock(0x440);
		if (archive != 0)
		{
			host.ConstructModelArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}
}

/// <summary>
/// The hazard falling mine (vtable <c>0x00B37C00</c>): armed when a player gets within 50 units, it probes the floor, hits the players near it once and detonates when it has landed.
/// </summary>
public static class HazardFallingMineObject
{
	/// <summary>The object's vtable.</summary>
	public const uint Vtable = 0x00B37C00;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8FFD0;

	/// <summary>The global the effect tasks are constructed under.</summary>
	public const uint ParentGlobal = 0x00ACA354;

	/// <summary>The global holding the table of two-word entries the linked record indexes.</summary>
	public const uint EntryTableGlobal = 0x00AB02BC;

	/// <summary>The last valid entry index.</summary>
	public const int EntryTableLast = 0xB9F;

	/// <summary>The five 0x4C byte spawn records the detonation copies and fills.</summary>
	public const uint SpawnRecordTemplate = 0x0093B540;

	/// <summary>The float 2500.0 the trigger distance is compared with.</summary>
	public const uint TriggerLimitGlobal = 0x0093B6FC;

	/// <summary>The float 10.0 the height above the floor is compared with.</summary>
	public const uint HeightLimitGlobal = 0x0093B6F0;

	/// <summary>The float 100.0 the damage scale starts from.</summary>
	public const uint BaseDamageGlobal = 0x0093B708;

	/// <summary>The floats 25.0 and 10.0 added to the height for the two groups of spawn records.</summary>
	public const uint HighLiftGlobal = 0x0093B6EC, LowLiftGlobal = 0x0093B6E8;

	/// <summary>The floats the shadow scale is computed from: 100.0, 0.01, 0.1, 2.0 and the lower limit 0.0.</summary>
	public const uint ShadowBaseGlobal = 0x0093B6DC, ShadowFactorGlobal = 0x0093B6D8, ShadowScaleGlobal = 0x0093B6D4, ShadowDoubleGlobal = 0x0093B6D0, ShadowLimitGlobal = 0x0093B6CC;

	/// <summary>The raw float 0.1 the shadow scale falls back to.</summary>
	public const uint ShadowFallback = 0x3DCCCCCD;

	/// <summary>The offset of the link record (a word at +4 indexes the entry table).</summary>
	public const uint LinkOffset = 0x80;

	/// <summary>The offset of the camera-facing record whose float at +0xC scales the shadow.</summary>
	public const uint ShadowSourceOffset = 0xA4;

	/// <summary>The offset of the hit mask (never written in this range).</summary>
	public const uint HitMaskOffset = 0x33C;

	/// <summary>The offset of the height above the floor float.</summary>
	public const uint HeightOffset = 0x340;

	/// <summary>The offset of the object's flag dword, whose bit 0x800000 means it has landed.</summary>
	public const uint ObjectFlagsOffset = 0x30;

	/// <summary>The 0x00679884 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679884)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The 0x006798A8 destructor: stores the vtable, unregisters the entity, releases the colliders and runs the actor base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006798A8)]
	public static void Destroy(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyActorBase(instance);
	}

	/// <summary>The 0x00679910 damage scale (the float returned in st0): the float at <see cref="BaseDamageGlobal"/> times 1, 2, 3 or 6 by the difficulty (the original reads out of its table for another difficulty).</summary>
	/// <param name="memory">The native memory.</param>
	/// <returns>The scale.</returns>
	[Original(0x00679910)]
	public static float GetDamageScale(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float baseDamage = HazardShared.ReadSingle(memory, BaseDamageGlobal);
		return (float)((double)baseDamage * HazardShared.DifficultyFactor(memory));
	}

	/// <summary>
	/// The 0x00679948 update (vtable slot 1): unless paused, while the state word is 0 looks for a player in the scene closer than the trigger distance (which sets state 1) and while it is 1
	/// runs the proximity hits.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679948)]
	public static void Update(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPaused() != 0)
		{
			return;
		}
		short state = unchecked((short)memory.ReadUInt16(HazardShared.At(instance, HazardShared.StateOffset)));
		if (state == 0)
		{
			for (uint slot = 0; slot < HazardShared.PlayerSlots; slot++)
			{
				uint player = host.GetPlayer(slot);
				if (HazardShared.IsPlayerInScene(player, memory) && HazardShared.IsPlayerClose(instance, player, TriggerLimitGlobal, memory, host))
				{
					memory.WriteUInt16(HazardShared.At(instance, HazardShared.StateOffset), 1);
				}
			}
		}
		else if (state == 1)
		{
			ApplyProximityHits(instance, memory, host);
		}
	}

	/// <summary>
	/// The 0x006799C8 proximity step: probes the floor, stores the height above it at +0x340 and, while it is below 10.0 (or a NaN), hits each player in the scene who is not skipped by the flags
	/// 0x04000E00, not in the mask at +0x33C and in range of the colliders (through the player's vtable slot 0x60) and flags that player with 0x400; then detonates when the flag 0x800000 is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006799C8)]
	public static void ApplyProximityHits(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<uint> floor = stackalloc uint[3];
		host.ProbeGround(instance, 0, floor);
		double height = (double)HazardShared.ReadSingle(memory, HazardShared.At(instance, 0x3C)) - BitConverter.UInt32BitsToSingle(floor[1]);
		bool grounded = height >= HazardShared.ReadSingle(memory, HeightLimitGlobal);
		memory.WriteUInt32(HazardShared.At(instance, HeightOffset), BitConverter.SingleToUInt32Bits((float)height));
		if (!grounded)
		{
			for (uint slot = 0; slot < HazardShared.PlayerSlots; slot++)
			{
				HitPlayer(instance, slot, memory, host);
			}
		}
		if ((memory.ReadUInt32(HazardShared.At(instance, ObjectFlagsOffset)) & 0x800000) != 0)
		{
			Detonate(instance, memory, host);
		}
	}

	private static void HitPlayer(uint instance, uint slot, INativeMemory memory, IHazardPulseHost host)
	{
		uint player = host.GetPlayer(slot);
		if (!HazardShared.IsPlayerInScene(player, memory)
			|| (memory.ReadUInt32(HazardShared.At(player, HazardShared.PlayerFlagsOffset)) & HazardShared.PlayerSkipFlags) != 0
			|| (memory.ReadUInt32(HazardShared.At(instance, HitMaskOffset)) & (1u << (int)slot)) != 0
			|| host.IsPlayerInRange(instance, player, HazardShared.HitRange) == 0)
		{
			return;
		}
		float damage = GetDamageScale(memory);
		uint function = memory.ReadUInt32(HazardShared.At(memory.ReadUInt32(player), HazardShared.PlayerHitSlot));
		host.CallVirtual(player, function, [instance, 0, BitConverter.SingleToUInt32Bits(damage), 0, 0xFFFFFFFF, 0xFFFFFFFF]);
		memory.WriteUInt32(HazardShared.At(player, HazardShared.PlayerFlagsOffset), memory.ReadUInt32(HazardShared.At(player, HazardShared.PlayerFlagsOffset)) | 0x400);
	}

	/// <summary>
	/// The 0x00679AC4 detonation: with a link record at +0x80 whose entry index (a signed word at +4) is within 0..0xB9F, rewrites that entry's first word to 1 and applies the record to the object;
	/// without a link, clears bit 0 of collider 0, marks the linked record, sets the state word to 2, sets bit 0 of the word at +8 and spawns the detonation effects.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679AC4)]
	public static void Detonate(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint link = memory.ReadUInt32(HazardShared.At(instance, LinkOffset));
		if (link == 0)
		{
			host.ClearColliderFlagBits(instance, 0, 1);
			host.MarkLinkedRecord(instance);
			memory.WriteUInt16(HazardShared.At(instance, HazardShared.StateOffset), 2);
			memory.WriteUInt16(HazardShared.At(instance, 8), (ushort)(memory.ReadUInt16(HazardShared.At(instance, 8)) | 1));
			SpawnDetonationEffects(instance, memory, host);
			return;
		}
		int index = unchecked((short)memory.ReadUInt16(HazardShared.At(link, 4)));
		if (index < 0 || index > EntryTableLast)
		{
			return;
		}
		uint table = memory.ReadUInt32(EntryTableGlobal);
		uint entry = unchecked(table + (uint)index * 4);
		ushort second = memory.ReadUInt16(entry + 2);
		memory.WriteUInt16(entry, 1);
		memory.WriteUInt16(entry + 2, second);
		host.ApplyTableRecord(instance, 1u | ((uint)second << 16));
	}

	/// <summary>
	/// The 0x00679B70 detonation effects: copies the five spawn records of the image, fills in the object's position (raised by 25.0 for the first three and 10.0 for the last two), the object's
	/// height and the model and texture list of archive entries 0, 2, 1, 2 and 1, constructs a spawn record task for each and then spawns the effects 0x64 and 0xF0 and plays sound 0xAF at the position.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679B70)]
	public static void SpawnDetonationEffects(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		const int RecordDwords = 0x13;
		Span<uint> records = stackalloc uint[5 * RecordDwords];
		for (int k = 0; k < records.Length; k++)
		{
			records[k] = memory.ReadUInt32(unchecked(SpawnRecordTemplate + (uint)k * 4));
		}
		ReadOnlySpan<uint> lifts = [HighLiftGlobal, HighLiftGlobal, HighLiftGlobal, LowLiftGlobal, LowLiftGlobal];
		ReadOnlySpan<uint> entries = [0, 2, 1, 2, 1];
		for (int k = 0; k < 5; k++)
		{
			Span<uint> record = records.Slice(k * RecordDwords, RecordDwords);
			double lifted = (double)HazardShared.ReadSingle(memory, lifts[k]) + HazardShared.ReadSingle(memory, HazardShared.At(instance, 0x3C));
			record[0x10 / 4] = BitConverter.SingleToUInt32Bits((float)lifted);
			record[0x0C / 4] = memory.ReadUInt32(HazardShared.At(instance, 0x38));
			record[0x14 / 4] = memory.ReadUInt32(HazardShared.At(instance, 0x40));
			record[0x38 / 4] = memory.ReadUInt32(HazardShared.At(instance, 0x3C));
			record[0x40 / 4] = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entries[k]);
			record[0x44 / 4] = host.GetArchiveTextureList(memory.ReadUInt32(ArchiveGlobal), entries[k]);
		}
		for (int k = 0; k < 5; k++)
		{
			uint task = host.Allocate(0x234);
			if (task != 0)
			{
				host.ConstructSpawnRecordTask(task, memory.ReadUInt32(ParentGlobal), records.Slice(k * RecordDwords, RecordDwords));
			}
		}
		uint position = HazardShared.At(instance, HazardShared.PositionOffset);
		host.SpawnEffectAt(position, 0x64);
		host.SpawnEffectAt(position, 0xF0);
		host.PlaySoundAt(0xAF, position, 0, 0);
	}

	/// <summary>
	/// The 0x00679DFC draw (vtable slot 2): when the in-view virtual says yes and the state word is not 2, draws the model; in state 1 it then draws a shadow, with the height set to the floor's
	/// for the call and scaled by (100 minus the height) times 0.01 times the record's float at +0xC times 0.1 times 2, or by 0.1 when that is negative or a NaN.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00679DFC)]
	public static void Draw(uint instance, INativeMemory memory, IHazardPulseHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!HazardShared.IsInView(instance, memory, host) || unchecked((short)memory.ReadUInt16(HazardShared.At(instance, HazardShared.StateOffset))) == 2)
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(HazardShared.At(instance, HazardShared.PositionOffset));
		host.BindTextures(memory.ReadUInt32(HazardShared.At(instance, HazardShared.TexturesOffset)));
		host.DrawModel(memory.ReadUInt32(HazardShared.At(instance, HazardShared.ModelOffset)));
		host.PopMatrix();
		if (unchecked((short)memory.ReadUInt16(HazardShared.At(instance, HazardShared.StateOffset))) != 1)
		{
			return;
		}
		uint heightBits = memory.ReadUInt32(HazardShared.At(instance, 0x3C));
		double height = BitConverter.UInt32BitsToSingle(heightBits);
		double above = HazardShared.ReadSingle(memory, HazardShared.At(instance, HeightOffset));
		double remaining = (double)HazardShared.ReadSingle(memory, ShadowBaseGlobal) - above;
		remaining *= HazardShared.ReadSingle(memory, ShadowFactorGlobal);
		uint source = memory.ReadUInt32(HazardShared.At(instance, ShadowSourceOffset));
		double scale = (double)HazardShared.ReadSingle(memory, HazardShared.At(source, 0xC)) * HazardShared.ReadSingle(memory, ShadowScaleGlobal);
		scale = remaining * scale;
		scale *= HazardShared.ReadSingle(memory, ShadowDoubleGlobal);
		uint shadow = scale >= HazardShared.ReadSingle(memory, ShadowLimitGlobal) ? BitConverter.SingleToUInt32Bits((float)scale) : ShadowFallback;
		memory.WriteUInt32(HazardShared.At(instance, 0x3C), BitConverter.SingleToUInt32Bits((float)(height - above)));
		host.DrawScaledModel(instance, [shadow, 0x3F800000, shadow], 1);
		memory.WriteUInt32(HazardShared.At(instance, 0x3C), heightBits);
	}
}
