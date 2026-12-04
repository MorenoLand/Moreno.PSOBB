using PsoBB.Audio;
using PsoBB.Game;
using PsoBB.Mathematics;

namespace PsoBB.Player;

/// <summary>
/// One 4-byte action palette slot binding a category byte, sub-action byte, and state flags.
/// </summary>
/// <param name="Category">Action category (1=interact, 2=attack, 3=technique, 4=special/trap, 5=item).</param>
/// <param name="SubActionId">Sub-action, technique ID, or slot parameter.</param>
/// <param name="Flags">Slot enable bitmask (bit <c>0</c> = disabled).</param>
public readonly record struct ActionPaletteEntry(byte Category, byte SubActionId, ushort Flags);

/// <summary>
/// Dual-page action palette container (<c>+0x538</c> primary / <c>+0x5AC</c> alternate).
/// </summary>
public sealed class ActionPaletteBank
{
	/// <summary>Number of action slots per palette page.</summary>
	public const int SlotsPerPage = 14;

	/// <summary>Gets or sets the page selector word (<c>+0x00</c>: zero = front row, non-zero = back row).</summary>
	public int PageSelector { get; set; }

	/// <summary>Gets the 14 front-page action slots (<c>+0x04..+0x3B</c>).</summary>
	public ActionPaletteEntry[] FrontEntries { get; } = new ActionPaletteEntry[SlotsPerPage];

	/// <summary>Gets the 14 back-page action slots (<c>+0x3C..+0x73</c>).</summary>
	public ActionPaletteEntry[] BackEntries { get; } = new ActionPaletteEntry[SlotsPerPage];
}

/// <summary>
/// The local player's position, heading, velocity, movement state and animation clock.
/// </summary>
/// <remarks>
/// This is the part of the original player object that the movement layer owns. Model, inventory,
/// palette, party, quest and network state stay with their own subsystems, and the animation-table
/// lookup is supplied by <see cref="PlayerAnimationSet"/>.
/// </remarks>
public sealed class PlayerCharacter : IPhotonBlastStats
{
	private readonly PlayerAnimationSet _animations;

	/// <summary>The maximum number of active player slots tracked by the field subsystem.</summary>
	public const int MaximumSlots = 12;

	/// <summary>
	/// Gets the active player character table indexed by slot number.
	/// </summary>
	[OriginalGlobal(0x00A94254)]
	public static PlayerCharacter?[] Slots { get; } = new PlayerCharacter?[MaximumSlots];

	private readonly PhotonBlastArmor?[] _equipment = new PhotonBlastArmor?[13];

	/// <summary>Gets the 13-slot equipment table stored at <c>+0xDF8</c> and read by <c>0x0069792C</c>.</summary>
	public IReadOnlyList<PhotonBlastArmor?> Equipment => _equipment;

	/// <summary>Writes one entry of the <c>+0xDF8</c> equipment table.</summary>
	public void SetArmor(int index, PhotonBlastArmor? armor) => _equipment[index] = armor;

	/// <summary>Gets or sets the word at <c>+0x2CC</c> consumed by the blast power formulas.</summary>
	public short Word716 { get; set; }

	/// <summary>Gets or sets the word at <c>+0x2D0</c> consumed by the blast power formulas.</summary>
	public short Word720 { get; set; }

	/// <summary>Gets or sets the word at <c>+0x2D4</c> consumed by the blast power formulas.</summary>
	public short Word724 { get; set; }

	/// <summary>Gets or sets the word read through the pointer at <c>+0x31C</c>.</summary>
	public short Pointer796Target { get; set; }

	/// <summary>Gets or sets the player target lock-on cone bank attached at <c>+0x45C</c> (<c>0x007A2290</c>).</summary>
	public PlayerTargetLockBank? TargetLockBank { get; set; }

	/// <summary>
	/// Clears all registered player slots to their startup empty state for test isolation.
	/// </summary>
	public static void ResetGlobals() => Array.Clear(Slots);

	/// <summary>
	/// Looks up an active player character by slot index.
	/// </summary>
	/// <param name="index">The player slot index.</param>
	/// <returns>The player occupying that slot, or <see langword="null"/> when empty or out of range.</returns>
	[Original(0x0068D5A8)]
	public static PlayerCharacter? GetSlot(int index) => (uint)index < MaximumSlots ? Slots[index] : null;

