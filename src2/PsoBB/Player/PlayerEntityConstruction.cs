using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player entity constructor at <c>0x006862E8</c>; every one is a host method.</summary>
public interface IPlayerEntityConstructionHost
{
	/// <summary>0x00770748: the collision object base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructCollisionBase(uint instance, uint parent);

	/// <summary>0x006A8CAC: constructs the member at +0x358 (thiscall).</summary>
	void ConstructMember358(uint member);

	/// <summary>0x006A6E50: constructs the member at +0x380 (thiscall).</summary>
	void ConstructMember380(uint member);

	/// <summary>0x006A3754: constructs the member at +0x390 (thiscall).</summary>
	void ConstructMember390(uint member);

	/// <summary>0x006ACC9C: constructs the member at +0x460 (thiscall).</summary>
	void ConstructMember460(uint member);

	/// <summary>0x006A7D34: constructs the member at +0x4E4 (thiscall).</summary>
	void ConstructMember4E4(uint member);

	/// <summary>0x00858736: constructs an array of elements (stdcall, five arguments, ret 0x14): the array, the element size, the count, the element table and the element constructor.</summary>
	void ConstructArray(uint array, uint elementSize, uint count, uint table, uint constructor);

	/// <summary>0x006A7BBC: constructs the member at +0x628 (thiscall).</summary>
	void ConstructMember628(uint member);

	/// <summary>0x006989E0: constructs the member at +0x6B8 (thiscall).</summary>
	void ConstructMember6B8(uint member);

	/// <summary>0x006982EC: constructs the member at +0x6E0 (thiscall).</summary>
	void ConstructMember6E0(uint member);

	/// <summary>0x007C11C0: constructs the member at +0x724 (thiscall).</summary>
	void ConstructMember724(uint member);

	/// <summary>0x00697F48: constructs the member at +0x784 (thiscall).</summary>
	void ConstructMember784(uint member);

	/// <summary>0x006A90E4: constructs the member at +0x82C (thiscall).</summary>
	void ConstructMember82C(uint member);

	/// <summary>0x006989D0: constructs the member at +0x89C (thiscall).</summary>
	void ConstructMember89C(uint member);

	/// <summary>0x006A2E30: resets the compact combo slot list at +0x8D0 (thiscall).</summary>
	void ResetComboSlots(uint member);

	/// <summary>0x006A2EBC: resets the full action command buffer at +0x8A4 (thiscall).</summary>
	void ResetActionBuffer(uint member);

	/// <summary>0x00696454: initializes the player entity from its globals (thiscall).</summary>
	void InitializeEntity(uint instance);

	/// <summary>0x00686984: applies the setup argument to the player entity (thiscall, one argument, ret 4).</summary>
	void ApplySetupArgument(uint instance, uint argument);

	/// <summary>0x00696370: applies the block at +0x370 of the base data to the entity (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataBlock(uint instance, uint block);

	/// <summary>0x006960E4: applies the block at +0x34C of the base data (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataStats(uint instance, uint block);

	/// <summary>0x00695E00: a setup step on the entity (thiscall).</summary>
	void RunSetupStepA(uint instance);

	/// <summary>0x00695FFC: a setup step on the entity (thiscall).</summary>
	void RunSetupStepB(uint instance);

	/// <summary>0x00696334: a setup step taking the setup argument (thiscall, one argument, ret 4).</summary>
	void RunSetupStepWithArgument(uint instance, uint argument);

	/// <summary>0x00696060: a setup step taking the base data (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataA(uint instance, uint baseData);

	/// <summary>0x00695DAC: a setup step taking the block at +0x3E0 of the base data (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataAppearance(uint instance, uint block);

	/// <summary>0x00695C10: a setup step taking the base data (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataB(uint instance, uint baseData);

	/// <summary>0x00695D8C: a setup step on the entity (thiscall).</summary>
	void RunSetupStepC(uint instance);

	/// <summary>0x00696038: a setup step on the entity (thiscall).</summary>
	void RunSetupStepD(uint instance);

	/// <summary>0x00695B48: a setup step taking the base data (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataC(uint instance, uint baseData);

	/// <summary>0x00695AD4: a setup step taking the base data (thiscall, one argument, ret 4).</summary>
	void ApplyBaseDataD(uint instance, uint baseData);

	/// <summary>0x0078168C: a call with the entity's player index word (cdecl, one argument).</summary>
	void NotifyPlayerIndex(uint index);
}

/// <summary>The player entity (vtable <c>0x00B39460</c>) constructor at <c>0x006862E8</c>.</summary>
public static class PlayerEntityConstruction
{
	/// <summary>The player entity vtable stored at +0.</summary>
	public const uint Vtable = 0x00B39460;

