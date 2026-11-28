using System.Buffers.Binary;
using System.Text;
using PsoBB.Text;

namespace PsoBB.Net;

/// <summary>
/// Dispatches the incoming game and lobby server reply packets (<c>0x007C834C</c> through
/// <c>0x007C94AC</c>), copying ship, block, lobby-menu, member, and rank tables into session state
/// and sending fixed acknowledgements when required.
/// </summary>
public sealed class GamePacketHandlers
{
	/// <summary>Size in bytes of one 11-dword ship/block/game menu record.</summary>
	public const int MenuEntryByteSize = 44;

	/// <summary>Byte offset of the UTF-16 label inside each 44-byte menu record.</summary>
	public const int MenuEntryTextOffset = 10;

	/// <summary>Maximum UTF-16 code units filtered in each block/lobby menu record label.</summary>
	public const int MenuEntryTextChars = 16;

	/// <summary>Size in bytes of one member record copied by <c>0x007C8F94</c>.</summary>
	public const int MemberRecordByteSize = 316;

	/// <summary>Size in bytes of one lobby menu record copied by <c>0x007C89EC</c>.</summary>
	public const int LobbyMenuRecordByteSize = LobbyMenuRecord.Size;

	/// <summary>Gets the 128-byte join-sync block copied from packet+8 by <c>0x007C85C8</c> at <c>0x00AAEBA0</c>.</summary>
	[OriginalGlobal(0x00AAEBA0)]
	public static uint[] JoinSyncData { get; } = new uint[32];

	/// <summary>Gets or sets the 24-bit status timestamp value written by <c>0x007C93E4</c> at <c>0x00AAECBC</c>.</summary>
	[OriginalGlobal(0x00AAECBC)]
	public static uint StatusTimestampValue { get; set; }

	/// <summary>Gets or sets the legacy lobby-menu flag at <c>0x009F9860</c> (shipped value one).</summary>
	[OriginalGlobal(0x009F9860)]
	public static int LobbyMenuUseDeclaredCount { get; set; } = 1;

	/// <summary>Gets or sets whether incoming guild card entries are staged at <c>0x00A9ABC4</c>.</summary>
	[OriginalGlobal(0x00A9ABC4)]
	public static bool GuildCardStagingActive { get; set; }

	/// <summary>Gets or sets the staged 0x130-byte guild card buffer written by <c>0x0074EF0C</c>.</summary>
	public byte[] StagedGuildCardEntry { get; } = new byte[0x130];

	/// <summary>Gets or sets the guild card staging flags byte (bit 1 set by <c>0x0074EF0C</c>).</summary>
	public byte GuildCardStagingFlags { get; set; }

	/// <summary>Gets or sets whether a ship list packet arrived.</summary>
	public bool HasShipMenuList { get; set; }

	/// <summary>Gets or sets whether a join-sync packet arrived.</summary>
	public bool HasJoinSync { get; set; }

	/// <summary>Gets or sets the active entry count for ship/block/member menu lists.</summary>
	public int MenuEntryCount { get; set; }

	/// <summary>Gets or sets the active entry count for the lobby menu table.</summary>
	public int LobbyMenuCount { get; set; }

	/// <summary>Gets or sets the two block/ship identifiers read from offsets +18504/+18505 dwords by <c>0xA0</c>/<c>0xA1</c>.</summary>
	public uint BlockQueryIdA { get; set; }

	/// <summary>Gets or sets the second block/ship identifier read from +18505 dwords.</summary>
	public uint BlockQueryIdB { get; set; }

	/// <summary>Gets or sets the client protocol version word at offset 74024 sent by <c>0x007D34EC</c>.</summary>
	public ushort ClientVersion { get; set; }

	/// <summary>Gets or sets the selected block index stored at offset 74064 by <c>0x007D34EC</c>.</summary>
	public int SelectedBlockIndex { get; set; }

	/// <summary>Gets or sets the block sub-flag byte stored at offset 74068.</summary>
	public byte SelectedBlockSubFlag { get; set; }

