using System;
using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>The native callees of the field door family at <c>0x006572EC..0x006581D4</c>: the fe_obj_door objects (<see cref="FeObjDoorObjects"/>), the switch driven beam doors (<see cref="BeamDoorSwitchObjects"/>) and the beam door panels (<see cref="BeamDoorPanelObjects"/>).</summary>
public interface IFeBeamDoorHost : INativeObjectHost
{
	/// <summary>0x007B4B48: the field entity base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructFieldEntityBase(uint instance, uint parent);

	/// <summary>0x00619DF0: the field door base constructor (thiscall, one argument, ret 4): the parent task.</summary>
	void ConstructDoorBase(uint instance, uint parent);

	/// <summary>0x00619B10: the field door base destructor (thiscall).</summary>
	void DestroyDoorBase(uint instance);

	/// <summary>Calls the virtual function at <paramref name="function"/> (read from the object's vtable) with the object in <c>ecx</c> and the given stack arguments in call order.</summary>
	uint CallVirtual(uint instance, uint function, ReadOnlySpan<uint> arguments);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	void UnregisterEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	void ReleaseColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	void RegisterEntity(uint instance);

	/// <summary>0x007B9A88: initializes the colliders from a template table (thiscall, two arguments, ret 8).</summary>
	void InitializeColliders(uint instance, uint table, uint count);

	/// <summary>0x007B999C: updates the world-space centers of the object's colliders (cdecl).</summary>
	void UpdateColliderCenters(uint instance);

	/// <summary>0x007B52C4: sets bits in the flags of a collider (thiscall, collider index and bits, ret 8).</summary>
	void SetColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x007B52EC: clears bits in the flags of a collider (thiscall, collider index and bits, ret 8).</summary>
	void ClearColliderFlags(uint instance, uint collider, uint bits);

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl operator new); zero on failure.</summary>
	uint New(int size);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> from a file record (thiscall, five arguments, the last three zero, ret 0x14).</summary>
	void LoadBml(uint archive, uint mode, uint record);

	/// <summary>0x005B90D0: prepares a freshly loaded model archive (thiscall).</summary>
	void PrepareArchive(uint archive);

	/// <summary>0x005B8610: the model of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveModel(uint archive, uint index);

	/// <summary>0x005B8624: the texture list of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveTextures(uint archive, uint index);

	/// <summary>0x005B8638: the motion of archive entry <paramref name="index"/> (thiscall on the archive, one argument, ret 4).</summary>
	uint GetArchiveMotion(uint archive, uint index);

	/// <summary>0x004066A8: deletes a model archive through its deleting destructor (thiscall, one argument, ret 4).</summary>
	void DeleteArchive(uint archive, uint flags);

	/// <summary>0x008009DC: loads the texture archive named by the string at <paramref name="name"/> and returns its texture list (cdecl).</summary>
	uint LoadTextureArchive(uint name);

	/// <summary>0x00800B5C: releases a texture list (cdecl).</summary>
	void FreeTextureList(uint textures);

	/// <summary>0x00834C58: prepares a model for drawing (thiscall).</summary>
	void PrepareModel(uint model);

	/// <summary>0x00834F64: releases a prepared model (thiscall).</summary>
	void ReleaseModel(uint model);

	/// <summary>0x0081A630: the index of the texture named by the string at <paramref name="name"/> in a texture list, or -1 (cdecl, two arguments).</summary>
	uint FindTextureIndex(uint textures, uint name);

	/// <summary>0x0081A588: assigns the texture with the given index to a material (cdecl, two arguments).</summary>
	void ApplyMaterialTexture(uint material, uint index);

	/// <summary>0x0066F3D4: creates the model player an animated model set plays through from a kind, a model and a texture index (cdecl, three arguments).</summary>
	uint CreateModelPlayer(uint kind, uint model, uint texture);

	/// <summary>0x00816EEC: whether a switch flag is set (cdecl; the low byte of the result is used).</summary>
	uint GetSwitchFlag(uint flag);

	/// <summary>0x0061CDB0: a one-byte no-op that takes three cdecl arguments (a debug print).</summary>
	void DebugPrint(uint id, uint text, uint value);

	/// <summary>0x0061CDB0: the same no-op, called without any argument.</summary>
	void DebugNoOp();

	/// <summary>0x008056B0: queues a debug marker at the position record with a color and an id (cdecl, five arguments; the last two are zero).</summary>
	void AddDebugMarker(uint position, uint color, uint id);

	/// <summary>0x008144B0: plays a sound for an object at a position (cdecl, five arguments: sound, object, position, two zero words).</summary>
	void PlayEntitySound(uint sound, uint instance, uint position);

	/// <summary>0x0050B7A4: starts effect <paramref name="effect"/> at a position vector the caller built (cdecl, three arguments: the vector, the effect and a flag word).</summary>
	void StartEffectAt(ReadOnlySpan<float> position, uint effect, uint flags);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	void BindTextures(uint textures);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x0082D8BC: rotates a local matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	void RotateLocalMatrixY(Span<float> matrix, uint angle);

	/// <summary>0x00830CD8: sets a local matrix to identity (thiscall).</summary>
	void SetIdentity(Span<float> matrix);

	/// <summary>0x008316B4: adds the vector at <paramref name="position"/> to the translation of a local matrix (matrix in <c>ecx</c>, vector in <c>edx</c>).</summary>
	void AddTranslation(Span<float> matrix, uint position);

	/// <summary>0x00830AA0: transforms <paramref name="vector"/> in place by a local matrix (matrix in <c>ecx</c>, vector in <c>edx</c> and pushed, ret 4).</summary>
	void TransformPoint(Span<float> matrix, Span<float> vector);

	/// <summary>0x00835068: starts a model draw (no arguments).</summary>
	void BeginModelDraw();

	/// <summary>0x00835078: ends a model draw (no arguments).</summary>
	void EndModelDraw();

	/// <summary>0x00835090: draws a model node tree (root in <c>ecx</c>).</summary>
	void DrawModelTree(uint model);

	/// <summary>0x00835574: draws a model node tree posed by a motion at a frame (root in <c>ecx</c>, motion in <c>edx</c>, raw float frame on the stack, ret 4).</summary>
	void DrawPosedModel(uint model, uint motion, uint frame);

	/// <summary>0x0082DBAC: turns render state 0x1C off.</summary>
	void DisableRenderState();

	/// <summary>0x0082DAB0: turns render state 0x1C back on unless it is locked.</summary>
	void RestoreRenderState();

	/// <summary>0x00835F78: starts a motion draw (<c>ecx</c> is zero).</summary>
	void BeginMotion();

	/// <summary>0x0083603C: ends a motion draw.</summary>
	void EndMotion();
}

