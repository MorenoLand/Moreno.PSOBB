using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the UV scroll objects (vtables <c>0x00B35AD0</c>, <c>0x00B35AE4</c> and <c>0x00B35AF8</c>) at <c>0x0066F3D4..0x0066FABD</c>.</summary>
public interface IUvScrollHost
{
	/// <summary>0x008581C5: operator new (cdecl, one argument); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x00857E98: frees a heap block (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>0x0081A55C: normalizes the mesh set record at <paramref name="record"/> (cdecl, one argument).</summary>
	void PrepareMeshSet(uint record);

	/// <summary>0x0061CDB0: the one-byte no-op the original calls after rewriting a coordinate array (cdecl, the array and its byte size).</summary>
	void FlushCoordinateRange(uint address, uint byteCount);

	/// <summary>0x0066F73C through the vtable: the coordinate offset function (slot 1, thiscall with the two pushed offsets, ret 8).</summary>
	void ApplyCoordinateOffset(uint function, uint instance, uint offsetU, uint offsetV);

	/// <summary>0x00830CD8: loads the identity transformation into the local matrix (thiscall, matrix in ecx).</summary>
	void SetIdentity(Span<uint> matrix);

	/// <summary>0x00835CFC: enables the texture transform of the stage with the matrix (thiscall, stage in ecx and matrix in edx).</summary>
	void SetTextureTransform(uint stage, ReadOnlySpan<uint> matrix);

	/// <summary>0x00835DE8: clears the texture transform of the stage (thiscall, stage in ecx).</summary>
	void ClearTextureTransform(uint stage);

	/// <summary>0x00835F78: starts a motion draw (thiscall with ecx zero).</summary>
	void BeginMotion();

	/// <summary>0x00835F88: stores the matrix in a motion slot (thiscall, slot in ecx and matrix in edx).</summary>
	void StoreMotionMatrix(uint slot, ReadOnlySpan<uint> matrix);

	/// <summary>0x0083603C: ends a motion draw; the callee ignores the object it is entered with (ecx).</summary>
	void EndMotion(uint instance);
}

/// <summary>The offset conversion the UV scroll objects share.</summary>
internal static class UvScrollMath
{
	/// <summary>The magnitude of the value kept to its low byte, with the sign of the value (the original's xor/sub/and/xor/sub sequence).</summary>
	public static int WrapOffset(int value)
	{
		int sign = value >> 31;
		return ((((value ^ sign) - sign) & 0xFF) ^ sign) - sign;
	}

	/// <summary>The wrapped offset divided by the single at <paramref name="scaleGlobal"/> (x87 divide, stored as a single).</summary>
	public static uint ScaledOffset(int value, uint scaleGlobal, INativeMemory memory) =>
		BitConverter.SingleToUInt32Bits((float)((double)WrapOffset(value) / BitConverter.UInt32BitsToSingle(memory.ReadUInt32(scaleGlobal))));

	/// <summary>Loads the local matrix the way the original does: the identity from the host, then the two offset words at words 8 and 9.</summary>
	public static void LoadLocalMatrix(Span<uint> matrix, uint offsetU, uint offsetV, IUvScrollHost host)
	{
		host.SetIdentity(matrix);
		matrix[8] = offsetU;
		matrix[9] = offsetV;
	}
}

/// <summary>The base vtable (<c>0x00B35AD0</c>) the two UV scroll objects fall back to when they are destroyed.</summary>
public static class UvScrollBaseObject
{
	/// <summary>The vtable of the base.</summary>
	public const uint Vtable = 0x00B35AD0;

	/// <summary>The 0x0066F4A0 deleting destructor (thiscall, flags, ret 4): stores the base vtable, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F4A0)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IUvScrollHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		if ((flags & 1) != 0)
			host.FreeMemory(instance);
	}

	/// <summary>The 0x0066F584 destructor body: stores the base vtable.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066F584)]
	public static void Destroy(uint instance, INativeMemory memory) => memory.WriteUInt32(instance, Vtable);
}

