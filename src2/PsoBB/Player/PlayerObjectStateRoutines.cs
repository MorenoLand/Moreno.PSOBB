using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player object state routines (<c>0x00686984</c>, <c>0x006871F0..0x00687E54</c>).</summary>
public interface IPlayerObjectStateHost : INativeObjectHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments, the top of the stack first.</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00695F28: resets the player's per-mode movement block (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void ResetModeMovement(uint player);

	/// <summary>0x00685F9C: refreshes the player's model for its slot and returns the result (thiscall).</summary>
	/// <param name="player">The player object.</param>
	/// <returns>The result; <c>1</c> means the refresh found nothing to rebuild.</returns>
	uint RefreshSlotModel(uint player);

	/// <summary>0x00696454: clears the player state before a base data copy (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void ResetPlayerState(uint player);

	/// <summary>0x006960E4: applies a character appearance block (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="appearance">The address of the appearance block inside the character record.</param>
	void ApplyAppearanceBlock(uint player, uint appearance);

	/// <summary>0x0077A1F4: derives the camera anchor from the player position (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void ApplyPositionChange(uint player);

	/// <summary>0x0069D1BC: the body motion speed of the player (thiscall).</summary>
	/// <param name="player">The player object.</param>
	/// <returns>The signed motion speed.</returns>
	uint GetMotionSpeed(uint player);

	/// <summary>0x007AA624: applies a body motion (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="motion">The motion table entry (top of the stack).</param>
	/// <param name="frames">The frame count.</param>
	/// <param name="speed">The motion speed.</param>
	void ApplyBodyMotion(uint player, uint motion, uint frames, uint speed);

	/// <summary>0x006A7B64: reads the body variant of a body state block (thiscall); zero when it is six or more.</summary>
	/// <param name="state">The body state block (<c>ecx</c>).</param>
	/// <returns>The body variant.</returns>
	uint ReadBodyVariant(uint state);

	/// <summary>0x006A7B80: reads the body pose of a body state block (thiscall); zero when it is <c>0x13</c> or more.</summary>
	/// <param name="state">The body state block (<c>ecx</c>).</param>
	/// <returns>The body pose.</returns>
	uint ReadBodyPose(uint state);

	/// <summary>0x00807D60: zero when the current area is in the area list at <c>0x0097F1C8</c>, otherwise one (cdecl).</summary>
	/// <returns>The test result.</returns>
	uint IsAreaOutsideList();

	/// <summary>0x0082D7B0: pushes the current matrix (cdecl).</summary>
	void PushMatrix();

	/// <summary>0x008316B4: translates the current matrix by a vector (<c>ecx</c> zero, <c>edx</c> the vector).</summary>
	/// <param name="vector">The address of the three floats.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates the current matrix about Y (<c>ecx</c> zero, <c>edx</c> the angle).</summary>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint angle);

	/// <summary>0x007AAB2C: draws a body model (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="model">The model (top of the stack).</param>
	/// <param name="flags">Zero.</param>
	/// <param name="size">The slot buffer address.</param>
	void DrawBodyModel(uint player, uint model, uint flags, uint size);

	/// <summary>0x0082DA80: pops the current matrix (cdecl).</summary>
	void PopMatrix();

	/// <summary>0x00698A08: starts a player state (thiscall, two arguments, ret 8).</summary>
	/// <param name="player">The player object.</param>
	/// <param name="state">The state number (top of the stack).</param>
	/// <param name="argument">The state argument.</param>
	void StartPlayerState(uint player, uint state, uint argument);

	/// <summary>0x0069CB24: starts the default body motion (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void StartDefaultBodyMotion(uint player);

	/// <summary>0x00697988: allocates the player's motion record (cdecl, one argument).</summary>
	/// <param name="player">The player object.</param>
	void AllocateMotionRecord(uint player);

	/// <summary>0x0069D554: runs the player's idle step (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void RunIdleStep(uint player);

	/// <summary>0x0068BE84: whether the battle rules are active, from the area (cdecl).</summary>
	/// <returns>Non-zero when active.</returns>
	uint IsBattleRulesActive();

	/// <summary>0x0068600C: builds the player's inventory object (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void BuildInventory(uint player);

	/// <summary>0x005C3A80: finds an item by its key record (cdecl, one argument).</summary>
	/// <param name="key">The address of the key.</param>
	/// <returns>The item, or zero.</returns>
	uint FindItemByKey(uint key);

	/// <summary>0x0069792C: tests a held slot (thiscall, one argument, ret 4).</summary>
	/// <param name="slots">The slot table (<c>ecx</c>, the player plus <c>0xDF8</c>).</param>
	/// <param name="slot">The sign-extended slot number.</param>
	/// <returns>Zero when the slot is free.</returns>
	uint IsHeldSlotTaken(uint slots, uint slot);

	/// <summary>0x005C502C: whether an item kind and sub kind stack in the inventory (cdecl, two arguments).</summary>
	/// <param name="kind">The item kind (top of the stack).</param>
	/// <param name="subKind">The item sub kind.</param>
	/// <returns>Non-zero when they stack.</returns>
	uint IsStackableItem(uint kind, uint subKind);

	/// <summary>0x005C425C: reads the 0x14-byte inventory key of an item (thiscall, one argument, ret 4).</summary>
	/// <param name="item">The item (<c>ecx</c>).</param>
	/// <param name="key">The key buffer the call fills.</param>
	void ReadItemKey(uint item, Span<byte> key);

	/// <summary>0x006A4E50: finds an inventory entry by key (thiscall, one argument, ret 4).</summary>
	/// <param name="inventory">The inventory object (<c>ecx</c>).</param>
	/// <param name="key">The 0x14-byte key.</param>
	/// <returns>The entry, or zero.</returns>
	uint FindInventoryEntry(uint inventory, ReadOnlySpan<byte> key);

	/// <summary>0x006A60DC: the stack holder of an inventory entry (thiscall).</summary>
	/// <param name="entry">The entry (<c>ecx</c>).</param>
	/// <returns>The holder, or zero.</returns>
	uint GetEntryHolder(uint entry);

	/// <summary>0x006A3D24: constructs an inventory node (thiscall, one argument, ret 4).</summary>
	/// <param name="node">The node (<c>ecx</c>).</param>
	/// <param name="argument">The inventory field at <c>+0x1C4</c>.</param>
	void ConstructInventoryNode(uint node, uint argument);

	/// <summary>0x006A3DE4: attaches an item to an inventory node (thiscall, one argument, ret 4).</summary>
	/// <param name="node">The node (<c>ecx</c>).</param>
	/// <param name="item">The item.</param>
	void AttachItemToNode(uint node, uint item);

	/// <summary>0x005C4F94: sets an item's held flag (thiscall, one argument, ret 4).</summary>
	/// <param name="item">The item (<c>ecx</c>).</param>
	/// <param name="flag">The flag (1).</param>
	void SetItemHeldFlag(uint item, uint flag);

	/// <summary>0x008172D4: sets an item's inventory field (thiscall, one argument, ret 4).</summary>
	/// <param name="item">The item (<c>ecx</c>).</param>
	/// <param name="value">The inventory field at <c>+0x1C8</c>.</param>
	void SetItemInventoryValue(uint item, uint value);

	/// <summary>0x005C4F2C: sets an item's owner slot (thiscall, one argument, ret 4).</summary>
	/// <param name="item">The item (<c>ecx</c>).</param>
	/// <param name="owner">The player's slot word.</param>
	void SetItemOwner(uint item, uint owner);

	/// <summary>0x005C4F78: the key value of an item (thiscall).</summary>
	/// <param name="item">The item (<c>ecx</c>).</param>
	/// <returns>The value.</returns>
	uint GetItemKeyValue(uint item);

	/// <summary>0x00770D30: applies an item key value to the player (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player object (<c>ecx</c>).</param>
	/// <param name="value">The value.</param>
	void ApplyItemKeyValue(uint player, uint value);

	/// <summary>0x00814298: sends a message record (cdecl, four arguments).</summary>
	/// <param name="code">The message code (<c>0x571</c>, top of the stack).</param>
	/// <param name="position">The address of the player position.</param>
	/// <param name="first">Zero.</param>
	/// <param name="second">Zero.</param>
	void SendMessage(uint code, uint position, uint first, uint second);

	/// <summary>0x006A8F4C: the challenge rule state of the rule record at <c>0x00A94290</c> (thiscall); zero when it is three or more.</summary>
	/// <param name="record">The rule record (<c>ecx</c>).</param>
	/// <returns>The state.</returns>
	uint GetChallengeRuleState(uint record);

	/// <summary>0x006A8EB0: validates the binary flag byte of a rule record (thiscall); zero when it is two or more.</summary>
	/// <param name="record">The rule record (<c>ecx</c>).</param>
	/// <returns>The flag.</returns>
	uint ValidateRuleFlag(uint record);

	/// <summary>0x005C5064: the stack count of a holder (thiscall).</summary>
	/// <param name="holder">The holder (<c>ecx</c>).</param>
	/// <returns>The count.</returns>
	uint GetHolderCount(uint holder);

	/// <summary>0x005D24B0: whether an item key is valid (thiscall).</summary>
	/// <param name="key">The 0x14-byte key (<c>ecx</c>).</param>
	/// <returns>Non-zero when valid.</returns>
	uint IsItemKeyValid(ReadOnlySpan<byte> key);

	/// <summary>0x005D29B0: the stack size an item key needs (thiscall).</summary>
	/// <param name="key">The 0x14-byte key (<c>ecx</c>).</param>
	/// <returns>The size.</returns>
	uint GetItemKeyStackSize(ReadOnlySpan<byte> key);

	/// <summary>0x007A62F4: whether the mode record holds mode 10 or 11 (thiscall).</summary>
	/// <param name="record">The mode record (<c>ecx</c>, <c>0x00AAB384</c>).</param>
	/// <returns>One when it does.</returns>
	uint IsPoseModeActive(uint record);

	/// <summary>0x007A9E24: selects the player's motion table entry (thiscall, one argument, ret 4).</summary>
	/// <param name="player">The player object (<c>ecx</c>).</param>
	/// <param name="index">The sign-extended entry index.</param>
	void SelectMotionEntry(uint player, uint index);

	/// <summary>0x00696038: clears the player's frame state (thiscall).</summary>
	/// <param name="player">The player object.</param>
	void ClearFrameState(uint player);

	/// <summary>0x00698678: clears a frame record (thiscall).</summary>
	/// <param name="record">The frame record (<c>ecx</c>, the player plus <c>0x70C</c>).</param>
	void ClearFrameRecord(uint record);
}

