using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the ending credits scene and its panel group (<see cref="EndingCreditsScene"/>, <see cref="EndingCreditsPanels"/>).</summary>
public interface IEndingCreditsSceneHost : INativeObjectHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	/// <param name="size">The size in bytes.</param>
	/// <returns>The block, or zero.</returns>
	uint AllocateRaw(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments, ret 0x14; the last three are zero).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="record">The file record's address.</param>
	void ConstructArchive(uint archive, uint kind, uint record);

	/// <summary>0x007BA278: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list.</param>
	void ConstructFieldEntityBase(uint instance, uint parent);

	/// <summary>0x00807AC0: the current area id (cdecl).</summary>
	/// <returns>The area id.</returns>
	uint GetAreaId();

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The model.</returns>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The entry index.</param>
	/// <returns>The texture list.</returns>
	uint GetArchiveTextureList(uint archive, uint index);

	/// <summary>0x005B8638: the motion record <paramref name="index"/> of the archive (thiscall, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="index">The motion index.</param>
	/// <returns>The motion record.</returns>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x0068D5A8: the player character in slot <paramref name="slot"/> (cdecl); zero when the slot is empty.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The player, or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x00857DEC: copies at most <paramref name="count"/> wide characters, up to and including the terminator (cdecl, three arguments).</summary>
	/// <param name="destination">The destination.</param>
	/// <param name="source">The source.</param>
	/// <param name="count">The character count.</param>
	void CopyWideString(uint destination, uint source, uint count);

	/// <summary>0x004D3250: leaves the requested mode (cdecl, no arguments).</summary>
	void LeaveMode();

	/// <summary>0x00814AFC: starts the background music file whose name is at <paramref name="name"/> (cdecl, one argument).</summary>
	/// <param name="name">The name string's address.</param>
	void StartBackgroundMusic(uint name);

	/// <summary>0x0067C5B0: copies the four start values at 0x00A90080 over the target values (0x00A90070) and the current values (0x00A90050) (cdecl, no arguments).</summary>
	void ResetScrollToStart();

	/// <summary>0x004DA1AC: the active Challenge Mode stage index, or -1 (cdecl).</summary>
	/// <returns>The stage index.</returns>
	int GetActiveChallengeStage();

	/// <summary>0x004DA158: the Challenge Mode stage count of an episode (cdecl, one argument).</summary>
	/// <param name="episode">The episode, -1 for the active one.</param>
	/// <returns>The stage count.</returns>
	int GetChallengeStageCount(int episode);

	/// <summary>0x004DA4E8: the estimated total Challenge Mode clear time in seconds (cdecl).</summary>
	/// <returns>The seconds.</returns>
	int GetChallengeEstimatedSeconds();

	/// <summary>0x004DA6A0: the local player's Challenge rank points (cdecl).</summary>
	/// <returns>The rank points.</returns>
	int GetChallengeRankPoints();

	/// <summary>0x00713220: constructs the Challenge result object (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="name">The name string's address.</param>
	/// <param name="seconds">The estimated clear time in seconds.</param>
	/// <param name="rankPoints">The rank points.</param>
	void ConstructChallengeResult(uint instance, uint name, int seconds, int rankPoints);

	/// <summary>0x007C1100: whether the pad's word at +0x48 holds the mask (thiscall on the pad, one argument, ret 4).</summary>
	/// <param name="pad">The pad object.</param>
	/// <param name="mask">The button mask.</param>
	/// <returns>Non-zero when pressed.</returns>
	uint IsPadButtonPressed(uint pad, uint mask);

	/// <summary>0x008003E0: sends a 12-byte message record (thiscall, record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	void SendMessage(ReadOnlySpan<byte> record);

	/// <summary>0x0082E900: the absolute value of a float passed as a raw dword (cdecl-style, one argument, ret 4; the result is the float in <c>st0</c>).</summary>
	/// <param name="value">The raw float bits.</param>
	/// <returns>The absolute value.</returns>
	float GetAbsoluteValue(uint value);

	/// <summary>0x007A9018: the absolute 16-bit angle distance between two angles (cdecl, two arguments).</summary>
	/// <param name="from">The first angle.</param>
	/// <param name="to">The second angle.</param>
	/// <returns>The distance.</returns>
	int GetAngleDistance(uint from, uint to);
}

/// <summary>
/// The ending credits scene (vtable <c>0x00B37FC8</c>): holds the ending archive, the players present in the area, the panel group and the Challenge result object.
/// The archive global is created once by <see cref="CreateArchive"/>.
/// </summary>
public static class EndingCreditsScene
{
	/// <summary>The scene's vtable.</summary>
	public const uint Vtable = 0x00B37FC8;