	private PlayerCharacter(int playerIndex, Vector3 position, ushort heading, PlayerAnimationSet animations)
	{
		PlayerIndex = playerIndex;
		_animations = animations;
		Position = position;
		PreviousPosition = position;
		Heading = heading;
		TargetHeading = heading;
		MovementState = PlayerMovementState.Standing;
		Animation = new PlayerAnimation();
	}

	/// <summary>Gets the original player slot index.</summary>
	public int PlayerIndex { get; }

	/// <summary>Gets the current position.</summary>
	public Vector3 Position { get; private set; }

	/// <summary>Gets the position before the most recent movement step.</summary>
	public Vector3 PreviousPosition { get; private set; }

	/// <summary>Gets the current velocity.</summary>
	public Vector3 Velocity { get; private set; }

	/// <summary>Gets the current heading in 16-bit turn units.</summary>
	public ushort Heading { get; private set; }

	/// <summary>Gets the heading the player is turning toward in 16-bit turn units.</summary>
	public ushort TargetHeading { get; private set; }

	/// <summary>Gets the forward speed in original per-frame units.</summary>
	public float Speed { get; private set; }

	/// <summary>Gets the current movement state.</summary>
	public PlayerMovementState MovementState { get; private set; }

	/// <summary>Gets the collision bits from the most recent movement step.</summary>
	public PlayerCollisionFlags CollisionFlags { get; private set; }

	/// <summary>Gets the number of consecutive rejected running steps.</summary>
	public int StuckCounter { get; private set; }

	/// <summary>Gets or sets the active area or map instance identifier used to detect area changes.</summary>
	public int MapId { get; set; }

	/// <summary>Gets or sets the current active map identifier checked against <see cref="MapId"/> by <c>0x00693468</c>.</summary>
	[OriginalGlobal(0x00ACA374)]
	public static int ActiveMapId { get; set; }

	/// <summary>Gets or sets the player character's current action state index.</summary>
	public short ActionId { get; set; }

	/// <summary>Gets or sets the auxiliary entity state bitmask (<c>+0x33C</c>).</summary>
	public uint StatusFlags { get; set; }

	/// <summary>Gets or sets the active status effect bitmask (<c>+0x30</c>).</summary>
	public uint EffectFlags { get; set; }

	/// <summary>Gets or sets the combat action/technique eligibility bitmask (<c>+0x328</c>).</summary>
	public uint CombatStateFlags { get; set; }

	/// <summary>Gets or sets the current HP value read by <c>0x0068BFE0</c> (<c>+0x334</c>).</summary>
	public short CurrentHp { get; set; }

	/// <summary>Gets or sets the maximum HP value read by <c>0x0068BFE0</c> (<c>+0x2BC</c>).</summary>
	public short MaxHp { get; set; }

	/// <summary>Gets or sets the current TP value read by <c>0x0068BFE0</c> (<c>+0x336</c>).</summary>
	public short CurrentTp { get; set; }

	/// <summary>Gets or sets the maximum TP value read by <c>0x0068BFE0</c> (<c>+0x2BE</c>).</summary>
	public short MaxTp { get; set; }

	/// <summary>Gets or sets the external effect identifier stored by <c>0x0069B418</c> (<c>+0x364</c>).</summary>
	public int ExternalEffectId { get; set; }

	/// <summary>Gets or sets the previous frame's heading captured by <c>0x00689714</c> (<c>+0x374</c>).</summary>
	public int PreviousHeading { get; set; }

	/// <summary>Gets or sets the character class index read by <c>0x0068C454</c> (<c>+0x961</c>).</summary>
	public sbyte ClassId { get; set; }

	/// <summary>Gets or sets the character section identifier read by <c>0x0068C470</c> (<c>+0x964</c>).</summary>
	public int SectionId { get; set; }

	/// <summary>Gets or sets the packed accessory/color bits stored by <c>0x00687EB0</c> (<c>+0x454</c>).</summary>
	public uint PackedAccessoryFlags { get; set; }

	/// <summary>Gets the three color channel bytes stored by <c>0x00687E80</c> (<c>+0x344..+0x346</c>).</summary>
	public byte[] BodyColorChannels { get; } = new byte[3];

	/// <summary>Gets the 16-entry circular buffer of recent XZ positions recorded by <c>0x00689714</c>.</summary>
	public (float X, float Z)[] PositionHistory { get; } = new (float X, float Z)[16];

