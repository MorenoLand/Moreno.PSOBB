using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The lobby music zone objects (vtable <c>0x00B2F100</c>): 0xA0-byte field entities that start a music track when the first
/// player comes within range of their spawn position.
/// </summary>
public static class WreckHahenMusicZone
{
	/// <summary>The vtable of the zone object.</summary>
	public const uint Vtable = 0x00B2F100;

	/// <summary>The global holding the type word the constructor stores at +4.</summary>
	public const uint TypeWord = 0x009C6FB8;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The table of music file name pointers, indexed by the zone's track index.</summary>
	public const uint TrackNames = 0x009C6FC0;

	/// <summary>The global the update sets once a zone has had its say in the current frame.</summary>
	public const uint HandledGlobal = 0x00A8F324;

	/// <summary>The global holding the track index that is playing.</summary>
	public const uint CurrentTrackGlobal = 0x00A8F32C;

	/// <summary>The track index the update starts through <see cref="WreckHahenMusic.PlayAreaMusic"/> instead of a named file.</summary>
	public const uint AreaTrack = 4;

	/// <summary>The global that disables the music objects while non-zero.</summary>
	public const uint DisabledGlobal = 0x00A94B60;

	/// <summary>The value of the proximity state at +0x90 once a zone has seen the player outside its range.</summary>
	private const uint Inside = 1;

	/// <summary>The 0x0064255C deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064255C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IWreckHahenHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00642580 destructor: stores <see cref="Vtable"/> and runs the field entity destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642580)]
	public static void Destroy(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x0064266C constructor (thiscall, two arguments, ret 8): runs the field entity constructor with <paramref name="parent"/>,
	/// stores <see cref="Vtable"/> and the type word, hands <paramref name="spawn"/> to the spawn slot, then copies the range word
	/// at +0x68 to +0x98, marks the player as inside (+0x90 = 1) and sets the track index at +0x9C to the remainder of the signed
	/// spawn value at +0x84 divided by 6 when that is positive, otherwise 0.
	/// </summary>
	/// <param name="instance">The object (0xA0 bytes).</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0064266C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IWreckHahenHost host)
	{
		Begin(instance, parent, memory, host);
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		return Finish(instance, memory);
	}

	/// <summary>
	/// The construction <see cref="WreckHahenMusic.Initialize"/> runs inline for each zone it creates: the same steps as
	/// <see cref="Construct"/> with the spawn record built on the stack.
	/// </summary>
	/// <param name="instance">The object (0xA0 bytes).</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="record">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	internal static void ConstructFromRecord(uint instance, uint parent, ReadOnlySpan<uint> record, INativeMemory memory, IWreckHahenHost host)
	{
		Begin(instance, parent, memory, host);
		host.CallVirtualWithRecord(instance, memory.ReadUInt32(Vtable + SpawnSlot), record);
		Finish(instance, memory);
	}

	/// <summary>
	/// The 0x0064278C proximity test (thiscall): asks whether the first player is within the squared range at +0x98 and tracks the
	/// transition through +0x90.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>1 on entering the range, 2 on staying outside it, 3 on leaving it and 0 on staying inside.</returns>
	[Original(0x0064278C)]
	public static uint ClassifyProximity(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		float range = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + 0x98));
		uint within = host.IsPlayerWithin(instance, (float)((double)range * range));
		uint state = memory.ReadUInt32(instance + 0x90);
		if (within != 0)
		{
			if (state != 0)
			{
				memory.WriteUInt32(instance + 0x90, 0);
				return 1;
			}
			return 0;
		}
		if (state != 0)
			return 2;
		memory.WriteUInt32(instance + 0x90, Inside);
		return 3;
	}

	/// <summary>
	/// The 0x00642724 update: unless <see cref="DisabledGlobal"/> is set, classifies the proximity; on entering the range it starts the
	/// zone's track when it is not the playing one (track 4 through <see cref="WreckHahenMusic.PlayAreaMusic"/>, any other through
	/// the named file in <see cref="TrackNames"/>) and records it, and it marks <see cref="HandledGlobal"/> on entering and on
	/// staying inside. The original reads <see cref="TrackNames"/> unchecked, so a track index of 5 reads the word after the table.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642724)]
	public static void Update(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		if (memory.ReadUInt32(DisabledGlobal) != 0)
			return;
		uint result = ClassifyProximity(instance, memory, host);
		if (result == 1)
		{
			uint track = memory.ReadUInt32(instance + 0x9C);
			if (track != memory.ReadUInt32(CurrentTrackGlobal))
			{
				if (track == AreaTrack)
					WreckHahenMusic.PlayAreaMusic(memory, host);
				else
					host.PlayMusic(memory.ReadUInt32(TrackNames + track * 4));
				memory.WriteUInt32(CurrentTrackGlobal, memory.ReadUInt32(instance + 0x9C));
			}
			memory.WriteUInt32(HandledGlobal, 1);
			return;
		}
		if (result == 0)
			memory.WriteUInt32(HandledGlobal, 1);
	}

	private static void Begin(uint instance, uint parent, INativeMemory memory, IWreckHahenHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWord));
	}

	private static uint Finish(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0x98, memory.ReadUInt32(instance + 0x68));
		memory.WriteUInt32(instance + 0x90, 1);
		int remainder = unchecked((int)memory.ReadUInt32(instance + 0x84)) % 6;
		memory.WriteUInt32(instance + 0x9C, remainder > 0 ? unchecked((uint)remainder) : 0);
		return instance;
	}
}

