using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the burst effect object (vtable <c>0x00B2F2C8</c>, 0x234 bytes): up to eight particles of 0x38 bytes at +0x70.</summary>
public interface IBurstEffectHost
{
	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl, no arguments); returns 0..32767.</summary>
	int Random();

	/// <summary>0x00830AA0: transforms the point at <paramref name="point"/> by the current matrix (<c>ecx = 0</c>, <c>edx</c> = point, one stack argument = the result vector, ret 4).</summary>
	void TransformPoint(uint point, Span<float> result);

	/// <summary>0x0082F09C: transforms a vector (<c>ecx = 0</c>, <c>edx</c> = the vector, one stack argument = the result vector, ret 4).</summary>
	void TransformVector(ReadOnlySpan<float> vector, Span<float> result);

	/// <summary>0x00829CC8: selects the model at +0x68 for the following draw calls (thiscall, <c>ecx</c> = model).</summary>
	void SelectModel(uint model);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the vtable) with <paramref name="instance"/> in <c>ecx</c>.</summary>
	void CallSlot(uint instance, uint function);

	/// <summary>0x0082D7B0: pushes the matrix stack (no arguments).</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the matrix by the vector at <paramref name="vector"/> (thiscall, <c>ecx</c> = vector).</summary>
	void Translate(uint vector);

	/// <summary>0x0083A314: rotates the matrix (<c>ecx = 0</c>, <c>edx</c> = first angle, two stack arguments, ret 8).</summary>
	void Rotate(int first, int second, int third);

	/// <summary>0x0082FA0C: scales the matrix by one factor on all three axes (<c>ecx = 0</c>, three stack arguments holding the same float bits, ret 12).</summary>
	void Scale(uint factorBits);

	/// <summary>0x00831758: draws a model (thiscall, <c>ecx</c> = model).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082E1E8: draws a model through the alternate path (cdecl, one argument).</summary>
	void DrawModelAlternate(uint model);

	/// <summary>0x0082DA80: pops the matrix stack (no arguments).</summary>
	void PopMatrix();

	/// <summary>0x00836248: sets two render states (<c>ecx</c> and <c>edx</c> select them, two stack arguments, ret 8).</summary>
	void SetRenderStates(uint first, uint second, uint thirdArgument, uint fourthArgument);

	/// <summary>0x0082D710: sets the draw color from a four-float record built on the stack (cdecl, one argument).</summary>
	void SetColor(ReadOnlySpan<float> color);

	/// <summary>0x0082D710: sets the draw color from the record at <paramref name="record"/> (cdecl, one argument).</summary>
	void SetColorFromRecord(uint record);

	/// <summary>0x0082D6FC: sets the depth range registers (cdecl, two arguments).</summary>
	void SetDepthRange(int first, int second);
}

/// <summary>
/// The burst effect object: a vtable <c>0x00B2F2C8</c> task whose particle count is at +0x54, model at +0x64, scale at +0x60 and
/// particles (0x38 bytes each, position, velocity, three angles, three angular speeds, alpha, life) at +0x70.
/// </summary>
public static class BurstEffectObjects
{
	/// <summary>The offset of the particle count.</summary>
	public const uint CountOffset = 0x54;

	/// <summary>The offset of the effect flags (bit 1 bounce, bit 2 fade, bit 4 translucent draw, bit 0x10 slot choice).</summary>
	public const uint FlagsOffset = 0x6C;

	/// <summary>The offset of the first particle.</summary>
	public const uint ParticlesOffset = 0x70;

	/// <summary>The size of a particle.</summary>
	public const uint ParticleSize = 0x38;

	/// <summary>The offset of the active flag the step clears when no particle is left.</summary>
	public const uint ActiveOffset = 0x230;

	/// <summary>The render flag global the translucent draw ORs bits into.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C;

	/// <summary>The depth range globals saved around the translucent draw.</summary>
	public const uint DepthFirstGlobal = 0x00AF0360;

