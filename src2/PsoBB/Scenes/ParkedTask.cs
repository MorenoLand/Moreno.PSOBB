using PsoBB.Core;

namespace PsoBB.Scenes;

/// <summary>The native services the parked task at 0x004029A8..0x00402A6C calls.</summary>
public interface IParkedTaskHost : INativeObjectHost
{
	/// <summary>Runs a native step handler (thiscall on the task).</summary>
	void RunStep(uint handler, uint instance);
}

/// <summary>
/// The single task (vtable <c>0xAF2120</c>, 0x28 bytes) held at <c>0xA3A900</c>: it starts parked in step 2 of the
/// handler table at <c>0x9A2D90</c>, whose step 0 moves it to step 1.
/// </summary>
public static class ParkedTask
{
	/// <summary>The task's vtable.</summary>
	public const uint Vtable = 0x00AF2120;

	/// <summary>The global holding the single task.</summary>
	public const uint Instance = 0x00A3A900;

	/// <summary>The task's step handler table (three thiscall handlers).</summary>
	public const uint Steps = 0x009A2D90;

	/// <summary>The dword the task copies to +4 on construction.</summary>
	public const uint Tag = 0x009A2D9C;

	/// <summary>The task's size.</summary>
	public const int Size = 0x28;

	/// <summary>Creates the single task under <paramref name="parent"/> into <c>0xA3A900</c>; zero when one exists or the allocation fails.</summary>
	[Original(0x004029A8)]
	public static uint Create(uint parent, INativeMemory memory, IParkedTaskHost host)
	{
		if (memory.ReadUInt32(Instance) != 0)
			return 0;
		uint task = host.Allocate(Size);
		if (task != 0)
			Construct(task, parent, memory, host);
		memory.WriteUInt32(Instance, task);
		return task;
	}

	/// <summary>Constructs the task under <paramref name="parent"/>: tag at +4, step 2 as the previous step (+0x20), step and count zero.</summary>
	[Original(0x00402A38)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IParkedTaskHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(instance + 0x20, 2);
		memory.WriteUInt32(instance + 0x1C, 0);
		memory.WriteUInt32(instance + 0x24, 0);
		return instance;
	}

	/// <summary>
	/// Runs the handler of the current step (+0x1C) from <c>0x9A2D90</c>, then counts the frames spent in the same step
	/// (+0x24, reset on a change) and stores the step as the previous one (+0x20). Returns the count.
	/// </summary>
	[Original(0x00402A6C)]
	public static uint Step(uint instance, INativeMemory memory, IParkedTaskHost host)
	{
		uint step = memory.ReadUInt32(instance + 0x1C);
		host.RunStep(memory.ReadUInt32(Steps + 4 * step), instance);
		uint current = memory.ReadUInt32(instance + 0x1C);
		uint count = current == memory.ReadUInt32(instance + 0x20) ? memory.ReadUInt32(instance + 0x24) + 1 : 0;
		memory.WriteUInt32(instance + 0x24, count);
		memory.WriteUInt32(instance + 0x20, current);
		return count;
	}
}