/// <summary>The lobby music controller (vtable <c>0x00B2F12C</c>): a task that re-checks the area music every few frames.</summary>
public static class WreckHahenMusicController
{
	/// <summary>The vtable of the controller.</summary>
	public const uint Vtable = 0x00B2F12C;

	/// <summary>The global holding the type word the constructor stores at +4.</summary>
	public const uint TypeWord = 0x009C6FBC;

	/// <summary>The countdown, in frames, the constructor starts at +0x1C.</summary>
	public const uint InitialCountdown = 3;

	/// <summary>The vtable slot of the deleting destructor.</summary>
	public const uint DeleteSlot = 0;

	/// <summary>The 0x006425D0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006425D0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IWreckHahenHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>
	/// The 0x006425F4 destructor: stores <see cref="Vtable"/>, deletes the zone container in <see cref="WreckHahenMusic.ContainerGlobal"/>
	/// through its vtable's deleting destructor (flag 1) when there is one and clears the global, then runs the task base destructor
	/// (0x008171E8).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006425F4)]
	public static void Destroy(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		uint container = memory.ReadUInt32(WreckHahenMusic.ContainerGlobal);
		if (container != 0)
		{
			host.CallVirtual(container, memory.ReadUInt32(memory.ReadUInt32(container) + DeleteSlot), [1]);
			memory.WriteUInt32(WreckHahenMusic.ContainerGlobal, 0);
		}
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The 0x00642BDC constructor (thiscall, one argument, ret 4): runs the task base constructor with <paramref name="parent"/>,
	/// stores <see cref="Vtable"/> and the type word, starts the countdown at +0x1C with <see cref="InitialCountdown"/> and clears
	/// the area word in <see cref="WreckHahenMusic.AreaGlobal"/>.
	/// </summary>
	/// <param name="instance">The object (0x20 bytes).</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00642BDC)]
	public static uint Construct(uint instance, uint parent, INativeMemory memory, IWreckHahenHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeWord));
		memory.WriteUInt32(instance + 0x1C, InitialCountdown);
		memory.WriteUInt32(WreckHahenMusic.AreaGlobal, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00642824 update (thiscall): counts the timer at +0x1C down and, once it is not positive, starts the area music when
	/// none is playing or the area changed. Nothing happens while <see cref="WreckHahenMusicZone.DisabledGlobal"/> is set, or
	/// outside the lobby while there is no first player; the zones are asked to release their finished children first.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642824)]
	public static void Update(uint instance, INativeMemory memory, IWreckHahenHost host)
	{
		int timer = unchecked((int)memory.ReadUInt32(instance + 0x1C));
		memory.WriteUInt32(instance + 0x1C, unchecked((uint)(timer - 1)));
		if (timer > 0)
			return;
		if (host.IsLobbyArea() == 0 && host.GetPlayer(memory.ReadUInt32(WreckHahenMusic.PlayerSlotGlobal)) == 0)
			return;
		if (memory.ReadUInt32(WreckHahenMusicZone.DisabledGlobal) != 0)
			return;
		if (host.GetBuildMode() == 1)
		{
			if (memory.ReadUInt32(WreckHahenMusic.PlayingGlobal) == 0)
				WreckHahenMusic.PlayAreaMusic(memory, host);
			return;
		}
		uint container = memory.ReadUInt32(WreckHahenMusic.ContainerGlobal);
		memory.WriteUInt32(WreckHahenMusicZone.HandledGlobal, 0);
		if (container != 0)
			host.ReleaseFinishedChildren(container);
		if (memory.ReadUInt32(WreckHahenMusicZone.HandledGlobal) != 0)
			return;
		if (memory.ReadUInt32(WreckHahenMusic.PlayingGlobal) == 0)
			WreckHahenMusic.PlayAreaMusic(memory, host);
		if (host.IsLobbyArea() == 0)
			return;
		if (memory.ReadUInt32(WreckHahenMusic.CurrentAreaGlobal) == memory.ReadUInt32(WreckHahenMusic.AreaGlobal))
			return;
		WreckHahenMusic.PlayAreaMusic(memory, host);
	}
}

/// <summary>The lobby music setup and the area music selection.</summary>
public static class WreckHahenMusic
{
	/// <summary>The global holding the zone container task.</summary>
	public const uint ContainerGlobal = 0x00A8F320;

