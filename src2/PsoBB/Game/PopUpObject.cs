using System.Buffers.Binary;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The callees of the pop-up map objects built on the shared object base 0x005E959C.</summary>
public interface IPopUpObjectHost
{
	/// <summary>0x005E959C: the object base constructor (thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="manager">The first argument, the object manager.</param>
	/// <param name="argument">The second argument, the spawn argument.</param>
	void ConstructBase(byte[] instance, uint manager, uint argument);

	/// <summary>0x005E61C8: the object base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(byte[] instance);

	/// <summary>0x005C2F74: frees the object's memory.</summary>
	/// <param name="instance">The object.</param>
	void Free(byte[] instance);

	/// <summary>0x005CABA4: allocates <paramref name="size"/> bytes.</summary>
	/// <param name="size">The number of bytes.</param>
	/// <returns>The allocation, or <c>0</c> when it failed.</returns>
	uint Allocate(int size);

	/// <summary>Resolves an allocation to the object's bytes.</summary>
	/// <param name="address">The allocation.</param>
	/// <returns>The object's bytes.</returns>
	byte[] Resolve(uint address);

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="offset"/> of the object (<c>ecx</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="offset">The offset of the translation vector.</param>
	void Translate(byte[] instance, int offset);

	/// <summary>0x00831290: scales the matrix stack head by the vector at <paramref name="offset"/> of the object (<c>ecx</c>).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="offset">The offset of the scale vector.</param>
	void Scale(byte[] instance, int offset);

	/// <summary>0x005E7534: writes the object's world position into a 12-byte buffer (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="position">The 12-byte buffer.</param>
	void ComputePosition(byte[] instance, byte[] position);

	/// <summary>0x0050B510: spawns the effect <paramref name="kind"/> at a position (cdecl).</summary>
	/// <param name="position">The 12-byte position.</param>
	/// <param name="kind">The effect kind.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	uint SpawnEffect(byte[] position, int kind);

	/// <summary>0x005FEC70: attaches an effect to the object (cdecl, five arguments).</summary>
	/// <param name="manager">The object manager.</param>
	/// <param name="instance">The object.</param>
	/// <param name="kind">The effect kind.</param>
	/// <param name="direction">Three floats: a direction.</param>
	/// <param name="rotation">Three 32-bit turn angles.</param>
	void AttachEffect(uint manager, byte[] instance, int kind, byte[] direction, byte[] rotation);
}

/// <summary>Globals the pop-up map objects read.</summary>
public static partial class MapObjectGlobals
{
	/// <summary>Gets or sets the object manager at <c>0x00ACA36C</c> that the factories and the effect attachment pass on.</summary>
	[OriginalGlobal(0x00ACA36C)]
	public static uint ObjectManager { get; set; }

	/// <summary>Gets or sets the current render pass at <c>0x00A8D84C</c> (1 translates, 2 scales in the render steps).</summary>
	[OriginalGlobal(0x00A8D84C)]
	public static int RenderPass { get; set; }
}

/// <summary>
/// The pop-up motion the 0xB1D2A0 (<see cref="ToggleScaleObject"/>) and 0xB1D400 (<see cref="PopUpObject"/>) map objects
/// share: a trigger sets the state to 2 (rising) and spawns effect 9 at the object; rising adds a step to a height until it
/// reaches the peak (state 3); state 3 attaches an effect along the object's heading and turns to 1 (falling); falling
/// subtracts the step until the height is no longer above zero (state 0).
/// </summary>
public static class PopUpMotion
{
	/// <summary>The resting state.</summary>
	public const int Resting = 0;

	/// <summary>The falling state.</summary>
	public const int Falling = 1;

	/// <summary>The rising state.</summary>
	public const int Rising = 2;

	/// <summary>The peak state, which attaches the effect.</summary>
	public const int Peak = 3;

	/// <summary>The offset of the pointer to the transform record whose +0x60 is the heading.</summary>
	public const int TransformOffset = 0xF8;

	/// <summary>The offset of the heading in the transform record.</summary>
	public const int HeadingOffset = 0x60;

	/// <summary>The effect kind the triggers spawn.</summary>
	public const int TriggerEffect = 9;

