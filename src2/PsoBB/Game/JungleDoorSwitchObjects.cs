using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the jungle main door (<see cref="JungleMainDoorObjects"/>), the numbered plate switch (<see cref="NumberedPlateSwitchObjects"/>) and the flag readout switch (<see cref="FlagReadoutSwitchObjects"/>) at <c>0x006581D4..0x00659144</c>.</summary>
public interface IJungleDoorSwitchHost : INativeObjectHost
{
	/// <summary>0x00829DE0: releases a texture list (list in <c>ecx</c>).</summary>
	void ReleaseTextureList(uint textures);

	/// <summary>0x0082E960: frees a texture list (cdecl, one argument).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x004066A8: the deleting destructor of a model archive (thiscall, flags 1, ret 4).</summary>
	void DeleteArchive(uint archive);

	/// <summary>0x00619DF0: the animated map object constructor (thiscall, parent, ret 4).</summary>
	void ConstructMotionObject(uint instance, uint parent);

	/// <summary>0x0062998C: the ancient key base constructor (thiscall, parent, ret 4).</summary>
	void ConstructKeyBase(uint instance, uint parent);

	/// <summary>0x00629718: applies the spawn record through the key base (thiscall, spawn record, ret 4).</summary>
	void ApplyKeySpawnData(uint instance, uint spawn);

	/// <summary>0x0062974C: reads the key id of the ancient key base (thiscall).</summary>
	void ReadKeyId(uint instance);

	/// <summary>0x006296C8: the ancient key base destructor (thiscall).</summary>
	void DestroyKeyBase(uint instance);

	/// <summary>0x00629A64: normalizes the key id of the ancient key base (thiscall).</summary>
	void NormalizeKeyId(uint instance);

