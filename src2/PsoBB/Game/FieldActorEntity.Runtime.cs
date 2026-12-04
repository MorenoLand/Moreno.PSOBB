using System;
using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the field actor entity runtime and setup steps at <c>0x00695254..0x006960E4</c>.</summary>
public interface IFieldActorRuntimeHost : INativeObjectHost
{
	/// <summary>0x007806DC: traces the ground under a point against a collision set and mask; returns the hit record, or zero (cdecl, three arguments, the first points at a 12-byte point the caller built on its stack).</summary>
	uint FindGroundHit(ReadOnlySpan<byte> point, uint collision, uint mask);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st(0) (angle in <c>ecx</c>).</summary>
	double AngleSine(uint angle);

	/// <summary>0x0082DDD8: the cosine of a fixed-point angle, returned in st(0) (angle in <c>ecx</c>).</summary>
	double AngleCosine(uint angle);

	/// <summary>0x00694F0C: refreshes the entity's motion state (thiscall).</summary>
	void RefreshMotionState(uint instance);

	/// <summary>0x007A406C: clears the counters of the extension object at +0x45C (thiscall).</summary>
	void ResetExtension(uint extension);

	/// <summary>0x00807ED0: returns the entry of a constant table selected by the global at 0x00AAFC9C (cdecl).</summary>
	uint ReadModeTableEntry();

	/// <summary>0x006ACC5C: returns the class stat row of an entity (cdecl, one argument).</summary>
	uint GetClassStatRow(uint instance);

	/// <summary>0x006ACC80: returns the class growth row of an entity (cdecl, one argument).</summary>
	uint GetClassGrowthRow(uint instance);

	/// <summary>0x0069807C: combines the entity's stats into an output block (cdecl, five arguments).</summary>
	void CombineCombatStats(uint output, uint instance, uint stats, uint statRow, uint growthRow);

	/// <summary>0x0069872C: returns 1 when the signed count byte at the slot of the count table is not positive (thiscall, one argument, ret 4).</summary>
	uint IsCountSlotEmpty(uint table, uint slot);

	/// <summary>0x00687C48: returns 1 when the status block at 0x00A94290 reports its flag (cdecl).</summary>
	uint IsStatusFlagged();

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00698748: probes the count table for a key and the class (thiscall, two arguments, ret 8).</summary>
	uint ProbeCountTable(uint table, uint key, int classId);

	/// <summary>0x0069891C: queries the count table for a key and the class (thiscall, two arguments, ret 8).</summary>
	uint QueryCountTable(uint table, uint key, int classId);

	/// <summary>0x007A9180: the squared horizontal distance between two positions, returned in st(0) (cdecl, two arguments).</summary>
	double PlanarDistanceSquared(uint from, uint to);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	uint Random();

	/// <summary>0x008003E0: broadcasts a subcommand record and dispatches it locally (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	uint DispatchSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9EA4: validates an eight-byte subcommand record (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	uint ValidateSubcommandRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5AC: the actor registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetActorById(uint id);

	/// <summary>0x0062F830: creates the attendant of an owner for a kind and variant; returns it, or zero (cdecl, three arguments).</summary>
	uint CreateAttendant(uint owner, int kind, int variant);

	/// <summary>0x00698954: subtracts an amount from the count byte at a slot of the count table, clamping at zero (thiscall, two arguments, ret 8).</summary>
	uint SpendCount(uint table, uint amount, int slot);

	/// <summary>0x007191D0: notifies the party display of an actor id (cdecl, one argument).</summary>
	uint NotifyPartyMember(uint id);

	/// <summary>0x006950B8: allocates the per-player slot buffers at 0x00A9424C and 0x00A94250 (cdecl).</summary>
	void AllocateSlotBuffers();

	/// <summary>0x006A7AF4: allocates the 0x12E0-byte name buffer at 0x00A9478C (cdecl).</summary>
	void AllocateNameBuffer();

	/// <summary>0x006A796C: creates the shared name archive at 0x00A94790 (cdecl).</summary>
	void CreateNameArchive();

	/// <summary>0x006A7ABC: reads the name archive into the name buffer (cdecl).</summary>
	void ReadNameArchive();

	/// <summary>0x006A7A84: registers the name buffer data (cdecl).</summary>
	void RegisterNameData();

	/// <summary>0x006A7A18: releases the shared name archive (cdecl).</summary>
	void ReleaseNameArchive();

