using System.Buffers.Binary;

namespace PsoBB.Game;

/// <summary>
/// The map object whose vtable is <c>0xB1CE60</c> (constructed by 0x00601508 on top of the shared object base
/// 0x005E959C). It spins around its X axis: +0x240 is the angle (16-bit turn units, advanced by the speed and
/// wrapped by 0x005DD6D0), +0x244 the signed speed per frame (0xCCC at rest, 0x3333 at most), +0x248 a frame
/// counter, and +0x24C a flag that 0x006012D8 clears when the fast spin fires its effect and that a 30-frame
/// delayed callback (<see cref="MarkEffectReady"/>) sets again.
/// </summary>
public static class SpinnerObject
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1CE60;

	/// <summary>The offset of the spin angle.</summary>
	public const int AngleOffset = 0x240;

	/// <summary>The offset of the signed spin speed per frame.</summary>
	public const int SpeedOffset = 0x244;

	/// <summary>The offset of the frame counter used to pace the speed-up.</summary>
	public const int FrameCounterOffset = 0x248;

	/// <summary>The offset of the effect-ready flag.</summary>
	public const int EffectReadyOffset = 0x24C;

	/// <summary>The speed below which <see cref="SpinUp"/> keeps accelerating.</summary>
	public const int MaximumSpeed = 0x3333;

	/// <summary>The speed above which <see cref="SpinDown"/> keeps decelerating.</summary>
	public const int RestingSpeed = 0xCCC;

	/// <summary>The speed change per step.</summary>
	public const int SpeedStep = 0xB6;

	/// <summary>
	/// The 0x00601248 delayed callback (cdecl, scheduled by 0x006012D8 for 30 frames later): when the object
	/// pointer is not null it sets the effect-ready flag at +0x24C to 1.
	/// </summary>
	/// <param name="instance">The object's bytes, or null for a null pointer.</param>
	[Original(0x00601248)]
	public static void MarkEffectReady(byte[]? instance)
	{
		if (instance is not null)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(EffectReadyOffset), 1);
		}
	}

	/// <summary>
	/// The 0x00601290 handler (vtable slot 12): increments the frame counter and, on every fourth frame (counter
	/// low two bits zero), adds 0xB6 to the speed while it is (signed) below 0x3333.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x250).</param>
	[Original(0x00601290)]
	public static void SpinUp(Span<byte> instance)
	{
		uint counter = unchecked(BinaryPrimitives.ReadUInt32LittleEndian(instance[FrameCounterOffset..]) + 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance[FrameCounterOffset..], counter);
		if ((counter & 3) != 0)
		{
			return;
		}
		int speed = BinaryPrimitives.ReadInt32LittleEndian(instance[SpeedOffset..]);
		if (speed < MaximumSpeed)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance[SpeedOffset..], unchecked(speed + SpeedStep));
		}
	}

	/// <summary>
	/// The 0x006012BC handler (vtable slot 13): subtracts 0xB6 from the speed while it is (signed) above 0xCCC.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x250).</param>
	[Original(0x006012BC)]
	public static void SpinDown(Span<byte> instance)
	{
		int speed = BinaryPrimitives.ReadInt32LittleEndian(instance[SpeedOffset..]);
		if (speed > RestingSpeed)
		{
			BinaryPrimitives.WriteInt32LittleEndian(instance[SpeedOffset..], unchecked(speed - SpeedStep));
		}
	}

	/// <summary>
	/// The 0x0060116C deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060116C)]
	public static void DeletingDestroy(byte[] instance, uint address, uint flags, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, address, host);
		if ((flags & 1) != 0)
		{
			host.Free(address);
		}
	}

	/// <summary>The 0x00601190 destructor: restores <see cref="Vtable"/> and runs the shared base destructor (0x5E61C8).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="address">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601190)]
	public static void Destroy(byte[] instance, uint address, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		host.DestroyBase(address);
	}

	/// <summary>
	/// The 0x0060125C render step (vtable +0xF4): in render pass 3, rotates the current transform-stack matrix around
	/// the X axis by the angle at +0x240 (0x82E9E4 with a null matrix).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x244).</param>
	/// <param name="host">The callees.</param>
	[Original(0x0060125C)]
	public static void Render(byte[] instance, IScaleObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (MapObjectContext.RenderPass != 3)
		{
			return;
		}
		host.RotateMatrixX(0, BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(AngleOffset)));
	}

	/// <summary>The object size the factory 0x00601474 allocates.</summary>
	public const int Size = 0x25C;

	/// <summary>The offset of the collision area / action record passed to 0x005E7534 and the vtable's <c>+0xC8</c> slot.</summary>
	public const int CollisionOffset = 0x250;

	/// <summary>The speed above which an update fires the effect instead of the proximity check.</summary>
	public const int EffectSpeed = 0x1999;

	/// <summary>The range the slow update passes to 0x005E641C (324.0f).</summary>
	public const float ProximityRange = 324.0f;

	/// <summary>The part factory the constructor stores at +0x238 (<see cref="SpinnerPart.Create"/>).</summary>
	public const uint PartFactory = 0x00601570;

	/// <summary>The delayed callback the effect schedules (<see cref="MarkEffectReady"/>).</summary>
	public const uint EffectReadyCallback = 0x00601248;

	/// <summary>The delay, in frames, before <see cref="MarkEffectReady"/> runs.</summary>
	public const int EffectReadyDelay = 30;

	/// <summary>The sound the trigger handler plays.</summary>
	public const int TriggerSound = 0x28;

	/// <summary>
	/// The 0x00601278 step (vtable offset <c>+0xDC</c>): adds the speed at +0x244 to the angle at +0x240 and subtracts 0x10000
	/// when the (signed, wrapping) sum is at least 0x10000 (the inlined 0x005DD6D0).
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x248).</param>
	[Original(0x00601278)]
	public static void AdvanceAngle(Span<byte> instance)
	{
		int angle = BinaryPrimitives.ReadInt32LittleEndian(instance[AngleOffset..]);
		int speed = BinaryPrimitives.ReadInt32LittleEndian(instance[SpeedOffset..]);
		int sum = unchecked(angle + speed);
		BinaryPrimitives.WriteInt32LittleEndian(instance[AngleOffset..], sum >= 0x10000 ? unchecked(sum - 0x10000) : sum);
	}

	/// <summary>
	/// The 0x006012D8 update (vtable offset <c>+0xCC</c>): when not triggered (0x005E90B0) runs 0x005E90E8; otherwise updates
	/// the collision area at +0x250 (0x005E7534) and, when the speed is (signed) above 0x1999, sends state event 0
	/// (0x005C36CC), schedules <see cref="MarkEffectReady"/> in 30 frames on a 0x28-byte timer (0x005CABA4, 0x005E5B88) and
	/// clears the effect-ready flag; at lower speeds it runs the proximity check 0x005E641C with 324.0f.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="address">The object's address (the delayed call's owner; 0 skips the timer).</param>
	/// <param name="host">The callees.</param>
	[Original(0x006012D8)]
	public static void Update(byte[] instance, uint address, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		if (!host.IsTriggered(instance))
		{
			host.UpdateUntriggered(instance);
			return;
		}
		host.UpdateCollision(instance, instance.AsSpan(CollisionOffset, 12));
		if (BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(SpeedOffset)) <= EffectSpeed)
		{
			host.CheckProximity(instance, ProximityRange);
			return;
		}
		host.SendStateEvent(instance, 0);
		if (address != 0)
		{
			uint timer = host.Allocate(0x28);
			if (timer != 0)
			{
				host.ConstructDelayedCall(timer, address, EffectReadyCallback, EffectReadyDelay);
			}
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(EffectReadyOffset), 0);
	}

	/// <summary>
	/// The 0x006013B0 render (vtable offset <c>+0xD8</c>): when the owner at +0xF8 is set, finds the material flags at
	/// <c>[[[model+0x2C]+0x30]+0x30]</c> (model at +0xFC), sets bit 0x10 there while the effect-ready flag is clear, updates
	/// (0x005E84A8) and renders (0x005E6254 with 0) the model, then clears bit 0x10 again when the flag is still clear.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory that holds the model chain.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006013B0)]
	public static void Render(byte[] instance, PsoBB.Core.INativeMemory memory, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(TriggeredMapObjects.OwnerOffset)) == 0)
		{
			return;
		}
		uint model = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(TriggeredMapObjects.ModelOffset));
		uint flags = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 0x30) + 0x30);
		if (BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(EffectReadyOffset)) == 0)
		{
			memory.WriteUInt32(flags, memory.ReadUInt32(flags) | 0x10);
		}
		host.UpdateModel(instance);
		host.RenderModel(instance, 0);
		if (BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(EffectReadyOffset)) == 0)
		{
			memory.WriteUInt32(flags, memory.ReadUInt32(flags) & ~0x10u);
		}
	}

	/// <summary>
	/// The 0x006013FC handler (vtable offset <c>+0x3C</c>; its one stack argument is ignored): when the owner at +0xF8 is set,
	/// gameplay is active (<see cref="PsoBB.Player.PlayerItemHotbar.IsActiveGameplayOperationMode"/>), the owner's area at
	/// +0x3F0 is <see cref="PsoBB.Scene.MapEventStateRegistry.CurrentAreaId"/> and the signed byte at +0xF1 is 2, plays sound
	/// 0x28 at the owner's position (+0x38, 0x00814298), sets its parameter 0x300 to 0 (0x00814664) and runs the action at
	/// +0x250 with (0, 0, 1) through the vtable's <c>+0xC8</c> slot.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">Memory that holds the owner.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006013FC)]
	public static void PlayTriggerSound(byte[] instance, PsoBB.Core.INativeMemory memory, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint owner = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(TriggeredMapObjects.OwnerOffset));
		if (owner == 0 || !PsoBB.Player.PlayerItemHotbar.IsActiveGameplayOperationMode())
		{
			return;
		}
		if (PsoBB.Scene.MapEventStateRegistry.CurrentAreaId != unchecked((int)memory.ReadUInt32(owner + 0x3F0)) || (sbyte)instance[0xF1] != 2)
		{
			return;
		}
		uint sound = host.PlaySound(TriggerSound, owner + 0x38, 0, 0);
		host.SetSoundParameter(sound, 0x300, 0);
		host.RunAction(instance, instance.AsSpan(CollisionOffset, 12), 0, 0, 1);
	}

	/// <summary>
	/// The 0x00601508 constructor: runs the base constructor (0x005E959C) with <paramref name="parent"/> and
	/// <paramref name="spawnRecord"/>, stores <see cref="Vtable"/>, ORs 0x23 into the object flags at +0x1DC, stores
	/// <see cref="PartFactory"/> at +0x238, clears the angle and frame counter, sets the speed to 0xCCC and the effect-ready flag to 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent object.</param>
	/// <param name="spawnRecord">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601508)]
	public static void Construct(byte[] instance, uint parent, uint spawnRecord, ITriggeredMapObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, parent, spawnRecord);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		uint flags = BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(TriggeredMapObjects.ObjectFlagsOffset));
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(TriggeredMapObjects.ObjectFlagsOffset), flags | 0x23);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x238), PartFactory);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(AngleOffset), 0);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(FrameCounterOffset), 0);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(SpeedOffset), RestingSpeed);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(EffectReadyOffset), 1);
	}

	/// <summary>The 0x00601474 factory: <see cref="TriggeredMapObjects.Create"/> with <see cref="Size"/> and <see cref="Construct"/>.</summary>
	/// <param name="spawnRecord">The spawn record address (0 returns 0).</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00601474)]
	public static uint Create(uint spawnRecord, ITriggeredMapObjectHost host) => TriggeredMapObjects.Create(Size, spawnRecord, host, Construct);
}
