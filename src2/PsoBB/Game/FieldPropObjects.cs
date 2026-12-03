using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the field prop objects (<see cref="FieldPropObjects"/>) at <c>0x0064835C..0x006493F0</c>.</summary>
public interface IFieldPropHost : INativeObjectHost
{
	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007BA33C: copies a spawn record into the field entity (thiscall, one argument, ret 4).</summary>
	void ApplySpawnRecord(uint instance, uint spawn);

	/// <summary>0x007B4B48: the collider-carrying field entity base constructor, given the parent (thiscall, one argument, ret 4).</summary>
	void ConstructColliderEntityBase(uint instance, uint parent);

	/// <summary>0x007B9A88: installs <paramref name="count"/> collider entries read from a record the caller built (thiscall, table and count on the stack, ret 8).</summary>
	void InitializeColliders(uint instance, ReadOnlySpan<uint> entry, uint count);

	/// <summary>0x007B4F54: registers the field entity with the entity list (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x00509590: builds a collision effect handle at a position (cdecl, position and size); returns the handle.</summary>
	uint CreateCollisionHandle(ReadOnlySpan<float> position, uint size);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in call order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082E1E8: draws a model (cdecl, one argument).</summary>
	void DrawModel(uint model);

	/// <summary>0x00831758: draws the model in <c>ecx</c> (thiscall).</summary>
	void DrawModelObject(uint model);

	/// <summary>0x0083046C: draws a model posed by a motion at a frame (cdecl, model, motion and raw float frame).</summary>
	void DrawMotionModel(uint model, uint motion, uint frame);

	/// <summary>0x0052DDAC: selects a sprite frame on the sprite object in <c>ecx</c> (thiscall, two arguments, ret 8).</summary>
	void SetSpriteFrame(uint sprite, uint first, uint second);

	/// <summary>0x00520D18: draws a ground mark (cdecl, position, direction, raw float yaw and scale vectors).</summary>
	void DrawGroundMark(ReadOnlySpan<float> position, ReadOnlySpan<float> direction, uint yaw, ReadOnlySpan<float> scale);

	/// <summary>0x0061CDB0: the no-op the original calls with an id and a debug text (cdecl, two arguments).</summary>
	void NoteDebug(uint id, uint text);

	/// <summary>0x0061CDB0: the no-op the original calls with two object fields, a three-float vector and a colour (cdecl, four arguments).</summary>
	void StartEffect(uint position, uint velocity, ReadOnlySpan<float> vector, ReadOnlySpan<float> colour);

	/// <summary>0x0064948C: tells whether the emitter may count down (thiscall, no arguments); non-zero when it may.</summary>
	uint IsEmitterActive(uint instance);

	/// <summary>0x0082F9C4: subtracts the vector at <paramref name="other"/> (<c>edx</c>) from the vector in <c>ecx</c>, in place.</summary>
	void SubtractVector(Span<float> vector, uint other);

	/// <summary>0x00782868: normalizes a vector in place (cdecl, one argument) and returns its length in st0.</summary>
	float NormalizeVector(Span<float> vector);

	/// <summary>0x0082F9E0: the dot product of the vector in <c>ecx</c> and the vector at <paramref name="other"/> (<c>edx</c>), returned in st0.</summary>
	float DotProduct(ReadOnlySpan<float> vector, uint other);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0050981C: starts a tracked sound at a position (cdecl, position, sound and flags); returns its handle or zero.</summary>
	uint StartTrackedSound(uint position, uint sound, uint flags);

	/// <summary>0x00508DB8: moves a tracked sound to a position (thiscall on the handle, one argument, ret 4).</summary>
	void MoveTrackedSound(uint handle, uint position);

	/// <summary>0x0050B7A4: plays a one-shot sound at a position (cdecl, position, sound and flags).</summary>
	void PlaySound(uint position, uint sound, uint flags);

	/// <summary>0x0050BD5C: plays a one-shot sound at a position with a three-int parameter record (cdecl, position, record, sound and flags).</summary>
	void PlaySoundWithParameters(uint position, ReadOnlySpan<int> parameters, uint sound, uint flags);
}