	/// <summary>Gets or sets the 16-byte ASCII slot-A credential label at offset 90914.</summary>
	public string BlockLabelA { get; set; } = string.Empty;

	/// <summary>Gets or sets the 16-byte ASCII slot-B credential label at offset 90962.</summary>
	public string BlockLabelB { get; set; } = string.Empty;

	/// <summary>Gets or sets whether protocol routing tripped an unknown opcode error at offset 65652.</summary>
	public bool ProtocolError { get; set; }

	/// <summary>Gets or sets the last team request identifier written by <c>0x007D7800</c> at offset 30748 dwords.</summary>
	public uint LastTeamRequestId { get; set; }

	/// <summary>Gets or sets the command 0x88 callback at slot +30792.</summary>
	public Action<ReadOnlyMemory<byte>>? OnCommand88 { get; set; }

	/// <summary>Gets or sets the command 0xD8 filtered block callback at slot +30779.</summary>
	public Action<ReadOnlyMemory<byte>>? OnFilteredEntryBlock { get; set; }

	/// <summary>Gets or sets the command 0x8A callback at slot +30793.</summary>
	public Action<ReadOnlyMemory<byte>>? OnCommand8A { get; set; }

	/// <summary>Gets the 44-byte menu records table populated by ship/block/alternate menu replies.</summary>
	public List<byte[]> MenuEntries { get; } = [];

	/// <summary>Gets the 12-byte lobby menu records populated by <c>0x007C89EC</c>.</summary>
	public List<LobbyMenuRecord> LobbyMenuEntries { get; } = [];

	/// <summary>Gets the 316-byte member records populated by <c>0x007C8F94</c>.</summary>
	public List<byte[]> MemberRecords { get; } = [];

	/// <summary>Gets or sets the outgoing packet sink (representing <c>0x0077FD10</c>).</summary>
	public Action<byte[]>? SendPacket { get; set; }

	/// <summary>Gets or sets the filtered text reply callback at slot +30757.</summary>
	public Action<ReadOnlyMemory<byte>, string>? OnFilteredTextReply { get; set; }

	/// <summary>Gets or sets the ship menu callback at slot +30753.</summary>
	public Action<int, IReadOnlyList<byte[]>, ReadOnlyMemory<byte>>? OnShipMenuList { get; set; }

	/// <summary>Gets or sets the block menu callback at slot +30754.</summary>
	public Action<int, IReadOnlyList<byte[]>, ReadOnlyMemory<byte>>? OnBlockMenuList { get; set; }

	/// <summary>Gets or sets the game-join sync callback at slot +30760.</summary>
	public Action<ReadOnlyMemory<byte>>? OnJoinSync { get; set; }

	/// <summary>Gets or sets the chat message callback at slot +30783.</summary>
	public Action<ReadOnlyMemory<byte>>? OnChatMessage { get; set; }

	/// <summary>Gets or sets the error notification callback at slot +30758.</summary>
	public Action<ReadOnlyMemory<byte>, uint>? OnErrorNotification { get; set; }

	/// <summary>Gets or sets the command 0x1A banner callback at slot +30759.</summary>
	public Action<ReadOnlyMemory<byte>>? OnBannerMessage { get; set; }

	/// <summary>Gets or sets the guild card callback at slot +30773.</summary>
	public Action<ReadOnlyMemory<byte>>? OnGuildCardEntry { get; set; }

	/// <summary>Gets or sets the simple mail callback at slot +30772.</summary>
	public Action<ReadOnlyMemory<byte>>? OnSimpleMail { get; set; }

	/// <summary>Gets or sets the team member chunk callback at slot +30780.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamMemberChunk { get; set; }

	/// <summary>Gets or sets the team info callback at slot +30781.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamInfo { get; set; }

	/// <summary>Gets or sets the team invite callback at slot +30782.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamInvite { get; set; }

	/// <summary>Gets or sets the member list callback at slot +30784.</summary>
	public Action<int, ReadOnlyMemory<byte>>? OnMemberRecordList { get; set; }

	/// <summary>Gets or sets the team action reply callback at slot +30785.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamActionReply { get; set; }

