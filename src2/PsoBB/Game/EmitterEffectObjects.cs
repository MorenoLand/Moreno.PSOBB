using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the emitter effect object (vtable <c>0x00B33970</c>) and of its definition table (vtable <c>0x00B339D0</c>).</summary>
public interface IEmitterEffectHost : INativeObjectHost
{
	/// <summary>0x008173B4: nonzero while neither the task nor any parent is marked for release (thiscall).</summary>
	/// <param name="task">The effect task.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsTaskLive(uint task);

	/// <summary>0x00508DB8: moves the effect task to the position record (thiscall, one argument, ret 4).</summary>
	/// <param name="task">The effect task.</param>
	/// <param name="position">The address of the position record.</param>
	void SetEffectPosition(uint task, uint position);

	/// <summary>0x00508DD0: gives the effect task the vector record (thiscall, one argument, ret 4).</summary>
	/// <param name="task">The effect task.</param>
	/// <param name="vector">The address of the vector record.</param>
	void SetEffectVector(uint task, uint vector);

	/// <summary>0x00508DAC: stores a value in the effect task (thiscall, one argument, ret 4); zero hides the effect.</summary>
	/// <param name="task">The effect task.</param>
	/// <param name="value">The value.</param>
	void SetEffectShown(uint task, uint value);

	/// <summary>0x00508DEC: applies the matrix to the effect task (thiscall, one argument, ret 4).</summary>
	/// <param name="task">The effect task.</param>
	/// <param name="matrix">The matrix argument.</param>
	void SetEffectMatrix(uint task, uint matrix);

	/// <summary>0x00508F08: stores the effect priority (thiscall, one argument, ret 4).</summary>
	/// <param name="task">The effect task.</param>
	/// <param name="priority">The priority.</param>
	void SetEffectPriority(uint task, uint priority);

	/// <summary>0x00509DC4: creates an effect task from a position, a vector record, an effect id and flags (cdecl, four arguments); zero on failure.</summary>
	/// <param name="position">The address of the position record.</param>
	/// <param name="vector">The address of the vector record.</param>
	/// <param name="effect">The effect id.</param>
	/// <param name="flags">The flags.</param>
	/// <returns>The effect task, or zero.</returns>
	uint CreateEffectTask(uint position, uint vector, int effect, uint flags);

	/// <summary>0x00830AA0: transforms a point by <paramref name="matrix"/> into <paramref name="destination"/> (thiscall with the matrix in <c>ecx</c>, the point in <c>edx</c>, ret 4).</summary>
	/// <param name="matrix">The matrix argument.</param>
	/// <param name="point">The address of the point.</param>
	/// <param name="destination">The address of the destination.</param>
	void TransformPoint(uint matrix, uint point, uint destination);

	/// <summary>0x0082DC9C: the signed square root (stdcall, one argument, ret 4), returned in <c>st(0)</c>.</summary>
	/// <param name="value">The value.</param>
	/// <returns>The root.</returns>
	float SignedSquareRoot(float value);

