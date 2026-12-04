using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the pulse blast objects (<see cref="PulseBlastObjects"/>) and the ember drift objects (<see cref="EmberDriftObjects"/>) at <c>0x00650790..0x00651644</c>.</summary>
public interface IPulseBlastHost : INativeObjectHost
{
	/// <summary>0x007AA094: advances the object's animation (thiscall).</summary>
	void AdvanceAnimation(uint instance);

	/// <summary>0x0050B510: spawns an effect of the given kind at the three-float position (cdecl, position and kind).</summary>
	void SpawnEffect(uint position, int kind);

	/// <summary>0x0050B510: spawns an effect of the given kind at a position vector the caller built on its stack (cdecl, position address and kind).</summary>
	void SpawnEffectAt(ReadOnlySpan<float> position, int kind);

	/// <summary>0x0068D5A8: the player character of a slot, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x007A9180: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in call order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00807AC0: the current area index (cdecl).</summary>
	int GetAreaIndex();

	/// <summary>0x00807DE4: tells whether the active operation mode is in category 6 (cdecl); non-zero when it is.</summary>
	uint IsOperationModeCategory6();

	/// <summary>0x004F7C84: the pause check (cdecl); the draw uses its result only to tell <c>1</c> from the rest.</summary>
	uint GetPauseCheck();

	/// <summary>0x00814298: plays a sound at a position (cdecl, sound, position and two flag words).</summary>
	void PlaySound(uint sound, uint position, uint first, uint second);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E9E4: rotates a matrix around the horizontal axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixX(uint matrix, uint angle);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void ScaleByVector(uint vector);

	/// <summary>0x00831758: draws the model in <c>ecx</c> (thiscall).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x007B52EC: clears collider flag bits (thiscall, collider index and bits, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x005C9874: sends the entity's effect event (cdecl): object, position vector and value.</summary>
	void SendEffectEvent(uint instance, uint position, uint value);

	/// <summary>0x008113BC: marks the entity's linked record (cdecl, one argument); returns whether there was one.</summary>
	uint MarkLinkedObject(uint instance);

	/// <summary>0x007B5038: reports a hit record to the entity (thiscall, the four record bytes passed by address, ret 4).</summary>
	void ReportHitRecord(uint instance, uint record);

	/// <summary>0x00770748: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x007AA4C8: binds a motion preset (thiscall, one argument, ret 4).</summary>
	void ApplyMotionPreset(uint instance, uint entry);

	/// <summary>0x007B9A88: installs <paramref name="count"/> collider entries read from the template table at <paramref name="table"/> (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the field entity with the entity list (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x0060895C: inserts a motion test entry (cdecl, six arguments); the motion record is passed by address.</summary>
	void AddMotionEntry(uint id, uint model, uint textures, uint recordValue, uint height, ReadOnlySpan<byte> motion);

	/// <summary>0x007B4E84: removes the entity from the field entity registry (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the entity's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x005770EC: destroys the embedded member object at <paramref name="member"/> (thiscall).</summary>
	void DestroyMember(uint member);

	/// <summary>0x0066E298: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x005771A4: steps the embedded member object at <paramref name="member"/> (thiscall).</summary>
	void StepMember(uint member);

	/// <summary>0x00816EEC: looks a flag word up against the current player (cdecl, one argument); only the low byte of the result is used.</summary>
	uint TestPlayerFlag(uint flag);

	/// <summary>0x00836208: the distance of two positions (cdecl, two addresses), returned in st0.</summary>
	double Distance(uint first, uint second);

	/// <summary>0x008144B0: plays an entity sound (cdecl, sound, object, position and two flag words).</summary>
	void PlayEntitySound(uint sound, uint instance, uint position, uint first, uint second);

	/// <summary>0x0082D990: pushes a copy of a matrix on the matrix stack (source matrix in <c>ecx</c>).</summary>
	void LoadMatrix(uint matrix);

