using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The callees of the chat trigger objects (vtable <c>0x00B257F8</c>), their manager (vtable <c>0x00B25824</c>) and the
/// player message board (vtable <c>0x00B25834</c>). Addresses are passed as raw 32-bit pointers.
/// </summary>
public interface IChatTriggerHost
{
	/// <summary>0x005CABA4 (cdecl): allocates an object of <paramref name="size"/> bytes; zero on failure.</summary>
	/// <param name="size">The byte count.</param>
	/// <returns>The object, or zero.</returns>
	uint Allocate(int size);

	/// <summary>0x005C2F74 (cdecl): frees an object.</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x008581C5 (operator new): allocates <paramref name="size"/> bytes; zero on failure.</summary>
	/// <param name="size">The byte count.</param>
	/// <returns>The block, or zero.</returns>
	uint New(int size);

	/// <summary>0x00857E98 (free): releases a block from <see cref="New"/>.</summary>
	/// <param name="block">The block.</param>
	void Delete(uint block);

	/// <summary>0x008193CC (thiscall, one argument): the shared task-object base constructor, given the parent.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructTaskObject(uint instance, uint parent);

	/// <summary>0x008171E8 (thiscall): the shared task-object base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyTaskObject(uint instance);

	/// <summary>0x007BA278 (thiscall, one argument): the field entity base constructor, given the parent.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructEntity(uint instance, uint parent);

	/// <summary>0x007BA1F0 (thiscall): the field entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	void DestroyEntity(uint instance);

	/// <summary>0x007BA33C (thiscall, one argument, called through the vtable entry at <c>0x00B2580C</c>): copies the spawn record into the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The spawn record address.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x005B9BAC (cdecl): releases a loaded data file.</summary>
	/// <param name="file">The file.</param>
	void FreeFile(uint file);

	/// <summary>0x00814028 (cdecl, three arguments): matches a chat message against a keyword; negative when it does not match.</summary>
	/// <param name="message">The message text address.</param>
	/// <param name="keyword">The keyword text address.</param>
	/// <param name="version">The player-record version dword at <c>0x00A9CD44</c>.</param>
	/// <returns>The match result.</returns>
	int MatchKeyword(uint message, uint keyword, uint version);

	/// <summary>0x006BC800 (thiscall, two arguments): constructs a quest script thread at a label of a holder.</summary>
	/// <param name="thread">The thread object.</param>
	/// <param name="holder">The quest script holder.</param>
	/// <param name="label">The label dword.</param>
	void ConstructScriptThread(uint thread, uint holder, uint label);

	/// <summary>0x008172D4 (thiscall, one argument): attaches a task to a parent task.</summary>
	/// <param name="instance">The task.</param>
	/// <param name="parent">The parent task.</param>
	void AttachTask(uint instance, uint parent);

	/// <summary>0x008003E0 (thiscall on the record): broadcasts and dispatches a subcommand record.</summary>
	/// <param name="record">The record (opcode, dword count, ...).</param>
	void DispatchSubcommand(byte[] record);

	/// <summary>0x00816EEC (cdecl): reports (nonzero low byte) whether the quest label is still running.</summary>
	/// <param name="label">The label, zero-extended.</param>
	/// <returns>The flag byte.</returns>
	byte IsLabelRunning(uint label);

	/// <summary>0x008173B4 (thiscall): nonzero while neither the task nor any parent is marked for release.</summary>
	/// <param name="task">The task.</param>
	/// <returns>Nonzero while live.</returns>
	int IsTaskLive(uint task);

	/// <summary>0x0068D5A8 (cdecl): the player object in a slot, or zero.</summary>
	/// <param name="slot">The slot (<c>[0x00A9C4F4]</c>).</param>
	/// <returns>The player object, or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x004F7C84: 1 when the debug overlays are enabled.</summary>
	/// <returns>The flag.</returns>
	int IsDebugDrawEnabled();

