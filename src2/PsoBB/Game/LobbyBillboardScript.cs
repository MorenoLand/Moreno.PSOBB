using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the lobby billboard script parser (<see cref="LobbyBillboardScript"/>), the text of <c>data\lobby_billboard.prc</c>.
/// </summary>
public interface ILobbyBillboardScriptHost
{
	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); the result is not checked.</summary>
	uint New(int size);

	/// <summary>0x0086B688: fills <paramref name="size"/> bytes at <paramref name="destination"/> with <paramref name="value"/> (cdecl, three arguments).</summary>
	void FillMemory(uint destination, int value, uint size);

	/// <summary>0x008598C0: compares the first <paramref name="count"/> bytes of <paramref name="line"/> with the string at <paramref name="literal"/> (cdecl); zero means equal.</summary>
	int CompareCount(ReadOnlySpan<byte> line, uint literal, int count);

	/// <summary>0x00859B7A with the format <c>%f\t%f\t%f\t%f\t%f\t%f\t%f</c> (0x0093A3E8): reads seven floats from <paramref name="text"/> into <paramref name="values"/>, which the caller cleared.</summary>
	void ScanTransform(ReadOnlySpan<byte> text, Span<float> values);

	/// <summary>0x00859B7A with the format <c>%d\t%d</c> (0x0093A400): reads the frame count into <paramref name="count"/> and the frame value into the dword at <paramref name="destination"/>.</summary>
	void ScanFrame(ReadOnlySpan<byte> text, ref int count, uint destination);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x00830CD8: loads the identity into the matrix stack head (cdecl, <c>ecx</c> 0).</summary>
	void LoadIdentity();

	/// <summary>0x008316B4: translates the matrix stack head (<c>ecx</c> 0) by the three floats at <paramref name="vector"/> (<c>edx</c>).</summary>
	void TranslateMatrix(ReadOnlySpan<float> vector);

	/// <summary>0x0082D8BC: rotates the matrix stack head (<c>ecx</c> 0) around the vertical axis by <paramref name="angle"/> (<c>edx</c>).</summary>
	void RotateMatrixY(int angle);

	/// <summary>0x0082E9E4: rotates the matrix stack head (<c>ecx</c> 0) around the horizontal axis by <paramref name="angle"/> (<c>edx</c>).</summary>
	void RotateMatrixX(int angle);

	/// <summary>0x00835C3C: transforms the position record at <paramref name="vertex"/> by the matrix stack head, writing the result back to the same record (cdecl, source and destination).</summary>
	void TransformVertexInPlace(uint vertex);

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();
}

/// <summary>
/// The lobby billboard object (vtable <c>0x00B35DF8</c>) and its script parser: a record count at +0x1C and the record array at +0x20, each
/// record 0x6C bytes holding four 24-byte vertices, two flag bytes at +0x60/+0x61, the frame count at +0x62, the frame total at +0x64 and the frame pointer at +0x68.
/// </summary>
public static class LobbyBillboardScript
{
	/// <summary>The vtable of the billboard object.</summary>
	public const uint Vtable = 0x00B35DF8;

	/// <summary>The offset of the record count.</summary>
	public const uint CountOffset = 0x1C;

	/// <summary>The offset of the pointer to the record array.</summary>
	public const uint RecordsOffset = 0x20;

	/// <summary>The size of a record.</summary>
	public const uint RecordSize = 0x6C;

	/// <summary>The global the parser reads the area id from; the script only loads for areas 1 to 9.</summary>
	public const uint AreaIdGlobal = 0x00AAFC98;

	/// <summary>The line prefix that opens a section (<c>start</c> and a tab).</summary>
	public const uint StartLiteral = 0x0093A3D4;

	/// <summary>The line prefix of a frame line (<c>anime</c> and a tab).</summary>
	public const uint AnimeLiteral = 0x0093A3DC;

	/// <summary>The line that closes a section (<c>end</c>).</summary>
	public const uint EndLiteral = 0x0093A3E4;

	/// <summary>The table of ten texture rectangles of four floats (0x10 bytes each) that the closing line picks a row of.</summary>
	public const uint RectangleTable = 0x0093A300;

