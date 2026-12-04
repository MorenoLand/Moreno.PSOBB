using System.Buffers.Binary;
using PsoBB.Audio;
using PsoBB.Net;
using PsoBB.Scenes;

namespace PsoBB.Player;

/// <summary>
/// Manages a player's 10-entry hotbar shortcut slots cleared by <see cref="PlayerItemHotbar.ResetShortcutBar"/> (<c>0x006ACDE0</c>).
/// </summary>
public sealed class PlayerShortcutBarState
{
	/// <summary>Number of shortcut slot pairs cleared on reset.</summary>
	public const int SlotPairCount = 10;

	/// <summary>Gets or sets the header word at <c>+0x06</c> (<c>word[3]</c>).</summary>
	public short HeaderWord { get; set; }

	/// <summary>Gets the 10 pairs of <c>(Primary, Secondary)</c> words cleared to <c>(-1, 0)</c> at offsets <c>16..35</c>.</summary>
	public (short Primary, short Secondary)[] Pairs { get; } = CreateDefaults();

	private static (short Primary, short Secondary)[] CreateDefaults()
	{
		(short Primary, short Secondary)[] arr = new (short Primary, short Secondary)[SlotPairCount];
		for (int i = 0; i < SlotPairCount; i++)
			arr[i] = (-1, 0);
		return arr;
	}
}

/// <summary>
/// Operation-mode checks, subcommand broadcast/dispatch (<c>0x008003E0</c>), trap placement, and hotbar item activation (<c>0x0068AADC</c>).
/// </summary>
public static class PlayerItemHotbar
{
	private readonly record struct HotbarItemSpec(byte SubType, byte SubArg, bool ClearsShortcutBar);

	// Maps hotbar actions 0..12 to consumable (Category=3, SubType, SubArg) pairs and shortcut reset flag.
	private static readonly HotbarItemSpec[] HotbarSpecs =
	[
		new(0, 0, false),  // 0: Monomate
		new(0, 1, false),  // 1: Dimate
		new(0, 2, false),  // 2: Trimate
		new(1, 0, false),  // 3: Monofluid
		new(1, 1, false),  // 4: Difluid
		new(1, 2, false),  // 5: Trifluid
		new(6, 0, false),  // 6: Moon Atomizer
		new(6, 1, false),  // 7: Star Atomizer
		new(3, 0, false),  // 8: Antidote
		new(4, 0, false),  // 9: Antiparalysis
		new(5, 0, true),   // 10: Telepipe (+ shortcut clear)
		new(7, 0, false),  // 11: Sol Atomizer
		new(8, 0, false),  // 12: Trap Vision
	];

	// Operation mode category table at 0x0097F040 (46 entries terminated before -1).
	private static readonly int[] OperationModeCategories =
	[
		13, 0, 0, 1, 1, 1, 2, 2, 3, 3,
		3, 11, 11, 11, 11, 14, 12, 12, 13, 4,
		4, 5, 5, 6, 6, 6, 6, 6, 7, 7,
		11, 11, 11, 11, 6, 6, 8, 8, 8, 8,
		9, 10, 10, 10, 11, 13,
	];

	// Gameplay-blocked operation modes at 0x0097F1C8 terminated by -1.
	private static readonly int[] NonGameplayModes = [0, 15, 18, 45];

