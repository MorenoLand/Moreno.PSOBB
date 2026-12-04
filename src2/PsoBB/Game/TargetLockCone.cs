using PsoBB.Mathematics;
using PsoBB.Player;

namespace PsoBB.Game;

/// <summary>
/// 20-byte weapon targeting range rule entry loaded from ItemPMT (<c>*[0x00A8DC94 + 28]</c>).
/// </summary>
/// <param name="Range">Primary reach / width float (<c>+0x00</c>).</param>
/// <param name="Offset">Radial center offset float (<c>+0x04</c>).</param>
/// <param name="HorizontalAngle">Horizontal half-cone angle in 16-bit turns (<c>+0x08</c>).</param>
/// <param name="VerticalAngle">Vertical half-cone angle in 16-bit turns (<c>+0x0C</c>).</param>
/// <param name="MaxTargets">Maximum target lock count (<c>+0x10</c>).</param>
public readonly record struct WeaponTargetingRule(
	float Range,
	float Offset,
	int HorizontalAngle,
	int VerticalAngle,
	int MaxTargets);

/// <summary>
/// 4-byte weapon targeting override entry scanned by <see cref="WeaponTargetingTable.LookupRule"/>.
/// </summary>
/// <param name="SubType">Weapon subtype byte (<c>+0xF3</c>).</param>
/// <param name="SubArgMatch">Required sub-arg byte (<c>+0xF4</c>), or <c>255</c> as wildcard.</param>
/// <param name="OverrideIndex">Zero-based index past the base 237 rules (<c>+4740</c> bytes).</param>
/// <param name="MatchAnyMode">Non-zero to match all attack actions; zero restricts to action <c>2</c> with <c>SpecialRangeFlag == 1</c>.</param>
public readonly record struct WeaponTargetingOverride(
	byte SubType,
	byte SubArgMatch,
	byte OverrideIndex,
	byte MatchAnyMode);

/// <summary>
/// Manages the ItemPMT weapon targeting range table anchored at <c>0x00A8DC94</c>.
/// </summary>
public sealed class WeaponTargetingTable
{
	/// <summary>Number of standard subtype rules stored before override entries (<c>0xED = 237</c>).</summary>
	public const int BaseRuleCount = 0xED;

	/// <summary>Gets the active global weapon targeting table instance (<c>0x00A8DC94</c>).</summary>
	[OriginalGlobal(0x00A8DC94)]
	public static WeaponTargetingTable Active { get; set; } = new();

	/// <summary>Gets or sets the base and override range rule table (<c>+0x1C</c>).</summary>
	public WeaponTargetingRule[] Rules { get; set; } = [new(15.0f, 0.0f, 0x2000, 0x2000, 1)];

	/// <summary>Gets or sets the override match descriptor list (<c>+0x58</c>).</summary>
	public WeaponTargetingOverride[] Overrides { get; set; } = [];

	/// <summary>Resets <see cref="Active"/> to a default empty rule table.</summary>
	public static void ResetGlobals() => Active = new();

	/// <summary>
	/// Looks up the 20-byte weapon targeting rule for <paramref name="weapon"/> and <paramref name="actionCategory"/> (<c>0x005E4BA8</c>).
	/// </summary>
	[Original(0x005E4BA8)]
	public WeaponTargetingRule LookupRule(int actionCategory, InventoryItemData? weapon, short comboAction)
	{
		if (weapon is null)
			return Rules[0];

		byte subType = weapon.SubType;
		if (subType >= BaseRuleCount)
		{
			byte fallbackPattern = weapon.GetFallbackTargetingPattern?.Invoke(actionCategory) ?? 0;
			return Rules[fallbackPattern];
		}

		byte subArg = weapon.SubArg;
		foreach (WeaponTargetingOverride ov in Overrides)
		{
			if (ov.SubType != subType)
				continue;
			if (ov.SubArgMatch != 255 && ov.SubArgMatch != subArg)
				continue;
			if (ov.MatchAnyMode == 1
				|| (ov.MatchAnyMode == 0 && comboAction == 2 && (weapon.GetSpecialRangeFlag?.Invoke(weapon) ?? 0) == 1))
			{
				return Rules[BaseRuleCount + ov.OverrideIndex];
			}
		}

		return Rules[subType];
	}
}

/// <summary>
/// One 8-byte candidate lock-on hit stored inside <see cref="TargetLockConeSlot.Candidates"/>.
/// </summary>
public struct TargetLockCandidate
{
	/// <summary>Matched entity identifier (<c>+0x00</c>).</summary>
	public ushort EntityId;

	/// <summary>Matched collider primitive index on the entity (<c>+0x02</c>).</summary>
	public ushort ColliderIndex;

	/// <summary>Planar squared distance from the cone origin (<c>+0x04</c>).</summary>
	public float DistanceSquared;
}

/// <summary>
/// Closest unrestricted target output populated by <see cref="TargetLockCone.EvaluateEntityForTargetCone"/> (<c>a4</c>).
/// </summary>
public struct NearestTargetProbeHit
{
	/// <summary>Matched collider index (<c>+0x00</c>).</summary>
	public int ColliderIndex;

	/// <summary>Matched entity identifier (<c>+0x06</c>).</summary>
	public ushort EntityId;

	/// <summary>Closest planar squared distance recorded (<c>+0x0C</c>).</summary>
	public float DistanceSquared;
}

/// <summary>
/// Represents one 292-byte player/actor target lock-on cone slot (<c>actor + 132 + 292 * slotIndex</c>).
/// </summary>
public sealed class TargetLockConeSlot
{
	/// <summary>Maximum matched candidates stored per cone slot.</summary>
	public const int MaxCandidates = 10;

	/// <summary>Active action category byte (<c>+0x00</c>).</summary>
	public byte ActionCategory { get; set; }

	/// <summary>Active sub-action or technique identifier byte (<c>+0x01</c>).</summary>
	public byte SubActionId { get; set; }

	/// <summary>Slot lock state flags (<c>+0x02</c>; bit <c>1</c> cleared on reconfigure).</summary>
	public ushort SlotFlags { get; set; }

	/// <summary>Maximum number of concurrent target locks (<c>+0x04</c>).</summary>
	public int MaxTargets { get; set; }