	/// <summary>The global holding the ending archive.</summary>
	public const uint ArchiveGlobal = 0x00A90018;

	/// <summary>The global holding the task list the panel group is created under.</summary>
	public const uint PanelParentGlobal = 0x00ACA350;

	/// <summary>The Challenge Mode enabled global.</summary>
	public const uint ChallengeEnabledGlobal = 0x00A49510;

	/// <summary>The file record the archive is built from.</summary>
	public const uint ArchiveRecord = 0x009CA528;

	/// <summary>The word the scene copies into +4.</summary>
	public const uint TaskWordGlobal = 0x009CA538;

	/// <summary>The name string handed to the Challenge result constructor.</summary>
	public const uint ChallengeResultName = 0x00A49870;

	/// <summary>The music file name for the default ending.</summary>
	public const uint DefaultMusicName = 0x0093BA88;

	/// <summary>The music file name for the cube ending.</summary>
	public const uint CubeMusicName = 0x0093BA98;

	/// <summary>The music file name for the Episode 4 ending.</summary>
	public const uint EpisodeFourMusicName = 0x0093BAB0;

	/// <summary>The dword table, indexed by the entry count, that offsets the motion index.</summary>
	public const uint MotionBaseTable = 0x009CA060;

	/// <summary>The dword table, indexed by the entry count, that offsets the record index.</summary>
	public const uint RecordBaseTable = 0x009CA070;

	/// <summary>The first of the 20-byte records.</summary>
	public const uint Records = 0x009CA100;

	/// <summary>The table of motion indices.</summary>
	public const uint MotionIndexTable = 0x009CA4C0;

	/// <summary>The offset of the entry count.</summary>
	public const uint EntryCountOffset = 0x188;

	/// <summary>The offset of the first entry; entries are 0x38 bytes.</summary>
	public const uint EntriesOffset = 0xA8;

