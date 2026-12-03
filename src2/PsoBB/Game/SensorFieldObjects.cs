using System;
using PsoBB.Core;
using PsoBB.Mathematics;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the sensor field objects: the <c>bm_fs_obj_o_sensor01</c> and <c>bm_fs_obj_sensor</c> panels on the field base
/// <c>0x00636310</c> and the <c>bm_fs_obj_dokanban01</c> sign on the map object base <c>0x006132E4</c>.
/// </summary>
public interface ISensorObjectsHost : INativeObjectHost
{
	/// <summary>Calls the vtable slot target <paramref name="function"/> with the object in <c>ecx</c> and the given stack arguments; returns <c>eax</c>.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x00807AC0: the current operation mode (cdecl).</summary>
	uint GetCurrentMode();

	/// <summary>0x008144B0: plays a sound for an object at a position (cdecl, five arguments: sound, object, position, two zero words).</summary>
	void PlayObjectSound(uint sound, uint instance, uint position, uint first, uint second);

	/// <summary>0x008003E0: broadcasts a twelve-byte switch record (record in <c>ecx</c>).</summary>
	void SendSwitchRecord(ReadOnlySpan<byte> record);

	/// <summary>0x006361C8: the destructor of the sensor panel base class (thiscall).</summary>
	void DestroySensorBase(uint instance);

	/// <summary>0x00636310: the constructor of the sensor panel base class (thiscall, one argument, ret 4).</summary>
	void ConstructSensorBase(uint instance, uint parent);

	/// <summary>0x006131F4: the destructor of the sign's parent class (thiscall).</summary>
	void DestroyMapObject(uint instance);

	/// <summary>0x006132E4: the constructor of the sign's parent class (thiscall, one argument, ret 4).</summary>
	void ConstructMapObject(uint instance, uint parent);

	/// <summary>0x0062974C: derives the map object id and kind from the spawn record (thiscall).</summary>
	void ApplySpawnFlags(uint instance);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateByVector(uint vector);

	/// <summary>0x00830B74: translates the matrix stack head by three raw float words (matrix in <c>ecx</c>, three stack arguments, ret 12).</summary>
	void TranslateMatrix(uint matrix, uint x, uint y, uint z);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (<c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x008321D8: draws a model node (cdecl).</summary>
	void DrawModelNode(uint node);

	/// <summary>0x0082DBAC: the render-state call made before the overlay parts are drawn.</summary>
	void BeginOverlay();

	/// <summary>0x0082DAB0: the render-state call made after the overlay parts are drawn.</summary>
	void EndOverlay();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint NewMemory(int size);

	/// <summary>0x00857E98: releases an allocation made by <see cref="NewMemory"/> (cdecl).</summary>
	void FreeMemory(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero).</summary>
	void ConstructArchive(uint archive, uint mode, uint record);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, one argument).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008009DC: loads the texture archive named at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	void FreeTextureList(uint textures);
}

/// <summary>Reads and writes the float fields and vtable slots the sensor objects share.</summary>
internal static class SensorMemory
{
	public static float ReadSingle(INativeMemory memory, uint address) => BitConverter.UInt32BitsToSingle(memory.ReadUInt32(address));

	public static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	public static uint ReadSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>Runs the matrix translation by the three float words at +8 of a model node.</summary>
	public static void TranslateNode(uint node, INativeMemory memory, ISensorObjectsHost host) =>
		host.TranslateMatrix(0, memory.ReadUInt32(node + 8), memory.ReadUInt32(node + 0xC), memory.ReadUInt32(node + 0x10));

	/// <summary>The draw check every sensor draw starts with (vtable slot 9, range and height arguments).</summary>
	public static bool PassesDrawCheck(uint instance, INativeMemory memory, ISensorObjectsHost host) =>
		host.CallVirtual(instance, ReadSlot(memory, instance, 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) != 0;

	/// <summary>
	/// The model-dependent constructor tail of the two panels: the draw range and height, the clamped-below-zero maximum of fifty plus the
	/// float at +0x68 and zero stored at +0xCC, and the kind at +0xD0 (1, or 2 for a negative id at +0x88).
	/// </summary>
	public static void SetRange(uint instance, uint model, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0xC0, 0x43C80000);
		memory.WriteUInt32(instance + 0xC4, memory.ReadUInt32(memory.ReadUInt32(model + 4) + 0x14));
		double reach = 50.0 + (double)ReadSingle(memory, instance + 0x68);
		WriteSingle(memory, instance + 0xCC, !(0.0 < reach) && !double.IsNaN(reach) ? 0.0f : (float)reach);
		memory.WriteUInt32(instance + 0xD0, unchecked((int)memory.ReadUInt32(instance + 0x88)) < 0 ? 2u : 1u);
	}