	/// <summary>Gets or sets the circular write index into <see cref="PositionHistory"/> (<c>+0x784</c>).</summary>
	public int PositionHistoryIndex { get; set; }

	/// <summary>Gets the buff/debuff scalar and stat modifier block updated by <c>0x006900C0</c>.</summary>
	public PlayerBuffState BuffState { get; } = new();

	/// <summary>Gets the motion mapping and pose blend controller (<c>0x007A98FC..0x007AAC0C</c>).</summary>
	public PlayerMotionRig MotionRig { get; } = new();

	/// <summary>Gets or sets the secondary pose bitmask (<c>+0xB0</c>).</summary>
	public uint SecondaryPoseFlags { get; set; }

	/// <summary>Gets or sets the extra duration bonus read from <c>+0x324 + 0x0C</c> by <c>0x006A2F54</c>.</summary>
	public float? ActionDurationBonus { get; set; }

	/// <summary>Gets or sets auxiliary interaction word <c>+0x378</c>.</summary>
	public uint InteractionField378 { get; set; }

	/// <summary>Gets or sets auxiliary state array slots <c>+437..+439</c> cleared by <c>0x006A29B0</c>.</summary>
	public uint[] AuxActionFields { get; } = new uint[3];

	/// <summary>Gets or sets the optional sub-target action header reset by <c>0x006A2A90</c> (<c>+0x45C</c>).</summary>
	public short? CombatActionTargetId { get; set; }

	/// <summary>Gets or sets the squared distance to the currently locked target, when tracking an active target.</summary>
	public float? LockedTargetDistanceSquared { get; set; }

	/// <summary>Gets or sets the active hotkey action dispatcher (<c>+0x38C</c>) invoked by <c>0x0077CEC0</c>.</summary>
	public object? ActionDispatcher { get; set; }

	/// <summary>Gets or sets the player inventory container (<c>+0xDF4</c>) queried by <c>0x0068AADC</c>.</summary>
	public InventoryContainer? Inventory { get; set; }

	/// <summary>Gets or sets the active equipment slot table (<c>+0x45C</c>) checked by <c>0x0068BE94</c>.</summary>
	public EquipmentSlotTable? EquipmentSlots { get; set; }

	/// <summary>Gets the shortcut bar state (<c>+0x460</c>) cleared by <c>0x006ACDE0</c>.</summary>
	public PlayerShortcutBarState ShortcutBar { get; } = new();

	/// <summary>Gets the four consumable map-trap count bytes (<c>+0x89C..+0x89F</c>) read by <c>0x006959C0</c>.</summary>
	public byte[] TrapCounts { get; } = new byte[4];

	/// <summary>Gets or sets the class-specific android trap enable state (<c>+0x710</c>) checked by <c>0x0068BFA0</c>.</summary>
	public int AndroidTrapState { get; set; }

	/// <summary>Gets or sets the collider mask word (<c>[+0xA4] + 0x18</c>) checked by <c>0x0068BFA0</c>.</summary>
	public uint ColliderMaskFlags { get; set; }

	/// <summary>Gets or sets the player action operation mode identifier (<c>+0x3EC</c>) queried by <c>0x0068A3FC</c>.</summary>
	public int ActionModeId { get; set; }

	/// <summary>Gets the learned &amp; capped technique level tables (<c>+0x460</c>) queried by <c>0x0069A0C4</c>.</summary>
	public PlayerTechniqueLevels TechniqueLevels { get; } = new();

	/// <summary>Gets or sets the technique palette lock flags (<c>+0x470</c>; bit <c>1 = 0x2</c> blocks casting).</summary>
	public uint TechniquePaletteFlags { get; set; }

	/// <summary>Gets or sets the action palette selection flags (<c>+0x524</c>; bit <c>1 = 0x2</c> allows alternate bank).</summary>
	public uint PaletteControlFlags { get; set; }

	/// <summary>Gets the primary action palette bank (<c>+0x538</c>).</summary>
	public ActionPaletteBank PrimaryPalette { get; } = new();

	/// <summary>Gets the alternate action palette bank (<c>+0x5AC</c>).</summary>
	public ActionPaletteBank AlternatePalette { get; } = new();

	/// <summary>Gets the 13 equipment item slots stored at <c>+0xDF8</c> and searched by <c>0x0069792C</c>.</summary>
	public InventoryItemData?[] EquippedItems { get; } = new InventoryItemData?[13];

