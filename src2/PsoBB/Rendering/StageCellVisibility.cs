using PsoBB.Game;
using PsoBB.Mathematics;

namespace PsoBB.Rendering;

/// <summary>
/// Geometry bounding descriptor shared by static and animated stage instances.
/// </summary>
public sealed class StageGeometryBounds
{
	/// <summary>Gets or sets the local bounding center (<c>+0x1C..+0x24</c>).</summary>
	public Vector3 LocalCenter { get; set; }

	/// <summary>Gets or sets the bounding sphere radius (<c>+0x28</c>).</summary>
	public float Radius { get; set; }
}

/// <summary>
/// Stage static/animated geometry instance entry inspected during cell visibility passes.
/// </summary>
public sealed class StageGeometryNode
{
	/// <summary>Gets or sets the optional indirect node pointer when <c>0x200</c> is set on the ref (<c>+0x00</c>).</summary>
	public StageGeometryNode? IndirectTarget { get; set; }

	/// <summary>Gets or sets the bounding descriptor (<c>+0x04</c>).</summary>
	public StageGeometryBounds? Bounds { get; set; }

	/// <summary>Gets or sets the instance offset/position relative to the owning cell (<c>+0x08..+0x10</c>).</summary>
	public Vector3 Position { get; set; }
}

/// <summary>
/// Per-instance reference record held by a <see cref="StageVisibilityCell"/>.
/// </summary>
public sealed class StageGeometryInstanceRef
{
	/// <summary>Gets or sets the referenced geometry node (<c>+0x00</c>).</summary>
	public StageGeometryNode? Node { get; set; }

	/// <summary>Gets or sets visibility and indirection flags (<c>+0x0C</c> static / <c>+0x1C</c> animated).</summary>
	public uint Flags { get; set; }
}

/// <summary>
/// Describes one 52-byte stage PVS visibility cell entry in <see cref="StageVisibilityTable.Cells"/>.
/// </summary>
public sealed class StageVisibilityCell
{
	/// <summary>Gets or sets the cell identifier (<c>+0x00</c>; negative for non-portal leaf cells).</summary>
	public int CellId { get; set; }

	/// <summary>Gets or sets the cell world center (<c>+0x04..+0x0C</c>).</summary>
	public Vector3 Center { get; set; }

	/// <summary>Gets or sets the horizontal bounding radius (<c>+0x1C</c>).</summary>
	public float Radius { get; set; }

	/// <summary>Gets or sets the static geometry instance references (<c>+0x20</c>/<c>+0x28</c>).</summary>
	public StageGeometryInstanceRef[] StaticInstances { get; set; } = [];

	/// <summary>Gets or sets the animated geometry instance references (<c>+0x24</c>/<c>+0x2C</c>).</summary>
	public StageGeometryInstanceRef[] AnimatedInstances { get; set; } = [];

	/// <summary>Gets or sets cell visibility flags (<c>+0x30</c>; bit <c>0x10000</c> = visible, <c>0x80000</c> = parent portal cell, <c>0x100000</c> = depth-subcull pass).</summary>
	public uint Flags { get; set; }
}

/// <summary>
/// Stage PVS cell collection anchored at <c>0x00AAFCA4</c>.
/// </summary>
public sealed class StageVisibilityTable
{
	/// <summary>Gets or sets the maximum camera cull distance (<c>+0x0C</c>).</summary>
	public float MaxViewDistance { get; set; }

	/// <summary>Gets or sets the ordered array of stage visibility cells (<c>+0x10</c>, count at <c>+0x08</c>).</summary>
	public StageVisibilityCell[] Cells { get; set; } = [];
}

/// <summary>
/// Portal neighbor visibility list for a single stage cell (<c>12</c>-byte header + visible cell IDs).
/// </summary>
/// <param name="CellId">Owning portal cell identifier (<c>+0x00</c>).</param>
/// <param name="VisibleCellIds">Cell identifiers visible from <paramref name="CellId"/>.</param>
public readonly record struct PortalVisibilityEntry(int CellId, short[] VisibleCellIds);

/// <summary>
/// Stage portal adjacency table anchored at <c>0x00AAFC4C</c>.
/// </summary>
public sealed class StagePortalTable
{
	/// <summary>Gets or sets the portal adjacency entries.</summary>
	public PortalVisibilityEntry[] Entries { get; set; } = [];
}

