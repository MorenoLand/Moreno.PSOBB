using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the player linked model entity update (vtable <c>0x00B35940</c>).</summary>
public interface IPlayerLinkedModelEntityHost : INativeObjectHost
{
	/// <summary>0x0068D5A8 (cdecl, one argument): the player record of a player id; zero when there is none.</summary>
	/// <param name="playerId">The player id (zero-extended word, or a slot number).</param>
	/// <returns>The record address.</returns>
	uint GetPlayer(uint playerId);

	/// <summary>0x00736578 (thiscall): resets a slot model.</summary>
	/// <param name="slot">The slot model (<c>ecx</c>, may be zero).</param>
	void ResetSlotModel(uint slot);

	/// <summary>0x0080C2DC (cdecl, one argument): maps a model number to its table entry.</summary>
	/// <param name="model">The model number.</param>
	/// <returns>The entry.</returns>
	uint GetModelEntry(uint model);

	/// <summary>0x0079313C (cdecl, one argument): resolves a model table entry.</summary>
	/// <param name="entry">The entry.</param>
	/// <returns>The resolved model.</returns>
	uint ResolveModelEntry(uint entry);

	/// <summary>0x00735DB8 (thiscall, four arguments, ret 0x10): assigns a resolved model to a slot model.</summary>
	/// <param name="slot">The slot model (<c>ecx</c>).</param>
	/// <param name="model">The resolved model.</param>
	/// <param name="mode">The mode word (2).</param>
	/// <param name="first">The first of the two trailing arguments (0).</param>
	/// <param name="second">The second of the two trailing arguments (-1).</param>
	void AssignSlotModel(uint slot, uint model, uint mode, uint first, uint second);

	/// <summary>0x0073608C (thiscall): the first slot model refresh.</summary>
	/// <param name="slot">The slot model.</param>
	void RefreshSlotModelFirst(uint slot);

	/// <summary>0x00736458 (thiscall): the second slot model refresh.</summary>
	/// <param name="slot">The slot model.</param>
	void RefreshSlotModelSecond(uint slot);

	/// <summary>0x0073EC50 (cdecl, one argument): the allocation size or class for a slot model.</summary>
	/// <param name="kind">The kind (0x35).</param>
	/// <returns>The value passed on to <see cref="CreateSlotModel"/>.</returns>
	uint GetSlotModelKind(uint kind);

	/// <summary>0x00735708 (cdecl, two arguments): creates a slot model; zero on failure.</summary>
	/// <param name="kind">The value from <see cref="GetSlotModelKind"/>.</param>
	/// <param name="flag">The flag (1).</param>
	/// <returns>The slot model.</returns>
	uint CreateSlotModel(uint kind, uint flag);

	/// <summary>0x008144B0 (cdecl, five arguments): sends a message record.</summary>
	/// <param name="code">The message code (0xA0).</param>
	/// <param name="source">The object.</param>
	/// <param name="position">The address of the object's position.</param>
	/// <param name="first">Zero.</param>
	/// <param name="second">Zero.</param>
	void SendEntityMessage(uint code, uint source, uint position, uint first, uint second);

	/// <summary>0x006E915C (thiscall, three arguments, ret 0xC): constructs the linked effect object.</summary>
	/// <param name="instance">The new object.</param>
	/// <param name="position">The address of the position (+0x38 of the entity).</param>
	/// <param name="playerId">The player id.</param>
	/// <param name="taskList">The task list.</param>
	void ConstructLinkedEffect(uint instance, uint position, uint playerId, uint taskList);

	/// <summary>0x006E839C (thiscall): whether the player's state block (+0x904) is active.</summary>
	/// <param name="stateBlock">The block address.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsStateBlockActive(uint stateBlock);

	/// <summary>0x0066EAD8 (thiscall, one argument, ret 4): tests the entity against a range.</summary>
	/// <param name="instance">The entity.</param>
	/// <param name="range">The range as raw float bits (10.0f).</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsEntityInRange(uint instance, uint range);

	/// <summary>0x00689410 (thiscall): a state test on the current player; the activation needs it to be zero.</summary>
	/// <param name="player">The player.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint IsPlayerBusy(uint player);

	/// <summary>0x00694780 (thiscall): the controller index of a player.</summary>
	/// <param name="player">The player.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint GetPlayerControllerIndex(uint player);

	/// <summary>0x007C1160 (thiscall, one argument, ret 4): whether a button of the mask is pressed on a controller record.</summary>
	/// <param name="pad">The controller record.</param>
	/// <param name="mask">The mask.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	uint PadButtonPressed(uint pad, uint mask);

