using System;
using System.Linq;
using PsoBB.Player;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlayerGroundDecalHost(LowRangeVector machine) : RecordingObjectHost(machine), IPlayerGroundDecalHost
	{
		private uint Word(string name) => unchecked((uint)Machine.Vector.GetProperty(name).GetInt64());

		public int GetOperationMode()
		{
			Machine.Call(0x00807AC0).Add();
			return unchecked((int)Word("mode"));
		}

		public int GetClassId(uint player)
		{
			Machine.Call(0x0068C454).Ecx(player).Add();
			return unchecked((int)Word("cls"));
		}

		public uint QueryGround(uint position, int layerMask)
		{
			Machine.Call(0x00780630).Arg(position).Arg(layerMask).Data(position, 12).Add();
			return Word("hits");
		}

		public int Random()
		{
			Machine.Call(0x008587A5).Add();
			return unchecked((int)Word("random"));
		}

		public double Cosine(int angle)
		{
			Machine.Call(0x0082DDD8).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Word("cosine"));
		}

		public double Sine(int angle)
		{
			Machine.Call(0x0082DCBC).Ecx(unchecked((uint)angle)).Add();
			return BitConverter.UInt32BitsToSingle(Word("sine"));
		}

		public void DirectionToAngles(uint direction, out int first, out int second)
		{
			Machine.Call(0x007A8E2C).Arg(direction).Arg(LowRangeCall.Stack).Arg(LowRangeCall.Stack).Data(direction, 12).Add();
			uint[] angles = Machine.Vector.GetProperty("angles").EnumerateArray().Select(e => unchecked((uint)e.GetInt64())).ToArray();
			first = unchecked((int)angles[0]);
			second = unchecked((int)angles[1]);
		}

		public void PushMatrixCopy() => Machine.Call(0x0082D7B0).Add();
		public void LoadIdentity(uint matrix) => Machine.Call(0x00830CD8).Ecx(matrix).Add();
		public void RotateY(uint matrix, int angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(unchecked((uint)angle)).Add();
		public void RotateZ(uint matrix, int angle) => Machine.Call(0x00830C04).Ecx(matrix).Edx(unchecked((uint)angle)).Add();

		public void TransformDirections(uint matrix, Span<float> directions, int count)
		{
			string input = Convert.ToHexString(System.Runtime.InteropServices.MemoryMarshal.AsBytes(directions)).ToLowerInvariant();
			Machine.Calls.Add($"0083c128 ecx={matrix:x8} edx={LowRangeCall.Stack} {LowRangeCall.Stack} {count:x8} +{input}");
			byte[] output = Convert.FromHexString(Machine.Vector.GetProperty("transformed").GetString()!);
			for (int index = 0; index < directions.Length; index++)
				directions[index] = BitConverter.ToSingle(output, 4 * index);
		}

		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
	}

	[Fact]
	public void PlayerGroundDecal_MatchesUnicornGolden()
	{
		LowRangeVector.Replay("00696914_player_ground_decal.json", 68, m =>
		{
			switch (m.Entry)
			{
				case 0x00696914:
					Assert.Equal(m.Eax, PlayerGroundDecal.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, new PlayerGroundDecalHost(m)));
					break;
				default:
					throw new InvalidOperationException($"No port for 0x{m.Entry:X8}.");
			}
		});
	}
}
