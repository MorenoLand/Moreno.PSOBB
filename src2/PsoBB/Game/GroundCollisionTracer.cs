using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// Represents one collision triangle tested by <see cref="GroundCollisionTracer"/> (<c>0x24</c> bytes per entry).
/// </summary>
public readonly record struct CollisionTriangle(
	ushort Vertex0,
	ushort Vertex1,
	ushort Vertex2,
	ushort Flags,
	Vector3 Normal,
	Vector3 Center,
	float Radius);

/// <summary>
/// Represents one collision spatial sector referenced by stage ground queries.
/// </summary>
public sealed class CollisionSector
{
	/// <summary>Gets or sets the sector bounding center (<c>+0x04..+0x0C</c>).</summary>
	public Vector3 Center { get; set; }

	/// <summary>Gets or sets the sector XZ bounding radius (<c>+0x10</c>).</summary>
	public float Radius { get; set; }

	/// <summary>Gets or sets the sector layer and exclusion flags (<c>+0x14</c>).</summary>
	public uint Flags { get; set; }

	/// <summary>Gets or sets the indexed vertex positions (<c>+0x04</c>).</summary>
	public Vector3[] Vertices { get; set; } = [];

	/// <summary>Gets or sets the collision triangles (<c>+0x0C</c>).</summary>
	public CollisionTriangle[] Triangles { get; set; } = [];
}

/// <summary>
/// Stores one 28-byte floor contact record inside <see cref="GroundCollisionTracer.HitResults"/>.
/// </summary>
public struct GroundHitSlot
{
	/// <summary>The world-space hit position (<c>+0x00..+0x08</c>).</summary>
	public Vector3 Position;

	/// <summary>The hit surface normal (<c>+0x0C..+0x14</c>).</summary>
	public Vector3 Normal;

	/// <summary>The matched triangle flags (<c>+0x18</c>).</summary>
	public uint Flags;
}

/// <summary>
/// Controls how <see cref="GroundCollisionTracer.RayTestTriangle"/> records hits.
/// </summary>
public enum RayHitMode
{
	/// <summary>Mode <c>0</c>: keeps closest <c>t &lt; ClosestRayT</c>, sets <c>RayHitFlag = true</c>, writes slot 0.</summary>
	Closest = 0,

	/// <summary>Mode <c>1</c>: overwrites slot 0 unconditionally and sets <c>RayHitFlag = true</c>.</summary>
	First = 1,

	/// <summary>Mode <c>2</c>: appends up to 32 hits into <see cref="GroundCollisionTracer.RayHitResults"/> and sets <c>RayHitFlag = true</c>.</summary>
	CollectAll = 2,

	/// <summary>Mode <c>3</c>: updates closest <c>t &lt; ClosestRayT</c> in slot 0 without modifying <c>RayHitFlag</c>.</summary>
	ClosestSilent = 3,
}

/// <summary>
/// Input descriptor for <see cref="GroundCollisionTracer.TraceSphereSweep"/> (<c>0x1C</c> bytes).
/// </summary>
public sealed class SphereSweepQuery
{
	/// <summary>Gets or sets the world-space probe origin (<c>+0x0C..+0x14</c>).</summary>
	public Vector3 Center { get; set; }

	/// <summary>Gets or sets the horizontal sphere padding radius added to sector/triangle radii (<c>+0x04</c>).</summary>
	public float Radius { get; set; }

	/// <summary>Gets or sets the sector and triangle layer mask (<c>+0x08</c>).</summary>
	public uint LayerMask { get; set; }

	/// <summary>Gets or sets the per-ray offset vectors relative to <see cref="Center"/> (<c>+0x00</c> count, <c>+0x18</c> pointer).</summary>
	public Vector3[] Offsets { get; set; } = [];
}

/// <summary>
/// Stores one triangle gathered into <see cref="GroundCollisionTracer.ScratchTriangles"/> along with its owning vertices.
/// </summary>
public readonly record struct CollectedCollisionTriangle(CollisionTriangle Triangle, Vector3[] Vertices);

/// <summary>
/// Result returned by <see cref="GroundCollisionTracer.TraceSphereSweep"/> (<c>0x00A9BC9C</c>, <c>16</c> bytes).
/// </summary>
public sealed class SphereSweepResult
{
	/// <summary>Gets or sets whether any probe intersected a candidate triangle (<c>+0x00</c>).</summary>
	public bool Hit { get; set; }

