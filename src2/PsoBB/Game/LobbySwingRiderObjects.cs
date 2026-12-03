using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the lobby swing rider objects (vtables <c>0x00B36660</c>, <c>0x00B36760</c> and <c>0x00B366E0</c>) at <c>0x0067437C..0x006751A7</c>.</summary>
public interface ILobbySwingRiderHost : INativeObjectHost
{
	/// <summary>0x007127B0: releases the rider panel handle (thiscall on the handle).</summary>
	/// <param name="handle">The panel handle.</param>
	void ReleasePanelHandle(uint handle);

	/// <summary>0x006131F4: the animated map object destructor (thiscall).</summary>
	/// <param name="instance">The object's address.</param>
	void DestroyMotionObject(uint instance);

	/// <summary>0x006132E4: the animated map object constructor (thiscall, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="argument">The parent task.</param>
	void ConstructMotionObject(uint instance, uint argument);

	/// <summary>Calls the function at <paramref name="function"/> (a vtable slot or a global slot pointer) with the object in <c>ecx</c> and the given stack arguments.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="function">The function address.</param>
	/// <param name="arguments">The stack arguments (the callee pops them).</param>
	/// <returns>The function's <c>eax</c>.</returns>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004F7C84: whether the debug display is on (cdecl); zero when it is off.</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsDebugDisplayEnabled();

	/// <summary>0x00814298: plays sound <paramref name="sound"/> at the position record (cdecl, four arguments; the last two are zero).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The position record.</param>
	/// <param name="first">The third argument.</param>
	/// <param name="second">The fourth argument.</param>
	void PlaySound(int sound, uint position, uint first, uint second);

	/// <summary>0x006946A8: evaluates the object as a target candidate for every player (cdecl, two arguments).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="mode">The second argument.</param>
	void EvaluateObjectTarget(uint instance, int mode);

	/// <summary>0x0068D5A8: the player character in slot <paramref name="slot"/> (cdecl, one argument); zero when the slot is empty.</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The player's address, or zero.</returns>
	uint GetPlayer(uint slot);

	/// <summary>0x007B4D18: the field entity index of slot <paramref name="slot"/> (cdecl, one argument).</summary>
	/// <param name="slot">The player slot.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint GetEntityIndex(uint slot);

	/// <summary>0x007B647C: tests the entity against the object (thiscall on the object, three arguments, ret 12).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument (the loop counter).</param>
	/// <param name="second">The second argument (the entity index).</param>
	/// <param name="third">The third argument (the dword at +0xE0).</param>
	/// <returns>The result in <c>eax</c>; nonzero means a match.</returns>
	uint TestEntity(uint instance, uint first, uint second, uint third);

	/// <summary>0x007A90A8: the heading from the position record <paramref name="from"/> to <paramref name="to"/> (cdecl).</summary>
	/// <param name="from">The origin position record.</param>
	/// <param name="to">The target position record.</param>
	/// <returns>The heading in turn units.</returns>
	uint HeadingBetween(uint from, uint to);

	/// <summary>0x00694430: asks a player to start action <paramref name="action"/> facing <paramref name="heading"/> (thiscall on the player, two arguments, ret 8).</summary>
	/// <param name="player">The player's address.</param>
	/// <param name="action">The action id.</param>
	/// <param name="heading">The heading.</param>
	void RequestPlayerAction(uint player, uint action, uint heading);

	/// <summary>0x00857E98: frees heap memory (cdecl).</summary>
	/// <param name="memory">The block's address.</param>
	void ReleaseMemory(uint memory);

	/// <summary>0x008003E0: sends the eight byte command record (thiscall with the record's address in <c>ecx</c>).</summary>
	/// <param name="record">The eight record bytes.</param>
	void SendCommandRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006936B4: the player's name text (thiscall on the player).</summary>
	/// <param name="player">The player's address.</param>
	/// <returns>The address of the wide string.</returns>
	uint GetPlayerName(uint player);

	/// <summary>0x00857FED: copies the wide string <paramref name="source"/> to <paramref name="destination"/> (cdecl, two arguments).</summary>
	/// <param name="destination">The destination buffer.</param>
	/// <param name="source">The source string.</param>
	void CopyWideString(uint destination, uint source);

	/// <summary>0x0068BFA0: whether the player can be locked in place (thiscall on the player).</summary>
	/// <param name="player">The player's address.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsPlayerLockable(uint player);

	/// <summary>0x00688BC0: sets flag 0x1000 of the player's dword at +0x33C (thiscall).</summary>
	/// <param name="player">The player's address.</param>
	void LockPlayer(uint player);