	/// <summary>0x0061CDB0 (cdecl, three arguments; an empty function in the shipped binary): draws a debug range marker.</summary>
	/// <param name="center">The address of the center vector.</param>
	/// <param name="radius">The radius.</param>
	/// <param name="color">The marker color (red, green, blue, alpha).</param>
	void DrawRange(uint center, float radius, ReadOnlySpan<float> color);
}

/// <summary>
/// The chat trigger object (vtable <c>0x00B257F8</c>, 0x130 bytes): a keyword (from the keyword table) or any chat message
/// said by a player within range starts a quest label (mode 0) or sends subcommand 0x93 with the label (mode 1).
/// </summary>
public static class ChatTriggerObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B257F8;

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x130;

	/// <summary>The global holding the task list the factory creates the manager under.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The global holding the idle quest script holder the mode-0 trigger starts its thread in.</summary>
	public const uint ScriptHolderGlobal = 0x00A95AA8;

	/// <summary>The global holding the task the started script thread is attached to.</summary>
	public const uint ThreadParentGlobal = 0x00ACA384;

	/// <summary>The size of the quest script thread object.</summary>
	public const int ScriptThreadSize = 0x198;

	/// <summary>The offset of the next-sibling link in the manager's child list.</summary>
	public const int NextSiblingOffset = 0x10;

	/// <summary>The offset of the position vector.</summary>
	public const int PositionOffset = 0x38;

	/// <summary>The offset of the spawn mode word (0 or 1; anything else reads as 0).</summary>
	public const int SpawnModeOffset = 0x5C;

	/// <summary>The offset of the spawn match kind word.</summary>
	public const int SpawnMatchOffset = 0x60;

	/// <summary>The offset of the spawn radius float.</summary>
	public const int SpawnRadiusOffset = 0x68;

	/// <summary>The offset of the spawn label word.</summary>
	public const int SpawnLabelOffset = 0x84;

	/// <summary>The offset of the spawn keyword number (1-based into the keyword table).</summary>
	public const int SpawnKeywordOffset = 0x88;

	/// <summary>The offset of the action mode (0 starts a quest label, otherwise sends subcommand 0x93).</summary>
	public const int ModeOffset = 0x90;

	/// <summary>The offset of the label.</summary>
	public const int LabelOffset = 0x94;

	/// <summary>The offset of the match kind (0 keyword, 1 any message).</summary>
	public const int MatchOffset = 0x98;

	/// <summary>The offset of the squared range float.</summary>
	public const int RangeSquaredOffset = 0x9C;

	/// <summary>The offset of the in-range flag.</summary>
	public const int InRangeOffset = 0xA0;

	/// <summary>The offset of the keyword text (32 UTF-16 characters).</summary>
	public const int KeywordOffset = 0xA4;

	/// <summary>The number of characters the constructor copies from the keyword table.</summary>
	public const int KeywordLength = 0x1F;

	/// <summary>The offset of the started script thread.</summary>
	public const int ThreadOffset = 0x124;

	/// <summary>The offset of the thread state (1 while the started thread runs).</summary>
	public const int ThreadStateOffset = 0x128;

	/// <summary>The offset of the keyword number kept after validation.</summary>
	public const int KeywordIndexOffset = 0x12C;

	/// <summary>The marker color <c>0x006165F4</c> passes (0.3, 0.3, 0.8, 0.8).</summary>
	public static ReadOnlySpan<float> RangeColor => [0.3f, 0.3f, 0.8f, 0.8f];

	/// <summary>Gets or sets the trigger manager at <c>0x00A8EAEC</c> (0 when none).</summary>
	[OriginalGlobal(0x00A8EAEC)]
	public static uint Manager { get; set; }

	/// <summary>Gets or sets the loaded keyword table at <c>0x00A8EAF0</c> (count dword, then the entry list pointer).</summary>
	[OriginalGlobal(0x00A8EAF0)]
	public static uint KeywordTable { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4A88</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4A88)]
	public static uint TypeName { get; set; } = 0x00A8EAFC;

	/// <summary>The <c>0x00615CF0</c> destructor: restores <see cref="Vtable"/> and runs the field entity base destructor (0x7BA1F0).</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00615CF0)]
	public static void Destroy(INativeMemory memory, uint instance, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntity(instance);
	}

	/// <summary>The <c>0x00615CCC</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00615CCC)]
	public static void DeletingDestroy(INativeMemory memory, uint instance, uint flags, IChatTriggerHost host)
	{
		Destroy(memory, instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x00615E54</c> release: frees the keyword table (0x5B9BAC) when loaded and clears <see cref="KeywordTable"/>.</summary>
	/// <param name="host">The callees.</param>
	[Original(0x00615E54)]
	public static void ReleaseKeywordTable(IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		uint table = KeywordTable;
		if (table == 0)
		{
			return;
		}
		host.FreeFile(table);
		KeywordTable = 0;
	}

	/// <summary>
	/// The <c>0x00615E70</c> factory: creates the manager first when there is none (0x1C bytes, <see cref="ChatTriggerManager.Construct"/>
	/// under the task list <c>[0x00ACA350]</c>), then allocates and constructs a trigger under it.
	/// </summary>
	/// <param name="memory">Memory holding the objects, the task list global and the keyword table.</param>
	/// <param name="spawn">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new trigger, or zero when there is no manager or an allocation failed.</returns>
	[Original(0x00615E70)]
	public static uint Create(INativeMemory memory, uint spawn, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Manager == 0)
		{
			uint manager = host.Allocate(ChatTriggerManager.Size);
			if (manager != 0)
			{
				ChatTriggerManager.Construct(memory, manager, memory.ReadUInt32(TaskListGlobal), host);
			}
		}
		if (Manager == 0)
		{
			return 0;
		}
		uint instance = host.Allocate(Size);
		if (instance == 0)
		{
			return 0;
		}
		Construct(memory, instance, Manager, spawn, host);
		return instance;
	}

	/// <summary>
	/// The <c>0x00615F84</c> constructor: field entity base constructor (0x7BA278), the vtable and type word, the spawn record
	/// (0x7BA33C), the thread and in-range words cleared, the settings (<see cref="ApplySettings"/>), then, for a valid
	/// keyword number whose table entry is set, up to 31 characters of the keyword (wcsncpy) with line feeds blanked
	/// and the terminators at +0xE2 and +0xE4.
	/// </summary>
	/// <param name="memory">Memory holding the object and the keyword table.</param>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task (the manager).</param>
	/// <param name="spawn">The spawn record address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00615F84)]
	public static void Construct(INativeMemory memory, uint instance, uint parent, uint spawn, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, TypeName);
		host.ApplySpawn(instance, spawn);
		memory.WriteUInt32(instance + ThreadOffset, 0);
		memory.WriteUInt32(instance + InRangeOffset, 0);
		ApplySettings(memory, instance);
		int index = unchecked((int)memory.ReadUInt32(instance + KeywordIndexOffset));
		if (index <= 0)
		{
			return;
		}
		uint entries = memory.ReadUInt32(unchecked(KeywordTable + 4));
		uint text = memory.ReadUInt32(unchecked(entries + (uint)index * 4 - 4));
		if (text == 0)
		{
			return;
		}
		WideText.CopyN(memory, instance + KeywordOffset, text, KeywordLength);
		memory.WriteUInt16(instance + 0xE2, 0);
		for (uint offset = KeywordOffset; offset <= 0xE2; offset += 2)
		{
			if (memory.ReadUInt16(instance + offset) == 0x0A)
			{
				memory.WriteUInt16(instance + offset, 0);
			}
		}
		memory.WriteUInt16(instance + 0xE4, 0);
	}

	/// <summary>
	/// The <c>0x006162F4</c> settings step: the mode is the spawn mode when it and the match kind are below 2 and 0 otherwise;
	/// the match kind is copied; the range is the spawn radius squared; mode 0 copies the label dword, mode 1 the label
	/// word clamped to 0xFFFF above 0x100; a keyword number outside 1..count-1 of the table becomes 0; the thread state is cleared.
	/// </summary>
	/// <param name="memory">Memory holding the object and, for a positive keyword number, the keyword table count.</param>
	/// <param name="instance">The object.</param>
	[Original(0x006162F4)]
	public static void ApplySettings(INativeMemory memory, uint instance)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint spawnMode = memory.ReadUInt32(instance + SpawnModeOffset);
		uint mode = spawnMode < 2 ? spawnMode : 0;
		uint match = memory.ReadUInt32(instance + SpawnMatchOffset);
		memory.WriteUInt32(instance + MatchOffset, match);
		if (match >= 2)
		{
			mode = 0;
		}
		memory.WriteUInt32(instance + ModeOffset, mode);
		float radius = BitConverter.Int32BitsToSingle(unchecked((int)memory.ReadUInt32(instance + SpawnRadiusOffset)));
		memory.WriteUInt32(instance + RangeSquaredOffset, unchecked((uint)BitConverter.SingleToInt32Bits(radius * radius)));
		if (mode == 0)
		{
			memory.WriteUInt32(instance + LabelOffset, memory.ReadUInt32(instance + SpawnLabelOffset));
		}
		else
		{
			ushort label = memory.ReadUInt16(instance + SpawnLabelOffset);
			memory.WriteUInt16(instance + LabelOffset, label > 0x100 ? (ushort)0xFFFF : label);
		}
		int keyword = unchecked((int)memory.ReadUInt32(instance + SpawnKeywordOffset));
		if (keyword > 0 && keyword >= unchecked((int)memory.ReadUInt32(KeywordTable)))
		{
			keyword = 0;
		}
		memory.WriteUInt32(instance + KeywordIndexOffset, unchecked((uint)Math.Max(keyword, 0)));
		memory.WriteUInt32(instance + ThreadStateOffset, 0);
	}

	/// <summary>
	/// The <c>0x006163A0</c> chat handler: for each trigger in the manager's child list that is in range, with a message and a
	/// match kind of 1 or a matching keyword (0x814028 non-negative): mode 0 starts a quest script thread at the label in the
	/// idle holder <c>[0x00A95AA8]</c> (0x198 bytes, 0x6BC800, attached under <c>[0x00ACA384]</c> by 0x8172D4) and sets the
	/// thread state to 1; any other mode sends subcommand 0x93 (area word, label word, 1) for a label word below 0x100.
	/// </summary>
	/// <param name="memory">Memory holding the manager, the triggers and the holder and parent globals.</param>
	/// <param name="message">The chat message text address (0 does nothing but walk the list).</param>
	/// <param name="host">The callees.</param>
	[Original(0x006163A0)]
	public static void HandleMessage(INativeMemory memory, uint message, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint manager = Manager;
		if (manager == 0)
		{
			return;
		}
		for (uint child = memory.ReadUInt32(manager + ChatTriggerManager.FirstChildOffset); child != 0;
			child = memory.ReadUInt32(child + NextSiblingOffset))
		{
			if (message == 0 || memory.ReadUInt32(child + InRangeOffset) != 1)
			{
				continue;
			}
			uint match = memory.ReadUInt32(child + MatchOffset);
			if (match == 0)
			{
				if (host.MatchKeyword(message, child + KeywordOffset, PsoBB.Save.CharacterSaveLoad.PlayerVersion) < 0)
				{
					continue;
				}
			}
			else if (match != 1)
			{
				continue;
			}
			if (memory.ReadUInt32(child + ModeOffset) == 0)
			{
				uint holder = memory.ReadUInt32(ScriptHolderGlobal);
				if (holder == 0)
				{
					continue;
				}
				uint thread = host.Allocate(ScriptThreadSize);
				if (thread != 0)
				{
					host.ConstructScriptThread(thread, holder, memory.ReadUInt32(child + LabelOffset));
				}
				memory.WriteUInt32(child + ThreadOffset, thread);
				if (thread != 0)
				{
					host.AttachTask(thread, memory.ReadUInt32(ThreadParentGlobal));
				}
				memory.WriteUInt32(child + ThreadStateOffset, 1);
				continue;
			}
			ushort label = memory.ReadUInt16(child + LabelOffset);
			if (label >= 0x100)
			{
				continue;
			}
			byte[] record = new byte[12];
			record[0] = 0x93;
			record[1] = 3;
			ushort area = unchecked((ushort)PsoBB.Scene.MapEventStateRegistry.CurrentAreaId);
			record[4] = (byte)area;
			record[5] = (byte)(area >> 8);
			record[6] = (byte)label;
			record[7] = (byte)(label >> 8);
			record[8] = 1;
			host.DispatchSubcommand(record);
		}
	}

	/// <summary>
	/// The <c>0x00616538</c> update (vtable slot 1): in mode 1 a running label (0x816EEC) clears the in-range flag, otherwise
	/// the range is checked; in mode 0 the range is checked while no thread was started (state 0), and with state 1 a started
	/// thread that is no longer live (0x8173B4 zero) clears the thread and the state.
	/// </summary>
	/// <param name="memory">Memory holding the object and the player.</param>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00616538)]
	public static void Update(INativeMemory memory, uint instance, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + ModeOffset) != 0)
		{
			if (host.IsLabelRunning(memory.ReadUInt16(instance + LabelOffset)) != 0)
			{
				memory.WriteUInt32(instance + InRangeOffset, 0);
				return;
			}
			CheckRange(memory, instance, host);
			return;
		}
		uint state = memory.ReadUInt32(instance + ThreadStateOffset);
		if (state == 0)
		{
			CheckRange(memory, instance, host);
			return;
		}
		if (state != 1)
		{
			return;
		}
		uint thread = memory.ReadUInt32(instance + ThreadOffset);
		if (thread == 0 || host.IsTaskLive(thread) != 0)
		{
			return;
		}
		memory.WriteUInt32(instance + ThreadOffset, 0);
		memory.WriteUInt32(instance + ThreadStateOffset, 0);
	}

	/// <summary>
	/// The <c>0x006165AC</c> range check: with the player in slot <c>[0x00A9C4F4]</c> (0x68D5A8), sets the in-range flag to 1
	/// when the planar squared distance (0x7A9180) is below the squared range (or unordered) and to 0 otherwise.
	/// </summary>
	/// <param name="memory">Memory holding the object and the player.</param>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006165AC)]
	public static void CheckRange(INativeMemory memory, uint instance, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(PsoBB.Scenes.Scene2TransitionOverlay.DisplayId);
		if (player == 0)
		{
			return;
		}
		double distance = ReadVector(memory, player + PositionOffset).PlanarDistanceSquared(ReadVector(memory, instance + PositionOffset));
		float range = ReadFloat(memory, instance + RangeSquaredOffset);
		memory.WriteUInt32(instance + InRangeOffset, distance >= range ? 0u : 1u);
	}

	/// <summary>
	/// The <c>0x006165F4</c> render hook (vtable slot 2): when the debug overlays are on (0x4F7C84 returns 1), draws the range
	/// marker (0x61CDB0) at the position with the signed square root (0x82DC9C) of the squared range and <see cref="RangeColor"/>.
	/// </summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006165F4)]
	public static void DrawRangeMarker(INativeMemory memory, uint instance, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsDebugDrawEnabled() != 1)
		{
			return;
		}
		float radius = FloatingPointMath.SquareRoot(ReadFloat(memory, instance + RangeSquaredOffset));
		host.DrawRange(instance + PositionOffset, radius, RangeColor);
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.Int32BitsToSingle(unchecked((int)memory.ReadUInt32(address)));

	private static Vector3 ReadVector(INativeMemory memory, uint address) =>
		new(ReadFloat(memory, address), ReadFloat(memory, address + 4), ReadFloat(memory, address + 8));
}

