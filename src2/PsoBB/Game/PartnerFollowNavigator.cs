using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Rendering;

namespace PsoBB.Game;

/// <summary>
/// Owns follower navigation bounds and facing parameters linked from <see cref="PartnerFollowState.Owner"/> (<c>+0x78</c>).
/// </summary>
public sealed class PartnerFollowActor
{
	/// <summary>Gets the 10-slot sorted threat scan buffer (<c>+0x00..+0x78</c>).</summary>
	public PartnerThreatList Threats { get; } = new();

	/// <summary>Gets or sets the active target entity identifier (<c>+0x7C</c>).</summary>
	public uint TargetEntityId { get; set; }

	/// <summary>Gets or sets the target status/slot index (<c>+0x80</c>).</summary>
	public uint TargetSlotFlags { get; set; }

	/// <summary>Gets or sets the active target collider index (<c>+0x84</c>).</summary>
	public uint TargetColliderIndex { get; set; }

	/// <summary>Gets or sets the last monitored HP sample for damage drop detection (<c>+0x88</c>).</summary>
	public short PreviousHp { get; set; }

	/// <summary>Gets or sets the client slot index broadcast in subcommands (<c>+0x8A</c>).</summary>
	public ushort ClientIndex { get; set; }

	/// <summary>Gets or sets the actor state bitmask (<c>+0x8C</c>, bit <c>0x20</c> triggers obstacle unstick probe).</summary>
	public uint StateFlags { get; set; }

	/// <summary>Gets or sets secondary actor bitmask (<c>+0x90</c>).</summary>
	public uint AuxiliaryFlags { get; set; }

	/// <summary>Gets or sets the backing field entity record (<c>+0x94</c>).</summary>
	public FieldEntityEntry? Entity { get; set; }

	/// <summary>Gets or sets the backing player character record when the actor has HP/TP and palette state (<c>+0x94</c>).</summary>
	public PlayerCharacter? Character { get; set; }

	/// <summary>Gets or sets the desired steering heading in 16-bit turn units (<c>+0x98</c>).</summary>
	public int HeadingY { get; set; }

	/// <summary>Gets or sets the local reference point used for flank side selection (<c>+0x9C..+0xA4</c>).</summary>
	public Vector3 FlankReferencePoint { get; set; }

	/// <summary>Gets or sets the companion collision probe entity updated during target tracking (<c>+0xA8</c>).</summary>
	public FieldEntityEntry? ProbeEntity { get; set; }

	/// <summary>Gets or sets the matched obstacle collider entry copied from <c>+0xD8..+0x100</c>.</summary>
	public EntityColliderEntry? MatchedObstacleCollider { get; set; }

	/// <summary>Gets or sets the matched obstacle entity facing angle (<c>+0x104</c>).</summary>
	public int MatchedObstacleRotationY { get; set; }

	/// <summary>Gets or sets the unstick box half-depth along local Z / ring radius offset (<c>+0xE4</c>).</summary>
	public float UnstickBoxHalfDepth { get; set; }

	/// <summary>Gets or sets the unstick box half-width along local X (<c>+0xE8</c>).</summary>
	public float UnstickBoxHalfWidth { get; set; }

	/// <summary>Gets or sets the unstick probe mode (<c>+0xEC</c>: <c>0</c> = direct ring, <c>1+</c> = oriented box).</summary>
	public int UnstickProbeMode { get; set; }

	/// <summary>Gets or sets the unstick box center point (<c>+0xF4..+0xFC</c>).</summary>
	public Vector3 UnstickBoxCenter { get; set; }

	/// <summary>Gets or sets the actor facing angle in 16-bit turn units (<c>+0x104</c>).</summary>
	public int RotationY { get; set; }
}

/// <summary>
/// Single threat entry recorded during hostile collider scanning (<c>12</c> bytes native).
/// </summary>
public struct PartnerThreatEntry
{
	/// <summary>Entity identifier of the hostile actor (<c>+0x04</c>).</summary>
	public ushort EntityId;

	/// <summary>Collider primitive index on the entity (<c>+0x08</c>).</summary>
	public int ColliderIndex;

	/// <summary>Planar squared distance from scan origin to collider world center (<c>+0x0C</c>).</summary>
	public float DistanceSquared;
}

/// <summary>
/// Fixed 10-slot hostile threat table embedded at the head of <see cref="PartnerFollowActor"/> (<c>+0x00..+0x78</c>).
/// </summary>
public sealed class PartnerThreatList
{
	/// <summary>Maximum number of stored threat entries (<c>10</c>).</summary>
	public const int Capacity = 10;

	/// <summary>Gets or sets the number of active entries in <see cref="Entries"/> (<c>+0x00</c>).</summary>
	public int Count { get; set; }

