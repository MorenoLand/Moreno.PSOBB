using PsoBB.Core;

namespace PsoBB.Game;

/// <summary>
/// The native callees of the three forest door map objects (vtables <c>0x00B26F40</c>, <c>0x00B27040</c> and
/// <c>0x00B27140</c>, models <c>fs_obj_door07_m_01</c> to <c>_03</c>), built on the map object base (constructor
/// <c>0x00619DF0</c>, destructor <c>0x00619B10</c>).
/// </summary>
public interface IForestDoor07Host
{
	/// <summary>0x005C2F74: frees the object's memory (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void Free(uint instance);

	/// <summary>0x007B4E84: removes the object from the field entity table (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UnregisterFieldEntity(uint instance);

	/// <summary>0x007B9C8C: releases the object's colliders (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void ReleaseColliders(uint instance);

	/// <summary>0x00619B10: the door base destructor (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void DestroyBase(uint instance);

	/// <summary>0x00619DF0: the door base constructor (thiscall, one argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The first constructor argument.</param>
	void ConstructBase(uint instance, uint argument);

	/// <summary>0x007BA33C: vtable slot 5, copies the spawn record into the object (thiscall, one argument).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="spawn">The second constructor argument.</param>
	void ApplySpawn(uint instance, uint spawn);

	/// <summary>0x007B9A88: initializes the collider set from a template table (thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="table">The template table.</param>
	/// <param name="count">The number of colliders.</param>
	void InitializeColliders(uint instance, uint table, int count);

	/// <summary>0x007B999C: updates the collider centers (cdecl).</summary>
	/// <param name="instance">The object.</param>
	void UpdateColliders(uint instance);

	/// <summary>0x007B4F54: registers the object in the field entity table (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void RegisterFieldEntity(uint instance);

	/// <summary>0x0061C84C: vtable slot 0x44, the construction tail (thiscall).</summary>
	/// <param name="instance">The object.</param>
	void FinishConstruction(uint instance);

	/// <summary>0x006134C8: whether a player or NPC is within a squared range of the object (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="rangeSquared">The squared range.</param>
	/// <returns>The callee's <c>eax</c>.</returns>
	int IsPlayerNear(uint instance, float rangeSquared);

	/// <summary>0x007B52C4: sets the object's display mode (thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void SetDisplay(uint instance, int first, int second);

	/// <summary>0x007B52EC: hides the object (thiscall, two arguments).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	void Hide(uint instance, int first, int second);

	/// <summary>0x00814298: plays a positioned sound (cdecl, four arguments).</summary>
	/// <param name="sound">The sound id.</param>
	/// <param name="position">The native address of the position vector.</param>
	/// <param name="offset">The third argument.</param>
	/// <param name="flags">The fourth argument.</param>
	void PlaySound(int sound, uint position, int offset, int flags);

	/// <summary>0x007BA468: vtable slot 0x24, whether the object may be drawn (thiscall, two float arguments, ret 8).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="first">The first stack argument.</param>
	/// <param name="second">The second stack argument.</param>
	/// <returns>Non-zero when the object may be drawn.</returns>
	uint CheckDraw(uint instance, float first, float second);

	/// <summary>0x00613244: the view check (thiscall, one float argument, ret 4).</summary>
	/// <param name="instance">The object.</param>
	/// <param name="margin">The minimum radius.</param>
	/// <returns>Non-zero when the object is in view.</returns>
	int IsInView(uint instance, float margin);

	/// <summary>0x0082D7B0: pushes the matrix stack.</summary>
	void PushMatrix();

	/// <summary>0x0082D838: translates the matrix stack head by the vector at <paramref name="vector"/> (<c>ecx</c>).</summary>
	/// <param name="vector">The native address of the translation vector.</param>
	void TranslateMatrix(uint vector);