	/// <summary>Gets or sets the team status reply callback at slot +30786.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamStatusReply { get; set; }

	/// <summary>Gets or sets the guild mail callback at slot +30787.</summary>
	public Action<ReadOnlyMemory<byte>>? OnGuildMail { get; set; }

	/// <summary>Gets or sets the alternate menu list callback at slot +30789.</summary>
	public Action<int, IReadOnlyList<byte[]>, ReadOnlyMemory<byte>>? OnAlternateMenuList { get; set; }

	/// <summary>Gets or sets the primary team notice callback at slot +30790.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamNotice { get; set; }

	/// <summary>Gets or sets the secondary team notice callback at slot +30791.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTeamNoticeAlternate { get; set; }

	/// <summary>Gets or sets the timestamp status callback at slot +30776.</summary>
	public Action<ReadOnlyMemory<byte>>? OnTimestampStatus { get; set; }

	/// <summary>Gets or sets the quest rank table callback at slot +30777.</summary>
	public Action<ReadOnlyMemory<byte>>? OnQuestRankTable { get; set; }

	/// <summary>Gets or sets the large quest rank table callback at slot +30778.</summary>
	public Action<ReadOnlyMemory<byte>>? OnQuestRankLargeTable { get; set; }

	/// <summary>Resets all static packet globals to their shipped defaults.</summary>
	public static void ResetGlobals()
	{
		Array.Clear(JoinSyncData);
		StatusTimestampValue = 0;
		LobbyMenuUseDeclaredCount = 1;
		GuildCardStagingActive = false;
	}

	/// <summary>
	/// Stages a 0x130-byte guild card entry when guild card staging is enabled.
	/// </summary>
	/// <param name="entry">The guild card record bytes.</param>
	/// <returns><see langword="true"/> when staging captured the entry.</returns>
	[Original(0x0074EEF0)]
	public bool StageGuildCardEntry(ReadOnlySpan<byte> entry)
	{
		if (!GuildCardStagingActive)
			return false;
		WriteStagedGuildCardEntry(entry);
		return true;
	}

	/// <summary>
	/// Copies a 0x130-byte guild card record into the staging buffer and marks bit 1 in the flags byte.
	/// </summary>
	/// <param name="entry">The guild card record bytes.</param>
	[Original(0x0074EF0C)]
	public void WriteStagedGuildCardEntry(ReadOnlySpan<byte> entry)
	{
		int copy = Math.Min(entry.Length, StagedGuildCardEntry.Length);
		entry[..copy].CopyTo(StagedGuildCardEntry);
		GuildCardStagingFlags |= 2;
	}

	/// <summary>
	/// Filters the UTF-16 message text at packet offset 16 and forwards offset 8 and the filtered text.
	/// </summary>
	/// <param name="packet">The packet buffer.</param>
	[Original(0x007C834C)]
	public void DispatchFilteredTextReply(ReadOnlySpan<byte> packet)
	{
		if (OnFilteredTextReply is null)
			return;
		string filtered = FilterUtf16Text(packet[16..]);
		OnFilteredTextReply(packet[8..16].ToArray(), filtered);
	}

	/// <summary>
	/// Marks the ship list active, copies 44-byte menu records from packet offset 52, and notifies listeners.
	/// </summary>
	/// <param name="packet">The 0xB34-byte ship menu packet.</param>
	[Original(0x007C8380)]
	public void HandleShipMenuList(ReadOnlySpan<byte> packet)
	{
		HasShipMenuList = true;
		CopyMenuEntries(packet, filterNames: false, OnShipMenuList);
	}

	/// <summary>
	/// Copies 44-byte block/lobby menu records from packet offset 52, filters their 16-char names, and notifies listeners.
	/// </summary>
	/// <param name="packet">The 0xB34-byte menu packet.</param>
	[Original(0x007C848C)]
	public void HandleBlockMenuList(ReadOnlySpan<byte> packet) =>
		CopyMenuEntries(packet, filterNames: true, OnBlockMenuList);