/// <summary>The chat trigger manager (vtable <c>0x00B25824</c>, 0x1C bytes): the parent task of every <see cref="ChatTriggerObject"/>.</summary>
public static class ChatTriggerManager
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25824;

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x1C;

	/// <summary>The offset of the first child task.</summary>
	public const int FirstChildOffset = 0x18;

	/// <summary>Gets or sets the type-table word at <c>0x009C4A8C</c> the constructor stores at +4.</summary>
	[OriginalGlobal(0x009C4A8C)]
	public static uint TypeName { get; set; } = 0x00A8EAF8;

	/// <summary>The <c>0x00615F58</c> constructor: task base constructor under <paramref name="parent"/> (0x8193CC), the vtable, <see cref="ChatTriggerObject.Manager"/> and the type word.</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00615F58)]
	public static uint Construct(INativeMemory memory, uint instance, uint parent, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructTaskObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		ChatTriggerObject.Manager = instance;
		memory.WriteUInt32(instance + 4, TypeName);
		return instance;
	}

	/// <summary>The <c>0x00615D64</c> destructor: restores <see cref="Vtable"/>, clears <see cref="ChatTriggerObject.Manager"/> and runs the task base destructor (0x8171E8).</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00615D64)]
	public static void Destroy(INativeMemory memory, uint instance, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		ChatTriggerObject.Manager = 0;
		host.DestroyTaskObject(instance);
	}

	/// <summary>The <c>0x00615D40</c> deleting destructor: runs <see cref="Destroy"/> and frees the object (0x5C2F74) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="memory">Memory holding the object.</param>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00615D40)]
	public static void DeletingDestroy(INativeMemory memory, uint instance, uint flags, IChatTriggerHost host)
	{
		Destroy(memory, instance, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}
}

