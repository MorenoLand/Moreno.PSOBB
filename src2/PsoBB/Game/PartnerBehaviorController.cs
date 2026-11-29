using System.Buffers.Binary;
using PsoBB.Crt;
using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scene;

namespace PsoBB.Game;

/// <summary>
/// Custom per-action partner dialogue override slot table (<c>0x00AAD580</c>).
/// </summary>
public sealed class PartnerDialogueOverrideTable
{
	/// <summary>Number of tracked action groups (<c>0..3</c>).</summary>
	public const int ActionGroupCount = 4;

	/// <summary>Number of per-action entity override entries (<c>6</c>).</summary>
	public const int EntriesPerAction = 6;

	/// <summary>Gets the 4x6 entity ID keys checked by <c>0x007B4570</c> (<c>0x00AAD598</c>).</summary>
	public int[,] EntityIds { get; } = new int[ActionGroupCount, EntriesPerAction];

	/// <summary>Gets the 4x6 dialogue text overrides returned by <c>0x007B4570</c> (<c>0x00AAD580</c>).</summary>
	public string?[,] Messages { get; } = new string?[ActionGroupCount, EntriesPerAction];

	/// <summary>Clears all entity keys and override messages.</summary>
	public void Clear()
	{
		Array.Clear(EntityIds);
		Array.Clear(Messages);
	}
}

/// <summary>
/// High-level partner/NPC AI state machine, support triage, melee/technique combat execution,
/// and per-frame orchestration (<c>0x007AEFD4</c>, <c>0x007B00BC..0x007B0FDC</c>, <c>0x007B2764..0x007B34E8</c>).
/// </summary>
public static class PartnerBehaviorController
{
	private const uint NavFlagActionDirty = 0x00000004u;
	private const uint NavFlagArrived = 0x00000008u;
	private const uint NavFlagCombatApproach = 0x00000010u;
	private const uint NavFlagFollowActive = 0x00000020u;
	private const uint NavFlagTargetStalled = 0x00000040u;
	private const uint NavFlagForceResetAnchor = 0x00000080u;
	private const uint NavFlagTargetReachable = 0x00000100u;
	private const uint NavFlagSupportRequested = 0x00000200u;
	private const uint NavFlagCombatHold = 0x00001000u;
	private const uint NavFlagForceAttack = 0x00002000u;
	private const uint NavFlagFastDecision = 0x00008000u;

	private const int ActionIdleFollow = 0;
	private const int ActionCombatAdvance = 1;
	private const int ActionCastTech = 3;
	private const int ActionKoDowned = 4;
	private const int ActionKoExtended = 5;
	private const int ActionTargetBlocked = 8;
	private const int ActionIdleChat = 11;
	private const int ActionComboRecovery = 13;
	private const int ActionIdleReady = 19;
	private const int ActionSupportWait = 20;
	private const int ActionNeutralDone = 25;

	private static readonly int[] AttackTechniqueIds = [0, 1, 3, 4, 6, 8];

	/// <summary>Gets or sets the dialogue suppression flag word at <c>0x00AAD64C</c> (bit <c>0x02</c> suppresses bubbles).</summary>
	[OriginalGlobal(0x00AAD64C)]
	public static int DialogueSuppressionFlags { get; set; }

	/// <summary>Gets the four player-slot warp state integers checked at <c>0x00A90420</c>.</summary>
	[OriginalGlobal(0x00A90420)]
	public static int[] WarpOverlayStates { get; } = new int[4];

	/// <summary>Gets the dynamic dialogue override table checked by <c>0x007B4570</c> (<c>0x00AAD580</c>).</summary>
	[OriginalGlobal(0x00AAD580)]
	public static PartnerDialogueOverrideTable DialogueOverrides { get; } = new();

	/// <summary>Gets the default per-action dialogue messages table (<c>0x00AACAE0</c>).</summary>
	[OriginalGlobal(0x00AACAE0)]
	public static string?[] DefaultActionMessages { get; } = new string?[32];

	/// <summary>Gets or sets the optional UI dialogue bubble handler invoked by <c>0x007184F8</c>.</summary>
	[OriginalGlobal(0x00A98478)]
	public static Action<ushort, string, uint>? DialogueBubbleHandler { get; set; }

	/// <summary>Resets controller-owned global state for deterministic unit tests.</summary>
	public static void ResetGlobals()
	{
		DialogueSuppressionFlags = 0;
		Array.Clear(WarpOverlayStates);
		DialogueOverrides.Clear();
		Array.Clear(DefaultActionMessages);
		DialogueBubbleHandler = null;
	}

	/// <summary>
	/// Returns whether any party slot (<c>0..3</c>) matching <see cref="MapEventStateRegistry.ActiveArea"/> has warp state <c>2</c> (<c>0x0067E408</c>).
	/// </summary>
	/// <returns><see langword="true"/> when a local player slot is mid-warp; otherwise <see langword="false"/>.</returns>
	[Original(0x0067E408)]
	public static bool IsLocalSlotInActiveWarp()
	{
		int activeArea = MapEventStateRegistry.CurrentAreaId;
		for (int slot = 0; slot < 4; slot++)
		{
			PlayerCharacter? player = PlayerCharacter.GetSlot(slot);
			if (player is null || player.MapId != activeArea)
				continue;

			int warpState = WarpOverlayStates[slot];
			if (warpState == 2)
				return true;
		}

		return false;
	}

