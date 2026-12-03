using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the field trigger marker object (vtable <c>0x00B35440</c>) and its helpers.</summary>
public interface IFieldTriggerMarkerHost
{
	/// <summary>0x007A61A4 (cdecl, no arguments): the current scene mode.</summary>
	/// <returns>The mode value.</returns>
	uint GetSceneMode();

	/// <summary>0x004DB8E0 (cdecl, no arguments): the host condition the marker waits on; zero when it does not hold.</summary>
	/// <returns>The condition result.</returns>
	uint GetHostCondition();

	/// <summary>0x00718078 (cdecl, one argument): prepares a player slot before its character is fetched.</summary>
	/// <param name="slot">The slot.</param>
	void PrepareSlot(uint slot);

	/// <summary>0x0068D5A8 (cdecl, one argument): the player character of a slot, or zero.</summary>
	/// <param name="slot">The slot.</param>
	/// <returns>The character's address.</returns>
	uint GetPlayerCharacter(uint slot);

	/// <summary>0x00694C24 (thiscall, one argument, ret 4): resets one numbered channel of a player character.</summary>
	/// <param name="player">The character's address.</param>
	/// <param name="channel">The channel number.</param>
	void ResetPlayerChannel(uint player, uint channel);

	/// <summary>0x0073D160 (thiscall): releases an effect object.</summary>
	/// <param name="effect">The effect's address.</param>
	void ReleaseEffect(uint effect);

	/// <summary>0x007127B0 (thiscall): releases a widget.</summary>
	/// <param name="widget">The widget's address.</param>
	void ReleaseWidget(uint widget);

	/// <summary>0x0066B4D8 (thiscall, one argument, ret 4): releases the marker's hold on a player slot.</summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="slot">The slot.</param>
	void ReleaseSlotHold(uint instance, uint slot);

	/// <summary>0x00717D48 (cdecl, no arguments): resets the overlay state.</summary>
	void ResetOverlay();

	/// <summary>0x00717ED8 (cdecl, one argument): restores an overlay layer.</summary>
	/// <param name="layer">The layer value.</param>
	void RestoreOverlayLayer(uint layer);

	/// <summary>0x00716BA0 (cdecl, one argument): whether an overlay layer is active.</summary>
	/// <param name="layer">The layer value.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsOverlayLayerActive(uint layer);

	/// <summary>0x00791748 (cdecl, one argument): sets the overlay's visible flag.</summary>
	/// <param name="visible">The flag.</param>
	void SetOverlayVisible(uint visible);

	/// <summary>0x00694C6C (cdecl, no arguments): the index of the selected table row.</summary>
	/// <returns>The row index.</returns>
	uint GetSelectedRowIndex();

	/// <summary>0x0064CBB4 (thiscall, one argument, ret 4): the player-in-range test of the marker for a radius word.</summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="radius">The radius dword.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsPlayerInRange(uint instance, uint radius);

	/// <summary>0x0064CC10 (thiscall, one argument, ret 4): registers the marker with the slot held in the global at 0x00A9C4F4.</summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="slot">The slot dword.</param>
	void RegisterMarker(uint instance, uint slot);

	/// <summary>0x00814298 (cdecl, four arguments): plays a positional sound.</summary>
	/// <param name="soundId">The sound number.</param>
	/// <param name="position">The address of the position.</param>
	/// <param name="offset">The offset argument.</param>
	/// <param name="flags">The flags argument.</param>
	void PlayPositionalSound(uint soundId, uint position, uint offset, uint flags);

	/// <summary>0x0052CF54 (cdecl, no arguments): whether the client is connected to a game; zero when not.</summary>
	/// <returns>The result in <c>eax</c>.</returns>
	uint IsGameConnected();

	/// <summary>0x008003E0 (thiscall, record in <c>ecx</c>): sends the six initialized bytes of a local packet record (the original passes eight, the last two uninitialized stack bytes).</summary>
	/// <param name="record">The six bytes: command 0x6A, size 2, the slot word, and the word 2.</param>
	void SendTriggerPacket(ReadOnlySpan<byte> record);

	/// <summary>0x0073CD8C (cdecl, two arguments): creates an effect object for a marker and slot; zero on failure.</summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="slot">The slot dword.</param>
	/// <returns>The effect's address.</returns>
	uint CreateEffect(uint instance, uint slot);

