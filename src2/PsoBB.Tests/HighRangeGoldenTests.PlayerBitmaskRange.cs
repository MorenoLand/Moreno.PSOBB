using System;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerBitmaskRangeTestHost(LowRangeVector machine) : ResultsRecordingHost(machine), IPlayerBitmaskRangeHost
	{
		uint INativeObjectHost.Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Next(0x005CABA4); }

		public void DestroyEntityBase(uint instance) => Machine.Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void ApplySetDataThroughSlot(uint instance, uint function, uint setData) => Machine.Call(function).Ecx(instance).Arg(setData).Add();
		public uint GetPlayer(uint index) { Machine.Call(0x0068D5A8).Arg(index).Add(); return Next(0x0068D5A8); }
		public uint GetCurrentScene() { Machine.Call(0x007A61A4).Add(); return Next(0x007A61A4); }

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA50));
		}

		public void SetPlayerBit(uint index) => Machine.Call(0x00825FE0).Arg(index).Add();
		public void ClearPlayerBit(uint index) => Machine.Call(0x00825FF4).Arg(index).Add();
	}

	[Fact]
	public void PlayerBitmaskRangeFieldObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00667A40_player_bitmask_range.json", 29, m =>
		{
			var host = new PlayerBitmaskRangeTestHost(m);
			switch (m.Entry)
			{
				case 0x00667A40: PlayerBitmaskRangeFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00667A64: PlayerBitmaskRangeFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x00667AB4: Assert.Equal(m.Eax, PlayerBitmaskRangeFieldObject.Create(m.Arg(0), m, host)); break;
				case 0x00667B30: PlayerBitmaskRangeFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00667BB4: PlayerBitmaskRangeFieldObject.CheckPlayers(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
}