	/// <summary>0x007A41D0: creates the shared object at 0x00AAB33C (cdecl).</summary>
	void CreateSharedObject();

	/// <summary>0x006970E8: loads the texture holder into 0x00A942F8 (cdecl).</summary>
	void LoadTextureHolder();

	/// <summary>0x006AA0CC: clears the eight dwords at 0x00A94800 (cdecl); its eax is returned.</summary>
	uint ClearPartyRecords();

	/// <summary>0x0068BE84: the shortcut lock of the current mode (cdecl).</summary>
	uint IsShortcutLocked();

	/// <summary>0x00692804: sets the flag 0x2000000 in +0x30 and sends the change (thiscall).</summary>
	void RaiseSendFlag(uint instance);

	/// <summary>0x00793228: maps the system mode to 5, 1 or 0 (cdecl); only the low byte is used.</summary>
	uint GetConnectionMode();

	/// <summary>0x00691A98: sets the flag 0x1000000 in +0x33C (thiscall).</summary>
	void MarkConfigured(uint instance);

	/// <summary>0x0068600C: creates the entity's subsystem blocks (thiscall).</summary>
	void CreateSubsystem(uint instance);

	/// <summary>0x00687D30: applies an actor state (thiscall, one argument, ret 4).</summary>
	void ApplyActorState(uint instance, uint state);

	/// <summary>0x005E3AAC: increments and returns the item counter of an id (cdecl, one argument).</summary>
	uint NextItemCounter(uint id);

	/// <summary>0x005C3A80: creates the item object of an item record; returns it, or zero (cdecl, one argument).</summary>
	uint CreateItem(uint record);

	/// <summary>0x00687904: checks whether the entity can hold an item (thiscall, one argument, ret 4).</summary>
	uint CanHoldItem(uint instance, uint item);

	/// <summary>0x0069792C: the item in an equipment slot of the table at +0xDF8, zero above slot 12 (thiscall, one argument, ret 4).</summary>
	uint GetEquippedItem(uint table, int slot);

	/// <summary>0x00807D60: returns 0 when the global at 0x00AAFC9C is one of the listed lobby modes, otherwise 1 (cdecl).</summary>
	uint IsOutsideLobby();

	/// <summary>0x00688C58: stores the current time stamp at +0x3EC (thiscall).</summary>
	void StampTime(uint instance);

	/// <summary>0x00688C68: copies the global at 0x00AAFCA0 to +0x3F0 (thiscall); its eax is returned.</summary>
	uint StampFrame(uint instance);

	/// <summary>0x006893F0: returns the appearance block at +0x5AC for 1, otherwise the one at +0x538 (thiscall, one argument, ret 4).</summary>
	uint GetAppearanceBlock(uint instance, uint which);

	/// <summary>0x006DC358: the system mode (cdecl).</summary>
	uint GetSystemMode();

	/// <summary>0x007A37DC: constructs the 0x10BC-byte extension object for an entity and its id (thiscall, two arguments, ret 8).</summary>
	void ConstructExtension(uint extension, uint instance, uint id);

	/// <summary>0x007B9CCC: binds the hit record to the object (thiscall, one argument, ret 4).</summary>
	uint BindHitRecord(uint instance, uint record);

	/// <summary>0x006875A0: sets the motion kind of the motion object by the class byte (thiscall).</summary>
	void SetClassMotion(uint instance);

	/// <summary>0x00695188: hands the id to the motion object at +0x38C through vtable slot 0xC (thiscall, one argument, ret 4).</summary>
	void SetMotionOwner(uint instance, uint id);

	/// <summary>0x00687610: applies the motion object's current pose (thiscall).</summary>
	void ApplyMotionPose(uint instance);

	/// <summary>0x006876B0: places the model at the entity's position (thiscall); its eax is returned.</summary>
	uint PlaceModel(uint instance);

	/// <summary>0x006A3A30: copies the id word of an entity to the member (thiscall, one argument, ret 4).</summary>
	void CopyOwnerId(uint member, uint instance);

	/// <summary>0x006AD264: loads the class technique table into the technique block (thiscall, one argument, ret 4).</summary>
	void LoadClassTechniques(uint block, int classId);

	/// <summary>0x006ACE3C: fills the technique block's level caps (thiscall, one argument, ret 4).</summary>
	void FillTechniqueCaps(uint block, uint count);

	/// <summary>0x006AD0E4: computes a class technique value (cdecl, three arguments).</summary>
	void ComputeClassTechnique(int classId, uint technique, uint level);