/// <summary>
/// Mutable stage visibility controller holding the visible cell count (<c>+0x1C</c> = 28 bytes).
/// </summary>
public sealed class StageVisibilityState
{
	/// <summary>Gets or sets the number of visible cells tallied by the last pass (<c>this + 7</c> dwords).</summary>
	public int VisibleCellCount { get; set; }
}

/// <summary>
/// Evaluates stage PVS portals, camera frustum cones, and per-instance depth clipping
/// (<c>0x0078EA2C</c>, <c>0x0078EA50</c>, <c>0x0083A0DC</c>, <c>0x00807F04</c>, <c>0x00808660</c>,
/// <c>0x00807F8C</c>, <c>0x008086A8</c>, <c>0x00809098</c>).
/// </summary>
public static class StageCellVisibility
{
	private const float InitialBestCellDistanceSq = 1_000_000_000.0f;
	private const float FrustumConeDotCutoff = 0.5f;
	private const float DefaultDepthClipLimit = 10000.0f;
	private const float FrustumPassDepthFar = 600.0f;
	private const float Episode2FogDistanceBias = -25600.0f;
	private const uint VisibleFlag = 0x10000u;
	private const uint PortalCellFlag = 0x80000u;
	private const uint SubCullDepthFlag = 0x100000u;
	private const uint IndirectNodeFlag = 0x200u;

	/// <summary>Gets or sets the active stage visibility table (<c>0x00AAFCA4</c>).</summary>
	[OriginalGlobal(0x00AAFCA4)]
	public static StageVisibilityTable? ActivePvsTable { get; set; }

	/// <summary>Gets or sets the active portal neighbor table (<c>0x00AAFC4C</c>).</summary>
	[OriginalGlobal(0x00AAFC4C)]
	public static StagePortalTable? ActivePortalTable { get; set; }

	/// <summary>Gets or sets the cached camera cull distance (<c>0x00A11490</c>).</summary>
	[OriginalGlobal(0x00A11490)]
	public static float CachedCullDistance { get; set; }

	/// <summary>Gets or sets the near/mid sub-cull depth far distance (<c>0x00A11494</c>).</summary>
	[OriginalGlobal(0x00A11494)]
	public static float DepthBiasFar { get; set; }

	/// <summary>Gets or sets additional depth padding added to <see cref="DepthBiasFar"/> (<c>0x00A1148C</c>).</summary>
	[OriginalGlobal(0x00A1148C)]
	public static float DepthBiasPadding { get; set; }

	/// <summary>Resets all stage visibility globals cleanly for test isolation.</summary>
	public static void ResetGlobals()
	{
		ActivePvsTable = null;
		ActivePortalTable = null;
		CachedCullDistance = 0.0f;
		DepthBiasFar = 0.0f;
		DepthBiasPadding = 0.0f;
	}

	/// <summary>
	/// Returns the 3D squared distance between two points in double intermediate precision (<c>0x0078EA2C</c>).
	/// </summary>
	[Original(0x0078EA2C)]
	public static double DistanceSquared3D(Vector3 first, Vector3 second)
	{
		double dx = (double)first.X - second.X;
		double dy = (double)first.Y - second.Y;
		double dz = (double)first.Z - second.Z;
		return dx * dx + dy * dy + dz * dz;
	}

	/// <summary>
	/// Returns the XZ planar squared distance between two points in double intermediate precision (<c>0x0078EA50</c>).
	/// </summary>
	[Original(0x0078EA50)]
	public static double PlanarDistanceSquaredXZ(Vector3 first, Vector3 second)
	{
		double dx = (double)first.X - second.X;
		double dz = (double)first.Z - second.Z;
		return dx * dx + dz * dz;
	}

	/// <summary>
	/// Computes the Euclidean distance from <paramref name="point"/> to the ray (<paramref name="rayOrigin"/>, <paramref name="rayDir"/>)
	/// and outputs the closest point along the ray (<c>0x0083A0DC</c>).
	/// </summary>
	[Original(0x0083A0DC)]
	public static double DistancePointToLine(Vector3 point, Vector3 rayOrigin, Vector3 rayDir, out Vector3 closestPoint)
	{
		double denom = (double)rayDir.Y * rayDir.Y + (double)rayDir.X * rayDir.X + (double)rayDir.Z * rayDir.Z;
		double t = (((double)point.X - rayOrigin.X) * rayDir.X
			+ ((double)point.Y - rayOrigin.Y) * rayDir.Y
			+ ((double)point.Z - rayOrigin.Z) * rayDir.Z) / denom;

		closestPoint = new Vector3(
			(float)(rayDir.X * t + rayOrigin.X),
			(float)(rayDir.Y * t + rayOrigin.Y),
			(float)(rayDir.Z * t + rayOrigin.Z));

		double ex = point.X - closestPoint.X;
		double ey = point.Y - closestPoint.Y;
		double ez = point.Z - closestPoint.Z;
		return Math.Sqrt(ex * ex + ey * ey + ez * ez);
	}

