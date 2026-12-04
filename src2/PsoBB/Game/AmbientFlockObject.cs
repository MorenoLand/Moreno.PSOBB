using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the ambient flock object (vtable <c>0x00B32A70</c>) and of its shared archive.</summary>
public interface IAmbientFlockObjectHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity base constructor (thiscall, one argument, ret 4): the task list.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list argument.</param>
	void ConstructEntityBase(uint instance, uint taskList);

	/// <summary>0x007BA1F0: the field entity destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x0082E960: frees heap memory (cdecl).</summary>
	/// <param name="pointer">The block.</param>
	void FreeMemory(uint pointer);

	/// <summary>0x0082E940: allocates heap memory (cdecl); zero on failure.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateBlock(int size);

	/// <summary>0x008581C5: allocates a block with <c>new</c> (cdecl); zero on failure.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The block, or zero.</returns>
	uint NewObject(int size);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	/// <returns>A value in 0..0x7FFF.</returns>
	int NextRandom();

	/// <summary>0x00671040: reports whether the trigger state is set (no arguments; 1 or 0).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	uint QueryTrigger();

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	uint GetCurrentArea();

	/// <summary>0x007B4D18: finds an entity by its 16-bit id (cdecl, one argument).</summary>
	/// <param name="id">The id.</param>
	/// <returns>The entity, or zero.</returns>
	uint FindEntity(uint id);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B7A84: constructs a model archive (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The file descriptor in the image.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, uint kind, uint descriptor, uint argument2, uint argument3, uint argument4);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The motion.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, the float frame on the stack, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The frame (float bits).</param>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082FA9C: sets bit 0 of the draw option word at <c>0x00AE6DC8</c> (no arguments).</summary>
	void BeginPosedDraw();

	/// <summary>0x0082FAAC: clears bit 0 of the draw option word at <c>0x00AE6DC8</c> (no arguments).</summary>
	void EndPosedDraw();

	/// <summary>0x007A94A0: selects a render mode (cdecl, one argument).</summary>
	/// <param name="mode">The mode.</param>
	void SetRenderMode(uint mode);

	/// <summary>0x007A94B0: restores the saved render mode (no arguments).</summary>
	void RestoreRenderMode();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void Translate(uint vector);

	/// <summary>0x008316B4: translates a matrix by a vector (matrix in <c>ecx</c>, vector in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="vector">The vector.</param>
	void TranslateMatrix(uint matrix, uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix, or zero for the stack head.</param>
	/// <param name="angle">The angle.</param>
	void RotateY(uint matrix, uint angle);
}

/// <summary>
/// The ambient flock object (vtable <c>0x00B32A70</c>, 0xA4 bytes): a field entity that owns an array of 0x44-byte boids which drift, bounce inside
/// bounds, wander around a target and steer away from a nearby entity, and that draws each boid as a model of a shared archive
/// (<see cref="ArchiveGlobal"/>) chosen by the area variant (<see cref="VariantGlobal"/>).
/// </summary>
public static class AmbientFlockObject
{
	/// <summary>The vtable the constructor and the destructor store.</summary>
	public const uint Vtable = 0x00B32A70;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0xA4;

	/// <summary>The size of one boid.</summary>
	public const uint BoidSize = 0x44;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The global the debug draw suppression flag lives in (the draw returns while it is 1).</summary>
	public const uint DrawSuppressGlobal = 0x00A16380;

	/// <summary>The global with the camera record (position at +0x178).</summary>
	public const uint CameraGlobal = 0x00A48A54;

	/// <summary>The global with the 16-bit id of the entity the boids avoid.</summary>
	public const uint AvoidEntityIdGlobal = 0x00A9C4F4;

	/// <summary>The global with the shared boid archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F878;

	/// <summary>The global with the area variant (0..4).</summary>
	public const uint VariantGlobal = 0x00A8F87C;

	/// <summary>The global the constructor copies to +4.</summary>
	public const uint CopiedGlobal = 0x009C7FA8;

	/// <summary>The area id for which the draw uses the plain model path.</summary>
	public const uint PlainDrawArea = 0x1C;

	/// <summary>The offset of the position (three floats).</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the rotation record (three dwords, the yaw is the middle one).</summary>
	public const uint RotationOffset = 0x5C;

	/// <summary>The offset of the yaw.</summary>
	public const uint YawOffset = 0x60;

	/// <summary>The offset of the bounds (three floats), which the constructor also hands to the initialization as the spread.</summary>
	public const uint BoundsOffset = 0x68;

