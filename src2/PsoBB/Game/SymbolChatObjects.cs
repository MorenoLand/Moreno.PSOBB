using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the symbol chat switch objects (<see cref="SymbolChatSwitchObject"/>).</summary>
public interface ISymbolChatSwitchHost
{
	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> of the current area (cdecl; the low byte of the result is used).</summary>
	/// <param name="flag">The flag id.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00816DF0: sets switch flag <paramref name="flag"/> of <paramref name="area"/> (cdecl, two arguments).</summary>
	/// <param name="flag">The flag id.</param>
	/// <param name="area">The area index.</param>
	void SetAreaSwitchFlag(uint flag, int area);

	/// <summary>0x00816E78: clears switch flag <paramref name="flag"/> of <paramref name="area"/> (cdecl, two arguments).</summary>
	/// <param name="flag">The flag id.</param>
	/// <param name="area">The area index.</param>
	void ClearAreaSwitchFlag(uint flag, int area);

	/// <summary>0x00816F04: reads switch flag <paramref name="flag"/> of <paramref name="area"/> (cdecl, two arguments; the low byte of the result is used).</summary>
	/// <param name="flag">The flag id.</param>
	/// <param name="area">The area index.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint GetAreaSwitchFlag(uint flag, int area);

	/// <summary>0x008003E0: broadcasts a subcommand record (thiscall on the record, which is 12 bytes long).</summary>
	/// <param name="record">The record bytes.</param>
	void SendSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x00814298: plays sound <paramref name="sound"/> without a position (cdecl, four arguments; the last three are zero).</summary>
	/// <param name="sound">The sound id.</param>
	void PlaySound(int sound);

	/// <summary>0x008144B0: plays sound <paramref name="sound"/> at an object (cdecl, five arguments; the last three are zero).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="instance">The object that plays it.</param>
	void PlayObjectSound(int sound, uint instance);

	/// <summary>0x004F7C84: 1 when the debug overlays are enabled (cdecl).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	int IsDebugEnabled();

	/// <summary>0x0061CDB0 (cdecl, three arguments; an empty function in the shipped binary): draws a debug range marker.</summary>
	/// <param name="position">The marker position.</param>
	/// <param name="radius">The marker radius.</param>
	/// <param name="color">The marker color.</param>
	void ShowRange(uint position, float radius, ReadOnlySpan<float> color);
}