	/// <summary>0x00688BAC: clears flag 0x1000 of the player's dword at +0x33C (thiscall).</summary>
	/// <param name="player">The player's address.</param>
	void UnlockPlayer(uint player);

	/// <summary>0x00689410: whether the player has flag 0x100 set in its dword at +0x33C (thiscall).</summary>
	/// <param name="player">The player's address.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint HasPlayerReadyFlag(uint player);

	/// <summary>0x0069D554: applies the player's position (+0x38) and heading (+0x60) (thiscall).</summary>
	/// <param name="player">The player's address.</param>
	void ApplyPlayerPosition(uint player);

	/// <summary>0x0073EC50: loads the panel resource <paramref name="resource"/> (cdecl, one argument).</summary>
	/// <param name="resource">The resource id.</param>
	/// <returns>The loaded resource's address.</returns>
	uint LoadPanelResource(uint resource);

	/// <summary>0x00714AB0: creates a panel from a resource at the screen position (cdecl, the resource and a pointer to two floats).</summary>
	/// <param name="resource">The resource.</param>
	/// <param name="x">The first position float.</param>
	/// <param name="y">The second position float.</param>
	/// <returns>The panel handle, or zero.</returns>
	uint CreatePanel(uint resource, float x, float y);

	/// <summary>0x00714D34: sets the text of row <paramref name="row"/> from the wide string (thiscall on the panel, two arguments, ret 8).</summary>
	/// <param name="panel">The panel handle.</param>
	/// <param name="text">The wide string.</param>
	/// <param name="row">The row index.</param>
	void SetPanelRowText(uint panel, uint text, uint row);

	/// <summary>0x00714D7C: sets the marker of row <paramref name="row"/> (thiscall on the panel, two arguments, ret 8).</summary>
	/// <param name="panel">The panel handle.</param>
	/// <param name="marked">The marker value, 0 or 1.</param>
	/// <param name="row">The row index.</param>
	void SetPanelRowMarker(uint panel, uint marked, uint row);

	/// <summary>0x00714DF8: sets the color of row <paramref name="row"/> (thiscall on the panel, two arguments, ret 8).</summary>
	/// <param name="panel">The panel handle.</param>
	/// <param name="color">The ARGB color.</param>
	/// <param name="row">The row index.</param>
	void SetPanelRowColor(uint panel, uint color, uint row);

	/// <summary>0x0082D990: pushes a copy of the transformation matrix at <paramref name="matrix"/> (thiscall).</summary>
	/// <param name="matrix">The matrix address.</param>
	void PushTransformation(uint matrix);

	/// <summary>0x008316B4: translates the matrix stack head (<c>ecx</c> 0) by the three floats at <paramref name="vector"/> (<c>edx</c>).</summary>
	/// <param name="vector">The vector's address.</param>
	void TranslateTransformation(uint vector);

	/// <summary>0x0082D8BC: rotates the matrix stack head (<c>ecx</c> 0) around the vertical axis by <paramref name="angle"/> (<c>edx</c>).</summary>
	/// <param name="angle">The angle.</param>
	void RotateTransformationY(uint angle);

	/// <summary>0x00830AA0: transforms the point by the current transformation and stores the result in <paramref name="destination"/> (<c>ecx</c> 0, the point in <c>edx</c>, ret 4).</summary>
	/// <param name="point">The three point dwords.</param>
	/// <param name="destination">The destination vector.</param>
	void TransformPoint(ReadOnlySpan<uint> point, uint destination);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopTransformation();

	/// <summary>0x007A8C04: adds the vector at <paramref name="source"/> to the vector at <paramref name="destination"/> (cdecl, two arguments).</summary>
	/// <param name="destination">The vector that is added to.</param>
	/// <param name="source">The vector that is added.</param>
	void AddVector(uint destination, uint source);

	/// <summary>0x0086B688: fills <paramref name="size"/> bytes at <paramref name="destination"/> with <paramref name="value"/> (cdecl, three arguments).</summary>
	/// <param name="destination">The destination.</param>
	/// <param name="value">The fill value.</param>
	/// <param name="size">The byte count.</param>
	void FillMemory(uint destination, uint value, uint size);

	/// <summary>0x006751A8: the post-construction initializer of the swing rider object (cdecl, one argument).</summary>
	/// <param name="instance">The object's address.</param>
	void InitializeRiderObject(uint instance);
}

/// <summary>
/// The lobby swing rider object (vtable <c>0x00B36660</c>, built on the animated map object): +0xD0 holds the state flags, +0xD4
/// the state, +0xD8 a countdown, +0xDC the mask of marked players, +0xF4 the rider panel and +0x104 the rider name count.
/// </summary>
public static class LobbySwingRootSetupObject
{
	/// <summary>The vtable address.</summary>
	public const uint Vtable = 0x00B36660;

