using System.Buffers.Binary;
using System.Text;

namespace PsoBB.Net;

/// <summary>
/// Outgoing client packet builders (<c>0x007C4FB4</c>, <c>0x007D34EC</c> through <c>0x007D422C</c>,
/// and <c>0x007D76F4</c> through <c>0x007D7B50</c>) for ship/block selection, lobby menus, chat,
/// subcommands, and team/quest requests.
/// </summary>
public static class GamePacketSenders
{
	/// <summary>Maximum frame payload byte count for <see cref="SendChunkedSubcommand"/> (<c>0x007D422C</c>).</summary>
	public const int ChunkFrameSize = 1360;

	/// <summary>Gets or sets the debug chat intercept mode at <c>0x00AAECB4</c>.</summary>
	[OriginalGlobal(0x00AAECB4)]
	public static int ChatDebugMode { get; set; }

	/// <summary>Resets static sender globals to their shipped defaults.</summary>
	public static void ResetGlobals() => ChatDebugMode = 0;

	/// <summary>
	/// Sends a packet slice whose exact length is taken from the 16-bit header word at offset zero.
	/// </summary>
	/// <param name="handlers">The packet handler state carrying <see cref="GamePacketHandlers.SendPacket"/>.</param>
	/// <param name="packet">The length-prefixed packet buffer.</param>
	[Original(0x007C4FB4)]
	public static void SendLengthPrefixed(GamePacketHandlers handlers, ReadOnlySpan<byte> packet)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		ushort length = BinaryPrimitives.ReadUInt16LittleEndian(packet);
		handlers.SendPacket?.Invoke(packet[..length].ToArray());
	}

	/// <summary>
	/// Records the selected block index and sends a 48-byte command 0x04 block selection packet.
	/// </summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="blockIndex">The selected block index stored at offset 74064.</param>
	[Original(0x007D34EC)]
	public static void SendBlockSelect(GamePacketHandlers handlers, int blockIndex)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		handlers.SelectedBlockIndex = blockIndex;
		byte[] packet = new byte[48];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, 48);
		packet[2] = 0x04;
		BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4, 4), blockIndex);
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8, 2), handlers.ClientVersion);
		packet[13] = handlers.SelectedBlockSubFlag;
		WriteFixedAscii(packet.AsSpan(16, 16), handlers.BlockLabelA);
		WriteFixedAscii(packet.AsSpan(32, 16), handlers.BlockLabelB);
		SendLengthPrefixed(handlers, packet);
	}

	/// <summary>Sends the 32-byte command 0xA0 ship/block list query when <see cref="GamePacketHandlers.HasShipMenuList"/> is set.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D35A4)]
	public static void SendBlockQueryA0(GamePacketHandlers handlers) => SendBlockQuery(handlers, 0xA0);

	/// <summary>Sends the 32-byte command 0xA1 alternate list query when <see cref="GamePacketHandlers.HasShipMenuList"/> is set.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D3610)]
	public static void SendBlockQueryA1(GamePacketHandlers handlers) => SendBlockQuery(handlers, 0xA1);

	/// <summary>
	/// Sends an aligned UTF-16 command 0x06 chat message when <see cref="ChatDebugMode"/> is zero;
	/// otherwise clears <see cref="ChatDebugMode"/> without transmitting.
	/// </summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="channelTag">The first header argument dword at offset 8.</param>
	/// <param name="recipientTag">The second header argument dword at offset 12.</param>
	/// <param name="message">The UTF-16 message text (up to 511 code units).</param>
	[Original(0x007D3950)]
	public static void SendChatMessage(GamePacketHandlers handlers, uint channelTag, uint recipientTag, string message)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		ArgumentNullException.ThrowIfNull(message);
		if (!handlers.HasShipMenuList)
			return;
		if (ChatDebugMode != 0)
		{
			ChatDebugMode = 0;
			return;
		}
		int chars = Math.Min(message.Length, 0x1FF);
		int length = (2 * chars + 21) & 0xFFFC;
		byte[] packet = new byte[length];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, (ushort)length);
		packet[2] = 0x06;
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), channelTag);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12, 4), recipientTag);
		Encoding.Unicode.GetBytes(message.AsSpan(0, chars), packet.AsSpan(16));
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends the 8-byte command 0x08 game-list request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D3AF4)]
	public static void SendGameListRequest(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00080008u, 0u, requireShipList: true);

	/// <summary>
	/// Builds and sends command 0x10 (16, 48, or 80 bytes) from a 44-byte menu entry's action bits.
	/// </summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="menuEntry">The 44-byte menu record.</param>
	/// <param name="primaryText">Optional 16-char UTF-16 string used when bit 0 is set.</param>
	/// <param name="secondaryText">Optional 16-char UTF-16 string used when bit 1 is set.</param>
	[Original(0x007D3B28)]
	public static void SendMenuAction(GamePacketHandlers handlers, ReadOnlySpan<byte> menuEntry, string? primaryText, string? secondaryText) =>
		SendMenuActionCore(handlers, menuEntry, 0, primaryText, secondaryText);

	/// <summary>
	/// Builds and sends command 0x10 (16, 48, or 80 bytes) with explicit default flags when both low bits are clear.
	/// </summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="menuEntry">The 44-byte menu record.</param>
	/// <param name="defaultFlags">The uint32 flags word sent when bits 0 and 1 are both clear.</param>
	/// <param name="primaryText">Optional 16-char UTF-16 string used when bit 0 is set.</param>
	/// <param name="secondaryText">Optional 16-char UTF-16 string used when bit 1 is set.</param>
	[Original(0x007D3D08)]
	public static void SendMenuActionWithFlags(GamePacketHandlers handlers, ReadOnlySpan<byte> menuEntry, byte defaultFlags, string? primaryText, string? secondaryText) =>
		SendMenuActionCore(handlers, menuEntry, defaultFlags, primaryText, secondaryText);

	/// <summary>Sends the 16-byte command 0x09 block/lobby target request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="targetIds">Two uint32 identifiers copied into payload offsets 8 and 12.</param>
	[Original(0x007D3EEC)]
	public static void SendTargetPair09(GamePacketHandlers handlers, ReadOnlySpan<uint> targetIds)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		byte[] packet = new byte[16];
		BinaryPrimitives.WriteUInt32LittleEndian(packet, 0x00090010u);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), targetIds[0]);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12, 4), targetIds[1]);
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends a command 0x62 client subcommand packet (<c>SndPsoData2</c>).</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="headerTag">The uint32 header tag at offset 4.</param>
	/// <param name="payload">The raw subcommand payload bytes.</param>
	[Original(0x007D3FCC)]
	public static void SendSubcommand62(GamePacketHandlers handlers, uint headerTag, ReadOnlySpan<byte> payload)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		int length = payload.Length + 8;
		byte[] packet = new byte[length];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, (ushort)length);
		packet[2] = 0x62;
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), headerTag);
		payload.CopyTo(packet.AsSpan(8));
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends the 16-byte command 0x84 lobby menu selection for entry <paramref name="index"/>.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="index">The zero-based index in <see cref="GamePacketHandlers.LobbyMenuEntries"/>.</param>
	[Original(0x007D4068)]
	public static void SendLobbyMenuSelection(GamePacketHandlers handlers, int index)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		LobbyMenuRecord record = handlers.LobbyMenuEntries[index];
		byte[] packet = new byte[16];
		BinaryPrimitives.WriteUInt32LittleEndian(packet, 0x00840010u);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), record.MenuId);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12, 4), record.ItemId);
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends the 20-byte command 0x40 three-dword selection packet.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="arg0">First payload dword at offset 8.</param>
	/// <param name="arg1">Second payload dword at offset 12.</param>
	/// <param name="arg2">Third payload dword at offset 16.</param>
	[Original(0x007D40C4)]
	public static void SendSelection40(GamePacketHandlers handlers, uint arg0, uint arg1, uint arg2)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		byte[] packet = new byte[20];
		BinaryPrimitives.WriteUInt32LittleEndian(packet, 0x00400014u);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), arg0);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12, 4), arg1);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(16, 4), arg2);
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends an 88-byte command 0xC1 packet carrying two 16-char UTF-16 names and five flag bytes.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="primaryText">First 16-char UTF-16 string at offset 16.</param>
	/// <param name="secondaryText">Second 16-char UTF-16 string at offset 48.</param>
	/// <param name="flag0">Flag byte at offset 80.</param>
	/// <param name="flag1">Flag byte at offset 81.</param>
	/// <param name="flag2">Flag byte at offset 82.</param>
	/// <param name="flag3">Flag byte at offset 83.</param>
	/// <param name="flag4">Flag byte at offset 84.</param>
	[Original(0x007D4128)]
	public static void SendCommandC1(
		GamePacketHandlers handlers,
		string primaryText,
		string secondaryText,
		byte flag0,
		byte flag1,
		byte flag2,
		byte flag3,
		byte flag4)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		ArgumentNullException.ThrowIfNull(primaryText);
		ArgumentNullException.ThrowIfNull(secondaryText);
		if (!handlers.HasShipMenuList)
			return;
		byte[] packet = new byte[88];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, 88);
		packet[2] = 0xC1;
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), 3u);
		WriteFixedUtf16(packet.AsSpan(16, 32), primaryText, 16);
		WriteFixedUtf16(packet.AsSpan(48, 32), secondaryText, 16);
		packet[80] = flag0;
		packet[81] = flag1;
		packet[82] = flag2;
		packet[83] = flag3;
		packet[84] = flag4;
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends the 8-byte command 0x6F notification.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D41C4)]
	public static void SendCommand6F(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x006F0008u, 0u, requireShipList: true);

	/// <summary>Sends the 8-byte command 0x99 notification.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D41F8)]
	public static void SendCommand99(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00990008u, 0u, requireShipList: true);

	/// <summary>
	/// Sends a large command 0x6D packet across 1360-byte frames (<paramref name="sendFrame"/>).
	/// </summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="tag">The uint32 tag written at offset 4.</param>
	/// <param name="payload">The payload bytes appended at offset 8.</param>
	/// <param name="sendFrame">Receives each frame of up to 1360 bytes.</param>
	[Original(0x007D422C)]
	public static void SendChunkedSubcommand(
		GamePacketHandlers handlers,
		uint tag,
		ReadOnlySpan<byte> payload,
		Action<byte[]>? sendFrame)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		int total = payload.Length + 8;
		byte[] buffer = new byte[total];
		BinaryPrimitives.WriteUInt16LittleEndian(buffer, (ushort)total);
		buffer[2] = 0x6D;
		BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4, 4), tag);
		payload.CopyTo(buffer.AsSpan(8));
		int offset = 0;
		while (offset + ChunkFrameSize <= total)
		{
			sendFrame?.Invoke(buffer.AsSpan(offset, ChunkFrameSize).ToArray());
			offset += ChunkFrameSize;
		}
		if (offset < total)
			sendFrame?.Invoke(buffer.AsSpan(offset, total - offset).ToArray());
	}

	/// <summary>Sends an 8-byte command 0xA2 request carrying <paramref name="tag"/>.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="tag">The uint32 header tag at offset 4.</param>
	[Original(0x007D76F4)]
	public static void SendCommandA2(GamePacketHandlers handlers, uint tag) =>
		SendFixedHeader(handlers, 0x00A20008u, tag, requireShipList: true);

	/// <summary>Sends a 16-byte command 0x96 two-dword request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="arg0">First payload dword at offset 8.</param>
	/// <param name="arg1">Second payload dword at offset 12.</param>
	[Original(0x007D7730)]
	public static void SendCommand96(GamePacketHandlers handlers, uint arg0, uint arg1)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		byte[] packet = new byte[16];
		BinaryPrimitives.WriteUInt32LittleEndian(packet, 0x00960010u);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), arg0);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12, 4), arg1);
		handlers.SendPacket?.Invoke(packet);
	}

	/// <summary>Sends the 8-byte command 0xA9 request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D776C)]
	public static void SendCommandA9(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00A90008u, 0u, requireShipList: false);

	/// <summary>Sends the 8-byte command 0xB1 time query when <see cref="GamePacketHandlers.HasShipMenuList"/> is set.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D7798)]
	public static void SendCommandB1(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00B10008u, 0u, requireShipList: true);

	/// <summary>Sends the 8-byte command 0xC0 request when <see cref="GamePacketHandlers.HasShipMenuList"/> is set.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D77CC)]
	public static void SendCommandC0(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00C00008u, 0u, requireShipList: true);

	/// <summary>
	/// Records <paramref name="words"/>[0] into <see cref="GamePacketHandlers.LastTeamRequestId"/> and
	/// sends a 32-byte command 0xC2 packet.
	/// </summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="words">Six uint32 payload words copied into offsets 8..31.</param>
	[Original(0x007D7800)]
	public static void SendCommandC2(GamePacketHandlers handlers, ReadOnlySpan<uint> words) =>
		SendSixWordCommand(handlers, 0x00C20020u, words, recordFirstWord: true);

	/// <summary>Sends a 32-byte command 0xC3 six-dword packet.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="words">Six uint32 payload words copied into offsets 8..31.</param>
	[Original(0x007D788C)]
	public static void SendCommandC3(GamePacketHandlers handlers, ReadOnlySpan<uint> words) =>
		SendSixWordCommand(handlers, 0x00C30020u, words, recordFirstWord: false);

	/// <summary>Stamps a 120-byte command 0xC6 header onto <paramref name="packet"/> and sends it.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="packet">The mutable 120-byte packet buffer.</param>
	[Original(0x007D7910)]
	public static void SendCommandC6(GamePacketHandlers handlers, Span<byte> packet)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		BinaryPrimitives.WriteUInt16LittleEndian(packet, 120);
		packet[2] = 0xC6;
		handlers.SendPacket?.Invoke(packet[..120].ToArray());
	}

	/// <summary>Sends an aligned UTF-16 command 0xC7 string packet (up to 511 code units).</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="text">The UTF-16 text payload.</param>
	[Original(0x007D7940)]
	public static void SendCommandC7(GamePacketHandlers handlers, string text) =>
		SendUtf16Message(handlers, 0xC7, text, 0x1FF, requireShipList: true);

	/// <summary>Sends the 8-byte command 0xC8 request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D79C8)]
	public static void SendCommandC8(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00C80008u, 0u, requireShipList: false);

	/// <summary>Sends the 8-byte command 0xD8 request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D79F4)]
	public static void SendCommandD8(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x00D80008u, 0u, requireShipList: false);

	/// <summary>Sends an aligned UTF-16 command 0xD9 string packet (up to 172 code units).</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="text">The UTF-16 text payload.</param>
	[Original(0x007D7AA4)]
	public static void SendCommandD9(GamePacketHandlers handlers, string text) =>
		SendUtf16Message(handlers, 0xD9, text, 0xAC, requireShipList: false);

	/// <summary>Sends an 8-byte command 0x89 packet carrying <paramref name="tag"/>.</summary>
	/// <param name="handlers">The packet handler state.</param>
	/// <param name="tag">The uint32 tag at offset 4.</param>
	[Original(0x007D7B20)]
	public static void SendCommand89(GamePacketHandlers handlers, uint tag) =>
		SendFixedHeader(handlers, 0x00890008u, tag, requireShipList: false);

	/// <summary>Sends the 8-byte command 0x8A request.</summary>
	/// <param name="handlers">The packet handler state.</param>
	[Original(0x007D7B50)]
	public static void SendCommand8A(GamePacketHandlers handlers) =>
		SendFixedHeader(handlers, 0x008A0008u, 0u, requireShipList: false);

	private static void SendFixedHeader(GamePacketHandlers handlers, uint headerWord, uint tagWord, bool requireShipList)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (requireShipList && !handlers.HasShipMenuList)
			return;
		byte[] packet = new byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(packet, headerWord);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), tagWord);
		handlers.SendPacket?.Invoke(packet);
	}

	private static void SendBlockQuery(GamePacketHandlers handlers, byte opcode)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		byte[] packet = new byte[32];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, 32);
		packet[2] = opcode;
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), handlers.BlockQueryIdA);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(12, 4), handlers.BlockQueryIdB);
		handlers.SendPacket?.Invoke(packet);
	}

	private static void SendMenuActionCore(
		GamePacketHandlers handlers,
		ReadOnlySpan<byte> menuEntry,
		uint defaultFlags,
		string? primaryText,
		string? secondaryText)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		int mode = menuEntry[43] & 3;
		int length = mode switch
		{
			1 => 48,
			2 => 48,
			3 => 80,
			_ => 16,
		};
		byte[] packet = new byte[length];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, (ushort)length);
		packet[2] = 0x10;
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), mode == 0 ? defaultFlags : (uint)mode);
		menuEntry[..8].CopyTo(packet.AsSpan(8, 8));
		if (mode == 1)
			WriteFixedUtf16(packet.AsSpan(16, 32), primaryText ?? string.Empty, 16);
		else if (mode == 2)
			WriteFixedUtf16(packet.AsSpan(16, 32), secondaryText ?? string.Empty, 16);
		else if (mode == 3)
		{
			WriteFixedUtf16(packet.AsSpan(16, 32), primaryText ?? string.Empty, 16);
			WriteFixedUtf16(packet.AsSpan(48, 32), secondaryText ?? string.Empty, 16);
		}
		handlers.SendPacket?.Invoke(packet);
	}

	private static void SendSixWordCommand(GamePacketHandlers handlers, uint headerWord, ReadOnlySpan<uint> words, bool recordFirstWord)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		if (!handlers.HasShipMenuList)
			return;
		if (recordFirstWord)
			handlers.LastTeamRequestId = words[0];
		byte[] packet = new byte[32];
		BinaryPrimitives.WriteUInt32LittleEndian(packet, headerWord);
		for (int i = 0; i < 6; i++)
			BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8 + i * 4, 4), words[i]);
		handlers.SendPacket?.Invoke(packet);
	}

	private static void SendUtf16Message(GamePacketHandlers handlers, byte opcode, string text, int maxChars, bool requireShipList)
	{
		ArgumentNullException.ThrowIfNull(handlers);
		ArgumentNullException.ThrowIfNull(text);
		if (requireShipList && !handlers.HasShipMenuList)
			return;
		int chars = Math.Min(text.Length, maxChars);
		int length = (2 * chars + 13) & 0xFFFC;
		byte[] packet = new byte[length];
		BinaryPrimitives.WriteUInt16LittleEndian(packet, (ushort)length);
		packet[2] = opcode;
		Encoding.Unicode.GetBytes(text.AsSpan(0, chars), packet.AsSpan(8));
		handlers.SendPacket?.Invoke(packet);
	}

	private static void WriteFixedAscii(Span<byte> dest, string value)
	{
		int copy = Math.Min(value.Length, dest.Length);
		Encoding.ASCII.GetBytes(value.AsSpan(0, copy), dest);
	}

	private static void WriteFixedUtf16(Span<byte> dest, string value, int maxChars)
	{
		int copy = Math.Min(value.Length, maxChars);
		Encoding.Unicode.GetBytes(value.AsSpan(0, copy), dest);
	}
}