/// <summary>
/// The symbol chat switch field object, vtable <c>0x00B2D038</c>: a switch flag watcher that sends a switch flag subcommand
/// (and plays a sound every 30 frames while it counts) when its flag turns on.
/// </summary>
public static class SymbolChatSwitchObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2D038;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C676C;

	/// <summary>The global holding the current area index.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The global holding the parent task, whose object list is at +0x18.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The sound played while the object counts.</summary>
	public const int CountSound = 0x587;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>
	/// The 0x00639440 constructor (thiscall, two arguments, ret 8): runs the field entity base constructor, stores the vtable and type
	/// name, hands the spawn record to slot 5, then derives the counter limits and the flag ids from the spawn fields. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00639440)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISymbolChatSwitchHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		memory.WriteUInt32(instance + 0x90, 0);
		memory.WriteUInt32(instance + 0x94, 0);
		uint mode = memory.ReadUInt32(instance + 0x5C);
		memory.WriteUInt32(instance + 0x98, mode < 2 ? mode : 1);
		int repeat = unchecked((int)memory.ReadUInt32(instance + 0x60));
		memory.WriteUInt32(instance + 0x9C, repeat > 1 ? 0 : unchecked((uint)repeat));
		int seconds = unchecked((int)memory.ReadUInt32(instance + 0x64));
		int count = seconds > 0 ? seconds : 0;
		memory.WriteUInt32(instance + 0xA0, unchecked((uint)count));
		int triple = unchecked(count + count + count);
		int adjusted = triple >> 1;
		adjusted = unchecked((int)((uint)adjusted >> 30));
		adjusted = unchecked(adjusted + triple) >> 2;
		memory.WriteUInt32(instance + 0xA4, unchecked((uint)adjusted));
		uint flag = memory.ReadUInt16(instance + 0x84);
		if (flag >= 0x100)
		{
			memory.WriteByte(instance + 0xB0, 0);
			memory.WriteUInt16(instance + 0xA8, 0xFFFF);
		}
		else
		{
			memory.WriteUInt16(instance + 0xA8, (ushort)flag);
			memory.WriteByte(instance + 0xB0, (byte)host.GetSwitchFlag(flag));
		}
		for (uint k = 0; k < 3; k++)
		{
			uint high = memory.ReadUInt32(instance + 0x84 + 4 * k) >> 16;
			memory.WriteUInt16(instance + 0xAA + 2 * k, high >= 0x100 ? (ushort)0xFFFF : (ushort)high);
		}
		memory.WriteUInt32(instance + 0xB4, memory.ReadUInt32(AreaGlobal));
		return instance;
	}

	/// <summary>
	/// The 0x006395E4 flag record handler (cdecl, one argument): a record with byte +8 equal to 1 sets its flag in its area; any other record
	/// clears the flag, except that in the current area it clears it only when it is set and a waiting switch object of the same flag and area
	/// (not yet counting) is on the parent task's object list.
	/// </summary>
	/// <param name="record">The record: area word +4, flag word +6, mode byte +8.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006395E4)]
	public static void ApplyFlagRecord(uint record, INativeMemory memory, ISymbolChatSwitchHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint flag = memory.ReadUInt16(record + 6);
		int area = (short)memory.ReadUInt16(record + 4);
		if (memory.ReadByte(record + 8) == 1)
		{
			host.SetAreaSwitchFlag(flag, area);
			return;
		}
		if (area != unchecked((int)memory.ReadUInt32(AreaGlobal)))
		{
			host.ClearAreaSwitchFlag(flag, area);
			return;
		}
		if ((host.GetAreaSwitchFlag(flag, area) & 0xFF) != 1)
			return;
		uint node = memory.ReadUInt32(memory.ReadUInt32(ParentTaskGlobal) + 0x18);
		if (node == 0)
			return;
		uint type = memory.ReadUInt32(TypeName);
		for (; node != 0; node = memory.ReadUInt32(node + 0x10))
		{
			if (type != memory.ReadUInt32(node + 4) || memory.ReadUInt16(node + 0xA8) != flag
				|| unchecked((uint)area) != memory.ReadUInt32(node + 0xB4) || memory.ReadUInt32(node + 0x90) != 0)
				continue;
			host.ClearAreaSwitchFlag(flag, area);
			return;
		}
	}

	/// <summary>
	/// The 0x006396B0 update (vtable slot 1). Waiting (+0x90 is 0) it follows the flag in +0xA8 into the state byte at +0xB0 and starts
	/// counting (+0x90 becomes 1) when the flag turns on; counting it advances the counter at +0x94, plays the sound every 30 frames (or
	/// once the counter passes its limit) and, when the counter reaches +0xA0, sends the switch flag subcommand and goes back to waiting.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006396B0)]
	public static void Update(uint instance, INativeMemory memory, ISymbolChatSwitchHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint state = memory.ReadUInt32(instance + 0x90);
		if (state == 0)
		{
			uint current = host.GetSwitchFlag(memory.ReadUInt16(instance + 0xA8)) & 0xFF;
			if (memory.ReadByte(instance + 0xB0) == current)
				return;
			if (current == 1)
			{
				uint mode = memory.ReadUInt32(instance + 0x98);
				memory.WriteUInt32(instance + 0x90, 1);
				memory.WriteUInt32(instance + 0x94, 0);
				memory.WriteByte(instance + 0xB0, mode != 0 ? (byte)1 : (byte)0);
			}
			else
				memory.WriteByte(instance + 0xB0, (byte)current);
			return;
		}
		if (state != 1)
			return;
		if (memory.ReadUInt32(instance + 0x9C) == 1)
		{
			int counter = unchecked((int)memory.ReadUInt32(instance + 0x94));
			if (counter >= unchecked((int)memory.ReadUInt32(instance + 0xA4)))
				host.PlayObjectSound(CountSound, instance);
			else if (counter % 30 == 0)
				host.PlaySound(CountSound);
		}
		uint ticks = memory.ReadUInt32(instance + 0x94);
		memory.WriteUInt32(instance + 0x94, unchecked(ticks + 1));
		if (ticks != memory.ReadUInt32(instance + 0xA0))
			return;
		Span<byte> record = stackalloc byte[12];
		if (memory.ReadUInt32(instance + 0x98) == 0)
		{
			uint flag = memory.ReadUInt16(instance + 0xA8);
			if (flag < 0x100)
			{
				record[0] = 0x93;
				record[1] = 3;
				BitConverter.TryWriteBytes(record[4..], memory.ReadUInt16(instance + 0xB4));
				BitConverter.TryWriteBytes(record[6..], (ushort)flag);
				record[8] = 0;
				host.SendSubcommand(record);
				host.ClearAreaSwitchFlag(memory.ReadUInt16(instance + 0xA8), (short)memory.ReadUInt16(instance + 0xB4));
			}
		}
		else
		{
			for (uint k = 0; k < 3; k++)
			{
				ushort flag = memory.ReadUInt16(instance + 0xAA + 2 * k);
				if (flag >= 0x100)
					continue;
				record.Clear();
				record[0] = 0x93;
				record[1] = 3;
				BitConverter.TryWriteBytes(record[4..], memory.ReadUInt16(instance + 0xB4));
				BitConverter.TryWriteBytes(record[6..], flag);
				record[8] = 1;
				host.SendSubcommand(record);
			}
		}
		memory.WriteUInt32(instance + 0x90, 0);
	}

	/// <summary>The 0x00639898 debug draw (vtable slot 2): when the debug overlays are on, shows a range marker of 10 at the position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639898)]
	public static void DrawDebugRange(uint instance, ISymbolChatSwitchHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsDebugEnabled() != 1)
			return;
		host.ShowRange(instance + 0x38, F(0x41200000), [F(0x3E99999A), F(0x3F19999A), F(0x3E99999A), 0f]);
	}
}