	/// <summary>The global holding the area the playing music was chosen for.</summary>
	public const uint AreaGlobal = 0x00A8F328;

	/// <summary>The global the music objects read their parent task from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the player slot the controller looks up.</summary>
	public const uint PlayerSlotGlobal = 0x00A9C4F4;

	/// <summary>The global that is non-zero while a music file is playing.</summary>
	public const uint PlayingGlobal = 0x00AC9D20;

	/// <summary>The global holding the area the client is in.</summary>
	public const uint CurrentAreaGlobal = 0x00AAB210;

	/// <summary>The global holding the first music float.</summary>
	public const uint VolumeGlobal = 0x00A8F314;

	/// <summary>The global holding the second music float.</summary>
	public const uint FadeGlobal = 0x00A8F318;

	/// <summary>The global holding the third music float.</summary>
	public const uint PitchGlobal = 0x00A8F31C;

	/// <summary>The music name at the same pointer slot the lobby selects: the first of the two defaults.</summary>
	public const uint DefaultTrackName = 0x00935170;

	/// <summary>The music name the lobby areas use instead of <see cref="DefaultTrackName"/>.</summary>
	public const uint LobbyTrackName = 0x00935188;

	/// <summary>The music name <see cref="PlayAreaMusic"/> plays in the debug build for area 15.</summary>
	public const uint DebugTrackName = 0x009351E0;

	/// <summary>The size of a zone object.</summary>
	public const int ZoneSize = 0xA0;

	/// <summary>The zone placement table of the area <see cref="ForestAreaId"/>: 12 rows of five words.</summary>
	public const uint ForestZoneTable = 0x00935040;

	/// <summary>The zone placement table of the areas 0 and <see cref="TownAreaId"/>: 12 rows of five words.</summary>
	public const uint TownZoneTable = 0x00934F40;

	/// <summary>The area id that selects <see cref="ForestZoneTable"/>.</summary>
	public const int ForestAreaId = 0x12;

	/// <summary>The area id that selects <see cref="TownZoneTable"/> besides area 0.</summary>
	public const int TownAreaId = 0x2D;

	private const int ZoneCount = 12;
	private const int RowSize = 20;
	private const int RecordWords = 15;