/// <summary>The UV scroll object over a model node tree (vtable <c>0x00B35AE4</c>, 0x28 bytes): scrolls the coordinates of the model's mesh sets and feeds a texture transform.</summary>
public static class ModelUvScrollObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35AE4;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x28;

	/// <summary>The divisor global of the scroll in the offset function (256.0).</summary>
	public const uint ScaleGlobal = 0x00939FC0;

	/// <summary>The 0x0066F4BC deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F4BC)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IUvScrollHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.FreeMemory(instance);
	}

	/// <summary>The 0x0066F4E0 destructor: frees the blocks at +0x10 and +0xC (clearing each) and leaves the base vtable.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F4E0)]
	public static void Destroy(uint instance, INativeMemory memory, IUvScrollHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		uint block = memory.ReadUInt32(instance + 0x10);
		if (block != 0)
		{
			host.FreeMemory(block);
			memory.WriteUInt32(instance + 0x10, 0);
		}

		block = memory.ReadUInt32(instance + 0xC);
		if (block != 0)
		{
			host.FreeMemory(block);
			memory.WriteUInt32(instance + 0xC, 0);
		}

		memory.WriteUInt32(instance, UvScrollBaseObject.Vtable);
	}

	/// <summary>The 0x0066F3D4 factory (cdecl, kind, root and parameter): kind 0 builds a <see cref="ModelUvScrollObject"/> (0x28 bytes), kind 1 a <see cref="TextureUvScrollObject"/> (0x14 bytes); anything else, or a failed allocation, gives zero.</summary>
	/// <param name="kind">The kind of object.</param>
	/// <param name="root">The first constructor argument.</param>
	/// <param name="parameter">The second constructor argument.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0066F3D4)]
	public static uint Create(uint kind, uint root, uint parameter, INativeMemory memory, IUvScrollHost host)
	{
		if (kind == 0)
		{
			uint block = host.NewMemory(Size);
			if (block == 0)
				return 0;
			Construct(block, root, parameter, memory, host);
			return block;
		}

		if (kind == 1)
		{
			uint block = host.NewMemory(TextureUvScrollObject.Size);
			if (block == 0)
				return 0;
			TextureUvScrollObject.Construct(block, root, parameter, memory, host);
			return block;
		}

		return 0;
	}

	/// <summary>The 0x0066F58C constructor (thiscall, root and parameter, ret 8): clears the fields, stores the parameter at +0x20, prepares the mesh sets of every node of the root's tree and clears +0x24.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="root">The first node, or zero.</param>
	/// <param name="parameter">The value stored at +0x20.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F58C)]
	public static void Construct(uint instance, uint root, uint parameter, INativeMemory memory, IUvScrollHost host)
	{
		memory.WriteUInt32(instance, UvScrollBaseObject.Vtable);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 8, 0);
		memory.WriteUInt32(instance + 0x18, 0);
		memory.WriteUInt32(instance + 4, 0);
		memory.WriteUInt32(instance + 0x1C, 0);
		memory.WriteUInt32(instance + 0xC, 0);
		memory.WriteUInt32(instance + 0x10, 0);
		memory.WriteUInt16(instance + 0x14, 0);
		memory.WriteUInt16(instance + 0x16, 0);
		memory.WriteUInt32(instance + 0x20, parameter);
		if (root != 0)
			PrepareNodeChain(instance, root, memory, host);
		memory.WriteUInt32(instance + 0x24, 0);
	}

	/// <summary>
	/// The 0x0066F6A8 function (thiscall, one node, ret 4): for the node and every sibling (+0x30), prepares the mesh sets of the node's model (+4; the sets at +0xC and +0x14 are 0x14 bytes each and
	/// counted at +0x10 and +0x18) and recurses into the child (+0x2C). The first node is read without a null test.
	/// </summary>
	/// <param name="instance">The object (passed through to the recursion).</param>
	/// <param name="node">The first node.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F6A8)]
	public static void PrepareNodeChain(uint instance, uint node, INativeMemory memory, IUvScrollHost host)
	{
		do
		{
			uint model = memory.ReadUInt32(node + 4);
			if (model != 0)
			{
				if (memory.ReadUInt32(model + 0x10) != 0)
				{
					uint offset = 0, index = 0;
					do
					{
						host.PrepareMeshSet(unchecked(offset + memory.ReadUInt32(model + 0xC)));
						offset += 0x14;
						index++;
					}
					while (index < memory.ReadUInt32(model + 0x10));
				}

				if (memory.ReadUInt32(model + 0x18) != 0)
				{
					uint offset = 0, index = 0;
					do
					{
						host.PrepareMeshSet(unchecked(offset + memory.ReadUInt32(model + 0x14)));
						offset += 0x14;
						index++;
					}
					while (index < memory.ReadUInt32(model + 0x18));
				}
			}

			uint child = memory.ReadUInt32(node + 0x2C);
			if (child != 0)
				PrepareNodeChain(instance, child, memory, host);
			node = memory.ReadUInt32(node + 0x30);
		}
		while (node != 0);
	}

	/// <summary>
	/// The 0x0066F73C function (vtable slot 1, thiscall, two offsets, ret 8): for each of the <c>+8</c> (signed count) pairs of a mesh and its source coordinates at +0xC it writes the source u and v words plus
	/// the wrapped offsets into the mesh's coordinate array (+8 of the mesh, count word at +2), then calls the no-op at 0x0061CDB0 with that array and its byte size.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="offsetU">The u offset (its low word, sign extended).</param>
	/// <param name="offsetV">The v offset (its low word, sign extended).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F73C)]
	public static void ApplyCoordinateOffsets(uint instance, uint offsetU, uint offsetV, INativeMemory memory, IUvScrollHost host)
	{
		int u = UvScrollMath.WrapOffset((short)offsetU);
		int v = UvScrollMath.WrapOffset((short)offsetV);
		for (int index = 0; index < unchecked((int)memory.ReadUInt32(instance + 8)); index++)
		{
			uint pairs = unchecked(memory.ReadUInt32(instance + 0xC) + (uint)index * 8);
			uint mesh = memory.ReadUInt32(pairs);
			uint source = memory.ReadUInt32(pairs + 4);
			uint destination = memory.ReadUInt32(mesh + 8);
			uint count = memory.ReadUInt16(mesh + 2);
			if (count != 0)
			{
				int vertex = 0;
				do
				{
					memory.WriteUInt16(destination, unchecked((ushort)(memory.ReadUInt16(source) + u)));
					memory.WriteUInt16(destination + 2, unchecked((ushort)(memory.ReadUInt16(source + 2) + v)));
					count = memory.ReadUInt16(mesh + 2);
					source += 4;
					destination += 4;
					vertex++;
				}
				while (vertex < count);
			}

			host.FlushCoordinateRange(memory.ReadUInt32(mesh + 8), count * 4);
		}
	}

	/// <summary>
	/// The 0x0066F804 function (vtable slot 2, thiscall, two offsets, ret 8): adds the offsets to the signed words at +0x14 and +0x16, stores the wrapped words divided by <see cref="ScaleGlobal"/> at +0x18 and
	/// +0x1C, then calls slot 1 of the vtable with the new words (sign extended).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="deltaU">The u delta (its low word).</param>
	/// <param name="deltaV">The v delta (its low word).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F804)]
	public static void AddScroll(uint instance, uint deltaU, uint deltaV, INativeMemory memory, IUvScrollHost host)
	{
		int u = (short)(ushort)(memory.ReadUInt16(instance + 0x14) + (ushort)deltaU);
		int v = (short)(ushort)(memory.ReadUInt16(instance + 0x16) + (ushort)deltaV);
		memory.WriteUInt16(instance + 0x14, unchecked((ushort)u));
		memory.WriteUInt16(instance + 0x16, unchecked((ushort)v));
		memory.WriteUInt32(instance + 0x18, UvScrollMath.ScaledOffset(u, ScaleGlobal, memory));
		memory.WriteUInt32(instance + 0x1C, UvScrollMath.ScaledOffset(v, ScaleGlobal, memory));
		host.ApplyCoordinateOffset(memory.ReadUInt32(memory.ReadUInt32(instance) + 4), instance, unchecked((uint)u), unchecked((uint)v));
	}

	/// <summary>
	/// The 0x0066F880 function (vtable slot 3, thiscall, ret 4 with an unused argument): builds a local matrix (identity with the scroll floats at +0x18 and +0x1C in words 8 and 9) and enables the texture
	/// transform of stage 0, and of stage 1 as well when +0x24 is not zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F880)]
	public static void EnableTextureTransforms(uint instance, INativeMemory memory, IUvScrollHost host)
	{
		Span<uint> matrix = stackalloc uint[16];
		host.SetIdentity(matrix);
		matrix[8] = memory.ReadUInt32(instance + 0x18);
		matrix[9] = memory.ReadUInt32(instance + 0x1C);
		host.SetTextureTransform(0, matrix);
		if (memory.ReadUInt32(instance + 0x24) != 0)
			host.SetTextureTransform(1, matrix);
	}

	/// <summary>The 0x0066F8E0 function (vtable slot 4, thiscall): clears the texture transform of stage 0, and of stage 1 as well when +0x24 is not zero.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F8E0)]
	public static void ClearTextureTransforms(uint instance, INativeMemory memory, IUvScrollHost host)
	{
		host.ClearTextureTransform(0);
		if (memory.ReadUInt32(instance + 0x24) != 0)
			host.ClearTextureTransform(1);
	}
}

