using PsoBB.Core;

namespace PsoBB.Save;

/// <summary>The native services the save-data check task at 0x004074D4..0x00407AC4 calls.</summary>
public interface ISaveDataCheckHost : INativeObjectHost
{
	/// <summary>0x61CDB0: an empty function; the callers push the slot (+0x28), which it ignores.</summary>
	void EmptyHook();

	/// <summary>Runs a state handler from the table at <c>0x9A2FA0</c> that is not part of this task (thiscall on the task).</summary>
	void RunStateHandler(uint handler, uint instance);

	/// <summary>0x6DC358: the build mode (cdecl; 0x407734 pushes zero).</summary>
	int BuildMode(int argument);

	/// <summary>0x82C204: whether the save handle is supported (cdecl handle).</summary>
	int IsHandleSupported(int handle);

	/// <summary>0x7083D4: the save device's ready flag (cdecl; the callers' pushed zero, if any, is ignored).</summary>
	int IsDeviceReady();

	/// <summary>0x82C1E0: validates the save handle; zero when valid (cdecl handle).</summary>
	int ValidateHandle(int handle);

	/// <summary>0x6C44AC: returns the "PSO_CHARACTER" file name.</summary>
	uint CharacterFileName();

	/// <summary>0x6C44B4: returns the "PSO_GUILDCARD" file name.</summary>
	uint GuildCardFileName();

	/// <summary>0x782DB4: builds and returns the "PSO_SCREEN_" file name.</summary>
	uint ScreenFileName();

	/// <summary>0x82C198: checks that the named save file exists; -251 when it is missing (cdecl handle, name).</summary>
	int CheckFileExists(int handle, uint name);

	/// <summary>0x82C21C: clears the shared save status and returns zero (cdecl handle, name; both ignored).</summary>
	int ClearStatus(int handle, uint name);

	/// <summary>0x82C3A8: returns the shared save status (cdecl handle, ignored).</summary>
	int Status(int handle);

	/// <summary>0x6C2914: stores the guild language, marks the load active and stamps the local time (cdecl language).</summary>
	int BeginGuildTime(int language);

	/// <summary>0x782F84: applies the saved screen settings; non-zero when done.</summary>
	int ApplyScreenSettings();

	/// <summary>0x6C78A0: clears the 0xD590-byte guild-card buffer held at <c>0xA95DF4</c>.</summary>
	void ClearGuildCardBuffer();

	/// <summary>0x6C3E24: starts the character load; 7 when it started.</summary>
	int StartCharacterLoad();
}

/// <summary>
/// The save-data check task (vtable <c>0xAF23B0</c>, 0x2C bytes, single instance at <c>0xA3ACF0</c>): a state machine
/// over the handler pairs (entry, step) at <c>0x9A2FA0</c> that checks the save handle and files, loads the
/// character and guild-card data and applies the screen settings; +0x20 holds 1 while running, 0 on success and -1
/// on failure.
/// </summary>
public static class SaveDataCheckTask
{
	/// <summary>The task's vtable.</summary>
	public const uint Vtable = 0x00AF23B0;

	/// <summary>The global holding the single task.</summary>
	public const uint Instance = 0x00A3ACF0;

	/// <summary>The asynchronous load flag the task sets while it lives.</summary>
	public const uint LoadActive = 0x00AAB3AC;

	/// <summary>The pending save operation word.</summary>
	public const uint PendingOperation = 0x00A95DE0;

	/// <summary>The (entry, step) handler pairs of the twelve states.</summary>
	public const uint StateTable = 0x009A2FA0;

	/// <summary>The dword the task copies to +4 on construction.</summary>
	public const uint Tag = 0x009A3000;

	/// <summary>The status <see cref="ISaveDataCheckHost.CheckFileExists"/> returns for a missing file.</summary>
	public const uint MissingFile = 0xFFFFFF05;

	/// <summary>The state every failure and the final step go to.</summary>
	public const uint FinalState = 11;

	private const uint State = 0x1C;
	private const uint Result = 0x20;
	private const uint Kind = 0x24;
	private const uint Slot = 0x28;

	/// <summary>The deleting destructor (thiscall flags, ret 4).</summary>
	[Original(0x004074D4)]
	public static void Delete(uint instance, int flags, INativeMemory memory, ISaveDataCheckHost host) =>
		NativeObjects.Delete(instance, flags, self => Destroy(self, memory, host), host);