	/// <summary>Gets or sets an optional paired <see cref="CombatDamageActor"/> used for spatial target cones.</summary>
	public CombatDamageActor? CombatActor { get; set; }

	/// <summary>Gets or sets an optional spatial <see cref="FieldEntityEntry"/> representing this player.</summary>
	public FieldEntityEntry? EntityEntry { get; set; }

	/// <summary>Gets or sets the optional task node tracking parent destruction flags for this player slot.</summary>
	public PsoBB.Game.Tasks.GameTask? OwnerTask { get; set; }

	/// <summary>Gets or sets the live entity state word checked by <c>0x006EA71C</c> (<c>+0x96</c>; <c>1</c> = live).</summary>
	public ushort LiveStateFlag { get; set; }

	/// <summary>Gets or sets the partner AI weapon/technique validity slot (<c>+0x750</c>; <c>0xFFFF</c> suppresses AI).</summary>
	public ushort PartnerWeaponSlotId { get; set; }

	/// <summary>Gets or sets the combo swing target lock flag set by <c>0x007B3008</c> (<c>+0x8D0</c>).</summary>
	public int ComboLockFlag { get; set; }

	/// <summary>Gets or sets the combo swing target entity identifier (<c>+0x8D4</c>).</summary>
	public ushort ComboTargetEntityId { get; set; }

	/// <summary>Gets or sets the combo swing target collider index (<c>+0x8D6</c>).</summary>
	public ushort ComboTargetColliderIndex { get; set; }

	/// <summary>Gets or sets the non-zero AI disable override flag checked by <c>0x007AEFD4</c> (<c>+0xDF0</c>).</summary>
	public int PartnerDisabledFlag { get; set; }

	/// <summary>Gets the selected animation and its clock.</summary>
	public PlayerAnimation Animation { get; }

	/// <summary>
	/// Creates the portable player state at a position and heading.
	/// </summary>
	/// <param name="playerIndex">The original player slot index.</param>
	/// <param name="position">The starting position.</param>
	/// <param name="heading">The starting heading in 16-bit turn units.</param>
	/// <param name="animations">The clips selected when the movement state changes.</param>
	/// <returns>The player.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="animations"/> is null.</exception>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="playerIndex"/> is outside the 16-bit player slot range.</exception>
	[Original(0x00686A18, "Player_ConstructFromBaseData")]
	public static PlayerCharacter Create(int playerIndex, Vector3 position, ushort heading, PlayerAnimationSet animations)
	{
		if (playerIndex < 0 || playerIndex > ushort.MaxValue)
			throw new ArgumentOutOfRangeException(nameof(playerIndex), playerIndex, "A player index must fit the original 16-bit slot.");
		ArgumentNullException.ThrowIfNull(animations);
		PlayerCharacter player = new(playerIndex, position, heading, animations);
		player.SelectAnimation(PlayerMovementState.Standing);
		return player;
	}

	/// <summary>
	/// Applies one frame of movement input, advances the movement step and then the animation clock.
	/// </summary>
	/// <param name="intent">The movement input for this frame.</param>
	/// <param name="ground">The ground query used by the movement step.</param>
	/// <exception cref="ArgumentNullException"><paramref name="ground"/> is null.</exception>
	public void Update(PlayerMovementIntent intent, IGroundCollision ground)
	{
		ArgumentNullException.ThrowIfNull(ground);
		PlayerMovement.ApplyInput(this, intent);
		PlayerMovement.Advance(this, ground);
		Animation.Advance();
	}

	/// <summary>
	/// Clears the blocked bit after a collision response.
	/// </summary>
	[Original(0x0069BBA8, "handle_input_state_move_start_collision")]
	public void ClearCollision()
	{
		CollisionFlags &= ~PlayerCollisionFlags.Blocked;
		StuckCounter = 0;
	}

	/// <summary>Returns whether <see cref="SoundSelection.OperationMode"/> belongs to category 13 (<c>0x00688B34</c>).</summary>
	[Original(0x00688B34)]
	public static bool IsOperationModeCategory13Active() =>
		PlayerItemHotbar.IsOperationModeCategory13(SoundSelection.CurrentMode());

	/// <summary>Returns whether lobby mode is active alongside local co-op session kind 1 (<c>0x00688B8C</c>).</summary>
	[Original(0x00688B8C)]
	public static bool IsOfflineBattleLobbyBlocked() =>
		PlayerItemHotbar.LobbyModeEnableFlag == 1 && PlayerItemHotbar.GetMultiplayerSessionKind() == 1;

