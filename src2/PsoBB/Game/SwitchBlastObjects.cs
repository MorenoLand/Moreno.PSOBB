using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the switch-triggered blast field object and its effect link (<see cref="SwitchBlastTrapObject"/>, <see cref="SwitchBlastEffectLink"/>).</summary>
public interface ISwitchBlastHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x007B9DF0: the part <paramref name="part"/> of the field entity <paramref name="id"/> (cdecl, two arguments); zero when there is none.</summary>
	uint GetEntityPart(uint id, int part);

	/// <summary>0x007B4D18: finds the field entity with id <paramref name="id"/> (cdecl); zero when none.</summary>
	uint FindEntity(uint id);

	/// <summary>0x007A9180: the squared distance between the position vectors at <paramref name="first"/> and <paramref name="second"/>, returned in st0 (cdecl).</summary>
	float Distance(uint first, uint second);

	/// <summary>0x0050B7A4: starts effect <paramref name="effect"/> at the position vector at <paramref name="position"/> (cdecl, three arguments).</summary>
	void StartEffect(uint position, uint effect, uint flags);

	/// <summary>0x0050B7A4: starts effect <paramref name="effect"/> at a position vector built on the caller's stack (cdecl, three arguments).</summary>
	void StartEffectAtVector(ReadOnlySpan<uint> position, uint effect, uint flags);

	/// <summary>0x004D4288: runs the effect routine <paramref name="code"/> (cdecl, one argument).</summary>
	void RunEffectCode(uint code);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	void PlaySound(int sound, uint position, uint first, uint second);

	/// <summary>0x00509DC4: creates an effect record at <paramref name="position"/> displaced by the vector <paramref name="offset"/> (cdecl, four arguments); zero on failure.</summary>
	uint CreateEffectRecord(uint position, ReadOnlySpan<uint> offset, uint effect, uint flags);

	/// <summary>0x0068D5A8: the player character in slot <paramref name="slot"/> (cdecl); zero when the slot is empty.</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00508F48: hides an effect record by setting bit 0 of its word +0x2C (thiscall on the record).</summary>
	void HideEffectRecord(uint record);

	/// <summary>0x00509580: shows an effect record by clearing bit 0 of its word +0x2C (thiscall on the record).</summary>
	void ShowEffectRecord(uint record);
}

