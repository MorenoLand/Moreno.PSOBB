using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the proximity notice object (vtable <c>0x00B32848</c>).</summary>
public interface IProximityNoticeHost : INativeObjectHost
{
	/// <summary>0x007B4AEC: the destructor of the entity base the notice derives from (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4B48: the entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007BA33C: applies the set data record through the vtable slot at +0x14 (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="setData">The set data record.</param>
	void ApplySetData(uint instance, uint setData);

	/// <summary>0x0068D5A8: the player object of a slot (cdecl, one argument); zero when there is none.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player object, or zero.</returns>
	uint GetPlayerSlotObject(uint slot);

	/// <summary>0x0078EA2C: the squared distance between two position records (cdecl, two arguments; the result is the double in <c>st0</c>).</summary>
	/// <param name="first">The first position record.</param>
	/// <param name="second">The second position record.</param>
	/// <returns>The squared distance.</returns>
	double DistanceSquared(uint first, uint second);

	/// <summary>0x008003E0: sends a 16-byte message record (thiscall with the record's address in <c>ecx</c>).</summary>
	/// <param name="record">The record.</param>
	void SendMessage(ReadOnlySpan<byte> record);

	/// <summary>0x0081137C: requests an action of an object (cdecl, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="action">The action id.</param>
	void RequestObjectAction(uint instance, uint action);
}

/// <summary>
/// The proximity notice object: a countdown (+0xB4) that, once it runs out, sends a message about the area slot when the local player is inside the notice
/// radius (+0xAC) and then asks the object to act.
/// </summary>
public static class ProximityNoticeObjects
{
	/// <summary>The vtable of the notice.</summary>
	public const uint Vtable = 0x00B32848;

	/// <summary>The class id the notice stores at +4.</summary>
	public const uint ClassGlobal = 0x009C7E50;

	/// <summary>The task list the factory constructs under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The local player's slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The slot the message is about.</summary>
	public const uint AreaSlotGlobal = 0x00AAFCA0;

	/// <summary>The size of the notice.</summary>
	public const int Size = 0xB8;

	/// <summary>The offset of the radius (a copy of the raw value at +0x68).</summary>
	public const uint RadiusOffset = 0xAC;

	/// <summary>The offset of the countdown.</summary>
	public const uint CountdownOffset = 0xB4;

	/// <summary>The offset of the copy of the id at +0x84.</summary>
	public const uint IdCopyOffset = 0xB0;

	/// <summary>The countdown the constructor starts with.</summary>
	public const uint InitialCountdown = 3;

	/// <summary>The action the notice requests of itself.</summary>
	public const uint NoticeAction = 8;

	private static void SetFlagWord(INativeMemory memory, uint instance, ushort bits) =>
		memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | bits));

	/// <summary>The 0x00659D24 deleting destructor (thiscall, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659D24)]
	public static void DeletingDestroy(uint instance, int flags, INativeMemory memory, IProximityNoticeHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		NativeObjects.Delete(instance, flags, address => Destroy(address, memory, host), host);
	}

	/// <summary>The 0x00659D48 destructor: stores the vtable and runs the entity base destructor.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659D48)]
	public static void Destroy(uint instance, INativeMemory memory, IProximityNoticeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00659D98 step: counts +0xB4 down and, once it is not positive and the local player is not at least the squared radius away (a NaN distance counts
	/// as near), sends the message record and requests action 8; the flag word then gets bit 0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659D98)]
	public static void Step(uint instance, INativeMemory memory, IProximityNoticeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int countdown = unchecked((int)memory.ReadUInt32(instance + CountdownOffset) - 1);
		memory.WriteUInt32(instance + CountdownOffset, unchecked((uint)countdown));
		if (countdown > 0)
			return;
		float radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + RadiusOffset));
		float radiusSquared = (float)((double)radius * radius);
		uint player = host.GetPlayerSlotObject(memory.ReadUInt32(LocalSlotGlobal));
		if (player == 0)
			return;
		if (host.DistanceSquared(player + 0x38, instance + 0x38) >= radiusSquared)
			return;
		Span<byte> record = stackalloc byte[16];
		record[0] = 0x67;
		record[1] = 4;
		BitConverter.TryWriteBytes(record.Slice(2, 2), memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record.Slice(4, 4), memory.ReadUInt32(AreaSlotGlobal));
		BitConverter.TryWriteBytes(record.Slice(8, 4), memory.ReadUInt32(instance + 0x84));
		BitConverter.TryWriteBytes(record.Slice(12, 4), memory.ReadUInt32(LocalSlotGlobal));
		host.SendMessage(record);
		host.RequestObjectAction(instance, NoticeAction);
		SetFlagWord(memory, instance, 1);
	}

	/// <summary>The 0x00659E40 factory (cdecl, one argument; not in functions.tsv): allocates <see cref="Size"/> bytes and constructs the notice under <see cref="ParentGlobal"/>.</summary>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x00659E40)]
	public static uint Create(uint setData, INativeMemory memory, IProximityNoticeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), setData, memory, host);
		return instance;
	}

	/// <summary>The 0x00659EBC constructor (ret 8): entity base, vtable, class id, set data, then the radius, id and countdown fields and bit 4 of the flag word.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00659EBC)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, IProximityNoticeHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClassGlobal));
		host.ApplySetData(instance, setData);
		uint radius = memory.ReadUInt32(instance + 0x68);
		uint id = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt32(instance + CountdownOffset, InitialCountdown);
		memory.WriteUInt32(instance + RadiusOffset, radius);
		memory.WriteUInt32(instance + IdCopyOffset, id);
		SetFlagWord(memory, instance, 0x10);
		return instance;
	}
}