	/// <summary>
	/// Looks up an entity-specific dialogue override message for <paramref name="actionId"/> (<c>0..3</c>) (<c>0x007B4570</c>).
	/// </summary>
	/// <param name="actionId">Partner dialogue action category (<c>0..3</c>).</param>
	/// <param name="entityId">16-bit target entity identifier.</param>
	/// <returns>The matching override string, or <see langword="null"/> when absent.</returns>
	[Original(0x007B4570)]
	public static string? ResolveCustomDialogueOverride(int actionId, ushort entityId)
	{
		uint group = (uint)actionId;
		if (group >= PartnerDialogueOverrideTable.ActionGroupCount)
			return null;

		for (int i = 0; i < PartnerDialogueOverrideTable.EntriesPerAction; i++)
		{
			if (DialogueOverrides.EntityIds[group, i] == entityId)
				return DialogueOverrides.Messages[group, i];
		}

		return null;
	}

	/// <summary>
	/// Emits any pending partner dialogue speech bubble and saturates long action timers at <c>0x19</c> (<c>0x007B2A30</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B2A30)]
	public static void ProcessActionDialogueSpeech(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		if (state.ActionId >= ActionNeutralDone)
		{
			state.ActionId = ActionNeutralDone;
			state.NavigationFlags &= ~NavFlagActionDirty;
			return;
		}

		if (IsLocalSlotInActiveWarp())
			return;

		ushort entityId = state.Owner?.Entity?.EntityId ?? ushort.MaxValue;
		if (entityId != ushort.MaxValue)
		{
			string? message = ResolveCustomDialogueOverride(state.ActionId, entityId);
			if (!string.IsNullOrEmpty(message))
				DialogueBubbleHandler?.Invoke(entityId, message, 0x1Bu);
			else if ((uint)state.ActionId < (uint)DefaultActionMessages.Length
				&& !string.IsNullOrEmpty(DefaultActionMessages[state.ActionId]))
				DialogueBubbleHandler?.Invoke(entityId, DefaultActionMessages[state.ActionId]!, 0x1Bu);
		}

		state.NavigationFlags &= ~NavFlagActionDirty;
		if (state.ActionTimer >= 0x190)
		{
			state.ActionId = ActionNeutralDone;
			state.ActionTimer = 0;
		}
	}

	/// <summary>
	/// Initializes <see cref="PartnerFollowState.ChasePosition"/> (<c>+18</c> on Z) and <see cref="PartnerFollowState.Destination"/>
	/// from <see cref="PartnerFollowState.Target"/> (<c>0x007B3458</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B3458)]
	public static void InitializeChaseOrigin(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		FieldEntityEntry? targetEntity = ResolveActorEntity(state.Target);
		if (targetEntity is null)
			return;

		Vector3 pos = targetEntity.Position;
		state.ChasePosition = new Vector3(pos.X, pos.Y, pos.Z + 18.0f);
		state.Destination = pos;
	}

	/// <summary>
	/// Clears per-frame state and auxiliary bitmasks on owner and target, initializing anchor positions on first run (<c>0x007B34E8</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B34E8)]
	public static void BeginFrameTick(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		if (state.Target is { } target)
		{
			target.StateFlags = 0;
			target.AuxiliaryFlags = 0;
		}

		if (state.Owner is { } owner)
		{
			owner.StateFlags = 0;
			owner.AuxiliaryFlags = 0;
		}

		if (state.Initialized == 0)
		{
			InitializeChaseOrigin(state);
			state.Initialized = 1;
		}
	}

	/// <summary>
	/// Resolves <see cref="PartnerFollowActor.Character"/> for <see cref="PartnerFollowActor.ClientIndex"/> and returns whether the actor
	/// slot is absent or queued for destruction (<c>0x007AF174</c>).
	/// </summary>
	/// <param name="actor">Partner or target actor wrapper.</param>
	/// <returns><see langword="true"/> when invalid or destroying; otherwise <see langword="false"/>.</returns>
	[Original(0x007AF174)]
	public static bool IsActorMissingOrDestroyed(PartnerFollowActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		PlayerCharacter? slot = PlayerCharacter.GetSlot(actor.ClientIndex);
		actor.Character = slot;
		if (slot is null)
			return true;

		Tasks.GameTask? task = slot.OwnerTask ?? slot.EntityEntry?.Target as Tasks.GameTask;
		return task is not null && !task.AllParentsUnqueuedForDestruction();
	}