	/// <summary>0x0082EBAC: adds the three floats at <paramref name="addend"/> to the three floats at <paramref name="vector"/> (thiscall, <c>edx</c> = addend).</summary>
	/// <param name="vector">The address of the target.</param>
	/// <param name="addend">The address of the addend.</param>
	void AddVector(uint vector, uint addend);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments (callee pops them); returns <c>eax</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The native function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00660A1C: the base constructor of the emitter effect object (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="taskList">The task list.</param>
	/// <param name="definition">The definition argument.</param>
	void ConstructEmitterBase(uint instance, uint taskList, uint definition);

	/// <summary>0x00660CE4: whether the effect id is a valid definition index (stdcall, one argument, ret 4).</summary>
	/// <param name="effect">The effect id.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsEffectIdValid(int effect);

	/// <summary>0x00660D00: starts the freshly created effect task of the object (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void StartEffect(uint instance);

	/// <summary>0x00660F20: whether bit 31 of the object's flags is set (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsFlaggedSuppressed(uint instance);

	/// <summary>0x00660F38: restarts the show delay and the lifetime counter from the dword at +0x88 (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RestartCounters(uint instance);

	/// <summary>0x0061CDB0: a one-byte nullsub that takes cdecl debug arguments.</summary>
	/// <param name="arguments">The pushed arguments, first argument first.</param>
	void DebugPrint(ReadOnlySpan<uint> arguments);

	/// <summary>0x005B9328: the size in bytes of the file with the given name (cdecl, one argument); negative when it is missing.</summary>
	/// <param name="name">The address of the file name.</param>
	/// <returns>The size.</returns>
	int GetFileSize(uint name);

	/// <summary>0x005B9910: reads the file with the given name into a buffer (cdecl, two arguments).</summary>
	/// <param name="name">The address of the file name.</param>
	/// <param name="buffer">The address of the destination buffer.</param>
	void ReadFile(uint name, uint buffer);

	/// <summary>0x008581C5: operator new (cdecl, one argument); zero on failure.</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The block, or zero.</returns>
	uint OperatorNew(int size);

	/// <summary>0x0086B6B8: copies bytes to <paramref name="destination"/> (cdecl, destination, source, length).</summary>
	/// <param name="destination">The address of the destination.</param>
	/// <param name="source">The bytes the original reads from its stack buffer.</param>
	void CopyMemory(uint destination, ReadOnlySpan<byte> source);
}

/// <summary>
/// The emitter effect object (vtable <see cref="Vtable"/>, 0xA0 bytes): a field entity that owns an effect task at +0x90, moves it with the entity and
/// shows or hides it by a countdown held in the words at +0x8A, +0x98 and +0x9A.
/// </summary>
public static class EmitterEffectObjects
{
	/// <summary>The vtable the constructors store.</summary>
	public const uint Vtable = 0x00B33970;

	/// <summary>The size of the object.</summary>
	public const int ObjectSize = 0xA0;

	/// <summary>The task list the factory at 0x00661158 constructs under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The dword stored at +4 of every object.</summary>
	public const uint ClassTagGlobal = 0x009C883C;

	/// <summary>The offset of the effect task.</summary>
	public const uint EffectTaskOffset = 0x90;

	/// <summary>The offset of the flags: bit 0 releases the object when hidden, bit 1 marks the effect shown, bit 31 suppresses it.</summary>
	public const uint FlagsOffset = 0x9C;

	/// <summary>The offset of the word that releases the object when bit 0 is set.</summary>
	public const uint ReleaseWordOffset = 8;

	/// <summary>The vtable slot 9 offset the update calls (the in-view test).</summary>
	public const uint InViewSlotOffset = 0x24;

	/// <summary>The second argument of the in-view test.</summary>
	public const uint InViewRadiusBits = 0x42480000;

	/// <summary>The address of the first tuning global the initializer at 0x0066165C sets.</summary>
	public const uint TuningGlobal = 0x00A8FA48;

	/// <summary>The offset of the point the effect is transformed from.</summary>
	public const uint SourcePointOffset = 0x50;

	/// <summary>The offset of the position record.</summary>
	public const uint PositionOffset = 0x38;

	/// <summary>The offset of the vector record.</summary>
	public const uint VectorOffset = 0x5C;

	/// <summary>The offset of the effect id (a float).</summary>
	public const uint EffectIdOffset = 0x68;

	/// <summary>The offset of the value the show call stores.</summary>
	public const uint ShownValueOffset = 0x70;

	/// <summary>The offset of the in-view distance (a float).</summary>
	public const uint ViewDistanceOffset = 0x94;

	/// <summary>The offset of the lifetime word.</summary>
	public const uint LifetimeOffset = 0x8A;

	/// <summary>The offset of the lifetime countdown word.</summary>
	public const uint LifetimeCountdownOffset = 0x98;

