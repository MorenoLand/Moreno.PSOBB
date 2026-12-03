using System;
using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the party gate window object's step (0x0064C304).</summary>
public interface IPartyGateWindowHost
{
	/// <summary>0x0068D5A8: the player object in slot <paramref name="slot"/>, or zero (cdecl).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x0052CF54: the party gate check (cdecl); zero keeps the object waiting.</summary>
	uint CheckPartyGate();

	/// <summary>0x007A61A4: reads the scene mode global (cdecl).</summary>
	uint GetSceneMode();

	/// <summary>0x0078EA50: the squared distance between two position records, returned in <c>st(0)</c> (cdecl, two arguments).</summary>
	float DistanceSquared(uint first, uint second);

	/// <summary>0x008003E0: sends a message record (thiscall, record in <c>ecx</c>).</summary>
	void SendMessage(ReadOnlySpan<byte> record);

	/// <summary>0x0064BEF4: runs the object's handler for the local player slot (thiscall, one argument, ret 4).</summary>
	void RunSlotHandler(uint instance, uint slot);

	/// <summary>0x0064CC10: runs the object's confirmation for the local player slot (thiscall, one argument, ret 4).</summary>
	void RunSlotConfirmation(uint instance, uint slot);

	/// <summary>0x0064CB44: releases the object's windows (thiscall).</summary>
	void ReleaseWindows(uint instance);

	/// <summary>0x0064CBB4: the in-range check against the radius dword at +0xAC (thiscall, one argument, ret 4).</summary>
	uint IsInRange(uint instance, uint radius);

	/// <summary>0x007127B0: releases a window (thiscall).</summary>
	void ReleaseWindow(uint window);

	/// <summary>0x0073CD8C: creates the inner window for an owner and slot (cdecl, two arguments); zero on failure.</summary>
	uint CreateInnerWindow(uint owner, uint slot);

	/// <summary>0x0079317C: entry <paramref name="index"/> of the text table (cdecl).</summary>
	uint GetTextEntry(uint index);

	/// <summary>0x0073EC50: looks up a text by id (cdecl).</summary>
	uint LookupText(uint id);

	/// <summary>0x0073CE70: sets the inner window's entry, text and width (thiscall, three arguments, ret 12).</summary>
	void SetInnerWindowTexts(uint window, uint entry, uint text, float width);

	/// <summary>0x0073D0B0: sets the inner window's entry, text and width the second way (thiscall, three arguments, ret 12).</summary>
	void SetInnerWindowTextsAlternate(uint window, uint entry, uint text, float width);

	/// <summary>0x0073D148: sets a mode word on the inner window (thiscall, one argument, ret 4).</summary>
	void SetInnerWindowMode(uint window, int mode);

	/// <summary>0x0073D170: raises flag 0x10 on the inner window (thiscall).</summary>
	void RaiseInnerWindowFlag(uint window);

	/// <summary>0x00718078: runs the UI layer routine for a layer slot (cdecl, one argument).</summary>
	void BeginLayer(uint layer);

	/// <summary>0x00717D68: raises flag 8 on the top UI layer (cdecl).</summary>
	void MarkTopLayerChanged();

	/// <summary>0x00717F08: runs the second UI layer routine for a layer slot (cdecl, one argument).</summary>
	void EndLayer(uint layer);

	/// <summary>0x00714AB0: creates the outer window from a text and a two-float position record (cdecl, two arguments); zero on failure.</summary>
	uint CreateOuterWindow(uint text, ReadOnlySpan<uint> position);

	/// <summary>0x00714D34: hands a name buffer and its slot index to a window (thiscall, two arguments, ret 8).</summary>
	void SetWindowName(uint window, uint buffer, int slot);

	/// <summary>0x00714D7C: enables or disables the entry of a slot (thiscall, flag then slot, ret 8).</summary>
	void SetEntryEnabled(uint window, uint enabled, int slot);