	/// <summary>Gets the 10-slot threat entry array (<c>+0x04..+0x78</c>).</summary>
	public PartnerThreatEntry[] Entries { get; } = new PartnerThreatEntry[Capacity];

	/// <summary>Resets <see cref="Count"/> to <c>0</c> and fills all slots with <c>(0xFFFF, 0, 0f)</c>.</summary>
	public void Clear()
	{
		Count = 0;
		for (int i = 0; i < Entries.Length; i++)
			Entries[i] = new PartnerThreatEntry { EntityId = 0xFFFF, ColliderIndex = 0, DistanceSquared = 0.0f };
	}
}

/// <summary>
/// Mutable follower pathing and line-of-sight steering state (<c>0xE8</c> bytes in native AI objects).
/// </summary>
public sealed class PartnerFollowState
{
	/// <summary>Gets or sets the base task flag bits (<c>+0x08</c>; bit <c>0</c> = queued for destruction).</summary>
	public ushort TaskFlags { get; set; }

	/// <summary>Gets or sets the combat engagement state (<c>+0x1C</c>: <c>0</c> = following, <c>1</c> = engaged).</summary>
	public int CombatEngagementState { get; set; }

	/// <summary>Gets or sets the current partner action state (<c>+0x24</c>).</summary>
	public int ActionId { get; set; }

	/// <summary>Gets or sets the one-time initialization flag cleared until first tick (<c>+0x28</c>).</summary>
	public int Initialized { get; set; }

	/// <summary>Gets or sets the NPC behavior capability bitmask (<c>+0x34</c>).</summary>
	public uint BehaviorMask { get; set; }

	/// <summary>Gets or sets the hostile combat scan radius passed to range checks (<c>+0x38</c>).</summary>
	public float ScanRange { get; set; }

	/// <summary>Gets or sets the distance scalar added to the base <c>12.0</c> activation radius (<c>+0x40</c>).</summary>
	public float ActivationRadiusOffset { get; set; }

	/// <summary>Gets or sets the maximum owner-to-target distance before disengaging combat (<c>+0x44</c>).</summary>
	public float TetherRadius { get; set; }

	/// <summary>Gets or sets the maximum chase distance threshold from owner (<c>+0x48</c>).</summary>
	public float MaxChaseRadius { get; set; }

	/// <summary>Gets or sets the extra leash margin added to <c>10.0</c> during threat acquisition (<c>+0x4C</c>).</summary>
	public float TargetLeashPadding { get; set; }

	/// <summary>Gets or sets the offensive spell tier index (<c>+0x50</c>: <c>0</c> = basic, <c>1</c> = mid).</summary>
	public sbyte OffenseTier { get; set; }

	/// <summary>Gets or sets the percentage weight governing attack decision frequency (<c>+0x52</c>).</summary>
	public byte CounterAttackChancePct { get; set; }

	/// <summary>Gets or sets the percentage weight governing technique cast chance (<c>+0x53</c>).</summary>
	public byte TechCastChancePct { get; set; }

	/// <summary>Gets or sets the target stand-off / tether step radius from NPC config (<c>+0x54</c>).</summary>
	public float StandOffRadius { get; set; }

	/// <summary>Gets or sets the cached planar squared distance between owner and target (<c>+0x58</c>).</summary>
	public float PlanarDistanceSquaredToTarget { get; set; }

	/// <summary>Gets or sets the sub-action frame counter cleared on obstacle transitions (<c>+0x5C</c>).</summary>
	public short ActionTimer { get; set; }

	/// <summary>Gets or sets the melee combo sequence step (<c>+0x5E</c>: <c>0..2</c>).</summary>
	public short ComboStep { get; set; }

	/// <summary>Gets or sets the partner incapacitated/KO timer (<c>+0x62</c>, saturating at <c>0x400</c>).</summary>
	public short DeathActionTimer { get; set; }

	/// <summary>Gets or sets the idle animation/speech counter (<c>+0x64</c>, <c>0x1518</c> threshold).</summary>
	public short IdleSpeechTimer { get; set; }

	/// <summary>Gets or sets the threat distance re-evaluation tick (<c>+0x66</c>).</summary>
	public short ThreatRefreshTick { get; set; }

	/// <summary>Gets or sets the stalled visible-threat timeout tick (<c>+0x68</c>, resets at <c>100</c>).</summary>
	public short StalledTargetTick { get; set; }

	/// <summary>Gets or sets the active movement frame counter (<c>+0x6A</c>, wraps at <c>300</c>).</summary>
	public short MoveTimer { get; set; }

	/// <summary>Gets or sets the combat danger timer incremented while allies face close enemies (<c>+0x6C</c>).</summary>
	public short PriorityTick { get; set; }