	/// <summary>
	/// The per-frame update: steps the height at <paramref name="heightOffset"/> according to the state at
	/// <paramref name="stateOffset"/> (comparisons on the unrounded sum, as the x87 code does).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="stateOffset">The offset of the state.</param>
	/// <param name="heightOffset">The offset of the height (float).</param>
	/// <param name="stepBits">The raw bits of the step per frame.</param>
	/// <param name="peakBits">The raw bits of the peak height.</param>
	/// <param name="attachKind">The kind passed to the effect attachment.</param>
	/// <param name="memory">Memory that holds the transform record.</param>
	/// <param name="host">The callees.</param>
	public static void Update(byte[] instance, int stateOffset, int heightOffset, int stepBits, int peakBits, int attachKind, INativeMemory memory, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		float step = BitConverter.Int32BitsToSingle(stepBits);
		int state = BinaryPrimitives.ReadInt32LittleEndian(instance.AsSpan(stateOffset));
		switch (state)
		{
			case Falling:
			{
				double height = (double)ReadSingle(instance, heightOffset) - step;
				if (height > 0.0)
				{
					WriteSingle(instance, heightOffset, (float)height);
				}
				else
				{
					BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(stateOffset), Resting);
					BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(heightOffset), 0);
				}
				break;
			}
			case Rising:
			{
				double height = (double)step + ReadSingle(instance, heightOffset);
				if (!(height >= BitConverter.Int32BitsToSingle(peakBits)))
				{
					WriteSingle(instance, heightOffset, (float)height);
				}
				else
				{
					BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(stateOffset), Peak);
					BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(heightOffset), peakBits);
				}
				break;
			}
			case Peak:
			{
				BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(stateOffset), Falling);
				int angle = unchecked(ReadHeading(instance, memory) - 0x4000);
				byte[] direction = new byte[12];
				WriteSingle(direction, 0, (float)FixedPointTrigonometry.Sine(angle));
				BinaryPrimitives.WriteInt32LittleEndian(direction.AsSpan(4), 0x3F800000);
				WriteSingle(direction, 8, (float)FixedPointTrigonometry.Cosine(angle));
				byte[] rotation = new byte[12];
				BinaryPrimitives.WriteInt32LittleEndian(rotation, 0x4000);
				BinaryPrimitives.WriteInt32LittleEndian(rotation.AsSpan(4), ReadHeading(instance, memory));
				host.AttachEffect(MapObjectGlobals.ObjectManager, instance, attachKind, direction, rotation);
				break;
			}
		}
	}

	/// <summary>
	/// The trigger: sets the state at <paramref name="stateOffset"/> to <see cref="Rising"/>, reads the object's world
	/// position (0x5E7534) and spawns effect <see cref="TriggerEffect"/> there (0x50B510).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="stateOffset">The offset of the state.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The spawn's result (the original's <c>eax</c>).</returns>
	public static uint Trigger(byte[] instance, int stateOffset, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(stateOffset), Rising);
		byte[] position = new byte[12];
		host.ComputePosition(instance, position);
		return host.SpawnEffect(position, TriggerEffect);
	}

	/// <summary>
	/// The factory shape: returns <c>0</c> when <paramref name="argument"/> is zero or the allocation (0x5CABA4) fails,
	/// otherwise constructs the object with <see cref="MapObjectGlobals.ObjectManager"/> and returns it.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="size">The object size.</param>
	/// <param name="construct">The constructor (object, manager, argument).</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or <c>0</c>.</returns>
	public static uint Create(uint argument, int size, Action<byte[], uint, uint> construct, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(construct);
		ArgumentNullException.ThrowIfNull(host);
		if (argument == 0)
			return 0;
		uint address = host.Allocate(size);
		if (address == 0)
			return 0;
		construct(host.Resolve(address), MapObjectGlobals.ObjectManager, argument);
		return address;
	}

	/// <summary>
	/// The constructor head both objects share: base constructor (0x5E959C), the class vtable, +0x238 and +0x240 cleared,
	/// the callback at +0x234 set to <c>0x005CF288</c>.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="manager">The object manager.</param>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="vtable">The class vtable.</param>
	/// <param name="host">The callees.</param>
	public static void ConstructHead(byte[] instance, uint manager, uint argument, uint vtable, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, manager, argument);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, vtable);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x238), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(0x240), 0);
		BinaryPrimitives.WriteUInt32LittleEndian(instance.AsSpan(CallbackOffset), Callback);
	}

	/// <summary>The offset of the callback the constructors set.</summary>
	public const int CallbackOffset = 0x234;

	/// <summary>The callback the constructors store at <see cref="CallbackOffset"/>.</summary>
	public const uint Callback = 0x005CF288;

	/// <summary>The offset of the float both constructors set to 20.0.</summary>
	public const int ReachOffset = 0x208;

	/// <summary>The raw bits of 20.0f, stored at <see cref="ReachOffset"/>.</summary>
	public const int ReachBits = 0x41A00000;

	private static int ReadHeading(byte[] instance, INativeMemory memory) =>
		(int)memory.ReadUInt32(BinaryPrimitives.ReadUInt32LittleEndian(instance.AsSpan(TransformOffset)) + HeadingOffset);

	private static float ReadSingle(byte[] bytes, int offset) =>
		BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset)));

	private static void WriteSingle(byte[] bytes, int offset, float value) =>
		BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset), BitConverter.SingleToInt32Bits(value));
}

