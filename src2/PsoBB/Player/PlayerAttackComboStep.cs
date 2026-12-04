using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the player attack combo step (<see cref="PlayerAttackComboStep"/>).</summary>
public interface IPlayerAttackComboStepHost
{
	/// <summary>0x007A8CB8: turns the angle <paramref name="angle"/> toward <paramref name="target"/> and returns the new angle (cdecl, two arguments).</summary>
	uint TurnAngleToward(uint angle, uint target);

	/// <summary>0x006A2AD4: starts the combo's first swing (thiscall).</summary>
	void StartComboSwing(uint player);

	/// <summary>0x007AA484: whether the swing's motion has started; the value is the original's <c>eax</c> (thiscall).</summary>
	uint IsSwingMotionStarted(uint player);

	/// <summary>0x00699384: steps the swing's follow-up (thiscall).</summary>
	void StepSwingFollowUp(uint player);

	/// <summary>0x0069941C: steps the swing's ending; the value is the original's <c>eax</c> (thiscall).</summary>
	uint StepSwingEnding(uint player);

	/// <summary>0x0069792C: the equipment table entry at <paramref name="index"/> (thiscall on the table, one argument, ret 4); zero for none.</summary>
	uint GetEquipmentEntry(uint table, uint index);

	/// <summary>0x00687670: the player's combo kind; only the low word is used (thiscall).</summary>
	uint GetComboKind(uint player);

	/// <summary>0x006AC48C: the motion frame at which the swing hits (cdecl, one argument, float in st0).</summary>
	float GetSwingHitFrame(uint player);

	/// <summary>0x007AAA30: whether the object's motion timer passes <paramref name="frame"/> within this step (thiscall, ret 4).</summary>
	bool HasMotionPassedFrame(uint player, float frame);

	/// <summary>0x006A2FB4: closes the hit list at <paramref name="hits"/> (player +0x8A4) for the player (thiscall, one argument, ret 4).</summary>
	void CloseHitList(uint hits, uint player);

	/// <summary>0x0068A3FC: whether the player's action mode permits acting (thiscall).</summary>
	bool IsActionModePermitted(uint player);

	/// <summary>0x006A3004: whether the hit list at <paramref name="hits"/> has a new hit for the player (thiscall, one argument, ret 4).</summary>
	bool HasPendingHits(uint hits, uint player);

	/// <summary>0x00689B44: the player's force lockout bit (thiscall); the result is only tested against zero.</summary>
	uint GetForceLockout(uint player);

	/// <summary>0x006A2E30: constructs the hit list record at <paramref name="record"/> (a local, in <c>ecx</c>; thiscall).</summary>
	void ConstructHitListRecord(Span<byte> record);

	/// <summary>0x008003E0: sends the 0x30-byte message record (thiscall, record in <c>ecx</c>).</summary>
	void SendPacket(ReadOnlySpan<byte> packet);
}

/// <summary>
/// The attack combo step of a player entity: the swing phase word at +0x330, the hit list at +0x8A4 (closed flag +0x8AC, hit words
/// +0x8B2 and +0x8B8, timer +0x8BC, count and ten targets from +0x8D0) and the 0x46 hit-list subcommand.
/// </summary>
public static class PlayerAttackComboStep
{
	/// <summary>The 0x00698FA8 step: turns toward the target angle, then advances the swing phase (0 start, 1 wait, 2 timer, 3 hit).</summary>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00698FA8)]
	public static uint Step(uint player, INativeMemory memory, IPlayerAttackComboStepHost host)
	{
		memory.WriteUInt32(player + 0x60, host.TurnAngleToward(memory.ReadUInt32(player + 0x60), memory.ReadUInt32(player + 0x3FC)));
		int phase = unchecked((short)memory.ReadUInt16(player + 0x330));
		switch (phase)
		{
			case 0:
			case 1:
				if (phase == 0)
					host.StartComboSwing(player);
				if (host.IsSwingMotionStarted(player) == 0)
					return 0;
				memory.WriteUInt16(player + 0x330, 2);
				memory.WriteUInt32(player + 0xB0, memory.ReadUInt32(player + 0xB0) | 0x40);
				return 2;
			case 2:
				int timer = unchecked((int)memory.ReadUInt32(player + 0x8BC) - 1);
				uint result = 2;
				if (timer < 0)
				{
					memory.WriteUInt16(player + 0x330, 3);
					result = memory.ReadUInt32(player + 0xB0) & 0xFFFFFFBF;
					memory.WriteUInt32(player + 0xB0, result);
				}
				memory.WriteUInt32(player + 0x8BC, unchecked((uint)timer));
				return result;
			case 3:
				CountHits(player, memory, host);
				host.StepSwingFollowUp(player);
				return host.StepSwingEnding(player);
			default:
				return unchecked((uint)phase);
		}
	}