	/// <summary>0x007A61A4 (cdecl): the current game mode.</summary>
	/// <returns>The mode.</returns>
	uint GetGameMode();

	/// <summary>0x006EA73C (cdecl, three arguments): computes a point from a position and a scale into a local vector.</summary>
	/// <param name="position">The address of the position.</param>
	/// <param name="result">The three result dwords.</param>
	/// <param name="scale">The scale as raw float bits (10.0f).</param>
	void ComputePointFromPosition(uint position, Span<uint> result, uint scale);

	/// <summary>0x0050B510 (cdecl, two arguments): handles a point with a code.</summary>
	/// <param name="point">The three dwords of the point.</param>
	/// <param name="code">The code (0xB3).</param>
	void HandlePoint(ReadOnlySpan<uint> point, uint code);

	/// <summary>0x006854A8 (thiscall, one argument, ret 4): applies a value to a player.</summary>
	/// <param name="player">The player (<c>ecx</c>).</param>
	/// <param name="value">The value (10).</param>
	void ApplyToPlayer(uint player, uint value);

	/// <summary>0x00814298 (cdecl, four arguments): reports a message code.</summary>
	/// <param name="code">The code.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	void ReportCode(uint code, uint first, uint second, uint third);

	/// <summary>0x00717F74 (cdecl): the activation side effect.</summary>
	void OnActivated();

	/// <summary>0x00717F38 (cdecl): the deactivation side effect.</summary>
	void OnDeactivated();

	/// <summary>0x0080C2A4 (cdecl, one argument): maps a model number to a second table entry.</summary>
	/// <param name="model">The model number.</param>
	/// <returns>The entry.</returns>
	uint GetSecondModelEntry(uint model);

	/// <summary>0x00815590 (thiscall on the table at 0x00AC9D4C, two arguments, ret 8): registers a model entry for a model number.</summary>
	/// <param name="table">The table (<c>ecx</c>).</param>
	/// <param name="model">The model number.</param>
	/// <param name="entry">The entry from <see cref="GetSecondModelEntry"/>.</param>
	void RegisterModelEntry(uint table, uint model, uint entry);

	/// <summary>0x007A6114 (cdecl): the notification after registering.</summary>
	void NotifyModelRegistered();

	/// <summary>0x00692398 (thiscall, one argument, ret 4): sets a player's linked value from a global.</summary>
	/// <param name="player">The player.</param>
	/// <param name="value">The value.</param>
	void SetPlayerLink(uint player, uint value);

	/// <summary>0x007BA924 (thiscall, one argument, ret 4): applies a signed word from the player record.</summary>
	/// <param name="player">The player.</param>
	/// <param name="value">The sign-extended word.</param>
	void ApplyPlayerWord(uint player, uint value);

	/// <summary>0x006E8388 (thiscall, one argument, ret 4): sets the player state block's owner.</summary>
	/// <param name="stateBlock">The block.</param>
	/// <param name="playerId">The player id.</param>
	void SetStateBlockOwner(uint stateBlock, uint playerId);

	/// <summary>0x006E90B8 (thiscall): finishes the player state block.</summary>
	/// <param name="stateBlock">The block.</param>
	void FinishStateBlock(uint stateBlock);
}

/// <summary>
/// The player linked model entity (vtable <see cref="Vtable"/>): its update keeps four slot models in step with the player's model number, drives a three-state
/// activation cycle from the pad, and tears the linked effect down when the player is gone. The original reads the player record's words at +0x906 without a null check.
/// </summary>
public static class PlayerLinkedModelEntityObject
{
	/// <summary>The vtable of the entity (its update is slot 1).</summary>
	public const uint Vtable = 0x00B35940;

	/// <summary>The id of the local player's record, a dword.</summary>
	public const uint LocalPlayerGlobal = 0x00A9C4F4;

	/// <summary>The task list for the linked effect object.</summary>
	public const uint EffectTaskListGlobal = 0x00ACA344;

	/// <summary>The value passed to the player link call.</summary>
	public const uint PlayerLinkGlobal = 0x00AC9D58;

	/// <summary>The model table the registration call runs on.</summary>
	public const uint ModelTable = 0x00AC9D4C;

	/// <summary>The pad button mask the activation tests.</summary>
	public const uint ButtonMaskGlobal = 0x00A0F674;

	/// <summary>The pad records, 0x50 bytes per controller.</summary>
	public const uint PadRecords = 0x00AAE75C;

	/// <summary>A game-mode dword the activation tests when the mode is 0xB.</summary>
	public const uint ModeFlagGlobal = 0x00AAB1F4;

