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
	private sealed class LiwaRockHost(LowRangeVector machine) : RecordingObjectHost(machine), ILiwaRockHost
	{
		private static readonly uint[] TransformedVector = [0x3F800000, 0xBF000000, 0x40400000];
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

		uint INativeObjectHost.Allocate(int size)
		{
			Machine.Call(0x005CABA4).Arg(size).Add();
			return Next("allocations");
		}

		public void DestroyRockBase(uint instance) => Machine.Call(0x00632B0C).Ecx(instance).Add();
		public void DestroyRockBaseVariant(uint instance) => Machine.Call(0x00632C74).Ecx(instance).Add();
		public void ConstructFieldObject(uint instance, uint parent) => Machine.Call(0x007B4B48).Ecx(instance).Arg(parent).Add();
		public void ConstructNextRock(uint instance, uint spawn) => Machine.Call(0x00634208).Ecx(instance).Arg(spawn).Add();
		public void UnregisterEntity(uint instance) => Machine.Call(0x007B4E84).Arg(instance).Add();
		public void ReleaseColliders(uint instance) => Machine.Call(0x007B9C8C).Ecx(instance).Add();
		public void InitializeColliders(uint instance, uint table, int count) => Machine.Call(0x007B9A88).Ecx(instance).Arg(table).Arg(count).Add();
		public void UpdateColliders(uint instance) => Machine.Call(0x007B999C).Arg(instance).Add();
		public void RegisterEntity(uint instance) => Machine.Call(0x007B4F54).Ecx(instance).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return Next("check");
				case 0x0061CDB0:
				case 0x00633480:
				case 0x006336F8:
				case 0x0063371C:
					Machine.Call(function).Ecx(instance).Add();
					return 0;
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public int IsPaused()
		{
			Machine.Call(0x004F7C84).Add();
			return (int)Next("paused");
		}

		public uint GetArchiveModel(uint archive, int index)
		{
			Machine.Call(0x005B8610).Ecx(archive).Arg(index).Add();
			return Next("models");
		}

		public uint GetArchiveTextures(uint archive, int index)
		{
			Machine.Call(0x005B8624).Ecx(archive).Arg(index).Add();
			return Next("textures");
		}

		public void DeleteArchive(uint archive, int flags) => Machine.Call(0x004066A8).Ecx(archive).Arg(flags).Add();
		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void TranslateMatrix(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateMatrixY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();
		public void LoadMatrix(uint matrix) => Machine.Call(0x0082D990).Ecx(matrix).Add();

		public void TransformVector(uint matrix, ReadOnlySpan<uint> source, Span<uint> destination)
		{
			Machine.Call(0x0082EAB8).Ecx(matrix).Arg(LowRangeCall.Stack).Data(source).Add();
			TransformedVector.CopyTo(destination);
		}

		public void AddVector(Span<uint> vector, ReadOnlySpan<uint> other) =>
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Arg("edx=" + LowRangeCall.Stack).Data<uint>(vector).Data(other).Add();

		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();
		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();

		public void ConstructEffect(uint effect, uint parent, ReadOnlySpan<uint> parameters) =>
			Machine.Call(0x006441F4).Ecx(effect).Arg(parent).Arg(LowRangeCall.Stack).Data(parameters).Add();

		public void SpawnEffect(uint position, int effect) => Machine.Call(0x0050B510).Arg(position).Arg(effect).Data(position, 12).Add();

		public void PlaySound(int sound, uint position, uint offset, uint flags) =>
			Machine.Call(0x00814298).Arg(sound).Arg(position).Arg(offset).Arg(flags).Data(position, 12).Add();

		public void FlagEntityRecord(uint instance) => Machine.Call(0x008113BC).Arg(instance).Add();

		public uint GetSwitchFlag(uint flag)
		{
			Machine.Call(0x00816EEC).Arg(flag).Add();
			return Next("switch");
		}
	}

	[Fact]
	public void LiwaRockDestructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("00632F80_liwa_rock_destructors.json", 43, m =>
		{
			var host = new LiwaRockHost(m);
			switch (m.Entry)
			{
				case 0x00632F80: LiwaRockObject.DeletingDestroyB2BD30(m.Ecx, m.Arg(0), m, host); break;
				case 0x00632FA4: LiwaRockObject.DestroyB2BD30(m.Ecx, m, host); break;
				case 0x0063300C: LiwaRockObject.DeletingDestroyB2BDD8(m.Ecx, m.Arg(0), m, host); break;
				case 0x00633030: LiwaRockObject.DestroyB2BDD8(m.Ecx, m, host); break;
				case 0x00633098: LiwaRockObject.DeletingDestroyB2BE80(m.Ecx, m.Arg(0), m, host); break;
				case 0x006330BC: LiwaRockObject.DestroyB2BE80(m.Ecx, m, host); break;
				case 0x00633124: LiwaRockObject.DeletingDestroyB2BF28(m.Ecx, m.Arg(0), m, host); break;
				case 0x00633148: LiwaRockObject.DestroyB2BF28(m.Ecx, m, host); break;
				case 0x006331B0: LiwaRockObject.DeletingDestroyB2BF60(m.Ecx, m.Arg(0), m, host); break;
				case 0x006331D4: LiwaRockObject.DestroyB2BF60(m.Ecx, m, host); break;
				case 0x0063323C: LiwaRockObject.DestroyIntermediate(m.Ecx, m, host); break;
				case 0x0063328C: LiwaRockObject.DeletingDestroyB2BFC0(m.Ecx, m.Arg(0), m, host); break;
				case 0x006332B0: LiwaRockObject.DestroyB2BFC0(m.Ecx, m, host); break;
				case 0x00633318: LiwaRockObject.DeletingDestroyB2C020(m.Ecx, m.Arg(0), m, host); break;
				case 0x0063333C: LiwaRockObject.DestroyB2C020(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LiwaRockDraw_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006333A4_liwa_rock_draw.json", 12, m =>
		{
			var host = new LiwaRockHost(m);
			switch (m.Entry)
			{
				case 0x006333A4: LiwaRockObject.DrawWithHooks(m.Ecx, m, host); break;
				case 0x00633438: LiwaRockObject.Draw(m.Ecx, m, host); break;
				case 0x006333FC: LiwaRockObject.ReleaseArchives(m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LiwaRockBreak_MatchesUnicornGolden() =>
		LowRangeVector.Replay("00633480_liwa_rock_break.json", 22, m =>
		{
			var host = new LiwaRockHost(m);
			switch (m.Entry)
			{
				case 0x00633480: LiwaRockObject.SpawnBreakEffects(m.Ecx, m, host); break;
				case 0x006336F8: LiwaRockObject.BreakEffects(m.Ecx, m, host); break;
				case 0x0063371C: LiwaRockObject.PlayBreakSound(m.Ecx, host); break;
				case 0x00633734: LiwaRockObject.Step(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});

	[Fact]
	public void LiwaRockConstructors_MatchUnicornGolden() =>
		LowRangeVector.Replay("006337B8_liwa_rock_constructors.json", 38, m =>
		{
			var host = new LiwaRockHost(m);
			switch (m.Entry)
			{
				case 0x006338E8: Assert.Equal(m.Eax, LiwaRockObject.ConstructBase(m.Ecx, m, host)); break;
				case 0x00633B80: Assert.Equal(m.Eax, LiwaRockObject.ConstructBaseVariant(m.Ecx, m, host)); break;
				case 0x00633830: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BCC0(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00633998: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BD68(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00633AC8: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BE10(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00633C18: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BEB8(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00633D48: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BCF8(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00633E78: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BDA0(m.Ecx, m.Arg(0), m, host)); break;
				case 0x00633FA8: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BE48(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006340D8: Assert.Equal(m.Eax, LiwaRockObject.ConstructB2BEF0(m.Ecx, m.Arg(0), m, host)); break;
				case 0x006337B8: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BCC0(m.Arg(0), m, host)); break;
				case 0x00633920: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BD68(m.Arg(0), m, host)); break;
				case 0x00633A50: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BE10(m.Arg(0), m, host)); break;
				case 0x00633BA0: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BEB8(m.Arg(0), m, host)); break;
				case 0x00633CD0: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BCF8(m.Arg(0), m, host)); break;
				case 0x00633E00: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BDA0(m.Arg(0), m, host)); break;
				case 0x00633F30: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BE48(m.Arg(0), m, host)); break;
				case 0x00634060: Assert.Equal(m.Eax, LiwaRockObject.CreateB2BEF0(m.Arg(0), m, host)); break;
				case 0x00634190: Assert.Equal(m.Eax, LiwaRockObject.CreateNextRock(m.Arg(0), host)); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
