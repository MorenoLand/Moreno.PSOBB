using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player stat material uses (<see cref="PlayerRosterMaterials"/>).</summary>
public interface IPlayerRosterMaterialsHost
{
	/// <summary>0x00688B8C: nonzero when lobby mode is active alongside session kind 1, which multiplies a material's amount by five (no arguments).</summary>
	uint IsOfflineBattleLobbyBlocked();

	/// <summary>0x006AC458: the class stat cap record of the player (cdecl, one argument); its words at +4, +8 and +0xC cap evade, defense and luck.</summary>
	uint GetClassStatCaps(uint player);

	/// <summary>0x0069320E: adds a delta to the stat word at an address, clamped to zero and the cap (delta in <c>eax</c>, cap in <c>ecx</c>, address in <c>edx</c>).</summary>
	void AddClampedStatWord(uint delta, uint cap, uint stat);

	/// <summary>0x006A6EF4: adds an amount to one material counter of the class when it stays within the class limit (thiscall, three arguments, ret 0xC); returns 1 when it did.</summary>
	uint AddMaterialCount(uint counters, uint classId, uint kind, uint amount);

	/// <summary>0x00770BA4: adds the amount to the material word at +0x2C0 of the player (thiscall, one argument, ret 4).</summary>
	uint AddMaterialWord2C0(uint player, uint amount);

	/// <summary>0x00770C18: adds the amount to the material word at +0x2C2 of the player (thiscall, one argument, ret 4).</summary>
	uint AddMaterialWord2C2(uint player, uint amount);
}

/// <summary>The player stat material uses at <c>0x00691C54..0x00691DFC</c> (evade, defense and luck stats at +4, +8 and +0xC of the stat block at <c>[+0x2B4]</c>).</summary>
public static class PlayerRosterMaterials
{
	/// <summary>The offset of the material counter object inside the player.</summary>
	public const uint MaterialCountersOffset = 0x380;

	/// <summary>The offset of the pointer to the player's stat block.</summary>
	public const uint StatBlockOffset = 0x2B4;

	/// <summary>The offset of the signed class byte.</summary>
	public const uint ClassOffset = 0x961;

	/// <summary>Uses an evade material: adds the (possibly quintupled) amount to the evade stat and counts it as material kind 2 (thiscall, ret 4).</summary>
	[Original(0x00691C54)]
	public static uint UseEvadeMaterial(uint player, uint amount, INativeMemory memory, IPlayerRosterMaterialsHost host)
	{
		AddEvadeStat(player, ScaledAmount(amount, host), memory, host);
		return host.AddMaterialCount(player + MaterialCountersOffset, ClassId(player, memory), 2, 1);
	}

	/// <summary>Adds the low word of <paramref name="amount"/> to the evade stat word (+4), clamped by the class cap (thiscall, ret 4).</summary>
	[Original(0x00691C98)]
	public static void AddEvadeStat(uint player, uint amount, INativeMemory memory, IPlayerRosterMaterialsHost host) =>
		AddCappedStat(player, amount, 4, memory, host);

	/// <summary>Uses a defense material: adds the (possibly quintupled) amount to the defense stat and counts it as material kind 3 (thiscall, ret 4).</summary>
	[Original(0x00691CC4)]
	public static uint UseDefenseMaterial(uint player, uint amount, INativeMemory memory, IPlayerRosterMaterialsHost host)
	{
		AddDefenseStat(player, ScaledAmount(amount, host), memory, host);
		return host.AddMaterialCount(player + MaterialCountersOffset, ClassId(player, memory), 3, 1);
	}

	/// <summary>Adds the low word of <paramref name="amount"/> to the defense stat word (+8), clamped by the class cap (thiscall, ret 4).</summary>
	[Original(0x00691D08)]
	public static void AddDefenseStat(uint player, uint amount, INativeMemory memory, IPlayerRosterMaterialsHost host) =>
		AddCappedStat(player, amount, 8, memory, host);

	/// <summary>Uses a luck material: adds the (possibly quintupled) amount to the luck stat and counts it as material kind 4 (thiscall, ret 4).</summary>
	[Original(0x00691D34)]
	public static uint UseLuckMaterial(uint player, uint amount, INativeMemory memory, IPlayerRosterMaterialsHost host)
	{
		AddLuckStat(player, ScaledAmount(amount, host), memory, host);
		return host.AddMaterialCount(player + MaterialCountersOffset, ClassId(player, memory), 4, 1);
	}

	/// <summary>Adds the low word of <paramref name="amount"/> to the luck stat word (+0xC), clamped by the class cap (thiscall, ret 4).</summary>
	[Original(0x00691D78)]
	public static void AddLuckStat(uint player, uint amount, INativeMemory memory, IPlayerRosterMaterialsHost host) =>
		AddCappedStat(player, amount, 0xC, memory, host);

	/// <summary>Passes the (possibly quintupled) low byte of <paramref name="amount"/> to the +0x2C0 material word add and returns its result (thiscall, ret 4).</summary>
	[Original(0x00691DA4)]
	public static uint UseMaterialWord2C0(uint player, uint amount, IPlayerRosterMaterialsHost host) =>
		host.AddMaterialWord2C0(player, ScaledAmount(amount, host));

	/// <summary>Passes the (possibly quintupled) low byte of <paramref name="amount"/> to the +0x2C2 material word add and returns its result (thiscall, ret 4).</summary>
	[Original(0x00691DD0)]
	public static uint UseMaterialWord2C2(uint player, uint amount, IPlayerRosterMaterialsHost host) =>
		host.AddMaterialWord2C2(player, ScaledAmount(amount, host));

	private static uint ScaledAmount(uint amount, IPlayerRosterMaterialsHost host)
	{
		uint value = amount & 0xFF;
		if (host.IsOfflineBattleLobbyBlocked() != 0)
			value = (value * 5) & 0xFF;
		return value;
	}

	private static uint ClassId(uint player, INativeMemory memory) => unchecked((uint)(sbyte)memory.ReadByte(player + ClassOffset));

	private static void AddCappedStat(uint player, uint amount, uint offset, INativeMemory memory, IPlayerRosterMaterialsHost host)
	{
		uint caps = host.GetClassStatCaps(player);
		uint stat = memory.ReadUInt32(player + StatBlockOffset) + offset;
		uint cap = unchecked((uint)(short)memory.ReadUInt16(caps + offset));
		host.AddClampedStatWord(unchecked((uint)(short)amount), cap, stat);
	}
}