	/// <summary>Gets or sets the sustained combat-range streak timer (<c>+0x6E</c>, resets at <c>700</c>).</summary>
	public short IdleTick { get; set; }

	/// <summary>Gets or sets the status-ailment reaction tick counter (<c>+0x70</c>).</summary>
	public short RecoveryTick { get; set; }

	/// <summary>Gets or sets the target actor being followed (<c>+0x74</c>).</summary>
	public PartnerFollowActor? Target { get; set; }

	/// <summary>Gets or sets the owning follower actor (<c>+0x78</c>).</summary>
	public PartnerFollowActor? Owner { get; set; }

	/// <summary>Gets or sets the navigation follow mode (<c>+0x7C</c>: <c>0</c>, <c>1</c>, <c>2</c>, <c>4</c>, <c>8</c>).</summary>
	public int NavigationMode { get; set; }

	/// <summary>Gets or sets the navigation state flag bits (<c>+0x80</c>).</summary>
	public uint NavigationFlags { get; set; }

	/// <summary>Gets or sets non-zero when tracking a locked priority target rather than free-roaming (<c>+0x84</c>).</summary>
	public int HasPriorityTarget { get; set; }

	/// <summary>Gets or sets the squared planar distance computed by activation gating (<c>+0x88</c>).</summary>
	public float PlanarDistanceSquaredToOwner { get; set; }

	/// <summary>Gets or sets the consecutive obstacle recovery streak counter (<c>+0x8C</c>).</summary>
	public sbyte BlockedStreak { get; set; }

	/// <summary>Gets or sets the prior obstacle streak threshold counter (<c>+0x8D</c>).</summary>
	public sbyte PreviousStreak { get; set; }

	/// <summary>Gets or sets the combat decision cooldown ticks remaining (<c>+0x8E</c>).</summary>
	public short ActionCooldown { get; set; }

	/// <summary>Gets or sets the elapsed obstacle bypass tick counter (<c>+0x90</c>, clamped to <c>100</c>).</summary>
	public short ObstacleBypassTicks { get; set; }

	/// <summary>Gets or sets the pending support category (<c>+0x92</c>: <c>0</c> = heal, <c>1</c> = TP, <c>2</c> = cure).</summary>
	public short PendingSupportAction { get; set; }

	/// <summary>Gets or sets the unit XZ tangent direction computed around the active obstacle (<c>+0x94..+0x9C</c>).</summary>
	public Vector3 ObstacleTangent { get; set; }

	/// <summary>Gets or sets the intermediate flank waypoint behind an obstacle (<c>+0xA0..+0xA8</c>).</summary>
	public Vector3 Waypoint { get; set; }

	/// <summary>Gets or sets the committed navigation destination written to target tracking (<c>+0xAC..+0xB4</c>).</summary>
	public Vector3 Destination { get; set; }

	/// <summary>Gets or sets the current steering target coordinate (<c>+0xD0..+0xD8</c>).</summary>
	public Vector3 ChasePosition { get; set; }

	/// <summary>Gets or sets the owner anchor origin saved at follow start (<c>+0xDC..+0xE4</c>).</summary>
	public Vector3 AnchorPosition { get; set; }
}

/// <summary>
/// Evaluates NPC/partner follow range, obstacle line-of-sight steering, and perpendicular unstick waypoints.
/// </summary>
public static class PartnerFollowNavigator
{
	private const uint LineOfSightCollisionMask = 0x2100u;
	private const uint NavFlagDetourActive = 0x0001u;
	private const uint NavFlagDetourTangent = 0x0002u;
	private const uint NavFlagActionDirty = 0x0004u;
	private const uint NavFlagBypassPreserve = 0x0010u;
	private const uint NavFlagFollowActive = 0x0020u;
	private const uint NavFlagTargetReachable = 0x0100u;
	private const uint NavFlagForceResetAnchor = 0x0080u;
	private const uint NavFlagMoveTimerActive = 0x4000u;
	private const int QuarterTurnUnits = 0x4000;

	/// <summary>
	/// Updates follower anchor state, obstacle steering, and stuck action transitions for one frame (<c>0x007B1134</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	/// <returns><see langword="true"/> when within active follow range; otherwise <see langword="false"/>.</returns>
	[Original(0x007B1134)]
	public static bool UpdateNavigation(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		if (!ShouldFollowAnchor(state))
		{
			if ((state.NavigationFlags & NavFlagFollowActive) != 0 && state.NavigationMode != 8)
			{
				state.NavigationMode = 0;
				state.NavigationFlags &= 0xFFFFEFCFu;
				if (state.Owner?.Entity is { } ownerEntity)
					state.AnchorPosition = ownerEntity.AimPoint;
			}
			return false;
		}

		UpdateObstacleSteering(state);
		if (UpdateStuckActionState(state))
		{
			state.Destination = state.ChasePosition;
			if (state.NavigationMode != 2)
			{
				state.NavigationMode = 1;
				state.NavigationFlags = (state.NavigationFlags & 0xFFFFEFEFu) | NavFlagFollowActive;
			}
		}
		else if (state.Owner?.Entity is { } ownerEntity)
		{
			state.Destination = ownerEntity.Position;
		}

		return true;
	}

