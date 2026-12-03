using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ProximityRecordTestHost : RecordingObjectHost, IProximityRecordHost
	{
		private readonly ReplayedValues _values;

		public ProximityRecordTestHost(LowRangeVector machine)
			: base(machine) => _values = new ReplayedValues(machine);

		private uint Return(uint ident) => _values.Next($"ret{ident:X8}");

		public void ConstructHolderBase(uint instance, uint parent, uint spawn) => Machine.Call(0x00661EEC).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void DestroyEntityBase(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Return(0x006DC358);
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Return(0x0068D5A8);
		}

		public uint GetPlayerLockoutBit(uint player)
		{
			Machine.Call(0x00689B44).Ecx(player).Add();
			return Return(0x00689B44);
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0078EA50));
		}

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Return(0x0078EA2C));
		}

		public void ArmRecord(int id) => Machine.Call(0x00805400).Arg(id).Add();
		public void ReleaseRecord(int id) => Machine.Call(0x0080539C).Arg(id).Add();
		public void EnableMarker() => Machine.Call(0x008055E4).Add();
		public void DisableMarker() => Machine.Call(0x008055C0).Add();

		public byte ReadSwitchState(uint id)
		{
			Machine.Call(0x00816EEC).Arg(id).Add();
			return unchecked((byte)Return(0x00816EEC));
		}

		public void DrawMarker(uint position, uint color, uint heading, uint value) =>
			Machine.Call(0x00805804).Arg(position).Arg(color).Arg(heading).Arg(value).Arg(0u).Arg(0u).Data(position, 12).Add();
	}

	[Fact]
	public void HolderSelectFieldObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00662F6C_holder_select_field.json", 10, m =>
		{
			var host = new ProximityRecordTestHost(m);
			switch (m.Entry)
			{
				case 0x00662F6C: Assert.Equal(m.Eax, HolderSelectFieldObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00662FE0: HolderSelectFieldObject.InitializeTuning(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityRecordArmObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00663000_proximity_record_arm.json", 69, m =>
		{
			var host = new ProximityRecordTestHost(m);
			switch (m.Entry)
			{
				case 0x00663000: ProximityRecordArmObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006632C8: Assert.Equal(m.Eax, ProximityRecordArmObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0066314C: ProximityRecordArmObject.Update(m.Ecx, m, host); break;
				case 0x00663250: ProximityRecordArmObject.UpdateLocalPlayer(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityRecordToggleObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("00663064_proximity_record_toggle.json", 56, m =>
		{
			var host = new ProximityRecordTestHost(m);
			switch (m.Entry)
			{
				case 0x00663064: ProximityRecordToggleObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00663088: ProximityRecordToggleObject.Destroy(m.Ecx, m, host); break;
				case 0x00663370: Assert.Equal(m.Eax, ProximityRecordToggleObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00663400: ProximityRecordToggleObject.Update(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void SwitchColorMarkerObject_MatchUnicornGolden() =>
		LowRangeVector.Replay("006630D8_switch_color_marker.json", 115, m =>
		{
			var host = new ProximityRecordTestHost(m);
			switch (m.Entry)
			{
				case 0x006630D8: SwitchColorMarkerObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006630FC: SwitchColorMarkerObject.Destroy(m.Ecx, m, host); break;
				case 0x00663468: SwitchColorMarkerObject.Update(m.Ecx, m, host); break;
				case 0x00663540: SwitchColorMarkerObject.ReadSpawnRecord(m.Ecx, m); break;
				case 0x00663654: Assert.Equal(m.Eax, SwitchColorMarkerObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006636D8: SwitchColorMarkerObject.InitializeTuning(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
