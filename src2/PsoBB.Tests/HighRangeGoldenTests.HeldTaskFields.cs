using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class HeldTaskFieldTestHost(LowRangeVector machine) : ResultsRecordingHost(machine), IHeldTaskFieldHost
	{
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ReleaseTask(uint task) => Machine.Call(0x007127B0).Ecx(task).Add();
		public uint GetPlayer(uint index) { Machine.Call(0x0068D5A8).Arg(index).Add(); return Next(0x0068D5A8); }
		public uint QueryPlayerId(uint id) { Machine.Call(0x00716BA0).Arg(id).Add(); return Next(0x00716BA0); }
		public void SetState(int value) => Machine.Call(0x00791748).Arg(value).Add();
		public void ReleaseWindowHolderContents(uint holder) => Machine.Call(0x00641014).Ecx(holder).Add();
		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Next(function);
		}
	}

	[Fact]
	public void HeldTaskFieldObjects_MatchUnicornGolden() =>
		LowRangeVector.Replay("00668490_held_task_objects.json", 46, m =>
		{
			var host = new HeldTaskFieldTestHost(m);
			switch (m.Entry)
			{
				case 0x00668490: HeldTaskWindowHolder.DeletingDestroy(m.Ecx, m.Arg(0), host); break;
				case 0x006684B4: HeldTaskObjectB34FC0.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006684D8: HeldTaskObjectB35020.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006684FC: HeldTaskObjectB35080.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00668560: HeldTaskObjectB35020.Destroy(m.Ecx, m, host); break;
				case 0x006685DC: HeldTaskObjectB34FC0.Destroy(m.Ecx, m, host); break;
				case 0x00668638: HeldTaskObjectB34FC0.ReleaseHeldTask(m.Ecx, m, host); break;
				case 0x006686A4: HeldTaskObjectB350E0.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006686C8: HeldTaskObjectB35140.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006686EC: HeldTaskObjectB35140.Destroy(m.Ecx, m, host); break;
				case 0x0066873C: HeldTaskObjectB350E0.Destroy(m.Ecx, m, host); break;
				case 0x006687BC: HeldTaskObjectB351A0.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006687E0: HeldTaskObjectB351A0.Destroy(m.Ecx, m, host); break;
				case 0x00668830: HeldTaskObjectB35200.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00668854: HeldTaskObjectB352E0.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00668878: HeldTaskObjectB352E0.Destroy(m.Ecx, m, host); break;
				case 0x006688C8: HeldTaskObjectB35200.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
