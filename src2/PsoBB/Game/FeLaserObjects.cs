using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>The native callees of the forest laser fences (<see cref="FeLaserObjects"/>): the entity services, archive, colliders, matrix stack and the debug marker.</summary>
public interface IFeLaserHost : INativeObjectHost
{
	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>0x007B4AEC: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity list (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B9A88: installs <paramref name="count"/> collider entries read from the template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B4F54: registers the object with the field entity list (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B52C4: sets <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears <paramref name="bits"/> in the flags of collider <paramref name="collider"/> (thiscall, two arguments, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>Calls the function at <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments in parameter order; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, flags 1, ret 4).</summary>
	void DeleteArchive(uint archive);

	/// <summary>0x00829DE0: releases a texture list (list in <c>ecx</c>).</summary>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x008009DC: loads a texture archive by name (cdecl, one argument); returns its texture list.</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00807AC0: the id of the current area (cdecl).</summary>
	uint GetAreaMode();

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x00816EEC: reads switch flag <paramref name="flag"/> of the local player slot (cdecl; the low byte of the result is used).</summary>
	uint ReadSwitchFlag(uint flag);

	/// <summary>0x0081A588: sets the texture frame of the model part at <paramref name="part"/> to <paramref name="frame"/> (cdecl, two arguments).</summary>
	void SetModelFrame(uint part, uint frame);

	/// <summary>
	/// 0x00805804: queues a debug marker (cdecl, a record passed by value: the position address, the color, the angle word, the scale float and two words); only the low words of
	/// the angle and the two last words are used.
	/// </summary>
	void DrawMarker(uint position, uint color, ushort angle, float scale, ushort kind, ushort flags);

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

	/// <summary>0x00831758: draws the model in <c>ecx</c> (thiscall).</summary>
	void DrawModel(uint model);

	/// <summary>0x0083BD00: draws a model posed by a motion at a frame (model in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();
}

/// <summary>
/// The forest laser fences (vtables <c>0x00B33200</c> and <c>0x00B33230</c>): a laser beam model with a motion that plays while its switch flag is clear (state 0) and a static
/// model while the flag is set (state 1), with its archive and texture loader.
/// </summary>
public static class FeLaserObjects
{
	/// <summary>The vtable of the first fence.</summary>
	public const uint Vtable = 0x00B33200;

	/// <summary>The vtable of the second fence (the one that can be disabled through +0xD8).</summary>
	public const uint SecondVtable = 0x00B33230;

	/// <summary>The vtable slot 5 the constructors pass the set data record to, per vtable.</summary>
	public const uint SpawnSlotAddress = 0x00B33214, SecondSpawnSlotAddress = 0x00B33244;

	/// <summary>The descriptor globals the constructors store at +4, per vtable.</summary>
	public const uint DescriptorGlobal = 0x009C84D8, SecondDescriptorGlobal = 0x009C84DC;

	/// <summary>The task list the factories construct the objects under.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The laser model archive and its texture list.</summary>
	public const uint ArchiveGlobal = 0x00A8F9B8, TexturesGlobal = 0x00A8F9BC;

	/// <summary>The debug marker switch: markers are queued while it is 2.</summary>
	public const uint MarkerModeGlobal = 0x00AAFDB8;

	/// <summary>The animation step (a float) added to the frame while the beam is active.</summary>
	public const uint FrameStepGlobal = 0x00938ADC;

	/// <summary>The two float tables (0.0, 4294967296.0) the frame limits are corrected with, for the first and second fence.</summary>
	public const uint FrameLimitTable = 0x00938AA8, SecondFrameLimitTable = 0x00938AA0;

	/// <summary>The word table of texture frames per level.</summary>
	public const uint FrameTable = 0x00938ACC;

	/// <summary>The collider template tables (three 0x2C-byte entries each, selected by the parity of +0x8C).</summary>
	public const uint ColliderTables = 0x009C8340;

	/// <summary>The jump table of the loader, indexed by area id.</summary>
	public const uint AreaTable = 0x00938A0C;

	private static float F(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	/// <summary>The 0x0065D740 deleting destructor of the first fence (thiscall, flags, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D740)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFeLaserHost host)
	{
		Destroy(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0065D764 destructor of the first fence: stores the vtable, unregisters the object, releases its colliders and runs the entity base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D764)]
	public static void Destroy(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x0065D7CC deleting destructor of the second fence (thiscall, flags, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deleting flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D7CC)]
	public static void DeletingDestroySecond(uint instance, uint flags, INativeMemory memory, IFeLaserHost host)
	{
		DestroySecond(instance, memory, host);
		if ((flags & 1) != 0)
			host.Free(instance);
	}

	/// <summary>The 0x0065D7F0 destructor of the second fence: the same steps as <see cref="Destroy"/> with the second vtable.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D7F0)]
	public static void DestroySecond(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		memory.WriteUInt32(instance, SecondVtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyEntityBase(instance);
	}

	/// <summary>The 0x0065D858 release: deletes the model archive and releases and frees the texture list, clearing each global that held one.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D858)]
	public static void ReleaseResources(INativeMemory memory, IFeLaserHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}

		uint textures = memory.ReadUInt32(TexturesGlobal);
		if (textures != 0)
		{
			host.ReleaseTextureList(textures);
			host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}
	}

	/// <summary>
	/// The 0x0065D89C step of the first fence (vtable slot 1): runs the handler of the state (+0xB4; 0 advances the beam, 1 reactivates it) and, while the marker switch is 2,
	/// queues a marker at the position (+0x38) colored red for state 0 and green for state 1. For another state the original uses whatever <c>eax</c> held on entry as the color; the port uses zero.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D89C)]
	public static void Step(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		uint state = memory.ReadUInt32(instance + 0xB4);
		uint color = 0;
		if (state == 0)
		{
			AdvanceBeam(instance, memory, host);
			color = 0xFFFF0000;
		}
		else if (state == 1)
		{
			ReactivateBeam(instance, memory, host);
			color = 0xFF00FF00;
		}

		if (memory.ReadUInt32(MarkerModeGlobal) != 2)
			return;
		int parity = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		int sign = parity >> 31;
		parity = (((parity ^ sign) - sign) & 1 ^ sign) - sign;
		host.DrawMarker(instance + 0x38, color, (ushort)memory.ReadUInt32(instance + 0x60), parity, 3, 0);
	}

	/// <summary>The 0x0065D924 handler of state 1: when the switch flag (word +0xB0, low byte of the result) is clear sets bit 1 of collider 0 and returns to state 0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D924)]
	public static void ReactivateBeam(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		if ((byte)host.ReadSwitchFlag(memory.ReadUInt16(instance + 0xB0)) != 0)
			return;
		host.SetColliderFlags(instance, 0, 1);
		memory.WriteUInt32(instance + 0xB4, 0);
	}

	/// <summary>
	/// The 0x0065D954 handler of state 0: adds the frame step to the frame (+0xB8), restarts it at zero when it passes the frame count of the motion (+0xC4, +4) less one, and when the
	/// switch flag is exactly 1 clears bit 1 of collider 0 and enters state 1.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D954)]
	public static void AdvanceBeam(uint instance, INativeMemory memory, IFeLaserHost host) => AdvanceFrame(instance, FrameLimitTable, memory, host);

	/// <summary>The 0x0065DD34 handler of state 0 of the second fence: the same steps as <see cref="AdvanceBeam"/> with the other limit table.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065DD34)]
	public static void AdvanceBeamSecond(uint instance, INativeMemory memory, IFeLaserHost host) => AdvanceFrame(instance, SecondFrameLimitTable, memory, host);

	private static void AdvanceFrame(uint instance, uint limitTable, INativeMemory memory, IFeLaserHost host)
	{
		double frame = (double)F(memory, FrameStepGlobal) + F(memory, instance + 0xB8);
		memory.WriteUInt32(instance + 0xB8, BitConverter.SingleToUInt32Bits((float)frame));
		uint last = memory.ReadUInt32(memory.ReadUInt32(instance + 0xC4) + 4) - 1;
		double limit = (double)unchecked((int)last) + F(memory, limitTable + (last >> 31) * 4);
		if (!(limit >= frame))
			memory.WriteUInt32(instance + 0xB8, 0);
		if ((byte)host.ReadSwitchFlag(memory.ReadUInt16(instance + 0xB0)) != 1)
			return;
		host.ClearColliderFlags(instance, 0, 1);
		memory.WriteUInt32(instance + 0xB4, 1);
	}

	/// <summary>The 0x0065DD18 step of the second fence (vtable slot 1): state 0 advances the beam with the second limit table, state 1 reactivates it.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065DD18)]
	public static void StepSecond(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		uint state = memory.ReadUInt32(instance + 0xB4);
		if (state == 0)
			AdvanceBeamSecond(instance, memory, host);
		else if (state == 1)
			ReactivateBeam(instance, memory, host);
	}

	/// <summary>
	/// The 0x0065D9D0 draw of the first fence (vtable slot 2): when the draw check (vtable slot 9) accepts the reach 300.0 and radius 40.0, state 0 sets the texture frame of the four
	/// node parts (+0xC8..), binds the textures and draws the static model and then the model posed by the motion at the frame (+0xB8) with the render state off; state 1 draws only the static model.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065D9D0)]
	public static void Draw(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43960000, 0x42200000]) == 0)
			return;
		DrawByState(instance, memory, host);
	}