	/// <summary>
	/// Copies 44-byte alternate menu records from packet offset 52 and notifies listeners.
	/// </summary>
	/// <param name="packet">The 0xB34-byte menu packet.</param>
	[Original(0x007C92E4)]
	public void HandleAlternateMenuList(ReadOnlySpan<byte> packet) =>
		CopyMenuEntries(packet, filterNames: false, OnAlternateMenuList);

	/// <summary>
	/// Copies 32 join-sync dwords from packet offset 8 into <see cref="JoinSyncData"/>, marks join sync, and notifies listeners.
	/// </summary>
	/// <param name="packet">The 0x1A8-byte join sync packet.</param>
	[Original(0x007C85C8)]
	public void HandleGameJoinSync(ReadOnlySpan<byte> packet)
	{
		for (int i = 0; i < JoinSyncData.Length; i++)
			JoinSyncData[i] = BinaryPrimitives.ReadUInt32LittleEndian(packet.Slice(8 + i * 4, 4));
		HasJoinSync = true;
		OnJoinSync?.Invoke(packet[..0x1A8].ToArray());
	}

	/// <summary>
	/// Forwards a 0x41C-byte chat message packet and sends a 24-byte acknowledgement naming offset 8.
	/// </summary>
	/// <param name="packet">The 0x41C-byte chat message packet.</param>
	[Original(0x007C8700)]
	public void HandleChatMessageReply(ReadOnlySpan<byte> packet) =>
		HandleTaggedReply(packet, 0x41C, 8, OnChatMessage);

	/// <summary>
	/// Forwards a 0x410-byte guild mail message packet and sends a 24-byte acknowledgement naming offset 8.
	/// </summary>
	/// <param name="packet">The 0x41C-byte guild mail packet.</param>
	[Original(0x007C91A4)]
	public void HandleGuildMailReply(ReadOnlySpan<byte> packet) =>
		HandleTaggedReply(packet, 0x41C, 8, OnGuildMail);

	/// <summary>
	/// Forwards an 0x58-byte team invite packet and sends a 24-byte acknowledgement naming offset 44.
	/// </summary>
	/// <param name="packet">The 0x58-byte team invite packet.</param>
	[Original(0x007C8E94)]
	public void HandleTeamInviteReply(ReadOnlySpan<byte> packet) =>
		HandleTaggedReply(packet, 0x58, 44, OnTeamInvite);

	/// <summary>
	/// Forwards an 0x58-byte team status packet and sends a 24-byte acknowledgement naming offset 44.
	/// </summary>
	/// <param name="packet">The 0x58-byte team status packet.</param>
	[Original(0x007C90A4)]
	public void HandleTeamStatusReply(ReadOnlySpan<byte> packet) =>
		HandleTaggedReply(packet, 0x58, 44, OnTeamStatusReply);

	/// <summary>
	/// Forwards a 0x410-byte error notification payload (offset 16) and error dword (offset 4).
	/// </summary>
	/// <param name="packet">The 0x410-byte error notification packet.</param>
	[Original(0x007C87A0)]
	public void DispatchErrorNotification(ReadOnlySpan<byte> packet)
	{
		if (OnErrorNotification is null)
			return;
		uint code = BinaryPrimitives.ReadUInt32LittleEndian(packet.Slice(4, 4));
		OnErrorNotification(packet[16..0x410].ToArray(), code);
	}

	/// <summary>
	/// Forwards the 0x800-byte banner message after the 8-byte header of command 0x1A.
	/// </summary>
	/// <param name="packet">The 0x808-byte command 0x1A packet.</param>
	[Original(0x007C8854)]
	public void DispatchCommand1ABanner(ReadOnlySpan<byte> packet) =>
		OnBannerMessage?.Invoke(packet[8..0x808].ToArray());