	/// <summary>
	/// The <c>0x0066E3BC</c> update: refreshes or creates the four slot models for the player's model number, then either runs the activation state machine (state
	/// word at +0xB0) while the player's state block is active, or clears the entity's slots and links when it is not or the player is gone.
	/// </summary>
	/// <param name="instance">The entity's address.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066E3BC)]
	public static void Update(uint instance, INativeMemory memory, IPlayerLinkedModelEntityHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint player = host.GetPlayer(memory.ReadUInt16(instance + 0xA8));
		if (player != 0)
		{
			uint current = host.GetPlayer(memory.ReadUInt16(instance + 0xA8));
			int model = (short)memory.ReadUInt16(current + 0x906);
			for (uint index = 0; index < 4; index++)
			{
				if (memory.ReadUInt32(instance + 0x90 + index * 4) == 0 || model <= 0)
					continue;
				if (model != (int)memory.ReadUInt32(instance + 0xA0))
				{
					for (uint reset = 0; reset < 4; reset++)
						host.ResetSlotModel(memory.ReadUInt32(instance + 0x90 + reset * 4));
					memory.WriteUInt32(instance + 0xA0, (uint)model);
				}
				AssignModel(instance, index, model, memory, host);
				host.RefreshSlotModelFirst(memory.ReadUInt32(instance + 0x90 + index * 4));
				host.RefreshSlotModelSecond(memory.ReadUInt32(instance + 0x90 + index * 4));
			}
			current = host.GetPlayer(memory.ReadUInt16(instance + 0xA8));
			model = (short)memory.ReadUInt16(current + 0x906);
			for (uint index = 0; index < 4; index++)
			{
				if (memory.ReadUInt32(instance + 0x90 + index * 4) != 0 || model <= 0)
					continue;
				uint slot = host.CreateSlotModel(host.GetSlotModelKind(0x35), 1);
				memory.WriteUInt32(instance + 0x90 + index * 4, slot);
				if (slot == 0)
					continue;
				memory.WriteUInt32(instance + 0xA0, (uint)model);
				AssignModel(instance, index, model, memory, host);
				slot = memory.ReadUInt32(instance + 0x90 + index * 4);
				memory.WriteUInt16(slot + 0x84, (ushort)(memory.ReadUInt16(slot + 0x84) | 0x40));
				host.RefreshSlotModelFirst(memory.ReadUInt32(instance + 0x90 + index * 4));
				host.RefreshSlotModelSecond(memory.ReadUInt32(instance + 0x90 + index * 4));
				MarkSlot(instance, index, memory);
			}
		}
		if (player == 0)
		{
			ReleaseEffect(instance, memory);
			memory.WriteUInt32(instance + 0xB4, 1);
			MarkAllSlots(instance, memory, host);
			return;
		}
		if (memory.ReadUInt16(instance + 0xA8) == 0xFFFF)
			return;
		if (host.IsStateBlockActive(player + 0x904) == 0)
		{
			MarkAllSlots(instance, memory, host);
			memory.WriteUInt16(instance + 0xAE, 0);
			memory.WriteUInt16(instance + 0xB0, 0);
			if (memory.ReadUInt32(instance + 0xB8) != 0)
			{
				memory.WriteUInt32(instance + 0xB8, 0);
				host.OnDeactivated();
			}
			memory.WriteUInt16(instance + 0xAC, 0);
			ReleaseEffect(instance, memory);
			memory.WriteUInt32(instance + 0xB4, 1);
			return;
		}
		memory.WriteUInt16(instance + 0xAE, 1);
		uint position = instance + 0x38;
		if (memory.ReadUInt32(instance + 0xB4) != 0 && memory.ReadUInt32(instance + 0xA4) == 0)
		{
			uint effect = host.Allocate(0x44);
			if (effect != 0)
				host.ConstructLinkedEffect(effect, position, memory.ReadUInt16(instance + 0xA8), memory.ReadUInt32(EffectTaskListGlobal));
			memory.WriteUInt32(instance + 0xA4, effect);
			memory.WriteUInt32(instance + 0xB4, 0);
		}
		host.SendEntityMessage(0xA0, instance, position, 0, 0);
		int state = (short)memory.ReadUInt16(instance + 0xB0);
		if (state == 0)
		{
			if (host.IsEntityInRange(instance, 0x41200000) == 0)
				return;
			uint local = host.GetPlayer(memory.ReadUInt32(LocalPlayerGlobal));
			if (local == 0 || host.IsPlayerBusy(local) != 0)
				return;
			uint controller = host.GetPlayerControllerIndex(local);
			if (host.PadButtonPressed(PadRecords + controller * 0x50, memory.ReadUInt32(ButtonMaskGlobal)) == 0)
				return;
			if (host.GetGameMode() == 0xB && memory.ReadUInt32(ModeFlagGlobal) != 0)
				return;
			memory.WriteUInt16(instance + 0xB0, 1);
			Span<uint> point = stackalloc uint[3];
			host.ComputePointFromPosition(position, point, 0x41200000);
			host.HandlePoint(point, 0xB3);
			uint target = host.GetPlayer(memory.ReadUInt32(LocalPlayerGlobal));
			if (target != 0)
			{
				host.ApplyToPlayer(target, 10);
				host.ReportCode(0xA1, position, 0, 0);
			}
			host.OnActivated();
			memory.WriteUInt32(instance + 0xB8, 1);
		}
		else if (state == 1)
		{
			int counter = (short)memory.ReadUInt16(instance + 0xAC);
			memory.WriteUInt16(instance + 0xAC, (ushort)(counter + 1));
			if (counter > 0xA)
				memory.WriteUInt16(instance + 0xB0, 2);
		}
		else if (state == 2)
		{
			uint owner = host.GetPlayer(memory.ReadUInt16(instance + 0xA8));
			uint local = host.GetPlayer(memory.ReadUInt32(LocalPlayerGlobal));
			if (owner != 0 && local != 0)
			{
				int word = (short)memory.ReadUInt16(owner + 0x906);
				host.RegisterModelEntry(ModelTable, (uint)word, host.GetSecondModelEntry((uint)word));
				host.NotifyModelRegistered();
				for (uint index = 0; index < 4; index++)
				{
					uint other = host.GetPlayer(index);
					if (other != 0 && (short)memory.ReadUInt16(other + 0x32C) == 3)
					{
						memory.WriteUInt32(other + 0x91C, memory.ReadUInt16(instance + 0xA8));
						host.SetPlayerLink(other, memory.ReadUInt32(PlayerLinkGlobal));
						host.ApplyPlayerWord(other, (uint)(int)(short)memory.ReadUInt16(owner + 0x908));
					}
				}
				memory.WriteUInt32(local + 0x91C, memory.ReadUInt16(instance + 0xA8));
				if (host.GetPlayer(memory.ReadUInt16(instance + 0xA8)) != 0)
					host.ApplyPlayerWord(local, (uint)(int)(short)memory.ReadUInt16(owner + 0x908));
				host.SetPlayerLink(local, memory.ReadUInt32(PlayerLinkGlobal));
				uint id = memory.ReadUInt16(instance + 0xA8);
				if (id == memory.ReadUInt32(LocalPlayerGlobal))
				{
					host.SetStateBlockOwner(local + 0x904, id);
					host.FinishStateBlock(local + 0x904);
				}
			}
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
		}
	}

