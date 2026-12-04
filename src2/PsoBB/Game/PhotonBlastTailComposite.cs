using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The composite blast task at <c>0x00685150..0x00685395</c> (vtable <c>0x00B39460</c>) and the small embedded member classes it destroys (vtables <c>0x00B39440</c>, <c>0x00B39444</c>, <c>0x00B39454</c> and
/// <c>0x00B39458</c>).
/// </summary>
public static class CompositeBlastTaskObject
{
	/// <summary>The vtable of the composite task.</summary>
	public const uint Vtable = 0x00B39460;

	/// <summary>The vtable the member at +0x34C ends with.</summary>
	public const uint FirstMemberVtable = 0x00B39440;

	/// <summary>The vtable of the member class whose deleting destructor is <c>0x006853B8</c>.</summary>
	public const uint SecondMemberVtable = 0x00B39444;

	/// <summary>The vtable the member at +0x71C ends with.</summary>
	public const uint ThirdMemberVtable = 0x00B39454;

	/// <summary>The vtable the member at +0x380 ends with.</summary>
	public const uint FourthMemberVtable = 0x00B39458;

	/// <summary>The address of the one-byte member destructor the element arrays run.</summary>
	public const uint EmptyDestructor = 0x0061CDB0;

	/// <summary>The address of the element destructor the entry array wrapper runs.</summary>
	public const uint EntryDestructor = 0x0067DFA8;

	/// <summary>The table the entity slot is cleared in.</summary>
	public const uint EntitySlotTable = 0x00A94254;

	/// <summary>The <c>0x006850E8</c> deleting destructor of the entry array object (thiscall, ret 4): destroys four 24-byte entries and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The array's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006850E8)]
	public static void DeletingDestroyEntryArray(uint instance, uint flags, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.DestroyElementArray(instance, 0x18, 4, EntryDestructor);
		if ((flags & 1) != 0)
			host.FreeMemory(instance);
	}

	/// <summary>The <c>0x00685150</c> deleting destructor (thiscall, ret 4): runs <see cref="Destroy"/> and frees the task when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685150)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// The <c>0x00685174</c> destructor: stores <see cref="Vtable"/>, deletes the linked part task (<c>0x00685300</c>), releases the resources (<c>0x00685314</c>), the two held tasks (<c>0x00685328</c>, <c>0x0068534C</c>) and
	/// the entity (<c>0x00685370</c>), then destroys the embedded members from the last to the first, stores their vtables and runs the field object base destructor (<c>0x00770660</c>).
	/// </summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685174)]
	public static void Destroy(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		DeleteLinkedPart(instance, memory, host);
		ReleaseResources(instance, host);
		ReleaseSecondHeldTask(instance, memory);
		ReleaseFirstHeldTask(instance, memory);
		UnregisterEntity(instance, memory, host);
		host.DestroyTailMember(instance + 0x82C);
		memory.WriteUInt32(instance + 0x71C, ThirdMemberVtable);
		host.DestroyEmptyMember(instance + 0x628);
		host.DestroyElementArray(instance + 0x5E8, 4, 0xE, EmptyDestructor);
		host.DestroyElementArray(instance + 0x5B0, 4, 0xE, EmptyDestructor);
		host.DestroyElementArray(instance + 0x574, 4, 0xE, EmptyDestructor);
		host.DestroyElementArray(instance + 0x53C, 4, 0xE, EmptyDestructor);
		host.DestroyListMember(instance + 0x390);
		memory.WriteUInt32(instance + 0x380, FourthMemberVtable);
		host.DestroyEmptyMember(instance + 0x358);
		memory.WriteUInt32(instance + 0x34C, FirstMemberVtable);
		host.DestroyFieldObjectBase(instance);
	}

	/// <summary>The <c>0x006852F0</c> member vtable store: sets <see cref="FirstMemberVtable"/>.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006852F0)]
	public static void StoreFirstMemberVtable(uint member, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(member, FirstMemberVtable);
	}

	/// <summary>The <c>0x006852F8</c> member vtable store: sets <see cref="ThirdMemberVtable"/>.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006852F8)]
	public static void StoreThirdMemberVtable(uint member, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(member, ThirdMemberVtable);
	}

	/// <summary>The <c>0x00685394</c> member vtable store: sets <see cref="FourthMemberVtable"/>.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00685394)]
	public static void StoreFourthMemberVtable(uint member, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(member, FourthMemberVtable);
	}

	/// <summary>The <c>0x00685300</c> linked part deletion: when the task at +0x38C is set, calls its vtable slot 1 (the deleting destructor) with flag 1.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685300)]
	public static void DeleteLinkedPart(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint part = memory.ReadUInt32(instance + 0x38C);
		if (part != 0)
			host.CallVirtual(part, memory.ReadUInt32(memory.ReadUInt32(part) + 4), [1]);
	}

	/// <summary>The <c>0x00685314</c> resource release: runs <c>0x0048C9FC</c> and then <c>0x004E6F8C</c> on the task.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685314)]
	public static void ReleaseResources(uint instance, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.ReleaseBlastResources(instance);
		host.ReleaseBlastRenderResources(instance);
	}

	/// <summary>The <c>0x00685328</c> release of the held task at +0xDF4: sets bit 0 of its word at +8 and clears the field.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00685328)]
	public static void ReleaseSecondHeldTask(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint held = memory.ReadUInt32(instance + 0xDF4);
		if (held == 0)
			return;
		memory.WriteUInt16(held + 8, (ushort)(memory.ReadUInt16(held + 8) | 1));
		memory.WriteUInt32(instance + 0xDF4, 0);
	}

	/// <summary>The <c>0x0068534C</c> release of the held task at +0x620: sets bit 0 of its word at +8 and clears the field.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0068534C)]
	public static void ReleaseFirstHeldTask(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint held = memory.ReadUInt32(instance + 0x620);
		if (held == 0)
			return;
		memory.WriteUInt16(held + 8, (ushort)(memory.ReadUInt16(held + 8) | 1));
		memory.WriteUInt32(instance + 0x620, 0);
	}

	/// <summary>The <c>0x00685370</c> entity release: clears the collider words, removes the task from the field entity registry and clears its slot of <see cref="EntitySlotTable"/>.</summary>
	/// <param name="instance">The task's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685370)]
	public static void UnregisterEntity(uint instance, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ClearColliderWords(instance);
		host.UnregisterEntity(instance);
		memory.WriteUInt32(EntitySlotTable + 4u * memory.ReadUInt16(instance + 0x1C), 0);
	}

	/// <summary>The <c>0x0068539C</c> deleting destructor of the <see cref="FirstMemberVtable"/> class (thiscall, ret 4): stores the vtable and frees the block when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068539C)]
	public static void DeletingDestroyFirstMember(uint member, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(member, FirstMemberVtable);
		if ((flags & 1) != 0)
			host.FreeMemory(member);
	}

	/// <summary>The <c>0x006853B8</c> deleting destructor of the <see cref="SecondMemberVtable"/> class (thiscall, ret 4): stores the vtable, runs the task base destructor and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006853B8)]
	public static void DeletingDestroySecondMember(uint member, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(member, SecondMemberVtable);
		host.DestroyBase(member);
		if ((flags & 1) != 0)
			host.Free(member);
	}

	/// <summary>The <c>0x0068541C</c> deleting destructor of the <see cref="ThirdMemberVtable"/> class (thiscall, ret 4): stores the vtable and frees the block when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0068541C)]
	public static void DeletingDestroyThirdMember(uint member, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(member, ThirdMemberVtable);
		if ((flags & 1) != 0)
			host.FreeMemory(member);
	}

	/// <summary>The <c>0x00685438</c> deleting destructor of the <see cref="FourthMemberVtable"/> class (thiscall, ret 4): stores the vtable and frees the block when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="member">The member's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00685438)]
	public static void DeletingDestroyFourthMember(uint member, uint flags, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(member, FourthMemberVtable);
		if ((flags & 1) != 0)
			host.FreeMemory(member);
	}

	/// <summary>The cdecl callback <see cref="CreateSecondMemberForPlayer"/> stores at +0x20 of the task (<see cref="SetSecondMemberTargetFlags"/>).</summary>
	public const uint SecondMemberFlagCallback = 0x00691F5C;

	/// <summary>
	/// Creates the 0x24-byte <see cref="SecondMemberVtable"/> task for a player (thiscall on the player): the task base takes the player as parent, +0x1C gets the player id word and +0x20 <see cref="SecondMemberFlagCallback"/>.
	/// Returns the task, or zero when the allocation fails.
	/// </summary>
	[Original(0x00691ECC)]
	public static uint CreateSecondMemberForPlayer(uint player, INativeMemory memory, INativeObjectHost host)
	{
		uint task = host.Allocate(0x24);
		if (task == 0)
			return 0;
		ushort id = memory.ReadUInt16(player + 0x1C);
		host.ConstructBase(task, player);
		memory.WriteUInt32(task, SecondMemberVtable);
		memory.WriteUInt16(task + 0x1C, id);
		memory.WriteUInt32(task + 0x20, SecondMemberFlagCallback);
		return task;
	}

	/// <summary>The <see cref="SecondMemberFlagCallback"/> callback: sets bits 0xA00 of the dword at +0x30 of a non-null target (cdecl).</summary>
	[Original(0x00691F5C)]
	public static void SetSecondMemberTargetFlags(uint target, INativeMemory memory)
	{
		if (target != 0)
			memory.WriteUInt32(target + 0x30, memory.ReadUInt32(target + 0x30) | 0xA00);
	}
}

/// <summary>
/// The thunks at <c>0x00685454..0x006854A7</c> and the message sender <c>0x006854A8</c> shared by the blast task classes (vtables <c>0x00B39570</c> and <c>0x00B39590</c> and their copies).
/// </summary>
public static class PhotonBlastTailThunks
{
	/// <summary>The slot offset the forwarder calls.</summary>
	public const uint ForwardedSlot = 0x10C;

	/// <summary>The <c>0x00685454</c> forwarder (vtable slot 2, ret 4): calls the object's virtual slot at +0x10C with 0x3A and the argument.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The forwarded argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The slot function's <c>eax</c>.</returns>
	[Original(0x00685454)]
	public static uint ForwardThroughSlot(uint instance, uint argument, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		return host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + ForwardedSlot), [0x3A, argument]);
	}

	/// <summary>The <c>0x00685468</c> fade-down thunk (vtable slot 2, ret 4): forwards the argument to <c>0x006A7EE0</c> on the member at +0x4E4.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="amount">The raw float argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	[Original(0x00685468)]
	public static uint StepFadeDownThunk(uint instance, uint amount, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.StepFadeDown(instance + 0x4E4, amount);
	}

	/// <summary>The <c>0x0068547C</c> fade-up thunk (vtable slot 3, ret 4): forwards the argument to <c>0x006A7F88</c> on the member at +0x4E4.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="amount">The raw float argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	[Original(0x0068547C)]
	public static uint StepFadeUpThunk(uint instance, uint amount, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		return host.StepFadeUp(instance + 0x4E4, amount);
	}

	/// <summary>The <c>0x00685490</c> flag clear (cdecl, one argument): clears bit 14 of the word at +0x33C of the object.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new word, which the original leaves in <c>eax</c>.</returns>
	[Original(0x00685490)]
	public static uint ClearFlagBit14(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint value = memory.ReadUInt32(instance + 0x33C) & 0xFFFFBFFF;
		memory.WriteUInt32(instance + 0x33C, value);
		return value;
	}

	/// <summary>
	/// The <c>0x006854A8</c> message sender (thiscall, ret 4): unless the object's word at +0x32C is 2, sends the 20-byte record <c>{0x2C, 5, word +0x1C, argument word, 0, +0x38, +0x40, 0}</c> through <c>0x008003E0</c>. A null
	/// <paramref name="instance"/> passes the guard and reads the record words from the low addresses, as the original does.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The argument whose low word the record carries.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006854A8)]
	public static void SendPositionMessage(uint instance, uint argument, INativeMemory memory, IPhotonBlastTailHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (instance != 0 && (short)memory.ReadUInt16(instance + 0x32C) == 2)
			return;
		Span<byte> record = stackalloc byte[0x14];
		record[0] = 0x2C;
		record[1] = 5;
		System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + 0x1C));
		System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(record[4..], unchecked((ushort)argument));
		System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(record[8..], memory.ReadUInt32(instance + 0x38));
		System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(record[12..], memory.ReadUInt32(instance + 0x40));
		host.SendEntityMessage(record);
	}
}
