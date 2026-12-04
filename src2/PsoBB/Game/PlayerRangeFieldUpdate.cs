using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the player-range gathering object's update at 0x0066B9E0.</summary>
public interface IPlayerRangeFieldUpdateHost
{
	/// <summary>0x007127B0: releases a window object (thiscall).</summary>
	/// <param name="window">The window.</param>
	void ReleaseObject(uint window);

	/// <summary>0x0064CBB4: the local player when it stands inside the radius (thiscall, one argument, ret 4); zero otherwise.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="radius">The radius bits.</param>
	/// <returns>The player, or zero.</returns>
	uint FindPlayerWithin(uint instance, uint radius);

	/// <summary>0x0064BEF4: releases the hold of the player in a slot (thiscall register unused, one argument, ret 4).</summary>
	/// <param name="instance">The object, passed in <c>ecx</c>.</param>
	/// <param name="slot">The player slot.</param>
	void ClearPlayerHold(uint instance, uint slot);

	/// <summary>0x0064CC10: marks the player in a slot as held (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The player slot.</param>
	void MarkPlayer(uint instance, uint slot);

	/// <summary>0x0068D5A8: the player in slot <paramref name="index"/>, or zero (cdecl, one argument).</summary>
	/// <param name="index">The slot.</param>
	/// <returns>The player, or zero.</returns>
	uint GetPlayer(uint index);

	/// <summary>0x0078EA50: the squared distance on the ground plane between two position vectors (cdecl, two arguments, float in st0).</summary>
	/// <param name="first">The first vector.</param>
	/// <param name="second">The second vector.</param>
	/// <returns>The squared distance.</returns>
	float GetDistanceSquared(uint first, uint second);

	/// <summary>0x0052CF54: whether the network session is active (cdecl).</summary>
	/// <returns>Non-zero when it is.</returns>
	uint IsSessionActive();

	/// <summary>0x007A61A4: the scene that is running (cdecl).</summary>
	/// <returns>The scene number.</returns>
	uint GetCurrentScene();

	/// <summary>0x008003E0: broadcasts the six-byte record the object builds (thiscall, record in <c>ecx</c>).</summary>
	/// <param name="record">The record bytes.</param>
	void SendRecord(ReadOnlySpan<byte> record);

	/// <summary>0x0066C254: tests the condition that suppresses the first prompt (thiscall); non-zero when it holds.</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The test result.</returns>
	uint IsPromptSuppressed(uint instance);

	/// <summary>0x0066C268: sets the talking player from a slot and clears four player flags (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The slot, a word.</param>
	void FocusTalkPlayer(uint instance, uint slot);

	/// <summary>0x0066C2AC: releases the windows the object holds (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseWindows(uint instance);

	/// <summary>0x0066C340: whether the gathering must be cancelled (thiscall); non-zero when it must.</summary>
	/// <param name="instance">The object.</param>
	/// <returns>The test result.</returns>
	uint ShouldCancel(uint instance);

	/// <summary>0x0073CD8C: creates the prompt window for a player on the object (cdecl, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="player">The player index.</param>
	/// <returns>The window, or zero.</returns>
	uint CreatePromptWindow(uint instance, uint player);

	/// <summary>0x0079317C: the interface message for an id (cdecl).</summary>
	/// <param name="id">The message id.</param>
	/// <returns>The message.</returns>
	uint GetMessageText(uint id);

	/// <summary>0x0073EC50: looks up a text by id (cdecl).</summary>
	/// <param name="id">The text id.</param>
	/// <returns>The text.</returns>
	uint LookupText(uint id);

	/// <summary>0x0073CE70: lays out the first prompt window (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="window">The window.</param>
	/// <param name="message">The message.</param>
	/// <param name="text">The text.</param>
	/// <param name="width">The width bits.</param>
	void LayoutPromptWindow(uint window, uint message, uint text, uint width);

	/// <summary>0x0073D0B0: lays out the second prompt window (thiscall, three arguments, ret 0xC).</summary>
	/// <param name="window">The window.</param>
	/// <param name="message">The message.</param>
	/// <param name="text">The text.</param>
	/// <param name="width">The width bits.</param>
	void LayoutSecondPromptWindow(uint window, uint message, uint text, uint width);

