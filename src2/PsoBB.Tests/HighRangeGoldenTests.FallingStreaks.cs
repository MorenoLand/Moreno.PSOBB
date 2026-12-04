using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class FallingStreakTestHost : RecordingObjectHost, IFallingStreakHost
	{
		private readonly Dictionary<string, int> _next = [];

		public FallingStreakTestHost(LowRangeVector machine)
			: base(machine) => Allocated = Cycle("ret005CABA4");

		/// <summary>The next value of the recorded return list, which wraps after 16 calls like the generator's stubs.</summary>
		private uint Cycle(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement element))
				return 0;
			uint[] values = element.EnumerateArray().Select(e => e.GetUInt32()).ToArray();
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[index % values.Length];
		}

		public int Rand()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)Cycle("ret008587A5"));
		}

		public float Sine(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Cycle("ret0082DCBC"));
		}

		public float Cosine(int angle)
		{
			Machine.Call(0x0082DDD8).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Cycle("ret0082DDD8"));
		}

		public void AddVector(uint target, uint addend) => Machine.Call(0x0082EBAC).Ecx(target).Edx(addend).Data(target, 12).Data(addend, 12).Add();

		public float PlanarDistanceSquared(uint first, ReadOnlySpan<uint> second)
		{
			Machine.Call(0x0078EA50).Arg(first).Arg(LowRangeCall.Stack).Data(first, 12).Data(second).Add();
			return BitConverter.UInt32BitsToSingle(Cycle("ret0078EA50"));
		}

		public void SubtractVector(Span<uint> point, uint other) => Machine.Call(0x0082F9C4).Ecx(LowRangeCall.Stack).Edx(other).Data<uint>(point).Data(other, 12).Add();
		public void NormalizeVector(Span<uint> vector) => Machine.Call(0x0082DF08).Ecx(LowRangeCall.Stack).Data<uint>(vector).Add();
		public void BeginStreakRender() => Machine.Call(0x007A902C).Add();
		public void EndStreakRender() => Machine.Call(0x007A9044).Add();
		public void PrintDebug(uint code) => Machine.Call(0x0061CDB0).Arg(code).Add();
		public void PrintDebugTrailer() => Machine.Call(0x0061CDB0).Add();
		public void DrawStreak(uint record, uint first, uint second) => Machine.Call(0x0082C07C).Arg(record).Arg(first).Arg(second).Data(record, 16).Add();

		public uint GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return Cycle("ret006DC358");
		}

		public uint GetOperationMode()
		{
			Machine.Call(0x00807AC0).Add();
			return Cycle("ret00807AC0");
		}
	}

	[Fact]
	public void FallingStreakField_MatchUnicornGolden() =>
		LowRangeVector.Replay("006636F8_falling_streak_field.json", 74, m =>
		{
			var host = new FallingStreakTestHost(m);
			switch (m.Entry)
			{
				case 0x006636F8: FallingStreakField.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x0066371C: FallingStreakField.Destroy(m.Ecx, m, host); break;
				case 0x0066376C: Assert.Equal(m.Eax, FallingStreakField.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x006637AC: FallingStreakField.Update(m.Ecx, m, host); break;
				case 0x00663820: FallingStreakField.Draw(m.Ecx, m, host); break;
				case 0x00663964: FallingStreakField.Scatter(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void FallingStreakSpawner_MatchUnicornGolden() =>
		LowRangeVector.Replay("00663ADC_falling_streak_spawner.json", 43, m =>
		{
			var host = new FallingStreakTestHost(m);
			switch (m.Entry)
			{
				case 0x00663ADC: FallingStreakSpawner.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00663B00: FallingStreakSpawner.Destroy(m.Ecx, m, host); break;
				case 0x00663B50: FallingStreakSpawner.Update(m.Ecx, m, host); break;
				case 0x00663C2C: FallingStreakSpawner.Create(m, host); break;
				case 0x00663CA4: Assert.Equal(m.Eax, FallingStreakSpawner.Construct(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	private sealed class ColliderFieldDestructorTestHost : RecordingObjectHost, IColliderFieldDestructorHost
	{
		public ColliderFieldDestructorTestHost(LowRangeVector machine)
			: base(machine)
		{
		}

		public void Unregister(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void DestroyMapObjectBase(uint instance) => Machine.Call(0x006131F4).Ecx(instance).Add();
		public void DestroyRockBase(uint instance) => Machine.Call(0x0063323C).Ecx(instance).Add();
	}

	[Fact]
	public void ColliderFieldDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00663CD0_collider_field_destructors.json", 19, m =>
		{
			var host = new ColliderFieldDestructorTestHost(m);
			switch (m.Entry)
			{
				case 0x00663CD0: HeldChildFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00663CF4: HeldChildFieldObject.Destroy(m.Ecx, m, host); break;
				case 0x00663D80: ColliderReleaseFieldObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00663DA4: ColliderReleaseFieldObject.Destroy(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
