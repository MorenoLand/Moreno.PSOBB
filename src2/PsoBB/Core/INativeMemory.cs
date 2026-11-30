namespace PsoBB.Core;

/// <summary>
/// Little-endian access to the original client's address space, for ports whose objects are linked by native pointers.
/// </summary>
public interface INativeMemory
{
	/// <summary>Reads the byte at <paramref name="address"/>.</summary>
	byte ReadByte(uint address);

	/// <summary>Writes the byte at <paramref name="address"/>.</summary>
	void WriteByte(uint address, byte value);

	/// <summary>Reads the 16-bit word at <paramref name="address"/>.</summary>
	ushort ReadUInt16(uint address);

	/// <summary>Writes the 16-bit word at <paramref name="address"/>.</summary>
	void WriteUInt16(uint address, ushort value);

	/// <summary>Reads the 32-bit dword at <paramref name="address"/>.</summary>
	uint ReadUInt32(uint address);

	/// <summary>Writes the 32-bit dword at <paramref name="address"/>.</summary>
	void WriteUInt32(uint address, uint value);
}