	/// <summary>Required collider entry bitmask (<c>+0x08</c>).</summary>
	public uint ColliderRequiredMask { get; set; }

	/// <summary>Excluded collider entry bitmask (<c>+0x0C</c>).</summary>
	public uint ColliderExcludedMask { get; set; }

	/// <summary>Required entity descriptor flags (<c>+0x10</c>).</summary>
	public uint EntityRequiredFlags { get; set; }

	/// <summary>Excluded entity descriptor flags (<c>+0x14</c>).</summary>
	public uint EntityExcludedFlags { get; set; }

	/// <summary>Highest squared distance currently stored among <see cref="Candidates"/> (<c>+0x18</c>).</summary>
	public float MaxMatchedDistanceSquared { get; set; }

	/// <summary>World-space cone origin (<c>+0x1C..+0x24</c>).</summary>
	public Vector3 Origin { get; set; }

	/// <summary>Outer reach radius from <see cref="Origin"/> (<c>+0x28</c>).</summary>
	public float OuterRadius { get; set; }

	/// <summary>Cosine of <see cref="HorizontalAngle"/> (<c>+0x2C</c>).</summary>
	public float CosHorizontalAngle { get; set; }

	/// <summary>Cosine of <see cref="VerticalAngle"/> (<c>+0x30</c>).</summary>
	public float CosVerticalAngle { get; set; }

	/// <summary>Horizontal half-cone angle in 16-bit turns (<c>+0x34</c>).</summary>
	public int HorizontalAngle { get; set; }

	/// <summary>Vertical half-cone angle in 16-bit turns (<c>+0x38</c>).</summary>
	public int VerticalAngle { get; set; }

	/// <summary>Inner radial back-offset (<c>+0x3C</c>).</summary>
	public float InnerRadius { get; set; }

	/// <summary>Active number of populated <see cref="Candidates"/> (<c>+0x40</c>).</summary>
	public int CandidateCount { get; set; }

	/// <summary>Candidate hit list (<c>+0x44</c>, 10 slots).</summary>
	public TargetLockCandidate[] Candidates { get; } = new TargetLockCandidate[MaxCandidates];

	/// <summary>Slot selection state / committed target count (<c>+0x9C</c>).</summary>
	public int StateCounter { get; set; }

	/// <summary>Number of committed locks in <see cref="CommittedTargets"/> (alias for <see cref="StateCounter"/> at <c>+0x9C</c>).</summary>
	public int CommittedCount
	{
		get => StateCounter;
		set => StateCounter = value;
	}

	/// <summary>Committed target lock entries plus trailing sentinel slot (<c>+0xA0..+0x120</c>, 11 entries).</summary>
	public TargetLockCommittedEntry[] CommittedTargets { get; } = new TargetLockCommittedEntry[MaxCandidates + 1];
}

/// <summary>
/// One 12-byte committed target lock entry stored inside <see cref="TargetLockConeSlot.CommittedTargets"/> (<c>+0xA0</c>).
/// </summary>
public struct TargetLockCommittedEntry
{
	/// <summary>Locked entity identifier (<c>+0x00</c>).</summary>
	public ushort EntityId;

	/// <summary>Locked collider primitive index (<c>+0x02</c>).</summary>
	public ushort ColliderIndex;

	/// <summary>Planar squared distance from the cone origin (<c>+0x04</c>).</summary>
	public float DistanceSquared;

	/// <summary>Commit flags (<c>+0x08</c>; bit 0 = newly locked marker candidate, bit 1 = suppressed/existing lock).</summary>
	public uint CommitFlags;
}

/// <summary>
/// Spawn descriptor passed when <see cref="TargetLockCone.CommitSlotLocks"/> creates a visual lock-on marker (<c>vtable 0xB45F30</c>).
/// </summary>
public readonly record struct TargetLockMarkerRequest(
	ushort PlayerSlot,
	ushort EntityId,
	ushort ColliderIndex,
	byte ActionCategory,
	byte SubActionId);

/// <summary>
/// 8-byte player slot / resolved player binding queried by <c>0x0069862C</c>.
/// </summary>
public sealed class PlayerSlotBinding
{
	/// <summary>Gets or sets the zero-based player slot index (<c>+0x00</c>).</summary>
	public ushort PlayerSlot { get; set; }

	/// <summary>Gets or sets the resolved player instance cached at <c>+0x04</c>.</summary>
	public PlayerCharacter? Player { get; set; }

	/// <summary>
	/// Resolves <see cref="PlayerSlot"/> via <see cref="PlayerCharacter.GetSlot"/> into <see cref="Player"/> (<c>0x0069862C</c>).
	/// </summary>
	/// <returns><see langword="true"/> when a live player occupies the slot; otherwise <see langword="false"/>.</returns>
	[Original(0x0069862C)]
	public bool TryResolve()
	{
		Player = PlayerCharacter.GetSlot(PlayerSlot);
		return Player is not null;
	}
}

/// <summary>
/// Per-player controller header passed to <see cref="TargetLockCone.UpdatePlayerTargetLockCones"/> (<c>+0x1C</c>).
/// </summary>
public sealed class PlayerTargetLockController
{
	/// <summary>Gets or sets the zero-based player slot index (<c>+0x1C</c>).</summary>
	public ushort PlayerSlot { get; set; }
}

/// <summary>
/// Manages a player's 14 target lock-on cone slots and active primary/auto-lock tracking (<c>+0x45C</c>).
/// </summary>
public sealed class PlayerTargetLockBank
{
	/// <summary>Total number of cone slots owned by each player lock bank.</summary>
	public const int SlotCount = 14;

	/// <summary>Empty entity / slot sentinel matching original <c>0xFFFF</c>.</summary>
	public const ushort InvalidId = 0xFFFF;

	/// <summary>Bank behavior flags (<c>+0x1C</c>; bit <c>0 = 0x1</c> disables rebuild, bit <c>1 = 0x2</c> forces commit bit 1).</summary>
	public uint BankFlags { get; set; }

	/// <summary>Owning player slot index (<c>+0x20</c>).</summary>
	public ushort PlayerSlot { get; set; }

	/// <summary>Number of priority-sorted action palette slots tracked by <c>0x007A1728</c> (<c>+0x24</c>).</summary>
	public int PriorityPairCount { get; set; }