	/// <summary>The offset of the state word.</summary>
	public const uint StateOffset = 0x90;

	/// <summary>The offset of the state timer word.</summary>
	public const uint StateTimerOffset = 0x92;

	/// <summary>The offset of the boid count.</summary>
	public const uint CountOffset = 0x94;

	/// <summary>The offset of the frame counter.</summary>
	public const uint FrameOffset = 0x98;

	/// <summary>The offset of the larger of the two floats the constructor compares.</summary>
	public const uint LargerExtentOffset = 0x9C;

	/// <summary>The offset of the boid array.</summary>
	public const uint BoidsOffset = 0xA0;

	/// <summary>The offset of the vtable slot the draw calls first (the in-view check).</summary>
	public const uint InViewSlotOffset = 0x24;

	/// <summary>The first range argument of the in-view check (400.0).</summary>
	public const uint InViewFirstRange = 0x43C80000;

	/// <summary>The second range argument of the in-view check (200.0).</summary>
	public const uint InViewSecondRange = 0x43480000;

	/// <summary>The tuning constant the heading follow multiplies the 16-bit heading difference by.</summary>
	public const uint HeadingFollowScale = 0x009383A8;

	/// <summary>The tuning constant of the ordinary velocity jitter.</summary>
	public const uint JitterScale = 0x009383AC;

	/// <summary>The tuning constant of the slow jitter and the numerator of the avoidance speed.</summary>
	public const uint SlowJitterScale = 0x009383B0;

	/// <summary>The tuning constant that scales the horizontal velocity each step.</summary>
	public const uint HorizontalDamping = 0x009383B4;

	/// <summary>The tuning constant that scales the vertical velocity each step.</summary>
	public const uint VerticalDamping = 0x009383B8;

	/// <summary>The tuning constant added to the vertical velocity each step.</summary>
	public const uint Gravity = 0x009383BC;

	/// <summary>The tuning constant the yaw follow multiplies the difference by.</summary>
	public const uint YawFollowScale = 0x009383C0;

	/// <summary>The tuning constant below which a jitter roll applies.</summary>
	public const uint JitterChance = 0x009383C4;

	/// <summary>The tuning constant that scales the avoidance timer.</summary>
	public const uint AvoidTimerScale = 0x009383C8;

	/// <summary>The tuning constant that scales the jitter spread.</summary>
	public const uint JitterSpread = 0x009383CC;

	/// <summary>The tuning constant added to a random fraction to center it.</summary>
	public const uint JitterBias = 0x009383D0;

	/// <summary>The tuning constant that scales the slow timer.</summary>
	public const uint SlowTimerScale = 0x009383D4;

	/// <summary>The divisor of a random value (32768.0).</summary>
	public const uint RandomDivisor = 0x009383D8;

	/// <summary>The squared speed below which a boid counts as slow.</summary>
	public const uint SlowSpeedSquared = 0x009383DC;

	/// <summary>The squared distance below which the avoided entity pushes a boid away.</summary>
	public const uint AvoidDistanceSquared = 0x009383E0;

	/// <summary>The squared distance from the target at which a boid wanders.</summary>
	public const uint WanderDistanceSquared = 0x009383E4;

	/// <summary>The depth speed above which the heading follows the velocity.</summary>
	public const uint HeadingSpeedThreshold = 0x009383E8;

	/// <summary>The constant the draw multiplies the angle difference by.</summary>
	public const uint DrawAngleScale = 0x00938320;

	/// <summary>The table of per-variant limits (three floats per variant).</summary>
	public const uint WingCycleLimitTable = 0x00938330;

	/// <summary>The table of per-variant phase steps (three floats per variant).</summary>
	public const uint WingCycleStepTable = 0x0093836C;

	/// <summary>The double that scales an angle in radians (65536.0).</summary>
	public const uint AngleScale = 0x009382F8;

	/// <summary>The double an angle in radians is divided by (the full turn).</summary>
	public const uint AngleDivisor = 0x009382F0;

	/// <summary>The constant the initialization multiplies a random fraction by for the start timer.</summary>
	public const uint StartTimerScale = 0x00938300;

	/// <summary>The initialization's spread scale.</summary>
	public const uint SpreadScale = 0x00938308;

	/// <summary>The initialization's random divisor (32768.0).</summary>
	public const uint InitializeRandomDivisor = 0x0093830C;

	/// <summary>The initialization's bias added to a random fraction.</summary>
	public const uint SpreadBias = 0x00938310;

