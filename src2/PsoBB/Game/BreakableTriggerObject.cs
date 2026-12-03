using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;
using PsoBB.Scene;

namespace PsoBB.Game;

/// <summary>The native services the <see cref="BreakableTriggerObject"/> functions call.</summary>
public interface IBreakableTriggerHost
{
	/// <summary>0x00770748: the base constructor (thiscall), given the parent task read from <c>0x00ACA350</c>.</summary>
	void ConstructBase(uint instance, uint parent);

	/// <summary>0x007BA33C (vtable slot 5, called directly): applies the spawn argument (thiscall).</summary>
	void ApplyArgument(uint instance, uint argument);

	/// <summary>0x0077A1F4: the base constructor's finishing step (thiscall).</summary>
	void FinishBaseConstruct(uint instance);

	/// <summary>0x007B9A88: initializes <paramref name="count"/> colliders from <paramref name="table"/> (thiscall).</summary>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B52C4: ors <paramref name="bits"/> into the flags of collider <paramref name="collider"/> (thiscall).</summary>
	void SetColliderFlags(uint instance, int collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall).</summary>
	void ClearColliderFlags(uint instance, int collider, uint bits);

	/// <summary>0x007B4F54: registers the object as a field entity (thiscall).</summary>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x0050B510: spawns effect <paramref name="kind"/> at the position at <paramref name="position"/> (cdecl).</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x00816EEC: whether switch flag <paramref name="flag"/> of the current area is set (cdecl; the low byte of the result is used).</summary>
	byte IsSwitchFlagSet(int flag);

	/// <summary>0x00816DF0: sets switch flag <paramref name="flag"/> of area <paramref name="area"/> (cdecl).</summary>
	void SetSwitchFlag(int flag, int area);

	/// <summary>0x008003E0: broadcasts and dispatches the 0x14-byte subcommand record (thiscall on the record).</summary>
	void Submit(byte[] record);

	/// <summary>0x008173B4: whether the task is not queued for destruction (thiscall on the task).</summary>
	uint IsAlive(uint task);

	/// <summary>0x005CABA4: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	uint Allocate(int size);

	/// <summary>0x006BC800: constructs a quest script thread under <paramref name="holder"/> started at <paramref name="label"/> (thiscall).</summary>
	void ConstructScriptThread(uint thread, uint holder, int label);

	/// <summary>0x008172D4: moves the task under <paramref name="parent"/> (thiscall on the task).</summary>
	void SetParent(uint task, uint parent);

	/// <summary>0x006946A8: shows the object's label (cdecl).</summary>
	void ShowLabel(uint instance, int value);

	/// <summary>0x004F7C84: returns 1 while object updates are suspended.</summary>
	int IsInputLocked();

	/// <summary>0x006401D4: the broken-state step (thiscall).</summary>
	void RunBrokenStep(uint instance);

	/// <summary>0x007B4D18: finds the field entity with id <paramref name="id"/> (cdecl); zero when none.</summary>
	uint FindEntity(int id);

	/// <summary>The entity's vtable slot <c>0x10</c> (<see cref="BreakableTriggerObject.SetState"/> for this class), given the state and a flag.</summary>
	void ApplyState(uint entity, short state, uint flag);
}