	/// <summary>
	/// The 0x00699058 hit step: once the motion passes the hit frame, sends the hit list and counts the hit; kind 8 combos and the
	/// special weapons (kind 0x14 mode 2, kinds 0x42/0x43 mode 1) close the list after enough hits.
	/// </summary>
	/// <remarks>For kind 8 the hit limit is read from the weapon entry at +0x1F4 without checking it, so a missing weapon reads address 0x1F4.</remarks>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00699058)]
	public static void CountHits(uint player, INativeMemory memory, IPlayerAttackComboStepHost host)
	{
		uint weapon = host.GetEquipmentEntry(player + 0xDF8, 6);
		if (unchecked((short)host.GetComboKind(player)) == 8)
		{
			if ((memory.ReadUInt32(player + 0x8AC) & 8) != 0 || !host.HasMotionPassedFrame(player, host.GetSwingHitFrame(player)))
				return;
			SendHitList(player, memory, host);
			int hits = unchecked((int)memory.ReadUInt32(player + 0x8B8) + 1);
			memory.WriteUInt32(player + 0x8B8, unchecked((uint)hits));
			if (hits < unchecked((sbyte)memory.ReadByte(weapon + 0x1F4)))
				return;
			CloseHits(player, memory, host);
			return;
		}
		bool special = false;
		if (weapon != 0)
		{
			byte kind = memory.ReadByte(weapon + 0xF3);
			byte mode = memory.ReadByte(weapon + 0xF4);
			special = (kind == 0x14 && mode == 2) || ((kind == 0x42 || kind == 0x43) && mode == 1);
		}
		if (!special)
		{
			if (!host.HasMotionPassedFrame(player, host.GetSwingHitFrame(player)))
				return;
			SendHitList(player, memory, host);
			memory.WriteUInt16(player + 0x8B2, unchecked((ushort)(memory.ReadUInt16(player + 0x8B2) + 1)));
			host.CloseHitList(player + 0x8A4, player);
			return;
		}
		if ((memory.ReadUInt32(player + 0x8AC) & 8) != 0 || !host.HasMotionPassedFrame(player, host.GetSwingHitFrame(player)))
			return;
		int count = unchecked((int)memory.ReadUInt32(player + 0x8B8));
		if (count == 0)
			memory.WriteUInt32(player + 0xB0, memory.ReadUInt32(player + 0xB0) | 0x40);
		if (count % 3 == 2)
			SendHitList(player, memory, host);
		count = unchecked((int)memory.ReadUInt32(player + 0x8B8) + 1);
		memory.WriteUInt32(player + 0x8B8, unchecked((uint)count));
		if (count / 3 < unchecked((sbyte)memory.ReadByte(weapon + 0x1F4)))
			return;
		CloseHits(player, memory, host);
	}

	private static void CloseHits(uint player, INativeMemory memory, IPlayerAttackComboStepHost host)
	{
		memory.WriteUInt32(player + 0x8AC, memory.ReadUInt32(player + 0x8AC) | 8);
		host.CloseHitList(player + 0x8A4, player);
		memory.WriteUInt32(player + 0xB0, memory.ReadUInt32(player + 0xB0) | 0x50);
	}

	/// <summary>The 0x00699248 send of the 0x46 hit-list subcommand: the player's id word, the raw count and ten targets, sized by the count (0 outside 0..10).</summary>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00699248)]
	public static void SendHitList(uint player, INativeMemory memory, IPlayerAttackComboStepHost host)
	{
		int kind = unchecked((short)memory.ReadUInt16(player + 0x32C));
		if (kind == 2)
		{
			if (!host.IsActionModePermitted(player))
				return;
			kind = unchecked((short)memory.ReadUInt16(player + 0x32C));
		}
		if (kind != 3 && !host.HasPendingHits(player + 0x8A4, player))
			return;
		if (host.GetForceLockout(player) != 0)
			return;
		if (player != 0 && unchecked((short)memory.ReadUInt16(player + 0x32C)) == 2)
			return;
		Span<byte> packet = stackalloc byte[0x30];
		for (int entry = 0; entry < 10; entry++)
		{
			BinaryPrimitives.WriteUInt16LittleEndian(packet[(8 + 4 * entry)..], 0xFFFF);
			BinaryPrimitives.WriteUInt16LittleEndian(packet[(10 + 4 * entry)..], 0);
		}
		host.ConstructHitListRecord(packet[4..]);
		packet[0] = 0x46;
		BinaryPrimitives.WriteUInt16LittleEndian(packet[2..], memory.ReadUInt16(player + 0x1C));
		packet[1] = 0x0C;
		uint count = memory.ReadUInt32(player + 0x8D0);
		for (uint offset = 0; offset < 0x2C; offset += 4)
			BinaryPrimitives.WriteUInt32LittleEndian(packet[(int)(4 + offset)..], memory.ReadUInt32(player + 0x8D0 + offset));
		int listed = unchecked((int)count);
		if (listed < 0 || listed > 10)
			listed = 0;
		packet[1] = (byte)((unchecked((uint)(listed * 4 + 8)) & 0xFF) >> 2);
		host.SendPacket(packet);
	}
}
