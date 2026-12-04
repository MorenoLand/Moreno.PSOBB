using System;
using System.Linq;
using System.Text.Json;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class LobbyBillboardScriptTestHost(LowRangeVector machine) : ILobbyBillboardScriptHost
	{
		private int _compare;
		private int _scan;
		private int _new;

		private uint[] Values(string name) =>
			machine.Vector.GetProperty(name).EnumerateArray().Select(e => unchecked((uint)e.GetInt64())).ToArray();

		private uint[] NextScan()
		{
			JsonElement entries = machine.Vector.GetProperty("scan");
			JsonElement item = entries[Math.Min(_scan++, entries.GetArrayLength() - 1)];
			return item.EnumerateArray().Select(e => unchecked((uint)e.GetInt64())).ToArray();
		}

		public uint New(int size)
		{
			machine.Call(0x008581C5).Arg(size).Add();
			uint[] values = Values("new");
			return values[Math.Min(_new++, values.Length - 1)];
		}

		public void FillMemory(uint destination, int value, uint size) => machine.Call(0x0086B688).Arg(destination).Arg(value).Arg(size).Add();

		public int CompareCount(ReadOnlySpan<byte> line, uint literal, int count)
		{
			machine.Call(0x008598C0).Arg(LowRangeCall.Stack).Arg(literal).Arg(count).Data(line[..6]).Add();
			uint[] values = Values("compare");
			return unchecked((int)values[Math.Min(_compare++, values.Length - 1)]);
		}

		public void ScanTransform(ReadOnlySpan<byte> text, Span<float> values)
		{
			machine.Call(0x00859B7A).Arg(LowRangeCall.Stack).Arg(0x0093A3E8u).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(text).Add();
			uint[] scanned = NextScan();
			for (int index = 0; index < values.Length; index++)
				values[index] = BitConverter.UInt32BitsToSingle(scanned[index]);
		}

		public void ScanFrame(ReadOnlySpan<byte> text, ref int count, uint destination)
		{
			machine.Call(0x00859B7A).Arg(LowRangeCall.Stack).Arg(0x0093A400u).Arg(LowRangeCall.Stack).Arg(destination).Data(text).Add();
			uint[] scanned = NextScan();
			count = unchecked((int)scanned[0]);
			machine.WriteUInt32(destination, scanned[1]);
		}

		public void PushMatrix() => machine.Call(0x0082D7B0).Add();
		public void LoadIdentity() => machine.Call(0x00830CD8).Ecx(0u).Add();
		public void TranslateMatrix(ReadOnlySpan<float> vector) => machine.Call(0x008316B4).Ecx(0u).Data(vector).Add();
		public void RotateMatrixY(int angle) => machine.Call(0x0082D8BC).Ecx(0u).Edx(unchecked((uint)angle)).Add();
		public void RotateMatrixX(int angle) => machine.Call(0x0082E9E4).Ecx(0u).Edx(unchecked((uint)angle)).Add();
		public void TransformVertexInPlace(uint vertex) => machine.Call(0x00835C3C).Arg(vertex).Arg(vertex).Data(vertex, 12).Add();
		public void PopMatrix() => machine.Call(0x0082DA80).Add();
	}

	[Fact]
	public void LobbyBillboardScriptValues_MatchUnicornGolden() =>
		LowRangeVector.Replay("00671384_lobby_billboard_values.json", 49, m =>
			LobbyBillboardScript.ParseScript(m.Ecx, m, new LobbyBillboardScriptTestHost(m), m.Arg(0), m.Arg(1)));

	[Fact]
	public void LobbyBillboardScriptText_MatchUnicornGolden() =>
		LowRangeVector.Replay("00671384_lobby_billboard_text.json", 19, m =>
			LobbyBillboardScript.ParseScript(m.Ecx, m, new LobbyBillboardScriptTestHost(m), m.Arg(0), m.Arg(1)));
}