/// <summary>The fe_obj_door objects (vtable <c>0x00B32168</c>, archive <c>fe_obj_door.gvm</c>): the factory, constructor and the resource routines.</summary>
public static class FeObjDoorObjects
{
	/// <summary>The vtable of the object, and the slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint Vtable = 0x00B32168, SpawnRecordSlotAddress = 0x00B3217C;

	/// <summary>The type name global the constructor stores at +4, and the collider template table it installs.</summary>
	public const uint TypeNameGlobal = 0x009C7BD4, ColliderTable = 0x009C7BD8;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The file record the archive loads from, and the name of the texture archive.</summary>
	public const uint ArchiveRecord = 0x009C7BC4, TextureName = 0x00937A70;

	/// <summary>The three tuning floats <see cref="InitializeTuning"/> stores.</summary>
	public const uint TuningFirstGlobal = 0x00A8F738, TuningSecondGlobal = 0x00A8F73C, TuningThirdGlobal = 0x00A8F740;

	/// <summary>The loaded archive and its texture list.</summary>
	public const uint ArchiveGlobal = 0x00A8F748, TexturesGlobal = 0x00A8F768;

	/// <summary>The models and motions of the archive entries the loader keeps (model entries 4, 3, 0, 1 and 2, then motion entries 0 and 1).</summary>
	public const uint ModelFourGlobal = 0x00A8F74C, ModelThreeGlobal = 0x00A8F750, ModelZeroGlobal = 0x00A8F754, ModelOneGlobal = 0x00A8F758, ModelTwoGlobal = 0x00A8F75C,
		MotionZeroGlobal = 0x00A8F760, MotionOneGlobal = 0x00A8F764;

