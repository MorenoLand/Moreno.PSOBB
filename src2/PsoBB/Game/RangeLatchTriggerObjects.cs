using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the range latch triggers (the vtables <c>0x00B33F10</c>, <c>0x00B33F4C</c>, <c>0x00B33F88</c>, <c>0x00B33FC4</c>, <c>0x00B3403C</c>,
/// <c>0x00B34078</c> and <c>0x00B34088</c>).
/// </summary>
public interface IRangeLatchTriggerHost
{
	/// <summary>0x005CABA4: allocates an object of <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block, or zero.</returns>
	uint Allocate(int size);

	/// <summary>0x00661EEC: the trigger base constructor (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument, the task holder.</param>
	/// <param name="record">The second argument, the set data record.</param>
	void ConstructTriggerBase(uint instance, uint parent, uint record);

	/// <summary>0x00661EC4: the constructor of the plain trigger (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument, the task holder.</param>
	/// <param name="record">The second argument, the set data record.</param>
	void ConstructPlainTrigger(uint instance, uint parent, uint record);

	/// <summary>0x00662F6C: the constructor of the sibling thread trigger (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The first argument, the task holder.</param>
	/// <param name="record">The second argument, the set data record.</param>
	void ConstructSiblingThreadTrigger(uint instance, uint parent, uint record);

	/// <summary>0x00661DA8: the range state of the object for a squared-radius source (thiscall, one argument, ret 4): 0 stays inside, 1 re-entered, 2 stays outside, 3 left.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="radiusBits">The dword pushed from the radius at +0xAC.</param>
	/// <returns>The state.</returns>
	uint GetRangeState(uint instance, uint radiusBits);

	/// <summary>0x0068D5A8: the player of a slot, 0 when none (cdecl, one argument).</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player, or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA2C: the squared 3D distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	float SquaredDistance(uint first, uint second);

	/// <summary>0x0078EA50: the squared planar distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	float PlanarSquaredDistance(uint first, uint second);

	/// <summary>0x00689410: whether bit <c>0x100</c> of the player's status flags (+0x33C) is set (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsPlayerLocked(uint player);

	/// <summary>0x0068CEC0: a second player status test (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsPlayerBusy(uint player);

	/// <summary>0x00688D3C: clears the player's pending request bits (thiscall).</summary>
	/// <param name="player">The player.</param>
	void ClearPlayerRequest(uint player);

	/// <summary>0x00693684: raises the player's pending request (thiscall).</summary>
	/// <param name="player">The player.</param>
	void RaisePlayerRequest(uint player);

	/// <summary>0x00694C6C: the controller index of the local player (cdecl).</summary>
	/// <returns>The index.</returns>
	uint GetControllerIndex();

	/// <summary>0x007C1160: whether a button of <paramref name="mask"/> is pressed on a controller record (thiscall, one argument, ret 4).</summary>
	/// <param name="controller">The controller record.</param>
	/// <param name="mask">The button mask.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsButtonPressed(uint controller, uint mask);

	/// <summary>0x006946A8: shows the object's label (cdecl, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="player">The second argument.</param>
	void ShowLabel(uint instance, uint player);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The second argument.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B52C4: sets bits in the flags of a collider (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="collider">The collider index.</param>
	/// <param name="bits">The bits.</param>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>Runs the object's virtual <paramref name="function"/> (thiscall, <paramref name="arguments"/> on the stack, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0061CDB0: a one-byte return that takes three stack arguments (cdecl).</summary>
	/// <param name="position">The position record at +0x38.</param>
	/// <param name="scaledBits">The scaled float.</param>
	/// <param name="tag">The record address.</param>
	void NotifyScaledRange(uint position, uint scaledBits, uint tag);

	/// <summary>0x006BC86C: creates the quest script thread at a label (cdecl, one argument); zero on failure.</summary>
	/// <param name="label">The label.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint CreateScriptThread(uint label);

	/// <summary>0x006BC800: constructs a quest script thread under a holder started at a label (thiscall, two arguments, ret 8).</summary>
	/// <param name="thread">The thread's address.</param>
	/// <param name="holder">The holder.</param>
	/// <param name="label">The label.</param>
	void ConstructScriptThread(uint thread, uint holder, uint label);

	/// <summary>0x008172D4: attaches a task to a parent task (thiscall, one argument, ret 4).</summary>
	/// <param name="task">The task.</param>
	/// <param name="parent">The parent task.</param>
	void AttachTask(uint task, uint parent);

	/// <summary>0x007B3D2C: submits the request record (cdecl, two arguments; the callee reads the 12 bytes at <paramref name="record"/>).</summary>
	/// <param name="kind">The first argument.</param>
	/// <param name="record">The request record.</param>
	void SubmitRequest(uint kind, uint record);

	/// <summary>0x00817574: releases the finished children of a task container (thiscall).</summary>
	/// <param name="holder">The container.</param>
	void RunTasks(uint holder);

	/// <summary>0x008193CC: the task constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task holder.</param>
	void ConstructTask(uint instance, uint parent);
}

/// <summary>
/// The range latch triggers: field objects that watch the players around them and report a press or a request. They are the vtables <c>0x00B33F10</c> (button),
/// <c>0x00B33F4C</c> (any player in state 3), <c>0x00B33F88</c> (companion range), <c>0x00B33FC4</c> (request record), <c>0x00B3403C</c> and <c>0x00B34088</c> (label button, the
/// second starting a script thread when released), <c>0x00B34078</c> (the request step task), their factories and the task list lookups.
/// </summary>
public static class RangeLatchTriggerObjects
{
	/// <summary>The vtable of the button trigger.</summary>
	public const uint ButtonTriggerVtable = 0x00B33F10;

	/// <summary>The vtable of the any-player range trigger.</summary>
	public const uint AnyPlayerRangeTriggerVtable = 0x00B33F4C;

	/// <summary>The vtable of the companion range trigger.</summary>
	public const uint CompanionRangeTriggerVtable = 0x00B33F88;

	/// <summary>The vtable of the request record trigger.</summary>
	public const uint RequestRecordTriggerVtable = 0x00B33FC4;

	/// <summary>The vtable of the label button trigger.</summary>
	public const uint LabelButtonTriggerVtable = 0x00B3403C;

	/// <summary>The vtable of the request step task.</summary>
	public const uint RequestStepTaskVtable = 0x00B34078;

	/// <summary>The vtable of the label button trigger that starts a script thread.</summary>
	public const uint LabelButtonThreadTriggerVtable = 0x00B34088;

	/// <summary>The descriptor of the plain trigger (+4 of the objects).</summary>
	public const uint PlainDescriptorGlobal = 0x009C8848;

	/// <summary>The descriptor of the button trigger.</summary>
	public const uint ButtonDescriptorGlobal = 0x009C884C;

	/// <summary>The descriptor of the label button trigger.</summary>
	public const uint LabelButtonDescriptorGlobal = 0x009C8850;

	/// <summary>The descriptor of the any-player range trigger.</summary>
	public const uint AnyPlayerDescriptorGlobal = 0x009C8854;

	/// <summary>The descriptor of the companion range trigger.</summary>
	public const uint CompanionDescriptorGlobal = 0x009C8858;

	/// <summary>The descriptor of the request record trigger.</summary>
	public const uint RequestRecordDescriptorGlobal = 0x009C885C;

	/// <summary>The descriptor of the request step task.</summary>
	public const uint RequestStepDescriptorGlobal = 0x009C8860;

	/// <summary>The descriptor of the label button thread trigger.</summary>
	public const uint LabelButtonThreadDescriptorGlobal = 0x009C8864;

	/// <summary>The task holder the triggers and the request step task are created under.</summary>
	public const uint TaskHolderGlobal = 0x00A8FA80;

	/// <summary>The request record (three dwords) the request record trigger publishes.</summary>
	public const uint RequestRecordGlobal = 0x00A8FA84;

	/// <summary>The flag that says the request record is valid.</summary>
	public const uint RequestValidGlobal = 0x00A8FA90;

	/// <summary>The slot of the local player.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The effect record whose release bit the thread starters set.</summary>
	public const uint EffectHolderGlobal = 0x00A95AA0;

	/// <summary>The thread holder the label button thread trigger takes when its view is 1.</summary>
	public const uint FirstThreadHolderGlobal = 0x00A95AA4;

	/// <summary>The thread holder the label button thread trigger takes when its view is 0.</summary>
	public const uint SecondThreadHolderGlobal = 0x00A95AA8;

	/// <summary>The task list the request step task is registered in.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The parent the script threads are attached to.</summary>
	public const uint ThreadParentGlobal = 0x00ACA384;

	/// <summary>The button mask the button triggers test.</summary>
	public const uint ButtonMaskGlobal = 0x00A0F674;

	/// <summary>The first controller record (80 bytes each).</summary>
	public const uint ControllerRecords = 0x00AAE75C;

	/// <summary>The float multiplied into the radius by the label button trigger notification.</summary>
	public const uint LabelButtonScaleGlobal = 0x00939020;

	/// <summary>The float multiplied into the radius by the label button thread trigger notification.</summary>
	public const uint LabelButtonThreadScaleGlobal = 0x00939010;

	/// <summary>The collider template table the label buttons initialize from.</summary>
	public const uint ColliderTemplate = 0x0093902C;

	private const uint StateThree = 3;
	private const uint PlayerSlotCount = 12;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	// ------------------------------------------------------------------------------------------------------------------------------
	// Constructors.

	/// <summary>The <c>0x00662188</c> constructor of the button trigger (thiscall, two arguments, ret 8): the base constructor, the vtable and the descriptor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task holder.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00662188)]
	public static uint ConstructButtonTrigger(uint instance, uint parent, uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTriggerBase(instance, parent, record);
		memory.WriteUInt32(instance, ButtonTriggerVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ButtonDescriptorGlobal));
		return instance;
	}

	/// <summary>The <c>0x0066244C</c> constructor of the any-player range trigger (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task holder.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066244C)]
	public static uint ConstructAnyPlayerRangeTrigger(uint instance, uint parent, uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTriggerBase(instance, parent, record);
		memory.WriteUInt32(instance, AnyPlayerRangeTriggerVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(AnyPlayerDescriptorGlobal));
		return instance;
	}

	/// <summary>The <c>0x0066259C</c> constructor of the companion range trigger (thiscall, two arguments, ret 8): also copies the dword at +0x6C to +0xBC.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task holder.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066259C)]
	public static uint ConstructCompanionRangeTrigger(uint instance, uint parent, uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTriggerBase(instance, parent, record);
		uint secondRadius = memory.ReadUInt32(instance + 0x6C);
		memory.WriteUInt32(instance, CompanionRangeTriggerVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(CompanionDescriptorGlobal));
		memory.WriteUInt32(instance + 0xBC, secondRadius);
		return instance;
	}

	/// <summary>The <c>0x00662748</c> constructor of the request record trigger (thiscall, two arguments, ret 8): +0xBC from +0x6C, the request record at +0xC0..+0xC8 cleared.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task holder.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00662748)]
	public static uint ConstructRequestRecordTrigger(uint instance, uint parent, uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTriggerBase(instance, parent, record);
		uint radius = memory.ReadUInt32(instance + 0x6C);
		memory.WriteUInt32(instance, RequestRecordTriggerVtable);
		uint descriptor = memory.ReadUInt32(RequestRecordDescriptorGlobal);
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 4, descriptor);
		memory.WriteUInt32(instance + 0xBC, radius);
		memory.WriteUInt32(instance + 0xC4, 0);
		memory.WriteUInt32(instance + 0xC0, 0);
		return instance;
	}

	/// <summary>The <c>0x0066292C</c> constructor of the request step task (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066292C)]
	public static uint ConstructRequestStepTask(uint instance, uint parent, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTask(instance, parent);
		memory.WriteUInt32(instance, RequestStepTaskVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(RequestStepDescriptorGlobal));
		return instance;
	}

	/// <summary>
	/// The shared tail of the label button constructors: the collider setup, the offset added to the collider's +4 float, the center update, bit 30 of the flags at +0x30
	/// and the entity registration.
	/// </summary>
	private static void SetUpLabelColliders(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.SetColliderFlags(instance, 0, 0xF0);
		uint colliders = memory.ReadUInt32(instance + 0xA4);
		WriteSingle(memory, colliders + 4, (float)((double)ReadSingle(memory, colliders + 4) + ReadSingle(memory, instance + 0x6C)));
		host.UpdateColliderCenters(instance);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
	}

	/// <summary>The <c>0x00662248</c> constructor of the label button trigger (thiscall, two arguments, ret 8).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task holder.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00662248)]
	public static uint ConstructLabelButtonTrigger(uint instance, uint parent, uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTriggerBase(instance, parent, record);
		memory.WriteUInt32(instance, LabelButtonTriggerVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(LabelButtonDescriptorGlobal));
		SetUpLabelColliders(instance, memory, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x00662CBC</c> constructor of the label button thread trigger (thiscall, two arguments, ret 8): the label button setup, then the view at +0x88 (clamped to 0 or 1)
	/// stored at +0xC0 and the matching thread holder at +0xBC.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task holder.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00662CBC)]
	public static uint ConstructLabelButtonThreadTrigger(uint instance, uint parent, uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTriggerBase(instance, parent, record);
		memory.WriteUInt32(instance, LabelButtonThreadTriggerVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(LabelButtonThreadDescriptorGlobal));
		SetUpLabelColliders(instance, memory, host);
		int view = unchecked((int)memory.ReadUInt32(instance + 0x88));
		int clamped = view > 0 ? view : 0;
		if (clamped >= 1)
		{
			clamped = 1;
		}

		memory.WriteUInt32(instance + 0xC0, (uint)clamped);
		if (clamped == 0)
		{
			memory.WriteUInt32(instance + 0xBC, memory.ReadUInt32(SecondThreadHolderGlobal));
		}
		else if (clamped == 1)
		{
			memory.WriteUInt32(instance + 0xBC, memory.ReadUInt32(FirstThreadHolderGlobal));
		}
		else
		{
			memory.WriteUInt32(instance + 0xBC, 0);
		}

		return instance;
	}

	// ------------------------------------------------------------------------------------------------------------------------------
	// Factories (cdecl). The ones with an id out parameter store the word at +0xA of the object, or -1 when the allocation failed.

	private static uint CreateReportingId(uint idOut, uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(idOut, instance != 0 ? memory.ReadUInt16(instance + 0xA) : 0xFFFFFFFF);
		return instance;
	}

	/// <summary>The <c>0x00661FC8</c> factory of the plain trigger (cdecl, two arguments): 0xBC bytes, the constructor <c>0x00661EC4</c> and the id out parameter.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="idOut">Where the id word goes.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00661FC8)]
	public static uint CreatePlainTriggerWithId(uint record, uint idOut, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xBC);
		if (instance != 0)
		{
			host.ConstructPlainTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record);
		}

		return CreateReportingId(idOut, instance, memory);
	}

	/// <summary>The <c>0x0066210C</c> factory of the button trigger (cdecl, one argument; not in functions.tsv): 0xBC bytes and the constructor <c>0x00662188</c>.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x0066210C)]
	public static uint CreateButtonTrigger(uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xBC);
		if (instance == 0)
		{
			return 0;
		}

		ConstructButtonTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		return instance;
	}

	/// <summary>The <c>0x006621B0</c> factory of the button trigger with the id out parameter (cdecl, two arguments).</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="idOut">Where the id word goes.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006621B0)]
	public static uint CreateButtonTriggerWithId(uint record, uint idOut, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xBC);
		if (instance != 0)
		{
			ConstructButtonTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		}

		return CreateReportingId(idOut, instance, memory);
	}

	/// <summary>The <c>0x006622F4</c> factory of the label button trigger with the id out parameter (cdecl, two arguments): 0xBC bytes.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="idOut">Where the id word goes.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006622F4)]
	public static uint CreateLabelButtonTriggerWithId(uint record, uint idOut, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xBC);
		if (instance != 0)
		{
			ConstructLabelButtonTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		}

		return CreateReportingId(idOut, instance, memory);
	}

	/// <summary>The <c>0x00662474</c> factory of the any-player range trigger with the id out parameter (cdecl, two arguments): 0xBC bytes.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="idOut">Where the id word goes.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00662474)]
	public static uint CreateAnyPlayerRangeTriggerWithId(uint record, uint idOut, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xBC);
		if (instance != 0)
		{
			ConstructAnyPlayerRangeTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		}

		return CreateReportingId(idOut, instance, memory);
	}

	/// <summary>The <c>0x006625CC</c> factory of the companion range trigger with the id out parameter (cdecl, two arguments): 0xC0 bytes.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="idOut">Where the id word goes.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x006625CC)]
	public static uint CreateCompanionRangeTriggerWithId(uint record, uint idOut, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xC0);
		if (instance != 0)
		{
			ConstructCompanionRangeTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		}

		return CreateReportingId(idOut, instance, memory);
	}

	/// <summary>The <c>0x00662798</c> factory of the request record trigger with the id out parameter (cdecl, two arguments): 0xCC bytes.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="idOut">Where the id word goes.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00662798)]
	public static uint CreateRequestRecordTriggerWithId(uint record, uint idOut, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xCC);
		if (instance != 0)
		{
			ConstructRequestRecordTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		}

		return CreateReportingId(idOut, instance, memory);
	}

	/// <summary>The <c>0x00662C40</c> factory of the label button thread trigger (cdecl, one argument; not in functions.tsv): 0xC4 bytes and the constructor <c>0x00662CBC</c>.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00662C40)]
	public static uint CreateLabelButtonThreadTrigger(uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xC4);
		if (instance == 0)
		{
			return 0;
		}

		ConstructLabelButtonThreadTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record, memory, host);
		return instance;
	}

	/// <summary>The <c>0x00662EF0</c> factory of the sibling thread trigger (cdecl, one argument; not in functions.tsv): 0xC4 bytes and the constructor <c>0x00662F6C</c>.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero.</returns>
	[Original(0x00662EF0)]
	public static uint CreateSiblingThreadTrigger(uint record, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(0xC4);
		if (instance == 0)
		{
			return 0;
		}

		host.ConstructSiblingThreadTrigger(instance, memory.ReadUInt32(TaskHolderGlobal), record);
		return instance;
	}

	// ------------------------------------------------------------------------------------------------------------------------------
	// The check slots (vtable slot 13).

	/// <summary>
	/// The shared body of the two button checks: the local player's locked and busy tests clear its request and give 0, otherwise the range state decides (re-entered and left give 0
	/// after raising or clearing the request, inside tests the pressed button of the local controller, anything else gives 0).
	/// </summary>
	private static uint CheckButton(uint instance, uint player, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		uint state = host.GetRangeState(instance, memory.ReadUInt32(instance + 0xAC));
		if (state == 1)
		{
			host.RaisePlayerRequest(player);
			return 0;
		}

		if (state == 3)
		{
			host.ClearPlayerRequest(player);
			return 0;
		}

		if (state != 0)
		{
			return 0;
		}

		host.RaisePlayerRequest(player);
		uint controller = host.GetControllerIndex();
		unchecked
		{
			return host.IsButtonPressed(ControllerRecords + controller * 80, memory.ReadUInt32(ButtonMaskGlobal)) != 0 ? 1u : 0u;
		}
	}

	/// <summary>The <c>0x00662060</c> check of the button trigger (vtable slot 13, thiscall): 1 when the local player is inside and presses the button.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x00662060)]
	public static uint CheckButtonTrigger(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt32(LocalSlotGlobal));
		if (player == 0)
		{
			return 0;
		}

		if (host.IsPlayerLocked(player) != 0)
		{
			host.ClearPlayerRequest(player);
			return 0;
		}

		if (host.IsPlayerBusy(player) != 0)
		{
			host.ClearPlayerRequest(player);
			return 0;
		}

		return CheckButton(instance, player, memory, host);
	}

	/// <summary>The <c>0x00662AB4</c> check of the label button triggers (vtable slot 13, thiscall): the button check after showing the object's label.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x00662AB4)]
	public static uint CheckLabelButtonTrigger(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt32(LocalSlotGlobal));
		if (player == 0)
		{
			return 0;
		}

		if (host.IsPlayerLocked(player) != 0)
		{
			host.ClearPlayerRequest(player);
			return 0;
		}

		if (host.IsPlayerBusy(player) != 0)
		{
			host.ClearPlayerRequest(player);
			return 0;
		}

		host.ShowLabel(instance, 0xFFFFFFFF);
		return CheckButton(instance, player, memory, host);
	}

	/// <summary>The <c>0x006623F4</c> check of the any-player range trigger (vtable slot 13, thiscall): 1 when a player in state 3 (+0x32C) is within the squared radius at +0xAC.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x006623F4)]
	public static uint CheckAnyPlayerInRange(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint slot = 0; slot < PlayerSlotCount; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || (short)memory.ReadUInt16(player + 0x32C) != StateThree)
			{
				continue;
			}

			float distance = host.SquaredDistance(player + 0x38, instance + 0x38);
			double radius = ReadSingle(memory, instance + 0xAC);
			if (radius * radius > distance)
			{
				return 1;
			}
		}

		return 0;
	}

	/// <summary>
	/// The <c>0x0066250C</c> check of the companion range trigger (vtable slot 13, thiscall): 1 when the local player is within the squared radius at +0xAC of the object and
	/// another player is within the squared radius at +0xBC of the local player.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x0066250C)]
	public static uint CheckCompanionInRange(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint local = host.GetPlayer(memory.ReadUInt32(LocalSlotGlobal));
		if (local == 0)
		{
			return 0;
		}

		uint position = local + 0x38;
		float distance = host.SquaredDistance(position, instance + 0x38);
		double radius = ReadSingle(memory, instance + 0xAC);
		if (!(radius * radius > distance))
		{
			return 0;
		}

		for (uint slot = 0; slot < PlayerSlotCount; slot++)
		{
			if (slot == memory.ReadUInt32(LocalSlotGlobal))
			{
				continue;
			}

			uint other = host.GetPlayer(slot);
			if (other == 0)
			{
				continue;
			}

			float otherDistance = host.SquaredDistance(position, other + 0x38);
			double secondRadius = ReadSingle(memory, instance + 0xBC);
			if (secondRadius * secondRadius > otherDistance)
			{
				return 1;
			}
		}

		return 0;
	}

	/// <summary>
	/// The <c>0x00662664</c> check of the request record trigger (vtable slot 13, thiscall): 0 unless the range state is 1 and the local player exists; then, for every other
	/// player whose planar squared distance is not at most the squared radius at +0xBC, publishes the dwords at +0xC0..+0xC8 as the request record; 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 or 0.</returns>
	[Original(0x00662664)]
	public static uint CheckRequestRecordInRange(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetRangeState(instance, memory.ReadUInt32(instance + 0xAC)) != 1)
		{
			return 0;
		}

		uint local = host.GetPlayer(memory.ReadUInt32(LocalSlotGlobal));
		if (local == 0)
		{
			return 0;
		}

		for (uint slot = 0; slot < PlayerSlotCount; slot++)
		{
			if (slot == memory.ReadUInt32(LocalSlotGlobal))
			{
				continue;
			}

			uint other = host.GetPlayer(slot);
			if (other == 0)
			{
				continue;
			}

			float distance = host.PlanarSquaredDistance(other + 0x38, local + 0x38);
			double radius = ReadSingle(memory, instance + 0xBC);
			if (!(radius * radius >= distance))
			{
				memory.WriteUInt32(RequestValidGlobal, 1);
				memory.WriteUInt32(RequestRecordGlobal, memory.ReadUInt32(instance + 0xC0));
				memory.WriteUInt32(RequestRecordGlobal + 4, memory.ReadUInt32(instance + 0xC4));
				memory.WriteUInt32(RequestRecordGlobal + 8, memory.ReadUInt32(instance + 0xC8));
			}
		}

		return 1;
	}

	// ------------------------------------------------------------------------------------------------------------------------------
	// The other slots.

	/// <summary>
	/// The <c>0x00662724</c> slot 14 of the triggers (thiscall): sets bit 0 of the word at +8 of the effect record at <c>0x00A95AA0</c> when there is one, then creates the script
	/// thread at the label at +0xB0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The thread that <c>0x006BC86C</c> returned.</returns>
	[Original(0x00662724)]
	public static uint ReleaseTriggerThread(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint effect = memory.ReadUInt32(EffectHolderGlobal);
		if (effect != 0)
		{
			memory.WriteUInt16(effect + 8, (ushort)(memory.ReadUInt16(effect + 8) | 1));
		}

		return host.CreateScriptThread(memory.ReadUInt32(instance + 0xB0));
	}

	/// <summary>The <c>0x0066283C</c> step: submits the request record at <c>0x00A8FA84</c> (<c>0x007B3D2C</c> with 1) when the valid flag at <c>0x00A8FA90</c> is set.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066283C)]
	public static void SubmitRequestRecord(INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(RequestValidGlobal) != 0)
		{
			host.SubmitRequest(1, RequestRecordGlobal);
		}
	}

	/// <summary>The <c>0x00662858</c> slot 1 of the request step task: clears the valid flag at <c>0x00A8FA90</c> and runs the tasks of the holder at <c>0x00A8FA80</c> when there is one.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00662858)]
	public static void StepRequestTask(INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint holder = memory.ReadUInt32(TaskHolderGlobal);
		memory.WriteUInt32(RequestValidGlobal, 0);
		if (holder != 0)
		{
			host.RunTasks(holder);
		}
	}

	private static void NotifyRange(uint instance, uint scaleGlobal, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
		if (host.CallVirtual(instance, function, [0x43480000, 0x41200000]) == 0)
		{
			return;
		}

		float scale = ReadSingle(memory, scaleGlobal);
		host.NotifyScaledRange(instance + 0x38, BitConverter.SingleToUInt32Bits((float)((double)ReadSingle(memory, instance + 0xAC) * scale)), 0x009FF9E0);
		uint colliders = memory.ReadUInt32(instance + 0xA4);
		host.NotifyScaledRange(instance + 0x38, BitConverter.SingleToUInt32Bits((float)((double)ReadSingle(memory, colliders + 0xC) * ReadSingle(memory, scaleGlobal))), 0x009FF9C0);
	}

	/// <summary>
	/// The <c>0x0066238C</c> slot 12 of the label button trigger (thiscall): when the object's virtual slot 9 (<c>[vtable+0x24]</c>) accepts 200.0 and 10.0, reports the radius
	/// at +0xAC and the collider's float at +0xC, both times the scale at <c>0x00939020</c>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066238C)]
	public static void NotifyLabelButtonRange(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NotifyRange(instance, LabelButtonScaleGlobal, memory, host);
	}

	/// <summary>The <c>0x00662DB8</c> slot 12 of the label button thread trigger (thiscall): the same report with the scale at <c>0x00939010</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00662DB8)]
	public static void NotifyLabelButtonThreadRange(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		NotifyRange(instance, LabelButtonThreadScaleGlobal, memory, host);
	}

	private static uint SpawnThread(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		uint effect = memory.ReadUInt32(EffectHolderGlobal);
		if (effect != 0)
		{
			memory.WriteUInt16(effect + 8, (ushort)(memory.ReadUInt16(effect + 8) | 1));
		}

		if (memory.ReadUInt32(instance + 0xBC) == 0)
		{
			return 0;
		}

		uint thread = host.Allocate(0x198);
		if (thread != 0)
		{
			host.ConstructScriptThread(thread, memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB0));
			host.AttachTask(thread, memory.ReadUInt32(ThreadParentGlobal));
		}

		return thread;
	}

	/// <summary>
	/// The <c>0x00662B70</c> slot 14 of the label button thread trigger (thiscall): sets bit 0 of the effect record's word at +8, then starts a 0x198-byte script thread under the
	/// holder at +0xBC at the label at +0xB0 and attaches it to <c>[0x00ACA384]</c>; zero without a holder or when the allocation failed.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The thread, or zero.</returns>
	[Original(0x00662B70)]
	public static uint SpawnLabelButtonScriptThread(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return SpawnThread(instance, memory, host);
	}

	/// <summary>The <c>0x00662E20</c> slot 14 of the sibling thread trigger (thiscall): the same thread start as <see cref="SpawnLabelButtonScriptThread"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The thread, or zero.</returns>
	[Original(0x00662E20)]
	public static uint SpawnSiblingScriptThread(uint instance, INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return SpawnThread(instance, memory, host);
	}

	// ------------------------------------------------------------------------------------------------------------------------------
	// The request tasks and the task list lookups.

	/// <summary>
	/// The <c>0x00662874</c> initializer (cdecl, no arguments): creates the task holder (0x1C bytes, <c>0x008193CC</c> with 0) into <c>0x00A8FA80</c>, then the request step task
	/// (0x1C bytes) under the task list <c>0x00ACA350</c>.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The request step task, or zero when its allocation failed.</returns>
	[Original(0x00662874)]
	public static uint CreateRequestTasks(INativeMemory memory, IRangeLatchTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint holder = host.Allocate(0x1C);
		if (holder != 0)
		{
			host.ConstructTask(holder, 0);
		}

		memory.WriteUInt32(TaskHolderGlobal, holder);
		uint step = host.Allocate(0x1C);
		if (step != 0)
		{
			return ConstructRequestStepTask(step, memory.ReadUInt32(TaskListGlobal), memory, host);
		}

		return 0;
	}

	private static bool IsTriggerDescriptor(uint descriptor, INativeMemory memory) =>
		descriptor == memory.ReadUInt32(PlainDescriptorGlobal) || descriptor == memory.ReadUInt32(ButtonDescriptorGlobal) ||
		descriptor == memory.ReadUInt32(LabelButtonDescriptorGlobal) || descriptor == memory.ReadUInt32(AnyPlayerDescriptorGlobal) ||
		descriptor == memory.ReadUInt32(CompanionDescriptorGlobal) || descriptor == memory.ReadUInt32(RequestRecordDescriptorGlobal);

	/// <summary>
	/// The <c>0x00662950</c> lookup (cdecl, one argument): for a non-negative id, walks the tasks of the holder at <c>0x00A8FA80</c> (first at +0x18, next at +0x10) and sets bit 0
	/// of the word at +8 of the first trigger whose id word (+0xA) matches. The holder must exist (the original reads it unchecked).
	/// </summary>
	/// <param name="id">The id.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00662950)]
	public static void MarkTriggerById(int id, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if (id < 0)
		{
			return;
		}

		uint node = memory.ReadUInt32(memory.ReadUInt32(TaskHolderGlobal) + 0x18);
		while (node != 0)
		{
			uint next = memory.ReadUInt32(node + 0x10);
			if (IsTriggerDescriptor(memory.ReadUInt32(node + 4), memory) && memory.ReadUInt16(node + 0xA) == (uint)id)
			{
				memory.WriteUInt16(node + 8, (ushort)(memory.ReadUInt16(node + 8) | 1));
				return;
			}

			node = next;
		}
	}

	/// <summary>
	/// The <c>0x00662A0C</c> lookup (cdecl, one argument, the low word is used): the first trigger of the holder at <c>0x00A8FA80</c> whose key word (+0x1C) matches. The holder must
	/// exist (the original reads it unchecked).
	/// </summary>
	/// <param name="key">The key word.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The trigger, or zero.</returns>
	[Original(0x00662A0C)]
	public static uint FindTriggerByKey(ushort key, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint node = memory.ReadUInt32(memory.ReadUInt32(TaskHolderGlobal) + 0x18);
		while (node != 0)
		{
			uint next = memory.ReadUInt32(node + 0x10);
			if (IsTriggerDescriptor(memory.ReadUInt32(node + 4), memory) && memory.ReadUInt16(node + 0x1C) == key)
			{
				return node;
			}

			node = next;
		}

		return 0;
	}
}