	/// <summary>
	/// Tests whether a bounding sphere at <paramref name="sphereCenter"/> with <paramref name="radius"/>
	/// touches or lies ahead of a frustum side edge ray (<c>0x00807F04</c>).
	/// </summary>
	[Original(0x00807F04)]
	public static bool IsSphereNearFrustumEdge(Vector3 sphereCenter, Vector3 toSphereDir, Vector3 edgeDir, float radius)
	{
		if (Vector3.Dot(toSphereDir, edgeDir) < 0.0f)
			return false;

		FieldCameraController? camera = FieldCameraController.Current;
		Vector3 eye = camera?.Eye ?? default;
		Vector3 rayOrigin = new(eye.X, 0.0f, eye.Z);
		return DistancePointToLine(sphereCenter, rayOrigin, edgeDir, out _) <= radius;
	}

	/// <summary>
	/// Tests whether <paramref name="worldPos"/> transforms within the camera Z clip interval <c>[-maxDepth, 0]</c> (<c>0x00808660</c>).
	/// </summary>
	[Original(0x00808660)]
	public static bool IsPointWithinDepthClip(Vector3 worldPos, float maxDepth, in Matrix4x4 viewMatrix)
	{
		Vector3 transformed = viewMatrix.TransformPosition(worldPos);
		return transformed.Z <= 0.0f && -maxDepth <= transformed.Z;
	}

	/// <summary>
	/// Evaluates visibility for every cell and instance when no portal sector matched, checking camera cone bounds
	/// and per-instance depth clipping (<c>0x00809098</c>).
	/// </summary>
	[Original(0x00809098)]
	public static void EvaluateAllCellsFallback(StageVisibilityState state, in Matrix4x4 viewMatrix = default)
	{
		ArgumentNullException.ThrowIfNull(state);
		StageVisibilityTable? pvs = ActivePvsTable;
		if (pvs is null)
			return;

		state.VisibleCellCount = 0;
		FieldCameraController? camera = FieldCameraController.Current;
		if (camera is null)
			return;

		float maxDistSq = pvs.MaxViewDistance * pvs.MaxViewDistance;
		Vector3 forward = ComputeCameraForward(camera.YawAngle);
		bool applyEpisode2Bias = ChallengeModeManager.EpisodeModeFlag == 2;

		for (int i = 0; i < pvs.Cells.Length; i++)
		{
			StageVisibilityCell cell = pvs.Cells[i];
			if ((cell.Flags & PortalCellFlag) == 0)
			{
				bool visible = EvaluateConeCell(cell, camera, forward, maxDistSq, applyEpisode2Bias);
				cell.Flags = visible ? (cell.Flags | VisibleFlag) : (cell.Flags & ~VisibleFlag);
				if (visible)
					state.VisibleCellCount++;
			}
			else
			{
				cell.Flags |= VisibleFlag;
				UpdateCellInstanceRanges(cell, camera.Eye, viewMatrix);
			}
		}
	}