	/// <summary>0x0079317C (cdecl, one argument): the string for an id.</summary>
	/// <param name="id">The id.</param>
	/// <returns>The string's address.</returns>
	uint GetString(uint id);

	/// <summary>0x0073EC50 (cdecl, one argument): the resource for an id.</summary>
	/// <param name="id">The id.</param>
	/// <returns>The resource's address.</returns>
	uint GetResource(uint id);

	/// <summary>0x0073CE70 (thiscall on the effect, three arguments, ret 12): sets the effect's text, resource and range.</summary>
	/// <param name="effect">The effect's address.</param>
	/// <param name="text">The string.</param>
	/// <param name="resource">The resource.</param>
	/// <param name="range">The range float word.</param>
	void SetEffectText(uint effect, uint text, uint resource, uint range);

	/// <summary>0x0073D148 (thiscall on the effect, one argument, ret 4): sets an effect mode.</summary>
	/// <param name="effect">The effect's address.</param>
	/// <param name="mode">The mode.</param>
	void SetEffectMode(uint effect, uint mode);

	/// <summary>0x0073D170 (thiscall on the effect): starts the effect.</summary>
	/// <param name="effect">The effect's address.</param>
	void StartEffect(uint effect);

	/// <summary>0x0073D0B0 (thiscall on the effect, three arguments, ret 12): sets the effect's alternate text, resource and range.</summary>
	/// <param name="effect">The effect's address.</param>
	/// <param name="text">The string.</param>
	/// <param name="resource">The resource.</param>
	/// <param name="range">The range float word.</param>
	void SetEffectAlternateText(uint effect, uint text, uint resource, uint range);

	/// <summary>0x00717D68 (cdecl, no arguments): rebuilds the overlay.</summary>
	void RebuildOverlay();

	/// <summary>0x00717F08 (cdecl, one argument): activates an overlay layer.</summary>
	/// <param name="layer">The layer value.</param>
	void ActivateOverlayLayer(uint layer);

	/// <summary>0x00714AB0 (cdecl, two arguments): creates a widget from a resource and a two-dword size record; zero on failure.</summary>
	/// <param name="resource">The resource.</param>
	/// <param name="size">The two size float words of the local record.</param>
	/// <returns>The widget's address.</returns>
	uint CreateWidget(uint resource, ReadOnlySpan<uint> size);

	/// <summary>0x00714D34 (thiscall on the widget, two arguments, ret 8): adds an entry record to a widget.</summary>
	/// <param name="widget">The widget's address.</param>
	/// <param name="record">The address of the entry record.</param>
	/// <param name="index">The entry index.</param>
	void AddWidgetEntry(uint widget, uint record, uint index);

	/// <summary>0x00714D7C (thiscall on the widget, two arguments, ret 8): enables or disables an entry.</summary>
	/// <param name="widget">The widget's address.</param>
	/// <param name="enabled">The flag.</param>
	/// <param name="index">The entry index.</param>
	void SetWidgetEntryEnabled(uint widget, uint enabled, uint index);

	/// <summary>0x00714DF8 (thiscall on the widget, two arguments, ret 8): colors an entry.</summary>
	/// <param name="widget">The widget's address.</param>
	/// <param name="color">The color word.</param>
	/// <param name="index">The entry index.</param>
	void SetWidgetEntryColor(uint widget, uint color, uint index);

	/// <summary>0x0078EA50 (cdecl, two arguments): the distance measure of two positions, returned in <c>st0</c>.</summary>
	/// <param name="first">The address of the first position.</param>
	/// <param name="second">The address of the second position.</param>
	/// <returns>The value the original leaves in <c>st0</c>.</returns>
	double GetPositionDistance(uint first, uint second);

	/// <summary>The virtual call through the vtable slot at +0x24 (thiscall, two arguments, ret 8): whether the marker may draw for a range and height.</summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="function">The function address read from the vtable.</param>
	/// <param name="range">The first argument float word.</param>
	/// <param name="height">The second argument float word.</param>
	/// <returns>The result in <c>eax</c>.</returns>
	uint CallDrawGate(uint instance, uint function, uint range, uint height);

	/// <summary>0x0082D7B0 (cdecl, no arguments): pushes the matrix.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80 (cdecl, no arguments): pops the matrix.</summary>
	void PopMatrix();