	/// <summary>The offset of the show delay word.</summary>
	public const uint ShowDelayOffset = 0x9A;

	/// <summary>The priority the factories give the effect task.</summary>
	public const uint EffectPriority = 7;

	/// <summary>The flags the factories create the effect task with.</summary>
	public const uint EffectFlags = 0x40;

	/// <summary>The first debug trace argument of a rejected effect id.</summary>
	public const uint RejectedFormat = 0x00938F4C;

	/// <summary>The second debug trace argument of a rejected effect id.</summary>
	public const uint RejectedFile = 0x00938F70;

	/// <summary>The third debug trace argument of a rejected effect id.</summary>
	public const uint RejectedLine = 0x198;

	/// <summary>
	/// The <c>0x00660F68</c> update (vtable slot 1): while the effect task is live it follows the object (position at +0x38, vector at +0x5C) and runs
	/// <see cref="UpdateFlagged"/> when bit 0 or bit 30 of the flags is set, <see cref="UpdateCounting"/> otherwise; a lost task is cleared and the object released.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660F68)]
	public static void Update(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint task = memory.ReadUInt32(instance + EffectTaskOffset);
		if (task != 0 && host.IsTaskLive(task) != 0)
		{
			host.SetEffectPosition(memory.ReadUInt32(instance + EffectTaskOffset), instance + PositionOffset);
			host.SetEffectVector(memory.ReadUInt32(instance + EffectTaskOffset), instance + VectorOffset);
			if ((memory.ReadUInt32(instance + FlagsOffset) & 0x40000001) != 0)
			{
				UpdateFlagged(instance, memory, host);
				return;
			}

			UpdateCounting(instance, memory, host);
			return;
		}

		memory.WriteUInt32(instance + EffectTaskOffset, 0);
		SetReleaseBit(instance, memory);
	}

	/// <summary>
	/// The <c>0x00660FD4</c> countdown update: unless bit 31 of the flags is set and the in-view test (vtable slot 9 with the signed square root of +0x94) passes,
	/// it hides the effect and restarts the lifetime counter; otherwise it ticks the lifetime, waits out the show delay and then restarts the counters and shows the effect.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00660FD4)]
	public static void UpdateCounting(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsFlaggedSuppressed(instance) == 0 && !IsInView(instance, memory, host))
		{
			memory.WriteUInt16(instance + LifetimeCountdownOffset, memory.ReadUInt16(instance + LifetimeOffset));
			memory.WriteUInt16(instance + ShowDelayOffset, 0);
			HideEffect(instance, memory, host);
			return;
		}

		TickLifetime(instance, memory, host);
		ushort delay = memory.ReadUInt16(instance + ShowDelayOffset);
		if (delay != 0)
		{
			memory.WriteUInt16(instance + ShowDelayOffset, unchecked((ushort)(delay - 1)));
			return;
		}

		host.RestartCounters(instance);
		ShowEffect(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x006610A0</c> flagged update: a pending show delay hides the effect and counts down; otherwise it shows the effect when bit 31 of the flags is set or the
	/// in-view test fails, hides it when the test passes, marks it shown (flags |= 2) and ticks the lifetime.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006610A0)]
	public static void UpdateFlagged(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ushort delay = memory.ReadUInt16(instance + ShowDelayOffset);
		if (delay != 0)
		{
			host.SetEffectShown(memory.ReadUInt32(instance + EffectTaskOffset), 0);
			memory.WriteUInt16(instance + ShowDelayOffset, unchecked((ushort)(memory.ReadUInt16(instance + ShowDelayOffset) - 1)));
			return;
		}

		if (host.IsFlaggedSuppressed(instance) == 0 && !IsInView(instance, memory, host))
			host.SetEffectShown(memory.ReadUInt32(instance + EffectTaskOffset), 0);
		else
			ShowEffect(instance, memory, host);

		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 2);
		TickLifetime(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x00661054</c> lifetime tick: with a lifetime in +0x8A it counts +0x98 down and hides the effect when the counter is already zero.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661054)]
	public static void TickLifetime(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt16(instance + LifetimeOffset) == 0)
			return;
		ushort counter = memory.ReadUInt16(instance + LifetimeCountdownOffset);
		if (counter != 0)
		{
			memory.WriteUInt16(instance + LifetimeCountdownOffset, unchecked((ushort)(counter - 1)));
			return;
		}