	/// <summary>Gets or sets the per-probe hit record buffer (<c>+0x04</c>).</summary>
	public GroundHitSlot[] Hits { get; set; } = [];

	/// <summary>Gets or sets the index of the probe with maximum planar normal projection (<c>+0x08</c>).</summary>
	public int BestIndex { get; set; } = -1;

	/// <summary>Gets or sets the maximum planar normal projection <c>|(probe - hit) · normal|</c> (<c>+0x0C</c>).</summary>
	public float BestNormalProjection { get; set; } = -1.0f;
}

/// <summary>
/// Traces downward vertical floor probes, segment rays, and multi-ray sphere sweeps against stage collision sectors
/// (<c>0x0077FFFC</c>, <c>0x00780284</c>, <c>0x00780630</c>, <c>0x007806DC</c>, <c>0x00780874</c>, <c>0x00780D3C</c>, <c>0x00780FC0</c>).
/// </summary>
public static class GroundCollisionTracer
{
	private const float EdgeEpsilon = -1e-4f;
	private const float MinUpwardNormalY = 1e-5f;
	private const float MinSegmentLengthSq = 1e-5f;
	private const float SweepDeltaY = -10000.0f;
	private const float SentinelBestT = 2.0f;
	private const float RayMinT = 0.0f;
	private const float RayMaxT = 1.0f;
	private const float RayMinPlaneDistance = 1e-5f;
	private const float RayMinNegativeDot = -1e-5f;
	private const uint PrimaryMaskFilter = 0xFFFFFFE1u;
	private const uint ExcludedSectorFlag = 0x40000000u;
	private const ushort WallLayerMask = 0x8000;
	private const int MaxAllQuerySectors = 255;
	private const int MaxCachedQuerySectors = 14;
	private const int MaxRayCollectHits = 32;
	private const int MaxCollectedTriangles = 511;

	/// <summary>Gets or sets the active stage sector table (<c>0x00AAB3F0</c>).</summary>
	[OriginalGlobal(0x00AAB3F0)]
	public static IReadOnlyList<CollisionSector?>? StageSectors { get; set; }

	/// <summary>Gets or sets the hit-layer bitmask produced by the last trace (<c>0x00A9BC84</c>).</summary>
	[OriginalGlobal(0x00A9BC84)]
	public static uint HitMask { get; set; }

	/// <summary>
	/// Gets the five 28-byte contact slots written by <see cref="TraceGround"/> (<c>0x00A9BC88</c>):
	/// slot 0 = primary closest floor hit, 1 = layer <c>0x10</c>, 2 = layer <c>0x04</c>, 3 = layer <c>0x02</c>, 4 = layer <c>0x08</c>.
	/// </summary>
	[OriginalGlobal(0x00A9BC88)]
	public static GroundHitSlot[] HitResults { get; } = new GroundHitSlot[5];

	/// <summary>Gets or sets whether a general ray trace hit (<c>0x00A9BC8C</c>).</summary>
	[OriginalGlobal(0x00A9BC8C)]
	public static bool RayHitFlag { get; set; }

	/// <summary>Gets or sets the 0-based write cursor for <see cref="RayHitResults"/> (<c>0x00A9BC90</c>).</summary>
	[OriginalGlobal(0x00A9BC90)]
	public static int RayHitCursor { get; set; }

	/// <summary>Gets or sets the closest normalized ray hit distance <c>t</c> (<c>0x00A9BC94</c>).</summary>
	[OriginalGlobal(0x00A9BC94)]
	public static float ClosestRayT { get; set; } = 1.0f;

	/// <summary>Gets or sets the number of hits collected in <see cref="RayHitMode.CollectAll"/> (<c>0x00A9BC98</c>).</summary>
	[OriginalGlobal(0x00A9BC98)]
	public static int RayHitCount { get; set; }

	/// <summary>Gets the 32-slot hit buffer populated by <see cref="RayTestTriangle"/>.</summary>
	public static GroundHitSlot[] RayHitResults { get; } = new GroundHitSlot[MaxRayCollectHits];

	/// <summary>Gets the scratch collected triangle list populated by <see cref="TraceSphereSweep"/> (<c>0x00A9BC80</c>).</summary>
	[OriginalGlobal(0x00A9BC80)]
	public static List<CollectedCollisionTriangle> ScratchTriangles { get; } = [];