	/// <summary>Priority/slot scratch array allocated by the player bank (<c>+0x28</c>).</summary>
	public (short Priority, short SlotIndex)[]? PriorityPairs { get; set; }

	/// <summary>The 14 ordered target lock cone slots (<c>+0x84</c>).</summary>
	public TargetLockConeSlot[] Slots { get; } = CreateSlots();

	/// <summary>Currently locked primary target action category (<c>+0x1088</c>).</summary>
	public byte PrimaryActionCategory { get; set; }

	/// <summary>Currently locked primary target sub-action / subtype (<c>+0x1089</c>).</summary>
	public byte PrimarySubActionId { get; set; }

	/// <summary>Currently locked primary target entity ID (<c>+0x108C</c>, <c>0xFFFF</c> when unlocked).</summary>
	public ushort PrimaryEntityId { get; set; } = InvalidId;

	/// <summary>Currently locked primary target collider index (<c>+0x108E</c>).</summary>
	public ushort PrimaryColliderIndex { get; set; }

	/// <summary>Previous tick's locked target action category (<c>+0x1090</c>).</summary>
	public byte PreviousActionCategory { get; set; }

	/// <summary>Previous tick's locked target sub-action (<c>+0x1091</c>).</summary>
	public byte PreviousSubActionId { get; set; }

	/// <summary>Previous tick's locked target entity ID (<c>+0x1094</c>).</summary>
	public ushort PreviousEntityId { get; set; } = InvalidId;

	/// <summary>Previous tick's locked target collider index (<c>+0x1096</c>).</summary>
	public ushort PreviousColliderIndex { get; set; }

	/// <summary>Forced / sticky auto-lock target entity ID (<c>+0x1098</c>, <c>0xFFFF</c> when unused).</summary>
	public ushort AutoLockEntityId { get; set; } = InvalidId;

	/// <summary>Forced / sticky auto-lock target collider index (<c>+0x109A</c>).</summary>
	public ushort AutoLockColliderIndex { get; set; }

	/// <summary>Nearest probe collider index cleared at frame start (<c>+0x10A0</c>).</summary>
	public int CurrentProbeColliderIndex { get; set; }

	/// <summary>Previous frame's probe target word (<c>+0x10A4</c>).</summary>
	public ushort PreviousLockWord { get; set; } = InvalidId;

	/// <summary>Current frame's probe target word (<c>+0x10A6</c>).</summary>
	public ushort CurrentLockWord { get; set; } = InvalidId;

	/// <summary>Previous frame's nearest probe squared distance (<c>+0x10A8</c>).</summary>
	public float PreviousLockDistanceSquared { get; set; }

	/// <summary>Current frame's nearest probe squared distance (<c>+0x10AC</c>).</summary>
	public float CurrentLockDistanceSquared { get; set; } = 640000.0f;

	/// <summary>Default single-cone fallback category (<c>+0x10B4</c>).</summary>
	public byte DefaultCategory { get; set; }

	/// <summary>Default single-cone fallback sub-action (<c>+0x10B5</c>).</summary>
	public byte DefaultSubAction { get; set; }

	/// <summary>Default single-cone fallback flags (<c>+0x10B6</c>; bit <c>0</c> disables override).</summary>
	public ushort DefaultConeFlags { get; set; }

	/// <summary>Optional callback invoked when a new visual lock marker task is spawned by <c>0x007A2548</c>.</summary>
	public Action<TargetLockMarkerRequest>? OnSpawnMarker { get; set; }

	internal NearestTargetProbeHit ToProbeHit() => new()
	{
		ColliderIndex = CurrentProbeColliderIndex,
		EntityId = CurrentLockWord,
		DistanceSquared = CurrentLockDistanceSquared,
	};

	internal void ApplyProbeHit(in NearestTargetProbeHit hit)
	{
		CurrentProbeColliderIndex = hit.ColliderIndex;
		CurrentLockWord = hit.EntityId;
		CurrentLockDistanceSquared = hit.DistanceSquared;
	}

	private static TargetLockConeSlot[] CreateSlots()
	{
		TargetLockConeSlot[] slots = new TargetLockConeSlot[SlotCount];
		for (int i = 0; i < slots.Length; i++)
			slots[i] = new TargetLockConeSlot();
		return slots;
	}
}

/// <summary>
/// Configures and evaluates spatial target-lock cones for weapons, techniques, traps, and target markers
/// (<c>0x007A19C0</c>, <c>0x007A21A4..0x007A2234</c>, <c>0x007A2B5C</c>, <c>0x00691570</c>).
/// </summary>
public static class TargetLockCone
{
	private const float DefaultUnarmedOuterRadius = 15.0f;
	private const float MegidForwardOffset = 50.0f;
	private const uint StandardExcludedEntityFlags = 264192u;
	private const uint ColliderMaskStandard = 0x8000u;
	private const uint ColliderMaskPvp = 40960u;
	private const uint ColliderExcludedWide = 0x30000u;
	private const uint ColliderExcludedSpecial = 0x3C000u;
	private const uint ColliderTargetMarkBit = 0x10000000u;
	private const uint BattleLosWallMask = 10400u;

	/// <summary>
	/// Returns the actor's target-cone override word (<c>+576</c> dwords = <c>+0x900</c>) (<c>0x00691570</c>).
	/// </summary>
	[Original(0x00691570)]
	public static int GetActorTargetConeOverride(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		return actor.TargetConeOverride;
	}

	/// <summary>
	/// Returns whether <paramref name="slot"/> matches <paramref name="category"/> and <paramref name="subAction"/> (<c>0x007A21A4</c>).
	/// </summary>
	[Original(0x007A21A4)]
	public static bool MatchesAction(TargetLockConeSlot slot, sbyte category, sbyte subAction)
	{
		ArgumentNullException.ThrowIfNull(slot);
		return unchecked((sbyte)slot.ActionCategory) == category && unchecked((sbyte)slot.SubActionId) == subAction;
	}

