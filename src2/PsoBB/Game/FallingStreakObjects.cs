using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the falling streak field (<see cref="FallingStreakField"/>) and its spawner (<see cref="FallingStreakSpawner"/>) at <c>0x006636F8..0x00663CCF</c>.</summary>
public interface IFallingStreakHost : INativeObjectHost
{
	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082DCBC: the sine of a 16-bit fixed point angle (angle in <c>ecx</c>), returned in st0.</summary>
	float Sine(int angle);

	/// <summary>0x0082DDD8: the cosine of a 16-bit fixed point angle (angle in <c>ecx</c>), returned in st0.</summary>
	float Cosine(int angle);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to the vector at <paramref name="target"/> (<c>ecx</c>), in place.</summary>
	void AddVector(uint target, uint addend);

	/// <summary>0x0078EA50: the squared distance of the position at <paramref name="first"/> and the local record <paramref name="second"/> in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	float PlanarDistanceSquared(uint first, ReadOnlySpan<uint> second);

	/// <summary>0x0082F9C4: subtracts the vector at <paramref name="other"/> (<c>edx</c>) from the three floats <paramref name="point"/> (<c>ecx</c>, a local record), in place.</summary>
	void SubtractVector(Span<uint> point, uint other);

	/// <summary>0x0082DF08: normalizes the three floats <paramref name="vector"/> (<c>ecx</c>, a local record) in place; the length it leaves in st0 is discarded.</summary>
	void NormalizeVector(Span<uint> vector);

	/// <summary>0x007A902C: sets the render states the streaks are drawn in (cdecl, no arguments).</summary>
	void BeginStreakRender();

	/// <summary>0x007A9044: restores the render states after the streaks (cdecl, no arguments).</summary>
	void EndStreakRender();

	/// <summary>0x0061CDB0: the debug print called with one argument before each streak is placed, a native no-op (cdecl).</summary>
	void PrintDebug(uint code);

	/// <summary>0x0061CDB0: the debug print called once after the last streak with nothing pushed for it, a native no-op (cdecl).</summary>
	void PrintDebugTrailer();

	/// <summary>0x0082C07C: draws a streak from the record (cdecl, three arguments: the record address, 1 and 0x40).</summary>
	void DrawStreak(uint record, uint first, uint second);

	/// <summary>0x006DC358: the build mode (cdecl).</summary>
	uint GetBuildMode();

	/// <summary>0x00807AC0: the current operation mode (cdecl).</summary>
	uint GetOperationMode();
}

