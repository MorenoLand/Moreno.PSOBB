using System.Buffers.Binary;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The map object whose vtable is <c>0xB1D2A0</c> (constructed by 0x00602080 on top of the shared object base
/// 0x005E959C). +0x240 is an on/off state and +0x244..+0x24C a scale vector (its render step 0x00601FC4
/// translates by +0x254 and scales by +0x244). Switched off, the scale is 1e-5 (practically invisible);
/// switched on, it is 1.0. A trigger also makes it pop up (see <see cref="PopUpMotion"/>).
/// </summary>
public static class ToggleScaleObject
{
	/// <summary>The vtable written at +0 by the constructor.</summary>
	public const uint Vtable = 0x00B1D2A0;

	/// <summary>The offset of the on/off state (0 off, 1 on).</summary>
	public const int StateOffset = 0x240;

	/// <summary>The offset of the scale vector's X component (float).</summary>
	public const int ScaleXOffset = 0x244;

	/// <summary>The offset of the scale vector's Y component (float).</summary>
	public const int ScaleYOffset = 0x248;

	/// <summary>The offset of the scale vector's Z component (float).</summary>
	public const int ScaleZOffset = 0x24C;

	/// <summary>The raw bits of 1.0f, the switched-on scale.</summary>
	public const int ShownScaleBits = 0x3F800000;

	/// <summary>The raw bits of 1e-5f, the switched-off scale.</summary>
	public const int HiddenScaleBits = 0x3727C5AC;

	/// <summary>
	/// The 0x00601F28 handler (vtable slot 12): when the state is 0, sets it to 1 and all three scale
	/// components to 1.0f; any other state is left untouched.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x260).</param>
	[Original(0x00601F28)]
	public static void Activate(Span<byte> instance)
	{
		if (BinaryPrimitives.ReadInt32LittleEndian(instance[StateOffset..]) != 0)
		{
			return;
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleZOffset..], ShownScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[StateOffset..], 1);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleYOffset..], ShownScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleXOffset..], ShownScaleBits);
	}

	/// <summary>
	/// The 0x00601F60 handler (vtable slot 13): when the state is 1, sets it to 0 and all three scale
	/// components to 1e-5f; any other state is left untouched.
	/// </summary>
	/// <param name="instance">The object's bytes (at least 0x260).</param>
	[Original(0x00601F60)]
	public static void Deactivate(Span<byte> instance)
	{
		if (BinaryPrimitives.ReadInt32LittleEndian(instance[StateOffset..]) != 1)
		{
			return;
		}
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleZOffset..], HiddenScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[StateOffset..], 0);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleYOffset..], HiddenScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance[ScaleXOffset..], HiddenScaleBits);
	}

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x260;

	/// <summary>The offset of the pop-up motion state (see <see cref="PopUpMotion"/>).</summary>
	public const int MotionStateOffset = 0x250;

	/// <summary>The offset of the translation vector (three floats).</summary>
	public const int TranslationOffset = 0x254;

	/// <summary>The offset of the translation's Y component, the pop-up height.</summary>
	public const int HeightOffset = 0x258;

	/// <summary>The raw bits of the height step per frame, 0.46666667f (<c>[0x0092E220]</c>).</summary>
	public const int StepBits = 0x3EEEEEEF;

	/// <summary>The raw bits of the peak height, 1.4f (<c>[0x0092E21C]</c>).</summary>
	public const int PeakBits = 0x3FB33333;

	/// <summary>The kind passed to the effect attachment at the peak.</summary>
	public const int AttachKind = 3;

	/// <summary>
	/// The 0x00601E14 update (vtable slot 55): <see cref="PopUpMotion.Update"/> on +0x250/+0x258 with a 0.46666667 step,
	/// a 1.4 peak and attachment kind 3.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="memory">Memory that holds the transform record at +0xF8.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601E14)]
	public static void Update(byte[] instance, INativeMemory memory, IPopUpObjectHost host) =>
		PopUpMotion.Update(instance, MotionStateOffset, HeightOffset, StepBits, PeakBits, AttachKind, memory, host);

	/// <summary>The 0x00601F9C trigger (vtable slot 51): see <see cref="PopUpMotion.Trigger"/> on the state at +0x250.</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The spawn's result (the original's <c>eax</c>).</returns>
	[Original(0x00601F9C)]
	public static uint Trigger(byte[] instance, IPopUpObjectHost host) => PopUpMotion.Trigger(instance, MotionStateOffset, host);

	/// <summary>
	/// The 0x00601FC4 render step (vtable slot 61): in render pass 1 translates by the vector at +0x254 (0x82D838), in
	/// render pass 2 scales by the vector at +0x244 (0x831290).
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601FC4)]
	public static void Render(byte[] instance, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		switch (MapObjectGlobals.RenderPass)
		{
			case 1:
				host.Translate(instance, TranslationOffset);
				break;
			case 2:
				host.Scale(instance, ScaleXOffset);
				break;
		}
	}

	/// <summary>
	/// The 0x00601FEC factory: see <see cref="PopUpMotion.Create"/> with <see cref="Size"/> and <see cref="Construct"/>.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or <c>0</c>.</returns>
	[Original(0x00601FEC)]
	public static uint Create(uint argument, IPopUpObjectHost host) =>
		PopUpMotion.Create(argument, Size, (instance, manager, value) => Construct(instance, manager, value, host), host);

	/// <summary>
	/// The 0x00602080 constructor: <see cref="PopUpMotion.ConstructHead"/> with <see cref="Vtable"/> (which also switches
	/// it off: +0x240 = 0), the motion state cleared, +0x208 = 20.0f, the scale set to 1e-5 and the translation cleared.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="manager">The first stack argument, the object manager.</param>
	/// <param name="argument">The second stack argument.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602080)]
	public static void Construct(byte[] instance, uint manager, uint argument, IPopUpObjectHost host)
	{
		PopUpMotion.ConstructHead(instance, manager, argument, Vtable, host);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(MotionStateOffset), 0);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(PopUpMotion.ReachOffset), PopUpMotion.ReachBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleZOffset), HiddenScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleYOffset), HiddenScaleBits);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(ScaleXOffset), HiddenScaleBits);
		instance.AsSpan(TranslationOffset, 12).Clear();
	}

	/// <summary>The 0x00601DC4 destructor: restores <see cref="Vtable"/> and runs the base destructor (0x005E61C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601DC4)]
	public static void Destroy(byte[] instance, ITriggeredMapObjectHost host) => TriggeredMapObjects.Destroy(instance, Vtable, host);

	/// <summary>The 0x00601DA0 deleting destructor: <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00601DA0)]
	public static void DeletingDestroy(byte[] instance, uint flags, ITriggeredMapObjectHost host) =>
		TriggeredMapObjects.DeletingDestroy(instance, flags, Vtable, host);
}
