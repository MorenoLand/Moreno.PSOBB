using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;
using PsoBB.Save;

namespace PsoBB.Rendering;

/// <summary>
/// The ambient fade object (vtable <c>0x00B24950</c>): an overlay whose ambient color (ARGB floats at +4, alpha in
/// [-1, 0]) is loaded for its draw pass, fading in or out by 0.04 per step, and which tracks whether the field camera
/// is outside the radius at +0x1C around a point.
/// </summary>
public static partial class AmbientFadeObject
{
	/// <summary>The offset of the ambient alpha float (the first of the four ambient color floats).</summary>
	public const int FadeAlphaOffset = 0x04;

	/// <summary>The offset of the dword that is <c>1</c> while the camera is outside the radius (fading out) and <c>0</c> inside (fading in).</summary>
	public const int FadeOutsideOffset = 0x18;

	/// <summary>The offset of the radius float compared against the camera's planar distance.</summary>
	public const int FadeRadiusOffset = 0x1C;

	/// <summary>The radius <see cref="ResetRange"/> stores (300.0f).</summary>
	public const uint DefaultFadeRadiusBits = 0x43960000;

	/// <summary>The per-step alpha change at <c>0x0092FD30</c> (0.04f).</summary>
	public static readonly float FadeAlphaStep = BitConverter.UInt32BitsToSingle(0x3D23D70A);

	/// <summary>The alpha ceiling at <c>0x0092FD34</c> (0.0f).</summary>
	public static readonly float FadeAlphaCeiling = BitConverter.UInt32BitsToSingle(0x00000000);

	/// <summary>The alpha floor at <c>0x0092FD38</c> (-1.0f).</summary>
	public static readonly float FadeAlphaFloor = BitConverter.UInt32BitsToSingle(0xBF800000);

	/// <summary>
	/// The draw-end slot <c>0x006112E0</c> (vtable slot 7): restores the ambient color (<c>0x00AF0370..0x00AF037C</c>) from
	/// <c>0x00AAB508..0x00AAB514</c>, the render states <c>0x00AF0360</c>/<c>0x00AF0364</c> from <c>0x00AAB504</c>/<c>0x00AAB500</c>
	/// and the lighting flags <c>0x00AF034C</c> from <c>0x00AAB518</c>, as saved by the draw-begin slot <c>0x00611264</c>.
	/// </summary>
	/// <param name="memory">Native memory holding the render globals and their save cells.</param>
	[Original(0x006112E0)]
	public static void RestoreRenderState(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		const uint ambientAlpha = 0x00AF0370, ambientRed = 0x00AF0374, ambientGreen = 0x00AF0378, ambientBlue = 0x00AF037C;
		const uint renderStateA = 0x00AF0360, renderStateB = 0x00AF0364, lightingFlags = 0x00AF034C;
		const uint savedAlpha = 0x00AAB508, savedRed = 0x00AAB50C, savedGreen = 0x00AAB510, savedBlue = 0x00AAB514;
		const uint savedStateA = 0x00AAB504, savedStateB = 0x00AAB500, savedFlags = 0x00AAB518;
		memory.WriteUInt32(ambientAlpha, memory.ReadUInt32(savedAlpha));
		memory.WriteUInt32(ambientRed, memory.ReadUInt32(savedRed));
		memory.WriteUInt32(ambientGreen, memory.ReadUInt32(savedGreen));
		memory.WriteUInt32(ambientBlue, memory.ReadUInt32(savedBlue));
		memory.WriteUInt32(renderStateA, memory.ReadUInt32(savedStateA));
		memory.WriteUInt32(renderStateB, memory.ReadUInt32(savedStateB));
		memory.WriteUInt32(lightingFlags, memory.ReadUInt32(savedFlags));
	}

