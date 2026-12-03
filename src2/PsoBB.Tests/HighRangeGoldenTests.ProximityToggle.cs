using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ProximityToggleTestHost : RecordingObjectHost, IProximityToggleEntityHost
	{
		private readonly ReplayedValues _values;

		public ProximityToggleTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = Next(0x005CABA4);
		}

		private uint Next(uint ident) => _values.Next($"call_{ident:X8}");

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();

		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public void ConstructEntityBase(uint instance, uint taskList) => Machine.Call(0x007B4B48).Ecx(instance).Arg(taskList).Add();

		public uint AllocateEntityId(uint argument)
		{
			Machine.Call(0x007BA898).Arg(argument).Add();
			return Next(0x007BA898);
		}

		public uint IsTaskLive(uint task)
		{
			Machine.Call(0x008173B4).Ecx(task).Add();
			return Next(0x008173B4);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}

		public void DebugPrint(ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(0x0061CDB0);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next(0x0068D5A8);
		}

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA2C));
		}
	}

	[Fact]
	public void ProximityToggleEntityDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00661858_proximity_toggle_destroy.json", 77, m =>
		{
			var host = new ProximityToggleTestHost(m);
			switch (m.Entry)
			{
				case 0x00661858: ProximityToggleEntityObjects.InitializeTuningGlobals(m); break;
				case 0x00661878: ProximityToggleEntityObjects.DeletingDestroyBase(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066189C: ProximityToggleEntityObjects.DeletingDestroyBuilt(m.Ecx, m.Arg(0), m, host); break;
				case 0x00661900: ProximityToggleEntityObjects.DestroyBase(m.Ecx, m, host); break;
				case 0x00661954: ProximityToggleEntityObjects.DeletingDestroySecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x006619B8: ProximityToggleEntityObjects.DeletingDestroyColliderOwner(m.Ecx, m.Arg(0), m, host); break;
				case 0x006619DC: ProximityToggleEntityObjects.DestroyColliderOwner(m.Ecx, m, host); break;
				case 0x00661A44: ProximityToggleEntityObjects.DeletingDestroyThird(m.Ecx, m.Arg(0), m, host); break;
				case 0x00661AA8: ProximityToggleEntityObjects.DeletingDestroyFourth(m.Ecx, m.Arg(0), m, host); break;
				case 0x00661B0C: ProximityToggleEntityObjects.DeletingDestroyFifth(m.Ecx, m.Arg(0), m, host); break;
				case 0x00661B70: ProximityToggleEntityObjects.DeletingDestroySingletonOwner(m.Ecx, m.Arg(0), m, host); break;
				case 0x00661B94: ProximityToggleEntityObjects.DestroySingletonOwner(m.Ecx, m, host); break;
				case 0x00661C0C: ProximityToggleEntityObjects.DeletingDestroySecondColliderOwner(m.Ecx, m.Arg(0), m, host); break;
				case 0x00661C30: ProximityToggleEntityObjects.DestroySecondColliderOwner(m.Ecx, m, host); break;
				case 0x00661C98: ProximityToggleEntityObjects.DeletingDestroySixth(m.Ecx, m.Arg(0), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityToggleEntityObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00661CFC_proximity_toggle.json", 174, m =>
		{
			var host = new ProximityToggleTestHost(m);
			switch (m.Entry)
			{
				case 0x00661CFC: ProximityToggleEntityObjects.TraceWhenInView(m.Ecx, m, host); break;
				case 0x00661D40: ProximityToggleEntityObjects.RefreshLinkedTask(m.Ecx, m, host); break;
				case 0x00661D8C: Assert.Equal(m.Eax, ProximityToggleEntityObjects.HasEnteredRange(m.Ecx, m, host) ? 1u : 0u); break;
				case 0x00661DA8: Assert.Equal(m.Eax, ProximityToggleEntityObjects.UpdateRangeState(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host)); break;
				case 0x00661E0C: Assert.Equal(m.Eax, ProximityToggleEntityObjects.IsPlayerWithin(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host) ? 1u : 0u); break;
				case 0x00661E48: Assert.Equal(m.Eax, ProximityToggleEntityObjects.CreateBuilt(m.Arg(0), m, host)); break;
				case 0x00661EC4: Assert.Equal(m.Eax, ProximityToggleEntityObjects.ConstructBuilt(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00661EEC: Assert.Equal(m.Eax, ProximityToggleEntityObjects.ConstructBase(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
