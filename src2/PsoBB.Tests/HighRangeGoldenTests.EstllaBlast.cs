using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class EstllaBlastTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IEstllaBlastHost
	{
		private readonly ReplayedValues _values = new(machine);

		public new uint Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return _values.Next("ret005CABA4");
		}

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return _values.Next("ret008581C5");
		}

		public void LoadArchive(uint archive, uint mode, uint record) => Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();
		public void RunBlockRoutine(uint block, int size) => Machine.Call(0x0078B184).Arg(block).Arg(size).Add();
		public void RunVtableSlot(uint function, uint instance) => Machine.Call(function).Ecx(instance).Add();
		public void DestroyBlastBase(uint instance) => Machine.Call(0x0067CC20).Ecx(instance).Add();
		public void ReleaseBlastResources(uint instance) => Machine.Call(0x0067C61C).Ecx(instance).Add();
		public void DeleteResourceObject(uint resource, uint flags) => Machine.Call(0x0044BBAC).Ecx(resource).Arg(flags).Add();
		public void ApplyBlastMode(uint instance, uint mode) => Machine.Call(0x0067C75C).Ecx(instance).Arg(mode).Add();
		public void StartBlastEmitters(uint instance, uint kind) => Machine.Call(0x0067D660).Ecx(instance).Arg(kind).Add();
		public void UpdateBlastMotion(uint instance) => Machine.Call(0x0067C7D8).Ecx(instance).Add();
		public void UpdateBlastEntity(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();
		public void UpdateBlastLights(uint instance) => Machine.Call(0x0067CC34).Ecx(instance).Add();

		public void RunBlastEndFlash(uint instance)
		{
			Machine.Call(0x006807E0).Ecx(instance).Add();
			if (Machine.Vector.TryGetProperty("flashTick", out System.Text.Json.JsonElement tick))
				Machine.WriteUInt32(instance + 0x1A0, tick.GetUInt32());
		}

		public uint FindEntity(uint id)
		{
			Machine.Call(0x007B4D18).Arg(id).Add();
			return _values.Next("ret007B4D18");
		}

		public void ConstructBlastAura(uint aura, uint owner, uint kind, ReadOnlySpan<uint> position, uint duration)
		{
			Machine.Call(0x0068327C).Ecx(aura).Arg(owner).Arg(kind).Arg(LowRangeCall.Stack).Arg(duration).Data(position).Add();
			if (Machine.Vector.TryGetProperty("auraTick", out System.Text.Json.JsonElement tick))
				Machine.WriteUInt32(owner + 0x1A0, tick.GetUInt32());
		}

		public void PlaySoundForSource(int soundId, uint source) => Machine.Call(0x008144B0).Arg(soundId).Arg(source).Arg(0u).Arg(0u).Arg(0u).Add();
	}

	[Fact]
	public void EstllaBlast_MatchUnicornGolden() =>
		LowRangeVector.Replay("006800D0_estlla_blast.json", 94, m =>
		{
			var host = new EstllaBlastTestHost(m);
			switch (m.Entry)
			{
				case 0x006800D0: EstllaBlastObject.InitializeTuning(m); break;
				case 0x006800F0: EstllaBlastObject.LoadResources(m, host); break;
				case 0x00680214: EstllaBlastObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00680238: EstllaBlastObject.Destroy(m.Ecx, m, host); break;
				case 0x006802A0: EstllaBlastObject.ReleaseResource(m, host); break;
				case 0x006805EC: EstllaBlastObject.Step(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