	/// <summary>
	/// Applies standard single/multi-target combat filter masks based on <see cref="CombatDamageActor.PvpStatusOverride"/> (<c>0x007A21D0</c>).
	/// </summary>
	[Original(0x007A21D0)]
	public static TargetLockConeSlot ApplyStandardFilters(CombatDamageActor actor, TargetLockConeSlot slot)
	{
		ArgumentNullException.ThrowIfNull(actor);
		ArgumentNullException.ThrowIfNull(slot);
		if (actor.PvpStatusOverride != 0)
		{
			slot.ColliderRequiredMask = ColliderMaskPvp;
			slot.EntityRequiredFlags = 0x70000000u;
		}
		else
		{
			slot.ColliderRequiredMask = ColliderMaskStandard;
			slot.EntityRequiredFlags = 0x60000000u;
		}
		return slot;
	}

	/// <summary>
	/// Applies ally/player fixed filter masks for support targeting such as Reverser/Anti (<c>0x007A2210</c>).
	/// </summary>
	[Original(0x007A2210)]
	public static TargetLockConeSlot ApplySupportPlayerFilters(CombatDamageActor? actor, TargetLockConeSlot slot)
	{
		_ = actor;
		ArgumentNullException.ThrowIfNull(slot);
		slot.ColliderRequiredMask = 0x2000u;
		slot.ColliderExcludedMask = 245760u;
		slot.EntityRequiredFlags = 2048u;
		slot.EntityExcludedFlags = 0xE0000000u;
		return slot;
	}

	/// <summary>
	/// Applies wide-area support / Resta / trap filter masks depending on <see cref="TechniqueStatCalculator.IsBattleModeActive"/> (<c>0x007A2234</c>).
	/// </summary>
	[Original(0x007A2234)]
	public static TargetLockConeSlot ApplyWideSupportFilters(CombatDamageActor actor, TargetLockConeSlot slot)
	{
		ArgumentNullException.ThrowIfNull(actor);
		ArgumentNullException.ThrowIfNull(slot);
		slot.ColliderRequiredMask = 0x2000u;
		slot.EntityRequiredFlags = 0x10000000u;
		slot.EntityExcludedFlags = 0xE0000800u;
		if (TechniqueStatCalculator.IsBattleModeActive())
		{
			_ = GetActorTargetConeOverride(actor);
			slot.ColliderExcludedMask = 1073938432u;
		}
		else
		{
			slot.ColliderExcludedMask = 196608u;
		}
		return slot;
	}

	/// <summary>
	/// Configures <paramref name="slots"/>[<paramref name="slotIndex"/>] for the specified attack, technique,
	/// trap, or marker rule (<c>0x007A19C0</c>).
	/// </summary>
	[Original(0x007A19C0)]
	public static void ConfigureTargetCone(
		CombatDamageActor? actor,
		TargetLockConeSlot[] slots,
		int slotIndex,
		short category,
		short subAction)
	{
		if (actor is null)
			return;

		ArgumentNullException.ThrowIfNull(slots);
		TargetLockConeSlot slot = slots[slotIndex];
		if (!MatchesAction(slot, unchecked((sbyte)category), unchecked((sbyte)subAction)))
		{
			slot.CandidateCount = 0;
			slot.StateCounter = 0;
		}

		slot.ActionCategory = unchecked((byte)category);
		slot.SubActionId = unchecked((byte)subAction);

		switch (category)
		{
			case 1:
				if (actor.ActionState != 3)
				{
					slot.ColliderRequiredMask = 0x20000u;
					slot.EntityRequiredFlags = 0xC0000000u;
					slot.SlotFlags &= unchecked((ushort)~1u);
					slot.EntityExcludedFlags = 0x30040800u;
					slot.MaxTargets = 1;
					slot.ColliderExcludedMask = 0x8000u;
					slot.Origin = actor.DefaultHitOrigin;
					slot.InnerRadius = 0.0f;
					slot.HorizontalAngle = 0x8000;
					slot.OuterRadius = DefaultUnarmedOuterRadius;
					slot.VerticalAngle = 0x8000;
					slot.CosHorizontalAngle = (float)FixedPointTrigonometry.Cosine(0x8000);
					slot.CosVerticalAngle = (float)FixedPointTrigonometry.Cosine(0x8000);
				}
				break;

			case 2:
			{
				InventoryItemData? weapon = PlayerStatusController.GetEquipmentSlot(actor.EquippedItems, 6u);
				WeaponTargetingRule rule = WeaponTargetingTable.Active.LookupRule(category, weapon, subAction);
				slot.SlotFlags &= unchecked((ushort)~1u);
				ApplyStandardFilters(actor, slot);
				slot.ColliderExcludedMask = 0u;
				slot.EntityExcludedFlags = StandardExcludedEntityFlags;
				slot.Origin = actor.DefaultHitOrigin;
				slot.InnerRadius = rule.Offset;
				slot.OuterRadius = rule.Offset + rule.Range;
				ApplyAnglePair(slot, rule.HorizontalAngle, rule.VerticalAngle);
				slot.MaxTargets = rule.MaxTargets;
				break;
			}

			case 3:
			{
				int effLevel = TechniqueStatCalculator.ResolveEffectiveTechniqueLevel(actor.TechniqueLevels, subAction);
				TechniqueStatBlock stats = TechniqueStatCalculator.CalculateStatsForEntity(subAction, effLevel, actor.EntityId);
				ApplyTechniqueGeometry(slot, stats);
				switch (subAction)
				{
					case 0:
					case 1:
					case 2:
					case 3:
					case 4:
					case 5:
					case 6:
					case 7:
					case 8:
					case 9:
					case 18:
						ApplyStandardFilters(actor, slot);
						slot.ColliderExcludedMask = 0u;
						slot.EntityExcludedFlags = StandardExcludedEntityFlags;
						slot.Origin = actor.DefaultHitOrigin;
						break;

					case 10:
					case 13:
					case 15:
					case 16:
						slot.Origin = actor.DefaultHitOrigin;
						ApplyWideSupportFilters(actor, slot);
						break;

					case 11:
					case 12:
						if (actor.PvpStatusOverride != 0)
						{
							slot.ColliderRequiredMask = ColliderMaskPvp;
							slot.EntityRequiredFlags = 0x30000000u;
						}
						else
						{
							slot.ColliderRequiredMask = ColliderMaskStandard;
							slot.EntityRequiredFlags = 0x20000000u;
						}
						slot.ColliderExcludedMask = ColliderExcludedWide;
						slot.EntityExcludedFlags = 0xC0040800u;
						slot.Origin = actor.DefaultHitOrigin;
						break;

					case 14:
						slot.ColliderRequiredMask = ColliderMaskStandard;
						slot.ColliderExcludedMask = 0u;
						slot.EntityRequiredFlags = 0x60000000u;
						slot.EntityExcludedFlags = StandardExcludedEntityFlags;
						slot.Origin = new Vector3(
							(float)(FixedPointTrigonometry.Sine(actor.Yaw) * MegidForwardOffset + actor.DefaultHitOrigin.X),
							actor.DefaultHitOrigin.Y,
							(float)(FixedPointTrigonometry.Cosine(actor.Yaw) * MegidForwardOffset + actor.DefaultHitOrigin.Z));
						break;

					case 17:
						slot.Origin = actor.DefaultHitOrigin;
						ApplySupportPlayerFilters(actor, slot);
						break;
				}
				break;
			}

			case 4:
				if (subAction == 10)
				{
					TechniqueStatBlock stats = TechniqueStatCalculator.CalculateStatsForEntity(15, 14, actor.EntityId);
					ApplyTechniqueGeometry(slot, stats);
					slot.Origin = actor.DefaultHitOrigin;
					ApplyWideSupportFilters(actor, slot);
				}
				else if (subAction == 9)
				{
					TechniqueStatBlock stats = TechniqueStatCalculator.CalculateStatsForEntity(17, 14, actor.EntityId);
					ApplyTechniqueGeometry(slot, stats);
					slot.Origin = actor.DefaultHitOrigin;
					ApplySupportPlayerFilters(actor, slot);
				}
				break;

			case 5:
			{
				TargetMarkerRule rule = TargetMarkerRegistry.GetRule(subAction);
				slot.SlotFlags &= unchecked((ushort)~1u);
				if (actor.PvpStatusOverride != 0)
				{
					slot.ColliderRequiredMask = ColliderMaskPvp;
					slot.EntityRequiredFlags = 0x30000000u;
				}
				else
				{
					slot.ColliderRequiredMask = ColliderMaskStandard;
					slot.EntityRequiredFlags = 0x20000000u;
				}
				slot.ColliderExcludedMask = 0u;
				slot.EntityExcludedFlags = 0xD0040800u;
				slot.InnerRadius = rule.Param0C;
				slot.OuterRadius = rule.Param0C + rule.Param08;
				ApplyAnglePair(slot, (int)rule.AngleLimit18, (int)rule.AngleLimit1C);
				if ((uint)subAction <= 5u)
				{
					slot.Origin = actor.DefaultHitOrigin;
					slot.MaxTargets = 10;
				}
				break;
			}
		}
	}