	/// <summary>
	/// The <c>0x0067ABF8</c> constructor (thiscall, ret 4): runs the field entity base constructor, stores <see cref="Vtable"/>, the area id and the ending variant (0 default, 1 cube, 2 Episode 4);
	/// in any other area it only marks the object for release (word +8 |= 1) and returns. Otherwise it fetches the archive's model, texture list and motion, records every
	/// player present in the same area, leaves the requested mode, starts the variant's music, creates the panel group and the Challenge result object.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0067ABF8)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructFieldEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		uint taskWord = memory.ReadUInt32(TaskWordGlobal);
		memory.WriteUInt32(unchecked(instance + 0x198), 0);
		memory.WriteUInt32(unchecked(instance + 4), taskWord);
		uint area = host.GetAreaId();
		memory.WriteUInt32(unchecked(instance + 0xA0), area);
		switch (area)
		{
			case 0x0E:
				memory.WriteUInt32(unchecked(instance + 0x9C), 0);
				break;
			case 0x1F:
				memory.WriteUInt32(unchecked(instance + 0x9C), 1);
				break;
			case 0x2C:
				memory.WriteUInt32(unchecked(instance + 0x9C), 2);
				break;
			default:
				memory.WriteUInt16(unchecked(instance + 8), (ushort)(memory.ReadUInt16(unchecked(instance + 8)) | 1));
				memory.WriteUInt32(unchecked(instance + 0x9C), 0);
				return instance;
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(unchecked(instance + 0x90), host.GetArchiveModel(archive, 0));
		archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(unchecked(instance + 0x94), host.GetArchiveTextureList(archive, 0));
		archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(unchecked(instance + 0x98), host.GetArchiveMotion(archive, 0x18));
		memory.WriteUInt32(unchecked(instance + EntryCountOffset), 0);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint entry = unchecked(instance + EntriesOffset + slot * 0x38);
			memory.WriteUInt32(entry, 0);
			memory.WriteUInt16(unchecked(entry + 6), 0);
		}

		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || memory.ReadUInt32(unchecked(player + 0x3EC)) != memory.ReadUInt32(unchecked(instance + 0xA0)))
			{
				continue;
			}

			uint count = memory.ReadUInt32(unchecked(instance + EntryCountOffset));
			uint entry = unchecked(instance + EntriesOffset + count * 0x38);
			memory.WriteUInt32(entry, 1);
			memory.WriteUInt16(unchecked(entry + 4), (ushort)slot);
			host.CopyWideString(unchecked(entry + 6), unchecked(player + 0x980), 0x10);
			int variant = unchecked((sbyte)memory.ReadByte(unchecked(player + 0x961)));
			count = memory.ReadUInt32(unchecked(instance + EntryCountOffset));
			int recordIndex = unchecked(4 * variant + (int)memory.ReadUInt32(unchecked(RecordBaseTable + count * 4)));
			uint record = unchecked(Records + (uint)(20 * recordIndex));
			memory.WriteUInt32(unchecked(entry + 0x28), record);
			memory.WriteUInt32(unchecked(entry + 0x2C), memory.ReadUInt32(unchecked(record + 0xC)));
			memory.WriteUInt32(unchecked(entry + 0x30), memory.ReadUInt32(unchecked(record + 0x10)));
			archive = memory.ReadUInt32(ArchiveGlobal);
			count = memory.ReadUInt32(unchecked(instance + EntryCountOffset));
			int motionIndex = unchecked(2 * variant + (int)memory.ReadUInt32(unchecked(MotionBaseTable + count * 4)));
			uint motion = host.GetArchiveMotion(archive, memory.ReadUInt32(unchecked(MotionIndexTable + (uint)motionIndex * 4)));
			memory.WriteUInt32(unchecked(entry + 0x34), motion);
			memory.WriteUInt32(unchecked(instance + EntryCountOffset), unchecked(memory.ReadUInt32(unchecked(instance + EntryCountOffset)) + 1));
		}

		memory.WriteUInt32(unchecked(instance + 0x190), 0xBE99999A);
		host.LeaveMode();
		uint variantMode = memory.ReadUInt32(unchecked(instance + 0x9C));
		host.StartBackgroundMusic(variantMode == 0 ? DefaultMusicName : variantMode == 2 ? EpisodeFourMusicName : CubeMusicName);
		host.ResetScrollToStart();
		uint group = EndingCreditsPanels.CreatePanelGroup(memory.ReadUInt32(PanelParentGlobal), memory, host);
		memory.WriteUInt32(unchecked(instance + 0x198), group);
		LoadChallengeResult(instance, memory, host);
		memory.WriteUInt32(unchecked(instance + 0x18C), 0);
		memory.WriteUInt32(unchecked(instance + 0xA4), 0);
		return instance;
	}

	/// <summary>
	/// The <c>0x0067AEB8</c> Challenge result creation (thiscall): clears +0x194; when Challenge Mode is enabled and the active stage is the last one of the episode, allocates the
	/// 0x68-byte result object, constructs it from the estimated clear time and the rank points and stores it at +0x194 (zero when the allocation fails).
	/// </summary>
	/// <param name="instance">The scene's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067AEB8)]
	public static void LoadChallengeResult(uint instance, INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(unchecked(instance + 0x194), 0);
		if (memory.ReadUInt32(ChallengeEnabledGlobal) == 0)
		{
			return;
		}

		int stage = host.GetActiveChallengeStage();
		if (stage != unchecked(host.GetChallengeStageCount(-1) - 1))
		{
			return;
		}

		uint result = host.Allocate(0x68);
		if (result != 0)
		{
			int seconds = host.GetChallengeEstimatedSeconds();
			int rankPoints = host.GetChallengeRankPoints();
			host.ConstructChallengeResult(result, ChallengeResultName, seconds, rankPoints);
		}

		memory.WriteUInt32(unchecked(instance + 0x194), result);
	}

	/// <summary>The <c>0x0067AF8C</c> initializer: stores the six scroll tuning constants at 0x00A9000C, 0x00A90010, 0x00A90014, 0x00A8FFF0, 0x00A8FFF4 and 0x00A8FFF8.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0067AF8C)]
	public static void InitializeScrollTuning(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A9000C, 0x3F800000);
		memory.WriteUInt32(0x00A90010, 0x41000000);
		memory.WriteUInt32(0x00A90014, 0x3FC00000);
		memory.WriteUInt32(0x00A8FFF0, 0x469C4000);
		memory.WriteUInt32(0x00A8FFF4, 0);
		memory.WriteUInt32(0x00A8FFF8, 0xC2C80000);
	}

	/// <summary>
	/// The <c>0x0067AFCC</c> archive creation: when <see cref="ArchiveGlobal"/> is empty, allocates the 0x440-byte archive (<c>0x008581C5</c>), constructs it from
	/// <see cref="ArchiveRecord"/> when the allocation succeeded and stores the block in the global (zero when the allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067AFCC)]
	public static void CreateArchive(INativeMemory memory, IEndingCreditsSceneHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(ArchiveGlobal) != 0)
		{
			return;
		}

		uint archive = host.AllocateRaw(0x440);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 5, ArchiveRecord);
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
	}
}