	// Shipped local dispatch entry permissions (word_A0FBA0 / word_A0FBA2) paired with optional callback overrides.
	private static readonly Dictionary<byte, ushort> DispatchPermissions = new()
	{
		[0x04] = 0x0007, [0x05] = 0x0007, [0x07] = 0x0007, [0x09] = 0x0007,
		[0x0A] = 0x0006, [0x0B] = 0x0007, [0x3E] = 0x0007, [0x3F] = 0x0007,
		[0x40] = 0x0007, [0x42] = 0x0007, [0x43] = 0x0004, [0x44] = 0x0004,
		[0x45] = 0x0004, [0x46] = 0x0004, [0x47] = 0x0006, [0x48] = 0x0006,
		[0x49] = 0x0006, [0x4A] = 0x0006, [0x4B] = 0x0006, [0x4C] = 0x0006,
		[0x4D] = 0x0006, [0x4E] = 0x0006, [0x4F] = 0x0006, [0x50] = 0x0006,
		[0x52] = 0x0007, [0x53] = 0x0006, [0x54] = 0x0007, [0x55] = 0x0006,
		[0x56] = 0x0006, [0x57] = 0x0007, [0x58] = 0x0007, [0x59] = 0x0006,
		[0x5A] = 0x0006, [0x5C] = 0x0006, [0x5D] = 0x0006, [0x5E] = 0x0006,
		[0x5F] = 0x0006, [0x61] = 0x0006, [0x62] = 0x0006, [0x76] = 0x0007,
		[0x89] = 0x0006, [0x8D] = 0x0006, [0xAB] = 0x0007, [0xAE] = 0x0007,
		[0xAF] = 0x0007, [0xB0] = 0x0007, [0xB1] = 0x0007, [0xBF] = 0x0006,
	};

	/// <summary>Gets or sets the local split-screen / local-session flag at <c>0x00A49510</c>.</summary>
	[OriginalGlobal(0x00A49510)]
	public static int LocalMultiplayerFlag { get; set; }

	/// <summary>Gets or sets the lobby enable flag checked by <c>0x006951F4</c> at <c>0x00A95624</c>.</summary>
	[OriginalGlobal(0x00A95624)]
	public static int LobbyModeEnableFlag { get; set; }

	/// <summary>Gets or sets the optional network subcommand broadcast sink mirroring <c>dword_AAB284</c> (<c>0x007D3F38</c>).</summary>
	[OriginalGlobal(0x00AAB284)]
	public static Action<byte[]>? BroadcastSink { get; set; }

	/// <summary>Gets or sets the optional local subcommand handler invoked by <see cref="DispatchSubcommand"/> (<c>0x008003E0</c>).</summary>
	public static Action<byte[]>? LocalSubcommandHandler { get; set; }

	/// <summary>Gets or sets the optional sound playback sink invoked when an item cannot be used (<c>0x00814298</c>).</summary>
	public static Func<int, float, int>? SoundPlayHandler { get; set; }

	/// <summary>
	/// Resets hotbar, mode, and dispatch globals for deterministic tests.
	/// </summary>
	public static void ResetGlobals()
	{
		LocalMultiplayerFlag = 0;
		LobbyModeEnableFlag = 0;
		BroadcastSink = null;
		LocalSubcommandHandler = null;
		SoundPlayHandler = null;
	}

	/// <summary>
	/// Returns whether <paramref name="mode"/> maps to category <c>14</c> in <c>0x0097F040</c> (<c>0x008076D8</c>).
	/// </summary>
	/// <param name="mode">The operation mode index.</param>
	/// <returns><see langword="true"/> when category equals <c>14</c>.</returns>
	[Original(0x008076D8)]
	public static bool IsOperationModeCategory14(int mode) => IsOperationModeCategory(mode, 14);

	/// <summary>
	/// Returns whether <paramref name="mode"/> maps to category <c>11</c> in <c>0x0097F040</c> (<c>0x00807DCC</c>).
	/// </summary>
	/// <param name="mode">The operation mode index.</param>
	/// <returns><see langword="true"/> when category equals <c>11</c>.</returns>
	[Original(0x00807DCC)]
	public static bool IsOperationModeCategory11(int mode) => IsOperationModeCategory(mode, 11);

	/// <summary>
	/// Returns whether the active <see cref="SoundSelection.OperationMode"/> maps to category <c>11</c> (<c>0x00807DB8</c>).
	/// </summary>
	/// <returns><see langword="true"/> when in category <c>11</c>.</returns>
	[Original(0x00807DB8)]
	public static bool IsCurrentOperationModeCategory11() =>
		IsOperationModeCategory11(SoundSelection.OperationMode);

