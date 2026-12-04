using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Scenes;

/// <summary>The native services the frame windows at 0x0040D338..0x0040D6F8 call.</summary>
public interface IFrameWindowHost : INativeObjectHost
{
	/// <summary>0x82ACFC: stores a render state (cdecl index, value).</summary>
	void SetRenderState(int index, int value);

	/// <summary>
	/// 0x82B5D8: draws a coloured polygon (cdecl record, count, depth, mode); the record holds the positions, the
	/// colours, a zero dword and the vertex count.
	/// </summary>
	void DrawPolygon(ReadOnlySpan<float> positions, ReadOnlySpan<uint> colors, uint recordField8, int recordCount, int count, float depth, int mode);
}

/// <summary>
/// The frame windows (vtable <c>0xAF2AE0</c>, 0x170 bytes, held at <c>0xA3AE0C</c> and <c>0xA3AE10</c>): up to seven
/// 0x2C-byte frame records that fade in and slide from their start to their target over 14 steps.
/// </summary>
/// <remarks>
/// A record holds the start (x, y) at +0x00, the target at +0x08, the current position at +0x10, the size at +0x18,
/// the colour at +0x20, the alpha at +0x24 and the flags at +0x28 (bit 0 shown, bit 1 sliding).
/// </remarks>
public static class FrameWindows
{
	/// <summary>The frame windows' vtable.</summary>
	public const uint Vtable = 0x00AF2AE0;

	/// <summary>The two globals that hold the frame windows.</summary>
	public const uint Windows = 0x00A3AE0C;

	/// <summary>The global whose dword the constructor copies to +4.</summary>
	public const uint Tag = 0x009A3150;

	/// <summary>The non-zero global that enables drawing.</summary>
	public const uint SceneMode = 0x00A16380;

	/// <summary>The object size.</summary>
	public const int Size = 0x170;

	/// <summary>The number of frame records.</summary>
	public const int Capacity = 7;

	/// <summary>The first frame record.</summary>
	public const uint Records = 0x1C;

	/// <summary>The size of one frame record.</summary>
	public const uint RecordSize = 0x2C;

	/// <summary>The number of records added (+0x150).</summary>
	public const uint Count = 0x150;

	/// <summary>The per-record step counters (seven dwords at +0x154).</summary>
	public const uint Ages = 0x154;

	/// <summary>The step count after which a record stops sliding.</summary>
	public const int SlideSteps = 14;

	private static readonly float FadeStep = BitConverter.UInt32BitsToSingle(0x3D4CCCCD);
	private static readonly float Opaque = BitConverter.UInt32BitsToSingle(0x3F800000);
	private static readonly float SlideDivisor = BitConverter.UInt32BitsToSingle(0x41700000);
	private static readonly float AlphaScale = BitConverter.UInt32BitsToSingle(0x42EE0000);
	private static readonly float Depth = BitConverter.UInt32BitsToSingle(0xC1F00000);

