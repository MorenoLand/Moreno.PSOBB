using System;
using PsoBB.Game;
using Xunit;

namespace PsoBB.Tests;

public sealed partial class HighRangeGoldenTests
{
	private sealed class PlaneBoxObjectHost : RecordingObjectHost, IPlaneBoxObjectHost
	{
		private readonly ReplayedValues _values;

		public PlaneBoxObjectHost(LowRangeVector machine) : base(machine) => _values = new ReplayedValues(machine);

		public void ConstructEntityBase(uint instance, uint parent) => Machine.Call(0x007BA278).Ecx(instance).Arg(parent).Add();

		public uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments)
		{
			switch (function)
			{
				case 0x007BA33C:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Add();
					return 0;
				case 0x007BA468:
					Machine.Call(function).Ecx(instance).Arg(arguments[0]).Arg(arguments[1]).Add();
					return _values.Next("visible");
				default:
					throw new InvalidOperationException($"Unexpected virtual call 0x{function:X8}.");
			}
		}

		public uint IsModeActive()
		{
			Machine.Call(0x00520D9C).Add();
			return _values.Next("active");
		}

		public void PushMatrix() => Machine.Call(0x0082D7B0).Add();
		public void PopMatrix() => Machine.Call(0x0082DA80).Add();
		public void SetIdentity(uint matrix) => Machine.Call(0x00830CD8).Ecx(matrix).Add();
		public void Translate(uint vector) => Machine.Call(0x0082D838).Ecx(vector).Data(vector, 12).Add();
		public void RotateY(uint matrix, uint angle) => Machine.Call(0x0082D8BC).Ecx(matrix).Edx(angle).Add();

		public void TransformVertices(uint source, uint destination, uint count)
		{
			Machine.Call(0x0082F940).Ecx(0u).Edx(source).Arg(destination).Arg(count).Add();
			byte[] vertices = Convert.FromHexString(Machine.Vector.GetProperty("vertices").GetString()!);
			for (int index = 0; index < vertices.Length; index++)
				Machine.WriteByte(destination + (uint)index, vertices[index]);
		}

		public void BuildTriangleNormal(ReadOnlySpan<uint> triangle, uint normal) =>
			Machine.Call(0x007A9618).Arg(LowRangeCall.Stack).Arg(normal).Data(triangle).Add();

		public void AddVector(Span<float> vector, uint addend)
		{
			for (int index = 0; index < 3; index++)
				vector[index] = (float)((double)vector[index] + BitConverter.UInt32BitsToSingle(Machine.ReadUInt32(addend + (uint)index * 4)));
			Machine.Call(0x0082EBAC).Ecx(LowRangeCall.Stack).Edx(addend).Data((ReadOnlySpan<float>)vector).Data(addend, 12).Add();
		}

		public float SquareRoot(float value)
		{
			Machine.Call(0x0082DC9C).Arg(value).Add();
			return BitConverter.UInt32BitsToSingle(_values.Next("roots"));
		}

		public void RegisterBox(uint table, uint record) => Machine.Call(0x007A7B80).Ecx(table).Arg(record).Add();
		public void BindTextures(uint textures) => Machine.Call(0x00829CC8).Ecx(textures).Add();

		public uint GetModel(uint index)
		{
			Machine.Call(0x00645AE8).Arg(index).Add();
			return 0xA1B2C3D4;
		}

		public void DrawModel(uint model) => Machine.Call(0x00831758).Ecx(model).Add();
	}

	[Fact]
	public void PlaneBoxObject_MatchesUnicornGolden() =>
		LowRangeVector.Replay("006468F0_plane_box_object.json", 21, m =>
		{
			var host = new PlaneBoxObjectHost(m);
			switch (m.Entry)
			{
				case 0x006468F0: Assert.Equal(m.Eax, PlaneBoxObject.Construct(m.Ecx, m.Arg(0), m.Arg(1), m, host)); break;
				case 0x00646D10: PlaneBoxObject.Draw(m.Ecx, m, host); break;
				case 0x00646D28: PlaneBoxObject.DrawModel(m.Ecx, m, host); break;
				case 0x00646D7C: PlaneBoxObject.Rebuild(m.Ecx, m, host); break;
				default: throw new InvalidOperationException($"entry {m.Entry:X8}");
			}
		});
}