	/// <summary>Releases one sensor archive global pair: the archive object in <paramref name="archiveGlobal"/>, when set, then the global is cleared.</summary>
	public static void ReleaseArchive(uint archiveGlobal, INativeMemory memory, ISensorObjectsHost host)
	{
		uint archive = memory.ReadUInt32(archiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(archiveGlobal, 0);
	}

	/// <summary>Allocates and constructs the model archive from a loader record; returns the block (zero when the allocation failed).</summary>
	public static uint LoadArchive(uint record, ISensorObjectsHost host)
	{
		uint archive = host.NewMemory(0x440);
		if (archive != 0)
			host.ConstructArchive(archive, 1, record);
		return archive;
	}
}

/// <summary>
/// The functions the <c>fs_obj_o_sensor01</c> and <c>fs_obj_sensor</c> panels on vtables <c>0x00B2C6E0</c> and <c>0x00B2C800</c> share:
/// the update (slot 22) and the two operation-mode sound helpers.
/// </summary>
public static class SensorPanelCommon
{
	/// <summary>The offset of the toggle word (0 or 1) that selects the panel position.</summary>
	public const uint ToggleOffset = 0xD4;

	/// <summary>The global whose low word is sent in the switch record.</summary>
	public const uint SwitchIdGlobal = 0x00A9C4F4;

	/// <summary>The global whose low byte is sent in the switch record.</summary>
	public const uint SwitchAreaGlobal = 0x00AAFCA0;

	private const double ReachMargin = 100.0;

	/// <summary>
	/// The 0x00636344 update (vtable slot 22): runs slot 12, then with the toggle at +0xD4 equal to 1 runs slot 14 and the lowering sound;
	/// otherwise slot 15 and the raising sound, and when slot 13 answers 1 it runs slot 16 and broadcasts the switch record. Finally it
	/// sets bit 0 of the word at +8 unless one hundred plus the float at +0x54 reaches the float at +0x3C.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636344)]
	public static void Update(uint instance, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.CallVirtual(instance, SensorMemory.ReadSlot(memory, instance, 0x30), []);
		if (memory.ReadUInt32(instance + ToggleOffset) == 1)
		{
			host.CallVirtual(instance, SensorMemory.ReadSlot(memory, instance, 0x38), []);
			PlayLowerSound(instance, host);
		}
		else
		{
			host.CallVirtual(instance, SensorMemory.ReadSlot(memory, instance, 0x3C), []);
			PlayRaiseSound(instance, host);
			if (host.CallVirtual(instance, SensorMemory.ReadSlot(memory, instance, 0x34), []) == 1)
			{
				host.CallVirtual(instance, SensorMemory.ReadSlot(memory, instance, 0x40), []);
				host.SendSwitchRecord(BuildRecord(instance, memory));
			}
		}

		double reach = ReachMargin + SensorMemory.ReadSingle(memory, instance + 0x54);
		if (!(reach >= SensorMemory.ReadSingle(memory, instance + 0x3C)))
			memory.WriteUInt16(instance + 8, (ushort)(memory.ReadUInt16(instance + 8) | 1));
	}

	/// <summary>The 0x006363F8 sound of the raising step: in modes 3 to 5 sound 0x457, in modes 6 and 7 sound 0x46C, in modes 8 to 10 sound 0x48A, at the object's position.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006363F8)]
	public static void PlayRaiseSound(uint instance, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		PlayModeSound(instance, host, 0x457, 0x46C, 0x48A);
	}

	/// <summary>The 0x00636458 sound of the lowering step: in modes 3 to 5 sound 0x458, in modes 6 and 7 sound 0x46D, in modes 8 to 10 sound 0x48B, at the object's position.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636458)]
	public static void PlayLowerSound(uint instance, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(host);
		PlayModeSound(instance, host, 0x458, 0x46D, 0x48B);
	}

	private static void PlayModeSound(uint instance, ISensorObjectsHost host, uint early, uint middle, uint late)
	{
		uint mode = host.GetCurrentMode();
		if (mode > 0xF)
			return;
		uint sound = mode switch
		{
			>= 3 and <= 5 => early,
			6 or 7 => middle,
			>= 8 and <= 10 => late,
			_ => 0,
		};
		if (sound != 0)
			host.PlayObjectSound(sound, instance, instance + 0x38, 0, 0);
	}