	/// <summary>0x0073D148: shows the prompt window's child (thiscall, one argument, ret 4).</summary>
	/// <param name="window">The window.</param>
	/// <param name="value">The argument.</param>
	void ShowPromptChild(uint window, int value);

	/// <summary>0x0073D170: finishes the prompt window (thiscall).</summary>
	/// <param name="window">The window.</param>
	void FinishPromptWindow(uint window);

	/// <summary>0x00717D68: opens the talk window (cdecl).</summary>
	void OpenTalk();

	/// <summary>0x00717F08: shows the talk prompt of a player (cdecl, one argument).</summary>
	/// <param name="id">The player index.</param>
	void ShowTalkPrompt(uint id);

	/// <summary>0x0073D114: whether the prompt's inner window has flag 0x04 set (thiscall).</summary>
	/// <param name="window">The prompt window.</param>
	/// <returns>Non-zero when it is.</returns>
	uint IsPromptFlagFour(uint window);

	/// <summary>0x0073CE50: whether the prompt's inner window has flag 0x02 set (thiscall).</summary>
	/// <param name="window">The prompt window.</param>
	/// <returns>Non-zero when it is.</returns>
	uint IsPromptFlagTwo(uint window);

	/// <summary>0x0073D134: the prompt's inner window result, or -1 without one (thiscall).</summary>
	/// <param name="window">The prompt window.</param>
	/// <returns>The result.</returns>
	uint GetPromptResult(uint window);

	/// <summary>0x00714AB0: creates the listing window from a text at a screen position (cdecl, two arguments); the record holds two floats.</summary>
	/// <param name="text">The text.</param>
	/// <param name="position">The position record.</param>
	/// <returns>The window, or zero.</returns>
	uint CreateListingWindow(uint text, ReadOnlySpan<uint> position);

	/// <summary>0x00714D34: adds a name entry to the listing window (thiscall, two arguments, ret 8).</summary>
	/// <param name="window">The listing window.</param>
	/// <param name="name">The name record.</param>
	/// <param name="index">The entry index.</param>
	void AddListingEntry(uint window, uint name, uint index);

	/// <summary>0x00714D7C: enables or disables a listing entry (thiscall, two arguments, ret 8).</summary>
	/// <param name="window">The listing window.</param>
	/// <param name="enabled">The flag.</param>
	/// <param name="index">The entry index.</param>
	void SetListingEntryEnabled(uint window, uint enabled, uint index);

	/// <summary>0x00714DF8: colors a listing entry (thiscall, two arguments, ret 8).</summary>
	/// <param name="window">The listing window.</param>
	/// <param name="color">The color.</param>
	/// <param name="index">The entry index.</param>
	void SetListingEntryColor(uint window, uint color, uint index);

	/// <summary>0x00791748: a cdecl one-argument call made after the listing is refreshed.</summary>
	/// <param name="value">The argument.</param>
	void PrepareListing(uint value);
}

/// <summary>
/// The update of the player-range gathering object (the family of <see cref="PlayerRangeFieldObject"/>): a state machine over the sub-state word at +0xE4 that
/// shows a prompt and a player listing while the local player stands in range and broadcasts a record once everyone is there.
/// </summary>
public static class PlayerRangeFieldUpdate
{
	private const uint LocalPlayerGlobal = 0x00A9C4F4;
	private const uint AreaGlobal = 0x00AAFCA0;
	private const uint SessionGlobal = 0x009C9558;
	private const uint StartGlobalA = 0x00A8FD0C;
	private const uint StartGlobalB = 0x00A8FD04;
	private const uint GatheringScene = 0x0B;

	private static short ReadShort(INativeMemory memory, uint address) => unchecked((short)memory.ReadUInt16(address));

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>
	/// The 0x0066B9E0 update (thiscall): a pending request at +0x1C0 forces +0xE0 to 3; otherwise the sub-state at +0xE4 selects the start (0), the
	/// listing and prompt phase (1, 2), the hold release (3), the wait for everyone in range (4) or, for -1, the window release.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B9E0)]
	public static void Update(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(instance + 0x1C0) == 1)
		{
			memory.WriteUInt16(instance + 0xE0, 3);
			return;
		}