	/// <summary>
	/// Evaluates all collider entries of <paramref name="candidate"/> against <paramref name="slot"/>,
	/// recording matching lock candidates and tracking the closest unrestricted hit (<c>0x007A2B5C</c>).
	/// </summary>
	[Original(0x007A2B5C)]
	public static bool EvaluateEntityForTargetCone(
		TargetLockConeSlot slot,
		FieldEntityEntry? candidate,
		FieldEntityEntry? attacker,
		ref NearestTargetProbeHit nearestHit)
	{
		ArgumentNullException.ThrowIfNull(slot);
		if (attacker is null || candidate is null || candidate.EntityId == attacker.EntityId)
			return false;

		if (!TechniqueStatCalculator.IsBattleModeActive())
		{
			int candTeam = FieldEntityRegistry.GetTeamAffiliation(candidate);
			if (candTeam != FieldEntityRegistry.GetTeamAffiliation(attacker)
				&& (candidate.Flags & 0x60000000u) == 0x20000000u
				&& candTeam != -1)
			{
				return false;
			}
		}

		if ((attacker.Flags & 0xA00u) != 0)
			return false;

		EntityColliderState? candState = candidate.ColliderState;
		EntityColliderEntry[]? candEntries = candState?.Entries;
		if (candEntries is null || !(candState!.OwnerTask?.AllParentsUnqueuedForDestruction() ?? true))
			return false;

		if ((candidate.Flags & slot.EntityRequiredFlags) == 0 || (candidate.Flags & slot.EntityExcludedFlags) != 0)
			return false;

		int entryCount = candState.EntryCount;
		if (entryCount <= 0)
			return false;

		bool anyMatched = false;
		int attYaw = attacker.RotationY;

		for (int i = 0; i < entryCount; i++)
		{
			EntityColliderEntry entry = candEntries[i];
			entry.Field18 &= ~ColliderTargetMarkBit;
			EntityColliderSet.ClearRuntimeHandleMaskBit(candState, i, attacker.EntityId);

			uint entryFlags = entry.Field18;
			if ((entryFlags & 1u) == 0
				|| (entryFlags & slot.ColliderRequiredMask) == 0
				|| (entryFlags & slot.ColliderExcludedMask) != 0)
			{
				continue;
			}

			float distSq = (float)slot.Origin.PlanarDistanceSquared(entry.WorldCenter);
			if ((entryFlags & 0x22000u) == 0 && distSq < nearestHit.DistanceSquared)
			{
				nearestHit.DistanceSquared = distSq;
				nearestHit.EntityId = candidate.EntityId;
				nearestHit.ColliderIndex = i;
			}

			float combinedReach = BitConverter.UInt32BitsToSingle(entry.Field0C) + slot.OuterRadius;
			if (combinedReach * combinedReach < distSq)
				continue;

			if (TechniqueStatCalculator.IsBattleModeActive()
				&& (entryFlags & 0xA000u) != 0
				&& attacker.ColliderState?.Entries is { Length: > 0 } attEntries
				&& GroundCollisionTracer.TraceSegment(attEntries[0].WorldCenter, entry.WorldCenter, BattleLosWallMask) is not null)
			{
				continue;
			}

			if (slot.VerticalAngle != 0x4000
				|| slot.Origin.X != entry.WorldCenter.X
				|| slot.Origin.Z != entry.WorldCenter.Z)
			{
				if (!IsInsideConeAngles(slot, entry.WorldCenter, attacker, attYaw))
					continue;
			}

			RecordMatchedCandidate(slot, candidate.EntityId, (ushort)i, distSq);
			anyMatched = true;
		}

		return anyMatched;
	}

