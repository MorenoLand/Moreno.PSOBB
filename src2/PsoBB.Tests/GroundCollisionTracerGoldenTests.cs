using System.Text.Json;
using PsoBB.Game;
using PsoBB.Mathematics;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// Golden Unicorn verification tests for Batch 32 (<see cref="GroundCollisionTracer"/>).
/// </summary>
[Collection("Game state")]
public sealed class GroundCollisionTracerGoldenTests : IDisposable
{
	public GroundCollisionTracerGoldenTests() => GroundCollisionTracer.ResetGlobals();

	public void Dispose() => GroundCollisionTracer.ResetGlobals();

	[Fact]
	public void GroundCollisionSweepAndSectorQueriesMatchTheMachineCode()
	{
		JsonElement vector = GoldenVectors.Load("00780874.json").Single();

		Vector3[] verts =
		[
			new Vector3(0f, 5f, 10f),
			new Vector3(10f, 5f, -10f),
			new Vector3(-10f, 5f, -10f),
			new Vector3(0f, 12f, 10f),
			new Vector3(10f, 12f, -10f),
			new Vector3(-10f, 12f, -10f),
		];
		CollisionSector sector0 = new()
		{
			Center = new Vector3(0f, 5f, 0f),
			Radius = 25f,
			Flags = 0x20u | 0x04u,
			Vertices = verts,
			Triangles =
			[
				new CollisionTriangle(0, 1, 2, 0x20 | 0x04, new Vector3(0f, 1f, 0f), new Vector3(0f, 5f, 0f), 20f),
				new CollisionTriangle(3, 4, 5, 0x02, new Vector3(0f, 1f, 0f), new Vector3(0f, 12f, 0f), 20f),
			],
		};
		GroundCollisionTracer.StageSectors = [sector0, null];

		Vector3 origin = new(1f, 20f, 1f);
		List<CollisionSector> cached = [];
		GroundHitSlot[]? slots = GroundCollisionTracer.QueryCachedOrAllSectors(origin, cached, 0x20u | 0x04u | 0x02u);
		Assert.NotNull(slots);
		Assert.Single(cached);
		Assert.Equal(vector.GetProperty("hitMask").GetUInt32(), GroundCollisionTracer.HitMask);
		Assert.Equal(vector.GetProperty("sweepEndY").GetSingle(), GroundCollisionTracer.SweepEnd.Y, 4);
		Assert.Equal(vector.GetProperty("slot0Y").GetSingle(), slots[0].Position.Y, 4);
		Assert.Equal(vector.GetProperty("slot0Flags").GetUInt32(), slots[0].Flags);
		Assert.Equal(vector.GetProperty("slot2Y").GetSingle(), slots[2].Position.Y, 4);
		Assert.Equal(vector.GetProperty("slot3Y").GetSingle(), slots[3].Position.Y, 4);

		Assert.Null(GroundCollisionTracer.QueryAllSectors(new Vector3(500f, 20f, 500f), 0x20u));
		GroundCollisionTracer.HitMask = 0u;
		GroundHitSlot[]? missSlots = GroundCollisionTracer.QueryAllSectors(new Vector3(500f, 20f, 500f), 0x20u);
		Assert.Null(missSlots);
		Assert.Equal(vector.GetProperty("missMask").GetUInt32(), GroundCollisionTracer.HitMask);

		// Batch 33: 0x00780284 RayTestTriangle across modes 0, 1, 2, 3 and misses.
		JsonElement b33 = GoldenVectors.Load("00780284.json").Single();
		Vector3[] rayVerts = [new Vector3(0f, 5f, 10f), new Vector3(10f, 5f, -10f), new Vector3(-10f, 5f, -10f)];
		CollisionTriangle rayTri = new(0, 1, 2, 0x20, new Vector3(0f, 1f, 0f), new Vector3(0f, 5f, 0f), 20f);
		Vector3 rayOrig = new(1f, 20f, 1f);
		Vector3 rayDelta = new(0f, -50f, 0f);

		GroundCollisionTracer.ResetGlobals();
		GroundCollisionTracer.ClosestRayT = 0.5f;
		Assert.True(GroundCollisionTracer.RayTestTriangle(rayOrig, rayDelta, 0x20, in rayTri, rayVerts, RayHitMode.Closest));
		Assert.Equal(b33.GetProperty("mode0Flag").GetBoolean(), GroundCollisionTracer.RayHitFlag);
		Assert.Equal(b33.GetProperty("mode0T").GetSingle(), GroundCollisionTracer.ClosestRayT, 5);
		Assert.Equal(b33.GetProperty("mode0HitY").GetSingle(), GroundCollisionTracer.RayHitResults[0].Position.Y, 4);

		GroundCollisionTracer.ResetGlobals();
		Assert.True(GroundCollisionTracer.RayTestTriangle(rayOrig, rayDelta, 0x20, in rayTri, rayVerts, RayHitMode.CollectAll));
		Assert.True(GroundCollisionTracer.RayTestTriangle(rayOrig, rayDelta, 0x20, in rayTri, rayVerts, RayHitMode.CollectAll));
		Assert.Equal(b33.GetProperty("mode2Count").GetInt32(), GroundCollisionTracer.RayHitCount);
		Assert.Equal(b33.GetProperty("mode2Cursor").GetInt32(), GroundCollisionTracer.RayHitCursor);

		GroundCollisionTracer.ResetGlobals();
		GroundCollisionTracer.ClosestRayT = 0.5f;
		Assert.True(GroundCollisionTracer.RayTestTriangle(rayOrig, rayDelta, 0x20, in rayTri, rayVerts, RayHitMode.ClosestSilent));
		Assert.Equal(b33.GetProperty("mode3Flag").GetBoolean(), GroundCollisionTracer.RayHitFlag);
		Assert.Equal(b33.GetProperty("mode3T").GetSingle(), GroundCollisionTracer.ClosestRayT, 5);

		Assert.False(GroundCollisionTracer.RayTestTriangle(new Vector3(50f, 20f, 50f), rayDelta, 0x20, in rayTri, rayVerts, RayHitMode.First));
		Assert.False(GroundCollisionTracer.RayTestTriangle(new Vector3(1f, 3f, 1f), rayDelta, 0x20, in rayTri, rayVerts, RayHitMode.First));
	}
}