	/// <summary>
	/// Forwards a variable-length subcommand packet payload starting at offset 8 into <see cref="LobbyWorld"/>.
	/// </summary>
	/// <param name="packet">The 0x408-byte packet buffer carrying the total size in the first 16-bit header word.</param>
	/// <param name="world">The lobby world that consumes subcommand frames.</param>
	/// <returns>The number of processed subcommand bytes or handler status.</returns>
	[Original(0x007C8898)]
	public static int ForwardVariableCommand(ReadOnlySpan<byte> packet, LobbyWorld world)
	{
		ArgumentNullException.ThrowIfNull(world);
		ushort totalLength = BinaryPrimitives.ReadUInt16LittleEndian(packet);
		int payloadLength = Math.Clamp(totalLength - 8, 0, Math.Max(0, packet.Length - 8));
		if (payloadLength > 0)
			world.ApplySubcommandPayload(packet.Slice(8, payloadLength));
		return payloadLength;
	}

	/// <summary>
	/// Copies the lobby-menu records from a 0xC8-byte command 0x83 packet into <see cref="LobbyMenuEntries"/>.
	/// </summary>
	/// <param name="packet">The 0xC8-byte lobby menu packet.</param>
	[Original(0x007C89EC)]
	public void HandleLobbyMenuReply(ReadOnlySpan<byte> packet)
	{
		int count = BinaryPrimitives.ReadInt32LittleEndian(packet.Slice(4, 4));
		LobbyMenuCount = count;
		LobbyMenuEntries.Clear();
		if (LobbyMenuUseDeclaredCount != 0)
		{
			for (int i = 0; i < count; i++)
				LobbyMenuEntries.Add(LobbyMenuRecord.Read(packet.Slice(8 + i * LobbyMenuRecordByteSize, LobbyMenuRecordByteSize)));
			return;
		}
		for (int i = 0; i < 10; i++)
			LobbyMenuEntries.Add(LobbyMenuRecord.Read(packet.Slice(8 + i * LobbyMenuRecordByteSize, LobbyMenuRecordByteSize)));
	}

	/// <summary>
	/// Stages a 0x130-byte guild card entry or invokes the guild card listener when staging is inactive.
	/// </summary>
	/// <param name="packet">The 0x130-byte guild card packet.</param>
	[Original(0x007C8BA8)]
	public void HandleGuildCardEntry(ReadOnlySpan<byte> packet)
	{
		ReadOnlySpan<byte> body = packet[..0x130];
		if (!StageGuildCardEntry(body))
			OnGuildCardEntry?.Invoke(body.ToArray());
	}

	/// <summary>
	/// Sends the fixed eight-byte command 0x1D acknowledgement packet through <see cref="SendPacket"/>.
	/// </summary>
	[Original(0x007C8BFC)]
	public void SendCommand1DAck()
	{
		byte[] ack = new byte[8];
		BinaryPrimitives.WriteUInt32LittleEndian(ack, 0x001D0008u);
		SendPacket?.Invoke(ack);
	}

	/// <summary>
	/// Filters the UTF-16 message text at packet offset 92 and invokes the simple-mail callback.
	/// </summary>
	/// <param name="packet">The incoming simple-mail packet buffer.</param>
	/// <returns>A copy of the packet with normalized message text, or empty if no callback is bound.</returns>
	[Original(0x007C8DC4)]
	public void DispatchFilteredSimpleMail(Span<byte> packet)
	{
		if (OnSimpleMail is null)
			return;
		string filtered = FilterUtf16Text(packet[92..]);
		byte[] encoded = Encoding.Unicode.GetBytes(filtered);
		int copy = Math.Min(encoded.Length, packet.Length - 92 - 2);
		encoded.AsSpan(0, copy).CopyTo(packet[92..]);
		packet[92 + copy] = 0;
		packet[92 + copy + 1] = 0;
		OnSimpleMail(packet.ToArray());
	}

	/// <summary>Forwards a 0x2510-byte team member chunk to listeners.</summary>
	/// <param name="packet">The 0x2510-byte packet.</param>
	[Original(0x007C8E00)]
	public void DispatchTeamMemberChunk(ReadOnlySpan<byte> packet) =>
		OnTeamMemberChunk?.Invoke(packet[..0x2510].ToArray());

