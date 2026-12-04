using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	/// <summary>The recording host of the proximity cues; the stub results come from the vector.</summary>
	private sealed class ProximityCueHost(LowRangeVector machine) : IProximityCueHost
	{
		private readonly BlockCueRecordedResults _results = new(machine);

		private LowRangeCall Call(uint ident) => machine.Call(ident);

		public uint Allocate(int size)
		{
			Call(0x005CABA4).Arg(size).Add();
			return _results.Next(0x005CABA4);
		}

		public void Free(uint pointer) => Call(0x005C2F74).Arg(pointer).Add();
		public void DestroyEntityBase(uint instance) => Call(0x007B4AEC).Ecx(instance).Add();
		public void ConstructEntityBase(uint instance, uint parent) => Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void DestroyEntity(uint instance) => Call(0x007BA1F0).Ecx(instance).Add();
		public void ConstructEntity(uint instance, uint parent) => Call(0x007BA278).Ecx(instance).Arg(parent).Add();
		public void ConstructThird(uint instance, uint parent, uint record) => Call(0x0065C844).Ecx(instance).Arg(parent).Arg(record).Add();
		public void ApplySetData(uint instance, uint record) => Call(0x007BA33C).Ecx(instance).Arg(record).Add();
		public void ReleaseEffect(uint effect) => Call(0x005CDCC0).Arg(effect).Add();

		public uint CreateEffect(uint position, uint offset, uint effectId, uint flags)
		{
			Call(0x00509DC4).Arg(position).Arg(offset).Arg(effectId).Arg(flags).Data(position, 12).Data(offset, 12).Add();
			return _results.Next(0x00509DC4);
		}

		public void SetEffectPosition(uint effect, uint position) => Call(0x00508DB8).Ecx(effect).Arg(position).Data(position, 12).Add();
		public void SetEffectAngles(uint effect, uint angles) => Call(0x00508DD0).Ecx(effect).Arg(angles).Data(angles, 12).Add();

		public uint IsEffectUpdateSuspended()
		{
			Call(0x004FBEEC).Add();
			return _results.Next(0x004FBEEC);
		}

		public uint GetPlayer(uint slot)
		{
			Call(0x0068D5A8).Arg(slot).Add();
			return _results.Next(0x0068D5A8);
		}

		public float SquaredDistance(uint first, uint second)
		{
			Call(0x0078EA50).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(_results.Next(0x0078EA50));
		}

		public uint AddEntityBits(uint instance, uint bits)
		{
			Call(0x0081137C).Arg(instance).Arg(bits).Add();
			return _results.Next(0x0081137C);
		}

		public uint IsPlayerWithin(uint instance, float squaredRange)
		{
			Call(0x00661E0C).Ecx(instance).Arg(squaredRange).Add();
			return _results.Next(0x00661E0C);
		}

		public uint GetControllerIndex()
		{
			Call(0x00694C6C).Add();
			return _results.Next(0x00694C6C);
		}

		public uint IsButtonPressed(uint controller, uint mask)
		{
			Call(0x007C1160).Ecx(controller).Arg(mask).Add();
			return _results.Next(0x007C1160);
		}

		public uint IsPlayerLocked(uint player)
		{
			Call(0x00689410).Ecx(player).Add();
			return _results.Next(0x00689410);
		}

		public void StartInteraction() => Call(0x0079F218).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			LowRangeCall call = Call(function).Ecx(instance);
			foreach (uint argument in arguments)
				call.Arg(argument);
			call.Add();
			return _results.Next(function);
		}

		public void DisableFog() => Call(0x0082DBAC).Add();
		public void RestoreFog() => Call(0x0082DAB0).Add();
		public void PushMatrix() => Call(0x0082D7B0).Add();
		public void PopMatrix() => Call(0x0082DA80).Add();
		public void BindTextures(uint textures) => Call(0x00829CC8).Ecx(textures).Add();
		public void Translate(uint vector) => Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateAngles(uint matrix, uint first, uint second, uint third) => Call(0x0083A314).Ecx(matrix).Edx(first).Arg(second).Arg(third).Add();
		public void ScaleRows(uint matrix, uint first, uint second, uint third) => Call(0x0082FA0C).Ecx(matrix).Arg(first).Arg(second).Arg(third).Add();
		public void DrawModel(uint model) => Call(0x00831758).Ecx(model).Add();
		public void BeginMotion() => Call(0x00835F78).Ecx(0u).Add();
		public void EndMotion() => Call(0x0083603C).Add();
	}

	[Fact]
	public void ProximityCues_Slots_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065C1FC_proximity_slots.json", 45, m =>
		{
			switch (m.Entry)
			{
				case 0x0065C1FC: ProximityCueObjects.ToggleSlotTimer(m.Arg(0), m); break;
				case 0x0065C230: ProximityCueObjects.StartSlotTimerFromStack(m.Arg(0), m); break;
				case 0x0065C235: ProximityCueObjects.StartSlotTimer(m.Vector.GetProperty("eaxIn").GetUInt32(), m); break;
				case 0x0065C24C: ProximityCueObjects.InitializeFirstTuning(m); break;
				case 0x0065C3C4: ProximityCueObjects.InitializeSecondTuning(m); break;
				case 0x0065C5E0: ProximityCueObjects.InitializeThirdTuning(m); break;
				case 0x0065C674: ProximityCueObjects.StepThird(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityCues_First_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065C26C_proximity_first.json", 29, m =>
		{
			var host = new ProximityCueHost(m);
			switch (m.Entry)
			{
				case 0x0065C26C: ProximityCueObjects.DeleteFirst(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065C2D0: Assert.Equal(m.Eax, ProximityCueObjects.ConstructFirst(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065C348: ProximityCueObjects.StepFirst(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityCues_Second_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065C3E4_proximity_second.json", 44, m =>
		{
			var host = new ProximityCueHost(m);
			switch (m.Entry)
			{
				case 0x0065C3E4: ProximityCueObjects.DeleteSecond(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065C408: ProximityCueObjects.DestroySecond(m.Ecx, m, host); break;
				case 0x0065C47C: Assert.Equal(m.Eax, ProximityCueObjects.ConstructSecond(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0065C538: ProximityCueObjects.StepSecond(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void ProximityCues_Third_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0065C600_proximity_third.json", 56, m =>
		{
			var host = new ProximityCueHost(m);
			switch (m.Entry)
			{
				case 0x0065C600: ProximityCueObjects.DeleteThird(m.Ecx, m.Arg(0), m, host); break;
				case 0x0065C624: ProximityCueObjects.DestroyThird(m.Ecx, m, host); break;
				case 0x0065C684: ProximityCueObjects.DrawThird(m.Ecx, m, host); break;
				case 0x0065C7C8: Assert.Equal(m.Eax, ProximityCueObjects.CreateThird(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
