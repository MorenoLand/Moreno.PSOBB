using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the three area sound emitter classes: the proximity emitter (vtable <c>0x00B32748</c>), the ramp emitter (<c>0x00B32774</c>) and the
/// steady emitter (<c>0x00B327A0</c>), which share the field entity base and the per-area sound table at <see cref="AreaSoundEmitterObjects.AreaRows"/>.
/// </summary>
public interface IAreaSoundEmitterHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the destructor of the field entity the emitters derive from (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldEntity(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructFieldEntity(uint instance, uint parent);

	/// <summary>0x007BA33C: applies the set data record to the object; the original calls it through the vtable slot at +0x14 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="setData">The set data record.</param>
	void ApplySetData(uint instance, uint setData);

	/// <summary>0x00807AC0: the current area id (cdecl, no arguments).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x006DC358: the build mode (cdecl, no arguments); the emitters only care whether it is 1.</summary>
	/// <returns>The build mode.</returns>
	uint GetBuildMode();

	/// <summary>0x008144B0: plays a sound for an object (cdecl, five arguments: sound, object, position record or zero, a value, a mode).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="instance">The object's address.</param>
	/// <param name="position">The position record, or zero.</param>
	/// <param name="value">The fourth argument.</param>
	/// <param name="mode">The fifth argument.</param>
	void PlayObjectSound(uint sound, uint instance, uint position, uint value, uint mode);

	/// <summary>0x0078EA2C: the squared distance between two position records (cdecl, two arguments; the result is the double in <c>st0</c>).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	double DistanceSquared(uint first, uint second);

	/// <summary>0x0078EA50: the squared distance between two position records in the horizontal plane (cdecl, two arguments; the result is the double in <c>st0</c>).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared horizontal distance.</returns>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x0082E900: the absolute value of a float passed as a raw dword (cdecl, one argument, ret 4; the result is the float in <c>st0</c>).</summary>
	/// <param name="valueBits">The bits of the float.</param>
	/// <returns>The absolute value.</returns>
	float AbsoluteValue(uint valueBits);
}

/// <summary>
/// The three area sound emitter classes. Each object picks a (sound id, mode) pair from the table of the current area by the index at +0x84 and a pan from
/// the raw value at +0x88; the proximity emitter plays it while the listener is inside its radius, the ramp emitter ramps a volume up and down with the
/// listener's distance and the steady emitter plays it with a fixed value.
/// </summary>
public static class AreaSoundEmitterObjects
{
	/// <summary>The vtable of the proximity emitter.</summary>
	public const uint ProximityVtable = 0x00B32748;

	/// <summary>The vtable of the ramp emitter.</summary>
	public const uint RampVtable = 0x00B32774;

	/// <summary>The vtable of the steady emitter.</summary>
	public const uint SteadyVtable = 0x00B327A0;

	/// <summary>The class id the proximity emitter stores at +4.</summary>
	public const uint ProximityClassGlobal = 0x009C7E44;

	/// <summary>The class id the ramp emitter stores at +4.</summary>
	public const uint RampClassGlobal = 0x009C7E48;

	/// <summary>The class id the steady emitter stores at +4.</summary>
	public const uint SteadyClassGlobal = 0x009C7E4C;

	/// <summary>The task list the factories construct under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The listener object; its position record sits at +0x178.</summary>
	public const uint ListenerGlobal = 0x00A48A54;

	/// <summary>The offset of the listener's position record.</summary>
	public const uint ListenerPositionOffset = 0x178;

	/// <summary>The per-area rows: a pointer to the (sound, mode) entries and their count, eight bytes per area.</summary>
	public const uint AreaRows = 0x00937FC0;

	/// <summary>The offset of the position record of an emitter.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the entry index.</summary>
	public const uint IndexOffset = 0x84;

	/// <summary>The offset of the raw pan value.</summary>
	public const uint RawPanOffset = 0x88;

	/// <summary>The offset of the raw float from the spawn data (the volume source of the ramp emitter).</summary>
	public const uint RawValueOffset = 0x6C;

	/// <summary>The offset of the raw radius from the spawn data.</summary>
	public const uint RawRadiusOffset = 0x70;

	/// <summary>The radius the proximity and ramp emitters use when the spawn data holds none above the constant (200.0).</summary>
	public const uint DefaultRadius = 0x43480000;

	/// <summary>The float the proximity emitter's radius must exceed to be used.</summary>
	public const uint ProximityRadiusFloor = 0x00938168;

	/// <summary>The float the ramp emitter's radius must exceed to be used.</summary>
	public const uint RampRadiusFloor = 0x00938158;

	/// <summary>The float the ramp emitter's volume does not drop below while it ramps down.</summary>
	public const uint RampVolumeFloor = 0x00938160;

	/// <summary>The lower bound of the steady emitter's value.</summary>
	public const uint SteadyLowerBound = 0x0093814C;

	/// <summary>The upper bound of the steady emitter's value.</summary>
	public const uint SteadyUpperBound = 0x00938148;

	/// <summary>The size of the proximity emitter.</summary>
	public const int ProximitySize = 0xA0;

	/// <summary>The size of the ramp emitter.</summary>
	public const int RampSize = 0xA8;

	/// <summary>The size of the steady emitter.</summary>
	public const int SteadySize = 0x9C;

	/// <summary>The offset of the proximity emitter's trigger radius.</summary>
	public const uint ProximityRadiusOffset = 0x90;

	/// <summary>The offset of the proximity emitter's pan.</summary>
	public const uint ProximityPanOffset = 0x94;

	/// <summary>The offset of the proximity emitter's sound.</summary>
	public const uint ProximitySoundOffset = 0x98;

	/// <summary>The offset of the proximity emitter's mode.</summary>
	public const uint ProximityModeOffset = 0x9C;

	/// <summary>The offset of the ramp emitter's pan.</summary>
	public const uint RampPanOffset = 0x90;

	/// <summary>The offset of the ramp emitter's volume maximum (an integer) .</summary>
	public const uint RampMaximumOffset = 0x90;

	/// <summary>The offset of the ramp emitter's current volume.</summary>
	public const uint RampVolumeOffset = 0x94;

	/// <summary>The offset of the ramp emitter's volume step.</summary>
	public const uint RampStepOffset = 0x98;

	/// <summary>The offset of the ramp emitter's sound.</summary>
	public const uint RampSoundOffset = 0x9C;

	/// <summary>The offset of the ramp emitter's mode.</summary>
	public const uint RampModeOffset = 0xA0;

	/// <summary>The offset of the ramp emitter's trigger radius.</summary>
	public const uint RampRadiusOffset = 0xA4;

	/// <summary>The offset of the steady emitter's value.</summary>
	public const uint SteadyValueOffset = 0x90;

	/// <summary>The offset of the steady emitter's sound.</summary>
	public const uint SteadySoundOffset = 0x94;

	/// <summary>The offset of the steady emitter's mode.</summary>
	public const uint SteadyModeOffset = 0x98;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static void SetFlagWord(INativeMemory memory, uint instance, ushort bits) =>
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | bits));

	private static uint AreaRow(uint area) => unchecked(AreaRows + area * 8);

	/// <summary>The entry index of an object clamped to its area's count; the original asks for the area again after each read of the table.</summary>
	private static int ClampedIndex(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		int index = unchecked((int)memory.ReadUInt32(instance + IndexOffset));
		if (index < 0)
			return 0;
		int last = unchecked((int)memory.ReadUInt32(AreaRow(host.GetAreaId()) + 4) - 1);
		if (index < last)
			return index;
		return unchecked((int)memory.ReadUInt32(AreaRow(host.GetAreaId()) + 4) - 1);
	}

	private static uint EntryAddress(uint table, int index) => unchecked(table + (uint)index * 8);

	/// <summary>The pan clamped to -127..127.</summary>
	private static uint ClampedPan(uint instance, INativeMemory memory) =>
		unchecked((uint)Math.Clamp((int)memory.ReadUInt32(instance + RawPanOffset), -127, 127));

	private static uint RadiusOrDefault(uint instance, uint floorConstant, INativeMemory memory)
	{
		uint radius = memory.ReadUInt32(instance + RawRadiusOffset);
		return (double)BitConverter.UInt32BitsToSingle(radius) > Single(memory, floorConstant) ? radius : DefaultRadius;
	}

	private static void PlayEntry(uint instance, uint sound, uint mode, double value, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		if (mode == 1)
			host.PlayObjectSound(sound, instance, instance + PositionOffset, 0, 0);
		else if (mode == 2)
			host.PlayObjectSound(sound, instance, 0, unchecked((uint)FloatingPointMath.TruncateToInt32(value)), 2);
	}

	private static uint Construct(uint instance, uint parent, uint setData, uint vtable, uint classGlobal, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		host.ConstructFieldEntity(instance, parent);
		memory.WriteUInt32(instance, vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(classGlobal));
		host.ApplySetData(instance, setData);
		return instance;
	}

	private static void DestroyWith(uint instance, uint vtable, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, vtable);
		host.DestroyFieldEntity(instance);
	}

	// The proximity emitter.

	/// <summary>The 0x00659340 deleting destructor of the proximity emitter (thiscall, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659340)]
	public static void DeletingDestroyProximity(uint instance, int flags, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyProximity(address, memory, host), host);
	}

	/// <summary>The 0x00659364 destructor of the proximity emitter: stores its vtable and runs the field entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659364)]
	public static void DestroyProximity(uint instance, INativeMemory memory, IAreaSoundEmitterHost host) => DestroyWith(instance, ProximityVtable, memory, host);

	/// <summary>
	/// The 0x00659514 range test (thiscall, one float argument, ret 4): true when the squared distance from the listener to the object is not at least
	/// <paramref name="radiusSquared"/> (a NaN distance counts as inside).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="radiusSquared">The squared radius.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the listener is inside.</returns>
	[Original(0x00659514)]
	public static bool IsListenerInside(uint instance, float radiusSquared, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double distance = host.DistanceSquared(unchecked(memory.ReadUInt32(ListenerGlobal) + ListenerPositionOffset), instance + PositionOffset);
		return !(distance >= radiusSquared);
	}

	/// <summary>
	/// The 0x00659544 sound filter (ret 4): false only when the build mode is 1, the area is 2 and the sound id is 0x425 or 0x426.
	/// </summary>
	/// <param name="sound">The sound id (signed).</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the sound may play.</returns>
	[Original(0x00659544)]
	public static bool IsSoundAudible(uint sound, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetBuildMode() != 1)
			return true;
		if (host.GetAreaId() != 2)
			return true;
		int signed = unchecked((int)sound);
		return signed < 0x425 || signed > 0x426;
	}

	/// <summary>
	/// The 0x0065957C initializer: takes the sound and mode of the clamped entry of the current area's table, the radius (or 200.0) and the clamped pan; without a
	/// table for the area it only sets bit 0 of the flag word at +8.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the area had a table.</returns>
	[Original(0x0065957C)]
	public static bool InitializeProximity(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint table = memory.ReadUInt32(AreaRow(host.GetAreaId()));
		if (table == 0)
		{
			SetFlagWord(memory, instance, 1);
			return false;
		}

		int index = ClampedIndex(instance, memory, host);
		memory.WriteUInt32(instance + IndexOffset, unchecked((uint)index));
		uint entry = EntryAddress(table, index);
		memory.WriteUInt32(instance + ProximitySoundOffset, memory.ReadUInt32(entry));
		memory.WriteUInt32(instance + ProximityModeOffset, memory.ReadUInt32(entry + 4));
		memory.WriteUInt32(instance + ProximityRadiusOffset, RadiusOrDefault(instance, ProximityRadiusFloor, memory));
		memory.WriteUInt32(instance + ProximityPanOffset, ClampedPan(instance, memory));
		return true;
	}

	/// <summary>
	/// The 0x00659648 factory (cdecl, one argument; not in functions.tsv): unless the build mode is 1, allocates <see cref="ProximitySize"/> bytes and constructs
	/// the emitter under <see cref="ParentGlobal"/>.
	/// </summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00659648)]
	public static uint CreateProximity(uint setData, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetBuildMode() == 1)
			return 0;
		uint instance = host.Allocate(ProximitySize);
		if (instance == 0)
			return 0;
		ConstructProximity(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>The 0x006596E0 constructor of the proximity emitter (ret 8): field entity base, vtable, class id, set data, initializer, then bit 4 of the flag word.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006596E0)]
	public static uint ConstructProximity(uint instance, uint parent, uint setData, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Construct(instance, parent, setData, ProximityVtable, ProximityClassGlobal, memory, host);
		InitializeProximity(instance, memory, host);
		SetFlagWord(memory, instance, 0x10);
		return instance;
	}

	/// <summary>
	/// The 0x0065949C step of the proximity emitter (vtable slot 1): while the listener is inside the squared radius at +0x90 and the sound is audible, plays the
	/// sound at +0x98 by the mode at +0x9C (1: at the position, 2: with the pan at +0x94).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065949C)]
	public static void StepProximity(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float radius = Single(memory, instance + ProximityRadiusOffset);
		if (!IsListenerInside(instance, (float)((double)radius * radius), memory, host))
			return;
		uint sound = memory.ReadUInt32(instance + ProximitySoundOffset);
		if (!IsSoundAudible(sound, host))
			return;
		uint mode = memory.ReadUInt32(instance + ProximityModeOffset);
		if (mode == 1)
			host.PlayObjectSound(sound, instance, instance + PositionOffset, 0, 0);
		else if (mode == 2)
			host.PlayObjectSound(sound, instance, instance + PositionOffset, memory.ReadUInt32(instance + ProximityPanOffset), 2);
	}

	// The ramp emitter.

	/// <summary>The 0x006593B4 deleting destructor of the ramp emitter (thiscall, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006593B4)]
	public static void DeletingDestroyRamp(uint instance, int flags, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroyRamp(address, memory, host), host);
	}

	/// <summary>The 0x006593D8 destructor of the ramp emitter: stores its vtable and runs the field entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006593D8)]
	public static void DestroyRamp(uint instance, INativeMemory memory, IAreaSoundEmitterHost host) => DestroyWith(instance, RampVtable, memory, host);

	/// <summary>
	/// The 0x006598E0 initializer of the ramp emitter: like <see cref="InitializeProximity"/> with the entry going to +0x9C and +0xA0 (both -1 without a table, and
	/// the index at +0x84 untouched), the volume step <c>|+0x6C|</c> at +0x98, the radius at +0xA4 and the clamped pan at +0x90.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the area had a table.</returns>
	[Original(0x006598E0)]
	public static bool InitializeRamp(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool found = true;
		uint table = memory.ReadUInt32(AreaRow(host.GetAreaId()));
		if (table == 0)
		{
			memory.WriteUInt32(instance + RampSoundOffset, 0xFFFFFFFF);
			memory.WriteUInt32(instance + RampModeOffset, 0xFFFFFFFF);
			found = false;
		}
		else
		{
			int index = ClampedIndex(instance, memory, host);
			memory.WriteUInt32(instance + IndexOffset, unchecked((uint)index));
			uint entry = EntryAddress(table, index);
			memory.WriteUInt32(instance + RampSoundOffset, memory.ReadUInt32(entry));
			memory.WriteUInt32(instance + RampModeOffset, memory.ReadUInt32(entry + 4));
		}

		WriteSingle(memory, instance + RampStepOffset, host.AbsoluteValue(memory.ReadUInt32(instance + RawValueOffset)));
		memory.WriteUInt32(instance + RampRadiusOffset, RadiusOrDefault(instance, RampRadiusFloor, memory));
		memory.WriteUInt32(instance + RampPanOffset, ClampedPan(instance, memory));
		return found;
	}

	/// <summary>The 0x006599C0 factory of the ramp emitter (cdecl, one argument; not in functions.tsv): like <see cref="CreateProximity"/> with <see cref="RampSize"/> bytes.</summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x006599C0)]
	public static uint CreateRamp(uint setData, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetBuildMode() == 1)
			return 0;
		uint instance = host.Allocate(RampSize);
		if (instance == 0)
			return 0;
		ConstructRamp(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>The 0x00659A58 constructor of the ramp emitter (ret 8): like <see cref="ConstructProximity"/>, then bit 4 of the flag word and the current volume -127.0 at +0x94.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00659A58)]
	public static uint ConstructRamp(uint instance, uint parent, uint setData, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Construct(instance, parent, setData, RampVtable, RampClassGlobal, memory, host);
		InitializeRamp(instance, memory, host);
		memory.WriteUInt32(instance + RampVolumeOffset, 0xC2FE0000);
		SetFlagWord(memory, instance, 0x10);
		return instance;
	}

	/// <summary>
	/// The 0x00659764 step of the ramp emitter (vtable slot 1): inside the squared radius at +0xA4 (horizontal distance from the listener) the volume at +0x94
	/// rises by the step at +0x98 up to the integer maximum at +0x90, outside it falls by the step down to <see cref="RampVolumeFloor"/>; the sound at +0x9C
	/// is then played by the mode at +0xA0 (1: at the position, 2: with the volume truncated to an integer), except when the volume is at the floor.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659764)]
	public static void StepRamp(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double distance = host.PlanarDistanceSquared(unchecked(memory.ReadUInt32(ListenerGlobal) + ListenerPositionOffset), instance + PositionOffset);
		double radius = Single(memory, instance + RampRadiusOffset);
		double volume = Single(memory, instance + RampVolumeOffset);
		double step = Single(memory, instance + RampStepOffset);
		double value;
		if (radius * radius > distance)
		{
			double maximum = unchecked((int)memory.ReadUInt32(instance + RampMaximumOffset));
			double raised = volume + step;
			value = raised > maximum ? maximum : raised;
			WriteSingle(memory, instance + RampVolumeOffset, (float)value);
		}
		else
		{
			double floor = Single(memory, RampVolumeFloor);
			double lowered = volume - step;
			value = lowered > floor ? lowered : floor;
			WriteSingle(memory, instance + RampVolumeOffset, (float)value);
			if (floor >= value)
				return;
		}

		uint mode = memory.ReadUInt32(instance + RampModeOffset);
		if (mode != 0)
			PlayEntry(instance, memory.ReadUInt32(instance + RampSoundOffset), mode, value, memory, host);
	}

	// The steady emitter.

	/// <summary>The 0x00659428 deleting destructor of the steady emitter (thiscall, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659428)]
	public static void DeletingDestroySteady(uint instance, int flags, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => DestroySteady(address, memory, host), host);
	}

	/// <summary>The 0x0065944C destructor of the steady emitter: stores its vtable and runs the field entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065944C)]
	public static void DestroySteady(uint instance, INativeMemory memory, IAreaSoundEmitterHost host) => DestroyWith(instance, SteadyVtable, memory, host);

	/// <summary>
	/// The 0x00659B58 initializer of the steady emitter: the entry goes to +0x94 and +0x98 (both -1 without a table, the index at +0x84 untouched) and the pan
	/// value at +0x88 is clamped to the bounds at <see cref="SteadyLowerBound"/> and <see cref="SteadyUpperBound"/> as a float at +0x90.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>Whether the area had a table.</returns>
	[Original(0x00659B58)]
	public static bool InitializeSteady(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool found = true;
		uint table = memory.ReadUInt32(AreaRow(host.GetAreaId()));
		if (table == 0)
		{
			memory.WriteUInt32(instance + SteadySoundOffset, 0xFFFFFFFF);
			memory.WriteUInt32(instance + SteadyModeOffset, 0xFFFFFFFF);
			found = false;
		}
		else
		{
			int index = ClampedIndex(instance, memory, host);
			memory.WriteUInt32(instance + IndexOffset, unchecked((uint)index));
			uint entry = EntryAddress(table, index);
			memory.WriteUInt32(instance + SteadySoundOffset, memory.ReadUInt32(entry));
			memory.WriteUInt32(instance + SteadyModeOffset, memory.ReadUInt32(entry + 4));
		}

		double pan = unchecked((int)memory.ReadUInt32(instance + RawPanOffset));
		double lower = Single(memory, SteadyLowerBound);
		double result;
		if (lower > pan)
		{
			result = lower;
		}
		else
		{
			double upper = Single(memory, SteadyUpperBound);
			result = upper > pan ? pan : upper;
		}

		WriteSingle(memory, instance + SteadyValueOffset, (float)result);
		return found;
	}

	/// <summary>The 0x00659C14 factory of the steady emitter (cdecl, one argument; not in functions.tsv): like <see cref="CreateProximity"/> with <see cref="SteadySize"/> bytes.</summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00659C14)]
	public static uint CreateSteady(uint setData, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetBuildMode() == 1)
			return 0;
		uint instance = host.Allocate(SteadySize);
		if (instance == 0)
			return 0;
		ConstructSteady(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>The 0x00659CAC constructor of the steady emitter (ret 8): field entity base, vtable, class id, set data and the initializer.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00659CAC)]
	public static uint ConstructSteady(uint instance, uint parent, uint setData, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Construct(instance, parent, setData, SteadyVtable, SteadyClassGlobal, memory, host);
		InitializeSteady(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x00659AE8 step of the steady emitter (vtable slot 1): plays the sound at +0x94 by the mode at +0x98 (1: at the position, 2: with the value at +0x90
	/// truncated to an integer).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659AE8)]
	public static void StepSteady(uint instance, INativeMemory memory, IAreaSoundEmitterHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		PlayEntry(instance, memory.ReadUInt32(instance + SteadySoundOffset), memory.ReadUInt32(instance + SteadyModeOffset), Single(memory, instance + SteadyValueOffset), memory, host);
	}
}