/// <summary>
/// The 0x250-byte map object whose vtable is <c>0xB1D400</c> (constructed by 0x00602380 on top of the shared object base
/// 0x005E959C). A trigger makes it pop up: +0x240 is the <see cref="PopUpMotion"/> state and +0x244..+0x24C a translation
/// vector whose Y component (+0x248) rises by 0.9 per frame to 2.7, attaches effect 2 and falls back to 0; its render
/// step translates by the vector.
/// </summary>
public static class PopUpObject
{
	/// <summary>The vtable written at +0 by the constructor and the destructor.</summary>
	public const uint Vtable = 0x00B1D400;

	/// <summary>The object size the factory allocates.</summary>
	public const int Size = 0x250;

	/// <summary>The offset of the motion state.</summary>
	public const int StateOffset = 0x240;

	/// <summary>The offset of the translation vector (three floats).</summary>
	public const int TranslationOffset = 0x244;

	/// <summary>The offset of the translation's Y component, the pop-up height.</summary>
	public const int HeightOffset = 0x248;

	/// <summary>The raw bits of the height step per frame, 0.9f (<c>[0x0092E244]</c>).</summary>
	public const int StepBits = 0x3F666667;

	/// <summary>The raw bits of the peak height, 2.7f (<c>[0x0092E240]</c>).</summary>
	public const int PeakBits = 0x402CCCCD;

	/// <summary>The kind passed to the effect attachment at the peak.</summary>
	public const int AttachKind = 2;

	/// <summary>
	/// The 0x00602198 update (vtable slot 55): <see cref="PopUpMotion.Update"/> on +0x240/+0x248 with a 0.9 step,
	/// a 2.7 peak and attachment kind 2.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="memory">Memory that holds the transform record at +0xF8.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602198)]
	public static void Update(byte[] instance, INativeMemory memory, IPopUpObjectHost host) =>
		PopUpMotion.Update(instance, StateOffset, HeightOffset, StepBits, PeakBits, AttachKind, memory, host);

	/// <summary>The 0x006022AC trigger (vtable slot 51): see <see cref="PopUpMotion.Trigger"/>.</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The spawn's result (the original's <c>eax</c>).</returns>
	[Original(0x006022AC)]
	public static uint Trigger(byte[] instance, IPopUpObjectHost host) => PopUpMotion.Trigger(instance, StateOffset, host);

	/// <summary>The 0x006022D4 render step (vtable slot 61): in render pass 1, translates by the vector at +0x244 (0x82D838).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006022D4)]
	public static void Render(byte[] instance, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		if (MapObjectGlobals.RenderPass == 1)
			host.Translate(instance, TranslationOffset);
	}

	/// <summary>
	/// The 0x006022EC factory: see <see cref="PopUpMotion.Create"/> with <see cref="Size"/> and <see cref="Construct"/>.
	/// </summary>
	/// <param name="argument">The spawn argument.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object, or <c>0</c>.</returns>
	[Original(0x006022EC)]
	public static uint Create(uint argument, IPopUpObjectHost host) =>
		PopUpMotion.Create(argument, Size, (instance, manager, value) => Construct(instance, manager, value, host), host);

	/// <summary>
	/// The 0x00602380 constructor: <see cref="PopUpMotion.ConstructHead"/> with <see cref="Vtable"/>, +0x208 = 20.0f
	/// and the translation vector cleared.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="manager">The first stack argument, the object manager.</param>
	/// <param name="argument">The second stack argument.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602380)]
	public static void Construct(byte[] instance, uint manager, uint argument, IPopUpObjectHost host)
	{
		PopUpMotion.ConstructHead(instance, manager, argument, Vtable, host);
		BinaryPrimitives.WriteInt32LittleEndian(instance.AsSpan(PopUpMotion.ReachOffset), PopUpMotion.ReachBits);
		instance.AsSpan(TranslationOffset, 12).Clear();
	}

	/// <summary>The 0x00602148 destructor: restores <see cref="Vtable"/> and runs the object base destructor (0x5E61C8).</summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602148)]
	public static void Destroy(byte[] instance, IPopUpObjectHost host)
	{
		ArgumentNullException.ThrowIfNull(instance);
		ArgumentNullException.ThrowIfNull(host);
		BinaryPrimitives.WriteUInt32LittleEndian(instance, Vtable);
		host.DestroyBase(instance);
	}

	/// <summary>
	/// The 0x00602124 deleting destructor (vtable slot 0): runs <see cref="Destroy"/> and frees the object (0x5C2F74)
	/// when bit 0 of <paramref name="flags"/> is set.
	/// </summary>
	/// <param name="instance">The object's bytes.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00602124)]
	public static void DeletingDestroy(byte[] instance, uint flags, IPopUpObjectHost host)
	{
		Destroy(instance, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}
}