	/// <summary>0x006299FC: the ancient key base update (thiscall).</summary>
	void UpdateKeyBase(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in parameter order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x007B9A88: installs <paramref name="count"/> collider entries read from the template table (thiscall, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl, one argument).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B4F54: registers the object with the field entity list (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity list (cdecl, one argument).</summary>
	void Unregister(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x0065F960: builds the door pose from a 60-byte record (cdecl, record address); returns its handle.</summary>
	uint CreateDoorPose(ReadOnlySpan<byte> record);

	/// <summary>0x006BB450: reads a quest flag of a player (cdecl, player and flag index); 1, 0, or -1 when out of range.</summary>
	int ReadPlayerFlag(uint player, uint index);

	/// <summary>0x006BB394: clears a quest flag of a player (cdecl, player and flag index).</summary>
	void ClearPlayerFlag(uint player, uint index);

	/// <summary>0x00814298: plays a sound at a position (cdecl, sound, position and two flag words).</summary>
	void PlaySound(uint sound, uint position, uint first, uint second);

	/// <summary>0x007B5038: reports a hit record to the entity (thiscall, the four record bytes passed by address, ret 4).</summary>
	void ReportHitRecord(uint instance, uint record);

	/// <summary>0x0068D5A8: the player character of a slot, or zero (cdecl, one argument).</summary>
	uint GetPlayer(uint slot);

	/// <summary>0x0078EA50: the squared distance of two positions in the horizontal plane (cdecl, two addresses), returned in st0.</summary>
	double PlanarDistanceSquared(uint first, uint second);

	/// <summary>0x007BA468: whether the object is within draw range (thiscall, two arguments, ret 8).</summary>
	uint CheckDraw(uint instance, uint first, uint second);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a loader record (thiscall, five arguments; the last three are zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x005B90D0: finishes the archive's models (thiscall).</summary>
	void PrepareArchive(uint archive);

	/// <summary>0x008009DC: loads a texture archive by name (cdecl, one argument); returns its texture list.</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a loaded texture archive (cdecl, one argument).</summary>
	void ReleaseTextureArchive(uint textures);

	/// <summary>0x00807E78: the sound index of the current area (cdecl).</summary>
	uint GetAreaSoundIndex();

	/// <summary>0x0061CDB0: the debug print, a native no-op (cdecl, flags, format and value).</summary>
	void PrintDebug(uint flags, uint format, uint value);

	/// <summary>0x0050981C: creates a light at a position (cdecl, position, two values); returns its handle.</summary>
	uint CreateLight(ReadOnlySpan<float> position, uint first, uint second);

	/// <summary>0x0066F3D4: creates the plate animator (cdecl, mode, model and count); returns it.</summary>
	uint CreateAnimator(uint mode, uint model, uint count);

	/// <summary>0x00508F48: hides an effect record by setting bit 0 of its word +0x2C (thiscall).</summary>
	void HideEffect(uint effect);

	/// <summary>0x00509580: shows an effect record by clearing bit 0 of its word +0x2C (thiscall).</summary>
	void ShowEffect(uint effect);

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

	/// <summary>0x0082D710: sets the four-float render color from the record at <paramref name="color"/> (cdecl).</summary>
	void SetRenderColor(uint color);

	/// <summary>0x0081A588: sets the texture frame of the model part at <paramref name="part"/> to <paramref name="frame"/> (cdecl, two arguments).</summary>
	void SetModelFrame(uint part, uint frame);

	/// <summary>0x00835F78: resets the texture slot tables (the caller passes <c>ecx</c> = 0).</summary>
	void ResetTextureSlots();

	/// <summary>0x0083603C: releases the texture slots in use.</summary>
	void ReleaseTextureSlots();
}

/// <summary>The jungle main door (vtable <c>0x00B32340</c>): a door that opens when the three gate flags of the player are all set, with its archive and texture loader.</summary>
public static class JungleMainDoorObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B32340;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B32354;

	/// <summary>The type name global the constructor stores at +4.</summary>
	public const uint TypeNameGlobal = 0x009C7C98;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The loaded texture list and model archive globals.</summary>
	public const uint TexturesGlobal = 0x00A8F7B8, ArchiveGlobal = 0x00A8F7BC;

	/// <summary>The three tuning floats <see cref="InitializeTuning"/> stores.</summary>
	public const uint TuningFirstGlobal = 0x00A8F7AC, TuningSecondGlobal = 0x00A8F7B0, TuningThirdGlobal = 0x00A8F7B4;

	/// <summary>The loader record of the archive and the name of the texture archive.</summary>
	public const uint LoaderRecord = 0x009C7C88, TextureName = 0x00937C28;

	/// <summary>The collider template table the constructor installs.</summary>
	public const uint ColliderTable = 0x009C7C9C;

	/// <summary>The three gate flag indices, the session state global they are read for, and the squared reach of the player check (a float).</summary>
	public const uint FlagTable = 0x00937B60, PlayerStateGlobal = 0x00A9CD68, ReachSquaredGlobal = 0x00937B78;

	/// <summary>The current player group, the hit record table pointer and the camera pointer.</summary>
	public const uint PlayerGroupGlobal = 0x00AAFCA0, HitTableGlobal = 0x00AB02BC, CameraGlobal = 0x00A48A54;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	/// <summary>The 0x006581D4 release of the loaded texture list (0x00A8F7B8) and model archive (0x00A8F7BC); each global is cleared.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006581D4)]
	public static void ReleaseResources(INativeMemory memory, IJungleDoorSwitchHost host)
	{
		if (memory.ReadUInt32(TexturesGlobal) != 0)
		{
			host.ReleaseTextureList(memory.ReadUInt32(TexturesGlobal));
			host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
			memory.WriteUInt32(TexturesGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00658218 factory (cdecl, one argument): allocates 0xE0 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00658218)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint block = host.Allocate(0xE0);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00658294 constructor (thiscall, parent and spawn record, ret 8): runs the animated map object constructor, stores the vtable and type name, applies the
	/// spawn record through the vtable, takes the motion of archive entry 0, installs one collider, registers the object and builds the door pose (+0xDC) from a
	/// 60-byte record copied from the spawn record. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00658294)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		host.ConstructMotionObject(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		memory.WriteUInt32(instance + 0xB8, 0x3F800000);
		memory.WriteUInt32(instance + 0xBC, motion);
		memory.WriteUInt32(instance + 0xB4, 0);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		memory.WriteUInt32(instance + 0xC0, 0x44480000);
		memory.WriteUInt32(instance + 0xC4, 0x42F00000);
		memory.WriteUInt32(instance + 0xD4, 0);
		memory.WriteUInt32(instance + 0xD8, 0);
		Span<byte> record = stackalloc byte[0x3C];
		BitConverter.TryWriteBytes(record, memory.ReadUInt16(spawn));
		BitConverter.TryWriteBytes(record[2..], memory.ReadUInt16(spawn + 2));
		BitConverter.TryWriteBytes(record[4..], memory.ReadUInt16(spawn + 4));
		BitConverter.TryWriteBytes(record[6..], memory.ReadUInt16(spawn + 6));
		BitConverter.TryWriteBytes(record[8..], memory.ReadUInt16(spawn + 8));
		BitConverter.TryWriteBytes(record[10..], memory.ReadUInt16(spawn + 0xA));
		for (uint offset = 0xC; offset <= 0x20; offset += 4)
			BitConverter.TryWriteBytes(record[(int)offset..], memory.ReadUInt32(spawn + offset));
		BitConverter.TryWriteBytes(record[0x24..], 0x43200000u);
		BitConverter.TryWriteBytes(record[0x28..], 0x42C80000u);
		BitConverter.TryWriteBytes(record[0x2C..], 0x42200000u);
		BitConverter.TryWriteBytes(record[0x30..], 2u);
		BitConverter.TryWriteBytes(record[0x34..], memory.ReadUInt32(spawn + 0x34));
		BitConverter.TryWriteBytes(record[0x38..], memory.ReadUInt32(spawn + 0x38));
		memory.WriteUInt32(instance + 0xDC, host.CreateDoorPose(record));
		return instance;
	}

	/// <summary>The 0x00658408 entry that runs <see cref="ClearGateFlags"/>.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658408)]
	public static void ClearGateFlagsEntry(INativeMemory memory, IJungleDoorSwitchHost host) => ClearGateFlags(memory, host);

	/// <summary>The 0x006585E4 reset: clears the three gate flags (0x00937B60) of the player in 0x00A9CD68.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006585E4)]
	public static void ClearGateFlags(INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint player = memory.ReadUInt32(PlayerStateGlobal);
		for (uint offset = 0; offset < 0xC; offset += 4)
			host.ClearPlayerFlag(player, memory.ReadUInt32(FlagTable + offset));
	}

	/// <summary>
	/// The 0x00658410 update: while the open bit (+0xD0 bit 0) is clear it counts the gate flags set for the player (+0xD4), plays the sound 0x4DF at the position
	/// when the count rose or changed to a non-zero value, and when all three are set looks through the four players of the current group for one within the reach;
	/// finding one sets the open bit and reports a hit record (1 and the hit table word of the id at +0x80) to the object. Leaves the bit clear otherwise.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658410)]
	public static void Update(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		if ((memory.ReadUInt32(instance + 0xD0) & 1) != 0)
			return;
		uint player = memory.ReadUInt32(PlayerStateGlobal);
		uint previous = memory.ReadUInt32(instance + 0xD4);
		memory.WriteUInt32(instance + 0xD4, 0);
		for (uint offset = 0; offset < 0xC; offset += 4)
		{
			if (host.ReadPlayerFlag(player, memory.ReadUInt32(FlagTable + offset)) != 0)
				memory.WriteUInt32(instance + 0xD4, memory.ReadUInt32(instance + 0xD4) + 1);
		}

		int count = unchecked((int)memory.ReadUInt32(instance + 0xD4));
		if (count > 0 && count != unchecked((int)previous))
		{
			host.PlaySound(0x4DF, instance + 0x38, 0, 0);
			count = unchecked((int)memory.ReadUInt32(instance + 0xD4));
		}

		if (count == 3)
		{
			for (uint slot = 0; slot < 4; slot++)
			{
				uint candidate = host.GetPlayer(slot);
				if (candidate != 0 && memory.ReadUInt32(PlayerGroupGlobal) == memory.ReadUInt32(candidate + 0x3F0)
					&& !(host.PlanarDistanceSquared(candidate + 0x38, instance + 0x38) >= F(memory.ReadUInt32(ReachSquaredGlobal))))
				{
					memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(instance + 0xD0) | 1);
					ReportOpen(instance, memory, host);
					return;
				}
			}
		}

		memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(instance + 0xD0) & 0xFFFFFFFE);
	}

	/// <summary>Reports the hit record of the linked id (+0x80, word +4) to the object when it is linked and the id lies in 0..0xB9F; reads the table word without a bounds guard beyond that.</summary>
	private static void ReportOpen(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint link = memory.ReadUInt32(instance + 0x80);
		if (link == 0)
			return;
		int id = unchecked((short)memory.ReadUInt16(link + 4));
		if (id < 0 || id > 0xB9F)
			return;
		uint table = memory.ReadUInt32(HitTableGlobal);
		uint second = memory.ReadUInt16(table + (uint)id * 4 + 2);
		host.ReportHitRecord(instance, 1u | (second << 16));
	}

	/// <summary>
	/// The 0x00658578 draw check (vtable slot 0x24, two float arguments passed through, ret 8): returns 1 when the square of the second argument exceeds the planar
	/// squared distance from the object to the camera position (+0x178 of the camera global), otherwise the result of the draw range check on the same arguments.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument (raw float bits).</param>
	/// <param name="second">The second argument (raw float bits).</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The check result.</returns>
	[Original(0x00658578)]
	public static uint CheckDrawRange(uint instance, uint first, uint second, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		double distance = host.PlanarDistanceSquared(instance + 0x38, memory.ReadUInt32(CameraGlobal) + 0x178);
		double reach = F(second);
		if (reach * reach > distance)
			return 1;
		return host.CheckDraw(instance, first, second);
	}

	/// <summary>The 0x006585C4 initializer of the three tuning floats (1.0, 8.0, 1.5 at 0x00A8F7AC, 0x00A8F7B0 and 0x00A8F7B4).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x006585C4)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The 0x0065860C resource loader: allocates 0x440 bytes and, when that works, constructs the model archive from the loader record (mode 1); stores it in
	/// 0x00A8F7BC (zero on failure), finishes its models when it exists and stores the texture list of the texture archive in 0x00A8F7B8.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065860C)]
	public static void LoadResources(INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint block = host.New(0x440);
		uint archive = 0;
		if (block != 0)
		{
			host.LoadBml(block, 1, LoaderRecord);
			archive = block;
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
			host.PrepareArchive(archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureName));
	}
}

/// <summary>The numbered plate switch (vtable <c>0x00B32440</c>): an ancient key subclass that shows its plate number, with its resource loader, updates and the two draw states.</summary>
public static class NumberedPlateSwitchObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B32440;

	/// <summary>The type name global the constructor stores at +4, and the collider template table it installs.</summary>
	public const uint TypeNameGlobal = 0x009C7DA0, ColliderTable = 0x009C7DA4;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The word counter that numbers the plates, and the three tuning floats <see cref="InitializeTuning"/> stores.</summary>
	public const uint PlateCounterGlobal = 0x00A8F7EC, TuningFirstGlobal = 0x00A8F7D8, TuningSecondGlobal = 0x00A8F7DC, TuningThirdGlobal = 0x00A8F7E0;

	/// <summary>The plate animator, the frame stamp it last applied, and the live frame stamp.</summary>
	public const uint AnimatorGlobal = 0x00A8F7E4, AppliedFrameStampGlobal = 0x00A8F7E8, FrameStampGlobal = 0x00A9C4EC;

	/// <summary>The archive, its three models (0x00A8F7F4, 0x00A8F7F8, 0x00A8F7FC) and the texture list.</summary>
	public const uint ArchiveGlobal = 0x00A8F7F0, FloorModelGlobal = 0x00A8F7F4, ArrowModelGlobal = 0x00A8F7F8, NumberModelGlobal = 0x00A8F7FC, TexturesGlobal = 0x00A8F800;

	/// <summary>The loader record of the archive and the name of the texture archive.</summary>
	public const uint LoaderRecord = 0x009C7D90, TextureName = 0x00937CD8;

	/// <summary>The plate number colors (16 bytes each), the color drawn after the number, the lift float and the debug format.</summary>
	public const uint PlateColors = 0x009C7CE0, ResetColor = 0x009FF9B0, LiftGlobal = 0x00937C4C, PositionLiftGlobal = 0x00937C50, PlateFormat = 0x00937CC8;

	/// <summary>The render flags word the draws raise bit 4 of, and the global that saves it.</summary>
	public const uint RenderFlagsGlobal = 0x00AF034C, SavedRenderFlagsGlobal = 0x00AAB518;

	/// <summary>The sound table indexed by the area sound index (12 bytes per entry).</summary>
	public const uint SoundTable = 0x00932184;

	/// <summary>The latch byte, the list heads it fills and the third list source the id lookup reads.</summary>
	public const uint ListLatchGlobal = 0x00A8F7C4, ListHeadsGlobal = 0x00A8F7C8, ListSourcesGlobal = 0x00ACA34C;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static uint VirtualSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>Clamps a signed value to 0..9 the way the original compares it (greater than 0 keeps, less than 9 keeps).</summary>
	internal static uint ClampPlate(uint value)
	{
		int number = unchecked((int)value);
		if (!(number > 0))
			number = 0;
		if (!(number < 9))
			number = 9;
		return unchecked((uint)number);
	}

	/// <summary>The 0x006586B0 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006586B0)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IJungleDoorSwitchHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006586D4 destructor: stores the vtable, unregisters the entity, releases its colliders, marks the light at +0xF8 for release and clears it, and runs the key base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006586D4)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		NativeObjects.ReleaseChild(instance, 0xF8, memory);
		host.DestroyKeyBase(instance);
	}