	/// <summary>
	/// The 0x006572EC resource release: releases the prepared models 1 to 4 of the archive when there is one, releases the texture list and clears it, then deletes
	/// the archive (<c>0x004066A8</c> with 1) and clears its global.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006572EC)]
	public static void ReleaseResources(INativeMemory memory, IFeBeamDoorHost host)
	{
		if (memory.ReadUInt32(ArchiveGlobal) != 0)
		{
			for (uint index = 1; index < 5; index++)
				host.ReleaseModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index));
		}

		host.FreeTextureList(memory.ReadUInt32(TexturesGlobal));
		memory.WriteUInt32(TexturesGlobal, 0);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive == 0)
			return;
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(ArchiveGlobal, 0);
	}

	/// <summary>The 0x00657358 factory (cdecl, one argument): allocates 0xD4 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00657358)]
	public static uint Create(uint spawn, INativeMemory memory, IFeBeamDoorHost host)
	{
		uint block = host.Allocate(0xD4);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x006573D4 constructor (thiscall, parent and spawn record, ret 8): runs the entity base constructor, stores the vtable and type name, applies the spawn
	/// record through the vtable and derives the state: the counters, the draw range 0x50, the lit byte (+0xBC, set when the value at +0x8C is positive and odd),
	/// the switch id (+0xCC, the low byte of +0x84) and the digit (+0xD0, its second byte modulo 10). It then installs one collider, flags the object (bit 30 of +0x30)
	/// and registers it. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x006573D4)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFeBeamDoorHost host)
	{
		host.ConstructFieldEntityBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		uint setting = memory.ReadUInt32(instance + 0x84);
		memory.WriteUInt32(instance + 0xB8, 0);
		memory.WriteUInt32(instance + 0xB4, 0);
		memory.WriteUInt32(instance + 0xAC, 0);
		int value = unchecked((int)memory.ReadUInt32(instance + 0x8C));
		memory.WriteUInt32(instance + 0xC0, 0x50);
		memory.WriteUInt32(instance + 0xB0, 1);
		memory.WriteUInt32(instance + 0xC4, 0);
		int sign = value >> 31;
		int parity = unchecked((value ^ sign) - sign) & 1;
		int lit = unchecked((sbyte)((parity ^ sign) - sign));
		memory.WriteUInt32(instance + 0xC8, 0);
		memory.WriteUInt32(instance + 0xCC, setting & 0xFF);
		memory.WriteUInt32(instance + 0xD0, (setting >> 8 & 0xFF) % 10);
		memory.WriteByte(instance + 0xBC, lit > 0 ? (byte)1 : (byte)0);
		host.InitializeColliders(instance, ColliderTable, 1);
		memory.WriteUInt32(instance + 0x30, memory.ReadUInt32(instance + 0x30) | 0x40000000);
		host.RegisterEntity(instance);
		return instance;
	}

	/// <summary>The 0x0065751C initializer of the three tuning floats (1.0, 8.0 and 1.5 at 0x00A8F738, 0x00A8F73C and 0x00A8F740).</summary>
	/// <param name="memory">The native memory.</param>
	[Original(0x0065751C)]
	public static void InitializeTuning(INativeMemory memory)
	{
		memory.WriteUInt32(TuningFirstGlobal, 0x3F800000);
		memory.WriteUInt32(TuningSecondGlobal, 0x41000000);
		memory.WriteUInt32(TuningThirdGlobal, 0x3FC00000);
	}

	/// <summary>
	/// The 0x0065753C resource loader: allocates and loads the model archive (mode 5) into its global, loads the texture archive, prepares the models 1 to 4 and keeps
	/// the models of entries 4, 3, 0, 1 and 2 and the motions of entries 0 and 1 in their globals. A failed allocation goes on with the null archive like the original.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065753C)]
	public static void LoadResources(INativeMemory memory, IFeBeamDoorHost host)
	{
		uint block = host.New(0x440);
		uint archive = 0;
		if (block != 0)
		{
			host.LoadBml(block, 5, ArchiveRecord);
			archive = block;
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		memory.WriteUInt32(TexturesGlobal, host.LoadTextureArchive(TextureName));
		if (memory.ReadUInt32(ArchiveGlobal) != 0)
		{
			for (uint index = 1; index < 5; index++)
				host.PrepareModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index));
		}

		memory.WriteUInt32(ModelFourGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 4));
		memory.WriteUInt32(ModelThreeGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3));
		memory.WriteUInt32(ModelZeroGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(ModelOneGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1));
		memory.WriteUInt32(ModelTwoGlobal, host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 2));
		memory.WriteUInt32(MotionZeroGlobal, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 0));
		memory.WriteUInt32(MotionOneGlobal, host.GetArchiveMotion(memory.ReadUInt32(ArchiveGlobal), 1));
	}
}

/// <summary>The switch driven beam doors (vtable <c>0x00B32240</c>, archive record <c>0x009C7C2C</c>): the lamp panels that light up while the switches they watch are set.</summary>
public static class BeamDoorSwitchObjects
{
	/// <summary>The vtable of the object, and the slot the constructor calls with the spawn record (0x007BA33C).</summary>
	public const uint Vtable = 0x00B32240, SpawnRecordSlotAddress = 0x00B32254;

