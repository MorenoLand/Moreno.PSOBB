using System;
using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Player;

/// <summary>The native callees of the battle score trackers and subcommands (<see cref="PlayerBattleSubcommands"/>).</summary>
public interface IPlayerBattleSubcommandsHost
{
	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00816D30: starts a message in the shared text buffer (cdecl).</summary>
	void StartMessage();

	/// <summary>0x00816CB8: appends the string at the address to the message (cdecl, one argument).</summary>
	void AppendMessage(uint text);

	/// <summary>0x00815F24: appends a decimal number to the message (cdecl, one argument).</summary>
	void AppendMessageNumber(int value);

	/// <summary>0x00718300: shows the built message from a buffer of the given size (cdecl, two arguments).</summary>
	uint ShowMessage(uint buffer, int size);

	/// <summary>0x006A8F2C: the battle rule byte at +0xA when it is below 2, else zero (thiscall on the rules at 0x00A94290).</summary>
	uint GetBattleTeamRule(uint rules);

	/// <summary>0x006A9078: adds damage to a score tracker, weighted by the target (thiscall, two arguments, ret 8); returns the weighted delta.</summary>
	uint AccumulateBattleScore(uint tracker, uint target, int damage);

	/// <summary>0x00814298: plays a sound (cdecl, four arguments).</summary>
	uint PlaySound(int sound, uint position, uint second, uint third);

	/// <summary>0x00687C48: whether battle mode is active (cdecl).</summary>
	uint IsBattleModeActive();

	/// <summary>0x006A9800: validates a targeted subcommand record (thiscall, <c>ecx</c> points at the record on the caller's stack).</summary>
	uint ValidateTargetedSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9828: validates a subcommand record with a slot value below 13 (thiscall, <c>ecx</c> points at the record on the caller's stack).</summary>
	uint ValidateSlotSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: validates a subcommand record's sender (thiscall, <c>ecx</c> points at the record on the caller's stack).</summary>
	uint ValidateSubcommandSender(ReadOnlySpan<byte> record);

	/// <summary>0x0068D5AC: the player registered under an id, zero for 0xFFFF or an id outside 0..11 (id in <c>eax</c>).</summary>
	uint GetPlayerById(uint id);

	/// <summary>0x007B4D18: finds the field entity with an id (cdecl, one argument); zero when none.</summary>
	uint FindFieldEntity(uint id);

	/// <summary>0x007BA0BC: sets bit 30 of a collision record entry (thiscall, two arguments, ret 8).</summary>
	void MarkCollisionEntryBit30(uint player, uint collision, uint entry);

	/// <summary>0x007BA0EC: sets bit 31 of a collision record entry (thiscall, two arguments, ret 8).</summary>
	void MarkCollisionEntryBit31(uint player, uint collision, uint entry);

	/// <summary>0x008003E0: broadcasts a subcommand record and dispatches it locally (thiscall, <c>ecx</c> points at the record the caller built on its stack).</summary>
	void DispatchSubcommand(ReadOnlySpan<byte> record);
}

/// <summary>
/// The battle-mode score trackers of a player (+0x834, +0x844, +0x854, +0x864), the score lines and the subcommands 0x81, 0x82, 0x8F and 0x90 (0x00691578..0x00691B30).
/// </summary>
public static class PlayerBattleSubcommands
{
	/// <summary>The type descriptor pointer of player entities (compared with an entity's +4).</summary>
	public const uint PlayerTypeGlobal = 0x009CB9A8;

	/// <summary>The battle rules object.</summary>
	public const uint BattleRulesGlobal = 0x00A94290;

	/// <summary>The shared message text buffer.</summary>
	public const uint MessageBuffer = 0x00AC9D80;

	/// <summary>The "\n" string.</summary>
	public const uint NewLineString = 0x008F8824;

	/// <summary>Prints an entity's name after the prefix, with its battle score for a player, when the name (vtable slot 0x28) is not null (thiscall, ret 8); returns the show result or zero.</summary>
	[Original(0x00691578)]
	public static uint PrintScoreLine(uint entity, uint prefix, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		uint name = host.CallVirtual(entity, memory.ReadUInt32(memory.ReadUInt32(entity) + 0x28), []);
		if (name == 0)
			return 0;
		if (memory.ReadUInt32(entity + 4) == memory.ReadUInt32(PlayerTypeGlobal))
			return PrintNamedScoreLine(prefix, name, ComputeBattleScore(entity, memory), host);
		return PrintNameLine(prefix, name, host);
	}