	/// <summary>Gets the sphere sweep output state updated by <see cref="TraceSphereSweep"/> (<c>0x00A9BC9C</c>).</summary>
	[OriginalGlobal(0x00A9BC9C)]
	public static SphereSweepResult SphereSweepOutput { get; } = new() { Hits = RayHitResults };

	/// <summary>Gets the scratch sector list filled by <see cref="QueryAllSectors"/> (<c>0x00A9B500</c>).</summary>
	[OriginalGlobal(0x00A9B500)]
	public static List<CollisionSector> ScratchSectors { get; } = [];

	/// <summary>Gets or sets the sweep target endpoint (<c>0x00AAB4C0</c>).</summary>
	[OriginalGlobal(0x00AAB4C0)]
	public static Vector3 SweepEnd { get; set; }

	/// <summary>
	/// Resets all collision tracer globals to clean defaults.
	/// </summary>
	public static void ResetGlobals()
	{
		StageSectors = null;
		HitMask = 0;
		Array.Clear(HitResults);
		RayHitFlag = false;
		RayHitCursor = 0;
		ClosestRayT = 1.0f;
		RayHitCount = 0;
		Array.Clear(RayHitResults);
		ScratchTriangles.Clear();
		SphereSweepOutput.Hit = false;
		SphereSweepOutput.Hits = RayHitResults;
		SphereSweepOutput.BestIndex = -1;
		SphereSweepOutput.BestNormalProjection = -1.0f;
		ScratchSectors.Clear();
		SweepEnd = default;
	}

	/// <summary>
	/// Tests a directed 3D ray segment (<paramref name="rayOrigin"/> + <c>t *</c> <paramref name="rayDelta"/>, <c>t in [0, 1]</c>)
	/// against a single front-facing collision triangle (<c>0x00780284</c>).
	/// </summary>
	/// <param name="rayOrigin">The segment origin.</param>
	/// <param name="rayDelta">The segment direction and length vector.</param>
	/// <param name="layerMask">Triangle layer mask.</param>
	/// <param name="triangle">The collision triangle.</param>
	/// <param name="vertices">The sector vertex array indexed by <paramref name="triangle"/>.</param>
	/// <param name="mode">Hit recording mode (<c>0..3</c>).</param>
	/// <returns><see langword="true"/> when the ray intersects and passes mode capacity checks; otherwise <see langword="false"/>.</returns>
	[Original(0x00780284)]
	public static bool RayTestTriangle(
		Vector3 rayOrigin,
		Vector3 rayDelta,
		ushort layerMask,
		in CollisionTriangle triangle,
		ReadOnlySpan<Vector3> vertices,
		RayHitMode mode)
	{
		if ((triangle.Flags & layerMask) == 0)
			return false;

		double denom = Vector3.Dot(rayDelta, triangle.Normal);
		if (denom >= RayMinNegativeDot)
			return false;

		Vector3 v0 = vertices[triangle.Vertex0];
		double planeDist = Vector3.Dot(Vector3.Subtract(rayOrigin, v0), triangle.Normal);
		if (planeDist <= RayMinPlaneDistance)
			return false;

		float t = (float)((float)planeDist / -denom);
		if (t > RayMaxT || t < RayMinT)
			return false;

		Vector3 hit = new(
			(float)((double)rayDelta.X * t + rayOrigin.X),
			(float)((double)rayDelta.Y * t + rayOrigin.Y),
			(float)((double)rayDelta.Z * t + rayOrigin.Z));
		SweepEnd = hit;

		Vector3 d0 = Vector3.Subtract(hit, v0);
		Vector3 d1 = Vector3.Subtract(hit, vertices[triangle.Vertex1]);
		Vector3.Cross(d0, d1, out Vector3 c01);
		if (Vector3.Dot(c01, triangle.Normal) < RayMinT)
			return false;

		Vector3 d2 = Vector3.Subtract(hit, vertices[triangle.Vertex2]);
		Vector3.Cross(d1, d2, out Vector3 c12);
		if (Vector3.Dot(c12, triangle.Normal) < RayMinT)
			return false;

		Vector3.Cross(d2, d0, out Vector3 c20);
		if (Vector3.Dot(c20, triangle.Normal) < RayMinT)
			return false;

		GroundHitSlot record = new() { Position = hit, Normal = triangle.Normal, Flags = triangle.Flags };
		switch (mode)
		{
			case RayHitMode.Closest:
				if (t < ClosestRayT)
				{
					ClosestRayT = t;
					RayHitFlag = true;
					RayHitResults[RayHitCursor] = record;
				}
				return true;

			case RayHitMode.First:
				RayHitFlag = true;
				RayHitResults[RayHitCursor] = record;
				return true;

			case RayHitMode.CollectAll:
				if (RayHitCount >= MaxRayCollectHits)
					return false;
				RayHitFlag = true;
				RayHitResults[RayHitCursor++] = record;
				RayHitCount++;
				return true;

			case RayHitMode.ClosestSilent:
				if (t < ClosestRayT)
				{
					ClosestRayT = t;
					RayHitResults[RayHitCursor] = record;
				}
				return true;

			default:
				return true;
		}
	}