	/// <summary>The second depth range global.</summary>
	public const uint DepthSecondGlobal = 0x00AF0364;

	/// <summary>The saved copy of <see cref="RenderFlagsGlobal"/>.</summary>
	public const uint SavedRenderFlags = 0x00AAB518;

	/// <summary>The saved copy of <see cref="DepthFirstGlobal"/>.</summary>
	public const uint SavedDepthFirst = 0x00AAB504;

	/// <summary>The saved copy of <see cref="DepthSecondGlobal"/>.</summary>
	public const uint SavedDepthSecond = 0x00AAB500;

	/// <summary>The default color record restored after each translucent particle.</summary>
	public const uint DefaultColorRecord = 0x009FF9B0;

	/// <summary>The three view-vector floats the visibility test offsets the point by.</summary>
	public const uint ViewVectorGlobal = 0x00A489E8;

	/// <summary>The first 16-bit screen extent the visibility test adds.</summary>
	public const uint ScreenExtentFirst = 0x00A48A4C;

	/// <summary>The second 16-bit screen extent the visibility test adds.</summary>
	public const uint ScreenExtentSecond = 0x009ACB68;

	private const float Drag = 0.1f;
	private const float Restitution = 0.9f;
	private const float Half = 0.5f;
	private const float FloatOne = 1.0f;

	/// <summary>
	/// The 0x006443D0 step: moves every live particle (a particle with life left, or any when bit 4 of the flags is set, in which case its alpha
	/// fades by 0.1), bounces them off the floor height at +0x5C when bit 2 is set, and clears the active flag at +0x230 when none is left.
	/// </summary>
	[Original(0x006443D0)]
	public static void StepParticles(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		int count = unchecked((int)memory.ReadUInt32(instance + CountOffset));
		int live = 0;
		uint entry = instance + ParticlesOffset;
		for (int index = 0; index < count; index++, entry += ParticleSize)
		{
			uint life = memory.ReadUInt32(entry + 0x34);
			if (life != 0)
			{
				memory.WriteUInt32(entry + 0x34, life - 1);
				live++;
			}
			else
			{
				if ((memory.ReadUInt32(instance + FlagsOffset) & 4) == 0)
					continue;
				double faded = (double)ReadFloat(memory, entry + 0x30) - Drag;
				WriteFloat(memory, entry + 0x30, (float)faded);
				if (faded > 0.0)
					live++;
			}

			double velocityX = ReadFloat(memory, entry + 0xC);
			double velocityY = ReadFloat(memory, entry + 0x10);
			double velocityZ = ReadFloat(memory, entry + 0x14);
			double positionX = ReadFloat(memory, entry);
			double positionY = ReadFloat(memory, entry + 4);
			double positionZ = ReadFloat(memory, entry + 8);
			uint speed24 = memory.ReadUInt32(entry + 0x24);
			uint speed28 = memory.ReadUInt32(entry + 0x28);
			uint speed2C = memory.ReadUInt32(entry + 0x2C);
			double damping = ReadFloat(memory, instance + 0x28);
			double gravity = ReadFloat(memory, instance + 0x2C);

			velocityX += -velocityX * damping;
			WriteFloat(memory, entry + 0xC, (float)velocityX);
			positionX += velocityX;
			velocityY = (velocityY - gravity) + -velocityY * (double)Drag;
			WriteFloat(memory, entry + 0x10, (float)velocityY);
			positionY += velocityY;
			velocityZ += -velocityZ * damping;
			WriteFloat(memory, entry + 0x14, (float)velocityZ);
			positionZ += velocityZ;
			WriteFloat(memory, entry, (float)positionX);
			WriteFloat(memory, entry + 4, (float)positionY);
			WriteFloat(memory, entry + 8, (float)positionZ);
			memory.WriteUInt32(entry + 0x18, unchecked(memory.ReadUInt32(entry + 0x18) + speed24));
			memory.WriteUInt32(entry + 0x1C, unchecked(memory.ReadUInt32(entry + 0x1C) + speed28));
			memory.WriteUInt32(entry + 0x20, unchecked(memory.ReadUInt32(entry + 0x20) + speed2C));

			if ((memory.ReadUInt32(instance + FlagsOffset) & 2) == 0)
				continue;
			uint floorBits = memory.ReadUInt32(instance + 0x5C);
			if (positionY >= BitConverter.UInt32BitsToSingle(floorBits) || velocityY >= 0.0)
				continue;
			WriteFloat(memory, entry + 0xC, (float)(velocityX * (double)Restitution));
			memory.WriteUInt32(entry + 4, floorBits);
			WriteFloat(memory, entry + 0x14, (float)(velocityZ * (double)Restitution));
			WriteFloat(memory, entry + 0x10, (float)(velocityY * -(double)ReadFloat(memory, instance + 0x24)));
			memory.WriteUInt32(entry + 0x24, unchecked((uint)Truncate(unchecked((int)speed24) * (double)Half)));
			memory.WriteUInt32(entry + 0x28, unchecked((uint)Truncate(unchecked((int)speed28) * (double)Half)));
			memory.WriteUInt32(entry + 0x2C, unchecked((uint)Truncate(unchecked((int)speed2C) * (double)Half)));
		}

		if (live == 0)
			memory.WriteUInt32(instance + ActiveOffset, 0);
	}