	/// <summary>Forwards a 0x248-byte team info packet to listeners.</summary>
	/// <param name="packet">The 0x248-byte packet.</param>
	[Original(0x007C8E50)]
	public void DispatchTeamInfo(ReadOnlySpan<byte> packet) =>
		OnTeamInfo?.Invoke(packet[..0x248].ToArray());

	/// <summary>Forwards a 0x248-byte team action reply packet to listeners.</summary>
	/// <param name="packet">The 0x248-byte packet.</param>
	[Original(0x007C9060)]
	public void DispatchTeamActionReply(ReadOnlySpan<byte> packet) =>
		OnTeamActionReply?.Invoke(packet[..0x248].ToArray());

	/// <summary>
	/// Copies 316-byte member records from a 0x2510-byte packet into <see cref="MemberRecords"/> and notifies listeners.
	/// </summary>
	/// <param name="packet">The 0x2510-byte packet.</param>
	[Original(0x007C8F94)]
	public void HandleMemberRecordList(ReadOnlySpan<byte> packet)
	{
		int count = BinaryPrimitives.ReadInt32LittleEndian(packet.Slice(4, 4));
		MenuEntryCount = count;
		MemberRecords.Clear();
		for (int i = 0; i < count; i++)
			MemberRecords.Add(packet.Slice(8 + i * MemberRecordByteSize, MemberRecordByteSize).ToArray());
		OnMemberRecordList?.Invoke(count, packet[..0x2510].ToArray());
	}

	/// <summary>Forwards a 0x410-byte team notice payload (offset 16) to the primary listener.</summary>
	/// <param name="packet">The 0x410-byte packet.</param>
	[Original(0x007C925C)]
	public void DispatchTeamNotice(ReadOnlySpan<byte> packet) =>
		OnTeamNotice?.Invoke(packet[16..0x410].ToArray());

	/// <summary>Forwards a 0x410-byte team notice payload (offset 16) to the secondary listener.</summary>
	/// <param name="packet">The 0x410-byte packet.</param>
	[Original(0x007C92A0)]
	public void DispatchTeamNoticeAlternate(ReadOnlySpan<byte> packet) =>
		OnTeamNoticeAlternate?.Invoke(packet[16..0x410].ToArray());

	/// <summary>
	/// Extracts the 24-bit status timestamp value from offset 32 into <see cref="StatusTimestampValue"/>
	/// and forwards bytes 8 through 31.
	/// </summary>
	/// <param name="packet">The 36-byte status packet.</param>
	[Original(0x007C93E4)]
	public void HandleTimestampStatus(ReadOnlySpan<byte> packet)
	{
		uint raw = BinaryPrimitives.ReadUInt32LittleEndian(packet.Slice(32, 4));
		StatusTimestampValue = (raw >> 8) & 0x00FFFFFFu;
		OnTimestampStatus?.Invoke(packet[8..32].ToArray());
	}

	/// <summary>Forwards a 0xD28-byte quest rank table packet to listeners.</summary>
	/// <param name="packet">The 0xD28-byte packet.</param>
	[Original(0x007C9468)]
	public void DispatchQuestRankTable(ReadOnlySpan<byte> packet) =>
		OnQuestRankTable?.Invoke(packet[..0xD28].ToArray());

	/// <summary>Forwards a 0x2B08-byte large quest rank table packet to listeners.</summary>
	/// <param name="packet">The 0x2B08-byte packet.</param>
	[Original(0x007C94AC)]
	public void DispatchQuestRankLargeTable(ReadOnlySpan<byte> packet) =>
		OnQuestRankLargeTable?.Invoke(packet[..0x2B08].ToArray());

	/// <summary>
	/// Forwards a 0xC8-byte command 0x88 reply packet to listeners.
	/// </summary>
	/// <param name="packet">The 0xC8-byte packet.</param>
	[Original(0x007CC810)]
	public void DispatchCommand88(ReadOnlySpan<byte> packet) =>
		OnCommand88?.Invoke(packet[..0xC8].ToArray());