/// <summary>
/// The falling streak field (vtable <c>0x00B34290</c>, 0x220 bytes): up to 16 streaks of 0x20 bytes each from +0x1C (active word, position, velocity, floor at +0x1C), scattered around the camera on construction, moved
/// every update and drawn as lines from the camera-relative record.
/// </summary>
public static class FallingStreakField
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34290;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C8878;

	/// <summary>The camera pointer the streaks are placed around; its position is at +0x178 and its angle at +0x194.</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The pointer to the record the draw fills before it draws a streak (position at +0, offset vector at +0xC).</summary>
	public const uint RecordPointerGlobal = 0x009C889C;

	/// <summary>The divisor of the random numbers, the radius scale, the angle factor, offset, scale and divisor, the height offset, and the velocity scale, offset and scale.</summary>
	public const uint RandomDivisorGlobal = 0x009390BC, RadiusScaleGlobal = 0x009390A8, AngleFactorGlobal = 0x009390B4, AngleOffsetGlobal = 0x009390B8,
		AngleScaleGlobal = 0x009390B0, AngleDivisorGlobal = 0x009390AC, HeightOffsetGlobal = 0x009390A4, SpreadScaleGlobal = 0x009390A0,
		FallScaleGlobal = 0x00939098, FallOffsetGlobal = 0x0093909C;

	/// <summary>The squared distance from the camera at which a streak is no longer drawn.</summary>
	public const uint DrawLimitGlobal = 0x009390C4;

	private const uint FloorBits = 0xC1A00000;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float F(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);

	/// <summary>The 0x006636F8 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006636F8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFallingStreakHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0066371C destructor: stores the vtable and runs the task object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066371C)]
	public static void Destroy(uint instance, INativeMemory memory, IFallingStreakHost host) => NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The 0x0066376C constructor (thiscall, parent and streak count, ret 8): runs the task object base constructor, stores the vtable and descriptor, stores the count (unsigned, at most 16) in +0x21C and scatters
	/// the streaks with <see cref="Scatter"/>. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="count">The requested streak count.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066376C)]
	public static uint Construct(uint instance, uint parent, uint count, INativeMemory memory, IFallingStreakHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		memory.WriteUInt32(instance + 0x21C, count > 0x10 ? 0x10 : count);
		Scatter(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x006637AC update (vtable slot 1): adds the velocity (+0x10) to the position (+4) of every active streak and deactivates the ones whose height (+8) fell below their floor (+0x1C, or not comparable);
	/// when none is left active it sets bit 0 of the flags word.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006637AC)]
	public static void Update(uint instance, INativeMemory memory, IFallingStreakHost host)
	{
		uint count = memory.ReadUInt32(instance + 0x21C);
		uint alive = 0;
		for (uint index = 0; index < count; index++)
		{
			uint entry = instance + 0x1C + index * 0x20;
			if (memory.ReadUInt32(entry) == 0)
				continue;
			host.AddVector(entry + 4, entry + 0x10);
			if (F(memory, entry + 8) >= F(memory, entry + 0x1C))
				alive++;
			else
				memory.WriteUInt32(entry, 0);
		}

		if (alive == 0)
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The 0x00663820 draw (vtable slot 2): sets the render states and, for every active streak, writes its position into the draw record, skips it when its planar squared distance from the camera position (+0x178) reaches
	/// the limit, normalizes a copy of its velocity (the scaled copy is never read), subtracts the velocity from a copy of its position into the offset vector of the record and draws the record.
	/// The object's debug print is called with 5 before each streak and once more with no argument after the last.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663820)]
	public static void Draw(uint instance, INativeMemory memory, IFallingStreakHost host)
	{
		host.BeginStreakRender();
		uint count = memory.ReadUInt32(instance + 0x21C);
		for (uint index = 0; index < count; index++)
		{
			uint entry = instance + 0x1C + index * 0x20;
			if (memory.ReadUInt32(entry) == 0)
				continue;
			host.PrintDebug(5);
			uint record = memory.ReadUInt32(RecordPointerGlobal);
			memory.WriteUInt32(record, memory.ReadUInt32(entry + 4));
			memory.WriteUInt32(record + 4, memory.ReadUInt32(entry + 8));
			memory.WriteUInt32(record + 8, memory.ReadUInt32(entry + 0xC));
			Span<uint> point = [memory.ReadUInt32(entry + 4), memory.ReadUInt32(entry + 8), memory.ReadUInt32(entry + 0xC)];
			float distance = host.PlanarDistanceSquared(memory.ReadUInt32(CameraGlobal) + 0x178, point);
			if (distance >= F(memory, DrawLimitGlobal))
				continue;
			Span<uint> velocity = [memory.ReadUInt32(entry + 0x10), memory.ReadUInt32(entry + 0x14), memory.ReadUInt32(entry + 0x18)];
			host.NormalizeVector(velocity);
			host.SubtractVector(point, entry + 0x10);
			memory.WriteUInt32(record + 0xC, point[0]);
			memory.WriteUInt32(record + 0x10, point[1]);
			memory.WriteUInt32(record + 0x14, point[2]);
			host.DrawStreak(RecordPointerGlobal, 1, 0x40);
		}

		host.PrintDebugTrailer();
		host.EndStreakRender();
	}

	/// <summary>
	/// The 0x00663964 scatter: for every streak it places the position at a random angle and radius around the camera (+0x178..+0x180, the height raised by a constant), draws a random spread velocity (+0x10, +0x14 negated
	/// and offset to fall, +0x18), sets the floor (+0x1C) to -20.0 and activates it. Each streak takes five random numbers in the order radius, angle, two spreads, third spread.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663964)]
	public static void Scatter(uint instance, INativeMemory memory, IFallingStreakHost host)
	{
		uint count = memory.ReadUInt32(instance + 0x21C);
		for (uint index = 0; index < count; index++)
		{
			uint entry = instance + 0x1C + index * 0x20;
			float radius = (float)((double)host.Rand() / F(memory, RandomDivisorGlobal) * F(memory, RadiusScaleGlobal));
			double angleSource = (double)host.Rand() / F(memory, RandomDivisorGlobal) * F(memory, AngleFactorGlobal);
			angleSource += F(memory, AngleOffsetGlobal);
			angleSource *= F(memory, AngleScaleGlobal);
			angleSource /= F(memory, AngleDivisorGlobal);
			int angle = unchecked(FloatingPointMath.TruncateToInt32(angleSource) - (int)memory.ReadUInt32(memory.ReadUInt32(CameraGlobal) + 0x194));
			float offsetX = (float)((double)host.Cosine(angle) * radius);
			float offsetZ = host.Sine(angle);
			uint camera = memory.ReadUInt32(CameraGlobal);
			memory.WriteUInt32(entry + 4, Bits((float)((double)F(memory, camera + 0x178) + offsetX)));
			memory.WriteUInt32(entry + 8, Bits((float)((double)F(memory, camera + 0x17C) + F(memory, HeightOffsetGlobal))));
			memory.WriteUInt32(entry + 0xC, Bits((float)((double)offsetZ * radius + F(memory, camera + 0x180))));
			memory.WriteUInt32(entry + 0x10, Bits((float)((double)host.Rand() / F(memory, RandomDivisorGlobal) * F(memory, SpreadScaleGlobal))));
			memory.WriteUInt32(entry + 0x14, Bits((float)-((double)host.Rand() / F(memory, RandomDivisorGlobal) * F(memory, FallScaleGlobal) + F(memory, FallOffsetGlobal))));
			memory.WriteUInt32(entry + 0x1C, FloorBits);
			memory.WriteUInt32(entry + 0x18, Bits((float)((double)host.Rand() / F(memory, RandomDivisorGlobal) * F(memory, SpreadScaleGlobal))));
			memory.WriteUInt32(entry, 1);
		}
	}
}

/// <summary>The falling streak spawner (vtable <c>0x00B34320</c>, 0x20 bytes): a countdown at +0x1C that creates a <see cref="FallingStreakField"/> every third update.</summary>
public static class FallingStreakSpawner
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B34320;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint DescriptorGlobal = 0x009C88AC;

	/// <summary>The global the parent task list is read from.</summary>
	public const uint ParentGlobal = 0x00ACA334;

	/// <summary>The operation mode in which the field gets 0x24 streaks (capped to 16) instead of 9.</summary>
	public const uint DenseOperationMode = 0x1E;

	/// <summary>The size of a falling streak field.</summary>
	public const int FieldSize = 0x220;

	/// <summary>The size of the spawner.</summary>
	public const int SpawnerSize = 0x20;

	/// <summary>The 0x00663ADC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663ADC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFallingStreakHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00663B00 destructor: stores the vtable and runs the task object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663B00)]
	public static void Destroy(uint instance, INativeMemory memory, IFallingStreakHost host) => NativeObjects.Destroy(instance, Vtable, memory, host);

	/// <summary>
	/// The 0x00663B50 update (vtable slot 1): counts the countdown (+0x1C) down and, once it goes below zero, allocates a falling streak field and constructs it with 0x24 streaks in the operation mode 0x1E and 9 in any other,
	/// then resets the countdown to 2. A failed allocation skips the construction only.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663B50)]
	public static void Update(uint instance, INativeMemory memory, IFallingStreakHost host)
	{
		int countdown = unchecked((int)memory.ReadUInt32(instance + 0x1C)) - 1;
		memory.WriteUInt32(instance + 0x1C, unchecked((uint)countdown));
		if (countdown >= 0)
			return;
		uint streaks = host.GetOperationMode() == DenseOperationMode ? 0x24u : 9u;
		uint field = host.Allocate(FieldSize);
		if (field != 0)
			FallingStreakField.Construct(field, memory.ReadUInt32(ParentGlobal), streaks, memory, host);
		memory.WriteUInt32(instance + 0x1C, 2);
	}

	/// <summary>The 0x00663C2C factory: outside the build mode 0 it does nothing; otherwise it allocates a spawner (0x20 bytes) and constructs it with the parent in <c>0x00ACA334</c> when the allocation worked.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00663C2C)]
	public static void Create(INativeMemory memory, IFallingStreakHost host)
	{
		if (host.GetBuildMode() != 0)
			return;
		uint spawner = host.Allocate(SpawnerSize);
		if (spawner != 0)
			Construct(spawner, memory.ReadUInt32(ParentGlobal), memory, host);
	}

	/// <summary>The 0x00663CA4 constructor (thiscall, parent, ret 4): runs the task object base constructor, stores the vtable and descriptor and sets the countdown (+0x1C) to 2. Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00663CA4)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IFallingStreakHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		memory.WriteUInt32(instance + 0x1C, 2);
		return instance;
	}
}