	/// <summary>
	/// Evaluates camera-cone cell visibility and performs optional frustum depth sub-culling on flagged cells (<c>0x00807F8C</c>).
	/// </summary>
	[Original(0x00807F8C)]
	public static void EvaluateFrustumAndDepthCells(StageVisibilityState state, in Matrix4x4 viewMatrix = default)
	{
		ArgumentNullException.ThrowIfNull(state);
		StageVisibilityTable? pvs = ActivePvsTable;
		if (pvs is null)
			return;

		DepthBiasFar = FrustumPassDepthFar;
		state.VisibleCellCount = 0;
		CachedCullDistance = pvs.MaxViewDistance;

		FieldCameraController? camera = FieldCameraController.Current;
		if (camera is null)
			return;

		float maxDistSq = CachedCullDistance * CachedCullDistance;
		Vector3 forward = ComputeCameraForward(camera.YawAngle);

		for (int i = 0; i < pvs.Cells.Length; i++)
		{
			StageVisibilityCell cell = pvs.Cells[i];
			if ((cell.Flags & PortalCellFlag) == 0)
			{
				bool visible = EvaluateConeCell(cell, camera, forward, maxDistSq, applyEpisode2Bias: false);
				cell.Flags = visible ? (cell.Flags | VisibleFlag) : (cell.Flags & ~VisibleFlag);
				if (visible)
					state.VisibleCellCount++;
			}
			else
			{
				cell.Flags |= VisibleFlag;
				UpdateCellInstanceRanges(cell, camera.Eye, viewMatrix);
			}
		}

		float depthLimit = DepthBiasFar + DepthBiasPadding;
		for (int i = 0; i < pvs.Cells.Length; i++)
		{
			StageVisibilityCell cell = pvs.Cells[i];
			if ((cell.Flags & SubCullDepthFlag) == 0)
				continue;

			for (int j = 0; j < cell.StaticInstances.Length; j++)
			{
				StageGeometryInstanceRef inst = cell.StaticInstances[j];
				StageGeometryNode? node = ResolveGeometryNode(inst.Node, inst.Flags);
				if (node is null || node.Bounds is null)
					continue;

				Vector3 probe = new(
					cell.Center.X + node.Position.X + node.Bounds.LocalCenter.X,
					cell.Center.Y + node.Position.Y + node.Bounds.LocalCenter.Y,
					cell.Center.Z + node.Position.Z + node.Bounds.LocalCenter.Z);
				Vector3 viewPos = viewMatrix.TransformPosition(probe);
				inst.Flags = viewPos.Z > 0.0f || -depthLimit > viewPos.Z
					? (inst.Flags & ~VisibleFlag)
					: (inst.Flags | VisibleFlag);
			}

			for (int j = 0; j < cell.AnimatedInstances.Length; j++)
			{
				StageGeometryInstanceRef inst = cell.AnimatedInstances[j];
				StageGeometryNode? node = ResolveGeometryNode(inst.Node, inst.Flags);
				if (node is null)
					continue;

				Vector3 probe = Vector3.Add(cell.Center, node.Position);
				Vector3 viewPos = viewMatrix.TransformPosition(probe);
				inst.Flags = viewPos.Z > 0.0f || -depthLimit > viewPos.Z
					? (inst.Flags & ~VisibleFlag)
					: (inst.Flags | VisibleFlag);
			}
		}
	}

	/// <summary>
	/// Selects visible cells from the active portal cluster enclosing the camera and updates visible geometry instances (<c>0x008086A8</c>).
	/// </summary>
	[Original(0x008086A8)]
	public static void EvaluatePortalVisibility(StageVisibilityState state, in Matrix4x4 viewMatrix = default)
	{
		ArgumentNullException.ThrowIfNull(state);
		StageVisibilityTable? pvs = ActivePvsTable;
		FieldCameraController? camera = FieldCameraController.Current;
		int closestCellId = -1;

		if (pvs is not null && camera is not null)
		{
			double bestDistSq = InitialBestCellDistanceSq;
			foreach (StageVisibilityCell cell in pvs.Cells)
			{
				if (cell.CellId < 0)
					continue;

				double distSq = DistanceSquared3D(camera.Eye, cell.Center);
				if (cell.Radius * cell.Radius >= distSq && distSq < bestDistSq)
				{
					closestCellId = cell.CellId;
					bestDistSq = distSq;
				}
			}
		}

		if (closestCellId < 0 || ActivePortalTable is null || pvs is null || camera is null)
		{
			EvaluateAllCellsFallback(state, viewMatrix);
			return;
		}

		PortalVisibilityEntry? matchedPortal = null;
		foreach (PortalVisibilityEntry entry in ActivePortalTable.Entries)
		{
			if (entry.CellId == closestCellId)
			{
				matchedPortal = entry;
				break;
			}
		}

		if (matchedPortal is null)
		{
			EvaluateAllCellsFallback(state, viewMatrix);
			return;
		}

		StageVisibilityCell? currentCell = FindCellById(pvs, closestCellId);
		if (currentCell is not null)
			currentCell.Flags |= VisibleFlag;

		Vector3 forward = ComputeCameraForward(camera.YawAngle);
		float maxViewDistSq = pvs.MaxViewDistance * pvs.MaxViewDistance;

		foreach (short neighborId in matchedPortal.Value.VisibleCellIds)
		{
			StageVisibilityCell? neighbor = FindCellById(pvs, neighborId);
			if (neighbor is null)
				continue;

			double distSq = PlanarDistanceSquaredXZ(neighbor.Center, camera.Eye);
			if (neighbor.Radius * neighbor.Radius <= distSq)
			{
				Vector3 dir = Vector3.Subtract(neighbor.Center, camera.Eye);
				Vector3.Normalize(ref dir);
				if (Vector3.Dot(dir, forward) >= 0.0f && maxViewDistSq > distSq)
					neighbor.Flags |= VisibleFlag;
				else
					neighbor.Flags &= ~VisibleFlag;
			}
			else
			{
				neighbor.Flags |= VisibleFlag;
			}
		}

		for (int i = 0; i < pvs.Cells.Length; i++)
		{
			StageVisibilityCell cell = pvs.Cells[i];
			if ((cell.Flags & PortalCellFlag) == 0)
			{
				if (cell.CellId < 0)
				{
					bool visible = EvaluateConeCell(cell, camera, forward, maxViewDistSq, applyEpisode2Bias: false);
					cell.Flags = visible ? (cell.Flags | VisibleFlag) : (cell.Flags & ~VisibleFlag);
				}
			}
			else
			{
				cell.Flags |= VisibleFlag;
				UpdateCellInstanceRanges(cell, camera.Eye, viewMatrix);
			}
		}
	}