	/// <summary>The vtable slots of the draw check (range and height arguments), the open flag refresh (0x00657B20) and the setup read.</summary>
	public const uint DrawCheckSlot = 0x24, RefreshSlot = 0x30, SetupSlot = 0x44;

	/// <summary>The type name global the constructor stores at +4, and the collider template table it installs.</summary>
	public const uint TypeNameGlobal = 0x009C7C3C, ColliderTable = 0x009C7C40;

	/// <summary>The global the factory reads the parent argument from.</summary>
	public const uint ParentGlobal = 0x00ACA350;

	/// <summary>The file record the archive loads from.</summary>
	public const uint ArchiveRecord = 0x009C7C2C;

	/// <summary>The debug override flag that forces the open flag off, and the frame counter the draw compares with its last frame.</summary>
	public const uint OverrideGlobal = 0x00A8EBA4, FrameGlobal = 0x00A9C4EC;

	/// <summary>The lamp material, the four panel materials (+0, +4, +8, +0xC), the texture list and the archive.</summary>
	public const uint LampMaterialGlobal = 0x00A8F770, PanelMaterialsGlobal = 0x00A8F774, TexturesGlobal = 0x00A8F784, ArchiveGlobal = 0x00A8F788;

	/// <summary>The texture indices of the 064 blue, 064 red, 032 blue and 032 red signal textures.</summary>
	public const uint LargeBlueGlobal = 0x00A8F78C, LargeRedGlobal = 0x00A8F790, SmallBlueGlobal = 0x00A8F794, SmallRedGlobal = 0x00A8F798;

	/// <summary>The frame the model player was last updated at, and the model player.</summary>
	public const uint LastFrameGlobal = 0x00A8F79C, ModelPlayerGlobal = 0x00A8F7A0;

	/// <summary>The names of the four signal textures (032 red, 032 blue, 064 red, 064 blue).</summary>
	public const uint SmallRedName = 0x00937ADC, SmallBlueName = 0x00937AF4, LargeRedName = 0x00937B0C, LargeBlueName = 0x00937B20;

	/// <summary>The debug print ids and format strings of <see cref="RefreshSwitchSetup"/>.</summary>
	public const uint SwitchIdPrint = 0x00130020, SwitchIdText = 0x00937AC8, SwitchCountPrint = 0x00130021, SwitchCountText = 0x00936DE8;