	/// <summary>
	/// <c>0x0061132C</c>: one fade step. While the camera is inside the radius (+0x18 is 0) the alpha at +4 rises by
	/// <see cref="FadeAlphaStep"/> and is capped at <see cref="FadeAlphaCeiling"/> (a NaN stays); otherwise it falls by
	/// the same step and anything not at or above <see cref="FadeAlphaFloor"/> (a NaN included) becomes the floor.
	/// </summary>
	/// <param name="instance">The fade object.</param>
	[Original(0x0061132C)]
	public static void StepFade(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		float alpha = ReadFadeSingle(instance, FadeAlphaOffset);
		float next;
		if (ReadFadeWord(instance, FadeOutsideOffset) == 0)
		{
			next = alpha + FadeAlphaStep;
			if (next > FadeAlphaCeiling)
			{
				next = FadeAlphaCeiling;
			}
		}
		else
		{
			next = alpha - FadeAlphaStep;
			if (!(next >= FadeAlphaFloor))
			{
				next = FadeAlphaFloor;
			}
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(FadeAlphaOffset), BitConverter.SingleToInt32Bits(next));
	}

	/// <summary>
	/// <c>0x00611374</c>: returns <c>0</c> when the build mode (<see cref="SystemSave.BuildMode"/>, <c>0x006DC358</c>) is 1,
	/// otherwise <c>1</c> while the alpha at +4 is below zero or NaN (the overlay is still visible) and <c>0</c> once it is
	/// zero or above.
	/// </summary>
	/// <param name="instance">The fade object.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x00611374)]
	public static uint IsFading(byte[] instance)
	{
		ArgumentNullException.ThrowIfNull(instance);
		if (SystemSave.BuildMode() == 1)
		{
			return 0;
		}
		return !(ReadFadeSingle(instance, FadeAlphaOffset) >= 0.0f) ? 1u : 0u;
	}

	/// <summary>
	/// <c>0x006113A0</c> (thiscall, ret 4): returns <c>1</c> when the build mode (<c>0x006DC358</c>) is 1. Otherwise compares
	/// the square of the radius at +0x1C with the planar (XZ) squared distance (<c>0x0078EA50</c>) between the field
	/// camera's point (+0x178 of the camera at <c>0x00A48A54</c>) and the argument point: stores <c>0</c> at +0x18 when the
	/// squared radius is greater (inside), else <c>1</c> (outside, also when unordered), and returns <c>1</c> while the alpha
	/// at +4 is above -1 (<c>0x0092FD24</c>), else <c>0</c>.
	/// </summary>
	/// <param name="instance">The fade object.</param>
	/// <param name="cameraPoint">The vector at +0x178 of the field camera held at <c>0x00A48A54</c>.</param>
	/// <param name="point">The vector the stack argument points at.</param>
	/// <returns>The original's <c>eax</c>.</returns>
	[Original(0x006113A0)]
	public static uint UpdateRange(byte[] instance, Vector3 cameraPoint, Vector3 point)
	{
		ArgumentNullException.ThrowIfNull(instance);
		if (SystemSave.BuildMode() == 1)
		{
			return 1;
		}
		double distance = StageCellVisibility.PlanarDistanceSquaredXZ(cameraPoint, point);
		double radius = ReadFadeSingle(instance, FadeRadiusOffset);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(FadeOutsideOffset), radius * radius > distance ? 0u : 1u);
		return ReadFadeSingle(instance, FadeAlphaOffset) > FadeAlphaFloor ? 1u : 0u;
	}

	/// <summary>
	/// <c>0x00611408</c>: marks the camera as outside (+0x18 = 1), sets the radius at +0x1C to 300 and tail-calls the
	/// object's virtual at vtable +0xC.
	/// </summary>
	/// <param name="instance">The fade object.</param>
	/// <param name="refresh">The virtual at vtable +0xC (thiscall, no arguments); returns its <c>eax</c>.</param>
	/// <returns>The virtual's <c>eax</c> (the original's <c>eax</c>).</returns>
	[Original(0x00611408)]
	public static uint ResetRange(byte[] instance, Func<byte[], uint> refresh)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(refresh);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(FadeOutsideOffset), 1);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(FadeRadiusOffset), DefaultFadeRadiusBits);
		return refresh(instance);
	}

	private static uint ReadFadeWord(byte[] instance, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(offset));

	private static float ReadFadeSingle(byte[] instance, int offset) =>
		BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(offset)));
}