	/// <summary>
	/// Evaluates target tether range, detects when an engaged threat leaves <see cref="PartnerFollowState.MaxChaseRadius"/>,
	/// and controls <see cref="NavFlagTargetReachable"/> (<c>0x100</c>) (<c>0x007B0754</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	/// <returns><see langword="true"/> when combat engagement should continue; otherwise <see langword="false"/>.</returns>
	[Original(0x007B0754)]
	public static bool EvaluateEngagementRange(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");
		PartnerFollowActor target = state.Target ?? throw new InvalidOperationException("Target actor is required.");

		float tetherSq = state.TetherRadius * state.TetherRadius;
		if ((target.StateFlags & 0x02u) != 0)
		{
			state.NavigationFlags &= ~NavFlagTargetReachable;
			return false;
		}

		if ((owner.AuxiliaryFlags & 0x08u) != 0)
		{
			state.NavigationFlags |= NavFlagTargetReachable;
			return true;
		}

		if (state.PlanarDistanceSquaredToTarget >= tetherSq)
		{
			state.NavigationFlags |= NavFlagTargetReachable;
			if (owner.Threats.Count != 0)
			{
				short tick = (short)(state.ThreatRefreshTick + 1);
				if (tick >= 3)
				{
					state.ThreatRefreshTick = 0;
					object? live = FieldEntityRegistry.FindLiveById(owner.Threats.Entries[0].EntityId);
					state.NavigationFlags &= ~NavFlagFastDecision;
					if (TryReadPosition(live, out Vector3 threatPos) && TryReadPosition(owner, out Vector3 ownerPos))
					{
						double distSq = threatPos.PlanarDistanceSquared(ownerPos);
						double maxChaseSq = state.MaxChaseRadius * state.MaxChaseRadius;
						if (maxChaseSq > distSq)
							state.NavigationFlags |= NavFlagFastDecision | NavFlagForceResetAnchor;
					}
				}
				else
				{
					state.ThreatRefreshTick = tick;
				}
			}

			return true;
		}

		if ((state.NavigationFlags & NavFlagTargetReachable) != 0)
			return true;

		state.NavigationFlags &= ~NavFlagTargetReachable;
		return false;
	}

	/// <summary>
	/// Scans <see cref="PartnerFollowActor.Threats"/> for a threat with clear line-of-sight (<c>0x2100</c>), committing the target lock
	/// and updating <see cref="PartnerFollowState.AnchorPosition"/> (<c>0x007B086C</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	/// <returns><see langword="true"/> when a visible hostile target was acquired; otherwise <see langword="false"/>.</returns>
	[Original(0x007B086C)]
	public static bool SelectPriorityThreatTarget(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");

		if (owner.Threats.Count < 3)
			state.NavigationFlags &= ~NavFlagForceAttack;
		else
		{
			state.NavigationFlags |= NavFlagForceAttack;
			short stalled = (short)(state.StalledTargetTick + 1);
			if (stalled >= 100)
			{
				state.StalledTargetTick = 0;
				SetActionResetTimer(state, (owner.AuxiliaryFlags & 0x08u) != 0 ? ActionCombatAdvance : ActionIdleFollow);
			}
			else
			{
				state.StalledTargetTick = stalled;
			}
		}

		if (owner.Threats.Count <= 0)
			return false;

		for (int i = 0; i < owner.Threats.Count; i++)
		{
			PartnerThreatEntry entry = owner.Threats.Entries[i];
			object? threatObj = FieldEntityRegistry.FindLiveById(entry.EntityId);
			Vector3 threatAim = ReadAimPoint(threatObj);
			if (!TryReadPosition(owner, out Vector3 ownerOrigin))
				ownerOrigin = default;
			else
				ownerOrigin = ReadAimPoint(owner);

			if (GroundCollisionTracer.TraceSegment(ownerOrigin, threatAim, 0x2100u) is null)
			{
				object? firstThreat = FieldEntityRegistry.FindLiveById(owner.Threats.Entries[0].EntityId);
				owner.TargetSlotFlags = owner.TargetEntityId;
				owner.TargetEntityId = entry.EntityId;
				owner.TargetColliderIndex = (uint)entry.ColliderIndex;

				Vector3 firstPos = ReadPosition(firstThreat);
				Vector3 ownerAim = ReadAimPoint(owner);
				state.AnchorPosition = new Vector3(firstPos.X, ownerAim.Y, firstPos.Z);

				double distSq = TryReadPosition(owner, out Vector3 curPos)
					? state.AnchorPosition.PlanarDistanceSquared(curPos)
					: 0.0;
				double leash = 10.0f + state.TargetLeashPadding;
				if (distSq < leash * leash)
					state.NavigationFlags |= NavFlagCombatHold;

				state.NavigationFlags &= ~NavFlagTargetStalled;
				return true;
			}
		}

		SetActionResetTimer(state, ActionTargetBlocked);
		state.NavigationFlags |= NavFlagTargetStalled;
		return false;
	}

	/// <summary>
	/// Evaluates owner and ally HP/TP/status danger flags and selects Resta, Anti, Mate, or Fluid support actions (<c>0x007B0A7C</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	/// <param name="includeTarget">Non-zero to include target ally emergency flags.</param>
	/// <returns><see langword="true"/> when a support action is ready to execute; otherwise <see langword="false"/>.</returns>
	[Original(0x007B0A7C)]
	public static bool EvaluateSupportNeed(PartnerFollowState state, int includeTarget)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");
		PartnerFollowActor? target = state.Target;

		uint needMask = (owner.StateFlags & 0x04u) != 0 ? 1u : 0u;
		if (includeTarget != 0 && target is not null && (target.StateFlags & 0x04u) != 0 && state.HasPriorityTarget == 0)
			needMask |= 2u;