/// <summary>
/// The switch-triggered blast field object, vtable <c>0x00B2CE70</c> (object size <c>0xAC</c>): when its trigger switch turns on
/// it knocks back the players and entities within range, then plays the effect its variant selects.
/// </summary>
public static class SwitchBlastTrapObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2CE70;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xAC;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6740;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global counting the player entities (the first loop of the blast).</summary>
	public const uint PlayerCountGlobal = 0x00AAE168;

	/// <summary>The global counting the entity blocks that follow the players.</summary>
	public const uint BlockCountGlobal = 0x00AAE164;

	/// <summary>The global holding the current area; an entity is hit only when its +0x3F0 matches.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The global the initializer adds one to and scales for the blast strength.</summary>
	public const uint StrengthSeedGlobal = 0x00A9CD68;

	/// <summary>The first tuning float (set to 1).</summary>
	public const uint ParameterOne = 0x00A8F15C;

	/// <summary>The second tuning float (set to 8).</summary>
	public const uint ParameterTwo = 0x00A8F160;

	/// <summary>The third tuning float (set to 1.5).</summary>
	public const uint ParameterThree = 0x00A8F164;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The vtable slot of the hit applied to every entity in range.</summary>
	public const uint HitSlot = 0x60;

	private const uint ReleaseFlagOffset = 0xA2;
	private const uint TriggerFlagOffset = 0xA0;
	private const uint DelayOffset = 0xA8;
	private const uint VariantOffset = 0xA7;
	private const uint LatchOffset = 0xA6;
	private const uint FiredOffset = 0x9C;
	private const uint HitStrengthOffset = 0x98;
	private const uint RangeSquaredOffset = 0x94;

	private static readonly float EffectLift = BitConverter.UInt32BitsToSingle(0x41200000);
	private static readonly float StrengthScale = BitConverter.UInt32BitsToSingle(0x40000000);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The 0x00638584 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638584)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISwitchBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006385A8 destructor: stores <see cref="Vtable"/> and runs the field entity destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006385A8)]
	public static void Destroy(uint instance, INativeMemory memory, ISwitchBlastHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x00638688 factory (cdecl, one argument): allocates the object, constructs it under the parent global and returns it, or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x00638688)]
	public static uint Create(uint spawn, INativeMemory memory, ISwitchBlastHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00638704 constructor (thiscall, two arguments, ret 8): runs the field entity constructor, stores the vtable and type name,
	/// applies the spawn record through vtable slot 5, runs <see cref="Initialize"/> and clears the latch (+0xA6) and delay (+0xA8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00638704)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISwitchBlastHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		Initialize(instance, memory);
		memory.WriteByte(instance + LatchOffset, 0);
		memory.WriteUInt32(instance + DelayOffset, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00638788 spawn-parameter setup: squares the range at +0x68 into +0x94, derives the blast strength (+0x98) from the strength
	/// seed global and the scale at +0x6C, copies +0x70 to +0x90, and clamps the variant byte (+0x5C, 0x15 and up become 0), the two flag ids
	/// (+0x84, +0x88 at 0x100 and up become 0xFFFF) and the repeat switch (+0x8C to 0 or 1).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00638788)]
	public static void Initialize(uint instance, INativeMemory memory)
	{
		int seed = unchecked((int)memory.ReadUInt32(StrengthSeedGlobal));
		byte variant = memory.ReadByte(instance + 0x5C);
		double range = ReadSingle(memory, instance + 0x68);
		WriteSingle(memory, instance + RangeSquaredOffset, (float)(range * range));
		seed = unchecked(seed + 1);
		WriteSingle(memory, instance + HitStrengthOffset, (float)((double)seed * StrengthScale * ReadSingle(memory, instance + 0x6C)));
		memory.WriteUInt32(instance + 0x90, memory.ReadUInt32(instance + 0x70));
		memory.WriteByte(instance + VariantOffset, variant >= 0x15 ? (byte)0 : variant);
		memory.WriteUInt32(instance + FiredOffset, 0);
		ushort trigger = memory.ReadUInt16(instance + 0x84);
		memory.WriteUInt16(instance + TriggerFlagOffset, trigger >= 0x100 ? (ushort)0xFFFF : trigger);
		ushort release = memory.ReadUInt16(instance + 0x88);
		memory.WriteUInt16(instance + ReleaseFlagOffset, release >= 0x100 ? (ushort)0xFFFF : release);
		memory.WriteUInt16(instance + 0xA4, memory.ReadUInt16(instance + 0x8C) >= 1 ? (ushort)1 : (ushort)0);
	}

	/// <summary>
	/// The 0x00638844 update (vtable slot 1): counts the delay down; unless it already fired once without a repeat, a set release flag
	/// clears the latch, and a trigger flag that just turned on hits every entity in range (vtable slot 24 with the strength) and plays the
	/// effect of the variant (+0xA7), then marks the object fired and latched.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638844)]
	public static void Update(uint instance, INativeMemory memory, ISwitchBlastHost host)
	{
		int delay = unchecked((int)memory.ReadUInt32(instance + DelayOffset));
		if (delay > 0)
			memory.WriteUInt32(instance + DelayOffset, unchecked((uint)(delay - 1)));
		if (memory.ReadUInt16(instance + 0xA4) == 0 && memory.ReadUInt32(instance + FiredOffset) == 1)
			return;
		uint release = memory.ReadUInt16(instance + ReleaseFlagOffset);
		if (release <= 0x100 && (byte)host.GetSwitchFlag(release) == 1)
		{
			memory.WriteByte(instance + LatchOffset, 0);
			return;
		}
		uint trigger = memory.ReadUInt16(instance + TriggerFlagOffset);
		if (trigger > 0x100)
			return;
		byte state = (byte)host.GetSwitchFlag(trigger);
		if (state != 1 || memory.ReadByte(instance + LatchOffset) != 0)
		{
			memory.WriteByte(instance + LatchOffset, state);
			return;
		}
		Blast(instance, memory, host);
		memory.WriteByte(instance + LatchOffset, state);
	}

	private static void Blast(uint instance, INativeMemory memory, ISwitchBlastHost host)
	{
		float rangeSquared = ReadSingle(memory, instance + RangeSquaredOffset);
		uint players = memory.ReadUInt32(PlayerCountGlobal);
		for (uint index = 0; index != players; index++)
		{
			uint entity = host.GetEntityPart((ushort)index, 0);
			if (entity == 0 || memory.ReadUInt32(entity + 0x3F0) != memory.ReadUInt32(AreaGlobal))
				continue;
			if (!(host.Distance(entity + 0x38, instance + 0x38) >= rangeSquared))
				Hit(entity, instance, memory, host);
		}
		uint end = unchecked(memory.ReadUInt32(BlockCountGlobal) + players);
		for (uint id = players; id != end; id++)
		{
			uint block = host.FindEntity((ushort)id);
			if (block == 0)
				continue;
			uint cursor = memory.ReadUInt32(block + 0xA4);
			if (memory.ReadUInt32(block + 0xA8) == 0)
				continue;
			uint part = 0;
			do
			{
				if (!(host.Distance(cursor + 0x1C, instance + 0x38) >= rangeSquared))
				{
					uint entity = host.GetEntityPart((ushort)id, (short)part);
					if (entity != 0)
						Hit(entity, instance, memory, host);
				}
				part++;
				cursor = unchecked(cursor + 0x2C);
			}
			while (part != memory.ReadUInt32(block + 0xA8));
		}
		PlayVariant(instance, memory, host);
	}

	private static void Hit(uint entity, uint instance, INativeMemory memory, ISwitchBlastHost host) =>
		host.CallVirtual(entity, memory.ReadUInt32(memory.ReadUInt32(entity) + HitSlot),
			[instance, 0, memory.ReadUInt32(instance + HitStrengthOffset), 0, 0xFFFFFFFF, 0xFFFFFFFF]);

	private static void PlayVariant(uint instance, INativeMemory memory, ISwitchBlastHost host)
	{
		uint variant = memory.ReadByte(instance + VariantOffset);
		switch (variant)
		{
			case 0:
				host.StartEffect(instance + 0x38, 0x45, 0x40);
				host.StartEffect(instance + 0x38, 0x189, 0x40);
				host.RunEffectCode(2);
				host.PlaySound(0x35, instance + 0x38, 0, 0);
				break;
			case 1:
				host.RunEffectCode(2);
				break;
			case 2:
				if (memory.ReadUInt32(instance + DelayOffset) == 0)
				{
					uint lifted = BitConverter.SingleToUInt32Bits((float)((double)EffectLift + ReadSingle(memory, instance + 0x3C)));
					uint[] position = [memory.ReadUInt32(instance + 0x38), lifted, memory.ReadUInt32(instance + 0x40)];
					host.StartEffectAtVector(position, 0x1A6, 0x40);
					host.StartEffectAtVector(position, 0x1A7, 0x40);
					memory.WriteUInt32(instance + DelayOffset, 0x3C);
				}
				break;
			default:
				if (variant <= 0x14 && memory.ReadUInt32(instance + 0x18) == 0)
					SwitchBlastEffectLink.Create(instance, memory.ReadUInt16(instance + ReleaseFlagOffset), memory.ReadUInt16(instance + TriggerFlagOffset),
						variant - 3, memory.ReadUInt32(instance + 0x90), memory, host);
				break;
		}
		memory.WriteUInt32(instance + FiredOffset, 1);
	}

	/// <summary>The 0x00638ED8 constant setup: stores the tuning floats 1, 8 and 1.5 in <see cref="ParameterOne"/>, <see cref="ParameterTwo"/> and <see cref="ParameterThree"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00638ED8)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(ParameterOne, 0x3F800000);
		memory.WriteUInt32(ParameterTwo, 0x41000000);
		memory.WriteUInt32(ParameterThree, 0x3FC00000);
	}
}