	/// <summary>0x0082D8BC: rotates a matrix around the vertical axis (matrix in <c>ecx</c>, angle in <c>edx</c>).</summary>
	/// <param name="matrix">The matrix (<c>0</c>: the stack head).</param>
	/// <param name="angle">The angle dword.</param>
	void RotateMatrixY(uint matrix, uint angle);

	/// <summary>0x00829CC8: makes a texture list current (list in <c>ecx</c>).</summary>
	/// <param name="textures">The texture list.</param>
	void BindTextures(uint textures);

	/// <summary>0x0083BD00: draws a model (<c>ecx</c>) posed by a motion (<c>edx</c>) at a frame (one stack argument, ret 4).</summary>
	/// <param name="model">The model.</param>
	/// <param name="motion">The motion.</param>
	/// <param name="frame">The raw bits of the float frame.</param>
	void DrawAnimatedModel(uint model, uint motion, uint frame);

	/// <summary>0x00831758: draws a model (model in <c>ecx</c>).</summary>
	/// <param name="model">The model.</param>
	void DrawModel(uint model);

	/// <summary>0x0082DBAC: the render-state call made before the third model.</summary>
	void DisableFog();

	/// <summary>0x0082DAB0: the render-state call made after the third model.</summary>
	void RestoreFog();

	/// <summary>0x0082DA80: pops the matrix stack.</summary>
	void PopMatrix();

	/// <summary>0x008581C5: allocates <paramref name="size"/> bytes (cdecl); zero on failure.</summary>
	/// <param name="size">The size.</param>
	/// <returns>The allocation, or <c>0</c>.</returns>
	uint Allocate(int size);

	/// <summary>0x00857E98: releases an allocation made by <see cref="Allocate"/> (cdecl).</summary>
	/// <param name="block">The allocation.</param>
	void Release(uint block);

	/// <summary>0x005B7A84: constructs the model archive at <paramref name="archive"/> (thiscall, five arguments, ret 0x14).</summary>
	/// <param name="archive">The archive memory.</param>
	/// <param name="kind">The first argument.</param>
	/// <param name="descriptor">The BML descriptor.</param>
	/// <param name="argument2">The third argument.</param>
	/// <param name="argument3">The fourth argument.</param>
	/// <param name="argument4">The fifth argument.</param>
	void ConstructArchive(uint archive, int kind, uint descriptor, int argument2, int argument3, int argument4);

	/// <summary>0x004066A8: the deleting destructor of a model archive (archive in <c>ecx</c>, one argument, ret 4).</summary>
	/// <param name="archive">The archive.</param>
	/// <param name="flags">The deletion flags.</param>
	void DeleteArchive(uint archive, int flags);

	/// <summary>0x008009DC: duplicates a string (cdecl).</summary>
	/// <param name="text">The native address of the string.</param>
	/// <returns>The copy.</returns>
	uint DuplicateString(uint text);

	/// <summary>0x00800B5C: frees a string made by <see cref="DuplicateString"/> (cdecl).</summary>
	/// <param name="text">The string.</param>
	void FreeString(uint text);
}

/// <summary>
/// The addresses and globals that tell the three forest door classes apart; everything else they do is shared.
/// </summary>
/// <param name="Vtable">The class vtable.</param>
/// <param name="Names">The global holding the pointer to the record of duplicated texture names.</param>
/// <param name="Archive">The global holding the model archive.</param>
/// <param name="Models">The global holding the pointer to the copied model records.</param>
/// <param name="OwnerSlot">The global dword stored at +4 of every object.</param>
/// <param name="ColliderTable">The collider template table.</param>
internal readonly record struct ForestDoor07Layout(uint Vtable, uint Names, uint Archive, uint Models, uint OwnerSlot, uint ColliderTable);