/// <summary>
/// The model props and sound cues of the field (vtables <c>0x00B2FEE8</c>, <c>0x00B2FF14</c>, <c>0x00B2FF40</c>, <c>0x00B2FF70</c>, <c>0x00B2FFA4</c>,
/// <c>0x00B2FFD0</c> and <c>0x00B30000</c>): static, spinning, looping, clip-driven and scrolling model props, the sound cue emitter and its cue.
/// </summary>
public static class FieldPropObjects
{
	/// <summary>The vtable of the static model prop.</summary>
	public const uint StaticVtable = 0x00B2FEE8;

	/// <summary>The vtable of the spinning model prop.</summary>
	public const uint SpinningVtable = 0x00B2FF14;

	/// <summary>The vtable the collider-carrying props store while they construct.</summary>
	public const uint ColliderBaseVtable = 0x00B2FE28;

	/// <summary>The vtable of the looping model prop.</summary>
	public const uint LoopingVtable = 0x00B2FF40;

	/// <summary>The vtable of the clip-driven model prop.</summary>
	public const uint ClipVtable = 0x00B2FF70;

	/// <summary>The vtable of the scrolling model prop.</summary>
	public const uint ScrollingVtable = 0x00B2FFA4;

	/// <summary>The vtable of the sound cue emitter.</summary>
	public const uint EmitterVtable = 0x00B2FFD0;

	/// <summary>The vtable of the sound cue.</summary>
	public const uint CueVtable = 0x00B30000;

	/// <summary>The type name globals the constructors store at +4 (static, spinning, looping, clip, scrolling, emitter, cue).</summary>
	public const uint StaticTypeGlobal = 0x009C7140, SpinningTypeGlobal = 0x009C7144, LoopingTypeGlobal = 0x009C7148, ClipTypeGlobal = 0x009C714C,
		ScrollingTypeGlobal = 0x009C7150, EmitterTypeGlobal = 0x009C7154, CueTypeGlobal = 0x009C7158;

	/// <summary>The global the factories read the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The archive and texture list globals of the static model prop.</summary>
	public const uint StaticArchiveGlobal = 0x00A8F4BC, StaticTexturesGlobal = 0x00A8F4A4;

	/// <summary>The archive and texture list globals of the spinning model prop.</summary>
	public const uint SpinningArchiveGlobal = 0x00A8F4C0, SpinningTexturesGlobal = 0x00A8F4A8;

	/// <summary>The table of archives the looping and clip props index with their model index (+0xAC).</summary>
	public const uint ArchiveTable = 0x00A8F4B4;

	/// <summary>The texture list of the looping prop, of the clip prop, and the sprite object the looping prop selects frames on.</summary>
	public const uint LoopingTexturesGlobal = 0x00A8F4AC, ClipTexturesGlobal = 0x00A8F4B0, LoopingSpriteGlobal = 0x00A8F498;

	/// <summary>The scrolling prop's archive, texture list, sprite object and the two models it draws.</summary>
	public const uint ScrollingArchiveGlobal = 0x00A8F494, ScrollingTexturesGlobal = 0x00A8F488, ScrollingSpriteGlobal = 0x00A8F484,
		ScrollingFirstModelGlobal = 0x00A8F490, ScrollingSecondModelGlobal = 0x00A8F48C;

