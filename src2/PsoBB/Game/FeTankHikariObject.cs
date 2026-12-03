using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the tank light field object (<see cref="FeTankHikariObject"/>).</summary>
public interface IFeTankHikariHost : INativeObjectHost
{
	/// <summary>0x007BA1F0: the field entity base destructor (thiscall).</summary>
	void DestroyEntityBase(uint instance);

	/// <summary>0x007BA278: the field entity base constructor, given the parent (thiscall, one argument).</summary>
	void ConstructEntityBase(uint instance, uint parent);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x008587A5: the C runtime <c>rand</c> (cdecl).</summary>
	int Rand();

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: turns the render state off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: restores the render state.</summary>
	void RestoreRenderState();

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void LoadBml(uint archive, uint mode, uint record);
}

/// <summary>
/// The tank lights (bm_fe_obj_tank_hikari.bml, vtable <c>0x00B2CB70</c>): four lamps that switch on and off at random
/// intervals.
/// </summary>
public static class FeTankHikariObject
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2CB70;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C6738;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6728;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F140;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The vtable slot of the draw check (range and height arguments).</summary>
	public const uint DrawCheckSlot = 0x24;

	/// <summary>The vtable slot the factory hands the spawn record to.</summary>
	public const uint SpawnSlot = 0x14;

	private const int ObjectSize = 0xB0;
	private const int ArchiveSize = 0x440;
	private const uint LampStateOffset = 0xA0;
	private const uint LampTimerOffset = 0x90;
	private const uint StepOffset = 0xA4;
	private const uint LampCount = 4;

	private static readonly float StepBase = BitConverter.UInt32BitsToSingle(0xBF7AE148);
	private static readonly float RandomRange = BitConverter.UInt32BitsToSingle(0x47000000);

	/// <summary>The 0x00637BE0 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637BE0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFeTankHikariHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00637C04 destructor: stores <see cref="Vtable"/> and runs the field entity destructor (0x007BA1F0).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637C04)]
	public static void Destroy(uint instance, INativeMemory memory, IFeTankHikariHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.DestroyEntityBase(instance);
	}

	/// <summary>
	/// The 0x00637C54 draw (vtable slot 2): when the draw check (slot 9, with the arguments at +0xA8 and +0xAC) passes, draws
	/// the lamp models of the lit lamps (the bytes at +0xA0) at the position turned by the angle, with the render state off.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637C54)]
	public static void Draw(uint instance, INativeMemory memory, IFeTankHikariHost host)
	{
		uint vtable = memory.ReadUInt32(instance);
		uint first = memory.ReadUInt32(instance + 0xA8);
		uint second = memory.ReadUInt32(instance + 0xAC);
		if (host.CallVirtual(instance, memory.ReadUInt32(vtable + DrawCheckSlot), [first, second]) == 0)
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(instance + 0x24));
		uint lamp = memory.ReadUInt32(memory.ReadUInt32(instance + 0x34) + 0x2C);
		host.DisableRenderState();
		for (uint index = 0; index < LampCount; index++)
		{
			if (memory.ReadByte(instance + LampStateOffset + index) == 1)
			{
				host.PushMatrix();
				host.TranslateByVector(lamp + 8);
				host.DrawModel(memory.ReadUInt32(lamp + 4));
				host.PopMatrix();
			}
			lamp = memory.ReadUInt32(lamp + 0x30);
		}
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00637CE8 update (vtable slot 1): while the shared timer at +0x6C is not positive, advances the timer at +0x94 by the
	/// step at +0xA4 and flips the master lamp (+0xA1) when a random fraction of 32768 exceeds it; otherwise does the same for
	/// each of the four lamp timers (+0x90) and lamp bytes (+0xA0), clearing the other bytes first in the shared case.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637CE8)]
	public static void Update(uint instance, INativeMemory memory, IFeTankHikariHost host)
	{
		if (0.0 >= ReadSingle(memory, instance + 0x6C))
		{
			byte master = memory.ReadByte(instance + 0xA1);
			memory.WriteByte(instance + 0xA3, 0);
			memory.WriteByte(instance + 0xA2, 0);
			memory.WriteByte(instance + 0xA0, 0);
			uint timer = instance + 0x94;
			WriteSingle(memory, timer, (float)((double)ReadSingle(memory, timer) + ReadSingle(memory, instance + StepOffset)));
			double fraction = (double)host.Rand() / RandomRange;
			if (!(fraction >= ReadSingle(memory, timer)))
			{
				memory.WriteByte(instance + 0xA1, master == 1 ? (byte)0 : (byte)1);
				memory.WriteUInt32(timer, 0);
			}
			return;
		}

		for (uint index = 0; index < LampCount; index++)
		{
			byte lamp = memory.ReadByte(instance + LampStateOffset + index);
			uint timer = instance + LampTimerOffset + index * 4;
			WriteSingle(memory, timer, (float)((double)ReadSingle(memory, instance + StepOffset) + ReadSingle(memory, timer)));
			double fraction = (double)host.Rand() / RandomRange;
			if (!(fraction >= ReadSingle(memory, timer)))
			{
				memory.WriteByte(instance + LampStateOffset + index, lamp == 1 ? (byte)0 : (byte)1);
				memory.WriteUInt32(timer, 0);
			}
		}
	}

	/// <summary>The 0x00637E8C release: deletes the archive in 0x00A8F140 (when set) and clears the global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637E8C)]
	public static void ReleaseArchive(INativeMemory memory, IFeTankHikariHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>
	/// The 0x00637EAC factory and constructor (cdecl, one argument): allocates the object (0xB0 bytes), runs the field entity
	/// constructor under the task list at 0x00ACA350, stores the vtable and type name, calls vtable slot 5 with
	/// <paramref name="spawn"/>, takes the model and textures from the archive's table, marks the flags at +0x30 with
	/// 0x40000000, sets the draw range and height and clears the lamps.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero when the allocation failed.</returns>
	[Original(0x00637EAC)]
	public static uint Create(uint spawn, INativeMemory memory, IFeTankHikariHost host)
	{
		uint instance = host.Allocate(ObjectSize);
		if (instance == 0)
			return 0;
		host.ConstructEntityBase(instance, memory.ReadUInt32(ParentGlobal));
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		uint table = memory.ReadUInt32(ArchiveGlobal);
		double step = (double)StepBase + ReadSingle(memory, instance + 0x68);
		memory.WriteUInt32(instance + 0x34, memory.ReadUInt32(memory.ReadUInt32(table + 0x42C) + 8));
		uint textures = memory.ReadUInt32(memory.ReadUInt32(table + 0x42C) + 0xC);
		uint flags = memory.ReadUInt32(instance + 0x30);
		WriteSingle(memory, instance + StepOffset, (float)step);
		memory.WriteUInt32(instance + 0xA8, 0x43FA0000);
		flags |= 0x40000000;
		memory.WriteUInt32(instance + 0x24, textures);
		memory.WriteUInt32(instance + 0xAC, 0x42200000);
		memory.WriteUInt32(instance + 0x30, flags);
		memory.WriteByte(instance + 0xA0, 0);
		memory.WriteUInt32(instance + 0x90, 0);
		memory.WriteByte(instance + 0xA1, 0);
		memory.WriteByte(instance + 0xA2, 0);
		memory.WriteByte(instance + 0xA3, 0);
		memory.WriteUInt32(instance + 0x94, 0);
		memory.WriteUInt32(instance + 0x98, 0);
		memory.WriteUInt32(instance + 0x9C, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00637FEC loader: allocates the archive (0x440 bytes), constructs it from <see cref="LoaderRecord"/> and stores it in
	/// <see cref="ArchiveGlobal"/> (zero when the allocation failed).
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00637FEC)]
	public static void Load(INativeMemory memory, IFeTankHikariHost host)
	{
		uint archive = host.New(ArchiveSize);
		if (archive != 0)
			host.LoadBml(archive, 1, LoaderRecord);
		memory.WriteUInt32(ArchiveGlobal, archive);
	}

	private static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));
}
