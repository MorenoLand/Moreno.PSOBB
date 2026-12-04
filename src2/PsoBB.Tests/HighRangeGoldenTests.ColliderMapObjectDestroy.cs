using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ColliderMapObjectTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IColliderMapObjectDestructorHost
	{
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();

		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void DestroyAnimatedMapObject(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();

		public void DestroyFollowingObject(uint instance) => Machine.Call(0x0065B784).Ecx(instance).Add();
	}

	[Fact]
	public void ColliderMapObjectDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0065B660_collider_map_object_destroy.json", 20, m =>
		{
			var host = new ColliderMapObjectTestHost(m);
			switch (m.Entry)
			{
				case 0x0065B660: ColliderMapObjectDestructors.DeletingDestroyBase(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065B684: ColliderMapObjectDestructors.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065B6A8: ColliderMapObjectDestructors.Destroy(m.Ecx, m, host); break;
				case 0x0065B710: ColliderMapObjectDestructors.DestroyBase(m.Ecx, m, host); break;
				case 0x0065B760: ColliderMapObjectDestructors.DeletingDestroyFollowing(m.Ecx, m.Arg(0), host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