	private static void ApplyTechniqueGeometry(TargetLockConeSlot slot, TechniqueStatBlock stats)
	{
		slot.SlotFlags &= unchecked((ushort)~1u);
		slot.InnerRadius = stats.AuxParam;
		slot.OuterRadius = stats.AuxParam + stats.Power;
		ApplyAnglePair(slot, stats.Angle, stats.SpreadAngle);
		slot.MaxTargets = unchecked((sbyte)stats.MultiTargetFlag);
	}

	private static void ApplyAnglePair(TargetLockConeSlot slot, int horizontalAngle, int verticalAngle)
	{
		slot.HorizontalAngle = horizontalAngle;
		slot.VerticalAngle = verticalAngle;
		slot.CosHorizontalAngle = (float)FixedPointTrigonometry.Cosine(horizontalAngle);
		slot.CosVerticalAngle = (float)FixedPointTrigonometry.Cosine(verticalAngle);
	}

	private static bool IsInsideConeAngles(
		TargetLockConeSlot slot,
		Vector3 targetCenter,
		FieldEntityEntry attacker,
		int attYaw)
	{
		float cosH = slot.CosHorizontalAngle;
		float inner = slot.InnerRadius;
		Vector3 refOrigin = inner == 0.0f
			? slot.Origin
			: new Vector3(
				(float)(FixedPointTrigonometry.Sine(attYaw + 0x8000) * inner + slot.Origin.X),
				slot.Origin.Y,
				(float)(FixedPointTrigonometry.Cosine(attYaw + 0x8000) * inner + slot.Origin.Z));

		if (cosH > -1.0f && cosH < 1.0f)
		{
			Vector3 forward = new(
				(float)FixedPointTrigonometry.Sine(attYaw),
				0.0f,
				(float)FixedPointTrigonometry.Cosine(attYaw));
			Vector3 toTarget = new(targetCenter.X - refOrigin.X, 0.0f, targetCenter.Z - refOrigin.Z);
			CombatActorLocomotion.NormalizeSafe(ref toTarget);
			if (Vector3.Dot(forward, toTarget) < cosH)
				return false;

			if (inner != 0.0f)
			{
				Vector3 fromAttacker = new(
					targetCenter.X - attacker.Position.X,
					0.0f,
					targetCenter.Z - attacker.Position.Z);
				CombatActorLocomotion.NormalizeSafe(ref fromAttacker);
				if (Vector3.Dot(forward, fromAttacker) < 0.0f)
					return false;
			}
		}

		float cosV = slot.CosVerticalAngle;
		if (cosV > -1.0f && cosV < 1.0f)
		{
			Vector3 planar = new(targetCenter.X - refOrigin.X, 0.0f, targetCenter.Z - refOrigin.Z);
			Vector3 spatial = new(planar.X, targetCenter.Y - slot.Origin.Y, planar.Z);
			CombatActorLocomotion.NormalizeSafe(ref planar);
			CombatActorLocomotion.NormalizeSafe(ref spatial);
			if (Vector3.Dot(planar, spatial) < cosV)
				return false;
		}

		return true;
	}

	private static void RecordMatchedCandidate(TargetLockConeSlot slot, ushort entityId, ushort colliderIndex, float distSq)
	{
		float maxSq = slot.MaxMatchedDistanceSquared;
		if (maxSq < distSq)
		{
			maxSq = distSq;
			slot.MaxMatchedDistanceSquared = distSq;
		}

		int writeIndex = 0;
		int count = slot.CandidateCount;
		if (count < TargetLockConeSlot.MaxCandidates)
		{
			writeIndex = count;
			slot.CandidateCount = count + 1;
		}
		else
		{
			int idx = 0;
			while (idx <= count && idx < TargetLockConeSlot.MaxCandidates)
			{
				if (maxSq == slot.Candidates[idx].DistanceSquared)
				{
					slot.MaxMatchedDistanceSquared = distSq;
					writeIndex = idx;
					break;
				}
				idx++;
			}
		}

		slot.Candidates[writeIndex] = new TargetLockCandidate
		{
			EntityId = entityId,
			ColliderIndex = colliderIndex,
			DistanceSquared = distSq,
		};
	}

	/// <summary>
	/// Sorts <paramref name="candidates"/>[<paramref name="low"/>..<paramref name="high"/>] in ascending
	/// <see cref="TargetLockCandidate.DistanceSquared"/> order using in-place Hoare/Lomuto quicksort (<c>0x007A2A1C</c>).
	/// </summary>
	[Original(0x007A2A1C)]
	public static void SortCandidatesRange(TargetLockCandidate[] candidates, int low, int high)
	{
		ArgumentNullException.ThrowIfNull(candidates);
		while (low < high)
		{
			float pivot = candidates[high].DistanceSquared;
			int left = low - 1;
			int right = high;
			while (true)
			{
				do
				{
					left++;
				}
				while (candidates[left].DistanceSquared < pivot);

				do
				{
					right--;
				}
				while (left < right && candidates[right].DistanceSquared > pivot);

				if (left >= right)
					break;

				(candidates[left], candidates[right]) = (candidates[right], candidates[left]);
			}

			(candidates[left], candidates[high]) = (candidates[high], candidates[left]);
			SortCandidatesRange(candidates, low, left - 1);
			low = left + 1;
		}
	}