	/// <summary>The global holding the function that vtable slot 5 resolves to.</summary>
	public const uint SetDataSlot = 0x00B36674;

	/// <summary>The first global float of the constructor (stored at +4).</summary>
	public const uint ConstructGlobal = 0x009C9920;

	/// <summary>The dword global that names the local rider slot.</summary>
	public const uint LocalSlot = 0x00A9C4F4;

	/// <summary>The global the entity match compares the player's +0x3F0 with.</summary>
	public const uint MatchKey = 0x00AAFCA0;

	/// <summary>The transformation matrix the offset placement pushes.</summary>
	public const uint Transformation = 0x00A21740;

	/// <summary>The sound played at the object's position.</summary>
	public const int RideSound = 0x587;

	private static uint Read(INativeMemory memory, uint address) => memory.ReadUInt32(address);

	private static uint Slot(uint instance, uint slot, INativeMemory memory) =>
		memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot));

	/// <summary>The <c>0x0067437C</c> panel release: when the handle at +0xF4 is set, releases it (<c>0x007127B0</c>) and clears +0xF4.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067437C)]
	public static void ReleasePanel(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint handle = Read(memory, unchecked(instance + 0xF4));
		if (handle != 0)
		{
			host.ReleasePanelHandle(handle);
			memory.WriteUInt32(unchecked(instance + 0xF4), 0);
		}
	}

	/// <summary>The <c>0x0067439C</c> destructor: stores <see cref="Vtable"/> and runs the animated map object destructor (<c>0x006131F4</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067439C)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroyMotionObject(instance);
	}

	/// <summary>The <c>0x00674460</c> finished test: <c>1</c> when flag 8 of +0xD0 is set, else <c>0</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	[Original(0x00674460)]
	public static uint IsFinished(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return (Read(memory, unchecked(instance + 0xD0)) & 8) != 0 ? 1u : 0u;
	}

	/// <summary>
	/// The <c>0x00674474</c> countdown: while flag 1 is set and flag 8 is not, decrements +0xD8 and, once it is negative, sets flag 8
	/// and clears flag 1.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00674474)]
	public static void CountDown(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint flags = Read(memory, unchecked(instance + 0xD0));
		if ((flags & 1) == 0 || (flags & 8) != 0)
		{
			return;
		}

		int remaining = unchecked((int)Read(memory, unchecked(instance + 0xD8)) - 1);
		memory.WriteUInt32(unchecked(instance + 0xD8), unchecked((uint)remaining));
		if (remaining < 0)
		{
			memory.WriteUInt32(unchecked(instance + 0xD0), (flags | 8) & 0xFFFFFFFE);
		}
	}

	/// <summary>The <c>0x006744A4</c> ride sound: plays <see cref="RideSound"/> at the position +0x38 (<c>0x00814298</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006744A4)]
	public static void PlayRideSound(uint instance, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		host.PlaySound(RideSound, unchecked(instance + 0x38), 0, 0);
	}

	/// <summary>The <c>0x006744BC</c> target evaluation: unless flag 8 of +0xD0 is set, evaluates the object as a target with mode -1 (<c>0x006946A8</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006744BC)]
	public static void EvaluateTarget(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((Read(memory, unchecked(instance + 0xD0)) & 8) == 0)
		{
			host.EvaluateObjectTarget(instance, -1);
		}
	}

	/// <summary>
	/// The <c>0x006744D4</c> player match: clears the mask at +0xDC, then for each of the four player slots with a player sets the slot's
	/// bit when one of the entity tests <c>1..count-1</c> (count at +0xA8) succeeds for a player whose +0x3F0 equals <see cref="MatchKey"/>.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006744D4)]
	public static void MarkMatchingPlayers(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		MarkPlayers(instance, memory, host);
	}

	private static void MarkPlayers(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		memory.WriteUInt32(unchecked(instance + 0xDC), 0);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
			{
				continue;
			}

			int count = unchecked((int)Read(memory, unchecked(instance + 0xA8)));
			if (count <= 1)
			{
				continue;
			}

			int test = 1;
			do
			{
				if (Read(memory, unchecked(player + 0x3F0)) == Read(memory, MatchKey))
				{
					uint entity = host.GetEntityIndex(slot);
					if (host.TestEntity(instance, unchecked((uint)test), entity, Read(memory, unchecked(instance + 0xE0))) != 0)
					{
						memory.WriteUInt32(unchecked(instance + 0xDC), Read(memory, unchecked(instance + 0xDC)) | (1u << (int)slot));
					}

					count = unchecked((int)Read(memory, unchecked(instance + 0xA8)));
				}

				test++;
			}
			while (test < count);
		}
	}

	/// <summary>
	/// The <c>0x00674564</c> state step (vtable slot): unless the debug display is on, runs the exit handler of the state when flag 0x10 of
	/// +0xD0 is set (slots 0x30, 0x38, 0x40, 0x48 for states 0..3) and clears the flag, then runs the update handler of the current state
	/// (slots 0x34, 0x3C, 0x44, 0x4C).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674564)]
	public static void RunStateHandlers(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.IsDebugDisplayEnabled() != 0)
		{
			return;
		}

		uint flags = Read(memory, unchecked(instance + 0xD0));
		int state;
		if ((flags & 0x10) != 0)
		{
			state = unchecked((short)memory.ReadUInt16(unchecked(instance + 0xD4)));
			uint enter = state switch { 0 => 0x30u, 1 => 0x38u, 2 => 0x40u, 3 => 0x48u, _ => 0u };
			if (enter != 0)
			{
				host.CallVirtual(instance, Slot(instance, enter, memory), []);
				flags = Read(memory, unchecked(instance + 0xD0));
				state = unchecked((short)memory.ReadUInt16(unchecked(instance + 0xD4)));
			}

			memory.WriteUInt32(unchecked(instance + 0xD0), flags & 0xFFFFFFEF);
		}
		else
		{
			state = unchecked((short)memory.ReadUInt16(unchecked(instance + 0xD4)));
		}

		uint update = state switch { 0 => 0x34u, 1 => 0x3Cu, 2 => 0x44u, 3 => 0x4Cu, _ => 0u };
		if (update != 0)
		{
			host.CallVirtual(instance, Slot(instance, update, memory), []);
		}
	}

	/// <summary>
	/// The <c>0x0067463C</c> face request: when slot <paramref name="slot"/> (low word) holds a player, asks it to start action 0xC facing
	/// this object, sets the countdown at +0xD8 to 0x1C and sets flag 1 of +0xD0.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="slot">The player slot (the low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067463C)]
	public static void FacePlayer(uint instance, uint slot, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(slot & 0xFFFF);
		if (player == 0)
		{
			return;
		}

		uint heading = host.HeadingBetween(unchecked(player + 0x38), unchecked(instance + 0x38));
		host.RequestPlayerAction(player, 0xC, heading);
		memory.WriteUInt32(unchecked(instance + 0xD8), 0x1C);
		memory.WriteUInt32(unchecked(instance + 0xD0), Read(memory, unchecked(instance + 0xD0)) | 1);
	}

	/// <summary>The <c>0x00674AA0</c> phase command: sends the sign extended low word of <paramref name="value"/> with the dword at +0xF8 (<see cref="SendCommand"/>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="value">The value (the low word is sign extended).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674AA0)]
	public static void SendPhaseCommand(uint instance, uint value, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		SendCommand(instance, unchecked((uint)(int)(short)value), Read(memory, unchecked(instance + 0xF8)), memory, host);
	}

	/// <summary>
	/// The <c>0x00674AB4</c> command send: builds the record <c>D4 02 FF FF</c>, the low word of <paramref name="first"/>, the low byte of the
	/// dword at +0xCC and the low byte of <paramref name="second"/>, and sends it (<c>0x008003E0</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="first">The first argument (the low word is used).</param>
	/// <param name="second">The second argument (the low byte is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674AB4)]
	public static void SendCommand(uint instance, uint first, uint second, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<byte> record =
		[
			0xD4, 2, 0xFF, 0xFF,
			(byte)first, (byte)(first >> 8),
			(byte)Read(memory, unchecked(instance + 0xCC)),
			(byte)second,
		];
		host.SendCommandRecord(record);
	}

	/// <summary>The <c>0x00674AF4</c> seat pick: when the signed byte at +7 of the record is in 0..3, stores it at +0xFC.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="record">The command record.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00674AF4)]
	public static void SelectSeat(uint instance, uint record, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int seat = unchecked((sbyte)memory.ReadByte(unchecked(record + 7)));
		if (seat >= 0 && seat < 4)
		{
			memory.WriteUInt32(unchecked(instance + 0xFC), unchecked((uint)seat));
		}
	}

	/// <summary>
	/// The <c>0x00674B1C</c> roster refresh: rebuilds the player mask like <see cref="MarkMatchingPlayers"/>, collects the names of the
	/// present players into the 0x30 byte rows at +0x108 (<c>0x006936B4</c>, <c>0x00857FED</c>) counting them at +0x104, pads the unused
	/// rows with the wide character '0', then locks or unlocks the local player by whether it is marked.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674B1C)]
	public static void RefreshRoster(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		MarkPlayers(instance, memory, host);
		memory.WriteUInt32(unchecked(instance + 0x104), 0);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
			{
				continue;
			}

			uint name = host.GetPlayerName(player);
			uint row = Read(memory, unchecked(instance + 0x104));
			host.CopyWideString(unchecked(instance + 0x108 + row * 0x30), name);
			memory.WriteUInt32(unchecked(instance + 0x104), unchecked(Read(memory, unchecked(instance + 0x104)) + 1));
		}

		int count = unchecked((int)Read(memory, unchecked(instance + 0x104)));
		if (count < 4)
		{
			uint offset = unchecked((uint)count * 0x30);
			if (unchecked(4 - count) >= 6)
			{
				do
				{
					for (uint k = 0; k < 5; k++)
					{
						memory.WriteUInt16(unchecked(instance + offset + 0x108 + k * 0x30), 0x30);
					}

					count = unchecked(count + 5);
					offset = unchecked(offset + 0xF0);
				}
				while (count < -2);
			}

			offset = unchecked((uint)count * 0x30);
			do
			{
				memory.WriteUInt16(unchecked(instance + offset + 0x108), 0x30);
				offset = unchecked(offset + 0x30);
				count++;
			}
			while (count < 4);
		}

		uint local = host.GetPlayer(Read(memory, LocalSlot));
		if (local == 0)
		{
			return;
		}

		if (IsMarked(instance, memory.ReadUInt16(LocalSlot), memory) != 0)
		{
			if (host.IsPlayerLockable(local) != 0)
			{
				host.LockPlayer(local);
				memory.WriteUInt32(unchecked(instance + 0xD0), Read(memory, unchecked(instance + 0xD0)) | 2);
			}

			return;
		}

		if (host.IsPlayerLockable(local) == 0 && (Read(memory, unchecked(instance + 0xD0)) & 2) != 0)
		{
			host.UnlockPlayer(local);
			memory.WriteUInt32(unchecked(instance + 0xD0), Read(memory, unchecked(instance + 0xD0)) & 0xFFFFFFFD);
		}
	}

	/// <summary>The <c>0x00674D00</c> mark test: <c>1</c> when bit (<paramref name="index"/> low word, shift count taken modulo 32) of the mask at +0xDC is set, else <c>0</c>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="index">The bit index (the low word is used).</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	[Original(0x00674D00)]
	public static uint IsMarked(uint instance, uint index, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		return (Read(memory, unchecked(instance + 0xDC)) & (1u << (int)(index & 0xFFFF))) != 0 ? 1u : 0u;
	}

	/// <summary>
	/// The <c>0x00674D24</c> panel update: when there is no panel and the local slot is marked, creates one (resource 0x36 at 229, 104),
	/// sets its two flag bits and the row texts; then sets the marker and color of every row.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674D24)]
	public static void UpdatePanel(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint panel = Read(memory, unchecked(instance + 0xF4));
		if (panel == 0 && IsMarked(instance, memory.ReadUInt16(LocalSlot), memory) != 0)
		{
			uint resource = host.LoadPanelResource(0x36);
			panel = host.CreatePanel(resource, 229.0f, 104.0f);
			memory.WriteUInt32(unchecked(instance + 0xF4), panel);
			if (panel != 0)
			{
				memory.WriteUInt16(unchecked(panel + 0x84), (ushort)(memory.ReadUInt16(unchecked(panel + 0x84)) | 0x40));
				uint again = Read(memory, unchecked(instance + 0xF4));
				memory.WriteUInt16(unchecked(again + 0x84), (ushort)(memory.ReadUInt16(unchecked(again + 0x84)) | 0x80));
				if (unchecked((int)Read(memory, unchecked(instance + 0x104))) > 0)
				{
					uint row = 0;
					do
					{
						host.SetPanelRowText(Read(memory, unchecked(instance + 0xF4)), unchecked(instance + 0x108 + row * 0x30), row);
						row++;
					}
					while (unchecked((int)row) < unchecked((int)Read(memory, unchecked(instance + 0x104))));
				}

				panel = Read(memory, unchecked(instance + 0xF4));
			}
		}

		if (panel == 0 || unchecked((int)Read(memory, unchecked(instance + 0x104))) <= 0)
		{
			return;
		}

		uint handle = panel;
		uint index = 0;
		while (true)
		{
			uint marked = (Read(memory, unchecked(instance + 0xDC)) & (1u << (int)index)) != 0 ? 1u : 0u;
			host.SetPanelRowMarker(handle, marked, index);
			host.SetPanelRowColor(Read(memory, unchecked(instance + 0xF4)), 0xFFF0F0F0, index);
			index++;
			if (unchecked((int)index) >= unchecked((int)Read(memory, unchecked(instance + 0x104))))
			{
				break;
			}

			handle = Read(memory, unchecked(instance + 0xF4));
		}
	}

	/// <summary>
	/// The <c>0x00674E6C</c> panel highlight: when the local player exists and is marked and its vtable slot 0x8C (or the ready flag test
	/// <c>0x00689410</c>) succeeds, sets bits 4 and 0x10 of the word at +8 of the panel; otherwise clears them, or releases the panel
	/// when the local player is not marked.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674E6C)]
	public static void UpdatePanelHighlight(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(Read(memory, LocalSlot));
		bool set = false;
		if (player != 0)
		{
			if (IsMarked(instance, memory.ReadUInt16(LocalSlot), memory) == 0)
			{
				ReleasePanel(instance, memory, host);
				return;
			}

			set = host.CallVirtual(player, Slot(player, 0x8C, memory), []) != 0 || host.HasPlayerReadyFlag(player) != 0;
		}

		uint panel = Read(memory, unchecked(instance + 0xF4));
		if (panel == 0)
		{
			return;
		}

		if (set)
		{
			memory.WriteUInt16(unchecked(panel + 8), (ushort)(memory.ReadUInt16(unchecked(panel + 8)) | 4));
			uint again = Read(memory, unchecked(instance + 0xF4));
			memory.WriteUInt16(unchecked(again + 8), (ushort)(memory.ReadUInt16(unchecked(again + 8)) | 0x10));
		}
		else
		{
			memory.WriteUInt16(unchecked(panel + 8), (ushort)(memory.ReadUInt16(unchecked(panel + 8)) & 0xFFFB));
			uint again = Read(memory, unchecked(instance + 0xF4));
			memory.WriteUInt16(unchecked(again + 8), (ushort)(memory.ReadUInt16(unchecked(again + 8)) & 0xFFEF));
		}
	}

	/// <summary>
	/// The <c>0x00674F18</c> rider placement: for each marked player slot with a player, pushes the transformation, translates by +0xE4,
	/// rotates by +0xF0, transforms the player-to-object offset (doubles rounded to floats) into the player's position (+0x38), pops,
	/// adds the object's position, and adds the rotation to the player's heading at +0x60 (low word).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674F18)]
	public static void PlaceRiders(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0 || (Read(memory, unchecked(instance + 0xDC)) & (1u << (int)slot)) == 0)
			{
				continue;
			}

			uint x = Offset(memory, unchecked(player + 0x38), unchecked(instance + 0x38));
			uint y = Offset(memory, unchecked(player + 0x3C), unchecked(instance + 0x3C));
			uint z = Offset(memory, unchecked(player + 0x40), unchecked(instance + 0x40));
			host.PushTransformation(Transformation);
			host.TranslateTransformation(unchecked(instance + 0xE4));
			host.RotateTransformationY(Read(memory, unchecked(instance + 0xF0)));
			host.TransformPoint([x, y, z], unchecked(player + 0x38));
			host.PopTransformation();
			host.AddVector(unchecked(player + 0x38), unchecked(instance + 0x38));
			uint heading = unchecked(Read(memory, unchecked(instance + 0xF0)) + Read(memory, unchecked(player + 0x60)));
			memory.WriteUInt32(unchecked(player + 0x60), (ushort)heading);
		}
	}

	private static uint Offset(INativeMemory memory, uint minuend, uint subtrahend) =>
		BitConverter.SingleToUInt32Bits((float)((double)BitConverter.UInt32BitsToSingle(memory.ReadUInt32(minuend)) - BitConverter.UInt32BitsToSingle(memory.ReadUInt32(subtrahend))));

	/// <summary>The <c>0x00674FD0</c> local player action: when the local player exists and is marked, applies its position (<c>0x0069D554</c>).</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674FD0)]
	public static void ApplyLocalPlayerPosition(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(Read(memory, LocalSlot));
		if (player != 0 && IsMarked(instance, memory.ReadUInt16(LocalSlot), memory) != 0)
		{
			host.ApplyPlayerPosition(player);
		}
	}

	/// <summary>
	/// The <c>0x006750E8</c> constructor (ret 8): runs the animated map object constructor (<c>0x006132E4</c>) with <paramref name="parent"/>,
	/// stores <see cref="Vtable"/>, copies the float at <see cref="ConstructGlobal"/> to +4, runs the function in <see cref="SetDataSlot"/>
	/// with <paramref name="setData"/> and initializes the state fields (+0xD0 = 0x10, +0xE0 = 500.0, +0x98 = 3, the rest 0) and flag 0x40000000 of +0x30.
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x006750E8)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructMotionObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(unchecked(instance + 4), Read(memory, ConstructGlobal));
		host.CallVirtual(instance, Read(memory, SetDataSlot), [setData]);
		uint flags = Read(memory, unchecked(instance + 0x30));
		memory.WriteUInt32(unchecked(instance + 0xD0), 0x10);
		memory.WriteUInt16(unchecked(instance + 0xC8), 0);
		memory.WriteUInt32(unchecked(instance + 0xE0), 0x43FA0000);
		memory.WriteUInt32(unchecked(instance + 0xCC), 0);
		memory.WriteUInt16(unchecked(instance + 0xD4), 0);
		memory.WriteUInt16(unchecked(instance + 0xD6), 0);
		memory.WriteUInt32(unchecked(instance + 0x98), 3);
		memory.WriteUInt32(unchecked(instance + 0xD8), 0);
		memory.WriteUInt32(unchecked(instance + 0xDC), 0);
		memory.WriteUInt32(unchecked(instance + 0x30), flags | 0x40000000);
		return instance;
	}
}