/// <summary>The code the three forest door classes share, parametrized by <see cref="ForestDoor07Layout"/>.</summary>
internal static class ForestDoor07Common
{
	public const int TexturesOffset = 0x24;
	public const int ModelOffset = 0x34;
	public const int PositionOffset = 0x38;
	public const int RotationYOffset = 0x60;
	public const int StateOffset = 0xAC;
	public const int FrameOffset = 0xB0;
	public const int FrameCountOffset = 0xB4;
	public const int FrameSpeedOffset = 0xB8;
	public const int MotionOffset = 0xBC;
	public const int FlagsOffset = 0xD0;
	public const uint ArchiveFileRecordOffset = 0x42C;
	public const uint ArchiveMotionRecordOffset = 0x430;
	public const int ArchiveSize = 0x440;
	public const int ModelRecordSize = 0xA8;
	public const int OpenSound = 0x479;
	public const uint ArchiveDescriptor = 0x009C5100;

	public static void DeletingDestroy(uint instance, uint flags, ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		Destroy(instance, layout, memory, host);
		if ((flags & 1) != 0)
		{
			host.Free(instance);
		}
	}

	public static void Destroy(uint instance, ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		memory.WriteUInt32(instance, layout.Vtable);
		host.UnregisterFieldEntity(instance);
		host.ReleaseColliders(instance);
		host.DestroyBase(instance);
	}