	/// <summary>0x00714DF8: sets the colour of the entry of a slot (thiscall, colour then slot, ret 8).</summary>
	void SetEntryColor(uint window, uint color, int slot);

	/// <summary>0x0073D114: reports whether the inner window's flag 0x04 is set (thiscall).</summary>
	uint HasInnerWindowFlag04(uint window);

	/// <summary>0x0073CE50: reports whether the inner window's flag 0x02 is set (thiscall).</summary>
	uint HasInnerWindowFlag02(uint window);

	/// <summary>0x0073D134: the inner window's result, or -1 without one (thiscall).</summary>
	uint GetInnerWindowResult(uint window);

	/// <summary>0x00791748: selects the interface layer set by a byte argument (cdecl, one argument).</summary>
	void SelectInterfaceLayer(uint layer);
}

/// <summary>The party gate window object: waits for the party to gather in range, shows its windows and answers.</summary>
public static class PartyGateWindowObject
{
	/// <summary>The global holding the local player slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The global that enables the party gather check.</summary>
	public const uint GatherEnabledGlobal = 0x009C9558;

	/// <summary>The global holding the area every gathered player must be in.</summary>
	public const uint AreaGlobal = 0x00AAFCA0;

	/// <summary>The global holding the table that state 0 copies two values from.</summary>
	public const uint TableGlobal = 0x00A8F434;

	private const uint GatherSceneMode = 0x0B;

	/// <summary>
	/// The step: dispatches on the state word at +0xE4 (0 start, 1 build windows, 2 answer, 3 slot handler, 4 gather check, -1 release).
	/// </summary>
	/// <param name="instance">The object's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064C304)]
	public static void Step(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (memory.ReadUInt32(unchecked(instance + 0x1C0)) == 1)
		{
			memory.WriteUInt16(unchecked(instance + 0xE0), 3);
			return;
		}

		switch (unchecked((short)memory.ReadUInt16(unchecked(instance + 0xE4))))
		{
			case 0:
				Start(instance, memory);
				break;
			case 1:
				BuildWindows(instance, memory, host);
				break;
			case 2:
				Answer(instance, memory, host);
				break;
			case 3:
				host.RunSlotHandler(instance, memory.ReadUInt32(LocalSlotGlobal));
				memory.WriteUInt16(unchecked(instance + 0xE4), 4);
				break;
			case 4:
				Gather(instance, memory, host);
				break;
			case -1:
				host.ReleaseWindows(instance);
				break;
		}
	}