	/// <summary>0x0082D838 (thiscall, vector in <c>ecx</c>): translates the matrix by the vector at an address.</summary>
	/// <param name="vector">The address of the three floats.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC (matrix in <c>ecx</c>, angle in <c>edx</c>): rotates a matrix about Y.</summary>
	/// <param name="matrix">The matrix address (zero for the stack head).</param>
	/// <param name="angle">The angle.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8 (thiscall): makes a texture list current.</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x00835068 (cdecl, no arguments): begins the marker draw state.</summary>
	void BeginMarkerDraw();

	/// <summary>0x00835090 (thiscall): selects the marker's base model.</summary>
	/// <param name="model">The model.</param>
	void SelectMarkerModel(uint model);

	/// <summary>0x0082DBAC (cdecl, no arguments): begins a model draw.</summary>
	void BeginModelDraw();

	/// <summary>0x00835574 (model in <c>ecx</c>, second model in <c>edx</c>, one argument, ret 4): draws the marker's overlay model.</summary>
	/// <param name="model">The model in <c>ecx</c>.</param>
	/// <param name="secondModel">The value in <c>edx</c>.</param>
	/// <param name="argument">The pushed argument.</param>
	void DrawMarkerModel(uint model, uint secondModel, uint argument);

	/// <summary>0x0082DAB0 (cdecl, no arguments): ends a model draw.</summary>
	void EndModelDraw();

	/// <summary>0x00835078 (cdecl, no arguments): ends the marker draw state.</summary>
	void EndMarkerDraw();
}

/// <summary>The field trigger marker object (vtable <c>0x00B35440</c>): a pickup-style marker with a proximity timer, an effect object and a list widget.</summary>
public static class FieldTriggerMarkerObject
{
	/// <summary>The vtable address.</summary>
	public const uint Vtable = 0x00B35440;

	/// <summary>The dword global (<c>0x00A9C4F4</c>) holding the local slot.</summary>
	public const uint LocalSlotGlobal = 0x00A9C4F4;

	/// <summary>The dword global (<c>0x009C9558</c>) that enables the proximity timer.</summary>
	public const uint TimerEnableGlobal = 0x009C9558;

	/// <summary>The dword global (<c>0x00AAFCA0</c>) the player tag at +0x3F0 is compared with.</summary>
	public const uint PlayerTagGlobal = 0x00AAFCA0;

	/// <summary>The dword global (<c>0x00AAB1F4</c>) <see cref="ReadGlobalInMode11"/> returns.</summary>
	public const uint ModeGlobal = 0x00AAB1F4;

	/// <summary>The dword global (<c>0x00A8FD00</c>) copied to +0xD8 when the marker starts.</summary>
	public const uint StartValueGlobal = 0x00A8FD00;

	/// <summary>The dword global (<c>0x00A8FD08</c>) copied to +0xD4 when the marker starts.</summary>
	public const uint StartModelGlobal = 0x00A8FD08;

	/// <summary>The texture list global (<c>0x00A8FCFC</c>) bound before the marker draws.</summary>
	public const uint DrawTexturesGlobal = 0x00A8FCFC;

	/// <summary>The marker model global (<c>0x00A8FD10</c>).</summary>
	public const uint DrawModelGlobal = 0x00A8FD10;

	/// <summary>The overlay texture list global (<c>0x00A8FCF8</c>).</summary>
	public const uint OverlayTexturesGlobal = 0x00A8FCF8;

	/// <summary>The pointer global (<c>0x00A48A54</c>) whose target, plus <see cref="ReferencePositionOffset"/>, is the position the mode-14 draw measures against.</summary>
	public const uint ReferenceGlobal = 0x00A48A54;

	/// <summary>The offset of the reference position inside the record the global points to.</summary>
	public const uint ReferencePositionOffset = 0x178;

	/// <summary>The float table (<c>0x00AAE780</c>, 80 bytes a row) <see cref="IsInactive"/> reads.</summary>
	public const uint RowTable = 0x00AAE780;

	/// <summary>The float constant (<c>0x00939BB8</c>) the row value is compared with.</summary>
	public const uint RowLimitConstant = 0x00939BB8;

	/// <summary>The float constant (<c>0x00939C00</c>) the mode-14 distance is compared with.</summary>
	public const uint DistanceLimitConstant = 0x00939C00;