	/// <summary>The three tuning floats the <c>0x0065A500</c> initializer writes.</summary>
	public const uint FirstTuning = 0x00A8F848;

	/// <summary>The three tuning floats the <c>0x0065A538</c> initializer writes.</summary>
	public const uint SecondTuning = 0x00A8F858;

	/// <summary>The three tuning floats the <c>0x0065B218</c> initializer writes.</summary>
	public const uint ThirdTuning = 0x00A8F86C;

	/// <summary>The global flag the two setters write.</summary>
	public const uint FlagGlobal = 0x00A8F864;

	private static float Single(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static double Double(INativeMemory memory, uint address) =>
		BitConverter.UInt64BitsToDouble(memory.ReadUInt32(address) | ((ulong)memory.ReadUInt32(unchecked(address + 4)) << 32));

	private static void WriteSingle(INativeMemory memory, uint address, double value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits((float)value));

	private static void WriteTuning(INativeMemory memory, uint address)
	{
		memory.WriteUInt32(address, 0x3F800000);
		memory.WriteUInt32(address + 4, 0x41000000);
		memory.WriteUInt32(address + 8, 0x3FC00000);
	}

	/// <summary>The <c>0x0065A500</c> initializer: stores 1.0, 8.0 and 1.5 at <see cref="FirstTuning"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A500)]
	public static void InitializeFirstTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		WriteTuning(memory, FirstTuning);
	}