/// <summary>
/// The map object whose vtable is <c>0x00B24DC0</c> (constructor <c>0x00612800</c>): a breakable trigger that takes a
/// number of hits (+0x344) from players, optionally only once a switch flag (+0x354) is set, mirrors its state word
/// (+0x32E) into the quest object table at <c>[0xAB02BC]</c>, announces each hit and the break with a 0x91 subcommand
/// record, and on breaking may start a quest script label (+0x34C) in the idle or active script holder. The object is
/// addressed natively through <see cref="INativeMemory"/>.
/// </summary>
public static partial class BreakableTriggerObject
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B24DC0;

	/// <summary>The collider table passed to <c>0x007B9A88</c>.</summary>
	public const uint ColliderTable = 0x009C4820;

	/// <summary>The global holding the quest object table (4 bytes per entry: the state word, then a cleared word).</summary>
	public const uint ObjectTableGlobal = 0x00AB02BC;

	/// <summary>The global holding the parent task handed to the base constructor.</summary>
	public const uint BaseParentGlobal = 0x00ACA350;

	/// <summary>The global holding the task a new script thread is moved under.</summary>
	public const uint ThreadParentGlobal = 0x00ACA384;

	/// <summary>The highest object table index the object writes.</summary>
	public const int LastTableIndex = 0xB9F;

	/// <summary>The size of a quest script thread.</summary>
	public const int ScriptThreadSize = 0x198;

	/// <summary>The subcommand id of the state record.</summary>
	public const byte RecordCommand = 0x91;

	/// <summary>The size of the state record in dwords.</summary>
	public const byte RecordDwords = 5;

	/// <summary>The offset of the entity id word.</summary>
	public const int EntityIdOffset = 0x1C;

	/// <summary>The offset of the position (three floats) the hit effects spawn at.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the float set parameter converted to the required switch flag.</summary>
	public const int RequiredFlagSourceOffset = 0x68;

	/// <summary>The offset of the float set parameter whose sign picks the collider flag call.</summary>
	public const int ColliderSwitchSourceOffset = 0x6C;

	/// <summary>The offset of the float set parameter converted to the switch flag that breaks the object.</summary>
	public const int BreakFlagSourceOffset = 0x70;

	/// <summary>The offset of the set record pointer (the object table index word at +4).</summary>
	public const int SetRecordOffset = 0x80;

	/// <summary>The offset of the integer set parameter giving the hits minus one.</summary>
	public const int HitsSourceOffset = 0x84;

	/// <summary>The offset of the integer set parameter giving the holder choice.</summary>
	public const int HolderChoiceSourceOffset = 0x88;

	/// <summary>The offset of the integer set parameter giving the script label.</summary>
	public const int LabelSourceOffset = 0x8C;

	/// <summary>The offset of the signed state word (0 intact, 1 broken).</summary>
	public const int StateOffset = 0x32E;

	/// <summary>The offset of the float the constructor sets to 500.</summary>
	public const int RangeOffset = 0x33C;

	/// <summary>The offset of the float the constructor sets to 50.</summary>
	public const int RadiusOffset = 0x340;

	/// <summary>The offset of the remaining hits.</summary>
	public const int HitsOffset = 0x344;

	/// <summary>The offset of the holder choice (100..999 picks the idle holder first).</summary>
	public const int HolderChoiceOffset = 0x348;

	/// <summary>The offset of the script label started on breaking (0 none).</summary>
	public const int LabelOffset = 0x34C;

	/// <summary>The offset of the switch flag that breaks the object (-1 none).</summary>
	public const int BreakFlagOffset = 0x350;

	/// <summary>The offset of the switch flag required before hits count (-1 none).</summary>
	public const int RequiredFlagOffset = 0x354;

	/// <summary>The offset of the attacker's signed state word that must be 1.</summary>
	public const int AttackerStateOffset = 0x32C;

	/// <summary>Gets or sets the type-table word at <c>0x009C481C</c> the constructor stores at +4 and the record handler matches.</summary>
	[OriginalGlobal(0x009C481C)]
	public static uint TypeName { get; set; } = 0x00A8EA44;

	/// <summary>
	/// The hit handler <c>0x006123E0</c> (thiscall, one argument): when <paramref name="attacker"/> is a player (entity id
	/// below 4) whose state word at +0x32C is 1, and the required switch flag (+0x354, when in 0..255) is set
	/// (<c>0x00816EEC</c>; when it is not the handler returns at once), counts the hit: with hits left it stores the
	/// decremented count, mirrors the state into the object table and submits a 0x91 record (command 0, the count);
	/// otherwise it breaks the object (<see cref="CheckBreak"/>'s tail) and, for a positive label, starts it in a new
	/// script thread (0x198 bytes, <c>0x006BC800</c>) under the idle holder (<c>0x00A95AA8</c>) when the holder choice is
	/// 100..999 and that holder is alive, else under the active holder (<c>0x00A95AA4</c>) when alive, moving the thread
	/// under <c>[0x00ACA384]</c>. Finally spawns effects 0x1D0 and 1 at the position (<c>0x0050B510</c>). Returns the float
	/// at <c>0x0092FE98</c> (0.0).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="attacker">The attacker's address, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0.0.</returns>
	[Original(0x006123E0)]
	public static float TakeHit(uint instance, uint attacker, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (attacker != 0 && memory.ReadUInt16(attacker + EntityIdOffset) < 4 && unchecked((short)memory.ReadUInt16(attacker + AttackerStateOffset)) == 1)
		{
			int required = ReadInt(memory, instance + RequiredFlagOffset);
			if (required >= 0 && required < 0x100 && host.IsSwitchFlagSet(required & 0xFFFF) == 0)
				return 0.0f;
			int remaining = unchecked(ReadInt(memory, instance + HitsOffset) - 1);
			if (remaining > 0)
			{
				short state = ReadState(memory, instance);
				WriteInt(memory, instance + HitsOffset, remaining);
				StoreTableState(instance, unchecked((ushort)state), memory);
				uint set = memory.ReadUInt32(instance + SetRecordOffset);
				if (set != 0)
					host.Submit(BuildRecord(instance, state, set, 0, unchecked((ushort)ReadInt(memory, instance + HitsOffset)), 0, 0, memory));
			}
			else
			{
				Break(instance, memory, host);
				if (ReadInt(memory, instance + LabelOffset) > 0)
					StartLabel(instance, memory, host);
			}
		}
		host.SpawnEffect(instance + PositionOffset, 0x1D0);
		host.SpawnEffect(instance + PositionOffset, 1);
		return 0.0f;
	}

	/// <summary>The <c>0x006123CC</c> vtable slot <c>0x5C</c> handler (two arguments): runs <see cref="TakeHit"/> with the first and returns the float at <c>0x0092FE9C</c> (0.0).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="attacker">The attacker's address, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0.0.</returns>
	[Original(0x006123CC)]
	public static float TakeHitSlot5C(uint instance, uint attacker, INativeMemory memory, IBreakableTriggerHost host)
	{
		TakeHit(instance, attacker, memory, host);
		return 0.0f;
	}

	/// <summary>The <c>0x00612760</c> vtable slot <c>0x60</c> handler (six arguments): runs <see cref="TakeHit"/> with the first and returns the float at <c>0x0092FE94</c> (0.0).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="attacker">The attacker's address, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0.0.</returns>
	[Original(0x00612760)]
	public static float TakeHitSlot60(uint instance, uint attacker, INativeMemory memory, IBreakableTriggerHost host)
	{
		TakeHit(instance, attacker, memory, host);
		return 0.0f;
	}

	/// <summary>The <c>0x00612774</c> vtable slot <c>0x64</c> handler (two arguments): runs <see cref="TakeHit"/> with the first and returns the float at <c>0x0092FE90</c> (0.0).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="attacker">The attacker's address, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>0.0.</returns>
	[Original(0x00612774)]
	public static float TakeHitSlot64(uint instance, uint attacker, INativeMemory memory, IBreakableTriggerHost host)
	{
		TakeHit(instance, attacker, memory, host);
		return 0.0f;
	}

	/// <summary>
	/// The <c>0x00612800</c> constructor (thiscall, one argument): base constructor under <c>[0x00ACA350]</c>
	/// (<c>0x00770748</c>), <see cref="Vtable"/> and <see cref="TypeName"/>, the spawn argument (<c>0x007BA33C</c>),
	/// <c>0x0077A1F4</c>, bits <c>0x60000000</c> in the flags at +0x30, the colliders from <see cref="ColliderTable"/>,
	/// collider flags <c>0x718</c> (<c>0x007B52C4</c>), field entity registration, 500.0 at +0x33C, state 0, 50.0 at
	/// +0x340, then <see cref="Configure"/>. Returns the object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00612800)]
	public static uint Construct(uint instance, uint argument, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, memory.ReadUInt32(BaseParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, TypeName);
		host.ApplyArgument(instance, argument);
		host.FinishBaseConstruct(instance);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x60000000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.SetColliderFlags(instance, 0, 0x718);
		host.RegisterFieldEntity(instance);
		memory.WriteUInt32(instance + RangeOffset, 0x43FA0000);
		memory.WriteUInt16(instance + StateOffset, 0);
		memory.WriteUInt32(instance + RadiusOffset, 0x42480000);
		Configure(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x006128D0</c> set-parameter conversion: hits = the integer at +0x84 plus one (wrapping) clamped to
	/// 1..256, holder choice and label = the integers at +0x88 and +0x8C clamped below at 0, required flag = the float
	/// at +0x68 truncated (-1 unless in 0..255); sets collider flags <c>0x8000000</c> (<c>0x007B52C4</c>) when the float
	/// at +0x6C is below 0 or NaN, else clears them (<c>0x007B52EC</c>); the break flag is the float at +0x70 truncated
	/// (-1 unless in 0..255) when the label is 0, else -1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006128D0)]
	public static void Configure(uint instance, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int hits = unchecked(ReadInt(memory, instance + HitsSourceOffset) + 1);
		if (hits >= 0x100)
			hits = 0x100;
		if (hits <= 1)
			hits = 1;
		WriteInt(memory, instance + HitsOffset, hits);
		int choice = ReadInt(memory, instance + HolderChoiceSourceOffset);
		WriteInt(memory, instance + HolderChoiceOffset, choice > 0 ? choice : 0);
		int label = ReadInt(memory, instance + LabelSourceOffset);
		int required = FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + RequiredFlagSourceOffset));
		WriteInt(memory, instance + LabelOffset, label > 0 ? label : 0);
		WriteInt(memory, instance + RequiredFlagOffset, required >= 0 && required < 0x100 ? required : -1);
		if (ReadSingle(memory, instance + ColliderSwitchSourceOffset) >= 0.0f)
			host.ClearColliderFlags(instance, 0, 0x8000000);
		else
			host.SetColliderFlags(instance, 0, 0x8000000);
		int breakFlag = -1;
		if (ReadInt(memory, instance + LabelOffset) == 0)
		{
			int value = FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + BreakFlagSourceOffset));
			if (value >= 0 && value < 0x100)
				breakFlag = value;
		}
		WriteInt(memory, instance + BreakFlagOffset, breakFlag);
	}

	/// <summary>
	/// The <c>0x006129F4</c> update: nothing while <c>0x004F7C84</c> returns 1; in state 1 runs the broken step
	/// (<c>0x006401D4</c>); otherwise resets any other state to 0 and runs <see cref="CheckBreak"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006129F4)]
	public static void Update(uint instance, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsInputLocked() == 1)
			return;
		short state = ReadState(memory, instance);
		if (state == 1)
		{
			host.RunBrokenStep(instance);
			return;
		}
		if (state != 0)
			memory.WriteUInt16(instance + StateOffset, 0);
		CheckBreak(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x00612A2C</c> break check: returns unless the required flag (+0x354, when in 0..255) reads exactly 1
	/// (<c>0x00816EEC</c>); shows the label (<c>0x006946A8</c> with -1); with hits left returns unless the label is 0
	/// and the break flag (+0x350, 0..255) reads exactly 1. Then breaks: clears the hits, mirrors the state into the
	/// object table and, with a set record, submits a 0x91 record (command 1, count 0, the break flag with a valid
	/// byte of 1 when the label is 0 and the flag is not negative).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612A2C)]
	public static void CheckBreak(uint instance, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int required = ReadInt(memory, instance + RequiredFlagOffset);
		if (required >= 0 && required < 0x100 && host.IsSwitchFlagSet(required & 0xFFFF) != 1)
			return;
		host.ShowLabel(instance, -1);
		if (ReadInt(memory, instance + HitsOffset) > 0)
		{
			if (ReadInt(memory, instance + LabelOffset) != 0)
				return;
			int breakFlag = ReadInt(memory, instance + BreakFlagOffset);
			if (breakFlag < 0 || breakFlag >= 0x100 || host.IsSwitchFlagSet(breakFlag & 0xFFFF) != 1)
				return;
		}
		Break(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x00612B6C</c> state setter (vtable slot <c>0x10</c>, thiscall, two arguments): takes the state from the
	/// word at <paramref name="message"/> (storing it) or, for a zero message, from the object; state 1 clears the hits
	/// and, with a non-zero <paramref name="flag"/>, hides the object (<see cref="Hide"/>); any state other than 0 and 1
	/// is reset to 0; the resulting state is mirrored into the object table.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="message">The address of the state word, or zero.</param>
	/// <param name="flag">Non-zero to hide a broken object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612B6C)]
	public static void SetState(uint instance, uint message, uint flag, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int value;
		if (message != 0)
		{
			value = unchecked((short)memory.ReadUInt16(message));
			memory.WriteUInt16(instance + StateOffset, unchecked((ushort)value));
		}
		else
		{
			value = ReadState(memory, instance);
		}
		if (value == 1)
		{
			WriteInt(memory, instance + HitsOffset, 0);
			if (flag != 0)
			{
				Hide(instance, host);
				value = ReadState(memory, instance);
			}
		}
		else if (value != 0)
		{
			value = 0;
			memory.WriteUInt16(instance + StateOffset, 0);
		}
		StoreTableState(instance, unchecked((ushort)value), memory);
	}

	/// <summary>The <c>0x00612BF0</c> hide: clears collider flag bit 0 of collider 0 (<c>0x007B52EC</c> with <c>(0, 1)</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612BF0)]
	public static void Hide(uint instance, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ClearColliderFlags(instance, 0, 1);
	}

	/// <summary>
	/// The <c>0x00612BFC</c> 0x91 record handler (cdecl): for an entity id of at least <c>0x4000</c> (not
	/// <c>0xFFFF</c>) looks the entity up (<c>0x007B4D18</c>). Without one, stores the record's state word into the object
	/// table entry named by the low word of the index at +8 (when not above 0xB9F; the entry's second word is rewritten
	/// with the value read through the full 32-bit index). An entity of this type takes the record: command 0 resets a
	/// state other than 0/1 to 0 and lowers the hits to the count at +0xE, command 1 sets state 1 and hides it; then the
	/// state goes through vtable slot <c>0x10</c> with flag 0. Finally, with the byte at +0x12 equal to 1, a flag word
	/// below 0x100 and a signed area byte below 0x12, sets that switch flag (<c>0x00816DF0</c>).
	/// </summary>
	/// <param name="record">The record's address, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00612BFC)]
	public static void HandleRecord(uint record, INativeMemory memory, IBreakableTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (record == 0)
			return;
		int id = memory.ReadUInt16(record + 2);
		if (id == 0xFFFF || id < 0x4000)
			return;
		uint entity = host.FindEntity(id);
		if (entity == 0)
		{
			uint table = memory.ReadUInt32(ObjectTableGlobal);
			uint index = memory.ReadUInt32(record + 8);
			ushort kept = memory.ReadUInt16(unchecked(table + index * 4 + 2));
			uint state = memory.ReadUInt32(record + 4);
			int slot = unchecked((short)index);
			if (slot <= LastTableIndex)
			{
				uint address = unchecked(table + (uint)(slot * 4));
				memory.WriteUInt16(address, unchecked((ushort)state));
				memory.WriteUInt16(address + 2, kept);
			}
		}
		else if (memory.ReadUInt32(entity + 4) == TypeName)
		{
			int command = memory.ReadUInt16(record + 0xC);
			short value;
			if (command == 0)
			{
				short mode = ReadState(memory, entity);
				if (mode == 1)
				{
					value = 1;
				}
				else
				{
					if (mode != 0)
						memory.WriteUInt16(entity + StateOffset, 0);
					int count = memory.ReadUInt16(record + 0xE);
					if (count < ReadInt(memory, entity + HitsOffset))
						WriteInt(memory, entity + HitsOffset, count);
					value = 0;
				}
			}
			else if (command == 1)
			{
				if (ReadState(memory, entity) != 1)
				{
					memory.WriteUInt16(entity + StateOffset, 1);
					Hide(entity, host);
				}
				value = ReadState(memory, entity);
			}
			else
			{
				value = ReadState(memory, entity);
			}
			host.ApplyState(entity, value, 0);
		}
		if (memory.ReadByte(record + 0x12) != 1)
			return;
		int flag = memory.ReadUInt16(record + 0x10);
		if (flag >= 0x100)
			return;
		int area = unchecked((sbyte)memory.ReadByte(record + 0x13));
		if (area >= 0x12)
			return;
		host.SetSwitchFlag(flag, area);
	}

	private static void Break(uint instance, INativeMemory memory, IBreakableTriggerHost host)
	{
		short state = ReadState(memory, instance);
		WriteInt(memory, instance + HitsOffset, 0);
		StoreTableState(instance, unchecked((ushort)state), memory);
		uint set = memory.ReadUInt32(instance + SetRecordOffset);
		if (set == 0)
			return;
		ushort count = unchecked((ushort)ReadInt(memory, instance + HitsOffset));
		ushort flag = 0;
		byte valid = 0;
		int breakFlag = ReadInt(memory, instance + BreakFlagOffset);
		if (ReadInt(memory, instance + LabelOffset) == 0 && breakFlag >= 0)
		{
			valid = 1;
			flag = unchecked((ushort)breakFlag);
		}
		host.Submit(BuildRecord(instance, state, set, 1, count, flag, valid, memory));
	}

	private static void StartLabel(uint instance, INativeMemory memory, IBreakableTriggerHost host)
	{
		int choice = ReadInt(memory, instance + HolderChoiceOffset);
		if (choice >= 100 && choice < 1000)
		{
			uint idle = memory.ReadUInt32(ResourceHolders.IdleHolderGlobal);
			if (idle != 0 && host.IsAlive(idle) != 0)
			{
				SpawnThread(instance, ResourceHolders.IdleHolderGlobal, memory, host);
				return;
			}
		}
		uint active = memory.ReadUInt32(ResourceHolders.ActiveHolderGlobal);
		if (active != 0 && host.IsAlive(active) != 0)
			SpawnThread(instance, ResourceHolders.ActiveHolderGlobal, memory, host);
	}

	private static void SpawnThread(uint instance, uint holderGlobal, INativeMemory memory, IBreakableTriggerHost host)
	{
		uint thread = host.Allocate(ScriptThreadSize);
		if (thread == 0)
			return;
		host.ConstructScriptThread(thread, memory.ReadUInt32(holderGlobal), ReadInt(memory, instance + LabelOffset));
		host.SetParent(thread, memory.ReadUInt32(ThreadParentGlobal));
	}

	private static byte[] BuildRecord(uint instance, short state, uint set, ushort command, ushort count, ushort flag, byte valid, INativeMemory memory)
	{
		byte[] record = new byte[0x14];
		record[0] = RecordCommand;
		record[1] = RecordDwords;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), memory.ReadUInt16(instance + EntityIdOffset));
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4), state);
		BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(8), unchecked((short)memory.ReadUInt16(set + 4)));
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0xC), command);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0xE), count);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x10), flag);
		record[0x12] = valid;
		record[0x13] = unchecked((byte)MapEventStateRegistry.CurrentAreaId);
		return record;
	}

	private static void StoreTableState(uint instance, ushort value, INativeMemory memory)
	{
		uint set = memory.ReadUInt32(instance + SetRecordOffset);
		if (set == 0)
			return;
		int index = unchecked((short)memory.ReadUInt16(set + 4));
		if (index < 0 || index > LastTableIndex)
			return;
		uint address = memory.ReadUInt32(ObjectTableGlobal) + (uint)index * 4;
		memory.WriteUInt16(address, value);
		memory.WriteUInt16(address + 2, 0);
	}

	private static short ReadState(INativeMemory memory, uint instance) => unchecked((short)memory.ReadUInt16(instance + StateOffset));

	private static int ReadInt(INativeMemory memory, uint address) => unchecked((int)memory.ReadUInt32(address));

	private static void WriteInt(INativeMemory memory, uint address, int value) => memory.WriteUInt32(address, unchecked((uint)value));

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.Int32BitsToSingle(unchecked((int)memory.ReadUInt32(address)));
}
