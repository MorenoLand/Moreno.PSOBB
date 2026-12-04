using System;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ColliderPropTestHost : RecordingObjectHost, IColliderPropHost
	{
		public ColliderPropTestHost(LowRangeVector machine)
			: base(machine)
		{
			if (machine.Vector.TryGetProperty("call_005CABA4", out JsonElement allocation))
				Allocated = allocation[0].GetUInt32();
		}

		public void ConstructEntityBase(uint instance, uint taskList) => Machine.Call(0x007B4B48).Ecx(instance).Arg(taskList).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			if (function != 0x007BA33C)
				throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
			return 0;
		}

		public void InitializeColliders(uint instance, uint table, uint count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();

		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
	}

	[Fact]
	public void ColliderPropObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065A3B4_collider_prop.json", 14, m =>
		{
			var host = new ColliderPropTestHost(m);
			switch (m.Entry)
			{
				case 0x0065A3B4: Assert.Equal(m.Eax, ColliderPropObject.Create(m.Arg(0), m, host)); break;
				case 0x0065A430: Assert.Equal(m.Eax, ColliderPropObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065A4D0: ColliderPropObject.SetTemplateHead(m.Arg(0), m); break;
				case 0x0065A4DC: ColliderPropObject.ResetTemplateHead(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