/// <summary>
/// The player object routines between <c>0x00686984</c> and <c>0x00687E54</c>: control mode switch, base data and character record copies, body motion refresh, action end, and the inventory item intake.
/// The object is the native player at the address <c>instance</c>.
/// </summary>
public static class PlayerObjectStateRoutines
{
	/// <summary>The dword global (<c>0x00A94250</c>) the player slot's record block address is computed from (<c>0x1000</c> per slot).</summary>
	public const uint SlotRecordBaseGlobal = 0x00A94250;

	/// <summary>The dword global (<c>0x00A9424C</c>) the player slot's inventory block address is computed from (<c>0x800</c> per slot).</summary>
	public const uint SlotInventoryBaseGlobal = 0x00A9424C;

	/// <summary>The dword global (<c>0x00AAFCA0</c>) the player's slot tag at <c>+0x3F0</c> is compared with.</summary>
	public const uint LocalPlayerTagGlobal = 0x00AAFCA0;

	/// <summary>The dword global (<c>0x00A942C0</c>) that enables the battle rule check.</summary>
	public const uint BattleModeGlobal = 0x00A942C0;

	/// <summary>The challenge rule record (<c>0x00A94290</c>).</summary>
	public const uint ChallengeRuleRecord = 0x00A94290;

	/// <summary>The mode record (<c>0x00AAB384</c>) tested before a pose change.</summary>
	public const uint PoseModeRecord = 0x00AAB384;