/// <summary>The native callees of the symbol chat collision zone objects (<see cref="SymbolChatCollisionObject"/>).</summary>
public interface ISymbolChatCollisionHost : INativeObjectHost
{
	/// <summary>0x00770748: the field object base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x00770660: the field object base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldBase(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The collider count.</param>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object's address.</param>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x00771160: initializes the object's collision state from a record (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="state">The nine-dword record.</param>
	void InitializeCollisionState(uint instance, uint state);

	/// <summary>0x007B4D18: looks up the field entity with the given id (cdecl); zero when there is none.</summary>
	/// <param name="id">The entity id.</param>
	/// <returns>The entity.</returns>
	uint LookupEntity(uint id);

	/// <summary>0x007A9180: the squared horizontal distance between two positions (cdecl, two arguments; the result is returned in st0).</summary>
	/// <param name="first">The first position.</param>
	/// <param name="second">The second position.</param>
	/// <returns>The squared distance.</returns>
	float DistanceSquaredXZ(uint first, uint second);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> of the current area (cdecl; the low byte of the result is used).</summary>
	/// <param name="flag">The flag id.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x00718554: starts a symbol chat from a table entry (cdecl, four arguments).</summary>
	/// <param name="entityId">The id of the object that owns the zone.</param>
	/// <param name="entry">The table entry.</param>
	/// <param name="count">The repeat count, always 10.</param>
	/// <param name="slot">The player slot.</param>
	void StartSymbolChat(uint entityId, uint entry, int count, uint slot);

	/// <summary>0x0082DC9C: the signed square root (stdcall, one argument; the result is returned in st0).</summary>
	/// <param name="value">The value.</param>
	/// <returns>The square root.</returns>
	float SquareRoot(float value);

	/// <summary>0x004F7C84: 1 when the debug overlays are enabled (cdecl).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	int IsDebugEnabled();

	/// <summary>0x0061CDB0 (cdecl, three arguments; an empty function in the shipped binary): draws a debug range marker.</summary>
	/// <param name="position">The marker position.</param>
	/// <param name="radius">The marker radius.</param>
	/// <param name="color">The marker color.</param>
	void ShowRange(uint position, float radius, ReadOnlySpan<float> color);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The block.</returns>
	uint New(int size);