	private static byte[] BuildRecord(uint instance, INativeMemory memory)
	{
		byte[] record = new byte[12];
		record[0] = 5;
		record[1] = 3;
		BitConverter.TryWriteBytes(record.AsSpan(2), memory.ReadUInt16(instance + 0x1C));
		BitConverter.TryWriteBytes(record.AsSpan(4), memory.ReadUInt16(SwitchIdGlobal));
		BitConverter.TryWriteBytes(record.AsSpan(8), memory.ReadUInt16(instance + 0xC8));
		record[10] = memory.ReadByte(SwitchAreaGlobal);
		record[11] = 1;
		return record;
	}
}

/// <summary>
/// The <c>bm_fs_obj_o_sensor01</c> panel on vtable <c>0x00B2C6E0</c>: a field entity that slides its sensor plate up and draws it with
/// three lit parts. Its textures come from the <c>fs_obj_o_sensor01r</c>, <c>02</c> and <c>02r</c> archives.
/// </summary>
public static class OSensor01Object
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B2C6E0;

	/// <summary>The global holding the type name the constructor stores at +4.</summary>
	public const uint TypeName = 0x009C64A8;

	/// <summary>The loader record the archive is constructed from.</summary>
	public const uint LoaderRecord = 0x009C6498;

	/// <summary>The global holding the parent handed to the base constructor.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The global holding the texture table (eight bytes per entry).</summary>
	public const uint TextureTableGlobal = 0x00A8F0E8;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8F0EC;

	/// <summary>The global holding the index of the overlay texture entry.</summary>
	public const uint OverlayIndexGlobal = 0x00A8F0F0;

	/// <summary>The global holding the per-update step of the fade ramp.</summary>
	public const uint FadeStepGlobal = 0x00A8F0E4;

	/// <summary>The size of the object.</summary>
	public const int Size = 0xF8;

	private const uint SpawnSlot = 0x14;

	/// <summary>The 0x006364B8 limits setup: stores 1.0, 8.0 and 1.5 in the three float globals at 0x00A8F0D4.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006364B8)]
	public static void InitializeLimits(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(0x00A8F0D4, 0x3F800000);
		memory.WriteUInt32(0x00A8F0D8, 0x41000000);
		memory.WriteUInt32(0x00A8F0DC, 0x3FC00000);
	}

	/// <summary>The 0x00636AD8 fade step setup: stores the float 0.2666667 in <see cref="FadeStepGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00636AD8)]
	public static void InitializeFadeStep(INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(FadeStepGlobal, 0x3E888889);
	}