	/// <summary>
	/// Checks whether the follower anchor requires active follow steering (<c>0x007B1220</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	/// <returns><see langword="true"/> when follow bypass is active or planar distance meets/exceeds threshold; otherwise clears reachability and returns <see langword="false"/>.</returns>
	[Original(0x007B1220)]
	public static bool ShouldFollowAnchor(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		if ((state.NavigationFlags & NavFlagBypassPreserve) != 0)
			return true;

		float limit = 12.0f + state.ActivationRadiusOffset;
		if (40.0f <= limit)
			limit = 40.0f;

		FieldEntityEntry? ownerEntity = state.Owner?.Entity;
		Vector3 ownerPos = ownerEntity?.Position ?? default;
		double planarSq = state.AnchorPosition.PlanarDistanceSquared(ownerPos);
		state.PlanarDistanceSquaredToOwner = (float)planarSq;

		if (!(limit * limit > planarSq))
			return true;

		state.NavigationFlags &= ~NavFlagTargetReachable;
		return false;
	}

	/// <summary>
	/// Traces a <c>0x2100</c> line-of-sight segment and extracts the closest hit position and surface normal (<c>0x007B18E0</c>).
	/// </summary>
	/// <param name="start">The segment start point.</param>
	/// <param name="end">The segment end point.</param>
	/// <param name="hitPoint">Updated with the intersection position when blocked.</param>
	/// <param name="hitNormal">Updated with the intersection surface normal when blocked.</param>
	/// <returns><see langword="true"/> when an intersection occurred; otherwise <see langword="false"/>.</returns>
	[Original(0x007B18E0)]
	public static bool TryTraceSightRay(Vector3 start, Vector3 end, ref Vector3 hitPoint, ref Vector3 hitNormal)
	{
		GroundHitSlot[]? hits = GroundCollisionTracer.TraceSegment(start, end, LineOfSightCollisionMask);
		if (hits is null)
			return false;

		hitPoint = hits[0].Position;
		hitNormal = hits[0].Normal;
		return true;
	}

	/// <summary>
	/// Traces a <c>0x2100</c> segment and steps <c>10.0</c> units back along its XZ direction from the hit point (<c>0x007B25C0</c>).
	/// </summary>
	/// <param name="start">The segment start point.</param>
	/// <param name="end">The segment end point.</param>
	/// <param name="safePoint">Updated with the pulled-back position when blocked.</param>
	/// <returns><see langword="true"/> when blocked and <paramref name="safePoint"/> was computed; otherwise <see langword="false"/>.</returns>
	[Original(0x007B25C0)]
	public static bool TryStepBackFromObstacle(Vector3 start, Vector3 end, ref Vector3 safePoint)
	{
		GroundHitSlot[]? hits = GroundCollisionTracer.TraceSegment(start, end, LineOfSightCollisionMask);
		if (hits is null)
			return false;

		Vector3 dir = NormalizePlanar(end.X - start.X, end.Z - start.Z, out _);
		Vector3 hitPos = hits[0].Position;
		double offsetX = 10.0 * dir.X;
		double offsetY = 10.0 * dir.Y;
		double offsetZ = 10.0 * dir.Z;
		safePoint = new Vector3(
			(float)(hitPos.X - offsetX),
			(float)(hitPos.Y - offsetY),
			(float)(hitPos.Z - offsetZ));
		return true;
	}

