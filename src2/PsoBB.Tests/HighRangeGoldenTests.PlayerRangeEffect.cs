using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class ProximityEntryFlagTestHost : RecordingObjectHost, IProximityEntryFlagHost
	{
		private readonly ReplayedValues _values;

		public ProximityEntryFlagTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Machine.Vector.GetProperty("ret0068D5A8")[(int)(slot & 0xF)].GetUInt32();
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret007A9180"));
		}

		public uint IsPlayerExcluded(uint player)
		{
			Machine.Call(0x00689410).Ecx(player).Add();
			return _values.Next("ret00689410");
		}

		public void PlaySound(uint sound, uint first, uint second, uint third) => Machine.Call(0x00814298).Arg(sound).Arg(first).Arg(second).Arg(third).Add();
		public void ConstructEntity(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();
	}

	private sealed class PlayerCommandRelayTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerCommandRelayHost
	{
		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Machine.Vector.GetProperty("ret0068D5A8")[(int)(slot & 0xF)].GetUInt32();
		}

		public void InvokePlayerCommand(uint function, uint player, uint command, uint value) =>
			Machine.Call(function).Ecx(player).Arg(player).Arg(command).Arg(value).Arg(0u).Arg(0xFFFFFFFFu).Arg(0xFFFFFFFFu).Add();
	}

	private sealed class PlayerRangeEffectTestHost : RecordingObjectHost, IPlayerRangeEffectHost
	{
		private readonly ReplayedValues _values;

		public PlayerRangeEffectTestHost(LowRangeVector machine)
			: base(machine)
		{
			_values = new ReplayedValues(machine);
			Allocated = _values.Next("ret005CABA4");
		}

		public void DestroyEntity(uint instance) => Machine.Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEffect(uint instance, uint parent, uint spawn) => Machine.Call(0x0066F328).Ecx(instance).Arg(parent).Arg(spawn).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Machine.Vector.GetProperty("ret0068D5A8")[(int)(slot & 0xF)].GetUInt32();
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret007A9180"));
		}

		public uint IsDebugDisplayEnabled()
		{
			Machine.Call(0x004F7C84).Add();
			return _values.Next("ret004F7C84");
		}

		public void DrawDebugOuterMarker(uint position, uint radiusBits, ReadOnlySpan<uint> shape) =>
			Machine.Call(0x0061CDB0).Arg(position).Arg(radiusBits).Arg(LowRangeCall.StackAt(0)).Arg(0x3F000000u).Data(position, 12).Data(shape).Add();

		public void DrawDebugInnerMarker(uint position, uint radiusBits, ReadOnlySpan<uint> shape) =>
			Machine.Call(0x0061CDB0).Arg(position).Arg(radiusBits).Arg(LowRangeCall.StackAt(-0x10)).Arg(0x3F000000u).Data(position, 12).Data(shape).Add();

		public void DrawDebugAimLine(uint position, ReadOnlySpan<uint> end) =>
			Machine.Call(0x0061CDB0).Arg(position).Arg(LowRangeCall.StackAt(0x10)).Arg(0xFFFF0000u).Arg(0xFFFF0000u).Data(position, 12).Add();

		public void DrawDebugAimSegment(ReadOnlySpan<uint> end, ReadOnlySpan<uint> shape, uint position) =>
			Machine.Call(0x0061CDB0).Arg(LowRangeCall.StackAt(0x10)).Arg(0x40000000u).Arg(LowRangeCall.StackAt(0)).Arg(position).Data(end).Data(shape).Add();

		public void DrawDebugText(uint instance, uint kind, uint line, uint text) => Machine.Call(0x004FBF14).Arg(instance).Arg(kind).Arg(line).Arg(text).Add();
		public void PushTransformation(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateTransformationY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformPoint(ReadOnlySpan<uint> point, uint destination)
		{
			Machine.Call(0x00830AA0).Ecx(0u).Arg(destination).Data(point).Add();
			for (uint k = 0; k < 3; k++)
				Machine.WriteUInt32(destination + 4 * k, Machine.Vector.GetProperty("xform")[(int)k].GetUInt32());
		}

		public void PopTransformations(uint count) => Machine.Call(0x0082EB80).Ecx(count).Add();

		public float DotProduct(ReadOnlySpan<uint> offset, uint direction)
		{
			Machine.Call(0x0082F9E0).Ecx(LowRangeCall.Stack).Edx(direction).Data(offset).Data(direction, 12).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("ret0082F9E0"));
		}

		public void SetPlayerValue(uint player, uint value) => Machine.Call(0x007BA924).Ecx(player).Arg(value).Add();
	}

	[Fact]
	public void ProximityEntryFlags_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066EAD8_proximity_entry_flags.json", 49, m =>
		{
			var host = new ProximityEntryFlagTestHost(m);
			switch (m.Entry)
			{
				case 0x0066EAD8: Assert.Equal(m.Eax, ProximityEntryFlagObject.ApplyPlayerProximity(m.Ecx, BitConverter.UInt32BitsToSingle(m.Arg(0)), m, host)); break;
				case 0x0066EBA0: ProximityEntryFlagObject.SetEntryFlags(m.Ecx, unchecked((ushort)m.Arg(0)), m); break;
				case 0x0066EBDC: ProximityEntryFlagObject.ClearEntryFlags(m.Ecx, unchecked((ushort)m.Arg(0)), m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityEntryFactory_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066EC3C_proximity_entry_factory.json", 8, m =>
		{
			var host = new ProximityEntryFlagTestHost(m);
			switch (m.Entry)
			{
				case 0x0066EC3C: Assert.Equal(m.Eax, ProximityEntryFlagObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeTuning_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066ED60_player_range_tuning.json", 4, m =>
		{
			switch (m.Entry)
			{
				case 0x0066ED60: PlayerRangeEffectTuning.InitializeFirst(m); break;
				case 0x0066EE70: PlayerRangeEffectTuning.InitializeSecond(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerCommandRelay_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066ED80_player_command_relay.json", 19, m =>
		{
			var host = new PlayerCommandRelayTestHost(m);
			switch (m.Entry)
			{
				case 0x0066ED80: PlayerCommandRelayObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066EDA4: PlayerCommandRelayObject.Destroy(m.Ecx, m, host); break;
				case 0x0066EDF4: Assert.Equal(m.Eax, PlayerCommandRelayObject.Construct(m.Ecx, unchecked((ushort)m.Arg(0)), m.Arg(1), m.Arg(2), m, host)); break;
				case 0x0066EE20: PlayerCommandRelayObject.Relay(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeEffectDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066EE90_player_range_effect_destructors.json", 7, m =>
		{
			var host = new PlayerRangeEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x0066EE90: PlayerRangeEffectObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066EEB4: PlayerRangeEffectObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeEffectDebug_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066EF04_player_range_effect_debug.json", 11, m =>
		{
			var host = new PlayerRangeEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x0066EF04: PlayerRangeEffectObject.DrawDebugMarkers(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeEffectPush_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066F044_player_range_effect_push.json", 78, m =>
		{
			var host = new PlayerRangeEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x0066F044: PlayerRangeEffectObject.PushPlayersInRange(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PlayerRangeEffectFactory_MatchUnicornGolden() =>
		LowRangeVector.Replay("0066F2AC_player_range_effect_factory.json", 3, m =>
		{
			var host = new PlayerRangeEffectTestHost(m);
			switch (m.Entry)
			{
				case 0x0066F2AC: Assert.Equal(m.Eax, PlayerRangeEffectObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