	/// <summary>The 0x0065768C deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0065768C)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFeBeamDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x006576B0 destructor: stores the vtable, unregisters the entity, releases its colliders and runs the door base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006576B0)]
	public static void Destroy(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	/// <summary>The 0x00657718 update: refreshes the open flag (+0xD0 bit 0), or clears it and unblocks collider 0 while the override global is set, then queues a green (open) or red debug marker at the position.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657718)]
	public static void Update(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		if (memory.ReadUInt32(OverrideGlobal) != 0)
		{
			memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(instance + 0xD0) & 0xFFFFFFFE);
			host.ClearColliderFlags(instance, 0, 8);
		}
		else
		{
			host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RefreshSlot), []);
		}

		uint color = (memory.ReadUInt32(instance + 0xD0) & 1) != 0 ? 0xFF00FF00 : 0xFFFF0000;
		host.AddDebugMarker(instance + 0x38, color, memory.ReadUInt16(instance + 0x60));
	}

	/// <summary>
	/// The 0x00657788 draw: runs the draw check (range 648, height 30) and, when it passes, assigns the large signal texture (blue while open) to the lamp material, and the
	/// small blue or red texture to each of the watched switches' panel materials (blue for the rest), refreshes the model player once per frame, then draws the two
	/// archive models inside the player's motion draw. A negative switch count at +0xD4 makes the second loop start below the material table, like the original.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657788)]
	public static void Draw(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot), [0x44228000, 0x41F00000]) == 0)
			return;
		uint lamp = memory.ReadUInt32(LargeRedGlobal);
		if ((memory.ReadUInt32(instance + 0xD0) & 1) != 0)
		{
			if (unchecked((int)memory.ReadUInt32(LargeBlueGlobal)) >= 0)
			{
				host.ApplyMaterialTexture(memory.ReadUInt32(LampMaterialGlobal), memory.ReadUInt16(LargeBlueGlobal));
				lamp = memory.ReadUInt32(LargeBlueGlobal);
			}
		}
		else if (unchecked((int)lamp) >= 0)
		{
			host.ApplyMaterialTexture(memory.ReadUInt32(LampMaterialGlobal), unchecked((ushort)lamp));
			lamp = memory.ReadUInt32(LargeRedGlobal);
		}

		uint frame = memory.ReadUInt32(FrameGlobal);
		if (frame != memory.ReadUInt32(LastFrameGlobal))
		{
			uint player = memory.ReadUInt32(ModelPlayerGlobal);
			if (player != 0)
			{
				host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 8), [0, 0xFFFFFFF6]);
				frame = memory.ReadUInt32(FrameGlobal);
			}

			memory.WriteUInt32(LastFrameGlobal, frame);
			host.DebugNoOp();
		}

		int count = unchecked((int)memory.ReadUInt32(instance + 0xD4));
		if (count > 0)
		{
			int slot = 0;
			do
			{
				uint flag = unchecked((ushort)(slot + memory.ReadUInt32(instance + 0xC8)));
				uint texture = memory.ReadUInt32((host.GetSwitchFlag(flag) & 0xFF) == 1 ? SmallBlueGlobal : SmallRedGlobal);
				if (unchecked((int)texture) >= 0)
					host.ApplyMaterialTexture(memory.ReadUInt32(unchecked(PanelMaterialsGlobal + (uint)slot * 4)), unchecked((ushort)texture));
				count = unchecked((int)memory.ReadUInt32(instance + 0xD4));
				slot++;
			}
			while (slot < count);
		}

		if (count < 4)
		{
			for (int slot = count; slot < 4; slot++)
			{
				uint texture = memory.ReadUInt32(SmallBlueGlobal);
				if (unchecked((int)texture) >= 0)
					host.ApplyMaterialTexture(memory.ReadUInt32(unchecked(PanelMaterialsGlobal + (uint)slot * 4)), unchecked((ushort)texture));
			}
		}

		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		if (memory.ReadUInt32(ModelPlayerGlobal) != 0)
		{
			host.BeginMotion();
			uint player = memory.ReadUInt32(ModelPlayerGlobal);
			host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player) + 0xC), [lamp]);
		}

		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BeginModelDraw();
		host.DrawModelTree(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 0));
		host.DisableRenderState();
		host.DrawModelTree(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1));
		host.EndModelDraw();
		host.RestoreRenderState();
		host.PopMatrix();
		uint last = memory.ReadUInt32(ModelPlayerGlobal);
		if (last != 0)
		{
			host.CallVirtual(last, memory.ReadUInt32(memory.ReadUInt32(last) + 0x10), []);
			host.EndMotion();
		}
	}

	/// <summary>The 0x00657964 vtable slot 0x48: re-reads the set data through the vtable (slot 0x44), clamps the switch count and prints the switch id and count.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657964)]
	public static void RefreshSwitchSetup(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + SetupSlot), []);
		ClampSwitchCount(instance, memory);
		host.DebugPrint(SwitchIdPrint, SwitchIdText, memory.ReadUInt32(instance + 0xC8));
		host.DebugPrint(SwitchCountPrint, SwitchCountText, memory.ReadUInt32(instance + 0xD4));
	}

	/// <summary>The 0x006579A4 clamp of the signed value at +0x88 to 0..4 into the switch count (+0xD4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	[Original(0x006579A4)]
	public static void ClampSwitchCount(uint instance, INativeMemory memory)
	{
		int count = unchecked((int)memory.ReadUInt32(instance + 0x88));
		if (count <= 0)
			count = 0;
		if (count >= 4)
			count = 4;
		memory.WriteUInt32(instance + 0xD4, unchecked((uint)count));
	}

	/// <summary>The 0x006579C8 resource release: deletes the model player (virtual slot 0 with 1) and clears its global, then deletes the archive (<c>0x004066A8</c> with 1) and clears its global.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x006579C8)]
	public static void ReleaseResources(INativeMemory memory, IFeBeamDoorHost host)
	{
		uint player = memory.ReadUInt32(ModelPlayerGlobal);
		if (player != 0)
		{
			host.CallVirtual(player, memory.ReadUInt32(memory.ReadUInt32(player)), [1]);
			memory.WriteUInt32(ModelPlayerGlobal, 0);
		}

		uint archive = memory.ReadUInt32(ArchiveGlobal);
		if (archive != 0)
		{
			host.DeleteArchive(archive, 1);
			memory.WriteUInt32(ArchiveGlobal, 0);
		}
	}

	/// <summary>The 0x00657A04 factory (cdecl, one argument): allocates 0xD8 bytes and, when that works, runs <see cref="Construct"/> with the parent global and the spawn record. Returns the object or zero.</summary>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The new object's address, or 0.</returns>
	[Original(0x00657A04)]
	public static uint Create(uint spawn, INativeMemory memory, IFeBeamDoorHost host)
	{
		uint block = host.Allocate(0xD8);
		if (block == 0)
			return 0;
		Construct(block, memory.ReadUInt32(ParentGlobal), spawn, memory, host);
		return block;
	}

	/// <summary>
	/// The 0x00657A80 constructor (thiscall, parent and spawn record, ret 8): runs the door base constructor, stores the vtable and type name, applies the spawn record
	/// through the vtable, installs one collider, updates the collider centers, registers the object, reads the setup through the vtable (slot 0x44) and clamps the
	/// switch count. Returns the object.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="parent">The parent task.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object.</returns>
	[Original(0x00657A80)]
	public static uint Construct(uint instance, uint parent, uint spawn, INativeMemory memory, IFeBeamDoorHost host)
	{
		host.ConstructDoorBase(instance, parent);
		memory.WriteUInt32(instance, Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(TypeNameGlobal));
		host.CallVirtual(instance, memory.ReadUInt32(SpawnRecordSlotAddress), [spawn]);
		host.InitializeColliders(instance, ColliderTable, 1);
		host.UpdateColliderCenters(instance);
		host.RegisterEntity(instance);
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + SetupSlot), []);
		ClampSwitchCount(instance, memory);
		return instance;
	}

	/// <summary>The 0x00657B20 vtable slot 0x30: sets the open flag (+0xD0 bit 0) and the collider 0 block bit 8 while every watched switch is set (or none is watched), otherwise clears them.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657B20)]
	public static void RefreshOpenFlag(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		int count = unchecked((int)memory.ReadUInt32(instance + 0xD4));
		bool allSet = true;
		if (count > 0)
		{
			uint accumulated = 1;
			int slot = 0;
			do
			{
				uint flag = unchecked((ushort)(slot + memory.ReadUInt32(instance + 0xC8)));
				accumulated = (host.GetSwitchFlag(flag) & 0xFF) == 1 ? accumulated & 1 : 0;
				slot++;
			}
			while (slot < unchecked((int)memory.ReadUInt32(instance + 0xD4)));
			allSet = accumulated != 0;
		}

		if (allSet)
		{
			memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(instance + 0xD0) | 1);
			host.SetColliderFlags(instance, 0, 8);
		}
		else
		{
			memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(instance + 0xD0) & 0xFFFFFFFE);
			host.ClearColliderFlags(instance, 0, 8);
		}
	}

	/// <summary>
	/// The 0x00657BAC resource loader: allocates and loads the model archive (mode 5), prepares it, takes its texture list, the four material pointers and the lamp
	/// material from the chain of the second model, looks up the four signal textures by name, and creates the model player from the third texture's index unless that
	/// is -1. A failed allocation goes on with the null archive like the original.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657BAC)]
	public static void LoadResources(INativeMemory memory, IFeBeamDoorHost host)
	{
		uint block = host.New(0x440);
		uint archive = 0;
		if (block != 0)
		{
			host.LoadBml(block, 5, ArchiveRecord);
			archive = block;
		}

		memory.WriteUInt32(ArchiveGlobal, archive);
		if (archive != 0)
			host.PrepareArchive(memory.ReadUInt32(ArchiveGlobal));
		memory.WriteUInt32(TexturesGlobal, host.GetArchiveTextures(memory.ReadUInt32(ArchiveGlobal), 0));
		uint model = host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 1);
		uint first = memory.ReadUInt32(model + 0x2C);
		uint firstMaterial = memory.ReadUInt32(first + 4);
		uint second = memory.ReadUInt32(first + 0x2C);
		memory.WriteUInt32(PanelMaterialsGlobal, firstMaterial);
		uint secondMaterial = memory.ReadUInt32(second + 4);
		uint third = memory.ReadUInt32(second + 0x2C);
		memory.WriteUInt32(LastFrameGlobal, 0);
		memory.WriteUInt32(PanelMaterialsGlobal + 4, secondMaterial);
		uint thirdMaterial = memory.ReadUInt32(third + 4);
		uint fourth = memory.ReadUInt32(third + 0x2C);
		memory.WriteUInt32(PanelMaterialsGlobal + 8, thirdMaterial);
		memory.WriteUInt32(PanelMaterialsGlobal + 0xC, memory.ReadUInt32(fourth + 4));
		memory.WriteUInt32(LampMaterialGlobal, memory.ReadUInt32(memory.ReadUInt32(first + 0x30) + 4));
		memory.WriteUInt32(SmallRedGlobal, host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), SmallRedName));
		memory.WriteUInt32(SmallBlueGlobal, host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), SmallBlueName));
		memory.WriteUInt32(LargeRedGlobal, host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), LargeRedName));
		uint largeBlue = host.FindTextureIndex(memory.ReadUInt32(TexturesGlobal), LargeBlueName);
		uint largeRed = memory.ReadUInt32(LargeRedGlobal);
		memory.WriteUInt32(LargeBlueGlobal, largeBlue);
		if (largeRed != 0xFFFFFFFF)
			memory.WriteUInt32(ModelPlayerGlobal, host.CreateModelPlayer(1, memory.ReadUInt32(memory.ReadUInt32(model + 0x2C) + 0x30), largeRed));
		else
			memory.WriteUInt32(ModelPlayerGlobal, 0);
	}
}

