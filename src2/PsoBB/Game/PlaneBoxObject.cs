using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the plane box object (<see cref="PlaneBoxObject"/>).</summary>
public interface IPlaneBoxObjectHost
{
	/// <summary>0x007BA278: the entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00520D9C: 1 when the game mode query equals 10 (cdecl).</summary>
	uint IsModeActive();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x00830CD8: loads the identity into the matrix at <paramref name="matrix"/> (<c>ecx</c>; zero stands for the stack head).</summary>
	void SetIdentity(uint matrix);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void Translate(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateY(uint matrix, uint angle);

	/// <summary>0x0082F940: transforms <paramref name="count"/> vectors at <paramref name="source"/> (<c>edx</c>) by the matrix stack head into <paramref name="destination"/> (<c>ecx</c> zero, two stack arguments, ret 8).</summary>
	void TransformVertices(uint source, uint destination, uint count);

	/// <summary>0x007A9618: builds the unit normal of the triangle (nine floats, passed as raw dwords) into the 12 bytes at <paramref name="normal"/> (cdecl, two arguments).</summary>
	void BuildTriangleNormal(ReadOnlySpan<uint> triangle, uint normal);

	/// <summary>0x0082EBAC: adds the vector at <paramref name="addend"/> (<c>edx</c>) to <paramref name="vector"/> (<c>ecx</c>), in place.</summary>
	void AddVector(Span<float> vector, uint addend);

	/// <summary>0x0082DC9C: the square root, returned in st0 (stdcall, one argument).</summary>
	float SquareRoot(float value);

	/// <summary>0x007A7B80: stores the record in the first free slot of the sector table (table in <c>ecx</c>, one argument, ret 4).</summary>
	void RegisterBox(uint table, uint record);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x00645AE8: the model at <paramref name="index"/> (cdecl).</summary>
	uint GetModel(uint index);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	void DrawModel(uint model);
}

/// <summary>
/// The box object at vtable <c>0x00B2F880</c>: a model with a box collider of eight triangle pairs (records of <c>0x24</c> bytes at +0xB8,
/// two per box side) built from a unit box vertex table, whose vertices it transforms into place (+0x1D8) and registers with the stage sector table.
/// </summary>
public static class PlaneBoxObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2F880;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C7110;

	/// <summary>The address of the ten-vertex box table (12 bytes per vertex) the plane records index.</summary>
	public const uint VertexTable = 0x00935980;

	/// <summary>The global holding the stage sector table.</summary>
	public const uint SectorTableGlobal = 0x00AAB3F0;

	/// <summary>The global holding the current texture list.</summary>
	public const uint TextureListGlobal = 0x00A8F430;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	/// <summary>The vtable slot of the visibility test the draw runs first (400.0 and 70.0 on the stack).</summary>
	public const uint VisibleSlot = 0x24;

