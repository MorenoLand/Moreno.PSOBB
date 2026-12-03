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
	private sealed class JungleNokogiriHost(LowRangeVector machine) : RecordingObjectHost(machine), IJungleNokogiriHost
	{
		private readonly Dictionary<string, int> _next = [];

		private uint Next(string name)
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

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next("allocations");
		}

		public void ConstructAnimatedBase(uint instance, uint parent, uint spawn) =>
			Machine.Call(0x0063DEAC).Ecx(instance).Arg(parent).Arg(spawn).Data(spawn, 60).Add();

		public void ConstructAnimatedBase(uint instance, uint parent, ReadOnlySpan<byte> spawnRecord) =>
			Machine.Call(0x0063DEAC).Ecx(instance).Arg(parent).Arg(LowRangeCall.Stack).Data(spawnRecord).Add();

		public void DestroyAnimatedBase(uint instance) => Machine.Call(0x0063DE5C).Ecx(instance).Add();
		public void ApplySpawnSetup(uint instance) => Machine.Call(0x0063DDC0).Ecx(instance).Add();

		public uint GetArchiveTextures(int index)
		{
			Machine.Call(0x0063DFB4).Arg(index).Add();
			return Next("textures");
		}

		public uint GetArchiveMotion(int index)
		{
			Machine.Call(0x0063DFCC).Arg(index).Add();
			return Next("motions");
		}

		public uint GetArchiveModel(int index)
		{
			Machine.Call(0x0063DFE4).Arg(index).Add();
			return Next("models");
		}

		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();
		public void SetColliderFlags(uint instance, int collider, uint bits) => Machine.Call(0x007B52C4).Ecx(instance).Arg(collider).Arg(bits).Add();
		public void ClearColliderFlags(uint instance, int collider, uint bits) => Machine.Call(0x007B52EC).Ecx(instance).Arg(collider).Arg(bits).Add();

		public int IsWithinRange(uint instance, uint other, float distance)
		{
			Machine.Call(0x007B8338).Ecx(instance).Arg(other).Arg(distance).Add();
			return (int)Next("in_range");
		}

		public int GetBuildMode()
		{
			Machine.Call(0x006DC358).Add();
			return (int)Next("build_modes");
		}

		public uint GetPlayer(uint slot)
		{
			Machine.Call(0x0068D5A8).Arg(slot).Add();
			return Next("players");
		}

		public int GetCurrentMode()
		{
			Machine.Call(0x00807AC0).Add();
			return (int)Next("modes");
		}

		public void PlayObjectSound(int sound, uint instance, uint position, uint first, uint second) =>
			Machine.Call(0x008144B0).Arg(sound).Arg(instance).Arg(position).Arg(first).Arg(second).Data(position, 12).Add();

		public void SendSwitchRecord(ReadOnlySpan<byte> record) => Machine.Call(0x008003E0).Ecx(LowRangeCall.Stack).Data(record).Add();
		public void DebugText(uint id, uint text) => Machine.Call(0x0061CDB0).Arg(id).Arg(text).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x0061CDB0:
				case 0x0063CD20:
				case 0x0063CD28:
				case 0x0063D1B0:
				case 0x0063D1E0:
				case 0x0063D248:
				case 0x0063DDC0:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				case 0x0063DC9C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return Next("slot44");
				case 0x0063D2B8:
				case 0x0063DC7C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public float CallVirtualFloat(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x0063DA1C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return BitConverter.UInt32BitsToSingle(Next("strength"));
				case 0x007B4B48:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Arg(arguments[2]).Arg(arguments[3]).Arg(arguments[4]).Arg(arguments[5]).Add();
					return 1.0f;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public void BeginDraw() => Machine.Call(0x00835068).Add();
		public void EndDraw() => Machine.Call(0x00835078).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void DrawPosedModel(uint model, uint motion, uint frame) => Machine.Call(0x00835574).Ecx(model).Edx(motion).Arg(frame).Add();
		public void BeginOverlay() => Machine.Call(0x0082DBAC).Add();
		public void EndOverlay() => Machine.Call(0x0082DAB0).Add();
	}

	[Fact]
	public void JungleNokogiriSaw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063CE0C_nokogiri_saw.json", 42, m =>
		{
			var host = new JungleNokogiriHost(m);
			switch (m.Entry)
			{
				case 0x0063CE0C: JungleNokogiriObject.StepAnimations(m.Ecx, m, host); break;
				case 0x0063CEA4: JungleNokogiriObject.SendSwitchRecord(m.Ecx, m, host); break;
				case 0x0063CEF0: JungleNokogiriObject.InitializeAnimation(m.Ecx, m, host); break;
				case 0x0063CFC4: JungleNokogiriObject.ApplySpawnSetup(m.Ecx, host); break;
				case 0x0063CFCC: JungleNokogiriObject.Destroy(m.Ecx, m, host); break;
				case 0x0063D034: Assert.Equal(m.Eax, JungleNokogiriObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0063D0E0: JungleNokogiriObject.SelectOverlay(m.Arg(0), m, host); break;
				case 0x0063D120: JungleNokogiriObject.DebugText(host); break;
				case 0x0063D134: Assert.Equal(m.Eax, JungleNokogiriObject.Create(m.Arg(0), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleNokogiriPair_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063D1B0_nokogiri_pair.json", 57, m =>
		{
			var host = new JungleNokogiriHost(m);
			switch (m.Entry)
			{
				case 0x0063D1B0: JungleNokogiriPairObject.PropagateCursor(m.Ecx, m); break;
				case 0x0063D1E0: JungleNokogiriPairObject.CountStep(m.Ecx, m, host); break;
				case 0x0063D248: JungleNokogiriPairObject.ResetCounter(m.Ecx, m); break;
				case 0x0063D254: JungleNokogiriBase.Draw(m.Ecx, m, host); break;
				case 0x0063D2B8: JungleNokogiriPairObject.ApplyHit(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063D30C: JungleNokogiriPairObject.InitializeAnimation(m.Ecx, m, host); break;
				case 0x0063D3B0: JungleNokogiriPairObject.ApplySpawnSetup(m.Ecx, m, host); break;
				case 0x0063D3C8: JungleNokogiriPairObject.StepColliders(m.Ecx, m, host); break;
				case 0x0063D400: JungleNokogiriPairObject.Destroy(m.Ecx, m, host); break;
				case 0x0063D468: Assert.Equal(m.Eax, JungleNokogiriPairObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x0063D664: JungleNokogiriPairObject.DebugText(host); break;
				case 0x0063D688: Assert.Equal(m.Eax, JungleNokogiriPairObject.Create(m.Arg(0), m, host)); break;
				case 0x0063DCD0: JungleNokogiriPairObject.StrikePlayers(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleNokogiriBlade_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063D704_nokogiri_blade.json", 61, m =>
		{
			var host = new JungleNokogiriHost(m);
			switch (m.Entry)
			{
				case 0x0063D704: JungleNokogiriBladeObject.InitializeAnimation(m.Ecx, m, host); break;
				case 0x0063D7A8: JungleNokogiriBladeObject.StepUnbounded(m.Ecx, m); break;
				case 0x0063D7F0: JungleNokogiriBladeObject.Step(m.Ecx, m); break;
				case 0x0063D8DC: JungleNokogiriBladeObject.Destroy(m.Ecx, m, host); break;
				case 0x0063D92C: Assert.Equal(m.Eax, JungleNokogiriBladeObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void JungleNokogiriBase_MatchesUnicornGolden() =>
		LowRangeVector.Replay("0063D9A8_nokogiri_base.json", 127, m =>
		{
			var host = new JungleNokogiriHost(m);
			switch (m.Entry)
			{
				case 0x0063D9A8: Assert.Equal(m.Eax, unchecked((uint)JungleNokogiriBase.GetSoundId(m.IntArg(0), m, host))); break;
				case 0x0063DA1C:
					Assert.Equal(m.Vector.GetProperty("st0").GetUInt32(),
						BitConverter.SingleToUInt32Bits(JungleNokogiriBase.ScaleByDifficulty(BitConverter.UInt32BitsToSingle(m.Arg(0)), m)));
					break;
				case 0x0063DA54: JungleNokogiriBase.StepAnimation(m.Ecx, m, host); break;
				case 0x0063DAB4: JungleNokogiriBase.StepCursor(m.Ecx, m, host); break;
				case 0x0063DB0C: JungleNokogiriBase.StepCursorBounded(m.Ecx, m, host); break;
				case 0x0063DC68: JungleNokogiriBase.ClearHitCounters(m.Ecx, m); break;
				case 0x0063DC7C: JungleNokogiriBase.ArmHitCounter(m.Ecx, m.Arg(0), m); break;
				case 0x0063DC9C: Assert.Equal(m.Eax, unchecked((uint)JungleNokogiriBase.TryConsumeHit(m.Ecx, m.Arg(0), m))); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