	private static Vector3 ComputeCameraForward(int yawAngle)
	{
		Vector3 forward = Matrix4x4.Identity.RotateY(yawAngle).TransformDirection(new Vector3(0.0f, 0.0f, -1.0f));
		Vector3.Normalize(ref forward);
		return forward;
	}

	private static StageVisibilityCell? FindCellById(StageVisibilityTable table, int cellId)
	{
		foreach (StageVisibilityCell cell in table.Cells)
		{
			if (cell.CellId == cellId)
				return cell;
		}
		return null;
	}

	private static bool EvaluateConeCell(
		StageVisibilityCell cell,
		FieldCameraController camera,
		Vector3 forward,
		float maxViewDistSq,
		bool applyEpisode2Bias)
	{
		double dx = cell.Center.X - camera.Eye.X;
		double dz = cell.Center.Z - camera.Eye.Z;
		double distSq = dx * dx + dz * dz;
		if (applyEpisode2Bias)
			distSq += Episode2FogDistanceBias;

		if (distSq < (double)cell.Radius * cell.Radius)
			return true;

		if (distSq > maxViewDistSq)
			return false;

		Vector3 toCell = new((float)dx, 0.0f, (float)dz);
		Vector3.Normalize(ref toCell);
		float dot = (float)Vector3.Dot(forward, toCell);
		if (dot < 0.0f)
			return false;
		if (dot >= FrustumConeDotCutoff)
			return true;

		Vector3 sphereXz = new(cell.Center.X, 0.0f, cell.Center.Z);
		Vector3 leftEdge = ComputeCameraForward(camera.FieldOfView);
		if (IsSphereNearFrustumEdge(sphereXz, toCell, leftEdge, cell.Radius))
			return true;

		Vector3 rightEdge = ComputeCameraForward(-camera.FieldOfView);
		return IsSphereNearFrustumEdge(sphereXz, toCell, rightEdge, cell.Radius);
	}

	private static void UpdateCellInstanceRanges(StageVisibilityCell cell, Vector3 eye, in Matrix4x4 viewMatrix)
	{
		UpdateInstanceArray(cell.StaticInstances, eye, viewMatrix);
		UpdateInstanceArray(cell.AnimatedInstances, eye, viewMatrix);
	}

	private static void UpdateInstanceArray(StageGeometryInstanceRef[] refs, Vector3 eye, in Matrix4x4 viewMatrix)
	{
		foreach (StageGeometryInstanceRef item in refs)
		{
			StageGeometryNode? node = ResolveGeometryNode(item.Node, item.Flags);
			if (node is null)
				continue;

			if (node.Bounds is null)
			{
				item.Flags &= ~VisibleFlag;
				continue;
			}

			double boundSq = (double)node.Bounds.Radius * node.Bounds.Radius;
			if (boundSq > PlanarDistanceSquaredXZ(eye, node.Position)
				|| IsPointWithinDepthClip(node.Position, DefaultDepthClipLimit, viewMatrix))
			{
				item.Flags |= VisibleFlag;
			}
			else
			{
				item.Flags &= ~VisibleFlag;
			}
		}
	}

	private static StageGeometryNode? ResolveGeometryNode(StageGeometryNode? node, uint flags)
	{
		if (node is null)
			return null;
		return (flags & IndirectNodeFlag) != 0 ? node.IndirectTarget : node;
	}
}
