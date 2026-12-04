using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player character task constructor at <c>0x00686AA0</c>; the sub-object initialisers take the member address (thiscall, no arguments).</summary>
public interface IPlayerCharacterTaskConstructorHost
{
	/// <summary>0x00770748: the task entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructTaskEntity(uint instance, uint parent);

	/// <summary>0x006A8CAC: initialises the member at +0x358 (thiscall).</summary>
	void InitializeMember358(uint member);

	/// <summary>0x006A6E50: initialises the member at +0x380 (thiscall).</summary>
	void InitializeMember380(uint member);

	/// <summary>0x006A3754: initialises the member at +0x390 (thiscall).</summary>
	void InitializeMember390(uint member);

	/// <summary>0x006ACC9C: initialises the member at +0x460 (thiscall).</summary>
	void InitializeMember460(uint member);

	/// <summary>0x006A7D34: initialises the member at +0x4E4 (thiscall).</summary>
	void InitializeMember4E4(uint member);

	/// <summary>0x00858736: constructs <paramref name="count"/> elements of <paramref name="elementSize"/> bytes at <paramref name="array"/> (stdcall, five arguments, ret 0x14).</summary>
	void ConstructElementArray(uint array, uint elementSize, uint count, uint constructor, uint destructor);

	/// <summary>0x006A7BBC: initialises the member at +0x628 (thiscall).</summary>
	void InitializeMember628(uint member);

	/// <summary>0x006989E0: initialises the member at +0x6B8 (thiscall).</summary>
	void InitializeMember6B8(uint member);

	/// <summary>0x006982EC: initialises the member at +0x6E0 (thiscall).</summary>
	void InitializeMember6E0(uint member);

	/// <summary>0x007C11C0: initialises the member at +0x724 (thiscall).</summary>
	void InitializeMember724(uint member);

	/// <summary>0x00697F48: initialises the member at +0x784 (thiscall).</summary>
	void InitializeMember784(uint member);

	/// <summary>0x006A90E4: initialises the member at +0x82C (thiscall).</summary>
	void InitializeMember82C(uint member);

	/// <summary>0x006989D0: initialises the member at +0x89C (thiscall).</summary>
	void InitializeMember89C(uint member);

	/// <summary>0x006A2E30: initialises the member at +0x8D0 (thiscall).</summary>
	void InitializeMember8D0(uint member);

	/// <summary>0x006A2EBC: initialises the member at +0x8A4 (thiscall).</summary>
	void InitializeMember8A4(uint member);

	/// <summary>0x006871F0: the first pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordFirstPass(uint instance, uint record);

	/// <summary>0x00695F28: the initialiser run after the first record pass (thiscall).</summary>
	void InitializeAfterFirstRecordPass(uint instance);

	/// <summary>0x00685F9C: the initialiser run after <see cref="InitializeAfterFirstRecordPass"/> (thiscall).</summary>
	void InitializeAfterSecondStage(uint instance);

	/// <summary>0x00696370: the pass over the record's part at +0xC8, given its address (thiscall, one argument, ret 4).</summary>
	void ApplyRecordPartAtC8(uint instance, uint part);

	/// <summary>0x00687348: the second pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordSecondPass(uint instance, uint record);

	/// <summary>0x00687520: the third pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordThirdPass(uint instance, uint record);

	/// <summary>0x00687560: the fourth pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordFourthPass(uint instance, uint record);

	/// <summary>0x006877C8: the fifth pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordFifthPass(uint instance, uint record);

	/// <summary>0x006AD264: sets the value of the member at +0x460 (thiscall, one argument, ret 4); the value is the sign-extended byte at +0x961.</summary>
	void SetMember460Value(uint member, int value);

	/// <summary>0x006ACE3C: sets the mode of the member at +0x460 (thiscall, one argument, ret 4).</summary>
	void SetMember460Mode(uint member, int mode);

