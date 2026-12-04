using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Core;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private const uint HazardPulseResult = 0x40F10000;

	private sealed class HazardPulseTestHost(LowRangeVector machine) : RecordingObjectHost(machine), IHazardPulseHost
	{
		private readonly Dictionary<uint, int> _used = [];

		private uint Ret(uint ident)
		{
			if (!Machine.Vector.TryGetProperty("rets", out JsonElement rets) || !rets.TryGetProperty($"{ident:X8}", out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_used.TryGetValue(ident, out int index);
			_used[ident] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Ret(0x005CABA4);
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyActorBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void DestroyMotionObjectBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void ConstructActorBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void ConstructMotionObjectBase(uint instance, uint parent) => Machine.Call(0x006132E4).Ecx(instance).Arg(parent).Add();
		public void ApplySpawnRecord(uint function, uint instance, uint spawn) => Machine.Call(function).Ecx(instance).Arg(spawn).Add();
		public void InitializeColliders(uint instance, uint template, uint flag) => Machine.Call(0x007B9A88).Ecx(instance).Arg(template).Arg(flag).Add();
		public void SetColliderFlagBits(uint instance, uint collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlagBits(uint instance, uint collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public void ApplyTableRecord(uint instance, uint record) =>
			Machine.Call(0x007B5038).Ecx(instance).Arg(LowRangeCall.Stack).Data(BitConverter.GetBytes(record)).Add();

		public void InitializeMotionRig(uint instance, uint mode) => Machine.Call(0x007AA4C8).Ecx(instance).Arg(mode).Add();
		public void UpdateMotionRig(uint instance) => Machine.Call(0x007AA094).Ecx(instance).Add();

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Ret(0x0068D5A8);
		}

		public float PlanarDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x007A9180));
		}

		public float DistanceSquared(uint first, uint second)
		{
			Machine.Call(0x0078EA2C).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Ret(0x0078EA2C));
		}

		public uint IsPlayerInRange(uint instance, uint player, uint range)
		{
			Machine.Call(0x007B8338).Ecx(instance).Arg(player).Arg(range).Add();
			return Ret(0x007B8338);
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Machine.Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return Ret(function);
		}

		public uint IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return Ret(0x004F7C84);
		}

		public void ProbeGround(uint instance, uint mode, Span<uint> position)
		{
			Machine.Call(0x00772B44).Ecx(instance).Arg(mode).Arg(LowRangeCall.Stack).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("floor").GetString()!).CopyTo(System.Runtime.InteropServices.MemoryMarshal.AsBytes(position));
		}

		public void DrawScaledModel(uint instance, ReadOnlySpan<uint> scale, uint flag) =>
			Machine.Call(0x00779D4C).Ecx(instance).Arg(LowRangeCall.Stack).Arg(flag).Data(scale).Add();

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawAnimatedModel(uint model, uint rig, uint motion, uint frame) => Machine.Call(0x008304E0).Arg(model).Arg(rig).Arg(motion).Arg(frame).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x0083046C).Arg(model).Arg(motion).Arg(frame).Add();
		public void DrawModel(uint model) => Machine.Call(0x0082E760).Arg(model).Add();

		public uint AllocateBlock(uint size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Ret(0x008581C5);
		}

		public void ConstructModelArchive(uint archive, uint mode, uint descriptor, uint first, uint second, uint third) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(descriptor).Arg(first).Arg(second).Arg(third).Add();

		public void DeleteArchive(uint archive, uint flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8610);
		}

		public uint GetArchiveTextureList(uint archive, uint index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8624);
		}

		public uint GetArchiveMotion(uint archive, uint index)
		{
			Machine.Call(0x005B8638).Ecx(archive).Arg(index).Add();
			return Ret(0x005B8638);
		}

		public uint CreateEffect(uint position, uint attachment, uint kind)
		{
			Machine.Call(0x00509B24).Arg(position).Arg(attachment).Arg(kind).Data(position, 12).Data(attachment, 12).Add();
			return Ret(0x00509B24);
		}

		public void SetEffectBits(uint effect, uint bits) => Machine.Call(0x00508F08).Ecx(effect).Arg(bits).Add();
		public void SetEffectColor(uint effect, uint color) => Machine.Call(0x00508EE4).Ecx(effect).Arg(color).Add();
		public void SetEffectValue(uint effect, uint value) => Machine.Call(0x00508DAC).Ecx(effect).Arg(value).Add();
		public void MarkLinkedRecord(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public void ConstructSpawnRecordTask(uint task, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(task).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public void SpawnEffectAt(uint position, uint effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();

		public void PlaySoundAt(uint sound, uint position, uint first, uint second) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();
	}

	[Fact]
	public void HazardPulseZoneLogic_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00678F34_hazard_pulse_zone.json", 134, m =>
		{
			var host = new HazardPulseTestHost(m);
			switch (m.Entry)
			{
				case 0x00678F34: HazardPulseZoneObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x00678F58: HazardPulseZoneObject.Destroy(m.Ecx, m, host); break;
				case 0x00678FD8: m.WriteUInt32(HazardPulseResult, BitConverter.SingleToUInt32Bits(HazardPulseZoneObject.GetDamageScale(m))); break;
				case 0x00679010: HazardPulseZoneObject.MarkPlayerHit(m.Ecx, m.Arg(0), m); break;
				case 0x00679028: HazardPulseZoneObject.Update(m.Ecx, m, host); break;
				case 0x006790B8: HazardPulseZoneObject.RunPulse(m.Ecx, m, host); break;
				case 0x00679558: HazardPulseZoneObject.StartPulse(m.Ecx, m, host); break;
				case 0x006791DC: HazardPulseZoneObject.EndPulse(m.Ecx, m, host); break;
				case 0x00679208: HazardPulseZoneObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void HazardPulseZoneSetup_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("0067925C_hazard_pulse_zone_setup.json", 19, m =>
		{
			var host = new HazardPulseTestHost(m);
			switch (m.Entry)
			{
				case 0x0067925C: HazardPulseZoneObject.ReleaseArchive(m, host); break;
				case 0x0067927C: Assert.Equal(m.Eax, HazardPulseZoneObject.Create(m.Arg(0), m, host)); break;
				case 0x006792F8: Assert.Equal(m.Eax, HazardPulseZoneObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0067948C: HazardPulseZoneObject.LoadModels(m.Ecx, m, host); break;
				case 0x006794B4: HazardPulseZoneObject.InitializeTuning(m); break;
				case 0x006794D4: Assert.Equal(m.Eax, HazardPulseZoneObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void HazardMotionProp_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00679588_hazard_motion_prop.json", 57, m =>
		{
			var host = new HazardPulseTestHost(m);
			switch (m.Entry)
			{
				case 0x00679588: HazardMotionPropObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006795AC: HazardMotionPropObject.Destroy(m.Ecx, m, host); break;
				case 0x006795FC: HazardMotionPropObject.Draw(m.Ecx, m, host); break;
				case 0x00679658: HazardMotionPropObject.ReleaseArchive(m, host); break;
				case 0x00679678: Assert.Equal(m.Eax, HazardMotionPropObject.Create(m.Arg(0), m, host)); break;
				case 0x006796F4: Assert.Equal(m.Eax, HazardMotionPropObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006797A0: HazardMotionPropObject.ClampModelIndex(m.Ecx, m); break;
				case 0x006797BC: HazardMotionPropObject.LoadModels(m.Ecx, m, host); break;
				case 0x00679800: Assert.Equal(m.Eax, HazardMotionPropObject.LoadArchive(m, host)); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}

	[Fact]
	public void HazardFallingMine_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00679884_hazard_falling_mine.json", 126, m =>
		{
			var host = new HazardPulseTestHost(m);
			switch (m.Entry)
			{
				case 0x00679884: HazardFallingMineObject.Delete(m.Ecx, m.Arg(0), m, host); break;
				case 0x006798A8: HazardFallingMineObject.Destroy(m.Ecx, m, host); break;
				case 0x00679910: m.WriteUInt32(HazardPulseResult, BitConverter.SingleToUInt32Bits(HazardFallingMineObject.GetDamageScale(m))); break;
				case 0x00679948: HazardFallingMineObject.Update(m.Ecx, m, host); break;
				case 0x006799C8: HazardFallingMineObject.ApplyProximityHits(m.Ecx, m, host); break;
				case 0x00679AC4: HazardFallingMineObject.Detonate(m.Ecx, m, host); break;
				case 0x00679B70: HazardFallingMineObject.SpawnDetonationEffects(m.Ecx, m, host); break;
				case 0x00679DFC: HazardFallingMineObject.Draw(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