	/// <summary>The <c>0x0065A538</c> initializer: stores 1.0, 8.0 and 1.5 at <see cref="SecondTuning"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A538)]
	public static void InitializeSecondTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		WriteTuning(memory, SecondTuning);
	}

	/// <summary>The <c>0x0065B218</c> initializer: stores 1.0, 8.0 and 1.5 at <see cref="ThirdTuning"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065B218)]
	public static void InitializeThirdTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		WriteTuning(memory, ThirdTuning);
	}

	/// <summary>The <c>0x0065A520</c> setter: clears <see cref="FlagGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A520)]
	public static void ClearFlag(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(FlagGlobal, 0);
	}

	/// <summary>The <c>0x0065A52C</c> setter: sets <see cref="FlagGlobal"/> to 1.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065A52C)]
	public static void SetFlag(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(FlagGlobal, 1);
	}

	/// <summary>The <c>0x0065A558</c> deleting destructor (ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065A558)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The <c>0x0065A57C</c> destructor: stores the vtable, frees the boid array when there is one and clears the field, then runs the field entity destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065A57C)]
	public static void Destroy(uint instance, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint boids = memory.ReadUInt32(instance + BoidsOffset);
		memory.WriteUInt32(instance, Vtable);
		if (boids != 0)
		{
			host.FreeMemory(boids);
			memory.WriteUInt32(instance + BoidsOffset, 0);
		}

		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The <c>0x0065B068</c> factory (cdecl, one argument; not in functions.tsv): allocates <see cref="ObjectSize"/> bytes and, when that succeeds, runs
	/// <see cref="Construct"/> under the task list at <see cref="TaskListGlobal"/>.
	/// </summary>
	/// <param name="data">The address of the spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065B068)]
	public static uint Create(uint data, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
		{
			return 0;
		}

		Construct(instance, memory.ReadUInt32(TaskListGlobal), data, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x0065B0E4</c> constructor (ret 8): runs the field entity base constructor, stores the vtable and takes the position, the rotation, the bounds and the
	/// larger of the two extents from the spawn data. It sizes the boid array from the three counts (at least one), initializes the boids and marks the
	/// task for release when that fails.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	/// <param name="data">The address of the spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065B0E4)]
	public static uint Construct(uint instance, uint taskList, uint data, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, taskList);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(CopiedGlobal));
		memory.WriteUInt32(instance + BoidsOffset, 0);
		memory.WriteUInt32(instance + PositionOffset, memory.ReadUInt32(data + 0xC));
		memory.WriteUInt32(instance + PositionOffset + 4, memory.ReadUInt32(data + 0x10));
		memory.WriteUInt32(instance + PositionOffset + 8, memory.ReadUInt32(data + 0x14));
		memory.WriteUInt32(instance + RotationOffset, memory.ReadUInt32(data + 0x18));
		memory.WriteUInt32(instance + RotationOffset + 4, memory.ReadUInt32(data + 0x1C));
		memory.WriteUInt32(instance + RotationOffset + 8, memory.ReadUInt32(data + 0x20));
		double first = Single(memory, data + 0x24);
		memory.WriteUInt32(instance + BoundsOffset, memory.ReadUInt32(data + 0x24));
		double second = Single(memory, data + 0x28);
		memory.WriteUInt32(instance + BoundsOffset + 4, memory.ReadUInt32(data + 0x28));
		memory.WriteUInt32(instance + BoundsOffset + 8, memory.ReadUInt32(data + 0x2C));
		WriteSingle(memory, instance + LargerExtentOffset, second > first ? second : first);
		int count = unchecked((int)memory.ReadUInt32(data + 0x30) + (int)memory.ReadUInt32(data + 0x34) + (int)memory.ReadUInt32(data + 0x38));
		memory.WriteUInt32(instance + FrameOffset, 0);
		if (!(count > 1))
		{
			count = 1;
		}

		memory.WriteUInt32(instance + CountOffset, unchecked((uint)count));
		if (InitializeBoids(instance, instance + BoundsOffset, memory.ReadUInt32(data + 0x30), memory.ReadUInt32(data + 0x34), memory, host) == 0)
		{
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		}

		return instance;
	}

	/// <summary>
	/// The <c>0x0065B468</c> boid initialization (thiscall, ret 0xC): sets the state word (0 when the area variant is 0 and the trigger is set, else 3), clears
	/// the state timer and allocates the 0x44-byte boids. Each boid starts at a random point inside the spread vector, at rest, of kind 0 for the first
	/// <paramref name="firstCount"/>, 1 for the next <paramref name="secondCount"/> and 2 afterwards, with random timer and phase.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="spread">The address of the spread vector (three floats).</param>
	/// <param name="firstCount">The number of kind 0 boids.</param>
	/// <param name="secondCount">The number of kind 1 boids.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the boids were created, otherwise 0.</returns>
	[Original(0x0065B468)]
	public static uint InitializeBoids(uint instance, uint spread, uint firstCount, uint secondCount, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(VariantGlobal) == 0 && host.QueryTrigger() != 0)
		{
			memory.WriteUInt16(instance + StateOffset, 0);
		}
		else
		{
			memory.WriteUInt16(instance + StateOffset, 3);
		}

		memory.WriteUInt16(instance + StateTimerOffset, 0);
		int count = unchecked((int)memory.ReadUInt32(instance + CountOffset));
		if (!(count > 0))
		{
			return 0;
		}

		uint boids = host.AllocateBlock(unchecked(count * (int)BoidSize));
		memory.WriteUInt32(instance + BoidsOffset, boids);
		if (boids == 0)
		{
			return 0;
		}

		int first = unchecked((int)firstCount);
		int boundary = unchecked(first + (int)secondCount);
		double divisor = Single(memory, InitializeRandomDivisor);
		double bias = Single(memory, SpreadBias);
		double scale = Single(memory, SpreadScale);
		uint boid = boids;
		int index = 0;
		do
		{
			for (uint axis = 0; axis < 12; axis += 4)
			{
				double fraction = (double)host.NextRandom() / divisor;
				WriteSingle(memory, boid + axis, (fraction + bias) * Single(memory, spread + axis) * scale);
			}

			memory.WriteUInt32(boid + 0x18, 0);
			memory.WriteUInt32(boid + 0x1C, 0);
			memory.WriteUInt32(boid + 0x20, 0);
			if (index < first)
			{
				memory.WriteUInt16(boid + 0x30, 0);
			}
			else if (index < boundary)
			{
				memory.WriteUInt16(boid + 0x30, 1);
			}
			else
			{
				memory.WriteUInt16(boid + 0x30, 2);
			}

			double timer = (double)host.NextRandom() / Single(memory, InitializeRandomDivisor) * Single(memory, StartTimerScale);
			memory.WriteUInt32(boid + 0x24, 0);
			memory.WriteUInt16(boid + 0x32, unchecked((ushort)FloatingPointMath.TruncateToInt32(timer)));
			double phase = (double)host.NextRandom() / Single(memory, InitializeRandomDivisor);
			memory.WriteUInt32(boid + 0xC, 0);
			WriteSingle(memory, boid + 0x28, phase);
			memory.WriteUInt32(boid + 0x10, 0);
			memory.WriteUInt16(boid + 0x2C, 0);
			memory.WriteUInt16(boid + 0x2E, 0);
			memory.WriteUInt32(boid + 0x14, 0);
			memory.WriteUInt32(boid + 0x38, 0);
			memory.WriteUInt32(boid + 0x34, 0);
			index++;
			boid = unchecked(boid + BoidSize);
		}
		while (index < unchecked((int)memory.ReadUInt32(instance + CountOffset)));
		return 1;
	}

	/// <summary>
	/// The <c>0x0065AFB8</c> state step (thiscall): while the area variant is 0 it moves the state word 0 to 2 (with a 40 frame timer) when the trigger is clear,
	/// counts the timer down to state 3, and returns to 0 from the other states when the trigger is set.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the flock is in state 3 (or the variant is not 0), otherwise 0.</returns>
	[Original(0x0065AFB8)]
	public static uint AdvanceState(uint instance, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(VariantGlobal) != 0)
		{
			return 1;
		}

		int state = (short)memory.ReadUInt16(instance + StateOffset);
		if (state == 0)
		{
			if (host.QueryTrigger() == 0)
			{
				memory.WriteUInt16(instance + StateOffset, 2);
				memory.WriteUInt16(instance + StateTimerOffset, 0x28);
				state = 2;
			}
			else
			{
				state = (short)memory.ReadUInt16(instance + StateOffset);
			}
		}
		else if (state == 2)
		{
			short timer = unchecked((short)((short)memory.ReadUInt16(instance + StateTimerOffset) - 1));
			memory.WriteUInt16(instance + StateTimerOffset, unchecked((ushort)timer));
			if (!(timer > 0))
			{
				memory.WriteUInt16(instance + StateOffset, 3);
				state = 3;
			}
		}
		else if (host.QueryTrigger() == 0)
		{
			state = (short)memory.ReadUInt16(instance + StateOffset);
		}
		else
		{
			memory.WriteUInt16(instance + StateOffset, 0);
			state = 0;
		}

		return state == 3 ? 1u : 0u;
	}

	/// <summary>The <c>0x0065B1F8</c> release: deletes the shared archive when there is one and clears <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B1F8)]
	public static void ReleaseArchive(INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
		{
			return;
		}

		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The <c>0x0065B238</c> archive load: picks the area variant from the current area (0x18: 1, 0x1B and 0x22: 2, 0x1C: 3, 0x1D: 4, otherwise 0), stores it
	/// at <see cref="VariantGlobal"/>, builds a 0x440-byte archive from the variant's file descriptor and stores it (or zero when the allocation failed) at
	/// <see cref="ArchiveGlobal"/>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065B238)]
	public static void LoadArchive(INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint area = host.GetCurrentArea();
		uint variant;
		uint descriptor;
		switch (area)
		{
			case 0x18:
				variant = 1;
				descriptor = 0x009C7F08;
				break;
			case 0x1B:
			case 0x22:
				variant = 2;
				descriptor = 0x009C7F38;
				break;
			case 0x1C:
				variant = 3;
				descriptor = 0x009C7F68;
				break;
			case 0x1D:
				variant = 4;
				descriptor = 0x009C7F98;
				break;
			default:
				variant = 0;
				descriptor = 0x009C7ED8;
				break;
		}

		memory.WriteUInt32(VariantGlobal, variant);
		uint archive = host.NewObject(0x440);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, descriptor, 0, 0, 0);
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
	}

	/// <summary>
	/// The native-memory form of the <c>0x0065A5F0</c> update (vtable slot 1, attributed to <c>AmbientFlockController.Step</c>): moves, bounces, steers and jitters every boid, then turns heading, yaw and phase.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	public static void Update(uint instance, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint boid = memory.ReadUInt32(instance + BoidsOffset);
		if (boid == 0)
		{
			return;
		}

		uint count = memory.ReadUInt32(instance + CountOffset);
		if (count != 0)
		{
			float offsetZ = 0;
			float offsetY = 0;
			float offsetX = 0;
			uint remaining = unchecked(count - 1);
			do
			{
				int steps = unchecked((int)remaining + (int)memory.ReadUInt32(instance + FrameOffset));
				short timer = unchecked((short)((short)memory.ReadUInt16(boid + 0x32) - 1));
				memory.WriteUInt16(boid + 0x32, timer > 0 ? unchecked((ushort)timer) : (ushort)0);
				double x = (double)Single(memory, boid) + Single(memory, boid + 0x18);
				double y = (double)Single(memory, boid + 4) + Single(memory, boid + 0x1C);
				double z = (double)Single(memory, boid + 8) + Single(memory, boid + 0x20);
				WriteSingle(memory, boid, x);
				WriteSingle(memory, boid + 4, y);
				WriteSingle(memory, boid + 8, z);
				if ((double)FloatingPointMath.Absolute((float)x) >= Single(memory, instance + BoundsOffset))
				{
					double velocity = Single(memory, boid + 0x18);
					WriteSingle(memory, boid, (double)Single(memory, boid) - velocity);
					WriteSingle(memory, boid + 0x18, -velocity);
				}

				if ((double)FloatingPointMath.Absolute(Single(memory, boid + 4)) >= Single(memory, instance + BoundsOffset + 4))
				{
					double velocity = Single(memory, boid + 0x1C);
					WriteSingle(memory, boid + 4, (double)Single(memory, boid + 4) - velocity);
					WriteSingle(memory, boid + 0x1C, -velocity);
				}

				double depthVelocity = Single(memory, boid + 0x20);
				if ((double)FloatingPointMath.Absolute(Single(memory, boid + 8)) >= Single(memory, instance + BoundsOffset + 8))
				{
					WriteSingle(memory, boid + 8, (double)Single(memory, boid + 8) - depthVelocity);
					depthVelocity = -depthVelocity;
				}

				double verticalVelocity = ((double)Single(memory, Gravity) + Single(memory, boid + 0x1C)) * Single(memory, VerticalDamping);
				double horizontalVelocity = (double)Single(memory, boid + 0x18) * Single(memory, HorizontalDamping);
				double damping = Single(memory, HorizontalDamping);
				WriteSingle(memory, boid + 0x1C, verticalVelocity);
				WriteSingle(memory, boid + 0x18, horizontalVelocity);
				WriteSingle(memory, boid + 0x20, depthVelocity * damping);
				uint mode = memory.ReadUInt32(boid + 0x38);
				bool skip = false;
				if (mode == 1)
				{
					double toTarget = Square((double)Single(memory, boid + 0xC) - Single(memory, boid))
						+ Square((double)Single(memory, boid + 0x10) - Single(memory, boid + 4));
					toTarget += Square((double)Single(memory, boid + 0x14) - Single(memory, boid + 8));
					if (!(toTarget >= Single(memory, WanderDistanceSquared)))
					{
						memory.WriteUInt32(boid + 0x38, 0);
					}
					else if ((steps & 7) == 0)
					{
						skip = true;
					}
					else
					{
						steps >>= 3;
					}
				}

				if (skip)
				{
					boid = unchecked(boid + BoidSize);
					remaining = unchecked(remaining - 1);
					continue;
				}

				if ((steps & 7) == 0 && (short)memory.ReadUInt16(boid + 0x32) == 0)
				{
					uint entity = host.FindEntity(memory.ReadUInt16(AvoidEntityIdGlobal));
					double avoidLimit = Single(memory, AvoidDistanceSquared);
					float nearest = (float)avoidLimit;
					if (entity != 0)
					{
						double dx = ((double)Single(memory, entity + 0x38) - Single(memory, instance + PositionOffset)) - Single(memory, boid);
						double dy = ((double)Single(memory, entity + 0x3C) - Single(memory, instance + PositionOffset + 4)) - Single(memory, boid + 4);
						double dz = ((double)Single(memory, entity + 0x40) - Single(memory, instance + PositionOffset + 8)) - Single(memory, boid + 8);
						offsetX = (float)dx;
						offsetY = (float)dy;
						offsetZ = (float)dz;
						double distance = ((dz * dz) + (dy * dy)) + (dx * dx);
						nearest = (float)(distance < avoidLimit || double.IsNaN(distance) ? distance : avoidLimit);
					}

					if (!((double)nearest >= avoidLimit))
					{
						double timerRoll = (double)host.NextRandom() / Single(memory, RandomDivisor) * Single(memory, SlowTimerScale) * Single(memory, AvoidTimerScale);
						memory.WriteUInt16(boid + 0x32, unchecked((ushort)FloatingPointMath.TruncateToInt32(timerRoll)));
						double argument = nearest;
						double root = !(argument >= 0.0) ? -Math.Sqrt(-argument) : Math.Sqrt(argument);
						double speed = Single(memory, SlowJitterScale) / root;
						double pushX = offsetX * speed;
						double pushY = offsetY * speed;
						double pushZ = offsetZ * speed;
						offsetX = (float)pushX;
						offsetY = (float)pushY;
						offsetZ = (float)pushZ;
						WriteSingle(memory, boid + 0x18, -pushX);
						WriteSingle(memory, boid + 0x1C, -pushY);
						WriteSingle(memory, boid + 0x20, -pushZ);
					}
					else
					{
						double speedSquared = (Square(Single(memory, boid + 0x18)) + Square(Single(memory, boid + 0x1C))) + Square(Single(memory, boid + 0x20));
						if (!(speedSquared > Single(memory, SlowSpeedSquared)))
						{
							double timerRoll = (double)host.NextRandom() / Single(memory, RandomDivisor) * Single(memory, SlowTimerScale);
							memory.WriteUInt16(boid + 0x32, unchecked((ushort)FloatingPointMath.TruncateToInt32(timerRoll)));
							for (uint axis = 0x18; axis <= 0x20; axis += 4)
							{
								double roll = (double)host.NextRandom() / Single(memory, RandomDivisor) + Single(memory, JitterBias);
								WriteSingle(memory, boid + axis, (roll * Single(memory, JitterSpread) * Single(memory, SlowJitterScale)) + Single(memory, boid + axis));
							}
						}
						else
						{
							double dx = (double)Single(memory, boid) - Single(memory, boid + 0xC);
							double dy = (double)Single(memory, boid + 4) - Single(memory, boid + 0x10);
							double dz = (double)Single(memory, boid + 8) - Single(memory, boid + 0x14);
							offsetX = (float)dx;
							offsetY = (float)dy;
							offsetZ = (float)dz;
							double distance = ((dz * dz) + (dy * dy)) + (dx * dx);
							if (distance > Single(memory, WanderDistanceSquared))
							{
								memory.WriteUInt32(boid + 0x38, 1);
							}
						}
					}

					if (!((double)host.NextRandom() / Single(memory, RandomDivisor) >= Single(memory, JitterChance)))
					{
						for (uint axis = 0x18; axis <= 0x20; axis += 4)
						{
							double roll = ((double)host.NextRandom() / Single(memory, RandomDivisor)) + Single(memory, JitterBias);
							double spread = axis == 0x1C ? roll : roll * Single(memory, JitterSpread);
							WriteSingle(memory, boid + axis, (spread * Single(memory, JitterScale)) + Single(memory, boid + axis));
						}
					}
				}

				if ((double)FloatingPointMath.Absolute(Single(memory, boid + 0x20)) > Single(memory, HeadingSpeedThreshold))
				{
					steps &= 3;
					if (steps == 0)
					{
						double heading = Math.Atan2(Single(memory, boid + 0x18), Single(memory, boid + 0x20)) * Double(memory, AngleScale) / Double(memory, AngleDivisor);
						memory.WriteUInt16(boid + 0x2E, unchecked((ushort)FloatingPointMath.TruncateToInt32(heading)));
					}
				}
				else
				{
					steps &= 3;
				}

				int aim = (short)memory.ReadUInt16(boid + 0x2E);
				int current = (short)memory.ReadUInt16(boid + 0x2C);
				int difference = (short)(aim - current);
				int delta = FloatingPointMath.TruncateToInt32((double)difference * Single(memory, HeadingFollowScale));
				memory.WriteUInt16(boid + 0x2C, unchecked((ushort)(delta + current)));
				if (steps == 0)
				{
					double yawGoal = Math.Atan2((double)Single(memory, boid + 0xC) - Single(memory, boid), (double)Single(memory, boid + 0x14) - Single(memory, boid + 8))
						* Double(memory, AngleScale) / Double(memory, AngleDivisor);
					int yawOffset = unchecked((int)memory.ReadUInt32(boid + 0x24));
					int yawError = unchecked(FloatingPointMath.TruncateToInt32(yawGoal) - (int)memory.ReadUInt32(instance + YawOffset) - yawOffset);
					int yawStep = FloatingPointMath.TruncateToInt32((double)(short)yawError * Single(memory, YawFollowScale));
					memory.WriteUInt32(boid + 0x24, unchecked((uint)(yawStep + yawOffset)));
				}

				short kind = (short)memory.ReadUInt16(boid + 0x30);
				uint row = unchecked(memory.ReadUInt32(VariantGlobal) * 12);
				uint index = unchecked(row + (kind >= 0 && kind <= 2 ? (uint)kind * 4 : 0));
				double phase = (double)Single(memory, boid + 0x28) + Single(memory, unchecked(WingCycleStepTable + index));
				double limit = Single(memory, unchecked(WingCycleLimitTable + index));
				WriteSingle(memory, boid + 0x28, limit > phase ? phase : phase - limit);
				memory.WriteUInt32(boid + 0x34, 0);
				boid = unchecked(boid + BoidSize);
				remaining = unchecked(remaining - 1);
			}
			while (remaining != 0xFFFFFFFF);
		}

		memory.WriteUInt32(instance + FrameOffset, unchecked(memory.ReadUInt32(instance + FrameOffset) + 1));
	}

	/// <summary>
	/// The <c>0x0065AC28</c> draw (vtable slot 2): returns while suppressed, out of view or before state 3, otherwise draws every boid under its own matrix.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065AC28)]
	public static void Draw(uint instance, INativeMemory memory, IAmbientFlockObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(DrawSuppressGlobal) == 1)
		{
			return;
		}

		uint function = memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + InViewSlotOffset));
		if (host.CallVirtual(instance, function, [InViewFirstRange, InViewSecondRange]) == 0)
		{
			return;
		}

		uint boid = memory.ReadUInt32(instance + BoidsOffset);
		if (boid == 0 || AdvanceState(instance, memory, host) == 0)
		{
			return;
		}

		boid = memory.ReadUInt32(instance + BoidsOffset);
		uint remaining = memory.ReadUInt32(instance + CountOffset);
		host.PushMatrix();
		host.TranslateMatrix(0, instance + PositionOffset);
		host.RotateY(0, memory.ReadUInt32(instance + YawOffset));
		float cameraX = 0;
		float cameraY = 0;
		float cameraZ = 0;
		uint camera = memory.ReadUInt32(CameraGlobal);
		if (camera != 0)
		{
			cameraX = (float)((double)Single(memory, camera + 0x178) - Single(memory, instance + PositionOffset));
			cameraY = (float)((double)Single(memory, camera + 0x17C) - Single(memory, instance + PositionOffset + 4));
			cameraZ = (float)((double)Single(memory, camera + 0x180) - Single(memory, instance + PositionOffset + 8));
		}

		while (remaining != 0)
		{
			remaining = unchecked(remaining - 1);
			int phase = (short)unchecked((int)memory.ReadUInt32(boid + 0x24) - memory.ReadUInt16(boid + 0x2C));
			phase = (short)(phase <= 0 ? phase + 0x4000 : phase - 0x4000);
			float turn = (float)((double)phase * Single(memory, DrawAngleScale));
			double px = Single(memory, boid);
			double py = Single(memory, boid + 4);
			double pz = Single(memory, boid + 8);
			double toTargetX = (double)Single(memory, boid + 0xC) - px;
			double toTargetY = (double)Single(memory, boid + 0x10) - py;
			double toTargetZ = (double)Single(memory, boid + 0x14) - pz;
			double toCameraX = cameraX - px;
			double toCameraZ = cameraZ - pz;
			double toCameraY = cameraY - py;
			bool retarget = memory.ReadUInt32(boid + 0x34) == 0;
			if (!retarget)
			{
				double targetDistance = (Square(toTargetX) + Square(toTargetY)) + Square(toTargetZ);
				double cameraDistance = (Square(toCameraX) + Square(toCameraY)) + Square(toCameraZ);
				retarget = targetDistance > cameraDistance;
			}

			if (retarget)
			{
				memory.WriteUInt32(boid + 0xC, BitConverter.SingleToUInt32Bits(cameraX));
				memory.WriteUInt32(boid + 0x10, BitConverter.SingleToUInt32Bits(cameraY));
				memory.WriteUInt32(boid + 0x14, BitConverter.SingleToUInt32Bits(cameraZ));
				memory.WriteUInt32(boid + 0x34, 1);
			}

			host.PushMatrix();
			host.Translate(boid);
			int yaw = unchecked((short)memory.ReadUInt16(boid + 0x2C) + FloatingPointMath.TruncateToInt32(turn));
			host.RotateY(0, unchecked((uint)yaw));
			host.SetRenderMode(3);
			uint kind = unchecked((uint)(short)memory.ReadUInt16(boid + 0x30));
			uint entry = kind == 1 ? 1u : kind == 2 ? 2u : 0u;
			if (host.GetCurrentArea() == PlainDrawArea)
			{
				host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), entry));
				host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entry));
			}
			else
			{
				host.BeginPosedDraw();
				host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), entry));
				uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), entry);
				uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), entry);
				host.DrawPosedModel(model, motion, memory.ReadUInt32(boid + 0x28));
				host.EndPosedDraw();
			}

			host.RestoreRenderMode();
			host.PopMatrix();
			boid = unchecked(boid + BoidSize);
		}

		host.PopMatrix();
	}

	private static double Square(double value) => value * value;
}
