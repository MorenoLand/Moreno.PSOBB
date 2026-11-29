using PsoBB.Mathematics;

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

	/// <summary>Resets test hooks on <see cref="CombatActorLocomotion"/>.</summary>
	public static void ResetHooks() => FloorProbeHandler = null;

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
}
