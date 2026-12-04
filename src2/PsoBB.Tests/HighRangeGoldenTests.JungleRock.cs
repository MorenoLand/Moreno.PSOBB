using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class JungleRockHost(LowRangeVector machine) : RecordingObjectHost(machine), IJungleRockHost
	{
		private readonly Dictionary<string, int> _next = [];

		public uint Next(string name)
		{
			if (!Machine.Vector.TryGetProperty(name, out JsonElement element))
				return 0;
			uint[] values = element.ValueKind == JsonValueKind.Array ? element.EnumerateArray().Select(e => e.GetUInt32()).ToArray() : [element.GetUInt32()];
			if (values.Length == 0)
				return 0;
			_next.TryGetValue(name, out int index);
			_next[name] = index + 1;
			return values[Math.Min(index, values.Length - 1)];
		}

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x00577194:
				case 0x0057955C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void ConstructFirstRockBase(uint instance) => Machine.Call(0x006347A4).Ecx(instance).Add();
		public void ConstructSecondRockBase(uint instance) => Machine.Call(0x006338E8).Ecx(instance).Add();
		public void UpdateFirstRockBase(uint instance) => Machine.Call(0x00633734).Ecx(instance).Add();
		public void ConstructFade(uint fade) => Machine.Call(0x0057713C).Ecx(fade).Add();
		public void StartFade(uint fade) => Machine.Call(0x0057739C).Ecx(fade).Add();
		public void StepFade(uint fade) => Machine.Call(0x005771A4).Ecx(fade).Add();
		public void SetFadeDecreasing(uint fade) => Machine.Call(0x00577234).Ecx(fade).Add();
		public void SetFadeIncreasing(uint fade) => Machine.Call(0x0057723C).Ecx(fade).Add();

		public uint IsFadeBelowThreshold(uint fade)
		{
			Machine.Call(0x00577244).Ecx(fade).Add();
			return Next("below");
		}

		public uint GetArchiveModel(uint archive, uint index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next("models");
		}

		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();

		public uint CreateSpawnHandle(ReadOnlySpan<uint> record)
		{
			Machine.Call(0x0065F960).Arg(LowRangeCall.Stack).Data(record).Add();
			return Next("handle");
		}

		public uint PlaySound(int sound, uint position, uint offset, uint flags)
		{
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();
			return Next("sound");
		}

		public void ProjectPoint(uint matrix, uint point, Span<float> destination)
		{
			Machine.Call(0x00830AA0).Ecx(matrix).Edx(point).Arg(LowRangeCall.Stack).Data(point, 12).Add();
			destination[0] = BitConverter.UInt32BitsToSingle(0x12345678);
			destination[1] = BitConverter.UInt32BitsToSingle(0x9ABCDEF0);
			destination[2] = BitConverter.UInt32BitsToSingle(Next("depth"));
		}

		public int GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return (int)Next("build");
		}

		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformVector(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source).Add();
			destination[0] = 0x3FA00000;
			destination[1] = 0x3F000000;
			destination[2] = 0xC0200000;
		}

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();

		public void AddVector(Span<uint> vector, ReadOnlySpan<uint> addend) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Data<uint>(vector).Data(addend).Add();

		public void ConstructEffect(uint instance, uint parent, ReadOnlySpan<uint> record) =>
			Machine.Call(0x006441F4).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(record).Add();

		public uint New(int size)
		{
			Machine.Call(0x008581C5).Arg(size).Add();
			return Next("blocks");
		}

		public void FreeMemory(uint block) => Machine.Call(0x00857E98).Arg(block).Add();

		public void LoadBml(uint archive, uint mode, uint record) =>
			Machine.Call(0x005B7A84).Ecx(archive).Arg(mode).Arg(record).Arg(0u).Arg(0u).Arg(0u).Add();

		public int GetCurrentArea()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Next("area");
		}

		public uint LoadTextureArchive(uint name)
		{
			Machine.Call(0x008009DC).Arg(name).Add();
			return Next("texture");
		}

		public void AddModelEntry(uint id, uint model, uint textures, uint recordValue, uint height) =>
			Machine.Call(0x006086E8).Arg(id).Arg(model).Arg(textures).Arg(recordValue).Arg(height).Add();

		public void ConstructObstacleBase(uint instance, uint parent) => Machine.Call(0x00770748).Ecx(instance).Arg(parent).Add();
		public void DestroyObstacleBase(uint instance) => Machine.Call(0x00770660).Ecx(instance).Add();
		public void FinishObstacleBase(uint instance) => Machine.Call(0x0077A1F4).Ecx(instance).Add();

		public void BuildOrientedBounds(uint x, uint y, uint z, uint angle, uint collider, Span<uint> destination)
		{
			Machine.Call(0x007B97D0).Arg(x).Arg(y).Arg(z).Arg(angle).Arg(collider).Arg(LowRangeCall.Stack).Add();
			Span<byte> bytes = MemoryMarshal.AsBytes(destination);
			for (int index = 0; index < 0x60; index++)
				bytes[index] = (byte)(index * 7 + 3);
		}

		public void BuildSphereBounds(uint x, uint y, uint z, uint collider, Span<uint> destination)
		{
			Machine.Call(0x007B97A0).Arg(x).Arg(y).Arg(z).Arg(collider).Arg(LowRangeCall.Stack).Add();
			Span<byte> bytes = MemoryMarshal.AsBytes(destination);
			for (int index = 0; index < 0x10; index++)
				bytes[index] = (byte)(index * 5 + 0x41);
		}

		public int OrientedBoundsOverlapSphere(ReadOnlySpan<uint> bounds, ReadOnlySpan<uint> sphere)
		{
			Machine.Call(0x0083D2FC).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(bounds).Data(sphere).Add();
			return (int)Next("overlaps");
		}

		public int SpheresOverlap(ReadOnlySpan<uint> first, ReadOnlySpan<uint> second)
		{
			Machine.Call(0x0083DBD4).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(first).Data(second).Add();
			return (int)Next("overlaps");
		}

		public uint CanBePushed(uint instance)
		{
			Machine.Call(0x0068C414).Ecx(instance).Add();
			return Next("can_push");
		}

		public float Sine(uint angle)
		{
			Machine.Call(0x0082DCBC).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(Next("sines"));
		}

		public float Cosine(uint angle)
		{
			Machine.Call(0x0082DDD8).Ecx(angle).Add();
			return BitConverter.UInt32BitsToSingle(Next("cosines"));
		}

		public void PushObject(uint instance, float first, float second) => Machine.Call(0x0077A0F8).Ecx(instance).Arg(first).Arg(second).Add();
		public void DestroyFieldBase(uint instance) => Machine.Call(0x006296C8).Ecx(instance).Add();
		public void ConstructFieldBase(uint instance, uint parent) => Machine.Call(0x0062998C).Ecx(instance).Arg(parent).Add();

		public uint GetPlayer(uint id)
		{
			Machine.Call(0x0068D5A8).Arg(id).Add();
			return Next("player");
		}

		public uint GetLocalPlayerId()
		{
			Machine.Call(0x0071891C).Add();
			return Next("local");
		}

		public float HorizontalDistanceSquared(uint first, uint second)
		{
			Machine.Call(0x007A9180).Arg(first).Arg(second).Data(first, 12).Data(second, 12).Add();
			return BitConverter.UInt32BitsToSingle(Next("distance"));
		}
	}

	private static JungleRockHost NewJungleRockHost(LowRangeVector machine)
	{
		var host = new JungleRockHost(machine);
		host.Allocated = host.Next("allocation");
		return host;
	}

	[Fact]
	public void JungleRockModel2_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00635484_jungle_rock_model2.json", 36, m =>
		{
			JungleRockHost host = NewJungleRockHost(m);
			switch (m.Entry)
			{
				case 0x00635484: Assert.Equal(m.Eax, JungleRockModel2Object.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x0063564C: JungleRockModel2Object.Update(m.Ecx, host); break;
				case 0x00635664: JungleRockModel2Object.SpawnDebris(m.Ecx, m, host); break;
				case 0x00635810: Assert.Equal(m.Eax, JungleRockModel2Object.PlaySound(m.Ecx, host)); break;
				case 0x00635828: JungleRockModel2Object.UpdateFadeState(m.Ecx, m, host); break;
				case 0x0063589C: JungleRockModel2Object.RunFade(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleRockModel4_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006358B8_jungle_rock_model4.json", 29, m =>
		{
			JungleRockHost host = NewJungleRockHost(m);
			switch (m.Entry)
			{
				case 0x006358B8: Assert.Equal(m.Eax, JungleRockModel4Object.Create(m.Arg(0), m, host)); break;
				case 0x00635930: Assert.Equal(m.Eax, JungleRockModel4Object.Construct(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00635AD0: JungleRockModel4Object.Update(m.Ecx, host); break;
				case 0x00635ADC: JungleRockModel4Object.UpdateFadeState(m.Ecx, m, host); break;
				case 0x00635B50: JungleRockModel4Object.RunFade(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleRockArchive_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00635B6C_jungle_rock_archive.json", 9, m =>
		{
			JungleRockHost host = NewJungleRockHost(m);
			switch (m.Entry)
			{
				case 0x00635B6C: JungleRockArchive.Load(m, host); break;
				case 0x006360B4: JungleRockArchive.InitializeConstants(m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleRockObstacle_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00635C80_jungle_rock_obstacle.json", 59, m =>
		{
			JungleRockHost host = NewJungleRockHost(m);
			switch (m.Entry)
			{
				case 0x00635C80: JungleRockObstacleObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x00635CA4: JungleRockObstacleObject.Destroy(m.Ecx, m, host); break;
				case 0x00635D1C: Assert.Equal(m.Eax, JungleRockObstacleObject.Create(m.Arg(0), m, host)); break;
				case 0x00635D98: Assert.Equal(m.Eax, JungleRockObstacleObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00635EF4: JungleRockObstacleObject.PushOverlappingObjects(m.Ecx, m, host); break;
				case 0x00636068: JungleRockObstacleObject.PushObject(m.Ecx, m.Arg(0), m, host); break;
				case 0x006360D4: JungleRockObstacleObject.InitializeUniformCollider(m.Ecx, m); break;
				case 0x0063613C: JungleRockObstacleObject.InitializeScaledCollider(m.Ecx, m); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleRockRange_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006361A4_jungle_rock_range.json", 51, m =>
		{
			JungleRockHost host = NewJungleRockHost(m);
			switch (m.Entry)
			{
				case 0x006361A4: JungleRockRangeObject.DeletingDestroy(m.Ecx, m.Arg(0), m, host); break;
				case 0x006361C8: JungleRockRangeObject.Destroy(m.Ecx, m, host); break;
				case 0x00636218: Assert.Equal(m.Eax, JungleRockRangeObject.CheckInRange(m.Ecx, m, host)); break;
				case 0x00636310: Assert.Equal(m.Eax, JungleRockRangeObject.Construct(m.Ecx, m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
