using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Player;

/// <summary>The native callees of the body scale record and the move speed record (<see cref="PlayerBodyScaleRecord"/>, <see cref="PlayerMoveSpeedRecord"/>).</summary>
public interface IPlayerBodyScaleRecordHost
{
	/// <summary>0x0068D5A8: the player in slot <paramref name="slot"/> (cdecl, one argument); zero when the slot is empty.</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x008003E0: broadcasts the subcommand record built on the caller's stack (record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint SendSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x004D85BC: applies the eye and target offset vectors to the follow camera (cdecl, three arguments).</summary>
	/// <param name="eyeOffset">The eye offset vector.</param>
	/// <param name="targetOffset">The target offset vector.</param>
	/// <param name="mask">The third argument.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint SetExternalView(uint eyeOffset, uint targetOffset, uint mask);

	/// <summary>0x006A9B30: validates the target and a scalar in [0, 10] of the record copied on the caller's stack (record in <c>ecx</c>).</summary>
	/// <param name="record">The eight record bytes.</param>
	/// <returns>Nonzero when valid.</returns>
	uint ValidateScaleSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x006A9E70: validates the target of the record copied on the caller's stack (record in <c>ecx</c>).</summary>
	/// <param name="record">The four record bytes.</param>
	/// <returns>Nonzero when valid.</returns>
	uint ValidateClearSubcommand(ReadOnlySpan<byte> record);

	/// <summary>0x00690344: bit 8 of the player's +0x30 while its action mode is usable, else zero (thiscall).</summary>
	/// <param name="player">The player.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsSlowedDown(uint player);
}

/// <summary>
/// The player's body scale record (player +0x688): the slot word at +0, the active bit 0 of +4, the scale at +8 and the two camera
/// offset vectors at +0x18 and +0x24, with the 0x87 (set) and 0x88 (clear) subcommands that carry it.
/// </summary>
public static class PlayerBodyScaleRecord
{
	/// <summary>The local player's slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The word that must be 1 for a received subcommand to apply.</summary>
	public const uint OnlineStateGlobal = 0x00A95624;

	/// <summary>The offset of the record in the player.</summary>
	public const uint PlayerOffset = 0x688;

	/// <summary>
	/// The <c>0x006976B8</c> send (thiscall): unless the player is in state 2, applies the camera offsets for the local player and sends
	/// subcommand 0x87 with the slot and the scale.
	/// </summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: 2 on the state-2 exit, else the send result.</returns>
	[Original(0x006976B8)]
	public static uint SendScale(uint instance, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance));
		if (player != 0 && unchecked((short)memory.ReadUInt16(player + 0x32C)) == 2)
			return 2;
		if (memory.ReadUInt16(instance) == memory.ReadUInt32(LocalSlotGlobal))
			ApplyCameraOffsets(instance, memory, host);
		Span<byte> record = stackalloc byte[8];
		record[0] = 0x87;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(instance + 8));
		return host.SendSubcommand(record);
	}

	/// <summary>
	/// The <c>0x00697714</c> camera offsets (thiscall): sets the vectors (0, 25.43 s 0.6, 45.42 s) at +0x18 and (0, 19.8 s, -5) at +0x24 from
	/// the scale s and hands them to the follow camera.
	/// </summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The camera call's result.</returns>
	[Original(0x00697714)]
	public static uint ApplyCameraOffsets(uint instance, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		double scale = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 8));
		WriteSingle(memory, instance + 0x28, (float)(BitConverter.UInt32BitsToSingle(0x419E6666) * scale));
		WriteSingle(memory, instance + 0x1C, (float)(BitConverter.UInt32BitsToSingle(0x41CB70A4) * scale * BitConverter.UInt32BitsToSingle(0x3F19999A)));
		WriteSingle(memory, instance + 0x20, (float)(scale * BitConverter.UInt32BitsToSingle(0x4235AE14)));
		memory.WriteUInt32(instance + 0x18, 0);
		memory.WriteUInt32(instance + 0x24, 0);
		memory.WriteUInt32(instance + 0x2C, 0xC0A00000);
		return host.SetExternalView(instance + 0x24, instance + 0x18, 0xFFFF);
	}

	/// <summary>The <c>0x00697770</c> clear send (thiscall): unless the player is in state 2, sends subcommand 0x88 with the slot.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: 2 on the state-2 exit, else the send result.</returns>
	[Original(0x00697770)]
	public static uint SendClear(uint instance, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance));
		if (player != 0 && unchecked((short)memory.ReadUInt16(player + 0x32C)) == 2)
			return 2;
		Span<byte> record = stackalloc byte[4];
		record[0] = 0x88;
		record[1] = 1;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(instance));
		return host.SendSubcommand(record);
	}

	/// <summary>The <c>0x006977B0</c> subcommand 0x87 handler (cdecl): for a valid record whose player exists while online, sets the player's scale.</summary>
	/// <param name="packet">The received record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: zero on the first two exits, the player when not online, else the new flags word.</returns>
	[Original(0x006977B0)]
	public static uint HandleScale(uint packet, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> record = stackalloc byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(packet));
		BinaryPrimitives.WriteUInt32LittleEndian(record[4..], memory.ReadUInt32(packet + 4));
		if (host.ValidateScaleSubcommand(record) == 0)
			return 0;
		uint player = host.GetPlayer(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
		if (player == 0)
			return 0;
		if (memory.ReadUInt32(OnlineStateGlobal) != 1)
			return player;
		return SetScale(player + PlayerOffset, BinaryPrimitives.ReadUInt32LittleEndian(record[4..]), memory);
	}

	/// <summary>The <c>0x00697810</c> setter (thiscall, ret 4): sets the active bit and stores the scale.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="scale">The scale's bits.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new flags word.</returns>
	[Original(0x00697810)]
	public static uint SetScale(uint instance, uint scale, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint flags = memory.ReadUInt32(instance + 4) | 1;
		memory.WriteUInt32(instance + 4, flags);
		memory.WriteUInt32(instance + 8, scale);
		return flags;
	}

	/// <summary>The <c>0x00697824</c> subcommand 0x88 handler (cdecl): for a valid record whose player exists while online, clears the player's scale.</summary>
	/// <param name="packet">The received record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value: zero on the first two exits, the player when not online, else the new flags word.</returns>
	[Original(0x00697824)]
	public static uint HandleClear(uint packet, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> record = stackalloc byte[4];
		BinaryPrimitives.WriteUInt32LittleEndian(record, memory.ReadUInt32(packet));
		if (host.ValidateClearSubcommand(record) == 0)
			return 0;
		uint player = host.GetPlayer(BinaryPrimitives.ReadUInt16LittleEndian(record[2..]));
		if (player == 0)
			return 0;
		if (memory.ReadUInt32(OnlineStateGlobal) != 1)
			return player;
		return ClearScale(player + PlayerOffset, memory);
	}

	/// <summary>The <c>0x0069786C</c> clear (thiscall): clears the active bit.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The new flags word.</returns>
	[Original(0x0069786C)]
	public static uint ClearScale(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint flags = memory.ReadUInt32(instance + 4) & 0xFFFFFFFE;
		memory.WriteUInt32(instance + 4, flags);
		return flags;
	}

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}

