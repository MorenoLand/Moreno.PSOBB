using System;
using System.Linq;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private static uint DamageFieldWord(LowRangeVector m, string name) => unchecked((uint)m.Vector.GetProperty(name).GetInt64());

	private static uint[] DamageFieldWords(LowRangeVector m, string name) =>
		m.Vector.GetProperty(name).EnumerateArray().Select(e => unchecked((uint)e.GetInt64())).ToArray();

	private sealed class DamageFieldHost(LowRangeVector machine) : RecordingObjectHost(machine), IPeriodicDamageFieldHost
	{
		private int _box;
		private int _sphere;

		public void ConstructActorBase(uint instance, uint argument) => Machine.Call(0x00770748).Ecx(instance).Arg(argument).Add();
		public void ConstructFromSpawnRecord(uint instance, uint record) => Machine.Call(0x007BA33C).Ecx(instance).Arg(record).Add();
		public void ResetProbePoint(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();

		public uint AllocateBlock(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return DamageFieldWord(Machine, "allocated");
		}

		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterFieldEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterFieldEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void FreeBlock(uint block) => Machine.Call(0x00857E98).Arg(block).Add();
		public void DestroyActorBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();

		public void BuildHitBox(uint x, uint y, uint z, int angle, uint record, Span<byte> corners)
		{
			Machine.Call(0x007B97D0).Arg(x).Arg(y).Arg(z).Arg(angle).Arg(record).Arg(LowRangeCall.Stack).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("corners").GetString()!).CopyTo(corners);
		}

		public void BuildHitSphere(uint x, uint y, uint z, uint record, Span<byte> sphere)
		{
			Machine.Call(0x007B97A0).Arg(x).Arg(y).Arg(z).Arg(record).Arg(LowRangeCall.Stack).Add();
			Convert.FromHexString(Machine.Vector.GetProperty("sphere").GetString()!).CopyTo(sphere);
		}

		public bool BoxIntersectsSphere(ReadOnlySpan<byte> corners, ReadOnlySpan<byte> sphere)
		{
			Machine.Call(0x0083D2FC).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(corners).Data(sphere).Add();
			uint[] values = DamageFieldWords(Machine, "intersects");
			return values[Math.Min(_box++, values.Length - 1)] != 0;
		}

		public bool SpheresIntersect(ReadOnlySpan<byte> first, ReadOnlySpan<byte> second)
		{
			Machine.Call(0x0083DBD4).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(first).Data(second).Add();
			uint[] values = DamageFieldWords(Machine, "spheres");
			return values[Math.Min(_sphere++, values.Length - 1)] != 0;
		}

		public void SubtractHealth(uint actor, int amount) => Machine.Call(0x00777414).Ecx(actor).Arg(amount).Add();

		public int ClampHealth(uint actor)
		{
			Machine.Call(0x00775270).Ecx(actor).Add();
			return (int)DamageFieldWord(Machine, "clamp");
		}

		public void SetHealth(uint actor, int health) => Machine.Call(0x00770B58).Ecx(actor).Arg(health).Add();
	}

	[Fact]
	public void PeriodicDamageField_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00619568_damage_field.json", 46, m =>
		{
			var host = new DamageFieldHost(m);
			switch (m.Entry)
			{
				case 0x00619568: PeriodicDamageField.Delete(m.Ecx, m.IntArg(0), m, host); break;
				case 0x0061958C: PeriodicDamageField.Destroy(m.Ecx, m, host); break;
				case 0x00619680: Assert.Equal(m.Eax, PeriodicDamageField.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00619A18: PeriodicDamageField.FillRoundHitBlock(m.Ecx, m); break;
				case 0x00619A84: PeriodicDamageField.FillBoxHitBlock(m.Ecx, m); break;
				case 0x00619948: PeriodicDamageField.ApplyPeriodicDamage(m.Ecx, m.Arg(0), m, host); break;
				case 0x006197D4: PeriodicDamageField.Step(m.Ecx, m, host); break;
				case 0x006199F8: PeriodicDamageField.InitializeConstants(m); break;
				default: throw new InvalidOperationException($"Unexpected entry 0x{m.Entry:X8}.");
			}
		});
	}
}