	/// <summary>The float half factor (0.5) applied to the width and height.</summary>
	public const uint HalfGlobal = 0x0093A3AC;

	/// <summary>The float 65536.0 that scales the section angles.</summary>
	public const uint TurnGlobal = 0x0093A3A4;

	/// <summary>The float 360.0 that divides the section angles.</summary>
	public const uint DegreesGlobal = 0x0093A3A0;

	private const int LineSize = 0x80;

	/// <summary>
	/// Parses <paramref name="length"/> bytes of script text at <paramref name="text"/> into the record array of <paramref name="instance"/>
	/// (<c>ret 8</c>, object in <c>ecx</c>). The original reads the frame pointer of the record after the last one, and reads address zero when a section has no frame line.
	/// </summary>
	[Original(0x00671384)]
	public static void ParseScript(uint instance, INativeMemory memory, ILobbyBillboardScriptHost host, uint text, uint length)
	{
		int area = unchecked((int)memory.ReadUInt32(AreaIdGlobal));
		if (area <= 0 || area > 9)
			return;

		Span<byte> line = stackalloc byte[LineSize];
		int count = 0;
		if (length != 0)
		{
			uint pointer = text;
			uint consumed = 0;
			do
			{
				ReadLine(memory, ref pointer, ref consumed, length, line);
				if (host.CompareCount(line, StartLiteral, 6) == 0)
					count++;
			}
			while (consumed < length);
		}

		memory.WriteUInt32(instance + CountOffset, unchecked((uint)count));
		if (count == 0)
			return;

		uint records = host.New(unchecked(count * (int)RecordSize));
		memory.WriteUInt32(instance + RecordsOffset, records);
		host.FillMemory(records, 0, unchecked((uint)(count * (int)RecordSize)));

		{
			uint pointer = text;
			uint consumed = 0;
			uint record = records;
			int state = 0;
			while (consumed < length)
			{
				ReadLine(memory, ref pointer, ref consumed, length, line);
				if (state == 0)
				{
					if (host.CompareCount(line, StartLiteral, 6) == 0)
						state = 1;
				}
				else
				{
					if (host.CompareCount(line, AnimeLiteral, 6) == 0)
						memory.WriteUInt16(record + 0x62, unchecked((ushort)(memory.ReadUInt16(record + 0x62) + 1)));
					if (host.CompareCount(line, EndLiteral, 3) == 0)
					{
						state = 0;
						record += RecordSize;
					}
				}
			}
		}

		uint current = memory.ReadUInt32(instance + RecordsOffset);
		for (int index = 0; index < unchecked((int)memory.ReadUInt32(instance + CountOffset)); index++, current += RecordSize)
		{
			int frames = unchecked((short)memory.ReadUInt16(current + 0x62));
			if (frames == 0)
				continue;
			uint block = host.New(frames * 4);
			memory.WriteUInt32(current + 0x68, block);
			host.FillMemory(block, 0, unchecked((uint)(frames * 4)));
		}

		{
			uint record = memory.ReadUInt32(instance + RecordsOffset);
			uint frame = memory.ReadUInt32(record + 0x68);
			uint pointer = text;
			uint consumed = 0;
			int state = 0;
			int delta = 0;
			Span<float> values = stackalloc float[7];
			while (consumed < length)
			{
				ReadLine(memory, ref pointer, ref consumed, length, line);
				if (state == 0)
				{
					if (host.CompareCount(line, StartLiteral, 6) != 0)
						continue;
					values.Clear();
					host.ScanTransform(line[6..], values);
					BuildSection(memory, host, record, values);
					state = 1;
				}
				else
				{
					if (host.CompareCount(line, AnimeLiteral, 6) == 0)
					{
						host.ScanFrame(line[6..], ref delta, frame);
						int total = unchecked(delta + (int)memory.ReadUInt32(record + 0x64));
						memory.WriteUInt32(record + 0x64, unchecked((uint)total));
						memory.WriteUInt16(frame + 2, unchecked((ushort)total));
						frame += 4;
					}
					if (host.CompareCount(line, EndLiteral, 3) == 0)
					{
						CloseSection(memory, record);
						record += RecordSize;
						frame = memory.ReadUInt32(record + 0x68);
						state = 0;
					}
				}
			}
		}
	}