	private const uint PositionOffset = 0x38;
	private const uint AngleOffset = 0x60;
	private const uint SlotWordOffset = 0x1C;
	private const uint RadiusOffset = 0xAC;
	private const uint ReleasedPointerOffset = 0xB0;
	private const uint DrawModeOffset = 0xC0;
	private const uint DrawArgumentOffset = 0xC8;
	private const uint DrawModelOffset = 0xD4;
	private const uint DrawSecondModelOffset = 0xD8;
	private const uint ListModeOffset = 0xE2;
	private const uint StateOffset = 0xE4;
	private const uint EntryRecordsOffset = 0xE8;
	private const uint EntryRecordSize = 0x30;
	private const uint EntryFlagsOffset = 0x1A8;
	private const uint EntryCountOffset = 0x1B8;
	private const uint TimerOffset = 0x1C4;
	private const uint WidgetOffset = 0x1C8;
	private const uint EffectOffset = 0x1CC;
	private const uint RegisteredOffset = 0x1D4;
	private const uint WidgetFlagsOffset = 0x84;
	private const uint PlayerFlagsOffset = 0x33C;
	private const uint PlayerTagOffset = 0x3F0;
	private const uint DrawModeFourteen = 0xE;

	/// <summary>
	/// The <c>0x0066B5E4</c> function: the dword global at <see cref="ModeGlobal"/> when the scene mode is 11, zero otherwise.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	[Original(0x0066B5E4)]
	public static uint ReadGlobalInMode11(INativeMemory memory, IFieldTriggerMarkerHost host) =>
		host.GetSceneMode() != 0xB ? 0u : memory.ReadUInt32(ModeGlobal);

	/// <summary>
	/// The <c>0x0066B5F8</c> function: the marker's per-frame update. State 0 arms the proximity timer (300), plays a sound, takes the draw models from the globals
	/// and enters state 1. State 1 builds the effect and the entry widget while the player is in range, refreshes the widget entries and the overlay, and otherwise counts the timer down
	/// while connected; when it runs out, or no player in the four slots is out of range, it sends the trigger packet and enters state 2. State -1 releases everything.
	/// </summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066B5F8)]
	public static void Update(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		short state = unchecked((short)memory.ReadUInt16(instance + StateOffset));
		if (state == 0)
		{
			memory.WriteUInt32(instance + TimerOffset, 0x12C);
			host.PlayPositionalSound(6, instance + PositionOffset, 0, 0);
			uint model = memory.ReadUInt32(StartModelGlobal);
			uint value = memory.ReadUInt32(StartValueGlobal);
			memory.WriteUInt16(instance + StateOffset, 1);
			memory.WriteUInt32(instance + DrawModelOffset, model);
			memory.WriteUInt32(instance + DrawSecondModelOffset, value);
			return;
		}

		if (state == 1)
		{
			UpdateActive(instance, memory, host);
			return;
		}

		if (state == -1)
			ReleaseResources(instance, memory, host);
	}

	private static void UpdateActive(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		if (host.IsPlayerInRange(instance, memory.ReadUInt32(instance + RadiusOffset)) != 0)
		{
			short listMode = unchecked((short)memory.ReadUInt16(instance + ListModeOffset));
			if (listMode == 0)
			{
				if (!IsHostConditionMet(host) && memory.ReadUInt32(instance + EffectOffset) == 0)
					CreateEffect(instance, 0x54, listMode, memory, host);
			}
			else if (listMode == 1 && memory.ReadUInt32(instance + EffectOffset) == 0)
			{
				CreateEffect(instance, 0x55, listMode, memory, host);
			}

			RefreshWidget(instance, memory, host);
			host.SetOverlayVisible(0);
			if (memory.ReadUInt32(instance + RegisteredOffset) == 0)
			{
				host.RegisterMarker(instance, memory.ReadUInt32(LocalSlotGlobal));
				memory.WriteUInt32(instance + RegisteredOffset, 1);
			}
		}

		if (memory.ReadUInt32(TimerEnableGlobal) == 0)
			return;

		memory.WriteUInt32(instance + TimerOffset, unchecked(memory.ReadUInt32(instance + TimerOffset) + 0xFFFFFFFFu));
		if (host.IsGameConnected() == 0)
			return;

		if (unchecked((int)memory.ReadUInt32(instance + TimerOffset)) <= 0 || AllPlayersInRange(instance, memory, host))
		{
			ushort slot = memory.ReadUInt16(instance + SlotWordOffset);
			host.SendTriggerPacket([0x6A, 0x02, (byte)slot, (byte)(slot >> 8), 0x02, 0x00]);
			memory.WriteUInt16(instance + StateOffset, 2);
		}
	}