	/// <summary>Clears the target-lock suppression flag bit (<c>0x1000</c>) on <see cref="StatusFlags"/> (<c>0x00688BAC</c>).</summary>
	[Original(0x00688BAC)]
	public void ClearLockBanFlag() => StatusFlags &= ~0x1000u;

	/// <summary>Sets the target-lock suppression flag bit (<c>0x1000</c>) on <see cref="StatusFlags"/> (<c>0x00688BC0</c>).</summary>
	[Original(0x00688BC0)]
	public void SetLockBanFlag() => StatusFlags |= 0x1000u;

	/// <summary>
	/// Evaluates battle/lobby/operation-mode lock eligibility and updates bit <c>0x1000</c> on
	/// <see cref="StatusFlags"/> accordingly (<c>0x00688B44</c>).
	/// </summary>
	/// <returns><see langword="true"/> when active target locking is allowed; otherwise <see langword="false"/>.</returns>
	[Original(0x00688B44)]
	public bool EvaluateLockBanState()
	{
		if (TechniqueStatCalculator.IsBattleModeActive()
			|| IsOfflineBattleLobbyBlocked()
			|| PlayerItemHotbar.IsCurrentOperationModeCategory11()
			|| !PlayerItemHotbar.IsActiveGameplayOperationMode())
		{
			SetLockBanFlag();
			return false;
		}

		ClearLockBanFlag();
		return true;
	}

	/// <summary>Returns whether bit <c>0x100</c> of <see cref="StatusFlags"/> suppresses target-lock updates (<c>0x00689410</c>).</summary>
	[Original(0x00689410)]
	public bool IsTargetLockSuppressed() => (StatusFlags & 0x100u) != 0;

	/// <summary>Returns whether bit <c>0x2000000</c> of <see cref="EffectFlags"/> forces lockout (<c>0x00689B44</c>).</summary>
	[Original(0x00689B44)]
	public bool HasForceLockoutEffect() => (EffectFlags & 0x2000000u) != 0;

	/// <summary>Returns whether <see cref="ActionModeId"/> permits active palette execution (<c>0x0068A3FC</c>).</summary>
	[Original(0x0068A3FC)]
	public bool CanUseActionMode() => PlayerItemHotbar.IsOperationModeAllowed(ActionModeId);

	/// <summary>Selects the active <see cref="ActionPaletteBank"/> (<c>0x0068AA24</c>).</summary>
	[Original(0x0068AA24)]
	public ActionPaletteBank GetActiveActionPalette() =>
		(PaletteControlFlags & 2u) != 0 && AlternatePalette.PageSelector != 0
			? AlternatePalette
			: PrimaryPalette;

	/// <summary>Reads the category byte from the active palette slot at <paramref name="slotIndex"/> (<c>0x0068AA04</c>).</summary>
	[Original(0x0068AA04)]
	public byte GetPaletteSlotCategory(int slotIndex) => GetSelectedPaletteEntry(slotIndex).Category;

	/// <summary>Reads the sub-action byte from the active palette slot at <paramref name="slotIndex"/> (<c>0x0068AA6C</c>).</summary>
	[Original(0x0068AA6C)]
	public byte GetPaletteSlotSubAction(int slotIndex) => GetSelectedPaletteEntry(slotIndex).SubActionId;

	/// <summary>Returns whether the active palette slot at <paramref name="slotIndex"/> is enabled (<c>0x0068CE28</c>).</summary>
	[Original(0x0068CE28)]
	public bool IsPaletteSlotEnabled(int slotIndex) => (GetSelectedPaletteEntry(slotIndex).Flags & 1u) == 0;

	/// <summary>Returns whether <see cref="TargetLockBank"/> is attached and active (bit <c>0</c> clear) (<c>0x0068AABC</c>).</summary>
	[Original(0x0068AABC)]
	public bool HasUnlockedTargetLockBank() =>
		TargetLockBank is not null && (TargetLockBank.BankFlags & 1u) == 0;

	/// <summary>Returns whether status flags, action lock, and <see cref="ActionModeId"/> allow combat input (<c>0x00699510</c>).</summary>
	[Original(0x00699510)]
	public bool CanActWithActiveMode()
	{
		if ((EffectFlags & 0x20006u) != 0
			|| (EffectFlags & 0x2000000u) != 0
			|| (StatusFlags & 2u) != 0
			|| (CombatStateFlags & 0x548000u) != 0)
		{
			return false;
		}

		if (ActionId == 1 && (IsTargetLockSuppressed() || !HasUnlockedTargetLockBank()))
			return false;

		return CanUseActionMode();
	}

