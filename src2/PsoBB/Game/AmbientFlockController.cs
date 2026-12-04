using PsoBB.Mathematics;
using PsoBB.Player;
using PsoBB.Scenes;

namespace PsoBB.Game;

/// <summary>
/// Represents one 68-byte ambient flock boid controlled by <see cref="AmbientFlockController"/>.
/// </summary>
public sealed class AmbientFlockBoid
{
	/// <summary>Gets or sets current local position (<c>+0x00..+0x0B</c>).</summary>
	public Vector3 Position { get; set; }

	/// <summary>Gets or sets home anchor position (<c>+0x0C..+0x17</c>).</summary>
	public Vector3 HomePosition { get; set; }

	/// <summary>Gets or sets current velocity vector (<c>+0x18..+0x23</c>).</summary>
	public Vector3 Velocity { get; set; }

	/// <summary>Gets or sets smoothed yaw angle toward home (<c>+0x24</c>).</summary>
	public int HomeYawDelta { get; set; }

	/// <summary>Gets or sets wingbeat animation phase (<c>+0x28</c>).</summary>
	public float WingPhase { get; set; }

	/// <summary>Gets or sets smoothed facing heading in 16-bit angle units (<c>+0x2C</c>).</summary>
	public short Heading { get; set; }

	/// <summary>Gets or sets desired velocity heading in 16-bit angle units (<c>+0x2E</c>).</summary>
	public short TargetHeading { get; set; }

	/// <summary>Gets or sets boid species/wing speed variant index (<c>+0x30</c>).</summary>
	public short Variant { get; set; }

	/// <summary>Gets or sets frames remaining until the next scatter impulse (<c>+0x32</c>).</summary>
	public short Cooldown { get; set; }

	/// <summary>Gets or sets reserved transient dword cleared each tick (<c>+0x34</c>).</summary>
	public int Reserved34 { get; set; }

	/// <summary>Gets or sets whether the boid is currently returning toward <see cref="HomePosition"/> (<c>+0x38</c>).</summary>
	public int ReturningHome { get; set; }
}

/// <summary>
/// Drives per-frame 3D steering, player avoidance, and wingbeat animation for stage ambient flocks (<c>0x0065A5F0</c>).
/// </summary>
public sealed class AmbientFlockController
{
	private const float HorizontalDrag = 0.9800000190734863f;
	private const float VerticalDrag = 0.8500000238418579f;
	private const float VerticalBias = 9.999999747378752e-06f;
	private const float HomeReturnThresholdSq = 10000.0f;
	private const float PlayerFleeRadiusSq = 900.0f;
	private const float SlowSpeedThresholdSq = 0.0008999999845400453f;
	private const float FleeImpulseSpeed = 0.8999999761581421f;
	private const float RandomDivisor = 32768.0f;
	private const float RandomHalfBias = -0.5f;
	private const float RandomDoubleScale = 2.0f;
	private const float BaseCooldownScale = 200.0f;
	private const float FleeCooldownScale = 0.5f;
	private const float JitterChance = 6.666666507720947f;
	private const float JitterScale = 0.019999999552965164f;
	private const float HeadingTurnRate = 0.11999999731779099f;
	private const float HomeYawTurnRate = 0.800000011920929f;
	private const double AngleScale64 = 65536.0;
	private const double TwoPi64 = 6.283184051513672;

	private static readonly float[] WingCycleLimits =
	[
		30.0f, 30.0f, 30.0f,
		5.0f, 20.0f, 30.0f,
		5.0f, 5.0f, 5.0f,
		30.0f, 30.0f, 30.0f,
		30.0f, 30.0f, 30.0f,
	];

	private static readonly float[] WingCycleSteps =
	[
		1.0f, 1.0f, 1.0f,
		0.4000000059604645f, 0.4000000059604645f, 0.4000000059604645f,
		0.4000000059604645f, 0.4000000059604645f, 0.4000000059604645f,
		0.4000000059604645f, 0.4000000059604645f, 0.4000000059604645f,
		0.0f, 0.0f, 0.0f,
	];