	/// <summary>
	/// The 0x006445C4 visibility test (stdcall, three arguments): transforms the point, rejects it when it lies in front of the camera or
	/// beyond <paramref name="maxDepth"/>, then transforms the point offset by <paramref name="radius"/> along the view vector at 0x00A489E8 and
	/// compares the result against the screen extents.
	/// </summary>
	[Original(0x006445C4)]
	public static bool IsSphereInView(uint point, float maxDepth, float radius, INativeMemory memory, IBurstEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		Span<float> view = stackalloc float[3];
		host.TransformPoint(point, view);
		double depth = view[2];
		if (!(0.0 >= depth))
			return false;
		if (-(double)maxDepth > depth)
			return false;

		double axisX = ReadFloat(memory, ViewVectorGlobal);
		double axisY = ReadFloat(memory, ViewVectorGlobal + 4);
		double axisZ = ReadFloat(memory, ViewVectorGlobal + 8);
		double scale = radius;
		Span<float> offset = stackalloc float[3];
		Span<float> edge = stackalloc float[3];
		if (0.0 > view[0])
		{
			offset[0] = (float)(-axisX * scale + ReadFloat(memory, point));
			offset[1] = (float)(axisY * scale + ReadFloat(memory, point + 4));
			offset[2] = (float)(scale * axisZ + ReadFloat(memory, point + 8));
			host.TransformVector(offset, edge);
			return (double)edge[0] >= 0.0;
		}

		offset[0] = (float)(axisX * scale + ReadFloat(memory, point));
		offset[1] = (float)(-axisY * scale + ReadFloat(memory, point + 4));
		offset[2] = (float)(scale * -axisZ + ReadFloat(memory, point + 8));
		host.TransformVector(offset, edge);
		int extent = (short)memory.ReadUInt16(ScreenExtentFirst) + (short)memory.ReadUInt16(ScreenExtentSecond);
		return (double)extent >= edge[0];
	}

