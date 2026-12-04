using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The link object of an attendant (vtable <c>0x00B2A740</c>, class id <c>0x009C6060</c>, built on the link entity base
/// <c>0x007BA278</c>): it follows the position of its parent attendant and draws the parent's models for the local player.
/// </summary>
public static class AttendantLinkObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A740;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C6060;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xAC;

	/// <summary>The offset of the parent attendant pointer.</summary>
	public const uint ParentOffset = 0x14;

	/// <summary>The offset of the state dword: 0 looks for the owner, 2 follows it.</summary>
	public const uint StateOffset = 0xA4;

	/// <summary>The offset of the word holding the owner's player id.</summary>
	public const uint OwnerIdOffset = 0xA8;

	/// <summary>The offset of the render parameter block the glow pass uses.</summary>
	public const uint RenderBlockOffset = 0x94;

	/// <summary>The global holding the display slot of the local player (a word).</summary>
	public const uint DisplaySlotGlobal = 0x00A48A38;

	/// <summary>The squared distance (200 squared, a float constant) beyond which an owner's team is compared.</summary>
	public const float FarDistanceSquared = 40000.0f;

	/// <summary>
	/// The <c>0x0062EA74</c> update (vtable slot 1): in state 2 places the parent for the owner's slot and copies the parent's
	/// target position; in state 0 looks up the owner player and, when it is a live player flagged with 0x10000 whose distance
	/// is within 200 (or whose team matches), enters state 2.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EA74)]
	public static void Update(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint parent = memory.ReadUInt32(unchecked(instance + ParentOffset));
		uint state = memory.ReadUInt32(unchecked(instance + StateOffset));
		if (state != 0)
		{
			if (state != 2)
				return;
			FollowParent(instance, parent, memory, host);
			return;
		}
		uint owner = host.GetPlayer(memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
		if (owner == 0 || AttendantMemory.ReadShort(memory, unchecked(owner + 0x32C)) != 1)
			return;
		if ((memory.ReadUInt32(unchecked(owner + AttendantBaseObject.TargetPositionOffset)) & 0x10000) == 0)
			return;
		float distance = host.PlanarDistanceSquared(unchecked(instance + AttendantBaseObject.PositionOffset), unchecked(owner + AttendantBaseObject.PositionOffset));
		if (distance > FarDistanceSquared)
		{
			int ownerTeam = host.GetEntityTeam(owner);
			int team = host.GetEntityTeam(instance);
			if (unchecked((short)ownerTeam) != unchecked((short)team))
				return;
		}
		memory.WriteUInt32(unchecked(instance + StateOffset), 2);
	}

	internal static void FollowParent(uint instance, uint parent, INativeMemory memory, IAttendantHost host)
	{
		host.PlaceLink(parent, memory.ReadUInt16(unchecked(instance + OwnerIdOffset)));
		for (uint offset = 0; offset < 12; offset += 4)
			memory.WriteUInt32(unchecked(instance + AttendantBaseObject.PositionOffset + offset),
				memory.ReadUInt32(unchecked(parent + AttendantBaseObject.TargetPositionOffset + offset)));
	}

	/// <summary>
	/// The <c>0x0062EB40</c> draw (vtable slot 2, shared by the tracked link): for the local player's slot in state 2 and in
	/// view, draws the parent's body and, with fog off and the parent's glow block, the parent's glow model.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EB40)]
	public static void Draw(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint slot = host.GetDisplaySlot(AttendantMemory.ReadShort(memory, DisplaySlotGlobal));
		if ((ushort)slot != memory.ReadUInt16(unchecked(instance + OwnerIdOffset)) || memory.ReadUInt32(unchecked(instance + StateOffset)) != 2)
			return;
		if (host.IsInView(instance, AttendantBaseObject.DrawRangeBits, AttendantBaseObject.DrawHeightBits) == 0)
			return;
		host.PushMatrix();
		uint parent = memory.ReadUInt32(unchecked(instance + ParentOffset));
		host.Translate(unchecked(instance + AttendantBaseObject.PositionOffset));
		host.RotateY(0, memory.ReadUInt32(unchecked(instance + AttendantBaseObject.AngleOffset)));
		AttendantBaseObject.DrawBody(parent, memory, host);
		host.DisableFog();
		uint flags = memory.ReadUInt32(AttendantBaseObject.RenderFlagsGlobal);
		memory.WriteUInt32(AttendantBaseObject.SavedRenderFlagsGlobal, flags);
		memory.WriteUInt32(AttendantBaseObject.RenderFlagsGlobal, flags | 0x20);
		host.ApplyRenderBlock(unchecked(instance + RenderBlockOffset));
		AttendantBaseObject.DrawGlow(parent, memory, host);
		host.ApplyRenderBlock(AttendantBaseObject.DefaultRenderBlock);
		memory.WriteUInt32(AttendantBaseObject.RenderFlagsGlobal, memory.ReadUInt32(AttendantBaseObject.SavedRenderFlagsGlobal));
		host.RestoreFog();
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x0062EE14</c> constructor (ret 8): runs the link base constructor with the parent, stores the vtable, the class
	/// id and the owner id word, and clears the link fields.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent attendant.</param>
	/// <param name="ownerId">The owner's player id word.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062EE14)]
	public static uint Construct(uint instance, uint parent, ushort ownerId, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructLinkBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		memory.WriteUInt32(unchecked(instance + 0x94), 0);
		memory.WriteUInt16(unchecked(instance + OwnerIdOffset), ownerId);
		memory.WriteUInt32(unchecked(instance + 0x98), 0);
		memory.WriteUInt32(unchecked(instance + StateOffset), 0);
		memory.WriteUInt32(unchecked(instance + 0x90), 0);
		memory.WriteUInt32(unchecked(instance + 0x9C), 0);
		memory.WriteUInt32(unchecked(instance + 0xA0), 0);
		return instance;
	}

	/// <summary>The <c>0x0062EECC</c> destructor: stores <see cref="Vtable"/> and runs the link base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EECC)]
	public static void Destroy(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyLinkBase(instance);
	}
}

/// <summary>
/// The link object of a player's attendant (vtable <c>0x00B2A76C</c>, class id <c>0x009C6064</c>): the link that also remembers
/// the attendant's owner (word +0xAC) and looks through all four player slots for it.
/// </summary>
public static class AttendantTrackedLinkObject
{
	/// <summary>The vtable the constructor and destructor store at +0.</summary>
	public const uint Vtable = 0x00B2A76C;

	/// <summary>The global whose dword the constructor stores at +4.</summary>
	public const uint TypeGlobal = 0x009C6064;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xB0;

	/// <summary>The offset of the word holding the attendant owner's player id.</summary>
	public const uint AttendantOwnerOffset = 0xAC;

	/// <summary>The global the update compares with 1 before it scans the player slots.</summary>
	public const uint ScanGlobal = 0x009C6094;

	/// <summary>
	/// The <c>0x0062EF1C</c> update (vtable slot 1): in state 2 follows the parent; in state 0, while the scan global is 1,
	/// looks through player slots 0 to 3 for a live player of this owner within 200 or on the same team and enters state 2.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062EF1C)]
	public static void Update(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint parent = memory.ReadUInt32(unchecked(instance + AttendantLinkObject.ParentOffset));
		uint state = memory.ReadUInt32(unchecked(instance + AttendantLinkObject.StateOffset));
		if (state != 0)
		{
			if (state == 2)
				AttendantLinkObject.FollowParent(instance, parent, memory, host);
			return;
		}
		if (memory.ReadUInt32(ScanGlobal) != 1)
			return;
		bool found = false;
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || AttendantMemory.ReadShort(memory, unchecked(player + 0x32C)) != 1)
				continue;
			if ((memory.ReadUInt32(unchecked(player + AttendantBaseObject.TargetPositionOffset)) & 0x10000) == 0)
			{
				if (host.GetTeamMode() == 0)
					continue;
				if (memory.ReadUInt16(unchecked(player + 0x1C)) != memory.ReadUInt16(unchecked(instance + AttendantOwnerOffset)))
					continue;
			}
			float distance = host.PlanarDistanceSquared(unchecked(instance + AttendantBaseObject.PositionOffset), unchecked(player + AttendantBaseObject.PositionOffset));
			if (distance > AttendantLinkObject.FarDistanceSquared)
			{
				int playerTeam = host.GetEntityTeam(player);
				int team = host.GetEntityTeam(instance);
				if (unchecked((short)playerTeam) != unchecked((short)team))
					continue;
			}
			if (memory.ReadUInt16(unchecked(player + 0x1C)) == memory.ReadUInt16(unchecked(instance + AttendantLinkObject.OwnerIdOffset)))
				found = true;
		}
		if (found)
			memory.WriteUInt32(unchecked(instance + AttendantLinkObject.StateOffset), 2);
	}

	/// <summary>
	/// The <c>0x0062F0A0</c> constructor (ret 0xC): constructs the link, stores <see cref="Vtable"/>, the class id and the
	/// attendant owner's id word at +0xAC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent attendant.</param>
	/// <param name="ownerId">The owner's player id word.</param>
	/// <param name="attendantOwner">The attendant owner's id word.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062F0A0)]
	public static uint Construct(uint instance, uint parent, ushort ownerId, ushort attendantOwner, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		AttendantLinkObject.Construct(instance, parent, ownerId, memory, host);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), memory.ReadUInt32(TypeGlobal));
		memory.WriteUInt16(unchecked(instance + AttendantOwnerOffset), attendantOwner);
		return instance;
	}

	/// <summary>The <c>0x0062F050</c> destructor: stores <see cref="Vtable"/> and runs <see cref="AttendantLinkObject.Destroy"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062F050)]
	public static void Destroy(uint instance, INativeMemory memory, IAttendantHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		AttendantLinkObject.Destroy(instance, memory, host);
	}
}