/// <summary>The UV scroll object over one model (vtable <c>0x00B35AF8</c>, 0x14 bytes): keeps a signed word scroll and feeds it to a motion slot.</summary>
public static class TextureUvScrollObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B35AF8;

	/// <summary>The size of the object.</summary>
	public const int Size = 0x14;

	/// <summary>The divisor globals (256.0) of the set function and of the add function.</summary>
	public const uint SetScaleGlobal = 0x00939FB8, AddScaleGlobal = 0x00939FB4;

	/// <summary>The 0x0066F560 deleting destructor (thiscall, flags, ret 4): stores the base vtable, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066F560)]
	public static void Delete(uint instance, uint flags, INativeMemory memory, IUvScrollHost host)
	{
		UvScrollBaseObject.Destroy(instance, memory);
		if ((flags & 1) != 0)
			host.FreeMemory(instance);
	}

	/// <summary>
	/// The 0x0066F904 constructor (thiscall, model node and slot, ret 8; returns the object): clears the fields, stores the slot at +0x10 and prepares the mesh sets of the node's model (the model is read again from
	/// the node after every call).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="node">The model node, or zero.</param>
	/// <param name="slot">The value stored at +0x10.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0066F904)]
	public static uint Construct(uint instance, uint node, uint slot, INativeMemory memory, IUvScrollHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt16(instance + 4, 0);
		memory.WriteUInt32(instance + 8, 0);
		memory.WriteUInt16(instance + 6, 0);
		memory.WriteUInt32(instance + 0x10, slot);
		memory.WriteUInt32(instance + 0xC, 0);
		if (node == 0)
			return instance;
		uint model = memory.ReadUInt32(node + 4);
		if (model == 0)
			return instance;
		if (memory.ReadUInt32(model + 0x10) != 0)
		{
			uint offset = 0, index = 0;
			do
			{
				host.PrepareMeshSet(unchecked(offset + memory.ReadUInt32(model + 0xC)));
				model = memory.ReadUInt32(node + 4);
				offset += 0x14;
				index++;
			}
			while (index < memory.ReadUInt32(model + 0x10));
		}

		if (memory.ReadUInt32(model + 0x18) != 0)
		{
			uint offset = 0, index = 0;
			do
			{
				host.PrepareMeshSet(unchecked(offset + memory.ReadUInt32(model + 0x14)));
				model = memory.ReadUInt32(node + 4);
				offset += 0x14;
				index++;
			}
			while (index < memory.ReadUInt32(model + 0x18));
		}

		return instance;
	}

	/// <summary>The 0x0066F9A8 function (vtable slot 1, thiscall, two words, ret 8): stores the signed words at +4 and +6 and the wrapped values divided by <see cref="SetScaleGlobal"/> at +8 and +0xC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="scrollU">The u scroll (its low word, sign extended).</param>
	/// <param name="scrollV">The v scroll (its low word, sign extended).</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066F9A8)]
	public static void SetScroll(uint instance, uint scrollU, uint scrollV, INativeMemory memory)
	{
		int u = (short)scrollU;
		int v = (short)scrollV;
		memory.WriteUInt16(instance + 4, unchecked((ushort)u));
		memory.WriteUInt16(instance + 6, unchecked((ushort)v));
		memory.WriteUInt32(instance + 8, UvScrollMath.ScaledOffset(u, SetScaleGlobal, memory));
		memory.WriteUInt32(instance + 0xC, UvScrollMath.ScaledOffset(v, SetScaleGlobal, memory));
	}

	/// <summary>The 0x0066FA04 function (vtable slot 2, thiscall, two words, ret 8): adds the words to the signed scroll at +4 and +6, then stores the wrapped values divided by <see cref="AddScaleGlobal"/> at +8 and +0xC.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="deltaU">The u delta (its low word).</param>
	/// <param name="deltaV">The v delta (its low word).</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0066FA04)]
	public static void AddScroll(uint instance, uint deltaU, uint deltaV, INativeMemory memory)
	{
		int u = (short)(ushort)(memory.ReadUInt16(instance + 4) + (ushort)deltaU);
		int v = (short)(ushort)(memory.ReadUInt16(instance + 6) + (ushort)deltaV);
		memory.WriteUInt16(instance + 4, unchecked((ushort)u));
		memory.WriteUInt16(instance + 6, unchecked((ushort)v));
		memory.WriteUInt32(instance + 8, UvScrollMath.ScaledOffset(u, AddScaleGlobal, memory));
		memory.WriteUInt32(instance + 0xC, UvScrollMath.ScaledOffset(v, AddScaleGlobal, memory));
	}

	/// <summary>
	/// The 0x0066FA74 function (vtable slot 3, thiscall, one argument, ret 4): stores the argument at +0x10, starts a motion draw and stores a local matrix (identity with the floats at +8 and +0xC in words 8 and 9)
	/// in the motion slot at +0x10.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="slot">The new motion slot.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066FA74)]
	public static void StoreMotion(uint instance, uint slot, INativeMemory memory, IUvScrollHost host)
	{
		memory.WriteUInt32(instance + 0x10, slot);
		Span<uint> matrix = stackalloc uint[16];
		UvScrollMath.LoadLocalMatrix(matrix, memory.ReadUInt32(instance + 8), memory.ReadUInt32(instance + 0xC), host);
		host.BeginMotion();
		host.StoreMotionMatrix(memory.ReadUInt32(instance + 0x10), matrix);
	}

	/// <summary>The 0x0066FAB8 function (vtable slot 4, thiscall): ends the motion draw.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0066FAB8)]
	public static void EndMotionDraw(uint instance, IUvScrollHost host) => host.EndMotion(instance);
}