	/// <summary>
	/// Returns whether <paramref name="mode"/> maps to category <c>6</c> in <c>0x0097F040</c> (<c>0x00807DF8</c>).
	/// </summary>
	[Original(0x00807DF8)]
	public static bool IsOperationModeCategory6(int mode) => IsOperationModeCategory(mode, 6);

	/// <summary>
	/// Returns whether the active <see cref="SoundSelection.OperationMode"/> maps to category <c>6</c> (<c>0x00807DE4</c>).
	/// </summary>
	[Original(0x00807DE4)]
	public static bool IsCurrentOperationModeCategory6() =>
		IsOperationModeCategory6(SoundSelection.OperationMode);

	/// <summary>
	/// Returns whether <paramref name="mode"/> maps to category <c>13</c> in <c>0x0097F040</c> (<c>0x00807E24</c>).
	/// </summary>
	[Original(0x00807E24)]
	public static bool IsOperationModeCategory13(int mode) => IsOperationModeCategory(mode, 13);

	/// <summary>
	/// Returns whether the active <see cref="SoundSelection.OperationMode"/> maps to category <c>13</c> (<c>0x00807E10</c>).
	/// </summary>
	[Original(0x00807E10)]
	public static bool IsCurrentOperationModeCategory13() =>
		IsOperationModeCategory13(SoundSelection.OperationMode);

	private static bool IsOperationModeCategory(int mode, int category) =>
		(uint)mode < (uint)OperationModeCategories.Length && OperationModeCategories[mode] == category;