		HideEffect(instance, memory, host);
	}

	/// <summary>The <c>0x0066107C</c> show: stores the dword at +0x70 in the effect task and sets bit 1 of the flags.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066107C)]
	public static void ShowEffect(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SetEffectShown(memory.ReadUInt32(instance + EffectTaskOffset), memory.ReadUInt32(instance + ShownValueOffset));
		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) | 2);
	}

	/// <summary>
	/// The <c>0x00661124</c> placement (ret 4): with an effect task it transforms the point at +0x50 by <paramref name="matrix"/> into the position at +0x38 and gives
	/// the matrix to the task.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="matrix">The matrix argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00661124)]
	public static void Place(uint instance, uint matrix, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + EffectTaskOffset) == 0)
			return;
		host.TransformPoint(matrix, instance + SourcePointOffset, instance + PositionOffset);
		host.SetEffectMatrix(memory.ReadUInt32(instance + EffectTaskOffset), matrix);
	}

	/// <summary>
	/// The <c>0x0066167C</c> hide: releases the object when bit 0 of the flags is set, clears the effect task's value and clears bit 1 of the flags.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066167C)]
	public static void HideEffect(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) != 0)
			SetReleaseBit(instance, memory);
		host.SetEffectShown(memory.ReadUInt32(instance + EffectTaskOffset), 0);
		memory.WriteUInt32(instance + FlagsOffset, memory.ReadUInt32(instance + FlagsOffset) & 0xFFFFFFFD);
	}

	/// <summary>
	/// The <c>0x00661158</c> factory (cdecl, one argument; not listed in the function table): allocates <see cref="ObjectSize"/> bytes and, when that succeeds, runs
	/// the base constructor under the task list at <see cref="TaskListGlobal"/>, stores the vtable and the class tag, clears the flags and starts the effect.
	/// </summary>
	/// <param name="definition">The definition argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00661158)]
	public static uint CreateDefault(uint definition, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		host.ConstructEmitterBase(instance, memory.ReadUInt32(TaskListGlobal), definition);
		int effect = FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + EffectIdOffset));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassTagGlobal));
		memory.WriteUInt32(instance + FlagsOffset, 0);
		StartEffectTask(instance, effect, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x006614CC</c> factory (cdecl, four arguments): like <see cref="CreateDefault"/> under the given task list and record, with flags 1, the position added
	/// to +0x38 when given and the three 16-bit sums of the offset record added to +0x5C, +0x60 and +0x64.
	/// </summary>
	/// <param name="taskList">The task list.</param>
	/// <param name="record">The address of the definition record's body.</param>
	/// <param name="position">The address of the position to add, or zero.</param>
	/// <param name="offsets">The address of three dwords added to the vector record, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x006614CC)]
	public static uint CreateFromRecord(uint taskList, uint record, uint position, uint offsets, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		host.ConstructEmitterBase(instance, taskList, record);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassTagGlobal));
		memory.WriteUInt32(instance + FlagsOffset, 1);
		if (position != 0)
			host.AddVector(instance + PositionOffset, position);
		if (offsets != 0)
		{
			for (uint index = 0; index < 3; index++)
			{
				uint target = instance + VectorOffset + (4 * index);
				memory.WriteUInt32(target, unchecked((ushort)(memory.ReadUInt32(offsets + (4 * index)) + memory.ReadUInt32(target))));
			}
		}

		int effect = FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + EffectIdOffset));
		StartEffectTask(instance, effect, memory, host);
		return instance;
	}

	/// <summary>The <c>0x0066165C</c> tuning initializer: stores 1.0, 8.0 and 1.5 in the three floats at 0x00A8FA48.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066165C)]
	public static void InitializeTuningGlobals(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(TuningGlobal, 0x3F800000);
		memory.WriteUInt32(TuningGlobal + 4, 0x41000000);
		memory.WriteUInt32(TuningGlobal + 8, 0x3FC00000);
	}

	private static bool IsInView(uint instance, INativeMemory memory, IEmitterEffectHost host)
	{
		float distance = host.SignedSquareRoot(ReadSingle(memory, instance + ViewDistanceOffset));
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + InViewSlotOffset);
		return host.CallVirtual(instance, function, [BitConverter.SingleToUInt32Bits(distance), InViewRadiusBits]) != 0;
	}

	private static void StartEffectTask(uint instance, int effect, INativeMemory memory, IEmitterEffectHost host)
	{
		if (host.IsEffectIdValid(effect) == 0)
		{
			host.DebugPrint([RejectedFormat, RejectedFile, RejectedLine, unchecked((uint)effect)]);
			SetReleaseBit(instance, memory);
			return;
		}

		uint task = host.CreateEffectTask(instance + PositionOffset, instance + VectorOffset, effect, EffectFlags);
		memory.WriteUInt32(instance + EffectTaskOffset, task);
		if (task == 0)
		{
			SetReleaseBit(instance, memory);
			return;
		}

		host.SetEffectPriority(task, EffectPriority);
		host.StartEffect(instance);
	}

	private static void SetReleaseBit(uint instance, INativeMemory memory) =>
		memory.WriteUInt16(instance + ReleaseWordOffset, (ushort)(memory.ReadUInt16(instance + ReleaseWordOffset) | 1));

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}