	/// <summary>
	/// Computes a lateral detour waypoint perpendicular to a hit surface normal and verifies line-of-sight (<c>0x007B23A4</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	/// <param name="start">The ray start point.</param>
	/// <param name="end">The ray end point.</param>
	/// <param name="wallNormal">The surface normal from the obstructing hit.</param>
	/// <param name="waypoint">Updated with the intermediate detour waypoint.</param>
	/// <param name="clearPoint">Updated with the final unobstructed steer target when clear.</param>
	/// <returns><see langword="true"/> when the clear target point has unobstructed line of sight; otherwise <see langword="false"/>.</returns>
	[Original(0x007B23A4)]
	public static bool TryFindClearFlankPoint(
		PartnerFollowState state,
		Vector3 start,
		Vector3 end,
		Vector3 wallNormal,
		ref Vector3 waypoint,
		ref Vector3 clearPoint)
	{
		ArgumentNullException.ThrowIfNull(state);

		Vector3 segDir = NormalizePlanar(end.X - start.X, end.Z - start.Z, out float segLen);
		Vector3 tangent = new(wallNormal.Z, 0.0f, -wallNormal.X);
		if (Vector3.Dot(segDir, tangent) < 0.0f)
			tangent = new Vector3(-tangent.X, tangent.Y, -tangent.Z);

		Vector3 rayOrigin = state.Owner?.Entity?.AimPoint ?? default;
		StageCellVisibility.DistancePointToLine(state.AnchorPosition, rayOrigin, tangent, out Vector3 closestPoint);

		double lateralDist = (double)segLen * 1.5;
		if (20.0 >= lateralDist)
			lateralDist = 20.0;

		waypoint = new Vector3(
			(float)((double)tangent.X * lateralDist + start.X),
			start.Y,
			(float)((double)tangent.Z * lateralDist + start.Z));

		Vector3 targetAim = state.Target?.Entity?.AimPoint ?? default;
		if (GroundCollisionTracer.TraceSegment(targetAim, closestPoint, LineOfSightCollisionMask) is not null)
			return false;

		clearPoint = new Vector3(
			(float)(5.0 * tangent.X + closestPoint.X),
			0.0f,
			(float)(5.0 * tangent.Z + closestPoint.Z));
		return true;
	}

	/// <summary>
	/// Computes a perpendicular flanking position at +/-90 degrees from the target normal around the owner (<c>0x007B193C</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	/// <param name="origin">The anchor point to push outward from.</param>
	/// <param name="targetPoint">The desired target point used to resolve side polarity.</param>
	/// <param name="wallNormal">The surface normal from the obstacle.</param>
	/// <returns>The displaced perpendicular steering coordinate.</returns>
	[Original(0x007B193C)]
	public static Vector3 ComputePerpendicularOffset(
		PartnerFollowState state,
		Vector3 origin,
		Vector3 targetPoint,
		Vector3 wallNormal)
	{
		ArgumentNullException.ThrowIfNull(state);

		Vector3 negatedNormalXZ = NormalizePlanar(-wallNormal.X, -wallNormal.Z, out _);
		Vector3 rightDir = Matrix4x4.Identity.RotateY(QuarterTurnUnits).TransformPosition(negatedNormalXZ);
		Vector3 leftDir = Matrix4x4.Identity.RotateY(-QuarterTurnUnits).TransformPosition(negatedNormalXZ);
		Vector3 toTargetXZ = NormalizePlanar(targetPoint.X - origin.X, targetPoint.Z - origin.Z, out _);

		Vector3 chosenDir = Vector3.Dot(toTargetXZ, rightDir) <= 0.0f ? rightDir : leftDir;
		double scale = 20.0;
		if (state.BlockedStreak >= 20)
		{
			return new Vector3(
				(float)(origin.X - scale * chosenDir.X),
				origin.Y,
				(float)(origin.Z - scale * chosenDir.Z));
		}

		return new Vector3(
			(float)(scale * chosenDir.X + origin.X),
			origin.Y,
			(float)(scale * chosenDir.Z + origin.Z));
	}

	/// <summary>
	/// Evaluates two opposing box edges relative to <paramref name="probePoint"/> and selects the closer clearance direction (<c>0x007B20AC</c>).
	/// </summary>
	/// <param name="firstA">Start corner of the first edge.</param>
	/// <param name="firstB">End corner of the first edge.</param>
	/// <param name="secondA">Start corner of the second edge.</param>
	/// <param name="secondB">End corner of the second edge.</param>
	/// <param name="probePoint">The reference query point.</param>
	/// <param name="selectedDir">Receives the chosen unit edge direction (or summed tie-breaker).</param>
	/// <param name="clearanceDistance">Receives the clearance distance margin.</param>
	[Original(0x007B20AC)]
	public static void SelectBestAvoidanceRay(
		Vector3 firstA,
		Vector3 firstB,
		Vector3 secondA,
		Vector3 secondB,
		Vector3 probePoint,
		out Vector3 selectedDir,
		out float clearanceDistance)
	{
		Vector3 dirA = Vector3.Subtract(firstA, firstB);
		float lenA = dirA.Length();
		if (lenA != 0.0f)
			Vector3.Normalize(ref dirA);

		Vector3 dirB = Vector3.Subtract(secondA, secondB);
		float lenB = dirB.Length();
		if (lenB != 0.0f)
			Vector3.Normalize(ref dirB);

		double scoreA = ScoreEdgeCandidate(firstA, firstB, dirA, lenA, probePoint, out double distA);
		double scoreB = ScoreEdgeCandidate(secondA, secondB, dirB, lenB, probePoint, out double distB);

		if (distB < distA)
		{
			clearanceDistance = (float)(scoreA + 10.0);
			selectedDir = dirA;
			return;
		}

		if (distB != distA)
		{
			clearanceDistance = (float)(scoreB + 10.0);
			selectedDir = dirB;
			return;
		}

		clearanceDistance = 7.0f;
		selectedDir = new Vector3(
			(float)((dirA.X + dirB.X) * 0.5),
			(float)((dirA.Y + dirB.Y) * 0.5),
			(float)((dirA.Z + dirB.Z) * 0.5));
	}