	/// <summary>
	/// Collects up to 255 active stage sectors within horizontal range matching <paramref name="layerMask"/> and sweeps against them.
	/// </summary>
	/// <param name="position">The world-space ray origin.</param>
	/// <param name="layerMask">The collision triangle/sector bitmask.</param>
	/// <returns>The active <see cref="HitResults"/> array when a primary hit occurred; otherwise <see langword="null"/>.</returns>
	[Original(0x00780630)]
	public static GroundHitSlot[]? QueryAllSectors(Vector3 position, uint layerMask)
	{
		CollectMatchingSectors(position, layerMask, excludedFlags: 0u, ScratchSectors, MaxAllQuerySectors, radiusPadding: 0.0f);
		return ScratchSectors.Count > 0 && TraceGround(position, layerMask, ScratchSectors) != 0 ? HitResults : null;
	}

	/// <summary>
	/// Attempts a ground trace against <paramref name="cachedSectors"/>, refreshing it from <see cref="StageSectors"/> if no primary hit is found.
	/// </summary>
	/// <param name="position">The world-space ray origin.</param>
	/// <param name="cachedSectors">Caller-owned cache list refreshed with up to 14 matching sectors on miss.</param>
	/// <param name="layerMask">The collision layer bitmask.</param>
	/// <returns>The active <see cref="HitResults"/> array when a primary hit occurred; otherwise <see langword="null"/>.</returns>
	[Original(0x007806DC)]
	public static GroundHitSlot[]? QueryCachedOrAllSectors(Vector3 position, List<CollisionSector> cachedSectors, uint layerMask)
	{
		ArgumentNullException.ThrowIfNull(cachedSectors);
		if (cachedSectors.Count > 0 && TraceGround(position, layerMask, cachedSectors) != 0)
			return HitResults;

		CollectMatchingSectors(position, layerMask, ExcludedSectorFlag, cachedSectors, MaxCachedQuerySectors, radiusPadding: 0.0f);
		return cachedSectors.Count > 0 && TraceGround(position, layerMask, cachedSectors) != 0 ? HitResults : null;
	}

	/// <summary>
	/// Traces a 3D line segment from <paramref name="start"/> to <paramref name="end"/> against all matching stage
	/// sectors using <see cref="RayHitMode.Closest"/> (<c>0x0077FFFC</c>).
	/// </summary>
	/// <param name="start">Segment start position.</param>
	/// <param name="end">Segment end position.</param>
	/// <param name="layerMask">Sector and triangle collision layer bitmask.</param>
	/// <returns>The updated <see cref="HitResults"/> array if an intersection occurred; otherwise <see langword="null"/>.</returns>
	[Original(0x0077FFFC)]
	public static GroundHitSlot[]? TraceSegment(Vector3 start, Vector3 end, uint layerMask) =>
		TraceSegmentCore(start, end, layerMask, wallOnly: false);

	/// <summary>
	/// Traces a 3D line segment from <paramref name="start"/> to <paramref name="end"/> against wall-flagged
	/// (<c>0x8000</c>) stage sectors, stopping on the first hit (<c>0x00780D3C</c>).
	/// </summary>
	/// <param name="start">Segment start position.</param>
	/// <param name="end">Segment end position.</param>
	/// <returns>The updated <see cref="HitResults"/> array if a wall blocked the segment; otherwise <see langword="null"/>.</returns>
	[Original(0x00780D3C)]
	public static GroundHitSlot[]? TraceWallSegment(Vector3 start, Vector3 end) =>
		TraceSegmentCore(start, end, WallLayerMask, wallOnly: true);