	private static void AssignModel(uint instance, uint index, int model, INativeMemory memory, IPlayerLinkedModelEntityHost host)
	{
		uint entry = host.GetModelEntry((uint)model);
		uint resolved = host.ResolveModelEntry(entry);
		host.AssignSlotModel(memory.ReadUInt32(instance + 0x90 + index * 4), resolved, 2, 0, 0xFFFFFFFF);
	}

	private static void MarkSlot(uint instance, uint index, INativeMemory memory)
	{
		uint slot = memory.ReadUInt32(instance + 0x90 + index * 4);
		memory.WriteUInt16(slot + 8, (ushort)(memory.ReadUInt16(slot + 8) | 4));
		memory.WriteUInt16(slot + 8, (ushort)(memory.ReadUInt16(slot + 8) | 0x10));
	}

	private static void ReleaseEffect(uint instance, INativeMemory memory)
	{
		uint effect = memory.ReadUInt32(instance + 0xA4);
		if (effect == 0)
			return;
		memory.WriteUInt16(effect + 8, (ushort)(memory.ReadUInt16(effect + 8) | 1));
		memory.WriteUInt32(instance + 0xA4, 0);
	}

	private static void MarkAllSlots(uint instance, INativeMemory memory, IPlayerLinkedModelEntityHost host)
	{
		for (uint index = 0; index < 4; index++)
		{
			uint slot = memory.ReadUInt32(instance + 0x90 + index * 4);
			if (slot == 0)
				continue;
			if ((memory.ReadUInt16(slot + 8) & 4) == 0)
				host.ReportCode(0x573, 0, 0, 0);
			MarkSlot(instance, index, memory);
		}
	}
}