	/// <summary>0x00699FD8: sets a technique level of the entity (thiscall, two arguments, ret 8).</summary>
	uint SetTechniqueLevel(uint instance, uint level, uint technique);
}

/// <summary>The field actor entity runtime and setup steps at <c>0x00695254..0x006960E4</c>.</summary>
public static partial class FieldActorEntity
{
	/// <summary>The global pointing at the manager whose +0x18 heads the list of player nodes.</summary>
	public const uint RuntimeNodeManagerGlobal = 0x00ACA348;

	/// <summary>The global holding the type key a player node carries at +4.</summary>
	public const uint RuntimeNodeKeyGlobal = 0x009C8840;

	/// <summary>The setup flags global; bit 0 skips the item counters.</summary>
	public const uint RuntimeSetupFlagsGlobal = 0x00A94248;

	/// <summary>The global holding the base address the per-id 0x1000-byte buffer is added to.</summary>
	public const uint RuntimeSlotBufferGlobal = 0x00A94250;

	/// <summary>The mode global that blocks the send flag when it is 1.</summary>
	public const uint RuntimeShortcutModeGlobal = 0x00A95624;

	private const float RuntimeNearbyDistanceSquared = 2500.0f;
	private const float RuntimeRandomDivisor = 32768.0f;
	private const float RuntimeRandomScale = 0.99f;

	private static uint RuntimeVirtual(uint instance, uint slot, INativeMemory memory) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	private static float RuntimeFloat(uint address, INativeMemory memory) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>
	/// 0x00695254: steps the 16-entry position history at +0x788 back (wrapping below zero to 15), traces the ground under that position with the
	/// height of +0x3C and moves the entity to the hit; returns the new +0x40 dword, or 0 without a hit.
	/// The cursor is not range checked from above, so a large cursor reads past the history through memory.
	/// </summary>
	[Original(0x00695254)]
	public static uint RestoreHistoryPosition(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		int cursor = unchecked((int)memory.ReadUInt32(instance + 0x784) - 1);
		if (cursor < 0)
		{
			memory.WriteUInt32(instance + 0x784, 0xF);
			cursor = 0xF;
		}
		else
		{
			memory.WriteUInt32(instance + 0x784, (uint)cursor);
		}

		uint entry = unchecked(instance + (uint)cursor * 8 + 0x788);
		Span<byte> point = stackalloc byte[12];
		BinaryPrimitives.WriteUInt32LittleEndian(point, memory.ReadUInt32(entry));
		BinaryPrimitives.WriteUInt32LittleEndian(point[8..], memory.ReadUInt32(entry + 4));
		BinaryPrimitives.WriteUInt32LittleEndian(point[4..], memory.ReadUInt32(instance + 0x3C));
		uint hit = host.FindGroundHit(point, instance + 0x128, 0x41);
		if (hit == 0)
			return 0;
		memory.WriteUInt32(instance + 0x38, memory.ReadUInt32(memory.ReadUInt32(hit + 4)));
		memory.WriteUInt32(instance + 0x3C, memory.ReadUInt32(memory.ReadUInt32(hit + 4) + 4));
		uint height = memory.ReadUInt32(memory.ReadUInt32(hit + 4) + 8);
		memory.WriteUInt32(instance + 0x40, height);
		return height;
	}

	/// <summary>
	/// 0x006952D4: stores the sine and cosine of the angle at +0x60 at +0x410 and +0x418 (clearing +0x414), refreshes the motion state and resets the
	/// extension; when the mode table entry is set, sets +0x370 to 0x96 when +0x36C and +0x374 differ in bits 0xC and +0x374 has one, and returns their xor (else 0).
	/// </summary>
	[Original(0x006952D4)]
	public static uint RefreshDirection(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		float sine = (float)host.AngleSine(memory.ReadUInt32(instance + 0x60));
		memory.WriteUInt32(instance + 0x410, BitConverter.SingleToUInt32Bits(sine));
		memory.WriteUInt32(instance + 0x414, 0);
		float cosine = (float)host.AngleCosine(memory.ReadUInt32(instance + 0x60));
		memory.WriteUInt32(instance + 0x418, BitConverter.SingleToUInt32Bits(cosine));
		host.RefreshMotionState(instance);
		uint extension = memory.ReadUInt32(instance + 0x45C);
		if (extension != 0)
			host.ResetExtension(extension);
		if (host.ReadModeTableEntry() == 0)
			return 0;
		uint current = memory.ReadUInt32(instance + 0x374);
		uint changed = memory.ReadUInt32(instance + 0x36C) ^ current;
		if ((changed & 0xC) != 0 && (current & 0xC) != 0)
			memory.WriteUInt32(instance + 0x370, 0x96);
		return changed;
	}