	private static GroundHitSlot[]? TraceSegmentCore(Vector3 start, Vector3 end, uint layerMask, bool wallOnly)
	{
		Vector3 delta = Vector3.Subtract(end, start);
		float len3d = delta.Length();
		float xzLenSq = (float)((double)delta.X * delta.X + (double)delta.Z * delta.Z);
		if (xzLenSq == 0.0f)
			xzLenSq = MinSegmentLengthSq;

		float invXzLenSq = (float)(1.0f / xzLenSq);
		float prefilterLength = wallOnly ? (float)Math.Sqrt(xzLenSq) : len3d;

		ScratchSectors.Clear();
		IReadOnlyList<CollisionSector?>? all = StageSectors;
		if (all is not null)
		{
			for (int i = 0; i < all.Count; i++)
			{
				CollisionSector? sector = all[i];
				if (sector is null)
					break;
				if ((sector.Flags & layerMask) == 0)
					continue;

				double dx = (double)sector.Center.X - start.X;
				double dz = (double)sector.Center.Z - start.Z;
				double prefilterDistSq = wallOnly
					? Vector3.Subtract(sector.Center, start).LengthSquared()
					: dx * dx + dz * dz;
				double prefilterRadius = (double)prefilterLength + sector.Radius;
				if (prefilterRadius * prefilterRadius < prefilterDistSq)
					continue;

				double segDistSq = ComputeSegmentDistanceSq2D(start, end, delta, xzLenSq, invXzLenSq, sector.Center, dx, dz);
				if ((double)sector.Radius * sector.Radius < segDistSq)
					continue;

				if (ScratchSectors.Count >= MaxAllQuerySectors)
					break;
				ScratchSectors.Add(sector);
			}
		}

		if (ScratchSectors.Count == 0)
			return null;

		HitMask = 0;
		RayHitFlag = false;
		RayHitCursor = 0;
		if (!wallOnly)
			ClosestRayT = SentinelBestT;

		Vector3 segDelta = Vector3.Subtract(end, start);
		RayHitMode mode = wallOnly ? RayHitMode.First : RayHitMode.Closest;
		for (int s = 0; s < ScratchSectors.Count; s++)
		{
			CollisionSector sector = ScratchSectors[s];
			CollisionTriangle[] tris = sector.Triangles;
			for (int t = 0; t < tris.Length; t++)
			{
				if (RayTestTriangle(start, segDelta, (ushort)layerMask, in tris[t], sector.Vertices, mode) && wallOnly)
				{
					HitMask = 1u;
					HitResults[0] = RayHitResults[0];
					return HitResults;
				}
			}
		}

		if (wallOnly || !RayHitFlag)
			return null;

		HitMask = 1u;
		HitResults[0] = RayHitResults[0];
		return HitResults;
	}

	private static double ComputeSegmentDistanceSq2D(
		Vector3 start,
		Vector3 end,
		Vector3 delta,
		float xzLenSq,
		float invXzLenSq,
		Vector3 center,
		double dx,
		double dz)
	{
		double dot = delta.X * dx + delta.Z * dz;
		if (dot <= 0.0f)
			return dx * dx + dz * dz;

		if (dot < xzLenSq)
		{
			double t = dot * invXzLenSq;
			double px = dx + (double)(-delta.X) * t;
			double pz = dz + t * (double)(-delta.Z);
			return px * px + pz * pz;
		}

		double ex = (double)end.X - center.X;
		double ez = (double)end.Z - center.Z;
		return ex * ex + ez * ez;
	}