	/// <summary>Shows prefix, name and a new line (thiscall with <c>ecx</c> unused, ret 8).</summary>
	[Original(0x006915C8)]
	public static uint PrintNameLine(uint prefix, uint name, IPlayerBattleSubcommandsHost host)
	{
		host.StartMessage();
		host.AppendMessage(prefix);
		host.AppendMessage(name);
		host.AppendMessage(NewLineString);
		return host.ShowMessage(MessageBuffer, 0x200);
	}

	/// <summary>The battle score: the truncated trackers +0x864 - +0x854 + +0x834 - +0x844, plus stat dword +0x20 times the +0x880 factor unless flag 0x800 of +0x30 is set, truncated (thiscall).</summary>
	[Original(0x00691600)]
	public static int ComputeBattleScore(uint instance, INativeMemory memory)
	{
		double score = (double)FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + 0x864))
			- FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + 0x854));
		score += FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + 0x834));
		score -= FloatingPointMath.TruncateToInt32(ReadSingle(memory, instance + 0x844));
		if ((memory.ReadUInt32(instance + 0x30) & 0x800) == 0)
		{
			int stat = unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0x2B4) + 0x20));
			score += stat * (double)ReadSingle(memory, instance + 0x880);
		}
		return FloatingPointMath.TruncateToInt32(score);
	}

	/// <summary>Shows prefix, name, a new line, the score and a new line (thiscall with <c>ecx</c> unused, ret 0xC).</summary>
	[Original(0x006916DC)]
	public static uint PrintNamedScoreLine(uint prefix, uint name, int score, IPlayerBattleSubcommandsHost host)
	{
		host.StartMessage();
		host.AppendMessage(prefix);
		host.AppendMessage(name);
		host.AppendMessage(NewLineString);
		host.AppendMessageNumber(score);
		host.AppendMessage(NewLineString);
		return host.ShowMessage(MessageBuffer, 0x200);
	}

	/// <summary>
	/// Adds dealt damage to the tracker at +0x834 and plays sound 0x557, unless the target is a player on the same team (+0x900) under team rule 1 (thiscall, ret 8).
	/// Returns the sound's result, or the team word when skipped.
	/// </summary>
	[Original(0x00691728)]
	public static uint AddDealtDamageScore(uint instance, uint target, int damage, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		if (memory.ReadUInt32(target + 4) == memory.ReadUInt32(PlayerTypeGlobal)
			&& (byte)host.GetBattleTeamRule(BattleRulesGlobal) == 1)
		{
			uint team = memory.ReadUInt32(instance + 0x900);
			if (team == memory.ReadUInt32(target + 0x900))
				return team;
		}
		host.AccumulateBattleScore(instance + 0x834, target, damage);
		return host.PlaySound(0x557, 0, 0, 0);
	}

	/// <summary>Adds taken damage to the tracker at +0x844 (thiscall, ret 8); returns the weighted delta.</summary>
	[Original(0x0069178C)]
	public static uint AddTakenDamageScore(uint instance, uint target, int damage, IPlayerBattleSubcommandsHost host) =>
		host.AccumulateBattleScore(instance + 0x844, target, damage);

	/// <summary>
	/// In battle mode, adds damage to the tracker at +0x864 when the target lacks flag 0x10000000 (+0x30) and the player's action word (+0x32C) is 1 (thiscall, ret 8).
	/// Returns zero outside battle mode, else the target, the action word or the weighted delta, as eax holds them.
	/// </summary>
	[Original(0x006918B4)]
	public static uint AddKillDamageScore(uint instance, uint target, int damage, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		uint active = host.IsBattleModeActive();
		if (active == 0)
			return active;
		if ((memory.ReadUInt32(target + 0x30) & 0x10000000) != 0)
			return target;
		int action = unchecked((short)memory.ReadUInt16(instance + 0x32C));
		if (action != 1)
			return unchecked((uint)action);
		return host.AccumulateBattleScore(instance + 0x864, target, damage);
	}

	/// <summary>
	/// Handles subcommand 0x8F: credits the damage word to the sender's tracker +0x864 for a target with another id, and to the target's owner player's tracker +0x854 when the target has flag 0x10000000 (cdecl).
	/// Only the first eight packet bytes are copied into the validated record.
	/// </summary>
	[Original(0x006918FC)]
	public static void HandleBattleDamageSubcommand(uint packet, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		Span<byte> record = stackalloc byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(packet));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(packet + 4));
		if (host.ValidateTargetedSubcommand(record) == 0)
			return;
		uint player = host.GetPlayerById(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
		if (player == 0)
			return;
		uint target = host.FindFieldEntity(BinaryPrimitives.ReadUInt16LittleEndian(record[4..]));
		if (target == 0)
			return;
		int damage = BinaryPrimitives.ReadInt16LittleEndian(record[6..]);
		if (memory.ReadUInt16(target + 0x1C) != memory.ReadUInt16(player + 0x1C))
			host.AccumulateBattleScore(player + 0x864, target, damage);
		if ((memory.ReadUInt32(target + 0x30) & 0x10000000) == 0)
			return;
		uint owner = host.GetPlayerById(memory.ReadUInt16(target + 0x1C));
		if (owner != 0)
			host.AccumulateBattleScore(owner + 0x854, player, damage);
	}

	/// <summary>Handles subcommand 0x90: stores the team dword in the sender's +0x900 and marks its collision entry with bit 30 for team 1, else bit 31 (cdecl).</summary>
	[Original(0x006919B0)]
	public static void HandleBattleTeamSubcommand(uint packet, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		Span<byte> record = stackalloc byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(packet));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(packet + 4));
		if (host.ValidateSlotSubcommand(record) == 0)
			return;
		uint player = host.GetPlayerById(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
		if (player == 0)
			return;
		uint team = BinaryPrimitives.ReadUInt32LittleEndian(record[4..]);
		memory.WriteUInt32(player + 0x900, team);
		if (team == 1)
			host.MarkCollisionEntryBit30(player, memory.ReadUInt32(player + 0xA4), 0);
		else
			host.MarkCollisionEntryBit31(player, memory.ReadUInt32(player + 0xA4), 0);
	}

	/// <summary>Sends subcommand 0x81 with the player's id (+0x1C) unless its action word (+0x32C) is 2 (thiscall); a null player reads its id from address 0x1C, as the original does.</summary>
	[Original(0x00691A28)]
	public static void SendFlagSetSubcommand(uint instance, INativeMemory memory, IPlayerBattleSubcommandsHost host) => SendFlagSubcommand(instance, 0x81, memory, host);

	/// <summary>Handles subcommand 0x81: sets bit 24 of the sender's +0x33C (cdecl).</summary>
	[Original(0x00691A58)]
	public static void HandleFlagSetSubcommand(uint packet, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		uint player = ValidatedFlagSender(packet, 0x81, memory, host);
		if (player != 0)
			SetSubcommandFlag(player, memory);
	}

	/// <summary>Sets bit 24 of +0x33C and returns the new value (thiscall).</summary>
	[Original(0x00691A98)]
	public static uint SetSubcommandFlag(uint instance, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(instance + 0x33C) | 0x01000000;
		memory.WriteUInt32(instance + 0x33C, flags);
		return flags;
	}

	/// <summary>Sends subcommand 0x82 with the player's id (+0x1C) unless its action word (+0x32C) is 2 (thiscall); a null player reads its id from address 0x1C, as the original does.</summary>
	[Original(0x00691AAC)]
	public static void SendFlagClearSubcommand(uint instance, INativeMemory memory, IPlayerBattleSubcommandsHost host) => SendFlagSubcommand(instance, 0x82, memory, host);

	/// <summary>Handles subcommand 0x82: clears bit 24 of the sender's +0x33C (cdecl).</summary>
	[Original(0x00691ADC)]
	public static void HandleFlagClearSubcommand(uint packet, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		uint player = ValidatedFlagSender(packet, 0x82, memory, host);
		if (player != 0)
			ClearSubcommandFlag(player, memory);
	}

	/// <summary>Clears bit 24 of +0x33C and returns the new value (thiscall).</summary>
	[Original(0x00691B1C)]
	public static uint ClearSubcommandFlag(uint instance, INativeMemory memory)
	{
		uint flags = memory.ReadUInt32(instance + 0x33C) & 0xFEFFFFFF;
		memory.WriteUInt32(instance + 0x33C, flags);
		return flags;
	}

	private static void SendFlagSubcommand(uint instance, byte command, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		if (instance != 0 && unchecked((short)memory.ReadUInt16(instance + 0x32C)) == 2)
			return;
		Span<byte> record = [command, 1, 0, 0];
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance + 0x1C));
		host.DispatchSubcommand(record);
	}

	/// <summary>Copies the packet's first dword into a record (whose first two bytes the original sets to the command and 1 first), validates its sender and looks the player up.</summary>
	private static uint ValidatedFlagSender(uint packet, byte command, INativeMemory memory, IPlayerBattleSubcommandsHost host)
	{
		Span<byte> record = [command, 1, 0, 0];
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(packet));
		if (host.ValidateSubcommandSender(record) == 0)
			return 0;
		return host.GetPlayerById(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
}