	/// <summary>
	/// Computes an unstick recovery coordinate using either the owner's oriented bounding box or concentric ring steering (<c>0x007B1AD0</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	/// <returns>The computed unstick recovery point.</returns>
	[Original(0x007B1AD0)]
	public static Vector3 ComputeUnstickWaypoint(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		PartnerFollowActor owner = state.Owner ?? throw new InvalidOperationException("Follower owner is required.");
		float halfDepth = owner.UnstickBoxHalfDepth;
		Vector3 boxCenter = owner.UnstickBoxCenter;
		float halfWidth = owner.UnstickBoxHalfWidth;

		bool useOrientedBox = owner.UnstickProbeMode != 0 && (halfWidth > 12.0f || owner.UnstickProbeMode != 1 || halfWidth != halfDepth);
		if (!useOrientedBox)
			return ComputeRingUnstickWaypoint(state, owner, halfDepth, boxCenter);

		Matrix4x4 rotation = Matrix4x4.Identity.RotateY(owner.RotationY + QuarterTurnUnits);
		Vector3 side = rotation.TransformPosition(new Vector3(halfDepth, 0.0f, 0.0f));
		Vector3 forward = rotation.TransformPosition(new Vector3(0.0f, 0.0f, halfWidth));

		Vector3 c0 = Vector3.Add(boxCenter, side);
		Vector3 c1 = Vector3.Subtract(boxCenter, side);
		Vector3 c2 = Vector3.Add(boxCenter, forward);
		Vector3 c3 = Vector3.Subtract(boxCenter, forward);

		Vector3 targetPos = state.Target?.Entity?.Position ?? default;
		Vector3 toBox = Vector3.Subtract(targetPos, boxCenter);
		if (toBox.Length() != 0.0f)
			Vector3.Normalize(ref toBox);

		Vector3 ownerPos = owner.Entity?.Position ?? default;
		SelectBestAvoidanceRay(c0, c1, c2, c3, ownerPos, out Vector3 edgeDir, out float radius);
		Vector3 chosenDir = new(edgeDir.X, edgeDir.Y, edgeDir.Z);
		if (Vector3.Dot(toBox, chosenDir) < 0.0f)
			chosenDir = new Vector3(-chosenDir.X, chosenDir.Y, -chosenDir.Z);

		Vector3 ownerAim = owner.Entity?.AimPoint ?? default;
		Vector3 result = new(
			(float)((double)chosenDir.X * radius + ownerPos.X),
			(float)((double)chosenDir.Y * radius + ownerAim.Y),
			(float)((double)chosenDir.Z * radius + ownerPos.Z));

		Vector3 safePoint = default;
		if (TryStepBackFromObstacle(ownerAim, result, ref safePoint))
			result = safePoint;

		if (state.BlockedStreak > 15)
		{
			Vector3 perpDir = new(chosenDir.Z, 0.0f, chosenDir.X);
			if (Vector3.Dot(toBox, perpDir) < 0.0f)
				perpDir = new Vector3(-perpDir.X, perpDir.Y, -perpDir.Z);

			result = new Vector3(
				(float)((double)perpDir.X * radius + ownerPos.X),
				ownerAim.Y,
				(float)((double)perpDir.Z * radius + ownerPos.Z));
		}

		return result;
	}