	/// <summary>0x00695340 (ret 4): combines the entity's stats at +0x2B4 with its class rows into <paramref name="output"/>; returns 1.</summary>
	[Original(0x00695340)]
	public static uint BuildCombatStats(uint instance, uint output, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		uint stats = memory.ReadUInt32(instance + 0x2B4);
		uint statRow = host.GetClassStatRow(instance);
		uint growthRow = host.GetClassGrowthRow(instance);
		host.CombineCombatStats(output, instance, stats, statRow, growthRow);
		return 1;
	}

	/// <summary>0x00695374 (ret 4): returns whether the slot of the count table at +0x89C is empty.</summary>
	[Original(0x00695374)]
	public static uint IsCountSlotEmpty(uint instance, uint slot, IFieldActorRuntimeHost host) => host.IsCountSlotEmpty(instance + 0x89C, slot);

	/// <summary>0x00695388: returns 1 when the status block reports no flag and +0x964 holds bit 0x10, otherwise 0.</summary>
	[Original(0x00695388)]
	public static uint IsFlag10SetWithoutStatus(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		if (host.IsStatusFlagged() != 0)
			return 0;
		return (memory.ReadUInt32(instance + 0x964) & 0x10) != 0 ? 1u : 0u;
	}

	/// <summary>0x006953F0: probes the count table at +0x89C with the key from vtable slot 0x38 and the class byte (+0x961); returns 1 when it reports a hit, otherwise 0.</summary>
	[Original(0x006953F0)]
	public static uint ProbeCountTable(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		uint key = host.CallVirtual(instance, RuntimeVirtual(instance, 0x38, memory), []);
		int classId = unchecked((sbyte)memory.ReadByte(instance + 0x961));
		return host.ProbeCountTable(instance + 0x89C, key, classId) != 0 ? 1u : 0u;
	}

	/// <summary>0x00695420: queries the count table at +0x89C with the key from vtable slot 0x38 and the class byte (+0x961) and returns its answer.</summary>
	[Original(0x00695420)]
	public static uint QueryCountTable(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		uint key = host.CallVirtual(instance, RuntimeVirtual(instance, 0x38, memory), []);
		int classId = unchecked((sbyte)memory.ReadByte(instance + 0x961));
		return host.QueryCountTable(instance + 0x89C, key, classId);
	}