/// <summary>The lobby swing rider phase object (vtable <c>0x00B36760</c>): the destructor layer over <see cref="LobbySwingRootSetupObject"/>.</summary>
public static class LobbySwingRiderPhaseObject
{
	/// <summary>The vtable address.</summary>
	public const uint Vtable = 0x00B36760;

	/// <summary>The <c>0x006743EC</c> deleting destructor (ret 4): runs <see cref="Destroy"/> and frees the object (<c>0x005C2F74</c>) when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="flags">The destructor flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006743EC)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	/// <summary>The <c>0x00674410</c> destructor: stores <see cref="Vtable"/> and runs <see cref="LobbySwingRootSetupObject.Destroy"/>.</summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674410)]
	public static void Destroy(uint instance, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		LobbySwingRootSetupObject.Destroy(instance, memory, host);
	}
}

/// <summary>The lobby swing rider base object (vtable <c>0x00B366E0</c>): the concrete rider object built over <see cref="LobbySwingRootSetupObject"/>.</summary>
public static class LobbySwingRiderBaseObject
{
	/// <summary>The vtable address.</summary>
	public const uint Vtable = 0x00B366E0;

	/// <summary>The second global float of the constructor (stored at +4).</summary>
	public const uint ConstructGlobal = 0x009C9924;