	/// <summary>
	/// Returns whether <paramref name="mode"/> is an active gameplay mode outside <c>{0, 15, 18, 45}</c> (<c>0x00807D8C</c>).
	/// </summary>
	/// <param name="mode">Operation mode index to check.</param>
	/// <returns><see langword="true"/> when active gameplay is allowed in <paramref name="mode"/>.</returns>
	[Original(0x00807D8C)]
	public static bool IsOperationModeAllowed(int mode)
	{
		foreach (int blocked in NonGameplayModes)
		{
			if (mode == blocked)
				return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether <see cref="SoundSelection.OperationMode"/> is an active gameplay mode outside <c>{0, 15, 18, 45}</c> (<c>0x00807D60</c>).
	/// </summary>
	/// <returns><see langword="true"/> when active gameplay is allowed.</returns>
	[Original(0x00807D60)]
	public static bool IsActiveGameplayOperationMode() => IsOperationModeAllowed(SoundSelection.OperationMode);

	/// <summary>
	/// Returns the multiplayer session kind (<c>1</c> local, <c>2</c> battle, or <c>0</c> normal) (<c>0x0078B1C4</c>).
	/// </summary>
	/// <returns><c>1</c>, <c>2</c>, or <c>0</c>.</returns>
	[Original(0x0078B1C4)]
	public static int GetMultiplayerSessionKind()
	{
		if (LocalMultiplayerFlag != 0)
			return 1;
		return TechniqueStatCalculator.BattleModeFlag <= 0 ? 0 : 2;
	}

	/// <summary>
	/// Broadcasts a subcommand record if connected and dispatches it locally when map permissions allow (<c>0x008003E0</c>).
	/// </summary>
	/// <param name="record">The subcommand record starting with <c>[opcode, wordCount, ...]</c>.</param>
	[Original(0x008003E0)]
	public static void DispatchSubcommand(byte[] record)
	{
		ArgumentNullException.ThrowIfNull(record);
		BroadcastSink?.Invoke(record.AsSpan(0, 4 * record[1]).ToArray());

		PlayerSubcommandValidator.AllowLocalPlayerSubcommands = 1;
		if (DispatchPermissions.TryGetValue(record[0], out ushort requiredMask))
		{
			int mode = SoundSelection.CurrentMode();
			byte modeMask = (uint)mode < (uint)LobbyWorld.MapActionPermissionLevels.Count
				? LobbyWorld.MapActionPermissionLevels[mode]
				: (byte)0;
			if ((requiredMask & modeMask) != 0)
				LocalSubcommandHandler?.Invoke(record);
		}
		PlayerSubcommandValidator.AllowLocalPlayerSubcommands = 0;
	}

	/// <summary>
	/// Returns whether <see cref="LobbyModeEnableFlag"/> is <c>1</c> and <see cref="GetMultiplayerSessionKind"/> returns <c>2</c> (<c>0x006951F4</c>).
	/// </summary>
	/// <returns><see langword="true"/> when in active battle/lobby mode 2.</returns>
	[Original(0x006951F4)]
	public static bool IsLobbyMode2Active() =>
		LobbyModeEnableFlag == 1 && GetMultiplayerSessionKind() == 2;

	/// <summary>
	/// Returns whether <paramref name="player"/> is eligible to deploy a map trap in the current mode (<c>0x006953AC</c>).
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns><see langword="true"/> when trap deployment is allowed.</returns>
	[Original(0x006953AC)]
	public static bool CanPlaceTrap(PlayerCharacter player)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (!IsActiveGameplayOperationMode() || IsCurrentOperationModeCategory11())
			return false;

		if (IsLobbyMode2Active())
			return (player.EffectFlags & 0x20000u) == 0;

		return (player.SectionId & 0x10) != 0;
	}

	/// <summary>
	/// Validates a trap count byte in <paramref name="trapCounts"/>, zeroing corrupted counts greater than <c>20</c> (<c>0x00698984</c>).
	/// </summary>
	/// <param name="trapCounts">The 4-slot trap count buffer.</param>
	/// <param name="trapSlot">Trap slot index (<c>0..3</c>).</param>
	/// <returns>The validated signed trap count (<c>0..20</c>).</returns>
	[Original(0x00698984)]
	public static uint GetValidTrapCount(byte[] trapCounts, int trapSlot)
	{
		ArgumentNullException.ThrowIfNull(trapCounts);
		uint count = unchecked((uint)(sbyte)trapCounts[trapSlot]);
		if (count > 20u)
		{
			trapCounts[trapSlot] = 0;
			return 0;
		}
		return count;
	}

	/// <summary>
	/// Attempts to place map trap <paramref name="trapSlot"/> and broadcasts subcommand <c>0x83</c> (<c>0x006959C0</c>).
	/// </summary>
	/// <param name="player">The player character attempting placement.</param>
	/// <param name="trapSlot">The trap slot index (<c>0..3</c>).</param>
	/// <returns><see langword="true"/> if subcommand <c>0x83</c> was dispatched; otherwise <see langword="false"/>.</returns>
	[Original(0x006959C0)]
	public static bool TryUseMapTrap(PlayerCharacter? player, int trapSlot)
	{
		if (player is not null && player.ActionId == 2)
			return false;

		int entityId = player?.PlayerIndex ?? 0;
		if (!InventoryLookup.CanPlayerUseMapTrap(entityId))
			return false;
		if (player is null || !CanPlaceTrap(player))
			return false;

		if ((sbyte)GetValidTrapCount(player.TrapCounts, trapSlot) <= 0)
			return false;

		byte[] record = new byte[8];
		record[0] = 0x83;
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), (ushort)entityId);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4), (ushort)trapSlot);
		BinaryPrimitives.WriteInt16LittleEndian(record.AsSpan(6), (short)(sbyte)GetValidTrapCount(player.TrapCounts, trapSlot));
		DispatchSubcommand(record);
		return true;
	}

	/// <summary>
	/// Reads byte <c>4</c> of the rule block as a bounded ternary state (<c>0..2</c>) (<c>0x006A8EEC</c>).
	/// </summary>
	/// <param name="value">The state byte (<c>0x00A94294</c>).</param>
	/// <returns><paramref name="value"/> when <c>&lt; 3</c>; otherwise <c>0</c>.</returns>
	[Original(0x006A8EEC)]
	public static uint ReadChallengeSubRule(byte value) => value < 3 ? value : 0u;

	/// <summary>
	/// Checks whether the player can use an android/special trap item (<c>0x0068BFA0</c>).
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <returns><see langword="true"/> when enabled.</returns>
	[Original(0x0068BFA0)]
	public static bool CanActivateAndroidTrapFeature(PlayerCharacter player)
	{
		ArgumentNullException.ThrowIfNull(player);
		return player.AndroidTrapState == 2
			&& (player.ColliderMaskFlags & 0x1000000u) == 0
			&& (player.StatusFlags & 0x1000u) == 0;
	}

	/// <summary>
	/// Returns whether item-bar usage is blocked by current operation mode <c>14</c> (<c>0x0068BE84</c>).
	/// </summary>
	/// <returns><see langword="true"/> when locked.</returns>
	[Original(0x0068BE84)]
	public static bool IsHotbarLockedByMode() => IsOperationModeCategory14(SoundSelection.CurrentMode());

	/// <summary>
	/// Validates whether <paramref name="player"/> can consume or activate <paramref name="item"/> right now (<c>0x0068BE94</c>).
	/// </summary>
	/// <param name="player">The player character.</param>
	/// <param name="item">The target item payload.</param>
	/// <returns><see langword="true"/> if allowed.</returns>
	[Original(0x0068BE94)]
	public static bool CanUseItem(PlayerCharacter player, InventoryItemData item)
	{
		ArgumentNullException.ThrowIfNull(player);
		ArgumentNullException.ThrowIfNull(item);

		if (TechniqueStatCalculator.IsBattleModeActive() && ReadChallengeSubRule(ChallengeSubRuleByte) == 2)
			return false;
		if (item.Category != 3)
			return true;

		return item.SubType switch
		{
			0 => player.CurrentHp < player.MaxHp,
			1 => player.CurrentTp < player.MaxTp,
			3 => (PlayerStatusController.GetCureNeedMask(player) & 4) != 0,
			4 => player.EquipmentSlots is null
				|| (InventoryLookup.FindEquipmentSlotEntry(player.EquipmentSlots, 4, 9) is { } eq && eq.ItemReferenceWord != ushort.MaxValue),
			6 => item.SubArg switch
			{
				0 => (player.EffectFlags & 1u) != 0,
				1 => (player.EffectFlags & 2u) != 0,
				_ => true,
			},
			7 => CanActivateAndroidTrapFeature(player),
			_ => true,
		};
	}

	/// <summary>Gets or sets the secondary challenge rule byte at <c>0x00A94294</c>.</summary>
	[OriginalGlobal(0x00A94294)]
	public static byte ChallengeSubRuleByte { get; set; }

	/// <summary>
	/// Clears the player's shortcut bar slots and returns <c>0xFFFF</c> (<c>0x006ACDE0</c>).
	/// </summary>
	/// <param name="bar">The shortcut bar state block.</param>
	/// <returns><c>0xFFFF</c>.</returns>
	[Original(0x006ACDE0)]
	public static int ResetShortcutBar(PlayerShortcutBarState bar)
	{
		ArgumentNullException.ThrowIfNull(bar);
		bar.HeaderWord = 0;
		for (int i = 0; i < PlayerShortcutBarState.SlotPairCount; i++)
			bar.Pairs[i] = (-1, 0);
		return ushort.MaxValue;
	}

	/// <summary>
	/// Activates a hotbar consumable slot (<c>0..12</c>) or map trap slot (<c>13..16</c>) (<c>0x0068AADC</c>).
	/// </summary>
	/// <param name="player">The player executing the hotbar command.</param>
	/// <param name="action">Hotbar action index (<c>0..16</c>).</param>
	/// <returns><see langword="true"/> when activation succeeded; otherwise <see langword="false"/>.</returns>
	[Original(0x0068AADC)]
	public static bool UseHotbarItem(PlayerCharacter player, int action)
	{
		ArgumentNullException.ThrowIfNull(player);
		if ((uint)action > 16u)
			return false;

		if (action >= 13)
			return TryUseMapTrap(player, action - 13);

		HotbarItemSpec spec = HotbarSpecs[action];
		if (spec.ClearsShortcutBar)
			ResetShortcutBar(player.ShortcutBar);

		byte[] filter = new byte[InventoryLookup.DescriptorSize];
		filter[0] = 3;
		filter[1] = spec.SubType;
		filter[2] = spec.SubArg;

		InventoryItemData? found = InventoryLookup.ResolveInventoryItemData(
			InventoryLookup.FindInventoryNodeByFilter(player.Inventory, filter));
		if (found is null)
			return false;

		if (!TryUseInventoryItemById(player, found.ItemId))
			return false;

		InventoryItemData? rechecked = InventoryLookup.ResolveInventoryItemData(
			InventoryLookup.FindInventoryNodeByFilter(player.Inventory, filter));
		return rechecked is not null && rechecked.AllParentsUnqueuedForDestruction();
	}

	/// <summary>
	/// Looks up the unique 32-bit inventory item ID matching consumables <paramref name="category"/> and <paramref name="subType"/> (<c>0x0068FAA8</c>).
	/// </summary>
	/// <param name="player">Target player whose inventory tree is searched.</param>
	/// <param name="category">Item category byte (typically <c>3</c> for consumables).</param>
	/// <param name="subType">Item subtype byte (<c>0</c> = Mate, <c>1</c> = Fluid, <c>6</c> = Sol Atomizer).</param>
	/// <returns>The resolved 32-bit item ID, or <c>-1</c> when absent.</returns>
	[Original(0x0068FAA8)]
	public static int FindItemIdByType(PlayerCharacter player, byte category, byte subType)
	{
		ArgumentNullException.ThrowIfNull(player);
		byte[] filter = new byte[InventoryLookup.DescriptorSize];
		filter[0] = category;
		filter[1] = subType;

		InventoryItemData? found = InventoryLookup.ResolveInventoryItemData(
			InventoryLookup.FindInventoryNodeByFilter(player.Inventory, filter));
		return found is not null ? unchecked((int)found.ItemId) : -1;
	}

	/// <summary>
	/// Validates item usage permissions for <paramref name="itemId"/> and broadcasts subcommand <c>0x27</c> (<c>0x0068DBBC</c>).
	/// </summary>
	/// <param name="player">Actor attempting to consume the item.</param>
	/// <param name="itemId">32-bit inventory item identifier.</param>
	/// <returns><see langword="true"/> when the subcommand was dispatched; otherwise <see langword="false"/>.</returns>
	[Original(0x0068DBBC)]
	public static bool TryUseInventoryItemById(PlayerCharacter player, uint itemId)
	{
		ArgumentNullException.ThrowIfNull(player);
		if (IsHotbarLockedByMode())
			return false;

		InventoryItemData? confirmed = InventoryLookup.ResolveInventoryItemData(
			InventoryLookup.FindInventoryNodeById(player.Inventory, itemId));
		if (confirmed is null)
			return false;

		if (!CanUseItem(player, confirmed))
		{
			SoundSelection.Play(23, ReadOnlySpan<float>.Empty, 0, 0, SoundPlayHandler ?? (static (_, _) => 0));
			return false;
		}

		if (player.ActionId == 2)
			return false;

		byte[] packet = new byte[8];
		packet[0] = 39;
		packet[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(2), (ushort)player.PlayerIndex);
		BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), itemId);
		DispatchSubcommand(packet);
		return true;
	}
}