	/// <summary>
	/// 0x00695444: collects up to five player nodes of the manager list with no other registered actor within 50 units, picks one by <c>rand</c>
	/// and, unless the entity's kind word is 2, sends subcommand 0x24 with the picked node's (or its own) +0x60 and position; returns the
	/// dispatch result, or the +0x40 dword on the kind 2 path. <c>rand</c> answers 0..0x7FFF, so the pick stays below the count.
	/// </summary>
	[Original(0x00695444)]
	public static uint SendRandomNearbyPosition(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		Span<ushort> ranks = stackalloc ushort[13];
		Span<uint> nodes = stackalloc uint[13];
		ranks.Fill(0xFFFF);
		nodes.Clear();
		int count = 0;
		for (uint node = memory.ReadUInt32(memory.ReadUInt32(RuntimeNodeManagerGlobal) + 0x18); node != 0; node = memory.ReadUInt32(node + 0x10))
		{
			if (memory.ReadUInt32(node + 4) != memory.ReadUInt32(RuntimeNodeKeyGlobal) || memory.ReadUInt32(node + 0x84) != 0)
				continue;
			bool crowded = false;
			for (uint index = 0; index < 12; index++)
			{
				if (index == memory.ReadUInt16(instance + 0x1C))
					continue;
				uint actor = index == 0xFFFF || index >= 12 ? 0 : memory.ReadUInt32(ActorTable + index * 4);
				if (actor == 0)
					continue;
				if (!(host.PlanarDistanceSquared(node + 0x38, actor + 0x38) >= RuntimeNearbyDistanceSquared))
				{
					crowded = true;
					break;
				}
			}

			if (!crowded)
			{
				ranks[count] = unchecked((ushort)FloatingPointMath.TruncateToInt64(RuntimeFloat(node + 0x68, memory)));
				nodes[count] = node;
				count++;
			}

			if (count > 4)
				break;
		}

		double scale = (double)unchecked((int)host.Random()) / RuntimeRandomDivisor * RuntimeRandomScale * count;
		uint picked = nodes[FloatingPointMath.TruncateToInt32(scale)];
		uint source = picked != 0 && count != 0 ? picked : instance;
		uint motion = memory.ReadUInt32(source + 0x60);
		uint x = memory.ReadUInt32(source + 0x38);
		uint y = memory.ReadUInt32(source + 0x3C);
		uint z = memory.ReadUInt32(source + 0x40);
		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return z;
		Span<byte> record = stackalloc byte[20];
		record[0] = 0x24;
		record[1] = 5;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + 0x1C));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], motion);
		BinaryPrimitives.WriteUInt32LittleEndian(record[8..], x);
		BinaryPrimitives.WriteUInt32LittleEndian(record[12..], y);
		BinaryPrimitives.WriteUInt32LittleEndian(record[16..], z);
		return host.DispatchSubcommand(record);
	}

	/// <summary>
	/// 0x00695650 (ret 4): finds the player node of the manager list whose truncated +0x68 rank equals <paramref name="rank"/> and, unless the entity's
	/// kind word is 2, sends subcommand 0x3F with the entity's id and the node's +0x60 and position. Its eax is left over (it can be the x87 control word) and the caller drops it.
	/// </summary>
	[Original(0x00695650)]
	public static void SendRankedNodePosition(uint instance, uint rank, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		uint node = memory.ReadUInt32(memory.ReadUInt32(RuntimeNodeManagerGlobal) + 0x18);
		if (node == 0)
			return;
		int wanted = (ushort)rank;
		uint key = memory.ReadUInt32(RuntimeNodeKeyGlobal);
		while (key != memory.ReadUInt32(node + 4) || memory.ReadUInt32(node + 0x84) != 0
			|| wanted != FloatingPointMath.TruncateToInt32(RuntimeFloat(node + 0x68, memory)))
		{
			node = memory.ReadUInt32(node + 0x10);
			if (node == 0)
				return;
		}

		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return;
		Span<byte> record = stackalloc byte[24];
		record[0] = 0x3F;
		record[1] = 6;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + 0x1C));
		BinaryPrimitives.WriteUInt16LittleEndian(record[4..], 0);
		BinaryPrimitives.WriteUInt16LittleEndian(record[6..], unchecked((ushort)memory.ReadUInt32(node + 0x60)));
		BinaryPrimitives.WriteUInt16LittleEndian(record[8..], 0xFFFF);
		BinaryPrimitives.WriteUInt16LittleEndian(record[10..], 0xFFFF);
		BinaryPrimitives.WriteUInt32LittleEndian(record[12..], memory.ReadUInt32(node + 0x38));
		BinaryPrimitives.WriteUInt32LittleEndian(record[16..], memory.ReadUInt32(node + 0x3C));
		BinaryPrimitives.WriteUInt32LittleEndian(record[20..], memory.ReadUInt32(node + 0x40));
		host.DispatchSubcommand(record);
	}

	/// <summary>
	/// 0x00695930 (cdecl, one argument): the attendant subcommand handler. It copies the eight-byte record, validates it, creates the attendant of the
	/// actor its id names, spends one count of the kind slot and, for an actor of kind 1, notifies the party display; returns the last callee's eax, or 0.
	/// </summary>
	[Original(0x00695930)]
	public static uint HandleAttendantSubcommand(uint source, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		Span<byte> record = stackalloc byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(source));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(source + 4));
		if (host.ValidateSubcommandRecord(record) == 0)
			return 0;
		uint actor = host.GetActorById(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
		if (actor == 0)
			return 0;
		short kind = BinaryPrimitives.ReadInt16LittleEndian(record[4..]);
		if (host.CreateAttendant(actor, kind, BinaryPrimitives.ReadInt16LittleEndian(record[6..])) == 0)
			return 0;
		uint result = host.SpendCount(actor + 0x89C, 1, BinaryPrimitives.ReadInt16LittleEndian(record[4..]));
		if (unchecked((short)memory.ReadUInt16(actor + 0x32C)) != 1)
			return result;
		return host.NotifyPartyMember(memory.ReadUInt16(actor + 0x1C));
	}

	/// <summary>0x00695A80: allocates the shared buffers, sets the runtime globals (0x00A942BC to 1, the others to 0) and sets up the name archive and shared objects; returns the last callee's eax.</summary>
	[Original(0x00695A80)]
	public static uint SetUpRuntimeGlobals(INativeMemory memory, IFieldActorRuntimeHost host)
	{
		host.AllocateSlotBuffers();
		memory.WriteUInt32(0x00A942BC, 1);
		memory.WriteUInt32(0x00A942C0, 0);
		memory.WriteUInt32(0x00A942B8, 0);
		memory.WriteUInt32(0x00A94284, 0);
		host.AllocateNameBuffer();
		host.CreateNameArchive();
		host.ReadNameArchive();
		host.RegisterNameData();
		host.ReleaseNameArchive();
		host.CreateSharedObject();
		host.LoadTextureHolder();
		uint result = host.ClearPartyRecords();
		memory.WriteUInt32(RuntimeSetupFlagsGlobal, 0);
		return result;
	}

	/// <summary>0x00695AD4 (ret 4): packs the bytes at +7, +0x23, +0x3F, +0x5B of the base data into +0x454 and those at +0x77, +0x93, +0xAF, +0xCB into +0x458; returns the second.</summary>
	[Original(0x00695AD4)]
	public static uint PackBaseDataBytes(uint instance, uint baseData, INativeMemory memory)
	{
		uint first = memory.ReadByte(baseData + 7) | (uint)memory.ReadByte(baseData + 0x23) << 8 | (uint)memory.ReadByte(baseData + 0x3F) << 16
			| (uint)memory.ReadByte(baseData + 0x5B) << 24;
		memory.WriteUInt32(instance + 0x454, first);
		uint second = memory.ReadByte(baseData + 0x77) | (uint)memory.ReadByte(baseData + 0x93) << 8 | (uint)memory.ReadByte(baseData + 0xAF) << 16
			| (uint)memory.ReadByte(baseData + 0xCB) << 24;
		memory.WriteUInt32(instance + 0x458, second);
		return second;
	}

	/// <summary>
	/// 0x00695B48 (ret 4): copies +0x2BC/+0x2BE to +0x334/+0x336, raises the send flag for a kind 2 entity outside shortcut lock and mode 1, mirrors the 0x10 flag, queries the
	/// count table, stores the connection mode and the id, marks the entity configured and copies three base data bytes to +0x344..+0x346; returns the last byte.
	/// </summary>
	[Original(0x00695B48)]
	public static uint ApplyBaseDataFlags(uint instance, uint baseData, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		ushort first = memory.ReadUInt16(instance + 0x2BC);
		ushort second = memory.ReadUInt16(instance + 0x2BE);
		memory.WriteUInt16(instance + 0x334, first);
		memory.WriteUInt16(instance + 0x336, second);
		if (unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2 && host.IsShortcutLocked() == 0 && memory.ReadUInt32(RuntimeShortcutModeGlobal) != 1)
			host.RaiseSendFlag(instance);
		if ((memory.ReadUInt32(instance + 0x964) & 0x10) != 0)
			memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 0x10000);
		if (IsFlag10SetWithoutStatus(instance, memory, host) != 0)
			QueryCountTable(instance, memory, host);
		int mode = unchecked((sbyte)host.GetConnectionMode());
		memory.WriteUInt32(instance + 0x3C8, unchecked((uint)mode));
		memory.WriteUInt16(instance + 0x688, memory.ReadUInt16(instance + 0x1C));
		host.MarkConfigured(instance);
		memory.WriteByte(instance + 0x344, memory.ReadByte(baseData + 0x173));
		memory.WriteByte(instance + 0x345, memory.ReadByte(baseData + 0x18F));
		byte last = memory.ReadByte(baseData + 0x1AB);
		memory.WriteByte(instance + 0x346, last);
		return last;
	}

	/// <summary>
	/// 0x00695C10 (ret 4): creates the subsystem and, unless a kind 2 entity is shortcut locked, numbers the record's 0x1C-byte item entries (unless setup flag bit 0)
	/// and equips each created item flagged 8 whose slot is empty; then stores the slot address (id shifted left 11 plus <see cref="SlotBase"/>) at +0xEBC and returns it.
	/// A slot byte from the item's vtable slot 0x7C is not range checked, so a negative one writes before +0xDF8 through memory.
	/// </summary>
	[Original(0x00695C10)]
	public static uint ApplyBaseDataEquipment(uint instance, uint record, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		int count = memory.ReadByte(record);
		uint entries = record + 4;
		host.CreateSubsystem(instance);
		host.ApplyActorState(instance, 0);
		if (unchecked((short)memory.ReadUInt16(instance + 0x32C)) != 2 || host.IsShortcutLocked() == 0)
		{
			if ((memory.ReadUInt32(RuntimeSetupFlagsGlobal) & 1) == 0 && entries != 0)
			{
				uint id = memory.ReadUInt16(instance + 0x1C);
				uint entry = entries;
				for (int index = 0; index < count; index++, entry += 0x1C)
					memory.WriteUInt32(entry + 0x14, host.NextItemCounter(id));
			}

			if (entries != 0)
			{
				host.ApplyActorState(instance, 0);
				uint entry = entries;
				for (int index = 0; index < count; index++, entry += 0x1C)
				{
					uint item = host.CreateItem(entry + 8);
					if (item == 0 || host.CanHoldItem(instance, item) == 0 || (memory.ReadUInt32(entry + 4) & 8) == 0)
						continue;
					int slot = unchecked((sbyte)host.CallVirtual(item, RuntimeVirtual(item, 0x7C, memory), []));
					if (host.GetEquippedItem(instance + 0xDF8, slot) != 0)
						continue;
					slot = unchecked((sbyte)host.CallVirtual(item, RuntimeVirtual(item, 0x7C, memory), []));
					memory.WriteUInt32(unchecked(instance + (uint)(slot * 4) + 0xDF8), item);
					memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) | 0x20000);
					host.CallVirtual(item, RuntimeVirtual(item, 0x48, memory), []);
					memory.WriteUInt32(instance + 0x33C, memory.ReadUInt32(instance + 0x33C) & 0xFFFDFFFF);
				}

				if (host.IsOutsideLobby() == 0)
					host.ApplyActorState(instance, 0);
			}
		}

		uint address = unchecked((uint)(memory.ReadUInt16(instance + 0x1C) << 11) + memory.ReadUInt32(SlotBase));
		memory.WriteUInt32(instance + 0xEBC, address);
		return address;
	}

	/// <summary>0x00695D8C: for a kind 6 entity stores the time and frame stamps and returns the frame stamp's eax; otherwise returns the sign-extended kind word.</summary>
	[Original(0x00695D8C)]
	public static uint RefreshKind6Stamps(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		int kind = unchecked((short)memory.ReadUInt16(instance + 0x32C));
		if (kind != 6)
			return unchecked((uint)kind);
		host.StampTime(instance);
		return host.StampFrame(instance);
	}

	/// <summary>0x00695DAC (ret 4): copies the 0xE8-byte appearance block to +0x538 and marks the appearance blocks; returns the second block.</summary>
	[Original(0x00695DAC)]
	public static uint CopyBaseDataAppearance(uint instance, uint block, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		for (uint offset = 0; offset < 0xE8; offset += 4)
			memory.WriteUInt32(instance + 0x538 + offset, memory.ReadUInt32(block + offset));
		return MarkAppearanceBlocks(instance, memory, host);
	}

	/// <summary>0x00695DD8: sets bytes +4/+5 of the appearance block to 1/0, then +0x3C/+0x3D of the block fetched again; returns that block.</summary>
	[Original(0x00695DD8)]
	public static uint MarkAppearanceBlocks(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		uint first = host.GetAppearanceBlock(instance, 0);
		memory.WriteByte(first + 4, 1);
		memory.WriteByte(first + 5, 0);
		uint second = host.GetAppearanceBlock(instance, 0);
		memory.WriteByte(second + 0x3C, 1);
		memory.WriteByte(second + 0x3D, 0);
		return second;
	}

	/// <summary>
	/// 0x00695E00: in system mode 1, or for a kind 1 or 3 entity, creates the 0x10BC-byte extension at +0x45C when it is missing (storing zero when the allocation fails)
	/// and returns it; returns the entity when one exists and the sign-extended kind word for other kinds.
	/// </summary>
	[Original(0x00695E00)]
	public static uint CreateExtension(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		if (host.GetSystemMode() == 1)
		{
			if (memory.ReadUInt32(instance + 0x45C) != 0)
				return instance;
		}
		else
		{
			int kind = unchecked((short)memory.ReadUInt16(instance + 0x32C));
			if (kind != 1 && kind != 3)
				return unchecked((uint)kind);
			if (memory.ReadUInt32(instance + 0x45C) != 0)
				return instance;
		}

		uint extension = host.Allocate(0x10BC);
		if (extension != 0)
			host.ConstructExtension(extension, instance, memory.ReadUInt16(instance + 0x1C));
		memory.WriteUInt32(instance + 0x45C, extension);
		return extension;
	}

	/// <summary>
	/// 0x00695F28: fills the hit record at +0x758 (radii 5.0, the collision mask at +0x770 chosen by the kind word and +0x8FC, the position) and binds it; returns the
	/// binding's eax. Kinds other than 1, 2, 3 and 6 leave +0x770 unchanged.
	/// </summary>
	[Original(0x00695F28)]
	public static uint FillHitRecord(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		int kind = unchecked((short)memory.ReadUInt16(instance + 0x32C));
		memory.WriteUInt32(instance + 0x758, 0);
		memory.WriteUInt32(instance + 0x75C, 0);
		memory.WriteUInt32(instance + 0x760, 0);
		memory.WriteUInt32(instance + 0x764, 0x40A00000);
		memory.WriteUInt32(instance + 0x768, 0x40A00000);
		memory.WriteUInt32(instance + 0x76C, 0);
		if (kind > 0)
		{
			if (kind <= 2)
				memory.WriteUInt32(instance + 0x770, memory.ReadUInt32(instance + 0x8FC) == 0 ? 0x200Bu : 0x2003u);
			else if (kind == 3)
				memory.WriteUInt32(instance + 0x770, memory.ReadUInt32(instance + 0x8FC) == 0 ? 0x604Bu : 0x6043u);
			else if (kind == 6)
				memory.WriteUInt32(instance + 0x770, 0x16043);
		}

		memory.WriteUInt32(instance + 0x774, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x778, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x77C, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0x780, 0);
		return host.BindHitRecord(instance, instance + 0x758);
	}

	/// <summary>0x00695FFC: stores the entity's 0x1000-byte buffer (id shifted left 12 plus <see cref="RuntimeSlotBufferGlobal"/>) at +0xE0 and sets up the motion; returns the model placement's eax.</summary>
	[Original(0x00695FFC)]
	public static uint BindSlotBuffer(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		memory.WriteUInt32(instance + 0xE0, unchecked((uint)(memory.ReadUInt16(instance + 0x1C) << 12) + memory.ReadUInt32(RuntimeSlotBufferGlobal)));
		host.SetClassMotion(instance);
		host.SetMotionOwner(instance, memory.ReadUInt16(instance + 0x1C));
		host.ApplyMotionPose(instance);
		return host.PlaceModel(instance);
	}

	/// <summary>0x00696038: copies the id word to +0x70C, the member at +0x390 and +0x35A; returns the id word.</summary>
	[Original(0x00696038)]
	public static uint CopyIdToMembers(uint instance, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		memory.WriteUInt16(instance + 0x70C, memory.ReadUInt16(instance + 0x1C));
		host.CopyOwnerId(instance + 0x390, instance);
		ushort id = memory.ReadUInt16(instance + 0x1C);
		memory.WriteUInt16(instance + 0x35A, id);
		return id;
	}

	/// <summary>
	/// 0x00696060 (ret 4): copies the id word to +0x4E4, loads the class techniques into the block at +0x460 and sets each of the 19 technique levels from the
	/// base data (+0x4C8 level plus the +6 byte of the 0x1C-byte row, as a byte); returns the last level setter's eax.
	/// </summary>
	[Original(0x00696060)]
	public static uint ApplyBaseDataTechniques(uint instance, uint baseData, INativeMemory memory, IFieldActorRuntimeHost host)
	{
		int classId = unchecked((sbyte)memory.ReadByte(instance + 0x961));
		memory.WriteUInt16(instance + 0x4E4, memory.ReadUInt16(instance + 0x1C));
		host.LoadClassTechniques(instance + 0x460, classId);
		host.FillTechniqueCaps(instance + 0x460, 0x1D);
		uint result = 0;
		for (uint technique = 0; technique < 0x13; technique++)
		{
			uint level = memory.ReadByte(baseData + technique + 0x4C8);
			host.ComputeClassTechnique(unchecked((sbyte)memory.ReadByte(baseData + 0x3A1)), technique, level);
			uint value = (level + memory.ReadByte(baseData + technique * 0x1C + 6)) & 0xFF;
			result = host.SetTechniqueLevel(instance, value, technique);
		}

		return result;
	}
}