	/// <summary>
	/// The 0x006446F4 model hand-off: selects the model at +0x68, then runs the vtable slot at +0x28 when bit 0x10 of the flags is set and the
	/// slot at +0x2C otherwise.
	/// </summary>
	[Original(0x006446F4)]
	public static void SelectModelAndRunSlot(uint instance, INativeMemory memory, IBurstEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.SelectModel(memory.ReadUInt32(instance + 0x68));
		uint slot = (memory.ReadUInt32(instance + FlagsOffset) & 0x10) != 0 ? 0x28u : 0x2Cu;
		host.CallSlot(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + slot));
	}

	/// <summary>
	/// The 0x00644718 draw: draws the model for each particle (matrix push, translate, rotate, scale, draw, pop); with bit 4 set the render
	/// flags and depth range are saved, translucency is enabled and each particle sets its alpha color first.
	/// </summary>
	[Original(0x00644718)]
	public static void DrawParticles(uint instance, INativeMemory memory, IBurstEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool translucent = (memory.ReadUInt32(instance + FlagsOffset) & 4) != 0;
		if (translucent)
		{
			SaveRenderState(memory, 0x8011);
			host.SetRenderStates(1, 4, 5, 0);
		}

		DrawEachParticle(instance, memory, host, translucent, alternate: false);
		if (translucent)
			RestoreRenderState(memory);
	}

	/// <summary>
	/// The 0x0064487C draw: like <see cref="DrawParticles"/> but through the alternate model draw (0x0082E1E8); the translucent variant ORs 0x810
	/// into the render flags and sets the depth range to (-1, 0x800) instead of the render states. Bit 8 of the flags selects two identical code paths.
	/// </summary>
	[Original(0x0064487C)]
	public static void DrawParticlesAlternate(uint instance, INativeMemory memory, IBurstEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		bool translucent = (memory.ReadUInt32(instance + FlagsOffset) & 4) != 0;
		if (translucent)
		{
			SaveRenderState(memory, 0x810);
			host.SetDepthRange(-1, 0x800);
		}

		DrawEachParticle(instance, memory, host, translucent, alternate: true);
		if (translucent)
			RestoreRenderState(memory);
	}

	/// <summary>
	/// The 0x00644B3C spawner (thiscall, one argument, ret 4): fails when the count exceeds 8, otherwise fills each particle from the
	/// parameters at +0x30..+0x58 with random spreads, the starting angles taken from the three dwords at <paramref name="angles"/>.
	/// </summary>
	[Original(0x00644B3C)]
	public static bool SpawnParticles(uint instance, uint angles, INativeMemory memory, IBurstEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)memory.ReadUInt32(instance + CountOffset));
		if (count > 8)
			return false;
		uint entry = instance + ParticlesOffset;
		for (int index = 0; index < count; index++, entry += ParticleSize)
		{
			CopyDwords(memory, instance + 0x30, entry, 3);
			SpreadVelocity(instance, entry, memory, host);
			CopyDwords(memory, angles, entry + 0x18, 3);
			SpreadSpeeds(instance, entry, memory, host);
		}

		return true;
	}

	/// <summary>
	/// The 0x00644CD0 spawner (thiscall, no arguments): the same as <see cref="SpawnParticles"/> but with the starting angles cleared.
	/// </summary>
	[Original(0x00644CD0)]
	public static bool SpawnParticlesUpright(uint instance, INativeMemory memory, IBurstEffectHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		int count = unchecked((int)memory.ReadUInt32(instance + CountOffset));
		if (count > 8)
			return false;
		uint entry = instance + ParticlesOffset;
		for (int index = 0; index < count; index++, entry += ParticleSize)
		{
			CopyDwords(memory, instance + 0x30, entry, 3);
			SpreadVelocity(instance, entry, memory, host);
			memory.WriteUInt32(entry + 0x18, 0);
			memory.WriteUInt32(entry + 0x1C, 0);
			memory.WriteUInt32(entry + 0x20, 0);
			SpreadSpeeds(instance, entry, memory, host);
		}

		return true;
	}

	private static void SpreadVelocity(uint instance, uint entry, INativeMemory memory, IBurstEffectHost host)
	{
		double range = ReadFloat(memory, instance + 0x3C);
		double sample = host.Random() / 32768.0;
		WriteFloat(memory, entry + 0xC, (float)(-(double)Half * range + range * sample));
		sample = host.Random() / 32768.0;
		WriteFloat(memory, entry + 0x10, (float)(sample * ReadFloat(memory, instance + 0x40)));
		range = ReadFloat(memory, instance + 0x44);
		sample = host.Random() / 32768.0;
		WriteFloat(memory, entry + 0x14, (float)(-(double)Half * range + range * sample));
	}

	private static void SpreadSpeeds(uint instance, uint entry, INativeMemory memory, IBurstEffectHost host)
	{
		double limit = unchecked((int)memory.ReadUInt32(instance + 0x48));
		memory.WriteUInt32(entry + 0x24, unchecked((uint)Truncate(limit * (host.Random() / 32768.0))));
		limit = unchecked((int)memory.ReadUInt32(instance + 0x4C));
		memory.WriteUInt32(entry + 0x28, unchecked((uint)Truncate(limit * (host.Random() / 32768.0))));
		limit = unchecked((int)memory.ReadUInt32(instance + 0x50));
		memory.WriteUInt32(entry + 0x30, BitConverter.SingleToUInt32Bits(FloatOne));
		memory.WriteUInt32(entry + 0x2C, unchecked((uint)Truncate(limit * (host.Random() / 32768.0))));
		memory.WriteUInt32(entry + 0x34, memory.ReadUInt32(instance + 0x58));
	}

	private static void SaveRenderState(INativeMemory memory, uint flagsToSet)
	{
		uint flags = memory.ReadUInt32(RenderFlagsGlobal);
		memory.WriteUInt32(SavedRenderFlags, flags);
		memory.WriteUInt32(SavedDepthFirst, memory.ReadUInt32(DepthFirstGlobal));
		memory.WriteUInt32(SavedDepthSecond, memory.ReadUInt32(DepthSecondGlobal));
		memory.WriteUInt32(RenderFlagsGlobal, flags | flagsToSet);
	}

	private static void RestoreRenderState(INativeMemory memory)
	{
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlags));
		memory.WriteUInt32(DepthFirstGlobal, memory.ReadUInt32(SavedDepthFirst));
		memory.WriteUInt32(DepthSecondGlobal, memory.ReadUInt32(SavedDepthSecond));
	}

	private static void DrawEachParticle(uint instance, INativeMemory memory, IBurstEffectHost host, bool translucent, bool alternate)
	{
		int count = unchecked((int)memory.ReadUInt32(instance + CountOffset));
		uint entry = instance + ParticlesOffset;
		for (int index = 0; index < count; index++, entry += ParticleSize)
		{
			if (translucent)
				host.SetColor([BitConverter.UInt32BitsToSingle(memory.ReadUInt32(entry + 0x30)), FloatOne, FloatOne, FloatOne]);
			host.PushMatrix();
			host.Translate(entry);
			host.Rotate(unchecked((int)memory.ReadUInt32(entry + 0x18)), unchecked((int)memory.ReadUInt32(entry + 0x1C)), unchecked((int)memory.ReadUInt32(entry + 0x20)));
			host.Scale(memory.ReadUInt32(instance + 0x60));
			uint model = memory.ReadUInt32(instance + 0x64);
			if (alternate)
				host.DrawModelAlternate(model);
			else
				host.DrawModel(model);
			host.PopMatrix();
			if (translucent)
				host.SetColorFromRecord(DefaultColorRecord);
		}
	}

	private static void CopyDwords(INativeMemory memory, uint source, uint target, int count)
	{
		for (uint k = 0; k < count; k++)
			memory.WriteUInt32(target + 4 * k, memory.ReadUInt32(source + 4 * k));
	}

	private static float ReadFloat(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteFloat(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The x87 truncating store: NaN and values outside the 32-bit range give the integer indefinite 0x80000000.</summary>
	private static int Truncate(double value) => double.IsNaN(value) || value >= 2147483648.0 || value <= -2147483649.0 ? int.MinValue : (int)value;
}
