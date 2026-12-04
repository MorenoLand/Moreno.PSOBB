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
	private const uint PulseEmitterResult = 0x40F10000;

	private sealed class PulseEmitterTestHost : RecordingObjectHost, IPulseEmitterHost
	{
		private readonly Dictionary<uint, uint[]> _values = [];
		private readonly Dictionary<uint, int> _used = [];

		public PulseEmitterTestHost(LowRangeVector machine) : base(machine)
		{
			if (!machine.Vector.TryGetProperty("rets", out JsonElement element))
				return;
			foreach (JsonProperty property in element.EnumerateObject())
				_values[Convert.ToUInt32(property.Name, 16)] = property.Value.EnumerateArray().Select(v => v.GetUInt32()).ToArray();
		}

		private uint Next(uint ident)
		{
			if (!_values.TryGetValue(ident, out uint[]? values) || values.Length == 0)
				return 0;
			_used.TryGetValue(ident, out int used);
			_used[ident] = used + 1;
			return values[Math.Min(used, values.Length - 1)];
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next(0x005CABA4);
		}

		public uint IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return Next(0x004F7C84);
		}

		public uint GetPlayer(uint index)
		{
			Machine.Call(0x0068D5A8).Arg(index).Add();
			return Next(0x0068D5A8);
		}

		public double PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x007A9180));
		}

		public double DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next(0x0078EA2C));
		}

		public void AnimateBody(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();
		public void BroadcastState(uint instance, int target) => Machine.Call(0x006946A8).Arg(instance).Arg(target).Add();

		public uint GetBankModel(uint bank, uint index)
		{
			Machine.Call(0x005B8610).Ecx(bank).Arg(index).Add();
			return Next(0x005B8610);
		}

		public uint GetBankTextures(uint bank, uint index)
		{
			Machine.Call(0x005B8624).Ecx(bank).Arg(index).Add();
			return Next(0x005B8624);
		}

		public uint GetBankMotion(uint bank, uint index)
		{
			Machine.Call(0x005B8638).Ecx(bank).Arg(index).Add();
			return Next(0x005B8638);
		}

		public void DoNothing(uint instance) => Machine.Call(0x0061CDB0).Ecx(instance).Add();
		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();
		public void Expire(uint instance) => Machine.Call(0x00651190).Ecx(instance).Add();

		public int GetOperationMode()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)Next(0x00807AC0));
		}

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public float ApplyHit(uint target, uint source, uint kind, float amount, int third, int fourth, int fifth)
		{
			uint function = Machine.ReadUInt32(Machine.ReadUInt32(target) + 0x60);
			Machine.Call(function).Ecx(target).Arg(source).Arg(kind).Arg(amount).Arg(third).Arg(fourth).Arg(fifth).Add();
			return 7.0f;
		}

		public uint CheckDraw(uint instance, uint first, uint second)
		{
			Machine.Call(0x007BA468).Ecx(instance).Arg(first).Arg(second).Add();
			return Next(0x007BA468);
		}

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void ScaleMatrix(uint vector) => Machine.Call(0x00831290).Ecx(vector).Data(vector, 12).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083BD00).Ecx(model).Edx(motion).Arg(frame).Add();
		public void ClearColliderFlags(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public uint IsModeCategorySix()
		{
			Machine.Call(0x00807DE4).Add();
			return Next(0x00807DE4);
		}

		public void AnnounceObject(uint instance, uint position, uint flag) => Machine.Call(0x005C9874).Arg(instance).Arg(position).Arg(flag).Data(position, 12).Add();
		public void RunActivationHook(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public void StoreTableRecord(uint instance, ReadOnlySpan<ushort> record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(MemoryMarshal.AsBytes(record)).Add();

		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void ApplySpawn(uint instance, uint spawn) => Machine.Call(0x007BA33C).Ecx(instance).Arg(spawn).Add();
		public void ApplyMotionPreset(uint instance, uint preset) => Machine.Call(0x007AA4C8).Ecx(instance).Arg(preset).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void DeleteBank(uint bank, int flags) => Machine.Call(0x004066A8).Ecx(bank).Arg(flags).Add();
		public void StepAltCharging(uint instance) => Machine.Call(0x00650A40).Ecx(instance).Add();
		public void StepAltDischarging(uint instance) => Machine.Call(0x00650790).Ecx(instance).Add();

		public float QueryAltTable(uint instance, uint first, float second)
		{
			Machine.Call(0x00650D24).Ecx(instance).Arg(first).Arg(second).Add();
			return 6.5f;
		}
	}

	[Fact]
	public void PulseEmitter_Destroy_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064F918_pulse_emitter_destroy.json", 14, m =>
		{
			var host = new PulseEmitterTestHost(m);
			switch (m.Entry)
			{
				case 0x0064F918: PulseEmitterObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064F93C: PulseEmitterObject.Destroy(m.Ecx, m, host); break;
				case 0x0064F9A4: PulseEmitterAltObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0064F9C8: PulseEmitterAltObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PulseEmitter_Queries_MatchUnicornGolden() =>
		LowRangeVector.Replay("0064FA30_pulse_emitter_queries.json", 87, m =>
		{
			var host = new PulseEmitterTestHost(m);
			switch (m.Entry)
			{
				case 0x00650248: m.WriteUInt32(PulseEmitterResult, BitConverter.SingleToUInt32Bits(PulseEmitterObject.RefreshTableRecord(m.Ecx, m, host))); break;
				case 0x00650210: m.WriteUInt32(PulseEmitterResult, BitConverter.SingleToUInt32Bits(PulseEmitterObject.RefreshForSelector(m.Ecx, m.Arg(1), m, host))); break;
				case 0x0064FA30: m.WriteUInt32(PulseEmitterResult, BitConverter.SingleToUInt32Bits(PulseEmitterObject.RefreshAndGetConstant(m.Ecx, m, host))); break;
				case 0x0064FA48: m.WriteUInt32(PulseEmitterResult, BitConverter.SingleToUInt32Bits(PulseEmitterAltObject.QueryAndGetConstant(m.Ecx, m, host))); break;
				case 0x006501E4: Assert.Equal(m.Eax, PulseEmitterObject.IsWithinRange(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00650140: PulseEmitterObject.HandleEvent(m.Ecx, m.Arg(0), m.Arg(1), m, host); break;
				case 0x00650184: PulseEmitterObject.Arm(m.Ecx, m, host); break;
				case 0x00650304: PulseEmitterObject.ReleaseBank(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PulseEmitter_Step_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064FA60_pulse_emitter_step.json", 103, m =>
		{
			var host = new PulseEmitterTestHost(m);
			switch (m.Entry)
			{
				case 0x0064FA60: PulseEmitterObject.Update(m.Ecx, m, host); break;
				case 0x0064FF78: PulseEmitterObject.StepCharging(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void PulseEmitter_Discharge_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0064FCE0_pulse_emitter_discharge.json", 103, m => PulseEmitterObject.StepDischarging(m.Ecx, m, new PulseEmitterTestHost(m)));

	[Fact]
	public void PulseEmitterAlt_Step_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006504EC_pulse_emitter_alt_step.json", 93, m => PulseEmitterAltObject.Update(m.Ecx, m, new PulseEmitterTestHost(m)));

	[Fact]
	public void PulseEmitter_DrawAndConstruct_MatchUnicornGolden() =>
		LowRangeVector.Replay("00650014_pulse_emitter_draw_init.json", 50, m =>
		{
			var host = new PulseEmitterTestHost(m);
			switch (m.Entry)
			{
				case 0x00650014: PulseEmitterObject.Draw(m.Ecx, m, host); break;
				case 0x00650090: PulseEmitterObject.Initialize(m.Ecx, m); break;
				case 0x006503A0: Assert.Equal(m.Eax, PulseEmitterObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00650324: Assert.Equal(m.Eax, PulseEmitterObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