	/// <summary>
	/// The <c>0x00675008</c> constructor (ret 8): runs <see cref="LobbySwingRootSetupObject.Construct"/>, stores <see cref="Vtable"/> and the float at
	/// <see cref="ConstructGlobal"/> at +4, copies the dword at +0x84 to +0xCC, clears the rider fields (+0xC8..+0x104), zeroes the 0xC0 name bytes at
	/// +0x108 (<c>0x0086B688</c>) and runs the initializer (<c>0x006751A8</c>).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="setData">The spawn data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x00675008)]
	public static uint Construct(uint instance, uint parent, uint setData, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		LobbySwingRootSetupObject.Construct(instance, parent, setData, memory, host);
		uint source = memory.ReadUInt32(unchecked(instance + 0x84));
		memory.WriteUInt32(instance, Vtable);
		uint global = memory.ReadUInt32(ConstructGlobal);
		memory.WriteUInt32(unchecked(instance + 0xE4), 0);
		memory.WriteUInt32(unchecked(instance + 4), global);
		memory.WriteUInt32(unchecked(instance + 0xE8), 0);
		memory.WriteUInt16(unchecked(instance + 0xC8), 0);
		memory.WriteUInt32(unchecked(instance + 0xEC), 0);
		memory.WriteUInt32(unchecked(instance + 0xCC), source);
		memory.WriteUInt32(unchecked(instance + 0xF0), 0);
		memory.WriteUInt32(unchecked(instance + 0xF4), 0);
		memory.WriteUInt32(unchecked(instance + 0xF8), 0);
		memory.WriteUInt32(unchecked(instance + 0xFC), 0);
		memory.WriteUInt32(unchecked(instance + 0x100), 0);
		memory.WriteUInt32(unchecked(instance + 0x104), 0);
		host.FillMemory(unchecked(instance + 0x108), 0, 0xC0);
		host.InitializeRiderObject(instance);
		return instance;
	}
}