	/// <summary>Sets the three music floats: 1.0 at <see cref="VolumeGlobal"/>, 8.0 at <see cref="FadeGlobal"/> and 1.5 at <see cref="PitchGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00642C10)]
	public static void InitializeConstants(INativeMemory memory)
	{
		memory.WriteUInt32(VolumeGlobal, 0x3F800000);
		memory.WriteUInt32(FadeGlobal, 0x41000000);
		memory.WriteUInt32(PitchGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00642C30 selection (cdecl): in a lobby area it takes the lobby track name and remembers the current area in
	/// <see cref="AreaGlobal"/>, otherwise the default name and area 0. It then starts the track the area calls for: a fixed
	/// file name for the areas 1 to 15 listed by the original's jump table at 0x00934EFC, the chosen name for the others (and
	/// area 15 plays <see cref="DebugTrackName"/> in the debug build).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00642C30)]
	public static void PlayAreaMusic(INativeMemory memory, IWreckHahenHost host)
	{
		uint chosen;
		if (host.IsLobbyArea() != 0)
		{
			chosen = LobbyTrackName;
			memory.WriteUInt32(AreaGlobal, memory.ReadUInt32(CurrentAreaGlobal));
		}
		else
		{
			chosen = DefaultTrackName;
			memory.WriteUInt32(AreaGlobal, 0);
		}
		uint area = memory.ReadUInt32(AreaGlobal);
		uint name = area switch
		{
			1 => 0x00935194,
			3 => 0x009351B4,
			4 => 0x009351C4,
			5 => 0x009351D0,
			6 => 0x0092CC9C,
			7 => 0x009351A4,
			9 => 0x009351B4,
			10 => 0x0092CC78,
			12 => 0x0092CC84,
			14 => 0x0092CC84,
			15 => host.GetBuildMode() == 1 ? DebugTrackName : chosen,
			_ => chosen,
		};
		host.PlayMusic(name);
	}

	/// <summary>
	/// The 0x006427E8 switch (cdecl, one argument): unless <see cref="WreckHahenMusicZone.DisabledGlobal"/> is set or the build mode
	/// is 1, starts the track <paramref name="index"/> names in <see cref="WreckHahenMusicZone.TrackNames"/> when it is not the
	/// playing one and records it. The original reads the table unchecked.
	/// </summary>
	/// <param name="index">The track index.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006427E8)]
	public static void SwitchTrack(uint index, INativeMemory memory, IWreckHahenHost host)
	{
		if (memory.ReadUInt32(WreckHahenMusicZone.DisabledGlobal) != 0)
			return;
		if (host.GetBuildMode() == 1)
			return;
		if (index == memory.ReadUInt32(WreckHahenMusicZone.CurrentTrackGlobal))
			return;
		uint name = memory.ReadUInt32(WreckHahenMusicZone.TrackNames + index * 4);
		memory.WriteUInt32(WreckHahenMusicZone.CurrentTrackGlobal, index);
		host.PlayMusic(name);
	}

	/// <summary>
	/// The 0x006428BC setup: creates the zone container (0x1C bytes, task base constructor with parent 0) in
	/// <see cref="ContainerGlobal"/> and the controller (0x20 bytes) under <see cref="ParentGlobal"/>, sets the playing track to 4,
	/// and for the areas 0 and 0x2D (the town table) or 0x12 (the forest table) builds twelve zone objects: each row's words go to
	/// +0xC, +0x10, +0x14, +0x24 and +0x30 of one spawn record that persists across the rows.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006428BC)]
	public static void Initialize(INativeMemory memory, IWreckHahenHost host)
	{
		uint container = host.Allocate(0x1C);
		if (container != 0)
			host.ConstructBase(container, 0);
		memory.WriteUInt32(ContainerGlobal, container);
		uint controller = host.Allocate(0x20);
		if (controller != 0)
			WreckHahenMusicController.Construct(controller, memory.ReadUInt32(ParentGlobal), memory, host);
		memory.WriteUInt32(WreckHahenMusicZone.CurrentTrackGlobal, WreckHahenMusicZone.AreaTrack);
		Span<uint> record = stackalloc uint[RecordWords];
		host.ResetSpawnRecord(record);
		int area = host.GetAreaId();
		uint table;
		if (area == 0 || area == TownAreaId)
			table = TownZoneTable;
		else if (area == ForestAreaId)
			table = ForestZoneTable;
		else
			return;
		for (uint row = 0; row < ZoneCount; row++)
		{
			uint address = table + row * RowSize;
			record[3] = memory.ReadUInt32(address);
			record[4] = memory.ReadUInt32(address + 4);
			record[5] = memory.ReadUInt32(address + 8);
			record[9] = memory.ReadUInt32(address + 12);
			record[12] = memory.ReadUInt32(address + 16);
			uint zone = host.Allocate(ZoneSize);
			if (zone != 0)
				WreckHahenMusicZone.ConstructFromRecord(zone, memory.ReadUInt32(ContainerGlobal), record, memory, host);
		}
	}
}