	/// <summary>
	/// Copies a 0x11A8-byte command 0xD8 block, filters both UTF-16 names inside every 94-dword
	/// record through <see cref="WordFilter.Filter"/>, and forwards the result.
	/// </summary>
	/// <param name="packet">The 0x11A8-byte packet.</param>
	[Original(0x007D7A20)]
	public void DispatchFilteredEntryBlock(ReadOnlySpan<byte> packet)
	{
		byte[] copy = packet[..0x11A8].ToArray();
		for (int dwordIndex = 0; dwordIndex < 1128; dwordIndex += 94)
		{
			FilterUtf16InPlace(copy.AsSpan((dwordIndex + 2) * 4));
			FilterUtf16InPlace(copy.AsSpan((dwordIndex + 10) * 4));
		}
		OnFilteredEntryBlock?.Invoke(copy);
	}

	/// <summary>
	/// Forwards the 32-byte body (dwords 2 through 9) of a command 0x8A packet to listeners.
	/// </summary>
	/// <param name="packet">The 40-byte command 0x8A packet.</param>
	[Original(0x007D7B7C)]
	public void DispatchCommand8A(ReadOnlySpan<byte> packet) =>
		OnCommand8A?.Invoke(packet[8..40].ToArray());

	/// <summary>
	/// Gets the server opcode dispatch table corresponding to <c>0x00A0F920</c>.
	/// </summary>
	[OriginalGlobal(0x00A0F920)]
	public static IReadOnlyList<byte> SupportedDispatchOpcodes { get; } =
	[
		0x06, 0x07, 0x08, 0x11, 0x13, 0x1A, 0x1D, 0x1F,
		0x41, 0x44, 0x60, 0x62, 0x64, 0x81, 0x83, 0x88,
		0x8A, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0xA6,
		0xA7, 0xB0, 0xB1, 0xC0, 0xC4, 0xD8, 0xEE,
	];

	/// <summary>
	/// Routes an incoming packet to the matching handler by byte 2, or sets
	/// <see cref="ProtocolError"/> and returns 1 when the opcode is not handled here.
	/// </summary>
	/// <param name="packet">The framed packet buffer (length word at +0, opcode at +2).</param>
	/// <param name="world">Optional lobby world for 0x60/0x62 subcommand forwarding.</param>
	/// <returns>Zero when handled; one when unhandled.</returns>
	[Original(0x007D3470)]
	public int RoutePacket(Span<byte> packet, LobbyWorld? world = null)
	{
		byte opcode = packet[2];
		switch (opcode)
		{
			case 0x06: DispatchFilteredTextReply(packet); return 0;
			case 0x07:
			case 0xA0:
			case 0xA1: HandleShipMenuList(packet); return 0;
			case 0x08: HandleBlockMenuList(packet); return 0;
			case 0x11: DispatchErrorNotification(packet); return 0;
			case 0x13: HandleChatMessageReply(packet); return 0;
			case 0x1A: DispatchCommand1ABanner(packet); return 0;
			case 0x1D: SendCommand1DAck(); return 0;
			case 0x1F: HandleAlternateMenuList(packet); return 0;
			case 0x41: HandleGuildCardEntry(packet); return 0;
			case 0x44: HandleTeamInviteReply(packet); return 0;
			case 0x60:
			case 0x62:
				if (world is not null)
					ForwardVariableCommand(packet, world);
				return 0;
			case 0x64: HandleGameJoinSync(packet); return 0;
			case 0x81: DispatchFilteredSimpleMail(packet); return 0;
			case 0x83: HandleLobbyMenuReply(packet); return 0;
			case 0x88: DispatchCommand88(packet); return 0;
			case 0x8A: DispatchCommand8A(packet); return 0;
			case 0xA2: DispatchTeamMemberChunk(packet); return 0;
			case 0xA3: DispatchTeamInfo(packet); return 0;
			case 0xA4: HandleMemberRecordList(packet); return 0;
			case 0xA5: DispatchTeamActionReply(packet); return 0;
			case 0xA6: HandleTeamStatusReply(packet); return 0;
			case 0xA7: HandleGuildMailReply(packet); return 0;
			case 0xB0: DispatchTeamNotice(packet); return 0;
			case 0xB1: HandleTimestampStatus(packet); return 0;
			case 0xC0: DispatchQuestRankTable(packet); return 0;
			case 0xC4: DispatchQuestRankLargeTable(packet); return 0;
			case 0xD8: DispatchFilteredEntryBlock(packet); return 0;
			case 0xEE: DispatchTeamNoticeAlternate(packet); return 0;
			default:
				ProtocolError = true;
				return 1;
		}
	}