		if (includeTarget != 0 && owner.Threats.Count != 0 && (needMask & 2u) != 0)
		{
			short refresh = (short)(state.ThreatRefreshTick + 1);
			if (refresh >= 30)
			{
				state.ThreatRefreshTick = 0;
				object? threat = FieldEntityRegistry.FindLiveById(owner.Threats.Entries[0].EntityId);
				state.NavigationFlags &= ~NavFlagFastDecision;
				if (threat is not null && TryReadPosition(threat, out Vector3 tPos) && TryReadPosition(owner, out Vector3 oPos))
				{
					double distSq = tPos.PlanarDistanceSquared(oPos);
					if (distSq > (double)state.MaxChaseRadius * state.MaxChaseRadius)
					{
						state.AnchorPosition = tPos;
						state.NavigationFlags |= NavFlagFastDecision | NavFlagForceResetAnchor;
						return true;
					}
				}
			}
			else
			{
				state.ThreatRefreshTick = refresh;
			}
		}

		if (needMask == 3)
		{
			state.NavigationFlags |= NavFlagSupportRequested;
			if (TrySelectOwnerSupportAction(state, owner))
				return true;
			if ((owner.AuxiliaryFlags & 0x1Au) == 0)
				return TrySelectTargetSupportAction(state, owner, target);
			return false;
		}

		if (needMask == 2)
			return TrySelectTargetSupportAction(state, owner, target);

		if (needMask == 1)
		{
			state.NavigationFlags |= NavFlagSupportRequested;
			return TrySelectOwnerSupportAction(state, owner);
		}