	/// <summary>The 0x00658760 step (vtable slot 0x38): adds 0x14 to +0xF4 and 0x200 to +0xF0.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00658760)]
	public static void Advance(uint instance, INativeMemory memory)
	{
		memory.WriteUInt32(instance + 0xF4, memory.ReadUInt32(instance + 0xF4) + 0x14);
		memory.WriteUInt32(instance + 0xF0, memory.ReadUInt32(instance + 0xF0) + 0x200);
	}

	/// <summary>The 0x00658784 press (vtable slot 0x40): plays the sound of the area sound index (12-byte table at 0x00932184) at the position and sets +0xE8 to 1.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658784)]
	public static void Press(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint index = host.GetAreaSoundIndex();
		host.PlaySound(memory.ReadUInt32(unchecked(SoundTable + index * 12)), instance + 0x38, 0, 0);
		memory.WriteUInt32(instance + 0xE8, 1);
	}

	/// <summary>The 0x006587B8 entry (vtable slot 1): runs the virtual function at vtable slot 0x58.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006587B8)]
	public static void RunUpdateSlot(uint instance, INativeMemory memory, IJungleDoorSwitchHost host) =>
		host.CallVirtual(instance, VirtualSlot(memory, instance, 0x58), []);

	/// <summary>The 0x006587C0 update (vtable slot 0x58): runs the key base update.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006587C0)]
	public static void UpdateKeyState(uint instance, IJungleDoorSwitchHost host) => host.UpdateKeyBase(instance);