/// <summary>
/// The emitter effect definition table (vtable <see cref="Vtable"/>): the records of a definition file grouped by the signed word at +0xA of each 0x44-byte
/// record, with a group list of (key, first record, count) triples ended by key -1.
/// </summary>
public static class EmitterEffectTable
{
	/// <summary>The vtable the constructor stores.</summary>
	public const uint Vtable = 0x00B339D0;

	/// <summary>The size of one definition record.</summary>
	public const int RecordSize = 0x44;

	/// <summary>The offset of the group key (a signed word) in a record.</summary>
	public const uint KeyOffset = 0xA;

	/// <summary>The offset of the kind byte in a record.</summary>
	public const uint KindOffset = 0x34;

	/// <summary>The offset of the record body the effect factory takes.</summary>
	public const uint BodyOffset = 4;

	/// <summary>The offset of the record block in the table.</summary>
	public const uint RecordsOffset = 4;

	/// <summary>The offset of the group list in the table.</summary>
	public const uint GroupsOffset = 8;

	/// <summary>The debug format of the missing file trace.</summary>
	public const uint MissingFileFormat = 0x00938F94;

	/// <summary>The debug format of the allocation failure trace.</summary>
	public const uint AllocationFailedFormat = 0x00938FB0;

	/// <summary>
	/// The <c>0x006612A0</c> constructor (ret 4): loads the definition file, splits it into 0x44-byte records and builds the group list of runs of equal keys.
	/// The original collects the groups in a 0xC00-byte stack buffer without a bound check, which this port does not model; a first record keyed -1 bumps the loop bound
	/// (the count shares the stack slot of the first group's counter), so the scan then reads records past the allocated block.
	/// </summary>
	/// <param name="instance">The table's address.</param>
	/// <param name="name">The address of the file name.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The table.</returns>
	[Original(0x006612A0)]
	public static uint Construct(uint instance, uint name, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		int size = host.GetFileSize(name);
		memory.WriteUInt32(instance + RecordsOffset, 0);
		memory.WriteUInt32(instance + GroupsOffset, 0);
		if (size < 0)
		{
			host.DebugPrint([MissingFileFormat, name]);
			return instance;
		}

		int count = unchecked((int)(((ulong)(uint)size * 0xF0F0F0F1UL) >> 38));
		uint records = host.OperatorNew(count * RecordSize);
		memory.WriteUInt32(instance + RecordsOffset, records);
		if (records == 0)
		{
			host.DebugPrint([AllocationFailedFormat]);
			return instance;
		}

		host.ReadFile(name, records);
		var groups = new List<(int Key, uint First, int Count)>();
		int previous = -1;
		for (int index = 0; index < count; index++)
		{
			uint record = records + (uint)(index * RecordSize);
			int key = unchecked((short)memory.ReadUInt16(record + KeyOffset));
			if (previous != key)
			{
				groups.Add((key, record, 1));
				previous = key;
			}
			else if (groups.Count == 0)
			{
				count++;
			}
			else
			{
				(int groupKey, uint first, int groupCount) = groups[^1];
				groups[^1] = (groupKey, first, groupCount + 1);
			}
		}

		byte[] copy = new byte[groups.Count * 12];
		for (int index = 0; index < groups.Count; index++)
		{
			BitConverter.TryWriteBytes(copy.AsSpan(index * 12, 4), groups[index].Key);
			BitConverter.TryWriteBytes(copy.AsSpan((index * 12) + 4, 4), groups[index].First);
			BitConverter.TryWriteBytes(copy.AsSpan((index * 12) + 8, 4), groups[index].Count);
		}

		uint table = host.OperatorNew((groups.Count * 12) + 12);
		memory.WriteUInt32(instance + GroupsOffset, table);
		host.CopyMemory(table, copy);
		uint end = table + (uint)(groups.Count * 12);
		memory.WriteUInt32(end, 0xFFFFFFFF);
		memory.WriteUInt32(end + 4, 0);
		memory.WriteUInt32(end + 8, 0);
		return instance;
	}