/// <summary>The player's move speed record (player +0x6B8): the scaled speed at +0, the unscaled speed at +8 and the flags at +0xC.</summary>
public static class PlayerMoveSpeedRecord
{
	/// <summary>The base move speed.</summary>
	public const uint BaseSpeedGlobal = 0x00A94300;

	/// <summary>
	/// The <c>0x006978A0</c> speed (thiscall, ret 8): halves the speed while slowed, else takes 0.75 of it under flag 8, stores it at +8 and
	/// returns it times the player's body scale when that is active.
	/// </summary>
	/// <param name="instance">The record.</param>
	/// <param name="player">The player.</param>
	/// <param name="speed">The speed.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <param name="eax">The <c>eax</c> value: the player when the body scale is active, else zero.</param>
	/// <returns>The speed (st0).</returns>
	[Original(0x006978A0)]
	public static float ComputeSpeed(uint instance, uint player, float speed, INativeMemory memory, IPlayerBodyScaleRecordHost host, out uint eax)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsSlowedDown(player) != 0)
			speed = (float)((double)speed * BitConverter.UInt32BitsToSingle(0x3F000000));
		else if ((memory.ReadUInt32(instance + 0xC) & 8) != 0)
			speed = (float)((double)speed * BitConverter.UInt32BitsToSingle(0x3F400000));
		memory.WriteUInt32(instance + 8, BitConverter.SingleToUInt32Bits(speed));
		eax = 0;
		if ((memory.ReadUInt32(player + 0x68C) & 1) != 0)
		{
			eax = player;
			speed = (float)((double)speed * BitConverter.UInt32BitsToSingle(memory.ReadUInt32(player + 0x690)));
		}
		return speed;
	}

	/// <summary>The <c>0x0069788C</c> base speed (thiscall, ret 4): <see cref="ComputeSpeed"/> of the global base speed.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <param name="eax">The <c>eax</c> value left by <see cref="ComputeSpeed"/>.</param>
	/// <returns>The speed (st0).</returns>
	[Original(0x0069788C)]
	public static float ComputeBaseSpeed(uint instance, uint player, INativeMemory memory, IPlayerBodyScaleRecordHost host, out uint eax)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return ComputeSpeed(instance, player, BitConverter.UInt32BitsToSingle(memory.ReadUInt32(BaseSpeedGlobal)), memory, host, out eax);
	}

	/// <summary>The <c>0x00697878</c> base speed store (thiscall, ret 4): stores <see cref="ComputeBaseSpeed"/> at +0.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="player">The player.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value left by <see cref="ComputeSpeed"/>.</returns>
	[Original(0x00697878)]
	public static uint StoreBaseSpeed(uint instance, uint player, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float speed = ComputeBaseSpeed(instance, player, memory, host, out uint eax);
		memory.WriteUInt32(instance, BitConverter.SingleToUInt32Bits(speed));
		return eax;
	}

	/// <summary>The <c>0x00697914</c> speed store (thiscall, ret 8): stores <see cref="ComputeSpeed"/> at +0.</summary>
	/// <param name="instance">The record.</param>
	/// <param name="player">The player.</param>
	/// <param name="speed">The speed.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The <c>eax</c> value left by <see cref="ComputeSpeed"/>.</returns>
	[Original(0x00697914)]
	public static uint StoreSpeed(uint instance, uint player, float speed, INativeMemory memory, IPlayerBodyScaleRecordHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		float result = ComputeSpeed(instance, player, speed, memory, host, out uint eax);
		memory.WriteUInt32(instance, BitConverter.SingleToUInt32Bits(result));
		return eax;
	}
}
