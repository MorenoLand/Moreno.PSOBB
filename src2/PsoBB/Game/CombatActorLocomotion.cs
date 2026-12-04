using PsoBB.Mathematics;
using PsoBB.Save;

namespace PsoBB.Game;

/// <summary>
/// Implements combat actor kinematics, gravity floor clamping, safe vector normalization,
/// knockback impulse calculation, TP clamping, and weighted random selection (<c>0x00772358..0x00782868</c>).
/// </summary>
public static class CombatActorLocomotion
{
	private const float GravityAcceleration = -0.1088888868689537f;

	/// <summary>Floor collision probe delegate matching <c>0x007B4C58</c> (<c>(ref position, mask) =&gt; hitFound</c>).</summary>
	public delegate bool FloorProbeDelegate(ref Vector3 position, uint searchMask);

	/// <summary>
	/// Gets or sets the floor collision probe callback invoked by <see cref="UpdateGravityAndGroundClamp"/> (<c>0x007B4C58</c>).
	/// </summary>
	public static FloorProbeDelegate? FloorProbeHandler { get; set; }

	/// <summary>
	/// Gets or sets the optional wall-segment intersection override invoked by <see cref="CheckBlockedSegment"/> (<c>0x00780D3C</c>).
	/// Defaults to <see cref="GroundCollisionTracer.TraceWallSegment"/> when unset.
	/// </summary>
	public static Func<Vector3, Vector3, bool>? WallSegmentBlockedHandler { get; set; }

	/// <summary>
	/// Gets or sets the optional general-segment intersection override invoked during navigation validation (<c>0x0077FFFC</c>).
	/// Defaults to <see cref="GroundCollisionTracer.TraceSegment"/> when unset.
	/// </summary>
	public static Func<Vector3, Vector3, bool>? GeneralSegmentBlockedHandler { get; set; }

	/// <summary>Gets or sets the squared 300-unit XZ wall probe clamp threshold (<c>0x00A9B1A0 = 90000.0f</c>).</summary>
	[OriginalGlobal(0x00A9B1A0)]
	public static float WallProbeMaxDistSq { get; set; } = 90000.0f;

	/// <summary>Resets test hooks and globals on <see cref="CombatActorLocomotion"/>.</summary>
	public static void ResetHooks()
	{
		FloorProbeHandler = null;
		WallSegmentBlockedHandler = null;
		GeneralSegmentBlockedHandler = null;
		WallProbeMaxDistSq = 90000.0f;
	}

	/// <summary>
	/// Rotates <paramref name="actor"/>'s <see cref="CombatDamageActor.Yaw"/> toward its <see cref="CombatDamageActor.TargetPosition"/> by at most <paramref name="maxTurnStep"/> (<c>0x00772358</c>).
	/// </summary>
	/// <param name="actor">The actor to turn.</param>
	/// <param name="maxTurnStep">Maximum signed 16-bit turn step per update.</param>
	/// <returns>Remaining unsigned angular difference after stepping.</returns>
	[Original(0x00772358)]
	public static int TurnTowardDestination(CombatDamageActor actor, int maxTurnStep)
	{
		ArgumentNullException.ThrowIfNull(actor);
		double dx = actor.TargetPosition.X - actor.Position.X;
		double dz = actor.TargetPosition.Z - actor.Position.Z;
		int desiredYaw = (int)(Math.Atan2(dx, dz) * 65536.0 / 6.283184051513672);
		ushort newYaw = Angle.StepTowards(unchecked((ushort)actor.Yaw), unchecked((ushort)desiredYaw), maxTurnStep);
		actor.Yaw = newYaw;
		return Angle.Difference(newYaw, unchecked((ushort)desiredYaw));
	}

	/// <summary>
	/// Integrates downward gravity into <paramref name="actor"/>'s vertical velocity and clamps Y position to detected floor height (<c>0x00772B44</c>).
	/// </summary>
	/// <param name="actor">The actor whose vertical position and velocity update.</param>
	/// <param name="heightOffset">Hover offset added above the sampled floor height.</param>
	/// <param name="outFloorPosition">Optional floor contact output when probe hits.</param>
	/// <returns>Updated <see cref="CombatDamageActor.StateFlags"/> (<c>0x800000</c> bit set while grounded).</returns>
	[Original(0x00772B44)]
	public static uint UpdateGravityAndGroundClamp(CombatDamageActor actor, float heightOffset, out Vector3 outFloorPosition)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 probePos = actor.Position;
		bool foundFloor = FloorProbeHandler?.Invoke(ref probePos, actor.FloorSearchMask) ?? false;
		outFloorPosition = probePos;

