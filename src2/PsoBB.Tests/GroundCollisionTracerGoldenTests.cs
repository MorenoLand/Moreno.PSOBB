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
	}
}
