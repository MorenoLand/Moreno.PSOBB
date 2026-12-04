using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the torabasami field trap (the <c>bm_fs_obj_o_torabasami</c> / <c>bm_obj_ruins_pillar</c> /
/// <c>bm_obj_seabed_pillar</c> models, vtable <c>0x00B2D940</c> on the base <c>0x00B2D7C0</c>): the entity services, the player and
/// target slots and the effect objects it creates.
/// </summary>
public interface ITorabasamiHost : INativeObjectHost
{
	/// <summary>0x0063C638: the trap base constructor (thiscall, two arguments, ret 8): the parent task and the spawn record.</summary>
	void ConstructTrapBase(uint instance, uint parent, uint spawn);

	/// <summary>0x0063C5D0: the trap base destructor (thiscall).</summary>
	void DestroyTrapBase(uint instance);

	/// <summary>0x0063A81C: the destructor of the sibling object class on vtable <c>0x00B2D4E0</c> (thiscall).</summary>
	void DestroySiblingObject(uint instance);

	/// <summary>0x0063BF48: derives the glow phase at +0x368 from the object's float at +0x70 (thiscall).</summary>
	void ComputeGlowPhase(uint instance);

	/// <summary>Calls the function a vtable slot holds, thiscall with the object in <c>ecx</c> and one stack argument (ret 4).</summary>
	void CallSlot(uint instance, uint function, uint argument);

	/// <summary>Calls the function a vtable slot holds (thiscall, one float argument, ret 4), returning a float in <c>st(0)</c>.</summary>
	float CallFloatSlot(uint instance, uint function, float argument);

	/// <summary>
	/// Calls the function the vtable slot at +0x10 holds (thiscall, two arguments, ret 8): the first is the address of a four-byte
	/// state record the original builds on its stack, the second the flag.
	/// </summary>
	void NotifyRecord(uint instance, uint function, ReadOnlySpan<ushort> record, uint flag);

	/// <summary>Vtable slot 0x60 of a target (thiscall, six arguments, ret 0x18): applies an action, returning a float in <c>st(0)</c>.</summary>
	float ApplyAction(uint target, uint source, uint action, uint parameter, int third, int fourth, int fifth);

	/// <summary>0x006937C8: broadcasts the hold effect for a player (thiscall on the player, four arguments, ret 16).</summary>
	void BroadcastEffect(uint player, uint position, uint amountBits, uint second, uint third);

	/// <summary>0x00685514: lets go of a held player (thiscall on the player).</summary>
	void ClearPlayerHold(uint player);

	/// <summary>0x006946A8: offers the entity to the target probes (cdecl, two arguments).</summary>
	void BroadcastTargetProbe(uint instance, int argument);

	/// <summary>0x006DC358: the build mode check (cdecl); a constant 0 in the shipped image.</summary>
	int GetBuildMode();

	/// <summary>0x0068D5A8: the player of a slot, 0 when none (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x00770738: the entity the object currently targets, 0 when none (thiscall).</summary>
	uint GetTarget(uint instance);

	/// <summary>0x007706B0: stores the target entity (thiscall, one argument, ret 4).</summary>
	void SetTarget(uint instance, uint target);

	/// <summary>0x007714CC: finds a target within a range, returning its id (thiscall, two arguments, ret 8).</summary>
	uint FindTargetId(uint instance, uint rangeBits, uint second);

	/// <summary>0x0077A1F4: updates the body center from the position (thiscall).</summary>
	void UpdateBodyCenter(uint instance);

	/// <summary>0x007B52C4: sets bits in the flags of a collider (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears bits in the flags of a collider (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B5038: reports a four-byte state record (two words) the callee may rewrite (thiscall, one argument, ret 4).</summary>
	void ReportStateRecord(uint instance, Span<ushort> record);

	/// <summary>0x007B5264: the reach of an entity (thiscall, one argument, ret 4), returned in <c>st(0)</c>.</summary>
	float GetReach(uint entity, uint argument);

	/// <summary>0x007A9180: the squared planar distance between two points (cdecl, two arguments), returned in <c>st(0)</c>.</summary>
	float PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	int GetAreaId();

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> (cdecl, one argument); the low byte of the result is used.</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x004FBF00: whether the object is the debug edit target (cdecl, one argument): 1 when it is.</summary>
	int IsEditTarget(uint instance);

	/// <summary>0x0061CDB0 (cdecl, three arguments; an empty function): the debug print of the edit target; the call runs with the object in <c>ecx</c>.</summary>
	void DebugPrint(uint instance, uint first, uint second, uint third);

	/// <summary>0x0061CDB0 (thiscall; an empty function): the debug hook after the print.</summary>
	void DebugHook(uint instance);

	/// <summary>0x0050B510: spawns the effect <paramref name="kind"/> at the position vector at <paramref name="position"/> (cdecl, two arguments).</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x0050B510: spawns the effect <paramref name="kind"/> at a position vector the original builds on its stack.</summary>
	void SpawnEffectAtLocal(ReadOnlySpan<uint> position, int kind);

	/// <summary>0x008144B0: plays a sound for an object at a position (cdecl, five arguments).</summary>
	void PlayObjectSound(int sound, uint instance, uint position, uint third, uint fourth);

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	void PlayPositionedSound(int sound, uint position, uint third, uint fourth);

	/// <summary>0x00782868: normalizes the vector in place and returns its length in <c>st(0)</c> (cdecl, one argument).</summary>
	float NormalizeSafe(uint vector);

	/// <summary>0x0082F9C4: subtracts the vector at <paramref name="source"/> (<c>edx</c>) from the vector at <paramref name="destination"/> (<c>ecx</c>) in place.</summary>
	void SubtractVector(uint destination, uint source);

	/// <summary>0x0082D990: makes the matrix in <c>ecx</c> the head of the matrix stack.</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082EAB8: transforms the vector at <paramref name="source"/> (<c>edx</c>) by a matrix (<c>ecx</c>) into <paramref name="destination"/> (one argument, ret 4).</summary>
	void TransformVector(uint matrix, uint source, uint destination);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x006E3408: creates the kind 0 strike effect object (cdecl, four arguments).</summary>
	void CreateStrikeEffectKind0(uint instance, uint position, uint targetEffectPosition, int phase);

	/// <summary>0x006E38E0: creates the kind 2 strike effect object (cdecl, four arguments).</summary>
	void CreateStrikeEffectKind2(uint instance, uint position, int angle, int phase);

	/// <summary>0x006E9E14: creates the kind 3 strike effect object (cdecl, four arguments).</summary>
	void CreateStrikeEffectKind3(uint instance, uint position, uint targetEffectPosition, int phase);

	/// <summary>0x006E46AC: creates the kind 4 strike effect object (cdecl, three arguments).</summary>
	void CreateStrikeEffectKind4(uint instance, uint position, int phase);

	/// <summary>0x006F3BA4: constructs the burst effect object (thiscall, seven arguments, ret 0x1C).</summary>
	void ConstructBurstEffect(uint effect, uint parent, uint position, uint direction, uint radiusBits, uint timeBits, uint flagBits, int count);
}

/// <summary>
/// The torabasami field trap (<c>bm_fs_obj_o_torabasami.bml</c>, <c>bm_obj_ruins_pillar.bml</c>, <c>bm_obj_seabed_pillar.bml</c>): a
/// field entity that waits for a player in reach, closes on it, holds it for a while and reopens. The state word at +0x32E is 2 once it
/// found a target, 3 while it reports, 4 after a hit; the word at +0x330 is the phase of its snap cycle (0 opening, 1 waiting, 2
/// scanning, 3 and 4 closing).
/// </summary>
public static class TorabasamiObject
{
	/// <summary>The vtable the constructor stores at +0.</summary>
	public const uint Vtable = 0x00B2D940;

	/// <summary>The global the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C6848;

	/// <summary>The size of the object.</summary>
	public const int InstanceSize = 0x374;

	/// <summary>The global holding the parent task passed to the base constructor.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The global holding the parent task of the burst effect.</summary>
	public const uint EffectParentGlobal = 0x00ACA344;

	/// <summary>The global holding the slot of the local player.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The global the target player's team word at +0x3F0 is compared with.</summary>
	public const uint TeamGlobal = 0x00AAFCA0;

	/// <summary>The global holding the object info table the constructor reads (the record at +0x42C holds two dwords).</summary>
	public const uint InfoGlobal = 0x00A8F1D0;

	/// <summary>The global holding the table of state word pairs indexed by the spawn record.</summary>
	public const uint StateTableGlobal = 0x00AB02BC;

	/// <summary>The last valid index of the state table.</summary>
	public const int StateTableLastIndex = 0xB9F;

	/// <summary>The first scratch vector of the snap step.</summary>
	public const uint ScratchPosition = 0x00AAB4F0;

	/// <summary>The second scratch vector of the snap step.</summary>
	public const uint ScratchDirection = 0x00AAB4E4;

	/// <summary>The matrix the snap step loads when it has no direction.</summary>
	public const uint DefaultMatrix = 0x00A21740;

	/// <summary>The three globals <see cref="InitializeParameters"/> stores.</summary>
	public const uint ParameterGlobals = 0x00A8F1B8;

	/// <summary>The address of the vtable slot the constructor calls with the spawn record.</summary>
	public const uint SpawnSlotAddress = 0x00B2D954;

	private const uint PositionOffset = 0x38;
	private const uint FlagsOffset = 0x30;
	private const uint StateOffset = 0x32E;
	private const uint PhaseOffset = 0x330;
	private const uint ReachOffset = 0x33C;
	private const uint RemainderOffset = 0x340;
	private const uint TargetIdOffset = 0x344;
	private const uint CycleOffset = 0x34C;
	private const uint ReopenOffset = 0x350;
	private const uint LiftOffset = 0x354;
	private const uint CloseTimeOffset = 0x358;
	private const uint CloseTimerOffset = 0x35C;
	private const uint KindOffset = 0x364;
	private const uint GlowPhaseOffset = 0x368;
	private const uint SwitchOffset = 0x36C;
	private const uint HitCountOffset = 0x370;

	private const uint HeldFlag = 0x20000;

	private const double AngleScale = 65536.0;
	private const double FullTurn = 6.283184051513672;
	private const double ShortLength = 9.999999747378752e-06;
	private const double ReopenLimit = 10.149999618530273;

	// ------------------------------------------------------------------------------------------------ helpers

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static int ReadShort(INativeMemory memory, uint address) => unchecked((short)memory.ReadUInt16(address));

	private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

	// ------------------------------------------------------------------------------------------------ the countdown and the release

	/// <summary>
	/// The <c>0x0063B0F0</c> countdown (thiscall): adds the reach lift at +0x354 to the timer at +0x6C; while the sum is positive it stores
	/// it and plays the area's sound, otherwise it springs the trap: state 3, hides the collider, spawns effect 0x8F twice and looks for a
	/// target, which it holds (flag 0x20000 and the hold broadcast) when it is within reach.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B0F0)]
	public static void StepCountdown(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint position = unchecked(instance + PositionOffset);
		double remaining = (double)ReadSingle(memory, unchecked(instance + 0x6C)) + ReadSingle(memory, unchecked(instance + LiftOffset));
		if (remaining > 0.0)
		{
			WriteSingle(memory, unchecked(instance + 0x6C), (float)remaining);
			int area = host.GetAreaId();
			if ((uint)area > 0x16)
				return;
			int sound = area switch
			{
				3 or 4 or 5 => 0x455,
				6 or 7 => 0x46A,
				8 or 9 or 10 => 0x488,
				21 or 22 => 0x4B7,
				_ => 0,
			};
			if (sound != 0)
				host.PlayObjectSound(sound, instance, position, 0, 0);
			return;
		}

		memory.WriteUInt16(unchecked(instance + StateOffset), 3);
		memory.WriteUInt32(unchecked(instance + 0x6C), 0);
		host.UpdateBodyCenter(instance);
		host.ClearColliderFlags(instance, 0, 0x08001F04);
		host.SetColliderFlags(instance, 0, 0x8003);
		memory.WriteUInt32(unchecked(instance + FlagsOffset), memory.ReadUInt32(unchecked(instance + FlagsOffset)) & 0xFFFBFFFF);
		host.SpawnEffect(position, 0x8F);
		host.SpawnEffect(position, 0x8F);
		ushort id = unchecked((ushort)host.FindTargetId(instance, memory.ReadUInt32(unchecked(instance + ReachOffset)), 0));
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), id);
		if (id == 0xFFFF)
		{
			host.SetTarget(instance, 0);
			return;
		}

		host.SetTarget(instance, host.GetPlayer(id));
		uint target = host.GetTarget(instance);
		if (target == 0)
			return;
		float distance = host.PlanarDistanceSquared(unchecked(target + PositionOffset), position);
		uint linked = memory.ReadUInt32(unchecked(target + 0xA4));
		double offset = (double)ReadSingle(memory, unchecked(instance + RemainderOffset)) - ReadSingle(memory, unchecked(linked + 0xC));
		WriteSingle(memory, unchecked(instance + RemainderOffset), (float)offset);
		if (!(offset * offset > distance))
		{
			memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
			host.SetTarget(instance, 0);
			return;
		}

		if (ReadShort(memory, unchecked(target + 0x32C)) != 1)
			return;
		// The fourth argument is a word; its upper half is the stale high half of the position pointer the distance call pushed.
		host.BroadcastEffect(target, position, Bits((float)offset), 0xFFFFFFFF, position & 0xFFFF0000);
		memory.WriteUInt32(unchecked(target + FlagsOffset), memory.ReadUInt32(unchecked(target + FlagsOffset)) | HeldFlag);
	}

	/// <summary>
	/// The <c>0x0063B2CC</c> release (thiscall): lets go of the player the object holds, when the target is the local player outside the
	/// build mode check or any player when the build mode is 1: clears the hold when bit 0 of the player's word at +0x33C is set and clears
	/// bit 0x20000 of the player's flags.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B2CC)]
	public static void ReleaseHeldPlayer(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint target = host.GetTarget(instance);
		uint player;
		if (host.GetBuildMode() != 1)
		{
			if (target == 0)
				return;
			uint slot = memory.ReadUInt32(LocalSlotGlobal);
			if (memory.ReadUInt16(unchecked(target + 0x1C)) != slot)
				return;
			player = host.GetPlayer(slot);
		}
		else
		{
			if (target == 0)
				return;
			player = host.GetPlayer(memory.ReadUInt16(unchecked(target + 0x1C)));
		}

		if (player == 0)
			return;
		if ((memory.ReadUInt32(unchecked(player + ReachOffset)) & 1) != 0)
			host.ClearPlayerHold(player);
		memory.WriteUInt32(unchecked(player + FlagsOffset), memory.ReadUInt32(unchecked(player + FlagsOffset)) & 0xFFFDFFFF);
	}

	// ------------------------------------------------------------------------------------------------ destruction

	/// <summary>The <c>0x0063B370</c> deleting destructor (thiscall, ret 4) of the sibling class: runs its destructor, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The delete flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B370)]
	public static void DeletingDestroySibling(uint instance, uint flags, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), host.DestroySiblingObject, host);
	}

	/// <summary>The <c>0x0063B564</c> destructor (thiscall): stores <see cref="Vtable"/> and runs the trap base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B564)]
	public static void Destroy(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyTrapBase(instance);
	}

	// ------------------------------------------------------------------------------------------------ globals, hit, construction

	/// <summary>The <c>0x0063B394</c> initializer: stores 1.0, 8.0 and 1.5 in the three floats at <see cref="ParameterGlobals"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0063B394)]
	public static void InitializeParameters(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(ParameterGlobals, 0x3F800000);
		memory.WriteUInt32(ParameterGlobals + 4, 0x41000000);
		memory.WriteUInt32(ParameterGlobals + 8, 0x3FC00000);
	}

	/// <summary>
	/// The <c>0x0063B3B4</c> hit slot (vtable slot 0x5C, thiscall, two unused arguments, ret 8): for an object with a spawn record it spawns
	/// effects 0x1D0 and 1 above the position, counts the hit counter at +0x370 down and, when it runs out, moves to state 4, reports the
	/// spawn record's state word pair and notifies the object through the vtable slot at +0x10. Returns 0.0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float the original leaves in <c>st(0)</c>.</returns>
	[Original(0x0063B3B4)]
	public static float Hit(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt16(unchecked(instance + 0x1C)) < 0x4000 || memory.ReadUInt32(unchecked(instance + 0x80)) == 0)
			return 0.0f;
		Span<uint> position =
		[
			memory.ReadUInt32(unchecked(instance + PositionOffset)),
			Bits((float)(((double)ReadSingle(memory, unchecked(instance + 0x3C)) + ReadSingle(memory, unchecked(instance + CycleOffset))) + ReadSingle(memory, unchecked(instance + ReopenOffset)))),
			memory.ReadUInt32(unchecked(instance + 0x40)),
		];
		host.SpawnEffectAtLocal(position, 0x1D0);
		host.SpawnEffectAtLocal(position, 1);
		int remaining = unchecked((int)memory.ReadUInt32(unchecked(instance + HitCountOffset)) - 1);
		if (remaining > 0)
		{
			memory.WriteUInt32(unchecked(instance + HitCountOffset), unchecked((uint)remaining));
			return 0.0f;
		}

		uint record = memory.ReadUInt32(unchecked(instance + 0x80));
		memory.WriteUInt32(unchecked(instance + HitCountOffset), 0);
		if (record == 0)
			return 0.0f;
		int index = ReadShort(memory, unchecked(record + 4));
		if (index < 0 || index > StateTableLastIndex)
			return 0.0f;
		uint table = memory.ReadUInt32(StateTableGlobal);
		Span<ushort> state =
		[
			memory.ReadUInt16(unchecked(table + (uint)index * 4)),
			memory.ReadUInt16(unchecked(table + (uint)index * 4 + 2)),
		];
		state[0] = 4;
		memory.WriteUInt16(unchecked(instance + StateOffset), 4);
		host.ReportStateRecord(instance, state);
		record = memory.ReadUInt32(unchecked(instance + 0x80));
		if (record != 0)
		{
			index = ReadShort(memory, unchecked(record + 4));
			if (index >= 0 && index <= StateTableLastIndex)
			{
				table = memory.ReadUInt32(StateTableGlobal);
				memory.WriteUInt16(unchecked(table + (uint)index * 4), state[0]);
				memory.WriteUInt16(unchecked(table + (uint)index * 4 + 2), state[1]);
			}
		}

		host.NotifyRecord(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x10)), state, 1);
		return 0.0f;
	}

	/// <summary>
	/// The <c>0x0063B4E8</c> factory (cdecl, one argument; no function table lists it): allocates the object and runs <see cref="Construct"/>
	/// with the parent task global, or returns zero.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x0063B4E8)]
	public static uint Create(uint spawn, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentTaskGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0063B5B4</c> constructor (thiscall, two arguments, ret 8): runs the trap base constructor, stores the vtable and type,
	/// applies the spawn record through the slot at <see cref="SpawnSlotAddress"/>, copies the position to the three saved positions,
	/// takes the model and texture dwords from the info record, derives the reach, timers, switch id, kind and hit counter from the spawn
	/// fields at +0x64..+0x8C and starts with no target.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063B5B4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTrapBase(instance, parent, spawn);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		host.CallSlot(instance, memory.ReadUInt32(SpawnSlotAddress), spawn);
		for (uint axis = 0; axis < 12; axis += 4)
			memory.WriteUInt32(unchecked(instance + 0x2A4 + axis), memory.ReadUInt32(unchecked(instance + PositionOffset + axis)));
		for (uint axis = 0; axis < 12; axis += 4)
			memory.WriteUInt32(unchecked(instance + 0x298 + axis), memory.ReadUInt32(unchecked(instance + 0x2A4 + axis)));
		for (uint axis = 0; axis < 12; axis += 4)
			memory.WriteUInt32(unchecked(instance + 0x44 + axis), memory.ReadUInt32(unchecked(instance + 0x298 + axis)));
		host.UpdateBodyCenter(instance);
		uint info = memory.ReadUInt32(InfoGlobal);
		uint record = memory.ReadUInt32(unchecked(info + 0x42C));
		memory.WriteUInt32(unchecked(instance + 0x34), memory.ReadUInt32(unchecked(record + 8)));
		uint second = memory.ReadUInt32(unchecked(info + 0x42C));
		float reach = (float)((double)ReadSingle(memory, unchecked(instance + 0x68)) * 0.5 + 30.0);
		WriteSingle(memory, unchecked(instance + ReachOffset), reach);
		WriteSingle(memory, unchecked(instance + RemainderOffset), reach);
		memory.WriteUInt32(unchecked(instance + 0x24), memory.ReadUInt32(unchecked(second + 0xC)));
		memory.WriteUInt16(unchecked(instance + StateOffset), 0);
		memory.WriteUInt16(unchecked(instance + PhaseOffset), 0);
		int closeTime = unchecked((int)memory.ReadUInt32(unchecked(instance + 0x84)) + 0x1E);
		if (closeTime <= 0)
			closeTime = 0;
		memory.WriteUInt32(unchecked(instance + CloseTimeOffset), unchecked((uint)closeTime));
		memory.WriteUInt32(unchecked(instance + CloseTimerOffset), unchecked((uint)closeTime));
		int switchId = unchecked((int)memory.ReadUInt32(unchecked(instance + 0x88)));
		memory.WriteUInt32(unchecked(instance + SwitchOffset), switchId >= 0 && switchId < 0x100 ? unchecked((uint)switchId) : 0xFFFFFFFF);
		int kind = unchecked((int)memory.ReadUInt32(unchecked(instance + 0x8C)));
		memory.WriteUInt32(unchecked(instance + KindOffset), kind < 0 ? 0 : kind < 5 ? unchecked((uint)kind) : 4);
		host.ComputeGlowPhase(instance);
		int hits = FloatingPointMath.TruncateToInt32(ReadSingle(memory, unchecked(instance + 0x6C)));
		memory.WriteUInt32(unchecked(instance + HitCountOffset), hits > 0 ? hits > 0x100 ? 0x100u : unchecked((uint)hits) : 1);
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
		host.SetTarget(instance, 0);
		memory.WriteUInt32(unchecked(instance + ReopenOffset), 0);
		memory.WriteUInt32(unchecked(instance + CycleOffset), 0);
		memory.WriteUInt32(unchecked(instance + LiftOffset), 0);
		memory.WriteUInt32(unchecked(instance + 0x360), unchecked((int)memory.ReadUInt32(unchecked(instance + 0x64))) > 0 ? 1u : 0u);
		return instance;
	}

	// ------------------------------------------------------------------------------------------------ vtable slots

	/// <summary>
	/// The <c>0x0063B7F8</c> idle slot (vtable slot 0x160, thiscall): when the object is the debug edit target it runs the two debug
	/// prints, which are empty functions in the shipped binary.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B7F8)]
	public static void DebugEdit(uint instance, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsEditTarget(instance) != 1)
			return;
		host.DebugPrint(instance, unchecked(instance + 0x50), 0x00AAB4F0, 0x009FFA30);
		host.DebugHook(instance);
	}

	/// <summary>
	/// The <c>0x0063B828</c> cooldown slot (vtable slot 0x150, thiscall): sets collider flag 1, offers the object to the target probes and
	/// runs the close cycle of the phase word at +0x330: phases 0 and 1 move to 2 and count the close timer, phase 2 counts it, phase 3
	/// counts the reopen float at +0x350 down to phase 4, phase 4 counts the cycle float at +0x34C down and then clears the state and target.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B828)]
	public static void StepCooldown(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SetColliderFlags(instance, 0, 1);
		host.BroadcastTargetProbe(instance, -1);
		int phase = ReadShort(memory, unchecked(instance + PhaseOffset));
		if (phase < 0)
			return;
		if (phase <= 1)
		{
			memory.WriteUInt16(unchecked(instance + PhaseOffset), 2);
		}
		else if (phase != 2)
		{
			if (phase == 3)
			{
				float reopen = ReadSingle(memory, unchecked(instance + ReopenOffset));
				if (reopen > 0.0f)
				{
					WriteSingle(memory, unchecked(instance + ReopenOffset), (float)((double)reopen - 1.0));
					return;
				}

				memory.WriteUInt16(unchecked(instance + PhaseOffset), 4);
				memory.WriteUInt32(unchecked(instance + ReopenOffset), 0);
				return;
			}

			if (phase != 4)
				return;
			float cycle = ReadSingle(memory, unchecked(instance + CycleOffset));
			if (cycle > 0.0f)
			{
				WriteSingle(memory, unchecked(instance + CycleOffset), (float)((double)cycle - 1.0));
				return;
			}

			memory.WriteUInt16(unchecked(instance + StateOffset), 0);
			memory.WriteUInt16(unchecked(instance + PhaseOffset), 0);
			memory.WriteUInt32(unchecked(instance + CycleOffset), 0);
			memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
			host.SetTarget(instance, 0);
			return;
		}

		int timer = unchecked((int)memory.ReadUInt32(unchecked(instance + CloseTimerOffset))) - 1;
		if (timer >= 0)
		{
			memory.WriteUInt32(unchecked(instance + CloseTimerOffset), unchecked((uint)timer));
			return;
		}

		memory.WriteUInt16(unchecked(instance + PhaseOffset), 3);
		memory.WriteUInt32(unchecked(instance + CloseTimerOffset), memory.ReadUInt32(unchecked(instance + CloseTimeOffset)));
	}

	/// <summary>
	/// The <c>0x0063B930</c> snap slot (vtable slot 0x14C, thiscall): sets collider flag 1, offers the object to the target probes and runs
	/// the phase word at +0x330: 0 raises the cycle float at +0x34C to 7.0 and then waits (phase 1), 1 raises the reopen float at +0x350
	/// to 10.15 and then scans (phase 2), 3 and 4 count the reopen and cycle floats down; the scan (phase 2) looks for a player in
	/// reach, takes it as the target when it is on the same team and within reach, aims at it and strikes by kind.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063B930)]
	public static void StepSnap(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SetColliderFlags(instance, 0, 1);
		host.BroadcastTargetProbe(instance, -1);
		switch (ReadShort(memory, unchecked(instance + PhaseOffset)))
		{
			case 0:
			{
				float cycle = ReadSingle(memory, unchecked(instance + CycleOffset));
				if (!(cycle >= 7.0f))
				{
					WriteSingle(memory, unchecked(instance + CycleOffset), (float)((double)cycle + 1.0));
					return;
				}

				memory.WriteUInt16(unchecked(instance + PhaseOffset), 1);
				memory.WriteUInt32(unchecked(instance + CycleOffset), 0x40E00000);
				return;
			}
			case 1:
			{
				double reopen = 1.0 + ReadSingle(memory, unchecked(instance + ReopenOffset));
				if (!(reopen >= ReopenLimit))
				{
					WriteSingle(memory, unchecked(instance + ReopenOffset), (float)reopen);
					return;
				}

				memory.WriteUInt16(unchecked(instance + PhaseOffset), 2);
				memory.WriteUInt32(unchecked(instance + ReopenOffset), 0x41226666);
				return;
			}
			case 2:
				Scan(instance, memory, host);
				return;
			case 3:
			{
				float reopen = ReadSingle(memory, unchecked(instance + ReopenOffset));
				if (reopen > 0.0f)
				{
					WriteSingle(memory, unchecked(instance + ReopenOffset), (float)((double)reopen - 1.0));
					return;
				}

				memory.WriteUInt16(unchecked(instance + PhaseOffset), 4);
				memory.WriteUInt32(unchecked(instance + ReopenOffset), 0);
				return;
			}
			case 4:
			{
				float cycle = ReadSingle(memory, unchecked(instance + CycleOffset));
				if (cycle > 0.0f)
				{
					WriteSingle(memory, unchecked(instance + CycleOffset), (float)((double)cycle - 1.0));
					return;
				}

				memory.WriteUInt16(unchecked(instance + StateOffset), 0);
				memory.WriteUInt16(unchecked(instance + PhaseOffset), 0);
				memory.WriteUInt32(unchecked(instance + CycleOffset), 0);
				memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
				host.SetTarget(instance, 0);
				return;
			}
		}
	}

	/// <summary>The phase 2 scan of <see cref="StepSnap"/>: finds a player, checks team and reach and strikes.</summary>
	private static void Scan(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ushort id = unchecked((ushort)host.FindTargetId(instance, memory.ReadUInt32(unchecked(instance + ReachOffset)), 0));
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), id);
		if (id == 0xFFFF)
		{
			host.SetTarget(instance, 0);
			FinishScan(instance, memory, host);
			return;
		}

		uint player = host.GetPlayer(id);
		host.SetTarget(instance, player);
		uint target = host.GetTarget(instance);
		if (target == 0 || memory.ReadUInt32(unchecked(player + 0x3F0)) != memory.ReadUInt32(TeamGlobal) || !SameGroup(instance, target, memory))
		{
			Lose(instance, memory, host);
			return;
		}

		uint position = unchecked(instance + PositionOffset);
		float distance = host.PlanarDistanceSquared(unchecked(target + PositionOffset), position);
		float targetReach = host.GetReach(target, 0);
		double sum = (double)targetReach + ReadSingle(memory, unchecked(instance + ReachOffset));
		WriteSingle(memory, unchecked(instance + RemainderOffset), (float)sum);
		if (!(sum * sum > distance))
		{
			Lose(instance, memory, host);
			return;
		}

		memory.WriteUInt16(unchecked(instance + StateOffset), 3);
		memory.WriteUInt16(unchecked(instance + PhaseOffset), 2);
		memory.WriteUInt32(ScratchPosition, memory.ReadUInt32(position));
		memory.WriteUInt32(ScratchPosition + 4, memory.ReadUInt32(unchecked(instance + 0x3C)));
		uint depth = memory.ReadUInt32(unchecked(instance + 0x40));
		WriteSingle(memory, ScratchPosition + 4, (float)(((double)ReadSingle(memory, ScratchPosition + 4) + ReadSingle(memory, unchecked(instance + CycleOffset))) + ReadSingle(memory, unchecked(instance + ReopenOffset))));
		memory.WriteUInt32(ScratchPosition + 8, depth);
		for (uint axis = 0; axis < 12; axis += 4)
			memory.WriteUInt32(ScratchDirection + axis, memory.ReadUInt32(unchecked(target + 0x300 + axis)));
		host.SubtractVector(ScratchDirection, ScratchPosition);
		float length = host.NormalizeSafe(ScratchDirection);
		if (!((double)length >= ShortLength))
		{
			memory.WriteUInt32(ScratchDirection + 4, 0);
			memory.WriteUInt32(ScratchDirection, 0);
			memory.WriteUInt32(ScratchDirection + 8, 0x3F800000);
			host.LoadMatrix(DefaultMatrix);
			host.RotateMatrixY(0, memory.ReadUInt32(unchecked(instance + 0x60)));
			host.TransformVector(0, ScratchDirection, ScratchDirection);
			host.PopMatrix();
		}

		double angle = Math.Atan2(ReadSingle(memory, ScratchDirection), ReadSingle(memory, unchecked(ScratchDirection + 8))) * AngleScale / FullTurn;
		int kind = unchecked((int)memory.ReadUInt32(unchecked(instance + KindOffset)));
		int turn = FloatingPointMath.TruncateToInt32(angle);
		int phase = unchecked((int)memory.ReadUInt32(unchecked(instance + GlowPhaseOffset)));
		switch (kind)
		{
			case 1:
				StrikeBurst(instance, target, memory, host);
				break;
			case 0:
				host.CreateStrikeEffectKind0(instance, ScratchPosition, unchecked(target + 0x300), phase);
				break;
			case 2:
				host.CreateStrikeEffectKind2(instance, ScratchPosition, turn, phase);
				break;
			case 3:
				host.CreateStrikeEffectKind3(instance, ScratchPosition, unchecked(target + 0x300), phase);
				break;
			case 4:
				host.CreateStrikeEffectKind4(instance, ScratchPosition, phase);
				break;
		}

		FinishScan(instance, memory, host);
	}

	/// <summary>True when the object's group words at +0x2E and +0x28 match the target's.</summary>
	private static bool SameGroup(uint instance, uint target, INativeMemory memory)
	{
		ushort own = memory.ReadUInt16(unchecked(instance + 0x2E));
		if (own == memory.ReadUInt16(unchecked(target + 0x2E)))
			return true;
		ushort theirs = memory.ReadUInt16(unchecked(target + 0x28));
		return theirs == memory.ReadUInt16(unchecked(instance + 0x28)) || theirs == own;
	}

	/// <summary>The target left the reach: forgets it.</summary>
	private static void Lose(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
		host.SetTarget(instance, 0);
		FinishScan(instance, memory, host);
	}

	/// <summary>The end of the scan: with no target left the phase word becomes 3.</summary>
	private static void FinishScan(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		if (host.GetTarget(instance) == 0)
			memory.WriteUInt16(unchecked(instance + PhaseOffset), 3);
	}

	/// <summary>The kind 1 strike: scales the glow phase into an action strength, applies action 3 to the target and spawns the burst.</summary>
	private static void StrikeBurst(uint instance, uint target, INativeMemory memory, ITorabasamiHost host)
	{
		float strength = (float)((double)unchecked((int)memory.ReadUInt32(unchecked(instance + GlowPhaseOffset))) * 20.0 + 240.0);
		float scaled = host.CallFloatSlot(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + 0x164)), strength);
		host.ApplyAction(target, instance, 3, Bits(scaled), 0, -1, -1);
		host.SpawnEffect(ScratchPosition, 0xB9);
		host.SpawnEffect(ScratchPosition, 0xBA);
		uint effect = host.Allocate(0x260);
		if (effect != 0)
		{
			host.ConstructBurstEffect(effect, memory.ReadUInt32(EffectParentGlobal), ScratchPosition, ScratchDirection,
				memory.ReadUInt32(unchecked(instance + ReachOffset)), 0x3FE66666, 0x14000000, 0x14);
		}

		host.PlayPositionedSound(0x8F, ScratchPosition, 0, 0);
	}

	/// <summary>
	/// The <c>0x0063BE8C</c> scan slot (vtable slot 0x144, thiscall): clears collider flag 1 and updates the body center; when the switch
	/// at +0x36C is unset or on it looks for a player in reach, targets it and moves to state 2 when it is closer than the reach.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063BE8C)]
	public static void StepScan(uint instance, INativeMemory memory, ITorabasamiHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ClearColliderFlags(instance, 0, 1);
		host.UpdateBodyCenter(instance);
		uint switchId = memory.ReadUInt32(unchecked(instance + SwitchOffset));
		if (switchId != 0xFFFFFFFF && (byte)host.GetSwitchFlag(switchId & 0xFFFF) != 1)
			return;
		ushort id = unchecked((ushort)host.FindTargetId(instance, memory.ReadUInt32(unchecked(instance + ReachOffset)), 0));
		memory.WriteUInt16(unchecked(instance + TargetIdOffset), id);
		if (id == 0xFFFF)
		{
			host.SetTarget(instance, 0);
			return;
		}

		host.SetTarget(instance, host.GetPlayer(id));
		uint target = host.GetTarget(instance);
		if (target == 0)
		{
			memory.WriteUInt16(unchecked(instance + TargetIdOffset), 0xFFFF);
			host.SetTarget(instance, 0);
			return;
		}

		float distance = host.PlanarDistanceSquared(unchecked(target + PositionOffset), unchecked(instance + PositionOffset));
		double reach = ReadSingle(memory, unchecked(instance + ReachOffset));
		if (reach * reach > distance)
			memory.WriteUInt16(unchecked(instance + StateOffset), 2);
	}
}