		if (!foundFloor)
		{
			actor.StateFlags &= 0xFF7FFFFFu;
			return actor.StateFlags;
		}

		double nextVy = GravityAcceleration + actor.Velocity.Y;
		double targetY = probePos.Y + heightOffset;
		double steppedY = actor.Position.Y + nextVy;
		if (steppedY > targetY)
		{
			actor.Position = new Vector3(actor.Position.X, (float)steppedY, actor.Position.Z);
			actor.Velocity = new Vector3(actor.Velocity.X, (float)nextVy, actor.Velocity.Z);
			actor.StateFlags &= 0xFF7FFFFFu;
		}
		else
		{
			actor.Position = new Vector3(actor.Position.X, (float)targetY, actor.Position.Z);
			actor.StateFlags |= 0x800000u;
			actor.Velocity = new Vector3(actor.Velocity.X, 0.0f, actor.Velocity.Z);
		}

		return actor.StateFlags;
	}

	/// <summary>
	/// Safely normalizes <paramref name="vector"/>, zeroing it when degenerate or when normalization yields a non-finite length (<c>0x00782868</c>).
	/// </summary>
	/// <param name="vector">The vector normalized in place.</param>
	/// <returns>The original length, or <c>0.0</c> if zeroed.</returns>
	[Original(0x00782868)]
	public static double NormalizeSafe(ref Vector3 vector)
	{
		if (vector.Length() == 0.0f)
		{
			vector = default;
			return 0.0;
		}

		float normalizedLen = (float)Vector3.Normalize(ref vector);
		if ((BitConverter.SingleToUInt32Bits(normalizedLen) & 0x7F800000u) == 0x7F800000u)
		{
			vector = default;
			return 0.0;
		}

		return normalizedLen;
	}

	/// <summary>
	/// Applies horizontal knockback impulse to <paramref name="target"/> away from <paramref name="attacker"/> scaled by template resistance (<c>0x007774A0</c>).
	/// </summary>
	/// <param name="target">The defending actor receiving knockback velocity.</param>
	/// <param name="attacker">The attacking actor supplying source position.</param>
	[Original(0x007774A0)]
	public static void ApplyKnockbackImpulse(CombatDamageActor target, CombatDamageActor attacker)
	{
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(attacker);
		if (target.ActionState == 2 || (target.StateFlags & 0x4000800u) != 0)
			return;

		Vector3 delta = Vector3.Subtract(attacker.Position, target.Position);
		if (delta.X * delta.X + delta.Z * delta.Z >= 9.999999747378752e-06f)
		{
			double mag = 0.0;
			if (target.HasKnockbackTemplate)
				mag = 20.0f - target.KnockbackResist;
			if (mag < 0.0)
				mag = 0.0;

			NormalizeSafe(ref delta);
			double inv = -mag;
			target.Velocity = new Vector3((float)(delta.X * inv), target.Velocity.Y, (float)(delta.Z * inv));
		}
		else
		{
			target.Velocity = new Vector3(0.0f, target.Velocity.Y, 0.0f);
		}
	}

	/// <summary>
	/// Copies <paramref name="source"/>'s <see cref="CombatDamageActor.OwnerMasterEntityId"/> onto <paramref name="target"/> when unset (<c>0x007776D0</c>).
	/// </summary>
	[Original(0x007776D0)]
	public static int InheritMissingMasterId(CombatDamageActor target, CombatDamageActor? source)
	{
		ArgumentNullException.ThrowIfNull(target);
		int result = target.OwnerMasterEntityId;
		if (source is not null && result == ushort.MaxValue)
		{
			result = source.OwnerMasterEntityId;
			target.OwnerMasterEntityId = unchecked((ushort)result);
		}
		return result;
	}

	/// <summary>
	/// Clamps <paramref name="actor"/>'s <see cref="CombatDamageActor.CurrentTp"/> into <c>[0, MaxTp]</c> (<c>0x007776F8</c>).
	/// </summary>
	[Original(0x007776F8)]
	public static int ClampCurrentTp(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		int tp = actor.CurrentTp;
		if (tp < 0)
		{
			actor.CurrentTp = 0;
			return 0;
		}
		if (actor.MaxTp < tp)
		{
			actor.CurrentTp = actor.MaxTp;
			return actor.MaxTp;
		}
		return tp;
	}

	/// <summary>
	/// Adds pending velocity vector (<c>+0x30C..+0x314</c>) onto <paramref name="actor"/>'s position (<c>0x00777724</c>).
	/// </summary>
	[Original(0x00777724)]
	public static void ApplyPendingVelocity(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		actor.Position = new Vector3(
			actor.Position.X + actor.Velocity.X,
			actor.Position.Y + actor.Velocity.Y,
			actor.Position.Z + actor.Velocity.Z);
	}

	/// <summary>
	/// Clears <paramref name="actor"/>'s pending velocity vector (<c>+0x30C..+0x314</c>) to zero (<c>0x0077774C</c>).
	/// </summary>
	[Original(0x0077774C)]
	public static void ClearPendingVelocity(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		actor.Velocity = default;
	}

	/// <summary>
	/// Draws a weighted random index from non-negative weight table <paramref name="weights"/> using <paramref name="actor"/>'s PRNG (<c>0x0077776C</c>).
	/// The table terminates at the first negative entry.
	/// </summary>
	/// <param name="actor">The actor supplying the PRNG state.</param>
	/// <param name="weights">Weight table terminated by a negative sentinel.</param>
	/// <returns>Zero-based selected entry index, or <c>0</c> if empty or zero-weight.</returns>
	[Original(0x0077776C)]
	public static int SelectWeightedRandomIndex(CombatDamageActor actor, ReadOnlySpan<int> weights)
	{
		ArgumentNullException.ThrowIfNull(actor);
		int count = 0;
		while (count < weights.Length && weights[count] >= 0)
			count++;

		if (count <= 0)
			return 0;

		int[] cumulative = new int[count];
		int running = 0;
		for (int i = 0; i < count; i++)
		{
			running += weights[i];
			cumulative[i] = running;
		}

		if (running == 0)
			return 0;

		uint word = actor.CombatPrng?.NextWord() ?? 0u;
		long target = (long)(word * (double)running / 4294967296.0);
		int idx = 0;
		while (idx < count && target >= cumulative[idx])
			idx++;

		return idx;
	}

	/// <summary>
	/// Validates floor reachability and wall/segment clearance toward <paramref name="destination"/> and stores it as <see cref="CombatDamageActor.TargetPosition"/> (<c>0x00771C8C</c>).
	/// </summary>
	[Original(0x00771C8C)]
	public static bool TryValidateNavigationTarget(CombatDamageActor actor, Vector3 destination, byte flags)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 probe = destination;
		if (!ProbeFloorPoint(ref probe, out byte probeFlags))
			return false;

		if (!ValidateSteppedPoint(actor, probe, flags))
			return false;

		actor.TargetPosition = destination;
		return true;
	}

	/// <summary>
	/// Tests whether the straight segment from <paramref name="actor"/>'s world origin to <paramref name="targetPoint"/> is blocked by walls,
	/// clamping long XZ probes to 300 units (<c>0x00771E14</c>).
	/// </summary>
	[Original(0x00771E14)]
	public static bool CheckBlockedSegment(CombatDamageActor actor, Vector3 targetPoint)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 delta = Vector3.Subtract(targetPoint, actor.DefaultHitOrigin);
		Vector3 probeEnd;
		if ((double)delta.X * delta.X + (double)delta.Z * delta.Z > WallProbeMaxDistSq)
		{
			int angle = TurnAngleFromXz(delta.X, delta.Z);
			Vector3 clamped = RotateVectorY(new Vector3(0.0f, 0.0f, 300.0f), angle);
			probeEnd = Vector3.Add(clamped, actor.DefaultHitOrigin);
		}
		else
		{
			probeEnd = targetPoint;
		}

		return IsWallSegmentBlocked(actor.DefaultHitOrigin, probeEnd);
	}

	/// <summary>
	/// Verifies walkable floor at <paramref name="probePoint"/> and commits <see cref="CombatDamageActor.Position"/> to <see cref="CombatDamageActor.StartPosition"/> (<c>0x00771F1C</c>).
	/// </summary>
	[Original(0x00771F1C)]
	public static bool CommitStartPositionIfWalkable(CombatDamageActor actor, Vector3 probePoint)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (!ProbeFloorPoint(ref probePoint, out _))
			return false;

		actor.StartPosition = actor.Position;
		return true;
	}

	/// <summary>
	/// Sets <paramref name="actor"/>'s horizontal XZ velocity along the direction from <paramref name="start"/> to <paramref name="target"/> at <paramref name="speed"/> (<c>0x00771F5C</c>).
	/// </summary>
	[Original(0x00771F5C)]
	public static void ComputeHorizontalSteerVelocity(CombatDamageActor actor, float speed, Vector3 start, Vector3 target)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 delta = Vector3.Subtract(target, start);
		if ((double)delta.X * delta.X + (double)delta.Z * delta.Z >= 9.999999747378752e-06f)
		{
			int yaw = TurnAngleFromXz(delta.X, delta.Z);
			Vector3 vel = RotateVectorY(new Vector3(0.0f, 0.0f, speed), yaw);
			actor.Velocity = new Vector3(vel.X, actor.Velocity.Y, vel.Z);
		}
		else
		{
			actor.Velocity = new Vector3(0.0f, actor.Velocity.Y, 0.0f);
		}
	}

	/// <summary>
	/// Chooses a random wander waypoint within (<paramref name="wanderRadiusX"/>, <paramref name="wanderRadiusZ"/>) around <see cref="CombatDamageActor.HomePosition"/>
	/// and advances toward the active waypoint (<c>0x00772054</c>).
	/// </summary>
	[Original(0x00772054)]
	public static double TryWanderStep(CombatDamageActor actor, float reachRadius, float wanderRadiusX, float wanderRadiusZ, int maxTurnStep)
	{
		ArgumentNullException.ThrowIfNull(actor);
		double distSq = actor.DefaultHitOrigin.PlanarDistanceSquared(actor.TargetPosition);
		if (distSq < reachRadius * reachRadius || (actor.OnCheckIdleElapsed?.Invoke(150) ?? false))
		{
			int angle = (int)(MagicDamageCalculator.NextCombatRandomUnit(actor) * 360.0f * 65536.0f / 360.0f);
			Vector3 dir = RotateVectorY(new Vector3(0.0f, 0.0f, 1.0f), angle);
			Vector3 candidate = Vector3.Add(new Vector3(dir.X * wanderRadiusX, dir.Y, dir.Z * wanderRadiusZ), actor.HomePosition);

			if (ProbeFloorPoint(ref candidate, out byte probeFlags) && ValidateSteppedPoint(actor, candidate, probeFlags))
				actor.TargetPosition = candidate;

			actor.Velocity = new Vector3(0.0f, actor.Velocity.Y, 0.0f);
			actor.WanderTickCounter = 0;
			return distSq;
		}

		FinishLocomotionStep(actor, reachRadius, maxTurnStep);
		actor.WanderTickCounter++;
		return actor.TargetPosition.PlanarDistanceSquared(actor.DefaultHitOrigin);
	}

	/// <summary>
	/// Attempts a retreat/sidestep relative to <paramref name="threatPoint"/> and updates horizontal velocity at <paramref name="speed"/> (<c>0x007723E0</c>).
	/// </summary>
	[Original(0x007723E0)]
	public static double TryDashTowardTarget(CombatDamageActor actor, float speed, Vector3 threatPoint)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if (!TryRetreatOrSidestep(actor, threatPoint))
			return 0.0;

		CommitStartPositionIfWalkable(actor, actor.DefaultHitOrigin);
		ComputeHorizontalSteerVelocity(actor, speed, actor.StartPosition, actor.TargetPosition);
		actor.OnStepPostUpdate?.Invoke();
		return threatPoint.PlanarDistanceSquared(actor.Position);
	}

	/// <summary>
	/// Computes a 1-unit opposite direction step away from <paramref name="threatPoint"/> and validates wall/floor clearance (<c>0x0077246C</c>).
	/// </summary>
	[Original(0x0077246C)]
	public static bool TryRetreatOrSidestep(CombatDamageActor actor, Vector3 threatPoint)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 delta = Vector3.Subtract(threatPoint, actor.DefaultHitOrigin);
		delta = RotateVectorY(delta, 0x8000);
		if (delta.Length() <= 9.999999747378752e-06f)
			return false;

		Vector3.Normalize(ref delta);
		Vector3 candidate = Vector3.Add(delta, actor.DefaultHitOrigin);
		if (!ProbeFloorPoint(ref candidate, out byte probeFlags))
			return false;

		if (!ValidateSteppedPoint(actor, candidate, probeFlags))
			return false;

		actor.TargetPosition = candidate;
		return true;
	}

	/// <summary>
	/// Advances <paramref name="actor"/> toward <paramref name="targetPoint"/>, stepping along floor-clamped waypoints (<c>0x007726D0</c>).
	/// </summary>
	[Original(0x007726D0)]
	public static double TryPursueTarget(CombatDamageActor actor, float speed, float stepRadius, int maxTurnStep, Vector3 targetPoint)
	{
		ArgumentNullException.ThrowIfNull(actor);
		double distOrigin = actor.DefaultHitOrigin.PlanarDistanceSquared(actor.StartPosition);
		double distGoal = actor.StartPosition.PlanarDistanceSquared(actor.TargetPosition);
		double distDirect = actor.DefaultHitOrigin.PlanarDistanceSquared(actor.TargetPosition);

		if (stepRadius * stepRadius <= distOrigin
			|| distGoal < 9.999999747378752e-06f
			|| distDirect < 9.999999747378752e-06f
			|| (actor.OnCheckIdleElapsed?.Invoke(150) ?? false))
		{
			Vector3 delta = Vector3.Subtract(targetPoint, actor.DefaultHitOrigin);
			int yaw = TurnAngleFromXz(delta.X, delta.Z);
			Vector3 stepped = Vector3.Add(RotateVectorY(new Vector3(0.0f, 0.0f, stepRadius), yaw), actor.DefaultHitOrigin);

			if (ProbeFloorPoint(ref stepped, out byte probeFlags) && ValidateSteppedPoint(actor, stepped, probeFlags))
			{
				actor.TargetPosition = stepped;
				CommitStartPositionIfWalkable(actor, actor.DefaultHitOrigin);
			}
		}

		FinishLocomotionStep(actor, speed, maxTurnStep);
		return targetPoint.PlanarDistanceSquared(actor.DefaultHitOrigin);
	}

	/// <summary>
	/// Advances <paramref name="actor"/> one frame straight toward <paramref name="destination"/> at <paramref name="speed"/> (<c>0x00772A14</c>).
	/// </summary>
	[Original(0x00772A14)]
	public static double AdvanceAlongStep(CombatDamageActor actor, float speed, Vector3 destination)
	{
		ArgumentNullException.ThrowIfNull(actor);
		actor.TargetPosition = destination;
		actor.StartPosition = actor.DefaultHitOrigin;
		ComputeHorizontalSteerVelocity(actor, speed, actor.DefaultHitOrigin, destination);
		actor.Position = new Vector3(
			actor.Position.X + actor.Velocity.X,
			actor.Position.Y,
			actor.Position.Z + actor.Velocity.Z);
		return destination.PlanarDistanceSquared(actor.Position);
	}

	/// <summary>
	/// Steers <paramref name="actor"/> toward <paramref name="waypoint"/> with navigation validation and idle stall detection (<c>0x00772AA0</c>).
	/// </summary>
	[Original(0x00772AA0)]
	public static double TryStepWithFloorSnap(CombatDamageActor actor, float animSpeed, int maxTurnStep, Vector3 waypoint, byte flags)
	{
		ArgumentNullException.ThrowIfNull(actor);
		double distSq = actor.TargetPosition.PlanarDistanceSquared(actor.Position);
		if (distSq < 9.999999747378752e-06f || (actor.OnCheckIdleElapsed?.Invoke(30) ?? false))
		{
			if (TryValidateNavigationTarget(actor, waypoint, flags))
				CommitStartPositionIfWalkable(actor, actor.DefaultHitOrigin);
		}

		FinishLocomotionStep(actor, animSpeed, maxTurnStep);
		return waypoint.PlanarDistanceSquared(actor.Position);
	}

	/// <summary>
	/// Scales the planar direction heading of <paramref name="direction"/> to <paramref name="length"/> (<c>0x00694090</c>).
	/// </summary>
	[Original(0x00694090)]
	public static Vector3 ScalePlanarVectorByLength(Vector3 direction, double length)
	{
		float mag = (float)length;
		int angle = TurnAngleFromXz(direction.X, direction.Z);
		return new Vector3(
			(float)(FixedPointTrigonometry.Sine(angle) * mag),
			0.0f,
			(float)(FixedPointTrigonometry.Cosine(angle) * mag));
	}

	/// <summary>
	/// Reprojects the scalar magnitude of <paramref name="magnitudeSource"/> onto the planar heading of
	/// <paramref name="directionSource"/> (<c>0x00694064</c>).
	/// </summary>
	[Original(0x00694064)]
	public static Vector3 ProjectPlanarDirection(Vector3 magnitudeSource, Vector3 directionSource) =>
		ScalePlanarVectorByLength(directionSource, magnitudeSource.Length());

	/// <summary>
	/// Removes the component of <paramref name="vector"/> along <paramref name="unitNormal"/> (<c>0x0069410C</c>).
	/// </summary>
	[Original(0x0069410C)]
	public static Vector3 ProjectSlideAlongNormal(Vector3 vector, Vector3 unitNormal)
	{
		double negDot = -Vector3.Dot(vector, unitNormal);
		return new Vector3(
			(float)(unitNormal.X * negDot + vector.X),
			(float)(unitNormal.Y * negDot + vector.Y),
			(float)(negDot * unitNormal.Z + vector.Z));
	}

	/// <summary>
	/// Checks whether boundary enforcement is active and <paramref name="candidatePosition"/> meets
	/// or exceeds <see cref="CombatDamageActor.BoundaryMinDistanceSquared"/> from <see cref="CombatDamageActor.BoundaryAnchor"/> (<c>0x00694148</c>).
	/// </summary>
	[Original(0x00694148)]
	public static bool HasExceededBoundaryDistance(CombatDamageActor actor, Vector3 candidatePosition)
	{
		ArgumentNullException.ThrowIfNull(actor);
		if ((actor.NavigationFlags & 1u) == 0)
			return false;

		double dx = actor.BoundaryAnchor.X - candidatePosition.X;
		double dz = actor.BoundaryAnchor.Z - candidatePosition.Z;
		return dx * dx + dz * dz >= actor.BoundaryMinDistanceSquared;
	}

	/// <summary>
	/// Performs two-pass sphere-sweep wall detection and tangential slide adjustment on <paramref name="actor"/> (<c>0x00693900</c>).
	/// </summary>
	/// <returns>The blocking <see cref="SphereSweepResult"/> when obstructed, or <see langword="null"/> when clear or slid cleanly.</returns>
	[Original(0x00693900)]
	public static SphereSweepResult? ResolveWallSlideAvoidance(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		const float ProbeHeightOffsetY = 5.0f;
		const float SweepRadiusPadding = 4.0f;
		const float SurfacePushEpsilon = 9.999999747378752e-06f;
		const float HeadOnDotThreshold = -0.8700000047683716f;
		const uint WallSweepMask = 10400u;

		if (SystemSave.BuildMode() == 1)
		{
			int buildYaw = TurnAngleFromXz(actor.Velocity.X, actor.Velocity.Z);
			float dist = actor.Velocity.Length() + actor.NavColliderRadius;
			Vector3 segStart = new(actor.Position.X, ProbeHeightOffsetY + actor.Position.Y, actor.Position.Z);
			Vector3 segEnd = new(
				segStart.X + (float)FixedPointTrigonometry.Sine(buildYaw) * dist,
				segStart.Y,
				segStart.Z + (float)FixedPointTrigonometry.Cosine(buildYaw) * dist);
			GroundCollisionTracer.TraceSegment(segStart, segEnd, WallSweepMask);
			return null;
		}

		float radius = actor.NavColliderRadius;
		Vector3 probeVel = new(actor.Velocity.X, 0.0f, actor.Velocity.Z);
		float velLen = probeVel.Length();
		float sweepDist = velLen + radius;
		Vector3 probeOrigin = new(actor.Position.X, ProbeHeightOffsetY + actor.Position.Y, actor.Position.Z);
		int heading = TurnAngleFromXz(probeVel.X, probeVel.Z);

		Vector3[] singleOffset =
		[
			new Vector3(
				(float)FixedPointTrigonometry.Sine(heading) * sweepDist,
				0.0f,
				(float)FixedPointTrigonometry.Cosine(heading) * sweepDist),
		];

		SphereSweepQuery query = new()
		{
			LayerMask = WallSweepMask,
			Center = probeOrigin,
			Radius = sweepDist + SweepRadiusPadding,
			Offsets = singleOffset,
		};

		SphereSweepResult? firstHit = GroundCollisionTracer.TraceSphereSweep(query);
		if (firstHit is not null)
		{
			int hitIdx = firstHit.BestIndex;
			Vector3 hitNormal = firstHit.Hits[hitIdx].Normal;
			Vector3 normVel = probeVel;
			NormalizeSafe(ref normVel);
			if (Vector3.Dot(normVel, hitNormal) > HeadOnDotThreshold)
			{
				Vector3 endpoint = Vector3.Add(probeOrigin, singleOffset[hitIdx]);
				Vector3 penetration = Vector3.Subtract(endpoint, firstHit.Hits[hitIdx].Position);
				Vector3 slideDir = ProjectSlideAlongNormal(penetration, hitNormal);
				Vector3 toLookahead = Vector3.Subtract(actor.LookaheadTarget, probeOrigin);
				toLookahead = new Vector3(toLookahead.X, 0.0f, toLookahead.Z);
				Vector3 projectedTarget = ProjectPlanarDirection(toLookahead, slideDir);
				actor.LookaheadTarget = new Vector3(
					projectedTarget.X + actor.Position.X,
					actor.LookaheadTarget.Y,
					projectedTarget.Z + actor.Position.Z);
				actor.Velocity = ProjectPlanarDirection(actor.Velocity, slideDir);
				firstHit = null;
			}
		}

		Vector3[] offsets = new Vector3[8];
		Vector3 activeVel = actor.Velocity;
		query.Offsets = offsets;
		query.Center = new Vector3(activeVel.X + actor.Position.X, probeOrigin.Y, activeVel.Z + actor.Position.Z);
		query.Radius = radius;
		BuildRingProbeOffsets(offsets, heading, radius);

		SphereSweepResult? ringHit = GroundCollisionTracer.TraceSphereSweepCached(query);
		if (ringHit is null)
			return firstHit;

		int hitIdx2 = ringHit.BestIndex;
		Vector3 hitNormal2 = ringHit.Hits[hitIdx2].Normal;
		Vector3 dir2 = activeVel;
		NormalizeSafe(ref dir2);
		double dot2 = Vector3.Dot(dir2, hitNormal2);
		if (dot2 <= HeadOnDotThreshold)
			return ringHit;
		if (dot2 > 0.0f)
			return null;

		float pushDist = SurfacePushEpsilon + ringHit.BestNormalProjection;
		float pushX = hitNormal2.X * pushDist;
		float pushZ = hitNormal2.Z * pushDist;
		Vector3 pushedCenter = new(query.Center.X + pushX, probeOrigin.Y, query.Center.Z + pushZ);

		int toWaypointYaw = Angle.HeadingBetween(pushedCenter, actor.LookaheadTarget);
		ushort smoothed = Angle.SmoothedMidpoint(unchecked((ushort)actor.Yaw), unchecked((ushort)toWaypointYaw));
		ushort midYaw = Angle.Midpoint(smoothed, unchecked((ushort)toWaypointYaw));
		Vector3 nextStep = new(
			(float)(FixedPointTrigonometry.Sine(midYaw) * actor.ForwardStepSpeed),
			0.0f,
			(float)(FixedPointTrigonometry.Cosine(midYaw) * actor.ForwardStepSpeed));

		Vector3 firstRingVec = offsets[hitIdx2];
		query.Center = new Vector3(pushedCenter.X + nextStep.X, probeOrigin.Y, pushedCenter.Z + nextStep.Z);
		BuildRingProbeOffsets(offsets, TurnAngleFromXz(nextStep.X, nextStep.Z), radius);

		SphereSweepResult? followUpHit = GroundCollisionTracer.TraceSphereSweepCached(query);
		if (followUpHit is not null)
		{
			Vector3 followRingVec = offsets[followUpHit.BestIndex];
			Vector3 perpVel = new(-actor.Velocity.Z, 0.0f, actor.Velocity.X);
			if (Vector3.Dot(perpVel, followRingVec) * Vector3.Dot(perpVel, firstRingVec) < 0.0f)
				return ringHit;
		}

		actor.Position = new Vector3(pushX + actor.Position.X, actor.Position.Y, pushZ + actor.Position.Z);
		return null;
	}

	/// <summary>
	/// Evaluates next-step position validity, wall-slide blocking, push-out locks, and arena boundaries (<c>0x00693844</c>).
	/// </summary>
	/// <returns><c>0</c>=clear, <c>1</c>=invalid move, <c>2</c>=wall blocked, <c>3</c>=boundary exceeded, <c>4</c>=collider locked.</returns>
	[Original(0x00693844)]
	public static int EvaluateMovementStepStatus(CombatDamageActor actor)
	{
		ArgumentNullException.ThrowIfNull(actor);
		Vector3 nextPos = Vector3.Add(actor.Position, actor.Velocity);
		if (!(actor.OnValidateMovePosition?.Invoke(actor, nextPos) ?? true))
		{
			ClearPendingVelocity(actor);
			return 1;
		}

		if (ResolveWallSlideAvoidance(actor) is not null)
		{
			ClearPendingVelocity(actor);
			return 2;
		}

		if ((actor.PrimaryColliderFlags & 0x380000u) != 0 && (actor.PrimaryColliderFlags & 0x1C00000u) != 0)
		{
			ClearPendingVelocity(actor);
			return 4;
		}

		if (HasExceededBoundaryDistance(actor, nextPos))
		{
			ClearPendingVelocity(actor);
			return 3;
		}

		return 0;
	}

	private static void BuildRingProbeOffsets(Vector3[] offsets, int startAngle, float radius)
	{
		int angle = startAngle;
		for (int i = 0; i < 8; i++)
		{
			offsets[i] = new Vector3(
				(float)FixedPointTrigonometry.Sine(angle) * radius,
				0.0f,
				(float)FixedPointTrigonometry.Cosine(angle) * radius);
			angle += 0x2000;
		}
	}

	private static void FinishLocomotionStep(CombatDamageActor actor, float animSpeed, int maxTurnStep)
	{
		TurnTowardDestination(actor, maxTurnStep);
		actor.OnUpdateWalkAnimation?.Invoke(animSpeed, actor.Yaw);
		actor.OnStepPostUpdate?.Invoke();
	}

	private static bool ValidateSteppedPoint(CombatDamageActor actor, Vector3 probePoint, byte flags)
	{
		float y = (flags & 1) != 0 ? probePoint.Y + actor.DefaultHitOrigin.Y - actor.Position.Y : actor.DefaultHitOrigin.Y;
		Vector3 checkPos = new(probePoint.X, y, probePoint.Z);

		if (actor.HasNavCollider && actor.NavColliderRadius != 0.0f)
		{
			Vector3 delta = Vector3.Subtract(checkPos, actor.DefaultHitOrigin);
			int yaw = TurnAngleFromXz(delta.X, delta.Z);
			Vector3 standoff = RotateVectorY(new Vector3(0.0f, 0.0f, actor.NavColliderRadius), yaw);
			checkPos = Vector3.Add(checkPos, standoff);
		}

		if ((flags & 2) == 0 && CheckBlockedSegment(actor, checkPos))
			return false;

		if ((flags & 4) == 0 && IsGeneralSegmentBlocked(actor.DefaultHitOrigin, checkPos))
			return false;

		return true;
	}

	private static bool ProbeFloorPoint(ref Vector3 position, out byte probeFlags)
	{
		probeFlags = 1;
		return FloorProbeHandler?.Invoke(ref position, 0u) ?? false;
	}

	private static bool IsWallSegmentBlocked(Vector3 start, Vector3 end) =>
		WallSegmentBlockedHandler?.Invoke(start, end) ?? (GroundCollisionTracer.TraceWallSegment(start, end) is not null);

	private static bool IsGeneralSegmentBlocked(Vector3 start, Vector3 end) =>
		GeneralSegmentBlockedHandler?.Invoke(start, end) ?? (GroundCollisionTracer.TraceSegment(start, end, uint.MaxValue) is not null);

	private static int TurnAngleFromXz(float dx, float dz) =>
		(int)(Math.Atan2(dx, dz) * 65536.0 / 6.283184051513672);

	private static Vector3 RotateVectorY(Vector3 vector, int angle) =>
		Matrix4x4.Identity.RotateY(angle).TransformDirectionScaled(vector, normalize: false);
}