	/// <summary>0x0082EAB8: transforms a direction in place by the matrix in <c>ecx</c> (input address in <c>edx</c>, output address on the stack, ret 4; both are the same vector here).</summary>
	void TransformVectorInPlace(uint matrix, Span<float> vector);

	/// <summary>0x00830AA0: transforms a point by the matrix in <c>ecx</c> (input address in <c>edx</c>, output address on the stack, ret 4).</summary>
	void TransformPoint(uint matrix, ReadOnlySpan<float> point, Span<float> result);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();
}

/// <summary>
/// The pulse blast object (vtable <c>0x00B31260</c>): a timed area attack that plays its sound at one frame, spawns effects on others and
/// hurts the players inside its radius; this file holds its updates, draw, state helpers, constructor, factory and resource loading.
/// </summary>
public static class PulseBlastObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B31260;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C7834;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B31274;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The vtable slot of the hit counter (0x00650D24) that the event relay calls.</summary>
	public const uint HitSlot = 0x5C;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The archive the objects read their models from, and the archive the loader built.</summary>
	public const uint CurrentArchiveGlobal = 0x00A8F654, LoadedArchiveGlobal = 0x00A8F660;

	/// <summary>The two effect kinds the start spawns, and the pair the loader stored for the current variant.</summary>
	public const uint FirstEffectGlobal = 0x00A8F64C, SecondEffectGlobal = 0x00A8F650, FirstStoredEffectGlobal = 0x00A8F658, SecondStoredEffectGlobal = 0x00A8F65C;

	/// <summary>The three tuning floats <see cref="InitializeTuning"/> stores.</summary>
	public const uint TuningFirstGlobal = 0x00A8F640, TuningSecondGlobal = 0x00A8F644, TuningThirdGlobal = 0x00A8F648;

	/// <summary>The player count, the current player group and the hit record table pointer.</summary>
	public const uint PlayerCountGlobal = 0x00AAE168, PlayerGroupGlobal = 0x00AAFCA0, HitTableGlobal = 0x00AB02BC;

	/// <summary>The collider template table the constructor installs, and the descriptor the model draws with.</summary>
	public const uint ColliderTable = 0x009C7868, MotionDescriptor = 0x009C7838;

	/// <summary>The loader records of the two archive variants and the motion test entry's name record.</summary>
	public const uint FirstLoaderRecord = 0x009C7820, SecondLoaderRecord = 0x009C77F8, MotionNameRecord = 0x00936B64;

	private const uint Position = 0x38;
	private const uint Timer = 0x2B8;
	private const uint LinkedRecord = 0x80;
	private const uint Counter = 0x340;
	private const uint Limit = 0x334;
	private const uint Started = 0x368;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The x87 equality jump after a compare: taken when the operands are equal or unordered.</summary>
	private static bool EqualOrUnordered(float left, float right) => !(left < right) && !(left > right);

	/// <summary>The low dword of the 64-bit truncating integer store (<c>fistp qword</c>) of a float.</summary>
	private static uint TruncateLow(float value) => unchecked((uint)FloatingPointMath.TruncateToInt64(value));

	// ------------------------------------------------------------------------------------------------------------------
	// The updates.

	/// <summary>
	/// The 0x00650790 update: animates, plays the start sound when the timer (+0x2B8) sits at the first mark (10.0) and spawns effects at the marks 10, 12, 14 and
	/// 40; every 30 / (+0x378) frames of the later phase it spawns more, hurts the players inside the radius (+0x34C) and resets the timer once it is past its end (+0x348).
	/// Divides by +0x378 and by its quotient exactly as the original, which faults when either is zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650790)]
	public static void UpdateSchedule(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		host.AdvanceAnimation(instance);
		float timer = ReadSingle(memory, instance + Timer);
		if (EqualOrUnordered(timer, F(0x41200000)))
		{
			int area = host.GetAreaIndex();
			uint sound = area < 0x17 ? 0x487u : area <= 0x1B ? 0x4D8u : area == 0x22 ? 0x545u : area == 0x23 ? 0x521u : 0x487u;
			host.PlaySound(sound, instance + Position, 0, 0);
			timer = ReadSingle(memory, instance + Timer);
		}

		if (EqualOrUnordered(timer, F(0x41200000)) || EqualOrUnordered(timer, F(0x41400000)) || EqualOrUnordered(timer, F(0x41600000)))
		{
			host.SpawnEffect(instance + 0x35C, 0x7D);
			timer = ReadSingle(memory, instance + Timer);
		}

		if (EqualOrUnordered(timer, F(0x42200000)))
		{
			host.SpawnEffect(instance + 0x350, 0x7E);
			timer = ReadSingle(memory, instance + Timer);
		}

		uint quotient = 30u / memory.ReadUInt32(instance + 0x378);
		uint remainder = TruncateLow(timer) % quotient;
		if (timer > F(0x41600000) && F(0x42700000) > timer && remainder == 0)
		{
			host.SpawnEffect(instance + 0x35C, 0x7E);
			timer = ReadSingle(memory, instance + Timer);
		}

		if (!(F(0x42700000) >= timer) && remainder == 0)
			host.SpawnEffect(instance + 0x350, 0x7E);

		float radius = ReadSingle(memory, instance + 0x34C);
		int count = unchecked((int)memory.ReadUInt32(PlayerCountGlobal));
		if (count > 0)
		{
			uint slot = 0;
			do
			{
				uint player = host.GetPlayer(slot & 0xFFFF);
				if (player != 0 && memory.ReadUInt32(player + 0x3F0) == memory.ReadUInt32(PlayerGroupGlobal) && (memory.ReadUInt32(player + 0x30) & 1) == 0
					&& !(host.PlanarDistanceSquared(instance + Position, player + Position) >= radius))
					host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0x60), [instance, 0xF, 0x42C80000, 0, 0xFFFFFFFF, 0xFFFFFFFF]);
				slot = unchecked(slot + 1);
			}
			while ((int)(slot & 0xFFFF) < count);
		}

		if (!(ReadSingle(memory, instance + 0x348) > ReadSingle(memory, instance + Timer)))
			ResetTimer(instance, memory);
	}

	/// <summary>
	/// The 0x00650A40 update: animates and spawns the effect at +0x350 whenever the truncated timer is a multiple of 15; once the timer reaches 60.0 it ends the
	/// object (timer -1.0, words +0x32E and +0xB8 set to 2).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650A40)]
	public static void UpdateRepeater(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		host.AdvanceAnimation(instance);
		float timer = ReadSingle(memory, instance + Timer);
		if (TruncateLow(timer) % 15 == 0)
		{
			host.SpawnEffect(instance + 0x350, 0x7D);
			timer = ReadSingle(memory, instance + Timer);
		}

		if (timer >= F(0x42700000))
		{
			memory.WriteUInt32(instance + Timer, 0xBF800000);
			memory.WriteUInt16(instance + 0x32E, 2);
			memory.WriteUInt16(instance + 0xB8, 2);
		}
	}

	/// <summary>The 0x00651190 reset: sets the timer (+0x2B8) to -1.0 and clears the words +0x32E and +0xB8.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00651190)]
	public static void ResetTimer(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + Timer, 0xBF800000);
		memory.WriteUInt16(instance + 0x32E, 0);
		memory.WriteUInt16(instance + 0xB8, 0);
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The draw.

	/// <summary>
	/// The 0x00650ADC draw: when the draw check (slot 0x24, 600 and 20) passes, binds the textures (+0x24), translates to the position, rotates by the yaw (+0x60),
	/// scales by +0x36C when +0x368 is set and draws the model (+0x34), posed by the motion (+0xF8) at the frame (+0xC0) unless the pause check returns 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650ADC)]
	public static void Draw(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot), [0x43960000, 0x41A00000]) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.PushMatrix();
		host.TranslateByVector(instance + Position);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		if (memory.ReadUInt32(instance + Started) != 0)
			host.ScaleByVector(instance + 0x36C);
		if (host.GetPauseCheck() == 1)
			host.DrawModel(memory.ReadUInt32(instance + 0x34));
		else
			host.DrawPosedModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xF8), memory.ReadUInt32(instance + 0xC0));
		host.PopMatrix();
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The state helpers.

	/// <summary>
	/// The 0x00650B58 initialization of the path values: stores the three offset positions (+0x344..+0x34C), the height values (+0x354, +0x360), the unit scale
	/// (+0x36C..+0x374), the frame count (+0x378) and the two anchor positions (+0x350/+0x35C and +0x358/+0x364), clears the started flag and sets the limit (+0x334).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00650B58)]
	public static void InitializePath(uint instance, INativeMemory memory)
	{
		uint frames = memory.ReadUInt32(instance + 0x8C);
		uint x = memory.ReadUInt32(instance + Position);
		WriteSingle(memory, instance + 0x344, (float)((double)F(0x43958000) + ReadSingle(memory, instance + 0x68)));
		WriteSingle(memory, instance + 0x348, (float)((double)F(0x43510000) + ReadSingle(memory, instance + 0x6C)));
		double height = ReadSingle(memory, instance + 0x3C);
		WriteSingle(memory, instance + 0x34C, (float)((double)F(0x43C78000) + ReadSingle(memory, instance + 0x70)));
		double lift = ReadSingle(memory, ColliderTable + 4);
		double top = height + lift;
		WriteSingle(memory, instance + 0x354, (float)top);
		WriteSingle(memory, instance + 0x360, (float)(lift * F(0x3FA00000) + top));
		memory.WriteUInt32(instance + 0x36C, 0x3F800000);
		memory.WriteUInt32(instance + 0x370, 0x3F800000);
		memory.WriteUInt32(instance + 0x378, unchecked(frames + 4));
		uint z = memory.ReadUInt32(instance + 0x40);
		memory.WriteUInt32(instance + 0x350, x);
		memory.WriteUInt32(instance + 0x374, 0x3F800000);
		memory.WriteUInt32(instance + 0x358, z);
		memory.WriteUInt32(instance + 0x35C, x);
		int stages = unchecked((short)memory.ReadUInt16(instance + 0x64));
		memory.WriteUInt32(instance + 0x364, z);
		memory.WriteUInt32(instance + Started, 0);
		memory.WriteUInt16(instance + Limit, unchecked((ushort)(stages > 1 ? stages : 1)));
		memory.WriteUInt16(instance + Counter, 0);
	}

	/// <summary>
	/// The 0x00650C24 stage setter (vtable offset 0x10; the word at the first argument's address and a flag as stack arguments, ret 8): stores the word as the counter
	/// (+0x340); when the limit (+0x334) is not above it, resets the timer, starts the blast when the flag is set, and marks it started.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="stage">The address of the stage word.</param>
	/// <param name="restart">The second stack argument; non-zero also resets and starts the blast.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650C24)]
	public static void SetStage(uint instance, uint stage, uint restart, INativeMemory memory, IPulseBlastHost host)
	{
		int value = unchecked((short)memory.ReadUInt16(stage));
		memory.WriteUInt16(instance + Counter, unchecked((ushort)value));
		if (unchecked((short)memory.ReadUInt16(instance + Limit)) - value > 0)
			return;
		if (restart != 0)
		{
			ResetTimer(instance, memory);
			Start(instance, memory, host);
		}

		memory.WriteUInt32(instance + Started, 1);
	}

	/// <summary>
	/// The 0x00650C84 start: unless already started, marks it started, clears the first collider flag, spawns the two current effects at the position, sends the
	/// effect event (outside operation mode category 6) and marks the linked record.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650C84)]
	public static void Start(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		if (memory.ReadUInt32(instance + Started) != 0)
			return;
		memory.WriteUInt32(instance + Started, 1);
		host.ClearColliderFlags(instance, 0, 1);
		host.SpawnEffect(instance + Position, unchecked((int)memory.ReadUInt32(FirstEffectGlobal)));
		host.SpawnEffect(instance + Position, unchecked((int)memory.ReadUInt32(SecondEffectGlobal)));
		if (host.IsOperationModeCategory6() == 0)
			host.SendEffectEvent(instance, instance + Position, 1);
		host.MarkLinkedObject(instance);
	}

	/// <summary>The 0x00650CE4 virtual function (vtable offset 0x54, four stack arguments, ret 0x10): ignores them and returns 1.</summary>
	/// <returns>One.</returns>
	[Original(0x00650CE4)]
	public static uint ReturnOne() => 1;

	/// <summary>
	/// The 0x00650CEC event relay (vtable offset 0x60, six stack arguments, ret 0x18; only the second is read): for the events 0 to 4 and 0x13 it calls the hit slot
	/// (0x5C) with 0 and 1.0. Returns 0.0 in st0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="eventId">The second stack argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant at 0x00936B94 (0.0).</returns>
	[Original(0x00650CEC)]
	public static float RelayEvent(uint instance, uint eventId, INativeMemory memory, IPulseBlastHost host)
	{
		if (eventId is 0 or 1 or 2 or 3 or 4 or 0x13)
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + HitSlot), [0, 0x3F800000]);
		return F(0);
	}

	/// <summary>
	/// The 0x00650D24 hit counter (vtable offset 0x5C, two stack arguments it ignores, ret 8): when the flag word (+0x1C) is at least 0x1000 it adds one to the counter
	/// (+0x340), stores it in the first word of the linked record's table entry and reports the entry's two words to the entity. Returns 0.0 in st0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The constant at 0x00936B90 (0.0).</returns>
	[Original(0x00650D24)]
	public static float CountHit(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		if (memory.ReadUInt16(instance + 0x1C) < 0x1000)
			return F(0);
		ushort counter = unchecked((ushort)(unchecked((short)memory.ReadUInt16(instance + Counter)) + 1));
		uint link = memory.ReadUInt32(instance + LinkedRecord);
		memory.WriteUInt16(instance + Counter, counter);
		if (link == 0)
			return F(0);
		int slot = unchecked((short)memory.ReadUInt16(link + 4));
		if (slot < 0 || slot > 0xB9F)
			return F(0);
		uint entry = unchecked(memory.ReadUInt32(HitTableGlobal) + (uint)slot * 4);
		ushort high = memory.ReadUInt16(entry + 2);
		memory.WriteUInt16(entry, counter);
		memory.WriteUInt16(entry + 2, high);
		host.ReportHitRecord(instance, ((uint)high << 16) | counter);
		return F(0);
	}

	/// <summary>The 0x00650DE4 reset of the current archive global (0x00A8F654) to zero.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00650DE4)]
	public static void ClearCurrentArchive(INativeMemory memory) => memory.WriteUInt32(CurrentArchiveGlobal, 0);

	/// <summary>The 0x00650FB8 initializer of the three tuning floats (1.0, 8.0, 1.5 at 0x00A8F640, 0x00A8F644 and 0x00A8F648).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00650FB8)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>The 0x00650FD8 selection: makes the loaded archive (0x00A8F660) current and copies the two stored effect kinds to the current pair.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00650FD8)]
	public static void SelectLoadedArchive(INativeMemory memory)
	{
		uint archive = memory.ReadUInt32(LoadedArchiveGlobal);
		uint first = memory.ReadUInt32(FirstStoredEffectGlobal);
		uint second = memory.ReadUInt32(SecondStoredEffectGlobal);
		memory.WriteUInt32(CurrentArchiveGlobal, archive);
		memory.WriteUInt32(FirstEffectGlobal, first);
		memory.WriteUInt32(SecondEffectGlobal, second);
	}

	// ------------------------------------------------------------------------------------------------------------------
	// Construction and loading.

	/// <summary>The 0x00650DF0 factory (cdecl, one argument): allocates 0x37C bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00650DF0)]
	public static uint Create(uint spawn, INativeMemory memory, IPulseBlastHost host)
	{
		uint block = host.Allocate(0x37C);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00650E6C constructor (thiscall, parent and spawn record, ret 8): runs the entity base constructor, stores the vtable and type name, applies the spawn
	/// record through the vtable, takes the model and textures of the current archive, binds the motion preset 0, installs one collider, registers the object,
	/// copies the position to +0x74 and the hit offsets (+0x300..+0x308), and initializes the path. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00650E6C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPulseBlastHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(memory.ReadUInt32(CurrentArchiveGlobal), 0));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(memory.ReadUInt32(CurrentArchiveGlobal), 0));
		memory.WriteUInt32(instance + 0xD8, MotionDescriptor);
		memory.WriteUInt32(instance + 0xDC, memory.ReadUInt32(memory.ReadUInt32(CurrentArchiveGlobal) + 0x430));
		memory.WriteUInt16(instance + 0xB8, 0);
		host.ApplyMotionPreset(instance, 0);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x60000000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterEntity(instance);
		double offset = (double)ReadSingle(memory, ColliderTable + 4) / F(0x40000000);
		memory.WriteUInt32(instance + 0x74, memory.ReadUInt32(instance + Position));
		memory.WriteUInt32(instance + 0x78, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(instance + 0x40));
		float lifted = (float)(offset + ReadSingle(memory, instance + 0x78));
		WriteSingle(memory, instance + 0x78, lifted);
		WriteSingle(memory, instance + 0x304, lifted);
		memory.WriteUInt32(instance + 0x300, memory.ReadUInt32(instance + 0x74));
		memory.WriteUInt32(instance + 0x308, memory.ReadUInt32(instance + 0x7C));
		memory.WriteUInt16(instance + 0x32E, 0);
		InitializePath(instance, memory);
		return instance;
	}

	/// <summary>
	/// The 0x00650FFC resource loader: allocates and constructs the model archive (one of two loader records by the operation mode category check), stores it in
	/// 0x00A8F660 with the two effect kinds for its variant (0x230/0x231 or 0x45/0x46) and registers motion test entry 0x3B. Reads the archive through the global
	/// without a guard, so a failed allocation reads the null archive's +0x430 like the original.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00650FFC)]
	public static void LoadResources(INativeMemory memory, IPulseBlastHost host)
	{
		memory.WriteUInt32(LoadedArchiveGlobal, 0);
		bool category6 = host.IsOperationModeCategory6() != 0;
		uint block = host.New(0x440);
		uint archive = 0;
		if (block != 0)
		{
			host.LoadBml(block, 5, category6 ? FirstLoaderRecord : SecondLoaderRecord);
			archive = block;
		}

		memory.WriteUInt32(LoadedArchiveGlobal, archive);
		memory.WriteUInt32(FirstStoredEffectGlobal, category6 ? 0x230u : 0x45u);
		memory.WriteUInt32(SecondStoredEffectGlobal, category6 ? 0x231u : 0x46u);
		Span<byte> motion = stackalloc byte[14];
		BitConverter.TryWriteBytes(motion, memory.ReadUInt32(archive + 0x430));
		BitConverter.TryWriteBytes(motion[4..], memory.ReadUInt32(MotionNameRecord));
		BitConverter.TryWriteBytes(motion[8..], memory.ReadUInt16(MotionNameRecord + 4));
		BitConverter.TryWriteBytes(motion[10..], memory.ReadUInt16(MotionNameRecord + 6));
		BitConverter.TryWriteBytes(motion[12..], memory.ReadUInt16(MotionNameRecord + 8));
		uint model = host.GetArchiveModel(archive, 0);
		uint textures = host.GetArchiveTextures(memory.ReadUInt32(LoadedArchiveGlobal), 0);
		host.AddMotionEntry(0x3B, model, textures, 0x41200000, 0, motion);
	}
}