/// <summary>The sixteen entry table at <c>0x00A8FE80</c> of swing seat records (the first dword of a record is its head object, the next four are seat objects) and the commands sent to them.</summary>
public static class LobbySwingSeatTable
{
	/// <summary>The table address.</summary>
	public const uint Table = 0x00A8FE80;

	private static uint Slot(uint instance, uint slot, INativeMemory memory) =>
		memory.ReadUInt32(unchecked(memory.ReadUInt32(instance) + slot));

	/// <summary>The <c>0x0067468C</c> table release: from entry 15 down to 0, frees every set entry (<c>0x00857E98</c>) and clears it.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0067468C)]
	public static void ReleaseAll(INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		for (int index = 15; index >= 0; index--)
		{
			uint address = unchecked(Table + (uint)index * 4);
			uint record = memory.ReadUInt32(address);
			if (record != 0)
			{
				host.ReleaseMemory(record);
				memory.WriteUInt32(address, 0);
			}
		}
	}

	/// <summary>The <c>0x006748EC</c> head lookup (index in <c>eax</c>): the first dword of entry <paramref name="index"/> when it is in 0..15 and set, else <c>0</c>.</summary>
	/// <param name="index">The entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	[Original(0x006748EC)]
	public static uint GetHead(int index, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		if (index >= 0 && index < 16)
		{
			uint record = memory.ReadUInt32(unchecked(Table + (uint)index * 4));
			if (record != 0)
			{
				return memory.ReadUInt32(record);
			}
		}

		return 0;
	}