	/// <summary>
	/// Commits sorted candidates for <paramref name="slotIndex"/> in <paramref name="bank"/>,
	/// updating primary target tracking, collider lock masks, and marker requests (<c>0x007A2548</c>).
	/// </summary>
	[Original(0x007A2548)]
	public static void CommitSlotLocks(PlayerTargetLockBank bank, int slotIndex)
	{
		ArgumentNullException.ThrowIfNull(bank);
		TargetLockConeSlot slot = bank.Slots[slotIndex];
		int candidateCount = slot.CandidateCount;
		int committedCount = 0;

		for (int i = 0; i < candidateCount; i++)
		{
			TargetLockCandidate candidate = slot.Candidates[i];
			if (candidate.EntityId == PlayerTargetLockBank.InvalidId)
				continue;

			if (FieldEntityRegistry.FindById(candidate.EntityId) is not FieldEntityEntry entity
				|| entity.ColliderState is not { Entries: { } entries } colliderState)
			{
				continue;
			}

			if (committedCount >= slot.MaxTargets)
				break;

			int commitMode = ResolveCommitMode(bank, slot, candidate);
			if (commitMode == 0)
				continue;

			if (slot.ActionCategory == 1)
			{
				if (commitMode == 1)
					continue;

				slot.SubActionId = entity.TargetSubType;
			}

			ref TargetLockCommittedEntry committed = ref slot.CommittedTargets[committedCount];
			committed.EntityId = candidate.EntityId;
			committed.DistanceSquared = candidate.DistanceSquared;
			committed.ColliderIndex = candidate.ColliderIndex;

			uint flags = committed.CommitFlags & ~2u;
			bool hasMaskBit = EntityColliderSet.HasRuntimeHandleMaskBit(colliderState, candidate.ColliderIndex, bank.PlayerSlot);
			if ((bank.BankFlags & 2u) != 0
				|| hasMaskBit
				|| (entries[candidate.ColliderIndex].Field18 & 0x08000000u) != 0)
			{
				flags |= 2u;
			}

			if (commitMode == 1)
			{
				flags &= ~1u;
				committed.CommitFlags = flags;
			}
			else
			{
				flags |= 1u;
				committed.CommitFlags = flags;
				if (!hasMaskBit)
				{
					bank.PrimaryEntityId = candidate.EntityId;
					bank.PrimaryActionCategory = slot.ActionCategory;
					bank.PrimarySubActionId = slot.SubActionId;
					bank.PrimaryColliderIndex = candidate.ColliderIndex;

					bool sameAsPreviousPrimary =
						candidate.EntityId == bank.PreviousEntityId
						&& slot.ActionCategory == bank.PreviousActionCategory
						&& slot.SubActionId == bank.PreviousSubActionId;
					if (!sameAsPreviousPrimary && (flags & 2u) == 0)
					{
						bank.OnSpawnMarker?.Invoke(new TargetLockMarkerRequest(
							bank.PlayerSlot,
							candidate.EntityId,
							candidate.ColliderIndex,
							slot.ActionCategory,
							slot.SubActionId));
					}
				}
			}

			entries[candidate.ColliderIndex].Field18 |= ColliderTargetMarkBit;
			EntityColliderSet.SetRuntimeHandleMaskBit(colliderState, candidate.ColliderIndex, bank.PlayerSlot);
			committedCount++;
		}

		slot.CommittedCount = committedCount;
		slot.CommittedTargets[committedCount].EntityId = PlayerTargetLockBank.InvalidId;
	}

	/// <summary>
	/// Resolves the active player in <paramref name="binding"/>, sorts and commits all 14 target-lock
	/// cone slots on their lock bank, rolls probe history forward, and resets candidate lists (<c>0x007A2290</c>).
	/// </summary>
	[Original(0x007A2290)]
	public static void SortAndCommitAllSlots(PlayerSlotBinding binding)
	{
		ArgumentNullException.ThrowIfNull(binding);
		if (!binding.TryResolve())
			return;

		PlayerTargetLockBank? bank = binding.Player?.TargetLockBank;
		if (bank is null)
			return;

		for (int i = 0; i < PlayerTargetLockBank.SlotCount; i++)
		{
			TargetLockConeSlot slot = bank.Slots[i];
			if ((slot.SlotFlags & 1) == 0 && slot.CandidateCount > 1)
				SortCandidatesRange(slot.Candidates, 0, slot.CandidateCount - 1);

			CommitSlotLocks(bank, i);
		}

		bank.PreviousLockWord = bank.CurrentLockWord;
		bank.PreviousLockDistanceSquared = bank.CurrentLockDistanceSquared;

		for (int i = 0; i < PlayerTargetLockBank.SlotCount; i++)
		{
			TargetLockConeSlot slot = bank.Slots[i];
			slot.CandidateCount = 0;
			slot.MaxMatchedDistanceSquared = 0.0f;
			for (int j = 0; j < TargetLockConeSlot.MaxCandidates; j++)
			{
				slot.Candidates[j] = new TargetLockCandidate
				{
					EntityId = PlayerTargetLockBank.InvalidId,
					ColliderIndex = slot.Candidates[j].ColliderIndex,
					DistanceSquared = 0.0f,
				};
			}
		}
	}

	private static int ResolveCommitMode(PlayerTargetLockBank bank, TargetLockConeSlot slot, TargetLockCandidate candidate)
	{
		if (bank.AutoLockEntityId != PlayerTargetLockBank.InvalidId
			&& (candidate.EntityId != bank.AutoLockEntityId || candidate.ColliderIndex != bank.AutoLockColliderIndex))
		{
			return slot.MaxTargets <= 1 ? 0 : 1;
		}

		return bank.PrimaryEntityId != PlayerTargetLockBank.InvalidId ? 1 : 2;
	}

	/// <summary>
	/// Evaluates <paramref name="candidate"/> against all active cone slots across party slots <c>0..3</c> (<c>0x006946A8</c>).
	/// </summary>
	/// <param name="candidate">Candidate spatial entity to test against each player's enabled cone slots.</param>
	[Original(0x006946A8)]
	public static void BroadcastTargetProbe(FieldEntityEntry? candidate)
	{
		if (candidate is null)
			return;

		for (int slotIdx = 0; slotIdx < 4; slotIdx++)
		{
			PlayerCharacter? player = PlayerCharacter.Slots[slotIdx];
			PlayerTargetLockBank? bank = player?.TargetLockBank;
			if (player is null || bank is null)
				continue;

			NearestTargetProbeHit probe = bank.ToProbeHit();
			for (int i = 0; i < PlayerTargetLockBank.SlotCount; i++)
			{
				TargetLockConeSlot cone = bank.Slots[i];
				if ((cone.SlotFlags & 1u) == 0)
					EvaluateEntityForTargetCone(cone, candidate, player.EntityEntry, ref probe);
			}
			bank.ApplyProbeHit(in probe);
		}
	}