	/// <summary>The vtable stored at +0x34C.</summary>
	public const uint SecondVtable = 0x00B39440;

	/// <summary>The vtable stored at +0x71C.</summary>
	public const uint ThirdVtable = 0x00B39454;

	/// <summary>The global dword copied to +4.</summary>
	public const uint EntityGlobal = 0x009CB9A8;

	/// <summary>The per-player table of 68-byte rows indexed by the player index; the dword at the row start is copied to +0xEB8.</summary>
	public const uint PlayerTable = 0x00AAAD00;

	private const uint ArrayTable = 0x004DA288;
	private const uint ArrayConstructor = 0x0061CDB0;

	/// <summary>
	/// Constructs the player entity at <paramref name="instance"/> from the parent, the player index, the setup argument and the base data record, and returns the instance.
	/// The table row read for a large player index lies outside the table, as in the original.
	/// </summary>
	[Original(0x006862E8)]
	public static uint Construct(uint instance, uint parent, uint playerIndex, uint setupArgument, uint baseData, INativeMemory memory, IPlayerEntityConstructionHost host)
	{
		host.ConstructCollisionBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteByte(instance + 0x354, 0);
		memory.WriteUInt32(instance + 0x34C, SecondVtable);
		memory.WriteByte(instance + 0x355, 0);
		memory.WriteUInt16(instance + 0x356, 0);
		memory.WriteUInt32(instance + 0x350, 0);
		host.ConstructMember358(instance + 0x358);
		memory.WriteUInt32(instance + 0x36C, 0);
		memory.WriteUInt32(instance + 0x370, 0xFFFFFFFF);
		host.ConstructMember380(instance + 0x380);
		host.ConstructMember390(instance + 0x390);
		memory.WriteUInt32(instance + 0x454, 0);
		memory.WriteUInt32(instance + 0x470, 0);
		for (uint slot = instance + 0x480, count = 10; count != 0; slot += 4, count--)
		{
			memory.WriteUInt16(slot, 0xFFFF);
			memory.WriteUInt16(slot + 2, 0);
		}

		host.ConstructMember460(instance + 0x460);
		host.ConstructMember4E4(instance + 0x4E4);
		host.ConstructArray(instance + 0x53C, 4, 0xE, ArrayTable, ArrayConstructor);
		host.ConstructArray(instance + 0x574, 4, 0xE, ArrayTable, ArrayConstructor);
		memory.WriteUInt32(instance + 0x538, 0);
		host.ConstructArray(instance + 0x5B0, 4, 0xE, ArrayTable, ArrayConstructor);
		host.ConstructArray(instance + 0x5E8, 4, 0xE, ArrayTable, ArrayConstructor);
		memory.WriteUInt32(instance + 0x5AC, 0);
		host.ConstructMember628(instance + 0x628);
		memory.WriteUInt32(instance + 0x6A8, 0);
		memory.WriteUInt32(instance + 0x68C, 0);
		memory.WriteUInt32(instance + 0x6A4, 0);
		memory.WriteUInt16(instance + 0x688, 0xFFFF);
		memory.WriteUInt32(instance + 0x6A0, 0);
		memory.WriteUInt32(instance + 0x6B4, 0);
		memory.WriteUInt32(instance + 0x6B0, 0);
		memory.WriteUInt32(instance + 0x6AC, 0);
		memory.WriteUInt32(instance + 0x690, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x69C, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x698, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x694, 0x3ECCCCCD);
		memory.WriteUInt32(instance + 0x6C4, 0);
		host.ConstructMember6B8(instance + 0x6B8);
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt16(instance + 0x6CA, 0);
		memory.WriteUInt32(instance + 0x6CC, 0);
		memory.WriteUInt16(instance + 0x6D0, 0);
		memory.WriteUInt32(instance + 0x6D4, 0);
		memory.WriteUInt32(instance + 0x6D8, 0);
		memory.WriteUInt32(instance + 0x6DC, 0);
		host.ConstructMember6E0(instance + 0x6E0);
		memory.WriteUInt32(instance + 0x710, 0);
		memory.WriteUInt16(instance + 0x70C, 0xFFFF);
		memory.WriteUInt16(instance + 0x70E, 0);
		memory.WriteUInt32(instance + 0x718, 0);
		memory.WriteUInt32(instance + 0x714, 0);
		memory.WriteUInt32(instance + 0x71C, ThirdVtable);
		memory.WriteUInt32(instance + 0x720, 0);
		host.ConstructMember724(instance + 0x724);
		memory.WriteUInt32(instance + 0x740, 0);
		memory.WriteUInt32(instance + 0x734, 0);
		memory.WriteUInt32(instance + 0x73C, 0);
		memory.WriteUInt32(instance + 0x730, 0);
		memory.WriteUInt32(instance + 0x738, 0);
		memory.WriteUInt32(instance + 0x744, 0x3F800000);
		memory.WriteUInt32(instance + 0x748, 0x3F800000);
		memory.WriteUInt32(instance + 0x74C, 0x3F800000);
		memory.WriteUInt16(instance + 0x750, 0xFFFF);
		memory.WriteUInt32(instance + 0x754, 0);
		host.ConstructMember784(instance + 0x784);
		memory.WriteUInt32(instance + 0x810, 0);
		memory.WriteUInt16(instance + 0x808, 0);
		memory.WriteUInt32(instance + 0x818, 0);
		memory.WriteUInt16(instance + 0x80A, 0);
		memory.WriteUInt32(instance + 0x814, 0);
		memory.WriteUInt16(instance + 0x81C, 0xFFFF);
		memory.WriteUInt16(instance + 0x81E, 0);
		memory.WriteUInt32(instance + 0x828, 0);
		memory.WriteUInt32(instance + 0x824, 0);
		memory.WriteUInt32(instance + 0x820, 0);
		host.ConstructMember82C(instance + 0x82C);
		host.ConstructMember89C(instance + 0x89C);
		memory.WriteUInt32(instance + 0x8A0, 0);
		memory.WriteUInt32(instance + 0x8AC, 0);
		for (uint slot = instance + 0x8D4, count = 10; count != 0; slot += 4, count--)
		{
			memory.WriteUInt16(slot, 0xFFFF);
			memory.WriteUInt16(slot + 2, 0);
		}

		host.ResetComboSlots(instance + 0x8D0);
		host.ResetActionBuffer(instance + 0x8A4);
		memory.WriteUInt32(instance + 0x8FC, 0);
		memory.WriteUInt32(instance + 0x900, 0);
		memory.WriteUInt32(instance + 0x90C, 0);
		memory.WriteUInt16(instance + 0x904, 0xFFFF);
		memory.WriteUInt32(instance + 0x910, 0);
		memory.WriteUInt32(instance + 0x908, 0);
		memory.WriteUInt32(instance + 0x918, 0);
		memory.WriteUInt16(instance + 0x906, 0);
		memory.WriteUInt32(instance + 0x914, 0);
		memory.WriteUInt32(instance + 0x91C, 0xFFFF);
		memory.WriteUInt32(instance + 0x928, 0);
		memory.WriteUInt32(instance + 0x924, 0);
		memory.WriteUInt32(instance + 0x920, 0);
		memory.WriteUInt32(instance + 0x92C, 0);
		for (uint offset = 0xDF8; offset <= 0xE28; offset += 4)
			memory.WriteUInt32(instance + offset, 0);

		memory.WriteByte(instance + 0xEB0, 0);
		memory.WriteByte(instance + 0xEB1, 0);
		memory.WriteUInt16(instance + 0xEB2, 0);
		memory.WriteUInt32(instance + 0xEB4, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(EntityGlobal));
		host.InitializeEntity(instance);
		memory.WriteUInt16(instance + 0x1C, (ushort)playerIndex);
		host.ApplySetupArgument(instance, setupArgument);
		host.ApplyBaseDataBlock(instance, baseData + 0x370);
		memory.WriteUInt16(instance + 0x2C0, memory.ReadByte(baseData + 1));
		memory.WriteUInt16(instance + 0x2C2, memory.ReadByte(baseData + 2));
		memory.WriteByte(instance + 0x384, memory.ReadByte(baseData + 0xE7));
		memory.WriteByte(instance + 0x385, memory.ReadByte(baseData + 0x103));
		memory.WriteByte(instance + 0x386, memory.ReadByte(baseData + 0x11F));
		memory.WriteByte(instance + 0x387, memory.ReadByte(baseData + 0x13B));
		memory.WriteByte(instance + 0x388, memory.ReadByte(baseData + 0x157));
		host.ApplyBaseDataStats(instance, baseData + 0x34C);
		host.RunSetupStepA(instance);
		host.RunSetupStepB(instance);
		host.RunSetupStepWithArgument(instance, setupArgument);
		host.ApplyBaseDataA(instance, baseData);
		host.ApplyBaseDataAppearance(instance, baseData + 0x3E0);
		host.ApplyBaseDataB(instance, baseData);
		host.RunSetupStepC(instance);
		host.RunSetupStepD(instance);
		host.ApplyBaseDataC(instance, baseData);
		host.ApplyBaseDataD(instance, baseData);
		host.NotifyPlayerIndex(memory.ReadUInt16(instance + 0x1C));
		memory.WriteUInt32(instance + 0xEB8, memory.ReadUInt32(unchecked(PlayerTable + playerIndex * 68u)));
		return instance;
	}
}