/// <summary>The ember drift object (vtable <c>0x00B31458</c>): a drifting emitter that follows the player flags and throws sparks; its deleting destructor, destructor and update.</summary>
public static class EmberDriftObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B31458;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The matrix the update pushes before it rotates and transforms.</summary>
	public const uint ViewMatrix = 0x00A21740;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The 0x006511AC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006511AC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPulseBlastHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006511D0 destructor: stores the vtable, unregisters the entity, releases its colliders, destroys the member at +0xF0 and runs the entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006511D0)]
	public static void Destroy(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyMember(instance + 0xF0);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x0065124C update: counts the player flags the ids at +0xCC.. test as set into the bit mask (+0xE0) and the accumulated amount (+0xE4, step +0xE8);
	/// when the low four bits changed it picks the drift direction (bit 25) from whether the amount fell, drifts the position (+0x38) along the rotated vector
	/// (0, 0, -(+0xEC)) toward or away from the reference (+0xC0) or plays its sound once (bit 24), and, while neither bit 27 is set nor bit 26 clear, throws two
	/// sparks at a random depth about 40 percent of the time. Finally steps the member at +0xF0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065124C)]
	public static void Update(uint instance, INativeMemory memory, IPulseBlastHost host)
	{
		uint flags = memory.ReadUInt32(instance + 0xE0);
		float before = ReadSingle(memory, instance + 0xE4);
		int count = unchecked((int)memory.ReadUInt32(instance + 0xDC));
		memory.WriteUInt32(instance + 0xE4, 0);
		uint changed = flags & 0xF;
		uint low = changed;
		if (count > 0)
		{
			int index = 0;
			while (true)
			{
				if (index > 0)
					memory.WriteUInt32(instance + 0xE0, flags);
				uint set = host.TestPlayerFlag(memory.ReadUInt16(instance + 0xCC + (uint)index * 4)) & 0xFF;
				uint bit = 1u << (index & 31);
				if (set == 1)
				{
					uint current = memory.ReadUInt32(instance + 0xE0);
					WriteSingle(memory, instance + 0xE4, (float)((double)ReadSingle(memory, instance + 0xE4) + ReadSingle(memory, instance + 0xE8)));
					flags = bit | current;
				}
				else
					flags = ~bit & memory.ReadUInt32(instance + 0xE0);
				index++;
				if (!(index < unchecked((int)memory.ReadUInt32(instance + 0xDC))))
					break;
			}

			low = flags & 0xF;
		}

		if ((changed ^ low) != 0)
		{
			double fall = (double)before - ReadSingle(memory, instance + 0xE4);
			if (fall >= 0)
				flags = (flags | 0x2000000) & 0xFEFFFFFF;
			else
				flags &= 0xFCFFFFFF;
		}

		flags &= 0xFBFFFFFF;
		memory.WriteUInt32(instance + 0xE0, flags);
		uint position = instance + 0x38;
		uint state;
		if ((flags & 0x2000000) != 0)
		{
			double distance = host.Distance(instance + 0xC0, position);
			if (distance > ReadSingle(memory, instance + 0xE4))
			{
				Span<float> offset = [0, 0, -ReadSingle(memory, instance + 0xEC)];
				RotateOffset(instance, memory, host, offset);
				WriteSingle(memory, position, (float)((double)ReadSingle(memory, position) - offset[0]));
				WriteSingle(memory, position + 4, (float)((double)ReadSingle(memory, position + 4) - offset[1]));
				WriteSingle(memory, position + 8, (float)((double)ReadSingle(memory, position + 8) - offset[2]));
				state = Drifted(instance, position, memory, host);
			}
			else
				state = PlaySoundOnce(instance, position, memory, host);
		}
		else
		{
			double distance = host.Distance(instance + 0xC0, position);
			if (!(distance >= ReadSingle(memory, instance + 0xE4)))
			{
				Span<float> offset = [0, 0, -ReadSingle(memory, instance + 0xEC)];
				RotateOffset(instance, memory, host, offset);
				WriteSingle(memory, position, (float)(offset[0] + (double)ReadSingle(memory, position)));
				WriteSingle(memory, position + 4, (float)(offset[1] + (double)ReadSingle(memory, position + 4)));
				WriteSingle(memory, position + 8, (float)(offset[2] + (double)ReadSingle(memory, position + 8)));
				state = Drifted(instance, position, memory, host);
			}
			else
				state = PlaySoundOnce(instance, position, memory, host);
		}

		if ((state & 0x8000000) == 0 && (state & 0x4000000) != 0 && (double)host.Rand() / F(0x47000000) < F(0x3ECCCCCD)
			&& host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot), [0x43C80000, 0x42C80000]) != 0)
			ThrowSparks(instance, position, memory, host);

		host.StepMember(instance + 0xF0);
	}

	/// <summary>Pushes the view matrix, rotates it by the yaw (+0x60) and the pitch (+0x5C), transforms the offset in place and pops.</summary>
	private static void RotateOffset(uint instance, INativeMemory memory, IPulseBlastHost host, Span<float> offset)
	{
		host.LoadMatrix(ViewMatrix);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + 0x5C));
		host.TransformVectorInPlace(0, offset);
		host.PopMatrix();
	}

	/// <summary>Marks the drift (bit 26), reports it to the entity sound routine and returns the flags.</summary>
	private static uint Drifted(uint instance, uint position, INativeMemory memory, IPulseBlastHost host)
	{
		memory.WriteUInt32(instance + 0xE0, memory.ReadUInt32(instance + 0xE0) | 0x4000000);
		host.PlayEntitySound(0x438, instance, position, 0, 0);
		return memory.ReadUInt32(instance + 0xE0);
	}

	/// <summary>Plays the sound once (bit 24) when it has not played yet and returns the flags.</summary>
	private static uint PlaySoundOnce(uint instance, uint position, INativeMemory memory, IPulseBlastHost host)
	{
		uint flags = memory.ReadUInt32(instance + 0xE0);
		if ((flags & 0x1000000) != 0)
			return flags;
		host.PlaySound(0x439, position, 0, 0);
		flags = memory.ReadUInt32(instance + 0xE0) | 0x1000000;
		memory.WriteUInt32(instance + 0xE0, flags);
		return flags;
	}

	/// <summary>Throws the two sparks: draws a random depth for each, transforms the offset points by the rotated view matrix and spawns effect 0x42 at each.</summary>
	private static void ThrowSparks(uint instance, uint position, INativeMemory memory, IPulseBlastHost host)
	{
		Span<float> first = [F(0x41200000), F(0x40000000), 0];
		Span<float> second = [F(0xC1200000), F(0x40000000), 0];
		first[2] = (float)((double)host.Rand() / F(0x47000000) * F(0x41F00000) + F(0xC1700000));
		second[2] = (float)((double)host.Rand() / F(0x47000000) * F(0x41F00000) + F(0xC1700000));
		host.LoadMatrix(ViewMatrix);
		host.TranslateByVector(position);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.RotateMatrixX(0, memory.ReadUInt32(instance + 0x5C));
		Span<float> transformed = stackalloc float[3];
		host.TransformPoint(0, first, transformed);
		host.SpawnEffectAt(transformed, 0x42);
		host.TransformPoint(0, second, transformed);
		host.SpawnEffectAt(transformed, 0x42);
		host.PopMatrix();
	}
}