	private static void Start(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(unchecked(instance + 0x1D4), 0);
		memory.WriteUInt32(unchecked(instance + 0x1D8), 0);
		memory.WriteUInt16(unchecked(instance + 0xE4), 1);
		uint table = memory.ReadUInt32(TableGlobal);
		memory.WriteUInt32(unchecked(instance + 0xD4), memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(table + 0x42C)) + 8)));
		memory.WriteUInt32(unchecked(instance + 0xD8), memory.ReadUInt32(unchecked(memory.ReadUInt32(unchecked(table + 0x430)) + 0x2C)));
	}

	private static void Gather(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		if (host.IsInRange(instance, memory.ReadUInt32(unchecked(instance + 0xAC))) == 0)
		{
			memory.WriteUInt16(unchecked(instance + 0xE4), 1);
			return;
		}

		if (GatherReady(instance, memory, host))
		{
			SendRecord(instance, memory, host, 2);
			memory.WriteUInt16(unchecked(instance + 0xE4), 5);
		}
	}

	/// <summary>The gather switch, scene gate and party gate, then the four-slot range check; the loop polls every slot even after one fails.</summary>
	private static bool GatherReady(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		if (memory.ReadUInt32(GatherEnabledGlobal) == 0 || host.GetSceneMode() != GatherSceneMode || host.CheckPartyGate() == 0)
		{
			return false;
		}

		bool ready = true;
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayer(slot);
			if (player == 0)
			{
				continue;
			}

			if (memory.ReadUInt32(unchecked(player + 0x3F0)) != memory.ReadUInt32(AreaGlobal))
			{
				ready = false;
				continue;
			}

			double distance = host.DistanceSquared(unchecked(player + 0x38), unchecked(instance + 0x38));
			double radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(unchecked(instance + 0xAC)));
			if (!(radius * radius >= distance))
			{
				ready = false;
			}
		}

		return ready;
	}

	private static void SendRecord(uint instance, INativeMemory memory, IPartyGateWindowHost host, ushort value)
	{
		Span<byte> record = stackalloc byte[6];
		record[0] = 0x6A;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record[2..], memory.ReadUInt16(unchecked(instance + 0x1C)));
		BinaryPrimitives.WriteUInt16LittleEndian(record[4..], value);
		host.SendMessage(record);
	}

	private static void BuildWindows(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		if (host.IsInRange(instance, memory.ReadUInt32(unchecked(instance + 0xAC))) == 0)
		{
			uint release = memory.ReadUInt32(unchecked(instance + 0xB0));
			if (release != 0)
			{
				host.ReleaseWindow(release);
				memory.WriteUInt32(unchecked(instance + 0xB0), 0);
			}

			uint outer = memory.ReadUInt32(unchecked(instance + 0x1C8));
			if (outer != 0)
			{
				host.ReleaseWindow(outer);
				memory.WriteUInt32(unchecked(instance + 0x1C8), 0);
			}

			return;
		}

		PrepareWindows(instance, memory, host);
		host.SelectInterfaceLayer(0);
		host.RunSlotConfirmation(instance, memory.ReadUInt32(LocalSlotGlobal));
		memory.WriteUInt16(unchecked(instance + 0xE4), 2);
	}

	private static void Answer(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		PrepareWindows(instance, memory, host);
		host.SelectInterfaceLayer(0);
		if (memory.ReadUInt32(unchecked(instance + 0x1CC)) != 0)
		{
			if (host.HasInnerWindowFlag04(memory.ReadUInt32(unchecked(instance + 0x1CC))) != 0)
			{
				memory.WriteUInt16(unchecked(instance + 0xE4), 3);
			}
			else if (host.HasInnerWindowFlag02(memory.ReadUInt32(unchecked(instance + 0x1CC))) != 0)
			{
				uint result = host.GetInnerWindowResult(memory.ReadUInt32(unchecked(instance + 0x1CC)));
				if (result == 0)
				{
					host.RunSlotConfirmation(instance, memory.ReadUInt32(LocalSlotGlobal));
					memory.WriteUInt32(unchecked(instance + 0x1D4), 1);
					SendRecord(instance, memory, host, 1);
					memory.WriteUInt16(unchecked(instance + 0xE4), 5);
				}
				else if (result == 1)
				{
					memory.WriteUInt16(unchecked(instance + 0xE4), 3);
				}
			}
		}

		if (GatherReady(instance, memory, host))
		{
			SendRecord(instance, memory, host, 2);
			memory.WriteUInt16(unchecked(instance + 0xE4), 5);
		}

		if (unchecked((short)memory.ReadUInt16(unchecked(instance + 0xE4))) != 2)
		{
			host.ReleaseWindows(instance);
		}
	}

	/// <summary>The inner window by the entry mode at +0xE2, the outer window and its names, then the per-slot entry flags and colours shared by states 1 and 2.</summary>
	private static void PrepareWindows(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		int mode = unchecked((short)memory.ReadUInt16(unchecked(instance + 0xE2)));
		if (memory.ReadUInt32(unchecked(instance + 0x1CC)) == 0)
		{
			if (mode == 0)
			{
				CreateInnerWindow(instance, memory, host, 0x54, alternate: false);
			}
			else if (mode == 1)
			{
				CreateInnerWindow(instance, memory, host, 0x55, alternate: true);
			}
		}

		if (memory.ReadUInt32(unchecked(instance + 0x1C8)) == 0)
		{
			CreateOuterWindow(instance, memory, host);
		}

		if (memory.ReadUInt32(unchecked(instance + 0x1C8)) == 0 || unchecked((int)memory.ReadUInt32(unchecked(instance + 0x1B8))) <= 0)
		{
			return;
		}

		int slot = 0;
		do
		{
			uint flag = memory.ReadUInt32(unchecked(instance + 0x1A8 + (uint)slot * 4));
			host.SetEntryEnabled(memory.ReadUInt32(unchecked(instance + 0x1C8)), flag != 0 ? 1u : 0u, slot);
			uint color = 0xFFF0F0F0;
			if (unchecked((short)memory.ReadUInt16(unchecked(instance + 0xE2))) == 1)
			{
				uint player = host.GetPlayer((uint)slot);
				if (player != 0 && (memory.ReadUInt32(unchecked(player + 0x33C)) & 1) != 0)
				{
					color = 0xFFFFFF00;
				}
			}

			host.SetEntryColor(memory.ReadUInt32(unchecked(instance + 0x1C8)), color, slot);
			slot++;
		}
		while (slot < unchecked((int)memory.ReadUInt32(unchecked(instance + 0x1B8))));
	}

	private static void CreateInnerWindow(uint instance, INativeMemory memory, IPartyGateWindowHost host, uint entryIndex, bool alternate)
	{
		memory.WriteUInt32(unchecked(instance + 0x1CC), host.CreateInnerWindow(instance, memory.ReadUInt32(LocalSlotGlobal)));
		if (memory.ReadUInt32(unchecked(instance + 0x1CC)) == 0)
		{
			return;
		}

		uint entry = host.GetTextEntry(entryIndex);
		uint text = host.LookupText(0x38);
		if (alternate)
		{
			host.SetInnerWindowTextsAlternate(memory.ReadUInt32(unchecked(instance + 0x1CC)), entry, text, 368.0f);
			return;
		}

		host.SetInnerWindowTexts(memory.ReadUInt32(unchecked(instance + 0x1CC)), entry, text, 368.0f);
		host.SetInnerWindowMode(memory.ReadUInt32(unchecked(instance + 0x1CC)), 1);
		host.RaiseInnerWindowFlag(memory.ReadUInt32(unchecked(instance + 0x1CC)));
		host.BeginLayer(memory.ReadUInt32(LocalSlotGlobal));
		host.MarkTopLayerChanged();
		host.EndLayer(memory.ReadUInt32(LocalSlotGlobal));
	}

	private static void CreateOuterWindow(uint instance, INativeMemory memory, IPartyGateWindowHost host)
	{
		ReadOnlySpan<uint> position = [BitConverter.SingleToUInt32Bits(229.0f), BitConverter.SingleToUInt32Bits(104.0f)];
		uint text = host.LookupText(0x36);
		memory.WriteUInt32(unchecked(instance + 0x1C8), host.CreateOuterWindow(text, position));
		uint outer = memory.ReadUInt32(unchecked(instance + 0x1C8));
		if (outer != 0)
		{
			memory.WriteUInt16(unchecked(outer + 0x84), (ushort)(memory.ReadUInt16(unchecked(outer + 0x84)) | 0x40));
			uint again = memory.ReadUInt32(unchecked(instance + 0x1C8));
			memory.WriteUInt16(unchecked(again + 0x84), (ushort)(memory.ReadUInt16(unchecked(again + 0x84)) | 0x80));
			if (unchecked((int)memory.ReadUInt32(unchecked(instance + 0x1B8))) > 0)
			{
				int slot = 0;
				uint buffer = unchecked(instance + 0xE8);
				do
				{
					host.SetWindowName(memory.ReadUInt32(unchecked(instance + 0x1C8)), buffer, slot);
					buffer = unchecked(buffer + 0x30);
					slot++;
				}
				while (slot < unchecked((int)memory.ReadUInt32(unchecked(instance + 0x1B8))));
			}
		}

		host.MarkTopLayerChanged();
	}
}