	/// <summary>Reads one line (up to a newline, 128 bytes or the end of the text) into the zeroed <paramref name="line"/>.</summary>
	private static void ReadLine(INativeMemory memory, ref uint pointer, ref uint consumed, uint length, Span<byte> line)
	{
		line.Clear();
		int index = 0;
		do
		{
			byte value = memory.ReadByte(pointer);
			pointer++;
			line[index] = value;
			consumed++;
			index++;
			if (value == 10 || index >= LineSize)
				break;
		}
		while (consumed < length);
	}

	/// <summary>Builds the four vertices of a section from its scanned floats and transforms them by the position and the two angles.</summary>
	private static void BuildSection(INativeMemory memory, ILobbyBillboardScriptHost host, uint record, ReadOnlySpan<float> values)
	{
		double half = ReadFloat(memory, HalfGlobal);
		double width = (double)values[3] * half;
		double height = half * (double)values[4];
		WriteFloat(memory, record + 0x04, width);
		WriteFloat(memory, record + 0x1C, -width);
		WriteFloat(memory, record + 0x30, height);
		WriteFloat(memory, record + 0x34, width);
		WriteFloat(memory, record + 0x48, height);
		WriteFloat(memory, record + 0x4C, -width);
		memory.WriteUInt32(record + 0x14, 0xFFFFFFFF);
		memory.WriteUInt32(record + 0x2C, 0xFFFFFFFF);
		memory.WriteUInt32(record + 0x08, 0);
		memory.WriteUInt32(record + 0x44, 0xFFFFFFFF);
		memory.WriteUInt32(record + 0x5C, 0xFFFFFFFF);
		WriteFloat(memory, record, -height);
		WriteFloat(memory, record + 0x18, -height);
		memory.WriteUInt32(record + 0x20, 0);
		memory.WriteUInt32(record + 0x38, 0);
		memory.WriteUInt32(record + 0x50, 0);

		host.PushMatrix();
		host.LoadIdentity();
		host.TranslateMatrix(values[..3]);
		double turn = ReadFloat(memory, TurnGlobal);
		double degrees = ReadFloat(memory, DegreesGlobal);
		host.RotateMatrixY(Truncate((double)values[5] * turn / degrees));
		host.RotateMatrixX(Truncate((double)values[6] * turn / degrees));
		host.TransformVertexInPlace(record);
		host.TransformVertexInPlace(record + 0x18);
		host.TransformVertexInPlace(record + 0x30);
		host.TransformVertexInPlace(record + 0x48);
		host.PopMatrix();
	}

	/// <summary>Closes a section: derives the flag bytes from the first frame value and copies a texture rectangle into the vertices.</summary>
	private static void CloseSection(INativeMemory memory, uint record)
	{
		uint frames = memory.ReadUInt32(record + 0x68);
		memory.WriteByte(record + 0x61, unchecked((byte)memory.ReadUInt16(frames)));
		int value = unchecked((sbyte)memory.ReadByte(record + 0x61));
		int tens = value / 10;
		int rest = value - tens * 10;
		memory.WriteByte(record + 0x60, tens > 0 ? (byte)1 : (byte)0);
		if (rest < 0)
			rest = 0;
		if (rest > 8)
			rest = 8;
		uint row = RectangleTable + (uint)(rest * 16);
		uint left = memory.ReadUInt32(row);
		uint top = memory.ReadUInt32(row + 4);
		uint right = memory.ReadUInt32(row + 8);
		uint bottom = memory.ReadUInt32(row + 12);
		memory.WriteUInt32(record + 0x0C, left);
		memory.WriteUInt32(record + 0x10, top);
		memory.WriteUInt32(record + 0x24, left);
		memory.WriteUInt32(record + 0x28, bottom);
		memory.WriteUInt32(record + 0x3C, right);
		memory.WriteUInt32(record + 0x40, top);
		memory.WriteUInt32(record + 0x54, right);
		memory.WriteUInt32(record + 0x58, bottom);
	}

	private static double ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, double value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits((float)value));

	private static int Truncate(double value) => double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;
}