	/// <summary>0x00699FD8: sets one partner technique level (thiscall, two arguments, ret 8).</summary>
	void SetTechniqueLevel(uint instance, uint level, int index);

	/// <summary>0x006877D8: the sixth pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordSixthPass(uint instance, uint record);

	/// <summary>0x00687E54: the seventh pass over the character record (thiscall, one argument, ret 4).</summary>
	void ApplyRecordSeventhPass(uint instance, uint record);

	/// <summary>0x00687E80: copies the body color channels from the record (thiscall, one argument, ret 4).</summary>
	void CopyBodyColorChannels(uint instance, uint record);

	/// <summary>0x00687EB0: packs the accessory flags from the record (thiscall, one argument, ret 4).</summary>
	void PackAccessoryFlags(uint instance, uint record);
}

/// <summary>The player character task (vtable <c>0x00B39460</c>): its constructor, which clears the members and then reads the character record into them.</summary>
public static class PlayerCharacterTaskConstructor
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B39460;

	/// <summary>The table the constructor stores at +0x34C.</summary>
	public const uint TableAt34C = 0x00B39440;

	/// <summary>The table the constructor stores at +0x71C.</summary>
	public const uint TableAt71C = 0x00B39454;

	/// <summary>The global the constructor copies to +4.</summary>
	public const uint DescriptorGlobal = 0x009CB9A8;

	/// <summary>The constructor of the elements of the two arrays the constructor builds.</summary>
	public const uint ElementConstructor = 0x004DA288;

	/// <summary>The destructor of the elements of the two arrays the constructor builds.</summary>
	public const uint ElementDestructor = 0x0061CDB0;

	/// <summary>
	/// The 0x00686AA0 constructor (thiscall, two arguments, ret 8): returns the instance. The loop reading the record at +0xB4 and +0x162 reads past a short record in the original too.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The character record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The instance.</returns>
	[Original(0x00686AA0)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IPlayerCharacterTaskConstructorHost host)
	{
		host.ConstructTaskEntity(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteByte(instance + 0x354, 0);
		memory.WriteUInt32(instance + 0x34C, TableAt34C);
		memory.WriteByte(instance + 0x355, 0);
		memory.WriteUInt16(instance + 0x356, 0);
		memory.WriteUInt32(instance + 0x350, 0);
		host.InitializeMember358(instance + 0x358);
		memory.WriteUInt32(instance + 0x36C, 0);
		memory.WriteUInt32(instance + 0x370, 0xFFFFFFFF);
		host.InitializeMember380(instance + 0x380);
		host.InitializeMember390(instance + 0x390);
		memory.WriteUInt32(instance + 0x454, 0);
		memory.WriteUInt32(instance + 0x470, 0);
		for (uint slot = instance + 0x480, count = 10; count != 0; slot += 4, count--)
		{
			memory.WriteUInt16(slot, 0xFFFF);
			memory.WriteUInt16(slot + 2, 0);
		}

		host.InitializeMember460(instance + 0x460);
		host.InitializeMember4E4(instance + 0x4E4);
		host.ConstructElementArray(instance + 0x53C, 4, 0xE, ElementConstructor, ElementDestructor);
		host.ConstructElementArray(instance + 0x538 + 0x3C, 4, 0xE, ElementConstructor, ElementDestructor);
		memory.WriteUInt32(instance + 0x538, 0);
		host.ConstructElementArray(instance + 0x5B0, 4, 0xE, ElementConstructor, ElementDestructor);
		host.ConstructElementArray(instance + 0x5AC + 0x3C, 4, 0xE, ElementConstructor, ElementDestructor);
		memory.WriteUInt32(instance + 0x5AC, 0);
		host.InitializeMember628(instance + 0x628);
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
		host.InitializeMember6B8(instance + 0x6B8);
		memory.WriteUInt16(instance + 0x6C8, 0);
		memory.WriteUInt16(instance + 0x6CA, 0);
		memory.WriteUInt32(instance + 0x6CC, 0);
		memory.WriteUInt16(instance + 0x6D0, 0);
		memory.WriteUInt32(instance + 0x6D4, 0);
		memory.WriteUInt32(instance + 0x6D8, 0);
		memory.WriteUInt32(instance + 0x6DC, 0);
		host.InitializeMember6E0(instance + 0x6E0);
		memory.WriteUInt32(instance + 0x710, 0);
		memory.WriteUInt16(instance + 0x70C, 0xFFFF);
		memory.WriteUInt16(instance + 0x70E, 0);
		memory.WriteUInt32(instance + 0x718, 0);
		memory.WriteUInt32(instance + 0x714, 0);
		memory.WriteUInt32(instance + 0x71C, TableAt71C);
		memory.WriteUInt32(instance + 0x720, 0);
		host.InitializeMember724(instance + 0x724);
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
		host.InitializeMember784(instance + 0x784);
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
		host.InitializeMember82C(instance + 0x82C);
		host.InitializeMember89C(instance + 0x89C);
		memory.WriteUInt32(instance + 0x8A0, 0);
		memory.WriteUInt32(instance + 0x8AC, 0);
		for (uint slot = instance + 0x8D4, count = 10; count != 0; slot += 4, count--)
		{
			memory.WriteUInt16(slot, 0xFFFF);
			memory.WriteUInt16(slot + 2, 0);
		}

		host.InitializeMember8D0(instance + 0x8D0);
		host.InitializeMember8A4(instance + 0x8A4);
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
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.ApplyRecordFirstPass(instance, record);
		uint flags = memory.ReadUInt32(instance + 0x30);
		memory.WriteUInt32(instance + 0x3F4, 4);
		memory.WriteUInt16(instance + 0x32C, 2);
		memory.WriteUInt32(instance + 0x30, flags | 0x10000000);
		host.InitializeAfterFirstRecordPass(instance);
		host.InitializeAfterSecondStage(instance);
		host.ApplyRecordPartAtC8(instance, record + 0xC8);
		host.ApplyRecordSecondPass(instance, record);
		host.ApplyRecordThirdPass(instance, record);
		memory.WriteUInt32(instance + 0x45C, 0);
		host.ApplyRecordFourthPass(instance, record);
		host.ApplyRecordFifthPass(instance, record);
		ushort word = memory.ReadUInt16(instance + 0x1C);
		int value = unchecked((sbyte)memory.ReadByte(instance + 0x961));
		memory.WriteUInt16(instance + 0x4E4, word);
		host.SetMember460Value(instance + 0x460, value);
		host.SetMember460Mode(instance + 0x460, 0x1D);
		for (int index = 0; index < 0x13; index++)
		{
			byte level = (byte)(memory.ReadByte(record + 0xB4 + (uint)index) + memory.ReadByte(record + 0x162 + (uint)(index * 28)));
			host.SetTechniqueLevel(instance, level, index);
		}

		for (uint offset = 0; offset <= 0x38; offset += 4)
			memory.WriteUInt32(instance + 0x25C + offset, memory.ReadUInt32(record + 0x28 + offset));
		host.ApplyRecordSixthPass(instance, record);
		host.ApplyRecordSeventhPass(instance, record);
		host.CopyBodyColorChannels(instance, record);
		host.PackAccessoryFlags(instance, record);
		memory.WriteUInt16(instance + 0x334, memory.ReadUInt16(record + 0x22));
		memory.WriteUInt32(instance + 0x41C, memory.ReadUInt32(record + 0x4AC));
		memory.WriteUInt32(instance + 0x420, memory.ReadUInt32(record + 0x4B0));
		memory.WriteUInt32(instance + 0x424, memory.ReadUInt32(record + 0x4B4));
		memory.WriteUInt32(instance + 0xEB8, 0);
		return instance;
	}
}