	/// <summary>The <c>0x006748E8</c> head lookup with the index on the stack (cdecl): loads it into <c>eax</c> and runs the code of <see cref="GetHead"/>.</summary>
	/// <param name="index">The entry index.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	[Original(0x006748E8)]
	public static uint GetHeadFromArgument(int index, INativeMemory memory) => GetHead(index, memory);

	/// <summary>
	/// The <c>0x00674914</c> command to one seat (ret 4): for command 0..5 (signed word at +4 of the record) puts the seat into state
	/// 3, 3, 0, 1, 3, 2 (flag 0x10 of +0xD0 set and +0xD6 cleared when it changes) and runs its vtable slot 0x54, 0x58, 0x5C, 0x60, 0x64 or 0x68 with the record.
	/// </summary>
	/// <param name="seat">The seat object's address.</param>
	/// <param name="record">The command record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00674914)]
	public static void SendCommandToSeat(uint seat, uint record, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Apply(seat, record, unchecked((short)memory.ReadUInt16(unchecked(record + 4))), memory, host);
	}

	/// <summary>
	/// The <c>0x006746BC</c> command broadcast: for a record with command 0..5, sends it to the head of the entry named by the signed byte
	/// at +6 (<see cref="SendCommandToSeat"/>), then to each of the four seats of the entry named by that byte.
	/// </summary>
	/// <param name="record">The command record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006746BC)]
	public static void Broadcast(uint record, INativeMemory memory, ILobbySwingRiderHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int command = unchecked((short)memory.ReadUInt16(unchecked(record + 4)));
		if (command < 0 || command >= 6)
		{
			return;
		}

		int entry = unchecked((sbyte)memory.ReadByte(unchecked(record + 6)));
		uint head = GetHead(entry, memory);
		if (head != 0)
		{
			SendCommandToSeat(head, record, memory, host);
			entry = unchecked((sbyte)memory.ReadByte(unchecked(record + 6)));
		}

		int seatIndex = 0;
		while (true)
		{
			uint seat = 0;
			if (entry >= 0 && entry < 16 && seatIndex >= 0 && seatIndex < 4)
			{
				uint entryRecord = memory.ReadUInt32(unchecked(Table + (uint)entry * 4));
				if (entryRecord != 0)
				{
					seat = memory.ReadUInt32(unchecked(entryRecord + (uint)seatIndex * 4 + 4));
				}
			}

			if (seat != 0)
			{
				Apply(seat, record, unchecked((short)memory.ReadUInt16(unchecked(record + 4))), memory, host);
			}

			seatIndex++;
			if (seatIndex >= 4)
			{
				break;
			}

			entry = unchecked((sbyte)memory.ReadByte(unchecked(record + 6)));
		}
	}

	private static void Apply(uint seat, uint record, int command, INativeMemory memory, ILobbySwingRiderHost host)
	{
		(int state, uint slot) = command switch
		{
			0 => (3, 0x54u),
			1 => (3, 0x58u),
			2 => (0, 0x5Cu),
			3 => (1, 0x60u),
			4 => (3, 0x64u),
			5 => (2, 0x68u),
			_ => (0, 0u),
		};
		if (slot == 0)
		{
			return;
		}

		if (unchecked((short)memory.ReadUInt16(unchecked(seat + 0xD4))) != state)
		{
			memory.WriteUInt16(unchecked(seat + 0xD4), (ushort)state);
			memory.WriteUInt16(unchecked(seat + 0xD6), 0);
			memory.WriteUInt32(unchecked(seat + 0xD0), memory.ReadUInt32(unchecked(seat + 0xD0)) | 0x10);
		}

		host.CallVirtual(seat, Slot(seat, slot, memory), [record]);
	}
}