/// <summary>The beam door panels (vtable <c>0x00B32340</c>): a panel that slides along its motion once the open flag is set, releasing its child beam and sparking along the way.</summary>
public static class BeamDoorPanelObjects
{
	/// <summary>The vtable of the object.</summary>
	public const uint Vtable = 0x00B32340;

	/// <summary>The vtable slots of the draw check (range and height arguments) and the refresh the update runs first.</summary>
	public const uint DrawCheckSlot = 0x24, RefreshSlot = 0x30;

	/// <summary>The panel's archive and the globals the draw reads (the texture list and the archive).</summary>
	public const uint TexturesGlobal = 0x00A8F7B8, ArchiveGlobal = 0x00A8F7BC;

	/// <summary>The two float tables (0.0 then 2^32) that turn a signed last frame into the unsigned value, and the length of the closing stretch the update measures from the end.</summary>
	public const uint EventTable = 0x00937B50, UpdateTable = 0x00937B58, StretchGlobal = 0x00937B98;

	private static float F(uint bits) => BitConverter.UInt32BitsToSingle(bits);

	private static float ReadSingle(INativeMemory memory, uint address) => F(memory.ReadUInt32(address));

	private static void WriteSingle(INativeMemory memory, uint address, float value) => memory.WriteUInt32(address, BitConverter.SingleToUInt32Bits(value));