	/// <summary>Checks whether palette category <paramref name="actionCategory"/> is executable (<c>0x006994D4</c>).</summary>
	[Original(0x006994D4)]
	public bool CanExecutePaletteAction(int actionCategory)
	{
		if (actionCategory == 2)
		{
			InventoryItemData? weapon = PlayerStatusController.GetEquipmentSlot(EquippedItems, 6u);
			if (weapon is null || !weapon.HasAttackSuppressionFlags())
				return false;
		}

		return CanActWithActiveMode();
	}

	/// <summary>
	/// Validates palette flags, learned technique state, action mode, and TP cost for casting
	/// <paramref name="techniqueId"/> (<c>0x0069A0C4</c>).
	/// </summary>
	[Original(0x0069A0C4)]
	public bool CanCastPaletteTechnique(int techniqueId)
	{
		if ((TechniquePaletteFlags & 2u) != 0
			|| (EffectFlags & 0x20006u) != 0
			|| (EffectFlags & 0x2000000u) != 0
			|| (CombatStateFlags & 0x11Eu) == 0)
		{
			return false;
		}

		if (techniqueId == 0x0E)
		{
			if (!PlayerItemHotbar.CanActivateAndroidTrapFeature(this))
				return false;
		}
		else if (techniqueId == 0x11 && IsOfflineBattleLobbyBlocked())
		{
			return false;
		}

		short techShort = (short)techniqueId;
		if (TechniqueStatCalculator.IsTechniqueUnlearned(TechniqueLevels, techShort) || !CanUseActionMode())
			return false;

		int effLevel = TechniqueStatCalculator.ResolveEffectiveTechniqueLevel(TechniqueLevels, techShort);
		TechniqueStatBlock stats = TechniqueStatCalculator.CalculateStatsForEntity(techniqueId, effLevel, (ushort)PlayerIndex);
		return CurrentTp >= stats.TpCost;
	}

	/// <summary>Validates both active lock state and <see cref="CanCastPaletteTechnique"/> (<c>0x0069A088</c>).</summary>
	[Original(0x0069A088)]
	public bool CanUsePaletteTechnique(int techniqueId)
	{
		if (ActionId == 1 && (IsTargetLockSuppressed() || !HasUnlockedTargetLockBank()))
			return false;

		return CanCastPaletteTechnique(techniqueId);
	}

	private ActionPaletteEntry GetSelectedPaletteEntry(int slotIndex)
	{
		ActionPaletteBank palette = GetActiveActionPalette();
		ActionPaletteEntry[] entries = palette.PageSelector == 0 ? palette.FrontEntries : palette.BackEntries;
		return entries[slotIndex];
	}

	internal void SetMoving(PlayerMovementState state, float speed)
	{
		if (MovementState != state)
		{
			MovementState = state;
			SelectAnimation(state);
		}
		Speed = speed;
	}

	internal void Stop()
	{
		Velocity = default;
		Speed = 0.0f;
		if (MovementState == PlayerMovementState.Standing)
			return;
		MovementState = PlayerMovementState.Standing;
		SelectAnimation(PlayerMovementState.Standing);
	}

	internal void SetTargetHeading(ushort heading) => TargetHeading = heading;

	internal void SetHeading(ushort heading) => Heading = heading;

	internal void CapturePreviousPosition() => PreviousPosition = Position;

	internal void MoveTo(Vector3 position) => Position = position;

	internal void ResetVelocity() => Velocity = default;

	internal void SetVelocity(Vector3 velocity) => Velocity = velocity;

	internal void RejectMovement()
	{
		Velocity = default;
		Speed = 0.0f;
		CollisionFlags |= PlayerCollisionFlags.Blocked;
		if (MovementState == PlayerMovementState.Running)
			StuckCounter++;
	}

	internal void ClearStuckCounter() => StuckCounter = 0;

	private void SelectAnimation(PlayerMovementState state)
	{
		PlayerAnimationClip? clip = _animations.Get(state);
		if (clip is not null && !ReferenceEquals(Animation.Clip, clip))
			Animation.Play(clip);
	}
}
