using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class TorabasamiTestHost : RecordingObjectHost, ITorabasamiHost
	{
		private readonly Dictionary<uint, uint[]> _results = [];
		private readonly Dictionary<uint, int> _used = [];

		public TorabasamiTestHost(LowRangeVector machine) : base(machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement rets))
				return;
			foreach (JsonProperty property in rets.EnumerateObject())
				_results[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		private uint Next(uint ident)
		{
			if (!_results.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		private float NextFloat(uint ident) => BitConverter.UInt32BitsToSingle(Next(ident));

		private uint[] VectorWords(string name) => Machine.Vector.GetProperty(name).EnumerateArray().Select(v => v.GetUInt32()).ToArray();

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public void ConstructTrapBase(uint instance, uint parent, uint spawn) => Machine.Call(0x0063C638).Ecx(instance).Arg(parent).Arg(spawn).Add();
		public void DestroyTrapBase(uint instance) => Machine.Call(0x0063C5D0).Ecx(instance).Add();
		public void DestroySiblingObject(uint instance) => Machine.Call(0x0063A81C).Ecx(instance).Add();
		public void ComputeGlowPhase(uint instance) => Machine.Call(0x0063BF48).Ecx(instance).Add();
		public void CallSlot(uint instance, uint function, uint argument) => Machine.Call(function).Ecx(instance).Arg(argument).Add();

		public float CallFloatSlot(uint instance, uint function, float argument)
		{
			Machine.Call(function).Ecx(instance).Arg(argument).Add();
			return NextFloat(function);
		}

		public void NotifyRecord(uint instance, uint function, ReadOnlySpan<ushort> record, uint flag) =>
			Machine.Call(function).Ecx(instance).Arg(LowRangeCall.Stack).Arg(flag).Data(MemoryMarshal.AsBytes(record)).Add();

		public float ApplyAction(uint target, uint source, uint action, uint parameter, int third, int fourth, int fifth)
		{
			uint slot = Machine.ReadUInt32(Machine.ReadUInt32(target) + 0x60);
			Machine.Call(slot).Ecx(target).Arg(source).Arg(action).Arg(parameter).Arg(third).Arg(fourth).Arg(fifth).Add();
			return NextFloat(slot);
		}

		public void BroadcastEffect(uint player, uint position, uint amountBits, uint second, uint third) =>
			Machine.Call(0x006937C8).Ecx(player).Arg(position).Arg(amountBits).Arg(second).Arg(third).Add();

		public void ClearPlayerHold(uint player) => Machine.Call(0x00685514).Ecx(player).Add();
		public void BroadcastTargetProbe(uint instance, int argument) => Machine.Call(0x006946A8).Arg(instance).Arg(argument).Add();

		public int GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return unchecked((int)Next(0x006DC358));
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next(0x0068D5A8);
		}

		public uint GetTarget(uint instance)
		{
			Machine.Call(0x00770738).Ecx(instance).Add();
			return Next(0x00770738);
		}

		public void SetTarget(uint instance, uint target) => Machine.Call(0x007706B0).Ecx(instance).Arg(target).Add();

		public uint FindTargetId(uint instance, uint rangeBits, uint second)
		{
			Machine.Call(0x007714CC).Ecx(instance).Arg(rangeBits).Arg(second).Add();
			return Next(0x007714CC);
		}

		public void UpdateBodyCenter(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();
		public void SetColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public void ReportStateRecord(uint instance, Span<ushort> record)
		{
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(MemoryMarshal.AsBytes<ushort>(record)).Add();
			if (Machine.Vector.TryGetProperty("record_stores", out JsonElement stores))
			{
				foreach (JsonElement store in stores.EnumerateArray())
					Machine.WriteUInt32(store[0].GetUInt32(), store[1].GetUInt32());
			}

			if (Machine.Vector.TryGetProperty("record_write", out JsonElement write))
			{
				uint value = write.GetUInt32();
				record[0] = unchecked((ushort)value);
				record[1] = unchecked((ushort)(value >> 16));
			}
		}

		public float GetReach(uint entity, uint argument)
		{
			Machine.Call(0x007B5264).Ecx(entity).Arg(argument).Add();
			return NextFloat(0x007B5264);
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return NextFloat(0x007A9180);
		}

		public int GetAreaId()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)Next(0x00807AC0));
		}

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next(0x00816EEC);
		}

		public int IsEditTarget(uint instance)
		{
			Machine.Call(0x004FBF00).Arg(instance).Add();
			return unchecked((int)Next(0x004FBF00));
		}

		public void DebugPrint(uint instance, uint first, uint second, uint third) => Machine.Call(0x0061CDB0).Ecx(instance).Add();
		public void DebugHook(uint instance) => Machine.Call(0x0061CDB0).Ecx(instance).Add();
		public void SpawnEffect(uint position, int kind) => Machine.Call(0x0050B510).Arg(position).Arg(kind).Data(position, 12).Add();

		public void SpawnEffectAtLocal(ReadOnlySpan<uint> position, int kind) =>
			Machine.Call(0x0050B510).Arg(LowRangeCall.Stack).Arg(kind).Data(position).Add();

		public void PlayObjectSound(int sound, uint instance, uint position, uint third, uint fourth) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(third).Arg(fourth).Data(position, 12).Add();

		public void PlayPositionedSound(int sound, uint position, uint third, uint fourth) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(third).Arg(fourth).Data(position, 12).Add();

		public float NormalizeSafe(uint vector)
		{
			Machine.Call(0x00782868).Arg(vector).Data(vector, 12).Add();
			if (Machine.Vector.TryGetProperty("normalized", out _))
				Write(vector, VectorWords("normalized"));
			return NextFloat(0x00782868);
		}

		public void SubtractVector(uint destination, uint source) =>
			Machine.Call(0x0082F9C4).Ecx(destination).Edx(source).Data(destination, 12).Data(source, 12).Add();

		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformVector(uint matrix, uint source, uint destination)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(destination).Data(source, 12).Add();
			if (Machine.Vector.TryGetProperty("transformed", out _))
				Write(destination, VectorWords("transformed"));
		}

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void CreateStrikeEffectKind0(uint instance, uint position, uint targetEffectPosition, int phase) =>
			Machine.Call(0x006E3408).Arg(instance).Arg(position).Arg(targetEffectPosition).Arg(phase).Data(position, 12).Data(targetEffectPosition, 12).Add();

		public void CreateStrikeEffectKind2(uint instance, uint position, int angle, int phase) =>
			Machine.Call(0x006E38E0).Arg(instance).Arg(position).Arg(angle).Arg(phase).Data(position, 12).Add();

		public void CreateStrikeEffectKind3(uint instance, uint position, uint targetEffectPosition, int phase) =>
			Machine.Call(0x006E9E14).Arg(instance).Arg(position).Arg(targetEffectPosition).Arg(phase).Data(position, 12).Data(targetEffectPosition, 12).Add();

		public void CreateStrikeEffectKind4(uint instance, uint position, int phase) =>
			Machine.Call(0x006E46AC).Arg(instance).Arg(position).Arg(phase).Data(position, 12).Add();

		public void ConstructBurstEffect(uint effect, uint parent, uint position, uint direction, uint radiusBits, uint timeBits, uint flagBits, int count) =>
			Machine.Call(0x006F3BA4).Ecx(effect).Arg(parent).Arg(position).Arg(direction).Arg(radiusBits).Arg(timeBits).Arg(flagBits).Arg(count)
				.Data(position, 12).Data(direction, 12).Add();

		private void Write(uint address, uint[] words)
		{
			for (int index = 0; index < words.Length; index++)
				Machine.WriteUInt32(address + (uint)index * 4, words[index]);
		}
	}

	[Fact]
	public void TorabasamiCountdown_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063B0F0_torabasami_countdown.json", 36, m =>
		{
			var host = new TorabasamiTestHost(m);
			switch (m.Entry)
			{
				case 0x0063B0F0: TorabasamiObject.StepCountdown(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiRelease_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063B2CC_torabasami_release.json", 75, m =>
		{
			var host = new TorabasamiTestHost(m);
			switch (m.Entry)
			{
				case 0x0063B2CC: TorabasamiObject.ReleaseHeldPlayer(m.Ecx, m, host); break;
				case 0x0063BE8C: TorabasamiObject.StepScan(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiSlots_MatchUnicornGolden() =>
		LowRangeVector.Replay("0063B370_torabasami_slots.json", 63, m =>
		{
			var host = new TorabasamiTestHost(m);
			switch (m.Entry)
			{
				case 0x0063B370: TorabasamiObject.DeletingDestroySibling(m.Ecx, m.Arg(0), host); break;
				case 0x0063B394: TorabasamiObject.InitializeParameters(m); break;
				case 0x0063B3B4:
					Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(), BitConverter.SingleToUInt32Bits(TorabasamiObject.Hit(m.Ecx, m, host)));
					break;
				case 0x0063B564: TorabasamiObject.Destroy(m.Ecx, m, host); break;
				case 0x0063B7F8: TorabasamiObject.DebugEdit(m.Ecx, host); break;
				case 0x0063B828: TorabasamiObject.StepCooldown(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiConstruct_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063B4E8_torabasami_construct.json", 43, m =>
		{
			var host = new TorabasamiTestHost(m);
			switch (m.Entry)
			{
				case 0x0063B4E8: Assert.Equal(m.Eax, TorabasamiObject.Create(m.Arg(0), m, host)); break;
				case 0x0063B5B4: Assert.Equal(m.Eax, TorabasamiObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiSnapPhases_MatchUnicornGolden() =>
		LowRangeVector.Replay("0063B930_torabasami_snap_phases.json", 35, m =>
		{
			var host = new TorabasamiTestHost(m);
			switch (m.Entry)
			{
				case 0x0063B930: TorabasamiObject.StepSnap(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void TorabasamiSnapScan_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063B930_torabasami_snap_scan.json", 80, m =>
		{
			var host = new TorabasamiTestHost(m);
			switch (m.Entry)
			{
				case 0x0063B930: TorabasamiObject.StepSnap(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