/// <summary>
/// The player message board (vtable <c>0x00B25834</c>, 0x3C bytes): four 0x200-byte text buffers, one per player slot,
/// each shown for 120 frames after it is set.
/// </summary>
public static class PlayerMessageBoard
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B25834;

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x3C;

	/// <summary>The number of message slots.</summary>
	public const int SlotCount = 4;

	/// <summary>The offset of the first slot's frame timer.</summary>
	public const int TimerOffset = 0x1C;

	/// <summary>The offset of the first slot's text buffer pointer.</summary>
	public const int BufferOffset = 0x2C;

	/// <summary>The size of each text buffer.</summary>
	public const int BufferSize = 0x200;

	/// <summary>The most characters a message keeps.</summary>
	public const int MessageLength = 0x100;

	/// <summary>The frames a message stays.</summary>
	public const uint DisplayFrames = 0x78;

	/// <summary>Gets or sets the board at <c>0x00A8EADC</c> (0 when none).</summary>
	[OriginalGlobal(0x00A8EADC)]
	public static uint Instance { get; set; }

	/// <summary>Gets or sets the type-table word at <c>0x009C4A90</c> the factory stores at +4.</summary>
	[OriginalGlobal(0x009C4A90)]
	public static uint TypeName { get; set; } = 0x00A8EAF4;

	/// <summary>
	/// The <c>0x00616928</c> factory: unless a board exists, allocates one (0x5CABA4), runs the task base constructor under
	/// <paramref name="parent"/> (0x8193CC), stores the vtable and type word, clears each timer and gives each slot a new
	/// 0x200-byte buffer (0x8581C5) whose first eight bytes are cleared, then stores it in <see cref="Instance"/>.
	/// </summary>
	/// <param name="memory">Memory holding the board and its buffers.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00616928)]
	public static void Create(INativeMemory memory, uint parent, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (Instance != 0)
		{
			return;
		}
		uint board = host.Allocate(Size);
		if (board == 0)
		{
			return;
		}
		host.ConstructTaskObject(board, parent);
		memory.WriteUInt32(board, Vtable);
		memory.WriteUInt32(board + 4, TypeName);
		for (uint slot = 0; slot < SlotCount; slot++)
		{
			memory.WriteUInt32(board + TimerOffset + 4 * slot, 0);
			uint buffer = host.New(BufferSize);
			memory.WriteUInt32(board + BufferOffset + 4 * slot, buffer);
			memory.WriteUInt32(buffer, 0);
			memory.WriteUInt32(unchecked(buffer + 4), 0);
		}
		Instance = board;
	}

	/// <summary>
	/// The <c>0x00615DBC</c> deleting destructor: restores the vtable, frees the four buffers (0x857E98), clears
	/// <see cref="Instance"/>, runs the task base destructor (0x8171E8) and frees the board (0x5C2F74) when bit 0 of
	/// <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="memory">Memory holding the board.</param>
	/// <param name="instance">The board.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00615DBC)]
	public static void DeletingDestroy(INativeMemory memory, uint instance, uint flags, IChatTriggerHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		for (uint slot = 0; slot < SlotCount; slot++)
		{
			host.Delete(memory.ReadUInt32(instance + BufferOffset + 4 * slot));
		}
		Instance = 0;
		host.DestroyTaskObject(instance);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>
	/// The <c>0x00616A04</c> step (vtable slot 1): counts down each running timer; one that reaches zero clears the first
	/// eight bytes of its slot's buffer.
	/// </summary>
	/// <param name="memory">Memory holding the board and its buffers.</param>
	/// <param name="instance">The board.</param>
	[Original(0x00616A04)]
	public static void Step(INativeMemory memory, uint instance)
	{
		ArgumentNullException.ThrowIfNull(memory);
		for (uint slot = 0; slot < SlotCount; slot++)
		{
			uint timer = memory.ReadUInt32(instance + TimerOffset + 4 * slot);
			if (timer == 0)
			{
				continue;
			}
			timer--;
			memory.WriteUInt32(instance + TimerOffset + 4 * slot, timer);
			if (timer == 0)
			{
				uint buffer = memory.ReadUInt32(instance + BufferOffset + 4 * slot);
				memory.WriteUInt32(buffer, 0);
				memory.WriteUInt32(unchecked(buffer + 4), 0);
			}
		}
	}

	/// <summary>
	/// The <c>0x00616A2C</c> store: with a board and a slot below 4, copies up to 256 characters of <paramref name="text"/>
	/// into the slot's buffer (wcsncpy, zero padded) and starts its timer at 120 frames.
	/// </summary>
	/// <param name="memory">Memory holding the board, its buffers and the text.</param>
	/// <param name="slot">The player slot (the low word of the argument).</param>
	/// <param name="text">The UTF-16 text address.</param>
	[Original(0x00616A2C)]
	public static void Show(INativeMemory memory, ushort slot, uint text)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint board = Instance;
		if (board == 0 || slot >= SlotCount)
		{
			return;
		}
		WideText.CopyN(memory, memory.ReadUInt32(board + BufferOffset + 4u * slot), text, MessageLength);
		memory.WriteUInt32(Instance + TimerOffset + 4u * slot, DisplayFrames);
	}
}

/// <summary>The UTF-16 string helpers the chat trigger code inlines from the C runtime.</summary>
internal static class WideText
{
	/// <summary>
	/// wcsncpy (0x00857DEC): copies characters up to and including the terminator but at most <paramref name="count"/>,
	/// then pads the rest of the <paramref name="count"/> characters with zeros.
	/// </summary>
	/// <param name="memory">Memory holding both strings.</param>
	/// <param name="destination">The destination address.</param>
	/// <param name="source">The source address.</param>
	/// <param name="count">The character count.</param>
	internal static void CopyN(INativeMemory memory, uint destination, uint source, int count)
	{
		if (count == 0)
		{
			return;
		}
		int remaining = count;
		while (true)
		{
			ushort value = memory.ReadUInt16(source);
			memory.WriteUInt16(destination, value);
			destination = unchecked(destination + 2);
			source = unchecked(source + 2);
			if (value == 0)
			{
				break;
			}
			if (--remaining == 0)
			{
				return;
			}
		}
		for (int index = 1; index < remaining; index++)
		{
			memory.WriteUInt16(destination, 0);
			destination = unchecked(destination + 2);
		}
	}
}