/// <summary>
/// The effect link a <see cref="SwitchBlastTrapObject"/> spawns for its later variants, vtable <c>0x00B2CE9C</c> (object size <c>0x30</c>): it
/// keeps one effect record alive at the blast position and shows or hides it by distance until a switch releases it.
/// </summary>
public static class SwitchBlastEffectLink
{
	/// <summary>The vtable of the link.</summary>
	public const uint Vtable = 0x00B2CE9C;

	/// <summary>The size of the link.</summary>
	public const int Size = 0x30;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6744;

	/// <summary>The global holding the player slot whose distance decides the visibility.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The global holding the camera record the distances are measured to (position at +0x178).</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The table of the effect ids by kind (18 entries).</summary>
	public static ReadOnlySpan<uint> EffectIds => [0x84, 0x95, 0xAF, 0xC4, 0xCF, 0xDF, 0xE1, 0x173, 0x1AE, 0x22, 0x45, 0xE8, 0x14C, 0x14D, 0x19C, 0xC8, 0xF4, 0x1C4];

	/// <summary>The table of the effect height offsets by kind (18 entries, raw dwords).</summary>
	public static ReadOnlySpan<uint> EffectHeights => [0x8000, 0, 0x8000, 0x8000, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

	private static readonly float WideScale = BitConverter.UInt32BitsToSingle(0x3FA00000);

	/// <summary>The 0x006385F8 deleting destructor (vtable slot 0): runs <see cref="Destroy"/>, then frees the link when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The link.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006385F8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISwitchBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0063861C destructor: stores <see cref="Vtable"/>, marks the held effect record for release and clears it, then runs the task object destructor.</summary>
	/// <param name="instance">The link.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063861C)]
	public static void Destroy(uint instance, INativeMemory memory, ISwitchBlastHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, 0x20, memory);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The 0x00638B4C factory (cdecl, five arguments): allocates the link and constructs it with <see cref="Construct"/>; returns the link, or zero
	/// when the allocation failed.
	/// </summary>
	/// <param name="owner">The blast object.</param>
	/// <param name="releaseFlag">The release switch flag.</param>
	/// <param name="triggerFlag">The trigger switch flag.</param>
	/// <param name="kind">The effect kind.</param>
	/// <param name="scale">The effect scale (float bits).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The link, or zero.</returns>
	[Original(0x00638B4C)]
	public static uint Create(uint owner, uint releaseFlag, uint triggerFlag, uint kind, uint scale, INativeMemory memory, ISwitchBlastHost host)
	{
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		return Construct(instance, owner, (ushort)releaseFlag, (ushort)triggerFlag, kind, scale, memory, host);
	}

	/// <summary>
	/// The 0x00638BC8 constructor (thiscall, five arguments, ret 0x14): runs the task object constructor under the owner, stores the vtable, type
	/// name, the two switch flags (+0x1C, +0x1E) and the owner's position (+0x24..), then for a kind below 0x12 creates the effect record
	/// from the kind tables and scales it (kind 10 by 1.25) into its words +0x44 and +0x48. Returns the link.
	/// </summary>
	/// <param name="instance">The link.</param>
	/// <param name="owner">The blast object.</param>
	/// <param name="releaseFlag">The release switch flag.</param>
	/// <param name="triggerFlag">The trigger switch flag.</param>
	/// <param name="kind">The effect kind.</param>
	/// <param name="scale">The effect scale (float bits).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The link.</returns>
	[Original(0x00638BC8)]
	public static uint Construct(uint instance, uint owner, ushort releaseFlag, ushort triggerFlag, uint kind, uint scale, INativeMemory memory, ISwitchBlastHost host)
	{
		host.ConstructBase(instance, owner);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 0x10));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		memory.WriteUInt32(instance + 0x20, 0);
		memory.WriteUInt16(instance + 0x1C, releaseFlag);
		memory.WriteUInt16(instance + 0x1E, triggerFlag);
		memory.WriteUInt32(instance + 0x24, memory.ReadUInt32(owner + 0x38));
		memory.WriteUInt32(instance + 0x28, memory.ReadUInt32(owner + 0x3C));
		memory.WriteUInt32(instance + 0x2C, memory.ReadUInt32(owner + 0x40));
		if (kind >= 0x12)
			return instance;
		uint effect = host.CreateEffectRecord(instance + 0x24, [0, 0, EffectHeights[(int)kind]], EffectIds[(int)kind], 0x40);
		memory.WriteUInt32(instance + 0x20, effect);
		if (effect == 0)
			return instance;
		if (kind == 0xA)
		{
			uint scaled = BitConverter.SingleToUInt32Bits((float)((double)BitConverter.UInt32BitsToSingle(scale) * WideScale));
			memory.WriteUInt32(effect + 0x44, scaled);
			memory.WriteUInt32(effect + 0x48, scaled);
		}
		else
		{
			memory.WriteUInt32(effect + 0x44, scale);
			memory.WriteUInt32(effect + 0x48, scale);
		}
		return instance;
	}

	/// <summary>
	/// The 0x00638E1C update (vtable slot 1): marks the link released when the release switch (+0x1C) is on or the trigger switch (+0x1E) is off;
	/// otherwise shows the held effect record while the player is no farther than twice the link's own distance from the camera, and hides it beyond.
	/// </summary>
	/// <param name="instance">The link.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00638E1C)]
	public static void Update(uint instance, INativeMemory memory, ISwitchBlastHost host)
	{
		if ((byte)host.GetSwitchFlag(memory.ReadUInt16(instance + 0x1C)) == 1 || (byte)host.GetSwitchFlag(memory.ReadUInt16(instance + 0x1E)) == 0)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
			return;
		}
		uint effect = memory.ReadUInt32(instance + 0x20);
		if (effect == 0)
			return;
		uint player = host.GetPlayer(memory.ReadUInt32(PlayerSlotGlobal));
		if (player == 0)
			return;
		uint camera = memory.ReadUInt32(CameraGlobal);
		if (camera == 0)
			return;
		float playerDistance = host.Distance(player + 0x38, camera + 0x178);
		float ownDistance = host.Distance(instance + 0x24, camera + 0x178);
		if ((double)playerDistance > (double)ownDistance + ownDistance)
			host.HideEffectRecord(effect);
		else
			host.ShowEffectRecord(effect);
	}
}
