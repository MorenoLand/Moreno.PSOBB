using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The player's attendant (vtable <c>0x00B2A5C0</c>, class id <c>0x009C605C</c>): the attendant base specialised to follow a player
/// by id (+0x2DC), pick targets in range, and strike them; it is created through <see cref="Create"/> with an owner, a kind and
/// a variant and keeps a link object (<see cref="AttendantTrackedLinkObject"/>) at +0xA4.
/// </summary>
public static class AttendantFollowerObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A5C0;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C605C;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x38C;

	/// <summary>The global holding the task list the constructor passes to the base constructor.</summary>
	public const uint TaskListGlobal = 0x00ACA350;

	/// <summary>The global holding the shared model archive (0 when not loaded).</summary>
	public const uint ArchiveGlobal = 0x00A8EF98;

	/// <summary>The global holding the display slot the links are created for.</summary>
	public const uint DisplaySlotGlobal = 0x00A9C4F4;

	/// <summary>The BML descriptor the loader constructs the archive from.</summary>
	public const uint ArchiveDescriptor = 0x009C6048;

	/// <summary>The size of the archive object.</summary>
	public const int ArchiveSize = 0x440;

	/// <summary>The collider template table passed to the collider initializer.</summary>
	public const uint ColliderTable = 0x009C6068;

	/// <summary>The global that enables the attendants when it holds 1.</summary>
	public const uint EnabledGlobal = 0x009F9860;

	/// <summary>The global holding the area the attendants exist in (compared with the player's area at +0x3F0).</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The global set to 1 when the party-limited mode starts the attendant.</summary>
	public const uint LimitedModeGlobal = 0x009C6094;

	/// <summary>The global the party-limited mode clears.</summary>
	public const uint LimitedStateGlobal = 0x00A8EF94;

	/// <summary>The global holding the mode the construction compares with 3.</summary>
	public const uint ModeGlobal = 0x00A9CD68;

	/// <summary>The address whose byte (<c>0x006A8EB0</c>) the construction reads.</summary>
	public const uint ModeFlagAddress = 0x00A94290;

	/// <summary>The global the construction compares the attendants' reach with (a float).</summary>
	public const uint ReachGlobal = 0x00A8EF90;

	/// <summary>The per-area scale table of floats.</summary>
	public const uint AreaScaleTable = 0x00A8EEC0;

	/// <summary>The global holding the area scale the entity table loops compare with (+0x3F0 of the player).</summary>
	public const uint PlayerAreaOffset = 0x3F0;

	/// <summary>The global the strike loop reads to allow the owner itself.</summary>
	public const uint OwnerStrikeGlobal = 0x00A8EF94;

	/// <summary>The global the strike loop reads to see whether the owner's party is shared.</summary>
	public const uint PartyGlobal = 0x00A942C0;

	/// <summary>The global holding the message buffer the trap message is shown in.</summary>
	public const uint MessageBuffer = 0x00AC9D80;

	/// <summary>The (wide) string that starts the message.</summary>
	public const uint MessagePrefix = 0x00932CF0;

	/// <summary>The (wide) string that ends the message.</summary>
	public const uint MessageSuffix = 0x00932CF8;

	/// <summary>The offset of the owner's player id word.</summary>
	public const uint OwnerIdOffset = 0x2DC;

	/// <summary>The offset of the word tagging the object for the command records.</summary>
	public const uint TagOffset = 0x386;

	/// <summary>The offset of the dword that remembers whether the owner was told about this attendant.</summary>
	public const uint AnnouncedOffset = 0x388;

	private const float StrengthScale = 700.0f;
	private const float PerCountScale = 0.0099999998f;
	private const float PerCountBase = 0.1f;
	private const float PerCountFactor = 2.0f;
	private const float ReachFloor = 0.0f;

	/// <summary>
	/// The <c>0x0062F1A0</c> announcement (ret 4): when the argument is set, the session check (<c>0x00687C48</c>) passes and the
	/// owner (+0x2DC) is a player with a name, builds the message prefix + name + suffix (<c>0x00816D30</c>, <c>0x00816CB8</c>)
	/// and shows it (<c>0x00718300</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when the message was shown, otherwise 0.</returns>
	[Original(0x0062F1A0)]
	public static uint Announce(uint instance, uint argument, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (argument == 0 || host.GetTeamMode() == 0)
			return 0;
		uint player = host.GetPlayer(memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
		if (player == 0)
			return 0;
		uint name = host.GetPlayerName(player);
		if (name == 0)
			return 0;
		host.BeginMessage();
		host.AppendMessageString(MessagePrefix);
		host.AppendMessageString(name);
		host.AppendMessageString(MessageSuffix);
		host.ShowMessage(MessageBuffer, 0x200);
		return 1;
	}

	/// <summary>The <c>0x0062F214</c> owner name lookup (vtable slot 10): the display name of the owner player, or 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0062F214)]
	public static uint GetOwnerName(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
		return player == 0 ? 0 : host.GetPlayerName(player);
	}

	/// <summary>
	/// The <c>0x0062F238</c> hit reaction (vtable slot 23, ret 8): in states 0 to 2 a hit from another attendant of this class goes
	/// to state 3 (<see cref="EnterActive"/>) and caps the countdown at 15, any other source ends in state 4; state 3 also ends in
	/// state 4 (<see cref="SendStateCommand"/> with 2).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="source">The first argument: the hitting entity.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The float the original leaves in <c>st(0)</c>.</returns>
	[Original(0x0062F238)]
	public static float ReactToHit(uint instance, uint source, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int state = AttendantMemory.ReadShort(memory, unchecked(instance + AttendantBaseObject.StateOffset));
		if (state < 0)
			return AttendantBaseObject.ZeroResult;
		if (state <= 2)
		{
			if (source != 0 && memory.ReadUInt32(unchecked(source + 4)) == memory.ReadUInt32(TypeGlobal))
			{
				EnterActive(instance, memory, host);
				if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x88))) > 0xF)
					memory.WriteUInt32(unchecked(instance + 0x88), 0xF);
				return AttendantBaseObject.ZeroResult;
			}
		}
		else if (state != 3)
			return AttendantBaseObject.ZeroResult;
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.StateOffset), 4);
		SendStateCommand(instance, 2, memory, host);
		return AttendantBaseObject.ZeroResult;
	}

	/// <summary>The <c>0x0062F2A4</c> candidate check (vtable slot 21, ret 0x10): 1 unless the candidate is the current target.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="candidate">The first argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0062F2A4)]
	public static int IsNotTargetWide(uint instance, uint candidate, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.GetTarget(instance) != candidate ? 1 : 0;
	}

	/// <summary>The <c>0x0062F2BC</c> candidate check (vtable slot 20, ret 8): 1 unless the candidate is the current target.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="candidate">The first argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x0062F2BC)]
	public static int IsNotTarget(uint instance, uint candidate, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.GetTarget(instance) != candidate ? 1 : 0;
	}

	/// <summary>
	/// The <c>0x0062F2D4</c> command (cdecl, one argument): finds the attendant whose tag word (+0x386) equals the word at +4 of the
	/// command record and acts by the record's word +6: 0 runs slot 0x160 for states 0 and 1, 1 enters state 3 for states 0 to 2,
	/// 2 sets state 4 for states 0 to 3.
	/// </summary>
	/// <param name="command">The command record address (0 does nothing).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062F2D4)]
	public static void ApplyCommand(uint command, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (command == 0)
			return;
		uint index = unchecked(memory.ReadUInt32(AttendantBaseObject.EntityCountGlobal) + memory.ReadUInt32(AttendantBaseObject.EntityStartGlobal));
		uint end = memory.ReadUInt32(AttendantBaseObject.EntityEndGlobal);
		if (unchecked((int)index) >= unchecked((int)end))
			return;
		uint found = 0;
		for (; unchecked((int)index) < unchecked((int)end); index++)
		{
			uint entity = memory.ReadUInt32(unchecked(AttendantBaseObject.EntityTable + index * 4));
			if (entity != 0 && memory.ReadUInt32(unchecked(entity + 4)) == memory.ReadUInt32(TypeGlobal)
				&& memory.ReadUInt16(unchecked(entity + TagOffset)) == memory.ReadUInt16(unchecked(command + 4)))
			{
				found = entity;
				break;
			}
		}
		if (found == 0)
			return;
		uint action = memory.ReadUInt16(unchecked(command + 6));
		int state = AttendantMemory.ReadShort(memory, unchecked(found + AttendantBaseObject.StateOffset));
		if (action == 0)
		{
			if (state >= 0 && state <= 1)
				host.EnterIdle(found);
		}
		else if (action == 1)
		{
			if (state >= 0 && state <= 2)
				EnterActive(found, memory, host);
		}
		else if (action == 2 && state >= 0 && state <= 3)
			memory.WriteUInt16(unchecked(found + AttendantBaseObject.StateOffset), 4);
	}

	/// <summary>
	/// The <c>0x0062F3B8</c> state command (ret 4): for an argument below 3 dispatches the eight byte subcommand record
	/// <c>{0x80, 2, entity id, tag word, argument}</c> (<c>0x008003E0</c>).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The argument word.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062F3B8)]
	public static void SendStateCommand(uint instance, ushort argument, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (argument >= 3)
			return;
		byte[] record = new byte[8];
		record[0] = 0x80;
		record[1] = 2;
		BitConverter.TryWriteBytes(record.AsSpan(2), memory.ReadUInt16(unchecked(instance + 0x1C)));
		BitConverter.TryWriteBytes(record.AsSpan(4), memory.ReadUInt16(unchecked(instance + TagOffset)));
		BitConverter.TryWriteBytes(record.AsSpan(6), argument);
		host.DispatchSubcommand(record);
	}

	/// <summary>
	/// The <c>0x0062F400</c> update (vtable slot 1): hovers (<see cref="AttendantBaseObject.StepHover"/>); states 0 and 2 look for a
	/// target (<see cref="FindTarget"/>, entering state 3 on success) and publish the target position, state 3 counts down
	/// (to state 4 with a command when it runs out) and places, and state 4 strikes every attendable entity in range before the
	/// attendant ends in state 5.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062F400)]
	public static void Update(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AttendantBaseObject.StepHover(instance, memory, host);
		int state = AttendantMemory.ReadShort(memory, unchecked(instance + AttendantBaseObject.StateOffset));
		if (state == 0 || state == 2)
		{
			if (FindTarget(instance, memory, host) == 1)
				EnterActive(instance, memory, host);
			AttendantBaseObject.PublishTargetPosition(instance, memory);
			return;
		}
		if (state == 3)
		{
			uint countdown = memory.ReadUInt32(unchecked(instance + 0x88));
			memory.WriteUInt32(unchecked(instance + 0x88), unchecked(countdown - 1));
			if (unchecked((int)countdown) < 0)
			{
				memory.WriteUInt16(unchecked(instance + AttendantBaseObject.StateOffset), 4);
				SendStateCommand(instance, 2, memory, host);
			}
			AttendantBaseObject.PlaceAtTarget(instance, memory, host);
			host.BroadcastTargetProbe(instance, -1);
			return;
		}
		if (state != 4)
			return;
		uint owner = host.GetPlayer(memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
		if (owner == 0)
			owner = instance;
		for (uint index = 0; unchecked((int)index) < unchecked((int)memory.ReadUInt32(AttendantBaseObject.EntityEndGlobal)); index++)
			StrikeEntity(instance, owner, memory.ReadUInt32(unchecked(AttendantBaseObject.EntityTable + index * 4)), memory, host);
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.StateOffset), 5);
		host.ClearColliderFlags(instance, 0, 1);
		AttendantBaseObject.SpawnDeathEffects(instance, memory, host);
		AttendantMemory.MarkForRelease(memory, instance);
	}

	/// <summary>Strikes one entity of the table when it is in range (the body of the state 4 loop).</summary>
	private static void StrikeEntity(uint instance, uint owner, uint other, INativeMemory memory, IAttendantHost host)
	{
		if (other == 0 || other == instance)
			return;
		if ((memory.ReadUInt32(unchecked(other + 0x30)) & 0x4000800) != 0)
			return;
		int own = AttendantMemory.ReadShort(memory, unchecked(instance + 0x2E));
		int theirs = AttendantMemory.ReadShort(memory, unchecked(other + 0x2E));
		int otherGroup = AttendantMemory.ReadShort(memory, unchecked(other + 0x28));
		if (own != theirs && otherGroup != AttendantMemory.ReadShort(memory, unchecked(instance + 0x28)) && otherGroup != own)
			return;
		uint id = memory.ReadUInt16(unchecked(other + 0x1C));
		if (id == 0xFFFF)
			return;
		if (id == memory.ReadUInt16(unchecked(instance + OwnerIdOffset)))
		{
			if (memory.ReadUInt32(OwnerStrikeGlobal) != 1)
				return;
		}
		if (id >= 0x4000)
			StrikeAttendant(instance, other, memory, host);
		else if (id >= 0x1000)
			StrikeNonPlayer(instance, owner, other, memory, host);
		else
			StrikePlayer(instance, other, memory, host);
	}

	private static bool InRange(uint instance, uint other, INativeMemory memory, IAttendantHost host)
	{
		float distance = host.PlanarDistanceSquared(unchecked(instance + AttendantBaseObject.PositionOffset), unchecked(other + AttendantBaseObject.PositionOffset));
		double reach = AttendantMemory.ReadSingle(memory, unchecked(instance + AttendantBaseObject.StrikeRangeOffset));
		return reach * reach > distance;
	}

	private static void StrikeNonPlayer(uint instance, uint owner, uint other, INativeMemory memory, IAttendantHost host)
	{
		if (!InRange(instance, other, memory, host))
			return;
		host.SetTarget(instance, other);
		uint target = host.GetTarget(instance);
		if (target == 0 || host.OfferToTarget(target, owner) == 0)
			return;
		if (memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionOffset)) == 2)
		{
			host.TargetSlotC8(target, 0);
			host.TargetSlot130(target, 0);
		}
		else
			host.ApplyAction(target, owner, memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionOffset)),
				memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionParameterOffset)), 0, -1, -1);
		host.MarkTarget(target, memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
	}

	private static void StrikeAttendant(uint instance, uint other, INativeMemory memory, IAttendantHost host)
	{
		if (memory.ReadUInt32(unchecked(other + 4)) != memory.ReadUInt32(TypeGlobal))
			return;
		if (!InRange(instance, other, memory, host))
			return;
		host.SetTarget(instance, other);
		host.ApplyStrength(host.GetTarget(instance), instance, 1.0f);
	}

	private static void StrikePlayer(uint instance, uint other, INativeMemory memory, IAttendantHost host)
	{
		if (memory.ReadUInt32(PartyGlobal) != 1 && memory.ReadUInt32(unchecked(other + 0x8FC)) == 0)
			return;
		if (memory.ReadUInt32(unchecked(other + PlayerAreaOffset)) != memory.ReadUInt32(AreaGlobal))
			return;
		if (!InRange(instance, other, memory, host))
			return;
		if (AttendantMemory.ReadShort(memory, unchecked(other + 0x32C)) != 2)
		{
			host.SetTarget(instance, other);
			uint target = host.GetTarget(instance);
			if (memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionOffset)) == 2)
				host.TargetSlotC8(target, 0);
			else
				host.ApplyAction(target, instance, memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionOffset)),
					memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionParameterOffset)), 0, -1, -1);
			host.MarkTarget(target, memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
		}
		if (memory.ReadUInt32(unchecked(instance + AnnouncedOffset)) == 1)
			return;
		memory.WriteUInt32(unchecked(instance + AnnouncedOffset), Announce(instance, other, memory, host));
	}

	/// <summary>The <c>0x0062F7E4</c> release of every attendant: marks each entity of the table whose class id is <see cref="TypeGlobal"/> for release.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0062F7E4)]
	public static void ReleaseAll(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint index = unchecked(memory.ReadUInt32(AttendantBaseObject.EntityCountGlobal) + memory.ReadUInt32(AttendantBaseObject.EntityStartGlobal));
		uint end = memory.ReadUInt32(AttendantBaseObject.EntityEndGlobal);
		for (; unchecked((int)index) < unchecked((int)end); index++)
		{
			uint entity = memory.ReadUInt32(unchecked(AttendantBaseObject.EntityTable + index * 4));
			if (entity != 0 && memory.ReadUInt32(unchecked(entity + 4)) == memory.ReadUInt32(TypeGlobal))
				AttendantMemory.MarkForRelease(memory, entity);
		}
	}

	/// <summary>
	/// The <c>0x0062F830</c> factory (cdecl, three arguments): for an enabled session, a live player owner below id 0x1000 in the
	/// current area, a kind of 0 to 3 and a variant of 0 to 20, with the operation mode checks passing, allocates
	/// 0x38C bytes (<c>0x005CABA4</c>) and constructs the attendant.
	/// </summary>
	/// <param name="owner">The owner entity.</param>
	/// <param name="kind">The kind (a word).</param>
	/// <param name="variant">The variant (a word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new attendant, or 0.</returns>
	[Original(0x0062F830)]
	public static uint Create(uint owner, short kind, short variant, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(EnabledGlobal) != 1 || owner == 0)
			return 0;
		uint id = memory.ReadUInt16(unchecked(owner + 0x1C));
		if (id == 0xFFFF || id >= 0x1000)
			return 0;
		uint player = host.GetPlayer(id);
		if (player == 0 || memory.ReadUInt32(unchecked(player + PlayerAreaOffset)) != memory.ReadUInt32(AreaGlobal))
			return 0;
		if (kind < 0 || kind >= 4 || variant < 0 || variant > 0x14)
			return 0;
		if (host.GetOperationModeBlock() == 1 || host.GetOperationModeCheck() == 0)
			return 0;
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, owner, kind, unchecked((ushort)variant), memory, host);
		return instance;
	}

	/// <summary>The <c>0x0062F950</c> destructor: stores <see cref="Vtable"/>, unregisters the entity (<c>0x007B4E84</c>), releases the colliders (<c>0x007B9C8C</c>) and runs <see cref="AttendantBaseObject.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062F950)]
	public static void Destroy(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		AttendantBaseObject.Destroy(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x0062F9B8</c> constructor (ret 0xC, owner, kind word, variant word): runs the base constructor and stores the vtable,
	/// the class id and the owner id; when the session and owner qualify (as in <see cref="Create"/>) picks the action by kind
	/// (and the reach by area and player count), copies the owner's position, creates the link, loads the models from the archive
	/// by action, sets the ranges and starts the colliders; otherwise it only marks itself for release.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="owner">The owner entity.</param>
	/// <param name="kind">The kind (sign-extended word).</param>
	/// <param name="variant">The variant (zero-extended word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062F9B8)]
	public static uint Construct(uint instance, uint owner, int kind, ushort variant, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AttendantBaseObject.Construct(instance, memory.ReadUInt32(TaskListGlobal), memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + AnnouncedOffset), 0);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		uint ownerId = owner != 0 ? memory.ReadUInt16(unchecked(owner + 0x1C)) : 0xFFFFu;
		memory.WriteUInt16(unchecked(instance + OwnerIdOffset), (ushort)ownerId);
		uint player = 0;
		if (ownerId != 0xFFFF && ownerId < 0x1000)
			player = host.GetPlayer(ownerId);
		host.GetAreaId();
		uint area = memory.ReadUInt32(AreaGlobal);
		if (memory.ReadUInt32(EnabledGlobal) != 1 || owner == 0 || player == 0 || area != memory.ReadUInt32(unchecked(player + PlayerAreaOffset))
			|| host.GetOperationModeCheck() != 1 || host.GetOperationModeBlock() != 0)
		{
			AttendantMemory.MarkForRelease(memory, instance);
			return instance;
		}
		uint action;
		switch (kind)
		{
			case 1:
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionOffset), 2);
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionParameterOffset), 0);
				break;
			case 2:
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionOffset), 0x11);
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionParameterOffset), 0);
				break;
			case 3:
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionOffset), 0x12);
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionParameterOffset), 0);
				break;
			default:
				kind = 0;
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionOffset), 1);
				AttendantMemory.WriteSingle(memory, unchecked(instance + AttendantBaseObject.ActionParameterOffset), ComputeReach(player, memory, host));
				break;
		}
		ushort tag = unchecked((ushort)(variant + memory.ReadUInt16(unchecked(instance + OwnerIdOffset)) * 80 + kind * 20));
		memory.WriteUInt16(unchecked(instance + TagOffset), tag);
		uint x = memory.ReadUInt32(unchecked(owner + 0x38));
		uint y = memory.ReadUInt32(unchecked(owner + 0x3C));
		uint z = memory.ReadUInt32(unchecked(owner + 0x40));
		foreach (uint offset in new uint[] { 0x38, 0x50, 0x33C, 0x2A4, 0x298, 0x44 })
		{
			memory.WriteUInt32(unchecked(instance + offset), x);
			memory.WriteUInt32(unchecked(instance + offset + 4), y);
			memory.WriteUInt32(unchecked(instance + offset + 8), z);
		}
		host.UpdateBodyCenter(instance);
		CreateLink(instance, memory, host);
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.DrawAngleOffset), memory.ReadUInt32(unchecked(owner + 0x60)));
		memory.WriteUInt16(unchecked(instance + 0x2E), memory.ReadUInt16(unchecked(owner + 0x2E)));
		action = memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionOffset));
		memory.WriteUInt16(unchecked(instance + 0x28), memory.ReadUInt16(unchecked(owner + 0x28)));
		int modelIndex;
		int glowIndex;
		if (action >= 15 && action <= 18)
		{
			modelIndex = 5;
			glowIndex = 0;
		}
		else
		{
			if (action == 6 || (action > 6 && action <= 14) || action > 0x13)
				memory.WriteUInt32(unchecked(instance + AttendantBaseObject.ActionOffset), 1);
			modelIndex = 4;
			glowIndex = 1;
		}
		LoadModels(instance, modelIndex, glowIndex, memory, host);
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.SearchRangeOffset), 0x42480000);
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.StateOffset), 0);
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.StrikeRangeOffset), 0x42480000);
		memory.WriteUInt32(unchecked(instance + 0x84), 0x96);
		memory.WriteUInt32(unchecked(instance + 0x88), 0x1E);
		if (memory.ReadUInt32(ModeGlobal) == 3 && (byte)host.ReadModeFlag(ModeFlagAddress) == 0)
		{
			memory.WriteUInt32(unchecked(instance + 0x84), 0x3C);
			memory.WriteUInt32(unchecked(instance + AttendantBaseObject.StrikeRangeOffset), 0x42A00000);
			memory.WriteUInt32(LimitedStateGlobal, 0);
			memory.WriteUInt32(LimitedModeGlobal, 1);
		}
		uint flags = memory.ReadUInt32(unchecked(instance + AttendantBaseObject.FlagsOffset));
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.KindOffset), 0);
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.TargetIdOffset), 0xFFFF);
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.FlagsOffset), flags | 0x60000000);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.RegisterEntity(instance);
		return instance;
	}

	private static void LoadModels(uint instance, int modelIndex, int glowIndex, INativeMemory memory, IAttendantHost host)
	{
		memory.WriteUInt32(unchecked(instance + 0x34), host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), modelIndex));
		memory.WriteUInt32(unchecked(instance + 0x24), host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), modelIndex));
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.GlowModelOffset), host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), glowIndex));
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.GlowTexturesOffset), host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), glowIndex));
	}

	/// <summary>The reach of a kind 0 attendant: the reach global in mode flag 1, otherwise the area scale times the player's count term, never below zero.</summary>
	private static float ComputeReach(uint player, INativeMemory memory, IAttendantHost host)
	{
		float reach;
		if ((byte)host.ReadModeFlag(ModeFlagAddress) == 1)
			reach = AttendantMemory.ReadSingle(memory, ReachGlobal);
		else
		{
			int area = host.GetAreaId();
			float scale = AttendantMemory.ReadSingle(memory, unchecked(AreaScaleTable + (uint)area * 4));
			int count = host.GetPlayerCount(player);
			double term = ((double)count * PerCountScale + PerCountBase) * PerCountFactor;
			reach = (float)((double)scale * StrengthScale * term);
		}
		return reach > ReachFloor ? reach : ReachFloor;
	}

	/// <summary>
	/// The <c>0x0062FDF8</c> target search: clears the target id (+0x364) and the target, counts the delay at +0x84 down, then
	/// takes the first attendable entity of the table within the reach (+0x354): an entity of the same group below 0x4000, or
	/// of the class below 0x1000 in this area.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 when a target was taken, otherwise 0.</returns>
	[Original(0x0062FDF8)]
	public static uint FindTarget(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.TargetIdOffset), 0xFFFF);
		host.SetTarget(instance, 0);
		int delay = unchecked((int)memory.ReadUInt32(unchecked(instance + 0x84)));
		if (delay > 0)
		{
			memory.WriteUInt32(unchecked(instance + 0x84), unchecked((uint)(delay - 1)));
			return 0;
		}
		uint count = unchecked(memory.ReadUInt32(AttendantBaseObject.EntityCountGlobal) + memory.ReadUInt32(AttendantBaseObject.EntityStartGlobal));
		for (int index = 0; index < unchecked((int)count); index++)
		{
			uint other = memory.ReadUInt32(unchecked(AttendantBaseObject.EntityTable + (uint)index * 4));
			if (other == 0 || other == instance || (memory.ReadUInt32(unchecked(other + 0x30)) & 0x800) != 0)
				continue;
			uint id = memory.ReadUInt16(unchecked(other + 0x1C));
			if (id == 0xFFFF)
				continue;
			if (id == memory.ReadUInt16(unchecked(instance + OwnerIdOffset))
				&& memory.ReadUInt32(OwnerStrikeGlobal) != 1 && (byte)host.ReadModeFlag(ModeFlagAddress) != 0)
				continue;
			if (id >= 0x1000)
			{
				if (id >= 0x4000)
					continue;
			}
			else if (memory.ReadUInt32(unchecked(other + PlayerAreaOffset)) != memory.ReadUInt32(AreaGlobal))
				continue;
			float distance = host.PlanarDistanceSquared(unchecked(instance + AttendantBaseObject.PositionOffset), unchecked(other + AttendantBaseObject.PositionOffset));
			double reach = AttendantMemory.ReadSingle(memory, unchecked(instance + AttendantBaseObject.SearchRangeOffset));
			count = unchecked(memory.ReadUInt32(AttendantBaseObject.EntityCountGlobal) + memory.ReadUInt32(AttendantBaseObject.EntityStartGlobal));
			if (reach * reach > distance)
			{
				memory.WriteUInt16(unchecked(instance + AttendantBaseObject.TargetIdOffset), (ushort)id);
				host.SetTarget(instance, other);
				return 1;
			}
		}
		return 0;
	}

	/// <summary>The <c>0x0062FFD0</c> effect step (vtable slot 0x150): action 15 to 18 spawns effect 0x8E twice, action 6 or 7 spawns effect 0x8D twice, any other the puff of <see cref="AttendantBaseObject.SpawnPuffEffect"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062FFD0)]
	public static void SpawnEffects(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int action = unchecked((int)memory.ReadUInt32(unchecked(instance + AttendantBaseObject.ActionOffset)));
		uint position = unchecked(instance + AttendantBaseObject.EffectPositionOffset);
		if (action >= 0xF && action <= 0x12)
		{
			host.SpawnEffect(position, 0x8E);
			host.SpawnEffect(position, 0x8E);
			return;
		}
		if (action < 0xF && action >= 6 && action <= 7)
		{
			host.SpawnEffect(position, 0x8D);
			host.SpawnEffect(position, 0x8D);
			return;
		}
		AttendantBaseObject.SpawnScaledPuff(instance, memory, host);
	}

	/// <summary>The <c>0x00630054</c> activation: state 3, sets bit 1 of the collider flags (<c>0x007B52C4</c>) and clears bit 0x40000 of the flags.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00630054)]
	public static void EnterActive(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.StateOffset), 3);
		host.SetColliderFlags(instance, 0, 1);
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.FlagsOffset), memory.ReadUInt32(unchecked(instance + AttendantBaseObject.FlagsOffset)) & 0xFFFBFFFF);
	}

	/// <summary>The <c>0x0063007C</c> idle step (vtable slot 0x160): state 2, sets bit 1 of the collider flags (<c>0x007B52C4</c>) and clears bit 0x40000 of the flags.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0063007C)]
	public static void EnterIdle(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt16(unchecked(instance + AttendantBaseObject.StateOffset), 2);
		host.SetColliderFlags(instance, 0, 1);
		memory.WriteUInt32(unchecked(instance + AttendantBaseObject.FlagsOffset), memory.ReadUInt32(unchecked(instance + AttendantBaseObject.FlagsOffset)) & 0xFFFBFFFF);
	}

	/// <summary>The <c>0x006300A4</c> archive loader: constructs the shared model archive (0x440 bytes) from <see cref="ArchiveDescriptor"/> and stores it at <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The archive, or 0 when the allocation failed.</returns>
	[Original(0x006300A4)]
	public static uint LoadArchive(INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		memory.WriteUInt32(ArchiveGlobal, archive);
		return archive;
	}

	/// <summary>
	/// The <c>0x0062F0D8</c> link creator (vtable slot 0x154): allocates 0xB0 bytes (<c>0x005CABA4</c>), constructs the tracked link
	/// for the display slot at 0x00A9C4F4 and the owner id, and copies the two position vectors at +0x50 and +0x38.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062F0D8)]
	public static void CreateLink(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint link = host.Allocate(AttendantTrackedLinkObject.Size);
		if (link == 0)
			return;
		AttendantTrackedLinkObject.Construct(link, instance, memory.ReadUInt16(DisplaySlotGlobal), memory.ReadUInt16(unchecked(instance + OwnerIdOffset)), memory, host);
		AttendantBaseObject.CopyVectors(instance, link, memory);
	}
}