	/// <summary>
	/// The 0x006587C8 draw (vtable slot 2): runs the draw check (slot 0x24, 400.0 and 20.0); when it fails hides the light effect at +0xF8, otherwise shows it
	/// and draws the plate for the state at +0xD4 (0: <see cref="DrawIdle"/>, 1: <see cref="DrawPressed"/>, anything else nothing).
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006587C8)]
	public static void Draw(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		if (host.CallVirtual(instance, VirtualSlot(memory, instance, 0x24), [0x43C80000, 0x41A00000]) == 0)
		{
			uint hidden = memory.ReadUInt32(instance + 0xF8);
			if (hidden != 0)
				host.HideEffect(hidden);
			return;
		}

		uint effect = memory.ReadUInt32(instance + 0xF8);
		if (effect != 0)
			host.ShowEffect(effect);
		uint state = memory.ReadUInt32(instance + 0xD4);
		if (state == 0)
			DrawIdle(instance, memory, host);
		else if (state == 1)
			DrawPressed(instance, memory, host);
	}

	/// <summary>
	/// The 0x00658824 pressed draw: refreshes the plate animator when the frame stamp (0x00A9C4EC) changed, binds the textures and draws the floor model, then the arrow
	/// model (turned by +0xF0) and the numbered model with the plate color and the number frame, and steps the animator down again.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658824)]
	public static void DrawPressed(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint stamp = memory.ReadUInt32(FrameStampGlobal);
		if (stamp != memory.ReadUInt32(AppliedFrameStampGlobal))
		{
			uint animator = memory.ReadUInt32(AnimatorGlobal);
			if (animator != 0)
			{
				host.CallVirtual(animator, VirtualSlot(memory, animator, 8), [0, 0x14]);
				stamp = memory.ReadUInt32(FrameStampGlobal);
			}

			memory.WriteUInt32(AppliedFrameStampGlobal, stamp);
		}

		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		uint current = memory.ReadUInt32(AnimatorGlobal);
		if (current != 0)
		{
			host.ResetTextureSlots();
			uint held = memory.ReadUInt32(AnimatorGlobal);
			host.CallVirtual(held, VirtualSlot(memory, held, 0xC), [0xE]);
		}

		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(FloorModelGlobal));
		DrawNumber(instance, memory, host, true);
		uint last = memory.ReadUInt32(AnimatorGlobal);
		if (last != 0)
		{
			host.CallVirtual(last, VirtualSlot(memory, last, 0x10), []);
			host.ReleaseTextureSlots();
		}
	}

	/// <summary>The 0x0065893C idle draw: binds the textures and draws the floor model, then the numbered model with the plate color and the number frame.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065893C)]
	public static void DrawIdle(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.DrawModel(memory.ReadUInt32(FloorModelGlobal));
		DrawNumber(instance, memory, host, false);
	}

	/// <summary>The shared tail of the two draws: the render state off, the plate color, (pressed: the turned arrow model), the number frame and model, the reset color and the state restored.</summary>
	private static void DrawNumber(uint instance, INativeMemory memory, IJungleDoorSwitchHost host, bool pressed)
	{
		host.DisableRenderState();
		memory.WriteUInt32(SavedRenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal));
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(RenderFlagsGlobal) | 0x10);
		host.SetRenderColor(unchecked(memory.ReadUInt32(instance + 0x8C) * 16 + PlateColors));
		if (pressed)
		{
			host.DrawModel(memory.ReadUInt32(ArrowModelGlobal));
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0xF0));
		}

		uint number = memory.ReadUInt32(NumberModelGlobal);
		host.SetModelFrame(memory.ReadUInt32(number + 4), memory.ReadUInt16(instance + 0x8C));
		host.DrawModel(memory.ReadUInt32(NumberModelGlobal));
		host.SetRenderColor(ResetColor);
		memory.WriteUInt32(RenderFlagsGlobal, memory.ReadUInt32(SavedRenderFlagsGlobal));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x006589E0 slot 0x60 handler: normalizes the key id, copies the position to +0x74..+0x7C lifted by the float at 0x00937C50 on +0x78, prints the plate number
	/// and clamps it (+0x8C) to 0..9.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006589E0)]
	public static void RefreshPlate(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		host.NormalizeKeyId(instance);
		float lifted = (float)((double)ReadSingle(memory, PositionLiftGlobal) + ReadSingle(memory, instance + 0x3C));
		memory.WriteUInt32(instance + 0x78, BitConverter.SingleToUInt32Bits(lifted));
		memory.WriteUInt32(instance + 0x74, memory.ReadUInt32(instance + 0x38));
		memory.WriteUInt32(instance + 0x7C, memory.ReadUInt32(instance + 0x40));
		host.PrintDebug(0x130022, PlateFormat, memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance + 0x8C, ClampPlate(memory.ReadUInt32(instance + 0x8C)));
	}

	/// <summary>The 0x00658A3C release: deletes the plate animator (virtual slot 0 with flags 1) and the archive, releases the texture archive and clears the globals including the applied frame stamp.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658A3C)]
	public static void ReleaseResources(INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint animator = memory.ReadUInt32(AnimatorGlobal);
		if (animator != 0)
		{
			host.CallVirtual(animator, VirtualSlot(memory, animator, 0), [1]);
			memory.WriteUInt32(AnimatorGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive);
		memory.WriteUInt32(ArchiveGlobal, 0);
		host.ReleaseTextureArchive(memory.ReadUInt32(TexturesGlobal));
		memory.WriteUInt32(TexturesGlobal, 0);
		memory.WriteUInt32(AppliedFrameStampGlobal, 0);
	}

	/// <summary>The 0x00658A90 factory (cdecl, one argument): allocates 0xFC bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00658A90)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint block = host.Allocate(0xFC);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00658B0C constructor (thiscall, parent and spawn record, ret 8): runs the key base constructor, stores the vtable and type name, applies the spawn record,
	/// numbers the plate from the word counter (+0xA), clamps the plate number (+0x8C) to 0..9, installs one collider, sets bit 30 of +0x30, registers the object, creates the
	/// light above it (+0xF8) and sets +0x98 to 3. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00658B0C)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		host.ConstructKeyBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.ApplyKeySpawnData(instance, spawn);
		ushort plate = memory.ReadUInt16(PlateCounterGlobal);
		memory.WriteUInt32(instance + 0xEC, 0x14);
		memory.WriteUInt32(instance + 0xE8, 0);
		memory.WriteUInt32(instance + 0xF0, 0);
		memory.WriteUInt32(instance + 0xF4, 0);
		memory.WriteUInt32(instance + 0xF8, 0);
		uint number = memory.ReadUInt32(instance + 0x8C);
		memory.WriteUInt16(instance + 0xA, plate);
		memory.WriteUInt16(PlateCounterGlobal, unchecked((ushort)(plate + 1)));
		memory.WriteUInt32(instance + 0x8C, ClampPlate(number));
		host.InitializeColliders(instance, ColliderTable, 1);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		float lifted = (float)((double)ReadSingle(memory, LiftGlobal) + ReadSingle(memory, instance + 0x3C));
		Span<float> position = [ReadSingle(memory, instance + 0x38), lifted, ReadSingle(memory, instance + 0x40)];
		memory.WriteUInt32(instance + 0xF8, host.CreateLight(position, 0x60, 0x40));
		memory.WriteUInt32(instance + 0x98, 3);
		return instance;
	}

	/// <summary>
	/// The 0x00658C40 activation by plate number: on first use latches the three list sources (0x00ACA350, 0x00ACA354, 0x00ACA34C) into 0x00A8F7C8; then walks each list
	/// (children at +0x18, links at +0x10) for the entry of this type (0x009C7DA0) whose word +0xA equals <paramref name="plate"/> and sets its +0xE8 to 1. Walks on while the next list head is non-zero.
	/// </summary>
	/// <param name="plate">The plate number (low word).</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x00658C40)]
	public static void ActivatePlate(uint plate, INativeMemory memory)
	{
		ushort wanted = unchecked((ushort)plate);
		byte latch = memory.ReadByte(ListLatchGlobal);
		if ((latch & 1) == 0)
		{
			memory.WriteUInt32(ListHeadsGlobal, memory.ReadUInt32(0x00ACA350));
			memory.WriteUInt32(ListHeadsGlobal + 4, memory.ReadUInt32(0x00ACA354));
			memory.WriteUInt32(ListHeadsGlobal + 8, memory.ReadUInt32(ListSourcesGlobal));
			memory.WriteByte(ListLatchGlobal, unchecked((byte)(latch | 1)));
		}

		uint found = 0;
		uint slot = ListHeadsGlobal;
		for (uint head = memory.ReadUInt32(slot); head != 0 && found == 0; head = memory.ReadUInt32(slot))
		{
			uint typeName = memory.ReadUInt32(TypeNameGlobal);
			uint link = memory.ReadUInt32(head + 0x18);
			while (link != 0)
			{
				uint entry = link;
				link = memory.ReadUInt32(entry + 0x10);
				if (typeName == memory.ReadUInt32(entry + 4) && memory.ReadUInt16(entry + 0xA) == wanted)
				{
					found = entry;
					break;
				}
			}

			slot += 4;
		}

		if (found != 0)
			memory.WriteUInt32(found + 0xE8, 1);
	}

	/// <summary>The 0x00658CE0 initializer of the three tuning floats (1.0, 8.0, 1.5 at 0x00A8F7D8, 0x00A8F7DC and 0x00A8F7E0).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x00658CE0)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The 0x00658D00 resource loader: allocates 0x440 bytes and, when that works, constructs the archive from the loader record (mode 5); stores it in 0x00A8F7F0 (zero on failure),
	/// loads the texture archive, takes the models of entries 1, 2 and 0, clears the plate counter, applied stamp and animator and creates the animator from the second model.
	/// Reads the models through the global without a guard, so a failed allocation asks for entries of a null archive like the original.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658D00)]
	public static void LoadResources(INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint block = host.New(0x440);
		uint archive = 0;
		if (block != 0)
		{
			host.LoadBml(block, 5, LoaderRecord);
			archive = block;
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureName));
		memory.WriteUInt32(FloorModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1));
		memory.WriteUInt32(ArrowModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 2));
		memory.WriteUInt32(NumberModelGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt16(PlateCounterGlobal, 0);
		memory.WriteUInt32(AppliedFrameStampGlobal, 0);
		memory.WriteUInt32(AnimatorGlobal, 0);
		memory.WriteUInt32(AnimatorGlobal, host.CreateAnimator(1, memory.ReadUInt32(ArrowModelGlobal), 0xE));
	}
}