	/// <summary>
	/// Advances obstacle raycast steering, intermediate detour waypoints, and tangent wall-sliding (<c>0x007B1298</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	[Original(0x007B1298)]
	public static void UpdateObstacleSteering(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		PartnerFollowActor? owner = state.Owner;
		FieldEntityEntry? ownerEntity = owner?.Entity;
		Vector3 ownerAim = ownerEntity?.AimPoint ?? default;

		Vector3 toAnchor = Vector3.Subtract(state.AnchorPosition, ownerAim);
		float fullDistance = toAnchor.Length();
		if (fullDistance != 0.0f)
			Vector3.Normalize(ref toAnchor);

		double halfwayDist = (double)fullDistance * 0.5;
		Vector3 midpoint = new(
			(float)(toAnchor.X * halfwayDist + ownerAim.X),
			(float)(toAnchor.Y * halfwayDist + ownerAim.Y),
			(float)(toAnchor.Z * halfwayDist + ownerAim.Z));

		Vector3 hitPoint = default;
		Vector3 hitNormal = default;
		if (!TryTraceSightRay(ownerAim, state.AnchorPosition, ref hitPoint, ref hitNormal))
		{
			if ((owner?.StateFlags & 0x20u) != 0)
			{
				Vector3 unstick = ComputeUnstickWaypoint(state);
				if (state.BlockedStreak < 30)
				{
					state.ChasePosition = unstick;
				}
				else
				{
					if (state.PreviousStreak > 15)
						state.BlockedStreak = 0;
					state.ChasePosition = midpoint;
				}
			}
			else if ((owner?.StateFlags & 0x80u) != 0)
			{
				state.ChasePosition = midpoint;
			}
			else if (state.BlockedStreak >= 15 && state.BlockedStreak < 30 && state.Target?.Entity is { } targetEntity)
			{
				Vector3 targetDelta = Vector3.Subtract(targetEntity.Position, owner!.FlankReferencePoint);
				state.ChasePosition = ComputePerpendicularOffset(state, ownerAim, targetDelta, targetEntity.Position);
			}
			else
			{
				if (state.PreviousStreak > 15)
					state.BlockedStreak = 0;
				state.ChasePosition = midpoint;
			}

			state.NavigationFlags &= ~NavFlagDetourActive;
			state.ObstacleBypassTicks = 0;
			return;
		}

		Vector3 detourWaypoint = default;
		Vector3 detourClear = default;
		bool clear = TryFindClearFlankPoint(state, ownerAim, hitPoint, hitNormal, ref detourWaypoint, ref detourClear);

		if ((state.NavigationFlags & NavFlagDetourActive) == 0)
		{
			if (clear)
			{
				state.Waypoint = detourClear;
			}
			else
			{
				state.Waypoint = new Vector3(detourWaypoint.X, state.AnchorPosition.Y, detourWaypoint.Z);
				Vector3 stepped = default;
				if (TryStepBackFromObstacle(ownerAim, state.Waypoint, ref stepped))
					state.Waypoint = stepped;
			}

			Vector3 tangentXZ = NormalizePlanar(
				state.AnchorPosition.X - state.Waypoint.X,
				state.AnchorPosition.Z - state.Waypoint.Z,
				out _);
			state.ObstacleTangent = tangentXZ;
			state.NavigationFlags |= NavFlagDetourActive;
		}

		if (clear)
		{
			state.ObstacleBypassTicks = 0;
			if ((state.NavigationFlags & NavFlagDetourTangent) == 0)
			{
				state.ChasePosition = detourClear;
				return;
			}

			Vector3 ownerPos = ownerEntity?.Position ?? default;
			float chaseToOwnerXZ = new Vector3(state.ChasePosition.X - ownerPos.X, 0.0f, state.ChasePosition.Z - ownerPos.Z).Length();
			if (!(chaseToOwnerXZ > 1.5f))
			{
				state.ChasePosition = detourClear;
				state.NavigationFlags &= ~NavFlagDetourTangent;
			}
			return;
		}

		if ((state.NavigationFlags & NavFlagDetourTangent) != 0)
		{
			Vector3 ownerPos = ownerEntity?.Position ?? default;
			float chaseToOwnerXZ = new Vector3(state.ChasePosition.X - ownerPos.X, 0.0f, state.ChasePosition.Z - ownerPos.Z).Length();
			if (chaseToOwnerXZ > 5.0f)
			{
				short ticks = (short)(state.ObstacleBypassTicks + 1);
				state.ObstacleBypassTicks = ticks >= 100 ? (short)100 : ticks;
				return;
			}

			Vector3 stepped = default;
			if (TryStepBackFromObstacle(ownerAim, detourWaypoint, ref stepped))
				state.ChasePosition = stepped;
			else
				state.ChasePosition = detourWaypoint;

			state.NavigationFlags &= ~NavFlagDetourTangent;
			int nextTicks = state.ObstacleBypassTicks + 1;
			state.ObstacleBypassTicks = nextTicks >= 100 ? (short)100 : (short)nextTicks;
			return;
		}

		state.ObstacleBypassTicks = 0;
		state.ChasePosition = state.Waypoint;
		Vector3 ownerPosWalk = ownerEntity?.Position ?? default;
		float walkDistXZ = new Vector3(state.ChasePosition.X - ownerPosWalk.X, 0.0f, state.ChasePosition.Z - ownerPosWalk.Z).Length();
		if (walkDistXZ < 1.0f)
		{
			state.ChasePosition = new Vector3(
				(float)((double)state.ObstacleTangent.X * 40.0 + state.Waypoint.X),
				(float)((double)state.ObstacleTangent.Y * 40.0 + state.Waypoint.Y),
				(float)((double)state.ObstacleTangent.Z * 40.0 + state.Waypoint.Z));
			state.ObstacleBypassTicks = 0;
			state.NavigationFlags = (state.NavigationFlags | NavFlagDetourTangent) & ~NavFlagDetourActive;
		}
	}

