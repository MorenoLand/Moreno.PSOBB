using PsoBB.Game;
using PsoBB.Mathematics;

namespace PsoBB.Player;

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