	/// <summary>
	/// Scores and sorts active palette slots and reconfigures target-lock cone slots on <paramref name="bank"/> (<c>0x007A1728</c>).
	/// </summary>
	/// <param name="bank">Player target lock-on cone bank to configure.</param>
	[Original(0x007A1728)]
	public static void RebuildActionPaletteCones(PlayerTargetLockBank bank)
	{
		ArgumentNullException.ThrowIfNull(bank);
		if ((bank.BankFlags & 1u) != 0 || Rendering.FieldCameraController.CutsceneCameraActive != 0)
			return;

		PlayerCharacter? player = PlayerCharacter.GetSlot(bank.PlayerSlot);
		CombatDamageActor? actor = player is null ? null : ResolveCombatActor(player);

		if (player is not null && player.IsTargetLockSuppressed() && (bank.DefaultConeFlags & 1u) == 0)
		{
			byte defaultCat = bank.DefaultCategory;
			byte defaultSub = bank.DefaultSubAction;
			if (PlayerItemHotbar.IsActiveGameplayOperationMode()
				|| (PlayerCharacter.IsOperationModeCategory13Active() && defaultCat == 4 && defaultSub == 0x0A))
			{
				ConfigureTargetCone(actor, bank.Slots, 0, defaultCat, defaultSub);
			}
			return;
		}

		int pairCount = bank.PriorityPairCount;
		(short Priority, short SlotIndex)[]? pairs = bank.PriorityPairs;
		if (player is null)
			return;

		if (pairCount > 0 && pairs is not null)
		{
			for (int i = 0; i < pairCount; i++)
			{
				byte cat = player.GetPaletteSlotCategory(i);
				byte sub = player.GetPaletteSlotSubAction(i);
				short priority = ComputePaletteSlotPriority(player, i, cat, sub);
				pairs[i] = (priority, (short)i);
			}

			for (int end = pairCount - 1; end > 0; end--)
			{
				for (int j = 0; j < end; j++)
				{
					if (pairs[j].Priority > pairs[j + 1].Priority)
						(pairs[j], pairs[j + 1]) = (pairs[j + 1], pairs[j]);
				}
			}
		}

		if (pairs is null)
			return;

		int activeConeIndex = 0;
		for (int i = 0; i < pairCount; i++)
		{
			if (pairs[i].Priority == 0)
				continue;

			int slotIndex = pairs[i].SlotIndex;
			ConfigureTargetCone(
				actor,
				bank.Slots,
				activeConeIndex,
				player.GetPaletteSlotCategory(slotIndex),
				player.GetPaletteSlotSubAction(slotIndex));
			activeConeIndex++;
		}
	}

	/// <summary>
	/// Resets per-frame target-lock state for <paramref name="controller"/>'s player, rebuilds active cones,
	/// and broadcasts lock probing across active party members (<c>0x007A1548</c>).
	/// </summary>
	/// <param name="controller">Player lock controller identifying the target player slot (<c>+0x1C</c>).</param>
	[Original(0x007A1548)]
	public static void UpdatePlayerTargetLockCones(PlayerTargetLockController controller)
	{
		ArgumentNullException.ThrowIfNull(controller);
		PlayerCharacter? player = PlayerCharacter.GetSlot(controller.PlayerSlot);
		PlayerTargetLockBank? bank = player?.TargetLockBank;
		if (player is null || bank is null)
			return;

		bank.CurrentProbeColliderIndex = 0;
		bank.PreviousActionCategory = bank.PrimaryActionCategory;
		bank.PreviousSubActionId = bank.PrimarySubActionId;
		bank.PreviousLockDistanceSquared = 0.0f;
		bank.PreviousLockWord = PlayerTargetLockBank.InvalidId;
		bank.CurrentLockDistanceSquared = 640000.0f;
		bank.CurrentLockWord = PlayerTargetLockBank.InvalidId;
		bank.PreviousEntityId = bank.PrimaryEntityId;
		bank.PreviousColliderIndex = bank.PrimaryColliderIndex;
		bank.PrimaryEntityId = PlayerTargetLockBank.InvalidId;

		for (int i = 0; i < PlayerTargetLockBank.SlotCount; i++)
			bank.Slots[i].SlotFlags |= 1;

		RebuildActionPaletteCones(bank);

		if (SceneManager.GetCurrentScene() != 0x0Bu)
		{
			BroadcastTargetProbe(player.EntityEntry);
			return;
		}

		for (int i = 0; i < PlayerCharacter.MaximumSlots; i++)
		{
			PlayerCharacter? slotPlayer = PlayerCharacter.Slots[i];
			if (slotPlayer is not null && !slotPlayer.HasForceLockoutEffect())
				BroadcastTargetProbe(slotPlayer.EntityEntry);
		}
	}

	private static short ComputePaletteSlotPriority(PlayerCharacter player, int slotIndex, byte category, byte subAction)
	{
		switch (category)
		{
			case 1:
				return player.IsPaletteSlotEnabled(0) ? (short)1 : (short)0;

			case 2:
				return player.CanExecutePaletteAction(subAction) ? (short)2 : (short)0;

			case 3:
				return player.CanUsePaletteTechnique(subAction)
					? TechniqueStatCalculator.PaletteTechniquePriorities[subAction]
					: (short)0;

			case 4:
				return player.IsPaletteSlotEnabled(slotIndex)
					&& PlayerItemHotbar.IsActiveGameplayOperationMode()
					&& (player.CombatStateFlags & 0x43001Eu) != 0
					&& (subAction == 9 || subAction == 10)
					? (short)15
					: (short)0;

			case 5:
				return unchecked((sbyte)(subAction + 3));

			default:
				return 0;
		}
	}

	private static CombatDamageActor ResolveCombatActor(PlayerCharacter player)
	{
		if (player.CombatActor is { } existing)
			return existing;

		CombatDamageActor actor = new()
		{
			EntityId = (ushort)player.PlayerIndex,
			ActionState = player.ActionId,
			DefaultHitOrigin = player.Position,
		};
		Array.Copy(player.EquippedItems, actor.EquippedItems, player.EquippedItems.Length);
		Array.Copy(player.TechniqueLevels.LearnedLevels, actor.TechniqueLevels.LearnedLevels, TechniqueStatCalculator.TechniqueCount);
		Array.Copy(player.TechniqueLevels.ClassMaxLevels, actor.TechniqueLevels.ClassMaxLevels, TechniqueStatCalculator.TechniqueCount);
		Array.Copy(player.TechniqueLevels.BoostedLevels, actor.TechniqueLevels.BoostedLevels, TechniqueStatCalculator.TechniqueCount);
		return actor;
	}
}