	/// <summary>
	/// The deleting destructor: stores the vtable, clears both holding globals, runs the base destructor and frees the
	/// object when bit 0 of the flags is set.
	/// </summary>
	[Original(0x0040D338)]
	public static void Delete(uint instance, int flags, INativeMemory memory, IFrameWindowHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(Windows, 0);
		memory.WriteUInt32(Windows + 4, 0);
		host.DestroyBase(instance);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>
	/// Copies an eleven-dword record into the next free slot and marks it shown and sliding (thiscall, ret 4); does
	/// nothing once seven records are held.
	/// </summary>
	[Original(0x0040D3AC)]
	public static void AddRecord(uint instance, uint record, INativeMemory memory)
	{
		int count = (int)memory.ReadUInt32(instance + Count);
		if (count >= Capacity)
			return;
		uint slot = RecordAt(instance, count);
		for (uint offset = 0; offset < RecordSize; offset += 4)
			memory.WriteUInt32(slot + offset, memory.ReadUInt32(record + offset));
		memory.WriteUInt32(slot + 0x28, memory.ReadUInt32(slot + 0x28) | 1);
		memory.WriteUInt32(slot + 0x28, memory.ReadUInt32(slot + 0x28) | 2);
		memory.WriteUInt32(instance + Count, (uint)(count + 1));
	}

	/// <summary>
	/// Creates the two frame windows under the parent (cdecl): stops at the first global already set, otherwise stores
	/// a new zeroed object (or zero when the allocation fails).
	/// </summary>
	[Original(0x0040D520)]
	public static void Create(uint parent, INativeMemory memory, IFrameWindowHost host)
	{
		for (uint index = 0; index < 2; index++)
		{
			if (memory.ReadUInt32(Windows + 4 * index) != 0)
				return;
			uint instance = host.Allocate(Size);
			if (instance != 0)
			{
				host.ConstructBase(instance, parent);
				memory.WriteUInt32(instance, Vtable);
				memory.WriteUInt32(instance + Count, 0);
				memory.WriteUInt32(instance + 4, memory.ReadUInt32(Tag));
				for (int slot = 0; slot < Capacity; slot++)
				{
					uint record = RecordAt(instance, slot);
					for (uint offset = 0; offset < RecordSize; offset += 4)
						memory.WriteUInt32(record + offset, 0);
					memory.WriteUInt32(instance + Ages + 4 * (uint)slot, 0);
				}
			}

			memory.WriteUInt32(Windows + 4 * index, instance);
		}
	}

	/// <summary>
	/// The step: every shown record fades in by 0.05 up to 1, slides a fifteenth of the start-to-target distance while
	/// sliding, and counts its steps; from step 14 it snaps to the target and stops sliding.
	/// </summary>
	[Original(0x0040D65C)]
	public static void Step(uint instance, INativeMemory memory)
	{
		for (int slot = 0; slot < Capacity; slot++)
		{
			uint record = RecordAt(instance, slot);
			uint flags = memory.ReadUInt32(record + 0x28);
			if ((flags & 1) == 0)
				continue;
			uint age = instance + Ages + 4 * (uint)slot;
			if ((int)memory.ReadUInt32(age) >= SlideSteps)
			{
				flags &= ~2u;
				memory.WriteUInt32(record + 0x28, flags);
				memory.WriteUInt32(record + 0x10, memory.ReadUInt32(record + 0x08));
				memory.WriteUInt32(record + 0x14, memory.ReadUInt32(record + 0x0C));
			}

			double alpha = (double)FadeStep + ReadSingle(memory, record + 0x24);
			WriteSingle(memory, record + 0x24, (float)(Opaque > alpha ? alpha : Opaque));
			if ((flags & 2) != 0)
			{
				double x = (ReadSingle(memory, record + 0x08) - (double)ReadSingle(memory, record + 0x00)) / SlideDivisor
					+ ReadSingle(memory, record + 0x10);
				double y = (ReadSingle(memory, record + 0x0C) - (double)ReadSingle(memory, record + 0x04)) / SlideDivisor
					+ ReadSingle(memory, record + 0x14);
				WriteSingle(memory, record + 0x10, (float)x);
				WriteSingle(memory, record + 0x14, (float)y);
			}

			memory.WriteUInt32(age, memory.ReadUInt32(age) + 1);
		}
	}

	/// <summary>
	/// The draw step: when <c>0xA16380</c> is set, draws every shown record as a quad at its current position and size
	/// in its colour with alpha * 119, between render-state changes.
	/// </summary>
	[Original(0x0040D6F8)]
	public static void Draw(uint instance, INativeMemory memory, IFrameWindowHost host)
	{
		if (memory.ReadUInt32(SceneMode) == 0)
			return;
		host.SetRenderState(0, 8);
		host.SetRenderState(1, 10);
		Span<float> positions = stackalloc float[8];
		Span<uint> colors = stackalloc uint[4];
		uint count = memory.ReadUInt32(instance + Count);
		for (uint slot = 0; slot < count; slot++)
		{
			uint record = RecordAt(instance, (int)slot);
			if ((memory.ReadUInt32(record + 0x28) & 1) == 0)
				continue;
			uint alpha = (uint)FloatingPointMath.TruncateToInt64(ReadSingle(memory, record + 0x24) * (double)AlphaScale);
			uint color = (alpha << 24) | memory.ReadUInt32(record + 0x20);
			float x = ReadSingle(memory, record + 0x10);
			float y = ReadSingle(memory, record + 0x14);
			float bottom = (float)(y + (double)ReadSingle(memory, record + 0x1C));
			float right = (float)(x + (double)ReadSingle(memory, record + 0x18));
			positions[0] = x;
			positions[1] = y;
			positions[2] = x;
			positions[3] = bottom;
			positions[4] = right;
			positions[5] = bottom;
			positions[6] = right;
			positions[7] = y;
			colors.Fill(color);
			host.DrawPolygon(positions, colors, 0, 4, 4, Depth, 0x60);
			count = memory.ReadUInt32(instance + Count);
		}

		host.SetRenderState(0, 8);
		host.SetRenderState(1, 6);
	}

	private static uint RecordAt(uint instance, int slot) => instance + Records + RecordSize * (uint)slot;

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) =>
		memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