	private static bool AllPlayersInRange(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		bool all = true;
		for (uint slot = 0; slot < 4; slot++)
		{
			uint player = host.GetPlayerCharacter(slot);
			if (player == 0)
				continue;
			if (memory.ReadUInt32(player + PlayerTagOffset) != memory.ReadUInt32(PlayerTagGlobal))
			{
				all = false;
				continue;
			}

			double distance = host.GetPositionDistance(player + PositionOffset, instance + PositionOffset);
			float radius = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + RadiusOffset));
			if (!((double)radius * radius >= distance))
				all = false;
		}

		return all;
	}

	private static void CreateEffect(uint instance, uint textId, short listMode, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		uint effect = host.CreateEffect(instance, memory.ReadUInt32(LocalSlotGlobal));
		memory.WriteUInt32(instance + EffectOffset, effect);
		if (effect == 0)
			return;

		uint text = host.GetString(textId);
		uint resource = host.GetResource(0x38);
		if (listMode == 0)
		{
			host.SetEffectText(memory.ReadUInt32(instance + EffectOffset), text, resource, 0x43B80000);
			host.SetEffectMode(memory.ReadUInt32(instance + EffectOffset), 1);
			host.StartEffect(memory.ReadUInt32(instance + EffectOffset));
			ResetAllChannels(unchecked((ushort)memory.ReadUInt32(LocalSlotGlobal)), host);
			host.RebuildOverlay();
			host.ActivateOverlayLayer(memory.ReadUInt32(LocalSlotGlobal));
		}
		else
		{
			host.SetEffectAlternateText(memory.ReadUInt32(instance + EffectOffset), text, resource, 0x43B80000);
		}
	}

	private static void RefreshWidget(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		if (memory.ReadUInt32(instance + WidgetOffset) == 0)
		{
			uint widget = host.CreateWidget(host.GetResource(0x36), [0x43650000, 0x42D00000]);
			memory.WriteUInt32(instance + WidgetOffset, widget);
			if (widget != 0)
			{
				memory.WriteUInt16(widget + WidgetFlagsOffset, unchecked((ushort)(memory.ReadUInt16(widget + WidgetFlagsOffset) | 0x40)));
				uint current = memory.ReadUInt32(instance + WidgetOffset);
				memory.WriteUInt16(current + WidgetFlagsOffset, unchecked((ushort)(memory.ReadUInt16(current + WidgetFlagsOffset) | 0x80)));
				int count = unchecked((int)memory.ReadUInt32(instance + EntryCountOffset));
				if (count > 0)
				{
					uint index = 0;
					do
					{
						host.AddWidgetEntry(memory.ReadUInt32(instance + WidgetOffset), instance + EntryRecordsOffset + EntryRecordSize * index, index);
						index++;
					}
					while (unchecked((int)index) < unchecked((int)memory.ReadUInt32(instance + EntryCountOffset)));
				}
			}

			host.RebuildOverlay();
		}

		if (memory.ReadUInt32(instance + WidgetOffset) != 0 && unchecked((int)memory.ReadUInt32(instance + EntryCountOffset)) > 0)
		{
			uint index = 0;
			do
			{
				bool present = memory.ReadUInt32(instance + EntryFlagsOffset + 4 * index) != 0;
				host.SetWidgetEntryEnabled(memory.ReadUInt32(instance + WidgetOffset), present ? 1u : 0u, index);
				uint color = 0xFFF0F0F0;
				if (unchecked((short)memory.ReadUInt16(instance + ListModeOffset)) == 1)
				{
					uint player = host.GetPlayerCharacter(index);
					if (player != 0 && (memory.ReadUInt32(player + PlayerFlagsOffset) & 1) != 0)
						color = 0xFFFFFF00;
				}

				host.SetWidgetEntryColor(memory.ReadUInt32(instance + WidgetOffset), color, index);
				index++;
			}
			while (unchecked((int)index) < unchecked((int)memory.ReadUInt32(instance + EntryCountOffset)));
		}
	}

	/// <summary>
	/// The <c>0x0066C254</c> function: whether the host condition holds, as 1 or 0.
	/// </summary>
	/// <param name="host">The callees.</param>
	/// <returns>True when the condition result is not zero.</returns>
	[Original(0x0066C254)]
	public static bool IsHostConditionMet(IFieldTriggerMarkerHost host) => host.GetHostCondition() != 0;

	/// <summary>
	/// The <c>0x0066C268</c> function: prepares a slot and, when it has a character, resets its channels 0 to 3.
	/// </summary>
	/// <param name="slot">The slot word.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C268)]
	public static void ResetAllChannels(ushort slot, IFieldTriggerMarkerHost host)
	{
		host.PrepareSlot(slot);
		uint player = host.GetPlayerCharacter(slot);
		if (player == 0)
			return;

		for (uint channel = 0; channel < 4; channel++)
			host.ResetPlayerChannel(player, channel);
	}

	/// <summary>
	/// The <c>0x0066C2AC</c> function: releases and clears the effect at +0x1CC, the pointer at +0xB0 and the widget at +0x1C8, releases the slot hold, resets and restores the overlay
	/// and sets its visible flag to whether the layer is not active.
	/// </summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C2AC)]
	public static void ReleaseResources(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		uint effect = memory.ReadUInt32(instance + EffectOffset);
		if (effect != 0)
		{
			host.ReleaseEffect(effect);
			memory.WriteUInt32(instance + EffectOffset, 0);
		}

		uint held = memory.ReadUInt32(instance + ReleasedPointerOffset);
		if (held != 0)
		{
			host.ReleaseWidget(held);
			memory.WriteUInt32(instance + ReleasedPointerOffset, 0);
		}

		uint widget = memory.ReadUInt32(instance + WidgetOffset);
		if (widget != 0)
		{
			host.ReleaseWidget(widget);
			memory.WriteUInt32(instance + WidgetOffset, 0);
		}

		host.ReleaseSlotHold(instance, memory.ReadUInt16(LocalSlotGlobal));
		host.ResetOverlay();
		host.RestoreOverlayLayer(memory.ReadUInt32(LocalSlotGlobal));
		host.SetOverlayVisible(host.IsOverlayLayerActive(memory.ReadUInt32(LocalSlotGlobal)) != 0 ? 0u : 1u);
	}

	/// <summary>
	/// The <c>0x0066C340</c> function: 0 when the host condition does not hold; 1 when the float in the row table for the selected row exceeds the limit constant; otherwise 1 when the player-in-range test fails.
	/// </summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The value in <c>eax</c>.</returns>
	[Original(0x0066C340)]
	public static uint IsInactive(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		if (!IsHostConditionMet(host))
			return 0;

		uint row = host.GetSelectedRowIndex();
		uint address = unchecked(row * 10 * 8 + RowTable);
		float value = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));
		float limit = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(RowLimitConstant));
		if ((double)value > limit)
			return 1;

		return host.IsPlayerInRange(instance, memory.ReadUInt32(instance + RadiusOffset)) == 0 ? 1u : 0u;
	}

	/// <summary>
	/// The <c>0x0066C38C</c> function (vtable slot 2): draws the marker when the draw gate at vtable slot +0x24 accepts it (draw mode 14 instead requires the distance to the reference position not to exceed the limit), under the
	/// position and Y rotation, with the base model and, when set, the overlay model.
	/// </summary>
	/// <param name="instance">The marker's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066C38C)]
	public static void Draw(uint instance, INativeMemory memory, IFieldTriggerMarkerHost host)
	{
		if (memory.ReadUInt32(instance + DrawModeOffset) == DrawModeFourteen)
		{
			double distance = host.GetPositionDistance(memory.ReadUInt32(ReferenceGlobal) + ReferencePositionOffset, instance + PositionOffset);
			float limit = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(DistanceLimitConstant));
			if (distance > limit)
				return;
		}
		else
		{
			uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24);
			if (host.CallDrawGate(instance, function, 0x43C80000, 0x42200000) == 0)
				return;
		}

		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + AngleOffset));
		host.BindTextures(memory.ReadUInt32(DrawTexturesGlobal));
		host.BeginMarkerDraw();
		host.SelectMarkerModel(memory.ReadUInt32(DrawModelGlobal));
		uint model = memory.ReadUInt32(instance + DrawModelOffset);
		if (model != 0)
		{
			host.BeginModelDraw();
			host.BindTextures(memory.ReadUInt32(OverlayTexturesGlobal));
			host.DrawMarkerModel(model, memory.ReadUInt32(instance + DrawSecondModelOffset), memory.ReadUInt32(instance + DrawArgumentOffset));
			host.EndModelDraw();
		}

		host.EndMarkerDraw();
		host.PopMatrix();
	}
}