		switch (ReadShort(memory, instance + 0xE4))
		{
			case 0:
				memory.WriteUInt32(instance + 0x1D4, 0);
				memory.WriteUInt32(instance + 0x1D8, 0);
				memory.WriteUInt16(instance + 0xE4, 1);
				memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(StartGlobalA));
				memory.WriteUInt32(instance + 0xD8, memory.ReadUInt32(StartGlobalB));
				return;
			case 1:
				StepOne(instance, memory, host);
				return;
			case 2:
				StepTwo(instance, memory, host);
				return;
			case 3:
				host.ClearPlayerHold(instance, memory.ReadUInt32(LocalPlayerGlobal));
				memory.WriteUInt16(instance + 0xE4, 4);
				return;
			case 4:
				StepFour(instance, memory, host);
				return;
			case -1:
				host.ReleaseWindows(instance);
				return;
			default:
				return;
		}
	}

	private static void StepFour(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		if (host.FindPlayerWithin(instance, memory.ReadUInt32(instance + 0xAC)) == 0)
		{
			memory.WriteUInt16(instance + 0xE4, 1);
			return;
		}

		BroadcastWhenGathered(instance, memory, host);
	}

	private static void StepOne(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		if (host.ShouldCancel(instance) != 0 || host.FindPlayerWithin(instance, memory.ReadUInt32(instance + 0xAC)) == 0)
		{
			uint held = memory.ReadUInt32(instance + 0xB0);
			if (held != 0)
			{
				host.ReleaseObject(held);
				memory.WriteUInt32(instance + 0xB0, 0);
			}

			uint listing = memory.ReadUInt32(instance + 0x1C8);
			if (listing != 0)
			{
				host.ReleaseObject(listing);
				memory.WriteUInt32(instance + 0x1C8, 0);
			}

			return;
		}

		CreatePrompt(instance, memory, host);
		RefreshListing(instance, memory, host);
		host.PrepareListing(0);
		host.MarkPlayer(instance, memory.ReadUInt32(LocalPlayerGlobal));
		memory.WriteUInt16(instance + 0xE4, 2);
	}

	private static void StepTwo(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		CreatePrompt(instance, memory, host);
		RefreshListing(instance, memory, host);
		host.PrepareListing(0);
		uint prompt = memory.ReadUInt32(instance + 0x1CC);
		if (prompt != 0)
		{
			if (host.IsPromptFlagFour(prompt) != 0)
				memory.WriteUInt16(instance + 0xE4, 3);
			else if (host.IsPromptFlagTwo(memory.ReadUInt32(instance + 0x1CC)) != 0)
			{
				uint result = host.GetPromptResult(memory.ReadUInt32(instance + 0x1CC));
				if (result == 0)
				{
					host.MarkPlayer(instance, memory.ReadUInt32(LocalPlayerGlobal));
					memory.WriteUInt32(instance + 0x1D4, 1);
					SendRecord(instance, 1, memory, host);
					memory.WriteUInt16(instance + 0xE4, 5);
				}
				else if (result == 1)
					memory.WriteUInt16(instance + 0xE4, 3);
			}
		}

		if (host.ShouldCancel(instance) != 0)
			memory.WriteUInt16(instance + 0xE4, 3);
		BroadcastWhenGathered(instance, memory, host);
		if (ReadShort(memory, instance + 0xE4) != 2)
			host.ReleaseWindows(instance);
	}

	private static void BroadcastWhenGathered(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		if (memory.ReadUInt32(SessionGlobal) == 0 || host.GetCurrentScene() != GatheringScene || host.IsSessionActive() == 0)
			return;
		if (!EveryoneInRange(instance, memory, host))
			return;
		SendRecord(instance, 2, memory, host);
		memory.WriteUInt16(instance + 0xE4, 5);
	}

	private static bool EveryoneInRange(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		bool all = true;
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
				continue;
			if (memory.ReadUInt32(player + 0x3F0) != memory.ReadUInt32(AreaGlobal))
			{
				all = false;
				continue;
			}

			float distance = host.GetDistanceSquared(player + 0x38, instance + 0x38);
			double radius = ReadSingle(memory, instance + 0xAC);
			if (!(radius * radius >= distance))
				all = false;
		}

		return all;
	}

	private static void SendRecord(uint instance, byte value, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		ushort id = memory.ReadUInt16(instance + 0x1C);
		Span<byte> record = [0x6A, 2, (byte)id, (byte)(id >> 8), value, 0];
		host.SendRecord(record);
	}

	private static void CreatePrompt(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		short phase = ReadShort(memory, instance + 0xE2);
		if (phase == 0)
		{
			if (host.IsPromptSuppressed(instance) == 0 && memory.ReadUInt32(instance + 0x1CC) == 0)
				CreatePromptWindow(instance, 0x54, true, memory, host);
		}
		else if (phase == 1 && memory.ReadUInt32(instance + 0x1CC) == 0)
			CreatePromptWindow(instance, 0x55, false, memory, host);
	}

	private static void CreatePromptWindow(uint instance, uint messageId, bool first, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		uint window = host.CreatePromptWindow(instance, memory.ReadUInt32(LocalPlayerGlobal));
		memory.WriteUInt32(instance + 0x1CC, window);
		if (window == 0)
			return;
		uint message = host.GetMessageText(messageId);
		uint text = host.LookupText(0x38);
		if (first)
		{
			host.LayoutPromptWindow(memory.ReadUInt32(instance + 0x1CC), message, text, 0x43B80000);
			host.ShowPromptChild(memory.ReadUInt32(instance + 0x1CC), 1);
			host.FinishPromptWindow(memory.ReadUInt32(instance + 0x1CC));
			host.FocusTalkPlayer(instance, (ushort)memory.ReadUInt32(LocalPlayerGlobal));
			host.OpenTalk();
			host.ShowTalkPrompt(memory.ReadUInt32(LocalPlayerGlobal));
		}
		else
			host.LayoutSecondPromptWindow(memory.ReadUInt32(instance + 0x1CC), message, text, 0x43B80000);
	}

	private static void RefreshListing(uint instance, INativeMemory memory, IPlayerRangeFieldUpdateHost host)
	{
		if (memory.ReadUInt32(instance + 0x1C8) == 0)
		{
			uint created = host.CreateListingWindow(host.LookupText(0x36), [0x43650000, 0x42D00000]);
			memory.WriteUInt32(instance + 0x1C8, created);
			if (created != 0)
			{
				memory.WriteUInt16(created + 0x84, (ushort)(memory.ReadUInt16(created + 0x84) | 0x40));
				uint listing = memory.ReadUInt32(instance + 0x1C8);
				memory.WriteUInt16(listing + 0x84, (ushort)(memory.ReadUInt16(listing + 0x84) | 0x80));
				if (unchecked((int)memory.ReadUInt32(instance + 0x1B8)) > 0)
				{
					uint entry = 0;
					do
					{
						host.AddListingEntry(memory.ReadUInt32(instance + 0x1C8), instance + 0xE8 + entry * 0x30, entry);
						entry++;
					}
					while (unchecked((int)entry) < unchecked((int)memory.ReadUInt32(instance + 0x1B8)));
				}
			}

			host.OpenTalk();
		}

		if (memory.ReadUInt32(instance + 0x1C8) != 0 && unchecked((int)memory.ReadUInt32(instance + 0x1B8)) > 0)
		{
			uint slot = 0;
			do
			{
				uint window = memory.ReadUInt32(instance + 0x1C8);
				uint inside = memory.ReadUInt32(instance + slot * 4 + 0x1A8);
				host.SetListingEntryEnabled(window, inside != 0 ? 1u : 0u, slot);
				uint color = 0xFFF0F0F0;
				if (ReadShort(memory, instance + 0xE2) == 1)
				{
					uint player = host.GetPlayer(slot);
					if (player != 0 && (memory.ReadUInt32(player + 0x33C) & 1) != 0)
						color = 0xFFFFFF00;
				}

				host.SetListingEntryColor(memory.ReadUInt32(instance + 0x1C8), color, slot);
				slot++;
			}
			while (unchecked((int)slot) < unchecked((int)memory.ReadUInt32(instance + 0x1B8)));
		}
	}
}