/// <summary>The flag readout switch (vtable <c>0x00B32560</c>): an ancient key subclass that reads one of three quest flags, with its factory, constructor, destructors, draw and readout print.</summary>
public static class FlagReadoutSwitchObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B32560;

	/// <summary>The vtable slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint SpawnRecordSlotAddress = 0x00B32574;

	/// <summary>The type name global the constructor stores at +4, and the collider template table it installs.</summary>
	public const uint TypeNameGlobal = 0x009C7E08, ColliderTable = 0x009C7E0C;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The archive global that 0x00658E8C releases.</summary>
	public const uint ArchiveGlobal = 0x00A8F80C;

	/// <summary>The three flag ids, the readout debug format and the readout flags.</summary>
	public const uint FlagTable = 0x00937B60, ReadoutFormat = 0x00937D84;

	private static uint VirtualSlot(INativeMemory memory, uint instance, uint slot) => memory.ReadUInt32(memory.ReadUInt32(instance) + slot);

	/// <summary>Clamps a signed value to 0..2 the way the original compares it (greater than 0 keeps, less than 2 keeps).</summary>
	private static uint ClampFlag(uint value)
	{
		int number = unchecked((int)value);
		if (!(number > 0))
			number = 0;
		if (!(number < 2))
			number = 2;
		return unchecked((uint)number);
	}

	/// <summary>The 0x00658E00 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658E00)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IJungleDoorSwitchHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00658E24 destructor: stores the vtable, unregisters the entity, releases its colliders and runs the key base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658E24)]
	public static void Destroy(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.Unregister(instance);
		host.ReleaseColliders(instance);
		host.DestroyKeyBase(instance);
	}

	/// <summary>The 0x00658E8C release of the archive in 0x00A8F80C (deleted when set); the global is cleared.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658E8C)]
	public static void ReleaseArchive(INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
			host.DeleteArchive(archive);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00658EAC factory (cdecl, one argument): allocates 0xF0 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00658EAC)]
	public static uint Create(uint spawn, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint block = host.Allocate(0xF0);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00658F28 constructor (thiscall, parent and spawn record, ret 8): runs the key base constructor, stores the vtable and type name, applies the spawn record through the
	/// vtable, reads the key id, installs one collider, registers the object, clears +0xD0, clamps the raw flag index (+0x84) to 0..2 into +0xC8 and clears +0xE8 and +0xEC. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00658F28)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		host.ConstructKeyBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		host.ReadKeyId(instance);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		uint raw = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt32(instance + 0xD0, 0);
		memory.WriteUInt32(instance + 0xC8, ClampFlag(raw));
		memory.WriteUInt32(instance + 0xE8, 0);
		memory.WriteUInt32(instance + 0xEC, 0);
		return instance;
	}

	/// <summary>
	/// The 0x00659000 draw (vtable slot 2): runs the draw check (slot 0x24, with +0xC0 and +0xC4) and continues only when it returns exactly 1; state 0 draws the model of entry 1
	/// with its textures, state 1 draws the models of entries 1 and 0 posed by their motions at the frames +0xE8 and +0xEC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659000)]
	public static void Draw(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		if (host.CallVirtual(instance, VirtualSlot(memory, instance, 0x24), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) != 1)
			return;
		uint state = memory.ReadUInt32(instance + 0xD4);
		if (state == 0)
		{
			host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 1));
			host.PushMatrix();
			host.TranslateByVector(instance + 0x38);
			host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
			host.DrawModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1));
			host.PopMatrix();
			return;
		}

		if (state != 1)
			return;
		host.BindTextures(host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 1));
		host.PushMatrix();
		host.TranslateByVector(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		uint motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1);
		host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + 0xE8));
		host.DisableRenderState();
		model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0);
		motion = host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0);
		host.DrawPosedModel(model, motion, memory.ReadUInt32(instance + 0xEC));
		host.RestoreRenderState();
		host.PopMatrix();
	}

	/// <summary>The 0x00659108 slot 0x60 handler: clamps the raw flag index (+0x84) to 0..2 into +0xC8 and prints the flag id it selects from the table at 0x00937B60.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00659108)]
	public static void PrintFlag(uint instance, INativeMemory memory, IJungleDoorSwitchHost host)
	{
		uint index = ClampFlag(memory.ReadUInt32(instance + 0x84));
		host.PrintDebug(0x130020, ReadoutFormat, memory.ReadUInt32(unchecked(FlagTable + index * 4)));
		memory.WriteUInt32(instance + 0xC8, index);
	}
}
