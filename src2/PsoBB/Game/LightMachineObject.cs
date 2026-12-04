using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the lighthouse light machine field object (<see cref="LightMachineObject"/>).</summary>
public interface ILightMachineHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x0082DCBC: the sine of a fixed-point angle, returned in st0 (angle in <c>ecx</c>).</summary>
	float Sine(uint angle);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x00830B74: translates a matrix by three floats given as raw dwords (matrix in <c>ecx</c>, three stack arguments).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x00831758: draws the model in <c>ecx</c> as a flat light sprite.</summary>
	void DrawLightSprite(uint model);

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the textures of archive entry <paramref name="index"/> (thiscall on the archive, one argument).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);
}

/// <summary>
/// The lighthouse light machine (bm_o_light_machine01.bml) field object, vtable <c>0x00B2A010</c>: a turning lamp whose
/// beam sprite swings on a sine of its phase.
/// </summary>
public static class LightMachineObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2A010;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C5FB4;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C5FA4;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EE8C;

	/// <summary>The global holding the beam model.</summary>
	public const uint BeamModelGlobal = 0x00A8EE88;

	/// <summary>The global holding the beam textures.</summary>
	public const uint BeamTexturesGlobal = 0x00A8EE84;

	/// <summary>The global the constructor reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The vtable slot the constructor hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static readonly float SpawnStep = F(0x3DCCCCCD);
	private static readonly float One = F(0x3F800000);
	private static readonly float Half = F(0x3F000000);
	private static readonly float Thirty = F(0x41F00000);
	private static readonly float Turn = F(0x43B40000);
	private static readonly float FullCircle = F(0x47800000);
	private static readonly float RandomRange = F(0x47000000);

	/// <summary>The 0x0062D0D0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D0D0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ILightMachineHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x0062D0F4 destructor: stores <see cref="Vtable"/> and runs the field entity destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D0F4)]
	public static void Destroy(uint instance, INativeMemory memory, ILightMachineHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x0062D144 draw (vtable slot 2): when the draw check (slot 9, with the arguments at +0x90 and +0x94) passes, draws
	/// the lamp model at the position turned by the angle, then the beam: lifted by the height at +0x9C, turned by the phase
	/// at +0xAC and drawn as a sprite from the beam model and textures with the render state off.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D144)]
	public static void Draw(uint instance, INativeMemory memory, ILightMachineHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint first = memory.ReadUInt32(instance + 0x90);
		uint second = memory.ReadUInt32(instance + 0x94);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [first, second]) == 0)
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(instance + 0x34) + 4));
		host.PushMatrix();
		host.TranslateMatrix(0, 0, memory.ReadUInt32(instance + 0x9C), 0);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0xAC));
		uint model = memory.ReadUInt32(instance + 0x34);
		host.DrawModel(memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 4));
		host.DisableRenderState();
		host.BindTextures(memory.ReadUInt32(BeamTexturesGlobal));
		host.DrawLightSprite(memory.ReadUInt32(BeamModelGlobal));
		host.RestoreRenderState();
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x0062D1EC update (vtable slot 1): advances the swing phase (+0xA8) by its step (+0xA4), sets the beam height to
	/// the sine of the phase times the amplitude (+0x98) and advances the turn phase (+0xAC) by its step (+0x8C).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D1EC)]
	public static void Update(uint instance, INativeMemory memory, ILightMachineHost host)
	{
		uint phase = unchecked(memory.ReadUInt32(instance + 0xA8) + memory.ReadUInt32(instance + 0xA4));
		memory.WriteUInt32(instance + 0xA8, phase);
		float sine = host.Sine(phase);
		WriteSingle(memory, instance + 0x9C, (float)((double)sine * ReadSingle(memory, instance + 0x98)));
		memory.WriteUInt32(instance + 0xAC, unchecked(memory.ReadUInt32(instance + 0xAC) + memory.ReadUInt32(instance + 0x8C)));
	}

	/// <summary>The 0x0062D224 release: deletes the archive in 0x00A8EE8C (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D224)]
	public static void ReleaseArchive(INativeMemory memory, ILightMachineHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x0062D2BC constructor (thiscall, one argument): runs the field entity constructor with the global at 0x00ACA350,
	/// stores the vtable and type name, calls vtable slot 5 with <paramref name="argument"/>, takes the model and textures of
	/// archive entry 1, marks the flags at +0x30 with 0x40000000, and derives the swing step, swing amplitude, phase and turn
	/// phase from the two spawn parameters (+0x84, +0x88) and a random angle. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0062D2BC)]
	public static uint Construct(uint instance, uint argument, INativeMemory memory, ILightMachineHost host)
	{
		host.ConstructEntityBase(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [argument]);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		memory.WriteUInt32(instance + 0x34, host.GetArchiveModel(archive, 1));
		memory.WriteUInt32(instance + 0x24, host.GetArchiveTextures(archive, 1));

		double rate = (double)unchecked((int)memory.ReadUInt32(instance + 0x84)) * SpawnStep + One;
		uint model = memory.ReadUInt32(instance + 0x34);
		uint flags = memory.ReadUInt32(instance + 0x30);
		memory.WriteUInt32(instance + 0x90, 0x43FA0000);
		flags |= 0x40000000;
		uint drawHeight = memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14);
		WriteSingle(memory, instance + 0xA0, (float)rate);
		double step = Turn / (Thirty / rate) * FullCircle / Turn;
		memory.WriteUInt32(instance + 0x94, drawHeight);
		memory.WriteUInt32(instance + 0xA4, unchecked((uint)FloatingPointMath.TruncateToInt32(step)));
		memory.WriteUInt32(instance + 0x30, flags);

		int roll = host.Rand();
		double amplitude = (double)unchecked((int)memory.ReadUInt32(instance + 0x88)) * SpawnStep + Half;
		WriteSingle(memory, instance + 0x98, (float)amplitude);
		int phase = FloatingPointMath.TruncateToInt32((double)roll / RandomRange * Turn * FullCircle / Turn);
		memory.WriteUInt32(instance + 0xA8, unchecked((uint)phase));
		float sine = host.Sine(unchecked((uint)phase));
		WriteSingle(memory, instance + 0x9C, (float)((double)sine * ReadSingle(memory, instance + 0x98)));
		memory.WriteUInt32(instance + 0xAC, 0);
		return instance;
	}

	/// <summary>
	/// The 0x0062D44C loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/>, stores it in
	/// <see cref="ArchiveGlobal"/> (zero when the allocation failed) and takes the beam model and textures of entry 0 from it.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0062D44C)]
	public static void Load(INativeMemory memory, ILightMachineHost host)
	{
		uint archive = host.New(0x440);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(BeamModelGlobal, host.GetArchiveModel(archive, 0));
		memory.WriteUInt32(BeamTexturesGlobal, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