	/// <summary>The <c>0x00661430</c> loaded test: whether both the record block (+4) and the group list (+8) exist.</summary>
	/// <param name="instance">The table's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>Whether the table is loaded.</returns>
	[Original(0x00661430)]
	public static bool IsLoaded(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return memory.ReadUInt32(instance + RecordsOffset) != 0 && memory.ReadUInt32(instance + GroupsOffset) != 0;
	}

	/// <summary>
	/// The <c>0x00661448</c> lookup (ret 0x14): finds the first record of the group with the given key whose kind byte equals <paramref name="kind"/> and creates the
	/// emitter effect object from it with <see cref="EmitterEffectObjects.CreateFromRecord"/>.
	/// </summary>
	/// <param name="instance">The table's address.</param>
	/// <param name="taskList">The task list the effect is created under.</param>
	/// <param name="key">The group key.</param>
	/// <param name="kind">The kind byte.</param>
	/// <param name="position">The address of the position to add, or zero.</param>
	/// <param name="offsets">The address of the vector offsets, or zero.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the table is not loaded or nothing matches.</returns>
	[Original(0x00661448)]
	public static uint CreateEffect(uint instance, uint taskList, uint key, uint kind, uint position, uint offsets, INativeMemory memory, IEmitterEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!IsLoaded(instance, memory))
			return 0;
		uint groups = memory.ReadUInt32(instance + GroupsOffset);
		if (unchecked((int)memory.ReadUInt32(groups)) < 0)
			return 0;
		uint group = groups;
		while (true)
		{
			if (memory.ReadUInt32(group) == key)
			{
				uint records = memory.ReadUInt32(group + 4);
				int count = unchecked((int)memory.ReadUInt32(group + 8));
				for (int index = 0; index < count; index++)
				{
					uint record = records + (uint)(index * RecordSize);
					if (memory.ReadByte(record + KindOffset) == kind)
						return EmitterEffectObjects.CreateFromRecord(taskList, record + BodyOffset, position, offsets, memory, host);
				}
			}

			group += 12;
			if (unchecked((int)memory.ReadUInt32(group)) < 0)
				return 0;
		}
	}
}