	/// <summary>The 0x0065DDB0 draw of the second fence (vtable slot 2): the same as <see cref="Draw"/>, and only while the fence is enabled (+0xD8 nonzero).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065DDB0)]
	public static void DrawSecond(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + 0x24), [0x43960000, 0x42200000]) == 0)
			return;
		if (memory.ReadUInt32(instance + 0xD8) == 0)
			return;
		DrawByState(instance, memory, host);
	}

	private static void DrawByState(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		uint state = memory.ReadUInt32(instance + 0xB4);
		if (state == 0)
		{
			for (uint part = 0; part < 4; part++)
				host.SetModelFrame(memory.ReadUInt32(instance + 0xC8 + part * 4), memory.ReadUInt16(FrameTable + memory.ReadUInt32(instance + 0xAC) * 2));
			host.BindTextures(memory.ReadUInt32(TexturesGlobal));
			host.PushMatrix();
			host.TranslateByVector(instance + 0x38);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.DrawModel(memory.ReadUInt32(instance + 0xBC));
			host.DisableRenderState();
			host.DrawPosedModel(memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4), memory.ReadUInt32(instance + 0xB8));
			host.RestoreRenderState();
			host.PopMatrix();
		}
		else if (state == 1)
		{
			DrawStatic(instance, memory, host);
		}
	}

	/// <summary>The 0x0065DE80 draw of the static state: binds the textures, translates by the position (+0x38), turns by the yaw (+0x60) and draws the static model (+0xBC).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065DE80)]
	public static void DrawStatic(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(instance + 0xBC));
		host.PopMatrix();
	}

	/// <summary>The 0x0065DA94 factory of the first fence (cdecl, set data record): allocates 0xD8 bytes and, when that works, runs <see cref="Construct"/> with the task list.</summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065DA94)]
	public static uint Create(uint record, INativeMemory memory, IFeLaserHost host)
	{
		uint instance = host.Allocate(0xD8);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), record, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0065DB10 constructor of the first fence (thiscall, task list and set data record, ret 8): runs the entity base constructor, stores the vtable and descriptor, passes the
	/// record to the vtable slot 5, takes the level from the truncated float at +0x68 (clamped to 0..3, +0xAC), the beam id (+0xB0) from the word +0x84 and the models and motion
	/// from the archive by the parity of +0x8C. It also collects up to four node parts (+0xC8..) of the posed model, installs three colliders, marks the object (+0x30 bit 0x40000000),
	/// registers it and updates the collider centers. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The task list.</param>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0065DB10)]
	public static uint Construct(uint instance, uint parent, uint record, INativeMemory memory, IFeLaserHost host)
	{
		host.ConstructEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(DescriptorGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnSlotAddress), [record]);
		StoreLevel(instance, memory);
		LoadModels(instance, memory.ReadUInt32(instance + 0x8C) & 1, memory, host);
		InstallColliders(instance, memory, host);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		host.UpdateColliderCenters(instance);
		return instance;
	}

	/// <summary>
	/// The 0x0065DEB8 factory of the second fence (cdecl, set data record; not in functions.tsv): allocates 0xDC bytes and, when that works, runs the constructor inline. The steps are
	/// those of <see cref="Construct"/>, except that a +0x8C outside 0..1 is reset to zero and disables the fence (+0xD8 = 0), the first collider's +0x10 and +0xC are set from +0x6C and
	/// +0x70, and a disabled fence clears bit 1 of the colliders 1 up to the collider count (+0xA8).
	/// </summary>
	/// <param name="record">The set data record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x0065DEB8)]
	public static uint CreateSecond(uint record, INativeMemory memory, IFeLaserHost host)
	{
		uint instance = host.Allocate(0xDC);
		if (instance == 0)
			return 0;
		host.ConstructEntityBase(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, SecondVtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(SecondDescriptorGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SecondSpawnSlotAddress), [record]);
		StoreLevel(instance, memory);
		int variant = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		if (variant < 0 || variant > 1)
		{
			memory.WriteUInt32(instance + 0xD8, 0);
			variant = 0;
			memory.WriteUInt32(instance + 0x8C, 0);
		}
		else
		{
			memory.WriteUInt32(instance + 0xD8, 1);
		}

		LoadModels(instance, (uint)variant & 1, memory, host);
		InstallColliders(instance, memory, host);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		memory.WriteUInt32(memory.ReadUInt32(instance + 0xA4) + 0x10, memory.ReadUInt32(instance + 0x6C));
		memory.WriteUInt32(memory.ReadUInt32(instance + 0xA4) + 0xC, memory.ReadUInt32(instance + 0x70));
		host.RegisterEntity(instance);
		host.UpdateColliderCenters(instance);
		if (memory.ReadUInt32(instance + 0xD8) == 0 && unchecked((int)memory.ReadUInt32(instance + 0xA8)) > 1)
		{
			uint collider = 1;
			do
			{
				host.ClearColliderFlags(instance, collider, 1);
				collider++;
			}
			while (unchecked((int)collider) < unchecked((int)memory.ReadUInt32(instance + 0xA8)));
		}

		return instance;
	}

	/// <summary>The constructor step both fences share: clears the state and frame, stores the beam id word (+0xB0) and the level (+0xAC), the float at +0x68 truncated and clamped to 0..3.</summary>
	private static void StoreLevel(uint instance, INativeMemory memory)
	{
		int level = FloatingPointMath.TruncateToInt32(F(memory, instance + 0x68));
		uint beam = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xB8, 0);
		memory.WriteUInt16(instance + 0xB0, (ushort)beam);
		if (level <= 0)
			level = 0;
		if (level >= 3)
			level = 3;
		memory.WriteUInt32(instance + 0xAC, (uint)level);
	}

	/// <summary>The constructor step both fences share: takes the static model (+0xBC), posed model (+0xC0) and motion (+0xC4) of the archive entries for the parity and the first four node parts of the posed model (+0xC8..).</summary>
	private static void LoadModels(uint instance, uint parity, INativeMemory memory, IFeLaserHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (parity == 0)
		{
			memory.WriteUInt32(instance + 0xBC, host.GetArchiveModel(archive, 1));
			archive = memory.ReadUInt32(ArchiveGlobal);
			memory.WriteUInt32(instance + 0xC0, host.GetArchiveModel(archive, 0));
			archive = memory.ReadUInt32(ArchiveGlobal);
			memory.WriteUInt32(instance + 0xC4, host.GetArchiveMotion(archive, 0));
		}
		else
		{
			memory.WriteUInt32(instance + 0xBC, host.GetArchiveModel(archive, 3));
			archive = memory.ReadUInt32(ArchiveGlobal);
			memory.WriteUInt32(instance + 0xC0, host.GetArchiveModel(archive, 2));
			archive = memory.ReadUInt32(ArchiveGlobal);
			memory.WriteUInt32(instance + 0xC4, host.GetArchiveMotion(archive, 1));
		}

		for (uint part = 0; part < 4; part++)
			memory.WriteUInt32(instance + 0xC8 + part * 4, 0);
		uint node = memory.ReadUInt32(memory.ReadUInt32(instance + 0xC0) + 0x2C);
		if (node == 0)
			return;
		memory.WriteUInt32(instance + 0xC8, memory.ReadUInt32(node + 4));
		node = memory.ReadUInt32(node + 0x30);
		for (uint part = 1; node != 0 && part < 4; part++)
		{
			memory.WriteUInt32(instance + 0xC8 + part * 4, memory.ReadUInt32(node + 4));
			node = memory.ReadUInt32(node + 0x30);
		}
	}

	/// <summary>The constructor step both fences share: installs three colliders from the template table the parity of +0x8C selects (the table of the signed fold of +0x8C).</summary>
	private static void InstallColliders(uint instance, INativeMemory memory, IFeLaserHost host)
	{
		int value = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		int sign = value >> 31;
		int fold = (((value ^ sign) - sign) & 1 ^ sign) - sign;
		host.InitializeColliders(instance, unchecked((uint)(ColliderTables + fold * 0x84)), 3);
	}

	/// <summary>
	/// The 0x0065E174 loader: for the areas 0x17..0x23 whose jump table entry is <c>0x0065E1B1</c> loads the archive <c>fe_obj_lazer2_2.bml</c> record and texture archive
	/// <c>fe_obj_lazer2_2.gvm</c>, for every other area the second record and <c>fe_obj_lazer2.gvm</c>; it allocates 0x440 bytes, constructs the archive (mode 5, zero on failure) and stores archive and texture list.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065E174)]
	public static void LoadResources(INativeMemory memory, IFeLaserHost host)
	{
		uint area = host.GetAreaMode();
		bool first = area - 0x17 <= 0xC && memory.ReadUInt32(unchecked(area * 4 + AreaTable)) == 0x0065E1B1;
		uint block = host.New(0x440);
		if (block != 0)
			host.LoadBml(block, 5, first ? 0x009C84C8u : 0x009C8480u);
		memory.WriteUInt32(ArchiveGlobal, block);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(first ? 0x00938C34u : 0x00938C48u));
	}
}