	public static void SelectTexturesAndShow(uint instance, ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
		{
			memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(memory.ReadUInt32(layout.Names)));
			return;
		}
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(memory.ReadUInt32(layout.Names) + 4));
		if (host.IsPlayerNear(instance, 4900.0f) != 1)
		{
			return;
		}
		memory.WriteUInt32(instance + StateOffset, 1);
		host.SetDisplay(instance, 0, 8);
		host.PlaySound(OpenSound, instance + PositionOffset, 0, 0);
	}

	public static void SelectTexturesAndHide(uint instance, ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if ((memory.ReadUInt32(instance + FlagsOffset) & 1) == 0)
		{
			memory.WriteUInt32(instance + StateOffset, 3);
			memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(memory.ReadUInt32(layout.Names)));
		}
		else
		{
			memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(memory.ReadUInt32(layout.Names) + 4));
			if (host.IsPlayerNear(instance, 10000.0f) == 1)
			{
				return;
			}
			memory.WriteUInt32(instance + StateOffset, 3);
		}
		host.Hide(instance, 0, 8);
		host.PlaySound(OpenSound, instance + PositionOffset, 0, 0);
	}

	public static void Draw(uint instance, ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		if (host.CheckDraw(instance, 400.0f, 20.0f) == 0)
		{
			return;
		}
		if (host.IsInView(instance, 30.0f) == 0)
		{
			return;
		}
		host.PushMatrix();
		host.TranslateMatrix(instance + PositionOffset);
		host.RotateMatrixY(0, memory.ReadUInt32(instance + RotationYOffset));
		host.BindTextures(memory.ReadUInt32(instance + TexturesOffset));
		uint motion = memory.ReadUInt32(instance + MotionOffset);
		float frame = BitConverter.UInt32BitsToSingle(memory.ReadUInt32(instance + FrameOffset));
		if (motion != 0 && (frame < 0.0f || frame > 0.0f))
		{
			host.DrawAnimatedModel(memory.ReadUInt32(instance + ModelOffset), motion, memory.ReadUInt32(instance + FrameOffset));
		}
		else
		{
			host.DrawModel(memory.ReadUInt32(layout.Models));
			host.DrawModel(memory.ReadUInt32(layout.Models) + 0x38);
			host.DisableFog();
			host.DrawModel(memory.ReadUInt32(layout.Models) + 0x70);
			host.RestoreFog();
		}
		host.PopMatrix();
	}

	public static uint Construct(uint instance, uint argument, uint spawn, ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		host.ConstructBase(instance, argument);
		memory.WriteUInt32(instance, layout.Vtable);
		memory.WriteUInt32(instance + 4, memory.ReadUInt32(layout.OwnerSlot));
		host.ApplySpawn(instance, spawn);
		uint archive = memory.ReadUInt32(layout.Archive);
		uint names = memory.ReadUInt32(layout.Names);
		memory.WriteUInt32(instance + ModelOffset, memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveFileRecordOffset) + 8));
		memory.WriteUInt32(instance + TexturesOffset, memory.ReadUInt32(names));
		uint motion = memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveMotionRecordOffset) + 4);
		memory.WriteUInt32(instance + MotionOffset, motion);
		uint count = memory.ReadUInt32(motion + 4);
		double frames = (double)unchecked((int)count) + ((count >> 31) != 0 ? 4294967296.0 : 0.0) + -1.0;
		memory.WriteUInt32(instance + FrameCountOffset, BitConverter.SingleToUInt32Bits((float)frames));
		memory.WriteUInt32(instance + FrameSpeedOffset, BitConverter.SingleToUInt32Bits((float)(frames / 30.0)));
		host.InitializeColliders(instance, layout.ColliderTable, 1);
		host.UpdateColliders(instance);
		host.RegisterFieldEntity(instance);
		host.FinishConstruction(instance);
		return instance;
	}

	/// <summary>Allocates and fills the model archive and publishes it in the archive global; returns the archive.</summary>
	public static uint LoadArchive(ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		uint archive = host.Allocate(ArchiveSize);
		if (archive != 0)
		{
			host.ConstructArchive(archive, 1, ArchiveDescriptor, 0, 0, 0);
		}
		memory.WriteUInt32(layout.Archive, archive);
		return archive;
	}

	/// <summary>Allocates the model records, publishes them and, with an archive and records, copies three source records into them.</summary>
	public static void LoadModels(ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		uint models = host.Allocate(ModelRecordSize);
		uint archive = memory.ReadUInt32(layout.Archive);
		memory.WriteUInt32(layout.Models, models);
		if (archive == 0 || models == 0)
		{
			return;
		}
		uint first = memory.ReadUInt32(memory.ReadUInt32(archive + ArchiveFileRecordOffset) + 8);
		CopyWords(memory, first, models, 0);
		models = memory.ReadUInt32(layout.Models);
		memory.WriteUInt32(models, memory.ReadUInt32(models) | 0x10);
		memory.WriteUInt32(models + 0x2C, 0);
		uint second = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(layout.Archive) + ArchiveFileRecordOffset) + 8) + 0x2C);
		CopyWords(memory, second, models, 0x38);
		uint current = memory.ReadUInt32(layout.Models);
		memory.WriteUInt32(current + 0x68, 0);
		uint third = memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(memory.ReadUInt32(layout.Archive) + ArchiveFileRecordOffset) + 8) + 0x2C) + 0x30);
		CopyWords(memory, third, current, 0x70);
	}

	/// <summary>Releases the model records and clears their global.</summary>
	public static void ReleaseModels(ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		uint models = memory.ReadUInt32(layout.Models);
		if (models != 0)
		{
			host.Release(models);
			memory.WriteUInt32(layout.Models, 0);
		}
	}

	/// <summary>Deletes the model archive when there is one and clears its global.</summary>
	public static void DeleteArchive(ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		uint archive = memory.ReadUInt32(layout.Archive);
		if (archive == 0)
		{
			return;
		}
		host.DeleteArchive(archive, 1);
		memory.WriteUInt32(layout.Archive, 0);
	}

	private static void CopyWords(INativeMemory memory, uint source, uint destination, uint destinationOffset)
	{
		for (uint offset = 0; offset < 0x38; offset += 4)
		{
			memory.WriteUInt32(destination + destinationOffset + offset, memory.ReadUInt32(source + offset));
		}
	}
}