	private const uint PlaneStride = 0x24;
	private const uint PlanesOffset = 0xB8;
	private const uint VerticesOffset = 0x1D8;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>
	/// The 0x006468F0 constructor (thiscall, parent and spawn record, ret 8): runs the entity base constructor, stores the vtable and type name,
	/// applies the spawn record through slot 5 and fills the collider header (+0x90 to +0xB4 and +0x250). When <see cref="IPlaneBoxObjectHost.IsModeActive"/>
	/// is nonzero it also builds the planes (<see cref="BuildPlanes"/>), registers the
	/// header at +0x90 with the sector table when there is one and sets +0x250 to 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006468F0)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IPlaneBoxObjectHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		memory.WriteUInt32(instance + 0x90, instance + 0xA8);
		memory.WriteUInt32(instance + 0xA0, 0x44FA0000);
		memory.WriteUInt32(instance + 0x94, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x98, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x9C, memory.ReadUInt32(instance + 0x40));
		memory.WriteUInt32(instance + 0xA4, 0xDE0);
		memory.WriteUInt32(instance + 0xB4, instance + PlanesOffset);
		memory.WriteUInt32(instance + 0xB0, 8);
		memory.WriteUInt32(instance + 0xAC, instance + VerticesOffset);
		memory.WriteUInt32(instance + 0xA8, 10);
		memory.WriteUInt32(instance + 0x250, 0);
		if (host.IsModeActive() == 0)
			return instance;
		BuildPlanes(instance, memory, host);
		uint table = memory.ReadUInt32(SectorTableGlobal);
		if (table != 0)
		{
			host.RegisterBox(table, instance + 0x90);
			memory.WriteUInt32(instance + 0x250, 1);
		}
		return instance;
	}

	/// <summary>The 0x00646D10 draw (vtable slot 2): runs <see cref="DrawModel"/> when <see cref="IPlaneBoxObjectHost.IsModeActive"/> is nonzero.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646D10)]
	public static void Draw(uint instance, INativeMemory memory, IPlaneBoxObjectHost host)
	{
		if (host.IsModeActive() == 0)
			return;
		DrawModel(instance, memory, host);
	}

	/// <summary>
	/// The 0x00646D28 model draw: when the visibility test (slot 9, given 400.0 and 70.0) is nonzero, binds the texture list, translates to the
	/// position (+0x38), rotates by the yaw (+0x60) and draws model 0xE.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646D28)]
	public static void DrawModel(uint instance, INativeMemory memory, IPlaneBoxObjectHost host)
	{
		uint function = memory.ReadUInt32(memory.ReadUInt32(instance) + VisibleSlot);
		if (host.CallVirtual(instance, function, [0x43C80000, 0x428C0000]) == 0)
			return;
		host.BindTextures(memory.ReadUInt32(TextureListGlobal));
		host.PushMatrix();
		host.Translate(instance + 0x38);
		host.RotateY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(host.GetModel(0xE));
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00646D7C rebuild (vtable slot 11): when <see cref="IPlaneBoxObjectHost.IsModeActive"/> is nonzero, rebuilds the planes (<see cref="BuildPlanes"/>); otherwise draws the model.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00646D7C)]
	public static void Rebuild(uint instance, INativeMemory memory, IPlaneBoxObjectHost host)
	{
		if (host.IsModeActive() == 0)
		{
			DrawModel(instance, memory, host);
			return;
		}
		BuildPlanes(instance, memory, host);
	}

	/// <summary>
	/// Copies the position (+0x38) to +0x94, then under a matrix translated to the position and rotated by the yaw (+0x60) fills the eight plane
	/// records: for k in 0..3 the first record of a pair indexes vertices (2k+1, 2k, 2k+3), the second (2k+3, 2k, 2k+2).
	/// Each record gets its unit normal (+8), the transformed vertex positions are written to +0x1D8, and each record's centre (+0x14, the mean of its
	/// three transformed vertices), its horizontal distance from the first vertex (+0x20) and the word 0xDE0 (+6) are stored.
	/// </summary>
	private static void BuildPlanes(uint instance, INativeMemory memory, IPlaneBoxObjectHost host)
	{
		memory.WriteUInt32(instance + 0x94, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x98, memory.ReadUInt32(instance + 0x3C));
		memory.WriteUInt32(instance + 0x9C, memory.ReadUInt32(instance + 0x40));
		host.PushMatrix();
		host.SetIdentity(0);
		host.Translate(instance + 0x38);
		host.RotateY(0, memory.ReadUInt32(instance + 0x60));
		for (uint pair = 0; pair < 4; pair++)
		{
			uint first = instance + PlanesOffset + pair * 2 * PlaneStride;
			uint vertex = pair * 2;
			WritePlane(first, (ushort)(vertex + 1), (ushort)vertex, (ushort)(vertex + 3), memory, host);
			WritePlane(first + PlaneStride, (ushort)(vertex + 3), (ushort)vertex, (ushort)(vertex + 2), memory, host);
		}
		host.TransformVertices(VertexTable, instance + VerticesOffset, 10);
		for (uint index = 0; index < 8; index++)
		{
			uint record = instance + PlanesOffset + index * PlaneStride;
			float[] sum = new float[3];
			for (uint corner = 0; corner < 3; corner++)
				host.AddVector(sum, instance + VerticesOffset + memory.ReadUInt16(record + corner * 2) * 12u);
			double centerX = (double)sum[0] / 3.0;
			double centerY = (double)sum[1] / 3.0;
			double centerZ = (double)sum[2] / 3.0;
			memory.WriteUInt32(record + 0x14, BitConverter.SingleToUInt32Bits((float)centerX));
			memory.WriteUInt32(record + 0x18, BitConverter.SingleToUInt32Bits((float)centerY));
			memory.WriteUInt32(record + 0x1C, BitConverter.SingleToUInt32Bits((float)centerZ));
			uint anchor = instance + VerticesOffset + memory.ReadUInt16(record) * 12u;
			double deltaX = ReadSingle(memory, anchor) - centerX;
			double deltaZ = ReadSingle(memory, anchor + 8) - centerZ;
			float distanceSquared = (float)(deltaX * deltaX + deltaZ * deltaZ);
			memory.WriteUInt32(record + 0x20, BitConverter.SingleToUInt32Bits(host.SquareRoot(distanceSquared)));
			memory.WriteUInt16(record + 6, 0xDE0);
		}
		host.PopMatrix();
	}

	/// <summary>Writes a record's three vertex indices and has the host build its normal from the three table vertices.</summary>
	private static void WritePlane(uint record, ushort first, ushort second, ushort third, INativeMemory memory, IPlaneBoxObjectHost host)
	{
		memory.WriteUInt16(record, first);
		memory.WriteUInt16(record + 2, second);
		memory.WriteUInt16(record + 4, third);
		uint[] triangle = new uint[9];
		ushort[] indices = [memory.ReadUInt16(record), memory.ReadUInt16(record + 2), memory.ReadUInt16(record + 4)];
		for (int corner = 0; corner < 3; corner++)
			for (uint component = 0; component < 3; component++)
				triangle[corner * 3 + component] = memory.ReadUInt32(VertexTable + indices[corner] * 12u + component * 4);
		host.BuildTriangleNormal(triangle, record + 8);
	}
}