	/// <summary>The unsigned last frame of the motion (the frame count minus one) as the x87 stack holds it, with the float table entry chosen by its sign added.</summary>
	private static double LastFrame(uint instance, uint table, INativeMemory memory)
	{
		int last = unchecked((int)memory.ReadUInt32(memory.ReadUInt32(instance + 0xBC) + 4) - 1);
		return (double)last + ReadSingle(memory, table + (((uint)last >> 31) << 2));
	}

	/// <summary>The 0x00657D50 deleting destructor (thiscall, flags, ret 4): runs <see cref="Destroy"/>, then frees the object when bit 0 of the flags is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657D50)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IFeBeamDoorHost host) =>
		NativeObjects.Delete(instance, unchecked((int)flags), value => Destroy(value, memory, host), host);

	/// <summary>The 0x00657D74 destructor: stores the vtable, marks the child at +0xDC for release (word +8 |= 1) and clears the field, unregisters the entity, releases its colliders and runs the door base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657D74)]
	public static void Destroy(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		memory.WriteUInt32(instance, Vtable);
		NativeObjects.ReleaseChild(instance, 0xDC, memory);
		host.UnregisterEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyDoorBase(instance);
	}

	/// <summary>
	/// The 0x00657E00 update: runs the refresh virtual, then with the open flag (+0xD0 bit 0) set advances the frame (+0xB4) by the speed (+0xB8) in double precision.
	/// Within the last 70 frames of the motion it blocks collider 0 (bit 8) and releases the child; at or past the last frame it clamps to it, otherwise it plays the
	/// sound 0x4DC and, outside that stretch and every 30th step of the counter (+0xD8), starts two effects 40 units either side along the door. Without the flag it
	/// clears the collider bit. Both ends queue a debug marker.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00657E00)]
	public static void Update(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + RefreshSlot), []);
		if ((memory.ReadUInt32(instance + 0xD0) & 1) == 0)
		{
			host.AddDebugMarker(instance + 0x38, 0xFFFF0000, memory.ReadUInt16(instance + 0x60));
			host.ClearColliderFlags(instance, 0, 8);
			return;
		}

		double stretch = ReadSingle(memory, StretchGlobal);
		double sum = (double)ReadSingle(memory, instance + 0xB4) + ReadSingle(memory, instance + 0xB8);
		WriteSingle(memory, instance + 0xB4, (float)sum);
		double end = LastFrame(instance, UpdateTable, memory);
		double stretchStart = end - stretch;
		bool outside = false;
		double frame = sum;
		if (stretchStart >= sum || sum >= end)
		{
			outside = true;
		}
		else
		{
			host.SetColliderFlags(instance, 0, 8);
			NativeObjects.ReleaseChild(instance, 0xDC, memory);
			frame = ReadSingle(memory, instance + 0xB4);
			end = LastFrame(instance, UpdateTable, memory);
		}

		if (frame > end)
		{
			WriteSingle(memory, instance + 0xB4, (float)end);
		}
		else
		{
			host.PlayEntitySound(0x4DC, instance, instance + 0x38);
			if (outside)
			{
				int counter = unchecked((int)memory.ReadUInt32(instance + 0xD8) + 1);
				memory.WriteUInt32(instance + 0xD8, unchecked((uint)counter));
				if (counter % 30 == 0)
				{
					Span<float> matrix = stackalloc float[16];
					Span<float> left = [40.0f, 0.0f, 0.0f];
					Span<float> right = [-40.0f, 0.0f, 0.0f];
					host.SetIdentity(matrix);
					host.AddTranslation(matrix, instance + 0x38);
					host.RotateLocalMatrixY(matrix, memory.ReadUInt32(instance + 0x60));
					host.TransformPoint(matrix, left);
					host.TransformPoint(matrix, right);
					host.StartEffectAt(left, 0x229, 0x800);
					host.StartEffectAt(right, 0x229, 0x800);
				}
			}
		}

		host.AddDebugMarker(instance + 0x38, 0xFF00FF00, memory.ReadUInt16(instance + 0x60));
	}

	/// <summary>
	/// The 0x00658054 draw: runs the draw check (the values at +0xC0 and +0xC4) and, when it returns exactly 1, draws the model of archive entry 3 inside a matrix scope at the
	/// position and angle, posed by the motion at +0xBC and the frame while the open flag is set. Without the flag it draws entry 3 and then the entries 2, 1, 0 left of
	/// the switch count (+0xD4); for a negative count the original reads a fourth entry of its local table from the caller's saved register, which the port passes as 0.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658054)]
	public static void Draw(uint instance, INativeMemory memory, IFeBeamDoorHost host)
	{
		if (host.CallVirtual(instance, memory.ReadUInt32(memory.ReadUInt32(instance) + DrawCheckSlot), [memory.ReadUInt32(instance + 0xC0), memory.ReadUInt32(instance + 0xC4)]) != 1)
			return;
		host.BindTextures(memory.ReadUInt32(TexturesGlobal));
		host.PushMatrix();
		host.TranslateMatrix(instance + 0x38);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + 0x60));
		host.BeginModelDraw();
		if ((memory.ReadUInt32(instance + 0xD0) & 1) != 0)
		{
			host.DrawPosedModel(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3), memory.ReadUInt32(instance + 0xBC), memory.ReadUInt32(instance + 0xB4));
		}
		else
		{
			host.DrawModelTree(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), 3));
			ReadOnlySpan<uint> entries = [2, 1, 0];
			int limit = unchecked(3 - (int)memory.ReadUInt32(instance + 0xD4));
			for (int index = 0; index < limit; index++)
			{
				host.DrawModelTree(host.GetArchiveModel(memory.ReadUInt32(ArchiveGlobal), index < 3 ? entries[index] : 0));
				limit = unchecked(3 - (int)memory.ReadUInt32(instance + 0xD4));
			}
		}

		host.EndModelDraw();
		host.PopMatrix();
	}

	/// <summary>
	/// The 0x00658148 event handler (vtable slot 4, thiscall, event record and a flag, ret 8): for an event record whose first word is 1 it sets the open flag (+0xD0 bit 0)
	/// and, unless the flag argument is non-zero, jumps the frame to the last frame of the motion, blocks collider 0 (bit 8) and releases the child at +0xDC.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="record">The event record, or zero.</param>
	/// <param name="skipJump">Non-zero to leave the frame alone.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x00658148)]
	public static void HandleEvent(uint instance, uint record, uint skipJump, INativeMemory memory, IFeBeamDoorHost host)
	{
		if (record == 0 || unchecked((short)memory.ReadUInt16(record)) != 1)
			return;
		memory.WriteUInt32(instance + 0xD0, memory.ReadUInt32(instance + 0xD0) | 1);
		if (skipJump != 0)
			return;
		WriteSingle(memory, instance + 0xB4, (float)LastFrame(instance, EventTable, memory));
		host.SetColliderFlags(instance, 0, 8);
		NativeObjects.ReleaseChild(instance, 0xDC, memory);
	}
}