	/// <summary>The float table (<c>0x0093C670</c>) added after the signed integer load to make it unsigned (0 and 2^32).</summary>
	public const uint UnsignedFixupTable = 0x0093C670;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static uint CallSlot(uint instance, uint slot, INativeMemory memory, IPlayerObjectStateHost host, ReadOnlySpan<uint> arguments) =>
		host.CallVirtual(instance, memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot)), arguments);

	/// <summary>
	/// The <c>0x00687C48</c> test (battle stat scaling active), read through memory: the flag at <c>0x00A942C0</c> is one and the validated rule flag is one.
	/// </summary>
	private static bool IsBattleScalingActive(INativeMemory memory, IPlayerObjectStateHost host)
	{
		if (Read(memory, BattleModeGlobal) != 1)
			return false;
		return (sbyte)host.ValidateRuleFlag(ChallengeRuleRecord) == 1;
	}

	/// <summary>
	/// The <c>0x00686984</c> function: stores the control mode, derives the movement state word from it, refreshes the player and reports whether it did.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="mode">The control mode (signed).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>One when the mode is accepted and the slot model refresh did not return one; zero otherwise.</returns>
	[Original(0x00686984)]
	public static uint SetControlMode(uint instance, int mode, INativeMemory memory, IPlayerObjectStateHost host)
	{
		memory.WriteUInt32(instance + 0x3F4, (uint)mode);
		ushort state;
		if (mode < 4)
			state = 1;
		else if (mode == 4)
			state = 2;
		else if (mode == 5)
			state = 3;
		else if (mode == 6)
			state = 6;
		else if (mode == 7)
			state = 7;
		else
			return 0;
		memory.WriteUInt16(instance + 0x32C, state);
		memory.WriteUInt32(instance + 0x30, Read(memory, instance + 0x30) | 0x10000000u);
		host.ResetModeMovement(instance);
		return host.RefreshSlotModel(instance) == 1 ? 0u : 1u;
	}

	/// <summary>
	/// The <c>0x006871F0</c> function: resets the player and copies the fields of a base data record into it.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="record">The base data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006871F0)]
	public static void CopyBaseData(uint instance, uint record, INativeMemory memory, IPlayerObjectStateHost host)
	{
		host.ResetPlayerState(instance);
		memory.WriteUInt16(instance + 0x1C, memory.ReadUInt16(record));
		memory.WriteUInt16(instance + 0x2E, memory.ReadUInt16(record + 2));
		memory.WriteUInt32(instance + 0x30, Read(memory, record + 4));
		memory.WriteUInt32(instance + 0x5C, Read(memory, record + 0x14));
		memory.WriteUInt32(instance + 0x60, Read(memory, record + 0x18));
		memory.WriteUInt32(instance + 0x64, Read(memory, record + 0x1C));
		memory.WriteUInt16(instance + 0x32E, memory.ReadUInt16(record + 0x20));
		memory.WriteUInt16(instance + 0x334, memory.ReadUInt16(record + 0x22));
		memory.WriteUInt32(instance + 0xEB0, Read(memory, record + 0x68));
		memory.WriteUInt32(instance + 0xEB4, Read(memory, record + 0x6C));
		memory.WriteUInt32(instance + 0x8FC, Read(memory, record + 0x70));
		memory.WriteUInt32(instance + 0x900, Read(memory, record + 0x74));
		memory.WriteUInt16(instance + 0x904, memory.ReadUInt16(record + 0x78));
		memory.WriteUInt16(instance + 0x906, memory.ReadUInt16(record + 0x7A));
		memory.WriteUInt32(instance + 0x908, Read(memory, record + 0x7C));
		memory.WriteUInt32(instance + 0x90C, Read(memory, record + 0x80));
		memory.WriteUInt32(instance + 0x910, Read(memory, record + 0x84));
		memory.WriteUInt32(instance + 0x914, Read(memory, record + 0x88));
		memory.WriteUInt32(instance + 0x918, Read(memory, record + 0x8C));
		memory.WriteUInt32(instance + 0x91C, Read(memory, record + 0x90));
		memory.WriteUInt32(instance + 0x92C, Read(memory, record + 0x94));
		memory.WriteUInt16(instance + 0x808, memory.ReadUInt16(record + 0x98));
		memory.WriteUInt16(instance + 0x80A, memory.ReadUInt16(record + 0x9A));
		memory.WriteUInt32(instance + 0x80C, Read(memory, record + 0x9C));
		memory.WriteUInt32(instance + 0x810, Read(memory, record + 0xA0));
		memory.WriteUInt32(instance + 0x814, Read(memory, record + 0xA4));
		memory.WriteUInt32(instance + 0x818, Read(memory, record + 0xA8));
		memory.WriteUInt32(instance + 0x3EC, Read(memory, record + 0xAC));
		memory.WriteUInt32(instance + 0x3F0, Read(memory, record + 0x4A8));
		memory.WriteUInt32(instance + 0x33C, Read(memory, record + 0xB0));
		memory.WriteUInt32(instance + 0x3C8, Read(memory, record + 0x64));
	}

	/// <summary>
	/// The <c>0x00687348</c> function: copies the equipment bytes and ids from a character record, applies its appearance block and runs the flagged state handlers.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="record">The character record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687348)]
	public static void ApplyCharacterRecord(uint instance, uint record, INativeMemory memory, IPlayerObjectStateHost host)
	{
		memory.WriteUInt16(instance + 0x2C0, memory.ReadUInt16(record + 0x24));
		memory.WriteUInt16(instance + 0x2C2, memory.ReadUInt16(record + 0x26));
		memory.WriteByte(instance + 0x384, memory.ReadByte(record + 0x243));
		memory.WriteByte(instance + 0x385, memory.ReadByte(record + 0x25F));
		memory.WriteByte(instance + 0x386, memory.ReadByte(record + 0x27B));
		memory.WriteByte(instance + 0x387, memory.ReadByte(record + 0x297));
		memory.WriteByte(instance + 0x388, memory.ReadByte(record + 0x2B3));
		host.ApplyAppearanceBlock(instance, record + 0x138);
		memory.WriteUInt16(instance + 0x334, memory.ReadUInt16(record + 0x22));
		ApplyFlaggedStateHandlers(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x006873CC</c> function: for each set flag bit of the player flags at <c>+0x30</c> (re-read after every handler) runs the matching state handler with a zero argument.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006873CC)]
	public static void ApplyFlaggedStateHandlers(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		uint flags = Read(memory, instance + 0x30);
		if ((flags & 1) != 0)
		{
			DispatchStateHandler(instance, 0xF, 0, memory, host);
			flags = Read(memory, instance + 0x30);
		}

		if ((flags & 2) != 0)
		{
			DispatchStateHandler(instance, 0x10, 0, memory, host);
			flags = Read(memory, instance + 0x30);
		}

		if ((flags & 0x40) != 0)
		{
			DispatchStateHandler(instance, 7, 0, memory, host);
			flags = Read(memory, instance + 0x30);
		}

		if ((flags & 8) != 0)
		{
			DispatchStateHandler(instance, 0x11, 0, memory, host);
			flags = Read(memory, instance + 0x30);
		}

		if ((flags & 0x10) != 0)
		{
			DispatchStateHandler(instance, 0x12, 0, memory, host);
			flags = Read(memory, instance + 0x30);
		}

		if ((flags & 0x20) != 0)
		{
			DispatchStateHandler(instance, 2, 0, memory, host);
			flags = Read(memory, instance + 0x30);
		}

		if ((flags & 4) != 0)
			DispatchStateHandler(instance, 3, 0, memory, host);
	}

	/// <summary>
	/// The <c>0x0068749C</c> function: runs the player's virtual state handler that belongs to a state code from 2 to 0x12 (jump table <c>0x0093C538</c>); other codes do nothing.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="code">The state code.</param>
	/// <param name="argument">The second stack argument, passed to the two-argument handlers.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x0068749C)]
	public static void DispatchStateHandler(uint instance, uint code, uint argument, INativeMemory memory, IPlayerObjectStateHost host)
	{
		if (unchecked(code - 2) > 0x10)
			return;
		switch (code)
		{
			case 2: CallSlot(instance, 0xC8, memory, host, [0]); break;
			case 3: CallSlot(instance, 0xCC, memory, host, []); break;
			case 7: CallSlot(instance, 0xD0, memory, host, []); break;
			case 9:
			case 11: CallSlot(instance, 0xD4, memory, host, [code, argument]); break;
			case 10:
			case 12: CallSlot(instance, 0xD8, memory, host, [code, argument]); break;
			case 15: CallSlot(instance, 0xB8, memory, host, []); break;
			case 16: CallSlot(instance, 0xBC, memory, host, []); break;
			case 17: CallSlot(instance, 0xC0, memory, host, []); break;
			case 18: CallSlot(instance, 0xC4, memory, host, []); break;
		}
	}

	/// <summary>
	/// The <c>0x00687520</c> function: sets both position triples from a spawn record, derives the anchor and mirrors the X and Z into <c>+0x788</c> and <c>+0x78C</c>.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="record">The spawn record (position at <c>+8</c>).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687520)]
	public static void SetSpawnPosition(uint instance, uint record, INativeMemory memory, IPlayerObjectStateHost host)
	{
		uint x = Read(memory, record + 8);
		uint y = Read(memory, record + 0xC);
		uint z = Read(memory, record + 0x10);
		memory.WriteUInt32(instance + 0x38, x);
		memory.WriteUInt32(instance + 0x3C, y);
		memory.WriteUInt32(instance + 0x40, z);
		memory.WriteUInt32(instance + 0x44, x);
		memory.WriteUInt32(instance + 0x48, y);
		memory.WriteUInt32(instance + 0x4C, z);
		host.ApplyPositionChange(instance);
		uint anchorX = Read(memory, instance + 0x38);
		uint anchorZ = Read(memory, instance + 0x40);
		memory.WriteUInt32(instance + 0x788, anchorX);
		memory.WriteUInt32(instance + 0x78C, anchorZ);
	}

	/// <summary>
	/// The <c>0x00687560</c> function (its stack argument is not read): points the player at its slot's record block, selects the body variant, tells the body object the slot and refreshes the body motion.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687560)]
	public static void RebindSlotRecord(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		uint slot = memory.ReadUInt16(instance + 0x1C);
		memory.WriteUInt32(instance + 0xE0, unchecked((slot << 12) + Read(memory, SlotRecordBaseGlobal)));
		SelectBodyVariantIndex(instance, memory);
		uint body = Read(memory, instance + 0x38C);
		CallSlot(body, 0xC, memory, host, [memory.ReadUInt16(instance + 0x1C)]);
		ApplyBodyMotionTable(instance, memory, host);
		RefreshBodyMotion(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x006875A0</c> function: maps the signed body byte at <c>+0x961</c> (0..11) to the body variant index stored at <c>+4</c> of the body object; other values store nothing.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006875A0)]
	public static void SelectBodyVariantIndex(uint instance, INativeMemory memory)
	{
		sbyte body = (sbyte)memory.ReadByte(instance + 0x961);
		if (unchecked((uint)body) > 0xB)
			return;
		uint variant = body switch
		{
			1 or 5 or 8 => 1u,
			6 => 2u,
			10 => 3u,
			9 => 4u,
			11 => 5u,
			_ => 0u,
		};
		memory.WriteUInt32(Read(memory, instance + 0x38C) + 4, variant);
	}

	/// <summary>
	/// The <c>0x00687610</c> function: looks up the motion table of the current body variant and pose through the body object and applies the motion.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687610)]
	public static void ApplyBodyMotionTable(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		uint body = Read(memory, instance + 0x38C);
		uint variant = GetBodyVariant(instance, memory, host);
		int pose = GetBodyPose(instance, memory, host);
		uint table = CallSlot(body, 0x14, memory, host, [variant, unchecked((uint)pose)]);
		uint current = Read(memory, instance + 0x38C);
		uint frames = CallSlot(current, 0x130, memory, host, []);
		uint speed = host.GetMotionSpeed(instance);
		host.ApplyBodyMotion(instance, table, frames, speed);
	}

	/// <summary>
	/// The <c>0x00687660</c> function: reads the body variant from the body object.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The body variant.</returns>
	[Original(0x00687660)]
	public static uint GetBodyVariant(uint instance, INativeMemory memory, IPlayerObjectStateHost host) =>
		host.ReadBodyVariant(Read(memory, instance + 0x38C) + 4);

	/// <summary>
	/// The <c>0x00687670</c> function: reads the body pose from the body object, sign-extended from 16 bits.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The body pose.</returns>
	[Original(0x00687670)]
	public static int GetBodyPose(uint instance, INativeMemory memory, IPlayerObjectStateHost host) =>
		(short)host.ReadBodyPose(Read(memory, instance + 0x38C) + 4);

	/// <summary>
	/// The <c>0x00687684</c> function: resets the body pose when the current area is outside the area list, then reapplies the motion, redraws the body and ends the action state.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687684)]
	public static void RefreshBodyMotion(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		if (host.IsAreaOutsideList() == 0)
			SetBodyPose(instance, 0, memory, host);
		ApplyBodyMotionTable(instance, memory, host);
		DrawBodyModel(instance, memory, host);
		EndActionState(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x006876B0</c> function: draws the player's body model under a matrix translated to the position and rotated about Y by the heading at <c>+0x60</c>.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006876B0)]
	public static void DrawBodyModel(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(Read(memory, instance + 0x60));
		uint size = Read(memory, instance + 0xE0);
		host.DrawBodyModel(instance, Read(memory, instance + 0xF8), 0, size);
		host.PopMatrix();
	}

	/// <summary>
	/// The <c>0x006876E8</c> function: in state 2 for the local player clears bit 2 of <c>+0x33C</c> and restarts the idle (or the default motion) or starts state 1 or 0x18; in any other state runs the idle step.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006876E8)]
	public static void EndActionState(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		if ((short)memory.ReadUInt16(instance + 0x32C) != 2)
		{
			host.RunIdleStep(instance);
			return;
		}

		if (IsLocalPlayer(instance, memory) == 0)
			return;
		uint changed = Read(memory, instance + 0x33C) & 0xFFFFFFFBu;
		uint flags = Read(memory, instance + 0x30);
		memory.WriteUInt32(instance + 0x33C, changed);
		if ((flags & 0x800) != 0)
		{
			host.StartPlayerState(instance, 0xF, 0);
			if ((Read(memory, instance + 0x92C) & 1) != 0)
			{
				uint body = Read(memory, instance + 0x38C);
				memory.WriteUInt16(instance + 0xB8, (ushort)CallSlot(body, 0x58, memory, host, []));
			}
			else
			{
				host.StartDefaultBodyMotion(instance);
			}

			uint state = Read(memory, instance + 0xB0);
			memory.WriteUInt32(instance + 0x6DC, 0x3F800000);
			memory.WriteUInt32(instance + 0xB0, state & 0xFFFFFFBFu);
			host.AllocateMotionRecord(instance);
			return;
		}

		if (host.IsBattleRulesActive() != 0 && (Read(memory, instance + 0x33C) & 0x4000000) != 0)
		{
			host.StartPlayerState(instance, 0x18, 0);
			return;
		}

		host.StartPlayerState(instance, 1, 0);
	}

	/// <summary>
	/// The <c>0x006877B0</c> function: whether the player's tag at <c>+0x3F0</c> equals the global at <c>0x00AAFCA0</c>.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>One when equal, otherwise zero.</returns>
	[Original(0x006877B0)]
	public static uint IsLocalPlayer(uint instance, INativeMemory memory) =>
		Read(memory, instance + 0x3F0) == Read(memory, LocalPlayerTagGlobal) ? 1u : 0u;

	/// <summary>
	/// The <c>0x006877C8</c> function (its stack argument is not read): clears the counter at <c>+0x634</c>.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006877C8)]
	public static void ClearActionCounter(uint instance, INativeMemory memory) => memory.WriteUInt32(instance + 0x634, 0);

	/// <summary>
	/// The <c>0x006877D8</c> function: rebuilds the inventory from a character record's item list (count at <c>+0x15C</c>, entries of 0x1C bytes from <c>+0x160</c>), re-equipping the entries flagged held.
	/// A record address of <c>0xFFFFFEA0</c> wraps the entry pointer to zero and skips the list; the original then still reads the count at <c>+0x15C</c> first.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="record">The character record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x006877D8)]
	public static void RestoreHeldItems(uint instance, uint record, INativeMemory memory, IPlayerObjectStateHost host)
	{
		memory.WriteUInt32(instance + 0xDF4, 0);
		host.BuildInventory(instance);
		SetBodyPose(instance, 0, memory, host);
		int count = (int)Read(memory, record + 0x15C);
		uint entry = unchecked(record + 0x160);
		if (entry != 0)
		{
			SetBodyPose(instance, 0, memory, host);
			for (int index = 0; index < count; index++, entry += 0x1C)
			{
				uint item = host.FindItemByKey(entry + 8);
				if (item == 0 || AddItemToInventory(instance, item, memory, host) == 0 || (Read(memory, entry + 4) & 8) == 0)
					continue;
				int slot = (sbyte)CallSlot(item, 0x7C, memory, host, []);
				if (host.IsHeldSlotTaken(instance + 0xDF8, unchecked((uint)slot)) != 0)
					continue;
				slot = (sbyte)CallSlot(item, 0x7C, memory, host, []);
				memory.WriteUInt32(unchecked(instance + (uint)(slot * 4) + 0xDF8), item);
				memory.WriteUInt32(instance + 0x33C, Read(memory, instance + 0x33C) | 0x20000u);
				CallSlot(item, 0x48, memory, host, []);
				memory.WriteUInt32(instance + 0x33C, Read(memory, instance + 0x33C) & 0xFFFDFFFFu);
			}

			if (host.IsAreaOutsideList() == 0)
				SetBodyPose(instance, 0, memory, host);
		}

		memory.WriteUInt32(instance + 0xEBC, unchecked(((uint)memory.ReadUInt16(instance + 0x1C) << 11) + Read(memory, SlotInventoryBaseGlobal)));
	}

	/// <summary>
	/// The <c>0x00687904</c> function: takes an item into the player's inventory and returns the new inventory node (zero when nothing was added).
	/// Kind 4 items apply their key value and are dropped; kind 3 items that stack into an existing entry are merged instead of getting a node.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="item">The item (may be zero).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>The node, or zero.</returns>
	[Original(0x00687904)]
	public static uint AddItemToInventory(uint instance, uint item, INativeMemory memory, IPlayerObjectStateHost host)
	{
		if (item == 0)
			return 0;
		uint kind = memory.ReadByte(item + 0xF2);
		if (kind == 4)
		{
			uint keyValue = host.GetItemKeyValue(item);
			host.ApplyItemKeyValue(instance, keyValue);
			SetBattleStatValue(instance, host.GetItemKeyValue(item), memory, host);
			CallSlot(item, 0x6C, memory, host, []);
			if (IsLocalPlayer(instance, memory) != 0)
				host.SendMessage(0x571, instance + 0x38, 0, 0);
			return 0;
		}

		if (CanAcceptItem(instance, item, memory, host) == 0)
			return 0;
		if (kind > 3)
			return 0;
		if (kind == 3 && host.IsStackableItem(kind, memory.ReadByte(item + 0xF3)) != 0)
		{
			byte[] key = new byte[0x14];
			host.ReadItemKey(item, key);
			uint entry = host.FindInventoryEntry(Read(memory, instance + 0xDF4), key);
			if (entry != 0)
			{
				uint amount = CallSlot(item, 0x88, memory, host, []);
				if (amount == 0)
					amount = 1;
				uint holder = host.GetEntryHolder(entry);
				if (holder != 0)
					CallSlot(holder, 0x90, memory, host, [amount]);
				CallSlot(item, 0x6C, memory, host, []);
				return 0;
			}
		}

		uint node = host.Allocate(0x20);
		if (node == 0)
			return 0;
		host.ConstructInventoryNode(node, Read(memory, Read(memory, instance + 0xDF4) + 0x1C4));
		host.AttachItemToNode(node, item);
		uint inventory = Read(memory, instance + 0xDF4);
		memory.WriteUInt16(inventory + 0x1C, unchecked((ushort)(memory.ReadUInt16(inventory + 0x1C) + 1)));
		host.SetItemHeldFlag(item, 1);
		host.SetItemInventoryValue(item, Read(memory, Read(memory, instance + 0xDF4) + 0x1C8));
		host.SetItemOwner(item, memory.ReadUInt16(instance + 0x1C));
		return node;
	}

	/// <summary>
	/// The <c>0x00687BF8</c> function: while the movement state is 1 and the challenge rule state is 2 and battle scaling is active, stores the value as a float at <c>+0x874</c>.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="value">The signed value.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687BF8)]
	public static void SetBattleStatValue(uint instance, uint value, INativeMemory memory, IPlayerObjectStateHost host)
	{
		if ((short)memory.ReadUInt16(instance + 0x32C) != 1)
			return;
		if ((byte)host.GetChallengeRuleState(ChallengeRuleRecord) != 2)
			return;
		if (!IsBattleScalingActive(memory, host))
			return;
		memory.WriteUInt32(instance + 0x874, BitConverter.SingleToUInt32Bits((float)unchecked((int)value)));
	}

	/// <summary>
	/// The <c>0x00687C70</c> function: reads the item's inventory key and tests whether the inventory can take it.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="item">The item.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>One when it can, otherwise zero.</returns>
	[Original(0x00687C70)]
	public static uint CanAcceptItem(uint instance, uint item, INativeMemory memory, IPlayerObjectStateHost host)
	{
		byte[] key = new byte[0x14];
		host.ReadItemKey(item, key);
		return CanAcceptItemKey(instance, key, memory, host);
	}

	/// <summary>
	/// The <c>0x00687C98</c> function: whether the inventory can take an item with this key (a key of kind 4 tests the meseta cap <c>0xF423F</c> at <c>+0x20</c> of the record at <c>+0x2B4</c>).
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="key">The 0x14-byte inventory key.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	/// <returns>One when it can, otherwise zero.</returns>
	[Original(0x00687C98)]
	public static uint CanAcceptItemKey(uint instance, ReadOnlySpan<byte> key, INativeMemory memory, IPlayerObjectStateHost host)
	{
		if (host.IsItemKeyValid(key) != 0)
		{
			if (key[0] == 4)
				return (int)Read(memory, Read(memory, instance + 0x2B4) + 0x20) >= 0xF423F ? 0u : 1u;
			uint entry = host.FindInventoryEntry(Read(memory, instance + 0xDF4), key);
			if (entry != 0)
			{
				uint holder = host.GetEntryHolder(entry);
				if (holder == 0)
					return 0;
				int held = (int)host.GetHolderCount(holder);
				int taken = (int)CallSlot(holder, 0x88, memory, host, []);
				int needed = (int)host.GetItemKeyStackSize(key);
				return held - taken >= needed ? 1u : 0u;
			}
		}

		return (short)memory.ReadUInt16(Read(memory, instance + 0xDF4) + 0x1C) < 0x1E ? 1u : 0u;
	}

	/// <summary>
	/// The <c>0x00687D30</c> function: when the pose mode record holds mode 10 or 11 and the body's pose differs from the (16-bit sign-extended) requested pose, sets the pose through the body object and reapplies the pose motion entry.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="pose">The requested pose; only the low 16 bits are used.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687D30)]
	public static void SetBodyPose(uint instance, uint pose, INativeMemory memory, IPlayerObjectStateHost host)
	{
		uint requested = unchecked((uint)(int)(short)pose);
		if (host.ReadBodyPose(Read(memory, instance + 0x38C) + 4) == requested)
			return;
		if (host.IsPoseModeActive(PoseModeRecord) == 0)
			return;
		uint body = Read(memory, instance + 0x38C);
		uint slot = memory.ReadUInt16(instance + 0x1C);
		uint variant = GetBodyVariant(instance, memory, host);
		CallSlot(body, 0x10, memory, host, [slot, variant, requested]);
		ApplyPoseMotionEntry(instance, memory, host);
	}

	/// <summary>
	/// The <c>0x00687D88</c> function: loads the body motion table, selects the entry for the current motion index, copies its fields into the player, converts the unsigned word at <c>+4</c> of the motion record to a float and zeroes the threshold at <c>+0xC0</c> unless the float exceeds it.
	/// Entry flag <c>0x20000000</c> also sets bit 7 of the word at <c>+0xA</c> of the motion record.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687D88)]
	public static void ApplyPoseMotionEntry(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		uint body = Read(memory, instance + 0x38C);
		uint variant = GetBodyVariant(instance, memory, host);
		int pose = GetBodyPose(instance, memory, host);
		memory.WriteUInt32(instance + 0xD8, CallSlot(body, 0x14, memory, host, [variant, unchecked((uint)pose)]));
		host.SelectMotionEntry(instance, unchecked((uint)(int)(short)memory.ReadUInt16(instance + 0xB8)));
		int index = (short)memory.ReadUInt16(instance + 0xB8);
		uint table = Read(memory, instance + 0xD8);
		uint entry = unchecked(table + (uint)((index + index) * 8));
		memory.WriteUInt32(instance + 0xC8, Read(memory, entry + 8));
		ushort entryWord = memory.ReadUInt16(entry);
		uint record = Read(memory, instance + 0xF8);
		memory.WriteUInt16(instance + 0xF4, entryWord);
		int amount = (int)Read(memory, record + 4);
		double value = amount + (double)ReadSingle(memory, UnsignedFixupTable + (uint)((amount >> 31) & 1) * 4);
		memory.WriteUInt32(instance + 0xC4, BitConverter.SingleToUInt32Bits((float)value));
		memory.WriteUInt32(instance + 0xB0, Read(memory, instance + 0xB0) & 0xFFFFFFFBu);
		uint flags = Read(memory, entry + 0xC);
		memory.WriteUInt32(instance + 0xB4, flags);
		if ((flags & 0x20000000) != 0)
		{
			memory.WriteUInt16(record + 0xA, (ushort)(memory.ReadUInt16(record + 0xA) | 0x80));
			value = ReadSingle(memory, instance + 0xC4);
		}

		if (!(value > ReadSingle(memory, instance + 0xC0)))
			memory.WriteUInt32(instance + 0xC0, 0);
	}

	/// <summary>
	/// The <c>0x00687E54</c> function (its stack argument is not read): clears the frame state, sets bit 22 of <c>+0x33C</c> and clears the frame record at <c>+0x70C</c>.
	/// </summary>
	/// <param name="instance">The player object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The native callees.</param>
	[Original(0x00687E54)]
	public static void ResetFrameState(uint instance, INativeMemory memory, IPlayerObjectStateHost host)
	{
		host.ClearFrameState(instance);
		memory.WriteUInt32(instance + 0x33C, Read(memory, instance + 0x33C) | 0x400000u);
		host.ClearFrameRecord(instance + 0x70C);
	}
}