	/// <summary>The destructor: clears the load flag and the instance global, then runs the base destructor.</summary>
	[Original(0x004074F8)]
	public static void Destroy(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(LoadActive, 0);
		memory.WriteUInt32(Instance, 0);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// Creates the task (cdecl parent, kind, slot) unless one exists; zero unless the parent is set, the kind is 0 and
	/// the slot is 0..3, or when the allocation fails.
	/// </summary>
	[Original(0x00407554)]
	public static uint Create(uint parent, int kind, int slot, INativeMemory memory, ISaveDataCheckHost host)
	{
		if (memory.ReadUInt32(Instance) != 0)
			return 0;
		if (parent == 0 || kind != 0 || slot < 0 || slot >= 4)
			return 0;
		uint instance = host.Allocate(0x2C);
		if (instance == 0)
			return 0;
		return Construct(instance, parent, kind, slot, memory, host);
	}

	/// <summary>The constructor (thiscall parent, kind, slot; ret 0xC): holds the task, sets the load flag and restarts it.</summary>
	[Original(0x00407620)]
	public static uint Construct(uint instance, uint parent, int kind, int slot, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance + Kind, (uint)kind);
		memory.WriteUInt32(instance + Slot, (uint)slot);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
		memory.WriteUInt32(Instance, instance);
		memory.WriteUInt32(LoadActive, 1);
		Restart(instance, memory, host);
		return instance;
	}

	/// <summary>Returns the result (+0x20): 1 while running, 0 on success, -1 on failure.</summary>
	[Original(0x004076B0)]
	public static uint GetResult(uint instance, INativeMemory memory) => memory.ReadUInt32(instance + Result);

	/// <summary>Runs the step handler of the current state, when the table holds one.</summary>
	[Original(0x004076B4)]
	public static void Step(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		uint handler = memory.ReadUInt32(StateTable + 4 + 8 * memory.ReadUInt32(instance + State));
		if (handler != 0)
			RunHandler(handler, instance, memory, host);
	}

	/// <summary>
	/// State 0: in the release build, once handle 0 is supported, goes to state 1 when the device is ready, the handle
	/// validates and the kind (+0x24) is 0; otherwise fails.
	/// </summary>
	[Original(0x004076C8)]
	public static void CheckHandle(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		if (IsReleaseBuild(host) == 0 || host.IsHandleSupported(0) == 0)
			return;
		if (host.IsDeviceReady() == 0 || host.ValidateHandle(0) != 0 || memory.ReadUInt32(instance + Kind) != 0)
		{
			Fail(instance, memory, host);
			return;
		}
		EnterState(instance, 1, memory, host);
	}

	/// <summary>Returns 1 when the build mode is zero, else 0.</summary>
	[Original(0x00407734)]
	public static int IsReleaseBuild(ISaveDataCheckHost host) => host.BuildMode(0) == 0 ? 1 : 0;

	/// <summary>Stores the result -1 and enters state 11.</summary>
	[Original(0x00407748)]
	public static void Fail(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		memory.WriteUInt32(instance + Result, 0xFFFFFFFF);
		EnterState(instance, FinalState, memory, host);
	}

	/// <summary>State 1: a missing "PSO_CHARACTER" goes to state 3; otherwise state 2 once the status is cleared.</summary>
	[Original(0x0040776C)]
	public static void CheckCharacterFile(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		CheckFile(instance, host.CharacterFileName(), 3, 2, memory, host);
	}

	/// <summary>State 2: goes to state 3 in the release build.</summary>
	[Original(0x004077E0)]
	public static void WaitAfterCharacterFile(uint instance, INativeMemory memory, ISaveDataCheckHost host) =>
		EnterStateInReleaseBuild(instance, 3, memory, host);

	/// <summary>State 3: a missing "PSO_GUILDCARD" goes to state 5; otherwise state 4 once the status is cleared.</summary>
	[Original(0x0040780C)]
	public static void CheckGuildCardFile(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		CheckFile(instance, host.GuildCardFileName(), 5, 4, memory, host);
	}

	/// <summary>State 4: goes to state 5 in the release build.</summary>
	[Original(0x00407880)]
	public static void WaitAfterGuildCardFile(uint instance, INativeMemory memory, ISaveDataCheckHost host) =>
		EnterStateInReleaseBuild(instance, 5, memory, host);

	/// <summary>State 5: a missing "PSO_SCREEN_" file goes to state 7; otherwise state 6 once the status is cleared.</summary>
	[Original(0x004078AC)]
	public static void CheckScreenFile(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		CheckFile(instance, host.ScreenFileName(), 7, 6, memory, host);
	}

	/// <summary>State 6: goes to state 7 in the release build.</summary>
	[Original(0x00407920)]
	public static void WaitAfterScreenFile(uint instance, INativeMemory memory, ISaveDataCheckHost host) =>
		EnterStateInReleaseBuild(instance, 7, memory, host);

	/// <summary>State 7: in the release build, once no operation is pending, reads the status and goes to state 8.</summary>
	[Original(0x0040794C)]
	public static void WaitForCharacterLoad(uint instance, INativeMemory memory, ISaveDataCheckHost host) =>
		WaitForOperation(instance, 8, memory, host);

	/// <summary>State 8: stamps the guild time with language 0 and goes to state 9 when that returns zero.</summary>
	[Original(0x00407994)]
	public static void StampGuildTime(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		if (host.BeginGuildTime(0) != 0)
			return;
		EnterState(instance, 9, memory, host);
	}