	/// <summary>The 0x006364D8 deleting destructor: runs <see cref="Destroy"/>, then frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006364D8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, ISensorObjectsHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006364FC destructor: stores <see cref="Vtable"/> and runs the base destructor (0x006361C8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006364FC)]
	public static void Destroy(uint instance, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, Vtable);
		host.DestroySensorBase(instance);
	}

	/// <summary>
	/// The 0x0063654C raising step (vtable slot 14): adds 1310 to the integer at +0xEC (truncated), runs the fade ramp and then counts down
	/// the delay at +0xE8; once it has run out the float at +0x3C gains 1.0 and the delay is cleared.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0063654C)]
	public static void RaiseStep(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		double sum = (double)unchecked((int)memory.ReadUInt32(instance + 0xEC)) + 1310.0;
		memory.WriteUInt32(instance + 0xEC, unchecked((uint)FloatingPointMath.TruncateToInt32(sum)));
		StepFade(instance, memory);
		int delay = unchecked((int)memory.ReadUInt32(instance + 0xE8));
		if (delay > 0)
		{
			memory.WriteUInt32(instance + 0xE8, unchecked((uint)(delay - 1)));
			return;
		}

		SensorMemory.WriteSingle(memory, instance + 0x3C, (float)(1.0 + SensorMemory.ReadSingle(memory, instance + 0x3C)));
		memory.WriteUInt32(instance + 0xE8, 0);
	}

	/// <summary>
	/// The 0x006365B8 fade ramp: with bit 0 of the flags at +0xF4 set, the float at +0xF0 gains the step global and is capped at 4.0 (clearing
	/// the bit when it exceeds it); with the bit clear it loses the step and bottoms out at zero (setting the bit when it falls below).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006365B8)]
	public static void StepFade(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		uint flags = memory.ReadUInt32(instance + 0xF4);
		double step = SensorMemory.ReadSingle(memory, FadeStepGlobal);
		if ((flags & 1) != 0)
		{
			double value = step + SensorMemory.ReadSingle(memory, instance + 0xF0);
			if (value > 4.0)
			{
				memory.WriteUInt32(instance + 0xF0, 0x40800000);
				memory.WriteUInt32(instance + 0xF4, flags & 0xFFFFFFFE);
			}
			else
			{
				SensorMemory.WriteSingle(memory, instance + 0xF0, (float)value);
			}

			return;
		}

		double lowered = (double)SensorMemory.ReadSingle(memory, instance + 0xF0) - step;
		if (lowered >= 0.0)
		{
			SensorMemory.WriteSingle(memory, instance + 0xF0, (float)lowered);
			return;
		}

		memory.WriteUInt32(instance + 0xF0, 0);
		memory.WriteUInt32(instance + 0xF4, flags | 1);
	}

	/// <summary>The 0x0063662C lowering step (vtable slot 15): adds 0x28F to the integer at +0xEC and runs the fade ramp.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x0063662C)]
	public static void LowerStep(uint instance, INativeMemory memory)
	{
		ArgumentNullException.ThrowIfNull(memory);
		memory.WriteUInt32(instance + 0xEC, unchecked(memory.ReadUInt32(instance + 0xEC) + 0x28F));
		StepFade(instance, memory);
	}

	/// <summary>
	/// The 0x00636644 draw (vtable slot 2): when the draw check (slot 9) passes, draws the plate with the texture entry chosen by the id at
	/// +0x8C, then its four lit child parts with the overlay entry's texture (by the delay at +0xE8) and the two swinging arms offset by +0xF0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636644)]
	public static void Draw(uint instance, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (!SensorMemory.PassesDrawCheck(instance, memory, host))
			return;
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BindTextures(memory.ReadUInt32(unchecked(memory.ReadUInt32(TextureTableGlobal) + memory.ReadUInt32(instance + 0x8C) * 8)));
		uint node = memory.ReadUInt32(instance + 0x34);
		host.TranslateByVector(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.BeginOverlay();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		DrawLitPart(instance, node, 0x1E, memory, host);
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		DrawLitPart(instance, node, 0x3C, memory, host);
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		DrawLitPart(instance, node, 0x5A, memory, host);
		host.PopMatrix();
		host.EndOverlay();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		host.TranslateByVector(node + 8);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0xEC));
		host.BeginOverlay();
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.EndOverlay();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x2C);
		float swing = SensorMemory.ReadSingle(memory, instance + 0xF0);
		host.TranslateMatrix(0, BitConverter.SingleToUInt32Bits((float)((double)swing + SensorMemory.ReadSingle(memory, node + 8))), memory.ReadUInt32(node + 0xC), memory.ReadUInt32(node + 0x10));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		host.TranslateMatrix(0, memory.ReadUInt32(node + 8), memory.ReadUInt32(node + 0xC), BitConverter.SingleToUInt32Bits((float)((double)SensorMemory.ReadSingle(memory, node + 0x10) - swing)));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		host.TranslateMatrix(0, BitConverter.SingleToUInt32Bits((float)((double)SensorMemory.ReadSingle(memory, node + 8) - swing)), memory.ReadUInt32(node + 0xC), memory.ReadUInt32(node + 0x10));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PushMatrix();
		node = memory.ReadUInt32(node + 0x30);
		host.TranslateMatrix(0, memory.ReadUInt32(node + 8), memory.ReadUInt32(node + 0xC), BitConverter.SingleToUInt32Bits((float)((double)swing + SensorMemory.ReadSingle(memory, node + 0x10))));
		host.DrawModelNode(memory.ReadUInt32(node + 4));
		host.PopMatrix();
		host.PopMatrix();
		host.PopMatrix();
	}

	/// <summary>Draws one lit part: binds the overlay entry's texture while the delay at +0xE8 is below <paramref name="limit"/>, translates and draws.</summary>
	private static void DrawLitPart(uint instance, uint node, int limit, INativeMemory memory, ISensorObjectsHost host)
	{
		if (unchecked((int)memory.ReadUInt32(instance + 0xE8)) < limit)
			host.BindTextures(memory.ReadUInt32(unchecked(memory.ReadUInt32(TextureTableGlobal) + memory.ReadUInt32(OverlayIndexGlobal) * 8 + 4)));
		host.TranslateByVector(node + 8);
		host.DrawModelNode(memory.ReadUInt32(node + 4));
	}

	/// <summary>The 0x00636888 release: frees the texture lists and the table in <see cref="TextureTableGlobal"/> (when set), then deletes the archive in <see cref="ArchiveGlobal"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636888)]
	public static void Release(INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint table = memory.ReadUInt32(TextureTableGlobal);
		if (table != 0)
		{
			host.FreeTextureList(memory.ReadUInt32(table));
			host.FreeTextureList(memory.ReadUInt32(table + 0xC));
			host.FreeTextureList(memory.ReadUInt32(table + 8));
			table = memory.ReadUInt32(TextureTableGlobal);
			if (table != 0)
			{
				host.FreeMemory(table);
				memory.WriteUInt32(TextureTableGlobal, 0);
			}
		}

		SensorMemory.ReleaseArchive(ArchiveGlobal, memory, host);
	}

	/// <summary>
	/// The 0x006368F0 factory (cdecl, one argument): allocates the object, constructs it with the parent global and the spawn record and
	/// returns it, or zero when the allocation failed.
	/// </summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object, or zero.</returns>
	[Original(0x006368F0)]
	public static uint Create(uint spawn, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint instance = host.Allocate(Size);
		if (instance == 0)
			return 0;
		Construct(instance, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return instance;
	}

	/// <summary>
	/// The 0x0063696C constructor (thiscall, two arguments): runs the base constructor with <paramref name="parent"/>, stores the vtable and
	/// type name, calls vtable slot 5 with <paramref name="spawn"/>, applies the spawn flags, clamps the id at +0x8C to 0..1, takes the model
	/// from the archive and derives the last frame and draw range, then resets the delay and ramp. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The argument of the base constructor.</param>
	/// <param name="spawn">The spawn record handed to slot 5.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x0063696C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructSensorBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeName));
		host.CallVirtual(instance, memory.ReadUInt32(Vtable + SpawnSlot), [spawn]);
		host.ApplySpawnFlags(instance);
		int id = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		if (id < 0)
			memory.WriteUInt32(instance + 0x8C, 0);
		else if (id >= 2)
			memory.WriteUInt32(instance + 0x8C, 1);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint model = memory.ReadUInt32(memory.ReadUInt32(archive + 0x42C) + 8);
		memory.WriteUInt32(instance + 0x34, model);
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + 0x430) + 4);
		memory.WriteUInt32(instance + 0xBC, motion);
		uint frames = memory.ReadUInt32(motion + 4);
		memory.WriteUInt32(instance + 0xB8, 0x3F800000);
		SensorMemory.WriteSingle(memory, instance + 0xB4, (float)((double)unchecked((int)frames) + (frames >> 31 != 0 ? 4294967296.0f : 0.0f) + -1.0f));
		SensorMemory.SetRange(instance, model, memory);
		memory.WriteUInt32(instance + 0xEC, 0);
		memory.WriteUInt32(instance + 0xF0, 0);
		memory.WriteUInt32(instance + 0xE8, 0x78);
		memory.WriteUInt32(instance + 0xF4, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00636AE4 loader: allocates and constructs the archive from <see cref="LoaderRecord"/>, stores it in <see cref="ArchiveGlobal"/>,
	/// allocates the sixteen-byte texture table (entry words at +4 from the archive, +0, +0xC and +8 from the three texture archives)
	/// and clears the four globals at 0x00A8F0F0.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00636AE4)]
	public static void Load(INativeMemory memory, ISensorObjectsHost host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		uint archive = SensorMemory.LoadArchive(LoaderRecord, host);
		memory.WriteUInt32(ArchiveGlobal, archive);
		uint table = host.NewMemory(0x10);
		memory.WriteUInt32(table + 4, memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(ArchiveGlobal) + 0x42C) + 0xC));
		memory.WriteUInt32(TextureTableGlobal, table);
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal), host.LoadTextureArchive(0x0093379C));
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal) + 0xC, host.LoadTextureArchive(0x009337B4));
		memory.WriteUInt32(memory.ReadUInt32(TextureTableGlobal) + 8, host.LoadTextureArchive(0x009337CC));
		memory.WriteUInt32(0x00A8F0FC, 0);
		memory.WriteUInt32(0x00A8F0F8, 0);
		memory.WriteUInt32(0x00A8F0F4, 0);
		memory.WriteUInt32(OverlayIndexGlobal, 0);
	}
}