	/// <summary>0x005B9554: resolves a resource name to its data (cdecl, one argument).</summary>
	/// <param name="name">The resource name.</param>
	/// <returns>The data.</returns>
	uint ResolveResource(uint name);

	/// <summary>0x00788154: decompresses a PRS stream into a buffer (cdecl, two arguments).</summary>
	/// <param name="source">The compressed data.</param>
	/// <param name="destination">The buffer.</param>
	void DecompressPrs(uint source, uint destination);

	/// <summary>0x0082E960: releases resource data (cdecl, one argument).</summary>
	/// <param name="data">The data.</param>
	void ReleaseResource(uint data);

	/// <summary>0x00857E98: frees a heap block (cdecl).</summary>
	/// <param name="block">The block.</param>
	void FreeMemory(uint block);
}

/// <summary>
/// The symbol chat collision zone field object, vtable <c>0x00B2D0C0</c> (size 0x38C): while a player stands inside its radius it starts the
/// symbol chat entries that the object's three entry slots select (from <c>symbolchatcolli.prs</c> or the spawn record).
/// </summary>
public static class SymbolChatCollisionObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2D0C0;

	/// <summary>The object size.</summary>
	public const int InstanceSize = 0x38C;

	/// <summary>The global holding the type name the factory stores at +4.</summary>
	public const uint TypeName = 0x009C6774;

	/// <summary>The collider template table the factory registers.</summary>
	public const uint ColliderTemplate = 0x009C6778;

	/// <summary>The global holding the parent task.</summary>
	public const uint ParentTaskGlobal = 0x00ACA350;

	/// <summary>The global holding the resource name loaded by <see cref="LoadTable"/>.</summary>
	public const uint ResourceNameGlobal = 0x009C6770;

	/// <summary>The global holding the decompressed table (24 entries of 0x68 bytes after a 0x2C byte header).</summary>
	public const uint TableGlobal = 0x00A8F184;

	/// <summary>The first of the three globals that override the table entry of the three slots.</summary>
	public const uint OverrideGlobals = 0x00A8F178;

	/// <summary>The vtable slot the factory hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The 0x006398E8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006398E8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);
	}

	/// <summary>The 0x0063990C destructor: stores <see cref="Vtable"/>, unregisters the entity (0x007B4E84), releases the colliders (0x007B9C8C) and runs the field object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063990C)]
	public static void Destroy(uint instance, INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyFieldBase(instance);
	}

	/// <summary>
	/// The 0x0063998C factory (cdecl, one argument): allocates the object and constructs it in place under the parent task global (vtable,
	/// type name, spawn record through slot 5, one collider, entity registration), derives the squared radius (+0x33C) and the motion
	/// state, and resolves the three table entries and flag words from the spawn words at +0x84, +0x88 and +0x8C. Returns the object, or zero.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or zero when the allocation failed.</returns>
	[Original(0x0063998C)]
	public static uint Create(uint spawn, INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(InstanceSize);
		if (instance == 0)
			return 0;
		host.ConstructFieldBase(instance, memory.ReadUInt32(ParentTaskGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		host.InitializeColliders(instance, ColliderTemplate, 1);
		host.RegisterEntity(instance);
		float radius = ReadSingle(memory, instance + 0x68);
		WriteSingle(memory, instance + 0x33C, (float)((double)radius * radius));
		for (uint k = 0; k < 9; k++)
			memory.WriteUInt32(instance + 0x350 + 4 * k, 0);
		WriteSingle(memory, instance + 0x360, (float)((double)ReadSingle(memory, instance + 0x3C) / F(0x3F6B851F)));
		host.InitializeCollisionState(instance, instance + 0x350);
		for (uint k = 0; k < 3; k++)
		{
			uint word = memory.ReadUInt32(instance + 0x84 + 4 * k);
			uint high = word >> 16;
			uint low = word & 0xFFFF;
			uint entry = memory.ReadUInt32(OverrideGlobals + 4 * k);
			if (entry == 0)
				entry = low < 0x18 ? unchecked(memory.ReadUInt32(TableGlobal) + 0x2C + low * 0x68) : 0;
			memory.WriteUInt32(instance + 0x374 + 4 * k, entry);
			memory.WriteUInt16(instance + 0x380 + 2 * k, high < 0x100 ? (ushort)high : (ushort)0xFFFF);
			memory.WriteUInt16(instance + 0x386 + 2 * k, (ushort)low);
		}
		for (uint k = 0; k < 4; k++)
			memory.WriteUInt32(instance + 0x340 + 4 * k, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00639C70 update (vtable slot 1): for each of the four player slots standing on the field, compares the horizontal squared distance
	/// with the squared radius. Entering marks the slot (+0x340) and starts the symbol chat of the entry that the highest set flag of the
	/// three flag words selects (the flag at +0x384 selects nothing); leaving clears the mark.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639C70)]
	public static void Update(uint instance, INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.LookupEntity(slot);
			if (player == 0 || (short)memory.ReadUInt16(player + 0x32C) != 1)
				continue;
			float distance = host.DistanceSquaredXZ(player + 0x38, instance + 0x38);
			uint mark = instance + 0x340 + 4 * slot;
			if (distance >= ReadSingle(memory, instance + 0x33C))
			{
				if (memory.ReadUInt32(mark) != 0)
					memory.WriteUInt32(mark, 0);
				continue;
			}
			if (memory.ReadUInt32(mark) != 0)
				continue;
			memory.WriteUInt32(mark, 1);
			int choice;
			if ((host.GetSwitchFlag(memory.ReadUInt16(instance + 0x384)) & 0xFF) == 1)
				choice = 3;
			else if ((host.GetSwitchFlag(memory.ReadUInt16(instance + 0x382)) & 0xFF) == 1)
				choice = 2;
			else
				choice = (host.GetSwitchFlag(memory.ReadUInt16(instance + 0x380)) & 0xFF) == 1 ? 1 : 0;
			if (choice >= 3)
				continue;
			uint entry = memory.ReadUInt32(instance + 0x374 + 4 * (uint)choice);
			if (entry != 0)
				host.StartSymbolChat(memory.ReadUInt16(instance + 0x1C), entry, 10, slot);
		}
	}

	/// <summary>The 0x00639D78 debug draw (vtable slot 2): when the debug overlays are on, shows a range marker of the radius at the position (+0x38).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639D78)]
	public static void DrawDebugRange(uint instance, INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsDebugEnabled() != 1)
			return;
		float radius = host.SquareRoot(ReadSingle(memory, instance + 0x33C));
		host.ShowRange(instance + 0x38, radius, [F(0x3E99999A), 0f, F(0x3E99999A), F(0x3E99999A)]);
	}

	/// <summary>The 0x00639DD4 loader: allocates the 0x9C0 byte table (<see cref="TableGlobal"/>), decompresses the resource named by <see cref="ResourceNameGlobal"/> into it and clears the three override globals.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639DD4)]
	public static void LoadTable(INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(TableGlobal, host.New(0x9C0));
		uint data = host.ResolveResource(memory.ReadUInt32(ResourceNameGlobal));
		if (data != 0)
			host.DecompressPrs(data, memory.ReadUInt32(TableGlobal));
		host.ReleaseResource(data);
		memory.WriteUInt32(OverrideGlobals, 0);
		memory.WriteUInt32(OverrideGlobals + 4, 0);
		memory.WriteUInt32(OverrideGlobals + 8, 0);
	}

	/// <summary>The 0x00639974 release: frees the table in <see cref="TableGlobal"/> and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639974)]
	public static void ReleaseTable(INativeMemory memory, ISymbolChatCollisionHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.FreeMemory(memory.ReadUInt32(TableGlobal));
		memory.WriteUInt32(TableGlobal, 0);
	}
}

/// <summary>The native callees of the symbol chat model objects (<see cref="SymbolChatModelObject"/>).</summary>
public interface ISymbolChatModelHost
{
	/// <summary>0x00770748: the field object base constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructFieldBase(uint instance, uint parent);

	/// <summary>0x00770660: the field object base destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyFieldBase(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00770738: the object's current motion id (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	/// <returns>The motion id.</returns>
	uint GetMotionId(uint instance);

	/// <summary>0x004F7C84: 1 when the debug overlays are enabled (cdecl).</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	int IsDebugEnabled();

	/// <summary>0x0067E408: whether a party slot is mid-warp (cdecl).</summary>
	/// <returns>Nonzero when one is.</returns>
	uint IsPartyWarping();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The vector.</param>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix.</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0083046C: draws a model with two animation parameters (cdecl, three arguments).</summary>
	/// <param name="model">The model.</param>
	/// <param name="first">The second argument.</param>
	/// <param name="second">The third argument.</param>
	void DrawModel(uint model, uint first, uint second);

	/// <summary>0x0082E1E8: draws a still model (cdecl, one argument).</summary>
	/// <param name="model">The model.</param>
	void DrawStillModel(uint model);

	/// <summary>0x0050B510: creates a simple effect record at a position (cdecl, two arguments).</summary>
	/// <param name="position">The position vector.</param>
	/// <param name="sprite">The sprite id.</param>
	void SpawnSimpleEffect(uint position, uint sprite);

	/// <summary>0x0068D5A8: looks up the player in a slot (cdecl); zero when empty.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player.</returns>
	uint LookupPlayer(uint slot);

	/// <summary>0x007BA980: the team tag of an entity (thiscall; the low word is used).</summary>
	/// <param name="instance">The entity.</param>
	/// <returns>The tag in <c>eax</c>.</returns>
	uint GetEntityTag(uint instance);

	/// <summary>0x00685514: applies the pending state change of a player (thiscall).</summary>
	/// <param name="player">The player.</param>
	void CommitPlayerState(uint player);

	/// <summary>0x007B5038: submits an entity state record (stdcall, one argument, ret 4).</summary>
	/// <param name="record">The record bytes: state word, then the table's second word.</param>
	void SubmitEntityRecord(ReadOnlySpan<byte> record);

	/// <summary>0x008113BC: notifies the object that its message was handled (cdecl, one argument).</summary>
	/// <param name="instance">The object.</param>
	void NotifyObject(uint instance);
}

/// <summary>
/// The symbol chat model field object base, vtable <c>0x00B2D260</c> (type name at <c>0x009C67A4</c>): a drawn model whose state machine
/// (+0x32E) selects the virtual step it runs, with the motion queries and the table writes its vtable shares with its subclasses.
/// </summary>
public static class SymbolChatModelObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2D260;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C67A4;

	/// <summary>The global holding the entity state table (0xBA0 entries of two words).</summary>
	public const uint StateTableGlobal = 0x00AB02BC;

	/// <summary>The float 0.0 returned by the motion queries 0x00639E90 and 0x00639FA0.</summary>
	public const uint ZeroResultA = 0x00933CE0;

	/// <summary>The float 0.0 returned by 0x00639FA0.</summary>
	public const uint ZeroResultB = 0x00933CD8;

	/// <summary>The float 0.0 returned by 0x00639FCC.</summary>
	public const uint ZeroResultC = 0x00933CD0;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint Slot(INativeMemory memory, uint instance, uint offset) => memory.ReadUInt32(memory.ReadUInt32(instance) + offset);

	/// <summary>The 0x0063A148 destructor: stores <see cref="Vtable"/> and runs the field object base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A148)]
	public static void Destroy(uint instance, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyFieldBase(instance);
	}

	/// <summary>The 0x0063A198 constructor (thiscall, one argument, ret 4): runs the field object base constructor, stores the vtable and type name and resets the state fields. Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063A198)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		memory.WriteUInt32(instance + 0x340, 0);
		memory.WriteUInt16(instance + 0x344, 0xFFFF);
		memory.WriteUInt32(instance + 0x33C, 0);
		memory.WriteUInt32(instance + 0x348, 1);
		return instance;
	}

	/// <summary>
	/// The 0x0063A034 update (vtable slot 1): paused it only runs slot 90; otherwise, unless a party slot is mid-warp, it runs slot 86 and then
	/// the step of the state at +0x32E (0: slot 85 decides whether to enter state 1, then slot 81; 1: slot 82; 2: slot 83; 3: slot 84).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A034)]
	public static void Update(uint instance, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsDebugEnabled() == 1)
		{
			host.CallVirtual(instance, Slot(memory, instance, 0x168), []);
			return;
		}
		if (host.IsPartyWarping() != 0)
			return;
		host.CallVirtual(instance, Slot(memory, instance, 0x158), []);
		switch ((short)memory.ReadUInt16(instance + 0x32E))
		{
			case 0:
				if (host.CallVirtual(instance, Slot(memory, instance, 0x154), []) != 0)
					memory.WriteUInt16(instance + 0x32E, 1);
				host.CallVirtual(instance, Slot(memory, instance, 0x144), []);
				break;
			case 1:
				host.CallVirtual(instance, Slot(memory, instance, 0x148), []);
				break;
			case 2:
				host.CallVirtual(instance, Slot(memory, instance, 0x14C), []);
				break;
			case 3:
				host.CallVirtual(instance, Slot(memory, instance, 0x150), []);
				break;
		}
	}

	/// <summary>
	/// The 0x0063A0C8 draw (vtable slot 2): unless a party slot is mid-warp, stores the draw check (slot 9 with 400.0 and 20.0) in +0x348 and,
	/// when it is 1, draws the model (+0x34) with its textures (+0x24) at the position (+0x38) turned by the angle (+0x60).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A0C8)]
	public static void Draw(uint instance, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsPartyWarping() != 0)
			return;
		uint visible = host.CallVirtual(instance, Slot(memory, instance, 0x24), [0x43C80000, 0x41A00000]);
		memory.WriteUInt32(instance + 0x348, visible);
		if (visible != 1)
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		if (host.IsDebugEnabled() == 1)
			host.DrawStillModel(memory.ReadUInt32(instance + 0x34));
		else
			host.DrawModel(memory.ReadUInt32(instance + 0x34), memory.ReadUInt32(instance + 0xF8), memory.ReadUInt32(instance + 0xC0));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00639E50 message handler (vtable slot 4, thiscall, two arguments, ret 8): for a message of type 4 it runs slot 87 when
	/// <paramref name="flag"/> is 1, notifies the object (0x008113BC) and sets bit 0 of the word at +8.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="message">The message; its word +0 is the type.</param>
	/// <param name="flag">The second argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00639E50)]
	public static void HandleMessage(uint instance, uint message, uint flag, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((short)memory.ReadUInt16(message) != 4)
			return;
		if (flag == 1)
			host.CallVirtual(instance, Slot(memory, instance, 0x15C), []);
		host.NotifyObject(instance);
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>
	/// The 0x00639E90 state write (vtable slot 23, thiscall, two arguments, ret 8; returns 0.0 in st0): for an object with an id of 0x4000 or more and
	/// a table entry (+0x80) it marks the entry's table word as state 4 (+0x32E too), submits the record, and for the player slot in
	/// <paramref name="record"/> (+0x1C) whose flag bit 0 (+0x33C) is set commits its pending state.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The first argument: a record whose word +0x1C is a player slot.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float in st0.</returns>
	[Original(0x00639E90)]
	public static float MarkEntityState(uint instance, uint record, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float zero = ReadSingle(memory, ZeroResultA);
		if (memory.ReadUInt16(instance + 0x1C) < 0x4000)
			return zero;
		uint entry = memory.ReadUInt32(instance + 0x80);
		if (entry == 0)
			return zero;
		int index = (short)memory.ReadUInt16(entry + 4);
		if (index < 0 || index > 0xB9F)
			return zero;
		uint table = memory.ReadUInt32(StateTableGlobal);
		ushort second = memory.ReadUInt16(table + (uint)index * 4 + 2);
		memory.WriteUInt16(instance + 0x32E, 4);
		index = (short)memory.ReadUInt16(entry + 4);
		if (index >= 0 && index <= 0xB9F)
		{
			table = memory.ReadUInt32(StateTableGlobal);
			memory.WriteUInt16(table + (uint)index * 4, 4);
			memory.WriteUInt16(table + (uint)index * 4 + 2, second);
		}
		Span<byte> local = stackalloc byte[4];
		BitConverter.TryWriteBytes(local, (ushort)4);
		BitConverter.TryWriteBytes(local[2..], second);
		host.SubmitEntityRecord(local);
		if (record == 0)
			return zero;
		uint slot = memory.ReadUInt16(record + 0x1C);
		if (slot >= 0x1000)
			return zero;
		uint player = host.LookupPlayer(slot);
		if (player == 0 || (short)memory.ReadUInt16(player + 0x32C) != 1 || (memory.ReadUInt32(player + 0x33C) & 1) == 0)
			return zero;
		host.CommitPlayerState(player);
		return zero;
	}

	/// <summary>The 0x00639FA0 motion request (vtable slot 25, ret 8; returns 0.0 in st0): when the current motion differs from <paramref name="motion"/> it runs slot 23 with 0 and 1.0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="motion">The wanted motion id.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float in st0.</returns>
	[Original(0x00639FA0)]
	public static float RequestMotion(uint instance, uint motion, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetMotionId(instance) != motion)
			host.CallVirtual(instance, Slot(memory, instance, 0x5C), [0, 0x3F800000]);
		return ReadSingle(memory, ZeroResultB);
	}

	/// <summary>The 0x00639FCC motion request (vtable slot 24, ret 0x18; returns 0.0 in st0): like <see cref="RequestMotion"/> with five arguments of which only the first is used.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="motion">The wanted motion id.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float in st0.</returns>
	[Original(0x00639FCC)]
	public static float RequestMotionWithParameters(uint instance, uint motion, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.GetMotionId(instance) != motion)
			host.CallVirtual(instance, Slot(memory, instance, 0x5C), [0, 0x3F800000]);
		return ReadSingle(memory, ZeroResultC);
	}

	/// <summary>The 0x00639FF8 motion test (vtable slot 21, ret 0x10): whether the current motion differs from <paramref name="motion"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="motion">The motion id.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when it differs, otherwise 0.</returns>
	[Original(0x00639FF8)]
	public static uint IsNotMotionWithThreeParameters(uint instance, uint motion, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.GetMotionId(instance) != motion ? 1u : 0u;
	}

	/// <summary>The 0x0063A00C motion test (vtable slot 20, ret 8): whether the current motion differs from <paramref name="motion"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="motion">The motion id.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when it differs, otherwise 0.</returns>
	[Original(0x0063A00C)]
	public static uint IsNotMotionWithOneParameter(uint instance, uint motion, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.GetMotionId(instance) != motion ? 1u : 0u;
	}

	/// <summary>The 0x0063A020 motion test (vtable slots 27 and 28, ret 0xC): whether the current motion differs from <paramref name="motion"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="motion">The motion id.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when it differs, otherwise 0.</returns>
	[Original(0x0063A020)]
	public static uint IsNotMotionWithTwoParameters(uint instance, uint motion, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.GetMotionId(instance) != motion ? 1u : 0u;
	}

	/// <summary>The 0x0063A1E8 effect burst (vtable slot 87): creates the simple effects 0x45 and 0x46 at the vector at +0x300.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063A1E8)]
	public static void SpawnEffects(uint instance, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.SpawnSimpleEffect(instance + 0x300, 0x45);
		host.SpawnSimpleEffect(instance + 0x300, 0x46);
	}

	/// <summary>The 0x0063A208 flagged player test (vtable slot 85): whether a player in slots 0 to 3 has the same team tag as the object and bit 16 of its flags (+0x33C) set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when there is one, otherwise 0.</returns>
	[Original(0x0063A208)]
	public static uint HasFlaggedTeammate(uint instance, INativeMemory memory, ISymbolChatModelHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.LookupPlayer(slot);
			if (player == 0)
				continue;
			short playerTag = unchecked((short)host.GetEntityTag(player));
			short ownTag = unchecked((short)host.GetEntityTag(instance));
			if (playerTag == ownTag && (memory.ReadUInt32(player + 0x33C) & 0x10000) != 0)
				return 1;
		}
		return 0;
	}
}