	/// <summary>State 9: in the release build, once no operation is pending, reads the status and goes to state 10.</summary>
	[Original(0x004079D0)]
	public static void WaitForGuildCardLoad(uint instance, INativeMemory memory, ISaveDataCheckHost host) =>
		WaitForOperation(instance, 10, memory, host);

	/// <summary>State 10: once the screen settings are applied, stores the result 0 and enters state 11.</summary>
	[Original(0x00407A18)]
	public static void ApplyScreenSettings(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		if (host.ApplyScreenSettings() == 0)
			return;
		memory.WriteUInt32(instance + Result, 0);
		EnterState(instance, FinalState, memory, host);
	}

	/// <summary>Entry of state 10: fails unless the device is ready.</summary>
	[Original(0x00407A54)]
	public static void CheckReadyForScreen(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		if (host.IsDeviceReady() == 0)
			Fail(instance, memory, host);
	}

	/// <summary>Entry of state 8: clears the guild-card buffer, then fails unless the device is ready, else sets pending operation 12.</summary>
	[Original(0x00407A74)]
	public static void StartGuildCardLoad(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		host.ClearGuildCardBuffer();
		if (host.IsDeviceReady() == 0)
		{
			Fail(instance, memory, host);
			return;
		}
		memory.WriteUInt32(PendingOperation, 0xC);
	}

	/// <summary>Entry of state 7: fails unless the character load starts (returns 7).</summary>
	[Original(0x00407AA4)]
	public static void StartCharacterLoad(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		if (host.StartCharacterLoad() != 7)
			Fail(instance, memory, host);
	}

	/// <summary>Stores the result 1 and state 0, then runs the entry handler of state 0.</summary>
	[Original(0x00407AC4)]
	public static void Restart(uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		memory.WriteUInt32(instance + Result, 1);
		memory.WriteUInt32(instance + State, 0);
		uint handler = memory.ReadUInt32(StateTable);
		if (handler != 0)
			RunHandler(handler, instance, memory, host);
	}

	private static void CheckFile(uint instance, uint name, uint missingState, uint foundState, INativeMemory memory, ISaveDataCheckHost host)
	{
		if ((uint)host.CheckFileExists(0, name) == MissingFile)
		{
			EnterState(instance, missingState, memory, host);
			return;
		}
		if (host.ClearStatus(0, name) == 0)
			EnterState(instance, foundState, memory, host);
	}

	private static void EnterStateInReleaseBuild(uint instance, uint state, INativeMemory memory, ISaveDataCheckHost host)
	{
		if (IsReleaseBuild(host) != 0)
			EnterState(instance, state, memory, host);
	}

	private static void WaitForOperation(uint instance, uint state, INativeMemory memory, ISaveDataCheckHost host)
	{
		host.EmptyHook();
		if (IsReleaseBuild(host) == 0 || memory.ReadUInt32(PendingOperation) != 0)
			return;
		host.Status(0);
		EnterState(instance, state, memory, host);
	}

	/// <summary>Changes to <paramref name="state"/> when it differs from the current one and runs its entry handler.</summary>
	private static void EnterState(uint instance, uint state, INativeMemory memory, ISaveDataCheckHost host)
	{
		if (memory.ReadUInt32(instance + State) == state)
			return;
		memory.WriteUInt32(instance + State, state);
		uint handler = memory.ReadUInt32(StateTable + 8 * state);
		if (handler != 0)
			RunHandler(handler, instance, memory, host);
	}

	/// <summary>Runs a handler read from <see cref="StateTable"/>: this task's own handlers directly, any other through the host.</summary>
	private static void RunHandler(uint handler, uint instance, INativeMemory memory, ISaveDataCheckHost host)
	{
		switch (handler)
		{
			case 0x004076C8: CheckHandle(instance, memory, host); break;
			case 0x0040776C: CheckCharacterFile(instance, memory, host); break;
			case 0x004077E0: WaitAfterCharacterFile(instance, memory, host); break;
			case 0x0040780C: CheckGuildCardFile(instance, memory, host); break;
			case 0x00407880: WaitAfterGuildCardFile(instance, memory, host); break;
			case 0x004078AC: CheckScreenFile(instance, memory, host); break;
			case 0x00407920: WaitAfterScreenFile(instance, memory, host); break;
			case 0x0040794C: WaitForCharacterLoad(instance, memory, host); break;
			case 0x00407994: StampGuildTime(instance, memory, host); break;
			case 0x004079D0: WaitForGuildCardLoad(instance, memory, host); break;
			case 0x00407A18: ApplyScreenSettings(instance, memory, host); break;
			case 0x00407A54: CheckReadyForScreen(instance, memory, host); break;
			case 0x00407A74: StartGuildCardLoad(instance, memory, host); break;
			case 0x00407AA4: StartCharacterLoad(instance, memory, host); break;
			default: host.RunStateHandler(handler, instance); break;
		}
	}
}