	/// <summary>The camera pointer (its +0x178 is the eye position) and the view direction the emitter tests against.</summary>
	public const uint CameraGlobal = 0x00A48A54, ViewDirection = 0x00A4878C;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	private const uint ModelIndex = 0xAC;
	private const uint Frame = 0xB0;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	private static bool DrawCheck(uint instance, uint first, uint second, INativeMemory memory, IFieldPropHost host) =>
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot), [first, second]) != 0;

	private static uint Create(int size, Func<uint, uint, uint, uint> construct, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		uint block = host.Allocate(size);
		if (block == 0)
			return 0;
		construct(block, memory.ReadUInt32(ParentGlobal), spawn);
		return block;
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The static and the spinning model props.

	/// <summary>The 0x0064835C constructor of the static model prop (thiscall, parent and spawn record, ret 8): runs the field entity constructor, stores the vtable and type name and applies the spawn record. Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0064835C)]
	public static uint ConstructStaticModelProp(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, StaticVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(StaticTypeGlobal));
		host.ApplySpawnRecord(instance, spawn);
		return instance;
	}

	/// <summary>The 0x006483CC draw of the static model prop: when its archive is loaded and the draw check passes, draws the archive's model at the prop's position and yaw.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006483CC)]
	public static void DrawStaticModelProp(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		uint archive = memory.ReadUInt32(StaticArchiveGlobal);
		if (archive == 0)
			return;
		if (!DrawCheck(instance, 0x43C80000, 0x41A00000, memory, host))
			return;
		host.BindTextures(memory.ReadUInt32(StaticTexturesGlobal));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 0x58));
		host.PopMatrix();
	}

	/// <summary>The 0x006484A8 constructor of the spinning model prop (thiscall, parent and spawn record, ret 8): like <see cref="ConstructStaticModelProp"/> with the spinning vtable and type name.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006484A8)]
	public static uint ConstructSpinningModelProp(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, SpinningVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SpinningTypeGlobal));
		host.ApplySpawnRecord(instance, spawn);
		return instance;
	}

	/// <summary>The 0x00648518 update of the spinning model prop: when its archive is loaded, adds 0x40 to the yaw (+0x60).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00648518)]
	public static void UpdateSpinningModelProp(uint instance, INativeMemory memory)
	{
		if (memory.ReadUInt32(SpinningArchiveGlobal) != 0)
			memory.WriteUInt32(instance + 0x60, memory.ReadUInt32(instance + 0x60) + 0x40);
	}

	/// <summary>The 0x0064852C draw of the spinning model prop: when its archive is loaded and the draw check passes, draws the archive's model at the prop's position and yaw.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064852C)]
	public static void DrawSpinningModelProp(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		uint archive = memory.ReadUInt32(SpinningArchiveGlobal);
		if (archive == 0)
			return;
		if (!DrawCheck(instance, 0x44480000, 0x42A00000, memory, host))
			return;
		host.BindTextures(memory.ReadUInt32(SpinningTexturesGlobal));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModelObject(memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8));
		host.PopMatrix();
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The looping and the clip-driven model props.

	/// <summary>The animation frame wrap shared by both props: keeps the frame while the last frame index (count - 1, as an unsigned value) is above it, else subtracts the last frame index. The frame is summed and compared as a double and stored as a float.</summary>
	private static void StoreWrappedFrame(INativeMemory memory, uint instance, double frame, uint count)
	{
		int last = unchecked((int)count - 1);
		double maximum = last + (last < 0 ? 4294967296.0 : 0.0);
		WriteSingle(memory, instance + Frame, maximum > frame ? (float)frame : (float)(frame - maximum));
	}

	private static uint ArchiveOf(uint instance, INativeMemory memory) =>
		memory.ReadUInt32(unchecked(ArchiveTable + memory.ReadUInt32(instance + ModelIndex) * 4));

	/// <summary>The 0x0064858C factory (cdecl, one argument): allocates 0xBC bytes and, when that works, runs <see cref="ConstructLoopingModelProp"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x0064858C)]
	public static uint CreateLoopingModelProp(uint spawn, INativeMemory memory, IFieldPropHost host) =>
		Create(0xBC, (block, parent, record) => ConstructLoopingModelProp(block, parent, record, memory, host), spawn, memory, host);

	/// <summary>
	/// The 0x00648608 constructor of the looping model prop (thiscall, parent and spawn record, ret 8): builds the collider entity (model index 4),
	/// installs one sphere collider when the archive is loaded, and creates a collision handle above the prop. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00648608)]
	public static uint ConstructLoopingModelProp(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructColliderEntityBase(instance, parent);
		memory.WriteUInt32(instance, ColliderBaseVtable);
		host.ApplySpawnRecord(instance, spawn);
		memory.WriteUInt32(instance + ModelIndex, 4);
		if (memory.ReadUInt32(unchecked(ArchiveTable + 4 * 4)) != 0)
		{
			host.InitializeColliders(instance, [0, 0, 0, 0x41B80000, 0, 0, 0x00010003, 0, 0, 0, 0], 1);
			host.RegisterEntity(instance);
		}
		else
			memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + Frame, 0);
		uint index = memory.ReadUInt32(instance + ModelIndex);
		memory.WriteUInt32(instance, LoopingVtable);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(LoopingTypeGlobal));
		if (memory.ReadUInt32(unchecked(ArchiveTable + index * 4)) != 0)
		{
			Span<float> position = [ReadSingle(memory, instance + 0x38), 0, ReadSingle(memory, instance + 0x40)];
			position[1] = (float)((double)F(0x41A00000) + ReadSingle(memory, instance + 0x3C));
			memory.WriteUInt32(instance + 0xB8, host.CreateCollisionHandle(position, 0x90));
		}
		else
			memory.WriteUInt32(instance + 0xB8, 0);
		return instance;
	}

	/// <summary>The 0x00648788 update of the looping model prop: advances the animation frame by 0.3 with the wrap (when its archive is loaded) and the 0..254 counter (+0xB4) by 2.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00648788)]
	public static void UpdateLoopingModelProp(uint instance, INativeMemory memory)
	{
		uint archive = ArchiveOf(instance, memory);
		if (archive == 0)
			return;
		uint count = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4) + 4);
		StoreWrappedFrame(memory, instance, (double)F(0x3E99999A) + ReadSingle(memory, instance + Frame), count);
		uint counter = memory.ReadUInt32(instance + 0xB4);
		uint next = counter + 2;
		memory.WriteUInt32(instance + 0xB4, (int)next >= 0xFF ? counter - 0xFD : next);
	}

	/// <summary>The 0x0064880C draw of the looping model prop: when its archive is loaded and the draw check passes, selects the sprite frame and draws the first archive model and the animated model.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0064880C)]
	public static void DrawLoopingModelProp(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		uint archive = ArchiveOf(instance, memory);
		if (archive == 0)
			return;
		if (!DrawCheck(instance, 0x44480000, 0x42700000, memory, host))
			return;
		host.BindTextures(memory.ReadUInt32(LoopingTexturesGlobal));
		host.SetSpriteFrame(memory.ReadUInt32(LoopingSpriteGlobal), 0, (uint)(short)memory.ReadUInt16(instance + 0xB4));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint models = memory.ReadUInt32(archive + 0x42C);
		host.DrawModel(memory.ReadUInt32(models + 0x18));
		host.DrawMotionModel(memory.ReadUInt32(models + 8), memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4), memory.ReadUInt32(instance + Frame));
		host.PopMatrix();
	}

	/// <summary>The 0x006488AC factory (cdecl, one argument): allocates 0xB4 bytes and, when that works, runs <see cref="ConstructClipModelProp"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x006488AC)]
	public static uint CreateClipModelProp(uint spawn, INativeMemory memory, IFieldPropHost host) =>
		Create(0xB4, (block, parent, record) => ConstructClipModelProp(block, parent, record, memory, host), spawn, memory, host);

	/// <summary>The 0x00648928 constructor of the clip-driven model prop (thiscall, parent and spawn record, ret 8): builds the collider entity (model index 5) and installs one sphere collider when the archive is loaded. Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00648928)]
	public static uint ConstructClipModelProp(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructColliderEntityBase(instance, parent);
		memory.WriteUInt32(instance, ColliderBaseVtable);
		host.ApplySpawnRecord(instance, spawn);
		memory.WriteUInt32(instance + ModelIndex, 5);
		if (memory.ReadUInt32(unchecked(ArchiveTable + 5 * 4)) != 0)
		{
			host.InitializeColliders(instance, [0, 0, 0, 0x40400000, 0, 0, 0x00010003, 0, 0, 0, 0], 1);
			host.RegisterEntity(instance);
		}
		else
			memory.WriteUInt32(instance + 0xA4, 0);
		memory.WriteUInt32(instance + Frame, 0);
		memory.WriteUInt32(instance, ClipVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ClipTypeGlobal));
		return instance;
	}

	/// <summary>The 0x00648A38 update of the clip-driven model prop: advances the frame of the clip chosen by <see cref="ClipIndex"/> by 0.3. Returns what <see cref="AdvanceClipFrame"/> returns.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the archive is loaded, else 0.</returns>
	[Original(0x00648A38)]
	public static uint UpdateClipModelProp(uint instance, INativeMemory memory) => AdvanceClipFrame(instance, ClipIndex(instance, memory), 0x3E99999A, memory);

	/// <summary>The 0x00648A54 clip chooser: the value at +0x84 limited to 0..3 (negative gives 0, 4 and above gives 3).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>The clip index.</returns>
	[Original(0x00648A54)]
	public static uint ClipIndex(uint instance, INativeMemory memory)
	{
		int value = unchecked((int)memory.ReadUInt32(instance + 0x84));
		if (value < 0)
			return 0;
		return value < 4 ? (uint)value : 3u;
	}

	/// <summary>The 0x00648A6C clip frame step (thiscall, clip index and raw float step, ret 8): adds the step to the frame (+0xB0) with the clip's wrap when the archive is loaded.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="clip">The clip index.</param>
	/// <param name="step">The raw float bits added to the frame.</param>
	/// <param name="memory">The native memory.</param>
	/// <returns>1 when the archive is loaded, else 0.</returns>
	[Original(0x00648A6C)]
	public static uint AdvanceClipFrame(uint instance, uint clip, uint step, INativeMemory memory)
	{
		uint archive = ArchiveOf(instance, memory);
		if (archive == 0)
			return 0;
		uint count = memory.ReadUInt32(memory.ReadUInt32(unchecked(memory.ReadUInt32(archive + 0x430) + clip * 8 + 4)) + 4);
		StoreWrappedFrame(memory, instance, (double)ReadSingle(memory, instance + Frame) + F(step), count);
		return 1;
	}

	/// <summary>The 0x00648ADC draw of the clip-driven model prop: when its archive is loaded and the draw check passes, draws the chosen clip's model and motion at the prop's position and yaw, then a ground mark under it.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00648ADC)]
	public static void DrawClipModelProp(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		uint archive = ArchiveOf(instance, memory);
		if (archive == 0)
			return;
		if (!DrawCheck(instance, 0x44480000, 0x41A00000, memory, host))
			return;
		host.BindTextures(memory.ReadUInt32(ClipTexturesGlobal));
		uint clip = ClipIndex(instance, memory);
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint models = memory.ReadUInt32(archive + 0x42C);
		uint motions = memory.ReadUInt32(archive + 0x430);
		host.DrawMotionModel(memory.ReadUInt32(unchecked(models + clip * 16 + 8)), memory.ReadUInt32(unchecked(motions + clip * 8 + 4)), memory.ReadUInt32(instance + Frame));
		host.PopMatrix();
		Span<float> position = [ReadSingle(memory, instance + 0x38), 0, ReadSingle(memory, instance + 0x40)];
		position[1] = (float)((double)F(0x3D178D50) + ReadSingle(memory, instance + 0x3C));
		host.DrawGroundMark(position, [0, 1, 0], memory.ReadUInt32(instance + 0x60), [1, 0, F(0x3FA66666)]);
	}

	/// <summary>The 0x00648BDC call of the no-op with the debug text at 0x00935C60 and id 0x130020 (a vtable slot of the clip-driven prop).</summary>
	/// <param name="host">The callees.</param>
	[Original(0x00648BDC)]
	public static void NoteClipModelProp(IFieldPropHost host) => host.NoteDebug(0x00130020, 0x00935C60);

	// ------------------------------------------------------------------------------------------------------------------
	// The scrolling model prop.

	/// <summary>The 0x00648BF0 factory (cdecl, one argument): allocates 0x94 bytes and, when that works, runs <see cref="ConstructScrollingModelProp"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00648BF0)]
	public static uint CreateScrollingModelProp(uint spawn, INativeMemory memory, IFieldPropHost host) =>
		Create(0x94, (block, parent, record) => ConstructScrollingModelProp(block, parent, record, memory, host), spawn, memory, host);

	/// <summary>The 0x00648C6C constructor of the scrolling model prop (thiscall, parent and spawn record, ret 8): runs the field entity constructor, stores the vtable and type name, applies the spawn record and clears the scroll counter (+0x90). Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00648C6C)]
	public static uint ConstructScrollingModelProp(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, ScrollingVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(ScrollingTypeGlobal));
		host.ApplySpawnRecord(instance, spawn);
		memory.WriteUInt32(instance + 0x90, 0);
		return instance;
	}

	/// <summary>The 0x00648CE4 update of the scrolling model prop: advances the scroll counter (+0x90) by 2, wrapping below 0x100.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00648CE4)]
	public static void UpdateScrollingModelProp(uint instance, INativeMemory memory)
	{
		uint counter = memory.ReadUInt32(instance + 0x90);
		uint next = counter + 2;
		memory.WriteUInt32(instance + 0x90, (int)next >= 0x100 ? counter - 0xFE : next);
	}

	/// <summary>The 0x00648D08 draw of the scrolling model prop: when its archive is loaded and the draw check passes, selects the sprite frame from the scroll counter and draws its two models.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00648D08)]
	public static void DrawScrollingModelProp(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		if (memory.ReadUInt32(ScrollingArchiveGlobal) == 0)
			return;
		if (!DrawCheck(instance, 0x44480000, 0x43480000, memory, host))
			return;
		host.BindTextures(memory.ReadUInt32(ScrollingTexturesGlobal));
		host.SetSpriteFrame(memory.ReadUInt32(ScrollingSpriteGlobal), (uint)(short)memory.ReadUInt16(instance + 0x90), 0);
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(ScrollingFirstModelGlobal));
		host.DrawModel(memory.ReadUInt32(ScrollingSecondModelGlobal));
		host.PopMatrix();
	}

	// ------------------------------------------------------------------------------------------------------------------
	// The sound cue emitter and its cue.

	/// <summary>The 0x00648D84 factory (cdecl, one argument): allocates 0x94 bytes and, when that works, runs <see cref="ConstructSoundCueEmitter"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00648D84)]
	public static uint CreateSoundCueEmitter(uint spawn, INativeMemory memory, IFieldPropHost host) =>
		Create(0x94, (block, parent, record) => ConstructSoundCueEmitter(block, parent, record, memory, host), spawn, memory, host);

	/// <summary>The 0x00648E00 constructor of the sound cue emitter (thiscall, parent and spawn record, ret 8): like <see cref="ConstructScrollingModelProp"/> with the emitter vtable and type name; +0x90 is its countdown.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00648E00)]
	public static uint ConstructSoundCueEmitter(uint instance, uint parent, uint spawn, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, EmitterVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(EmitterTypeGlobal));
		host.ApplySpawnRecord(instance, spawn);
		memory.WriteUInt32(instance + 0x90, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00648E78 update of the sound cue emitter: while the emitter is active it counts down (+0x90); when the countdown goes negative and the emitter
	/// is within sight of the camera it creates a sound cue at a random offset, and it then restarts the countdown from a random fraction of the value at +0x84 plus 60.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00648E78)]
	public static void UpdateSoundCueEmitter(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		if (host.IsEmitterActive(instance) == 0)
			return;
		uint remaining = memory.ReadUInt32(instance + 0x90) - 1;
		memory.WriteUInt32(instance + 0x90, remaining);
		if ((int)remaining >= 0)
			return;
		Span<float> offset = [ReadSingle(memory, instance + 0x38), ReadSingle(memory, instance + 0x3C), ReadSingle(memory, instance + 0x40)];
		host.SubtractVector(offset, memory.ReadUInt32(CameraGlobal) + 0x178);
		double distance = host.NormalizeVector(offset);
		if (!(distance >= (double)F(0x43E10000)) && host.DotProduct(offset, ViewDirection) > (double)F(0))
		{
			float shiftX = (float)(((double)host.Rand() / F(0x47000000) + F(0xBF000000)) * F(0x40000000) * ReadSingle(memory, instance + 0x68));
			float shiftZ = (float)(((double)host.Rand() / F(0x47000000) + F(0xBF000000)) * F(0x40000000) * ReadSingle(memory, instance + 0x70));
			float limit = (float)((double)host.Rand() / F(0x47000000) * F(0x42480000) + ReadSingle(memory, instance + 0x6C));
			uint x = BitConverter.SingleToUInt32Bits((float)((double)ReadSingle(memory, instance + 0x38) + shiftX));
			uint y = memory.ReadUInt32(instance + 0x3C);
			uint z = BitConverter.SingleToUInt32Bits((float)((double)ReadSingle(memory, instance + 0x40) + shiftZ));
			uint block = host.Allocate(0x40);
			if (block != 0)
				ConstructSoundCue(block, instance, x, y, z, BitConverter.SingleToUInt32Bits(limit), memory, host);
		}
		double range = (double)unchecked((int)memory.ReadUInt32(instance + 0x84) + 0x3C) * ((double)host.Rand() / F(0x47000000)) * F(0x40400000);
		memory.WriteUInt32(instance + 0x90, (uint)FloatingPointMath.TruncateToInt32(range));
	}

	/// <summary>The 0x006490B4 call that runs <see cref="StartEmitterEffect"/> and then the no-op four times with the debug texts at 0x00935C6C..0x00935C9C (a vtable slot of the sound cue emitter).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006490B4)]
	public static void NoteSoundCueEmitter(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		StartEmitterEffect(instance, memory, host);
		host.NoteDebug(0x0013001C, 0x00935C6C);
		host.NoteDebug(0x0013001D, 0x00935C7C);
		host.NoteDebug(0x0013001E, 0x00935C8C);
		host.NoteDebug(0x00130020, 0x00935C9C);
	}

	/// <summary>The 0x006490FC effect start: when the draw check (range 1000.0, height 10.0) passes, clears +0x5C and +0x64 and calls the no-op with the position, the velocity and two local vectors built from fields +0x68 and +0x70.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006490FC)]
	public static void StartEmitterEffect(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		if (!DrawCheck(instance, 0x437A0000, 0x41200000, memory, host))
			return;
		float first = ReadSingle(memory, instance + 0x68);
		float last = ReadSingle(memory, instance + 0x70);
		memory.WriteUInt32(instance + 0x64, 0);
		memory.WriteUInt32(instance + 0x5C, 0);
		host.StartEffect(instance + 0x38, instance + 0x5C, [first, F(0x40400000), last], [F(0x3F4CCCCD), F(0x3E4CCCCD), F(0x3F800000), F(0x3F666666)]);
	}

	/// <summary>The 0x0064905C constructor of the sound cue (thiscall, parent, position pointer and raw float, ret 0xC): runs the task base constructor, stores the vtable and type name, copies the position to +0x1C and clears the state (+0x28), handle (+0x2C), counter (+0x34), sound (+0x38) and timer (+0x3C). Returns the object.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the base constructor.</param>
	/// <param name="position">The address of the position (three dwords).</param>
	/// <param name="limit">The raw float stored at +0x30.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0064905C)]
	public static uint ConstructSoundCue(uint instance, uint parent, uint position, uint limit, INativeMemory memory, IFieldPropHost host) =>
		ConstructSoundCue(instance, parent, memory.ReadUInt32(position), memory.ReadUInt32(position + 4), memory.ReadUInt32(position + 8), limit, memory, host);

	private static uint ConstructSoundCue(uint instance, uint parent, uint x, uint y, uint z, uint limit, INativeMemory memory, IFieldPropHost host)
	{
		host.ConstructBase(instance, parent);
		memory.WriteUInt32(instance, CueVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(CueTypeGlobal));
		memory.WriteUInt32(instance + 0x1C, x);
		memory.WriteUInt32(instance + 0x20, y);
		memory.WriteUInt32(instance + 0x24, z);
		memory.WriteUInt32(instance + 0x3C, 0);
		memory.WriteUInt32(instance + 0x28, 0);
		memory.WriteUInt32(instance + 0x2C, 0);
		memory.WriteUInt32(instance + 0x30, limit);
		memory.WriteUInt32(instance + 0x34, 0);
		memory.WriteUInt32(instance + 0x38, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00649174 update of the sound cue: state 0 starts and tracks a sound while the cue rises, state 1 plays two sounds and picks the next state at random,
	/// states 2 and 3 play their sound and sink for nine steps, state 4 marks the cue for release (word +8 |= 1).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00649174)]
	public static void UpdateSoundCue(uint instance, INativeMemory memory, IFieldPropHost host)
	{
		uint position = instance + 0x1C;
		uint counter;
		switch (memory.ReadUInt32(instance + 0x28))
		{
			case 0:
				RiseSoundCue(instance, position, memory, host);
				break;
			case 1:
				counter = memory.ReadUInt32(instance + 0x34);
				if (counter == 10)
				{
					host.PlaySound(position, 0x85, 0x40);
					host.PlaySound(position, 0x86, 0x40);
					counter = memory.ReadUInt32(instance + 0x34);
				}
				counter++;
				memory.WriteUInt32(instance + 0x34, counter);
				if ((int)counter < 0xF)
					return;
				double roll = (double)host.Rand() / F(0x47000000);
				memory.WriteUInt32(instance + 0x34, 0);
				if (!(roll >= F(0x3EA8F5C3)))
				{
					memory.WriteUInt32(instance + 0x38, 0x87);
					memory.WriteUInt32(instance + 0x28, 2);
				}
				else if (roll >= F(0x3F28F5C3))
					memory.WriteUInt32(instance + 0x28, 3);
				else
				{
					memory.WriteUInt32(instance + 0x38, 0x88);
					memory.WriteUInt32(instance + 0x28, 2);
				}
				break;
			case 2:
				counter = memory.ReadUInt32(instance + 0x34);
				if (counter == 0 || counter == 4 || counter == 8)
				{
					host.PlaySound(position, memory.ReadUInt32(instance + 0x38), 0x40);
					counter = memory.ReadUInt32(instance + 0x34);
				}
				SinkSoundCue(instance, counter, memory);
				break;
			case 3:
				counter = memory.ReadUInt32(instance + 0x34);
				if (counter == 0 || counter == 4 || counter == 8)
				{
					int first = FloatingPointMath.TruncateToInt32((double)host.Rand() / F(0x47000000) * F(0x47800000));
					int second = FloatingPointMath.TruncateToInt32((double)host.Rand() / F(0x47000000) * F(0x47800000));
					host.PlaySoundWithParameters(position, [0, first, second], 0x89, 0x40);
					counter = memory.ReadUInt32(instance + 0x34);
				}
				SinkSoundCue(instance, counter, memory);
				break;
			case 4:
				memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
				break;
		}
	}

	/// <summary>State 0 of the sound cue: starts the tracked sound when there is none, raises the cue by 4.0 and the timer by 4.0, and moves the sound while the timer is below the limit (+0x30); at the limit it releases the sound handle and moves to state 1.</summary>
	private static void RiseSoundCue(uint instance, uint position, INativeMemory memory, IFieldPropHost host)
	{
		uint handle = memory.ReadUInt32(instance + 0x2C);
		if (handle == 0)
		{
			handle = host.StartTrackedSound(position, 0x84, 0x40);
			memory.WriteUInt32(instance + 0x2C, handle);
		}
		if (handle == 0)
			return;
		double timer = (double)ReadSingle(memory, instance + 0x3C) + F(0x40800000);
		bool below = !(timer >= ReadSingle(memory, instance + 0x30));
		WriteSingle(memory, instance + 0x20, (float)(F(0x40800000) + (double)ReadSingle(memory, instance + 0x20)));
		if (below)
		{
			WriteSingle(memory, instance + 0x3C, (float)timer);
			host.MoveTrackedSound(handle, position);
			return;
		}
		memory.WriteUInt32(instance + 0x3C, 0);
		memory.WriteUInt32(instance + 0x34, 0);
		memory.WriteUInt32(instance + 0x28, 1);
		memory.WriteUInt16(handle + 8, (ushort)(memory.ReadUInt16(handle + 8) | 1));
		memory.WriteUInt32(instance + 0x2C, 0);
	}

	/// <summary>The sinking step shared by states 2 and 3: lowers the cue by 0.8, advances the counter and moves to state 4 after the ninth step.</summary>
	private static void SinkSoundCue(uint instance, uint counter, INativeMemory memory)
	{
		WriteSingle(memory, instance + 0x20, (float)((double)ReadSingle(memory, instance + 0x20) - F(0x3F4CCCCD)));
		counter++;
		memory.WriteUInt32(instance + 0x34, counter);
		if ((int)counter > 8)
			memory.WriteUInt32(instance + 0x28, 4);
	}
}