		return false;
	}

	/// <summary>
	/// Advances <see cref="PartnerFollowState.AnchorPosition"/> around <see cref="PartnerFollowState.Owner"/> during priority target chases
	/// or snaps it to <see cref="PartnerFollowState.Target"/> aim point (<c>0x007B0FDC</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	/// <returns>Always <c>1</c>.</returns>
	[Original(0x007B0FDC)]
	public static int StepTetherAnchor(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");
		Vector3 targetAim = ReadAimPoint(state.Target);

		if (state.HasPriorityTarget == 0 || (state.BehaviorMask & 0x80u) == 0)
		{
			state.AnchorPosition = targetAim;
			return 1;
		}

		double standOffSq = state.StandOffRadius * state.StandOffRadius;
		if (standOffSq < state.PlanarDistanceSquaredToOwner)
		{
			state.AnchorPosition = targetAim;
			return 1;
		}

		if (!TryReadPosition(owner, out Vector3 ownerPos))
		{
			state.AnchorPosition = targetAim;
			return 1;
		}

		Vector3 delta = new(state.AnchorPosition.X - ownerPos.X, 0.0f, state.AnchorPosition.Z - ownerPos.Z);
		float len = delta.Length();
		if (len != 0.0f)
			Vector3.Normalize(ref delta);

		float step = state.StandOffRadius;
		float newX = -delta.X * step + state.AnchorPosition.X;
		float newZ = -delta.Z * step + state.AnchorPosition.Z;
		float ownerAimY = ReadAimPoint(owner).Y;
		state.AnchorPosition = new Vector3(newX, ownerAimY, newZ);
		return 1;
	}

	/// <summary>
	/// Executes the primary partner AI engagement and follow state machine for one tick (<c>0x007B00BC</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B00BC)]
	public static void UpdateBehaviorStateMachine(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");

		if (PlayerItemHotbar.IsCurrentOperationModeCategory13())
		{
			EnterFollowMode(state, resetFollowFlags: false);
			return;
		}

		if (state.CombatEngagementState == 0)
		{
			if ((owner.StateFlags & 0x02u) != 0)
			{
				state.CombatEngagementState = 1;
				state.NavigationFlags &= ~(NavFlagFollowActive | NavFlagCombatHold);
				state.NavigationMode = 0;
				state.AnchorPosition = ReadAimPoint(owner);
				return;
			}

			state.NavigationFlags &= ~NavFlagTargetReachable;
			if (!EvaluateSupportNeed(state, 1))
			{
				EnterFollowMode(state, resetFollowFlags: true);
				state.ActionCooldown = 0;
				return;
			}

			if ((state.NavigationFlags & NavFlagSupportRequested) != 0)
			{
				EnterSupportCastState(state, owner);
				return;
			}

			state.NavigationFlags &= ~NavFlagSupportRequested;
			if (owner.Entity is { } ownerEnt && state.AnchorPosition.PlanarDistanceSquared(ownerEnt.Position) < 900.0f)
			{
				state.NavigationMode = 8;
				state.NavigationFlags &= ~NavFlagCombatHold;
				state.AnchorPosition = ReadAimPoint(owner);
				return;
			}

			EnterFollowMode(state, resetFollowFlags: false);
			state.NavigationFlags = (state.NavigationFlags & ~(NavFlagCombatApproach | NavFlagCombatHold)) | NavFlagFollowActive;
			return;
		}

		if (state.CombatEngagementState != 1)
		{
			state.CombatEngagementState = 0;
			return;
		}

		float stanceMult = (state.NavigationFlags & NavFlagFastDecision) != 0 ? 2.0f : 1.0f;
		int cooldown;
		if (owner.Character is { } ch && ch.CanActWithActiveMode())
		{
			if (state.ActionCooldown == 0)
			{
				float roll = FloatingPointMath.Absolute(CrtRandom.Rand() / 32768.0f * 10.0f);
				float threshold = stanceMult * (state.CounterAttackChancePct * 0.1f);
				cooldown = threshold > roll ? 0 : FloatingPointMath.TruncateToInt32(roll - threshold) * 10;
			}
			else
			{
				cooldown = state.ActionCooldown;
			}
		}
		else
		{
			cooldown = state.ActionCooldown;
		}

		state.ActionCooldown = (short)Math.Max(0, cooldown - 1);

		if (EvaluateEngagementRange(state) && state.HasPriorityTarget == 0)
		{
			if (EvaluateSupportNeed(state, 0))
			{
				EnterSupportCastState(state, owner);
				state.NavigationFlags &= ~NavFlagForceResetAnchor;
			}
			else if ((state.NavigationFlags & NavFlagForceResetAnchor) != 0)
			{
				state.NavigationFlags &= ~NavFlagForceResetAnchor;
				if (state.ActionCooldown == 0)
				{
					state.NavigationMode = 2;
					state.NavigationFlags = (state.NavigationFlags & ~(NavFlagFollowActive | NavFlagCombatHold)) | NavFlagCombatApproach;
				}
			}
			else
			{
				EnterFollowMode(state, resetFollowFlags: false);
			}
		}
		else if (EvaluateSupportNeed(state, 1))
		{
			state.PriorityTick = 0;
			if ((state.NavigationFlags & NavFlagSupportRequested) != 0)
			{
				EnterSupportCastState(state, owner);
			}
			else if ((state.NavigationFlags & NavFlagForceResetAnchor) != 0)
			{
				state.NavigationFlags &= ~(NavFlagForceResetAnchor | NavFlagSupportRequested);
				if (state.ActionCooldown == 0)
				{
					state.NavigationMode = 2;
					state.NavigationFlags = (state.NavigationFlags & ~(NavFlagFollowActive | NavFlagCombatHold)) | NavFlagCombatApproach;
				}
			}
			else
			{
				state.NavigationFlags &= ~NavFlagSupportRequested;
				double distSq = TryReadPosition(owner, out Vector3 oPos) ? state.AnchorPosition.PlanarDistanceSquared(oPos) : 0.0;
				if (distSq < 900.0f)
				{
					state.NavigationMode = 8;
					state.NavigationFlags &= ~NavFlagCombatHold;
					state.AnchorPosition = ReadAimPoint(owner);
				}
				else if (state.HasPriorityTarget != 0)
				{
					if (state.ActionCooldown == 0)
					{
						state.NavigationMode = 2;
						state.NavigationFlags = (state.NavigationFlags & ~(NavFlagFollowActive | NavFlagCombatHold)) | NavFlagCombatApproach;
					}
				}
				else
				{
					EnterFollowMode(state, resetFollowFlags: false);
				}
			}
		}
		else if (SelectPriorityThreatTarget(state) && state.ActionCooldown == 0)
		{
			state.NavigationMode = (state.NavigationFlags & NavFlagCombatHold) != 0 ? 2 : 1;
			state.NavigationFlags = (state.NavigationFlags & ~NavFlagCombatHold) | ((state.NavigationFlags & NavFlagCombatHold) != 0 ? NavFlagCombatApproach : NavFlagFollowActive);
			if (state.NavigationMode == 2)
				state.NavigationFlags = (state.NavigationFlags & ~NavFlagFollowActive) | NavFlagCombatApproach;
			else
				state.NavigationFlags = (state.NavigationFlags & ~NavFlagCombatApproach) | NavFlagFollowActive;
		}
		else
		{
			if (state.HasPriorityTarget == 0 && TryReadPosition(owner, out Vector3 curPos))
				state.AnchorPosition = curPos;
			else
				StepTetherAnchor(state);

			state.NavigationMode = 1;
			state.NavigationFlags = (state.NavigationFlags & ~(NavFlagCombatApproach | NavFlagCombatHold)) | NavFlagFollowActive;
		}

		if ((owner.StateFlags & 0x02u) == 0)
			state.CombatEngagementState = 0;
	}

	/// <summary>
	/// Uses a consumable fallback item (Mate, Sol Atomizer, or Fluid) when technique support is unavailable (<c>0x007B2D7C</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	/// <param name="supportKind">Support type (<c>0</c> = heal/Mate, <c>1</c> = TP/Fluid, <c>2</c> = cure/Sol Atomizer).</param>
	[Original(0x007B2D7C)]
	public static void UseSupportConsumableFallback(PartnerFollowState state, int supportKind)
	{
		ArgumentNullException.ThrowIfNull(state);
		PlayerCharacter ch = state.Owner?.Character ?? throw new InvalidOperationException("Owner PlayerCharacter is required.");

		switch (supportKind)
		{
			case 0:
			{
				int itemId = PlayerItemHotbar.FindItemIdByType(ch, 3, 0);
				if (itemId != -1)
				{
					PlayerItemHotbar.TryUseInventoryItemById(ch, (uint)itemId);
					state.NavigationFlags |= 0x10000u;
				}
				break;
			}
			case 1:
			{
				int itemId = PlayerItemHotbar.FindItemIdByType(ch, 3, 1);
				if (itemId != -1)
					PlayerItemHotbar.TryUseInventoryItemById(ch, (uint)itemId);
				break;
			}
			case 2:
			{
				int itemId = PlayerItemHotbar.FindItemIdByType(ch, 3, 6);
				if (itemId != -1)
					PlayerItemHotbar.TryUseInventoryItemById(ch, (uint)itemId);
				break;
			}
		}
	}

	/// <summary>
	/// Executes a pending support technique (<c>15</c> Resta, <c>16</c> Anti, <c>17</c> Reverser) or consumable fallback (<c>0x007B2AE8</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	/// <param name="supportKind">Support kind (<c>0</c> = Resta/Mate, <c>1</c> = Fluid, <c>2</c> = Anti/Sol, <c>3</c> = Reverser/Moon).</param>
	[Original(0x007B2AE8)]
	public static void ExecuteSupportAction(PartnerFollowState state, int supportKind)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");
		bool useItem = (owner.AuxiliaryFlags & 0x20u) != 0;

		switch (supportKind)
		{
			case 0:
				if (useItem)
					UseSupportConsumableFallback(state, supportKind);
				else
					PartnerCombatSensor.CastPartnerTechnique(state, 15);
				break;
			case 1:
				if (useItem)
					UseSupportConsumableFallback(state, supportKind);
				else
					return;
				break;
			case 2:
				if (useItem)
					UseSupportConsumableFallback(state, supportKind);
				else
					PartnerCombatSensor.CastPartnerTechnique(state, 16);
				return;
			case 3:
				if (useItem)
					UseSupportConsumableFallback(state, supportKind);
				else
					PartnerCombatSensor.CastPartnerTechnique(state, 17);
				return;
			default:
				return;
		}

		if ((state.NavigationFlags & NavFlagSupportRequested) != 0)
			SetActionResetTimer(state, ActionIdleReady);
	}

	/// <summary>
	/// Validates and executes the next combo attack step packet (<c>0x43</c>/<c>0x44</c>/<c>0x45</c>) toward <see cref="PartnerFollowActor.TargetEntityId"/> (<c>0x007B3008</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B3008)]
	public static void DispatchComboSubcommand(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor? owner = state.Owner;
		if (owner is null)
			return;

		int step = state.ComboStep;
		if ((uint)step > 2u)
			return;

		object? targetObj = FieldEntityRegistry.FindLiveById((ushort)owner.TargetEntityId);
		if (!TryReadPosition(targetObj, out Vector3 targetPos) || !TryReadPosition(owner, out Vector3 ownerPos))
			return;

		int heading = Angle.HeadingBetween(ownerPos, targetPos);
		byte[] record = new byte[8];
		record[0] = (byte)(0x43 + step);
		record[1] = 2;
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2, 2), owner.ClientIndex);
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4, 2), unchecked((ushort)heading));
		BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6, 2), (ushort)(step == 0 ? 0 : 1));

		if (owner.Character is { } ch)
		{
			ch.ComboLockFlag = 1;
			ch.ComboTargetEntityId = (ushort)owner.TargetEntityId;
			ch.ComboTargetColliderIndex = (ushort)owner.TargetColliderIndex;
		}

		PlayerItemHotbar.DispatchSubcommand(record);
		if (step < 2)
		{
			state.ComboStep = (short)(step + 1);
			return;
		}

		state.ComboStep = 0;
		SetActionResetTimer(state, ActionComboRecovery);
	}

	/// <summary>
	/// Resets <see cref="PartnerFollowState.ComboStep"/> if target lock changed or completed 3 steps, then dispatches <see cref="DispatchComboSubcommand"/> (<c>0x007B2FD8</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B2FD8)]
	public static void AdvanceComboAttack(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");

		if (owner.TargetEntityId != owner.TargetSlotFlags || state.ComboStep >= 3)
			state.ComboStep = 0;

		DispatchComboSubcommand(state);
	}

	/// <summary>
	/// Chooses between melee combo execution (<c>0x007B2FD8</c>) and offensive technique casting (<c>0x007B2BC0</c>) (<c>0x007B2E20</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B2E20)]
	public static void ExecuteCombatAttackOrTech(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");
		if (owner.TargetSlotFlags == 0xFFFFu)
			return;

		PlayerCharacter? ch = owner.Character;
		if (ch is null || !ch.CanActWithActiveMode())
		{
			AdvanceComboAttack(state);
			return;
		}

		if ((state.BehaviorMask & 0x40u) != 0 || (owner.AuxiliaryFlags & 0x10u) != 0)
		{
			AdvanceComboAttack(state);
			return;
		}

		int elementIndex = (state.BehaviorMask & 0x04u) != 0 ? 0
			: (state.BehaviorMask & 0x08u) != 0 ? 1
			: (state.BehaviorMask & 0x10u) != 0 ? 2
			: 0;

		bool forceTech = (state.NavigationFlags & NavFlagForceAttack) != 0 && (owner.AuxiliaryFlags & 0x1000u) != 0;
		int highTier = forceTech ? 1 : 0;
		if (!forceTech)
		{
			float roll = FloatingPointMath.Absolute(CrtRandom.Rand() / 32768.0f * 10.0f);
			if (roll > state.TechCastChancePct * 0.1f)
			{
				AdvanceComboAttack(state);
				return;
			}
		}

		int techId = AttackTechniqueIds[elementIndex * 2 + highTier];
		TechniqueStatBlock stats = TechniqueStatCalculator.CalculateStatsForEntity(techId, state.OffenseTier, ushort.MaxValue);
		int remainingTp = ch.CurrentTp - stats.TpCost;
		if (ch.MaxTp != 0 && !((double)remainingTp / ch.MaxTp > 0.2f))
			SetActionResetTimer(state, ActionCastTech);

		state.NavigationFlags &= ~NavFlagForceAttack;
		if (!ch.CanUsePaletteTechnique(techId))
		{
			AdvanceComboAttack(state);
			return;
		}

		PartnerCombatSensor.CastPartnerTechnique(state, techId);
	}

	/// <summary>
	/// Dispatches active navigation follow/arrive packets, combat/support commands, and idle chat progression (<c>0x007B2764</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007B2764)]
	public static void DispatchCurrentBehavior(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Owner actor is required.");

		if ((state.NavigationFlags & NavFlagActionDirty) != 0 && (DialogueSuppressionFlags & 0x02) == 0)
			ProcessActionDialogueSpeech(state);

		PlayerCharacter? ch = owner.Character;
		if (ch is null || (ch.CombatStateFlags & 0x02u) == 0)
			return;

		int mode = state.NavigationMode;
		if (mode == 0)
		{
			state.ChasePosition = state.AnchorPosition;
			state.Destination = state.AnchorPosition;
			short idleSpeech = (short)(state.IdleSpeechTimer + 1);
			if (idleSpeech == 0x1519)
			{
				state.ActionId = ActionNeutralDone;
				state.IdleSpeechTimer = idleSpeech;
				state.NavigationFlags &= ~NavFlagActionDirty;
				state.IdleSpeechTimer = 0;
			}
			else if (idleSpeech >= 0x1518)
			{
				state.IdleSpeechTimer = 0x1518;
				SetActionResetTimer(state, ActionIdleChat);
			}
			else
			{
				state.IdleSpeechTimer = idleSpeech;
			}
		}
		else if (mode == 1)
		{
			if (!TryReadPosition(owner, out Vector3 ownerPos))
				return;

			Vector3 diff = new(state.Destination.X - ownerPos.X, 0.0f, state.Destination.Z - ownerPos.Z);
			float planarDist = diff.Length();
			if (planarDist <= 1.0f)
				return;

			if ((ch.EffectFlags & 0x100000u) != 0)
			{
				PartnerCombatSensor.DispatchFollowSubcommand(state);
			}
			else if (planarDist > state.ActivationRadiusOffset)
			{
				state.NavigationFlags |= NavFlagArrived;
				PartnerCombatSensor.DispatchArriveSubcommand(state);
			}
			else if ((state.NavigationFlags & NavFlagArrived) != 0)
			{
				PartnerCombatSensor.DispatchArriveSubcommand(state);
			}
			else
			{
				PartnerCombatSensor.DispatchFollowSubcommand(state);
			}
		}
		else if (mode == 2)
		{
			ExecuteCombatAttackOrTech(state);
		}
		else if (mode == 8)
		{
			ExecuteSupportAction(state, state.PendingSupportAction);
		}

		mode = state.NavigationMode;
		if (mode != 2)
		{
			state.ComboStep = 0;
			state.ThreatRefreshTick = 0;
			state.NavigationFlags &= ~NavFlagFastDecision;
		}
		if (mode != 1)
			state.NavigationFlags &= ~NavFlagArrived;
		if (mode != 0)
			state.IdleSpeechTimer = 0;
	}

	/// <summary>
	/// Top-level per-frame partner AI update driving sensing, target tracking, decision making, pathing, and dispatch (<c>0x007AEFD4</c>).
	/// </summary>
	/// <param name="state">Partner AI state.</param>
	[Original(0x007AEFD4)]
	public static void Tick(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);
		PartnerFollowActor? target = state.Target;
		PartnerFollowActor? owner = state.Owner;
		if (target is null || owner is null)
			return;

		if (IsActorMissingOrDestroyed(target) || IsActorMissingOrDestroyed(owner))
		{
			state.TaskFlags |= 1;
			return;
		}

		PlayerCharacter? ownerChar = owner.Character;
		if (ownerChar is null || ownerChar.PartnerDisabledFlag != 0 || ownerChar.PartnerWeaponSlotId == ushort.MaxValue)
			return;

		BeginFrameTick(state);

		PlayerCharacter? targetChar = target.Character;
		if (targetChar is not null && (targetChar.EffectFlags & 0x800u) != 0)
			return;

		if ((ownerChar.EffectFlags & 0x800u) != 0)
		{
			short deathTicks = state.DeathActionTimer;
			if (deathTicks >= 0x400)
			{
				deathTicks = 0x400;
				state.DeathActionTimer = deathTicks;
				SetActionResetTimer(state, ActionKoExtended);
			}
			else if (deathTicks >= 0 && state.HasPriorityTarget == 0)
			{
				SetActionResetTimer(state, ActionKoDowned);
			}

			state.NavigationMode = 0;
			state.DeathActionTimer = (short)(state.DeathActionTimer + 1);
			state.NavigationFlags &= ~(NavFlagFollowActive | NavFlagCombatApproach | NavFlagCombatHold);
			state.AnchorPosition = ownerChar.EntityEntry?.AimPoint ?? ReadAimPoint(owner);
		}
		else
		{
			state.DeathActionTimer = 0;
			PartnerCombatSensor.UpdateOwnerProtectionAndCombat(state);
			PartnerCombatSensor.UpdateTargetTrackingAndLock(state);
			UpdateBehaviorStateMachine(state);
			PartnerFollowNavigator.UpdateNavigation(state);
		}

		DispatchCurrentBehavior(state);
	}

	private static void EnterFollowMode(PartnerFollowState state, bool resetFollowFlags)
	{
		if (resetFollowFlags)
		{
			state.NavigationFlags = (state.NavigationFlags & ~(NavFlagCombatApproach | NavFlagCombatHold)) | NavFlagFollowActive;
			state.NavigationMode = 1;
			StepTetherAnchor(state);
			return;
		}

		StepTetherAnchor(state);
		state.NavigationMode = 1;
		state.NavigationFlags = (state.NavigationFlags & ~(NavFlagCombatApproach | NavFlagCombatHold)) | NavFlagFollowActive;
	}

	private static void EnterSupportCastState(PartnerFollowState state, PartnerFollowActor owner)
	{
		SetActionResetTimer(state, ActionIdleReady);
		state.NavigationMode = 8;
		state.NavigationFlags &= ~NavFlagCombatHold;
		state.AnchorPosition = ReadAimPoint(owner);
	}

	private static bool TrySelectOwnerSupportAction(PartnerFollowState state, PartnerFollowActor owner)
	{
		PlayerCharacter? ch = owner.Character;
		if (ch is null)
			return false;

		if ((owner.AuxiliaryFlags & 0x02u) != 0)
		{
			if (CanCastTech(state, ch, 16))
			{
				state.PendingSupportAction = 2;
				return true;
			}
		}

		if ((owner.AuxiliaryFlags & 0x08u) != 0)
		{
			if (PlayerItemHotbar.FindItemIdByType(ch, 3, 0) != -1)
			{
				owner.AuxiliaryFlags |= 0x20u;
				state.PendingSupportAction = 0;
				return true;
			}

			if (CanCastTech(state, ch, 15))
			{
				state.PendingSupportAction = 0;
				return true;
			}

			if (state.PriorityTick == 0)
				SetActionResetTimer(state, ActionSupportWait);
			short nextPriority = (short)(state.PriorityTick + 1);
			state.PriorityTick = nextPriority >= 0x5DC ? (short)0 : nextPriority;
			return false;
		}

		if ((owner.AuxiliaryFlags & 0x10u) != 0)
		{
			if (PlayerItemHotbar.FindItemIdByType(ch, 3, 1) != -1)
			{
				owner.AuxiliaryFlags |= 0x20u;
				state.PendingSupportAction = 1;
				return true;
			}
		}

		return false;
	}

	private static bool TrySelectTargetSupportAction(PartnerFollowState state, PartnerFollowActor owner, PartnerFollowActor? target)
	{
		if ((owner.StateFlags & 0x02u) != 0 || target is null || owner.Character is not { } ch)
			return false;

		state.AnchorPosition = ReadAimPoint(target);
		state.NavigationFlags |= NavFlagFollowActive;
		if ((target.AuxiliaryFlags & 0x02u) != 0 && CanCastTech(state, ch, 16))
		{
			state.PendingSupportAction = 2;
			return true;
		}

		if ((target.AuxiliaryFlags & 0x800u) != 0 && CanCastTech(state, ch, 15))
		{
			state.PendingSupportAction = 0;
			return true;
		}

		return false;
	}

	private static bool CanCastTech(PartnerFollowState state, PlayerCharacter ch, int techId) =>
		ch.CanUsePaletteTechnique(techId)
		&& ((state.Owner!.AuxiliaryFlags & 0x20u) != 0 || (state.BehaviorMask & 0x40u) == 0);

	private static void SetActionResetTimer(PartnerFollowState state, int actionId)
	{
		state.ActionTimer = 0;
		PartnerCombatSensor.SetPartnerAction(state, actionId);
	}

	private static FieldEntityEntry? ResolveActorEntity(PartnerFollowActor? actor) =>
		actor?.Entity ?? actor?.Character?.EntityEntry;

	private static Vector3 ReadAimPoint(PartnerFollowActor? actor) =>
		actor is null ? default : ResolveActorEntity(actor)?.AimPoint ?? default;

	private static Vector3 ReadAimPoint(object? obj) =>
		obj switch
		{
			FieldEntityEntry entry => entry.AimPoint,
			PlayerCharacter ch => ch.EntityEntry?.AimPoint ?? default,
			_ => default,
		};

	private static Vector3 ReadPosition(object? obj) =>
		obj switch
		{
			FieldEntityEntry entry => entry.Position,
			PlayerCharacter ch => ch.Position,
			_ => default,
		};

	private static bool TryReadPosition(PartnerFollowActor actor, out Vector3 position)
	{
		if (actor.Entity is { } ent)
		{
			position = ent.Position;
			return true;
		}
		if (actor.Character is { } ch)
		{
			position = ch.Position;
			return true;
		}
		position = default;
		return false;
	}

	private static bool TryReadPosition(object? obj, out Vector3 position)
	{
		switch (obj)
		{
			case FieldEntityEntry entry:
				position = entry.Position;
				return true;
			case PlayerCharacter ch:
				position = ch.Position;
				return true;
			default:
				position = default;
				return false;
		}
	}
}
