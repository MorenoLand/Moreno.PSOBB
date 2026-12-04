using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using PsoBB.Core;
using Xunit;

namespace PsoBB.Tests;

/// <summary>
/// One low-range golden vector (src2/oracle/vectors_low.py): the memory regions the machine started from, the
/// recorded stub calls and the regions it left behind.
/// </summary>
internal sealed class LowRangeVector : INativeMemory
{
	private readonly List<(uint Base, byte[] Bytes)> _regions = [];

	public LowRangeVector(JsonElement vector)
	{
		Vector = vector;
		foreach (JsonElement region in vector.GetProperty("regions").EnumerateArray())
			_regions.Add((region[0].GetUInt32(), Convert.FromHexString(region[1].GetString()!)));
	}

	public JsonElement Vector { get; }

	public uint Entry => Vector.GetProperty("entry").GetUInt32();

	public uint Ecx => Vector.GetProperty("ecx").GetUInt32();

	public uint Edx => Vector.GetProperty("edx").GetUInt32();

	public uint Eax => Vector.GetProperty("eax").GetUInt32();

	public List<string> Calls { get; } = [];

	public uint Arg(int index) => Vector.GetProperty("stack")[index].GetUInt32();

	public int IntArg(int index) => unchecked((int)Arg(index));

	/// <summary>Starts a call line the way the generator's Stub.line formats it.</summary>
	public LowRangeCall Call(uint ident) => new(this, ident);

	/// <summary>Reads <paramref name="length"/> bytes of the vector's memory.</summary>
	public byte[] Bytes(uint address, int length) => At(address, length).ToArray();

	/// <summary>Checks the recorded calls and every region against what the machine left.</summary>
	public void AssertMachine()
	{
		Assert.Equal(Vector.GetProperty("calls").EnumerateArray().Select(c => c.GetString()!), Calls);
		foreach (JsonElement region in Vector.GetProperty("after").EnumerateArray())
		{
			uint address = region[0].GetUInt32();
			string expected = region[1].GetString()!;
			Assert.Equal(expected, Convert.ToHexString(At(address, expected.Length / 2)).ToLowerInvariant());
		}
	}

	public static IEnumerable<LowRangeVector> Load(string name) => GoldenVectors.Load(name).Select(v => new LowRangeVector(v));

	/// <summary>Replays every vector of a fixture through <paramref name="replay"/> and checks the machine after each.</summary>
	public static void Replay(string name, int count, Action<LowRangeVector> replay)
	{
		LowRangeVector[] vectors = Load(name).ToArray();
		Assert.Equal(count, vectors.Length);
		for (int index = 0; index < vectors.Length; index++)
		{
			LowRangeVector machine = vectors[index];
			try
			{
				replay(machine);
				machine.AssertMachine();
			}
			catch (Exception exception)
			{
				throw new Xunit.Sdk.XunitException($"{name} vector {index} (entry 0x{machine.Entry:X8}): {exception.Message}");
			}
		}
	}

	private Span<byte> At(uint address, int length)
	{
		foreach ((uint start, byte[] bytes) in _regions)
			if (address >= start && address - start + (uint)length <= (uint)bytes.Length)
				return bytes.AsSpan((int)(address - start), length);
		throw new InvalidOperationException($"Unmapped 0x{address:X8}.");
	}

	public byte ReadByte(uint address) => At(address, 1)[0];
	public void WriteByte(uint address, byte value) => At(address, 1)[0] = value;
	public ushort ReadUInt16(uint address) => BinaryPrimitives.ReadUInt16LittleEndian(At(address, 2));
	public void WriteUInt16(uint address, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(At(address, 2), value);
	public uint ReadUInt32(uint address) => BinaryPrimitives.ReadUInt32LittleEndian(At(address, 4));
	public void WriteUInt32(uint address, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(At(address, 4), value);
}

/// <summary>Builds one call line: ident, then ecx/edx, stack words and dereferenced bytes.</summary>
internal sealed class LowRangeCall(LowRangeVector owner, uint ident)
{
	/// <summary>Stands for a pointer to a record the original built on its own stack.</summary>
	public const string Stack = "stack";

	/// <summary>Stands for a pointer <paramref name="offset"/> bytes into the first local record a relative stub logged.</summary>
	public static string StackAt(int offset) => offset == 0 ? Stack : offset > 0 ? $"stack+{offset:x}" : $"stack-{-offset:x}";

	private string _text = $"{ident:x8}";

	public LowRangeCall Ecx(uint value) { _text += $" ecx={value:x8}"; return this; }
	public LowRangeCall Ecx(string value) { _text += $" ecx={value}"; return this; }
	public LowRangeCall Edx(uint value) { _text += $" edx={value:x8}"; return this; }
	public LowRangeCall Arg(uint value) { _text += $" {value:x8}"; return this; }
	public LowRangeCall Arg(int value) => Arg(unchecked((uint)value));
	public LowRangeCall Arg(float value) => Arg(BitConverter.SingleToUInt32Bits(value));
	public LowRangeCall Arg(string value) { _text += $" {value}"; return this; }
	public LowRangeCall Data(ReadOnlySpan<byte> bytes) { _text += " +" + Convert.ToHexString(bytes).ToLowerInvariant(); return this; }
	public LowRangeCall Data<T>(ReadOnlySpan<T> values) where T : unmanaged => Data(MemoryMarshal.AsBytes(values));
	public LowRangeCall Data(uint address, int length) => Data(owner.Bytes(address, length));
	public void Add() => owner.Calls.Add(_text);
}

/// <summary>Records every native call the ports make, in the generator's line format.</summary>
internal class RecordingObjectHost(LowRangeVector machine) : INativeObjectHost
{
	protected LowRangeVector Machine { get; } = machine;
	public uint Allocated { get; set; }
	public void DestroyBase(uint instance) => Machine.Call(0x008171E8).Ecx(instance).Add();
	public void Free(uint instance) => Machine.Call(0x005C2F74).Arg(instance).Add();
	public uint Allocate(int size) { Machine.Call(0x005CABA4).Arg(size).Add(); return Allocated; }
	public void ConstructBase(uint instance, uint parent) => Machine.Call(0x008193CC).Ecx(instance).Arg(parent).Add();
}