	/// <summary>
	/// Gathers matching sectors and triangles within horizontal range of <paramref name="query"/>, sweeps every probe
	/// offset via <see cref="RayTestTriangle"/> in <see cref="RayHitMode.ClosestSilent"/>, and selects the hit with
	/// the highest planar normal projection (<c>0x00780FC0</c>).
	/// </summary>
	/// <param name="query">Sphere center, padding radius, layer mask, and per-probe delta offsets.</param>
	/// <returns>The shared <see cref="SphereSweepOutput"/> when any probe hits; otherwise <see langword="null"/>.</returns>
	[Original(0x00780FC0)]
	public static SphereSweepResult? TraceSphereSweep(SphereSweepQuery query)
	{
		ArgumentNullException.ThrowIfNull(query);
		CollectMatchingSectors(query.Center, query.LayerMask, excludedFlags: 0u, ScratchSectors, MaxAllQuerySectors, query.Radius);

		ScratchTriangles.Clear();
		for (int s = 0; s < ScratchSectors.Count && ScratchTriangles.Count < MaxCollectedTriangles; s++)
		{
			CollisionSector sector = ScratchSectors[s];
			CollisionTriangle[] tris = sector.Triangles;
			for (int tIdx = 0; tIdx < tris.Length; tIdx++)
			{
				ref readonly CollisionTriangle tri = ref tris[tIdx];
				float dx = tri.Center.X - query.Center.X;
				float dz = tri.Center.Z - query.Center.Z;
				float combinedRadius = tri.Radius + query.Radius;
				if (combinedRadius * combinedRadius < dx * dx + dz * dz)
					continue;

				if (ScratchTriangles.Count >= MaxCollectedTriangles)
					break;
				ScratchTriangles.Add(new CollectedCollisionTriangle(tri, sector.Vertices));
			}
		}

		if (ScratchTriangles.Count == 0)
			return null;

		return TraceSphereSweepCached(query);
	}

	/// <summary>
	/// Sweeps every probe offset in <paramref name="query"/> against the already-collected triangles in
	/// <see cref="ScratchTriangles"/> via <see cref="RayTestTriangle"/> in <see cref="RayHitMode.ClosestSilent"/>,
	/// returning <see cref="SphereSweepOutput"/> when any probe intersects (<c>0x007812C8</c>).
	/// </summary>
	/// <param name="query">Sphere center, layer mask, and per-probe delta offsets.</param>
	/// <returns>The shared <see cref="SphereSweepOutput"/> when any probe hits; otherwise <see langword="null"/>.</returns>
	[Original(0x007812C8)]
	public static SphereSweepResult? TraceSphereSweepCached(SphereSweepQuery query)
	{
		ArgumentNullException.ThrowIfNull(query);
		SphereSweepOutput.Hit = false;
		SphereSweepOutput.BestIndex = -1;
		SphereSweepOutput.BestNormalProjection = -1.0f;

		Vector3[] offsets = query.Offsets;
		for (int i = 0; i < offsets.Length; i++)
		{
			Vector3 off = offsets[i];
			Vector3 probe = new(query.Center.X + off.X, query.Center.Y + off.Y, query.Center.Z + off.Z);
			Vector3 delta = Vector3.Subtract(probe, query.Center);

			RayHitCursor = i;
			ClosestRayT = SentinelBestT;
			bool anyHit = false;

			for (int tIdx = 0; tIdx < ScratchTriangles.Count; tIdx++)
			{
				CollectedCollisionTriangle candidate = ScratchTriangles[tIdx];
				CollisionTriangle tri = candidate.Triangle;
				if (RayTestTriangle(query.Center, delta, (ushort)query.LayerMask, in tri, candidate.Vertices, RayHitMode.ClosestSilent))
					anyHit = true;
			}

			if (anyHit)
			{
				GroundHitSlot slot = SphereSweepOutput.Hits[i];
				float projection = FloatingPointMath.Absolute(
					(probe.X - slot.Position.X) * slot.Normal.X +
					(probe.Z - slot.Position.Z) * slot.Normal.Z);
				if (projection > SphereSweepOutput.BestNormalProjection)
				{
					SphereSweepOutput.BestNormalProjection = projection;
					SphereSweepOutput.BestIndex = i;
					SphereSweepOutput.Hit = true;
				}
			}
		}

		return SphereSweepOutput.Hit ? SphereSweepOutput : null;
	}