	/// <summary>Gets or sets the active wing cycle preset row (<c>0x00A8F87C</c>, <c>0..4</c>).</summary>
	[OriginalGlobal(0x00A8F87C)]
	public static int StageWingPreset { get; set; }

	/// <summary>Gets or sets the world origin of the flock enclosure (<c>+0x38..+0x43</c>).</summary>
	public Vector3 FlockOrigin { get; set; }

	/// <summary>Gets or sets the flock heading offset in 16-bit angle units (<c>+0x60</c>).</summary>
	public short FlockHeading { get; set; }

	/// <summary>Gets or sets the enclosure half-extents for bounce reflection (<c>+0x68..+0x73</c>).</summary>
	public Vector3 BoundsHalfExtent { get; set; }

	/// <summary>Gets or sets the advancing animation frame counter (<c>+0x98</c>).</summary>
	public int FrameIndex { get; set; }

	/// <summary>Gets or sets the managed flock boids (<c>+0x94</c> count, <c>+0xA0</c> array).</summary>
	public AmbientFlockBoid[]? Boids { get; set; }

	/// <summary>
	/// Steps every boid in <see cref="Boids"/> by one frame (<c>0x0065A5F0</c>).
	/// </summary>
	/// <param name="randomProvider">Optional RNG returning <c>0..32767</c>; defaults to <see cref="Random.Shared"/>.</param>
	[Original(0x0065A5F0)]
	public void Step(Func<int>? randomProvider = null)
	{
		AmbientFlockBoid[]? boids = Boids;
		if (boids is null || boids.Length == 0)
			return;

		Func<int> nextRand = randomProvider ?? (static () => Random.Shared.Next(0x8000));
		int remaining = boids.Length - 1;
		int presetBase = StageWingPreset * 3;

		for (int i = 0; i < boids.Length; i++, remaining--)
		{
			AmbientFlockBoid boid = boids[i];
			int schedule = FrameIndex + remaining;

			short nextCooldown = unchecked((short)(boid.Cooldown - 1));
			boid.Cooldown = nextCooldown <= 0 ? (short)0 : nextCooldown;

			float px = boid.Position.X + boid.Velocity.X;
			float py = boid.Position.Y + boid.Velocity.Y;
			float pz = boid.Position.Z + boid.Velocity.Z;
			float vx = boid.Velocity.X;
			float vy = boid.Velocity.Y;
			float vz = boid.Velocity.Z;

			if (FloatingPointMath.Absolute(px) >= BoundsHalfExtent.X)
			{
				px -= vx;
				vx = -vx;
			}
			if (FloatingPointMath.Absolute(py) >= BoundsHalfExtent.Y)
			{
				py -= vy;
				vy = -vy;
			}
			if (FloatingPointMath.Absolute(pz) >= BoundsHalfExtent.Z)
			{
				pz -= vz;
				vz = -vz;
			}

			boid.Position = new Vector3(px, py, pz);

			vx *= HorizontalDrag;
			vy = (VerticalBias + vy) * VerticalDrag;
			vz *= HorizontalDrag;
			boid.Velocity = new Vector3(vx, vy, vz);

			if (boid.ReturningHome == 1)
			{
				float hdx = boid.HomePosition.X - px;
				float hdy = boid.HomePosition.Y - py;
				float hdz = boid.HomePosition.Z - pz;
				if (hdx * hdx + hdy * hdy + hdz * hdz < HomeReturnThresholdSq)
				{
					boid.ReturningHome = 0;
				}
				else if ((schedule & 7) != 0)
				{
					schedule >>= 3;
				}
				else
				{
					continue;
				}
			}

			if ((schedule & 7) == 0 && boid.Cooldown == 0)
			{
				object? target = FieldEntityRegistry.FindById(unchecked((ushort)Scene2TransitionOverlay.DisplayId));
				PlayerCharacter? player = target as PlayerCharacter ?? (target as FieldEntityEntry)?.Target as PlayerCharacter;

				float fleeLimitSq = PlayerFleeRadiusSq;
				float relX = 0.0f;
				float relY = 0.0f;
				float relZ = 0.0f;
				float bestDistSq = PlayerFleeRadiusSq;

				if (player is not null)
				{
					double rx = (double)player.Position.X - FlockOrigin.X - px;
					double ry = (double)player.Position.Y - FlockOrigin.Y - py;
					double rz = (double)player.Position.Z - FlockOrigin.Z - pz;
					relX = (float)rx;
					relY = (float)ry;
					relZ = (float)rz;
					float distSq = (float)(rz * rz + ry * ry + rx * rx);
					bestDistSq = distSq < fleeLimitSq ? distSq : PlayerFleeRadiusSq;
				}

				if (bestDistSq < PlayerFleeRadiusSq)
				{
					boid.Cooldown = unchecked((short)(int)((double)nextRand() / RandomDivisor * BaseCooldownScale * FleeCooldownScale));
					// Native 0x0082DC9C executes fsqrt and returns in st(0) without rounding to float before fdivr.
					double fleeDist = Math.Sqrt(bestDistSq);
					double invScale = FleeImpulseSpeed / fleeDist;
					vx = -(float)(relX * invScale);
					vy = -(float)(relY * invScale);
					vz = -(float)(relZ * invScale);
				}
				else if (vx * vx + vy * vy + vz * vz <= SlowSpeedThresholdSq)
				{
					boid.Cooldown = unchecked((short)(int)((double)nextRand() / RandomDivisor * BaseCooldownScale));
					vx += (float)(((double)nextRand() / RandomDivisor + RandomHalfBias) * RandomDoubleScale * FleeImpulseSpeed);
					vy += (float)(((double)nextRand() / RandomDivisor + RandomHalfBias) * RandomDoubleScale * FleeImpulseSpeed);
					vz += (float)(((double)nextRand() / RandomDivisor + RandomHalfBias) * RandomDoubleScale * FleeImpulseSpeed);
				}
				else
				{
					float odx = px - boid.HomePosition.X;
					float ody = py - boid.HomePosition.Y;
					float odz = pz - boid.HomePosition.Z;
					if (odz * odz + ody * ody + odx * odx > HomeReturnThresholdSq)
						boid.ReturningHome = 1;
				}

				if ((double)nextRand() / RandomDivisor < JitterChance)
				{
					vx += (float)(((double)nextRand() / RandomDivisor + RandomHalfBias) * RandomDoubleScale * JitterScale);
					vy += (float)(((double)nextRand() / RandomDivisor + RandomHalfBias) * JitterScale);
					vz += (float)(((double)nextRand() / RandomDivisor + RandomHalfBias) * RandomDoubleScale * JitterScale);
				}

				boid.Velocity = new Vector3(vx, vy, vz);
			}

			int turnPhase = schedule & 3;
			short desiredHeading;
			if (FloatingPointMath.Absolute(vz) <= 0.0f || turnPhase != 0)
			{
				desiredHeading = boid.TargetHeading;
			}
			else
			{
				desiredHeading = unchecked((short)(int)(Math.Atan2(vx, vz) * AngleScale64 / TwoPi64));
				boid.TargetHeading = desiredHeading;
			}

			boid.Heading = unchecked((short)(boid.Heading + (int)((double)unchecked((short)(desiredHeading - boid.Heading)) * HeadingTurnRate)));
			if (turnPhase == 0)
			{
				short homeAngle = unchecked((short)(int)(Math.Atan2(boid.HomePosition.X - px, boid.HomePosition.Z - pz) * AngleScale64 / TwoPi64));
				short deltaAngle = unchecked((short)(homeAngle - FlockHeading - unchecked((short)boid.HomeYawDelta)));
				boid.HomeYawDelta += (int)((double)deltaAngle * HomeYawTurnRate);
			}

			uint variant = unchecked((uint)(int)boid.Variant);
			int rowIdx = variant > 2 ? presetBase : presetBase + (int)variant;
			double nextPhase = (double)boid.WingPhase + WingCycleSteps[rowIdx];
			double limit = WingCycleLimits[rowIdx];
			if (limit <= nextPhase)
				nextPhase -= limit;
			boid.WingPhase = (float)nextPhase;

			boid.Reserved34 = 0;
		}

		FrameIndex++;
	}
}