	/// <summary>
	/// Checks distance between committed destination and current chase position, updating idle/walk action timers (<c>0x007B267C</c>).
	/// </summary>
	/// <param name="state">The follower navigation state.</param>
	/// <returns><see langword="true"/> when within <c>100.0</c> squared planar units or below the <c>30</c>-streak force cutoff.</returns>
	[Original(0x007B267C)]
	public static bool UpdateStuckActionState(PartnerFollowState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		double planarSq = state.Destination.PlanarDistanceSquared(state.ChasePosition);
		if (!(planarSq > 100.0))
			return false;

		if (state.BlockedStreak <= 30)
		{
			if (state.BlockedStreak == 0 && (state.NavigationFlags & NavFlagMoveTimerActive) != 0)
			{
				state.MoveTimer = 0;
				state.ActionTimer = 0;
				uint flags = state.NavigationFlags;
				if (state.ActionId != 0x18)
				{
					state.ActionId = 0x18;
					flags |= NavFlagActionDirty;
				}
				state.NavigationFlags = flags & ~NavFlagMoveTimerActive;
			}
			return true;
		}

		state.BlockedStreak = 30;
		state.NavigationFlags |= NavFlagMoveTimerActive;
		if (state.MoveTimer == 0)
		{
			state.ActionTimer = 0;
			if (state.ActionId != 7)
			{
				state.ActionId = 7;
				state.NavigationFlags |= NavFlagActionDirty;
			}
		}

		int nextMove = state.MoveTimer + 1;
		state.MoveTimer = nextMove >= 300 ? (short)0 : (short)nextMove;
		return false;
	}

	private static Vector3 ComputeRingUnstickWaypoint(
		PartnerFollowState state,
		PartnerFollowActor owner,
		float radiusBase,
		Vector3 ringCenter)
	{
		float ringRadius = radiusBase + 20.0f;
		FieldEntityEntry? ownerEntity = owner.Entity;
		Vector3 ownerPos = ownerEntity?.Position ?? default;

		Vector3 radial = NormalizePlanar(ownerPos.X - ringCenter.X, ownerPos.Z - ringCenter.Z, out _);
		Vector3 tangent = NormalizePlanar(ownerPos.Z - ringCenter.Z, -(ownerPos.X - ringCenter.X), out _);
		Vector3 anchorToCenter = NormalizePlanar(state.AnchorPosition.X - ringCenter.X, state.AnchorPosition.Z - ringCenter.Z, out _);

		if (Vector3.Dot(tangent, anchorToCenter) < 0.0f)
			tangent = new Vector3(-tangent.X, tangent.Y, -tangent.Z);

		Vector3 combined = Vector3.Add(tangent, radial);
		if (combined.Length() != 0.0f)
			Vector3.Normalize(ref combined);

		double sign = state.BlockedStreak > 10 ? -1.0 : 1.0;
		return new Vector3(
			(float)(sign * combined.X * ringRadius + ringCenter.X),
			(float)(sign * combined.Y * ringRadius + ringCenter.Y),
			(float)(sign * combined.Z * ringRadius + ringCenter.Z));
	}

	private static double ScoreEdgeCandidate(
		Vector3 edgeStart,
		Vector3 edgeEnd,
		Vector3 edgeDir,
		float edgeLength,
		Vector3 probePoint,
		out double lineDistance)
	{
		lineDistance = StageCellVisibility.DistancePointToLine(probePoint, edgeEnd, edgeDir, out Vector3 closest);
		Vector3 midpoint = new(
			(float)((edgeStart.X + edgeEnd.X) * 0.5),
			(float)((edgeStart.Y + edgeEnd.Y) * 0.5),
			(float)((edgeStart.Z + edgeEnd.Z) * 0.5));
		double midDist = Vector3.Distance(midpoint, closest);
		double halfLen = (double)edgeLength * 0.5;
		double score = (halfLen + 10.0) - midDist;
		return score < 0.0 ? halfLen : score;
	}

	private static Vector3 NormalizePlanar(float dx, float dz, out float length)
	{
		Vector3 v = new(dx, 0.0f, dz);
		length = v.Length();
		if (length != 0.0f)
			Vector3.Normalize(ref v);
		return v;
	}
}