	private static void FilterUtf16InPlace(Span<byte> utf16Buffer)
	{
		string filtered = FilterUtf16Text(utf16Buffer);
		byte[] encoded = Encoding.Unicode.GetBytes(filtered);
		int copy = Math.Min(encoded.Length, utf16Buffer.Length - 2);
		encoded.AsSpan(0, copy).CopyTo(utf16Buffer);
		utf16Buffer[copy] = 0;
		utf16Buffer[copy + 1] = 0;
	}

	private void CopyMenuEntries(
		ReadOnlySpan<byte> packet,
		bool filterNames,
		Action<int, IReadOnlyList<byte[]>, ReadOnlyMemory<byte>>? callback)
	{
		int count = BinaryPrimitives.ReadInt32LittleEndian(packet.Slice(4, 4));
		MenuEntryCount = count;
		MenuEntries.Clear();
		for (int i = 0; i < count; i++)
		{
			byte[] record = packet.Slice(52 + i * MenuEntryByteSize, MenuEntryByteSize).ToArray();
			if (filterNames)
			{
				string filtered = WordFilter.FilterBounded(ReadUtf16Fixed(record.AsSpan(MenuEntryTextOffset, MenuEntryTextChars * 2)), MenuEntryTextChars);
				Span<byte> labelBytes = record.AsSpan(MenuEntryTextOffset, MenuEntryTextChars * 2);
				labelBytes.Clear();
				byte[] encoded = Encoding.Unicode.GetBytes(filtered);
				encoded.AsSpan(0, Math.Min(encoded.Length, labelBytes.Length)).CopyTo(labelBytes);
			}
			MenuEntries.Add(record);
		}
		callback?.Invoke(count, MenuEntries, packet.Slice(8, MenuEntryByteSize).ToArray());
	}

	private void HandleTaggedReply(
		ReadOnlySpan<byte> packet,
		int packetLength,
		int nameOffset,
		Action<ReadOnlyMemory<byte>>? callback)
	{
		callback?.Invoke(packet[..packetLength].ToArray());
		byte[] ack = new byte[24];
		BinaryPrimitives.WriteUInt16LittleEndian(ack, 24);
		ack[2] = packet[2];
		ack[3] = 0;
		packet.Slice(4, 4).CopyTo(ack.AsSpan(4, 4));
		ReadOnlySpan<byte> nameSlice = packet.Slice(nameOffset, 16);
		int nul = nameSlice.IndexOf((byte)0);
		int copy = nul >= 0 ? nul : 16;
		nameSlice[..copy].CopyTo(ack.AsSpan(8, copy));
		SendPacket?.Invoke(ack);
	}

	private static string FilterUtf16Text(ReadOnlySpan<byte> utf16Bytes)
	{
		int count = utf16Bytes.Length / 2;
		char[] chars = new char[count];
		int len = 0;
		for (int i = 0; i < count; i++)
		{
			char ch = (char)BinaryPrimitives.ReadUInt16LittleEndian(utf16Bytes.Slice(i * 2, 2));
			if (ch == '\0')
				break;
			chars[len++] = ch;
		}
		return WordFilter.Filter(new string(chars, 0, len));
	}

	private static char[] ReadUtf16Fixed(ReadOnlySpan<byte> utf16Bytes)
	{
		int count = utf16Bytes.Length / 2;
		char[] chars = new char[count];
		for (int i = 0; i < count; i++)
			chars[i] = (char)BinaryPrimitives.ReadUInt16LittleEndian(utf16Bytes.Slice(i * 2, 2));
		return chars;
	}
}