/// <summary>The first forest door (model <c>fs_obj_door07_m_01</c>, vtable <c>0x00B26F40</c>, one texture name).</summary>
public static class ForestDoor07Object1
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B26F40;

	/// <summary>The global holding the pointer to the texture name record.</summary>
	public const uint NamesGlobal = 0x00A8EBCC;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EBD0;

	/// <summary>The global holding the pointer to the model records.</summary>
	public const uint ModelsGlobal = 0x00A8EBD4;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5090;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5094;

	/// <summary>The texture name the loader duplicates (<c>fs_obj_door07_m_01_g.gvm</c>).</summary>
	public const uint TextureName = 0x00930A10;

	private static readonly ForestDoor07Layout Layout = new(Vtable, NamesGlobal, ArchiveGlobal, ModelsGlobal, OwnerSlotGlobal, ColliderTable);

	/// <summary>The <c>0x0061ABC8</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061ABC8)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.DeletingDestroy(instance, flags, Layout, memory, host);

	/// <summary>The <c>0x0061ABEC</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061ABEC)]
	public static void Destroy(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Destroy(instance, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061AC54</c> vtable slot <c>0x34</c>: picks texture name 0 (flag bit 0 at +0xD0 clear) or 1; with the flag set and a
	/// player within range 4900, sets state 1, the display and plays sound 0x479.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061AC54)]
	public static void SelectTexturesAndShow(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.SelectTexturesAndShow(instance, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061ACB8</c> vtable slot <c>0x3C</c>: picks the texture name like <see cref="SelectTexturesAndShow"/>; unless the flag is set
	/// and a player is within range 10000, sets state 3, hides the object and plays sound 0x479.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061ACB8)]
	public static void SelectTexturesAndHide(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.SelectTexturesAndHide(instance, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061AD44</c> draw (vtable slot 2): when the draw check and the view check allow it, draws the model posed by the motion
	/// when there is one and the frame is not zero, else the three model records.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061AD44)]
	public static void Draw(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Draw(instance, Layout, memory, host);

	/// <summary>The <c>0x0061ADF0</c> teardown: releases the model records, the texture name record (its name, then itself) and the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061ADF0)]
	public static void ReleaseResources(INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ForestDoor07Common.ReleaseModels(Layout, memory, host);
		uint names = memory.ReadUInt32(NamesGlobal);
		if (names != 0)
		{
			host.FreeString(memory.ReadUInt32(names + 4));
			names = memory.ReadUInt32(NamesGlobal);
			if (names != 0)
			{
				host.Release(names);
				memory.WriteUInt32(NamesGlobal, 0);
			}
		}
		ForestDoor07Common.DeleteArchive(Layout, memory, host);
	}

	/// <summary>
	/// The <c>0x0061AED0</c> constructor: runs the base constructor, stores the vtable and owner slot, applies the spawn, takes the model,
	/// textures and motion from the archive, derives the frame count and speed from the motion's length and sets up the colliders.
	/// </summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061AED0)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Construct(instance, argument, spawn, Layout, memory, host);

	/// <summary>
	/// The <c>0x0061AFC4</c> loader: builds the model archive, the texture name record (the archive's name, then a copy of
	/// <see cref="TextureName"/>) and the model records copied from the archive.
	/// </summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061AFC4)]
	public static void LoadResources(INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ForestDoor07Common.LoadArchive(Layout, memory, host);
		uint names = host.Allocate(8);
		uint archive = memory.ReadUInt32(ArchiveGlobal);
		uint archiveName = memory.ReadUInt32(memory.ReadUInt32(archive + ForestDoor07Common.ArchiveFileRecordOffset) + 0xC);
		memory.WriteUInt32(NamesGlobal, names);
		memory.WriteUInt32(names, archiveName);
		uint copy = host.DuplicateString(TextureName);
		memory.WriteUInt32(memory.ReadUInt32(NamesGlobal) + 4, copy);
		ForestDoor07Common.LoadModels(Layout, memory, host);
	}
}

/// <summary>The shared shape of the second and third forest doors, whose texture name record holds two duplicated names.</summary>
internal static class ForestDoor07TwoNames
{
	public static void ReleaseResources(ForestDoor07Layout layout, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ForestDoor07Common.ReleaseModels(layout, memory, host);
		uint names = memory.ReadUInt32(layout.Names);
		if (names != 0)
		{
			host.FreeString(memory.ReadUInt32(names + 4));
			host.FreeString(memory.ReadUInt32(memory.ReadUInt32(layout.Names)));
			names = memory.ReadUInt32(layout.Names);
			if (names != 0)
			{
				host.Release(names);
				memory.WriteUInt32(layout.Names, 0);
			}
		}
		ForestDoor07Common.DeleteArchive(layout, memory, host);
	}

	public static void LoadResources(ForestDoor07Layout layout, uint firstName, uint secondName, INativeMemory memory, IForestDoor07Host host)
	{
		ArgumentNullException.ThrowIfNull(memory);
		ArgumentNullException.ThrowIfNull(host);
		ForestDoor07Common.LoadArchive(layout, memory, host);
		uint names = host.Allocate(8);
		memory.WriteUInt32(layout.Names, names);
		uint first = host.DuplicateString(firstName);
		memory.WriteUInt32(memory.ReadUInt32(layout.Names), first);
		uint second = host.DuplicateString(secondName);
		memory.WriteUInt32(memory.ReadUInt32(layout.Names) + 4, second);
		ForestDoor07Common.LoadModels(layout, memory, host);
	}
}

/// <summary>The second forest door (model <c>fs_obj_door07_m_02</c>, vtable <c>0x00B27040</c>).</summary>
public static class ForestDoor07Object2
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B27040;

	/// <summary>The global holding the pointer to the texture name record.</summary>
	public const uint NamesGlobal = 0x00A8EBDC;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EBE0;

	/// <summary>The global holding the pointer to the model records.</summary>
	public const uint ModelsGlobal = 0x00A8EBE4;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C50C0;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C50C4;

	/// <summary>The first texture name the loader duplicates (<c>fs_obj_door07_m_02_r.gvm</c>).</summary>
	public const uint FirstTextureName = 0x00930A58;

	/// <summary>The second texture name the loader duplicates (<c>fs_obj_door07_m_02_g.gvm</c>).</summary>
	public const uint SecondTextureName = 0x00930A74;

	private static readonly ForestDoor07Layout Layout = new(Vtable, NamesGlobal, ArchiveGlobal, ModelsGlobal, OwnerSlotGlobal, ColliderTable);

	/// <summary>The <c>0x0061B218</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B218)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.DeletingDestroy(instance, flags, Layout, memory, host);

	/// <summary>The <c>0x0061B23C</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B23C)]
	public static void Destroy(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Destroy(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B2A4</c> vtable slot <c>0x34</c>; see <see cref="ForestDoor07Object1.SelectTexturesAndShow"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B2A4)]
	public static void SelectTexturesAndShow(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.SelectTexturesAndShow(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B308</c> vtable slot <c>0x3C</c>; see <see cref="ForestDoor07Object1.SelectTexturesAndHide"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B308)]
	public static void SelectTexturesAndHide(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.SelectTexturesAndHide(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B394</c> draw (vtable slot 2); see <see cref="ForestDoor07Object1.Draw"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B394)]
	public static void Draw(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Draw(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B440</c> teardown: releases the model records, the texture name record (both names, then itself) and the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B440)]
	public static void ReleaseResources(INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07TwoNames.ReleaseResources(Layout, memory, host);

	/// <summary>The <c>0x0061B530</c> constructor; see <see cref="ForestDoor07Object1.Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061B530)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Construct(instance, argument, spawn, Layout, memory, host);

	/// <summary>The <c>0x0061B624</c> loader: builds the model archive, the two duplicated texture names and the model records copied from the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B624)]
	public static void LoadResources(INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07TwoNames.LoadResources(Layout, FirstTextureName, SecondTextureName, memory, host);
}

/// <summary>The third forest door (model <c>fs_obj_door07_m_03</c>, vtable <c>0x00B27140</c>).</summary>
public static class ForestDoor07Object3
{
	/// <summary>The class vtable.</summary>
	public const uint Vtable = 0x00B27140;

	/// <summary>The global holding the pointer to the texture name record.</summary>
	public const uint NamesGlobal = 0x00A8EBEC;

	/// <summary>The global holding the model archive.</summary>
	public const uint ArchiveGlobal = 0x00A8EBF0;

	/// <summary>The global holding the pointer to the model records.</summary>
	public const uint ModelsGlobal = 0x00A8EBF4;

	/// <summary>The global whose dword is stored at +4 of every object.</summary>
	public const uint OwnerSlotGlobal = 0x009C5110;

	/// <summary>The collider template table.</summary>
	public const uint ColliderTable = 0x009C5114;

	/// <summary>The first texture name the loader duplicates (<c>fs_obj_door07_m_03_r.gvm</c>).</summary>
	public const uint FirstTextureName = 0x00930AFC;

	/// <summary>The second texture name the loader duplicates (<c>fs_obj_door07_m_03_g.gvm</c>).</summary>
	public const uint SecondTextureName = 0x00930B18;

	private static readonly ForestDoor07Layout Layout = new(Vtable, NamesGlobal, ArchiveGlobal, ModelsGlobal, OwnerSlotGlobal, ColliderTable);

	/// <summary>The <c>0x0061B878</c> deleting destructor: runs <see cref="Destroy"/> and frees the object when bit 0 of <paramref name="flags"/> is set.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="flags">The deletion flags.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B878)]
	public static void DeletingDestroy(uint instance, uint flags, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.DeletingDestroy(instance, flags, Layout, memory, host);

	/// <summary>The <c>0x0061B89C</c> destructor: stores the vtable, unregisters the entity, releases the colliders and runs the base destructor.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B89C)]
	public static void Destroy(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Destroy(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B904</c> vtable slot <c>0x34</c>; see <see cref="ForestDoor07Object1.SelectTexturesAndShow"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B904)]
	public static void SelectTexturesAndShow(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.SelectTexturesAndShow(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B968</c> vtable slot <c>0x3C</c>; see <see cref="ForestDoor07Object1.SelectTexturesAndHide"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B968)]
	public static void SelectTexturesAndHide(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.SelectTexturesAndHide(instance, Layout, memory, host);

	/// <summary>The <c>0x0061B9F4</c> draw (vtable slot 2); see <see cref="ForestDoor07Object1.Draw"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061B9F4)]
	public static void Draw(uint instance, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Draw(instance, Layout, memory, host);

	/// <summary>The <c>0x0061BAA0</c> teardown: releases the model records, the texture name record (both names, then itself) and the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061BAA0)]
	public static void ReleaseResources(INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07TwoNames.ReleaseResources(Layout, memory, host);

	/// <summary>The <c>0x0061BB90</c> constructor; see <see cref="ForestDoor07Object1.Construct"/>.</summary>
	/// <param name="instance">The object.</param>
	/// <param name="argument">The base constructor argument.</param>
	/// <param name="spawn">The spawn record.</param>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	/// <returns>The object's address.</returns>
	[Original(0x0061BB90)]
	public static uint Construct(uint instance, uint argument, uint spawn, INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07Common.Construct(instance, argument, spawn, Layout, memory, host);

	/// <summary>The <c>0x0061BC84</c> loader: builds the model archive, the two duplicated texture names and the model records copied from the archive.</summary>
	/// <param name="memory">The native memory.</param>
	/// <param name="host">The callees.</param>
	[Original(0x0061BC84)]
	public static void LoadResources(INativeMemory memory, IForestDoor07Host host) =>
		ForestDoor07TwoNames.LoadResources(Layout, FirstTextureName, SecondTextureName, memory, host);
}