	/// <summary>
	/// Traces a downward vertical floor sweep from <paramref name="position"/> across <paramref name="sectors"/>,
	/// recording closest primary and auxiliary layer contacts in <see cref="HitResults"/>.
	/// </summary>
	/// <param name="position">The world-space ray origin.</param>
	/// <param name="layerMask">Bitmask controlling which triangles and auxiliary slots are captured.</param>
	/// <param name="sectors">Candidate collision sectors to test.</param>
	/// <returns><c>1</c> if a primary ground hit (<c>flags &amp; layerMask &amp; ~0x1E</c>) occurred; otherwise <c>0</c>.</returns>
	[Original(0x00780874)]
	public static uint TraceGround(Vector3 position, uint layerMask, IReadOnlyList<CollisionSector> sectors)
	{
		ArgumentNullException.ThrowIfNull(sectors);
		float bestT = SentinelBestT;
		HitMask = 0;
		SweepEnd = new Vector3(position.X, SweepDeltaY + position.Y, position.Z);

		float px = position.X;
		float py = position.Y;
		float pz = position.Z;

		for (int s = 0; s < sectors.Count; s++)
		{
			CollisionSector sector = sectors[s];
			Vector3[] vertices = sector.Vertices;
			CollisionTriangle[] triangles = sector.Triangles;
			for (int tIdx = 0; tIdx < triangles.Length; tIdx++)
			{
				ref readonly CollisionTriangle tri = ref triangles[tIdx];
				if ((tri.Flags & layerMask) == 0)
					continue;

				float cdx = tri.Center.X - px;
				float cdz = tri.Center.Z - pz;
				if (cdx * cdx + cdz * cdz > tri.Radius * tri.Radius)
					continue;

				float ny = tri.Normal.Y;
				if (ny < MinUpwardNormalY)
					continue;

				ref readonly Vector3 v0 = ref vertices[tri.Vertex0];
				ref readonly Vector3 v1 = ref vertices[tri.Vertex1];
				ref readonly Vector3 v2 = ref vertices[tri.Vertex2];
				if (v0.Y > py && v1.Y > py && v2.Y > py)
					continue;

				float d0x = v0.X - px;
				float d0z = v0.Z - pz;
				float d1x = v1.X - px;
				float d1z = v1.Z - pz;
				if (d0z * d1x - d0x * d1z < EdgeEpsilon)
					continue;

				float d2x = v2.X - px;
				float d2z = v2.Z - pz;
				if (d1z * d2x - d1x * d2z < EdgeEpsilon)
					continue;
				if (d2z * d0x - d2x * d0z < EdgeEpsilon)
					continue;

				float nx = tri.Normal.X;
				float nz = tri.Normal.Z;
				float d0y = v0.Y - py;
				float hitT = -(-(d0y * ny + d0x * nx + d0z * nz) / (ny * SweepDeltaY));
				float hitY = SweepDeltaY * hitT + py;
				Vector3 hitPos = new(px, hitY, pz);

				RecordAuxSlot(layerMask, tri.Flags, 0x10u, 1, hitPos, tri.Normal);
				RecordAuxSlot(layerMask, tri.Flags, 0x04u, 2, hitPos, tri.Normal);
				RecordAuxSlot(layerMask, tri.Flags, 0x02u, 3, hitPos, tri.Normal);
				RecordAuxSlot(layerMask, tri.Flags, 0x08u, 4, hitPos, tri.Normal);

				if ((tri.Flags & layerMask & PrimaryMaskFilter) != 0 && hitT < bestT)
				{
					bestT = hitT;
					HitMask |= 1u;
					HitResults[0] = new GroundHitSlot { Position = hitPos, Normal = tri.Normal, Flags = tri.Flags };
				}
			}
		}

		return HitMask & 1u;
	}

	private static void RecordAuxSlot(uint layerMask, ushort triFlags, uint bit, int slotIndex, Vector3 hitPos, Vector3 normal)
	{
		if ((layerMask & bit) != 0 && (triFlags & bit) != 0)
		{
			HitMask |= bit;
			HitResults[slotIndex] = new GroundHitSlot { Position = hitPos, Normal = normal, Flags = triFlags };
		}
	}

	private static void CollectMatchingSectors(
		Vector3 position,
		uint layerMask,
		uint excludedFlags,
		List<CollisionSector> output,
		int maxCount,
		float radiusPadding)
	{
		output.Clear();
		IReadOnlyList<CollisionSector?>? all = StageSectors;
		if (all is null)
			return;

		for (int i = 0; i < all.Count; i++)
		{
			CollisionSector? sector = all[i];
			if (sector is null)
				break;

			if ((sector.Flags & layerMask) == 0 || (sector.Flags & excludedFlags) != 0)
				continue;

			float dx = sector.Center.X - position.X;
			float dz = sector.Center.Z - position.Z;
			float paddedRadius = sector.Radius + radiusPadding;
			if (dx * dx + dz * dz <= paddedRadius * paddedRadius)
			{
				output.Add(sector);
				if (output.Count >= maxCount)
					break;
			}
		}
	}
}
