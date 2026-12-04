using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FadeFieldHost(LowRangeVector machine) : RecordingObjectHost(machine), IFadeFieldObjectHost
	{
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyFade(uint fade) => Machine.Call(0x006111BC).Ecx(fade).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void DestroyB25EE0(uint instance) => Machine.Call(0x006185E8).Ecx(instance).Add();
	}

	[Fact]
	public void FadeFieldObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00617478_fade_field_objects.json", 35, m =>
		{
			var host = new FadeFieldHost(m);
			switch (m.Entry)
			{
				case 0x00617478: FadeFieldObjects.DeletingDestroyBase(m.Ecx, m.Arg(0), m, host); break;
				case 0x006174F4: FadeFieldObjects.DeletingDestroyCollider(m.Ecx, m.Arg(0), m, host); break;
				case 0x00617518: FadeFieldObjects.DeletingDestroyChained(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061753C: FadeFieldObjects.DestroyChained(m.Ecx, m, host); break;
				case 0x0061758C: FadeFieldObjects.DestroyCollider(m.Ecx, m, host); break;
				case 0x00617678: FadeFieldObjects.DeletingDestroyThirdChained(m.Ecx, m.Arg(0), m, host); break;
				case 0x0061769C: FadeFieldObjects.DestroyThirdChained(m.Ecx, m, host); break;
				case 0x006176EC: FadeFieldObjects.DeletingDestroySecondCollider(m.Ecx, m.Arg(0), m, host); break;
				case 0x00617710: FadeFieldObjects.DeletingDestroySecondChained(m.Ecx, m.Arg(0), m, host); break;
				case 0x00617734: FadeFieldObjects.DestroySecondChained(m.Ecx, m, host); break;
				case 0x00617784: FadeFieldObjects.DestroySecondCollider(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
